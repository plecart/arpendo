"""Le code de partie (spec UX §1.7) : sa normalisation et sa génération, contre la table partagée
avec le client."""

import secrets

import pytest
from conftest import table_de_contrat

from arpendo_api.domains.partie.invitation import (
    ALPHABET,
    CODE_LENGTH,
    new_code,
    normalize_code,
)

CODE = table_de_contrat("code-partie.json")
"""La table du code, lue aussi par `dotnet test` ; `invitation.py` garde ses propres valeurs."""

CAS_DU_CODE = 24
"""Le nombre de cas de la table, épinglé : sans lui, un cas retiré passerait sans un mot."""


def test_la_table_du_code_porte_ses_cas_sous_des_noms_uniques() -> None:
    noms = [cas["nom"] for cas in CODE["cas"]]

    assert len(noms) == CAS_DU_CODE
    assert len(set(noms)) == len(noms), "un nom de cas identifie un test : il est unique"


def test_l_alphabet_et_la_longueur_sont_ceux_de_la_table() -> None:
    assert (ALPHABET, CODE_LENGTH) == (CODE["alphabet"], CODE["longueur"])


@pytest.mark.parametrize("cas", CODE["cas"], ids=[cas["nom"] for cas in CODE["cas"]])
def test_une_saisie_se_normalise_comme_le_dit_la_table(cas: dict[str, str]) -> None:
    assert normalize_code(cas["entree"]) == cas["sortie"]


def test_un_code_tire_a_la_longueur_de_la_table_et_puise_dans_tout_son_alphabet() -> None:
    """Sur 1 000 codes, manquer l'un des 28 caractères a une chance sur 10⁹³ d'arriver."""
    codes = [new_code() for _ in range(1000)]

    assert {len(code) for code in codes} == {CODE["longueur"]}
    assert set("".join(codes)) == set(CODE["alphabet"])


def test_un_code_se_tire_au_hasard_de_secrets(monkeypatch: pytest.MonkeyPatch) -> None:
    """Un tirage prévisible laisserait deviner le code d'une partie."""
    tirages = iter("K7MP2Q")
    monkeypatch.setattr(secrets, "choice", lambda _: next(tirages))

    assert new_code() == "K7MP2Q"
