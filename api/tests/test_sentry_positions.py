"""Aucune position dans Sentry ni au journal, de bout en bout (#226, décision 12).

Trois voies que le SDK ou une bibliothèque ouvre seul : une ligne de journal et ses arguments, une
erreur de base, le corps d'une requête en erreur. Le client Sentry a ses intégrations par défaut,
comme en production ; il est local à la portée du test.

Les coordonnées ont une ou deux décimales, le cas où la paire ne se reconnaît pas. Aucune de leurs
valeurs ne ressemble à des secondes ni à une version : l'événement en porte."""

import json
import logging
from collections.abc import Awaitable, Callable, Iterator
from contextlib import contextmanager
from typing import Any

import pytest
import sentry_sdk
from conftest import Lignes, TransportEnMemoire, client_sentry
from fastapi import FastAPI, Request
from httpx import ASGITransport, AsyncClient, Response
from sqlalchemy import text
from sqlalchemy.exc import DBAPIError

from arpendo_api.core.logs import JsonHandler, configure_logging
from arpendo_api.core.redaction import REDACTED
from arpendo_api.core.settings import Settings
from arpendo_api.db.engine import create_engine
from arpendo_api.main import create_app

LATITUDES = ("87.6", "-87.65", "87.654321")
LONGITUDES = ("167.3", "-167.34", "167.345678")
LOT = (
    '{"id": "0190c6f0-0000-7000-8000-000000000001", "sent_at": "2026-12-27T10:00:00Z", "points": ['
    + ", ".join(
        f'{{"recorded_at": "2026-12-27T09:59:00Z", "latitude": {latitude},'
        f' "longitude": {longitude}, "accuracy": 12.5, "is_mock": false}}'
        for latitude, longitude in zip(LATITUDES, LONGITUDES, strict=True)
    )
    + "]}"
)
"""Un lot de positions, à une, deux et six décimales."""


@contextmanager
def _sentry_local() -> Iterator[TransportEnMemoire]:
    client, transport = client_sentry()
    with sentry_sdk.isolation_scope() as portee:
        portee.set_client(client)
        yield transport


def _sans_coordonnee(*rendus: object) -> bool:
    ecrit = json.dumps(rendus, ensure_ascii=False)
    return "87.6" not in ecrit and "167.3" not in ecrit


# ─── Une ligne de journal et ses arguments ────────────────────────────────────


@pytest.mark.parametrize(
    "arguments",
    [
        pytest.param((87.6,), id="un-argument-de-trop"),
        pytest.param((87.654321, 167.345678, "x"), id="paire"),
        pytest.param(({"lat": 87.6, "lon": 167.3}, 1), id="correspondance"),
    ],
)
@pytest.mark.parametrize("avec_trace", [False, True], ids=["error", "exception"])
def test_un_gabarit_fautif_n_envoie_aucun_argument_a_sentry(
    lignes: Lignes, arguments: tuple[object, ...], avec_trace: bool
) -> None:
    """Le SDK rend le message avant de construire l'événement et le fil d'Ariane : sur un gabarit
    fautif il n'en construit aucun (`EventHandler.emit` et `BreadcrumbHandler.emit`,
    `sentry_sdk/integrations/logging.py`, 2.68.1). L'alerte qui suit porterait le fil."""
    configure_logging()
    racine = logging.getLogger()
    # Le handler de capture de pytest lève sur un gabarit fautif, avant le nôtre.
    racine.handlers[:] = [
        handler for handler in racine.handlers if isinstance(handler, JsonHandler)
    ]

    with _sentry_local() as transport:
        try:
            raise RuntimeError("lot refusé")
        except RuntimeError:
            journal = logging.getLogger("arpendo_api.essai")
            journal.error("position", *arguments, exc_info=avec_trace)
        sentry_sdk.capture_message("témoin")

    assert _sans_coordonnee(transport.evenements)
    assert [evenement["message"] for evenement in transport.evenements] == ["témoin"]
    (ligne,) = lignes()
    assert _sans_coordonnee(ligne)


def test_une_correspondance_en_argument_perd_ses_coordonnees_grossieres() -> None:
    """Le SDK joint à l'événement les arguments bruts de la ligne, hors des emplacements que son
    propre filtre par clé visite."""
    with _sentry_local() as transport:
        logging.getLogger("arpendo_api.essai").error("vu à %s", {"lat": 87.6, "lon": 167})

    (evenement,) = transport.evenements
    assert evenement["logentry"]["params"] == {"lat": REDACTED, "lon": REDACTED}
    assert _sans_coordonnee(evenement)


def test_un_argument_seul_reste_dans_les_parametres_de_l_evenement() -> None:
    """Une limite du README : le message rendu perd la décimale que le gabarit nomme, l'argument
    brut est un nombre isolé, que rien ne nomme."""
    with _sentry_local() as transport:
        logging.getLogger("arpendo_api.essai").error("lat=%s", 87.6)

    (evenement,) = transport.evenements
    assert evenement["logentry"]["formatted"] == REDACTED
    assert evenement["logentry"]["params"] == [87.6]


# ─── Une erreur de base ───────────────────────────────────────────────────────


async def _erreur_de_base(
    settings: Settings, requete: str, parametres: dict[str, object], *, table: str | None = None
) -> tuple[DBAPIError, list[dict[str, Any]]]:
    """Une vraie erreur de PostgreSQL, journalisée comme le worker journalise un tour perdu, et ce
    qui en serait parti vers Sentry. `table` : une table temporaire à créer d'abord."""
    moteur = create_engine(settings)
    try:
        with _sentry_local() as transport:
            async with moteur.connect() as connexion:
                if table is not None:
                    await connexion.execute(text(f"CREATE TEMPORARY TABLE {table}"))
                try:
                    await connexion.execute(text(requete), parametres)
                except DBAPIError as erreur:
                    logging.getLogger("arpendo_api.essai").exception("le tour a échoué")
                    return erreur, transport.evenements
    finally:
        await moteur.dispose()
    pytest.fail("témoin : la requête n'a pas échoué")


async def test_une_erreur_de_base_ne_recopie_pas_ses_parametres(
    settings: Settings, lignes: Lignes
) -> None:
    configure_logging()

    erreur, evenements = await _erreur_de_base(
        settings,
        "SELECT 1 / CAST(:zero AS integer), CAST(:mesure AS double precision)",
        {"zero": 0, "mesure": 87.6},
    )

    assert "division by zero" in str(erreur)
    assert erreur.params, "témoin : l'erreur porte des paramètres, elle ne les écrit pas"
    assert _sans_coordonnee(str(erreur), lignes(), evenements)
    assert len(evenements) == 1


async def test_les_points_que_postgresql_cite_dans_son_detail_sont_retires(
    settings: Settings, lignes: Lignes
) -> None:
    """`hide_parameters` ne couvre pas le message de PostgreSQL, qui recopie la ligne refusée
    (« Failing row contains (…) ») : la règle y reconnaît les coordonnées à leur nom."""
    configure_logging()

    erreur, evenements = await _erreur_de_base(
        settings,
        "INSERT INTO lot_refuse VALUES (CAST(:points AS jsonb))",
        {"points": '[{"latitude": 87.6, "longitude": 167.3}]'},
        table="lot_refuse (points jsonb CHECK (jsonb_array_length(points) > 1))",
    )

    assert "Failing row contains" in str(erreur)
    assert "87.6" in str(erreur), "témoin : PostgreSQL ne cite plus la valeur"
    assert _sans_coordonnee(lignes(), evenements)
    assert len(evenements) == 1


# ─── Le corps d'une requête ───────────────────────────────────────────────────

Recevoir = Callable[[Request], Awaitable[object]]


async def _brut(requete: Request) -> object:
    return await requete.body()


async def _decode(requete: Request) -> object:
    return await requete.json()


CORPS: dict[str, tuple[str, str, Recevoir]] = {
    "objet-json": (LOT, "application/json", _decode),
    "liste-json": (f"[{LOT}]", "application/json", _decode),
    "texte-json": (json.dumps(LOT), "application/json", _decode),
    "json-tronque": (LOT[:-2], "application/json", _brut),
    "texte": (LOT, "text/plain", _brut),
    "formulaire": (
        "latitude=87.6&longitude=167.3",
        "application/x-www-form-urlencoded",
        _brut,
    ),
    "au-dela-de-la-borne-du-sdk": (f"[{', '.join([LOT] * 40)}]", "application/json", _decode),
}
"""Ce qu'un client peut envoyer, et comment la route le lit : le SDK joint un JSON décodé ou un
formulaire, et n'annote que le reste."""


@pytest.mark.parametrize(("corps", "type_mime", "recevoir"), CORPS.values(), ids=CORPS)
async def test_le_corps_d_une_requete_en_erreur_perd_ses_coordonnees(
    settings: Settings, lignes: Lignes, corps: str, type_mime: str, recevoir: Recevoir
) -> None:
    """La route lève une erreur qui recopie le lot : le corps joint et le texte de l'erreur sont
    les deux voies, dans l'événement comme dans la ligne qu'uvicorn écrit."""
    configure_logging()
    with _sentry_local() as transport:
        app = create_app(settings)
        _poser_la_route(app, recevoir)
        hote = ASGITransport(app=app)
        async with AsyncClient(transport=hote, base_url="http://test") as client:
            with pytest.raises(RuntimeError) as levee:
                await _envoyer(client, corps, type_mime)
    # La ligne d'uvicorn 0.58.0 (`protocols/http/h11_impl.py`, `run_asgi`), sans son serveur.
    logging.getLogger("uvicorn.error").error(
        "Exception in ASGI application\n", exc_info=levee.value
    )

    (evenement,) = transport.evenements
    assert "data" in evenement["request"], "témoin : le SDK ne joint plus le corps"
    assert _sans_coordonnee(evenement)
    ecrites = lignes()
    assert "lot refusé" in str(ecrites[-1]["exception"])
    assert _sans_coordonnee(ecrites)


def _poser_la_route(app: FastAPI, recevoir: Recevoir) -> None:
    @app.post("/essai")
    async def refuser(requete: Request) -> None:
        raise RuntimeError(f"lot refusé : {await recevoir(requete)}")


async def _envoyer(client: AsyncClient, corps: str, type_mime: str) -> Response:
    return await client.post("/essai", content=corps, headers={"Content-Type": type_mime})
