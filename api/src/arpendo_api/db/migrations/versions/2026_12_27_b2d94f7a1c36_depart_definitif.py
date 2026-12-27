"""Départ définitif — la date de départ d'une participation, posée si et seulement si elle est
quittée (cadrage §4.4).

Révision : b2d94f7a1c36
Précédente : 7c41b8e05a92
Créée le : 2026-12-27
"""

from collections.abc import Sequence

import sqlalchemy as sa
from alembic import op

revision: str = "b2d94f7a1c36"
down_revision: str | Sequence[str] | None = "7c41b8e05a92"
branch_labels: str | Sequence[str] | None = None
depends_on: str | Sequence[str] | None = None


def upgrade() -> None:
    op.add_column("player_game", sa.Column("left_at", sa.DateTime(timezone=True), nullable=True))
    # Un départ dont une descente a perdu la date empêcherait de reposer la contrainte.
    op.execute("UPDATE player_game SET left_at = now() WHERE status = 'left'")
    op.create_check_constraint(
        op.f("ck_player_game_left_at"),
        "player_game",
        "(status = 'left') = (left_at IS NOT NULL)",
    )


def downgrade() -> None:
    op.drop_constraint(op.f("ck_player_game_left_at"), "player_game", type_="check")
    op.drop_column("player_game", "left_at")
