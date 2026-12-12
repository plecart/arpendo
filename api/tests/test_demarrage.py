from fastapi import FastAPI
from sqlalchemy import text

from arpendo_api.core.resources import open_resources
from arpendo_api.core.settings import Settings
from arpendo_api.main import create_app


async def test_les_ressources_s_ouvrent_sans_application(settings: Settings) -> None:
    """Le worker n'a pas d'application : il ouvre les mêmes ressources, par le même chemin.

    C'est tout l'objet de l'extraction — sans elle, ce bloc ne serait atteignable qu'à travers
    FastAPI, et le second point d'entrée du paquet devrait le réécrire. Les deux sont utilisables,
    pas seulement construites : c'est un aller-retour qui le prouve, pas un `is not None`.
    """
    async with open_resources(settings) as ressources:
        async with ressources.engine.connect() as connexion:
            assert await connexion.scalar(text("SELECT 1")) == 1
        async with ressources.sessionmaker() as session:
            assert await session.scalar(text("SELECT 1")) == 1


async def test_le_demarrage_ouvre_une_connexion_utilisable_a_postgresql(app: FastAPI) -> None:
    async with app.state.engine.connect() as connexion:
        assert await connexion.scalar(text("SELECT 1")) == 1


def test_l_application_construite_sans_reglages_lit_l_environnement(settings: Settings) -> None:
    assert create_app().state.settings == settings
