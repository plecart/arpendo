"""Le magasin de nonces (ADR `backend-08`, décision 4 ; décision 5 de #154) : 32 octets, 600 s, un
usage, 10 000 vivants au plus — plein, il refuse et n'évince jamais."""

import pytest
from conftest import Horloge
from fastapi import FastAPI
from httpx import AsyncClient

from arpendo_api.domains.compte.nonces import NonceStore, NonceStoreFull


@pytest.fixture
def horloge() -> Horloge:
    return Horloge()


@pytest.fixture
def magasin(horloge: Horloge) -> NonceStore:
    return NonceStore(clock=horloge)


def remplir(magasin: NonceStore, nombre: int = 10_000) -> list[str]:
    """Émet `nombre` nonces — 10 000 par défaut, la capacité de l'ADR — et les rend."""
    return [magasin.issue() for _ in range(nombre)]


def test_un_nonce_est_un_alea_de_32_octets(magasin: NonceStore) -> None:
    """`secrets.token_urlsafe(32)` : 43 caractères base64url, jamais deux fois le même."""
    nonces = set(remplir(magasin, 100))

    assert len(nonces) == 100
    assert {len(nonce) for nonce in nonces} == {43}


def test_un_nonce_ne_se_consomme_qu_une_fois(magasin: NonceStore) -> None:
    nonce = magasin.issue()

    assert magasin.consume(nonce)
    assert not magasin.consume(nonce)


def test_un_nonce_inconnu_ne_se_consomme_pas(magasin: NonceStore) -> None:
    magasin.issue()

    assert not magasin.consume("jamais-emis-par-ce-processus")


@pytest.mark.parametrize(("ecoule", "consomme"), [(599.5, True), (600.0, False)])
def test_un_nonce_vaut_six_cents_secondes(
    magasin: NonceStore, horloge: Horloge, ecoule: float, consomme: bool
) -> None:
    """Valable 10 minutes, pas une de plus : la borne est l'expiration, le témoin juste avant."""
    nonce = magasin.issue()
    horloge.instant = ecoule

    assert magasin.consume(nonce) is consomme


@pytest.mark.parametrize(("instant", "delai"), [(250.0, 350), (599.5, 1)])
def test_plein_le_magasin_refuse_avec_le_delai_du_plus_ancien(
    magasin: NonceStore, horloge: Horloge, instant: float, delai: int
) -> None:
    """Le plus ancien, émis à 0, expire à 600 : demandé à 250, le délai annoncé est de 350 s.

    Une demi-seconde restante s'annonce `1`, jamais `0` : arrondi au-dessus, comme le limiteur.
    """
    magasin.issue()
    horloge.instant = 100.0
    remplir(magasin, 9_999)
    horloge.instant = instant

    with pytest.raises(NonceStoreFull) as refus:
        magasin.issue()

    assert refus.value.retry_after == delai


def test_plein_le_magasin_n_evince_aucun_nonce_vivant(magasin: NonceStore) -> None:
    """Décision 5 : une éviction ferait échouer la connexion en cours d'un joueur."""
    vivants = remplir(magasin)
    with pytest.raises(NonceStoreFull):
        magasin.issue()

    assert [nonce for nonce in vivants if not magasin.consume(nonce)] == []


def test_un_nonce_expire_libere_sa_place(magasin: NonceStore, horloge: Horloge) -> None:
    """Les expirés sont purgés avant que le magasin ne se dise plein."""
    magasin.issue()
    horloge.instant = 1.0
    remplir(magasin, 9_999)
    horloge.instant = 600.0

    assert magasin.issue()


def test_un_nonce_consomme_libere_sa_place(magasin: NonceStore) -> None:
    premier, *_ = remplir(magasin)
    magasin.consume(premier)

    assert magasin.issue()


async def test_la_route_emet_un_nonce_et_sa_duree(app: FastAPI, client: AsyncClient) -> None:
    """`POST /v1/auth/nonce` → 200 `{nonce, expires_in: 600}`, le nonce dans le magasin de l'app."""
    reponse = await client.post("/v1/auth/nonce")

    assert reponse.status_code == 200
    assert reponse.json()["expires_in"] == 600
    assert app.state.nonces.consume(reponse.json()["nonce"])


async def test_avec_10_000_nonces_vivants_la_route_rend_429_puis_chacun_se_consomme(
    app: FastAPI, client: AsyncClient
) -> None:
    """Le critère de la décision 5 : le refus porte `Retry-After`, et aucun nonce n'est perdu."""
    vivants = remplir(app.state.nonces)

    refus = await client.post("/v1/auth/nonce")

    assert refus.status_code == 429
    assert refus.json() == {"detail": {"code": "trop_de_requetes"}}
    assert 1 <= int(refus.headers["Retry-After"]) <= 600
    assert [nonce for nonce in vivants if not app.state.nonces.consume(nonce)] == []
