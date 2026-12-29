"""La session async par requête : ce qu'elle écrit, ce qu'elle refuse d'écrire toute seule, et
l'instantané qu'elle sait ouvrir."""

import uuid
from collections.abc import AsyncIterator
from typing import Any

import pytest
from conftest import evenements_persistes, fabrique_de
from fastapi import FastAPI
from fastapi.responses import StreamingResponse
from flux import annonces_entendues
from httpx import AsyncClient
from sqlalchemy import select, text
from sqlalchemy.exc import DBAPIError

from arpendo_api.core.journal import GameEvent
from arpendo_api.db.session import Session, open_snapshot
from arpendo_api.domains.partie.models import Game

CHARGE = {"joueur": "bleu", "hexagones": 3}


def route_qui_ecrit(app: FastAPI, partie: uuid.UUID, *, commit: bool) -> str:
    """Greffe sur l'application une route qui écrit un événement, et rend son chemin.

    Passer par une vraie route est le seul moyen de prouver l'**injection** : appeler la
    dépendance à la main prouverait la fonction, pas le câblage de FastAPI.

    La greffe se fait sur une application dont le cycle de vie tourne déjà (fixture `app`) :
    Starlette parcourt `router.routes` à chaque requête, donc une route ajoutée après coup est
    servie. C'est une propriété d'implémentation stable, pas un contrat documenté — vrai pour
    une application de test jetable, à ne pas transposer en production.

    La relecture se fait **par colonnes** et non par `session.get()` : `get()` rendrait l'objet
    déjà présent dans l'identity map, sans émettre le moindre SELECT, et le test comparerait le
    `payload` à lui-même. Lire les colonnes force l'aller-retour et rend les valeurs telles que
    PostgreSQL les a stockées.

    Args:
        app: l'application de test, jetable — on peut lui ajouter une route.
        partie: la partie à inscrire sur l'événement.
        commit: si l'appelant commet lui-même. C'est tout l'enjeu : la dépendance, elle, ne
            commet jamais.

    Returns:
        Le chemin de la route greffée.
    """
    chemin = f"/_test/ecrit-{'commit' if commit else 'sans-commit'}"

    @app.post(chemin)
    async def _ecrire(session: Session) -> dict[str, Any]:
        evenement = GameEvent(game_id=partie, type="player_joined", payload=dict(CHARGE))
        session.add(evenement)
        await session.flush()
        payload, created_at = (
            await session.execute(
                select(GameEvent.payload, GameEvent.created_at).where(
                    GameEvent.seq == evenement.seq
                )
            )
        ).one()
        if commit:
            await session.commit()
        return {
            "seq": evenement.seq,
            "fuseau": created_at.tzinfo is not None,
            "payload": payload,
        }

    return chemin


async def test_la_session_injectee_ecrit_et_relit_un_evenement(
    app: FastAPI, client: AsyncClient, partie: uuid.UUID
) -> None:
    """L'aller-retour complet : l'INSERT atteint PostgreSQL, la relecture rend ses valeurs."""
    reponse = await client.post(route_qui_ecrit(app, partie, commit=False))

    assert reponse.status_code == 200
    corps = reponse.json()
    assert isinstance(corps["seq"], int)
    assert corps["fuseau"] is True
    assert corps["payload"] == CHARGE


async def test_la_dependance_ne_commet_jamais_a_la_sortie(
    app: FastAPI, client: AsyncClient, partie: uuid.UUID
) -> None:
    """Sans commit de l'appelant, la requête ne laisse rien : la fermeture annule le reste.

    Les deux premières assertions ne sont pas décoratives : sans elles, une route qui n'écrirait
    rien du tout — dépendance débranchée, chemin faux, erreur avant l'INSERT — laisserait la
    base vide et rendrait ce test vert sans qu'aucun rollback ait eu lieu.
    """
    reponse = await client.post(route_qui_ecrit(app, partie, commit=False))

    assert reponse.status_code == 200
    assert isinstance(reponse.json()["seq"], int)

    assert await evenements_persistes(app, partie) == []


async def test_le_commit_de_l_appelant_persiste(
    app: FastAPI, client: AsyncClient, partie: uuid.UUID
) -> None:
    reponse = await client.post(route_qui_ecrit(app, partie, commit=True))

    (persiste,) = await evenements_persistes(app, partie)
    assert persiste.seq == reponse.json()["seq"]
    assert persiste.payload == CHARGE
    assert persiste.game_id == partie


async def test_la_connexion_est_rendue_au_pool_avant_l_envoi_de_la_reponse(
    app: FastAPI, client: AsyncClient
) -> None:
    """Un flux dure des minutes : tenue pendant l'envoi, une connexion par flux viderait le pool.
    Une connexion de plus est toujours prise, celle de l'écoute."""
    await annonces_entendues(app)
    pool = app.state.engine.pool
    prises: list[int] = []

    @app.get("/_test/flux")
    async def _emettre(session: Session) -> StreamingResponse:
        await session.scalar(select(1))
        prises.append(pool.checkedout())

        async def corps() -> AsyncIterator[bytes]:
            prises.append(pool.checkedout())
            yield b"fin"

        return StreamingResponse(corps())

    assert (await client.get("/_test/flux")).content == b"fin"
    assert prises == [2, 1]


# ─── L'instantané ─────────────────────────────────────────────────────────────


async def test_un_instantane_ne_voit_pas_ce_qui_se_commet_apres_sa_premiere_lecture(
    app: FastAPI, partie: uuid.UUID
) -> None:
    """La session a déjà lu, comme celle d'une requête authentifiée, et son objet reste lisible. Une
    seule connexion, avec celle de l'écoute, rendue sans rien garder de l'instantané."""
    await annonces_entendues(app)
    lecture = select(GameEvent.type).where(GameEvent.game_id == partie)
    async with fabrique_de(app)() as session:
        lue = await session.get_one(Game, partie)
        await open_snapshot(session)
        assert (await session.scalars(lecture)).all() == []
        assert app.state.engine.pool.checkedout() == 2

        async with fabrique_de(app).begin() as autre:
            autre.add(GameEvent(game_id=partie, type="player_joined"))

        assert (await session.scalars(lecture)).all() == []
        assert lue.status == "active"
        await session.commit()
        assert (await session.scalars(lecture)).all() == ["player_joined"]


async def test_un_instantane_refuse_d_ecrire_et_ne_l_apprend_pas_a_la_connexion(
    app: FastAPI, partie: uuid.UUID
) -> None:
    ecrire = text("UPDATE game SET capture_count = 1")
    async with fabrique_de(app)() as session:
        await open_snapshot(session)
        with pytest.raises(DBAPIError, match="read-only"):
            await session.execute(ecrire)
        await session.rollback()

        await session.execute(ecrire)
        assert await session.scalar(text("SHOW transaction_isolation")) == "read committed"
