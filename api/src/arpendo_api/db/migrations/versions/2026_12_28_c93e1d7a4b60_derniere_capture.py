"""Dernière capture — l'index qui la donne pour un joueur, même s'il n'a rien pris depuis longtemps
(#227, décision 3).

Révision : c93e1d7a4b60
Précédente : 5e0a9c3d7f18
Créée le : 2026-12-28
"""

from collections.abc import Sequence

import sqlalchemy as sa
from alembic import op

revision: str = "c93e1d7a4b60"
down_revision: str | Sequence[str] | None = "5e0a9c3d7f18"
branch_labels: str | Sequence[str] | None = None
depends_on: str | Sequence[str] | None = None


def upgrade() -> None:
    op.create_index(
        "capture_event_player_seq", "capture_event", ["player_game_id", sa.text("seq DESC")]
    )


def downgrade() -> None:
    op.drop_index("capture_event_player_seq", "capture_event")
