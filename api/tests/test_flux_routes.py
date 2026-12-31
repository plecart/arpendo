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
    ecrire_au_journal,
    evenements_persistes,
    fabrique_de,
    faire_partir,
    refus,
    rejoindre_partie,
)
from fastapi import FastAPI, routing, sse
from flux import BORNE, Flux, Message, annonces_entendues
from httpx import AsyncClient, TransportError
from lots import (
    PORTE_SAINT_MARTIN,
    REPUBLIQUE,
    TEMPLE,
    capturer,
    clore,
    hexa,
    lignes_de,
    participation,
    s,
    semer,
    voisines,
    z,
)

from arpendo_api.core.fixed_window import FixedWindowCounter
from arpendo_api.core.settings import Settings
from arpendo_api.domains.compte.sessions import OpenedSession
from arpendo_api.domains.compte.suppression import delete_account
from arpendo_api.domains.compte.tokens import issue_access_token
from arpendo_api.domains.flux import diffusion, lecture
from arpendo_api.domains.flux.diffusion import Broadcaster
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
    assert set(message.data) == {"cells", "joueurs", "partis", "entrees"}
    assert message.data["cells"] == {hexa(REPUBLIQUE): voleuse}
    assert (message.data["partis"], message.data["entrees"]) == ([], [])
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
                "captured_at": z(heure - s(60)),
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
                "captured_at": z(heure),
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


async def test_une_nouvelle_seule_fait_partir_un_message(
    app: FastAPI, suivre: Suivre, commune: ActiveGame, depart: str
) -> None:
    flux = await suivre(depart)
    await ecrire_au_journal(app, commune, "game_ending", {"minutes": 10})

    message = await flux.suivant()

    ecrite = (await evenements_persistes(app, commune.id))[-1]
    assert message == Message(
        "changements",
        str(ecrite.seq),
        {
            "cells": {},
            "joueurs": [],
            "partis": [],
            "entrees": [
                {
                    "id": str(ecrite.seq),
                    "type": "fin_imminente",
                    "date": z(ecrite.created_at),
                    "joueur": None,
                    "tuiles": None,
                    "minutes": 10,
                }
            ],
        },
    )


async def test_un_client_revenu_recoit_les_nouvelles_manquees_et_elles_seules(
    app: FastAPI, suivre: Suivre, inscrire: Inscrire, alice: OpenedSession, commune: ActiveGame
) -> None:
    """Alice est arrivée avant ce curseur."""
    vu = (await evenements_persistes(app, commune.id))[-1].seq
    chloe = await inscrire()
    await rejoindre_partie(app, chloe, commune.code, 5)
    await faire_partir(app, chloe, commune)

    revenu = await suivre(str(vu))
    manquees = (await revenu.suivant()).data["entrees"]
    await ecrire_au_journal(app, commune, "game_ending", {"minutes": 10})
    suivantes = (await revenu.suivant()).data["entrees"]

    assert [(e["type"], e["joueur"]["pseudo"]) for e in manquees] == [
        ("depart", chloe.pseudo),
        ("arrivee", chloe.pseudo),
    ]
    assert [e["type"] for e in suivantes] == ["fin_imminente"]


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


def jeton_de_deux_secondes(settings: Settings, joueur: OpenedSession) -> str:
    cle = settings.auth_access_token_key.get_secret_value()
    return issue_access_token(cle, joueur.account_id, joueur.session_id, datetime.now(UTC), 2)


@pytest.mark.parametrize("terme_passe", [False, True], ids=["en-cours", "terme-passe"])
async def test_le_flux_finit_a_l_echeance_du_jeton_qui_l_a_ouvert(
    suivre: Suivre,
    settings: Settings,
    moi: OpenedSession,
    commune: ActiveGame,
    horloge_utc: HorlogeUtc,
    depart: str,
    terme_passe: bool,
) -> None:
    """Même si rien ne clôt la partie après son terme."""
    ouverture = datetime.now(UTC)
    jeton = jeton_de_deux_secondes(settings, moi)
    flux = await suivre(depart, jeton=jeton)
    if terme_passe:
        horloge_utc.instant = commune.ends_at

    assert flux.reponse.status_code == 200
    assert await flux.reste() == []
    assert datetime.now(UTC).timestamp() >= int(ouverture.timestamp()) + 1.9
    assert (await suivre(depart, jeton=jeton)).reponse.status_code == 401


async def test_le_flux_passe_le_terme_puis_finit_par_la_cloture_qu_il_annonce(
    app: FastAPI,
    suivre: Suivre,
    alice: OpenedSession,
    commune: ActiveGame,
    horloge_utc: HorlogeUtc,
    depart: str,
) -> None:
    """À chaque joueur, et l'entrée `fin` part avant le message `fin`. Le terme passe pour de vrai,
    à la boucle qui borne les flux."""
    horloge_utc.instant = commune.ends_at - s(0.1)
    ouverts = [await suivre(depart), await suivre(depart, alice)]
    horloge_utc.instant = commune.ends_at
    await asyncio.sleep(0.3)
    await clore(app, commune)

    for flux in ouverts:
        dernier, fin = await flux.reste()
        assert [entree["type"] for entree in dernier.data["entrees"]] == ["fin"]
        assert fin == ("fin", None, {})
    assert (await suivre(depart)).reponse.status_code == 409


async def test_le_flux_d_un_compte_supprime_apres_le_terme_finit_a_la_cloture_sans_l_annoncer(
    app: FastAPI,
    suivre: Suivre,
    alice: OpenedSession,
    commune: ActiveGame,
    horloge_utc: HorlogeUtc,
    depart: str,
) -> None:
    sien, celui_de_moi = await suivre(depart, alice), await suivre(depart)
    horloge_utc.instant = commune.ends_at
    async with fabrique_de(app).begin() as session:
        await delete_account(session, alice.account_id, commune.ends_at)
    await clore(app, commune)

    (dernier, fin), (sien_dernier,) = await celui_de_moi.reste(), await sien.reste()
    assert [entree["type"] for entree in dernier.data["entrees"]] == ["fin"]
    assert (fin, sien_dernier) == (("fin", None, {}), dernier)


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

    (nouvelle,) = dernier.data["entrees"]
    assert dernier.data == {
        "cells": {},
        "joueurs": [],
        "partis": [str(partante)],
        "entrees": [nouvelle],
    }
    assert (nouvelle["type"], nouvelle["tuiles"]) == ("depart", 0)
    pseudo = alice.pseudo if cause == "départ" else None
    assert nouvelle["joueur"] == {
        "player_game_id": str(partante),
        "pseudo": pseudo,
        "color_id": 2,
    }
    recus = [await celui_de_moi.suivant()]
    while not recus[-1].data["partis"]:
        recus.append(await celui_de_moi.suivant())
    assert recus[-1] == dernier
    assert (await suivre(depart, alice)).reponse.status_code == rouvert
    await rejoindre_partie(app, await inscrire(), commune.code, 5)
    assert (await celui_de_moi.suivant()).data["joueurs"][0]["color_id"] == 5


# ─── Le débit ─────────────────────────────────────────────────────────────────


async def test_un_troisieme_flux_du_compte_finit_le_plus_ancien(
    app: FastAPI,
    suivre: Suivre,
    inscrire: Inscrire,
    alice: OpenedSession,
    commune: ActiveGame,
    depart: str,
) -> None:
    """Et lui seul : les deux suivants, et celui d'un autre compte, vivent."""
    ancien, d_alice = await suivre(depart), await suivre(depart, alice)
    second, troisieme = await suivre(depart), await suivre(depart)

    assert troisieme.reponse.status_code == 200
    assert await ancien.reste() == []
    await rejoindre_partie(app, await inscrire(), commune.code, 5)
    for flux in (d_alice, second, troisieme):
        assert (await flux.suivant()).data["joueurs"][0]["color_id"] == 5


@pytest.mark.parametrize(("refuse", "statut"), [("partie inconnue", 403), ("terme", 409)])
async def test_une_ouverture_refusee_ne_finit_aucun_flux(
    app: FastAPI,
    suivre: Suivre,
    inscrire: Inscrire,
    commune: ActiveGame,
    horloge_utc: HorlogeUtc,
    depart: str,
    refuse: str,
    statut: int,
) -> None:
    ouverts = [await suivre(depart), await suivre(depart)]
    maintenant = horloge_utc.instant
    if refuse == "terme":
        horloge_utc.instant = commune.ends_at

    en_trop = await suivre(
        depart, partie=uuid.uuid4() if refuse == "partie inconnue" else commune.id
    )

    assert en_trop.reponse.status_code == statut
    horloge_utc.instant = maintenant
    await rejoindre_partie(app, await inscrire(), commune.code, 5)
    for flux in ouverts:
        assert (await flux.suivant()).data["joueurs"][0]["color_id"] == 5


@pytest.mark.parametrize(
    "fin", ["recharger", "clôture", "échéance", "départ", "client parti", "erreur", "remplacé"]
)
async def test_un_flux_fini_ne_laisse_rien_en_memoire(
    app: FastAPI,
    suivre: Suivre,
    settings: Settings,
    moi: OpenedSession,
    commune: ActiveGame,
    depart: str,
    fin: str,
    inscrire: Inscrire,
    monkeypatch: pytest.MonkeyPatch,
) -> None:
    diffuseur: Broadcaster = app.state.broadcaster

    async def echouer(*_: object) -> object:
        raise RuntimeError("lecture en échec")

    jeton = jeton_de_deux_secondes(settings, moi) if fin == "échéance" else None
    flux = await suivre(None if fin == "recharger" else depart, jeton=jeton)
    if fin == "clôture":
        await clore(app, commune)
    elif fin == "départ":
        await faire_partir(app, moi, commune)
    elif fin == "client parti":
        await flux.reponse.aclose()
    elif fin == "erreur":
        await rejoindre_partie(app, await inscrire(), commune.code, 3)
        await flux.suivant()
        monkeypatch.setattr(diffusion, "read_changes", echouer)
        diffuseur.wake_all()
    elif fin == "remplacé":
        for remplacant in [await suivre(depart), await suivre(depart)]:
            await remplacant.reponse.aclose()
    if fin != "client parti":
        # Fin ordinaire ou coupure, selon la tâche que l'erreur atteint la première.
        with suppress(TransportError):
            await flux.reste()

    async with asyncio.timeout(BORNE):
        while diffuseur._streams or diffuseur._signals:
            # Le départ d'un client se constate côté serveur, un instant après.
            await asyncio.sleep(0.01)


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
