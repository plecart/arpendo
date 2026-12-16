"""Le pseudo (cadrage §5.1 ; ADR `backend-10`, décisions 2 et 3) : son format, contre la table
partagée avec le client, le filtre de grossièretés, et son choix par `PUT /v1/compte/pseudo`."""

import hashlib
import re
import secrets
import uuid
from collections.abc import Awaitable, Callable, Coroutine
from typing import Any

import pytest
from conftest import (
    Horloge,
    Ouvrir,
    autorisation,
    choisir,
    en_concurrence,
    fabrique_de,
    pseudo_neuf,
    refus,
    table_de_contrat,
)
from fastapi import FastAPI
from httpx import AsyncClient, Response
from sqlalchemy.ext.asyncio import AsyncSession

from arpendo_api.core.fixed_window import FixedWindowCounter
from arpendo_api.core.settings import Settings
from arpendo_api.domains.compte.models import Account, PseudoClaim
from arpendo_api.domains.compte.pseudo import (
    PseudoRefused,
    choose_pseudo,
    has_valid_format,
    is_profane,
    load_profanities,
)
from arpendo_api.domains.compte.sessions import OpenedSession
from arpendo_api.domains.compte.suppression import delete_account

PSEUDO = table_de_contrat("pseudo.json")
"""La table de cas du format (décision 7 de #154), lue aussi par `dotnet test` dans #158.

`has_valid_format` garde ses propres valeurs et ne lit pas la table : c'est cette suite qui la
lit, et elle rougit si la table contredit le validateur. La contrainte `CHECK` de la base est
éprouvée sur les mêmes cas, dans `test_compte_schema.py`."""

CAS_DU_PSEUDO = 27
"""Le nombre de cas de la table, épinglé : sans lui, un cas retiré passerait sans un mot."""

SORTIES = {"valide", "trop_court", "trop_long", "hors_du_jeu"}
"""Les verdicts de la table. Le serveur ne distingue que `valide` du reste, tout autre verdict
rendant `422 pseudo_format` ; le client en tire son message (spec UX §4.1, « Format invalide »)."""


def test_la_table_du_pseudo_porte_ses_cas_sous_des_noms_uniques_et_des_verdicts_connus() -> None:
    noms = [cas["nom"] for cas in PSEUDO["cas"]]

    assert len(noms) == CAS_DU_PSEUDO
    assert len(set(noms)) == len(noms), "un nom de cas identifie un test : il est unique"
    assert {cas["sortie"] for cas in PSEUDO["cas"]} == SORTIES


@pytest.mark.parametrize("cas", PSEUDO["cas"], ids=[cas["nom"] for cas in PSEUDO["cas"]])
def test_le_validateur_rend_le_verdict_de_chaque_cas_de_la_table(cas: dict[str, str]) -> None:
    assert has_valid_format(cas["entree"]) is (cas["sortie"] == "valide")


# ─── Le filtre de grossièretés (décision 3 de #154) ───────────────────────────

FILTRE = ("con", "fuck")
"""Une liste injectée : une entrée courte, de trois lettres, et une de quatre, la plus courte qui
se cherche partout."""

VERDICTS_DU_FILTRE = {
    "longue-au-debut": ("Fuckit", True),
    "longue-au-milieu": ("aFUCKb", True),
    "longue-a-la-fin": ("NoFuck", True),
    "courte-seule": ("con", True),
    "courte-seule-en-majuscules": ("CON", True),
    "courte-en-fin-apres-un-tiret": ("gros-con", True),
    "courte-entre-tirets": ("le-con-x", True),
    "courte-entre-soulignes": ("le_con_x", True),
    "courte-en-tete-avant-un-souligne": ("con_x", True),
    "courte-collee-au-debut": ("Constance", False),
    "courte-collee-a-la-fin": ("Falcon", False),
    "courte-collee-au-milieu": ("acona", False),
    "courte-collee-a-un-segment": ("le-conx", False),
    "aucune-entree": ("Alex", False),
}
"""Une entrée de quatre lettres ou plus est refusée où qu'elle soit ; une plus courte, comme
segment entier seulement, entre le début, la fin, `-` ou `_` — toujours sans la casse."""


@pytest.mark.parametrize(("pseudo", "refuse"), VERDICTS_DU_FILTRE.values(), ids=VERDICTS_DU_FILTRE)
def test_le_filtre_refuse_une_entree_longue_partout_et_une_courte_en_segment(
    pseudo: str, refuse: bool
) -> None:
    assert is_profane(pseudo, FILTRE) is refuse


def test_la_liste_reelle_est_non_vide_en_minuscules_dans_le_jeu_du_pseudo_et_sans_doublon() -> None:
    """Une entrée en majuscules, accentuée ou hors du jeu ne refuserait jamais rien : le pseudo est
    comparé en minuscules, et il n'a que `a-z`, `0-9`, `-` et `_` à lui opposer."""
    entrees = load_profanities()

    assert entrees, "témoin : la liste réelle est vide"
    assert [e for e in entrees if not re.fullmatch(r"[a-z0-9_-]+", e)] == []
    assert len(set(entrees)) == len(entrees)


MOTS_COURANTS = [
    "Constance",
    "Computer",
    "Dispute",
    "Technique",
    "Fichier",
    "Salopette",
    "Bordelais",
    "Cockpit",
    "Scunthorpe",
    "Torpedo",
    "Montenegro",
]
"""Des mots courants où se logent des grossièretés que la graine a donc écartées — `pute`,
`nique`, `chier`, `salope`, `bordel`, `cock`, `cunt`, `pedo`, `negro` : une entrée longue refuse
tout pseudo qui la contient —, et `Constance`, où `con`, courte, ne forme pas un segment. Une
entrée ajoutée qui en refuse un rougit ici."""


@pytest.mark.parametrize("mot", MOTS_COURANTS)
def test_la_liste_reelle_laisse_passer_les_mots_courants(mot: str) -> None:
    assert not is_profane(mot, load_profanities())


# ─── PUT /v1/compte/pseudo ────────────────────────────────────────────────────


async def test_un_pseudo_choisi_est_pose_avec_l_empreinte_de_sa_forme_en_minuscules(
    app: FastAPI, client: AsyncClient, ouvrir: Ouvrir, settings: Settings
) -> None:
    ouverte = await ouvrir()
    pseudo = f"Alex-{secrets.token_hex(4)}"

    reponse = await choisir(client, settings, ouverte, pseudo)

    assert (reponse.status_code, reponse.json()) == (200, {"pseudo": pseudo})
    empreinte = hashlib.sha256(pseudo.lower().encode()).digest()
    async with fabrique_de(app)() as session:
        compte = await session.get_one(Account, ouverte.account_id)
        reservee = await session.get(PseudoClaim, empreinte)
    assert (compte.pseudo, compte.pseudo_digest) == (pseudo, empreinte)
    assert reservee is not None, "l'empreinte du compte est réservée dans `pseudo_claim`"
    lu = await client.get("/v1/compte", headers=autorisation(settings, ouverte))
    assert lu.json()["pseudo"] == pseudo


HORS_FORMAT = [cas for cas in PSEUDO["cas"] if cas["sortie"] != "valide"]


@pytest.mark.parametrize("cas", HORS_FORMAT, ids=[cas["nom"] for cas in HORS_FORMAT])
async def test_chaque_cas_hors_format_de_la_table_rend_422_pseudo_format(
    client: AsyncClient, ouvrir: Ouvrir, settings: Settings, cas: dict[str, str]
) -> None:
    reponse = await choisir(client, settings, await ouvrir(), cas["entree"])

    assert (reponse.status_code, reponse.json()) == (422, refus("pseudo_format"))


async def test_le_filtre_refuse_gros_con_en_422_pseudo_refuse_et_accepte_constance(
    app: FastAPI, client: AsyncClient, ouvrir: Ouvrir, settings: Settings
) -> None:
    """Le refus ne dit jamais l'entrée en cause (spec UX §4.1) : rien d'autre que son code."""
    app.state.profanities = ("con",)

    refuse = await choisir(client, settings, await ouvrir(), "gros-con")
    accepte = await choisir(client, settings, await ouvrir(), "Constance")

    assert (refuse.status_code, refuse.json()) == (422, refus("pseudo_refuse"))
    assert accepte.status_code == 200


async def test_l_application_refuse_une_entree_de_la_liste_reelle_sans_liste_injectee(
    client: AsyncClient, ouvrir: Ouvrir, settings: Settings
) -> None:
    """Les autres refus du filtre injectent leur liste : celui-ci garde celle que `create_app` lit
    dans `grossieretes.txt`, par une entrée qui ferait seule un pseudo bien formé."""
    entree = next(entree for entree in load_profanities() if has_valid_format(entree))

    reponse = await choisir(client, settings, await ouvrir(), entree)

    assert (reponse.status_code, reponse.json()) == (422, refus("pseudo_refuse"))


async def test_un_second_choix_rend_409_pseudo_deja_choisi_sans_reserver_le_second(
    client: AsyncClient, ouvrir: Ouvrir, settings: Settings
) -> None:
    ouverte = await ouvrir()
    premier, second = pseudo_neuf(), pseudo_neuf()
    assert (await choisir(client, settings, ouverte, premier)).status_code == 200

    reponse = await choisir(client, settings, ouverte, second)

    assert (reponse.status_code, reponse.json()) == (409, refus("pseudo_deja_choisi"))
    assert (await choisir(client, settings, await ouvrir(), second)).status_code == 200


@pytest.mark.parametrize("forme", [str.lower, str.upper, str.swapcase])
async def test_un_pseudo_pris_sous_une_autre_casse_rend_409_pseudo_indisponible(
    client: AsyncClient, ouvrir: Ouvrir, settings: Settings, forme: Callable[[str], str]
) -> None:
    """L'unicité sans la casse ne tient qu'au service : `pseudo_claim` ne garde que l'empreinte,
    et la base ne la lie pas au pseudo."""
    pris = f"Alex{secrets.token_hex(4)}"
    assert (await choisir(client, settings, await ouvrir(), pris)).status_code == 200

    reponse = await choisir(client, settings, await ouvrir(), forme(pris))

    assert (reponse.status_code, reponse.json()) == (409, refus("pseudo_indisponible"))


async def test_les_refus_se_jugent_dans_l_ordre_format_filtre_deja_choisi_disponibilite(
    app: FastAPI, client: AsyncClient, ouvrir: Ouvrir, settings: Settings
) -> None:
    """Un compte qui a déjà son pseudo, devant un pseudo qui cumule les refus : c'est le premier de
    l'ordre qui répond (décision [T] de la PR #179)."""
    app.state.profanities = ("fuck",)
    ouverte, pris = await ouvrir(), pseudo_neuf()
    assert (await choisir(client, settings, ouverte, pseudo_neuf())).status_code == 200
    assert (await choisir(client, settings, await ouvrir(), pris)).status_code == 200

    reponses = [await choisir(client, settings, ouverte, p) for p in ("Fuck.", "Fuckit", pris)]

    assert [r.json()["detail"]["code"] for r in reponses] == [
        "pseudo_format",
        "pseudo_refuse",
        "pseudo_deja_choisi",
    ]


def _choix(
    account_id: uuid.UUID, pseudo: str
) -> Callable[[AsyncSession], Coroutine[Any, Any, str | None]]:
    """Le choix de ce pseudo pour ce compte, dans la transaction qu'on lui donne : le code de son
    refus, ou ``None`` s'il a réservé."""

    async def choisir_dans(session: AsyncSession) -> str | None:
        try:
            await choose_pseudo(session, account_id, pseudo, ())
        except PseudoRefused as refuse:
            return refuse.code
        return None

    return choisir_dans


async def test_deux_choix_concurrents_du_meme_pseudo_n_en_servent_qu_un(
    app: FastAPI, ouvrir: Ouvrir
) -> None:
    """Le second attend sur la clé que le premier a posée sans la commettre, puis la trouve prise
    (ADR `backend-10`, décision 2) : le premier réserve, le second est refusé
    `pseudo_indisponible` — le 409 de la route."""
    premier, second = await ouvrir(), await ouvrir()
    pseudo = pseudo_neuf()

    codes = await en_concurrence(
        app, _choix(premier.account_id, pseudo), _choix(second.account_id, pseudo.upper())
    )

    assert codes == (None, "pseudo_indisponible")


async def test_deux_choix_concurrents_d_un_meme_compte_se_suivent(
    app: FastAPI, ouvrir: Ouvrir
) -> None:
    """Le compte est lu sous verrou : le second choix attend le premier, puis le trouve fait —
    `409 pseudo_deja_choisi`, sans avoir rien réservé."""
    compte = (await ouvrir()).account_id

    codes = await en_concurrence(app, _choix(compte, pseudo_neuf()), _choix(compte, pseudo_neuf()))

    assert codes == (None, "pseudo_deja_choisi")


async def test_un_compte_supprime_entre_la_dependance_et_le_verrou_rend_401_session_inconnue(
    app: FastAPI, client: AsyncClient, ouvrir: Ouvrir, settings: Settings
) -> None:
    """La dépendance a lu le compte ; sa suppression, en cours, tient le verrou que le choix attend,
    puis commet. Le compte n'est plus, sa session non plus, en cascade : `401 session_inconnue`, le
    refus que la dépendance aurait rendu une requête plus tard (décision [T] de la PR #179)."""
    ouverte = await ouvrir()

    async def supprimer(session: AsyncSession) -> None:
        await delete_account(session, ouverte.account_id)

    async def choisir_un_pseudo(_: AsyncSession) -> Response:
        return await choisir(client, settings, ouverte, pseudo_neuf())

    _, reponse = await en_concurrence(app, supprimer, choisir_un_pseudo)

    assert (reponse.status_code, reponse.json(), reponse.headers.get("WWW-Authenticate")) == (
        401,
        refus("session_inconnue"),
        "Bearer",
    )


# ─── GET /v1/compte/pseudo/disponibilite ──────────────────────────────────────


async def disponibilite(
    client: AsyncClient, settings: Settings, ouverte: OpenedSession, pseudo: str
) -> Response:
    return await client.get(
        "/v1/compte/pseudo/disponibilite",
        params={"pseudo": pseudo},
        headers=autorisation(settings, ouverte),
    )


async def _libre(client: AsyncClient, settings: Settings, ouvrir: Ouvrir) -> str:
    return pseudo_neuf()


async def _pris_sous_une_autre_casse(
    client: AsyncClient, settings: Settings, ouvrir: Ouvrir
) -> str:
    pris = pseudo_neuf()
    assert (await choisir(client, settings, await ouvrir(), pris)).status_code == 200
    return pris.upper()


async def _hors_format(client: AsyncClient, settings: Settings, ouvrir: Ouvrir) -> str:
    return "aé"


async def _refuse_par_le_filtre(client: AsyncClient, settings: Settings, ouvrir: Ouvrir) -> str:
    return "gros-con"


Demande = Callable[[AsyncClient, Settings, Ouvrir], Awaitable[str]]

MOTIFS: dict[str, tuple[Demande, dict[str, object]]] = {
    "disponible": (_libre, {"disponible": True, "motif": None}),
    "pseudo_format": (_hors_format, {"disponible": False, "motif": "pseudo_format"}),
    "pseudo_refuse": (_refuse_par_le_filtre, {"disponible": False, "motif": "pseudo_refuse"}),
    "pseudo_indisponible": (
        _pris_sous_une_autre_casse,
        {"disponible": False, "motif": "pseudo_indisponible"},
    ),
}
"""Les quatre états du champ de la spec UX §4.1 qui viennent du serveur, sous les codes de
`PUT /v1/compte/pseudo` (décision [T] de la PR #179)."""


@pytest.mark.parametrize(("demande", "attendu"), MOTIFS.values(), ids=MOTIFS)
async def test_la_disponibilite_rend_le_motif_que_rendrait_le_choix(
    app: FastAPI,
    client: AsyncClient,
    ouvrir: Ouvrir,
    settings: Settings,
    demande: Demande,
    attendu: dict[str, object],
) -> None:
    app.state.profanities = ("con",)
    pseudo = await demande(client, settings, ouvrir)

    reponse = await disponibilite(client, settings, await ouvrir(), pseudo)

    assert (reponse.status_code, reponse.json()) == (200, attendu)


async def test_la_disponibilite_ne_reserve_rien(
    client: AsyncClient, ouvrir: Ouvrir, settings: Settings
) -> None:
    pseudo = pseudo_neuf()
    assert (await disponibilite(client, settings, await ouvrir(), pseudo)).status_code == 200

    assert (await choisir(client, settings, await ouvrir(), pseudo)).status_code == 200


# ─── Les débits par compte ────────────────────────────────────────────────────


async def _choisir_hors_format(
    client: AsyncClient, settings: Settings, ouverte: OpenedSession
) -> Response:
    return await choisir(client, settings, ouverte, "aé")


async def _verifier(client: AsyncClient, settings: Settings, ouverte: OpenedSession) -> Response:
    return await disponibilite(client, settings, ouverte, "aé")


@pytest.mark.parametrize(
    ("requete", "quota", "fenetre", "servie"),
    [(_choisir_hors_format, 20, 3600, 422), (_verifier, 30, 60, 200)],
    ids=["choix-20-par-heure", "disponibilite-30-par-minute"],
)
async def test_au_dela_de_son_debit_un_compte_recoit_429_et_un_autre_reste_servi(
    app: FastAPI,
    client: AsyncClient,
    ouvrir: Ouvrir,
    settings: Settings,
    requete: Callable[[AsyncClient, Settings, OpenedSession], Awaitable[Response]],
    quota: int,
    fenetre: int,
    servie: int,
) -> None:
    """Chaque requête compte, refusée ou non : un compte n'essaie pas plus de pseudos que son
    débit, quel que soit leur sort (ADR `backend-09`, décision 4)."""
    app.state.rate_counter = FixedWindowCounter(clock=Horloge())
    ouverte, autre = await ouvrir(), await ouvrir()
    for _ in range(quota):
        assert (await requete(client, settings, ouverte)).status_code == servie

    refuse = await requete(client, settings, ouverte)

    assert (refuse.status_code, refuse.json()) == (429, refus("trop_de_requetes"))
    assert refuse.headers["Retry-After"] == str(fenetre)
    assert (await requete(client, settings, autre)).status_code == servie
