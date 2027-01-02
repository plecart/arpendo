# Arpendo

<img src="documents/assets/logo-arpendo.svg" alt="Arpendo, prends du terrain" width="360">

Arpendo est un jeu mobile Android de conquête de territoire à pied. La carte du monde est couverte
d'hexagones, et marcher sur l'un d'eux le fait passer à sa couleur. Ce dépôt contient son
application, son serveur et les décisions écrites qui les cadrent.

| La carte en partie, de jour | La carte en partie, de nuit |
|---|---|
| <img src="documents/assets/capture-carte-jour.webp" alt="L'écran Jeu de jour, place de la République à Paris : immeubles et rues à la couleur des joueurs, le personnage bleu au centre" width="360"> | <img src="documents/assets/capture-carte-nuit.webp" alt="Le même écran Jeu de nuit, sur fond sombre" width="360"> |

*L'application en développement, place de la République à Paris. Le territoire affiché est une
démonstration et le score est vide : la carte n'est pas encore reliée aux tuiles du serveur. Carte
[© Mapbox](https://www.mapbox.com/about/maps/),
[© OpenStreetMap](https://www.openstreetmap.org/about/),
[Improve this map](https://www.mapbox.com/map-feedback/).*

## Le jeu

- **Une partie, un code.** Un joueur crée une partie de 30 minutes à un mois et invite les autres
  avec un code de six caractères. Une partie compte dix joueurs au plus.
- **Marcher, c'est capturer.** Le monde est découpé en tuiles hexagonales H3 d'environ 130 m de
  large. Marcher sur une tuile la fait passer à sa couleur, même app fermée, et chaque tuile possédée
  vaut 100 points.
- **Le vol.** Une tuile prise par un autre se reprend en marchant dessus, que son propriétaire soit
  là ou non. Un verrou de vol empêche de s'acharner sur la même victime : un vol toutes les
  3 minutes dans les parties de 4 h au plus, toutes les 5 minutes au-delà.
- **Un score vivant.** Il compte les tuiles possédées à l'instant T, donc il baisse quand on se fait
  voler, y compris en dormant. Au bout du temps choisi, le plus haut score gagne.
- **Pas de voiture.** Au-delà de 25 km/h, mesurés sur 30 secondes, les positions ne capturent rien.
  La marche, la course et le vélo ordinaire passent ; la voiture, le bus et le train non.

| L'Accueil, de jour | L'Accueil, de nuit |
|---|---|
| <img src="documents/assets/capture-accueil-jour.webp" alt="L'Accueil de jour : un champ pour rejoindre une partie par son code, un curseur de durée pour en créer une" width="240"> | <img src="documents/assets/capture-accueil-nuit.webp" alt="Le même Accueil de nuit" width="240"> |

L'application vise Android 8.0 et plus, en français. iOS viendra dans un second temps. Les règles sont
dans le [cadrage](documents/reference/01-cadrage.md) (§4), l'interface dans la
[spécification UX](documents/reference/02-specification-ux.md) et l'apparence dans
l'[identité visuelle](documents/reference/03-identite-visuelle.md).

## Où en est le projet

Le jeu n'est pas encore jouable et l'application n'est pas encore distribuée.

- **Le serveur est en ligne** depuis le 31 décembre 2026. Il sait créer une partie et la faire
  rejoindre, attribuer les tuiles, appliquer les vols, compter les scores, pousser les changements en
  direct et clore la partie à l'heure.
- **L'application** va de la connexion Google à la carte : pseudo, création d'une partie ou entrée
  par son code, couleur, écran Jeu, réglages du compte.
- **Il reste à les relier sur le terrain** : capturer les tuiles en marchant, app ouverte ou
  fermée, afficher celles du serveur et le score, puis ajouter la feuille de la partie, le départ
  définitif et le tableau des scores. La publication sur la piste de test interne de Google Play vient
  après.

Le travail restant est dans les [issues](https://github.com/plecart/arpendo/issues), et chaque version
a sa page dans les [releases](https://github.com/plecart/arpendo/releases).

## Architecture

Les flèches en pointillé restent à brancher dans l'application.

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
    A -->|jeton Mapbox| U
    U -->|REST| C
    K -->|session| C
    C -.->|changements en direct, SSE| U
    K -.->|lots de positions| C
    B --> S[(Storage Box)]
```

- **Un client Unity et un plugin Kotlin.** La logique du jeu vit dans une assembly C# sans moteur,
  testée par `dotnet test`. Le plugin tourne dans son propre processus et garde la session du joueur.
  C'est lui qui relèvera les positions app fermée et les enverra par lots.
- **Le serveur fait foi.** Il applique les règles et écrit un journal d'événements : le flux SSE
  reprend par `Last-Event-ID`, et le classement se recalcule depuis ce journal.
- **Un seul serveur.** `caddy` est seul exposé, PostgreSQL n'a aucun port publié et WAL-G l'archive
  sur une Storage Box.
- **La carte vient de Mapbox.** L'API émet des jetons temporaires d'une heure, donc aucun jeton
  Mapbox ne part dans l'APK. Le SDK pour Unity est propriétaire : il reste hors du dépôt.

## Stack

| Couche | Technologies | État |
|---|---|---|
| Client | Unity 6.3 LTS, URP, C#, UI Toolkit, SDK Mapbox pour Unity 3.2.0, plugin Kotlin | en développement |
| API | Python 3.13, FastAPI, SQLAlchemy asynchrone, Alembic | en production |
| Données | PostgreSQL 17, tuiles H3 en `BIGINT`, sauvegardes par WAL-G | en production |
| Infra | VM Hetzner à Helsinki, Docker Compose, Caddy | en production |
| Comptes et suivi | Connexion Google vérifiée par le serveur, Sentry | connexion en place ; Sentry côté API seulement |
| Outillage | uv, just, ruff, mypy, pytest, GitHub Actions, Trivy, Dependabot | en place |

## Qualité

- **Tests** : pytest contre un vrai PostgreSQL, pas des doubles, avec un seuil de couverture de
  85 % sur l'API. Le domaine du client est testé par `dotnet test`, sans Unity.
- **Analyse statique** : ruff, et mypy en mode strict sur le code et les tests de l'API.
- **CI à chaque PR prête** : lint, format, typecheck et tests. Les images de l'API et de PostgreSQL
  sont construites et scannées par Trivy, qui rougit sur une vulnérabilité critique corrigeable ; le
  compose de production et le Caddyfile sont validés. Le job `client` teste le domaine par
  `dotnet test` et le plugin par ses tests JVM. Il n'a ni Unity ni le SDK Mapbox : le reste du client
  se vérifie au poste par `just test-unity`.
- **Mise en production** : un tag `vX.Y.Z` déploie les images déjà construites par la CI, puis
  vérifie que le serveur répond dans cette version.
- **Dépendances** : suivies par Dependabot, images du Dockerfile et des compose épinglées par
  empreinte.

## Les décisions

Le [cadrage](documents/reference/01-cadrage.md) rassemble le produit, les règles et l'exploitation.
Les choix techniques structurants ont leur ADR dans [`documents/adr/`](documents/adr/LISEZMOI.md).
Le passage à Unity et au serveur actuel, en décembre 2026, est raconté dans
[`documents/refonte/`](documents/refonte/LISEZMOI.md), options écartées et comptes rendus d'essais
compris.

## Une pipeline de développement par agents IA

Ce projet est développé avec une pipeline pilotée par des agents
([Claude Code](https://claude.com/claude-code)) : des issues triées par une machine à états, un
cycle de PR en TDD, des relectures à contexte vierge, des rôles d'agents choisis selon ce qu'ils
ont le droit de décider, et un humain qui garde les décisions de produit et le merge.

- [`CLAUDE.md`](CLAUDE.md) et [`CONTRIBUTING.md`](CONTRIBUTING.md) décrivent le fonctionnement ;
- [`.claude/skills/`](.claude/skills/) contient les skills de la pipeline ;
- [`.claude/agents/`](.claude/agents/) définit les rôles ;
- [`.claude/rules/`](.claude/rules/) porte les règles toujours actives.

L'historique des issues et des PR montre la pipeline au travail.

## Faire tourner le projet

Chaque partie a son mode d'emploi : [`api/README.md`](api/README.md) pour le serveur en local,
[`client/README.md`](client/README.md) pour l'application et
[`infra/README.md`](infra/README.md) pour la production.

## Licence

Code, contenu et visuels : tous droits réservés. Le dépôt est public pour être lu, pas pour être
réutilisé. La carte visible dans les captures reste © Mapbox et © OpenStreetMap, sous leurs propres
conditions.

Les skills de tiers copiés dans `.claude/skills/` restent sous leur propre licence ;
[`skills-lock.json`](skills-lock.json) donne l'origine de douze d'entre eux.
