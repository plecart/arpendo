"""La route du flux (#227, décisions 3, 4 et 6) : son contrat, ses refus, ses fins et son débit.

Ce qui réveille un flux, et ce que ses lectures partagent, est éprouvé par `test_diffusion.py`."""

import asyncio
import uuid
from contextlib import suppress
from datetime import UTC, datetime

import pytest
from conftest import (
    Horloge,
    HorlogeUtc,
    Inscrire,
    Suivre,
    autorisation,
    carte_de,
    creer_partie,
    faire_partir,
    refus,
    rejoindre_partie,
)
from fastapi import FastAPI, routing, sse
from flux import BORNE, Flux, annonces_entendues
from httpx import AsyncClient, TransportError
from lots import (
    PORTE_SAINT_MARTIN,
    REPUBLIQUE,
    TEMPLE,
    capturer,
    hexa,
    lignes_de,
    participation,
    s,
    semer,
    voisines,
)

from arpendo_api.core.fixed_window import FixedWindowCounter
from arpendo_api.core.settings import Settings
from arpendo_api.domains.compte.sessions import OpenedSession
from arpendo_api.domains.compte.tokens import issue_access_token
from arpendo_api.domains.flux import diffusion, lecture
from arpendo_api.domains.flux import routes as flux_routes
from arpendo_api.domains.partie.participation import ActiveGame
from arpendo_api.domains.territoire.models import CaptureEvent


@pytest.fixture
async def depart(app: FastAPI, moi: OpenedSession, commune: ActiveGame) -> str:
    """Le curseur de la partie de `moi` au début du test."""
    return (await carte_de(app, moi, commune)).curseur


# ─── Le contrat ───────────────────────────────────────────────────────────────


async def test_un_vol_part_en_un_message_avec_les_deux_joueurs_touches(
    app: FastAPI,
    suivre: Suivre,
    moi: OpenedSession,
    alice: OpenedSession,
    horloge_utc: HorlogeUtc,
) -> None:
    await capturer(app, moi, REPUBLIQUE, TEMPLE)
    prises = await lignes_de(app, CaptureEvent)
    flux = await suivre(str(prises[-1]["seq"]))
    await capturer(app, alice, REPUBLIQUE)

    message = await flux.suivant()

    vol = (await lignes_de(app, CaptureEvent))[-1]
    voleuse, vole = str(await participation(app, alice)), str(await participation(app, moi))
    heure = horloge_utc.instant
    assert flux.reponse.headers["Content-Type"].startswith("text/event-stream")
    assert "Content-Encoding" not in flux.reponse.headers, "la compression retiendrait le flux"
    assert (message.type, message.id) == ("changements", str(vol["seq"]))
    assert set(message.data) == {"cells", "joueurs", "partis"}
    assert message.data["cells"] == {hexa(REPUBLIQUE): voleuse}
    assert message.data["partis"] == []
    assert sorted(message.data["joueurs"], key=lambda joueur: joueur["color_id"]) == [
        {
            "player_game_id": vole,
            "pseudo": moi.pseudo,
            "color_id": 1,
            "pattern_id": "plein",
            "tuiles": 1,
            "score": 100,
            "derniere_capture": {
                "cell": hexa(TEMPLE),
                "captured_at": (heure - s(60)).isoformat().replace("+00:00", "Z"),
            },
        },
        {
            "player_game_id": voleuse,
            "pseudo": alice.pseudo,
            "color_id": 2,
            "pattern_id": "plein",
            "tuiles": 1,
            "score": 100,
            "derniere_capture": {
                "cell": hexa(REPUBLIQUE),
                "captured_at": heure.isoformat().replace("+00:00", "Z"),
            },
        },
    ]


async def test_rien_ne_part_quand_rien_n_a_change(
    app: FastAPI, suivre: Suivre, moi: OpenedSession, depart: str
) -> None:
    flux = await suivre(depart)
    for _ in range(3):
        await annonces_entendues(app)
        app.state.broadcaster.wake_all()
    await capturer(app, moi, REPUBLIQUE)

    assert list((await flux.suivant()).data["cells"]) == [hexa(REPUBLIQUE)]


async def test_un_client_revenu_avec_le_dernier_id_recoit_la_suite_exacte(
    app: FastAPI,
    suivre: Suivre,
    moi: OpenedSession,
    alice: OpenedSession,
    depart: str,
) -> None:
    flux = await suivre(depart)
    await capturer(app, moi, REPUBLIQUE)
    vu = await flux.suivant()
    await flux.reponse.aclose()
    await capturer(app, moi, TEMPLE)
    await capturer(app, alice, PORTE_SAINT_MARTIN)

    revenu = await suivre(vu.id)
    suite = await revenu.suivant()

    assert suite.data["cells"] == {
        hexa(TEMPLE): str(await participation(app, moi)),
        hexa(PORTE_SAINT_MARTIN): str(await participation(app, alice)),
    }
    assert suite.id == str((await lignes_de(app, CaptureEvent))[-1]["seq"])


async def test_un_flux_muet_porte_un_battement(
    suivre: Suivre,
    moi: OpenedSession,
    depart: str,
    monkeypatch: pytest.MonkeyPatch,
) -> None:
    """Toutes les 15 à 30 s (étude 04, « Décisions », point 1) : le nôtre est celui de FastAPI."""
    assert 15 <= sse._PING_INTERVAL <= 30
    monkeypatch.setattr(routing, "_PING_INTERVAL", 0.01)
    flux = await suivre(depart)
    ligne = await anext(flux.reponse.aiter_raw())

    assert ligne == b": ping\n\n"


# ─── Un curseur inutilisable ──────────────────────────────────────────────────


@pytest.mark.parametrize(
    "curseur",
    [
        None,
        "",
        "-1",
        "+1",
        "1 2",
        "1.0",
        "1e3",
        "0x1",
        "²",
        "\u0661",
        str(2**63),
        "9" * 5_000,
        "0",
        "9223372036854775807",
    ],
    ids=[
        "absent",
        "vide",
        "négatif",
        "signé",
        "espace",
        "décimal",
        "exposant",
        "hexadécimal",
        "exposant latin-1",
        "chiffre arabe",
        "65 bits",
        "5 000 chiffres",
        "jamais numéroté",
        "le plus grand entier",
    ],
)
async def test_un_curseur_inutilisable_rend_recharger_puis_la_fin(
    suivre: Suivre, curseur: str | None
) -> None:
    flux = await suivre(curseur)

    assert flux.reponse.status_code == 200
    assert await flux.reste() == [("recharger", None, {})]


async def test_un_curseur_d_une_autre_partie_ou_trop_en_retard_rend_recharger(
    app: FastAPI,
    suivre: Suivre,
    inscrire: Inscrire,
    moi: OpenedSession,
    commune: ActiveGame,
    maintenant: datetime,
    depart: str,
    monkeypatch: pytest.MonkeyPatch,
) -> None:
    """L'état complet le remet ensuite à jour."""
    voisin = await inscrire()
    ailleurs = await carte_de(app, voisin, await creer_partie(app, voisin))
    monkeypatch.setattr(lecture, "MAX_CATCH_UP", 3)
    await semer(app, commune.id, [await participation(app, moi)], voisines(4), maintenant)

    for curseur in (ailleurs.curseur, depart):
        assert await (await suivre(curseur)).reste() == [("recharger", None, {})]

    carte = await carte_de(app, moi, commune)
    flux = await suivre(carte.curseur)
    await rejoindre_partie(app, await inscrire(), commune.code, 3)
    assert (await flux.suivant()).type == "changements"


# ─── Les refus ────────────────────────────────────────────────────────────────


async def test_le_flux_sans_jeton_rend_401(client: AsyncClient, commune: ActiveGame) -> None:
    reponse = await client.get(f"/v1/partie/{commune.id}/flux")

    assert (reponse.status_code, reponse.json()) == (401, refus("jeton_invalide"))


async def test_le_flux_refuse_un_non_participant_puis_une_partie_finie(
    app: FastAPI,
    suivre: Suivre,
    inscrire: Inscrire,
    moi: OpenedSession,
    alice: OpenedSession,
    commune: ActiveGame,
    horloge_utc: HorlogeUtc,
) -> None:
    """Jamais entré, parti, ou partie inconnue : 403, même une fois la partie finie. Ses joueurs,
    eux, ont alors 409."""
    await faire_partir(app, alice, commune)
    jamais_entre = await inscrire()

    async def refuses() -> list[Flux]:
        return [
            await suivre("1", jamais_entre),
            await suivre("1", alice),
            await suivre("1", partie=uuid.uuid4()),
        ]

    en_cours = await refuses()
    horloge_utc.instant = commune.ends_at
    finie = await refuses()
    a_un_joueur = await suivre("1")

    assert [(f.reponse.status_code, f.reponse.json()) for f in en_cours + finie] == [
        (403, refus("non_participant"))
    ] * 6
    assert (a_un_joueur.reponse.status_code, a_un_joueur.reponse.json()) == (
        409,
        refus("partie_terminee"),
    )


async def test_un_identifiant_de_partie_mal_forme_rend_422(suivre: Suivre) -> None:
    flux = await suivre("1", partie="pas-un-uuid")

    assert (flux.reponse.status_code, flux.reponse.json()) == (422, refus("requete_invalide"))


# ─── Les fins ─────────────────────────────────────────────────────────────────


async def test_le_flux_finit_a_l_echeance_du_jeton_qui_l_a_ouvert(
    suivre: Suivre, settings: Settings, moi: OpenedSession, depart: str
) -> None:
    cle = settings.auth_access_token_key.get_secret_value()
    ouverture = datetime.now(UTC)
    jeton = issue_access_token(cle, moi.account_id, moi.session_id, ouverture, 2)
    flux = await suivre(depart, jeton=jeton)

    assert flux.reponse.status_code == 200
    assert await flux.reste() == []
    assert datetime.now(UTC).timestamp() >= int(ouverture.timestamp()) + 1.9
    assert (await suivre(depart, jeton=jeton)).reponse.status_code == 401


async def test_le_flux_finit_au_terme_de_la_partie(
    suivre: Suivre, commune: ActiveGame, horloge_utc: HorlogeUtc, depart: str
) -> None:
    horloge_utc.instant = commune.ends_at - s(0.3)
    flux = await suivre(depart)

    assert flux.reponse.status_code == 200
    assert await flux.reste() == []
    horloge_utc.instant = commune.ends_at
    assert (await suivre(depart)).reponse.status_code == 409


@pytest.mark.parametrize(("cause", "rouvert"), [("départ", 403), ("suppression", 401)])
async def test_le_flux_finit_apres_le_message_qui_porte_le_depart_de_son_joueur(
    app: FastAPI,
    suivre: Suivre,
    client: AsyncClient,
    settings: Settings,
    inscrire: Inscrire,
    alice: OpenedSession,
    commune: ActiveGame,
    depart: str,
    cause: str,
    rouvert: int,
) -> None:
    """Les autres joueurs l'apprennent aussi, et leur flux continue."""
    partante = await participation(app, alice)
    sien, celui_de_moi = await suivre(depart, alice), await suivre(depart)
    if cause == "départ":
        await faire_partir(app, alice, commune)
    else:
        supprime = await client.delete("/v1/compte", headers=autorisation(settings, alice))
        assert supprime.status_code == 204

    dernier = (await sien.reste())[-1]

    assert dernier.data == {"cells": {}, "joueurs": [], "partis": [str(partante)]}
    recus = [await celui_de_moi.suivant()]
    while not recus[-1].data["partis"]:
        recus.append(await celui_de_moi.suivant())
    assert recus[-1] == dernier
    assert (await suivre(depart, alice)).reponse.status_code == rouvert
    await rejoindre_partie(app, await inscrire(), commune.code, 5)
    assert (await celui_de_moi.suivant()).data["joueurs"][0]["color_id"] == 5


# ─── Le débit ─────────────────────────────────────────────────────────────────


async def test_un_compte_a_deux_flux_a_la_fois(
    suivre: Suivre, alice: OpenedSession, depart: str
) -> None:
    ouverts = [await suivre(depart), await suivre(depart)]
    en_trop = await suivre(depart)

    assert [flux.reponse.status_code for flux in ouverts] == [200, 200]
    assert (en_trop.reponse.status_code, en_trop.reponse.json()) == (429, refus("trop_de_requetes"))
    assert en_trop.reponse.headers["Retry-After"] == "15"
    assert (await suivre(depart, alice)).reponse.status_code == 200


@pytest.mark.parametrize(
    "fin",
    ["recharger", "terme", "départ", "client parti", "erreur", "403", "409", "erreur au refus"],
)
async def test_une_place_se_rend_a_la_fin_du_flux_quelle_qu_elle_soit(
    app: FastAPI,
    suivre: Suivre,
    moi: OpenedSession,
    commune: ActiveGame,
    horloge_utc: HorlogeUtc,
    depart: str,
    fin: str,
    inscrire: Inscrire,
    monkeypatch: pytest.MonkeyPatch,
) -> None:
    """Deux fois la même fin : deux places perdues refuseraient tout autre flux du compte."""

    async def echouer(*_: object) -> object:
        raise RuntimeError("lecture en échec")

    async def finir(rang: int) -> None:
        if fin == "recharger":
            await (await suivre(None)).reste()
        elif fin == "terme":
            horloge_utc.instant = commune.ends_at - s(0.1)
            assert await (await suivre(depart)).reste() == []
        elif fin == "départ":
            flux = await suivre(depart)
            if rang == 0:
                return
            await faire_partir(app, moi, commune)
            await flux.reste()
        elif fin == "client parti":
            await (await suivre(depart)).reponse.aclose()
        elif fin == "erreur":
            flux = await suivre(depart)
            await rejoindre_partie(app, await inscrire(), commune.code, 3 + 2 * rang)
            await flux.suivant()
            with monkeypatch.context() as patch:
                patch.setattr(diffusion, "read_changes", echouer)
                app.state.broadcaster.wake_all()
                # Fin ordinaire ou coupure, selon la tâche que l'erreur atteint la première.
                with suppress(TransportError):
                    await flux.reste()
        elif fin == "403":
            refuse = await suivre(depart, partie=uuid.uuid4())
            assert refuse.reponse.status_code == 403
        elif fin == "409":
            horloge_utc.instant = commune.ends_at
            assert (await suivre(depart)).reponse.status_code == 409
        else:
            with monkeypatch.context() as patch:
                patch.setattr(flux_routes, "present_participation", echouer)
                assert (await suivre(depart)).reponse.status_code == 500

    for rang in range(2):
        await finir(rang)

    if fin == "terme":
        horloge_utc.instant = commune.ends_at
    partie = await creer_partie(app, moi) if fin in ("terme", "départ", "409") else commune
    statut = 429
    async with asyncio.timeout(BORNE):
        while statut == 429:
            # Le départ d'un client se constate côté serveur, un instant après.
            app.state.rate_counter = FixedWindowCounter()
            statut = (await suivre("1", partie=partie.id)).reponse.status_code
    assert statut == 200


async def test_la_vingt_et_unieme_ouverture_en_dix_minutes_rend_429(
    app: FastAPI, suivre: Suivre, alice: OpenedSession
) -> None:
    horloge = Horloge()
    app.state.rate_counter = FixedWindowCounter(clock=horloge)

    for _ in range(20):
        assert await (await suivre(None)).reste() == [("recharger", None, {})]
    horloge.instant = 100.0
    en_trop = await suivre(None)

    assert (en_trop.reponse.status_code, en_trop.reponse.json()) == (429, refus("trop_de_requetes"))
    assert en_trop.reponse.headers["Retry-After"] == "500"
    assert (await suivre(None, alice)).reponse.status_code == 200
    horloge.instant = 600.0
    assert (await suivre(None)).reponse.status_code == 200
