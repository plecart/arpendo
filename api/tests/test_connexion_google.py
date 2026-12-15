"""La connexion Google, de la requête à la session ouverte (ADR `backend-08`, `backend-09`,
`backend-10`), éprouvée sans Google : une clé RSA locale, publiée en JWKS (ADR `backend-12`)."""

import asyncio
import base64
import hashlib
import hmac
import json
import secrets
import socket
import ssl
import threading
import time
import uuid
from collections.abc import AsyncIterator, Callable
from dataclasses import dataclass
from datetime import UTC, datetime
from typing import Any

import jwt
import pytest
from conftest import Horloge, HorlogeUtc, Lignes, fabrique_de, nouvelle_cle_rsa
from cryptography.hazmat.primitives.asymmetric import rsa
from cryptography.hazmat.primitives.serialization import Encoding, PublicFormat
from fastapi import FastAPI
from httpx import AsyncClient, Response
from sqlalchemy import delete, func, insert, select, text

from arpendo_api.core.logs import configure_logging
from arpendo_api.core.settings import Settings
from arpendo_api.domains.compte.google import GoogleKeys
from arpendo_api.domains.compte.models import Account, AuthIdentity, AuthSession
from arpendo_api.domains.compte.nonces import NonceStore
from arpendo_api.domains.compte.sessions import open_session
from arpendo_api.domains.compte.tokens import verify_access_token
from arpendo_api.main import create_app

KID = "cle-locale-de-test"
"""Le `kid` sous lequel le faux JWKS publie la clé de la suite."""

ISSUER = "https://accounts.google.com"

ABSENT = object()
"""Une revendication retirée du jeton, plutôt que posée à une valeur."""

ID_TOKEN_INVALIDE = {"detail": {"code": "id_token_invalide"}}


class JwksLocal(GoogleKeys):
    """La source de clés de Google, servie depuis la mémoire : la vraie `GoogleKeys`, cache,
    recherche du `kid` et pannes compris, dont seule la lecture réseau est remplacée.

    `fetch_data` est le point d'extension que PyJWT prévoit (`jwks_client.py`, `get_jwk_set` :
    « `fetch_data()` may be overridden by a subclass »). Elle note le fil qui la lit.
    """

    def __init__(self, jwks: dict[str, Any]) -> None:
        super().__init__("https://jwks.invalid/certs")
        self._jwks = jwks
        self.fils: list[int] = []

    def fetch_data(self) -> Any:
        self.fils.append(threading.get_ident())
        return self._jwks


def _jwks(cle: rsa.RSAPrivateKey) -> dict[str, Any]:
    publique = jwt.algorithms.RSAAlgorithm.to_jwk(cle.public_key(), as_dict=True)
    return {"keys": [{**publique, "kid": KID, "alg": "RS256", "use": "sig"}]}


@pytest.fixture
def google(app: FastAPI, cle_rsa: rsa.RSAPrivateKey) -> JwksLocal:
    """Substitue à la source de clés de Google celle de la clé locale."""
    source = JwksLocal(_jwks(cle_rsa))
    app.state.google_keys = source
    return source


@pytest.fixture(scope="module")
def autre_cle_rsa() -> rsa.RSAPrivateKey:
    return nouvelle_cle_rsa()


@pytest.fixture
async def sub(app: FastAPI) -> AsyncIterator[str]:
    """Un `sub` Google neuf ; le compte qui le porte est supprimé après le test, en cascade."""
    valeur = str(secrets.randbits(70))
    yield valeur
    async with fabrique_de(app)() as session:
        lies = select(AuthIdentity.account_id).where(AuthIdentity.provider_user_id == valeur)
        await session.execute(delete(Account).where(Account.id.in_(lies)))
        await session.commit()


@dataclass
class Forge:
    """De quoi forger un jeton d'identité : la clé, l'`aud`, un nonce vivant, un `sub`."""

    cle: rsa.RSAPrivateKey
    autre_cle: rsa.RSAPrivateKey
    audience: str
    nonce: str
    sub: str

    def revendications(self, **surcharges: object) -> dict[str, object]:
        maintenant = int(time.time())
        revendications: dict[str, object] = {
            "iss": ISSUER,
            "aud": self.audience,
            "sub": self.sub,
            "nonce": self.nonce,
            "iat": maintenant - 60,
            "exp": maintenant + 3600,
            **surcharges,
        }
        return {nom: valeur for nom, valeur in revendications.items() if valeur is not ABSENT}

    def jeton(
        self, cle: rsa.RSAPrivateKey | None = None, kid: str = KID, **surcharges: object
    ) -> str:
        return jwt.encode(
            self.revendications(**surcharges),
            cle or self.cle,
            algorithm="RS256",
            headers={"kid": kid},
        )


@pytest.fixture
async def forge(
    client: AsyncClient,
    google: JwksLocal,
    settings: Settings,
    cle_rsa: rsa.RSAPrivateKey,
    autre_cle_rsa: rsa.RSAPrivateKey,
    sub: str,
) -> Forge:
    """Une forge, son nonce obtenu par la route — comme le client l'obtient."""
    nonce = (await client.post("/v1/auth/nonce")).json()["nonce"]
    return Forge(cle_rsa, autre_cle_rsa, settings.google_web_client_id, nonce, sub)


def _b64(octets: bytes) -> str:
    return base64.urlsafe_b64encode(octets).rstrip(b"=").decode()


def _expire_au_dela_de_la_tolerance(forge: Forge) -> str:
    maintenant = int(time.time())
    return forge.jeton(exp=maintenant - 32, iat=maintenant - 3632)


def _sans_signature(forge: Forge) -> str:
    return jwt.encode(forge.revendications(), "", algorithm="none", headers={"kid": KID})


def _hs256_sur_la_cle_publique(forge: Forge) -> str:
    """La confusion d'algorithme : la clé publique, connue de tous, prise pour un secret HMAC.

    Forgé à la main — PyJWT refuse de signer en HMAC avec une clé PEM (`algorithms.py`,
    `HMACAlgorithm.prepare_key`).
    """
    pem = forge.cle.public_key().public_bytes(Encoding.PEM, PublicFormat.SubjectPublicKeyInfo)
    entete = {"alg": "HS256", "kid": KID, "typ": "JWT"}
    a_signer = ".".join(
        _b64(json.dumps(partie).encode()) for partie in (entete, forge.revendications())
    )
    signature = hmac.new(pem, a_signer.encode(), hashlib.sha256).digest()
    return f"{a_signer}.{_b64(signature)}"


def _signature_alteree(forge: Forge) -> str:
    """Un caractère du milieu de la signature changé — pas le dernier, dont des bits ne comptent
    pas en base64url : mesuré sur une signature de 256 octets, 15 des 63 substitutions du dernier
    caractère se décodent en les mêmes octets."""
    entete, charge, signature = forge.jeton().split(".")
    milieu = len(signature) // 2
    lettre = "B" if signature[milieu] == "A" else "A"
    return f"{entete}.{charge}.{signature[:milieu]}{lettre}{signature[milieu + 1 :]}"


REFUSEES: dict[str, Callable[[Forge], str]] = {
    "signe-d-une-autre-cle-sous-le-kid-connu": lambda f: f.jeton(cle=f.autre_cle),
    "aud-autre": lambda f: f.jeton(aud="autre-client.apps.googleusercontent.com"),
    "iss-autre": lambda f: f.jeton(iss="https://accounts.example.com"),
    "exp-depasse-au-dela-des-30-s": _expire_au_dela_de_la_tolerance,
    "iat-absent": lambda f: f.jeton(iat=ABSENT),
    "sub-vide": lambda f: f.jeton(sub=""),
    "sub-de-256-caracteres": lambda f: f.jeton(sub="1" * 256),
    "sub-non-ascii": lambda f: f.jeton(sub="10769150350006150715113é"),
    "nonce-inconnu": lambda f: f.jeton(nonce="jamais-emis-par-ce-processus"),
    "alg-none": _sans_signature,
    "hs256-signe-de-la-cle-publique": _hs256_sur_la_cle_publique,
    "kid-inconnu": lambda f: f.jeton(kid="kid-que-google-n-a-jamais-publie"),
    "signature-alteree": _signature_alteree,
}
"""Les onze formes refusées de l'ADR `backend-12` : les sept contrôles de l'ADR `backend-08` —
`sub` sous ses trois défauts —, puis `alg: none`, HS256 sur la clé publique, `kid` inconnu,
signature altérée."""


async def _nombre_de_comptes(app: FastAPI) -> int:
    async with fabrique_de(app)() as session:
        return await session.scalar(select(func.count()).select_from(Account)) or 0


async def _connecter(client: AsyncClient, jeton: str) -> Response:
    return await client.post("/v1/auth/google", json={"id_token": jeton})


@pytest.mark.parametrize("forger", REFUSEES.values(), ids=REFUSEES)
async def test_une_forme_refusee_rend_401_sans_creer_de_compte(
    app: FastAPI, client: AsyncClient, forge: Forge, forger: Callable[[Forge], str]
) -> None:
    avant = await _nombre_de_comptes(app)

    reponse = await _connecter(client, forger(forge))

    assert (reponse.status_code, reponse.json()) == (401, ID_TOKEN_INVALIDE)
    assert await _nombre_de_comptes(app) == avant


REQUISES = ["exp", "iat", "iss", "aud", "sub", "nonce"]
"""Les six revendications que l'ADR `backend-08` exige (décision 3, `options={"require": …}`), en
littéraux : chacune absente est refusée, quel que soit le contrôle qui la lit ensuite."""


@pytest.mark.parametrize("revendication", REQUISES)
async def test_un_jeton_sans_une_revendication_requise_rend_401_sans_creer_de_compte(
    app: FastAPI, client: AsyncClient, forge: Forge, revendication: str
) -> None:
    avant = await _nombre_de_comptes(app)

    revendications = forge.revendications(**{revendication: ABSENT})
    jeton = jwt.encode(revendications, forge.cle, algorithm="RS256", headers={"kid": KID})

    reponse = await _connecter(client, jeton)

    assert (reponse.status_code, reponse.json()) == (401, ID_TOKEN_INVALIDE)
    assert await _nombre_de_comptes(app) == avant


async def test_un_aud_en_liste_est_refuse_meme_s_il_nomme_le_client(
    client: AsyncClient, forge: Forge
) -> None:
    """`strict_aud` : l'`aud` est la chaîne exacte du client Web (contrôle 2), jamais une liste
    où il figurerait parmi d'autres."""
    jeton = forge.jeton(aud=[forge.audience, "autre-client.apps.googleusercontent.com"])

    reponse = await _connecter(client, jeton)

    assert (reponse.status_code, reponse.json()) == (401, ID_TOKEN_INVALIDE)


async def test_un_exp_depasse_dans_la_tolerance_est_accepte(
    client: AsyncClient, forge: Forge
) -> None:
    """Le témoin de la forme `exp` : 25 s de retard tiennent dans les 30 s de tolérance."""
    maintenant = int(time.time())

    reponse = await _connecter(client, forge.jeton(exp=maintenant - 25, iat=maintenant - 3625))

    assert reponse.status_code == 200


async def test_un_jeton_ne_se_presente_qu_une_fois(client: AsyncClient, forge: Forge) -> None:
    """Son nonce est consommé à la première connexion : rejoué, le jeton est refusé."""
    jeton = forge.jeton()
    assert (await _connecter(client, jeton)).status_code == 200

    rejoue = await _connecter(client, jeton)

    assert (rejoue.status_code, rejoue.json()) == (401, ID_TOKEN_INVALIDE)


async def test_un_nonce_expire_est_refuse(
    app: FastAPI,
    client: AsyncClient,
    google: JwksLocal,
    settings: Settings,
    cle_rsa: rsa.RSAPrivateKey,
    sub: str,
) -> None:
    """Émis à 0, présenté à 600 s sur l'horloge du magasin : expiré."""
    horloge = Horloge()
    app.state.nonces = NonceStore(clock=horloge)
    nonce = (await client.post("/v1/auth/nonce")).json()["nonce"]
    horloge.instant = 600.0
    forge = Forge(cle_rsa, cle_rsa, settings.google_web_client_id, nonce, sub)

    reponse = await _connecter(client, forge.jeton())

    assert (reponse.status_code, reponse.json()) == (401, ID_TOKEN_INVALIDE)


async def test_la_premiere_connexion_cree_le_compte_sans_pseudo_et_ouvre_sa_session(
    app: FastAPI, client: AsyncClient, forge: Forge, horloge_utc: HorlogeUtc, settings: Settings
) -> None:
    """La sortie exacte de la table de l'ADR `backend-09` ; en base, l'empreinte du jeton."""
    reponse = await _connecter(client, forge.jeton())

    corps = reponse.json()
    assert reponse.status_code == 200
    assert set(corps) == {"access_token", "expires_in", "refresh_token", "account"}
    assert corps["expires_in"] == settings.auth_access_token_ttl_seconds
    assert corps["account"] == {"id": corps["account"]["id"], "pseudo": None}
    compte = uuid.UUID(corps["account"]["id"])
    acces = verify_access_token(
        corps["access_token"], settings.auth_access_token_key.get_secret_value()
    )
    async with fabrique_de(app)() as session:
        (ouverte,) = await session.scalars(
            select(AuthSession).where(AuthSession.account_id == compte)
        )
    assert (acces.account_id, acces.session_id) == (compte, ouverte.id)
    assert ouverte.refresh_digest == hashlib.sha256(corps["refresh_token"].encode()).digest()
    assert (ouverte.created_at, ouverte.last_refreshed_at, ouverte.revoked_at) == (
        horloge_utc.instant,
        horloge_utc.instant,
        None,
    )


async def test_une_seconde_connexion_retrouve_le_compte_et_remplace_l_ancienne_session(
    app: FastAPI, client: AsyncClient, forge: Forge, horloge_utc: HorlogeUtc
) -> None:
    premiere = (await _connecter(client, forge.jeton())).json()
    forge.nonce = (await client.post("/v1/auth/nonce")).json()["nonce"]

    seconde = (await _connecter(client, forge.jeton())).json()

    assert seconde["account"]["id"] == premiere["account"]["id"]
    async with fabrique_de(app)() as session:
        sessions = (
            await session.scalars(
                select(AuthSession)
                .where(AuthSession.account_id == uuid.UUID(premiere["account"]["id"]))
                .order_by(AuthSession.id)
            )
        ).all()
    assert [(s.revoked_at, s.revoked_reason) for s in sessions] == [
        (horloge_utc.instant, "replaced"),
        (None, None),
    ]


async def test_un_compte_banni_recoit_403_sans_session(
    app: FastAPI, client: AsyncClient, forge: Forge
) -> None:
    async with fabrique_de(app)() as session:
        compte = await session.scalar(insert(Account).values(status="banned").returning(Account.id))
        await session.execute(
            insert(AuthIdentity).values(
                provider="google", provider_user_id=forge.sub, account_id=compte
            )
        )
        await session.commit()

    reponse = await _connecter(client, forge.jeton())

    assert (reponse.status_code, reponse.json()) == (403, {"detail": {"code": "compte_banni"}})
    async with fabrique_de(app)() as session:
        ouvertes = await session.scalar(
            select(func.count()).select_from(AuthSession).where(AuthSession.account_id == compte)
        )
    assert ouvertes == 0


async def _attendre_un_verrou(app: FastAPI, tache: asyncio.Task[Any]) -> None:
    """Attend qu'une transaction de la base soit en attente d'un verrou — celle de `tache`."""
    async with app.state.engine.connect() as connexion:
        for _ in range(500):
            if tache.done():
                break
            en_attente = await connexion.scalar(
                text(
                    "SELECT count(*) FROM pg_stat_activity "
                    "WHERE datname = current_database() AND wait_event_type = 'Lock'"
                )
            )
            if en_attente:
                return
            await asyncio.sleep(0.01)
    pytest.fail("la seconde connexion n'a attendu aucun verrou : la course n'a pas eu lieu")


async def test_deux_premieres_connexions_concurrentes_ne_creent_qu_un_compte(
    app: FastAPI, sub: str
) -> None:
    """La seconde ne voit pas le compte que la première n'a pas encore commis : elle attend sur
    l'identité, puis se range derrière lui (ADR `backend-10`, décision 1)."""
    avant = await _nombre_de_comptes(app)
    fabrique = fabrique_de(app)

    async with fabrique() as premiere, fabrique() as seconde:
        ouverte = await open_session(premiere, sub, datetime.now(UTC))
        concurrente = asyncio.create_task(open_session(seconde, sub, datetime.now(UTC)))
        await _attendre_un_verrou(app, concurrente)
        await premiere.commit()
        rattrapee = await concurrente
        await seconde.commit()

    assert rattrapee.account_id == ouverte.account_id
    assert await _nombre_de_comptes(app) == avant + 1


async def test_deux_connexions_concurrentes_d_un_compte_existant_se_suivent(
    app: FastAPI, sub: str
) -> None:
    """Le verrou `FOR UPDATE` du compte : la seconde attend que la première commette, puis la
    remplace — une seule session vivante, sans conflit sur l'index `auth_session_vivante`."""
    fabrique = fabrique_de(app)
    async with fabrique() as session:
        await open_session(session, sub, datetime.now(UTC))
        await session.commit()

    async with fabrique() as premiere, fabrique() as seconde:
        ouverte = await open_session(premiere, sub, datetime.now(UTC))
        concurrente = asyncio.create_task(open_session(seconde, sub, datetime.now(UTC)))
        await _attendre_un_verrou(app, concurrente)
        await premiere.commit()
        rattrapee = await concurrente
        await seconde.commit()

    async with fabrique() as session:
        vivantes = await session.scalars(
            select(AuthSession.id).where(
                AuthSession.account_id == ouverte.account_id, AuthSession.revoked_at.is_(None)
            )
        )
        assert list(vivantes) == [rattrapee.session_id]


async def test_la_lecture_des_cles_ne_tourne_jamais_dans_la_boucle(
    client: AsyncClient, forge: Forge, google: JwksLocal
) -> None:
    """La lecture des clés est bloquante : elle tourne dans le pool de fils (ADR 08, décision 2)."""
    assert (await _connecter(client, forge.jeton())).status_code == 200

    assert google.fils, "témoin : les clés n'ont pas été lues"
    assert threading.get_ident() not in google.fils


async def test_un_refus_va_au_journal_avec_sa_raison_et_sans_le_jeton(
    client: AsyncClient, forge: Forge, lignes: Lignes
) -> None:
    configure_logging()
    jeton = forge.jeton(aud="autre-client.apps.googleusercontent.com")

    await _connecter(client, jeton)

    lues = lignes()
    assert [ligne["raison"] for ligne in lues if ligne["event"] == "auth.id_token_refuse"] == [
        "InvalidAudienceError"
    ]
    assert [ligne for ligne in lues if jeton in json.dumps(ligne)] == []


class JwksEnPanne(JwksLocal):
    """Une source de clés dont la lecture échoue, ou rend autre chose qu'un jeu de clés."""

    def __init__(self, lire: Callable[[], Any]) -> None:
        super().__init__({})
        self._lire = lire

    def fetch_data(self) -> Any:
        return self._lire()


def _leve(erreur: Exception) -> Callable[[rsa.RSAPrivateKey], Any]:
    def lever(_: rsa.RSAPrivateKey) -> Any:
        raise erreur

    return lever


GOOGLE_INJOIGNABLE = {"detail": {"code": "google_injoignable"}}

PANNES: dict[str, Callable[[rsa.RSAPrivateKey], Any]] = {
    "reseau": _leve(jwt.PyJWKClientConnectionError("Fail to fetch data from the url")),
    "lecture-interrompue": _leve(ConnectionResetError()),
    "tls-en-lecture": _leve(ssl.SSLError()),
    "corps-non-json": _leve(json.JSONDecodeError("Expecting value", "<html>", 0)),
    "json-non-objet": lambda _: [],
    "objet-sans-cles": lambda _: {},
    "aucune-cle-de-signature": lambda cle: {"keys": [{**_jwks(cle)["keys"][0], "use": "enc"}]},
}
"""Ce qu'une lecture des clés de Google peut rendre au lieu d'un jeu de clés (PyJWT 2.15.1,
`jwks_client.py`, de `get_signing_keys` à `fetch_data`) : le réseau, que `fetch_data` emballe en
`PyJWKClientConnectionError` ; une lecture du corps interrompue, en clair ou en TLS, et un corps
non JSON, qu'il n'emballe pas ; un JSON qui n'est pas un objet, un objet sans clés, des clés dont
aucune ne signe. La septième forme, `MissingCryptographyError`, ne se monte pas sans désinstaller
`cryptography` : elle suit le chemin de l'objet sans clés."""


@pytest.mark.parametrize("panne", PANNES.values(), ids=PANNES)
async def test_une_panne_des_cles_de_google_rend_503_et_laisse_le_nonce_vivant(
    app: FastAPI,
    client: AsyncClient,
    forge: Forge,
    google: JwksLocal,
    cle_rsa: rsa.RSAPrivateKey,
    panne: Callable[[rsa.RSAPrivateKey], Any],
) -> None:
    """Une panne de Google n'est pas un jeton refusé (ADR `backend-08`, « Conséquences ») : le
    client relance la même connexion, avec le même jeton, une fois Google revenu."""
    jeton = forge.jeton()
    app.state.google_keys = JwksEnPanne(lambda: panne(cle_rsa))

    reponse = await _connecter(client, jeton)

    assert (reponse.status_code, reponse.json()) == (503, GOOGLE_INJOIGNABLE)
    app.state.google_keys = google
    assert (await _connecter(client, jeton)).status_code == 200


async def test_une_panne_des_cles_va_au_journal_sans_le_jeton(
    app: FastAPI, client: AsyncClient, forge: Forge, lignes: Lignes
) -> None:
    configure_logging()
    jeton = forge.jeton()
    app.state.google_keys = JwksEnPanne(lambda: PANNES["lecture-interrompue"](forge.cle))

    await _connecter(client, jeton)

    lues = lignes()
    assert [ligne["raison"] for ligne in lues if ligne["event"] == "auth.google_injoignable"] == [
        "ConnectionResetError"
    ]
    assert [ligne for ligne in lues if jeton in json.dumps(ligne)] == []


async def test_la_source_de_production_sans_reseau_rend_503(
    client: AsyncClient, cle_rsa: rsa.RSAPrivateKey, monkeypatch: pytest.MonkeyPatch
) -> None:
    """La vraie source de clés, réseau coupé : `urllib` lève, `PyJWKClient` emballe, la route
    répond 503 — la chaîne de production entière, sans Google."""

    def interdite(*_: object, **__: object) -> socket.socket:
        raise OSError("réseau interdit pendant ce test")

    monkeypatch.setattr(socket, "create_connection", interdite)
    jeton = jwt.encode({"sub": "1"}, cle_rsa, algorithm="RS256", headers={"kid": KID})

    reponse = await _connecter(client, jeton)

    assert (reponse.status_code, reponse.json()) == (503, GOOGLE_INJOIGNABLE)


def test_la_source_des_cles_de_google_nait_sans_lire_le_reseau(
    settings: Settings, monkeypatch: pytest.MonkeyPatch
) -> None:
    """`PyJWKClient` sur l'URL de Google, une heure de cache, 5 s de délai (ADR 08, décision 2) —
    et aucune connexion ouverte à la construction de l'application."""
    connexions: list[object] = []

    def interdite(*adresse: object, **_: object) -> socket.socket:
        connexions.append(adresse)
        raise OSError("réseau interdit pendant ce test")

    monkeypatch.setattr(socket, "create_connection", interdite)

    cles = create_app(settings).state.google_keys

    assert (cles.uri, cles.jwk_set_cache.lifespan, cles.timeout) == (
        "https://www.googleapis.com/oauth2/v3/certs",
        3600,
        5,
    )
    assert connexions == []
    with pytest.raises(jwt.PyJWKClientConnectionError):
        cles.fetch_data()
    assert connexions, "témoin : la lecture des clés n'a pas été interceptée"
