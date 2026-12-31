"""Le journal des parties — la table ``game_event`` (ADR ``backend-03``, « Les quatre tables »).

Ce qui arrive à une partie hors des captures s'y écrit, structuré : arrivées et départs, tuiles
neutralisées, fin et son annonce. C'est la source de l'audit, du débogage et du flux d'activité
(§11). Les captures ont leur propre table, ``capture_event`` (``domains/territoire/models.py``),
numérotée par la même séquence : le curseur du flux est une position dans le journal entier (ADR
``backend-03``, décision 4).
"""

import uuid
from datetime import datetime
from typing import Any

from sqlalchemy import (
    BigInteger,
    CheckConstraint,
    ColumnElement,
    ForeignKey,
    Index,
    Sequence,
    column,
    func,
    insert,
    text,
)
from sqlalchemy.ext.asyncio import AsyncSession
from sqlalchemy.orm import Mapped, mapped_column

from arpendo_api.db.base import Base

GAME_EVENT_TYPES = (
    "player_joined",
    "player_left",
    "tiles_neutralized",
    "game_ending",
    "game_ended",
)
"""Les cinq types d'un événement de partie — la seule liste, que le modèle et sa contrainte lisent.

Identifiants techniques, donc en anglais : ils sont stockés en colonne. En ajouter un, c'est une
migration qui remplace la contrainte, en plus de cette ligne.
"""

JOURNAL_CHANNEL = "journal"
"""Le canal PostgreSQL où ``record_event`` annonce la partie dont le journal a grandi."""

JOURNAL_SEQ = Sequence("journal_seq", data_type=BigInteger, metadata=Base.metadata)
"""La séquence du journal entier, que ``game_event`` et ``capture_event`` partagent.

Rangée dans ``Base.metadata`` et non dans une table : aucune des tables qu'elle numérote ne la
possède.
"""


class GameEvent(Base):
    """Un événement de partie, tel que la base le garde : ajout seul, numéroté par la base.

    ``seq`` n'est jamais envoyé par l'application : la base le tire de ``journal_seq`` à
    l'insertion, comme elle pose ``payload`` à ``{}`` et ``created_at`` à l'instant quand on les
    tait. Un seul index, ``(game_id, seq)`` : le flux d'une partie, dans l'ordre du journal.

    ``game_id`` référence ``game`` par son nom : ``core`` n'importe pas le domaine qui la déclare.

    Attributs :
        seq: la position dans le journal entier.
        game_id: la partie concernée.
        type: l'un de ``GAME_EVENT_TYPES``, que la base est seule à contrôler.
        payload: le détail de l'événement, propre à son type.
        created_at: l'instant de l'écriture, posé par la base.
    """

    __tablename__ = "game_event"
    __table_args__ = (
        CheckConstraint(column("type").in_(GAME_EVENT_TYPES), name="type"),
        Index("game_event_game_seq", "game_id", "seq"),
    )

    seq: Mapped[int] = mapped_column(primary_key=True, server_default=JOURNAL_SEQ.next_value())
    game_id: Mapped[uuid.UUID] = mapped_column(ForeignKey("game.id"))
    type: Mapped[str]
    payload: Mapped[dict[str, Any]] = mapped_column(server_default=text("'{}'"))
    created_at: Mapped[datetime] = mapped_column(server_default=func.now())


async def record_event(
    session: AsyncSession,
    game_id: uuid.UUID,
    event_type: str,
    payload: dict[str, Any] | ColumnElement[Any],
) -> None:
    """Écrit un événement et annonce sa partie sur ``JOURNAL_CHANNEL`` : le seul endroit qui écrit
    dans ``game_event``. L'appelant tient déjà la partie sous verrou, ou la crée (ADR
    ``backend-03``, « Décision », point 3).

    PostgreSQL ne délivre l'annonce qu'au commit, et jamais après un retour arrière. Elle part avec
    l'insertion, en un seul aller-retour sous le verrou.

    Args:
        payload: le détail de l'événement, ou l'expression SQL qui le calcule.
    """
    await session.execute(
        insert(GameEvent)
        .values(game_id=game_id, type=event_type, payload=payload)
        .returning(func.pg_notify(JOURNAL_CHANNEL, str(game_id)))
    )
