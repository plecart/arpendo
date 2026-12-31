# ADR backend-04 — Environnements et chaîne de livraison de l'API

**Statut : Accepté, origine du tag au point 2 de la « Décision » remplacée par l'ADR backend-15** le
31 décembre 2026 ; accepté le 7 décembre 2026 · proposé le 4 décembre 2026 · chantier 4 bis · voie T.

**Corrigé le** 22 décembre 2026 : « Conséquences » suit le cadrage §13.10 amendé (§18.18) — hors
déploiement, le porteur s'ouvre le 22 à sa seule IP le temps d'une intervention. La décision ne
change pas.

## Contexte

La préproduction sort du MVP (étude 04 §4). Le cadrage veut des migrations jouées une fois, jamais au
démarrage (§13.9, règle 3), sur une base sans IP publique, et une API compatible avec la version
précédente (§13.11). Il décrit ce déploiement : « SSH → `compose pull` → migration en conteneur
éphémère → `compose up -d` » (§14.1, issue #47). L'étude 04 a relevé que les runners de GitHub n'ont
pas d'IP fixe à autoriser sur le port 22 (§13.10). Sur Spell Army, la branche principale est la
préproduction, et un tag promeut en production.

L'hébergement retenu est une VM Hetzner sous `docker compose`, avec PostgreSQL sur la VM (ADR 01 et
ADR 03). La CI actuelle fait le lint, le typage et les tests sur un PostgreSQL 17 jetable, migrations
comprises, puis construit et scanne l'image (Trivy). Elle ne pousse rien et ne déploie rien.

## Options

- **Déployer depuis la CI, par SSH, en ouvrant le port 22 à l'IP du runner le temps du déploiement**,
  par l'API du Cloud Firewall de Hetzner, puis en le refermant.
- **Déployer depuis le poste du mainteneur** (`just deploy vX.Y.Z`), le port 22 ouvert à son IP.
- **Un agent sur la VM qui tire les images** (de type Watchtower). Écarté : il ne sait pas jouer la
  migration avant le redémarrage.

## Décision

**[T] Deux environnements, le poste et la production. Un tag `v*` promeut en production une image déjà
construite sur `main`, par la CI et par SSH, derrière un pare-feu ouvert le temps du déploiement.**

1. **Sur `main`**, la CI fait ce qu'elle fait déjà : lint, mypy, tests, migrations aller et retour,
   image et Trivy. Elle pousse en plus l'image dans le registre de GitHub (`ghcr.io`), étiquetée par
   l'empreinte du commit. Le dépôt est public, mais l'image ne contient aucun secret. Rien n'est
   déployé.
2. **Sur un tag `vX.Y.Z`**, créé par `release-please` (#39), le workflow `deploy` :
   1. réétiquette l'image, sans la reconstruire ;
   2. ajoute au Cloud Firewall une règle qui ouvre le 22 à l'IP du runner, avec un jeton d'API Hetzner
      limité au projet Arpendo ;
   3. se connecte par SSH (clé de déploiement dédiée) et lance `docker compose pull`, puis
      `docker compose run --rm api alembic upgrade head`, qui arrête tout s'il échoue, puis
      `docker compose up -d` ;
   4. vérifie que `/health` répond et que `/version` rend le tag ;
   5. **retire la règle du pare-feu dans tous les cas**, y compris après un échec. Le suivi de Sentry
      pendant 15 min reste manuel (étude 04 §4).
3. **Retour arrière** : relancer le workflow sur le tag précédent, sans migration descendante. Toute
   migration suit la forme « étendre, puis contracter », pour que la version N − 1 tourne sur le
   schéma N.
4. **Pour remplacer la préproduction** : la CI rejoue chaque migration sur une base vide, aller et
   retour. Une migration qui touche des données se répète d'abord sur la dernière sauvegarde, avec
   `wal-g backup-fetch` dans un conteneur temporaire de la VM, supprimé ensuite (ADR 03). La
   procédure s'écrit dans `infra/`.
5. **Secrets** : ils vivent dans le `.env` du serveur, en `root 600`. La CI ne détient que trois
   choses : la clé SSH de déploiement, le jeton Hetzner du projet, et l'hôte.

**Le modèle de Spell Army s'applique à moitié** : le tag promeut, mais `main` ne déploie aucune
préproduction tant que celle-ci est hors du MVP. Le jour où elle revient, c'est un second projet
compose sur la même VM, avec une seconde base dans la même instance PostgreSQL.

## Conséquences

- **Le déploiement du cadrage (§13.9 règle 3, §14.1) redevient exact mot pour mot.** La contradiction
  relevée par l'étude 04 sur le port 22 (§13.10) est levée : le port n'est ouvert qu'au runner le
  temps d'un déploiement, et au porteur, à sa seule IP, le temps d'une intervention (cadrage
  §13.10), si bien que `fail2ban` devient inutile.
- Une image construite une fois est celle qui part en production : on ne reconstruit pas au tag.
- Sans préproduction, le premier joueur voit chaque version. La piste interne (100 testeurs au plus)
  et la compatibilité ascendante bornent ce risque au MVP.
- Le libellé exact de la commande `hcloud` qui ajoute la règle n'a pas été relevé : la doc dit
  seulement que les règles se gèrent par l'API REST et la CLI. Il se fixe à l'implémentation (#47).

## Sources (consultées le 4 décembre 2026)

- Hetzner : https://docs.hetzner.com/cloud/firewalls/overview (gratuit, règles modifiables par l'API
  et la CLI).
- `documents/reference/01-cadrage.md` §13.9, §13.10, §13.11, §14.1 ; `.github/workflows/ci.yml` ;
  ADR backend 01 et 03.
