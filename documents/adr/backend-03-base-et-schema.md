# ADR backend-03 — La base et le schéma du journal

**Statut : Accepté** le 7 décembre 2026 · proposé les 4 et 5 décembre 2026 · chantier 4 bis. La base sur la VM a été choisie par le
mainteneur le 4 décembre, et elle contredisait le cadrage (voir `documents/refonte/04-adr-backend.md`). Le schéma et la
sauvegarde relèvent de la voie T.

**Corrigé le** 25 décembre 2026 : la colonne du verrou de vol sur `game` se nomme
`steal_cooldown_seconds`, comme au cadrage §4.2, et non `steal_lock`, qui est une table (#190,
décision 7). « Les quatre tables » suit.

**Corrigé le** 27 décembre 2026 (#226) : l'ajout seul de `capture_event` est tenu par un
déclencheur, et non par les droits du rôle applicatif : l'`api` se connecte avec le rôle
propriétaire de la base, à qui un retrait de droits ne s'applique pas. `position_batch` porte en plus
`accepted_until`, d'où repart la mesure de la vitesse d'un lot au suivant, et `tile` ses deux
cellules parentes (cadrage §13.6). L'heure du dernier lot est `player_game.last_batch_at`. La
décision ne change pas.

**Corrigé le** 29 décembre 2026 (#227) : `capture_event` porte un troisième index,
`capture_event_player_seq`, qui donne la dernière capture d'un joueur. « Les quatre tables » suit. La
décision ne change pas.

**Corrigé le** 31 décembre 2026 (PR #284) : `position_batch` porte un second index,
`position_batch_player_accepted_until`, qui donne les derniers lots d'un joueur sans relire les 72 h
qu'il garde. « Les quatre tables » et « Conséquences » suivent. La décision ne change pas.

## Contexte

L'étude 04 arrête quatre tables : `capture_event`, en ajout seul et séquencée, chaque lot s'appliquant
sous un verrou par partie ; `game_event`, qui porte le curseur du flux SSE ; un verrou de vol par
couple voleur-victime ; `position_batch`, une ligne par lot. À `ends_at`, le `worker` rejoue
`capture_event` dans l'ordre de séquence, compare au décompte des propriétaires et fige l'instantané
(étude 04 §2). Plafond : 500 000 captures par partie. Le cadrage §13.6 calcule H3 dans le backend et le
stocke en `BIGINT`, sans extension. La seule table existante est `domain_event`, indexée par UUID.

**Fait vérifié le 4 décembre 2026 : PostgreSQL managé de Scaleway n'offre pas de restauration à un
instant donné.** Sa documentation ne décrit que des sauvegardes automatiques : une par jour, gardées
7 jours par défaut, à une fréquence réglable en heures. Ce sont des snapshots pour un volume Block
Storage. Neon offre la restauration à un instant donné : 6 h au palier gratuit, jusqu'à 7 jours en
Launch, 30 jours en Scale. **Hetzner n'a pas de PostgreSQL managé**, pas même en bêta, d'après ses
pages Cloud et son journal des nouveautés au 1er décembre 2026.

## Options pour la base

1. **PostgreSQL sur la VM Hetzner**, en conteneur, archivé sur une Storage Box de Hetzner.
2. **PostgreSQL managé de Scaleway, DB-DEV-S**, sur réseau privé, avec une sauvegarde horaire et sans
   restauration à un instant donné.
3. **Neon** (Launch, Francfort) : restauration à un instant donné et branches. Mais un point d'entrée
   public, une société américaine, et `LISTEN` qui exige de couper la mise en veille, soit environ
   20 € TTC par mois.

Les arguments présentés au mainteneur le 4 décembre :
- **sur la VM** : la base n'est exposée nulle part, reste chez un seul fournisseur européen,
  `LISTEN/NOTIFY` y est sans contrainte, et elle coûte environ 11 € de moins par mois ;
- **Neon** : aucune exploitation, et la restauration comme les branches sont fournies.

## Décision

1. **[V, tranché par le mainteneur le 4 décembre 2026] Option 1.** PostgreSQL 17, comme le compose
   local et la CI, en conteneur `postgres` sur le réseau Docker interne, sans port publié.
2. **[T] Restauration à un instant donné par WAL-G**, vers une Storage Box Hetzner BX11 (1 To,
   accès SFTP), en Allemagne, par le stockage SSH de WAL-G (`WALG_SSH_PREFIX`). Elle coûte 3,20 € HT
   par mois, contre un minimum de 6,49 € pour l'Object Storage : c'est le palier le moins cher,
   demandé par le mainteneur. Le réglage :
   - `postgres` est l'image officielle `postgres:17`, plus le binaire WAL-G épinglé par sa somme de
     contrôle ;
   - `archive_mode = on`, `archive_command = 'wal-g wal-push %p'`, `archive_timeout = 60` : on perd
     au plus une minute environ ;
   - `pg-backup`, même image et même volume, fait chaque jour un `wal-g backup-push`, puis un
     `wal-g delete retain FULL 7 --confirm`. On peut ainsi restaurer à la minute sur 7 jours ;
   - archives chiffrées côté client (chiffrement intégré de WAL-G) ; la clé vit dans le `.env` du
     serveur et dans KeePass, jamais dans le dépôt ;
   - **les instantanés automatiques de la Storage Box** (10 inclus), en seconde couche contre la
     suppression des archives. La sauvegarde de la VM par Hetzner (20 % du prix du serveur) n'est pas
     prise : la VM se reconstruit par le script d'amorçage, et la base par WAL-G ;
   - **une alerte Sentry** si l'archivage échoue (`pg_stat_archiver`, lu chaque heure par le
     `worker`) ou si la dernière sauvegarde de base a plus de 26 h. Le moyen du second contrôle se
     choisit à l'implémentation.
3. **[T] Le verrou par partie est un verrou de ligne** : `SELECT … FROM game WHERE id = $1 FOR UPDATE`
   ouvre toute transaction qui écrit dans le journal d'une partie (lot, départ, neutralisation, fin).
   Pas de verrou consultatif : il n'y a pas d'UUID à réduire en entier, il fonctionne à travers
   n'importe quel pooler, et il sérialise la fin de partie avec les lots.
4. **[T] Une seule séquence, `journal_seq`, numérote `capture_event` et `game_event`.** Le curseur du
   flux est une position dans le journal entier. Le verrou du point 3 étant pris avant `nextval`, la
   séquence d'une partie est attribuée dans l'ordre des validations : un lecteur au curseur N ne voit
   jamais N + 2 avant N + 1, sans table d'outbox. Un test le garde : deux écrivains concurrents, et un
   lecteur qui n'observe aucun trou.

### Les quatre tables

```sql
CREATE SEQUENCE journal_seq AS bigint;

-- Ajout seul : un déclencheur refuse UPDATE, DELETE et TRUNCATE, au propriétaire aussi.
CREATE TABLE capture_event (
    seq                   bigint      PRIMARY KEY DEFAULT nextval('journal_seq'),
    game_id               uuid        NOT NULL REFERENCES game (id),
    cell                  bigint      NOT NULL CHECK (cell > 0),        -- H3 rés. 10 (§13.6)
    player_game_id        uuid        NOT NULL REFERENCES player_game (id),
    victim_player_game_id uuid                 REFERENCES player_game (id), -- NULL : tuile neutre
    captured_at           timestamptz NOT NULL,                         -- t + d (étude 04 §2)
    batch_id              uuid        NOT NULL, -- sans clé étrangère : le lot est purgé à 72 h
    CHECK (victim_player_game_id <> player_game_id)
);
CREATE INDEX capture_event_game_cell_seq ON capture_event (game_id, cell, seq DESC); -- rejeu
CREATE INDEX capture_event_game_seq      ON capture_event (game_id, seq);           -- flux
CREATE INDEX capture_event_player_seq    ON capture_event (player_game_id, seq DESC); -- dernière capture

CREATE TABLE game_event (
    seq        bigint      PRIMARY KEY DEFAULT nextval('journal_seq'),
    game_id    uuid        NOT NULL REFERENCES game (id),
    type       text        NOT NULL CHECK (type IN ('player_joined', 'player_left',
                           'tiles_neutralized', 'game_ending', 'game_ended')),
    payload    jsonb       NOT NULL DEFAULT '{}',
    created_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX game_event_game_seq ON game_event (game_id, seq);

-- Une ligne par couple voleur-victime ; le verrou court jusqu'à last_steal_at
-- + game.steal_cooldown_seconds.
CREATE TABLE steal_lock (
    thief_player_game_id  uuid        NOT NULL REFERENCES player_game (id),
    victim_player_game_id uuid        NOT NULL REFERENCES player_game (id),
    last_steal_at         timestamptz NOT NULL,
    PRIMARY KEY (thief_player_game_id, victim_player_game_id),
    CHECK (thief_player_game_id <> victim_player_game_id)
);

-- Une ligne par lot, purgée à 72 h (§12.3). La clé rend le lot idempotent.
CREATE TABLE position_batch (
    player_game_id uuid        NOT NULL REFERENCES player_game (id),
    id             uuid        NOT NULL,                 -- choisi par :capture
    sent_at        timestamptz NOT NULL,
    received_at    timestamptz NOT NULL,                 -- l'horloge de l'api, qui date les points
    accepted_until timestamptz,                          -- dernière position acceptée ; NULL : aucune
    points         jsonb       NOT NULL CHECK (jsonb_array_length(points) BETWEEN 1 AND 300),
    outcome        jsonb       NOT NULL,                 -- réponse rendue, renvoyée telle quelle
    PRIMARY KEY (player_game_id, id)
);
CREATE INDEX position_batch_received_at ON position_batch (received_at);
CREATE INDEX position_batch_player_accepted_until
    ON position_batch (player_game_id, accepted_until);  -- la vitesse, d'un lot au suivant
```

Ces tables s'appuient sur des **tables voisines**, que le chantier 9 détaillera :
- `game` : `status` parmi `active`, `ended_by_timer`, `abandoned` (§4.5) ; `ends_at` ;
  `steal_cooldown_seconds`, qui vaut 180 ou 300, figée à la création ; `capture_count`, avec `CHECK (capture_count <= 500000)` ;
- `player_game` : `status` parmi `active` et `left` (§4.4) ; `account_id`, effacé à la suppression du
  compte, sans que la ligne disparaisse ;
- `tile` (`game_id`, `cell`, ses deux cellules parentes, `owner_player_game_id`, `seq`) : la
  projection courante que lit la règle, mise à jour sous le même verrou ;
- `game_result` : l'instantané.

La limite de 64 Kio par lot et les bornes d'horodatage se contrôlent à l'entrée (Pydantic), pas en
base.

### Le rejeu du classement

Le propriétaire d'une cellule est l'auteur de sa dernière capture. Si cet auteur est parti, la cellule
est neutre (§4.4), et le joueur parti sort du classement. Une égalité donne le même rang (étude 02,
décision 6).

```sql
WITH owner AS (
    SELECT DISTINCT ON (cell) cell, player_game_id
    FROM capture_event
    WHERE game_id = $1
    ORDER BY cell, seq DESC                    -- servi par capture_event_game_cell_seq
)
SELECT pg.id                                     AS player_game_id,
       count(o.cell)                             AS tiles,
       100 * count(o.cell)                       AS score,
       rank() OVER (ORDER BY count(o.cell) DESC) AS rank
FROM player_game AS pg
LEFT JOIN owner AS o ON o.player_game_id = pg.id
WHERE pg.game_id = $1 AND pg.status = 'active'
GROUP BY pg.id
ORDER BY rank, pg.id;
```

**La fin de partie tient en une seule transaction**, ouverte par le verrou du point 3 :
`UPDATE game SET status = 'ended_by_timer' WHERE id = $1 AND status = 'active' AND ends_at <= now()`.
Si aucune ligne n'est touchée, la fin est déjà faite et il ne se passe rien. Sinon, la transaction
rejoue, compare au décompte de `tile` pour les joueurs actifs (une divergence part dans Sentry), écrit
`game_result` et le `game_event` `game_ended`, puis fait un `NOTIFY`. Une relance ne produit aucun
effet double.

## Conséquences

- `domain_event`, avec son UUID, est remplacée par `game_event`. Rien n'étant déployé, la migration
  initiale se réécrit au lieu de s'empiler.
- La limite de 30 lots par minute vit en mémoire (ADR 01), sans lire `position_batch` : son index
  par joueur ne sert qu'à la mesure de la vitesse. L'heure du dernier lot d'un joueur (étude 04 §5)
  se garde dans une colonne de `player_game`.
- Le rejeu d'environ 100 000 lignes devrait prendre moins d'une seconde, par un parcours d'index. C'est
  une estimation, à mesurer au test de charge (§13.11).
- **La base devient la charge du mainteneur.**
  - Environ une journée de mise en place, estimée et non mesurée.
  - Les correctifs mineurs arrivent par Dependabot, qui suit déjà les images de `infra/`.
  - Les montées de version majeures passent par `pg_upgrade` ou par un vidage suivi d'une
    restauration.
  - Avant le premier testeur, un exercice : restaurer à une heure donnée dans un conteneur neuf, puis
    comparer les comptes (#48).
- **Le piège évité par le §13.6** (pas d'extension `h3-pg` sur une base managée) n'existe plus, mais
  le calcul de H3 dans le backend est gardé : il est portable et déjà décidé.
- **Répéter une migration** : `wal-g backup-fetch` de la dernière sauvegarde dans un conteneur
  temporaire, puis la migration, puis la suppression du conteneur. C'est ce qui remplace la
  préproduction (ADR 04).

## Sources

- WAL-G : https://github.com/wal-g/wal-g/blob/master/docs/PostgreSQL.md (`wal-push`, `wal-fetch`,
  `delete retain FULL`), lu par context7 le 4 décembre 2026.
- WAL-G, stockage SSH : https://github.com/wal-g/wal-g/blob/master/docs/STORAGES.md (`WALG_SSH_PREFIX`,
  `SSH_PRIVATE_KEY_PATH`), lu par context7 le 5 décembre 2026.
- Hetzner : https://www.hetzner.com/storage/storage-box/ (BX11 : 1 To, 3,20 € HT par mois ; SFTP ;
  Allemagne ou Finlande ; 10 instantanés), lue en direct le 5 décembre 2026 ;
  https://www.hetzner.com/storage/object-storage (minimum de 6,49 € par mois) ;
  https://docs.hetzner.cloud/whats-new (consultés le 4 décembre 2026).
- Scaleway, dépôt `scaleway/docs-content` (dernier commit du 4 décembre 2026) :
  `pages/managed-databases-for-postgresql-and-mysql/how-to/manage-backups.mdx` (« 1 backup per day
  kept for 7 days ») et `how-to/manage-snapshots.mdx`. Recherche de « point-in-time », de « PITR » et
  de « WAL » dans les pages des bases managées : aucune mention de restauration à un instant donné.
  SDK Go officiel, `scaleway/scaleway-sdk-go`, `api/rdb/v1/rdb_sdk.go` : la fréquence de sauvegarde
  est exprimée « in hours ». Tout consulté le 4 décembre 2026.
- Neon : https://neon.com/docs/postgres/backup-restore/history-window ;
  https://neon.com/docs/introduction/branch-restore ; https://neon.com/docs/introduction/plans
  (consultés le 4 décembre 2026).
- `documents/reference/01-cadrage.md` §4.4, §4.5, §12.3, §13.6 ; `livrables/02-game-design.md`,
  décisions 2 et 6.
