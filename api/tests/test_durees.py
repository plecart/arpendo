"""Les huit durées d'une partie et leur verrou de vol (cadrage §4.2), contre la table partagée avec
le client."""

from conftest import table_de_contrat

from arpendo_api.domains.partie.durees import STEAL_COOLDOWN_BY_DURATION


def test_les_durees_et_leur_verrou_sont_ceux_de_la_table() -> None:
    """Le nombre est épinglé : une durée retirée des deux côtés à la fois rougit aussi."""
    verrous = {
        int(duree): verrou
        for duree, verrou in table_de_contrat("durees-partie.json")["verrous"].items()
    }

    assert verrous == STEAL_COOLDOWN_BY_DURATION
    assert len(verrous) == 8
