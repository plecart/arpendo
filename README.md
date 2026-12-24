# Arpendo

<img src="documents/assets/logo-arpendo.svg" alt="Arpendo, prends du terrain" width="360">

Le code source d'Arpendo, un jeu mobile Android de conquête territoriale en géolocalisation réelle :
la carte du monde est couverte d'hexagones, et marcher sur l'un d'eux le fait passer à sa couleur.

Le jeu est en phase de conception. Presque rien n'est codé et rien n'est en ligne : ce dépôt
contient surtout les décisions écrites et la pipeline qui sert à construire le reste.

| La carte, en mode clair | La carte, en mode sombre |
|---|---|
| ![Maquette de la carte en mode clair](documents/maquettes/claude-design-v2/carte-jeu.svg) | ![Maquette de la carte en mode sombre](documents/maquettes/claude-design-v2/carte-jeu-sombre.svg) |

*Maquettes de la carte, au format téléphone. Le rendu final se dessine dans le client Unity.*

## Le jeu

- **Une partie, un code.** Un joueur crée une partie de 30 minutes à un mois et invite d'autres
  joueurs avec un code de six caractères. Une partie compte dix joueurs au plus.
- **Marcher, c'est capturer.** Le monde est découpé en tuiles hexagonales H3 d'environ 130 m.
  Marcher sur une tuile la fait passer à sa couleur et rapporte 100 points. La capture continue
  app fermée.
- **Le vol.** Une tuile prise par un autre se reprend en marchant dessus, que son propriétaire soit
  là ou non. Un verrou de vol, par victime, limite la cadence : 3 minutes pour les parties de 4 h
  au plus, 5 minutes au-delà.
- **Un score vivant.** Il vaut 100 points par tuile possédée à l'instant T, donc il baisse quand on
  se fait voler, y compris en dormant. Au bout du temps choisi, le classement se fait au score.
- **Pas de voiture.** Au-delà de 25 km/h, mesurés sur 30 secondes, les positions sont reçues mais
  ne capturent rien. La marche, la course et le vélo ordinaire passent ; la voiture, le bus et le
  train non.

Android d'abord, à partir d'Android 8.0, iOS dans un second temps ; français seul au MVP. Les règles
sont dans le [cadrage](documents/reference/01-cadrage.md) (§4), l'interface dans la
[spécification UX](documents/reference/02-specification-ux.md) et l'apparence, la direction
« Relevé », dans l'[identité visuelle](documents/reference/03-identite-visuelle.md).

## Où en est le projet

Le code est un socle : le joueur se connecte et la carte s'ouvre, mais il n'y a encore aucune
partie, et rien n'est déployé.

- **Fait** : le cadrage, la spécification d'interface, l'identité visuelle et le chiffrage, amendés
  sur la refonte de décembre 2026, close le 13 ; vingt et un ADR acceptés, dont neuf sous une
  réserve levée le 13 décembre ; quatre études et deux essais sur émulateur. Côté code, un socle
  d'API (FastAPI, `/health` et `/version`, journal d'événements, worker réduit à son battement,
  CI), et le projet Unity amorcé le 13 décembre : SDK Mapbox par URL git, assemblies, plugin
  Kotlin et job CI `client`. Le domaine C# a repris le 15 décembre les règles du socle Flutter,
  retiré depuis. La vague 1 a ajouté les prototypes du client SSE et de la saisie de texte en UI
  Toolkit, essayés sur téléphone, et l'authentification Google ; la vague 2, le démarrage de l'app
  jusqu'à une session ouverte et le jeton Mapbox temporaire.
- **En cours** : la suite de la vague 2 — le déploiement par la CI (#47) et le choix du pseudo à la
  première connexion (#189).
- **Plus tard** : le client de jeu sur ces prototypes, les parties et le premier déploiement.
  Le MVP est fini quand deux parties se terminent au timer, sur des téléphones installés depuis la
  piste de test interne, dont un Xiaomi et un Samsung. Viennent ensuite iOS, les notifications push
  et le flux d'activité complet.

Le découpage vit dans les [issues](https://github.com/plecart/arpendo/issues) et le registre de la
refonte, [`documents/refonte/00-plan.md`](documents/refonte/00-plan.md).

## Architecture

Retenue par les ADR, pas encore construite.

```mermaid
flowchart LR
    subgraph T [Téléphone Android]
        U[Client Unity<br/>C# · SDK Mapbox]
        K[Plugin Kotlin<br/>processus de capture]
        U <-->|relais IPC| K
    end
    subgraph V [VM Hetzner · Docker Compose]
        C[Caddy] --> A[API FastAPI]
        A --> P[(PostgreSQL 17)]
        W[Worker] --> P
        B[WAL-G] --> P
    end
    M[Mapbox<br/>tuiles] --> U
    A -.->|jeton Mapbox| U
    U -->|REST · SSE| C
    K -->|lots de positions| C
    B --> S[(Storage Box)]
```

- **Un client Unity et un plugin Kotlin.** La logique du jeu vit dans une assembly C# sans moteur,
  testée par `dotnet test`. Le plugin tourne dans son propre processus, capture les positions app
  fermée et est le seul à les envoyer, par lots.
- **Le serveur fait foi.** Il applique les règles et écrit un journal d'événements : le flux SSE
  reprend par `Last-Event-ID`, et le classement se recalcule depuis ce journal.
- **Un seul serveur.** `caddy` est seul exposé, PostgreSQL n'a aucun port publié et WAL-G l'archive
  sur une Storage Box.
- **La carte vient de Mapbox.** L'API émet des jetons temporaires d'une heure, donc aucun jeton
  Mapbox ne part dans l'APK. Le SDK pour Unity est propriétaire : il reste hors du dépôt.

## Stack

| Couche | Technologies | État |
|---|---|---|
| Client | Unity 6.3 LTS, URP, C#, UI Toolkit, SDK Mapbox pour Unity 3.2.0, plugin Kotlin | décidé |
| API | Python 3.13, FastAPI, SQLAlchemy asynchrone, Alembic | socle codé |
| Données | PostgreSQL 17, H3 en `BIGINT`, WAL-G | décidé, une migration écrite (le journal), à réécrire |
| Infra | VM Hetzner à Nuremberg, Docker Compose, Caddy | décidé, compose et Caddyfile écrits, rien de déployé |
| Comptes et suivi | Connexion Google vérifiée par le serveur, Sentry | décidé, Sentry côté API codé |
| Outillage | uv, just, ruff, mypy, pytest, GitHub Actions, Trivy, Dependabot | en place |

## Qualité

- **Tests** : pytest contre un vrai PostgreSQL, pas des doubles, avec un seuil de couverture de
  85 % sur l'API. Le domaine du client est testé par `dotnet test`, sans Unity.
- **Analyse statique** : ruff, et mypy en mode strict sur le code et les tests de l'API.
- **CI à chaque PR prête** : lint, format, typecheck et tests. L'image de l'API est construite et
  scannée par Trivy, qui rougit sur une vulnérabilité critique corrigeable ; le compose de
  production et le Caddyfile sont validés. Le job `client` teste le domaine par `dotnet test` et le
  plugin par ses tests JVM, passe le lint et le format du client, et garde les paires `.meta` et la
  taille des fichiers ; il n'a ni Unity ni le SDK Mapbox, et le reste du client se vérifie au poste
  par `just test-unity`.
- **Dépendances** : suivies par Dependabot, images du Dockerfile et des compose épinglées par
  empreinte.

## Les décisions

Le [cadrage](documents/reference/01-cadrage.md) rassemble le produit, les règles et l'exploitation.
Chaque choix technique de la refonte a son ADR dans [`documents/adr/`](documents/adr/LISEZMOI.md),
qui explique aussi « accepté sous réserve ». La refonte de décembre 2026 est dans
[`documents/refonte/`](documents/refonte/LISEZMOI.md) : son registre, les [études](documents/refonte/etudes/)
01 à 04, options écartées comprises, et les deux essais sur émulateur.

## Une pipeline de développement par agents IA

Ce projet est développé avec une pipeline pilotée par des agents
([Claude Code](https://claude.com/claude-code)) : des issues triées par une machine à états, un
cycle de PR en TDD, des relectures à contexte vierge, des rôles d'agents choisis selon ce qu'ils
ont le droit de décider, et un humain qui garde les décisions de produit et le merge.

- [`CLAUDE.md`](CLAUDE.md) et [`CONTRIBUTING.md`](CONTRIBUTING.md) décrivent le fonctionnement ;
- [`.claude/skills/`](.claude/skills/) contient les skills de la pipeline ;
- [`.claude/agents/`](.claude/agents/) définit les rôles ;
- [`.claude/rules/`](.claude/rules/) porte les règles toujours actives.

L'historique des issues et des PR montre la pipeline au travail. Faire tourner l'API en local :
[`api/README.md`](api/README.md).

## Licence

Code, contenu et visuels : tous droits réservés. Le dépôt est public pour être lu, pas pour être
réutilisé.

Les skills de tiers copiés dans `.claude/skills/` restent sous leur propre licence ;
[`skills-lock.json`](skills-lock.json) donne l'origine de dix-huit d'entre eux.
