"""Comptes et sessions — les tables du compte, son déclencheur et son index (ADR `backend-10`).

`pseudo_claim`, `account`, `auth_identity` et `auth_session`, avec colonnes, contraintes et index
de l'ADR (« Tables »). Les noms que l'ADR ne donne pas suivent les conventions de `db.base` ;
l'index partiel garde le sien, `auth_session_vivante`.

Les listes fermées et le motif du pseudo sont écrits en littéraux, et non lus dans
`domains.compte.models` : une migration est l'instantané de ce qu'elle a construit. La fonction
et le déclencheur sont le SQL de l'ADR, mot pour mot, une instruction par appel — asyncpg n'en
prépare qu'une à la fois.

La descente retire la fonction après les tables : `DROP TABLE account` emporte le déclencheur,
jamais la fonction qu'il appelle.

Révision : f3e1544516d6
Précédente : fd46b4ed367d
Créée le : 2026-12-15
"""

from collections.abc import Sequence

import sqlalchemy as sa
from alembic import op

revision: str = "f3e1544516d6"
down_revision: str | Sequence[str] | None = "fd46b4ed367d"
branch_labels: str | Sequence[str] | None = None
depends_on: str | Sequence[str] | None = None


PSEUDO_IMMUABLE_FUNCTION = """
CREATE FUNCTION account_pseudo_immuable() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    IF OLD.pseudo IS NOT NULL AND (NEW.pseudo IS DISTINCT FROM OLD.pseudo
                                   OR NEW.pseudo_digest IS DISTINCT FROM OLD.pseudo_digest) THEN
        RAISE EXCEPTION 'pseudo immuable';
    END IF;
    RETURN NEW;
END $$;
"""

PSEUDO_IMMUABLE_TRIGGER = """
CREATE TRIGGER account_pseudo_immuable BEFORE UPDATE OF pseudo, pseudo_digest ON account
    FOR EACH ROW EXECUTE FUNCTION account_pseudo_immuable();
"""


def upgrade() -> None:
    op.create_table(
        "pseudo_claim",
        sa.Column("digest", sa.LargeBinary(), nullable=False),
        sa.CheckConstraint("octet_length(digest) = 32", name=op.f("ck_pseudo_claim_digest_length")),
        sa.PrimaryKeyConstraint("digest", name=op.f("pk_pseudo_claim")),
    )
    op.create_table(
        "account",
        sa.Column("id", sa.Uuid(), nullable=False),
        sa.Column("pseudo", sa.Text(), nullable=True),
        sa.Column("pseudo_digest", sa.LargeBinary(), nullable=True),
        sa.Column("status", sa.Text(), server_default=sa.text("'active'"), nullable=False),
        sa.Column(
            "created_at",
            sa.DateTime(timezone=True),
            server_default=sa.text("now()"),
            nullable=False,
        ),
        sa.CheckConstraint(
            "pseudo ~ '^[A-Za-z0-9_-]{3,16}$'", name=op.f("ck_account_pseudo_format")
        ),
        sa.CheckConstraint("status IN ('active', 'banned')", name=op.f("ck_account_status")),
        sa.CheckConstraint(
            "(pseudo IS NULL) = (pseudo_digest IS NULL)",
            name=op.f("ck_account_pseudo_with_digest"),
        ),
        sa.ForeignKeyConstraint(
            ["pseudo_digest"],
            ["pseudo_claim.digest"],
            name=op.f("fk_account_pseudo_digest_pseudo_claim"),
        ),
        sa.PrimaryKeyConstraint("id", name=op.f("pk_account")),
        sa.UniqueConstraint("pseudo_digest", name=op.f("uq_account_pseudo_digest")),
    )
    op.execute(PSEUDO_IMMUABLE_FUNCTION)
    op.execute(PSEUDO_IMMUABLE_TRIGGER)
    op.create_table(
        "auth_identity",
        sa.Column("provider", sa.Text(), nullable=False),
        sa.Column("provider_user_id", sa.Text(), nullable=False),
        sa.Column("account_id", sa.Uuid(), nullable=False),
        sa.Column(
            "created_at",
            sa.DateTime(timezone=True),
            server_default=sa.text("now()"),
            nullable=False,
        ),
        sa.CheckConstraint("provider IN ('google')", name=op.f("ck_auth_identity_provider")),
        sa.CheckConstraint(
            "length(provider_user_id) BETWEEN 1 AND 255",
            name=op.f("ck_auth_identity_provider_user_id_length"),
        ),
        sa.ForeignKeyConstraint(
            ["account_id"],
            ["account.id"],
            name=op.f("fk_auth_identity_account_id_account"),
            ondelete="CASCADE",
        ),
        sa.PrimaryKeyConstraint("provider", "provider_user_id", name=op.f("pk_auth_identity")),
        sa.UniqueConstraint(
            "account_id", "provider", name=op.f("uq_auth_identity_account_id_provider")
        ),
    )
    op.create_table(
        "auth_session",
        sa.Column("id", sa.Uuid(), nullable=False),
        sa.Column("account_id", sa.Uuid(), nullable=False),
        sa.Column("refresh_digest", sa.LargeBinary(), nullable=False),
        sa.Column(
            "created_at",
            sa.DateTime(timezone=True),
            server_default=sa.text("now()"),
            nullable=False,
        ),
        sa.Column(
            "last_refreshed_at",
            sa.DateTime(timezone=True),
            server_default=sa.text("now()"),
            nullable=False,
        ),
        sa.Column("revoked_at", sa.DateTime(timezone=True), nullable=True),
        sa.Column("revoked_reason", sa.Text(), nullable=True),
        sa.CheckConstraint(
            "octet_length(refresh_digest) = 32",
            name=op.f("ck_auth_session_refresh_digest_length"),
        ),
        sa.CheckConstraint(
            "revoked_reason IN ('logout', 'replaced')",
            name=op.f("ck_auth_session_revoked_reason"),
        ),
        sa.CheckConstraint(
            "(revoked_at IS NULL) = (revoked_reason IS NULL)",
            name=op.f("ck_auth_session_revoked_with_reason"),
        ),
        sa.ForeignKeyConstraint(
            ["account_id"],
            ["account.id"],
            name=op.f("fk_auth_session_account_id_account"),
            ondelete="CASCADE",
        ),
        sa.PrimaryKeyConstraint("id", name=op.f("pk_auth_session")),
        sa.UniqueConstraint("refresh_digest", name=op.f("uq_auth_session_refresh_digest")),
    )
    op.create_index(
        "auth_session_vivante",
        "auth_session",
        ["account_id"],
        unique=True,
        postgresql_where=sa.text("revoked_at IS NULL"),
    )


def downgrade() -> None:
    op.drop_index("auth_session_vivante", table_name="auth_session")
    op.drop_table("auth_session")
    op.drop_table("auth_identity")
    op.drop_table("account")
    op.drop_table("pseudo_claim")
    op.execute("DROP FUNCTION account_pseudo_immuable()")
