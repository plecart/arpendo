"""Les tables du compte (ADR ``backend-10``, « Tables ») : pseudos, comptes, identités, sessions.

Les règles de l'ADR sont des contraintes de la base, que la migration pose et que les modèles
répètent : elles tiennent quel que soit l'écrivain — route, script d'administration, migration.
Les listes fermées et le motif du pseudo sont des constantes, lues par ces contraintes : en changer
une valeur, c'est aussi une migration qui remplace la contrainte.
"""

import uuid
from datetime import datetime

from sqlalchemy import CheckConstraint, ForeignKey, Index, UniqueConstraint, column, func, text
from sqlalchemy.orm import Mapped, mapped_column

from arpendo_api.db.base import Base
from arpendo_api.db.ids import uuid7

DIGEST_SIZE = 32
"""La taille d'une empreinte SHA-256, en octets — celle d'un pseudo comme d'un jeton."""

PSEUDO_PATTERN = "^[A-Za-z0-9_-]{3,16}$"
"""Le motif d'un pseudo (cadrage §5.1) : de 3 à 16 lettres ASCII, chiffres, tirets et soulignés."""

ACCOUNT_STATUSES = ("active", "banned")
"""Les statuts d'un compte ; `banned` est vérifié à l'authentification (cadrage §12.6)."""

GOOGLE = "google"

AUTH_PROVIDERS = (GOOGLE,)
"""Les fournisseurs d'identité (cadrage §12.1) : Google seul, Apple viendra s'y ajouter."""

REVOKED_REASONS = ("logout", "replaced")
"""Les raisons d'une révocation : la déconnexion, ou une connexion plus récente (ADR 09)."""


class PseudoClaim(Base):
    """Une forme de pseudo attribuée un jour : son empreinte seule, sans texte ni compte.

    Jamais supprimée, même avec le compte (cadrage §5.1) : c'est elle qui empêche de reprendre un
    pseudo. La règle tient par convention : aucune contrainte de la base ne refuse le `DELETE`
    d'une empreinte qu'aucun compte ne porte plus. Choisir un pseudo, c'est l'insérer ici et la
    poser sur le compte, dans une même transaction ; un conflit de clé est un pseudo indisponible
    (décision 2).

    Attributs :
        digest: ``sha256(lower(pseudo))`` — la casse ne distingue pas deux pseudos.
    """

    __tablename__ = "pseudo_claim"
    __table_args__ = (
        CheckConstraint(func.octet_length(column("digest")) == DIGEST_SIZE, name="digest_length"),
    )

    digest: Mapped[bytes] = mapped_column(primary_key=True)


class Account(Base):
    """Le compte d'un joueur, né à sa première connexion, sans pseudo.

    Le pseudo passe de ``NULL`` à une valeur une seule fois : le déclencheur
    ``account_pseudo_immuable`` de la migration refuse ensuite tout changement de ``pseudo`` ou de
    ``pseudo_digest`` (décision 3). Il vit dans la migration seule : le schéma ne se construit que
    par les migrations, jamais depuis les modèles.

    Attributs :
        id: un UUIDv7, tiré côté Python.
        pseudo: le pseudo tel que le joueur l'a écrit, ou ``NULL`` avant son choix.
        pseudo_digest: son empreinte, réservée dans ``pseudo_claim`` — nulle ou posée avec lui.
        status: l'un de ``ACCOUNT_STATUSES``, ``active`` par défaut.
        created_at: l'instant de la création, posé par la base.
        safety_warning_read_at: la première lecture de l'avertissement « Joue prudemment » (spec
            UX §6), ``NULL`` avant elle.
    """

    __tablename__ = "account"
    __table_args__ = (
        CheckConstraint(column("pseudo").regexp_match(PSEUDO_PATTERN), name="pseudo_format"),
        CheckConstraint(column("status").in_(ACCOUNT_STATUSES), name="status"),
        CheckConstraint(
            column("pseudo").is_(None) == column("pseudo_digest").is_(None),
            name="pseudo_with_digest",
        ),
    )

    id: Mapped[uuid.UUID] = mapped_column(primary_key=True, default=uuid7)
    pseudo: Mapped[str | None]
    pseudo_digest: Mapped[bytes | None] = mapped_column(
        ForeignKey("pseudo_claim.digest"), unique=True
    )
    status: Mapped[str] = mapped_column(server_default=text("'active'"))
    created_at: Mapped[datetime] = mapped_column(server_default=func.now())
    safety_warning_read_at: Mapped[datetime | None]


class AuthIdentity(Base):
    """Une identité de connexion liée à un compte : une par fournisseur, un compte par identité.

    Supprimée avec son compte (décision 5).

    Attributs :
        provider: l'un de ``AUTH_PROVIDERS``.
        provider_user_id: l'identifiant du joueur chez le fournisseur — le ``sub`` de Google, de 1
            à 255 caractères.
        account_id: le compte.
        created_at: l'instant de la liaison, posé par la base.
    """

    __tablename__ = "auth_identity"
    __table_args__ = (
        CheckConstraint(column("provider").in_(AUTH_PROVIDERS), name="provider"),
        CheckConstraint(
            func.length(column("provider_user_id")).between(1, 255), name="provider_user_id_length"
        ),
        UniqueConstraint("account_id", "provider"),
    )

    provider: Mapped[str] = mapped_column(primary_key=True)
    provider_user_id: Mapped[str] = mapped_column(primary_key=True)
    account_id: Mapped[uuid.UUID] = mapped_column(ForeignKey("account.id", ondelete="CASCADE"))
    created_at: Mapped[datetime] = mapped_column(server_default=func.now())


class AuthSession(Base):
    """Une session d'un compte, que tient son jeton de rafraîchissement (ADR ``backend-09``).

    Une seule session vivante — non révoquée — par compte : l'index partiel
    ``auth_session_vivante`` le tient, et la connexion révoque l'ancienne avant d'ouvrir la
    nouvelle. L'expiration n'est pas une révocation : elle se lit sur ``last_refreshed_at``.
    Supprimée avec son compte (décision 5).

    Attributs :
        id: un UUIDv7, tiré côté Python — la revendication ``sid`` du jeton d'accès.
        account_id: le compte.
        refresh_digest: l'empreinte SHA-256 du jeton de rafraîchissement, jamais le jeton.
        created_at: l'ouverture, posée par la base.
        last_refreshed_at: le dernier rafraîchissement, l'ouverture à défaut.
        revoked_at: l'instant de la révocation, ``NULL`` tant que la session vit.
        revoked_reason: l'un de ``REVOKED_REASONS`` — nulle avec ``revoked_at``, posée avec lui.
    """

    __tablename__ = "auth_session"
    __table_args__ = (
        CheckConstraint(
            func.octet_length(column("refresh_digest")) == DIGEST_SIZE,
            name="refresh_digest_length",
        ),
        CheckConstraint(column("revoked_reason").in_(REVOKED_REASONS), name="revoked_reason"),
        CheckConstraint(
            column("revoked_at").is_(None) == column("revoked_reason").is_(None),
            name="revoked_with_reason",
        ),
        Index(
            "auth_session_vivante",
            "account_id",
            unique=True,
            postgresql_where=column("revoked_at").is_(None),
        ),
    )

    id: Mapped[uuid.UUID] = mapped_column(primary_key=True, default=uuid7)
    account_id: Mapped[uuid.UUID] = mapped_column(ForeignKey("account.id", ondelete="CASCADE"))
    refresh_digest: Mapped[bytes] = mapped_column(unique=True)
    created_at: Mapped[datetime] = mapped_column(server_default=func.now())
    last_refreshed_at: Mapped[datetime] = mapped_column(server_default=func.now())
    revoked_at: Mapped[datetime | None]
    revoked_reason: Mapped[str | None]
