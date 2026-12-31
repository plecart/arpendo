# ADR backend-07 — Ce qui survit du code et de l'infra, et l'effet sur les issues

**Statut : Accepté** le 7 décembre 2026 · proposé le 4 décembre 2026 · chantier 4 bis · voie T. Les issues ne sont pas modifiées ici :
le chantier 9 les amende, par `/contradiction` et `repercussions`.

**Corrigé le** 31 décembre 2026 : le renvoi sur les journaux vise l'ADR backend-14, qui remplace le
point 3 de la « Décision » de l'ADR backend-06. Le même jour, le montant de l'alerte de coût de
Hetzner, cité du cadrage §13.11, devient 30 € TTC sur le projet Arpendo (cadrage §18.26).

## Contexte

Le dépôt, relevé le 4 décembre 2026 : `api/` compte 2 148 lignes de source et 4 516 lignes de tests.
Il expose `/health` et `/version`, et porte un journal (`domain_event`), un bus et un limiteur sur
Valkey, un `worker` réduit à son battement, et une migration. `infra/` porte le compose local, le
compose de production durci et le Caddyfile, déjà réglé pour la SSE. La CI fait lint, typage, tests,
image et Trivy. Rien n'est déployé.

L'hébergement retenu est une VM Hetzner sous `docker compose`, avec PostgreSQL sur la VM (ADR 01,
ADR 03).

## Ce qui survit

| Élément | H (retenue) | Si l'on avait pris B (fonctions) |
|---|---|---|
| `core/bus.py`, `core/valkey.py`, `tests/test_bus.py` | sortent | sortent |
| `core/rate_limit.py` et ses tests | table de dimensions gardée, magasin en mémoire | magasin en base |
| `core/journal.py`, migration `domain_event` | réécrits : `game_event`, séquence `BIGINT` (ADR 03) | idem |
| réglages, journaux, identifiant de requête, Sentry, santé, version, `resources`, `db/`, Alembic | gardés, sans Valkey | gardés |
| boucle du `worker` | gardée, plus le contrôle horaire de `pg_stat_archiver` (ADR 03) | devient des routes appelées par les Schedules |
| `api/Dockerfile`, `tests/test_images.py` | gardés | inutiles |
| `infra/docker-compose.yml` (poste) | gardé, sans Valkey | idem |
| `infra/compose.prod.yml`, `tests/test_compose_prod.py` | gardés : Valkey sort ; `postgres` (avec WAL-G) et `pg-backup` entrent, sans port publié | sortent |
| `infra/Caddyfile` | gardé, plus un site `arpendo.fr` en `file_server`, qui relaie aussi deux chemins de suppression vers l'`api` (ADR 06, ADR 10 ; amendé le 5 décembre 2026) | sort |
| `.github/workflows/ci.yml` | gardé ; l'image est en plus poussée sur `ghcr.io` depuis `main`, et un workflow `deploy` est ajouté sur tag (ADR 04) | job d'image retiré |

Avec H, environ 88 % de la source survit tel quel ou presque. On perd le bus (256 lignes) et le
magasin Valkey du limiteur. L'infra de production est gardée et complétée. Les étapes Flutter de la CI
tombent avec la décision Unity : elles ne relèvent pas de cet ADR.

## Effet sur les issues ouvertes

Ce tableau ne dit que l'effet de l'hébergement. Une issue reçoit aussi les retouches des autres ADR,
chacun dans sa portée.

| Issue | Effet |
|---|---|
| #37 alertes de coût, jeton Mapbox | Les critères Mapbox et Sentry sont inchangés. « Alerte globale Scaleway à 50 € puis 100 € HT » devient l'alerte de coût de Hetzner, à 30 € TTC sur le projet : un courriel, pas un plafond (ADR 05). « Aucune alerte sur la VM ni sur PostgreSQL » reste vrai |
| #39 versions, release, piste interne | Côté backend : le tag promeut l'image construite sur `main` (ADR 04). La publication de l'AAB par la CI et `pubspec.yaml` tombent avec l'étude 04, décision 7, et le client Unity : hors de cet ADR |
| #47 déploiement, préproduction, amorçage | **Gardée et retouchée.** La préproduction sort. Le pare-feu « 443 + 22 restreint » devient « 443, et 22 ouvert par la CI le temps d'un déploiement », par une règle du Cloud Firewall, ce qui rend `fail2ban` inutile. Le script d'amorçage vise une VM Hetzner et ajoute le conteneur `postgres` avec WAL-G, `pg-backup` et la Storage Box. Reste HITL : console Hetzner, ressources facturées |
| #48 restauration et snapshots | « PITR activé sur l'instance managée » devient : archivage WAL-G actif, rétention de 7 jours notée. L'exercice restaure à une heure donnée dans un conteneur neuf, chronométré, et documenté dans `infra/`. « Snapshot de la VM » sort : la VM se reconstruit par le script d'amorçage, et la reconstruction se joue une fois. L'exercice se joue avant le premier testeur |
| #49 rotation des secrets, matrice d'accès | La matrice cède la place au test « non-participant → 403 » par route (étude 04, décision 6). Entrent dans la rotation : le jeton d'API Hetzner de la CI, la clé SSH de déploiement, la clé SSH de la Storage Box, la clé de chiffrement WAL-G et le mot de passe PostgreSQL. Le mot de passe Valkey sort |
| #80 jeton Mapbox émis par l'`api` | **Retouchée** : le cache du `tk.` partagé passe de Valkey à la mémoire de l'`api` à processus unique (ADR 01) |
| #92 coordonnées dans les journaux | Inchangée : les journaux restent sur la VM (ADR 14) |

## Décision

**[T] Le code et l'infra sont gardés et allégés, pas réécrits.** Le premier lot du backend retire
Valkey, réécrit la migration initiale, puis ajoute `postgres` avec WAL-G et `pg-backup` au compose de
production. Les issues que le tableau ci-dessus retouche sont amendées par le chantier 9.

## Conséquences

- La VM porte maintenant la seule donnée irremplaçable. Le script d'amorçage de #47 et l'exercice de
  #48 deviennent les deux garde-fous de la base, et non plus du seul serveur.
- Les huit PR Dependabot et la PR #115, en attente jusqu'aux ADR (registre), ne sont pas traitées ici.

## Sources

- Comptes de lignes : `wc -l` sur `api/src` et `api/tests`, 4 décembre 2026. Corps des issues lu par
  `gh issue view` le même jour.
- ADR backend 01 à 06 ; `livrables/04-architecture-mvp.md`.
