"""Participer à une partie (cadrage §4 et §8 ; décisions 4 à 8 et 11 de #190) : la partie active,
la création, le rejoint, le départ définitif et leurs refus, à l'horloge injectée, puis les
courses."""

import asyncio
from collections.abc import Awaitable, Callable
from datetime import datetime, timedelta

import pytest
from conftest import (
    HorlogeUtc,
    Inscrire,
    attendre_un_verrou,
    creer_partie,
    en_concurrence,
    fabrique_de,
    faire_partir,
    journal_de,
    participations_de,
    rejoindre_partie,
    remplir_partie,
    statut_de,
    table_de_contrat,
)
from fastapi import FastAPI
from lots import application, lieux_eloignes, lot, marcher, neutraliser, participation, point, s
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
    ParticipationRefused,
    active_game,
    create_game,
    join_game,
    leave_game,
    present_participation,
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
    """Le code du refus, ou ``None`` si le geste se fait."""
    try:
        await demande
    except ParticipationRefused as refuse:
        return refuse.code
    return None


async def poser_statut_de_partie(app: FastAPI, partie: ActiveGame, statut: str) -> None:
    async with fabrique_de(app)() as session:
        await session.execute(update(Game).where(Game.id == partie.id).values(status=statut))
        await session.commit()


# ─── Créer ────────────────────────────────────────────────────────────────────


@pytest.mark.parametrize(
    ("duree", "verrou"),
    [(int(d), v) for d, v in table_de_contrat("durees-partie.json")["verrous"].items()],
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

    assert await journal_de(app, partie) == [
        ("player_joined", {"player_game_id": str(participation.id)})
        for participation in await participations_de(app, partie)
    ]


async def departs(app: FastAPI, partie: ActiveGame) -> list[dict[str, object]]:
    return [charge for type_, charge in await journal_de(app, partie) if type_ == "player_left"]


async def test_chaque_depart_s_ecrit_au_journal_par_sa_participation_et_ses_tuiles(
    app: FastAPI, inscrire: Inscrire
) -> None:
    createur, invite = await inscrire(), await inscrire()
    partie = await creer_partie(app, createur, couleur=1)
    await rejoindre_partie(app, invite, partie.code, 2)

    await faire_partir(app, createur, partie)
    await faire_partir(app, invite, partie)

    premier, second = ({"player_game_id": str(p.id)} for p in await participations_de(app, partie))
    assert await journal_de(app, partie) == [
        ("player_joined", premier),
        ("player_joined", second),
        ("player_left", premier | {"tiles": 0}),
        ("player_left", second | {"tiles": 0}),
    ]


async def test_un_depart_porte_le_nombre_de_tuiles_du_joueur_que_leur_liberation_ne_change_pas(
    app: FastAPI,
    moi: OpenedSession,
    alice: OpenedSession,
    commune: ActiveGame,
    maintenant: datetime,
) -> None:
    """Les siennes seules : `moi` en a deux, dont une volée à Alice."""
    lieux = lieux_eloignes(5)
    await marcher(app, alice, maintenant, *lieux[:4])
    await marcher(app, moi, maintenant + s(1), *lieux[3:])
    attendu = [{"player_game_id": str(await participation(app, alice)), "tiles": 3}]

    await faire_partir(app, alice, commune)
    assert await departs(app, commune) == attendu

    await neutraliser(app)
    assert await departs(app, commune) == attendu


async def test_supprimer_son_compte_ecrit_le_meme_depart_avec_ses_tuiles(
    app: FastAPI, alice: OpenedSession, commune: ActiveGame, maintenant: datetime
) -> None:
    await marcher(app, alice, maintenant, *lieux_eloignes(3))
    d_alice = await participation(app, alice)

    async with fabrique_de(app).begin() as session:
        await delete_account(session, alice.account_id, maintenant)

    assert await departs(app, commune) == [{"player_game_id": str(d_alice), "tiles": 3}]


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

    await faire_partir(app, createur, partie)

    assert await couleurs_prises(app, createur, partie.code) == list(range(2, 11))
    assert (await rejoindre_partie(app, await inscrire(), partie.code, 1)).id == partie.id


# ─── Quitter ──────────────────────────────────────────────────────────────────


@pytest.mark.parametrize("geste", ["creer", "rejoindre"])
async def test_un_depart_date_la_participation_et_laisse_entrer_dans_une_autre_partie(
    app: FastAPI, inscrire: Inscrire, horloge_utc: HorlogeUtc, geste: str
) -> None:
    joueur = await inscrire()
    partie = await creer_partie(app, joueur)
    horloge_utc.instant += timedelta(hours=1)

    await faire_partir(app, joueur, partie)

    (quittee,) = await participations_de(app, partie)
    assert (quittee.status, quittee.left_at) == ("left", horloge_utc.instant)
    assert await partie_active(app, joueur) is None
    suivante = (
        await creer_partie(app, joueur)
        if geste == "creer"
        else await rejoindre_partie(
            app, joueur, (await creer_partie(app, await inscrire(), couleur=1)).code, 2
        )
    )
    assert await partie_active(app, joueur) == suivante


async def test_revenir_dans_la_partie_quittee_donne_une_participation_neuve_qui_se_quitte_seule(
    app: FastAPI, inscrire: Inscrire, horloge_utc: HorlogeUtc
) -> None:
    joueur = await inscrire()
    partie = await creer_partie(app, await inscrire(), couleur=1)
    await rejoindre_partie(app, joueur, partie.code, 2)
    premier_depart = horloge_utc.instant
    await faire_partir(app, joueur, partie)

    async def les_siennes() -> list[tuple[int, str, datetime | None]]:
        return [
            (p.color_id, p.status, p.left_at)
            for p in await participations_de(app, partie)
            if p.account_id == joueur.account_id
        ]

    assert await rejoindre_partie(app, joueur, partie.code, 3) == partie._replace(color_id=3)
    assert await les_siennes() == [(2, "left", premier_depart), (3, "active", None)]

    horloge_utc.instant += timedelta(hours=1)
    await faire_partir(app, joueur, partie)

    assert await les_siennes() == [
        (2, "left", premier_depart),
        (3, "left", horloge_utc.instant),
    ]


async def test_seul_le_dernier_depart_ferme_l_entree_de_la_partie_sans_la_clore(
    app: FastAPI, inscrire: Inscrire
) -> None:
    """Son code est refusé aussitôt ; la clôture est au worker (`test_neutralisation.py`). Une autre
    partie, en cours, n'y change rien et reste ouverte."""
    autre = await creer_partie(app, await inscrire(), couleur=1)
    createur, invite = await inscrire(), await inscrire()
    partie = await creer_partie(app, createur, couleur=1)
    await rejoindre_partie(app, invite, partie.code, 2)

    await faire_partir(app, createur, partie)
    assert await couleurs_prises(app, createur, partie.code) == [2]
    assert await partie_active(app, invite) == partie._replace(color_id=2)

    await faire_partir(app, invite, partie)
    assert [
        await refus_de(couleurs_prises(app, createur, partie.code)),
        await refus_de(rejoindre_partie(app, createur, partie.code, 1)),
    ] == ["partie_terminee"] * 2
    assert await statut_de(app, partie) == "active"
    assert await couleurs_prises(app, createur, autre.code) == [1]


@pytest.mark.parametrize("reste", [0, 1], ids=["partie-close", "partie-active"])
async def test_un_depart_rejoue_n_a_pas_de_second_effet(
    app: FastAPI, inscrire: Inscrire, horloge_utc: HorlogeUtc, reste: int
) -> None:
    joueur = await inscrire()
    partie = await creer_partie(app, joueur, couleur=1)
    await remplir_partie(app, inscrire, partie.code, range(2, 2 + reste))
    parti = horloge_utc.instant
    await faire_partir(app, joueur, partie)
    if not reste:
        await poser_statut_de_partie(app, partie, "abandoned")
    journal = await journal_de(app, partie)
    horloge_utc.instant += timedelta(minutes=1)

    await faire_partir(app, joueur, partie)

    assert await journal_de(app, partie) == journal
    assert (await participations_de(app, partie))[0].left_at == parti


async def test_un_depart_rejoue_ne_fait_pas_quitter_la_partie_suivante(
    app: FastAPI, inscrire: Inscrire
) -> None:
    joueur = await inscrire()
    quittee = await creer_partie(app, joueur)
    await faire_partir(app, joueur, quittee)
    suivante = await creer_partie(app, joueur)

    await faire_partir(app, joueur, quittee)

    assert await partie_active(app, joueur) == suivante


async def test_une_partie_se_quitte_jusqu_a_la_seconde_d_avant_son_terme(
    app: FastAPI, inscrire: Inscrire, horloge_utc: HorlogeUtc
) -> None:
    joueur = await inscrire()
    partie = await creer_partie(app, joueur)
    horloge_utc.instant = partie.ends_at - timedelta(seconds=1)

    await faire_partir(app, joueur, partie)

    assert (await participations_de(app, partie))[0].status == "left"


@pytest.mark.parametrize("fin", ["terme", "ended_by_timer"])
async def test_une_partie_finie_ne_se_quitte_plus(
    app: FastAPI, inscrire: Inscrire, horloge_utc: HorlogeUtc, fin: str
) -> None:
    """Partir après la fin effacerait le joueur du classement (cadrage §8.4)."""
    joueur = await inscrire()
    partie = await creer_partie(app, joueur)
    if fin == "terme":
        horloge_utc.instant = partie.ends_at
    else:
        await poser_statut_de_partie(app, partie, fin)

    assert await refus_de(faire_partir(app, joueur, partie)) == "partie_terminee"

    (participation,) = await participations_de(app, partie)
    assert (participation.status, participation.left_at) == ("active", None)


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

Geste = Callable[[AsyncSession], Awaitable[object]]
"""Une entrée en partie, un départ, une suppression de compte ou une clôture, dans la transaction
qu'on lui donne."""


def _creation(app: FastAPI, joueur: OpenedSession) -> Geste:
    return lambda session: create_game(session, joueur.account_id, JOUR, 1, app.state.clock())


def _rejoint(app: FastAPI, joueur: OpenedSession, code: str, couleur: int) -> Geste:
    return lambda session: join_game(session, joueur.account_id, code, couleur, app.state.clock())


def _depart(app: FastAPI, joueur: OpenedSession, partie: ActiveGame) -> Geste:
    return lambda session: leave_game(session, joueur.account_id, partie.id, app.state.clock())


def _suppression(app: FastAPI, joueur: OpenedSession) -> Geste:
    return lambda session: delete_account(session, joueur.account_id, app.state.clock())


def _cloture(partie: ActiveGame) -> Geste:
    terminer = update(Game).where(Game.id == partie.id).values(status="ended_by_timer")
    return lambda session: session.execute(terminer)


async def _course(app: FastAPI, premier: Geste, second: Geste) -> str | None:
    """Joue le premier geste, puis rend le refus du second, qui l'a attendu."""

    async def tenter(session: AsyncSession) -> str | None:
        return await refus_de(second(session))

    _, code = await en_concurrence(app, premier, tenter)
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


async def _geste_sur_une_partie(
    app: FastAPI, inscrire: Inscrire, geste: str
) -> tuple[ActiveGame, OpenedSession, Geste]:
    """Une partie, un joueur, et son geste — la rejoindre, la quitter, ou supprimer son compte."""
    createur = await inscrire()
    partie = await creer_partie(app, createur, couleur=1)
    if geste == "quitter":
        return partie, createur, _depart(app, createur, partie)
    if geste == "supprimer":
        return partie, createur, _suppression(app, createur)
    joueur = await inscrire()
    return partie, joueur, _rejoint(app, joueur, partie.code, 2)


@pytest.mark.parametrize("geste", ["rejoindre", "quitter"])
async def test_un_geste_qui_attend_la_cloture_de_la_partie_la_trouve_terminee(
    app: FastAPI, inscrire: Inscrire, geste: str
) -> None:
    partie, _, jouer = await _geste_sur_une_partie(app, inscrire, geste)

    code = await _course(app, _cloture(partie), jouer)

    assert code == "partie_terminee"
    assert [p.status for p in await participations_de(app, partie)] == ["active"]


@pytest.mark.parametrize("geste", ["rejoindre", "quitter", "supprimer"])
async def test_un_geste_verrouille_le_compte_avant_la_partie(
    app: FastAPI, inscrire: Inscrire, geste: str
) -> None:
    """Le geste attend la partie en tenant déjà le compte. La création n'y est pas : la partie
    qu'elle verrouille, elle seule la voit."""
    partie, joueur, jouer = await _geste_sur_une_partie(app, inscrire, geste)
    fabrique = fabrique_de(app)

    async with fabrique() as occupante, fabrique() as attente, fabrique() as sonde:
        await occupante.execute(select(Game.id).where(Game.id == partie.id).with_for_update())
        tache = asyncio.ensure_future(jouer(attente))
        await attendre_un_verrou(app, tache)
        compte = select(Account.id).where(Account.id == joueur.account_id)
        try:
            with pytest.raises(DBAPIError, match="could not obtain lock"):
                await sonde.execute(compte.with_for_update(nowait=True))
        finally:
            await sonde.rollback()
            await occupante.rollback()
            await tache


async def test_un_rejoint_qui_attend_le_dernier_depart_trouve_la_partie_terminee(
    app: FastAPI, inscrire: Inscrire
) -> None:
    partant, arrivant = await inscrire(), await inscrire()
    partie = await creer_partie(app, partant, couleur=1)

    code = await _course(
        app, _depart(app, partant, partie), _rejoint(app, arrivant, partie.code, 2)
    )

    assert (code, await statut_de(app, partie)) == ("partie_terminee", "active")
    assert await partie_active(app, arrivant) is None


async def test_un_depart_qui_attend_un_rejoint_laisse_la_partie_a_l_arrivant(
    app: FastAPI, inscrire: Inscrire
) -> None:
    partant, arrivant = await inscrire(), await inscrire()
    partie = await creer_partie(app, partant, couleur=1)

    code = await _course(
        app, _rejoint(app, arrivant, partie.code, 2), _depart(app, partant, partie)
    )

    assert (code, await statut_de(app, partie)) == (None, "active")
    assert await partie_active(app, arrivant) == partie._replace(color_id=2)


async def test_deux_derniers_departs_simultanes_s_ecrivent_tous_les_deux(
    app: FastAPI, inscrire: Inscrire
) -> None:
    createur, invite = await inscrire(), await inscrire()
    partie = await creer_partie(app, createur, couleur=1)
    await rejoindre_partie(app, invite, partie.code, 2)

    code = await _course(app, _depart(app, createur, partie), _depart(app, invite, partie))

    assert code is None
    types = [type_ for type_, _ in await journal_de(app, partie)]
    assert types == ["player_joined"] * 2 + ["player_left"] * 2


async def test_deux_departs_simultanes_du_meme_joueur_n_en_font_qu_un(
    app: FastAPI, inscrire: Inscrire
) -> None:
    joueur = await inscrire()
    partie = await creer_partie(app, joueur)

    code = await _course(app, *[_depart(app, joueur, partie)] * 2)

    assert code is None
    types = [type_ for type_, _ in await journal_de(app, partie)]
    assert types == ["player_joined", "player_left"]


async def test_un_depart_qui_attend_une_capture_en_cours_la_compte(
    app: FastAPI, alice: OpenedSession, commune: ActiveGame, maintenant: datetime
) -> None:
    capture = application(alice, lot(maintenant, point(maintenant, lieux_eloignes(1)[0])))

    assert await _course(app, capture, _depart(app, alice, commune)) is None

    assert [charge["tiles"] for charge in await departs(app, commune)] == [1]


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


# ─── Lire sa participation ────────────────────────────────────────────────────


async def test_un_joueur_present_lit_sa_participation(app: FastAPI, inscrire: Inscrire) -> None:
    """Parti puis revenu, il lit sa participation neuve."""
    hote, joueur = await inscrire(), await inscrire()
    partie = await creer_partie(app, hote, couleur=1)
    await rejoindre_partie(app, joueur, partie.code, 2)
    await faire_partir(app, joueur, partie)
    await rejoindre_partie(app, joueur, partie.code, 3)

    async with fabrique_de(app)() as session:
        lue = await present_participation(session, joueur.account_id, partie.id, app.state.clock())

    _, _, neuve = await participations_de(app, partie)
    assert lue == neuve.id


@pytest.mark.parametrize("fin", [None, "terme", "ended_by_timer", "abandoned"])
@pytest.mark.parametrize("lecteur", ["present", "parti", "etranger"])
async def test_un_joueur_absent_est_refuse_avant_une_partie_finie(
    app: FastAPI, inscrire: Inscrire, horloge_utc: HorlogeUtc, lecteur: str, fin: str | None
) -> None:
    hote, joueur = await inscrire(), await inscrire()
    partie = await creer_partie(app, hote, couleur=1)
    if lecteur != "etranger":
        await rejoindre_partie(app, joueur, partie.code, 2)
    if lecteur == "parti":
        await faire_partir(app, joueur, partie)
    if fin == "terme":
        horloge_utc.instant = partie.ends_at
    elif fin is not None:
        await poser_statut_de_partie(app, partie, fin)

    async with fabrique_de(app)() as session:
        code = await refus_de(
            present_participation(session, joueur.account_id, partie.id, app.state.clock())
        )

    finie = None if fin is None else "partie_terminee"
    assert code == (finie if lecteur == "present" else "non_participant")


# ─── La suppression du compte ─────────────────────────────────────────────────


@pytest.mark.parametrize("geste", ["creer", "rejoindre", "quitter"])
async def test_un_geste_qui_perd_la_course_contre_la_suppression_rend_session_inconnue(
    app: FastAPI, inscrire: Inscrire, geste: str
) -> None:
    partie = await creer_partie(app, await inscrire(), couleur=1)
    joueur = await inscrire()
    if geste == "quitter":
        await rejoindre_partie(app, joueur, partie.code, 2)
    gestes = {
        "creer": _creation(app, joueur),
        "rejoindre": _rejoint(app, joueur, partie.code, 2),
        "quitter": _depart(app, joueur, partie),
    }

    with pytest.raises(SessionRefused, match="inconnue"):
        await _course(app, _suppression(app, joueur), gestes[geste])

    assert await couleurs_prises(app, await inscrire(), partie.code) == [1]


@pytest.mark.parametrize("geste", ["rejoindre", "quitter"])
async def test_une_suppression_qui_attend_un_geste_du_meme_compte_ne_laisse_qu_un_depart(
    app: FastAPI, inscrire: Inscrire, geste: str
) -> None:
    partie, joueur, jouer = await _geste_sur_une_partie(app, inscrire, geste)

    await _course(app, jouer, _suppression(app, joueur))

    participation = (await participations_de(app, partie))[-1]
    assert (participation.status, participation.account_id) == ("left", None)
    assert [type_ for type_, _ in await journal_de(app, partie)].count("player_left") == 1


async def test_une_suppression_qui_attend_la_cloture_de_la_partie_aboutit_sans_depart(
    app: FastAPI, inscrire: Inscrire
) -> None:
    """La partie s'est close pendant l'attente du verrou : le joueur reste au classement, sans
    compte (cadrage §8.4)."""
    partie, joueur, supprimer = await _geste_sur_une_partie(app, inscrire, "supprimer")

    await _course(app, _cloture(partie), supprimer)

    (participation,) = await participations_de(app, partie)
    assert (participation.status, participation.account_id) == ("active", None)
    async with fabrique_de(app)() as session:
        assert await session.get(Account, joueur.account_id) is None
