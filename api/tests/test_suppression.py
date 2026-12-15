"""La suppression du compte (ADR `backend-10`, décisions 5 à 7) : un service, deux entrées — l'app,
`DELETE /v1/compte`, et la page web, `POST /v1/compte/suppression-web`."""

import hashlib
import uuid

from conftest import (
    Forge,
    JwksEnPanne,
    Ouvrir,
    autorisation,
    choisir,
    fabrique_de,
    poser_statut,
    pseudo_neuf,
    refus,
)
from fastapi import FastAPI
from httpx import AsyncClient, Response
from sqlalchemy import func, select

from arpendo_api.core.settings import Settings
from arpendo_api.domains.compte.models import Account, AuthIdentity, AuthSession, PseudoClaim


async def _restes(app: FastAPI, account_id: uuid.UUID) -> list[int | None]:
    """Ce que la base garde d'un compte, en lignes : lui, ses identités, ses sessions."""
    lignes = [Account.id, AuthIdentity.account_id, AuthSession.account_id]
    async with fabrique_de(app)() as session:
        return [await session.scalar(select(func.count()).where(c == account_id)) for c in lignes]


async def _supprimer_depuis_le_web(client: AsyncClient, jeton: str) -> Response:
    return await client.post("/v1/compte/suppression-web", json={"id_token": jeton})


# ─── DELETE /v1/compte ────────────────────────────────────────────────────────


async def test_la_suppression_emporte_le_compte_ses_identites_et_sessions_et_garde_l_empreinte(
    app: FastAPI, client: AsyncClient, ouvrir: Ouvrir, settings: Settings
) -> None:
    """`DELETE FROM account` et ses cascades ; `pseudo_claim` survit (ADR `backend-10`, décision
    5) : une empreinte sans texte ni compte, qui empêche de reprendre le pseudo."""
    ouverte, pseudo = await ouvrir(), pseudo_neuf()
    assert (await choisir(client, settings, ouverte, pseudo)).status_code == 200
    assert await _restes(app, ouverte.account_id) == [1, 1, 1], "témoin : rien à supprimer"

    reponse = await client.delete("/v1/compte", headers=autorisation(settings, ouverte))

    assert (reponse.status_code, reponse.content) == (204, b"")
    assert await _restes(app, ouverte.account_id) == [0, 0, 0]
    empreinte = hashlib.sha256(pseudo.lower().encode()).digest()
    async with fabrique_de(app)() as session:
        assert await session.get(PseudoClaim, empreinte) is not None


async def test_apres_la_suppression_ni_le_jeton_d_acces_ni_le_rafraichissement_ne_servent(
    client: AsyncClient, ouvrir: Ouvrir, settings: Settings
) -> None:
    """La session est partie avec le compte : `401 session_inconnue`, la session perdue de l'ADR
    `backend-11` pour un téléphone qui tournerait encore."""
    ouverte = await ouvrir()
    en_tete = autorisation(settings, ouverte)
    assert (await client.delete("/v1/compte", headers=en_tete)).status_code == 204

    acces = await client.get("/v1/compte", headers=en_tete)
    rafraichi = await client.post("/v1/auth/refresh", json={"refresh_token": ouverte.refresh_token})

    assert [(r.status_code, r.json()) for r in (acces, rafraichi)] == [
        (401, refus("session_inconnue")),
        (401, refus("session_inconnue")),
    ]


async def test_le_pseudo_d_un_compte_supprime_ne_se_reprend_pas(
    client: AsyncClient, ouvrir: Ouvrir, settings: Settings
) -> None:
    """« Un pseudo n'est jamais libéré, même après suppression de compte » (cadrage §5.1)."""
    supprime, pseudo = await ouvrir(), pseudo_neuf()
    assert (await choisir(client, settings, supprime, pseudo)).status_code == 200
    assert (
        await client.delete("/v1/compte", headers=autorisation(settings, supprime))
    ).status_code == 204

    reponse = await choisir(client, settings, await ouvrir(), pseudo.upper())

    assert (reponse.status_code, reponse.json()) == (409, refus("pseudo_indisponible"))


# ─── POST /v1/compte/suppression-web ──────────────────────────────────────────


async def test_la_suppression_web_supprime_le_compte_du_jeton_google(
    app: FastAPI, client: AsyncClient, forge: Forge, ouvrir: Ouvrir
) -> None:
    ouverte = await ouvrir(forge.sub)

    reponse = await _supprimer_depuis_le_web(client, forge.jeton())

    assert (reponse.status_code, reponse.content) == (204, b"")
    assert await _restes(app, ouverte.account_id) == [0, 0, 0]


async def test_la_suppression_web_ignore_banned(
    app: FastAPI, client: AsyncClient, forge: Forge, ouvrir: Ouvrir
) -> None:
    """Le droit à l'effacement vaut aussi pour un compte banni, qui ne peut plus ouvrir l'app (ADR
    `backend-10`, décision 7)."""
    ouverte = await ouvrir(forge.sub)
    await poser_statut(app, ouverte, "banned")

    reponse = await _supprimer_depuis_le_web(client, forge.jeton())

    assert reponse.status_code == 204
    assert await _restes(app, ouverte.account_id) == [0, 0, 0]


async def test_la_suppression_web_sans_compte_rend_404_aucun_compte(
    client: AsyncClient, forge: Forge
) -> None:
    reponse = await _supprimer_depuis_le_web(client, forge.jeton())

    assert (reponse.status_code, reponse.json()) == (404, refus("aucun_compte"))


async def test_la_suppression_web_d_un_jeton_refuse_rend_401_et_garde_le_compte(
    app: FastAPI, client: AsyncClient, forge: Forge, ouvrir: Ouvrir
) -> None:
    """Le même vérificateur que la connexion (ADR `backend-08`) : la possession du compte Google
    se prouve à chaque suppression, sans rien conserver (ADR `backend-10`, décision 7)."""
    ouverte = await ouvrir(forge.sub)

    reponse = await _supprimer_depuis_le_web(client, forge.jeton(aud="autre.apps.example"))

    assert (reponse.status_code, reponse.json()) == (401, refus("id_token_invalide"))
    assert await _restes(app, ouverte.account_id) == [1, 1, 1]


async def test_la_suppression_web_consomme_le_nonce_de_son_jeton(
    client: AsyncClient, forge: Forge, ouvrir: Ouvrir
) -> None:
    """Rejoué, le jeton est refusé — pas `404 aucun_compte` : son nonce a servi."""
    await ouvrir(forge.sub)
    jeton = forge.jeton()
    assert (await _supprimer_depuis_le_web(client, jeton)).status_code == 204

    rejoue = await _supprimer_depuis_le_web(client, jeton)

    assert (rejoue.status_code, rejoue.json()) == (401, refus("id_token_invalide"))


async def test_la_suppression_web_pendant_une_panne_de_google_rend_503_et_garde_le_compte(
    app: FastAPI, client: AsyncClient, forge: Forge, ouvrir: Ouvrir
) -> None:
    ouverte = await ouvrir(forge.sub)
    app.state.google_keys = JwksEnPanne(lambda: {})  # un objet sans clés : une lecture en échec

    reponse = await _supprimer_depuis_le_web(client, forge.jeton())

    assert (reponse.status_code, reponse.json()) == (503, refus("google_injoignable"))
    assert await _restes(app, ouverte.account_id) == [1, 1, 1]
