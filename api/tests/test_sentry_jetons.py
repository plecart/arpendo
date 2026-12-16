"""Aucun jeton dans Sentry (décision 1 de #154 ; ADR `backend-06`, décision 3).

L'événement traverse un vrai client, construit avec **les options que `configure_sentry` passe à
`init`** — portée, `event_scrubber`, sérialisation, `before_send` — et s'arrête sur un transport
qui le garde : ce qui serait parti est ce qu'on lit. Le client est local et sans intégration
(`default_integrations=False`), contrairement à `init` : il ne remplace ni les journaux ni
Starlette, et ce module laisse `test_sentry.py` vert même lancé avant lui.
"""

import json
from collections.abc import Callable
from typing import Any, cast

import pytest
import sentry_sdk
from conftest import JETONS, R42, R44, Jeton, Porteur, reglages_surcharges
from cryptography.hazmat.primitives.asymmetric import rsa
from sentry_sdk.transport import Transport
from sentry_sdk.types import Event

from arpendo_api.core.sentry import configure_sentry

DSN = "https://cle-de-projet@o0.ingest.sentry.io/1"

Envoyer = Callable[[dict[str, Any]], dict[str, Any]]
"""Capture un événement et rend ce qui serait parti."""


class TransportEnMemoire(Transport):
    """Garde les événements au lieu de les envoyer."""

    def __init__(self) -> None:
        super().__init__()
        self.evenements: list[dict[str, Any]] = []

    def capture_envelope(self, envelope: Any) -> None:
        for element in envelope.items:
            self.evenements.append(json.loads(element.payload.get_bytes()))


@pytest.fixture
def envoyer(monkeypatch: pytest.MonkeyPatch) -> Envoyer:
    """Un client local aux options de `configure_sentry`, tout tiré, sur un transport en mémoire.

    `init` est doublé le temps de lire ses options : c'est la frontière qui touche le processus.
    """
    options: list[dict[str, Any]] = []
    monkeypatch.setattr(sentry_sdk, "init", lambda **kw: options.append(kw))
    configure_sentry(reglages_surcharges({"sentry_dsn": DSN, "sentry_sample_rate": 1.0}))
    transport = TransportEnMemoire()
    client = sentry_sdk.Client(**options[0], default_integrations=False, transport=transport)

    def capturer(evenement: dict[str, Any]) -> dict[str, Any]:
        client.capture_event(cast(Event, evenement))
        (envoye,) = transport.evenements
        return envoye

    return capturer


EMPLACEMENTS: dict[str, Callable[[Jeton], dict[str, Any]]] = {
    "logentry-message": lambda j: {"logentry": {"message": f"jeton reçu : {j.valeur}"}},
    "logentry-params": lambda j: {"logentry": {"message": "jeton reçu : %s", "params": [j.valeur]}},
    "logentry-params-objet": lambda j: {
        "logentry": {"message": "corps : %s", "params": [Porteur(j.valeur)]}
    },
    "logentry-params-tuple-nomme": lambda j: {
        "logentry": {"message": "jeton reçu : %s", "params": [j]}
    },
    "extra": lambda jeton: {"message": "échec", "extra": {"contexte": jeton.valeur}},
    "fil-d-ariane": lambda jeton: {
        "message": "échec",
        "breadcrumbs": {
            "values": [{"message": f"jeton reçu : {jeton.valeur}", "data": {"vu": jeton.valeur}}]
        },
    },
    "request-data-sous-sa-cle": lambda j: {"request": {"data": {j.cle: j.valeur}}},
    "request-en-tete-authorization": lambda j: {
        "request": {"headers": {"Authorization": j.valeur}}
    },
}
"""Les endroits d'un événement où un jeton loge : le message et les paramètres d'une ligne de
journal — un paramètre peut être un objet, que le sérialiseur écrit par son `repr`, ou un tuple
nommé, comme `Jeton` —, `extra`, un fil d'Ariane, le corps et l'en-tête d'une requête."""


@pytest.mark.parametrize("construire", EMPLACEMENTS.values(), ids=EMPLACEMENTS)
@pytest.mark.parametrize("fabriquer", JETONS.values(), ids=JETONS)
def test_aucun_jeton_n_atteint_l_evenement_envoye(
    envoyer: Envoyer,
    cle_rsa: rsa.RSAPrivateKey,
    fabriquer: Callable[[rsa.RSAPrivateKey], Jeton],
    construire: Callable[[Jeton], dict[str, Any]],
) -> None:
    jeton = fabriquer(cle_rsa)

    envoye = envoyer(construire(jeton))

    assert jeton.secret not in json.dumps(envoye)


@pytest.mark.parametrize("cle", ["refresh_token", "id_token", "access_token", "Authorization"])
def test_une_cle_de_jeton_part_filtree_par_le_sdk(envoyer: Envoyer, cle: str) -> None:
    """Le denylist du SDK la retire aussi, après le masquage : Sentry montre alors `[Filtered]`,
    annoté d'une remarque de configuration, plutôt qu'une valeur à lire."""
    envoye = envoyer({"request": {"data": {cle: "court"}}})

    assert envoye["request"]["data"] == {cle: "[Filtered]"}


def test_un_texte_ordinaire_et_un_identifiant_de_42_ou_44_caracteres_arrivent_intacts(
    envoyer: Envoyer,
) -> None:
    temoin = f"partie créée : {R42} {R44}"

    envoye = envoyer({"message": temoin, "extra": {"contexte": temoin}})

    assert (envoye["message"], envoye["extra"]["contexte"]) == (temoin, temoin)
