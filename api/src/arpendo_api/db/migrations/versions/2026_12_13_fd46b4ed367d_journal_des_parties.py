"""Journal des parties — la séquence `journal_seq` et la table `game_event` (ADR `backend-03`).

Migration initiale, qui remplace l'ancienne (`ada3c4690df8`) au lieu de s'y empiler : rien n'était
déployé. Séquence, colonnes, contrainte et index sont ceux de l'ADR (« Les quatre tables »), sans
la clé étrangère vers `game`, que la migration créant `game` ajoutera. Les noms que l'ADR ne donne
pas suivent les conventions de `db.base` : `pk_game_event`, `ck_game_event_type`.

Les cinq types sont écrits en littéraux, et non lus dans `core.journal` : une migration est
l'instantané de ce qu'elle a construit, et ne doit pas changer quand le code avance.

Révision : fd46b4ed367d
Précédente :
Créée le : 2026-12-13 01:03:06.903184
"""

from collections.abc import Sequence

import sqlalchemy as sa
from alembic import op
from sqlalchemy.dialects import postgresql

revision: str = "fd46b4ed367d"
down_revision: str | Sequence[str] | None = None
branch_labels: str | Sequence[str] | None = None
depends_on: str | Sequence[str] | None = None


def upgrade() -> None:
    op.execute(sa.schema.CreateSequence(sa.Sequence("journal_seq", data_type=sa.BigInteger())))
    op.create_table(
        "game_event",
        sa.Column(
            "seq",
            sa.BigInteger(),
            server_default=sa.text("nextval('journal_seq')"),
            nullable=False,
        ),
        sa.Column("game_id", sa.Uuid(), nullable=False),
        sa.Column("type", sa.Text(), nullable=False),
        sa.Column(
            "payload",
            postgresql.JSONB(astext_type=sa.Text()),
            server_default=sa.text("'{}'"),
            nullable=False,
        ),
        sa.Column(
            "created_at",
            sa.DateTime(timezone=True),
            server_default=sa.text("now()"),
            nullable=False,
        ),
        sa.CheckConstraint(
            "type IN ('player_joined', 'player_left', 'tiles_neutralized', 'game_ending', "
            "'game_ended')",
            name=op.f("ck_game_event_type"),
        ),
        sa.PrimaryKeyConstraint("seq", name=op.f("pk_game_event")),
    )
    op.create_index("game_event_game_seq", "game_event", ["game_id", "seq"], unique=False)


def downgrade() -> None:
    op.drop_index("game_event_game_seq", table_name="game_event")
    op.drop_table("game_event")
    op.execute(sa.schema.DropSequence(sa.Sequence("journal_seq")))
