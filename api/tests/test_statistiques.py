"""Les statistiques d'une partie finie (cadrage §12.3 ; #192, décision 10) : des nombres écrits en
dur, comptés à la main sur `jouer_une_partie`."""

from datetime import timedelta

from conftest import HorlogeUtc, Inscrire, creer_partie, faire_partir, rejoindre_partie
from fastapi import FastAPI
from lots import (
    REPUBLIQUE,
    clore,
    compter,
    jouer_une_partie,
    lignes_de,
    marcher,
    neutraliser,
    participation,
)

from arpendo_api.domains.compte.sessions import OpenedSession
from arpendo_api.domains.partie.models import GameStatistics, PlayerStatistics
from arpendo_api.domains.partie.participation import ActiveGame


async def test_la_partie_et_ses_joueurs_presents_ont_leurs_comptes(
    app: FastAPI, inscrire: Inscrire, moi: OpenedSession, alice: OpenedSession, commune: ActiveGame
) -> None:
    """Comptés au journal : le compteur de la partie, faussé ici, n'y entre pas."""
    _, revenue = await jouer_une_partie(app, inscrire, moi, alice, commune)
    await compter(app, 0)

    await clore(app, commune)

    assert await lignes_de(app, GameStatistics) == [
        {
            "game_id": commune.id,
            "duration_seconds": 86_400,
            "players": 4,
            "players_at_end": 3,
            "captures": 11,
            "steals": 3,
            "distinct_tiles": 6,
        }
    ]
    noms = ("captures", "steals", "steals_suffered", "distinct_tiles")
    lues = {
        ligne["player_game_id"]: tuple(ligne[nom] for nom in noms)
        for ligne in await lignes_de(app, PlayerStatistics)
    }
    assert lues == {
        await participation(app, moi): (5, 1, 2, 3),
        await participation(app, alice): (2, 1, 1, 2),
        revenue: (1, 0, 0, 1),
    }


async def test_un_joueur_qui_n_a_rien_pris_a_sa_ligne_a_zero(
    app: FastAPI, moi: OpenedSession, commune: ActiveGame
) -> None:
    await clore(app, commune)

    assert await lignes_de(app, PlayerStatistics) == [
        {
            "player_game_id": await participation(app, moi),
            "captures": 0,
            "steals": 0,
            "steals_suffered": 0,
            "distinct_tiles": 0,
        }
    ]
    (de_la_partie,) = await lignes_de(app, GameStatistics)
    assert [de_la_partie[nom] for nom in ("captures", "steals", "distinct_tiles")] == [0, 0, 0]


async def test_une_partie_abandonnee_dure_jusqu_au_dernier_depart_en_secondes_entieres(
    app: FastAPI,
    inscrire: Inscrire,
    moi: OpenedSession,
    alice: OpenedSession,
    commune: ActiveGame,
    horloge_utc: HorlogeUtc,
) -> None:
    """Créée une heure avant `horloge_utc` : le premier départ à 1 h, le dernier 30 min et 0,9 s
    après, et un départ d'une autre partie plus tard encore. La ligne de la partie, et aucune de
    joueur."""
    voisins = await inscrire(), await inscrire()
    ailleurs = await creer_partie(app, voisins[0])
    await rejoindre_partie(app, voisins[1], ailleurs.code, 2)
    await marcher(app, moi, horloge_utc.instant, REPUBLIQUE)
    await faire_partir(app, moi, commune)
    horloge_utc.instant += timedelta(minutes=30, milliseconds=900)
    await faire_partir(app, alice, commune)
    horloge_utc.instant += timedelta(hours=1)
    await faire_partir(app, voisins[0], ailleurs)

    await neutraliser(app)

    assert await lignes_de(app, GameStatistics) == [
        {
            "game_id": commune.id,
            "duration_seconds": 5_400,
            "players": 2,
            "players_at_end": 0,
            "captures": 1,
            "steals": 0,
            "distinct_tiles": 1,
        }
    ]
    assert await lignes_de(app, PlayerStatistics) == []
