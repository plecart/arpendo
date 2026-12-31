"""La route de l'état (#227, décisions 1, 3, 4, 10 et 11) : son contrat, ses refus, son débit, et
sa mesure sur une partie de 100 000 tuiles. La liste des nouvelles (#252, décision 8) a les mêmes
refus et le même débit : ils s'éprouvent ici pour les deux.

Ce que l'état contient est éprouvé par `test_lecture_de_l_etat.py`, la liste par
`test_activite.py`."""

import gzip
import threading
import time
import uuid
from collections.abc import Awaitable, Callable
from datetime import datetime
from typing import Any

import pytest
from conftest import (
    Horloge,
    HorlogeUtc,
    Inscrire,
    Ouvrir,
    apres_la_requete,
    autorisation,
    creer_partie,
    fabrique_de,
    faire_partir,
    refus,
    remplir_partie,
)
from fastapi import FastAPI
from flux import annonces_entendues
from httpx import AsyncClient, Response
from lots import REPUBLIQUE, TEMPLE, hexa, marcher, participation, s, semer, voisines, z
from sqlalchemy import event, select, text, update

from arpendo_api.core.fixed_window import FixedWindowCounter
from arpendo_api.core.settings import Settings
from arpendo_api.domains.compte.sessions import OpenedSession
from arpendo_api.domains.partie.models import Game, PlayerGame
from arpendo_api.domains.partie.participation import ActiveGame
from arpendo_api.domains.territoire.grid import cell_to_hex

Lire = Callable[..., Awaitable[Response]]
"""Lit l'état d'une partie — celle de `moi` — au nom de `moi`, sauf à nommer l'une ou l'autre, ou
l'autre lecture."""

DES_DEUX_LECTURES = pytest.mark.parametrize("lecture", ["etat", "activite"])


@pytest.fixture
def lecture() -> str:
    """Ce que `lire` demande, sauf à `DES_DEUX_LECTURES`."""
    return "etat"


@pytest.fixture
def lire(
    client: AsyncClient, settings: Settings, moi: OpenedSession, commune: ActiveGame, lecture: str
) -> Lire:
    async def lire_un(
        joueur: OpenedSession = moi,
        partie: object = commune.id,
        encodage: str = "gzip",
        lecture: str = lecture,
    ) -> Response:
        en_tetes = {**autorisation(settings, joueur), "Accept-Encoding": encodage}
        return await client.get(f"/v1/partie/{partie}/{lecture}", headers=en_tetes)

    return lire_un


# ─── Le contrat ───────────────────────────────────────────────────────────────


async def test_l_etat_rend_le_curseur_l_heure_du_serveur_et_les_joueurs(
    app: FastAPI,
    lire: Lire,
    moi: OpenedSession,
    alice: OpenedSession,
    maintenant: datetime,
    horloge_utc: HorlogeUtc,
) -> None:
    # Prises dans l'ordre inverse de leurs index : le corps les rend triées.
    await marcher(app, moi, maintenant, TEMPLE, REPUBLIQUE)
    horloge_utc.instant += s(7)

    reponse = await lire()

    assert (reponse.status_code, reponse.headers["Content-Type"]) == (200, "application/json")
    async with fabrique_de(app)() as session:
        curseur = await session.scalar(text("SELECT max(seq) FROM capture_event"))
    assert reponse.json() == {
        "curseur": str(curseur),
        "heure_serveur": z(maintenant + s(7)),
        "joueurs": [
            {
                "player_game_id": str(await participation(app, moi)),
                "pseudo": moi.pseudo,
                "color_id": 1,
                "pattern_id": "plein",
                "tuiles": 2,
                "score": 200,
                "derniere_capture": {"cell": hexa(REPUBLIQUE), "captured_at": z(maintenant)},
                "cells": [hexa(REPUBLIQUE), hexa(TEMPLE)],
            },
            {
                "player_game_id": str(await participation(app, alice)),
                "pseudo": alice.pseudo,
                "color_id": 2,
                "pattern_id": "plein",
                "tuiles": 0,
                "score": 0,
                "derniere_capture": None,
                "cells": [],
            },
        ],
    }


def _cles(corps: object) -> set[str]:
    """Toutes les clés d'un corps JSON, à toute profondeur."""
    if isinstance(corps, dict):
        return set(corps).union(*map(_cles, corps.values()))
    return set().union(*map(_cles, corps)) if isinstance(corps, list) else set()


async def test_aucune_position_ni_heure_de_tuile_ne_sort(
    app: FastAPI, lire: Lire, moi: OpenedSession, alice: OpenedSession, maintenant: datetime
) -> None:
    """La liste est fermée : une clé de plus rougit. Une seule heure par joueur, celle de sa
    dernière capture (décision 10)."""
    await marcher(app, moi, maintenant, REPUBLIQUE, TEMPLE)

    reponse = await lire(alice)

    assert _cles(reponse.json()) == {
        "curseur",
        "heure_serveur",
        "joueurs",
        "player_game_id",
        "pseudo",
        "color_id",
        "pattern_id",
        "tuiles",
        "score",
        "derniere_capture",
        "cell",
        "captured_at",
        "cells",
    }
    assert reponse.text.count("captured_at") == 1


@pytest.mark.parametrize(
    ("encodage", "attendu"), [("gzip, deflate", "gzip"), ("identity", None), ("br", None)]
)
async def test_l_etat_n_est_compresse_que_pour_un_client_qui_l_accepte(
    lire: Lire, encodage: str, attendu: str | None
) -> None:
    reponse = await lire(encodage=encodage)

    assert reponse.headers.get("Content-Encoding") == attendu
    assert reponse.headers["Vary"] == "Accept-Encoding"
    assert len(reponse.json()["joueurs"]) == 1


async def test_la_mise_en_forme_ne_tient_ni_la_boucle_ni_une_connexion(
    app: FastAPI, lire: Lire, monkeypatch: pytest.MonkeyPatch
) -> None:
    vus: list[tuple[int, bool]] = []
    compresser = gzip.compress

    def espionne(*args: Any, **options: Any) -> bytes:
        sur_la_boucle = threading.current_thread() is threading.main_thread()
        vus.append((app.state.engine.pool.checkedout(), sur_la_boucle))
        return compresser(*args, **options)

    monkeypatch.setattr(gzip, "compress", espionne)
    await annonces_entendues(app)

    assert (await lire()).status_code == 200
    assert vus == [(1, False)], "la seule connexion prise est celle de l'écoute"


# ─── Les refus ────────────────────────────────────────────────────────────────


@DES_DEUX_LECTURES
async def test_une_lecture_sans_jeton_rend_401(
    client: AsyncClient, commune: ActiveGame, lecture: str
) -> None:
    reponse = await client.get(f"/v1/partie/{commune.id}/{lecture}")

    assert (reponse.status_code, reponse.json()) == (401, refus("jeton_invalide"))


@DES_DEUX_LECTURES
async def test_un_compte_sans_pseudo_rend_403(lire: Lire, ouvrir: Ouvrir) -> None:
    reponse = await lire(await ouvrir())

    assert (reponse.status_code, reponse.json()) == (403, refus("pseudo_requis"))


@DES_DEUX_LECTURES
async def test_qui_n_est_pas_dans_la_partie_rend_403_meme_finie(
    app: FastAPI,
    lire: Lire,
    inscrire: Inscrire,
    moi: OpenedSession,
    alice: OpenedSession,
    commune: ActiveGame,
    horloge_utc: HorlogeUtc,
) -> None:
    """Jamais entré, joueur d'une autre partie, partie inconnue, ou parti : le même refus."""
    voisin = await inscrire()
    await creer_partie(app, voisin)
    await faire_partir(app, alice, commune)

    async def reponses() -> list[Response]:
        inconnue = await lire(moi, uuid.uuid4())
        return [await lire(await inscrire()), await lire(voisin), await lire(alice), inconnue]

    en_cours = await reponses()
    horloge_utc.instant = commune.ends_at
    finie = await reponses()

    assert [(r.status_code, r.json()) for r in en_cours + finie] == [
        (403, refus("non_participant"))
    ] * 8


@DES_DEUX_LECTURES
@pytest.mark.parametrize("fin", ["terme", "close"])
async def test_une_partie_finie_rend_409_a_ses_joueurs(
    app: FastAPI, lire: Lire, commune: ActiveGame, horloge_utc: HorlogeUtc, fin: str
) -> None:
    if fin == "terme":
        horloge_utc.instant = commune.ends_at
    else:
        async with fabrique_de(app).begin() as session:
            await session.execute(update(Game).values(status="ended_by_timer"))

    reponse = await lire()

    assert (reponse.status_code, reponse.json()) == (409, refus("partie_terminee"))


@DES_DEUX_LECTURES
async def test_un_identifiant_de_partie_mal_forme_rend_422(lire: Lire) -> None:
    reponse = await lire(partie="pas-un-uuid")

    assert (reponse.status_code, reponse.json()) == (422, refus("requete_invalide"))


@DES_DEUX_LECTURES
@pytest.mark.parametrize(
    ("rang", "table", "statut"), [(1, "auth_session", 403), (2, "player_game", 200)]
)
async def test_le_refus_et_la_lecture_se_font_au_meme_moment(
    app: FastAPI,
    lire: Lire,
    moi: OpenedSession,
    commune: ActiveGame,
    rang: int,
    table: str,
    statut: int,
    lecture: str,
) -> None:
    """Le joueur part après l'authentification : refusé. Après la lecture de sa participation :
    ce qu'il reçoit est encore d'avant son départ."""
    with apres_la_requete(app, rang, lambda: faire_partir(app, moi, commune)) as vues:
        reponse = await lire()

    assert table in vues[rang - 1], "témoin : le rang n'est pas celui de cette lecture"
    assert reponse.status_code == statut
    if statut == 200 and lecture == "etat":
        assert [joueur["pseudo"] for joueur in reponse.json()["joueurs"]] == [moi.pseudo]
    elif statut == 200:
        assert reponse.json()["entrees"] == []


@DES_DEUX_LECTURES
async def test_la_trente_et_unieme_lecture_de_la_minute_rend_429_avec_son_delai(
    app: FastAPI, lire: Lire, alice: OpenedSession, lecture: str
) -> None:
    """L'état et l'activité se comptent à part : l'une épuisée, l'autre se lit encore."""
    horloge = Horloge()
    app.state.rate_counter = FixedWindowCounter(clock=horloge)

    statuts = [(await lire()).status_code for _ in range(30)]
    horloge.instant = 20.0
    en_trop = await lire()

    assert statuts == [200] * 30
    assert (en_trop.status_code, en_trop.json()) == (429, refus("trop_de_requetes"))
    assert en_trop.headers["Retry-After"] == "40"
    autre = "etat" if lecture == "activite" else "activite"
    assert (await lire(lecture=autre)).status_code == 200
    assert (await lire(alice)).status_code == 200
    horloge.instant = 60.0
    assert (await lire()).status_code == 200


@DES_DEUX_LECTURES
async def test_une_lecture_refusee_compte_dans_le_debit(
    app: FastAPI, lire: Lire, inscrire: Inscrire
) -> None:
    app.state.rate_counter = FixedWindowCounter(clock=Horloge())
    etranger = await inscrire()

    statuts = [(await lire(etranger)).status_code for _ in range(31)]

    assert statuts == [403] * 30 + [429]


# ─── La mesure ────────────────────────────────────────────────────────────────

BEAUCOUP = 100_000


async def test_l_etat_d_une_partie_de_100_000_tuiles_se_mesure(
    app: FastAPI,
    lire: Lire,
    inscrire: Inscrire,
    commune: ActiveGame,
    maintenant: datetime,
    capsys: pytest.CaptureFixture[str],
) -> None:
    """Dix joueurs, des tuiles voisines, en anneaux. Le temps s'affiche, il ne s'asserte pas : ce
    qui se tient, c'est qu'aucune requête ne lit le journal en entier, et que la dernière capture
    passe par son index."""
    await remplir_partie(app, inscrire, commune.code, range(2, 11))
    async with fabrique_de(app)() as session:
        joueurs = list(await session.scalars(select(PlayerGame.id).order_by(PlayerGame.color_id)))
    cells, plans = voisines(BEAUCOUP), list[str]()
    await semer(app, commune.id, joueurs, cells, maintenant)
    async with fabrique_de(app).begin() as session:
        # Sans statistiques, le planificateur prendrait l'index même pour l'égalité.
        await session.execute(text("ANALYZE capture_event"))

    def expliquer(connexion: Any, _: Any, sql: str, valeurs: Any, *__: Any) -> None:
        plan = connexion.connection.dbapi_connection.run_async(
            lambda pilote: pilote.fetch(f"EXPLAIN {sql}", *valeurs)
        )
        plans.extend(ligne for (ligne,) in plan)

    async def chronometrer(encodage: str) -> tuple[Response, int, float]:
        debut = time.perf_counter()
        reponse = await lire(encodage=encodage)
        duree = (time.perf_counter() - debut) * 1000
        return reponse, int(reponse.headers["Content-Length"]), duree

    event.listen(app.state.engine.sync_engine, "after_cursor_execute", expliquer)
    await lire()
    event.remove(app.state.engine.sync_engine, "after_cursor_execute", expliquer)
    _, compresse, duree_compresse = await chronometrer("gzip")
    reponse, brut, duree_brut = await chronometrer("identity")

    rendus = reponse.json()["joueurs"]
    assert sorted(cell for joueur in rendus for cell in joueur["cells"]) == sorted(
        map(cell_to_hex, cells)
    )
    assert [joueur["tuiles"] for joueur in rendus] == [BEAUCOUP // 10] * 10
    assert compresse < brut
    assert any("capture_event_player_seq" in ligne for ligne in plans)
    assert [ligne for ligne in plans if "Seq Scan on capture_event" in ligne] == []
    with capsys.disabled():
        print(
            f"\nÉtat de {BEAUCOUP} tuiles : {brut} octets en {duree_brut:.0f} ms, "
            f"{compresse} compressés en {duree_compresse:.0f} ms"
        )
