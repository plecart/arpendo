"""Lots d'un joueur — l'index qui donne ses derniers lots, sans parcourir les 72 h qu'il garde.

Révision : e881dd31c57c
Précédente : a4f7c2e09b58
Créée le : 2026-12-31
"""

from collections.abc import Sequence

from alembic import op

revision: str = "e881dd31c57c"
down_revision: str | Sequence[str] | None = "a4f7c2e09b58"
branch_labels: str | Sequence[str] | None = None
depends_on: str | Sequence[str] | None = None


def upgrade() -> None:
    op.create_index(
        "position_batch_player_accepted_until",
        "position_batch",
        ["player_game_id", "accepted_until"],
    )


def downgrade() -> None:
    op.drop_index("position_batch_player_accepted_until", "position_batch")
