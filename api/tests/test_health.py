import pytest
from fastapi import Request
from httpx import AsyncClient

from arpendo_api.core import health

POSTGRESQL_SUR_UN_PORT_FERME = {
    "database_url": "postgresql+asyncpg://arpendo:arpendo@127.0.0.1:1/arpendo"
}
"""Un PostgreSQL absent, par surcharge de `settings` en paramétrisation indirecte.

Sur un runner Linux, le port fermé est refusé aussitôt ; sur un poste dont le pare-feu filtre la
boucle locale, la connexion expire, et c'est `PROBE_TIMEOUT` qui conclut. Les deux mènent au même
verdict, jamais à la même durée.
"""


async def test_health_repond_200_quand_postgresql_repond(client: AsyncClient) -> None:
    reponse = await client.get("/health")

    assert reponse.status_code == 200
    assert reponse.json() == {"status": "ok", "postgres": "ok"}


@pytest.mark.parametrize("settings", [POSTGRESQL_SUR_UN_PORT_FERME], indirect=True)
async def test_health_repond_503_et_nomme_la_dependance_injoignable(
    client: AsyncClient,
) -> None:
    reponse = await client.get("/health")

    assert reponse.status_code == 503
    assert reponse.json() == {"status": "degraded", "postgres": "unreachable"}


async def test_une_sonde_ajoutee_a_la_table_apparait_dans_la_reponse(
    client: AsyncClient, monkeypatch: pytest.MonkeyPatch
) -> None:
    """Ajouter une dépendance, c'est ajouter une entrée — et ne toucher à rien d'autre.

    Ni la route, ni le calcul du verdict, ni le code de statut, ni le format de la réponse ne
    connaissent le nombre de dépendances.
    """

    async def sonde_toujours_joignable(_request: Request) -> None:
        """Une dépendance imaginaire, que rien ne peut rendre injoignable."""

    monkeypatch.setitem(health.PROBES, "inventee", sonde_toujours_joignable)

    reponse = await client.get("/health")

    assert reponse.json()["inventee"] == "ok"
