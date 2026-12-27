"""Chaque migration se joue en montée et en descente sur le PostgreSQL de l'environnement."""

import asyncio
import uuid
from collections.abc import Callable
from datetime import UTC, datetime, timedelta
from typing import Any

from alembic import command
from alembic.autogenerate import compare_metadata
from alembic.config import Config
from alembic.runtime.migration import MigrationContext
from alembic.script import ScriptDirectory
from sqlalchemy import Connection, delete, insert, inspect, text

from arpendo_api.core.journal import GameEvent
from arpendo_api.core.settings import Settings
from arpendo_api.db.engine import create_engine
from arpendo_api.domains.compte import models as compte  # noqa: F401 — enregistre ses tables
from arpendo_api.domains.partie import models as partie
from arpendo_api.domains.territoire import models as territoire


def interroger[T](lecture: Callable[[Connection], T]) -> T:
    """Exécute une lecture synchrone sur une connexion neuve, dans sa propre boucle.

    Le test est synchrone (voir la fixture `schema`) : le moteur async se pilote donc par
    `asyncio.run`, avec un moteur jetable, libéré avant de rendre la main.
    """

    async def _lire() -> T:
        moteur = create_engine(Settings())
        try:
            async with moteur.connect() as connexion:
                return await connexion.run_sync(lecture)
        finally:
            await moteur.dispose()

    return asyncio.run(_lire())


def revisions_appliquees() -> tuple[str, ...]:
    return interroger(lambda c: MigrationContext.configure(c).get_current_heads())


def tables() -> set[str]:
    return set(interroger(lambda c: inspect(c).get_table_names()))


def sequences() -> set[str]:
    """Les séquences du schéma — que `tables()` ne voit pas, et qu'une descente doit aussi ôter."""
    return set(interroger(lambda c: inspect(c).get_sequence_names()))


def fonctions() -> set[str]:
    """Les fonctions du schéma — qu'un `DROP TABLE` laisse derrière lui, déclencheur ôté."""
    requete = text(
        "SELECT proname FROM pg_proc WHERE pronamespace = current_schema()::regnamespace"
    )
    return set(interroger(lambda c: c.execute(requete).scalars().all()))


def test_les_migrations_montent_descendent_et_remontent(alembic_config: Config) -> None:
    """Le schéma existe à `head`, disparaît à `base`, revient — sans rien laisser derrière."""
    tete = tuple(ScriptDirectory.from_config(alembic_config).get_heads())

    command.upgrade(alembic_config, "head")
    assert revisions_appliquees() == tete
    assert "game_event" in tables()
    assert "journal_seq" in sequences()
    assert {"account_pseudo_immuable", "capture_event_ajout_seul"} <= fonctions()

    command.downgrade(alembic_config, "base")
    assert revisions_appliquees() == ()
    assert tables() == {"alembic_version"}
    assert sequences() == set()
    assert fonctions() == set()

    command.upgrade(alembic_config, "head")
    assert revisions_appliquees() == tete
    assert "game_event" in tables()


PHOTO = {
    "colonnes": "SELECT table_name, column_name, data_type, is_nullable, column_default "
    "FROM information_schema.columns WHERE table_schema = current_schema()",
    "contraintes": "SELECT conrelid::regclass::text, conname, pg_get_constraintdef(oid) "
    "FROM pg_constraint WHERE connamespace = current_schema()::regnamespace",
    "index": "SELECT indexdef FROM pg_indexes WHERE schemaname = current_schema()",
}
"""Ce qu'une révision pose sur une table, et ce qu'un `DROP TABLE` plus bas masquerait."""


def photo() -> dict[str, set[tuple[Any, ...]]]:
    return interroger(
        lambda c: {nom: {tuple(r) for r in c.execute(text(sql))} for nom, sql in PHOTO.items()}
    )


def test_chaque_revision_defait_en_descendant_ce_qu_elle_a_fait_en_montant(
    alembic_config: Config,
) -> None:
    revisions = [r.revision for r in ScriptDirectory.from_config(alembic_config).walk_revisions()]
    command.downgrade(alembic_config, "base")
    montee = [photo()]
    for revision in reversed(revisions):
        command.upgrade(alembic_config, revision)
        montee.append(photo())

    descente = [photo()]
    for precedente in [*revisions[1:], "base"]:
        command.downgrade(alembic_config, precedente)
        descente.append(photo())
    command.upgrade(alembic_config, "head")

    assert descente == montee[::-1]


def inserer_partie(connexion: Connection) -> uuid.UUID:
    identifiant, maintenant = uuid.uuid4(), datetime.now(UTC)
    connexion.execute(
        insert(partie.Game).values(
            id=identifiant,
            code="K7MP2Q",
            created_at=maintenant,
            ends_at=maintenant + timedelta(hours=1),
            steal_cooldown_seconds=180,
        )
    )
    return identifiant


def test_une_base_qui_a_connu_une_partie_redescend_puis_remonte(alembic_config: Config) -> None:
    """Le journal précède les parties : ses événements ne doivent pas leur survivre, ou la clé
    étrangère ne se reposerait pas."""

    def jouer(connexion: Connection) -> None:
        identifiant = inserer_partie(connexion)
        connexion.execute(insert(GameEvent).values(game_id=identifiant, type="player_joined"))
        connexion.commit()

    def vider_le_journal(connexion: Connection) -> None:
        connexion.execute(delete(GameEvent))
        connexion.commit()

    command.upgrade(alembic_config, "head")
    interroger(jouer)
    try:
        command.downgrade(alembic_config, "f3e1544516d6")
        command.upgrade(alembic_config, "head")
    finally:
        # Rouge, le test laisserait à la suite un schéma sans parties.
        interroger(vider_le_journal)
        command.upgrade(alembic_config, "head")

    assert "game" in tables()


def test_une_base_qui_a_connu_des_captures_redescend_puis_remonte(alembic_config: Config) -> None:
    """Le déclencheur du journal des captures ne retient pas la descente, qui en retire la table."""

    def capturer(connexion: Connection) -> None:
        maintenant, joueur, lot = datetime.now(UTC), uuid.uuid4(), uuid.uuid4()
        partie_id = inserer_partie(connexion)
        lignes = {
            partie.PlayerGame: {
                "id": joueur,
                "game_id": partie_id,
                "color_id": 1,
                "joined_at": maintenant,
                "last_batch_at": maintenant,
            },
            territoire.CaptureEvent: {
                "game_id": partie_id,
                "cell": 1,
                "player_game_id": joueur,
                "captured_at": maintenant,
                "batch_id": lot,
            },
            territoire.PositionBatch: {
                "player_game_id": joueur,
                "id": lot,
                "sent_at": maintenant,
                "received_at": maintenant,
                "points": [{}],
                "outcome": {},
            },
        }
        for modele, ligne in lignes.items():
            connexion.execute(insert(modele).values(**ligne))
        connexion.commit()

    def vider(connexion: Connection) -> None:
        connexion.execute(delete(partie.PlayerGame))
        connexion.execute(delete(partie.Game))
        connexion.commit()

    command.upgrade(alembic_config, "head")
    interroger(capturer)
    command.downgrade(alembic_config, "7c41b8e05a92")
    descendue = tables()
    interroger(vider)
    command.upgrade(alembic_config, "head")

    assert not descendue & {"tile", "capture_event", "steal_lock", "position_batch"}
    assert "capture_event" in tables()


def test_un_depart_dont_la_descente_a_perdu_la_date_en_recoit_une_en_remontant(
    alembic_config: Config,
) -> None:
    """Sans date, il violerait la contrainte, et la remontée s'arrêterait."""

    def quitter(connexion: Connection) -> None:
        depart = {"status": "left", "color_id": 1, "joined_at": datetime.now(UTC)}
        connexion.execute(
            insert(partie.PlayerGame).values(game_id=inserer_partie(connexion), **depart)
        )
        connexion.commit()

    def vider(connexion: Connection) -> None:
        connexion.execute(delete(partie.PlayerGame))
        connexion.execute(delete(partie.Game))
        connexion.commit()

    try:
        command.downgrade(alembic_config, "7c41b8e05a92")
        interroger(quitter)
        command.upgrade(alembic_config, "head")
        dates = interroger(lambda c: c.scalars(text("SELECT left_at FROM player_game")).all())
    finally:
        # Rouge, le test laisserait à la suite un schéma sans date de départ.
        interroger(vider)
        command.upgrade(alembic_config, "head")

    assert len(dates) == 1
    assert dates[0] is not None


TABLES_DU_PAQUET = {
    mapper.class_.__tablename__
    for mapper in GameEvent.registry.mappers
    if mapper.class_.__module__.startswith("arpendo_api.")
}
"""Les tables que déclarent les modules du paquet — celles qu'Alembic voit par `env.py`."""


def _du_paquet(objet: object, nom: str | None, genre: str, reflete: bool, _: object) -> bool:
    """Écarte du côté modèle les tables que des tests greffent sur `Base` — `mesure`, par exemple.

    Le côté base reste entier : une table migrée qu'aucun modèle du paquet ne déclare est un écart.
    """
    return genre != "table" or reflete or nom in TABLES_DU_PAQUET


def test_le_modele_suit_la_migration(alembic_config: Config) -> None:
    """Le modèle déclaratif et le schéma que la migration construit ne diffèrent en rien.

    C'est la comparaison même que fait l'autogénération : tables, colonnes et leurs types,
    nullabilité, index, unicités, clés étrangères. Elle ne voit ni les défauts de colonne, ni les
    contraintes `CHECK`, ni la clause `WHERE` d'un index partiel, ni les colonnes d'une clé primaire
    (les deux dernières mesurées par mutation le 15 décembre 2026, Alembic 1.20.1) — ceux-là, les
    tests de chaque table les éprouvent sur la base migrée : `test_journal.py`,
    `test_compte_schema.py`, `test_partie_schema.py`, `test_territoire_schema.py`.
    """
    command.upgrade(alembic_config, "head")
    options = {"compare_type": True, "include_object": _du_paquet}

    ecarts = interroger(
        lambda c: compare_metadata(MigrationContext.configure(c, opts=options), GameEvent.metadata)
    )

    assert ecarts == []
