"""Le pseudo (cadrage §5.1 ; ADR ``backend-10``, décisions 2 et 3) : son format, le filtre de
grossièretés, son empreinte, et son choix — une fois, unique sans la casse, jamais libéré."""

import hashlib
import re
import uuid
from collections.abc import Iterable
from pathlib import Path

from sqlalchemy import select, update
from sqlalchemy.dialects.postgresql import insert as pg_insert
from sqlalchemy.ext.asyncio import AsyncSession

from arpendo_api.domains.compte.models import PSEUDO_PATTERN, Account, PseudoClaim
from arpendo_api.domains.compte.sessions import SessionRefused

_FORMAT = re.compile(PSEUDO_PATTERN)

PROFANITIES_FILE = Path(__file__).with_name("grossieretes.txt")
"""La liste maison du filtre, en français et en anglais, versionnée avec l'``api`` et complétée
par le mainteneur (décision 3 de #154)."""

ANYWHERE_MIN_LENGTH = 4
"""Une entrée de cette longueur ou plus est refusée où qu'elle soit dans le pseudo ; une plus
courte, seulement comme segment entier."""

_SEGMENT_SEPARATORS = re.compile("[-_]")


def has_valid_format(pseudo: str) -> bool:
    """De 3 à 16 caractères ``A-Z``, ``a-z``, ``0-9``, ``-`` et ``_`` : le motif de la contrainte
    ``CHECK`` de ``account.pseudo``, en correspondance **entière** — le ``$`` de Python admet un
    saut de ligne final, ``fullmatch`` non."""
    return _FORMAT.fullmatch(pseudo) is not None


def load_profanities() -> tuple[str, ...]:
    """Les entrées du filtre, une par ligne, sans les lignes vides ni l'en-tête (``#``)."""
    lines = (line.strip() for line in PROFANITIES_FILE.read_text(encoding="utf-8").splitlines())
    return tuple(line for line in lines if line and not line.startswith("#"))


def is_profane(pseudo: str, entries: Iterable[str]) -> bool:
    """Dit si le pseudo, en minuscules, porte une entrée du filtre (décision 3 de #154).

    Une entrée de ``ANYWHERE_MIN_LENGTH`` lettres ou plus est refusée où qu'elle soit ; une plus
    courte ne l'est que comme segment entier, entre le début, la fin, ``-`` ou ``_`` : ``con``
    refuse ``gros-con``, pas ``Constance``.
    """
    lowered = pseudo.lower()
    segments = set(_SEGMENT_SEPARATORS.split(lowered))
    return any(
        entry in lowered if len(entry) >= ANYWHERE_MIN_LENGTH else entry in segments
        for entry in entries
    )


def pseudo_digest(pseudo: str) -> bytes:
    """``sha256(lower(pseudo))`` : la casse ne distingue pas deux pseudos (décision 2). Le jeu est
    ASCII, il n'y a donc pas de normalisation Unicode à choisir."""
    return hashlib.sha256(pseudo.lower().encode()).digest()


class PseudoRefused(Exception):
    """Un pseudo refusé, sous le code de ``PUT /v1/compte/pseudo`` (ADR ``backend-09``, décision 4).

    Attributs :
        code: ``pseudo_format``, ``pseudo_refuse``, ``pseudo_deja_choisi`` ou
            ``pseudo_indisponible``.
    """

    def __init__(self, code: str) -> None:
        super().__init__(code)
        self.code = code


def _check_text(pseudo: str, profanities: Iterable[str]) -> None:
    """Ce qui se juge sur le texte seul, sans la base, dans l'ordre : le format, puis le filtre.

    Raises:
        PseudoRefused: ``pseudo_format`` ou ``pseudo_refuse``.
    """
    if not has_valid_format(pseudo):
        raise PseudoRefused("pseudo_format")
    if is_profane(pseudo, profanities):
        raise PseudoRefused("pseudo_refuse")


async def check_availability(
    session: AsyncSession, pseudo: str, profanities: Iterable[str]
) -> None:
    """Dit, sans rien réserver ni lire de compte, si ce pseudo est libre — la saisie du §4.1 de
    la spec UX.

    Raises:
        PseudoRefused: ``pseudo_format``, ``pseudo_refuse`` ou ``pseudo_indisponible``.
    """
    _check_text(pseudo, profanities)
    claimed = select(PseudoClaim.digest).where(PseudoClaim.digest == pseudo_digest(pseudo))
    if await session.scalar(claimed) is not None:
        raise PseudoRefused("pseudo_indisponible")


async def choose_pseudo(
    session: AsyncSession, account_id: uuid.UUID, pseudo: str, profanities: Iterable[str]
) -> None:
    """Réserve l'empreinte du pseudo et le pose sur le compte, dans la transaction de l'appelant.

    Dans l'ordre : le format, le filtre, le compte qui a déjà un pseudo — lu sous verrou, deux
    choix du même compte se suivent —, puis l'empreinte. Un conflit sur sa clé, y compris avec un
    autre joueur qui valide en même temps et n'a pas encore commis, la rend indisponible (ADR
    ``backend-10``, décision 2). **N'écrit rien de définitif** : l'appelant commet.

    Raises:
        PseudoRefused: ``pseudo_format``, ``pseudo_refuse``, ``pseudo_deja_choisi`` ou
            ``pseudo_indisponible`` — rien n'est alors réservé.
        SessionRefused: ``inconnue``, si le compte a été supprimé depuis que la requête l'a lu — sa
            session est partie avec lui, en cascade.
    """
    _check_text(pseudo, profanities)
    locked = select(Account.pseudo).where(Account.id == account_id).with_for_update()
    account = (await session.execute(locked)).one_or_none()
    if account is None:
        raise SessionRefused("inconnue")
    if account.pseudo is not None:
        raise PseudoRefused("pseudo_deja_choisi")
    digest = pseudo_digest(pseudo)
    claimed = await session.scalar(
        pg_insert(PseudoClaim)
        .values(digest=digest)
        .on_conflict_do_nothing(index_elements=["digest"])
        .returning(PseudoClaim.digest)
    )
    if claimed is None:
        raise PseudoRefused("pseudo_indisponible")
    await session.execute(
        update(Account).where(Account.id == account_id).values(pseudo=pseudo, pseudo_digest=digest)
    )
