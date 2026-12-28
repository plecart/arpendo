"""Les jetons de la session (ADR `backend-09`, décisions 1 et 2) : le jeton d'accès signé, le jeton
de rafraîchissement opaque, et la clé contrôlée au démarrage."""

import hashlib
import traceback
import uuid
from collections.abc import Callable
from datetime import UTC, datetime, timedelta
from typing import Any

import jwt
import pytest
from conftest import reglages_surcharges
from cryptography.hazmat.primitives.asymmetric import rsa

from arpendo_api.core.settings import ConfigurationError
from arpendo_api.domains.compte.tokens import (
    AccessClaims,
    InvalidAccessToken,
    issue_access_token,
    new_refresh_token,
    refresh_digest,
    verify_access_token,
)
from arpendo_api.main import create_app

CLE = "cle-de-signature-des-jetons-d-acces-de-test-assez-longue-pour-hs512"
"""La clé HS256 des tests : plus de 64 octets — au-dessus des 32 que le démarrage exige, et des 64
que PyJWT exige en HS512. Plus courte, le jeton HS512 forgé sous elle serait refusé pour sa
longueur, et le cas `alg-hs512` ne prouverait plus que l'algorithme est imposé (mesuré par
mutation)."""

AUTRE_CLE = "une-autre-cle-de-signature-tout-aussi-longue"

DUREE = 900
"""La durée de vie d'un jeton d'accès, en secondes : 15 minutes (ADR `backend-09`)."""

CLE_DE_31_OCTETS = "cle-courte-0123456789abcdefghij"
CLE_DE_32_OCTETS = CLE_DE_31_OCTETS + "k"

COMPTE = uuid.UUID("01930000-0000-7000-8000-000000000001")
SESSION = uuid.UUID("01930000-0000-7000-8000-000000000002")


def _maintenant() -> datetime:
    return datetime.now(UTC)


def _revendications() -> dict[str, Any]:
    """Les quatre revendications d'un jeton d'accès valide, à l'instant présent."""
    emis = int(_maintenant().timestamp())
    return {"sub": str(COMPTE), "sid": str(SESSION), "iat": emis, "exp": emis + DUREE}


def test_le_jeton_d_acces_porte_le_compte_la_session_et_sa_duree() -> None:
    """Exactement les quatre revendications de la décision 1 : rien d'autre ne voyage."""
    instant = datetime(2026, 12, 15, 12, 0, tzinfo=UTC)

    jeton = issue_access_token(CLE, COMPTE, SESSION, instant, DUREE)

    emis = int(instant.timestamp())
    assert jwt.get_unverified_header(jeton)["alg"] == "HS256"
    assert jwt.decode(jeton, options={"verify_signature": False}) == {
        "sub": str(COMPTE),
        "sid": str(SESSION),
        "iat": emis,
        "exp": emis + DUREE,
    }


def test_un_jeton_d_acces_valide_rend_son_compte_sa_session_et_son_echeance() -> None:
    """Le témoin des refus ci-dessous : émis il y a presque quinze minutes, il vaut encore."""
    emis = _maintenant().replace(microsecond=0) - timedelta(seconds=890)
    jeton = issue_access_token(CLE, COMPTE, SESSION, emis, DUREE)

    echeance = emis + timedelta(seconds=DUREE)
    assert verify_access_token(jeton, CLE) == AccessClaims(COMPTE, SESSION, echeance)


def _expire(_: rsa.RSAPrivateKey) -> str:
    return issue_access_token(CLE, COMPTE, SESSION, _maintenant() - timedelta(seconds=901), DUREE)


def _d_une_autre_cle(_: rsa.RSAPrivateKey) -> str:
    return issue_access_token(AUTRE_CLE, COMPTE, SESSION, _maintenant(), DUREE)


def _sans_signature(_: rsa.RSAPrivateKey) -> str:
    return jwt.encode(_revendications(), "", algorithm="none")  # "" : la clé vide de `none`


def _en_hs512(_: rsa.RSAPrivateKey) -> str:
    """La même clé, sous un HMAC plus long."""
    return jwt.encode(_revendications(), CLE, algorithm="HS512")


def _en_rs256(cle_rsa: rsa.RSAPrivateKey) -> str:
    return jwt.encode(_revendications(), cle_rsa, algorithm="RS256")


REFUSES: dict[str, Callable[[rsa.RSAPrivateKey], str]] = {
    "expire": _expire,
    "signe-d-une-autre-cle": _d_une_autre_cle,
    "alg-none": _sans_signature,
    "alg-hs512": _en_hs512,
    "alg-rs256": _en_rs256,
}
"""Les jetons d'accès que l'ADR `backend-12` fait refuser : expiré, d'une autre clé, d'un autre
algorithme — `none`, un HMAC plus long sous la même clé, l'asymétrique de Google."""


@pytest.mark.parametrize("forger", REFUSES.values(), ids=REFUSES)
def test_un_jeton_d_acces_hors_contrat_est_refuse(
    forger: Callable[[rsa.RSAPrivateKey], str], cle_rsa: rsa.RSAPrivateKey
) -> None:
    with pytest.raises(InvalidAccessToken):
        verify_access_token(forger(cle_rsa), CLE)


@pytest.mark.parametrize("absente", ["sub", "sid", "iat", "exp"])
def test_chacune_des_quatre_revendications_est_requise(absente: str) -> None:
    """Signé de la bonne clé, en HS256, mais amputé d'une revendication : refusé."""
    revendications = _revendications()
    del revendications[absente]

    with pytest.raises(InvalidAccessToken):
        verify_access_token(jwt.encode(revendications, CLE, algorithm="HS256"), CLE)


def test_le_jeton_de_rafraichissement_est_tire_au_hasard_sur_32_octets() -> None:
    """`secrets.token_urlsafe(32)` : 32 octets, 43 caractères base64url, jamais deux fois."""
    jetons = {new_refresh_token() for _ in range(100)}

    assert len(jetons) == 100
    assert {len(jeton) for jeton in jetons} == {43}


def test_l_empreinte_du_jeton_de_rafraichissement_est_son_sha256() -> None:
    """La seule chose rangée en base : 32 octets, dont le jeton ne se retrouve pas."""
    jeton = new_refresh_token()

    assert refresh_digest(jeton) == hashlib.sha256(jeton.encode()).digest()


def test_une_cle_trop_courte_arrete_le_demarrage_sans_s_ecrire() -> None:
    """Le jeton de contrôle du démarrage (ADR `backend-09`, décision 1, « La clé »).

    Moins de 256 bits : `create_app` refuse, en nommant le réglage — jamais sa valeur, ni dans le
    message ni dans la trace, et sans cause chaînée dont la trace s'imprimerait au-dessus.
    """
    reglages = reglages_surcharges({"auth_access_token_key": CLE_DE_31_OCTETS})

    with pytest.raises(ConfigurationError) as refus:
        create_app(reglages)

    assert "auth_access_token_key" in str(refus.value)
    assert CLE_DE_31_OCTETS not in "".join(traceback.format_exception(refus.value))
    assert refus.value.__cause__ is None
    assert refus.value.__suppress_context__


def test_une_cle_de_32_octets_suffit_au_demarrage() -> None:
    """Le témoin du refus : à 32 octets, la borne est atteinte et l'api démarre."""
    assert len(CLE_DE_32_OCTETS.encode()) == 32

    application = create_app(reglages_surcharges({"auth_access_token_key": CLE_DE_32_OCTETS}))

    assert application.state.settings.auth_access_token_key.get_secret_value() == CLE_DE_32_OCTETS
