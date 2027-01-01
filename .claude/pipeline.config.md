# Configuration pipeline

## Dépôt GitHub
- repo : `plecart/arpendo`
- branche trunk : `main`

## Sources de vérité
Ordre de normativité : **en cas de contradiction, le rang le plus haut l'emporte**. Lu par le skill
`contradiction` et par la règle `.claude/rules/decisions-vs-doc.md`.

| Rang | Fichier | Portée | Où s'inscrit un amendement |
|---|---|---|---|
| 1 | `documents/reference/01-cadrage.md` | produit, règles du jeu, étude technique, exploitation — **toutes sections closes** | le § concerné, **plus** une ligne dans le journal des changements (§18) — le §18 consigne les décisions **remplacées** : un § *ajouté* s'en passe, il est visible par lui-même |
| 2 | `documents/reference/02-specification-ux.md` | l'interface des décisions du cadrage ; n'en rouvre aucune | le § concerné seul — le document **ne porte que l'état courant**, jamais d'historique |
| 3 | `documents/reference/03-identite-visuelle.md` | direction « Relevé », close. Ses valeurs sont **intégrées** dans la spec UX §1.2, §1.5, §1.6, §3.4.1, §4 | le § concerné **et** son § miroir dans la spec UX — sinon les deux divergent |
| 4 | `documents/adr/` — les ADR au statut « Accepté » (`documents/adr/LISEZMOI.md`) | décisions techniques : hébergement, base, backend, authentification, client, CI, livraison. Les § du cadrage qu'un ADR remplace y **renvoient** ; un ADR met en œuvre les rangs 1 à 3 et n'en rouvre aucune règle | pour une décision, un **nouvel ADR** qui remplace l'ancien, passé à « Remplacé par … » — ou certains de ses points, que son statut nomme —, et le renvoi du cadrage suit — un ADR accepté ne se réécrit pas sur le fond. Statut, renvois, citations d'un autre document et fait de mise en œuvre mesuré autrement sans changer la décision se corrigent en place, avec une ligne « Corrigé le … ». Un ADR se cite par le titre de sa section |
| 5 | `documents/reference/04-chiffrage.md` | coûts hors hébergement (Mapbox, Sentry, frais de compte) et alertes de budget ; le coût d'hébergement renvoie aux ADR `backend-05` et `backend-13` | le § concerné |
| 6 | issues GitHub ouvertes | découpage et planification, **dérivés** des rangs 1 à 5 | le corps de l'issue, jamais un commentaire — voir `repercussions` |

**Non normatif :** `documents/archive/` conserve le raisonnement et les options écartées. Rien ne
s'y décide ; on y **archive** le pourquoi d'un amendement. `documents/refonte/` garde la genèse
de la refonte de décembre 2026 (études, synthèses d'ADR, inventaire des contradictions).
`documents/setup/`, `documents/maquettes/` et `documents/audit-visuel/` — l'audit de décembre 2026 et le
dessin de référence qui en est sorti — sont des supports, pas des sources.

Toute référence croisée cite un **§ ou un titre de section**, jamais un numéro de ligne : une
position périme à la première édition du document.

## Stack
- langages : C# 9 (Unity), Kotlin (plugins Android), Python 3.13
- cible mobile : **Android 8.0 (API 26) minimum** (cadrage §1) — côté client Unity, `minSdk 26`
  posé par `Reglages.Appliquer()` et par le `build.gradle` de chaque `.androidlib` ; iOS en phase 2
- frameworks :
  - client : Unity 6.3 LTS, URP, UI Toolkit ; SDK Mapbox pour Unity 3.2.0, par son URL git
    (ADR `client-01`) ; Sentry pour Unity, qui entrera avec son branchement (PRD #4, story 13) ;
  - serveur : FastAPI + Pydantic ; Caddy, PostgreSQL, Docker Compose
- gestionnaire de paquets : UPM (Unity), Gradle (plugins Android), NuGet (tests du domaine
  seulement), `uv` (Python)
- runtime + version :
  - **Éditeur Unity 6000.3.30f1** — `client/ProjectSettings/ProjectVersion.txt`, installé par
    `unity install` avec le module Android ; les recettes trouvent l'éditeur par le Unity CLI.
  - **SDK .NET 10** — `client/dotnet/global.json` ; en CI, celui de l'image.
  - **Outils Android** — Gradle 9.3.1 (wrapper) et AGP 9.1.1 (`build.gradle.kts`) du harnais
    `client/android/`, JDK 17 : les versions d'Unity 6000.3.30f1 (ADR `client-06`, décision 4). Le
    JDK est celui de l'éditeur sur le poste, celui de l'image en CI.
  - **Python 3.13** — épinglée dans `api/.python-version` (`3.13`, mineure : `uv` installe le
    dernier patch, en local comme en CI ; le job CI ne déclare aucune version).

## Commandes du projet
Lues par `cycle-pr`, `execution-qa` et la génération de CI. `n/a` = étape absente du projet.
Toutes délèguent au `justfile` de la racine — **modifier une commande, c'est modifier le justfile**.
- install      : `just install`               # api ; sans `install-client`, qui demande Unity
- install client : `just install-client`      # import Unity en batch d'un clone ou d'un worktree, sans tests ; poste seul
- test         : `just test`                  # suite complète : api, `test-client`, `test-android`, pipeline ; api et pipeline en 4 processus chacune, `just processus=2 test` si la mémoire manque
- test ciblé api : `just test-one <chemin|motif>`     # une seule cible, pour la boucle TDD ; options de pytest après elle
- test client  : `just test-client`           # le domaine du client, `dotnet test` dans `client/dotnet/`
- test ciblé client : `just test-one-client <filtre>` # `dotnet test --filter`, pour la boucle TDD du domaine ; options de `dotnet test` après lui
- test android : `just test-android`          # tests JVM des `.androidlib`, `./gradlew test` du harnais `client/android/`
- test ciblé android : `just test-one-android <filtre>` # Gradle `--tests`, jokers permis, module par module (`:capture`, `:pont`) : un module sans test qui réponde est toléré, aucun dans les deux échoue
- test appareil : `just test-android-appareil [--device-id <série>]` # tests instrumentés de `Capture` sur l'appareil branché, ou celui d'`adb devices` que nomme l'option ; poste seul
- test unity   : `just test-unity [filtre]`   # EditMode puis PlayMode, tests `Arpendo.` seuls ; palier 2 si un éditeur Pipeline est ouvert sur `client/`, palier 1 sinon, où les tests de pixels s'ignorent : leur commande, `client/README.md`, « Tests » ; poste seul
- test pipeline : `just test-pipeline`                # `.claude/tests/`, dans `just test` ; ni service ni `.env`, mais le SDK .NET 10, un JDK et `ANDROID_HOME` (`dotnet test` et Gradle, `.claude/tests/test_mutation.py`)
- test brut    : `rtk proxy just test`        # sortie du lanceur sans le résumé du hook RTK du poste (cycle-pr 3.2)
- validation   : `claude plugin validate . --strict` # depuis la racine, poste seul, pas en CI ; jouée par un `releveur` avant chaque push d'un delta sur `.claude/` ou `CLAUDE.md` (`cycle-pr` 3.2) ; sans `--strict`, un avertissement sort en 0 ; mesuré le 2026-12-14 (v2.1.295) : verte sur l'arbre, sortie 1 sur un `SKILL.md` sans frontmatter
- relecture    : `/code-review medium <n> --include-nits --include-pre-existing` # commande intégrée au binaire, pas un skill du dépôt ; `<n>` : numéro de la PR ; jouée par le `relecteur` à chaque réveil (`cycle-pr/references/passe-relecture.md`, « Réveil ») ; sans les deux options, elle retire des constats sans le dire ; jamais `--comment` ni `--fix` ; le niveau passé n'est pas garanti
- restrictions : `python .claude/skills/cycle-pr/scripts/restrictions-du-delta.py <début>` # passe « restrictions du delta » ; `<début>` : début de la plage relue ; même rôle, même référence
- sécurité     : `/security-review`           # commande intégrée au binaire ; seulement si le diff touche une zone sensible ou une surface exposée (« Périmètre ») ; même rôle, même référence
- lint         : `just lint`                  # dont `lint-client` (`dotnet build -warnaserror --no-incremental`) et `lint-android` (`./gradlew lint`)
- format       : `just fmt`                   # écrit ; dont `fmt-client` (`dotnet format`) ; pas de formateur Kotlin
- format:check : `just fmt-check`             # vérifie sans écrire ; dont `fmt-check-client`
- typecheck    : `just typecheck`             # `mypy --strict` sur `api/src/` et `api/tests/` ; le client se vérifie en compilant (`lint-client`, `test-unity`)
- audit        : n/a                          # aucun audit des dépendances ; l'image passe le scan Trivy du job `image`
- gardes       : `just garde-meta`, `just garde-taille [base]`, `just garde-reglages` # paires `.meta` sous `client/Assets/` ; fichiers ajoutés ou modifiés de plus de 2 Mio ; `Reglages.Appliquer()` rejoué en batch ne change pas le YAML commité de `client/ProjectSettings/` et `client/Assets/Settings/`, poste seul
- build        : `just build-client [--developpement]` # AAB par `Construire.Aab()`, ou la build de développement par `Construire.AabDeDeveloppement()` ; éditeur fermé sur `client/` ; refusée si `API_BASE_URL`, `GOOGLE_WEB_CLIENT_ID`, `URL_CONFIDENTIALITE`, `URL_CGU` ou `URL_SUPPRESSION_COMPTE` manque au `.env`, `API_BASE_URL` en `http://` hors build de développement, ou l'une des trois pages publiques hors de `https://` (`client/README.md`, « Build ») ; poste seul
- run local    : `just up`
- run client   : `just run-client [--device-id <série>] [--developpement]` # `build-client`, de développement avec l'option, puis l'AAB installé sur l'appareil branché, ou celui que nomme `--device-id`, par le bundletool de l'éditeur ; poste seul
- reprise worker : `just restart-worker`   # sources montées, mais pas de rechargement à chaud
- migrate      : `just migrate`               # `alembic upgrade head` sur la base du `.env`
- migration    : `just migration MSG`         # autogenerate — fichier à relire avant commit

> **`just test` exige `just up`** : les tests d'`api/` parlent à un vrai PostgreSQL. Ils lisent
> ses coordonnées dans le `.env` de la racine (`set dotenv-load` du justfile) ; en CI, ce sont le
> conteneur `services:` et les variables du job qui les fournissent. Copier `.env.example` en
> `.env` fait partie de l'installation d'un poste.
> Les suites du client et `test-pipeline` exigent le SDK .NET 10, et pour Gradle l'éditeur Unity du projet (son JDK)
> ou à défaut `JAVA_HOME`, plus `ANDROID_HOME` (`.env.example`, « Client Unity »).
>
> **La CI ne lance pas les agrégats** : le job `ci` nomme ses recettes (`test-api`,
> `test-pipeline`…) et le job `client` les siennes, pour que chaque suite n'y tourne qu'une fois.

> Toutes exécutées et vertes depuis le scaffold d'`api/` du 26 août 2026 ; celles du client
> jouées sur le poste le 13 décembre 2026 (#156), `test-android-appareil` et `run-client` jusqu'au
> refus « aucun appareil ». L'option `--developpement` de `build-client` et `run-client` (#158) n'a
> été jouée qu'à blanc, sur un `justfile` d'essai de même forme (just 1.58.0, 16 décembre 2026).

## Qualité
- seuil de couverture : 85 % côté `api/` (appliqué par `--cov-fail-under=85`)
- niveaux d'exigence des tests, par dossier (décision 1 de #160) — chacun une exigence minimale,
  rien n'interdit un test de plus : **strict**, TDD, tables de cas et mutations du `relecteur`
  (`cycle-pr` 4.2) ; **léger**, TDD sur un cas nominal et un cas d'échec, sans mutation ; **aucun
  test exigé**, vérifié à l'arrêt visuel. Un fichier relève de la ligne la plus précise qui le
  couvre.

  | Dossier | Niveau |
  |---|---|
  | `client/`, `contrats/` | la table de l'ADR `client-09`, « Décision », et ses points 1 à 3 |
  | `api/` | strict, en entier, au seuil de couverture ci-dessus |
  | `.github/scripts/` — les gardes de la CI — et leurs tests, `.claude/tests/test_gardes.py` | strict |
  | `.claude/settings.json` et ses gardes, `.claude/tests/test_agent_permissions.py` | strict |
  | les autres scripts de `.claude/` — scripts des skills, `.claude/tests/` | léger |
  | `essais/` — les prototypes de l'ADR `client-05`, hors du produit | aucun test exigé — vérifié par ses mesures, au plan de test de sa PR |
- règles sensibles à la plateforme : poste Windows, CI Linux — casse des chemins et fins de ligne
  (copie de travail en CRLF, `core.autocrlf=true`), vérifiées en CI
- pièges du poste, lus par les rôles de la pipeline et suivis par ses scripts :
  - **sortie Python en cp1252** — Python écrit un tube dans la page de code du poste, et un texte
    accentué arrive illisible : les scripts de la pipeline écrivent leur sortie en UTF-8, et une
    commande Python lancée à la main prend `PYTHONIOENCODING=utf-8`. Mesuré le 2026-12-14 :
    `python -c "import locale,sys;print(locale.getpreferredencoding(False), sys.stdout.encoding)" | cat`
    rend `cp1252 cp1252`, et `print('tête')` en tube écrit l'octet `0xEA`
  - **`<rev>:<chemin>`** — relevé dans le projet d'origine, où `git show main:<chemin>` rendait
    zéro octet en sortant en 0 ; non reproduit ici le 2026-12-14 (`git show HEAD:CLAUDE.md` rend
    autant d'octets que `git cat-file -s`). Une sortie vide se recoupe par `git cat-file -s` avant
    de valoir absence
  - **RTK** — un hook réécrit les commandes et résume leur sortie : le verdict d'une suite se lit
    sur la forme brute, `rtk proxy <commande>` (ligne « test brut »)
- gates bloquants en CI : lint, format:check, typecheck, test (dont `test-pipeline`, les
  gardes de `.claude/settings.json`) ; le job `client` (ADR `client-04`) : le domaine
  (`test-client`), les tests JVM du plugin (`test-android`), le lint et le format du client, les
  gardes des paires `.meta` et de la taille ; dans chaque job, le pas « Fusion explicite du trunk »,
  rouge si la tête ne se fusionne pas sans conflit dans la branche visée ; le job `auteurs`, rouge
  sur un commit d'auteur Claude ; et le job `image`
  (construction d'`api/Dockerfile`, code non inscriptible par l'utilisateur d'exécution ;
  construction d'`infra/postgres/Dockerfile`, rouge si une somme fausse de WAL-G ne la fait pas
  échouer, `wal-g --version` ; scan Trivy de chacune des deux images, rouge sur une vulnérabilité
  critique corrigeable — politique verrouillée par #45 — ; `docker compose config` du compose de
  production avec `.env.example`, `caddy validate` du Caddyfile par l'image épinglée)
- services requis en CI : `postgres:17`
  - **PostgreSQL 17** — fixé par l'ADR `backend-03` (conteneur sur la VM, compose, CI), supporté
    jusqu'en novembre 2029, et aucune fonctionnalité postérieure n'est utilisée : H3 en BIGINT
    sans extension (cadrage §13.6).

## Périmètre
- domaines (nom métier → chemin) — servent aussi de thèmes/milestones à `triage`. Côté client, un
  domaine est un dossier de fonction, du même nom dans chaque assembly de `client/Assets/Arpendo/`
  (`Domaine/Partie/`, `Client/Partie/`, leurs `.Tests/` ; ADR `client-08`, « Décision », point 4),
  noté `client/Assets/Arpendo/*/Partie/` :
  - Socle technique : `infra/`, `.github/`, `api/src/arpendo_api/core/`, `api/src/arpendo_api/db/`,
    `client/Assets/Arpendo/*/Demarrage/`, `client/Assets/Arpendo/Editeur/` et
    `Editeur.Tests/`, `client/android/`, `client/dotnet/`, les réglages du projet
    (`client/ProjectSettings/`, `client/Assets/Settings/`) — et tout ce qui n'est pas un domaine
    métier : la pipeline (`.claude/`, `CLAUDE.md`, `CONTRIBUTING.md`, `justfile`, `.env.example`)
    et les documents de référence (`documents/`)
  - Compte & identité : `api/src/arpendo_api/domains/compte/`, `client/Assets/Arpendo/*/Compte/`
  - Partie : `api/src/arpendo_api/domains/partie/`, `client/Assets/Arpendo/*/Partie/`
  - Territoire : `api/src/arpendo_api/domains/territoire/`, `api/src/arpendo_api/worker/`,
    `client/Assets/Arpendo/*/Territoire/`
  - Carte & rendu : `client/Assets/Arpendo/*/Carte/`, et l'assembly `client/Assets/Arpendo/Carte/`
    (adaptateur du SDK) avec `Carte.Tests/`
  - Flux & notifications : `api/src/arpendo_api/domains/flux/`, `client/Assets/Arpendo/*/Flux/`
- zones sensibles (arrêt humain — cadence dans `.claude/rules/contraintes.md`) : écrans à valider
  visuellement · **à la cadence « commit sensible »** (`contraintes.md`, « L'arrêt de commit
  sensible »), où ce qu'on valide est une décision, qui se lit dans le diff, pas à l'écran :
  authentification — connexion, session, jetons, suppression du compte et sa page web — · migrations
  de schéma, la production portant la base depuis le 31 décembre 2026
- hors périmètre : monétisation · analytics produit · iOS (phase 2) · modale « Mes hexagones »
  (post-MVP, cadrage §7.6) · animations de squelette via couches Three.js custom (cadrage §13.1) ·
  exclusion géographique de zones (cadrage §16) · animation du logo pendant le chargement et
  animation de transition entre les écrans (**cadrage §20**, registre des reports)
- **`triage` lit le cadrage §20 avant de créer une issue** : un sujet qui y figure est un report
  décidé, pas un manque à ticketer
- surfaces exposées — ce que la QA a le droit de vérifier ; ne lister que ce qui existe :
  API HTTP REST + SSE · persistance PostgreSQL · traitements
  asynchrones (conteneur `worker`) · application mobile Android · comptes utilisateurs /
  isolation entre parties · pages publiques d'`arpendo.fr` (`infra/site/`)
- surfaces visibles par un utilisateur :
  Connexion + choix du pseudo (UX §4) · Accueil — créer / rejoindre / choix de couleur (UX §5) ·
  avertissement de sécurité à l'entrée en partie (UX §6) · écran Jeu — header, contrôles
  flottants, bandeau d'explication, feuille « Partie » (UX §7) · modale Paramètres — permissions,
  historique, suppression de compte (UX §8) · fin de partie et tableau des scores (UX §9) ·
  notification permanente Android (UX §10) · notifications push et mise à jour forcée (UX §11) ·
  parcours de permissions et état « carte masquée » (UX §12) · états vides / chargement / erreur
  (UX §13) · pages d'`arpendo.fr` : politique de confidentialité, suppression du compte (#155),
  conditions d'utilisation (#223)

## Langue
- skills / issues / PRD / descriptions : français
- identifiants d'`api/src/` (types, fonctions, modules) et identifiants techniques fixés par le
  cadrage (tables, colonnes, champs) : anglais. **`src/` et non `api/` entier** : le body de la PR
  #88, qui a posé cette ligne, cite la décision de la vague 3 comme bornant l'anglais aux
  « identifiants publics d'`api/src` » — la ligne écrite sur-étendait la décision qu'elle
  enregistrait. Les fonctions d'`api/tests/` relèvent, avec les noms de tests et les docstrings
  qu'elles côtoient, de la ligne « commentaires / docstrings / noms de tests »
- identifiants C# et Kotlin de `client/` : français (`Amorce`, `Reglages`, `Capture.demarrer`),
  hors identifiants techniques ci-dessus et noms imposés par Unity et Android ; tests nommés en
  français (ADR `client-08`, « Décision », point 5)
- commentaires / docstrings / noms de tests : français
- préfixe conventional commit : anglais (feat/fix/chore/docs/refactor)

## Mapping labels (rôle canonique → label GitHub)
- bug → `bug`
- enhancement → `enhancement`
- needs-triage → `needs-triage`
- needs-info → `needs-info`
- needs-interrogation → `needs-interrogation`
- ready-for-agent → `ready-for-agent`
- ready-for-human → `ready-for-human`
- wontfix → `wontfix`
- qa-plan → `qa-plan`
- qa-finding → `qa-finding`
- prd → `prd`   # label de nature (document parent) — hors machine à états, ni rôle d'état ni thème
- documentation → `documentation`   # label de nature (PR `docs(…)` sans issue liée, PRD) — hors
  machine à états

**Métadonnées d'une PR** — posées à l'Étape 2 de `cycle-pr`, vérifiées à l'Étape 5, corrigées
avant `gh pr ready` si elles dévient. Toute PR qui n'est pas l'œuvre d'un bot porte :
- **assignee** : son auteur ;
- **un** label de catégorie : celui de l'issue qu'elle ferme ; sans issue, dérivé du type
  conventional commit — `feat` / `chore` / `refactor` / `ci` / `test` → `enhancement`, `fix` → `bug`,
  `docs` → `documentation` ;
- **le milestone** du domaine de ses fichiers (section « Périmètre » — le socle couvre la pipeline
  et les documents, aucune PR n'est orpheline).

Une PR de lot qui ne ferme pas son issue tire sa catégorie de son titre, comme une PR sans issue.
L'issue fermée porte elle aussi une catégorie et un thème. `porte-merge.py fiche <PR>` le vérifie
avant le merge (`cycle-pr` Étape 7), sauf l'accord du thème avec les fichiers, qui se juge.
Le dépôt supprime de lui-même la branche d'une PR mergée (`delete_branch_on_merge`, activé le
31 décembre 2026).

Les PR Dependabot gardent leurs labels `dependencies` / écosystème et n'entrent pas dans la règle.

## Skills du projet
- Propre à Arpendo (1) : `release` — les versions et leurs pages (ADR `backend-15`)
- Socle de la pipeline (21), copié du Boilerplate (`b0ca9ba`, 2026-11-09) par `amorcage.py copie`
  d'`init-projet` — chacun s'invoque par `/<nom>`, sans fichier dans `.claude/commands/` :
  - maison (14) : `init-projet`, `vers-prd`, `vers-issues`, `triage`, `interroge-moi`, `cycle-pr`,
    `contradiction`, `repercussions`, `pr-paralleles`, `plan-qa`, `execution-qa`,
    `bug-vers-issue`, `audit-spec-ui`, `schema-architecture`
  - embarqués (7) : `ponytail`, `ponytail-review`, `ponytail-audit`, `ponytail-debt`,
    `ponytail-gain`, `ponytail-help` — exigés par cadrage §13.10, `ponytail` activé par
    `CLAUDE.md` ; `task-observer`, invoqué sur demande (`CLAUDE.md`, « Observation continue »)
- Mapbox (1) : `mapbox-token-security` — la route du jeton ; l'ADR `client-08` (« Décision »,
  point 6) a sorti les dix autres skills de la carte et de l'ancien client
- Design / UI (8) : `design-system`, `mobile-design`, `game-ui-ux`, `design-motion-principles`,
  `interface-design`, `better-interface` et les deux domaines qu'il charge, `better-layout` et
  `better-ui` (les quatre derniers retenus le 24/12/2026) — un seul par situation, table d'arbitrage
  dans `CLAUDE.md` (« Design et UI »)
- Transverses : `find-skills`, `i-have-adhd`, `no-ai-slop` (prose des documents : PRD, cadrage,
  README, fiche Play Store ; retenu le 01/12/2026)
- Plugin de l'utilisateur, hors dépôt : `engineering` — un skill par besoin, table dans
  `CLAUDE.md` (« Plugin `engineering` »)
- Fourni par le runtime, **non épinglé** : `dataviz` — son `scripts/validate_palette.py` est le
  validateur normatif de la palette (identité visuelle §1.2, §4.3). Absent de `skills-lock.json`.
- Écartés :
  - `0xGF/boneyard` — incompatible avec le client par construction : mesure la géométrie du DOM
    réel
  - `leonxlnx/taste-skill` — borné aux landing pages / portfolios en Tailwind
  - `Graphify-Labs/graphify` — lit `.cs`, `.kt` et `.py` (`CODE_EXTENSIONS` de `detect.py`,
    graphifyy 0.9.6 installé, lu le 2026-12-14), **reporté** faute de code ; CLI déjà présente
  - `obra/superpowers` — chevauche `cycle-pr` / `pr-paralleles` / `triage` / `interroge-moi`
  - `thedotmack/claude-mem` — doublonne la mémoire native de Claude Code
  - Strix — agent de pentest, pas un skill ; sorti du MVP avec la préproduction (cadrage §13.10)
  - `sammcj/agentic-coding` (`writing-documentation-with-diataxis`) — la doc d'Arpendo est
    normative, `engineering:documentation` couvre le reste ; rangé en amont sous `Skills_disabled`
    (01/12/2026)
  - `emilkowalski/skills` (`prototype`) — variantes d'interface en DOM/CSS, inertes sur le client
    mobile ; l'exploration d'une composition passe par `interface-design` (01/12/2026).
    `emil-design-eng` et `review-animations` — `design-motion-principles` porte déjà la grille d'Emil Kowalski, et leurs
    valeurs contredisent la spec UX §1.6 (appui à 0,97 contre 0,98, `ease-in` interdit). Les autres
    visent surtout le web, React Native ou Swift, ou le mouvement, clos par le §1.6 ; `learn-taste` et
    `ui-research`, non évalués (24/12/2026)
  - `jakubkrehel/skills`, les autres `better-*` — `better-colors`, `better-typography`,
    `better-motion` et `better-writing` portent sur ce que la spec a clos ; `better-accessibility`
    est écrit pour ARIA et le DOM. `interface-review` : la relecture d'un diff suit `cycle-pr` 4.2
    (24/12/2026)
  - `ibelick/skills` (`baseline-ui`) — impose Tailwind, `motion/react` et des composants React
    (24/12/2026)
  - `Jakubantalik/transitions.dev` — recettes CSS et HTML à coller dans une page web ; durées et
    courbes closes par la spec UX §1.6 (24/12/2026)
  - `mattpocock/skills` (`improve-codebase-architecture`) — dépend d'un skill `codebase-design`,
    d'un `CONTEXT.md` et de `docs/adr/` absents ; socle appelé à être réécrit (01/12/2026)
