"""Résultats et statistiques — les tables `game_result`, `game_statistics` et `player_statistics`,
et la première lecture du résultat sur la participation (cadrage §8.4 et §12.3 ; #192).

Révision : a4f7c2e09b58
Précédente : c93e1d7a4b60
Créée le : 2026-12-30
"""

from collections.abc import Sequence

import sqlalchemy as sa
from alembic import op

revision: str = "a4f7c2e09b58"
down_revision: str | Sequence[str] | None = "c93e1d7a4b60"
branch_labels: str | Sequence[str] | None = None
depends_on: str | Sequence[str] | None = None


def upgrade() -> None:
    op.create_table(
        "game_result",
        sa.Column("player_game_id", sa.Uuid(), nullable=False),
        sa.Column("pseudo", sa.Text(), nullable=True),
        sa.Column("color_id", sa.BigInteger(), nullable=False),
        sa.Column("pattern_id", sa.Text(), nullable=False),
        sa.Column("tiles", sa.BigInteger(), nullable=False),
        sa.Column("score", sa.BigInteger(), nullable=False),
        sa.ForeignKeyConstraint(
            ["player_game_id"],
            ["player_game.id"],
            name=op.f("fk_game_result_player_game_id_player_game"),
        ),
        sa.PrimaryKeyConstraint("player_game_id", name=op.f("pk_game_result")),
    )
    op.create_table(
        "game_statistics",
        sa.Column("game_id", sa.Uuid(), nullable=False),
        sa.Column("duration_seconds", sa.BigInteger(), nullable=False),
        sa.Column("players", sa.BigInteger(), nullable=False),
        sa.Column("players_at_end", sa.BigInteger(), nullable=False),
        sa.Column("captures", sa.BigInteger(), nullable=False),
        sa.Column("steals", sa.BigInteger(), nullable=False),
        sa.Column("distinct_tiles", sa.BigInteger(), nullable=False),
        sa.ForeignKeyConstraint(
            ["game_id"], ["game.id"], name=op.f("fk_game_statistics_game_id_game")
        ),
        sa.PrimaryKeyConstraint("game_id", name=op.f("pk_game_statistics")),
    )
    op.create_table(
        "player_statistics",
        sa.Column("player_game_id", sa.Uuid(), nullable=False),
        sa.Column("captures", sa.BigInteger(), nullable=False),
        sa.Column("steals", sa.BigInteger(), nullable=False),
        sa.Column("steals_suffered", sa.BigInteger(), nullable=False),
        sa.Column("distinct_tiles", sa.BigInteger(), nullable=False),
        sa.ForeignKeyConstraint(
            ["player_game_id"],
            ["player_game.id"],
            name=op.f("fk_player_statistics_player_game_id_player_game"),
        ),
        sa.PrimaryKeyConstraint("player_game_id", name=op.f("pk_player_statistics")),
    )
    op.add_column(
        "player_game", sa.Column("result_seen_at", sa.DateTime(timezone=True), nullable=True)
    )


def downgrade() -> None:
    op.drop_column("player_game", "result_seen_at")
    op.drop_table("player_statistics")
    op.drop_table("game_statistics")
    op.drop_table("game_result")
