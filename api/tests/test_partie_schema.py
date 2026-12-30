"""Le schéma de la partie (ADR `backend-03`, « Les quatre tables ») : ce que les modèles déclarent,
et ce que la base migrée accepte et refuse."""

import uuid
from datetime import UTC, datetime, timedelta

import pytest
from conftest import attendu, ddl, inserer_partie, table_de
from sqlalchemy import insert, select
from sqlalchemy.ext.asyncio import AsyncSession
from sqlalchemy.orm import DeclarativeBase
from sqlalchemy.schema import CreateIndex, CreateTable

from arpendo_api.domains.partie.models import (
    Game,
    GameResult,
    GameStatistics,
    PlayerGame,
    PlayerStatistics,
)

# ─── Ce que déclarent les modèles ─────────────────────────────────────────────

DDL_DES_MODELES = [
    (Game, "CONSTRAINT pk_game PRIMARY KEY (id)"),
    (
        Game,
        "CONSTRAINT ck_game_code_format CHECK (code ~ '^[ACDEFHJKLMNPQRTUVWXY23456789]{6}$')",
    ),
    (Game, "status TEXT DEFAULT 'active' NOT NULL"),
    (
        Game,
        "CONSTRAINT ck_game_status CHECK (status IN ('active', 'ended_by_timer', 'abandoned'))",
    ),
    (Game, "CONSTRAINT ck_game_ends_after_creation CHECK (ends_at > created_at)"),
    (
        Game,
        "CONSTRAINT ck_game_steal_cooldown_seconds CHECK (steal_cooldown_seconds IN (180, 300))",
    ),
    (Game, "capture_count BIGINT DEFAULT 0 NOT NULL"),
    (Game, "CONSTRAINT ck_game_capture_count CHECK (capture_count BETWEEN 0 AND 500000)"),
    (PlayerGame, "CONSTRAINT pk_player_game PRIMARY KEY (id)"),
    (PlayerGame, "status TEXT DEFAULT 'active' NOT NULL"),
    (PlayerGame, "CONSTRAINT ck_player_game_status CHECK (status IN ('active', 'left'))"),
    (
        PlayerGame,
        "CONSTRAINT ck_player_game_left_at CHECK ((status = 'left') = (left_at IS NOT NULL))",
    ),
    (PlayerGame, "CONSTRAINT ck_player_game_color_id CHECK (color_id BETWEEN 1 AND 10)"),
    (PlayerGame, "pattern_id TEXT DEFAULT 'plein' NOT NULL"),
    (PlayerGame, "CONSTRAINT ck_player_game_pattern_id CHECK (pattern_id IN ('plein'))"),
    (GameResult, "CONSTRAINT pk_game_result PRIMARY KEY (player_game_id)"),
    (GameStatistics, "CONSTRAINT pk_game_statistics PRIMARY KEY (game_id)"),
    (PlayerStatistics, "CONSTRAINT pk_player_statistics PRIMARY KEY (player_game_id)"),
]
"""Ce que la comparaison de `test_migrations.py` ne voit pas du modèle : `CHECK`, défauts, clés
primaires. Les tests de la base, plus bas, n'éprouvent que la migration."""


@pytest.mark.parametrize(("modele", "fragment"), DDL_DES_MODELES)
def test_le_modele_porte_les_regles_de_la_partie(
    modele: type[DeclarativeBase], fragment: str
) -> None:
    assert fragment in ddl(CreateTable(table_de(modele)))


def test_le_modele_porte_l_index_partiel_des_couleurs_prises() -> None:
    (index,) = (index for index in table_de(PlayerGame).indexes if index.unique)

    assert ddl(CreateIndex(index)) == (
        "CREATE UNIQUE INDEX player_game_active_color ON player_game (game_id, color_id) "
        "WHERE status = 'active'"
    )


# ─── game ─────────────────────────────────────────────────────────────────────

CREATION = datetime(2026, 12, 25, 12, tzinfo=UTC)


async def test_une_partie_qui_tait_le_reste_recoit_un_uuidv7_le_statut_actif_et_zero_capture(
    transaction: AsyncSession,
) -> None:
    identifiant = await inserer_partie(transaction)

    lue = await transaction.execute(
        select(Game.status, Game.capture_count).where(Game.id == identifiant)
    )
    assert identifiant.version == 7
    assert lue.one() == ("active", 0)


@pytest.mark.parametrize(
    ("valeurs", "contrainte"),
    [
        ({"code": "K7MP2Q"}, None),
        ({"code": "K7MP2"}, "ck_game_code_format"),
        ({"code": "K7MP2QA"}, "ck_game_code_format"),
        ({"code": "K7MP2O"}, "ck_game_code_format"),
        ({"code": "k7mp2q"}, "ck_game_code_format"),
        ({"code": "K7MP2Q\n"}, "ck_game_code_format"),
        ({"status": "ended_by_timer"}, None),
        ({"status": "abandoned"}, None),
        ({"status": "ended"}, "ck_game_status"),
        ({"created_at": CREATION, "ends_at": CREATION + timedelta(seconds=1)}, None),
        ({"created_at": CREATION, "ends_at": CREATION}, "ck_game_ends_after_creation"),
        ({"steal_cooldown_seconds": 180}, None),
        ({"steal_cooldown_seconds": 300}, None),
        ({"steal_cooldown_seconds": 181}, "ck_game_steal_cooldown_seconds"),
        ({"capture_count": -1}, "ck_game_capture_count"),
        ({"capture_count": 500_000}, None),
        ({"capture_count": 500_001}, "ck_game_capture_count"),
    ],
    ids=[
        "code",
        "code-de-5",
        "code-de-7",
        "code-avec-un-ecarte",
        "code-en-minuscules",
        "code-et-saut-de-ligne",
        "terminee-par-le-timer",
        "abandonnee",
        "statut-inconnu",
        "une-seconde",
        "duree-nulle",
        "verrou-180",
        "verrou-300",
        "verrou-181",
        "captures-negatives",
        "captures-au-plafond",
        "captures-au-dela",
    ],
)
async def test_la_base_tient_les_regles_d_une_partie(
    transaction: AsyncSession, valeurs: dict[str, object], contrainte: str | None
) -> None:
    with attendu(contrainte):
        await inserer_partie(transaction, **valeurs)


async def test_un_code_ne_sert_qu_une_fois_meme_apres_la_fin_de_sa_partie(
    transaction: AsyncSession,
) -> None:
    await inserer_partie(transaction, code="K7MP2Q", status="ended_by_timer")

    with attendu("uq_game_code"):
        await inserer_partie(transaction, code="K7MP2Q")


# ─── player_game ──────────────────────────────────────────────────────────────


QUITTEE = {"status": "left", "left_at": CREATION}


async def participer(transaction: AsyncSession, **valeurs: object) -> uuid.UUID:
    """Insère une participation, de couleur 1 et sans compte sauf à passer ces colonnes."""
    ligne = {"color_id": 1, "joined_at": CREATION, **valeurs}
    resultat = await transaction.execute(
        insert(PlayerGame).values(**ligne).returning(PlayerGame.id)
    )
    return resultat.scalar_one()


async def test_une_participation_qui_tait_le_reste_recoit_un_uuidv7_le_statut_actif_et_plein(
    transaction: AsyncSession,
) -> None:
    identifiant = await participer(transaction, game_id=await inserer_partie(transaction))

    lue = await transaction.execute(
        select(PlayerGame.status, PlayerGame.pattern_id).where(PlayerGame.id == identifiant)
    )
    assert identifiant.version == 7
    assert lue.one() == ("active", "plein")


@pytest.mark.parametrize(
    ("valeurs", "contrainte"),
    [
        (QUITTEE, None),
        ({"status": "left"}, "ck_player_game_left_at"),
        ({"left_at": CREATION}, "ck_player_game_left_at"),
        ({"status": "gone"}, "ck_player_game_status"),
        ({"color_id": 0}, "ck_player_game_color_id"),
        ({"color_id": 1}, None),
        ({"color_id": 10}, None),
        ({"color_id": 11}, "ck_player_game_color_id"),
        ({"pattern_id": "plein"}, None),
        ({"pattern_id": "points"}, "ck_player_game_pattern_id"),
        ({"game_id": uuid.uuid4()}, "fk_player_game_game_id_game"),
        ({"account_id": uuid.uuid4()}, "fk_player_game_account_id_account"),
    ],
    ids=[
        "partie-quittee",
        "quittee-sans-date",
        "active-et-datee",
        "statut-inconnu",
        "couleur-0",
        "couleur-1",
        "couleur-10",
        "couleur-11",
        "plein",
        "motif-inconnu",
        "partie-inconnue",
        "compte-inconnu",
    ],
)
async def test_la_base_tient_les_regles_d_une_participation(
    transaction: AsyncSession, valeurs: dict[str, object], contrainte: str | None
) -> None:
    partie = await inserer_partie(transaction)

    with attendu(contrainte):
        await participer(transaction, **{"game_id": partie, **valeurs})


@pytest.mark.parametrize(
    ("premiere", "seconde", "contrainte"),
    [
        ({}, {}, "player_game_active_color"),
        ({}, {"color_id": 2}, None),
        (QUITTEE, {}, None),
        (QUITTEE, QUITTEE, None),
    ],
    ids=["meme-couleur", "autre-couleur", "couleur-liberee", "deux-departs"],
)
async def test_une_couleur_n_est_prise_qu_une_fois_entre_participations_actives(
    transaction: AsyncSession,
    premiere: dict[str, object],
    seconde: dict[str, object],
    contrainte: str | None,
) -> None:
    partie = await inserer_partie(transaction)
    await participer(transaction, game_id=partie, **premiere)

    with attendu(contrainte):
        await participer(transaction, game_id=partie, **seconde)


async def test_une_couleur_prise_reste_libre_dans_une_autre_partie(
    transaction: AsyncSession,
) -> None:
    for _ in range(2):
        await participer(transaction, game_id=await inserer_partie(transaction))


# ─── game_result, game_statistics, player_statistics ──────────────────────────

RESULTAT = {"pseudo": "Alice", "color_id": 1, "pattern_id": "plein", "tiles": 2, "score": 200}
STATISTIQUES_DE_PARTIE = {
    "duration_seconds": 3_600,
    "players": 1,
    "players_at_end": 1,
    "captures": 2,
    "steals": 0,
    "distinct_tiles": 2,
}
STATISTIQUES_DE_JOUEUR = {"captures": 2, "steals": 0, "steals_suffered": 0, "distinct_tiles": 2}


@pytest.mark.parametrize(
    ("modele", "visee"),
    [
        (GameResult, "player_game.id"),
        (GameStatistics, "game.id"),
        (PlayerStatistics, "player_game.id"),
    ],
)
def test_ce_que_garde_une_partie_finie_ne_reference_jamais_le_compte(
    modele: type[DeclarativeBase], visee: str
) -> None:
    """Une clé vers `account` ferait attendre à la clôture, qui tient la partie, une suppression qui
    tient le compte et attend la partie (décision 5 de #192)."""
    assert [cle.target_fullname for cle in table_de(modele).foreign_keys] == [visee]


@pytest.mark.parametrize(
    ("modele", "valeurs"),
    [
        (GameResult, RESULTAT),
        (GameResult, {**RESULTAT, "pseudo": None}),
        (GameStatistics, STATISTIQUES_DE_PARTIE),
        (PlayerStatistics, STATISTIQUES_DE_JOUEUR),
    ],
    ids=["resultat", "resultat-sans-pseudo", "de-la-partie", "du-joueur"],
)
async def test_une_partie_finie_garde_une_ligne_par_participation_ou_par_partie(
    transaction: AsyncSession, modele: type[DeclarativeBase], valeurs: dict[str, object]
) -> None:
    (cle,) = table_de(modele).primary_key
    partie = await inserer_partie(transaction)
    joueur = await participer(transaction, game_id=partie)
    ligne = {cle.name: partie if modele is GameStatistics else joueur, **valeurs}

    await transaction.execute(insert(modele).values(**ligne))

    assert (await transaction.execute(select(table_de(modele)))).mappings().one() == ligne
    with attendu(f"pk_{modele.__tablename__}"):
        await transaction.execute(insert(modele).values(**ligne))
