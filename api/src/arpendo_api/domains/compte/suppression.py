"""La suppression du compte (ADR ``backend-10``, décisions 5 à 7) : un service, deux entrées — l'app
et la page web."""

import uuid
from datetime import datetime

from sqlalchemy import delete, select, update
from sqlalchemy.ext.asyncio import AsyncSession

from arpendo_api.domains.compte.models import GOOGLE, Account, AuthIdentity
from arpendo_api.domains.partie.models import (
    ACTIVE,
    Game,
    GameResult,
    PlayerGame,
    PlayerStatistics,
)
from arpendo_api.domains.partie.participation import active_game, leave_game
from arpendo_api.domains.territoire.models import PositionBatch


async def delete_account(session: AsyncSession, account_id: uuid.UUID, now: datetime) -> None:
    """Le service ``supprimer_compte`` de l'ADR ``backend-10``, décision 5 : une transaction, celle
    de l'appelant, qui commet.

    1. Le verrou du compte (``FOR UPDATE``).
    2. Le verrou de ses parties actives, dans l'ordre de leur identifiant : deux suppressions
       simultanées ne s'interbloquent pas. Sans regarder ``ends_at`` : un lot arrivé juste avant le
       terme peut être encore en vol, et écrirait ses positions après l'effacement.
    3. Le départ définitif de sa partie active à ``now``. Une partie finie à ``now``, ou close
       avant que l'étape 2 ne la tienne, ne se quitte plus : la participation y reste ``active``.
    4. L'effacement de ses lots de positions, dans toutes ses participations. Une instruction à
       part : elle voit le lot que le verrou a attendu.
    5. Son pseudo retiré de ses lignes d'instantané, dont les tuiles et les points restent, et
       l'effacement de ses statistiques de joueur ; celles de la partie, anonymes, restent. À part
       aussi : elles voient les lignes de la clôture que le verrou a attendue.
    6. ``DELETE FROM account`` : ses identités (le ``sub``) et ses sessions partent en cascade ;
       ``pseudo_claim`` reste — une empreinte sans texte ni compte, qui empêche de reprendre le
       pseudo. Ses participations restent, sans compte : leur clé étrangère vide
       ``player_game.account_id``.

    Les captures et les verrous de vol restent avec les participations ; les tuiles de celle qui
    vient de partir se libèrent ensuite, au worker.
    """
    await session.execute(select(Account.id).where(Account.id == account_id).with_for_update())
    await session.execute(
        select(Game.id)
        .join(PlayerGame, PlayerGame.game_id == Game.id)
        .where(
            PlayerGame.account_id == account_id,
            PlayerGame.status == ACTIVE,
            Game.status == ACTIVE,
        )
        .order_by(Game.id)
        .with_for_update(of=Game)
    )
    game = await active_game(session, account_id, now)
    if game is not None:
        await leave_game(session, account_id, game.id, now)
    own_player_games = select(PlayerGame.id).where(PlayerGame.account_id == account_id)
    await session.execute(
        delete(PositionBatch).where(PositionBatch.player_game_id.in_(own_player_games))
    )
    await session.execute(
        update(GameResult)
        .where(GameResult.player_game_id.in_(own_player_games))
        .values(pseudo=None)
    )
    await session.execute(
        delete(PlayerStatistics).where(PlayerStatistics.player_game_id.in_(own_player_games))
    )
    await session.execute(delete(Account).where(Account.id == account_id))


async def delete_google_account(session: AsyncSession, sub: str, now: datetime) -> bool:
    """La suppression web : le compte de ce ``sub`` Google, par ``delete_account``, quel que soit
    son statut — elle ignore ``banned`` (ADR ``backend-10``, décision 7).

    Returns:
        ``False`` si aucun compte n'est lié à ce ``sub`` ; rien n'est alors supprimé.
    """
    account_id = await session.scalar(
        select(AuthIdentity.account_id).where(
            AuthIdentity.provider == GOOGLE, AuthIdentity.provider_user_id == sub
        )
    )
    if account_id is None:
        return False
    await delete_account(session, account_id, now)
    return True
