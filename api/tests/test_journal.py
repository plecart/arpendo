"""Le journal des parties (ADR `backend-03`, « Les quatre tables ») : séquence, table, et l'annonce
de ce qui s'y écrit."""

import asyncio
import uuid

import pytest
from conftest import ddl, fabrique_de, inserer_partie, table_de
from fastapi import FastAPI
from sqlalchemy import text
from sqlalchemy.exc import IntegrityError
from sqlalchemy.ext.asyncio import AsyncSession
from sqlalchemy.schema import CreateIndex, CreateSequence, CreateTable

from arpendo_api.core.journal import (
    GAME_EVENT_TYPES,
    JOURNAL_CHANNEL,
    JOURNAL_SEQ,
    GameEvent,
    record_event,
)

TYPES_DE_L_ADR = (
    "player_joined",
    "player_left",
    "tiles_neutralized",
    "game_ending",
    "game_ended",
)
"""Les cinq types que l'ADR écrit, en littéraux : une table de cas ne se dérive pas du code."""


def test_la_sequence_du_journal_est_un_bigint() -> None:
    assert ddl(CreateSequence(JOURNAL_SEQ)) == "CREATE SEQUENCE journal_seq AS BIGINT"


def test_la_table_du_journal_porte_les_colonnes_de_l_adr() -> None:
    table = ddl(CreateTable(table_de(GameEvent)))

    assert "CREATE TABLE game_event" in table
    assert "seq BIGINT DEFAULT nextval('journal_seq') NOT NULL" in table
    assert "game_id UUID NOT NULL" in table
    assert "type TEXT NOT NULL" in table
    assert "payload JSONB DEFAULT '{}' NOT NULL" in table
    assert "created_at TIMESTAMP WITH TIME ZONE DEFAULT now() NOT NULL" in table
    assert "CONSTRAINT pk_game_event PRIMARY KEY (seq)" in table


def test_le_type_est_contraint_aux_cinq_valeurs_de_l_adr() -> None:
    contrainte = (
        "CONSTRAINT ck_game_event_type CHECK (type IN ('player_joined', 'player_left', "
        "'tiles_neutralized', 'game_ending', 'game_ended'))"
    )

    assert contrainte in ddl(CreateTable(table_de(GameEvent)))


def test_la_constante_des_types_est_celle_de_l_adr() -> None:
    """L'autre sens de la table de cas : un type ajouté à la constante sans l'être ici rougit."""
    assert GAME_EVENT_TYPES == TYPES_DE_L_ADR


async def test_un_evenement_d_une_partie_inconnue_est_refuse_par_la_base(app: FastAPI) -> None:
    async with fabrique_de(app)() as session:
        with pytest.raises(IntegrityError, match="fk_game_event_game_id_game"):
            await inserer(session, uuid.uuid4(), "player_joined")


def test_un_seul_index_par_partie_puis_dans_l_ordre_du_journal() -> None:
    (index,) = table_de(GameEvent).indexes

    assert (
        ddl(CreateIndex(index)) == "CREATE INDEX game_event_game_seq ON game_event (game_id, seq)"
    )


async def inserer(session: AsyncSession, partie: uuid.UUID, type_: str) -> GameEvent:
    """Écrit un événement sans le commettre : la session, en se fermant, annule tout.

    Rien ne reste en base, donc rien à nettoyer ; la séquence, elle, avance hors transaction.
    """
    evenement = GameEvent(game_id=partie, type=type_)
    session.add(evenement)
    await session.flush()
    return evenement


async def test_deux_insertions_successives_recoivent_des_seq_croissants(
    app: FastAPI, partie: uuid.UUID
) -> None:
    """La base numérote, pas l'application : le modèle n'envoie jamais `seq`."""
    async with fabrique_de(app)() as session:
        premier = (await inserer(session, partie, "player_joined")).seq
        second = (await inserer(session, partie, "player_left")).seq

    assert premier < second


async def test_le_seq_d_un_evenement_est_tire_de_journal_seq(
    app: FastAPI, partie: uuid.UUID
) -> None:
    """Des `seq` croissants ne disent pas d'où ils viennent : une colonne `BIGSERIAL`, avec sa
    propre séquence, en donnerait aussi — et `capture_event` ne partagerait alors rien.

    `currval` rend la dernière valeur que **cette** session a tirée de `journal_seq` : l'égalité
    dit que la base a numéroté l'événement par elle, et par elle seule.
    """
    async with fabrique_de(app)() as session:
        evenement = await inserer(session, partie, "player_joined")

        assert evenement.seq == await session.scalar(text("SELECT currval('journal_seq')"))


async def test_la_base_remplit_la_charge_et_la_date_d_un_evenement_qui_les_tait(
    app: FastAPI, partie: uuid.UUID
) -> None:
    async with fabrique_de(app)() as session:
        evenement = await inserer(session, partie, "game_ending")

        assert evenement.payload == {}
        assert evenement.created_at.tzinfo is not None


@pytest.mark.parametrize("type_", TYPES_DE_L_ADR)
async def test_chacun_des_cinq_types_est_accepte_par_la_base(
    app: FastAPI, partie: uuid.UUID, type_: str
) -> None:
    async with fabrique_de(app)() as session:
        await inserer(session, partie, type_)


async def test_un_type_hors_des_cinq_est_refuse_par_la_base(
    app: FastAPI, partie: uuid.UUID
) -> None:
    """C'est la base qui refuse : le modèle ne valide rien en Python, il n'a que la contrainte."""
    async with fabrique_de(app)() as session:
        with pytest.raises(IntegrityError, match="ck_game_event_type"):
            await inserer(session, partie, "tile_captured")


async def test_un_evenement_annonce_sa_partie_au_commit_et_jamais_apres_un_retour_arriere(
    app: FastAPI, parties_nettoyees: None
) -> None:
    """Trois écritures : en cours, annulée, commise. Seule la commise s'annonce ; celle en cours
    attend son propre commit."""
    fabrique, annonces = fabrique_de(app), asyncio.Queue[str]()

    def noter(_: object, __: int, ___: str, charge: object) -> None:
        annonces.put_nowait(str(charge))

    async with fabrique.begin() as session:
        en_cours, annulee, commise = [await inserer_partie(session) for _ in range(3)]
    async with app.state.engine.connect() as connexion, asyncio.timeout(10):
        ecouteur = (await connexion.get_raw_connection()).driver_connection
        await ecouteur.add_listener(JOURNAL_CHANNEL, noter)
        try:
            async with fabrique() as premiere, fabrique() as deuxieme:
                await record_event(premiere, en_cours, "game_ending", {})
                await record_event(deuxieme, annulee, "game_ending", {})
                await deuxieme.rollback()
                async with fabrique.begin() as troisieme:
                    await record_event(troisieme, commise, "game_ending", {})
                assert await annonces.get() == str(commise)

                await premiere.commit()
                assert await annonces.get() == str(en_cours)
        finally:
            await ecouteur.remove_listener(JOURNAL_CHANNEL, noter)
