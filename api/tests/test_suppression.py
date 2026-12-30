"""La suppression du compte (ADR `backend-10`, décisions 5 à 7) : un service, deux entrées — l'app,
`DELETE /v1/compte`, et la page web, `POST /v1/compte/suppression-web`. Puis ce qu'elle fait de
la partie du joueur, et, route par route, ce que rend une requête qui perd la course contre elle."""

import hashlib
import uuid
from collections.abc import Awaitable, Callable
from datetime import UTC, datetime, timedelta

import pytest
from conftest import (
    Forge,
    HorlogeUtc,
    Inscrire,
    JwksEnPanne,
    Lignes,
    Ouvrir,
    autorisation,
    choisir,
    creer_partie,
    en_concurrence,
    fabrique_de,
    faire_partir,
    journal_de,
    participations_de,
    poser_statut,
    pseudo_neuf,
    refus,
    rejoindre_partie,
    routes_v1,
    statut_de,
)
from fastapi import FastAPI
from httpx import AsyncClient, Response
from lots import REPUBLIQUE, corps_de, lignes_de, lot, participation, point
from sqlalchemy import func, insert, select, update
from sqlalchemy.ext.asyncio import AsyncSession

from arpendo_api.core.logs import configure_logging
from arpendo_api.core.settings import Settings
from arpendo_api.domains.compte.models import Account, AuthIdentity, AuthSession, PseudoClaim
from arpendo_api.domains.compte.sessions import OpenedSession
from arpendo_api.domains.compte.suppression import delete_account
from arpendo_api.domains.partie.models import (
    Game,
    GameResult,
    GameStatistics,
    PlayerStatistics,
)
from arpendo_api.domains.partie.participation import ActiveGame
from arpendo_api.domains.territoire.models import PositionBatch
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


# ─── La suppression d'un joueur en partie ─────────────────────────────────────


def _depuis_l_app(
    client: AsyncClient, settings: Settings, ouverte: OpenedSession, _: Forge
) -> Awaitable[Response]:
    return client.delete("/v1/compte", headers=autorisation(settings, ouverte))


def _depuis_le_web(
    client: AsyncClient, _: Settings, __: OpenedSession, forge: Forge
) -> Awaitable[Response]:
    return _supprimer_depuis_le_web(client, forge.jeton())


Supprimer = Callable[[OpenedSession], Awaitable[None]]
"""Supprime le compte de cette session, ouverte pour le `sub` de la forge, par l'une des deux
entrées."""


@pytest.fixture(params=[_depuis_l_app, _depuis_le_web], ids=["app", "web"])
def supprimer(
    request: pytest.FixtureRequest, client: AsyncClient, settings: Settings, forge: Forge
) -> Supprimer:
    async def supprimer_un(ouverte: OpenedSession) -> None:
        reponse = await request.param(client, settings, ouverte, forge)
        assert (reponse.status_code, reponse.content) == (204, b"")

    return supprimer_un


async def _etats(app: FastAPI, partie: ActiveGame) -> list[tuple[uuid.UUID | None, str, object]]:
    """Le compte, le statut et le départ de chaque participation, par couleur."""
    return [(p.account_id, p.status, p.left_at) for p in await participations_de(app, partie)]


async def test_supprimer_le_compte_du_dernier_joueur_le_fait_partir_de_sa_partie(
    app: FastAPI, forge: Forge, inscrire: Inscrire, horloge_utc: HorlogeUtc, supprimer: Supprimer
) -> None:
    joueur = await inscrire(forge.sub)
    partie = await creer_partie(app, joueur)
    horloge_utc.instant += timedelta(hours=1)

    await supprimer(joueur)

    assert await _etats(app, partie) == [(None, "left", horloge_utc.instant)]
    (participation,) = await participations_de(app, partie)
    sienne = {"player_game_id": str(participation.id)}
    assert await journal_de(app, partie) == [
        ("player_joined", sienne),
        ("player_left", sienne),
    ]


async def test_supprimer_le_compte_d_un_joueur_libere_sa_couleur_et_laisse_la_partie_aux_autres(
    app: FastAPI, forge: Forge, inscrire: Inscrire, horloge_utc: HorlogeUtc, supprimer: Supprimer
) -> None:
    joueur, autre = await inscrire(forge.sub), await inscrire()
    partie = await creer_partie(app, joueur, couleur=3)
    await rejoindre_partie(app, autre, partie.code, 1)

    await supprimer(joueur)

    assert await _etats(app, partie) == [
        (autre.account_id, "active", None),
        (None, "left", horloge_utc.instant),
    ]
    assert await statut_de(app, partie) == "active"
    assert (await rejoindre_partie(app, await inscrire(), partie.code, 3)).id == partie.id


async def test_supprimer_un_compte_au_terme_de_sa_partie_garde_sa_participation_active(
    app: FastAPI, forge: Forge, inscrire: Inscrire, horloge_utc: HorlogeUtc, supprimer: Supprimer
) -> None:
    """Partir après la fin effacerait le joueur du classement (cadrage §8.4)."""
    joueur = await inscrire(forge.sub)
    partie = await creer_partie(app, joueur)
    horloge_utc.instant = partie.ends_at

    await supprimer(joueur)

    assert await _etats(app, partie) == [(None, "active", None)]
    assert await statut_de(app, partie) == "active"
    assert [type_ for type_, _ in await journal_de(app, partie)] == ["player_joined"]


async def test_supprimer_un_compte_hors_partie_ne_change_pas_ses_departs(
    app: FastAPI, forge: Forge, inscrire: Inscrire, horloge_utc: HorlogeUtc, supprimer: Supprimer
) -> None:
    joueur = await inscrire(forge.sub)
    partie = await creer_partie(app, joueur)
    parti = horloge_utc.instant
    await faire_partir(app, joueur, partie)
    journal = await journal_de(app, partie)
    horloge_utc.instant += timedelta(hours=1)

    await supprimer(joueur)

    assert await _etats(app, partie) == [(None, "left", parti)]
    assert await journal_de(app, partie) == journal


async def _clore(app: FastAPI, partie: ActiveGame, *pseudos: str | None) -> None:
    """Clôt la partie et écrit ce qu'elle garde, un pseudo par participation, par couleur."""
    joueurs = [p.id for p in await participations_de(app, partie)]
    async with fabrique_de(app).begin() as session:
        await session.execute(
            update(Game).where(Game.id == partie.id).values(status="ended_by_timer")
        )
        for couleur, (joueur, pseudo) in enumerate(zip(joueurs, pseudos, strict=True), start=1):
            await session.execute(
                insert(GameResult).values(
                    player_game_id=joueur,
                    pseudo=pseudo,
                    color_id=couleur,
                    pattern_id="plein",
                    tiles=couleur,
                    score=100 * couleur,
                )
            )
            await session.execute(
                insert(PlayerStatistics).values(
                    player_game_id=joueur,
                    captures=couleur,
                    steals=0,
                    steals_suffered=0,
                    distinct_tiles=couleur,
                )
            )
        await session.execute(
            insert(GameStatistics).values(
                game_id=partie.id,
                duration_seconds=86_400,
                players=len(joueurs),
                players_at_end=len(joueurs),
                captures=3,
                steals=0,
                distinct_tiles=3,
            )
        )


async def test_supprimer_un_compte_retire_son_pseudo_et_ses_statistiques_des_parties_finies(
    app: FastAPI, forge: Forge, inscrire: Inscrire, horloge_utc: HorlogeUtc, supprimer: Supprimer
) -> None:
    """Deux parties closes, la première partagée : ses tuiles, ses points et sa couleur restent au
    classement des autres (cadrage §8.4), comme tout ce qui est à l'autre joueur."""
    joueur, autre = await inscrire(forge.sub), await inscrire()
    partagee = await creer_partie(app, joueur)
    await rejoindre_partie(app, autre, partagee.code, 2)
    await _clore(app, partagee, joueur.pseudo, autre.pseudo)
    seul = await creer_partie(app, joueur)
    await _clore(app, seul, joueur.pseudo)
    d_autre = await participation(app, autre)
    resultats = await lignes_de(app, GameResult)
    statistiques = await lignes_de(app, PlayerStatistics)
    des_parties = await lignes_de(app, GameStatistics)
    assert (len(resultats), len(statistiques), len(des_parties)) == (3, 3, 2), "témoin"

    await supprimer(joueur)

    assert await lignes_de(app, GameResult) == [
        ligne if ligne["player_game_id"] == d_autre else {**ligne, "pseudo": None}
        for ligne in resultats
    ]
    assert await lignes_de(app, PlayerStatistics) == [
        ligne for ligne in statistiques if ligne["player_game_id"] == d_autre
    ]
    assert await lignes_de(app, GameStatistics) == des_parties


# ─── Une suppression concurrente ──────────────────────────────────────────────

Requete = Callable[[AsyncClient, Settings, OpenedSession, Forge], Awaitable[Response]]
"""Une requête au nom du compte de cette session — par son jeton Google, de rafraîchissement ou
d'accès."""


def _rafraichir(client: AsyncClient, ouverte: OpenedSession) -> Awaitable[Response]:
    return client.post("/v1/auth/refresh", json={"refresh_token": ouverte.refresh_token})


def _envoyer_un_lot(
    client: AsyncClient, settings: Settings, ouverte: OpenedSession
) -> Awaitable[Response]:
    maintenant = datetime.now(UTC)
    corps = corps_de(lot(maintenant, point(maintenant, REPUBLIQUE)))
    return client.post("/v1/positions", json=corps, headers=autorisation(settings, ouverte))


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
        _depuis_l_app,
        204,
        None,
        None,
    ),
    ("POST", "/v1/compte/suppression-web"): (
        _depuis_le_web,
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
    ("POST", "/v1/positions"): (
        lambda c, s, o, f: _envoyer_un_lot(c, s, o),
        409,
        "aucune_partie_active",
        None,
    ),
}
"""Les routes qui relisent ou écrivent le compte ou sa session après le contrôle de leur jeton, et
ce que chacune rend quand la suppression du compte gagne la course : son statut, son code de refus,
son défi `WWW-Authenticate`.

Le rafraîchissement, le choix du pseudo, la lecture de l'avertissement, la création d'une partie, le
rejoint et le départ rendent le refus de la requête suivante, `401 session_inconnue`. La connexion
crée un compte neuf, comme après une suppression achevée. La déconnexion rend 204, toujours (ADR
`backend-09`, décision 4). Les deux suppressions rendent 204 : le compte qu'elles devaient supprimer
n'est plus. Un lot de positions attend la partie, pas le compte : il n'y trouve plus son joueur."""

SANS_RELECTURE = {
    ("POST", "/v1/auth/nonce"),
    ("GET", "/v1/compte"),
    ("GET", "/v1/compte/pseudo/disponibilite"),
    ("GET", "/v1/map-token"),
    ("GET", "/v1/partie"),
    ("GET", "/v1/invitation"),
    ("GET", "/v1/partie/{game_id}/etat"),
    ("GET", "/v1/partie/{game_id}/flux"),
    ("GET", "/v1/partie/{game_id}/resultat"),
    ("PUT", "/v1/partie/{game_id}/resultat/vu"),
}
"""Les routes qui ne relisent ni n'écrivent le compte ou sa session après le contrôle du jeton : le
nonce n'en contrôle aucun, `GET /v1/compte` rend ce que la dépendance a lu, la disponibilité ne
lit que `pseudo_claim`, le jeton Mapbox ne lit que la mémoire de l'api, et les deux lectures de la
partie ne lisent que `game` et `player_game`. Aucune course à perdre. L'état et le flux relisent les
pseudos, mais dans un instantané, sans verrou : d'avant la suppression, ou d'après, et ils rendent
alors `403 non_participant` ; un flux déjà admis finit au départ de son joueur. Les deux routes du
résultat ne touchent que la participation et l'instantané de fin, qui survivent au compte."""


async def _pendant_une_suppression(
    app: FastAPI, ouverte: OpenedSession, requete: Callable[[], Awaitable[Response]]
) -> Response:
    """La requête, pendant que la suppression du compte de cette session tient son verrou : elle
    l'attend, puis la suppression commet."""

    async def supprimer(session: AsyncSession) -> None:
        await delete_account(session, ouverte.account_id, app.state.clock())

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
    await creer_partie(app, ouverte)

    reponse = await _pendant_une_suppression(
        app, ouverte, lambda: requete(client, settings, ouverte, forge)
    )

    code_rendu = reponse.json()["detail"]["code"] if reponse.is_error else None
    assert (reponse.status_code, code_rendu, reponse.headers.get("WWW-Authenticate")) == (
        statut,
        code,
        defi,
    )
    assert await lignes_de(app, PositionBatch) == []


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
