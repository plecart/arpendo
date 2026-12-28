"""Le schéma du territoire (ADR `backend-03`, « Les quatre tables ») : ce que les modèles déclarent,
et ce que la base migrée accepte et refuse."""

import uuid
from datetime import UTC, datetime

import pytest
from conftest import attendu, ddl, inserer_partie, table_de
from sqlalchemy import insert, text
from sqlalchemy.exc import DBAPIError
from sqlalchemy.ext.asyncio import AsyncSession
from sqlalchemy.orm import DeclarativeBase
from sqlalchemy.schema import CreateIndex, CreateTable

from arpendo_api.domains.partie.models import PlayerGame
from arpendo_api.domains.territoire.models import CaptureEvent, PositionBatch, StealLock, Tile

# ─── Ce que déclarent les modèles ─────────────────────────────────────────────

DDL_DES_MODELES = [
    (Tile, "CONSTRAINT pk_tile PRIMARY KEY (game_id, cell)"),
    (Tile, "CONSTRAINT ck_tile_cell CHECK (cell > 0)"),
    (CaptureEvent, "seq BIGINT DEFAULT nextval('journal_seq') NOT NULL"),
    (CaptureEvent, "CONSTRAINT pk_capture_event PRIMARY KEY (seq)"),
    (CaptureEvent, "CONSTRAINT ck_capture_event_cell CHECK (cell > 0)"),
    (
        CaptureEvent,
        "CONSTRAINT ck_capture_event_victim CHECK (victim_player_game_id != player_game_id)",
    ),
    (
        StealLock,
        "CONSTRAINT pk_steal_lock PRIMARY KEY (thief_player_game_id, victim_player_game_id)",
    ),
    (
        StealLock,
        "CONSTRAINT ck_steal_lock_victim CHECK (thief_player_game_id != victim_player_game_id)",
    ),
    (PositionBatch, "CONSTRAINT pk_position_batch PRIMARY KEY (player_game_id, id)"),
    (
        PositionBatch,
        "CONSTRAINT ck_position_batch_points CHECK (jsonb_array_length(points) BETWEEN 1 AND 300)",
    ),
]
"""Ce que la comparaison de `test_migrations.py` ne voit pas du modèle : `CHECK`, défauts, clés
primaires. Les tests de la base, plus bas, n'éprouvent que la migration."""


@pytest.mark.parametrize(("modele", "fragment"), DDL_DES_MODELES)
def test_le_modele_porte_les_regles_du_territoire(
    modele: type[DeclarativeBase], fragment: str
) -> None:
    assert fragment in ddl(CreateTable(table_de(modele)))


@pytest.mark.parametrize(
    ("nom", "colonnes"),
    [
        ("capture_event_game_cell_seq", "game_id, cell, seq DESC"),
        ("capture_event_player_seq", "player_game_id, seq DESC"),
    ],
    ids=["d-une-tuile", "d-un-joueur"],
)
def test_un_index_range_les_captures_de_la_plus_recente(nom: str, colonnes: str) -> None:
    (index,) = (i for i in table_de(CaptureEvent).indexes if i.name == nom)

    assert ddl(CreateIndex(index)) == f"CREATE INDEX {nom} ON capture_event ({colonnes})"


# ─── Ce que tient la base ─────────────────────────────────────────────────────

INSTANT = datetime(2026, 12, 27, 10, tzinfo=UTC)
TUILE = 0x8A1FB4662B17FFF


class Terrain:
    """Une partie et deux de ses joueurs, non commis, et une ligne valide de chaque table."""

    def __init__(self, session: AsyncSession, partie: uuid.UUID, joueurs: list[uuid.UUID]) -> None:
        self.session = session
        self.partie = partie
        self.moi, self.autre = joueurs

    async def ecrire(self, modele: type[DeclarativeBase], **valeurs: object) -> None:
        ligne = {**self._ligne(modele), **valeurs}
        await self.session.execute(insert(modele).values(**ligne))

    def _ligne(self, modele: type[DeclarativeBase]) -> dict[str, object]:
        lignes: dict[type[DeclarativeBase], dict[str, object]] = {
            Tile: {
                "game_id": self.partie,
                "cell": TUILE,
                "parent_cell_7": 1,
                "parent_cell_5": 1,
                "owner_player_game_id": self.moi,
                "seq": 1,
            },
            CaptureEvent: {
                "game_id": self.partie,
                "cell": TUILE,
                "player_game_id": self.moi,
                "victim_player_game_id": self.autre,
                "captured_at": INSTANT,
                "batch_id": uuid.uuid4(),
            },
            StealLock: {
                "thief_player_game_id": self.moi,
                "victim_player_game_id": self.autre,
                "last_steal_at": INSTANT,
            },
            PositionBatch: {
                "player_game_id": self.moi,
                "id": uuid.uuid4(),
                "sent_at": INSTANT,
                "received_at": INSTANT,
                "points": [{}],
                "outcome": {},
            },
        }
        return lignes[modele]


@pytest.fixture
async def terrain(transaction: AsyncSession) -> Terrain:
    partie = await inserer_partie(transaction)
    joueurs = await transaction.scalars(
        insert(PlayerGame).returning(PlayerGame.id),
        [{"game_id": partie, "color_id": c, "joined_at": INSTANT} for c in (1, 2)],
    )
    return Terrain(transaction, partie, list(joueurs))


@pytest.mark.parametrize(
    ("modele", "valeurs", "contrainte"),
    [
        (Tile, {}, None),
        (Tile, {"cell": 0}, "ck_tile_cell"),
        (Tile, {"game_id": uuid.uuid4()}, "fk_tile_game_id_game"),
        (
            Tile,
            {"owner_player_game_id": uuid.uuid4()},
            "fk_tile_owner_player_game_id_player_game",
        ),
        (CaptureEvent, {}, None),
        (CaptureEvent, {"victim_player_game_id": None}, None),
        (CaptureEvent, {"cell": 0}, "ck_capture_event_cell"),
        (CaptureEvent, {"game_id": uuid.uuid4()}, "fk_capture_event_game_id_game"),
        (
            CaptureEvent,
            {"player_game_id": uuid.uuid4()},
            "fk_capture_event_player_game_id_player_game",
        ),
        (
            CaptureEvent,
            {"victim_player_game_id": uuid.uuid4()},
            "fk_capture_event_victim_player_game_id_player_game",
        ),
        (StealLock, {}, None),
        (
            StealLock,
            {"thief_player_game_id": uuid.uuid4()},
            "fk_steal_lock_thief_player_game_id_player_game",
        ),
        (
            StealLock,
            {"victim_player_game_id": uuid.uuid4()},
            "fk_steal_lock_victim_player_game_id_player_game",
        ),
        (PositionBatch, {}, None),
        (PositionBatch, {"points": []}, "ck_position_batch_points"),
        (PositionBatch, {"points": [{}] * 300}, None),
        (PositionBatch, {"points": [{}] * 301}, "ck_position_batch_points"),
        (
            PositionBatch,
            {"player_game_id": uuid.uuid4()},
            "fk_position_batch_player_game_id_player_game",
        ),
    ],
)
async def test_la_base_tient_les_regles_du_territoire(
    terrain: Terrain,
    modele: type[DeclarativeBase],
    valeurs: dict[str, object],
    contrainte: str | None,
) -> None:
    with attendu(contrainte):
        await terrain.ecrire(modele, **valeurs)


async def test_un_joueur_n_est_pas_sa_propre_victime(terrain: Terrain) -> None:
    async with terrain.session.begin_nested() as point_de_reprise:
        with attendu("ck_capture_event_victim"):
            await terrain.ecrire(CaptureEvent, victim_player_game_id=terrain.moi)
        await point_de_reprise.rollback()
    with attendu("ck_steal_lock_victim"):
        await terrain.ecrire(StealLock, victim_player_game_id=terrain.moi)


@pytest.mark.parametrize("modele", [Tile, StealLock, PositionBatch])
async def test_une_cle_ne_sert_qu_une_fois(terrain: Terrain, modele: type[DeclarativeBase]) -> None:
    cle = {"id": uuid.uuid4()} if modele is PositionBatch else {}
    await terrain.ecrire(modele, **cle)

    with attendu(f"pk_{modele.__tablename__}"):
        await terrain.ecrire(modele, **cle)


async def test_un_meme_identifiant_de_lot_sert_a_deux_joueurs(terrain: Terrain) -> None:
    lot = uuid.uuid4()
    for joueur in (terrain.moi, terrain.autre):
        await terrain.ecrire(PositionBatch, player_game_id=joueur, id=lot)


async def test_le_seq_d_une_capture_est_tire_de_journal_seq(terrain: Terrain) -> None:
    await terrain.ecrire(CaptureEvent)

    seq = await terrain.session.scalar(text("SELECT seq FROM capture_event"))
    assert seq == await terrain.session.scalar(text("SELECT currval('journal_seq')"))


@pytest.mark.parametrize(
    "geste",
    [
        "UPDATE capture_event SET cell = cell + 1",
        "DELETE FROM capture_event",
        "TRUNCATE capture_event",
        "INSERT INTO capture_event SELECT * FROM capture_event ON CONFLICT (seq) "
        "DO UPDATE SET cell = 1",
    ],
    ids=["update", "delete", "truncate", "upsert"],
)
async def test_le_journal_des_captures_n_accepte_que_des_ajouts(
    terrain: Terrain, geste: str
) -> None:
    """Avec le rôle de l'`api`, celui du DSN : il possède la table, et un retrait de droits ne
    l'arrêterait pas."""
    await terrain.ecrire(CaptureEvent)

    with attendu("journal des captures en ajout seul", DBAPIError):
        await terrain.session.execute(text(geste))
