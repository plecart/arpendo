"""Participer à une partie (cadrage §4 et §8 ; décisions 4 à 8 et 11 de #190) : la partie active,
la création, le rejoint et leurs refus, à l'horloge injectée, puis les courses."""

import asyncio
import uuid
from collections.abc import Awaitable, Callable
from datetime import timedelta

import pytest
from conftest import (
    HorlogeUtc,
    Inscrire,
    attendre_un_verrou,
    creer_partie,
    en_concurrence,
    evenements_persistes,
    fabrique_de,
    rejoindre_partie,
    remplir_partie,
)
from fastapi import FastAPI
from sqlalchemy import func, select, text, update
from sqlalchemy.exc import DBAPIError
from sqlalchemy.ext.asyncio import AsyncSession

from arpendo_api.core.journal import GameEvent
from arpendo_api.domains.compte.models import Account
from arpendo_api.domains.compte.sessions import OpenedSession, SessionRefused
from arpendo_api.domains.compte.suppression import delete_account
from arpendo_api.domains.partie.invitation import CODE_LENGTH, normalize_code
from arpendo_api.domains.partie.models import Game, PlayerGame
from arpendo_api.domains.partie.participation import (
    ActiveGame,
    EntryRefused,
    active_game,
    create_game,
    join_game,
    taken_colors,
)

JOUR = 86_400


async def partie_active(app: FastAPI, joueur: OpenedSession) -> ActiveGame | None:
    async with fabrique_de(app)() as session:
        return await active_game(session, joueur.account_id, app.state.clock())


async def couleurs_prises(app: FastAPI, joueur: OpenedSession, code: str) -> list[int]:
    async with fabrique_de(app)() as session:
        return await taken_colors(session, joueur.account_id, code, app.state.clock())


async def refus_de(demande: Awaitable[object]) -> str | None:
    """Le code du refus, ou ``None`` si l'entrée se fait."""
    try:
        await demande
    except EntryRefused as refuse:
        return refuse.code
    return None


async def poser_statut_de_partie(app: FastAPI, partie: ActiveGame, statut: str) -> None:
    async with fabrique_de(app)() as session:
        await session.execute(update(Game).where(Game.id == partie.id).values(status=statut))
        await session.commit()


async def faire_partir(app: FastAPI, joueur: OpenedSession) -> None:
    """Pose le statut `left` sur la participation du joueur : le départ définitif est à #193."""
    async with fabrique_de(app)() as session:
        await session.execute(
            update(PlayerGame)
            .where(PlayerGame.account_id == joueur.account_id)
            .values(status="left")
        )
        await session.commit()


# ─── Créer ────────────────────────────────────────────────────────────────────


@pytest.mark.parametrize(
    ("duree", "verrou"),
    [
        (1_800, 180),
        (3_600, 180),
        (7_200, 180),
        (14_400, 180),
        (86_400, 300),
        (172_800, 300),
        (604_800, 300),
        (2_592_000, 300),
    ],
)
async def test_une_partie_finit_au_bout_de_sa_duree_et_porte_le_verrou_de_vol_de_ce_cran(
    app: FastAPI, inscrire: Inscrire, horloge_utc: HorlogeUtc, duree: int, verrou: int
) -> None:
    partie = await creer_partie(app, await inscrire(), duree)

    assert partie.ends_at == horloge_utc.instant + timedelta(seconds=duree)
    assert partie.steal_cooldown_seconds == verrou


async def test_une_duree_hors_des_huit_ne_cree_rien(app: FastAPI, inscrire: Inscrire) -> None:
    joueur = await inscrire()

    with pytest.raises(KeyError):
        await creer_partie(app, joueur, 1_801)

    assert await partie_active(app, joueur) is None


async def test_le_createur_est_dans_sa_partie_des_sa_creation(
    app: FastAPI, inscrire: Inscrire, horloge_utc: HorlogeUtc
) -> None:
    horloge_utc.instant += timedelta(hours=1)
    joueur = await inscrire()

    partie = await creer_partie(app, joueur, couleur=4)

    assert await partie_active(app, joueur) == partie
    assert (partie.color_id, partie.pattern_id) == (4, "plein")
    assert (normalize_code(partie.code), len(partie.code)) == (partie.code, CODE_LENGTH)
    async with fabrique_de(app)() as session:
        dates = await session.execute(
            select(Game.created_at, PlayerGame.joined_at)
            .join(PlayerGame, PlayerGame.game_id == Game.id)
            .where(Game.id == partie.id)
        )
    assert dates.one() == (horloge_utc.instant, horloge_utc.instant)


async def test_un_code_deja_pris_se_retire(app: FastAPI, inscrire: Inscrire) -> None:
    premiere = await creer_partie(app, await inscrire())
    joueur = await inscrire()
    tirages = iter([premiere.code, premiere.code, "K7MP2Q"])

    async with fabrique_de(app)() as session:
        partie = await create_game(
            session, joueur.account_id, JOUR, 1, app.state.clock(), tirages.__next__
        )

    assert partie.code == "K7MP2Q"


async def test_une_creation_interrompue_avant_son_commit_ne_laisse_rien(
    app: FastAPI, inscrire: Inscrire
) -> None:
    joueur = await inscrire()

    async def lignes(session: AsyncSession, partie: ActiveGame) -> list[int | None]:
        conditions = (
            Game.id == partie.id,
            PlayerGame.game_id == partie.id,
            GameEvent.game_id == partie.id,
        )
        return [await session.scalar(select(func.count()).where(c)) for c in conditions]

    async with fabrique_de(app)() as session:
        partie = await create_game(session, joueur.account_id, JOUR, 1, app.state.clock())
        assert await lignes(session, partie) == [1, 1, 1], "témoin : rien à annuler"

    async with fabrique_de(app)() as session:
        assert await lignes(session, partie) == [0, 0, 0]


# ─── Le journal ───────────────────────────────────────────────────────────────


async def test_chaque_entree_s_ecrit_au_journal_par_sa_seule_participation(
    app: FastAPI, inscrire: Inscrire
) -> None:
    """Ni pseudo ni compte : la charge entière est comparée."""
    partie = await creer_partie(app, await inscrire(), couleur=1)
    await rejoindre_partie(app, await inscrire(), partie.code, 2)

    async with fabrique_de(app)() as session:
        participations = await session.scalars(
            select(PlayerGame.id)
            .where(PlayerGame.game_id == partie.id)
            .order_by(PlayerGame.color_id)
        )
    assert [(e.type, e.payload) for e in await evenements_persistes(app, partie.id)] == [
        ("player_joined", {"player_game_id": str(participation)})
        for participation in participations
    ]


# ─── Rejoindre ────────────────────────────────────────────────────────────────


async def test_une_partie_commencee_se_rejoint(
    app: FastAPI, inscrire: Inscrire, horloge_utc: HorlogeUtc
) -> None:
    partie = await creer_partie(app, await inscrire(), couleur=1)
    horloge_utc.instant += timedelta(hours=1)
    joueur = await inscrire()

    rejointe = await rejoindre_partie(app, joueur, partie.code, 2)

    assert rejointe == partie._replace(color_id=2)
    assert await partie_active(app, joueur) == rejointe


async def test_un_code_se_saisit_en_minuscules_et_avec_un_tiret(
    app: FastAPI, inscrire: Inscrire
) -> None:
    partie = await creer_partie(app, await inscrire(), couleur=1)
    saisie = f"{partie.code[:3]}-{partie.code[3:]}".lower()
    joueur = await inscrire()

    assert await couleurs_prises(app, joueur, saisie) == [1]
    assert (await rejoindre_partie(app, joueur, saisie, 2)).id == partie.id


async def test_une_couleur_prise_se_refuse_et_celle_d_une_autre_partie_reste_libre(
    app: FastAPI, inscrire: Inscrire
) -> None:
    partie = await creer_partie(app, await inscrire(), couleur=7)
    await creer_partie(app, await inscrire(), couleur=3)
    joueur = await inscrire()

    assert await couleurs_prises(app, joueur, partie.code) == [7]
    assert await refus_de(rejoindre_partie(app, joueur, partie.code, 7)) == "couleur_prise"
    assert await partie_active(app, joueur) is None
    assert (await rejoindre_partie(app, joueur, partie.code, 3)).id == partie.id


async def test_les_couleurs_prises_se_lisent_triees(app: FastAPI, inscrire: Inscrire) -> None:
    """Sans les parcours d'index, qui rendraient l'ordre des couleurs même sans tri."""
    partie = await creer_partie(app, await inscrire(), couleur=7)
    await rejoindre_partie(app, await inscrire(), partie.code, 2)
    joueur = await inscrire()

    async with fabrique_de(app)() as session:
        for parcours in ("indexscan", "indexonlyscan", "bitmapscan"):
            await session.execute(text(f"SET LOCAL enable_{parcours} = off"))
        couleurs = await taken_colors(session, joueur.account_id, partie.code, app.state.clock())

    assert couleurs == [2, 7]


async def test_un_depart_libere_la_couleur_et_la_place_du_joueur(
    app: FastAPI, inscrire: Inscrire
) -> None:
    createur = await inscrire()
    partie = await creer_partie(app, createur, couleur=1)
    await remplir_partie(app, inscrire, partie.code, range(2, 11))

    await faire_partir(app, createur)

    assert await partie_active(app, createur) is None
    assert await couleurs_prises(app, createur, partie.code) == list(range(2, 11))
    assert (await rejoindre_partie(app, createur, partie.code, 1)).id == partie.id


# ─── Les refus ────────────────────────────────────────────────────────────────

Preparation = Callable[[FastAPI, Inscrire, HorlogeUtc, OpenedSession], Awaitable[str]]
"""Met ce joueur devant une partie qu'il ne peut pas rejoindre, et rend le code qu'il saisit."""


async def _code_inconnu(
    app: FastAPI, inscrire: Inscrire, horloge: HorlogeUtc, joueur: OpenedSession
) -> str:
    return "K7MP2Q"


async def _code_incomplet(
    app: FastAPI, inscrire: Inscrire, horloge: HorlogeUtc, joueur: OpenedSession
) -> str:
    return (await creer_partie(app, await inscrire())).code[:5]


async def _partie_echue(
    app: FastAPI, inscrire: Inscrire, horloge: HorlogeUtc, joueur: OpenedSession
) -> str:
    partie = await creer_partie(app, await inscrire(), 1_800)
    horloge.instant += timedelta(seconds=1_800)
    return partie.code


def _partie_au_statut(statut: str) -> Preparation:
    async def preparer(
        app: FastAPI, inscrire: Inscrire, horloge: HorlogeUtc, joueur: OpenedSession
    ) -> str:
        partie = await creer_partie(app, await inscrire())
        await poser_statut_de_partie(app, partie, statut)
        return partie.code

    return preparer


async def _partie_complete(
    app: FastAPI, inscrire: Inscrire, horloge: HorlogeUtc, joueur: OpenedSession
) -> str:
    partie = await creer_partie(app, await inscrire(), 1_800)
    await remplir_partie(app, inscrire, partie.code, range(2, 11))
    return partie.code


async def _partie_complete_et_echue(
    app: FastAPI, inscrire: Inscrire, horloge: HorlogeUtc, joueur: OpenedSession
) -> str:
    code = await _partie_complete(app, inscrire, horloge, joueur)
    horloge.instant += timedelta(seconds=1_800)
    return code


async def _sa_propre_partie(
    app: FastAPI, inscrire: Inscrire, horloge: HorlogeUtc, joueur: OpenedSession
) -> str:
    return (await creer_partie(app, joueur)).code


def _deja_dans_une_partie(devant: Preparation) -> Preparation:
    async def preparer(
        app: FastAPI, inscrire: Inscrire, horloge: HorlogeUtc, joueur: OpenedSession
    ) -> str:
        await creer_partie(app, joueur)
        return await devant(app, inscrire, horloge, joueur)

    return preparer


@pytest.mark.parametrize(
    ("preparer", "code"),
    [
        (_code_inconnu, "code_inconnu"),
        (_code_incomplet, "code_inconnu"),
        (_partie_echue, "partie_terminee"),
        (_partie_au_statut("ended_by_timer"), "partie_terminee"),
        (_partie_au_statut("abandoned"), "partie_terminee"),
        (_partie_complete, "partie_complete"),
        (_partie_complete_et_echue, "partie_terminee"),
        (_sa_propre_partie, "deja_dans_une_partie"),
        (_deja_dans_une_partie(_code_inconnu), "deja_dans_une_partie"),
        (_deja_dans_une_partie(_partie_echue), "deja_dans_une_partie"),
        (_deja_dans_une_partie(_partie_complete), "deja_dans_une_partie"),
    ],
    ids=[
        "code-inconnu",
        "code-incomplet",
        "echue",
        "ended_by_timer",
        "abandoned",
        "complete",
        "complete-et-echue",
        "sa-propre-partie",
        "deja-et-code-inconnu",
        "deja-et-echue",
        "deja-et-complete",
    ],
)
async def test_verifier_un_code_et_rejoindre_rendent_le_premier_refus_qui_s_applique(
    app: FastAPI, inscrire: Inscrire, horloge_utc: HorlogeUtc, preparer: Preparation, code: str
) -> None:
    """La couleur demandée, 1, est aussi celle du créateur : chaque refus passe avant
    `couleur_prise`."""
    joueur = await inscrire()
    saisie = await preparer(app, inscrire, horloge_utc, joueur)

    assert [
        await refus_de(couleurs_prises(app, joueur, saisie)),
        await refus_de(rejoindre_partie(app, joueur, saisie, 1)),
    ] == [code, code]


async def test_un_joueur_en_partie_n_en_cree_pas_une_autre(
    app: FastAPI, inscrire: Inscrire
) -> None:
    joueur = await inscrire()
    partie = await creer_partie(app, joueur)

    assert await refus_de(creer_partie(app, joueur)) == "deja_dans_une_partie"
    assert await partie_active(app, joueur) == partie


# ─── Le terme d'une partie que rien n'a close ─────────────────────────────────


async def test_une_partie_est_active_jusqu_a_la_seconde_d_avant_son_terme(
    app: FastAPI, inscrire: Inscrire, horloge_utc: HorlogeUtc
) -> None:
    createur, invite = await inscrire(), await inscrire()
    partie = await creer_partie(app, createur, couleur=1)
    horloge_utc.instant = partie.ends_at - timedelta(seconds=1)

    assert await partie_active(app, createur) == partie
    assert await couleurs_prises(app, invite, partie.code) == [1]


async def test_a_son_terme_une_partie_ne_retient_plus_son_joueur(
    app: FastAPI, inscrire: Inscrire, horloge_utc: HorlogeUtc
) -> None:
    joueur = await inscrire()
    echue = await creer_partie(app, joueur)
    horloge_utc.instant = echue.ends_at

    assert await partie_active(app, joueur) is None
    suivante = await creer_partie(app, joueur)
    assert suivante.id != echue.id
    assert await partie_active(app, joueur) == suivante


async def test_datee_d_avant_le_terme_une_lecture_tardive_rend_la_partie_suivante(
    app: FastAPI, inscrire: Inscrire, horloge_utc: HorlogeUtc
) -> None:
    """Une requête lit l'heure, puis attend ; le terme passe et la partie suivante se crée : à son
    heure à elle, les deux sont actives."""
    joueur = await inscrire()
    echue = await creer_partie(app, joueur)
    horloge_utc.instant = echue.ends_at
    suivante = await creer_partie(app, joueur)

    horloge_utc.instant = echue.ends_at - timedelta(milliseconds=5)

    assert await partie_active(app, joueur) == suivante


@pytest.mark.parametrize("statut", ["ended_by_timer", "abandoned"])
async def test_une_partie_close_ne_retient_plus_son_joueur(
    app: FastAPI, inscrire: Inscrire, statut: str
) -> None:
    joueur = await inscrire()
    await poser_statut_de_partie(app, await creer_partie(app, joueur), statut)

    assert await partie_active(app, joueur) is None


# ─── Les courses ──────────────────────────────────────────────────────────────

Entree = Callable[[AsyncSession], Awaitable[object]]
"""Une entrée en partie, dans la transaction qu'on lui donne."""


def _creation(app: FastAPI, joueur: OpenedSession) -> Entree:
    return lambda session: create_game(session, joueur.account_id, JOUR, 1, app.state.clock())


def _rejoint(app: FastAPI, joueur: OpenedSession, code: str, couleur: int) -> Entree:
    return lambda session: join_game(session, joueur.account_id, code, couleur, app.state.clock())


async def _course(app: FastAPI, premiere: Entree, seconde: Entree) -> str | None:
    """Joue la première entrée, puis rend le refus de la seconde, qui l'a attendue."""

    async def tenter(session: AsyncSession) -> str | None:
        return await refus_de(seconde(session))

    _, code = await en_concurrence(app, premiere, tenter)
    return code


async def test_deux_joueurs_qui_valident_la_meme_couleur_un_seul_l_obtient(
    app: FastAPI, inscrire: Inscrire
) -> None:
    partie = await creer_partie(app, await inscrire(), couleur=1)
    premier, second = await inscrire(), await inscrire()

    code = await _course(
        app, _rejoint(app, premier, partie.code, 2), _rejoint(app, second, partie.code, 2)
    )

    assert code == "couleur_prise"
    assert await partie_active(app, premier) == partie._replace(color_id=2)
    assert await partie_active(app, second) is None


async def test_deux_joueurs_se_disputent_la_dixieme_place(app: FastAPI, inscrire: Inscrire) -> None:
    partie = await creer_partie(app, await inscrire(), couleur=1)
    await remplir_partie(app, inscrire, partie.code, range(2, 10))
    premier, second = await inscrire(), await inscrire()

    code = await _course(
        app, _rejoint(app, premier, partie.code, 10), _rejoint(app, second, partie.code, 10)
    )

    assert code == "partie_complete"


async def test_un_rejoint_qui_attend_la_cloture_de_la_partie_la_trouve_terminee(
    app: FastAPI, inscrire: Inscrire
) -> None:
    partie = await creer_partie(app, await inscrire())
    joueur = await inscrire()
    cloture = update(Game).where(Game.id == partie.id).values(status="ended_by_timer")

    code = await _course(
        app, lambda session: session.execute(cloture), _rejoint(app, joueur, partie.code, 2)
    )

    assert code == "partie_terminee"


async def test_un_rejoint_verrouille_le_compte_avant_la_partie(
    app: FastAPI, inscrire: Inscrire
) -> None:
    """Le rejoint attend la partie en tenant déjà le compte. C'est le seul geste dont l'ordre puisse
    s'inverser : la partie que verrouille une création, elle seule la voit."""
    partie = await creer_partie(app, await inscrire(), couleur=1)
    joueur = await inscrire()
    fabrique = fabrique_de(app)

    async with fabrique() as occupante, fabrique() as entrante, fabrique() as sonde:
        await occupante.execute(select(Game.id).where(Game.id == partie.id).with_for_update())
        rejoint = asyncio.create_task(
            join_game(entrante, joueur.account_id, partie.code, 2, app.state.clock())
        )
        await attendre_un_verrou(app, rejoint)
        compte = select(Account.id).where(Account.id == joueur.account_id)
        try:
            with pytest.raises(DBAPIError, match="could not obtain lock"):
                await sonde.execute(compte.with_for_update(nowait=True))
        finally:
            await sonde.rollback()
            await occupante.rollback()
            await rejoint


async def test_lire_les_couleurs_prises_n_attend_pas_une_entree_en_cours(
    app: FastAPI, inscrire: Inscrire
) -> None:
    partie = await creer_partie(app, await inscrire(), couleur=1)
    joueur = await inscrire()

    async with fabrique_de(app)() as occupante:
        await occupante.execute(select(Game.id).where(Game.id == partie.id).with_for_update())
        async with asyncio.timeout(5):
            couleurs = await couleurs_prises(app, joueur, partie.code)

    assert couleurs == [1]


@pytest.mark.parametrize(
    "gestes",
    [("creer", "creer"), ("creer", "rejoindre"), ("rejoindre", "creer"), ("rejoindre",) * 2],
    ids="-puis-".join,
)
async def test_deux_entrees_simultanees_du_meme_compte_n_en_font_qu_une(
    app: FastAPI, inscrire: Inscrire, gestes: tuple[str, str]
) -> None:
    """Chaque rejoint vise sa partie : seul le compte peut arrêter le second."""
    joueur = await inscrire()
    entrees = [
        _creation(app, joueur)
        if geste == "creer"
        else _rejoint(app, joueur, (await creer_partie(app, await inscrire())).code, 2)
        for geste in gestes
    ]

    code = await _course(app, *entrees)

    assert code == "deja_dans_une_partie"
    async with fabrique_de(app)() as session:
        participations = select(func.count()).where(PlayerGame.account_id == joueur.account_id)
        assert await session.scalar(participations) == 1


# ─── La suppression du compte ─────────────────────────────────────────────────


async def _participation_sans_compte(app: FastAPI, partie: uuid.UUID, couleur: int) -> bool:
    async with fabrique_de(app)() as session:
        lue = await session.execute(
            select(PlayerGame.account_id).where(
                PlayerGame.game_id == partie, PlayerGame.color_id == couleur
            )
        )
    return lue.one() == (None,)


def _suppression(joueur: OpenedSession) -> Entree:
    return lambda session: delete_account(session, joueur.account_id)


async def test_la_participation_d_un_compte_supprime_reste_et_garde_sa_couleur(
    app: FastAPI, inscrire: Inscrire
) -> None:
    """Le départ définitif d'un compte supprimé est à #193 (décision 11 de #190)."""
    supprime = await inscrire()
    partie = await creer_partie(app, supprime, couleur=3)

    async with fabrique_de(app)() as session:
        await delete_account(session, supprime.account_id)
        await session.commit()

    assert await _participation_sans_compte(app, partie.id, 3)
    assert await couleurs_prises(app, await inscrire(), partie.code) == [3]


@pytest.mark.parametrize("geste", ["creer", "rejoindre"])
async def test_une_entree_qui_perd_la_course_contre_la_suppression_rend_session_inconnue(
    app: FastAPI, inscrire: Inscrire, geste: str
) -> None:
    partie = await creer_partie(app, await inscrire(), couleur=1)
    joueur = await inscrire()
    entree = _creation(app, joueur) if geste == "creer" else _rejoint(app, joueur, partie.code, 2)

    with pytest.raises(SessionRefused, match="inconnue"):
        await _course(app, _suppression(joueur), entree)

    assert await couleurs_prises(app, await inscrire(), partie.code) == [1]


async def test_une_suppression_attend_l_entree_en_cours_puis_vide_sa_participation(
    app: FastAPI, inscrire: Inscrire
) -> None:
    partie = await creer_partie(app, await inscrire(), couleur=1)
    joueur = await inscrire()

    await _course(app, _rejoint(app, joueur, partie.code, 2), _suppression(joueur))

    assert await _participation_sans_compte(app, partie.id, 2)
