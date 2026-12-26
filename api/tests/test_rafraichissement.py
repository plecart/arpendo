"""Vivre avec une session : la rafraîchir, la fermer, la perdre en partie (ADR `backend-09`,
décisions 2, 4 et 6)."""

import json
import secrets
from collections.abc import Awaitable, Callable
from datetime import timedelta
from typing import Any

import pytest
import sentry_sdk
from conftest import (
    Horloge,
    HorlogeUtc,
    Lignes,
    Ouvrir,
    client_sentry,
    creer_partie,
    modifier_session,
    ouvrir_remplacee,
    poser_statut,
    refus,
    relire_session,
)
from fastapi import FastAPI
from httpx import AsyncClient, Response

from arpendo_api.core.fixed_window import FixedWindowCounter
from arpendo_api.core.logs import configure_logging
from arpendo_api.core.sentry import ALERT
from arpendo_api.core.settings import Settings
from arpendo_api.domains.compte.models import AuthSession
from arpendo_api.domains.compte.sessions import OpenedSession
from arpendo_api.domains.compte.tokens import verify_access_token


async def _rafraichir(client: AsyncClient, jeton: str) -> Response:
    return await client.post("/v1/auth/refresh", json={"refresh_token": jeton})


async def _fermer(client: AsyncClient, jeton: str) -> Response:
    return await client.post("/v1/auth/logout", json={"refresh_token": jeton})


async def test_un_rafraichissement_rend_un_jeton_d_acces_de_sa_session(
    client: AsyncClient, ouvrir: Ouvrir, settings: Settings
) -> None:
    ouverte = await ouvrir()

    reponse = await _rafraichir(client, ouverte.refresh_token)

    corps = reponse.json()
    assert (reponse.status_code, set(corps)) == (200, {"access_token", "expires_in"})
    assert corps["expires_in"] == settings.auth_access_token_ttl_seconds
    acces = verify_access_token(
        corps["access_token"], settings.auth_access_token_key.get_secret_value()
    )
    assert (acces.account_id, acces.session_id) == (ouverte.account_id, ouverte.session_id)


@pytest.mark.parametrize(
    ("ecart", "statut"), [(-1, 200), (0, 200), (1, 401)], ids=["avant", "a-l-echeance", "apres"]
)
async def test_une_session_expire_apres_son_inactivite_et_pas_avant(
    client: AsyncClient,
    ouvrir: Ouvrir,
    horloge_utc: HorlogeUtc,
    settings: Settings,
    ecart: int,
    statut: int,
) -> None:
    """« Inactive depuis **plus de** » `AUTH_REFRESH_IDLE_SECONDS` : l'échéance elle-même passe."""
    ouverte = await ouvrir()
    horloge_utc.instant += timedelta(seconds=settings.auth_refresh_idle_seconds + ecart)

    reponse = await _rafraichir(client, ouverte.refresh_token)

    assert reponse.status_code == statut
    if statut == 401:
        assert reponse.json() == refus("session_expiree")


async def test_un_rafraichissement_repousse_l_echeance(
    app: FastAPI,
    client: AsyncClient,
    ouvrir: Ouvrir,
    horloge_utc: HorlogeUtc,
    settings: Settings,
) -> None:
    """Rafraîchie juste avant son échéance, la session vit au-delà : l'échéance glisse
    (décision 2)."""
    inactivite = timedelta(seconds=settings.auth_refresh_idle_seconds)
    ouverte = await ouvrir()
    horloge_utc.instant += inactivite - timedelta(seconds=1)
    assert (await _rafraichir(client, ouverte.refresh_token)).status_code == 200
    assert (await relire_session(app, ouverte)).last_refreshed_at == horloge_utc.instant

    horloge_utc.instant += inactivite

    assert (await _rafraichir(client, ouverte.refresh_token)).status_code == 200


async def _inconnue(_: FastAPI, client: AsyncClient, ouvrir: Ouvrir) -> tuple[str, None]:
    return secrets.token_urlsafe(32), None


async def _remplacee(
    app: FastAPI, client: AsyncClient, ouvrir: Ouvrir
) -> tuple[str, OpenedSession]:
    premiere = await ouvrir_remplacee(ouvrir)
    return premiere.refresh_token, premiere


async def _fermee(app: FastAPI, client: AsyncClient, ouvrir: Ouvrir) -> tuple[str, OpenedSession]:
    ouverte = await ouvrir()
    assert (await _fermer(client, ouverte.refresh_token)).status_code == 204
    return ouverte.refresh_token, ouverte


async def _expiree(app: FastAPI, client: AsyncClient, ouvrir: Ouvrir) -> tuple[str, OpenedSession]:
    ouverte = await ouvrir()
    settings: Settings = app.state.settings
    recul = timedelta(seconds=settings.auth_refresh_idle_seconds + 1)
    await modifier_session(app, ouverte, last_refreshed_at=AuthSession.last_refreshed_at - recul)
    return ouverte.refresh_token, ouverte


async def _bannie(app: FastAPI, client: AsyncClient, ouvrir: Ouvrir) -> tuple[str, OpenedSession]:
    ouverte = await ouvrir()
    await poser_statut(app, ouverte, "banned")
    return ouverte.refresh_token, ouverte


Refus = Callable[[FastAPI, AsyncClient, Ouvrir], Awaitable[tuple[str, OpenedSession | None]]]

REFUS: dict[str, tuple[Refus, int, str]] = {
    "inconnue": (_inconnue, 401, "session_inconnue"),
    "revoquee:replaced": (_remplacee, 401, "session_remplacee"),
    "revoquee:logout": (_fermee, 401, "session_fermee"),
    "expiree": (_expiree, 401, "session_expiree"),
    "banni": (_bannie, 403, "compte_banni"),
}
"""Chaque refus d'un rafraîchissement : sa raison au journal, son statut, son code (ADR
`backend-09`, décisions 4 et 6)."""


@pytest.mark.parametrize(("preparer", "statut", "code"), REFUS.values(), ids=REFUS)
async def test_un_rafraichissement_refuse_rend_le_code_de_sa_raison(
    app: FastAPI, client: AsyncClient, ouvrir: Ouvrir, preparer: Refus, statut: int, code: str
) -> None:
    """Sans le défi `WWW-Authenticate` d'une route à jeton d'accès : le jeton voyage dans le corps,
    pas dans `Authorization`."""
    jeton, _ = await preparer(app, client, ouvrir)

    reponse = await _rafraichir(client, jeton)

    assert (reponse.status_code, reponse.json(), reponse.headers.get("WWW-Authenticate")) == (
        statut,
        refus(code),
        None,
    )


@pytest.mark.parametrize(("raison", "preparer"), [(r, p) for r, (p, _, _) in REFUS.items()])
async def test_un_refus_ecrit_sa_ligne_avec_la_session_et_le_compte_sans_le_jeton(
    app: FastAPI,
    client: AsyncClient,
    ouvrir: Ouvrir,
    lignes: Lignes,
    raison: str,
    preparer: Refus,
) -> None:
    jeton, ouverte = await preparer(app, client, ouvrir)
    configure_logging()

    await _rafraichir(client, jeton)

    lues = lignes()
    (ligne,) = [ligne for ligne in lues if ligne["event"] == "auth.refresh_refuse"]
    connus = (str(ouverte.session_id), str(ouverte.account_id)) if ouverte else (None, None)
    assert (ligne["raison"], ligne["session_id"], ligne["account_id"]) == (raison, *connus)
    assert jeton not in json.dumps(lues)


@pytest.mark.parametrize(
    ("settings", "quota"),
    [
        ({"auth_access_token_ttl_seconds": 900}, 20),
        ({"auth_access_token_ttl_seconds": 3600}, 5),
        ({"auth_access_token_ttl_seconds": 7000}, 3),
    ],
    indirect=["settings"],
    ids=["15-min-20-par-heure", "1-h-5-par-heure", "7000-s-3-par-heure-arrondi-au-dessus"],
)
async def test_au_dela_de_cinq_rafraichissements_par_duree_de_vie_le_compte_recoit_429(
    app: FastAPI, client: AsyncClient, ouvrir: Ouvrir, horloge_utc: HorlogeUtc, quota: int
) -> None:
    """5 × 3 600 / `AUTH_ACCESS_TOKEN_TTL_SECONDS` par heure et par compte (décision 2) — un
    autre compte reste servi, et le refus ne rafraîchit pas la session."""
    app.state.rate_counter = FixedWindowCounter(clock=Horloge())
    ouverte, autre = await ouvrir(), await ouvrir()
    for _ in range(quota):
        assert (await _rafraichir(client, ouverte.refresh_token)).status_code == 200
    dernier = horloge_utc.instant
    horloge_utc.instant += timedelta(seconds=1)

    refuse = await _rafraichir(client, ouverte.refresh_token)

    assert (refuse.status_code, refuse.json()) == (429, refus("trop_de_requetes"))
    assert refuse.headers["Retry-After"] == "3600"
    assert (await relire_session(app, ouverte)).last_refreshed_at == dernier
    assert (await _rafraichir(client, autre.refresh_token)).status_code == 200


@pytest.mark.parametrize("settings", [{"auth_access_token_ttl_seconds": 3600}], indirect=True)
async def test_un_rafraichissement_refuse_ne_compte_pas_dans_le_debit(
    app: FastAPI, client: AsyncClient, ouvrir: Ouvrir
) -> None:
    """Le débit se compte sur le chemin qui émet un jeton : six refus d'un compte banni, puis levé
    de son bannissement, il est servi sous un quota de cinq."""
    ouverte = await ouvrir()
    await poser_statut(app, ouverte, "banned")
    for _ in range(6):
        assert (await _rafraichir(client, ouverte.refresh_token)).status_code == 403
    await poser_statut(app, ouverte, "active")

    assert (await _rafraichir(client, ouverte.refresh_token)).status_code == 200


# ─── La session perdue en partie ──────────────────────────────────────────────


async def _evenements_du_refus(
    client: AsyncClient, monkeypatch: pytest.MonkeyPatch, jeton: str
) -> list[dict[str, Any]]:
    """Ce qui part vers Sentry quand ce jeton est refusé, toutes intégrations actives : le corps de
    la requête et les lignes de journal qui précèdent l'événement y sont joints.

    Au taux de 0,01 et sous un tirage qui écarte toute erreur ordinaire : seule une alerte part.
    """
    monkeypatch.setattr("sentry_sdk.client.random.random", lambda: 0.5)
    local, transport = client_sentry(taux=0.01)
    with sentry_sdk.isolation_scope() as portee:
        portee.set_client(local)
        assert (await _rafraichir(client, jeton)).is_error, "témoin : le jeton n'est pas refusé"
    return transport.evenements


@pytest.mark.parametrize("raison", ["expiree", "revoquee:replaced", "banni"])
async def test_une_session_perdue_en_partie_previent_sentry_sans_nommer_personne(
    app: FastAPI,
    client: AsyncClient,
    ouvrir: Ouvrir,
    parties_nettoyees: None,
    lignes: Lignes,
    monkeypatch: pytest.MonkeyPatch,
    raison: str,
) -> None:
    """La ligne `auth.refresh_refuse`, qui nomme le compte et la session, passe par la chaîne de
    journaux réelle : le SDK la joindrait à un événement émis après elle."""
    configure_logging()
    jeton, ouverte = await REFUS[raison][0](app, client, ouvrir)
    assert ouverte is not None
    await creer_partie(app, ouverte)

    (evenement,) = await _evenements_du_refus(client, monkeypatch, jeton)

    assert (evenement["level"], evenement["fingerprint"], evenement["message"]) == (
        "warning",
        [ALERT, "session-perdue-en-partie"],
        f"session perdue en partie : {raison}",
    )
    assert evenement["request"]["data"] == {"refresh_token": "[Filtered]"}, "témoin : sans corps"
    assert evenement["breadcrumbs"]["values"], "témoin : sans fil d'Ariane"
    assert str(ouverte.session_id) in json.dumps(lignes()), "témoin : sans ligne de journal"
    envoye = json.dumps(evenement)
    for secret in (jeton, str(ouverte.account_id), str(ouverte.session_id)):
        assert secret not in envoye


async def test_une_deconnexion_en_partie_ne_previent_pas(
    app: FastAPI,
    client: AsyncClient,
    ouvrir: Ouvrir,
    parties_nettoyees: None,
    monkeypatch: pytest.MonkeyPatch,
) -> None:
    jeton, ouverte = await _fermee(app, client, ouvrir)
    await creer_partie(app, ouverte)

    assert await _evenements_du_refus(client, monkeypatch, jeton) == []


@pytest.mark.parametrize("preparer", [preparer for preparer, _, _ in REFUS.values()], ids=REFUS)
async def test_un_refus_hors_partie_ne_previent_pas(
    app: FastAPI,
    client: AsyncClient,
    ouvrir: Ouvrir,
    parties_nettoyees: None,
    monkeypatch: pytest.MonkeyPatch,
    preparer: Refus,
) -> None:
    """Même quand un autre joueur est en partie."""
    await creer_partie(app, await ouvrir())
    jeton, _ = await preparer(app, client, ouvrir)

    assert await _evenements_du_refus(client, monkeypatch, jeton) == []


async def test_une_session_perdue_apres_la_fin_de_la_partie_ne_previent_pas(
    app: FastAPI,
    client: AsyncClient,
    ouvrir: Ouvrir,
    parties_nettoyees: None,
    horloge_utc: HorlogeUtc,
    monkeypatch: pytest.MonkeyPatch,
) -> None:
    jeton, ouverte = await _bannie(app, client, ouvrir)
    partie = await creer_partie(app, ouverte)
    horloge_utc.instant = partie.ends_at

    assert await _evenements_du_refus(client, monkeypatch, jeton) == []


async def test_un_jeton_refuse_rejoue_en_partie_ne_previent_qu_une_fois_par_heure_et_par_compte(
    app: FastAPI,
    client: AsyncClient,
    ouvrir: Ouvrir,
    parties_nettoyees: None,
    monkeypatch: pytest.MonkeyPatch,
) -> None:
    """Une alerte n'est jamais tirée au sort : rejouer un jeton viderait le quota de Sentry."""
    horloge = Horloge()
    app.state.rate_counter = FixedWindowCounter(clock=horloge)
    jetons = []
    for _ in range(2):
        jeton, ouverte = await _bannie(app, client, ouvrir)
        await creer_partie(app, ouverte)
        jetons.append(jeton)
    premier, second = jetons

    async def alertes(jeton: str) -> int:
        return len(await _evenements_du_refus(client, monkeypatch, jeton))

    assert [await alertes(jeton) for jeton in (premier, premier, second)] == [1, 0, 1]
    horloge.instant = 3_600
    assert await alertes(premier) == 1


# ─── La déconnexion ───────────────────────────────────────────────────────────


async def test_la_deconnexion_d_un_jeton_inconnu_rend_204(client: AsyncClient) -> None:
    reponse = await _fermer(client, secrets.token_urlsafe(32))

    assert (reponse.status_code, reponse.content) == (204, b"")


async def test_la_deconnexion_ferme_la_session_vivante(
    app: FastAPI, client: AsyncClient, ouvrir: Ouvrir, horloge_utc: HorlogeUtc
) -> None:
    ouverte = await ouvrir()

    reponse = await _fermer(client, ouverte.refresh_token)

    fermee = await relire_session(app, ouverte)
    assert reponse.status_code == 204
    assert (fermee.revoked_at, fermee.revoked_reason) == (horloge_utc.instant, "logout")


async def test_la_deconnexion_d_une_session_remplacee_la_laisse_remplacee(
    app: FastAPI, client: AsyncClient, ouvrir: Ouvrir
) -> None:
    jeton = (await ouvrir_remplacee(ouvrir)).refresh_token

    await _fermer(client, jeton)

    assert (await _rafraichir(client, jeton)).json() == refus("session_remplacee")
