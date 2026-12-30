"""Les tables de la partie (ADR ``backend-03``, « Les quatre tables », tables voisines).

Les listes fermées sont des constantes, lues par les contraintes : en changer une valeur, c'est
aussi une migration qui remplace la contrainte.
"""

import uuid
from datetime import datetime

from sqlalchemy import CheckConstraint, ForeignKey, Index, column, text
from sqlalchemy.orm import Mapped, mapped_column

from arpendo_api.db.base import Base
from arpendo_api.db.ids import uuid7
from arpendo_api.domains.partie.invitation import ALPHABET, CODE_LENGTH

ACTIVE = "active"
ENDED_BY_TIMER = "ended_by_timer"
ABANDONED = "abandoned"
LEFT = "left"

GAME_STATUSES = (ACTIVE, ENDED_BY_TIMER, ABANDONED)
"""Les statuts d'une partie (cadrage §4.5)."""

PLAYER_GAME_STATUSES = (ACTIVE, LEFT)
"""Les statuts d'une participation (cadrage §4.4)."""

STEAL_COOLDOWNS_SECONDS = (180, 300)
"""Les deux verrous de vol (cadrage §4.2)."""

MAX_CAPTURES = 500_000
"""Le plafond de captures d'une partie (ADR ``backend-03``, « Contexte »)."""

MAX_PLAYERS = 10
"""Le plafond de joueurs, qui est aussi le nombre de couleurs (cadrage §5.2)."""

PATTERN_IDS = ("plein",)
"""Les motifs d'une couleur ; au MVP, un seul (cadrage §5.2)."""


class Game(Base):
    """Une partie, qui naît avec son créateur dedans et dont le timer part aussitôt.

    Ses deux dates viennent de l'horloge de l'application, sans défaut de la base : elles se
    comparent entre elles.
    """

    __tablename__ = "game"
    __table_args__ = (
        CheckConstraint(
            column("code").regexp_match(f"^[{ALPHABET}]{{{CODE_LENGTH}}}$"), name="code_format"
        ),
        CheckConstraint(column("status").in_(GAME_STATUSES), name="status"),
        CheckConstraint(column("ends_at") > column("created_at"), name="ends_after_creation"),
        CheckConstraint(
            column("steal_cooldown_seconds").in_(STEAL_COOLDOWNS_SECONDS),
            name="steal_cooldown_seconds",
        ),
        CheckConstraint(column("capture_count").between(0, MAX_CAPTURES), name="capture_count"),
    )

    id: Mapped[uuid.UUID] = mapped_column(primary_key=True, default=uuid7)
    code: Mapped[str] = mapped_column(unique=True)
    status: Mapped[str] = mapped_column(server_default=text("'active'"))
    created_at: Mapped[datetime]
    ends_at: Mapped[datetime]
    steal_cooldown_seconds: Mapped[int]
    capture_count: Mapped[int] = mapped_column(server_default=text("0"))


class PlayerGame(Base):
    """Une participation : elle survit au compte, dont la suppression vide ``account_id``.

    Elle reste ``active`` après la fin de sa partie : aucun index ne peut donc tenir « une partie
    active par compte », que tient le verrou du compte (décision 5 de #190).

    Le départ définitif la passe à ``left``, à l'instant ``left_at`` ; le joueur qui revient en
    reçoit une neuve.

    Attributs :
        result_seen_at: la première lecture du résultat de la partie, ``None`` tant qu'il n'est pas
            vu.
    """

    __tablename__ = "player_game"
    __table_args__ = (
        CheckConstraint(column("status").in_(PLAYER_GAME_STATUSES), name="status"),
        CheckConstraint(
            (column("status") == LEFT) == column("left_at").is_not(None), name="left_at"
        ),
        CheckConstraint(column("color_id").between(1, MAX_PLAYERS), name="color_id"),
        CheckConstraint(column("pattern_id").in_(PATTERN_IDS), name="pattern_id"),
        Index(
            "player_game_active_color",
            "game_id",
            "color_id",
            unique=True,
            postgresql_where=column("status") == ACTIVE,
        ),
    )

    id: Mapped[uuid.UUID] = mapped_column(primary_key=True, default=uuid7)
    game_id: Mapped[uuid.UUID] = mapped_column(ForeignKey("game.id"))
    account_id: Mapped[uuid.UUID | None] = mapped_column(
        ForeignKey("account.id", ondelete="SET NULL"), index=True
    )
    status: Mapped[str] = mapped_column(server_default=text("'active'"))
    color_id: Mapped[int]
    pattern_id: Mapped[str] = mapped_column(server_default=text("'plein'"))
    joined_at: Mapped[datetime]
    left_at: Mapped[datetime | None]
    last_batch_at: Mapped[datetime | None]
    result_seen_at: Mapped[datetime | None]


class GameResult(Base):
    """Une ligne de l'instantané de fin (cadrage §8.4) : le résultat d'un joueur présent à la fin de
    sa partie, jamais recalculé.

    Ni elle ni les statistiques ne référencent ``account`` : la clôture, qui tient la partie,
    attendrait le compte que tient une suppression, qui attend la partie (décision 5 de #192). La
    suppression du compte retire donc elle-même le pseudo, et les statistiques du joueur.

    Attributs :
        pseudo: celui du joueur à la fin, ``None`` une fois son compte supprimé.
    """

    __tablename__ = "game_result"

    player_game_id: Mapped[uuid.UUID] = mapped_column(
        ForeignKey("player_game.id"), primary_key=True
    )
    pseudo: Mapped[str | None]
    color_id: Mapped[int]
    pattern_id: Mapped[str]
    tiles: Mapped[int]
    score: Mapped[int]


class GameStatistics(Base):
    """Les statistiques d'une partie finie, anonymes, gardées sans limite (cadrage §12.3).

    Attributs :
        duration_seconds: de la création au terme, ou au dernier départ.
        players: les participations ; un joueur en a une par passage.
        distinct_tiles: les tuiles prises au moins une fois.
    """

    __tablename__ = "game_statistics"

    game_id: Mapped[uuid.UUID] = mapped_column(ForeignKey("game.id"), primary_key=True)
    duration_seconds: Mapped[int]
    players: Mapped[int]
    players_at_end: Mapped[int]
    captures: Mapped[int]
    steals: Mapped[int]
    distinct_tiles: Mapped[int]


class PlayerStatistics(Base):
    """Les statistiques d'un joueur présent à la fin de sa partie, effacées avec son compte
    (cadrage §12.3)."""

    __tablename__ = "player_statistics"

    player_game_id: Mapped[uuid.UUID] = mapped_column(
        ForeignKey("player_game.id"), primary_key=True
    )
    captures: Mapped[int]
    steals: Mapped[int]
    steals_suffered: Mapped[int]
    distinct_tiles: Mapped[int]
