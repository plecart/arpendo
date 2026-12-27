"""La suppression du compte (ADR `backend-10`, décisions 5 à 7) : un service, deux entrées — l'app,
`DELETE /v1/compte`, et la page web, `POST /v1/compte/suppression-web`. Puis, route par route, ce
que rend une requête qui perd la course contre elle."""

import hashlib
import uuid
from collections.abc import Awaitable, Callable

import pytest
from conftest import (
    Forge,
    Inscrire,
    JwksEnPanne,
    Lignes,
    Ouvrir,
    autorisation,
    choisir,
    en_concurrence,
    fabrique_de,
    poser_statut,
    pseudo_neuf,
    refus,
    routes_v1,
)
from fastapi import FastAPI
from httpx import AsyncClient, Response
from sqlalchemy import func, select
from sqlalchemy.ext.asyncio import AsyncSession

from arpendo_api.core.logs import configure_logging
from arpendo_api.core.settings import Settings
from arpendo_api.domains.compte.models import Account, AuthIdentity, AuthSession, PseudoClaim
from arpendo_api.domains.compte.sessions import OpenedSession
from arpendo_api.domains.compte.suppression import delete_account
from arpendo_api.main import create_app


async def _restes(app: FastAPI, account_id: uuid.UUID) -> list[int | None]:
    """Ce que la base garde d'un compte, en lignes : lui, ses identités, ses sessions."""
    lignes = [Account.id, AuthIdentity.account_id, AuthSession.account_id]
    async with fabrique_de(app)() as session:
        return [await session.scalar(select(func.count()).where(c == account_id)) for c in lignes]


async def _supprimer_depuis_le_web(client: AsyncClient, jeton: str) -> Response:
    return await client.post("/v1/compte/suppression-web", json={"id_token": jeton})


# ─── DELETE /v1/compte ────────────────────────────────────────────────────────


async def test_la_suppression_emporte_le_compte_ses_identites_et_sessions_et_garde_l_empreinte(
    app: FastAPI, client: AsyncClient, ouvrir: Ouvrir, settings: Settings
) -> None:
    """`DELETE FROM account` et ses cascades ; `pseudo_claim` survit (ADR `backend-10`, décision
    5) : une empreinte sans texte ni compte, qui empêche de reprendre le pseudo."""
    ouverte, pseudo = await ouvrir(), pseudo_neuf()
    assert (await choisir(client, settings, ouverte, pseudo)).status_code == 200
    assert await _restes(app, ouverte.account_id) == [1, 1, 1], "témoin : rien à supprimer"

    reponse = await client.delete("/v1/compte", headers=autorisation(settings, ouverte))

    assert (reponse.status_code, reponse.content) == (204, b"")
    assert await _restes(app, ouverte.account_id) == [0, 0, 0]
    empreinte = hashlib.sha256(pseudo.lower().encode()).digest()
    async with fabrique_de(app)() as session:
        assert await session.get(PseudoClaim, empreinte) is not None


async def test_apres_la_suppression_ni_le_jeton_d_acces_ni_le_rafraichissement_ne_servent(
    client: AsyncClient, ouvrir: Ouvrir, settings: Settings
) -> None:
    """La session est partie avec le compte : `401 session_inconnue`, la session perdue de l'ADR
    `backend-11` pour un téléphone qui tournerait encore."""
    ouverte = await ouvrir()
    en_tete = autorisation(settings, ouverte)
    assert (await client.delete("/v1/compte", headers=en_tete)).status_code == 204

    acces = await client.get("/v1/compte", headers=en_tete)
    rafraichi = await client.post("/v1/auth/refresh", json={"refresh_token": ouverte.refresh_token})

    assert [(r.status_code, r.json()) for r in (acces, rafraichi)] == [
        (401, refus("session_inconnue")),
        (401, refus("session_inconnue")),
    ]


async def test_le_pseudo_d_un_compte_supprime_ne_se_reprend_pas(
    client: AsyncClient, ouvrir: Ouvrir, settings: Settings
) -> None:
    """« Un pseudo n'est jamais libéré, même après suppression de compte » (cadrage §5.1)."""
    supprime, pseudo = await ouvrir(), pseudo_neuf()
    assert (await choisir(client, settings, supprime, pseudo)).status_code == 200
    assert (
        await client.delete("/v1/compte", headers=autorisation(settings, supprime))
    ).status_code == 204

    reponse = await choisir(client, settings, await ouvrir(), pseudo.upper())

    assert (reponse.status_code, reponse.json()) == (409, refus("pseudo_indisponible"))


# ─── POST /v1/compte/suppression-web ──────────────────────────────────────────


async def test_la_suppression_web_supprime_le_compte_du_jeton_google(
    app: FastAPI, client: AsyncClient, forge: Forge, ouvrir: Ouvrir
) -> None:
    ouverte = await ouvrir(forge.sub)

    reponse = await _supprimer_depuis_le_web(client, forge.jeton())

    assert (reponse.status_code, reponse.content) == (204, b"")
    assert await _restes(app, ouverte.account_id) == [0, 0, 0]


async def test_la_suppression_web_ignore_banned(
    app: FastAPI, client: AsyncClient, forge: Forge, ouvrir: Ouvrir
) -> None:
    """Le droit à l'effacement vaut aussi pour un compte banni, qui ne peut plus ouvrir l'app (ADR
    `backend-10`, décision 7)."""
    ouverte = await ouvrir(forge.sub)
    await poser_statut(app, ouverte, "banned")

    reponse = await _supprimer_depuis_le_web(client, forge.jeton())

    assert reponse.status_code == 204
    assert await _restes(app, ouverte.account_id) == [0, 0, 0]


async def test_la_suppression_web_sans_compte_rend_404_aucun_compte(
    client: AsyncClient, forge: Forge
) -> None:
    reponse = await _supprimer_depuis_le_web(client, forge.jeton())

    assert (reponse.status_code, reponse.json()) == (404, refus("aucun_compte"))


async def test_la_suppression_web_d_un_jeton_refuse_rend_401_et_garde_le_compte(
    app: FastAPI, client: AsyncClient, forge: Forge, ouvrir: Ouvrir
) -> None:
    """Le même vérificateur que la connexion (ADR `backend-08`) : la possession du compte Google
    se prouve à chaque suppression, sans rien conserver (ADR `backend-10`, décision 7)."""
    ouverte = await ouvrir(forge.sub)

    reponse = await _supprimer_depuis_le_web(client, forge.jeton(aud="autre.apps.example"))

    assert (reponse.status_code, reponse.json()) == (401, refus("id_token_invalide"))
    assert await _restes(app, ouverte.account_id) == [1, 1, 1]


async def test_la_suppression_web_consomme_le_nonce_de_son_jeton(
    client: AsyncClient, forge: Forge, ouvrir: Ouvrir
) -> None:
    """Rejoué, le jeton est refusé — pas `404 aucun_compte` : son nonce a servi."""
    await ouvrir(forge.sub)
    jeton = forge.jeton()
    assert (await _supprimer_depuis_le_web(client, jeton)).status_code == 204

    rejoue = await _supprimer_depuis_le_web(client, jeton)

    assert (rejoue.status_code, rejoue.json()) == (401, refus("id_token_invalide"))


async def test_la_suppression_web_pendant_une_panne_de_google_rend_503_et_garde_le_compte(
    app: FastAPI, client: AsyncClient, forge: Forge, ouvrir: Ouvrir
) -> None:
    ouverte = await ouvrir(forge.sub)
    app.state.google_keys = JwksEnPanne(lambda: {})  # un objet sans clés : une lecture en échec

    reponse = await _supprimer_depuis_le_web(client, forge.jeton())

    assert (reponse.status_code, reponse.json()) == (503, refus("google_injoignable"))
    assert await _restes(app, ouverte.account_id) == [1, 1, 1]


# ─── Une suppression concurrente ──────────────────────────────────────────────

Requete = Callable[[AsyncClient, Settings, OpenedSession, Forge], Awaitable[Response]]
"""Une requête au nom du compte de cette session — par son jeton Google, de rafraîchissement ou
d'accès."""


def _rafraichir(client: AsyncClient, ouverte: OpenedSession) -> Awaitable[Response]:
    return client.post("/v1/auth/refresh", json={"refresh_token": ouverte.refresh_token})


PENDANT_UNE_SUPPRESSION: dict[tuple[str, str], tuple[Requete, int, str | None, str | None]] = {
    ("POST", "/v1/auth/google"): (
        lambda c, s, o, f: c.post("/v1/auth/google", json={"id_token": f.jeton()}),
        200,
        None,
        None,
    ),
    ("POST", "/v1/auth/refresh"): (
        lambda c, s, o, f: _rafraichir(c, o),
        401,
        "session_inconnue",
        None,
    ),
    ("POST", "/v1/auth/logout"): (
        lambda c, s, o, f: c.post("/v1/auth/logout", json={"refresh_token": o.refresh_token}),
        204,
        None,
        None,
    ),
    ("PUT", "/v1/compte/pseudo"): (
        lambda c, s, o, f: choisir(c, s, o, pseudo_neuf()),
        401,
        "session_inconnue",
        "Bearer",
    ),
    ("DELETE", "/v1/compte"): (
        lambda c, s, o, f: c.delete("/v1/compte", headers=autorisation(s, o)),
        204,
        None,
        None,
    ),
    ("POST", "/v1/compte/suppression-web"): (
        lambda c, s, o, f: _supprimer_depuis_le_web(c, f.jeton()),
        204,
        None,
        None,
    ),
    ("PUT", "/v1/compte/avertissement"): (
        lambda c, s, o, f: c.put("/v1/compte/avertissement", headers=autorisation(s, o)),
        401,
        "session_inconnue",
        "Bearer",
    ),
    ("POST", "/v1/partie"): (
        lambda c, s, o, f: c.post(
            "/v1/partie",
            json={"duration_seconds": 1_800, "color_id": 1},
            headers=autorisation(s, o),
        ),
        401,
        "session_inconnue",
        "Bearer",
    ),
    ("POST", "/v1/invitation"): (
        lambda c, s, o, f: c.post(
            "/v1/invitation", json={"code": "K7MP2Q", "color_id": 1}, headers=autorisation(s, o)
        ),
        401,
        "session_inconnue",
        "Bearer",
    ),
    ("PUT", "/v1/partie/{game_id}/depart"): (
        lambda c, s, o, f: c.put(f"/v1/partie/{uuid.uuid4()}/depart", headers=autorisation(s, o)),
        401,
        "session_inconnue",
        "Bearer",
    ),
}
"""Les routes qui relisent ou écrivent le compte ou sa session après le contrôle de leur jeton, et
ce que chacune rend quand la suppression du compte gagne la course : son statut, son code de refus,
son défi `WWW-Authenticate`.

Le rafraîchissement, le choix du pseudo, la lecture de l'avertissement, la création d'une partie, le
rejoint et le départ rendent le refus de la requête suivante, `401 session_inconnue`. La connexion
crée un compte neuf, comme après une suppression achevée. La déconnexion rend 204, toujours (ADR
`backend-09`, décision 4). Les deux suppressions rendent 204 : le compte qu'elles devaient supprimer
n'est plus."""

SANS_RELECTURE = {
    ("POST", "/v1/auth/nonce"),
    ("GET", "/v1/compte"),
    ("GET", "/v1/compte/pseudo/disponibilite"),
    ("GET", "/v1/map-token"),
    ("GET", "/v1/partie"),
    ("GET", "/v1/invitation"),
}
"""Les routes qui ne relisent ni n'écrivent le compte ou sa session après le contrôle du jeton : le
nonce n'en contrôle aucun, `GET /v1/compte` rend ce que la dépendance a lu, la disponibilité ne
lit que `pseudo_claim`, le jeton Mapbox ne lit que la mémoire de l'api, et les deux lectures de la
partie ne lisent que `game` et `player_game`. Aucune course à perdre."""


async def _pendant_une_suppression(
    app: FastAPI, ouverte: OpenedSession, requete: Callable[[], Awaitable[Response]]
) -> Response:
    """La requête, pendant que la suppression du compte de cette session tient son verrou : elle
    l'attend, puis la suppression commet."""

    async def supprimer(session: AsyncSession) -> None:
        await delete_account(session, ouverte.account_id)

    async def envoyer(_: AsyncSession) -> Response:
        return await requete()

    _, reponse = await en_concurrence(app, supprimer, envoyer)
    return reponse


def test_chaque_route_v1_est_eprouvee_ou_declaree_sans_relecture(settings: Settings) -> None:
    """Une route ajoutée rougit ici tant qu'elle n'entre dans aucune des deux tables."""
    assert set(routes_v1(create_app(settings))) == set(PENDANT_UNE_SUPPRESSION) | SANS_RELECTURE


@pytest.mark.parametrize(
    ("requete", "statut", "code", "defi"),
    PENDANT_UNE_SUPPRESSION.values(),
    ids=[f"{methode} {chemin}" for methode, chemin in PENDANT_UNE_SUPPRESSION],
)
async def test_une_route_qui_perd_la_course_contre_la_suppression_rend_son_resultat_sans_500(
    app: FastAPI,
    client: AsyncClient,
    forge: Forge,
    inscrire: Inscrire,
    settings: Settings,
    requete: Requete,
    statut: int,
    code: str | None,
    defi: str | None,
) -> None:
    ouverte = await inscrire(forge.sub)

    reponse = await _pendant_une_suppression(
        app, ouverte, lambda: requete(client, settings, ouverte, forge)
    )

    code_rendu = reponse.json()["detail"]["code"] if reponse.is_error else None
    assert (reponse.status_code, code_rendu, reponse.headers.get("WWW-Authenticate")) == (
        statut,
        code,
        defi,
    )


async def test_le_rafraichissement_qui_perd_la_course_ecrit_sa_ligne_avec_la_session(
    app: FastAPI, client: AsyncClient, ouvrir: Ouvrir, lignes: Lignes
) -> None:
    """La session a été lue avant de disparaître : la ligne `auth.refresh_refuse` la nomme, elle
    et son compte."""
    ouverte = await ouvrir()
    configure_logging()

    await _pendant_une_suppression(app, ouverte, lambda: _rafraichir(client, ouverte))

    (ligne,) = [ligne for ligne in lignes() if ligne["event"] == "auth.refresh_refuse"]
    assert (ligne["raison"], ligne["session_id"], ligne["account_id"]) == (
        "inconnue",
        str(ouverte.session_id),
        str(ouverte.account_id),
    )
