"""Les tables du territoire (ADR ``backend-03``, « Les quatre tables »).

Les bornes sont des constantes, lues par les contraintes : en changer une, c'est aussi une migration
qui remplace la contrainte.
"""

import uuid
from datetime import datetime
from typing import Any

from sqlalchemy import CheckConstraint, ForeignKey, Index, column, func
from sqlalchemy.dialects.postgresql import JSONB
from sqlalchemy.orm import Mapped, mapped_column

from arpendo_api.core.journal import JOURNAL_SEQ
from arpendo_api.db.base import Base

MAX_POINTS = 300
"""Le plafond de positions d'un lot (étude 04, §2)."""


class Tile(Base):
    """Une tuile possédée : la projection du journal des captures que lit la règle.

    Attributs :
        parent_cell_7, parent_cell_5: ses cellules parentes, sans lecteur au MVP (cadrage §13.6).
        seq: la capture qui l'a donnée à son propriétaire, dans ``capture_event``.
    """

    __tablename__ = "tile"
    __table_args__ = (CheckConstraint(column("cell") > 0, name="cell"),)

    game_id: Mapped[uuid.UUID] = mapped_column(ForeignKey("game.id"), primary_key=True)
    cell: Mapped[int] = mapped_column(primary_key=True)
    parent_cell_7: Mapped[int]
    parent_cell_5: Mapped[int]
    owner_player_game_id: Mapped[uuid.UUID] = mapped_column(
        ForeignKey("player_game.id"), index=True
    )
    seq: Mapped[int]


class CaptureEvent(Base):
    """Une capture au journal des parties, en ajout seul : un déclencheur, posé par la migration,
    refuse ``UPDATE``, ``DELETE`` et ``TRUNCATE``.

    ``seq`` porte la séquence deux fois : comme défaut de la base, et nommée avec
    ``autoincrement``, ce que SQLAlchemy exige pour insérer un lot de captures en une instruction
    qui les numérote dans l'ordre où il les reçoit.

    Attributs :
        victim_player_game_id: ``None`` si la tuile était neutre, ou à un joueur parti.
        captured_at: l'heure de la position, à l'horloge du serveur — pas celle du lot.
        batch_id: sans clé étrangère, le lot étant purgé.
    """

    __tablename__ = "capture_event"
    __table_args__ = (
        CheckConstraint(column("cell") > 0, name="cell"),
        CheckConstraint(column("victim_player_game_id") != column("player_game_id"), name="victim"),
        Index("capture_event_game_cell_seq", "game_id", "cell", column("seq").desc()),
        Index("capture_event_game_seq", "game_id", "seq"),
        Index("capture_event_player_seq", "player_game_id", column("seq").desc()),
    )

    seq: Mapped[int] = mapped_column(
        JOURNAL_SEQ,
        primary_key=True,
        autoincrement=True,
        server_default=JOURNAL_SEQ.next_value(),
    )
    game_id: Mapped[uuid.UUID] = mapped_column(ForeignKey("game.id"))
    cell: Mapped[int]
    player_game_id: Mapped[uuid.UUID] = mapped_column(ForeignKey("player_game.id"))
    victim_player_game_id: Mapped[uuid.UUID | None] = mapped_column(ForeignKey("player_game.id"))
    captured_at: Mapped[datetime]
    batch_id: Mapped[uuid.UUID]


class StealLock(Base):
    """Le dernier vol d'un joueur à un autre : le verrou de vol court depuis cette heure, pendant
    ``game.steal_cooldown_seconds``."""

    __tablename__ = "steal_lock"
    __table_args__ = (
        CheckConstraint(
            column("thief_player_game_id") != column("victim_player_game_id"), name="victim"
        ),
    )

    thief_player_game_id: Mapped[uuid.UUID] = mapped_column(
        ForeignKey("player_game.id"), primary_key=True
    )
    victim_player_game_id: Mapped[uuid.UUID] = mapped_column(
        ForeignKey("player_game.id"), primary_key=True
    )
    last_steal_at: Mapped[datetime]


class PositionBatch(Base):
    """Un lot de positions reçu, purgé à 72 h (``purge.py``). Sa clé rend le lot idempotent.

    Attributs :
        id: choisi par le téléphone, unique pour ce joueur seulement.
        accepted_until: l'heure de sa dernière position acceptée, ``None`` s'il n'en a aucune.
        points: les positions telles que reçues, chacune marquée ``accepted`` ou non.
        outcome: la réponse rendue, renvoyée telle quelle à un réessai.
    """

    __tablename__ = "position_batch"
    __table_args__ = (
        CheckConstraint(
            func.jsonb_array_length(column("points")).between(1, MAX_POINTS), name="points"
        ),
        Index("position_batch_player_accepted_until", "player_game_id", "accepted_until"),
        Index("position_batch_received_at", "received_at"),
    )

    player_game_id: Mapped[uuid.UUID] = mapped_column(
        ForeignKey("player_game.id"), primary_key=True
    )
    id: Mapped[uuid.UUID] = mapped_column(primary_key=True)
    sent_at: Mapped[datetime]
    received_at: Mapped[datetime]
    accepted_until: Mapped[datetime | None]
    points: Mapped[list[dict[str, Any]]] = mapped_column(JSONB)
    outcome: Mapped[dict[str, Any]]
