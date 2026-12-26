"""La lecture de l'avertissement « Joue prudemment » (spec UX §6 ; décision 9 de #190) :
`PUT /v1/compte/avertissement`."""

from datetime import timedelta

from conftest import HorlogeUtc, Inscrire, Ouvrir, autorisation, fabrique_de, sub_neuf
from fastapi import FastAPI
from httpx import AsyncClient, Response

from arpendo_api.core.settings import Settings
from arpendo_api.domains.compte.models import Account


async def test_l_avertissement_se_lit_une_fois_par_compte_et_garde_sa_premiere_date(
    app: FastAPI,
    client: AsyncClient,
    settings: Settings,
    inscrire: Inscrire,
    ouvrir: Ouvrir,
    horloge_utc: HorlogeUtc,
) -> None:
    """Lu depuis une session, il l'est depuis la suivante : un autre téléphone, le même compte."""
    sub = sub_neuf()
    joueur = await inscrire(sub)
    premiere = autorisation(settings, joueur)

    async def lire(en_tete: dict[str, str]) -> Response:
        return await client.put("/v1/compte/avertissement", headers=en_tete)

    async def lu(en_tete: dict[str, str]) -> bool:
        etat: bool = (await client.get("/v1/partie", headers=en_tete)).json()["avertissement_lu"]
        return etat

    assert await lu(premiere) is False
    date = horloge_utc.instant
    reponse = await lire(premiere)
    assert (reponse.status_code, reponse.content) == (204, b"")
    assert await lu(premiere) is True

    horloge_utc.instant += timedelta(hours=1)
    seconde = autorisation(settings, await ouvrir(sub))
    assert await lu(seconde) is True
    assert (await lire(seconde)).status_code == 204

    async with fabrique_de(app)() as session:
        compte = await session.get_one(Account, joueur.account_id)
    assert compte.safety_warning_read_at == date
