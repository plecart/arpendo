"""Le 422 natif de FastAPI — corps ou paramètre malformé — à la forme d'erreur de l'ADR
`backend-09` (décision 4) : `{"detail": {"code": "requete_invalide"}}`, le statut inchangé."""

from collections.abc import Awaitable, Callable

import pytest
from conftest import Ouvrir, autorisation, refus
from httpx import AsyncClient, Response

from arpendo_api.core.settings import Settings

Requete = Callable[[AsyncClient, dict[str, str]], Awaitable[Response]]

MALFORMEES: dict[str, Requete] = {
    "corps-absent": lambda c, _: c.post("/v1/auth/google"),
    "corps-qui-n-est-pas-du-json": lambda c, _: c.post(
        "/v1/auth/google", content=b"{", headers={"Content-Type": "application/json"}
    ),
    "champ-absent": lambda c, _: c.post(
        "/v1/auth/google", json={"refresh_token": "a-ne-pas-rendre"}
    ),
    "champ-d-un-autre-type": lambda c, _: c.post("/v1/auth/refresh", json={"refresh_token": 12}),
    "parametre-absent": lambda c, en_tete: c.get(
        "/v1/compte/pseudo/disponibilite", headers=en_tete
    ),
    "pseudo-d-un-autre-type": lambda c, en_tete: c.put(
        "/v1/compte/pseudo", json={"pseudo": ["Alex"]}, headers=en_tete
    ),
}
"""Ce que FastAPI refuse avant la route, sur une route anonyme comme sur une route à jeton d'accès.

Son 422 natif recopiait l'entrée refusée dans la réponse (`fastapi/exception_handlers.py`,
`request_validation_exception_handler` : `exc.errors()`, `input` compris) — un jeton y compris."""


@pytest.mark.parametrize("requete", MALFORMEES.values(), ids=MALFORMEES)
async def test_une_requete_malformee_rend_422_requete_invalide_sans_recopier_l_entree(
    client: AsyncClient, ouvrir: Ouvrir, settings: Settings, requete: Requete
) -> None:
    reponse = await requete(client, autorisation(settings, await ouvrir()))

    assert (reponse.status_code, reponse.json()) == (422, refus("requete_invalide"))
