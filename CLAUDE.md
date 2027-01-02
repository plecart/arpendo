# Pipeline de développement

Ce projet suit une pipeline de dev pilotée par les issues. Le cycle de réalisation d'une PR est
décrit dans [CONTRIBUTING.md](CONTRIBUTING.md) et exécutable via le skill `cycle-pr`.

## Règles permanentes (toujours actives)

Les fichiers de `.claude/rules/` — sans frontmatter `paths:`, qui les rendrait conditionnels — sont
chargés à chaque session, au même rang que ce fichier :
`contraintes.md`, `taille-pr.md`, `cleanup-verbatim.md`, `decisions-vs-doc.md`. Une seule est
conditionnelle : `client-unity.md` (`paths: client/**`), chargée au contact d'un fichier de
`client/`.

## Configuration du projet

`.claude/pipeline.config.md` est la **source unique** pour : le dépôt GitHub, le mapping de labels,
la stack, les **commandes du projet** (test / lint / format / typecheck / build), les seuils de
qualité, les **sources de vérité**, les **domaines**, les **zones sensibles** et les **surfaces
exposées**. Ne jamais deviner une commande ni un label — les lire là. Pour créer ou modifier ce
fichier : skill `init-projet`.

Les **sources de vérité** (`documents/reference/`, les ADR acceptés de `documents/adr/`, puis les
issues ouvertes) y sont classées par **rang de normativité**. C'est cette table que lisent la règle `decisions-vs-doc` et le skill
`contradiction` : une décision qui contredit un rang s'arrête, et soit elle est abandonnée — ou
son effet déplacé hors de ce que le document affirme —, soit le document est amendé par la session
de dialogue qui a décidé (`decisions-vs-doc.md`, « Deux sorties »).

Les **domaines** servent aussi de thèmes (milestones GitHub). Les **surfaces visibles par un
utilisateur** déclenchent la vérif de fumée avant merge et la proposition de campagne QA en fin de
thème — si ce champ est vide, ces deux propositions ne se déclenchent jamais.

## Vocabulaire

Le glossaire de domaine du projet est [`UBIQUITOUS_LANGUAGE.md`](UBIQUITOUS_LANGUAGE.md), à la
racine : employer ses termes — y compris dans les noms de tests, les titres d'issues et de PR — et
éviter les synonymes qu'il déclare interdits, dans la portée et selon les règles d'emploi que son
préambule fixe. Les **identifiants techniques** — tables, colonnes, champs — n'en relèvent pas :
ils restent ceux que fixe le cadrage, en anglais. Respecter les ADR de la zone touchée. Les noms de
tests sont à qui les écrit — le `developpeur`, ou la session dans la tranche qu'elle spécifie à
l'`executant` ; les titres d'issues et de PR, à la session de dialogue.

## Documentation des bibliothèques

Pour toute question sur une lib/framework de la stack (API, config, migration de version),
**utiliser en priorité le serveur MCP `context7`** plutôt que la mémoire ou une recherche web :
il renvoie la doc à jour de la lib demandée, ce qui économise des tokens et évite les réponses
périmées. Déclaré dans `.mcp.json` à la racine (scope projet), **sans clé API** : les quotas de l'offre
gratuite s'appliquent. Vérifier avec `claude mcp list`. La session l'a ; parmi les
rôles, ceux dont la liste `tools:` le porte — `developpeur`, `relecteur`, `releveur` et les trois
consultants Unity ; un rôle qui ne l'a pas remonte la question à son appelant.

**Exception : Unity.** context7 n'indexe pas la doc 6000.3 d'Unity — il sert la 6000.6 et un
corpus générique (constat du 6 décembre 2026, ADR `client-08`, « Contexte ») : pour Unity, la doc versionnée se lit à la
source, https://docs.unity.com/en-us/engine/6000.3/, tant que context7 n'indexe pas cette version
(ADR `client-08`, « Décision », point 7). Un rôle sans accès au réseau rend l'API « non vérifiée »
et laisse la lecture à la session.

**Diagnostic d'un serveur MCP en `failed` :** ne pas deviner — lire la `stderr` réelle dans
`~/AppData/Roaming/Code/logs/<horodatage>/window1/exthost/Anthropic.claude-code/Claude VSCode.log`.

## Minimalisme (`ponytail`)

Invoquer le skill `ponytail` **avant d'écrire du code** — écriture, ajout, refactor, correctif,
choix d'une dépendance ou d'une lib. Sa description seule ne suffit pas à le déclencher de façon
fiable : c'est cette ligne qui l'active. Exigé par le cadrage §13.10, aligné sur la doctrine
KISS/DRY/YAGNI de `.claude/rules/contraintes.md`.

Niveau par défaut : `full`. Se change par `/ponytail lite|full|ultra` et persiste jusqu'à la fin
de la session. Un sous-agent ne le charge pas par l'outil Skill : le `developpeur` le lit (`Read`)
au niveau que nomme son brief — le niveau voyage dans le brief —, et la tranche d'un `executant`
arrive déjà minimale de la session qui l'a spécifiée. Ponctuellement : `/ponytail-review`
(relecture anti-sur-ingénierie d'un diff), `/ponytail-audit` (dépôt entier), `/ponytail-debt`
(raccourcis marqués `ponytail:` à reprendre).

**Ce qu'il ne simplifie jamais** : validation aux frontières de confiance, gestion d'erreurs qui
évite une perte de données, sécurité, accessibilité, et tout ce qui est explicitement demandé.
Il raccourcit la solution, jamais la lecture : tracer le flux complet avant de choisir un barreau.

`ponytail` gouverne **ce qu'on construit** ; `.claude/rules/cleanup-verbatim.md` gouverne **la
relecture de ce qui a été construit**. Les deux s'appliquent, à des moments différents — ponytail
en amont de l'écriture, le prompt de relecture après. L'un ne dispense pas de l'autre.

## Design et UI — arbitrage des skills

**La spécification décide, les skills exécutent.** Les jetons (`02-specification-ux.md` §1 :
espacements, typo, couleurs, mouvement), l'architecture d'écran (§2), la palette joueur (§3) et
l'identité « Relevé » (`03-identite-visuelle.md`) sont **clos** ; le dessin de référence est la
direction « g » de `documents/audit-visuel/`, la spec l'emportant sur lui. Aucun skill ne choisit une
palette, une police, un style, une durée d'animation ni un rayon d'angle : il les **lit** dans la
spec. Ne jamais re-dériver la contrainte ΔE (§16) — elle a déjà été calculée.

L'interface du client est en UI Toolkit : UXML et USS écrits comme du texte, les jetons en
variables USS, le mouvement en constantes C# du domaine (ADR `client-02`, « Décision », point 4 ;
ADR `client-07`, « Décision »). Huit skills design sont installés et se chevauchent. Un seul par
situation — `better-layout` et `better-ui` ne se lancent pas seuls, `better-interface` les charge :

| Situation | Skill | Ce qu'il fait ici — et pas plus |
|---|---|---|
| Structure de l'écran Jeu : cadre, contrôles flottants, nouvelles, feuille, enchaînement Connexion → Pseudo → Accueil → Couleur → Avertissement → Jeu | `game-ui-ux` | Ancrage aux safe areas (§2.3), pile d'écrans, **HUD piloté par événements SSE, jamais par sondage**. Ses exemples Unity sont en UGUI (`Canvas`, `CanvasScaler`) et ses textes passent par le paquet Localization : ici, des vues UI Toolkit et la table `Textes` (ADR `client-07`) |
| Étendre les jetons en variables USS — une feuille par thème, plus une feuille commune (ADR `client-07`, « Jetons d'interface ») | `design-system` | Architecture primitif → sémantique → composant, **valeurs recopiées de la spec §1**. Il n'y a **pas** de `tokens.json` : les feuilles USS sont le fichier de jetons machine. Ni Tailwind, ni diapositives |
| Chercher la composition d'un écran avant de le coder, ou reprendre un écran jugé plat ou générique — hors structure de l'écran Jeu (`game-ui-ux`) | `interface-design` | Point focal, hiérarchie, rythme, élément propre à Arpendo, puis trois de ses contrôles (« The checks ») : *squint*, *signature*, et *swap* sur la seule mise en page — le *token test* ne s'applique pas, les noms des jetons sont clos. Il propose deux ou trois esquisses au mainteneur, **avec les jetons de la spec** : ses étapes de palette, de police, de profondeur et de mouvement ne s'appliquent pas, et il n'écrit pas de `.interface-design/system.md` — la spec en tient lieu. Avant de les montrer, chercher chaque esquisse dans la spec (§2 et le § de l'écran) : celle qui change un § le dit et le cite ; retenue, elle passe par l'arrêt de `decisions-vs-doc` avant tout code |
| Relire un écran assemblé, avant l'arrêt visuel | `better-interface` | Relecture sur **captures** — chaque état, clair et sombre, police à 200 % — et sur l'UXML, l'USS et le C# de l'écran, constats classés, sans rien modifier. Lui nommer l'écran, jamais la branche ni la PR : `interface-review`, vers qui il renverrait, n'est pas installé. Deux domaines installés : `better-layout` et `better-ui`. Les cinq autres sortent « Not reviewed », c'est voulu : la spec, `design-motion-principles` et TalkBack les couvrent. Ses recettes sont en CSS web : garder le constat, écrire le correctif en USS avec les jetons. Un constat contre une valeur de la spec s'écarte en citant son § ; s'il révèle un vrai défaut de la spec, `decisions-vs-doc` |
| Relire une animation implémentée | `design-motion-principles` | **Mode audit uniquement**, contre les jetons `motion-*` de la spec, et en réponse écrite — pas son rapport HTML, pensé pour le web. Jamais en mode construction : il est pensé CSS/Framer et choisirait des durées déjà fixées |
| Ergonomie tactile (`touch-psychology.md`), Material 3 Android (`platform-android.md`), perf/batterie (`mobile-performance.md`, §1 et §4 à §8 — ses §2 et §3 visent d'autres frameworks), push et sync hors-ligne (`mobile-backend.md`), checklist de sortie (§10) | `mobile-design` | Sur invocation explicite `/mobile-design`, en ignorant son « Mandatory Reference Reading » : lire **uniquement** le fichier utile. **Ne jamais ouvrir** `mobile-color-system.md` (impose `#000000` en fond) ni `mobile-typography.md` (impose une échelle) — la palette et la typo sont closes |

Sur une demande vague (« améliore cet écran »), **ne pas tirer un skill au hasard** : lire la
section correspondante de la spec, puis choisir dans la table. Un avis sur l'API d'UI Toolkit
vient du consultant `unity-ui-specialist` (« Orchestration »).

**Relire ou auditer une spec d'interface** (« relis la description de l'interface », « qu'est-ce
qui cloche dans cette spec ») → skill `audit-spec-ui`, jamais un skill de design : on audite le
document, on ne produit pas d'interface.

## Carte (Mapbox) et navigation

Le SDK Mapbox pour Unity n'a ni style Standard ni couche GL : la carte est faite de maillages, et
les hexagones sont un shader (ADR `client-08`, « Contexte »). La palette et la mise en scène de la
carte sont closes ; aucun skill de carte ne s'applique (ADR `client-08`, « Décision », point 6).
Reste `mapbox-token-security`, pour la route du jeton.

La navigation : les cinq écrans sont des vues UI Toolkit dans un seul `UIDocument`, pas des
scènes (ADR `client-02`, « Décision », point 4.3). Le lien profond et le QR code sont repoussés
(cadrage §6) : rien ne s'installe pour eux avant qu'ils soient à l'ordre du jour.

## Observation continue (`task-observer`)

Le skill `task-observer` porte `disable-model-invocation: true` : **seul le mainteneur le lance**,
en tapant `/task-observer` — jamais d'office au début d'un cycle de PR, d'un audit ou d'une passe
de spec ; son coût résident se paie à chaque tour. **Seule la session** où il a été lancé tient le
journal ; un sous-agent remonte ses observations candidates dans son rapport, et la
session qui l'a lancé décide de les consigner.

**Seuil de consignation — haut.** Ne consigner que ce qui changerait le comportement d'un skill :
une règle violée de façon répétée, une correction de l'utilisateur qui se généralise, un manque
rencontré sur plusieurs sessions. Une friction isolée ne se consigne pas. C'est ce seuil qui
trie, pas un nombre d'entrées par cycle : toute observation qui le passe s'écrit. **Plafond de 10
entrées OPEN** dans le journal : au-delà, la prochaine entrée s'écrit après une revue qui en ferme au moins autant. Une
revue se fait par thème — un skill —, jamais entrée par entrée.

**Ne jamais interrompre pour le journal.** Pas de proposition de revue spontanée, pas de résumé
d'observations en fin de session, pas de relance sur le retard de revue. Le journal ne se surface
que si l'utilisateur le demande explicitement.

Au chargement de **n'importe quel skill**, consulter le journal d'observations pour les entrées
OPEN rattachées à ce skill et en appliquer les enseignements au travail en cours — même si le
fichier du skill n'a pas encore été mis à jour. Un sous-agent ne lit pas le journal : la session qui
le lance met dans son brief les entrées OPEN qui touchent son bloc.

**Emplacement du journal, à ne pas laisser deviner :** `C:\Users\pacom\.claude\projects\E--Projets-Arpendo\skill-observations\log.md`. C'est un
chemin **stable**, hors du dépôt. Ne jamais l'ancrer sur le répertoire courant : `pr-paralleles`
travaille dans des **git worktrees** éphémères, et un journal écrit là disparaît avec le worktree.

## Orchestration — une tâche par session, des équipiers par rôle

**Une tâche par session.** La session de dialogue — la session PR dans un cycle ; hors cycle,
celle de `triage`, d'`interroge-moi` ou de `vers-issues` ; le lead d'une vague, la coordinatrice
d'une issue en lots coordonnés (`.claude/rules/taille-pr.md`, point 4) — garde ce qui demande le
plus de jugement : briefing, planification, arbitrages `decisions-vs-doc`, dialogue avec
l'utilisateur, merge et clôture. Le reste part dans
un contexte neuf qui meurt avec sa tâche : un équipier défini dans `.claude/agents/`, une session
liée, ou un script quand le geste revient à l'identique d'un cycle à l'autre. **Le modèle n'est
pas choisi par tâche, il est choisi par rôle** au moment de créer l'équipier :

| Rôle | Modèle | Confier |
|---|---|---|
| `developpeur` | Opus, effort `medium` | l'implémentation TDD d'un bloc borné et sa doc descriptive, la correction de tests rouges |
| `relecteur` | Opus, effort `medium` | le protocole de relecture à contexte vierge d'un diff (`cycle-pr` 4.2), commandes intégrées comprises, dans son propre worktree — **un seul par PR**, repris par message |
| `executant` | Sonnet, effort `medium` | codage et commit d'une tranche entièrement spécifiée, cartographie du code, passes mécaniques, mise en place d'`init-projet` |
| `releveur` | Haiku, effort `medium` | relevés sans décision : tests, lint, format, croisements, édits verbatim, écritures distantes verbatim |
| `verificateur` | Opus, effort `medium` | la vérification d'avant-go d'une PR (`cycle-pr` Étape 7), **éphémère, un par (PR, go)**, sans worktree et sans lancer de commande du projet |
| `unity-specialist`, `unity-ui-specialist`, `unity-shader-specialist` | Sonnet, effort `medium` | un avis sans décision sur le code Unity, l'interface UI Toolkit ou les shaders, en lecture et context7 seulement ; la session tranche, puis porte l'avis au brief du `developpeur`, qui n'a pas l'outil `Agent` (ADR `client-08`, « Décision », point 9) |

**Trois axes par rôle, chacun dans son frontmatter.** Le **mandat** — ce que le rôle peut
trancher — choisit le modèle : **ce qui rend un rôle éligible à un modèle moins cher qu'Opus, c'est un
mandat sans aucune décision**, pas une tâche qui paraît facile. Chaque rôle dit en tête de son
fichier s'il tranche. L'**effort** (`effort`) est la profondeur de réflexion : un rôle sans
décision peut en porter un élevé, qui paie alors de la vérification et non de l'architecture. La
**liste `tools:`** fixe le plancher : un rôle à liste courte démarre avec moins de la moitié du
contexte de `general-purpose`, qui a tous les outils (mesuré sur le projet d'origine de la graine).
Le `releveur`, seul rôle à porter `omitClaudeMd: true`, démarre en outre sans `CLAUDE.md` ni les
règles de `.claude/rules/`.
Déléguer à un rôle sans
décision suppose que la session ait écrit la tranche entièrement — fichiers, signatures, tests
attendus, comportement — avant l'envoi : si la spécifier demande encore de réfléchir, c'est son
travail. L'effort d'une session PR se fixe à son démarrage — le brief de `start_session`, ou
`/effort` avant le briefing — et ne change plus en cours de session : un accord `xhigh` donné à
l'arrêt du briefing vaut pour ses équipiers, celui d'une session d'issue ou de lot se donne avant qu'elle
démarre, au go du lot ou du découpage, où le lead et la coordinatrice reçoivent aussi le leur.

**Le barème d'effort : `high` au plus, `xhigh` sur accord.** Une session tourne à `high` par défaut.
Un équipier part à `medium`, celui de son frontmatter ; son appelant écrit `effort` au lancement
pour les deux autres cas : `low` pour un petit sujet — relevé simple, retouche, doc ou config
seule —, `high` dès que son travail touche du code de niveau strict (`.claude/pipeline.config.md`,
« Qualité »), petit ou non — pour le `releveur`, seulement s'il y écrit. Le `verificateur` reste à
`medium`. `xhigh` coûte trop cher pour un
usage courant, du code de niveau strict compris : il se réserve à un sujet particulier — sécurité ou
authentification, concurrence, migration ou perte de données possible —, proposé avec sa raison au
briefing, au lot ou au découpage, et le mainteneur l'accorde pour ce sujet seul. `max` n'est pas au
barème. La coordinatrice et le lead tournent à `high` et ne reçoivent `/effort xhigh` qu'au go,
avant tout enfant, quand un tel sujet est accordé (`cycle-pr/references/coordinatrice.md`, « Au go
du découpage »). Une session tourne sur le dernier Opus que l'application propose, jamais sur
Fable : aucun texte de la pipeline ne nomme un numéro de version, qui se périme au modèle suivant.

**Le brief porte ce que l'équipier ne charge pas.** Un sous-agent ne voit jamais la conversation
de sa session : son brief porte le bloc, le niveau `ponytail` (« Minimalisme »)
et les entrées OPEN du journal qui le touchent (« Observation continue ») ; `task-observer` reste
aux sessions.

**Un sous-agent arrêté se reprend par message** — `SendMessage`, avec la réponse, dans son propre
contexte (mesuré le 2026-10-20 sur un `developpeur`) : jamais un équipier
neuf pour une retouche de la même tranche, un neuf au bloc suivant ou pour le reste d'un bloc coupé
(`cycle-pr` 3.5). Coupé en plein travail, on relit
d'abord ce qu'il a laissé sur le disque — `git status`, `git diff`, ses commits —, et le message de
reprise le lui dit.

**Trois sous-agents à la fois au plus par session**, le suivant à la fin d'un en cours : six lancés
ensemble ont vidé la limite d'usage, coupé quatre d'entre eux et saturé la mémoire du poste (relevé le
2026-12-31).

**Une commande ponctuelle se lance soi-même, et sous 50 lignes de diff sans module ajouté, la
session code elle-même** (`cycle-pr` 3.1). Un équipier démarre à son plancher ; le déléguer
coûte plus qu'un `git status` ou un test isolé. La délégation ne paie que pour un **bloc de
travail** — une tranche d'issue, une suite à faire passer au vert, une cartographie : à partir de
2 appels pour Haiku ou Sonnet, de 4 pour Opus (calculé ; non mesuré en situation).

**Lire borné.** Session ou sous-agent, localiser d'abord (`grep -n`), puis lire la plage (`Read`
avec `offset` et `limit`) : jamais un fichier entier pour une fonction, une section ou une ligne.
Ce qui est lu reste dans le contexte, relu à chaque appel suivant.

Un rôle ajouté ou modifié dans `.claude/agents/` n'est visible qu'à une session **neuve** : la
reprise d'une conversation garde la liste de son démarrage (mesuré le 2026-10-20), et une
session que l'application démarre dans un de ses worktrees lit les rôles de la copie principale
(mesuré le même jour). Repli : `general-purpose` avec le modèle du rôle, pour un rôle
**sans** liste `tools:` seulement — il rendrait à un rôle à outils réduits tous les outils et le
plancher de contexte qui va avec ; celui-là se lance depuis une session neuve.

**Sessions liées.** Les équipiers ci-dessus sont des sous-agents d'une session. Une session peut
aussi en démarrer d'autres, complètes, dans l'application de bureau (`start_session`) : le lead
d'une vague `pr-paralleles`, une par issue — à son étape 0 pour la trier et l'interroger, puis
pour la développer ; la coordinatrice d'une issue en lots coordonnés, une par lot et une par
sous-lot — **un sous-lot est un lot**. La relecture d'une PR, elle, est un sous-agent de sa session
(`.claude/skills/cycle-pr/references/passe-relecture.md`).
Leur protocole — héritage, identité, premier geste, messages, fin de travail, passation,
nettoyage — vit dans `.claude/skills/cycle-pr/references/sessions-liees.md`, seule source.

## Skills de la pipeline

Chaque skill s'invoque par `/<nom>` (`/triage`, `/cycle-pr`, `/plan-qa`…) ou se déclenche
automatiquement sur sa description — sauf les six qui portent `disable-model-invocation: true`
(`task-observer`, `ponytail-audit`, `ponytail-debt`, `ponytail-gain`, `ponytail-help`,
`i-have-adhd`) : seul le mainteneur les lance, par `/<nom>`.

| Commande | Rôle |
|---|---|
| `/init-projet` | Setup et reconfiguration de la pipeline |
| `/vers-prd` | Dialogue → PRD |
| `/vers-issues` | PRD/plan → issues |
| `/triage` | Machine à états + thèmes + brief d'agent |
| `/interroge-moi` | Lever les ambiguïtés d'un plan |
| `/cycle-pr` | Cycle complet d'une PR (TDD → merge) |
| `/contradiction` | Une décision contredit la doc → amende le document, puis propage |
| `/repercussions` | Impact d'un merge sur les sources de vérité (→ `contradiction`), puis sur les issues ouvertes |
| `/pr-paralleles` | Plusieurs PR en parallèle (worktrees), vague préparée si trop peu d'issues sont prêtes |
| `/plan-qa` | Écrire un plan de QA |
| `/execution-qa` | Dérouler le plan de QA |
| `/bug-vers-issue` | Consigner un bug en issue |
| `/release` | Sortir une version : page rédigée, accord, tag, déploiement |
| `/audit-spec-ui` | Audit mécanique d'une spec d'interface ou d'un document normatif |
| `/schema-architecture` | Schéma d'architecture d'un projet en image carrée |

## Plugin `engineering` (niveau utilisateur)

Le plugin `engineering` d'Anthropic (`anthropics/knowledge-work-plugins`) est installé **au niveau
de l'utilisateur**, hors du dépôt : vérifier qu'il figure dans la liste des skills de la session
avant de s'y appuyer. Ses skills sont génériques — ce qu'ils recommandent passe par
`decisions-vs-doc` avant d'être retenu.

| Besoin | Skill |
|---|---|
| Rédiger ou évaluer un ADR : choix d'une technologie, compromis, conséquences | `engineering:architecture` |
| Esquisser une architecture : services, API, modèle de données | `engineering:system-design` |
| Préparer une mise en production : migrations, drapeaux, critères de retour arrière | `engineering:deploy-checklist` |
| Incident en production : tri, communication, postmortem | `engineering:incident-response` |
| Comportement inexpliqué : reproduire, isoler, diagnostiquer | `engineering:debug` |
| README, runbook, guide d'arrivée | `engineering:documentation` |

Ne pas les employer à la place de la pipeline : la relecture d'un diff suit `cycle-pr` et
`.claude/rules/cleanup-verbatim.md` (pas `engineering:code-review`) ; les tests s'écrivent en TDD
dans `cycle-pr` et la QA se planifie par `plan-qa` (pas `engineering:testing-strategy`) ; la dette
se relève par `ponytail-audit` et `ponytail-debt` (pas `engineering:tech-debt`).

## Plugin `unity` (niveau utilisateur)

Le plugin officiel Unity pour Claude Code (`unity@unity-agent-plugin`, dépôt
`Unity-Technologies/unity-agent-plugin`) est installé **au niveau de l'utilisateur**, hors du dépôt,
par le mainteneur (ADR `client-08`, « Décision », point 10) : vérifier qu'il figure dans la liste des
skills de la session avant de s'y appuyer. Relu sur la version installée, 0.1.10-beta, le
14 décembre 2026 : il ne publie qu'un skill, `unity:using-unity`, index de 35 références.

Il porte aussi un hook `SessionStart` et une règle qui demandent de charger `using-unity` **à
chaque demande**, même sans rapport avec Unity. Ici, on ne le charge que pour un travail sur
`client/`, et l'on n'y lit que les références de la table ci-dessous.

| Besoin | Référence de `using-unity` |
|---|---|
| Piloter l'éditeur et le projet en ligne de commande (palier 1 de l'ADR `client-02`) | `unity-cli` |
| Compiler, tester, entrer en Play Mode dans un éditeur ouvert (palier 2) | `unity-pipeline` |
| UXML et USS, sous la spec (« Design et UI ») | `create-ui` |
| Paquets UPM | `unity-package-management` |

**Écartées**, parce qu'une étude ou un ADR a tranché autrement : `urp-postprocessing` (étude 03),
`localize-unity-project` (ADR `client-07`), `shader-graph-create-custom-node` (ADR `client-02`,
HLSL), `migrate-birp-to-urp` et `new-unity-project` (le projet est né en URP, une fois). Les autres
références sont hors sujet au MVP. Un besoin qui en appellerait une passe d'abord par
`decisions-vs-doc`.

Le plugin informe l'agent, il ne remplace pas une commande du projet : les recettes `just` restent
la porte de `cycle-pr` et de la CI. Et la limite de l'ADR `client-02`, point 3, prime sur ses
références : dans l'éditeur du clone principal, lecture et tests seulement.
