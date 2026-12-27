"""Appliquer un lot de positions à une partie (décisions 2 à 9 et 13 de #226 ; ADR `backend-03`,
« Décision », points 3 et 4) : ce qu'il écrit, ce qu'il rend, ses refus, son plafond et ses courses.

Les règles elles-mêmes sont éprouvées par leur table (`test_regles_de_capture.py`) ; ici, qu'un lot
les reçoit avec le bon état et en garde tout le résultat.
"""

import json
import uuid
from collections.abc import Awaitable, Callable
from datetime import datetime, timedelta
from typing import Any

import pytest
import sentry_sdk
from conftest import (
    HorlogeUtc,
    Inscrire,
    Lignes,
    creer_partie,
    en_concurrence,
    fabrique_de,
    rejoindre_partie,
)
from fastapi import FastAPI
from sqlalchemy import event, func, select, update
from sqlalchemy.ext.asyncio import AsyncSession
from sqlalchemy.orm import DeclarativeBase

from arpendo_api.core.logs import configure_logging
from arpendo_api.core.redaction import REDACTED
from arpendo_api.core.sentry import ALERT
from arpendo_api.domains.compte.sessions import OpenedSession
from arpendo_api.domains.partie.models import MAX_CAPTURES, Game, PlayerGame
from arpendo_api.domains.territoire.grid import cell_at, cell_to_hex, parent_cells
from arpendo_api.domains.territoire.models import CaptureEvent, PositionBatch, StealLock, Tile
from arpendo_api.domains.territoire.positions import (
    AppliedBatch,
    Batch,
    NoActiveGame,
    Point,
    alert_many_captures,
    apply_batch,
)

MARGE = 30.0

Lieu = tuple[float, float]

REPUBLIQUE: Lieu = (48.86745, 2.3635)
TEMPLE: Lieu = (48.8648, 2.3607)
PORTE_SAINT_MARTIN: Lieu = (48.8665, 2.3553)
"""Trois tuiles à plus de 350 m l'une de l'autre, celles de `regles-de-capture.json`."""


def s(secondes: float) -> timedelta:
    return timedelta(seconds=secondes)


def hexa(lieu: Lieu) -> str:
    return cell_to_hex(cell_at(*lieu))


def point(heure: datetime, lieu: Lieu, marge: float = 10.0, simulee: bool = False) -> Point:
    return Point(heure, *lieu, accuracy=marge, is_mock=simulee)


def lot(envoi: datetime, *points: Point, id: uuid.UUID | None = None) -> Batch:
    return Batch(id or uuid.uuid4(), envoi, points)


async def appliquer(
    app: FastAPI, joueur: OpenedSession, recu: Batch, arrivee: datetime | None = None
) -> AppliedBatch:
    """Applique le lot et commet ; sans latence, sauf à dater son arrivée."""
    async with fabrique_de(app)() as session:
        rendu = await apply_batch(session, joueur.account_id, recu, arrivee or recu.sent_at, MARGE)
        await session.commit()
    return rendu


async def marcher(
    app: FastAPI, joueur: OpenedSession, heure: datetime, *lieux: Lieu
) -> dict[str, Any]:
    """Un lot d'une position par lieu, toutes à cette heure, envoyé et reçu aussitôt."""
    rendu = await appliquer(app, joueur, lot(heure, *(point(heure, lieu) for lieu in lieux)))
    return rendu.outcome


def prises(reponse: dict[str, Any]) -> list[str]:
    return [capture["cell"] for capture in reponse["captures"]]


async def lignes_de(app: FastAPI, modele: type[DeclarativeBase]) -> list[dict[str, Any]]:
    """Les lignes d'une table, dans l'ordre de sa clé primaire."""
    table = modele.__table__
    async with fabrique_de(app)() as session:
        lues = await session.execute(select(table).order_by(*table.primary_key))
        return [dict(ligne) for ligne in lues.mappings()]


async def base(app: FastAPI) -> dict[str, list[dict[str, Any]]]:
    """Tout ce qu'un lot peut écrire."""
    modeles = (Game, PlayerGame, Tile, CaptureEvent, StealLock, PositionBatch)
    return {modele.__tablename__: await lignes_de(app, modele) for modele in modeles}


async def participation(app: FastAPI, joueur: OpenedSession) -> uuid.UUID:
    async with fabrique_de(app)() as session:
        lue = await session.scalars(
            select(PlayerGame.id).where(PlayerGame.account_id == joueur.account_id)
        )
        return lue.one()


async def compter(app: FastAPI, captures: int) -> None:
    """Pose le compte de captures de la partie, la seule du test."""
    async with fabrique_de(app)() as session:
        await session.execute(update(Game).values(capture_count=captures))
        await session.commit()


async def faire_partir(session: AsyncSession, joueur: OpenedSession) -> None:
    """Le départ définitif réduit à ce qu'un lot en lit : le verrou de la partie, puis le statut."""
    du_joueur = PlayerGame.account_id == joueur.account_id
    partie = select(PlayerGame.game_id).where(du_joueur).scalar_subquery()
    await session.execute(select(Game.id).where(Game.id == partie).with_for_update())
    await session.execute(
        update(PlayerGame).where(du_joueur).values(status="left", left_at=func.now())
    )


@pytest.fixture
async def moi(app: FastAPI, inscrire: Inscrire, horloge_utc: HorlogeUtc) -> OpenedSession:
    """Un joueur entré dans sa partie il y a une heure, sans position reçue."""
    joueur = await inscrire()
    await creer_partie(app, joueur)
    horloge_utc.instant += timedelta(hours=1)
    return joueur


@pytest.fixture
def maintenant(moi: OpenedSession, horloge_utc: HorlogeUtc) -> datetime:
    return horloge_utc.instant


@pytest.fixture
async def alice(app: FastAPI, inscrire: Inscrire, moi: OpenedSession) -> OpenedSession:
    """Une joueuse entrée à l'instant dans la partie de `moi`."""
    joueuse = await inscrire()
    async with fabrique_de(app)() as session:
        code = await session.scalar(
            select(Game.code)
            .join(PlayerGame, PlayerGame.game_id == Game.id)
            .where(PlayerGame.account_id == moi.account_id)
        )
    assert code is not None
    await rejoindre_partie(app, joueuse, code, 2)
    return joueuse


# ─── Ce qu'un lot écrit et rend ───────────────────────────────────────────────


async def test_un_lot_prend_sa_tuile_et_s_ecrit_dans_toutes_les_tables(
    app: FastAPI, moi: OpenedSession, maintenant: datetime
) -> None:
    joueur, arrivee = await participation(app, moi), maintenant + s(1)
    envoye = lot(
        maintenant,
        point(maintenant - s(5), REPUBLIQUE),
        point(maintenant - s(3), TEMPLE, marge=MARGE + 1),
    )

    rendu = await appliquer(app, moi, envoye, arrivee)

    prise = maintenant - s(4)
    assert rendu.outcome == {
        "captures": [{"cell": hexa(REPUBLIQUE), "captured_at": prise.isoformat()}],
        "trop_rapide": False,
        "tuiles": 1,
        "score": 100,
    }
    ecrit = await base(app)
    (partie,), (moi_apres,), (capture,) = (
        ecrit[table] for table in ("game", "player_game", "capture_event")
    )
    cell = cell_at(*REPUBLIQUE)
    assert partie["capture_count"] == 1
    assert moi_apres["last_batch_at"] == arrivee
    assert capture == {
        "seq": capture["seq"],
        "game_id": partie["id"],
        "cell": cell,
        "player_game_id": joueur,
        "victim_player_game_id": None,
        "captured_at": prise,
        "batch_id": envoye.id,
    }
    parente_7, parente_5 = parent_cells(cell)
    assert ecrit["tile"] == [
        {
            "game_id": partie["id"],
            "cell": cell,
            "parent_cell_7": parente_7,
            "parent_cell_5": parente_5,
            "owner_player_game_id": joueur,
            "seq": capture["seq"],
        }
    ]
    assert ecrit["steal_lock"] == []
    assert ecrit["position_batch"] == [
        {
            "player_game_id": joueur,
            "id": envoye.id,
            "sent_at": maintenant,
            "received_at": arrivee,
            "accepted_until": prise,
            "points": [
                {
                    "recorded_at": (maintenant - s(5)).isoformat(),
                    "latitude": REPUBLIQUE[0],
                    "longitude": REPUBLIQUE[1],
                    "accuracy": 10.0,
                    "is_mock": False,
                    "accepted": True,
                },
                {
                    "recorded_at": (maintenant - s(3)).isoformat(),
                    "latitude": TEMPLE[0],
                    "longitude": TEMPLE[1],
                    "accuracy": 31.0,
                    "is_mock": False,
                    "accepted": False,
                },
            ],
            "outcome": rendu.outcome,
        }
    ]


async def test_un_vol_change_la_tuile_de_main_et_pose_le_verrou_de_vol(
    app: FastAPI, moi: OpenedSession, alice: OpenedSession, maintenant: datetime
) -> None:
    voleur, victime = await participation(app, moi), await participation(app, alice)
    await marcher(app, alice, maintenant, REPUBLIQUE, TEMPLE)

    premier = await marcher(app, moi, maintenant + s(10), REPUBLIQUE)
    sous_verrou = await marcher(app, moi, maintenant + s(300), TEMPLE)
    verrou_fini = await marcher(app, moi, maintenant + s(310), TEMPLE)

    assert [prises(r) for r in (premier, sous_verrou, verrou_fini)] == [
        [hexa(REPUBLIQUE)],
        [],
        [hexa(TEMPLE)],
    ]
    assert {t["owner_player_game_id"] for t in await lignes_de(app, Tile)} == {voleur}
    assert [c["victim_player_game_id"] for c in await lignes_de(app, CaptureEvent)] == [
        None,
        None,
        victime,
        victime,
    ]
    assert await lignes_de(app, StealLock) == [
        {
            "thief_player_game_id": voleur,
            "victim_player_game_id": victime,
            "last_steal_at": maintenant + s(310),
        }
    ]


async def test_les_tuiles_et_le_score_sont_ceux_du_joueur_apres_le_lot(
    app: FastAPI, moi: OpenedSession, alice: OpenedSession, maintenant: datetime
) -> None:
    await marcher(app, moi, maintenant, REPUBLIQUE, TEMPLE)
    volee = await marcher(app, alice, maintenant + s(60), REPUBLIQUE)
    reste = await marcher(app, moi, maintenant + s(120), TEMPLE)

    assert (volee["tuiles"], volee["score"]) == (1, 100)
    assert (prises(reste), reste["tuiles"], reste["score"]) == ([], 1, 100)


async def test_un_lot_ne_voit_ni_les_tuiles_ni_les_joueurs_d_une_autre_partie(
    app: FastAPI, moi: OpenedSession, inscrire: Inscrire, maintenant: datetime
) -> None:
    voisin = await inscrire()
    await creer_partie(app, voisin)
    await marcher(app, voisin, maintenant, REPUBLIQUE)

    reponse = await marcher(app, moi, maintenant + s(1), REPUBLIQUE)

    assert prises(reponse) == [hexa(REPUBLIQUE)]
    assert [c["victim_player_game_id"] for c in await lignes_de(app, CaptureEvent)] == [None, None]


async def test_un_lot_de_300_positions_numerote_ses_captures_dans_l_ordre_du_rejeu(
    app: FastAPI, moi: OpenedSession, maintenant: datetime
) -> None:
    """300 tuiles en moins de 30 s, où il n'y a pas encore de vitesse, envoyées à rebours."""
    trajet = [point(maintenant - s(29) + s(n * 0.09), (48.0 + n * 0.005, 2.0)) for n in range(300)]
    attendues = [cell_at(p.latitude, p.longitude) for p in trajet]
    assert len(set(attendues)) == 300, "témoin : une tuile par position"

    rendu = await appliquer(app, moi, lot(maintenant, *reversed(trajet)))

    assert prises(rendu.outcome) == [cell_to_hex(cell) for cell in attendues]
    journal = await lignes_de(app, CaptureEvent)
    assert [capture["cell"] for capture in journal] == attendues
    assert {t["cell"]: t["seq"] for t in await lignes_de(app, Tile)} == {
        capture["cell"]: capture["seq"] for capture in journal
    }
    assert rendu.outcome["tuiles"] == 300


async def test_les_captures_d_un_lot_s_inserent_en_une_instruction_victimes_ou_non(
    app: FastAPI, moi: OpenedSession, alice: OpenedSession, maintenant: datetime
) -> None:
    """Sous le verrou de la partie, une instruction par capture ferait attendre les autres."""
    await marcher(app, alice, maintenant, TEMPLE)
    insertions: list[str] = []

    def noter(_: object, __: object, instruction: str, *___: object) -> None:
        if instruction.startswith("INSERT INTO capture_event"):
            insertions.append(instruction)

    event.listen(app.state.engine.sync_engine, "before_cursor_execute", noter)
    pris = await marcher(app, moi, maintenant + s(1), REPUBLIQUE, TEMPLE, PORTE_SAINT_MARTIN)

    assert len(pris["captures"]) == 3
    assert len(insertions) == 1


# ─── Quelles positions comptent ───────────────────────────────────────────────


async def test_la_premiere_position_apres_l_entree_capture_celles_d_avant_non(
    app: FastAPI, inscrire: Inscrire, horloge_utc: HorlogeUtc
) -> None:
    entree, joueur = horloge_utc.instant, await inscrire()
    await creer_partie(app, joueur)

    avant = await appliquer(
        app, joueur, lot(entree + s(1), point(entree - s(1), REPUBLIQUE)), entree + s(1)
    )
    apres = await appliquer(
        app, joueur, lot(entree + s(2), point(entree + s(1), REPUBLIQUE)), entree + s(2)
    )

    assert (prises(avant.outcome), prises(apres.outcome)) == ([], [hexa(REPUBLIQUE)])


@pytest.mark.parametrize(("age", "prend"), [(315, True), (316, False), (-2, True), (-3, False)])
async def test_une_position_hors_de_la_fenetre_hors_ligne_ne_capture_rien(
    app: FastAPI, moi: OpenedSession, maintenant: datetime, age: int, prend: bool
) -> None:
    reponse = await appliquer(app, moi, lot(maintenant, point(maintenant - s(age), REPUBLIQUE)))

    assert bool(reponse.outcome["captures"]) is prend
    (garde,) = await lignes_de(app, PositionBatch)
    assert (garde["accepted_until"] is not None) is prend


@pytest.mark.parametrize("decalage", [timedelta(hours=1), timedelta(hours=-1)])
async def test_un_telephone_decale_d_une_heure_fait_les_memes_captures(
    app: FastAPI, moi: OpenedSession, maintenant: datetime, decalage: timedelta
) -> None:
    telephone = maintenant + decalage

    rendu = await appliquer(
        app, moi, lot(telephone, point(telephone - s(7), REPUBLIQUE)), maintenant
    )

    assert rendu.outcome["captures"] == [
        {"cell": hexa(REPUBLIQUE), "captured_at": (maintenant - s(7)).isoformat()}
    ]


async def test_un_lot_perdu_puis_reessaye_date_ses_positions_a_leur_vraie_heure(
    app: FastAPI, moi: OpenedSession, maintenant: datetime
) -> None:
    """Le lot de 10 h 00 ne parvient pas ; celui de 10 h 03 garde son identifiant et refait son
    `sent_at`."""
    premier = lot(maintenant, point(maintenant - s(10), REPUBLIQUE))
    reessai = premier._replace(sent_at=maintenant + s(180))

    rendu = await appliquer(app, moi, reessai, maintenant + s(181))

    assert rendu.outcome["captures"] == [
        {"cell": hexa(REPUBLIQUE), "captured_at": (maintenant - s(9)).isoformat()}
    ]


# ─── La vitesse d'un lot à l'autre ────────────────────────────────────────────


async def test_la_vitesse_se_mesure_depuis_un_lot_precedent(
    app: FastAPI, moi: OpenedSession, maintenant: datetime
) -> None:
    """Entre les deux, un lot sans position acceptée : son `accepted_until` est nul."""
    await marcher(app, moi, maintenant, REPUBLIQUE)
    simule = lot(maintenant + s(20), point(maintenant + s(20), TEMPLE, simulee=True))
    await appliquer(app, moi, simule)

    trop_vite = await marcher(app, moi, maintenant + s(40), TEMPLE)

    assert (prises(trop_vite), trop_vite["trop_rapide"]) == ([], True)


async def test_la_vitesse_se_mesure_depuis_un_lot_precedent_dont_une_position_est_ecartee(
    app: FastAPI, moi: OpenedSession, maintenant: datetime
) -> None:
    """La position simulée au Temple, plus récente, n'est pas l'ancre."""
    simulee = point(maintenant + s(5), TEMPLE, simulee=True)
    await appliquer(app, moi, lot(maintenant + s(5), point(maintenant, REPUBLIQUE), simulee))

    trop_vite = await marcher(app, moi, maintenant + s(40), TEMPLE)

    assert (prises(trop_vite), trop_vite["trop_rapide"]) == ([], True)


async def test_la_vitesse_ne_se_mesure_pas_depuis_un_lot_trop_recent(
    app: FastAPI, moi: OpenedSession, maintenant: datetime
) -> None:
    """Le lot de 20 s n'a pas l'ancre de la position de 45 s ; celui de 0 s, si."""
    await marcher(app, moi, maintenant, REPUBLIQUE)
    await marcher(app, moi, maintenant + s(20), REPUBLIQUE)

    trop_vite = await marcher(app, moi, maintenant + s(45), TEMPLE)

    assert (prises(trop_vite), trop_vite["trop_rapide"]) == ([], True)


async def test_chaque_position_du_lot_a_son_ancre_dans_les_lots_precedents(
    app: FastAPI, moi: OpenedSession, maintenant: datetime
) -> None:
    """La position de 70 s se mesure depuis celle de 40 s, au Temple, et non depuis l'ancre de la
    première du lot : à l'arrêt, elle capture."""
    await marcher(app, moi, maintenant, REPUBLIQUE)
    await marcher(app, moi, maintenant + s(40), TEMPLE)

    rendu = await appliquer(
        app,
        moi,
        lot(
            maintenant + s(70),
            point(maintenant + s(41), REPUBLIQUE),
            point(maintenant + s(70), TEMPLE),
        ),
    )

    assert prises(rendu.outcome) == [hexa(TEMPLE)]


async def test_un_lot_precedent_envoye_en_desordre_se_relit_dans_l_ordre(
    app: FastAPI, moi: OpenedSession, maintenant: datetime
) -> None:
    """L'ancre de 41 s est la position de 10 s, au Temple, bien que rangée la première : à 155 m en
    31 s, le joueur marche. Depuis la République, il irait trop vite."""
    au_sud_du_temple = (48.8634, 2.3607)
    desordre = (point(maintenant + s(10), TEMPLE), point(maintenant, REPUBLIQUE))
    await appliquer(app, moi, lot(maintenant + s(10), *desordre))

    rendu = await marcher(app, moi, maintenant + s(41), au_sud_du_temple)

    assert prises(rendu) == [hexa(au_sud_du_temple)]


async def test_une_position_d_avant_la_derniere_acceptee_du_lot_precedent_est_ecartee(
    app: FastAPI, moi: OpenedSession, maintenant: datetime
) -> None:
    await marcher(app, moi, maintenant, REPUBLIQUE)

    rendu = await appliquer(app, moi, lot(maintenant + s(5), point(maintenant - s(1), TEMPLE)))

    assert prises(rendu.outcome) == []


async def test_les_lots_d_avant_l_ancre_ne_se_lisent_pas(
    app: FastAPI, moi: OpenedSession, maintenant: datetime
) -> None:
    """Témoin : le plus ancien n'a plus de position lisible ; le relire lèverait."""
    await marcher(app, moi, maintenant, REPUBLIQUE)
    await marcher(app, moi, maintenant + s(40), REPUBLIQUE)
    async with fabrique_de(app)() as session:
        premier = PositionBatch.received_at == maintenant
        await session.execute(update(PositionBatch).where(premier).values(points=[{}]))
        await session.commit()

    suivant = await marcher(app, moi, maintenant + s(80), REPUBLIQUE)
    assert suivant["tuiles"] == 1

    with pytest.raises(KeyError):
        await marcher(app, moi, maintenant + s(40), REPUBLIQUE)


# ─── Le lot en retard, le joueur parti ────────────────────────────────────────


async def test_un_lot_en_retard_ne_reprend_pas_une_tuile_au_joueur_passe_apres(
    app: FastAPI, moi: OpenedSession, alice: OpenedSession, maintenant: datetime
) -> None:
    """Passé à 10 h 00, arrivé à 10 h 04 ; Alice est passée à 10 h 02. Le verrou de vol reste
    entier : la tuile suivante se vole aussitôt."""
    await marcher(app, alice, maintenant + s(100), TEMPLE)
    await marcher(app, alice, maintenant + s(120), REPUBLIQUE)

    en_retard = await appliquer(app, moi, lot(maintenant + s(240), point(maintenant, REPUBLIQUE)))

    assert (prises(en_retard.outcome), en_retard.outcome["trop_rapide"]) == ([], False)
    assert await lignes_de(app, StealLock) == []
    assert prises(await marcher(app, moi, maintenant + s(241), TEMPLE)) == [hexa(TEMPLE)]


async def test_la_tuile_d_un_joueur_parti_se_prend_sans_verrou_ni_victime(
    app: FastAPI, moi: OpenedSession, alice: OpenedSession, maintenant: datetime
) -> None:
    await marcher(app, alice, maintenant, REPUBLIQUE, TEMPLE)
    await marcher(app, moi, maintenant + s(10), REPUBLIQUE)
    async with fabrique_de(app)() as session:
        await faire_partir(session, alice)
        await session.commit()

    prise = await marcher(app, moi, maintenant + s(150), TEMPLE)

    assert prises(prise) == [hexa(TEMPLE)]
    assert (await lignes_de(app, CaptureEvent))[-1]["victim_player_game_id"] is None
    (verrou,) = await lignes_de(app, StealLock)
    assert verrou["last_steal_at"] == maintenant + s(10)


# ─── L'idempotence ────────────────────────────────────────────────────────────


async def test_le_meme_lot_deux_fois_ne_compte_qu_une_fois_et_rend_la_meme_reponse(
    app: FastAPI, moi: OpenedSession, maintenant: datetime
) -> None:
    """Le réessai refait son `sent_at` et arrive plus tard, après un autre lot : rien ne se
    recalcule."""
    envoye = lot(maintenant, point(maintenant - s(1), TEMPLE), point(maintenant, REPUBLIQUE))
    premier = await appliquer(app, moi, envoye)
    await marcher(app, moi, maintenant + s(60), PORTE_SAINT_MARTIN)
    avant = await base(app)

    second = await appliquer(app, moi, envoye._replace(sent_at=maintenant + s(90)))

    assert json.dumps(second.outcome) == json.dumps(premier.outcome)
    assert len(premier.outcome["captures"]) == 2
    assert await base(app) == avant


async def test_le_meme_lot_deux_fois_en_meme_temps_ne_compte_qu_une_fois(
    app: FastAPI, moi: OpenedSession, maintenant: datetime
) -> None:
    envoye = lot(maintenant, point(maintenant, REPUBLIQUE))

    def envoyer(session: AsyncSession) -> Any:
        return apply_batch(session, moi.account_id, envoye, maintenant, MARGE)

    premier, second = await en_concurrence(app, envoyer, envoyer)

    assert json.dumps(second.outcome) == json.dumps(premier.outcome)
    assert prises(premier.outcome) == [hexa(REPUBLIQUE)]
    assert [len(await lignes_de(app, m)) for m in (CaptureEvent, PositionBatch)] == [1, 1]


async def test_le_meme_identifiant_venu_de_deux_joueurs_fait_deux_lots(
    app: FastAPI, moi: OpenedSession, alice: OpenedSession, maintenant: datetime
) -> None:
    identifiant = uuid.uuid4()

    for joueur, lieu in ((moi, REPUBLIQUE), (alice, TEMPLE)):
        rendu = await appliquer(
            app, joueur, lot(maintenant, point(maintenant, lieu), id=identifiant)
        )
        assert prises(rendu.outcome) == [hexa(lieu)]

    assert [garde["id"] for garde in await lignes_de(app, PositionBatch)] == [identifiant] * 2


# ─── Les refus ────────────────────────────────────────────────────────────────


async def refuser(app: FastAPI, joueur: OpenedSession, arrivee: datetime) -> None:
    """Le lot est refusé, et rien n'est écrit même si l'appelant commet."""
    avant = await base(app)
    async with fabrique_de(app)() as session:
        with pytest.raises(NoActiveGame):
            await apply_batch(
                session,
                joueur.account_id,
                lot(arrivee, point(arrivee, REPUBLIQUE)),
                arrivee,
                MARGE,
            )
        await session.commit()
    assert await base(app) == avant


async def test_un_lot_arrive_au_terme_de_la_partie_est_refuse(
    app: FastAPI, inscrire: Inscrire, horloge_utc: HorlogeUtc
) -> None:
    joueur = await inscrire()
    partie = await creer_partie(app, joueur, 1_800)

    await refuser(app, joueur, partie.ends_at)

    a_temps = await marcher(app, joueur, partie.ends_at - s(1), REPUBLIQUE)
    assert prises(a_temps) == [hexa(REPUBLIQUE)]


async def test_un_compte_sans_partie_est_refuse(
    app: FastAPI, inscrire: Inscrire, horloge_utc: HorlogeUtc
) -> None:
    await refuser(app, await inscrire(), horloge_utc.instant)


async def test_un_joueur_parti_est_refuse_meme_pour_un_lot_deja_recu(
    app: FastAPI, moi: OpenedSession, maintenant: datetime
) -> None:
    envoye = lot(maintenant, point(maintenant, REPUBLIQUE))
    await appliquer(app, moi, envoye)
    async with fabrique_de(app)() as session:
        await faire_partir(session, moi)
        await session.commit()

    await refuser(app, moi, maintenant)
    with pytest.raises(NoActiveGame):
        await appliquer(app, moi, envoye)


async def _clore(session: AsyncSession, joueur: OpenedSession) -> None:
    await session.execute(update(Game).values(status="ended_by_timer"))


@pytest.mark.parametrize("fin", [_clore, faire_partir], ids=["partie-close", "joueur-parti"])
async def test_ce_qui_finit_pendant_l_attente_du_verrou_refuse_le_lot(
    app: FastAPI,
    moi: OpenedSession,
    alice: OpenedSession,
    maintenant: datetime,
    fin: Callable[[AsyncSession, OpenedSession], Awaitable[None]],
) -> None:
    async def finir(session: AsyncSession) -> None:
        await fin(session, moi)

    async def envoyer(session: AsyncSession) -> AppliedBatch:
        envoye = lot(maintenant, point(maintenant, REPUBLIQUE))
        return await apply_batch(session, moi.account_id, envoye, maintenant, MARGE)

    with pytest.raises(NoActiveGame):
        await en_concurrence(app, finir, envoyer)

    ecrit = await base(app)
    assert [ecrit[t] for t in ("tile", "capture_event", "position_batch")] == [[], [], []]


# ─── Deux joueurs en même temps ───────────────────────────────────────────────


async def test_deux_joueurs_sur_la_meme_tuile_en_meme_temps_se_suivent(
    app: FastAPI, moi: OpenedSession, alice: OpenedSession, maintenant: datetime
) -> None:
    """Celui qui valide le premier est au journal le premier, et le second lui vole la tuile."""

    def envoyer(joueur: OpenedSession, heure: datetime) -> Any:
        def appliquer_un(session: AsyncSession) -> Any:
            envoye = lot(heure, point(heure, REPUBLIQUE))
            return apply_batch(session, joueur.account_id, envoye, heure, MARGE)

        return appliquer_un

    await en_concurrence(app, envoyer(moi, maintenant), envoyer(alice, maintenant + s(1)))

    premier, seconde = await participation(app, moi), await participation(app, alice)
    journal = await lignes_de(app, CaptureEvent)
    assert [(c["player_game_id"], c["victim_player_game_id"]) for c in journal] == [
        (premier, None),
        (seconde, premier),
    ]
    (tuile,) = await lignes_de(app, Tile)
    assert (tuile["owner_player_game_id"], tuile["seq"]) == (seconde, journal[-1]["seq"])
    (partie,) = await lignes_de(app, Game)
    assert partie["capture_count"] == 2


# ─── Le plafond et l'alerte ───────────────────────────────────────────────────


async def test_au_plafond_les_captures_en_trop_sont_refusees_et_la_partie_continue(
    app: FastAPI,
    moi: OpenedSession,
    alice: OpenedSession,
    maintenant: datetime,
    lignes: Lignes,
) -> None:
    """Il reste une capture : la première du lot l'a. Les deux autres ne laissent ni tuile, ni
    verrou de vol, seulement une ligne de journal."""
    await marcher(app, alice, maintenant, TEMPLE)
    await compter(app, MAX_CAPTURES - 1)
    joueur = await participation(app, moi)
    configure_logging()
    lignes()

    heure = maintenant + s(10)
    trajet = [
        point(heure - s(2 - n), lieu)
        for n, lieu in enumerate((REPUBLIQUE, TEMPLE, PORTE_SAINT_MARTIN))
    ]
    rendu = await appliquer(app, moi, lot(heure, *trajet))
    (plafonne,) = lignes()

    assert prises(rendu.outcome) == [hexa(REPUBLIQUE)]
    assert (rendu.outcome["tuiles"], rendu.many_captures_in) == (1, None)
    assert await lignes_de(app, StealLock) == []
    (partie,) = await lignes_de(app, Game)
    assert (partie["capture_count"], partie["status"]) == (MAX_CAPTURES, "active")
    del plafonne["timestamp"], plafonne["logger"]
    assert plafonne == {
        "event": "captures.plafond_atteint",
        "level": "warning",
        "game_id": str(partie["id"]),
        "player_game_id": str(joueur),
        "refusees": 2,
    }

    suivant = await marcher(app, moi, heure + s(1), PORTE_SAINT_MARTIN)
    assert (prises(suivant), suivant["tuiles"]) == ([], 1)


async def test_l_alerte_de_volume_se_signale_au_franchissement_et_une_seule_fois(
    app: FastAPI, moi: OpenedSession, maintenant: datetime
) -> None:
    await compter(app, 149_998)
    (partie,) = await lignes_de(app, Game)
    lots = [
        lot(maintenant, point(maintenant, REPUBLIQUE)),
        lot(maintenant + s(1), point(maintenant + s(1), TEMPLE)),
        lot(maintenant + s(2), point(maintenant + s(2), PORTE_SAINT_MARTIN)),
    ]

    signalees = [(await appliquer(app, moi, envoye)).many_captures_in for envoye in lots]
    reessai = await appliquer(app, moi, lots[1])

    assert signalees == [None, partie["id"], None], "150 000 est atteint par le deuxième lot"
    assert reessai.many_captures_in is None


async def test_l_alerte_de_volume_ne_part_que_de_la_main_de_l_appelant(
    app: FastAPI, moi: OpenedSession, maintenant: datetime, monkeypatch: pytest.MonkeyPatch
) -> None:
    """Un retour arrière après le lot ne laisse donc pas d'alerte fausse. L'alerte nomme la partie,
    jamais une tuile."""
    remis: list[dict[str, Any]] = []
    monkeypatch.setattr(sentry_sdk, "capture_event", remis.append)
    await compter(app, 149_999)

    rendu = await appliquer(app, moi, lot(maintenant, point(maintenant, REPUBLIQUE)))
    assert remis == []
    assert rendu.many_captures_in is not None
    alert_many_captures(rendu.many_captures_in)

    (evenement,) = remis
    assert evenement == {
        "level": "warning",
        "message": f"partie {rendu.many_captures_in} : 150000 captures",
        "fingerprint": [ALERT, "captures-nombreuses"],
    }


# ─── Les journaux ─────────────────────────────────────────────────────────────


async def test_aucune_position_ni_tuile_n_atteint_une_ligne_de_journal(
    app: FastAPI,
    moi: OpenedSession,
    maintenant: datetime,
    capsys: pytest.CaptureFixture[str],
    lignes: Lignes,
) -> None:
    """Un lot appliqué, un lot plafonné, un lot refusé : le texte brut de ce qui est sorti, où même
    une position masquée serait de trop."""
    configure_logging()
    await marcher(app, moi, maintenant, REPUBLIQUE)
    await compter(app, MAX_CAPTURES)
    await marcher(app, moi, maintenant + s(1), TEMPLE)
    async with fabrique_de(app)() as session:
        await faire_partir(session, moi)
        await session.commit()
    await refuser(app, moi, maintenant + s(2))

    sortie = "".join(capsys.readouterr())

    assert "captures.plafond_atteint" in sortie, "témoin : la sortie est bien celle des journaux"
    lieux = (REPUBLIQUE, TEMPLE)
    interdits = {
        *(str(degre) for lieu in lieux for degre in lieu),
        *(hexa(lieu) for lieu in lieux),
        *(str(cell_at(*lieu)) for lieu in lieux),
        json.dumps(REDACTED).strip('"'),
        maintenant.isoformat(),
    }
    assert [interdit for interdit in interdits if interdit in sortie] == []
