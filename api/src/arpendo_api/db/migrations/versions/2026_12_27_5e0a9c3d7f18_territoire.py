"""Territoire — les tables `tile`, `capture_event`, `steal_lock` et `position_batch`, et l'heure du
dernier lot sur la participation (ADR `backend-03`, « Les quatre tables » ; #226).

Les bornes sont écrites en littéraux, et non lues dans `domains.territoire.models` : une migration
est l'instantané de ce qu'elle a construit.

Le déclencheur est par instruction, seule forme que `TRUNCATE` accepte : il refuse le geste même
quand aucune ligne n'est visée. La descente retire sa fonction après la table, qui emporte le
déclencheur mais pas elle.

Révision : 5e0a9c3d7f18
Précédente : b2d94f7a1c36
Créée le : 2026-12-27
"""

from collections.abc import Sequence

import sqlalchemy as sa
from alembic import op
from sqlalchemy.dialects import postgresql

revision: str = "5e0a9c3d7f18"
down_revision: str | Sequence[str] | None = "b2d94f7a1c36"
branch_labels: str | Sequence[str] | None = None
depends_on: str | Sequence[str] | None = None


APPEND_ONLY_FUNCTION = """
CREATE FUNCTION capture_event_ajout_seul() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    RAISE EXCEPTION 'journal des captures en ajout seul';
END $$;
"""

APPEND_ONLY_TRIGGER = """
CREATE TRIGGER capture_event_ajout_seul BEFORE UPDATE OR DELETE OR TRUNCATE ON capture_event
    FOR EACH STATEMENT EXECUTE FUNCTION capture_event_ajout_seul();
"""


def upgrade() -> None:
    op.create_table(
        "tile",
        sa.Column("game_id", sa.Uuid(), nullable=False),
        sa.Column("cell", sa.BigInteger(), nullable=False),
        sa.Column("parent_cell_7", sa.BigInteger(), nullable=False),
        sa.Column("parent_cell_5", sa.BigInteger(), nullable=False),
        sa.Column("owner_player_game_id", sa.Uuid(), nullable=False),
        sa.Column("seq", sa.BigInteger(), nullable=False),
        sa.CheckConstraint("cell > 0", name=op.f("ck_tile_cell")),
        sa.ForeignKeyConstraint(["game_id"], ["game.id"], name=op.f("fk_tile_game_id_game")),
        sa.ForeignKeyConstraint(
            ["owner_player_game_id"],
            ["player_game.id"],
            name=op.f("fk_tile_owner_player_game_id_player_game"),
        ),
        sa.PrimaryKeyConstraint("game_id", "cell", name=op.f("pk_tile")),
    )
    op.create_index(op.f("ix_tile_owner_player_game_id"), "tile", ["owner_player_game_id"])
    op.create_table(
        "capture_event",
        sa.Column(
            "seq",
            sa.BigInteger(),
            server_default=sa.text("nextval('journal_seq')"),
            nullable=False,
        ),
        sa.Column("game_id", sa.Uuid(), nullable=False),
        sa.Column("cell", sa.BigInteger(), nullable=False),
        sa.Column("player_game_id", sa.Uuid(), nullable=False),
        sa.Column("victim_player_game_id", sa.Uuid(), nullable=True),
        sa.Column("captured_at", sa.DateTime(timezone=True), nullable=False),
        sa.Column("batch_id", sa.Uuid(), nullable=False),
        sa.CheckConstraint("cell > 0", name=op.f("ck_capture_event_cell")),
        sa.CheckConstraint(
            "victim_player_game_id <> player_game_id", name=op.f("ck_capture_event_victim")
        ),
        sa.ForeignKeyConstraint(
            ["game_id"], ["game.id"], name=op.f("fk_capture_event_game_id_game")
        ),
        sa.ForeignKeyConstraint(
            ["player_game_id"],
            ["player_game.id"],
            name=op.f("fk_capture_event_player_game_id_player_game"),
        ),
        sa.ForeignKeyConstraint(
            ["victim_player_game_id"],
            ["player_game.id"],
            name=op.f("fk_capture_event_victim_player_game_id_player_game"),
        ),
        sa.PrimaryKeyConstraint("seq", name=op.f("pk_capture_event")),
    )
    op.create_index(
        "capture_event_game_cell_seq", "capture_event", ["game_id", "cell", sa.text("seq DESC")]
    )
    op.create_index("capture_event_game_seq", "capture_event", ["game_id", "seq"])
    op.execute(APPEND_ONLY_FUNCTION)
    op.execute(APPEND_ONLY_TRIGGER)
    op.create_table(
        "steal_lock",
        sa.Column("thief_player_game_id", sa.Uuid(), nullable=False),
        sa.Column("victim_player_game_id", sa.Uuid(), nullable=False),
        sa.Column("last_steal_at", sa.DateTime(timezone=True), nullable=False),
        sa.CheckConstraint(
            "thief_player_game_id <> victim_player_game_id", name=op.f("ck_steal_lock_victim")
        ),
        sa.ForeignKeyConstraint(
            ["thief_player_game_id"],
            ["player_game.id"],
            name=op.f("fk_steal_lock_thief_player_game_id_player_game"),
        ),
        sa.ForeignKeyConstraint(
            ["victim_player_game_id"],
            ["player_game.id"],
            name=op.f("fk_steal_lock_victim_player_game_id_player_game"),
        ),
        sa.PrimaryKeyConstraint(
            "thief_player_game_id", "victim_player_game_id", name=op.f("pk_steal_lock")
        ),
    )
    op.create_table(
        "position_batch",
        sa.Column("player_game_id", sa.Uuid(), nullable=False),
        sa.Column("id", sa.Uuid(), nullable=False),
        sa.Column("sent_at", sa.DateTime(timezone=True), nullable=False),
        sa.Column("received_at", sa.DateTime(timezone=True), nullable=False),
        sa.Column("accepted_until", sa.DateTime(timezone=True), nullable=True),
        sa.Column("points", postgresql.JSONB(), nullable=False),
        sa.Column("outcome", postgresql.JSONB(), nullable=False),
        sa.CheckConstraint(
            "jsonb_array_length(points) BETWEEN 1 AND 300", name=op.f("ck_position_batch_points")
        ),
        sa.ForeignKeyConstraint(
            ["player_game_id"],
            ["player_game.id"],
            name=op.f("fk_position_batch_player_game_id_player_game"),
        ),
        sa.PrimaryKeyConstraint("player_game_id", "id", name=op.f("pk_position_batch")),
    )
    op.create_index("position_batch_received_at", "position_batch", ["received_at"])
    op.add_column(
        "player_game", sa.Column("last_batch_at", sa.DateTime(timezone=True), nullable=True)
    )


def downgrade() -> None:
    op.drop_column("player_game", "last_batch_at")
    op.drop_table("position_batch")
    op.drop_table("steal_lock")
    op.drop_table("capture_event")
    op.execute("DROP FUNCTION capture_event_ajout_seul()")
    op.drop_table("tile")
