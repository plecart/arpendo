"""Le script d'administration qui révoque les sessions d'un compte (ADR ``backend-09``, décision 2).

Pas de back-office (cadrage §12.6) : une commande, dans le conteneur de l'``api`` —
``python -m arpendo_api.domains.compte.revocation <account_id>`` (``api/README.md``). Les sessions
vivantes passent à ``logout``, la seule raison de révocation qui n'est pas un remplacement
(``auth_session.revoked_reason``, ADR ``backend-10``, « Tables »). Le téléphone l'apprend à son
rafraîchissement suivant, son jeton d'accès à sa requête suivante.
"""

import argparse
import asyncio
import sys
import uuid
from datetime import UTC, datetime

import structlog
from sqlalchemy.ext.asyncio import AsyncSession

from arpendo_api.core.logs import configure_logging
from arpendo_api.core.resources import open_resources
from arpendo_api.core.settings import load_settings
from arpendo_api.domains.compte.models import AuthSession
from arpendo_api.domains.compte.sessions import revoke

_MODULE = "arpendo_api.domains.compte.revocation"
"""Le nom du module, en littéral : lancé par ``python -m``, ``__name__`` vaut ``__main__``, et
l'aide comme le logger le porteraient."""

log = structlog.get_logger(_MODULE)


async def revoke_account_sessions(
    session: AsyncSession, account_id: uuid.UUID, now: datetime
) -> int:
    """Révoque en ``logout`` les sessions vivantes de ce compte, et dit combien. Ne commet pas."""
    return await revoke(session, AuthSession.account_id == account_id, now, "logout")


def account_id_from(argv: list[str]) -> uuid.UUID:
    """Le compte nommé en argument ; un identifiant illisible arrête la commande, code 2."""
    parser = argparse.ArgumentParser(
        prog=f"python -m {_MODULE}",
        description="Révoque les sessions vivantes d'un compte (raison : logout).",
    )
    parser.add_argument("account_id", type=uuid.UUID, help="l'identifiant du compte, un UUID")
    account_id: uuid.UUID = parser.parse_args(argv).account_id
    return account_id


async def _main(account_id: uuid.UUID) -> None:
    """Réglages, journaux, puis la révocation, commise — l'ordre des autres points d'entrée."""
    settings = load_settings()
    configure_logging()
    async with open_resources(settings) as resources, resources.sessionmaker() as session:
        revoked = await revoke_account_sessions(session, account_id, datetime.now(UTC))
        await session.commit()
    log.info("auth.sessions_revoquees", account_id=str(account_id), sessions=revoked)


if __name__ == "__main__":
    asyncio.run(_main(account_id_from(sys.argv[1:])))
