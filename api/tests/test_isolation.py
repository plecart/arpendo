"""La suite partage-t-elle sa base avec quelqu'un — l'application, ou une suite voisine ?

Le pourquoi est dans le README d'`api/`, section « Tester et vérifier ». Ce module garde la
séparation, parce qu'elle ne vit dans aucun code applicatif : seulement dans une fixture de session
qu'un jour on croira facultative.
"""

from magasins import BASE_DE_LA_SUITE, nom_de_base

from arpendo_api.core.settings import Settings


def test_la_suite_tourne_sur_sa_propre_base_postgresql() -> None:
    """La suite écrit dans une base créée pour elle, jamais dans celle que l'environnement nomme.

    Le garde est **exact** et non préfixé, et une seule assertion suffit donc à couvrir les deux
    moitiés du critère : le nom porte le jeton tiré au chargement de `magasins`, que rien d'autre
    ne porte — il commence donc par `arpendo_test_`, et il diffère de celui qu'un environnement
    peut nommer. `startswith` laisserait passer la base d'une voisine, qui est précisément ce dont
    on se sépare ; une comparaison au DSN d'origine en plus de celle-ci ne pourrait rougir que si
    l'environnement nommait `arpendo_test_<notre jeton>`, un nom tiré au sort à chaque lancement —
    mesuré : elle reste verte quand on la retire.
    """
    base = nom_de_base(Settings().database_url.get_secret_value())

    assert base == BASE_DE_LA_SUITE, (
        f"la suite tourne sur la base `{base}` et non sur la sienne : elle partage ses lignes de "
        "journal — et son schéma — avec l'application du compose et avec toute suite voisine. La "
        "fixture `magasins` de `conftest.py` n'a pas posé l'environnement"
    )
