"""Le schéma du compte (ADR `backend-10`, « Tables ») : ce que les modèles déclarent, et ce que la
base migrée accepte et refuse."""

import secrets
import uuid
from collections.abc import AsyncIterator, Callable
from contextlib import AbstractContextManager, nullcontext

import pytest
from conftest import ddl, fabrique_de, table_de
from fastapi import FastAPI
from sqlalchemy import ColumnElement, delete, func, insert, select, update
from sqlalchemy.exc import DBAPIError, IntegrityError
from sqlalchemy.ext.asyncio import AsyncSession
from sqlalchemy.orm import DeclarativeBase
from sqlalchemy.schema import CreateIndex, CreateTable

from arpendo_api.domains.compte.models import Account, AuthIdentity, AuthSession, PseudoClaim

# ─── Ce que déclarent les modèles ─────────────────────────────────────────────

DDL_DE_L_ADR = [
    (PseudoClaim, "CONSTRAINT pk_pseudo_claim PRIMARY KEY (digest)"),
    (PseudoClaim, "CONSTRAINT ck_pseudo_claim_digest_length CHECK (octet_length(digest) = 32)"),
    (Account, "CONSTRAINT pk_account PRIMARY KEY (id)"),
    (Account, "status TEXT DEFAULT 'active' NOT NULL"),
    (Account, "created_at TIMESTAMP WITH TIME ZONE DEFAULT now() NOT NULL"),
    (Account, "CONSTRAINT ck_account_pseudo_format CHECK (pseudo ~ '^[A-Za-z0-9_-]{3,16}$')"),
    (Account, "CONSTRAINT ck_account_status CHECK (status IN ('active', 'banned'))"),
    (
        Account,
        "CONSTRAINT ck_account_pseudo_with_digest "
        "CHECK ((pseudo IS NULL) = (pseudo_digest IS NULL))",
    ),
    (AuthIdentity, "CONSTRAINT pk_auth_identity PRIMARY KEY (provider, provider_user_id)"),
    (AuthIdentity, "created_at TIMESTAMP WITH TIME ZONE DEFAULT now() NOT NULL"),
    (AuthIdentity, "CONSTRAINT ck_auth_identity_provider CHECK (provider IN ('google'))"),
    (
        AuthIdentity,
        "CONSTRAINT ck_auth_identity_provider_user_id_length "
        "CHECK (length(provider_user_id) BETWEEN 1 AND 255)",
    ),
    (AuthSession, "CONSTRAINT pk_auth_session PRIMARY KEY (id)"),
    (AuthSession, "created_at TIMESTAMP WITH TIME ZONE DEFAULT now() NOT NULL"),
    (AuthSession, "last_refreshed_at TIMESTAMP WITH TIME ZONE DEFAULT now() NOT NULL"),
    (
        AuthSession,
        "CONSTRAINT ck_auth_session_refresh_digest_length "
        "CHECK (octet_length(refresh_digest) = 32)",
    ),
    (
        AuthSession,
        "CONSTRAINT ck_auth_session_revoked_reason "
        "CHECK (revoked_reason IN ('logout', 'replaced'))",
    ),
    (
        AuthSession,
        "CONSTRAINT ck_auth_session_revoked_with_reason "
        "CHECK ((revoked_at IS NULL) = (revoked_reason IS NULL))",
    ),
]
"""Ce que l'ADR écrit, compilé depuis les modèles : la migration n'est pas seule à le dire.

La comparaison des modèles au schéma migré (`test_migrations.py`) ne voit ni les `CHECK`, ni les
défauts, ni la clause `WHERE` d'un index partiel, ni les colonnes d'une clé primaire ; les tests de
la base, plus bas, n'éprouvent que la migration. Ces fragments, en littéraux, tiennent l'autre
côté.
"""


@pytest.mark.parametrize(("modele", "fragment"), DDL_DE_L_ADR)
def test_le_modele_porte_le_ddl_de_l_adr(modele: type[DeclarativeBase], fragment: str) -> None:
    assert fragment in ddl(CreateTable(table_de(modele)))


def test_le_modele_porte_l_index_partiel_des_sessions_vivantes() -> None:
    (index,) = table_de(AuthSession).indexes

    assert ddl(CreateIndex(index)) == (
        "CREATE UNIQUE INDEX auth_session_vivante ON auth_session (account_id) "
        "WHERE revoked_at IS NULL"
    )


# ─── Écrire dans la base migrée ───────────────────────────────────────────────


@pytest.fixture
async def transaction(app: FastAPI) -> AsyncIterator[AsyncSession]:
    """Une session jamais commise : en se fermant, elle annule tout ce que le test a écrit.

    La base est partagée par toute la suite : rien de ce qu'un test écrit n'y reste, ni n'est vu
    d'un autre test pendant qu'il tourne.
    """
    async with fabrique_de(app)() as session:
        yield session


def attendu(
    refus: str | None, erreur: type[DBAPIError] = IntegrityError
) -> AbstractContextManager[object]:
    """Le refus de la base, reconnu à ce qu'il nomme — ou rien, pour une écriture acceptée.

    Une contrainte se nomme dans son refus, le déclencheur par son message : un refus venu d'une
    autre règle que celle du cas laisse le test rouge.
    """
    return nullcontext() if refus is None else pytest.raises(erreur, match=refus)


IMMUABLE = "pseudo immuable"
"""Le message du déclencheur `account_pseudo_immuable` — un refus hors de toute contrainte."""


def empreinte(taille: int = 32) -> bytes:
    """Une empreinte neuve, qu'aucun autre test ne porte."""
    return secrets.token_bytes(taille)


async def reserver(transaction: AsyncSession, taille: int = 32) -> bytes:
    """Réserve une empreinte neuve dans `pseudo_claim`, et la rend."""
    digest = empreinte(taille)
    await transaction.execute(insert(PseudoClaim).values(digest=digest))
    return digest


async def creer_compte(transaction: AsyncSession, **valeurs: object) -> uuid.UUID:
    """Insère un compte — sans pseudo, sauf à le passer — et rend l'identifiant qu'il a reçu."""
    resultat = await transaction.execute(insert(Account).values(**valeurs).returning(Account.id))
    return resultat.scalar_one()


async def modifier_compte(
    transaction: AsyncSession, account_id: uuid.UUID, **valeurs: object
) -> None:
    """Un `UPDATE` qui nomme les colonnes passées, même inchangées — ce que voit le déclencheur."""
    await transaction.execute(update(Account).where(Account.id == account_id).values(**valeurs))


async def lier_identite(
    transaction: AsyncSession, account_id: uuid.UUID, **valeurs: object
) -> None:
    """Lie au compte une identité Google, d'un `sub` neuf — sauf à passer l'un ou l'autre."""
    ligne = {"provider": "google", "provider_user_id": secrets.token_hex(8), **valeurs}
    await transaction.execute(insert(AuthIdentity).values(account_id=account_id, **ligne))


async def ouvrir_session(
    transaction: AsyncSession, account_id: uuid.UUID, **valeurs: object
) -> None:
    """Ouvre au compte une session vivante, d'empreinte neuve — sauf à passer d'autres colonnes."""
    ligne = {"refresh_digest": empreinte(), **valeurs}
    await transaction.execute(insert(AuthSession).values(account_id=account_id, **ligne))


async def compter(transaction: AsyncSession, condition: ColumnElement[bool]) -> int:
    """Les lignes qui remplissent la condition ; la table se déduit de ses colonnes."""
    resultat = await transaction.execute(select(func.count()).where(condition))
    return int(resultat.scalar_one())


# ─── pseudo_claim ─────────────────────────────────────────────────────────────


@pytest.mark.parametrize(
    ("taille", "contrainte"),
    [
        (31, "ck_pseudo_claim_digest_length"),
        (32, None),
        (33, "ck_pseudo_claim_digest_length"),
    ],
)
async def test_une_empreinte_de_pseudo_fait_32_octets(
    transaction: AsyncSession, taille: int, contrainte: str | None
) -> None:
    """Un SHA-256 de `lower(pseudo)`."""
    with attendu(contrainte):
        await reserver(transaction, taille)


async def test_une_empreinte_de_pseudo_ne_se_reserve_qu_une_fois(
    transaction: AsyncSession,
) -> None:
    """Le conflit qui rend `pseudo_indisponible`, deux joueurs simultanés compris (décision 2)."""
    digest = await reserver(transaction)

    with attendu("pk_pseudo_claim"):
        await transaction.execute(insert(PseudoClaim).values(digest=digest))


# ─── account ──────────────────────────────────────────────────────────────────


async def test_un_compte_qui_tait_tout_recoit_un_uuidv7_le_statut_actif_et_sa_date(
    transaction: AsyncSession,
) -> None:
    """L'identifiant vient du modèle (`uuid7`), le statut et la date de la base."""
    resultat = await transaction.execute(
        insert(Account).returning(Account.id, Account.status, Account.created_at)
    )
    identifiant, statut, cree_le = resultat.one()

    assert identifiant.version == 7
    assert statut == "active"
    assert cree_le.tzinfo is not None


@pytest.mark.parametrize(
    ("pseudo", "contrainte"),
    [
        ("abc", None),
        ("abcdefghijklmnop", None),
        ("ABC", None),
        ("123", None),
        ("___", None),
        ("---", None),
        ("ab", "ck_account_pseudo_format"),
        ("abcdefghijklmnopq", "ck_account_pseudo_format"),
        ("abé", "ck_account_pseudo_format"),
        ("ab c", "ck_account_pseudo_format"),
        ("abc\n", "ck_account_pseudo_format"),
    ],
)
async def test_le_pseudo_suit_le_motif_de_l_adr(
    transaction: AsyncSession, pseudo: str, contrainte: str | None
) -> None:
    """3 et 16 caractères, chaque classe seule ; 2 et 17, `é`, l'espace, le saut de ligne final.

    Le `$` de Python s'arrête avant un saut de ligne final ; celui de PostgreSQL, non : c'est la
    base qui juge, quoi que la couche de services ait vérifié avant elle.
    """
    digest = await reserver(transaction)

    with attendu(contrainte):
        await creer_compte(transaction, pseudo=pseudo, pseudo_digest=digest)


@pytest.mark.parametrize(
    ("pseudo", "reserve", "contrainte"),
    [
        (None, False, None),
        ("Joueur", True, None),
        ("Joueur", False, "ck_account_pseudo_with_digest"),
        (None, True, "ck_account_pseudo_with_digest"),
    ],
    ids=["ni-l-un-ni-l-autre", "les-deux", "pseudo-seul", "empreinte-seule"],
)
async def test_pseudo_et_empreinte_sont_nuls_ensemble_ou_poses_ensemble(
    transaction: AsyncSession, pseudo: str | None, reserve: bool, contrainte: str | None
) -> None:
    digest = await reserver(transaction) if reserve else None

    with attendu(contrainte):
        await creer_compte(transaction, pseudo=pseudo, pseudo_digest=digest)


async def test_l_empreinte_d_un_compte_doit_etre_reservee(transaction: AsyncSession) -> None:
    """Témoin : le cas « les-deux » ci-dessus, dont l'empreinte est réservée."""
    with attendu("fk_account_pseudo_digest_pseudo_claim"):
        await creer_compte(transaction, pseudo="Joueur", pseudo_digest=empreinte())


async def test_une_empreinte_ne_sert_qu_a_un_compte(transaction: AsyncSession) -> None:
    digest = await reserver(transaction)
    await creer_compte(transaction, pseudo="Joueur", pseudo_digest=digest)

    with attendu("uq_account_pseudo_digest"):
        await creer_compte(transaction, pseudo="joueur", pseudo_digest=digest)


@pytest.mark.parametrize(
    ("statut", "contrainte"),
    [
        ("active", None),
        ("banned", None),
        ("deleted", "ck_account_status"),
        ("Active", "ck_account_status"),
    ],
)
async def test_le_statut_d_un_compte_est_actif_ou_banni(
    transaction: AsyncSession, statut: str, contrainte: str | None
) -> None:
    with attendu(contrainte):
        await creer_compte(transaction, status=statut)


# ─── Le déclencheur account_pseudo_immuable ───────────────────────────────────


async def test_un_pseudo_se_pose_une_fois_sur_un_compte_qui_n_en_a_pas(
    transaction: AsyncSession,
) -> None:
    account_id = await creer_compte(transaction)
    await modifier_compte(
        transaction, account_id, pseudo="Joueur", pseudo_digest=await reserver(transaction)
    )
    autre = await reserver(transaction)

    with attendu(IMMUABLE, DBAPIError):
        await modifier_compte(transaction, account_id, pseudo="Autre", pseudo_digest=autre)


Modification = Callable[[bytes, bytes], dict[str, object]]
"""Les colonnes d'un `UPDATE`, à partir de l'empreinte du compte et d'une autre, réservée."""


@pytest.mark.parametrize(
    ("modification", "refus"),
    [
        pytest.param(lambda _, __: {"pseudo": "joueur"}, IMMUABLE, id="pseudo-change-de-casse"),
        pytest.param(lambda _, autre: {"pseudo_digest": autre}, IMMUABLE, id="empreinte-seule"),
        pytest.param(
            lambda _, __: {"pseudo": None, "pseudo_digest": None}, IMMUABLE, id="retour-a-null"
        ),
        pytest.param(
            lambda digest, _: {"pseudo": "Joueur", "pseudo_digest": digest},
            None,
            id="reecriture-a-l-identique",
        ),
        pytest.param(lambda _, __: {"status": "banned"}, None, id="autre-colonne"),
    ],
)
async def test_un_pseudo_pose_ne_change_plus(
    transaction: AsyncSession, modification: Modification, refus: str | None
) -> None:
    """Chaque changement que refuse le déclencheur, et ce qu'il laisse passer.

    La casse changée garde la même empreinte, et le retour à `NULL` respecte la contrainte de
    paire : seul le déclencheur refuse l'un et l'autre.
    """
    digest = await reserver(transaction)
    account_id = await creer_compte(transaction, pseudo="Joueur", pseudo_digest=digest)
    autre = await reserver(transaction)

    with attendu(refus, DBAPIError):
        await modifier_compte(transaction, account_id, **modification(digest, autre))


# ─── auth_identity ────────────────────────────────────────────────────────────


@pytest.mark.parametrize(
    ("fournisseur", "contrainte"),
    [
        ("google", None),
        ("apple", "ck_auth_identity_provider"),
        ("Google", "ck_auth_identity_provider"),
    ],
)
async def test_le_fournisseur_d_une_identite_est_google(
    transaction: AsyncSession, fournisseur: str, contrainte: str | None
) -> None:
    account_id = await creer_compte(transaction)

    with attendu(contrainte):
        await lier_identite(transaction, account_id, provider=fournisseur)


@pytest.mark.parametrize(
    ("longueur", "contrainte"),
    [
        (0, "ck_auth_identity_provider_user_id_length"),
        (1, None),
        (255, None),
        (256, "ck_auth_identity_provider_user_id_length"),
    ],
)
async def test_le_sub_d_une_identite_fait_de_1_a_255_caracteres(
    transaction: AsyncSession, longueur: int, contrainte: str | None
) -> None:
    account_id = await creer_compte(transaction)

    with attendu(contrainte):
        await lier_identite(transaction, account_id, provider_user_id="x" * longueur)


async def test_un_compte_n_a_qu_une_identite_par_fournisseur(transaction: AsyncSession) -> None:
    account_id = await creer_compte(transaction)
    await lier_identite(transaction, account_id)

    with attendu("uq_auth_identity_account_id_provider"):
        await lier_identite(transaction, account_id)


async def test_un_sub_ne_mene_qu_a_un_compte(transaction: AsyncSession) -> None:
    sub = secrets.token_hex(8)
    await lier_identite(transaction, await creer_compte(transaction), provider_user_id=sub)

    with attendu("pk_auth_identity"):
        await lier_identite(transaction, await creer_compte(transaction), provider_user_id=sub)


# ─── auth_session ─────────────────────────────────────────────────────────────


async def test_une_session_qui_tait_tout_recoit_un_uuidv7_et_ses_dates_et_vit(
    transaction: AsyncSession,
) -> None:
    resultat = await transaction.execute(
        insert(AuthSession)
        .values(account_id=await creer_compte(transaction), refresh_digest=empreinte())
        .returning(
            AuthSession.id,
            AuthSession.created_at,
            AuthSession.last_refreshed_at,
            AuthSession.revoked_at,
        )
    )
    identifiant, creee_le, rafraichie_le, revoquee_le = resultat.one()

    assert identifiant.version == 7
    assert creee_le.tzinfo is not None
    assert rafraichie_le == creee_le
    assert revoquee_le is None


@pytest.mark.parametrize(
    ("taille", "contrainte"),
    [
        (31, "ck_auth_session_refresh_digest_length"),
        (32, None),
        (33, "ck_auth_session_refresh_digest_length"),
    ],
)
async def test_l_empreinte_d_un_jeton_de_rafraichissement_fait_32_octets(
    transaction: AsyncSession, taille: int, contrainte: str | None
) -> None:
    account_id = await creer_compte(transaction)

    with attendu(contrainte):
        await ouvrir_session(transaction, account_id, refresh_digest=empreinte(taille))


async def test_l_empreinte_d_un_jeton_de_rafraichissement_est_unique(
    transaction: AsyncSession,
) -> None:
    digest = empreinte()
    await ouvrir_session(transaction, await creer_compte(transaction), refresh_digest=digest)

    with attendu("uq_auth_session_refresh_digest"):
        await ouvrir_session(transaction, await creer_compte(transaction), refresh_digest=digest)


@pytest.mark.parametrize(
    ("premiere", "contrainte"),
    [
        ({}, "auth_session_vivante"),
        ({"revoked_at": func.now(), "revoked_reason": "replaced"}, None),
    ],
    ids=["deux-vivantes", "une-revoquee-une-vivante"],
)
async def test_un_compte_n_a_qu_une_session_vivante(
    transaction: AsyncSession, premiere: dict[str, object], contrainte: str | None
) -> None:
    """La connexion révoque l'ancienne (`replaced`) avant d'ouvrir la nouvelle (ADR 09)."""
    account_id = await creer_compte(transaction)
    await ouvrir_session(transaction, account_id, **premiere)

    with attendu(contrainte):
        await ouvrir_session(transaction, account_id)


@pytest.mark.parametrize(
    ("revoquee_le", "raison", "contrainte"),
    [
        (None, None, None),
        (func.now(), "logout", None),
        (func.now(), None, "ck_auth_session_revoked_with_reason"),
        (None, "logout", "ck_auth_session_revoked_with_reason"),
    ],
    ids=["vivante", "revoquee-avec-raison", "date-sans-raison", "raison-sans-date"],
)
async def test_une_revocation_porte_sa_date_et_sa_raison_ensemble(
    transaction: AsyncSession, revoquee_le: object, raison: str | None, contrainte: str | None
) -> None:
    account_id = await creer_compte(transaction)

    with attendu(contrainte):
        await ouvrir_session(transaction, account_id, revoked_at=revoquee_le, revoked_reason=raison)


@pytest.mark.parametrize(
    ("raison", "contrainte"),
    [
        ("logout", None),
        ("replaced", None),
        ("expired", "ck_auth_session_revoked_reason"),
        ("Logout", "ck_auth_session_revoked_reason"),
    ],
)
async def test_une_session_se_revoque_par_deconnexion_ou_remplacement(
    transaction: AsyncSession, raison: str, contrainte: str | None
) -> None:
    """L'expiration n'est pas une révocation : elle se lit sur `last_refreshed_at`."""
    account_id = await creer_compte(transaction)

    with attendu(contrainte):
        await ouvrir_session(transaction, account_id, revoked_at=func.now(), revoked_reason=raison)


# ─── La suppression ───────────────────────────────────────────────────────────


async def test_supprimer_un_compte_emporte_ses_identites_et_sessions_et_garde_son_empreinte(
    transaction: AsyncSession,
) -> None:
    """Le `DELETE FROM account` de la suppression (ADR `backend-10`, décision 5, point 5)."""
    digest = await reserver(transaction)
    account_id = await creer_compte(transaction, pseudo="Joueur", pseudo_digest=digest)
    await lier_identite(transaction, account_id)
    await ouvrir_session(transaction, account_id)

    await transaction.execute(delete(Account).where(Account.id == account_id))

    restes = [
        await compter(transaction, AuthIdentity.account_id == account_id),
        await compter(transaction, AuthSession.account_id == account_id),
        await compter(transaction, PseudoClaim.digest == digest),
    ]
    assert restes == [0, 0, 1]
