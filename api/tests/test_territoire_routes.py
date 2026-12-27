"""La route des lots de positions (décisions 1 à 3 de #226) : son contrat, ses refus et ses bornes.

Ce qu'un lot écrit est éprouvé par `test_lots_de_positions.py`, la course contre la suppression du
compte par `test_suppression.py` et `test_suppression_des_positions.py`."""

import json
from collections.abc import Awaitable, Callable
from datetime import UTC, datetime, timedelta
from typing import Any

import pytest
import sentry_sdk
from conftest import (
    ABSENT,
    Horloge,
    HorlogeUtc,
    Inscrire,
    Ouvrir,
    autorisation,
    creer_partie,
    poser_statut,
    refus,
)
from fastapi import FastAPI
from httpx import AsyncClient, Response
from lots import (
    PORTE_SAINT_MARTIN,
    REPUBLIQUE,
    TEMPLE,
    base,
    compter,
    corps_de,
    hexa,
    lignes_de,
    lot,
    point,
    s,
)
from pydantic import ValidationError
from sqlalchemy import event

from arpendo_api.core.fixed_window import FixedWindowCounter
from arpendo_api.core.settings import Settings
from arpendo_api.domains.compte.sessions import OpenedSession
from arpendo_api.domains.territoire.models import PositionBatch
from arpendo_api.domains.territoire.routes import SentBatch, SentPoint

Envoyer = Callable[..., Awaitable[Response]]
"""Envoie ce corps à `POST /v1/positions`, au nom de `moi` ou du joueur donné."""


@pytest.fixture
def envoyer(client: AsyncClient, settings: Settings, moi: OpenedSession) -> Envoyer:
    async def envoyer_un(corps: object, joueur: OpenedSession = moi) -> Response:
        # `json.dumps` et non `json=` : httpx refuse `NaN`, que `json.loads` accepte côté serveur.
        en_tetes = {**autorisation(settings, joueur), "Content-Type": "application/json"}
        return await client.post("/v1/positions", content=json.dumps(corps), headers=en_tetes)

    return envoyer_un


# ─── Un lot appliqué ──────────────────────────────────────────────────────────


async def test_un_lot_rend_ses_captures_le_drapeau_les_tuiles_et_le_score(
    app: FastAPI, envoyer: Envoyer, maintenant: datetime, horloge_utc: HorlogeUtc
) -> None:
    """Le lot arrive une seconde après son envoi : ses positions se datent à l'horloge de
    l'application."""
    envoye = lot(
        maintenant,
        point(maintenant - s(5), REPUBLIQUE),
        point(maintenant - s(4), TEMPLE, simulee=True),
    )
    horloge_utc.instant += s(1)

    reponse = await envoyer(corps_de(envoye))

    assert reponse.status_code == 200
    prise = (maintenant - s(4)).isoformat().replace("+00:00", "Z")
    assert reponse.json() == {
        "captures": [{"cell": hexa(REPUBLIQUE), "captured_at": prise}],
        "trop_rapide": False,
        "tuiles": 1,
        "score": 100,
    }
    (garde,) = await lignes_de(app, PositionBatch)
    assert (garde["id"], garde["sent_at"], garde["received_at"]) == (
        envoye.id,
        maintenant,
        horloge_utc.instant,
    )


async def test_un_reessai_rend_la_meme_reponse_a_l_octet(
    app: FastAPI, envoyer: Envoyer, maintenant: datetime, horloge_utc: HorlogeUtc
) -> None:
    """Le réessai garde son `id`, refait son `sent_at`, et arrive après un autre lot."""
    envoye = lot(maintenant, point(maintenant - s(1), TEMPLE), point(maintenant, REPUBLIQUE))
    premier = await envoyer(corps_de(envoye))
    horloge_utc.instant += s(60)
    heure = horloge_utc.instant
    await envoyer(corps_de(lot(heure, point(heure, PORTE_SAINT_MARTIN))))
    avant = await base(app)

    reessai = await envoyer(corps_de(envoye._replace(sent_at=heure)))

    assert (reessai.status_code, reessai.content) == (200, premier.content)
    assert len(premier.json()["captures"]) == 2
    assert await base(app) == avant


@pytest.mark.parametrize("settings", [{"capture_max_accuracy_meters": 5}], indirect=True)
async def test_la_marge_d_erreur_admise_est_celle_des_reglages(
    envoyer: Envoyer, maintenant: datetime
) -> None:
    precise, imprecise = point(maintenant, TEMPLE, 5.0), point(maintenant, REPUBLIQUE, 5.1)

    reponse = await envoyer(corps_de(lot(maintenant, precise, imprecise)))

    assert [capture["cell"] for capture in reponse.json()["captures"]] == [hexa(TEMPLE)]


async def test_l_alerte_de_volume_part_apres_le_commit_du_lot(
    app: FastAPI, envoyer: Envoyer, maintenant: datetime, monkeypatch: pytest.MonkeyPatch
) -> None:
    await compter(app, 149_999)
    ordre: list[str] = []
    event.listen(app.state.engine.sync_engine, "commit", lambda _: ordre.append("commit"))
    monkeypatch.setattr(sentry_sdk, "capture_event", lambda _: ordre.append("alerte"))

    for lieu in (REPUBLIQUE, TEMPLE):
        reponse = await envoyer(corps_de(lot(maintenant, point(maintenant, lieu))))
        assert reponse.status_code == 200

    assert ordre == ["commit", "alerte", "commit"]


# ─── Les refus d'un joueur ────────────────────────────────────────────────────


async def test_un_lot_bien_forme_sans_jeton_rend_401(
    app: FastAPI, client: AsyncClient, moi: OpenedSession, maintenant: datetime
) -> None:
    corps = corps_de(lot(maintenant, point(maintenant, REPUBLIQUE)))

    reponse = await client.post("/v1/positions", json=corps)

    assert (reponse.status_code, reponse.json()) == (401, refus("jeton_invalide"))
    assert reponse.headers["WWW-Authenticate"] == "Bearer"
    assert await lignes_de(app, PositionBatch) == []


async def test_un_compte_banni_ou_sans_pseudo_est_refuse(
    app: FastAPI, envoyer: Envoyer, ouvrir: Ouvrir, moi: OpenedSession, maintenant: datetime
) -> None:
    corps = corps_de(lot(maintenant, point(maintenant, REPUBLIQUE)))
    await poser_statut(app, moi, "banned")

    banni, sans_pseudo = await envoyer(corps), await envoyer(corps, await ouvrir())

    assert (banni.status_code, banni.json()) == (403, refus("compte_banni"))
    assert (sans_pseudo.status_code, sans_pseudo.json()) == (403, refus("pseudo_requis"))
    assert await lignes_de(app, PositionBatch) == []


async def test_sans_partie_active_un_lot_rend_409_et_n_ecrit_rien(
    app: FastAPI, envoyer: Envoyer, inscrire: Inscrire, horloge_utc: HorlogeUtc
) -> None:
    """Jamais entré dans une partie, ou la sienne arrivée à son terme."""
    jamais_entre, hors_delai = await inscrire(), await inscrire()
    partie = await creer_partie(app, hors_delai, 1_800)
    horloge_utc.instant = partie.ends_at
    corps = corps_de(lot(partie.ends_at, point(partie.ends_at, REPUBLIQUE)))
    avant = await base(app)

    reponses = [await envoyer(corps, joueur) for joueur in (jamais_entre, hors_delai)]

    assert [(r.status_code, r.json()) for r in reponses] == [
        (409, refus("aucune_partie_active"))
    ] * 2
    assert await base(app) == avant


# ─── Le débit ─────────────────────────────────────────────────────────────────


async def test_le_trente_et_unieme_lot_de_la_minute_rend_429_avec_son_delai(
    app: FastAPI, envoyer: Envoyer, alice: OpenedSession, maintenant: datetime
) -> None:
    """Un lot refusé compte comme un autre, même malformé : le compteur passe avant la validation.
    Le débit est celui du compte, et se rouvre à la clôture de sa fenêtre."""
    horloge = Horloge()
    app.state.rate_counter = FixedWindowCounter(clock=horloge)
    corps = corps_de(lot(maintenant, point(maintenant, REPUBLIQUE)))
    malforme = {**corps, "points": []}

    statuts = [(await envoyer(corps if n % 2 else malforme)).status_code for n in range(30)]
    horloge.instant = 20.0
    en_trop = await envoyer(corps)

    assert statuts == [422, 200] * 15
    assert (en_trop.status_code, en_trop.json()) == (429, refus("trop_de_requetes"))
    assert en_trop.headers["Retry-After"] == "40"
    assert (await envoyer(corps, alice)).status_code == 200
    horloge.instant = 60.0
    assert (await envoyer(corps)).status_code == 200


# ─── La forme du lot ──────────────────────────────────────────────────────────

EXTREMES = ("0001-01-01T00:00:00+14:00", "9999-12-31T23:59:59-14:00")
"""Deux dates bien formées que PostgreSQL ne sait pas ranger : leur instant UTC sort du
calendrier de Python."""

DATES_REFUSEES: list[object] = [
    1_800_000_000,
    "1800000000",
    True,
    None,
    ABSENT,
    "hier",
    "2026-12-27",
    "2026-12-27T10:00:00",
    "1969-12-31T23:59:59Z",
    "2100-01-01T00:00:00Z",
    *EXTREMES,
]

NOMBRES_REFUSES: list[object] = ["48.8", True, None, ABSENT, float("nan"), float("inf"), 10**400]

MALFORMES: list[tuple[str, object]] = [
    *[("id", v) for v in (12, "pas-un-uuid", True, None, ABSENT)],
    *[(champ, v) for champ in ("sent_at", "recorded_at") for v in DATES_REFUSEES],
    *[("points", v) for v in (None, ABSENT, [], {}, "", [None], [[]])],
    *[(c, v) for c in ("latitude", "longitude", "accuracy") for v in NOMBRES_REFUSES],
    *[("latitude", v) for v in (91, -91, 90.0001)],
    *[("longitude", v) for v in (181, -181, 180.0001)],
    *[("accuracy", v) for v in (-1, -0.1)],
    *[("is_mock", v) for v in (0, 1, "false", None, ABSENT)],
]
"""Chaque champ hors de ses bornes, d'un autre type, ou absent. H3 replierait une latitude de 91
sur le globe, en silence."""


@pytest.mark.parametrize(("champ", "valeur"), MALFORMES)
async def test_un_champ_malforme_rend_422_et_n_ecrit_rien(
    app: FastAPI, envoyer: Envoyer, maintenant: datetime, champ: str, valeur: object
) -> None:
    corps = corps_de(lot(maintenant, point(maintenant, REPUBLIQUE), point(maintenant, TEMPLE)))
    porteur = corps if champ in corps else corps["points"][1]
    assert champ in porteur, "témoin : le champ existe"
    if valeur is ABSENT:
        del porteur[champ]
    else:
        porteur[champ] = valeur

    reponse = await envoyer(corps)

    assert (reponse.status_code, reponse.json()) == (422, refus("requete_invalide"))
    assert await lignes_de(app, PositionBatch) == []


@pytest.mark.parametrize(
    ("latitude", "longitude", "marge"), [(90, 180, 0), (-90, -180, 1e308), (0, 0, 10**20)]
)
async def test_les_bornes_elles_memes_et_les_nombres_entiers_sont_acceptes(
    envoyer: Envoyer, maintenant: datetime, latitude: float, longitude: float, marge: float
) -> None:
    envoye = lot(maintenant, point(maintenant, (latitude, longitude), marge))

    assert (await envoyer(corps_de(envoye))).status_code == 200


async def test_300_positions_passent_301_non(
    app: FastAPI, envoyer: Envoyer, maintenant: datetime
) -> None:
    positions = [point(maintenant - s(n), REPUBLIQUE) for n in range(301)]

    admis = await envoyer(corps_de(lot(maintenant, *positions[:300])))
    refuse = await envoyer(corps_de(lot(maintenant, *positions)))

    assert admis.status_code == 200
    assert (refuse.status_code, refuse.json()) == (422, refus("requete_invalide"))
    (garde,) = await lignes_de(app, PositionBatch)
    assert len(garde["points"]) == 300


async def test_un_lot_de_300_positions_bavardes_tient_sous_la_borne_des_corps(
    envoyer: Envoyer, maintenant: datetime
) -> None:
    """Des `double` à 17 chiffres, une marge venue d'un `float`, des dates à la microseconde avec
    leur fuseau, des espaces entre les champs."""
    bavarde = point(
        maintenant + timedelta(microseconds=1), (-48.867450000000005, -122.36350000000002)
    )
    bavarde = bavarde._replace(accuracy=12.345000267028809)
    corps = corps_de(lot(maintenant, *[bavarde] * 300))
    taille = len(json.dumps(corps).encode())

    reponse = await envoyer(corps)

    assert reponse.status_code == 200
    assert 48_000 < taille < 65_536 * 0.8, f"{taille} octets"


@pytest.mark.parametrize("annee", [1970, 2020, 2032, 2099])
async def test_un_telephone_a_l_horloge_fausse_de_plusieurs_annees_capture(
    envoyer: Envoyer, maintenant: datetime, annee: int
) -> None:
    """1970 : l'époque Unix, le zéro d'une horloge perdue."""
    telephone = datetime(annee, 1, 1, 0, 0, 7, tzinfo=UTC)

    reponse = await envoyer(corps_de(lot(telephone, point(telephone - s(7), REPUBLIQUE))))

    assert reponse.status_code == 200
    (capture,) = reponse.json()["captures"]
    assert datetime.fromisoformat(capture["captured_at"]) == maintenant - s(7)


async def test_une_cle_inconnue_est_ignoree_comme_sur_les_autres_routes(
    app: FastAPI, envoyer: Envoyer, maintenant: datetime
) -> None:
    corps = corps_de(lot(maintenant, point(maintenant, REPUBLIQUE)))
    corps["points"][0]["altitude"] = 35

    assert (await envoyer({**corps, "version": 2})).status_code == 200
    (garde,) = await lignes_de(app, PositionBatch)
    assert "altitude" not in garde["points"][0]


def test_une_erreur_de_validation_ne_cite_pas_la_valeur_refusee() -> None:
    """Pydantic l'écrirait sous `input_value`, loin du nom que le masquage reconnaît."""
    heure = datetime(2026, 12, 27, tzinfo=UTC)
    corps: dict[str, Any] = corps_de(lot(heure, point(heure, (91.7, 2.3))))

    with pytest.raises(ValidationError, match="latitude") as du_lot:
        SentBatch.model_validate(corps)
    with pytest.raises(ValidationError, match="latitude") as du_point:
        SentPoint.model_validate(corps["points"][0])

    assert "91.7" not in f"{du_lot.value}{du_point.value}"
