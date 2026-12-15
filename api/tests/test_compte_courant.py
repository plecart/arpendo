"""Le jeton d'accès sur une route qui le demande, `GET /v1/compte` (ADR `backend-09`, décisions 1
et 4) : le jeton, puis sa session, puis son compte."""

import secrets
import time
import uuid
from collections.abc import Awaitable, Callable
from datetime import UTC, datetime, timedelta

import jwt
import pytest
from conftest import Ouvrir, fabrique_de, modifier_session, ouvrir_remplacee, poser_statut
from fastapi import FastAPI
from httpx import AsyncClient, Response
from sqlalchemy import delete, event

from arpendo_api.core.settings import Settings
from arpendo_api.domains.compte.models import AuthSession
from arpendo_api.domains.compte.sessions import OpenedSession
from arpendo_api.domains.compte.tokens import issue_access_token

JETON_INVALIDE = {"detail": {"code": "jeton_invalide"}}


def _cle(settings: Settings) -> str:
    return settings.auth_access_token_key.get_secret_value()


def _acces(settings: Settings, ouverte: OpenedSession) -> str:
    """Un jeton d'accès valide de cette session, émis maintenant."""
    ttl = settings.auth_access_token_ttl_seconds
    return issue_access_token(
        _cle(settings), ouverte.account_id, ouverte.session_id, datetime.now(UTC), ttl
    )


async def _compte(client: AsyncClient, autorisation: str | None) -> Response:
    en_tetes = {} if autorisation is None else {"Authorization": autorisation}
    return await client.get("/v1/compte", headers=en_tetes)


def _signe(cle: str, algorithme: str = "HS256", **revendications: object) -> str:
    maintenant = int(time.time())
    base = {"sub": str(uuid.uuid4()), "sid": str(uuid.uuid4()), "iat": maintenant}
    charge = {**base, "exp": maintenant + 900, **revendications}
    return jwt.encode({k: v for k, v in charge.items() if v is not None}, cle, algorithm=algorithme)


async def test_un_jeton_valide_rend_le_compte_sans_pseudo(
    client: AsyncClient, ouvrir: Ouvrir, settings: Settings
) -> None:
    ouverte = await ouvrir()

    reponse = await _compte(client, f"Bearer {_acces(settings, ouverte)}")

    assert (reponse.status_code, reponse.json()) == (
        200,
        {"id": str(ouverte.account_id), "pseudo": None},
    )


INVALIDES: dict[str, Callable[[Settings, OpenedSession], str | None]] = {
    "sans-en-tete": lambda s, o: None,
    "basic": lambda s, o: "Basic dXNlcjpwYXNz",
    "bearer-sans-jeton": lambda s, o: "Bearer ",
    "pas-un-jwt": lambda s, o: "Bearer pas-un-jeton",
    "expire": lambda s, o: (
        "Bearer "
        + issue_access_token(
            _cle(s),
            o.account_id,
            o.session_id,
            datetime.now(UTC) - timedelta(seconds=2 * s.auth_access_token_ttl_seconds),
            s.auth_access_token_ttl_seconds,
        )
    ),
    "signe-d-une-autre-cle": lambda s, o: (
        "Bearer " + _signe(secrets.token_urlsafe(32), sub=str(o.account_id), sid=str(o.session_id))
    ),
    "algorithme-hs384": lambda s, o: (
        "Bearer " + _signe(_cle(s), "HS384", sub=str(o.account_id), sid=str(o.session_id))
    ),
    "algorithme-none": lambda s, o: (
        "Bearer " + _signe("", "none", sub=str(o.account_id), sid=str(o.session_id))
    ),
    "sid-absent": lambda s, o: "Bearer " + _signe(_cle(s), sub=str(o.account_id), sid=None),
    "sub-pas-un-uuid": lambda s, o: (
        "Bearer " + _signe(_cle(s), sub="pas-un-uuid", sid=str(o.session_id))
    ),
    "sub-pas-une-chaine": lambda s, o: "Bearer " + _signe(_cle(s), sub=12, sid=str(o.session_id)),
    "sid-pas-un-uuid": lambda s, o: (
        "Bearer " + _signe(_cle(s), sub=str(o.account_id), sid="pas-un-uuid")
    ),
    "sid-pas-une-chaine": lambda s, o: "Bearer " + _signe(_cle(s), sub=str(o.account_id), sid=12),
    "sub-d-un-autre-compte": lambda s, o: (
        "Bearer " + _signe(_cle(s), sub=str(uuid.uuid4()), sid=str(o.session_id))
    ),
}
"""Ce que la dépendance refuse en `401 jeton_invalide` : l'en-tête absent ou d'un autre schéma, la
signature, l'expiration, l'algorithme, une revendication absente ou qui n'est pas un UUID — `sub`
et `sid`, chacun en chaîne et hors chaîne —, et un `sub` qui n'est pas le compte de sa session."""


@pytest.mark.parametrize("forger", INVALIDES.values(), ids=INVALIDES)
async def test_un_jeton_refuse_rend_401_jeton_invalide(
    client: AsyncClient,
    ouvrir: Ouvrir,
    settings: Settings,
    forger: Callable[[Settings, OpenedSession], str | None],
) -> None:
    ouverte = await ouvrir()

    reponse = await _compte(client, forger(settings, ouverte))

    assert (reponse.status_code, reponse.json()) == (401, JETON_INVALIDE)


async def _remplacee(app: FastAPI, ouvrir: Ouvrir) -> OpenedSession:
    return await ouvrir_remplacee(ouvrir)


async def _fermee(app: FastAPI, ouvrir: Ouvrir) -> OpenedSession:
    ouverte = await ouvrir()
    await modifier_session(app, ouverte, revoked_at=datetime.now(UTC), revoked_reason="logout")
    return ouverte


async def _inactive(app: FastAPI, ouvrir: Ouvrir, ecart: int) -> OpenedSession:
    settings: Settings = app.state.settings
    recul = timedelta(seconds=settings.auth_refresh_idle_seconds + ecart)
    ouverte = await ouvrir()
    await modifier_session(app, ouverte, last_refreshed_at=AuthSession.created_at - recul)
    return ouverte


async def _supprimee(app: FastAPI, ouvrir: Ouvrir) -> OpenedSession:
    ouverte = await ouvrir()
    async with fabrique_de(app)() as session:
        await session.execute(delete(AuthSession).where(AuthSession.id == ouverte.session_id))
        await session.commit()
    return ouverte


async def _bannie(app: FastAPI, ouvrir: Ouvrir) -> OpenedSession:
    ouverte = await ouvrir()
    await poser_statut(app, ouverte, "banned")
    return ouverte


async def _expiree(app: FastAPI, ouvrir: Ouvrir) -> OpenedSession:
    return await _inactive(app, ouvrir, 1)


Preparer = Callable[[FastAPI, Ouvrir], Awaitable[OpenedSession]]

SESSIONS: dict[str, tuple[Preparer, int, dict[str, object]]] = {
    "supprimee": (_supprimee, 401, {"detail": {"code": "session_inconnue"}}),
    "remplacee": (_remplacee, 401, {"detail": {"code": "session_remplacee"}}),
    "fermee": (_fermee, 401, {"detail": {"code": "session_fermee"}}),
    "inactive-depuis-plus-que-l-echeance": (_expiree, 401, {"detail": {"code": "session_expiree"}}),
    "bannie": (_bannie, 403, {"detail": {"code": "compte_banni"}}),
}
"""Un jeton d'accès valide dont la session ou le compte ne sert plus : le refus suit la requête
suivante, sans attendre l'expiration du jeton (ADR `backend-09`, décision 1)."""


@pytest.mark.parametrize(("preparer", "statut", "corps"), SESSIONS.values(), ids=SESSIONS)
async def test_un_jeton_valide_d_une_session_qui_ne_sert_plus_est_refuse(
    app: FastAPI,
    client: AsyncClient,
    ouvrir: Ouvrir,
    settings: Settings,
    preparer: Preparer,
    statut: int,
    corps: dict[str, object],
) -> None:
    ouverte = await preparer(app, ouvrir)

    reponse = await _compte(client, f"Bearer {_acces(settings, ouverte)}")

    assert (reponse.status_code, reponse.json()) == (statut, corps)


async def test_une_session_inactive_juste_avant_son_echeance_est_servie(
    app: FastAPI, client: AsyncClient, ouvrir: Ouvrir, settings: Settings
) -> None:
    ouverte = await _inactive(app, ouvrir, -1)

    reponse = await _compte(client, f"Bearer {_acces(settings, ouverte)}")

    assert reponse.status_code == 200


async def test_la_dependance_lit_la_session_et_le_compte_en_une_requete(
    app: FastAPI, client: AsyncClient, ouvrir: Ouvrir, settings: Settings
) -> None:
    ouverte = await ouvrir()
    autorisation = f"Bearer {_acces(settings, ouverte)}"
    requetes: list[str] = []

    def noter(*arguments: object) -> None:
        requetes.append(str(arguments[2]))

    moteur = app.state.engine.sync_engine
    event.listen(moteur, "before_cursor_execute", noter)
    try:
        assert (await _compte(client, autorisation)).status_code == 200
    finally:
        event.remove(moteur, "before_cursor_execute", noter)

    assert len(requetes) == 1, requetes
