"""Le journal des parties — la table ``game_event`` (ADR ``backend-03``, « Les quatre tables »).

Ce qui arrive à une partie hors des captures s'y écrit, structuré : arrivées et départs, tuiles
neutralisées, fin. C'est la source de l'audit, du débogage et du flux d'activité (§11). Les
captures auront leur propre table, ``capture_event``, numérotée par la même séquence : le curseur
du flux est une position dans le journal entier (ADR ``backend-03``, décision 4).
"""

import uuid
from datetime import datetime
from typing import Any

from sqlalchemy import BigInteger, CheckConstraint, Index, Sequence, column, func, text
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

JOURNAL_SEQ = Sequence("journal_seq", data_type=BigInteger, metadata=Base.metadata)
"""La séquence du journal entier, que ``capture_event`` partagera.

Rangée dans ``Base.metadata`` et non dans une table : aucune des tables qu'elle numérote ne la
possède.
"""


class GameEvent(Base):
    """Un événement de partie, tel que la base le garde : ajout seul, numéroté par la base.

    ``seq`` n'est jamais envoyé par l'application : la base le tire de ``journal_seq`` à
    l'insertion, comme elle pose ``payload`` à ``{}`` et ``created_at`` à l'instant quand on les
    tait. Un seul index, ``(game_id, seq)`` : le flux d'une partie, dans l'ordre du journal.

    ``game_id`` n'a **pas de clé étrangère vers** ``game`` : la table naît avec le thème Partie,
    et le PRD exclut de la créer vide. La migration qui la créera ajoutera la contrainte, la table
    étant vide d'ici là (story 36 du PRD #4).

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
    game_id: Mapped[uuid.UUID]
    type: Mapped[str]
    payload: Mapped[dict[str, Any]] = mapped_column(server_default=text("'{}'"))
    created_at: Mapped[datetime] = mapped_column(server_default=func.now())
