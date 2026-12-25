"""Parties — les tables `game` et `player_game`, la clé étrangère du journal, et la lecture de
l'avertissement sur le compte (ADR `backend-03`, « Les quatre tables » ; #190).

Les listes fermées sont écrites en littéraux, et non lues dans `domains.partie.models` : une
migration est l'instantané de ce qu'elle a construit.

Révision : 7c41b8e05a92
Précédente : f3e1544516d6
Créée le : 2026-12-25
"""

from collections.abc import Sequence

import sqlalchemy as sa
from alembic import op

revision: str = "7c41b8e05a92"
down_revision: str | Sequence[str] | None = "f3e1544516d6"
branch_labels: str | Sequence[str] | None = None
depends_on: str | Sequence[str] | None = None


def upgrade() -> None:
    op.create_table(
        "game",
        sa.Column("id", sa.Uuid(), nullable=False),
        sa.Column("code", sa.Text(), nullable=False),
        sa.Column("status", sa.Text(), server_default=sa.text("'active'"), nullable=False),
        sa.Column("created_at", sa.DateTime(timezone=True), nullable=False),
        sa.Column("ends_at", sa.DateTime(timezone=True), nullable=False),
        sa.Column("steal_cooldown_seconds", sa.BigInteger(), nullable=False),
        sa.Column("capture_count", sa.BigInteger(), server_default=sa.text("0"), nullable=False),
        sa.CheckConstraint(
            "code ~ '^[ACDEFHJKLMNPQRTUVWXY23456789]{6}$'", name=op.f("ck_game_code_format")
        ),
        sa.CheckConstraint(
            "status IN ('active', 'ended_by_timer', 'abandoned')", name=op.f("ck_game_status")
        ),
        sa.CheckConstraint("ends_at > created_at", name=op.f("ck_game_ends_after_creation")),
        sa.CheckConstraint(
            "steal_cooldown_seconds IN (180, 300)", name=op.f("ck_game_steal_cooldown_seconds")
        ),
        sa.CheckConstraint(
            "capture_count BETWEEN 0 AND 500000", name=op.f("ck_game_capture_count")
        ),
        sa.PrimaryKeyConstraint("id", name=op.f("pk_game")),
        sa.UniqueConstraint("code", name=op.f("uq_game_code")),
    )
    op.create_table(
        "player_game",
        sa.Column("id", sa.Uuid(), nullable=False),
        sa.Column("game_id", sa.Uuid(), nullable=False),
        sa.Column("account_id", sa.Uuid(), nullable=True),
        sa.Column("status", sa.Text(), server_default=sa.text("'active'"), nullable=False),
        sa.Column("color_id", sa.BigInteger(), nullable=False),
        sa.Column("pattern_id", sa.Text(), server_default=sa.text("'plein'"), nullable=False),
        sa.Column("joined_at", sa.DateTime(timezone=True), nullable=False),
        sa.CheckConstraint("status IN ('active', 'left')", name=op.f("ck_player_game_status")),
        sa.CheckConstraint("color_id BETWEEN 1 AND 10", name=op.f("ck_player_game_color_id")),
        sa.CheckConstraint("pattern_id IN ('plein')", name=op.f("ck_player_game_pattern_id")),
        sa.ForeignKeyConstraint(["game_id"], ["game.id"], name=op.f("fk_player_game_game_id_game")),
        sa.ForeignKeyConstraint(
            ["account_id"],
            ["account.id"],
            name=op.f("fk_player_game_account_id_account"),
            ondelete="SET NULL",
        ),
        sa.PrimaryKeyConstraint("id", name=op.f("pk_player_game")),
    )
    op.create_index(
        "player_game_active_color",
        "player_game",
        ["game_id", "color_id"],
        unique=True,
        postgresql_where=sa.text("status = 'active'"),
    )
    op.create_index(op.f("ix_player_game_account_id"), "player_game", ["account_id"])
    op.create_foreign_key(
        op.f("fk_game_event_game_id_game"), "game_event", "game", ["game_id"], ["id"]
    )
    op.add_column(
        "account", sa.Column("safety_warning_read_at", sa.DateTime(timezone=True), nullable=True)
    )


def downgrade() -> None:
    op.drop_column("account", "safety_warning_read_at")
    op.drop_constraint(op.f("fk_game_event_game_id_game"), "game_event", type_="foreignkey")
    # Un événement sans sa partie empêcherait de reposer la clé en remontant.
    op.execute("DELETE FROM game_event")
    op.drop_table("player_game")
    op.drop_table("game")
