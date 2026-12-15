"""Les identifiants du schéma sont des UUIDv7 (RFC 9562 §5.7), tirés côté Python (cadrage §12.4)."""

import time
import uuid

import pytest

from arpendo_api.db.ids import uuid7

MIDI = 1_765_800_000_000
"""Le 15 décembre 2025 à midi UTC, en millisecondes Unix : un instant quelconque, mais fixe."""


def champ_horaire(identifiant: uuid.UUID) -> int:
    """Les 48 premiers des 128 bits : `unix_ts_ms`."""
    return identifiant.int >> 80


def test_un_identifiant_porte_la_version_7() -> None:
    assert uuid7().version == 7


def test_un_identifiant_porte_la_variante_de_la_rfc() -> None:
    assert uuid7().variant == uuid.RFC_4122


@pytest.mark.parametrize("instant", [0, 1, MIDI, 2**48 - 1])
def test_le_champ_horaire_porte_les_millisecondes_donnees(instant: int) -> None:
    """Bornes comprises : 0 et le dernier instant que 48 bits savent écrire."""
    assert champ_horaire(uuid7(instant)) == instant


def test_sans_instant_donne_le_champ_horaire_est_l_horloge_du_systeme() -> None:
    """Le chemin des modèles, qui appellent `uuid7` sans argument."""
    avant = time.time_ns() // 1_000_000
    identifiant = uuid7()
    apres = time.time_ns() // 1_000_000

    assert avant <= champ_horaire(identifiant) <= apres


def test_des_identifiants_de_millisecondes_successives_se_rangent_dans_l_ordre() -> None:
    """Cent millisecondes : un champ horaire mal placé laisserait l'aléa décider de l'ordre."""
    identifiants = [uuid7(MIDI + decalage) for decalage in range(100)]

    assert sorted(identifiants) == identifiants


def test_deux_identifiants_de_la_meme_milliseconde_sont_distincts() -> None:
    assert uuid7(MIDI) != uuid7(MIDI)
