# Refonte d'Arpendo — registre

Ouverte le 1er décembre 2026, close le 13 décembre 2026. Ce fichier a été tenu par la session
lead : il dit ce qui a été décidé et dans quel ordre. Les sources de vérité sont les documents de
`documents/reference/` et les ADR de `documents/adr/`, amendés par la refonte ; ce registre n'en
est pas une. Il se lit par sa première section ; le journal, plus bas, est l'historique.

## État au 14 décembre 2026 et passation

**Sur `main`** (`02479cf`, CI verte) :
- les sources de vérité alignées : cadrage, spec UX, identité, vingt et un ADR acceptés — dont
  `client-09`, niveaux d'exigence des tests (PR #171) ; `client-04` et `client-02` corrigés en
  place sur la population de la garde des `.meta` (PR #173) — et le PRD (issue #4) ;
- le premier lot du backend (#153, PR #162) et le client Unity dans `client/` (#156, PR #165) ;
- **la pipeline reconfigurée pour Unity** (#160, PR #172) : `mutation.py` lit une pile par
  exécuteur, porte `just test-unity` hors du domaine, règle `client-unity.md`, trois consultants
  `unity-*` dans `.claude/agents/`, skills Flutter et serveur DevKit retirés, arbitrage du plugin
  Unity dans `CLAUDE.md`, niveaux strict / léger / aucun, passe de relecture par bloc strict
  seulement, effort `high` par défaut et `xhigh` pour du code strict ;
- les mises à jour Dependabot #166 à #169 ;
- le socle Flutter, `app/`, encore présent et voué au retrait (#159).

**Issues ouvertes** : quinze, plus le PRD ; aucune n'est `ready-for-agent`.
- `needs-triage` : #154, #155, #157, #158, #159, #80.
- `needs-interrogation` : #31, #36, #37, #39, #47, #48, #49, #92.

**Ordre conseillé**
1. **Première vague** par `pr-paralleles`, dans une session neuve : #154 (lot serveur), #157, #158,
   puis #159 — à vérifier contre le recouvrement des fichiers. Aucune n'est prête : la vague
   commence par leur tri et leur interrogatoire. À y reprendre : deux tests de #159 (`fr-XA` en
   PlayMode, parité des variables USS) dépassent le minimum de `client-09` ; #159 (lot 2) retire
   les lignes de `pipeline.config.md` qui décrivent `app/`, #160 ayant pris `.claude/` et
   `CLAUDE.md`.
2. #47 attend la passe 2 des secrets ; #155, le test de #49 et le volet api de #80 suivent le lot
   serveur de #154 ; #48 suit #47.

**À constater par la première session neuve** : les trois consultants `unity-specialist`,
`unity-ui-specialist` et `unity-shader-specialist` dans sa liste d'agents — dernier critère de #160,
qu'aucune session n'a pu voir.

**Vides relevés par #160, sans issue** (règle « Création d'issues en cours de cycle ») :
`build-client` réécrit `client/ProjectSettings/ProjectSettings.asset` (batching `Standalone`) ;
aucune recette ne passe ruff sur `.github/scripts/` ni `.claude/tests/` ; « Qualité » ne donne pas
de niveau à `justfile`, `infra/` ni `.github/workflows/` ; « e2e ciblé » et les « portes d'avis »
que cite `cycle-pr` sont absents de la configuration.

**Sans issue, pour le prochain découpage** (`vers-issues`, thème par thème) : le socle client des
stories 20 à 22 — démarrage câblé, transport HTTP, composants d'interface — ; le rôle de base de
données restreint que suppose l'ADR `backend-03` ; Sentry dans le client et pour `:capture` ; la
notification détachée ; le retour de capture par le relais ; les CGU ; les constats de l'essai sur
l'écran Jeu ; 81 stories du PRD (Partie 24, Territoire 20, Carte & rendu 17, Flux & notifications
9, Socle 7, Compte 2, Exploitation 2).

**À la main du mainteneur** : révoquer les jetons Mapbox listés dans le fichier des comptes, gardé
hors du dépôt, dont ceux du serveur DevKit (critère de #36) ; retirer de son fichier de réglages
local la variable et l'approbation du serveur DevKit ; la passe 2 des secrets (#36, #49) ; les
trois actions du compte Google avant le 1er février 2027.

**Petits restes** : le brouillon d'issue des constats d'audit de la spec ; quatre défauts de la
pipeline à remonter au Boilerplate ; la reprise des cas Flutter de #159, à peser contre l'ADR
`client-07` (quatre cas repris sur dix-huit pour la machine de démarrage).

**Leçons de conduite, pour la session lead suivante**
- Une session qui en lance d'autres est réveillée à chaque fin de tour de ses enfants : garder le
  lead léger, et archiver une session de relais dès que son travail est fini.
- Une session démarrée par une autre ne peut pas démarrer de session quand le mainteneur la pilote
  en Remote Control, ni sur le seul message d'une session enfant : elle propose une carte, ou le
  mainteneur ouvre lui-même la session.
- Les estimations de taille ont été de moitié trop basses sur #153 et sur #156 ; #160, estimée à
  quatre blocs après interrogatoire, les a tenus.
- La CI peut rougir sur un refus 429 de Maven Central pendant un build Gradle, Flutter ou plugin
  Android ; une relance du seul job en échec suffit — attendre la fin d'une tentative avant d'en
  relancer une autre.
- Dependabot n'a pas répondu à `@dependabot rebase` en trente minutes ; `gh pr update-branch`
  remet une branche à jour.
- Une commande réécrite par le hook `rtk` peut rester bloquée sans fin : elle tient alors son
  dossier ouvert et empêche l'archivage de sa session.

## Objectif

Un MVP, avec le moins de choses possible. Tout est remis à plat : pipeline de dev, moteur,
équilibrage, direction artistique, décisions d'architecture, PRD, issues, comptes tiers, livraison.

## Décisions du mainteneur

| Date | Décision |
|---|---|
| 01/12/2026 | Le kit Game Studios s'installe dans un **studio à part**, `Arpendo-studio`. Il n'entre pas dans le `.claude/` d'Arpendo, qui ne porte que la pipeline du Boilerplate. |
| 01/12/2026 | Les études se lancent **en parallèle** dès qu'elles ne dépendent pas l'une de l'autre. |
| 01/12/2026 | Ce qui est attendu d'un moteur : du game feel et de la 3D, mais « le minimum du minimum » ; l'envie de pratiquer Godot ; un doute de fond sur l'absence de moteur. |
| 01/12/2026 | Le compte développeur Google est débloqué (Play Console et Google Cloud accessibles). |
| 03/12/2026 | Le jeu se joue sur une **vraie carte navigable** ; le monde stylisé est écarté. L'étude du moteur ne projette aucun délai et prend le game feel pour critère premier. |
| 04/12/2026 | **Le client est en Unity 6.3 LTS (6000.3.30f1) avec le SDK Mapbox pour Unity v3.2.0.** Décision donnée dans la session de l'étude du moteur et rapportée au lead ; consignée dans `Arpendo-studio\livrables\01-moteur.md`, décision 5. Elle contredit le cadrage §13.1. |

## Faits établis par l'inventaire du 01/12/2026

- Le code est du socle : démarrage de l'app, `/health`, `/version`, journal, bus, compose durci.
  Aucun gameplay, aucune carte, aucune authentification.
- Il n'existe aucun fichier ADR : les décisions vivent dans le cadrage §13 et §18 et dans
  `documents/archive/decision-*.md`.
- `init-projet` du Boilerplate connaît l'amorçage et la reconfiguration, pas la migration d'un
  projet équipé d'une ancienne version.
- Game Studios (v1.3.0) est un dépôt-gabarit à cloner, en anglais. Il ne contient rien sur le GPS,
  les cartes, l'export Android ni un backend serveur.
- Spell Army n'a ni Godot ni skill 3D : sa 3D est faite de scripts Blender.
- Le dépôt GitHub est public, sans description ni tag, et `main` n'est pas protégée.
- 10 issues ouvertes (9 du socle, le PRD #4), 9 PR ouvertes (8 Dependabot, la #115).

## Chantiers

| # | Chantier | Où | Attend | Livrable |
|---|---|---|---|---|
| 1 | Rééquiper la pipeline depuis le Boilerplate, protéger `main` | Arpendo | — | PR `chore(pipeline)` |
| 2 | Monter le studio d'étude | studio | — | `livrables/00-studio.md` |
| 3 | Comptes et KeePass, passe 1 — **rendu le 06/12** | Arpendo | — | `03-comptes-et-secrets.md` |
| 4 | Architecture et périmètre du MVP — **statué par le mainteneur le 04/12** (étude 04 du studio) | studio | 5, 6, 7 | `livrables/04-architecture-mvp.md` |
| 4 bis | Hébergement — **tranché par le mainteneur le 04/12 : VM Hetzner, PostgreSQL sur la VM** | Arpendo | 4 | `04-adr-backend.md`, `adr/backend-01` à `07` |
| 5 | Étude du moteur — **rendue le 03/12** | studio | 2 | `livrables/01-moteur.md` |
| 6 | Game design et équilibrage — **arrêté par le mainteneur le 04/12** | studio | 2 | `livrables/02-game-design.md` |
| 6 bis | Entrées du flux d'activité et seuil du « rythme exceptionnel » — **reporté après le MVP** par le mainteneur le 08/12 (cadrage §20) | studio | 6 | — |
| 7 | Direction artistique et UX — **arrêté par le mainteneur le 04/12** | studio | 5 | `livrables/03-da-ux.md` |
| 8 | ADR du client Unity : dépôt, tests, agents — **rendu le 06/12** | Arpendo | 5, 7 | `08-adr-client.md`, `adr/client-01` à `08` |
| 9a | Verser la refonte dans le dépôt — **PR #145 ouverte le 06/12** | Arpendo | — | PR de documentation |
| 9 | Amender le cadrage, réécrire le PRD, trier les issues | Arpendo | 1, 4, 6, 7, 8 | documents de référence, PRD, issues |
| 10 | Secrets, passe 2 : régénération | Arpendo | 4, 8 | KeePass à jour |
| 11 | Chaîne de release, README, CONTRIBUTING, description et tags GitHub | Arpendo | 8, 9 | workflows et docs |
| 12 | Reconfigurer `init-projet`, nettoyer `CLAUDE.md` et la mémoire | Arpendo | 8 | reprise du développement |

Les livrables des sessions lancées dans Arpendo vont dans `documents/refonte/` ; ceux des études
menées dans le studio vont dans `Arpendo-studio\livrables\`. Un dossier de faits sur
Godot, sans recommandation, alimente le chantier 5 : `dossier-moteur-faits.md`.

## Ce que la décision Unity impose aux chantiers restants

- **4 — ADR backend** : reprend tel quel. La route du jeton Mapbox est maintenue ; Mapbox se
  compte à la tuile et non plus au MAU ; le client du flux temps réel est en C#.
- **6 — game design et équilibrage** : en plus des règles, la caméra et les gestes de jeu, qui
  remplacent la machine à trois états du cadrage §7.3 ; et le §12.5, puisque `isMock` ne voit
  pas une position falsifiée en amont.
- **7 — direction artistique** : toute la mise en scène de la carte est à concevoir dans Unity
  (sol, routes, eau, bâtiments, marqueur), le style Mapbox Standard ayant disparu ; la palette
  garde ΔE ≥ 15 face aux couleurs joueur ; l'identité « Relevé » et l'interface hors carte sont
  à retraduire.
- **8 — ADR du client** : Unity 6.3 et URP ; le SDK Mapbox 3.2.0, ses trois contournements et la
  politique de montée de version (SDK de moins de douze mois exigé par Mapbox) ; le plugin
  Kotlin de capture ; la connexion Google, FCM et le Keystore ; le client SSE ; le système
  d'interface et son accessibilité ; les tests et la build Android en CI ; la stratégie de
  jeton, la télémétrie du SDK gardant l'ancien.
- **9 — amendements** : cadrage §7.2, §7.3, §12.5, §13.1, §13.2, §16 ; spec UX §3.2 et §15 ;
  chiffrage ; PRD, stories 81 à 99 ; issues #37, #39, #80. Le code Flutter de `app/` est retiré.
- **11 — livraison** : la chaîne part d'une build Unity vers un AAB, puis Google Play.
- **12 — pipeline** : profil de stack, commandes et CI à refaire pour Unity et C# ; les skills
  tiers `flutter-*` et `mapbox-flutter-patterns` sortent, des agents Unity du kit entrent à la
  carte.
- **Dû sur un vrai téléphone ARM64**, aucun essai ne l'ayant couvert : le cache disque de la
  carte, la batterie sur l'écran de jeu, la tenue de la capture sur 24 h, le double tap TalkBack.

## Protocole

- **Une étude, une session.** Une session ne lit jamais le contexte d'une autre : elle lit les
  livrables.
- **Un livrable tient en deux pages** et se termine par trois rubriques : « Décisions »,
  « Contradictions avec les documents de référence » (fichier et §) et « Questions restées
  ouvertes ».
- **Aucune étude ne modifie** les documents de référence, le code ni les issues : c'est le
  chantier 9 qui amende, par `/contradiction`.
- **Rien n'est commité sans go.** Les fichiers de `documents/refonte/` restent hors index tant que
  le mainteneur ne l'a pas demandé.
- **Aucun secret, aucune adresse e-mail** dans ce dossier : le dépôt est public.

## Journal

- **01/12/2026 — chantier 1.** PR [#140](https://github.com/plecart/Arpendo/pull/140) ouverte,
  prête à relire, non mergée. Ruleset « Protection de main » actif (suppression et force-push
  bloqués). Tranché par le mainteneur dans la session : `task-observer` s'invoque sur demande ;
  `no-ai-slop` retenu, `prototype`, `writing-documentation-with-diataxis` et
  `improve-codebase-architecture` écartés. Le job `image` est rouge sur la porte Trivy, comme sur
  les PR Dependabot : trois vulnérabilités critiques publiées depuis septembre, dans la stack
  gelée. Relecture indépendante lancée par le lead.
- **01/12/2026 — chantier 5.** Dossier de faits sur Godot écrit (`dossier-moteur-faits.md`) :
  aucun plugin de localisation en arrière-plan, aucun SDK Mapbox, TalkBack attendu en 4.8.
- **01/12/2026 — chantier 3.** Un coffre KeePassXC existe déjà sur le poste ; la session attend
  que le mainteneur l'ouvre.

- **01/12/2026 — chantier 1, relecture.** La relecture indépendante de la PR #140 confirme que
  les fichiers copiés sont identiques à leur source, mais relève neuf points, transmis à la
  session : des entrées `allow` trop larges (`git push`, `gh pr *`, `gh run *`, `gh workflow *`)
  et huit fichiers qui citent `.claude/tests/`, absent. Deux de ces défauts viennent du
  Boilerplate lui-même. Le mainteneur a choisi de corriger les vulnérabilités de l'image avant le
  merge : PR [#141](https://github.com/plecart/Arpendo/pull/141).

- **02/12/2026 — chantier 1, reprise.** PR #141 mergée (porte Trivy verte). PR #140 reprise à
  `0d86db2`, contrôlée par le lead : `git push`, `git remote` et `git show` ne sont plus
  autorisés d'office ; `gh pr`, `gh issue`, `gh label`, `gh run` et `gh workflow` le sont
  sous-commande par sous-commande, le merge demande toujours confirmation ;
  `test_agent_permissions.py` est livré et lancé par la CI. Reste hérité du Boilerplate, à
  corriger là-bas : des fichiers copiés citent `test_agent_skills.py`, `test_ecriture_relue.py`,
  `test_merge_lot.py`, `test_porte_merge.py` et `test_supply_chain.py`, qui ne sont pas livrés.
  Le mainteneur a confirmé que l'orchestration du modèle remplace celle d'Arpendo.

- **03/12/2026 — chantier 1 clos.** PR #140 mergée (`bd98af8`) : la pipeline du Boilerplate est
  sur `main`, le ruleset de `main` est actif. Reste ouvert hors d'Arpendo : livrer dans le
  Boilerplate les tests que ses skills citent et y resserrer les autorisations du modèle.
- **03/12/2026 — chantier 2 clos.** Studio prêt dans `Arpendo-studio` : kit v1.3.0,
  49 agents, 78 skills, **hooks et statusLine retirés** (contrôlé dans `settings.json`), 22
  fichiers de référence copiés, remote du kit neutralisé en écriture. `jq` absent, sans
  conséquence. À éviter dans le studio : `/start`, `/setup-engine`, `/cut`. Les chantiers 5 et 6
  sont débloqués.

- **03/12/2026 — chantier 5 en cours.** L'étude du moteur a été lancée par le mainteneur depuis
  la session du studio ; elle y porte le numéro 01 et rendra `livrables/01-moteur.md`. Le lead lui
  a transmis le dossier de faits et les attentes du mainteneur.

- **03/12/2026 — chantier 5 rendu, à valider par le mainteneur.** Verdict de l'étude : le MVP
  reste en **Flutter avec `mapbox_maps_flutter`** ; Godot coûterait 140 à 280 h de plus (5 à 9
  mois), dont les deux tiers en Kotlin Android, et son accessibilité Android n'arrive qu'en 4.8.
  Godot est renvoyé à l'après-MVP sous deux conditions ; Unity et l'hybride sont écartés. Une
  option reste ouverte et revient au chantier 6 : **Flutter sans fond de carte**, qui ferait
  sortir Mapbox et son jeton du projet à coût à peu près nul. Contradictions relevées pour le
  chantier 9 : cadrage §13.1 (couches « Three.js », version du SDK) et §13.2 (version de
  Tracelet). Le chantier 7 attend la réponse du chantier 6 sur le fond de carte.

- **03/12/2026 — chantier 5, verdict remplacé.** Le mainteneur a réécrit les règles de l'étude
  (aucune projection de temps, Godot 4.8 admis, game feel en critère premier) et tranché : **le
  jeu se joue sur une vraie carte navigable**, le monde stylisé est écarté. Nouveau verdict :
  **Unity 6 avec le SDK Mapbox pour Unity v3, sous réserve d'un essai sur Android** (rues,
  hexagones sous les routes, jeton renouvelé à chaud, TalkBack et `fontScale`) ; repli sur
  Flutter et Mapbox. Godot est exclu : pas de SDK Mapbox, et les conditions produit de Mapbox
  (§2.9.1, lecture du studio) imposent ses SDK mobiles. Ce verdict contredit le cadrage §13.1,
  rang 1. **Non validé côté lead** : réserves remises au mainteneur — périmètre le plus large de
  toutes les options, interface non-jeu à refaire dans Unity, capture app fermée et batterie
  absentes de l'essai, développement par agents moins efficace dans un éditeur.

- **04/12/2026 — essai Unity en cours.** Le mainteneur a fait lancer l'essai depuis l'étude du
  moteur : session « Essai Unity 6 + SDK Mapbox sur Android », dossier
  `Arpendo-essai-unity`. Elle installe Unity 6.3 LTS et attend une autorisation
  administrateur Windows. Son brief porte les quatre points de l'étude ; les trois points
  proposés par le lead (capture GPS app fermée, batterie, un vrai écran d'interface) n'y sont pas.
- **04/12/2026 — chantiers 3 et 4 à l'arrêt.** Les sessions des comptes et des ADR backend n'ont
  pas avancé depuis leur première question du 1er décembre : aucun livrable écrit. Ni l'un ni
  l'autre ne dépend de l'essai, sauf, pour les ADR backend, le client du flux et la route du
  jeton Mapbox.

- **04/12/2026 — essai Unity, premiers résultats.** Essai 1 (rendu) : rues, hexagones sous les
  routes et accessibilité tenus d'après la session, captures non vues par le lead ; le
  changement de jeton à chaud reste à finir. Essai 2 (capture GPS app fermée), lu par le lead
  dans `Arpendo-essai-unity\COMPTE-RENDU-CAPTURE.md` : **cinq points tenus sur
  l'émulateur Android 16** — un plugin Kotlin d'environ 320 lignes, dans un processus séparé,
  continue de capturer et d'envoyer une fois l'app balayée et Unity arrêté, reprend au
  redémarrage, gère les quatre autorisations et marque les positions simulées. Non prouvé, et
  l'essai le dit : la tenue sur 24 h, les surcouches Xiaomi et Samsung, le vrai GPS, une build
  ARM64, le GPS adaptatif du cadrage §9.1. Restent hors essai : la batterie et un vrai écran
  d'interface.

- **04/12/2026 — chantier 5 clos côté étude, décision en attente du mainteneur.** Les deux essais
  sont concluants sur l'émulateur (comptes rendus lus par le lead) : Unity 6.3 et le SDK Mapbox
  3.2.0 tiennent les quatre points, au prix de trois contournements — le Compatibility Mode
  d'URP désactivé par réflexion, une source de tuiles maison d'environ 100 lignes pour changer
  de jeton, un cache mémoire seul faute de `libsqlite3` en x86_64. **Rien n'a tourné sur un
  vrai téléphone ARM64** : ni le cache disque, ni la batterie, ni la tenue de la capture dans
  la durée. Avis du lead : Unity est viable ; confirmer après une journée sur un vrai appareil.
  Si Unity est confirmé : cadrage §13.1, §13.2, §7.2, §7.3, §12.5 et §16, spec UX §3.2 et §15 à
  amender ; `app/` Flutter retiré ; chantier 12 (profil de stack, CI, skills) à avancer.

- **04/12/2026 — décision Unity, trace due.** La ligne à porter au journal du PRD #4 (les deux
  citations de la contradiction avec le cadrage §13.1) est rédigée et attend le oui du mainteneur.
- **04/12/2026 — chantier 6 rendu, propositions à valider par le mainteneur.** L'étude chiffre
  deux stratégies dominantes que le cadrage niait : la capture motorisée (8 fois la marche sous
  50 km/h) et la traque, gagnante avec un verrou de 1 min. Elle propose de **retirer** le ×100
  du score, cinq des huit durées (restent 1 h, 24 h, 1 semaine), les verrous de 1 et 2 min, la
  boussole et tous les gestes sauf glisser et pincer ; et de **régler** un verrou unique de
  5 min, un plafond de 25 km/h sur 30 s, une précision de 30 m au plus pour capturer. Cas de
  référence proposé : des joueurs répartis, pour qui le vol n'arrive presque jamais. MVP « fini »
  : une partie d'une semaine à dix joueurs répartis et une d'une heure à cinq joueurs regroupés
  se terminent par le timer, classement recalculable depuis le journal. Restent au mainteneur :
  le cas de référence, la diffusion différée des captures, le verrou de 5 ou 3 min, le maintien
  de la partie d'une heure. Renvoyé au chantier 4 : limitation de débit, taille de lot, bornes
  d'horodatage, plafond de lignes, purge.

- **04/12/2026 — chantier 7 rendu, curseur à valider par le mainteneur.** « Relevé » est
  maintenu ; seul tombe ce qui passait par Mapbox. Curseur proposé : « une maquette d'architecte
  en papier » — fond sans éclairage en six couleurs par mode, bâti plafonné vers 4 m, une seule
  chose vivante (le marqueur), un seul moment de jeu (la capture). Retirés : particules,
  post-traitement, ombres, éclairage, l'opacité de 60 % hors ligne (elle rapproche deux couleurs
  joueur à ΔE 6,1), le podium, les squelettes, la transition `Hero` ; la pile d'activité tombe à
  une ligne. Corrigé : la route sombre de la maquette échouait à ΔE 11,4. Interface en UI
  Toolkit, Roboto embarqué. Ouvert : remplacer matériaux et hauteur du bâti sans modifier le SDK
  Mapbox ; la saisie de texte Android en UI Toolkit, à prototyper.
- **04/12/2026 — constat du lead, remis au mainteneur.** Les chantiers 6 et 7 convergent vers un
  écran sobre : nord fixe, inclinaison fixe, deux gestes, aucun effet hors le remplissage de
  300 ms. C'est à peu près ce que la spec décrivait pour Flutter et Mapbox ; ce qui a motivé
  Unity (game feel en critère premier) n'y est plus employé. La validation du curseur de la DA
  est donc aussi le moment de confirmer ou non le moteur, avant toute cascade sur les documents
  et sur `app/`.
- **Vérifications dues sur un vrai téléphone ARM64**, liste consolidée des trois études : cache
  disque de la carte ; temps de trame à 3 000 hexagones ; batterie avec et sans respiration du
  marqueur ; tenue de la capture sur 24 h ; précision GPS de 30 m en ville et plafond de 25 km/h
  à vélo ; TalkBack (texte prononcé, double tap, focus dans une modale) ; mise en page à 200 % ;
  saisie de texte ; lisibilité au soleil.

- **04/12/2026 — chantier 6 arrêté par le mainteneur ; les propositions de retrait ci-dessus
  sont annulées.** Version révisée du livrable (`a89aeaf`) : **rien n'est retiré** — les huit
  durées, le score à 100 points par tuile (affiché en tuiles et en points) et la fraîcheur à la
  minute restent. Arrêté : **verrou de vol par victime**, 3 min pour les parties de 4 h au plus
  et 5 min au-delà (il remplace le verrou par joueur du cadrage §4.2 ; une date par couple
  voleur-victime, 90 au plus par partie) ; **plafond de 25 km/h** sur 30 s ; capture si la marge
  d'erreur est sous un seuil réglable (30 m au départ) et la position non `isMock` ; un point
  tous les 50 m en arrière-plan ; **caméra à deux états, rotation manuelle à deux doigts**,
  inclinaison fixe, zoom de 6 à 18 ; classement au score seul, égalité au même rang ; pas de
  sécurité avancée contre la triche ; la carte en direct qui trace les trajets est acceptée.
  **MVP « fini »** : une partie d'une heure à cinq joueurs réunis où le vol a lieu, et une
  partie d'un mois à cinq joueurs éloignés, se terminent par le timer, classement recalculable
  depuis le journal, sans que personne ait dû ouvrir l'app pour capturer. Pour le chantier 4 :
  le modèle de données du verrou change. Le lead a corrigé les entrées qu'il avait transmises
  au chantier 7 (nord fixe, score en tuiles seules, trois durées).

- **04/12/2026 — chantier 7, discussion en cours avec le mainteneur.** Le livrable est aligné sur
  l'étude 02 révisée (la carte pivote sous un marqueur non orienté, curseur à huit crans). Une
  variante B est à l'examen, que le mainteneur juge plus intéressante : toits à la couleur du
  territoire, murs neutres, bâti plafonné vers 15 m, marqueur ombré en deux tons. Elle remonte
  le curseur vers plus de jeu à l'écran, ce qui répond au constat du lead. Question posée par le
  lead : le sort d'un bâtiment à cheval sur deux tuiles, et la dépendance accrue aux maillages
  du SDK Mapbox. Proposé : « Recentrer » remet aussi le nord. Curseur non encore validé.

- **04/12/2026 — chantier 7, variante B précisée.** Réponse de l'étude au lead : le toit est
  coupé à la frontière de la tuile, par une texture de propriété d'environ 2 m par texel que le
  CPU redessine à chaque capture et que le shader du bâti lit à la position au sol ; pas de
  grille H3 dans le shader. Les ΔE entre toits colorés et murs neutres passent (ligne « Mur » du
  livrable). Le marqueur en deux tons est peint dans la texture et tourne avec la caméra.
  **Condition de faisabilité, non vérifiée** : pouvoir poser un matériau à soi sur les bâtiments
  du SDK Mapbox et lui passer la position monde. Rien n'est inscrit tant que le mainteneur n'a
  pas tranché.

- **04/12/2026 — chantier 7 arrêté par le mainteneur** (livrable à `d737008`). Curseur « maquette
  d'architecte » validé. **Carte en variante B** : toit à la couleur du territoire, coupé à la
  frontière de la tuile par une texture de propriété lue par fragment ; murs neutres ; bâti
  plafonné vers 15 m. **Capture** : la tuile prend sa couleur en entier dès l'entrée — le
  remplissage radial est retiré, la pulsation et l'haptique restent. Marqueur ombré en deux
  tons peints, qui tourne avec la caméra. Interface : « Relevé » gardée, la piste « jetons de
  plateau » écartée. Ouvert : murs colorés ou non et plafond de 15 m, à voir sur de vrais
  bâtiments ; **faisabilité de B non vérifiée** (poser un matériau à soi sur les bâtiments du
  SDK et lui passer la position monde) ; « Recentrer » qui remet le nord, proposé.
- **04/12/2026 — point d'étape.** Moteur, règles et direction artistique sont arrêtés : les
  chantiers 4 et 8 (ADR) sont débloqués. La session du chantier 4 lancée le 1er décembre est
  périmée (elle supposait un client non décidé et n'a rien écrit) ; le lead propose de la
  remplacer par une session neuve, et d'ouvrir celle du chantier 8.

- **05/12/2026 — étude 04 (architecture et périmètre du MVP) lancée par le mainteneur dans le
  studio ; elle recoupe les chantiers 4 et 8.** Les deux cartes d'ADR du lead sont retirées ;
  elles seront reproposées, resserrées, après son livrable. D'après sa liste provisoire, elle
  **propose** : la SSE remplacée par une interrogation à curseur toutes les 5 s au premier plan ;
  Valkey retiré (compteurs et jeton en mémoire d'une seule api) ; le worker réduit à la fin de
  partie et aux purges ; FCM et Firebase remplacés par trois notifications locales ; la
  préproduction retirée ; le plugin Kotlin seul émetteur des lots et seul détenteur du jeton de
  rafraîchissement ; l'AAB construit en local. Elle **laisse** : l'hébergement (Vercel et Neon
  non évalués), le langage de l'API, le schéma détaillé, la chaîne de livraison de l'API, le
  coût à 50 et 500 joueurs ; côté client, la licence du SDK pour un dépôt public, l'organisation
  du dépôt, les tests, le travail des agents sans l'éditeur, la reprise du code Flutter.
- **05/12/2026 — alerte du lead : la facturation Mapbox.** L'étude 04 relève que le SDK Mapbox
  pour Unity est facturé **au MAU et sur devis, sans palier gratuit publié**, là où l'étude 01
  écrivait « vraisemblablement à la tuile, 200 000 gratuites ». La décision Unity s'appuyait
  sur « gratuit pour ce projet ». Vérification indépendante à la source lancée par le lead.
- **05/12/2026 — deux cohérences signalées à l'étude 04** : le délai du retour de capture, si
  le client n'apprend sa propre capture que par l'interrogation de 5 s alors que la DA en fait
  le seul moment de jeu ; et les compteurs en mémoire d'une seule api, qui préjugent de
  l'hébergement.

- **05/12/2026 — alerte confirmée à la source.** Vérification indépendante des pages officielles
  de Mapbox : la page de tarification du SDK pour Unity ne publie **ni unité de facturation, ni
  palier gratuit, ni prix** — seulement « contact Mapbox Sales ». Les « 200 000 tuiles
  gratuites » de l'étude 01 n'apparaissent nulle part ; le « au MAU » de l'étude 04 n'est pas
  publié non plus. Le palier gratuit publié (25 000 MAU) ne vaut que pour les SDK Android et
  iOS natifs, ceux qu'emploie `mapbox_maps_flutter`. La licence du dépôt `mapbox-unity-sdk` est
  propriétaire et n'autorise pas explicitement une copie dans un dépôt public. Non lus : le
  texte intégral des Product Terms (PDF) et de la licence. **La prémisse fausse est la
  facturation de Mapbox à la tuile avec un palier gratuit** ; la gratuité des licences Unity
  Personal et Godot, elle, n'est pas en cause. Aucune cascade sur les documents ni sur `app/`
  tant que le prix de Mapbox dans Unity n'est pas connu.
- **05/12/2026 — étude 04, trois points intégrés** (`e0f2686`). Retour de capture : le
  processus de capture calcule la cellule H3 et la passe à Unity, qui colore la tuile aussitôt ;
  la réponse au lot, toutes les 3 s environ, confirme ou annule ; l'interrogation de 5 s ne sert
  qu'aux autres joueurs. Délai visé : moins d'une seconde, à mesurer sur téléphone. L'état en
  mémoire d'une seule api est écrit comme une hypothèse liée à l'hébergement. La facturation
  Mapbox est en tête de ses contradictions (chiffrage §4, cadrage §16, étude 01).

- **05/12/2026 — facturation Mapbox, état final des lectures.** Le guide des comptes de Mapbox
  (`docs.mapbox.com/accounts/guides/pricing`, relu mot pour mot par l'étude 04) nomme l'unité :
  les applications faites avec le SDK pour Unity sont facturées **au MAU**. Le **prix** et un
  éventuel palier gratuit ne sont publiés nulle part : sur devis. Licence relue dans le fichier
  `LICENSE` du SDK 3.2.0 : propriétaire, réservée au titulaire d'un compte Mapbox actif, sans
  droit de redistribution ; interdiction de modifier le code de facturation et de collecte.
  Conséquences retenues par l'étude 04 : le SDK reste hors du dépôt public, la télémétrie de
  position se coupe par l'option prévue, le comptage n'est pas contourné. Les Product Terms
  n'ont été lus en entier par personne.

- **05/12/2026 — étude 04 rendue, sept décisions à arrêter par le mainteneur**
  (`Arpendo-studio\livrables\04-architecture-mvp.md`, `c82b7c1`, lu par le lead).
  Elle garde le backend du cadrage et en retire la SSE (interrogation à curseur toutes les 5 s),
  Valkey et FCM (trois notifications locales). Le plugin Kotlin `:capture` est le seul émetteur
  des lots et le seul détenteur du jeton de rafraîchissement ; sa propre capture s'affiche en
  local sous 1 s. Valeurs chiffrées : débits par route, lot de 300 points, bornes d'horodatage,
  plafond de 500 000 événements par partie, purges. Sortent du MVP : le flux d'activité au-delà
  des événements de structure, l'historique, la préproduction, la build de l'AAB en CI, le SDK
  Mapbox dans le dépôt public. **MVP « fini » en sept critères**, dont : installé depuis la piste
  interne sur un Xiaomi et un Samsung ARM64, des captures les jours sans ouverture de l'app, et
  « la facture Mapbox du mois est connue par écrit ».
- **05/12/2026 — les deux verrous de la suite**, que l'étude 04 classe elle-même en tête de ses
  risques : **le contrat Mapbox** (questions écrites au service commercial, rédigées par le lead
  dans `questions-mapbox.md`, à envoyer par le mainteneur) et **l'essai de 72 h sur un Xiaomi et
  un Samsung ARM64**. Tant que l'un des deux peut encore renvoyer au repli Flutter, le chantier 9
  (amendements, PRD, issues) attend. L'hébergement, lui, ne dépend pas du client : sa session
  est proposée.

- **05/12/2026 — étude 04, décisions du mainteneur inscrites (`8f38a50`) ; la décision 1 est
  rouverte.** Le mainteneur veut un flux temps réel pour la carte ; reste à choisir entre SSE,
  que l'étude recommande, et WebSocket. Avis du lead transmis à l'étude : le jeu n'a besoin que
  d'un sens, donc la SSE suffit ; et une connexion longue ramène un processus durable, ce qui
  pèse sur l'hébergement. La carte de la session d'hébergement, dont le brief supposait la SSE
  sortie, est retirée ; elle sera reproposée une fois ce choix arrêté. Le détail des autres
  décisions inscrites n'a pas encore été relu par le lead.
- **05/12/2026 — chantier 11.** Le studio a déposé une fiche sur la publication Google Play
  (`google-play-piste-interne.md`, dans ses notes partagées) : aucun outil ne publie de bout en
  bout, les déclarations de localisation se font à la main dans la Play Console.

- **05/12/2026 — rectification : SSE ou WebSocket ne tranche pas l'hébergement.** L'étude 04 a
  vérifié la prémisse du lead, qui était périmée : d'après le guide de Vercel mis à jour le
  1er octobre 2026, ses fonctions acceptent les WebSocket (bêta publique depuis juin 2026,
  Python depuis juillet, Fluid Compute requis), avec le même plafond que la SSE — la durée
  maximale de la fonction, 300 s en Hobby et 800 s en Pro, puis reconnexion. C'est le flux
  poussé lui-même qui pèse : en fonctions, il ramène un bus externe et des reconnexions ; sur un
  serveur unique, non. L'avis « un seul sens suffit, donc SSE » tient. Non lues : les pages de
  documentation officielle des fonctions.

- **05/12/2026 — étude 04 statuée par le mainteneur** (livrable à `60a8a87`, relu par le lead) :
  décisions 1, 2, 4, 5, 6 et 7 acceptées, la 3 sous condition. **1 — flux poussé en SSE**, repris
  par `Last-Event-ID` depuis le journal, avec l'interrogation au même curseur en repli ; Valkey
  reste dehors, l'`api` à processus unique diffuse depuis sa mémoire et apprend les événements
  du worker par `LISTEN/NOTIFY` de PostgreSQL. **2** — le plugin Kotlin `:capture` seul émetteur
  et seul détenteur du jeton de rafraîchissement, sans rotation. **3** — notifications locales,
  **à condition que le push reste ajoutable** (une seule interface d'envoi côté client). **4** —
  route du jeton Mapbox gardée, télémétrie de position coupée, cache en mémoire. **5** — les
  valeurs chiffrées. **6** — les retraits et « MVP fini » en sept critères. **7** — AAB construit
  en local, SDK Mapbox hors du dépôt public. Ouvert : l'hébergement (chantier 4 bis), le client
  SSE en C# à prototyper, les exigences de Google Play sur la piste interne.

- **05/12/2026 — étude 04 amendée trois fois par le mainteneur** (`187ba06`, relu par le lead),
  après l'ajout d'une grille de 38 vérifications avant publication (dite « n360 », `8a45eb9`).
  **Décision 3** : aucune notification système au MVP — ni push, ni notification locale à la fin
  de la partie ; les messages dans le jeu restent (bulles, pop-ups, flux d'activité) ; seule
  exception, la notification permanente du service de capture, imposée par Android. **Décision
  5** : à la suppression d'un compte, le pseudo, l'identifiant Google et les jetons sont effacés
  aussitôt ; les captures restent au journal, anonymes, pour que les scores des autres tiennent.
  **Décision 6** : Sentry revient dans l'app (SDK pour Unity), sans coordonnée GPS ni capture
  d'écran, et déclaré dans le formulaire Data safety ; à vérifier, la remontée des plantages du
  processus de capture.

- **05/12/2026 — le studio est clos.** Ses quatre études sont livrées et statuées, leurs sessions
  archivées ; rien n'y est en attente.
- **05/12/2026 — chantier 4 bis rendu, deux questions au mainteneur** (`04-adr-backend.md` et
  `adr/backend-01` à `07`, lus par le lead ; rien n'est commité ni provisionné). Recommandation :
  garder l'architecture de l'étude 04 et l'héberger sur les **Serverless Containers de Scaleway
  à Paris, avec PostgreSQL managé : 32,9 € TTC par mois de 10 à 50 joueurs, environ 92 € à
  500**, sans serveur à administrer. Condition : un essai de deux heures montrant qu'un flux SSE
  de 60 min traverse la passerelle sans tampon ; repli sur la VM, avec la même image. **Vercel et
  Neon écartés** : en fonctions, le flux serait coupé toutes les 5 à 13 min et demanderait trois
  mécanismes de plus ; le palier gratuit est inutilisable (l'accord de traitement des données de
  Vercel ne couvre que les paliers payants) ; 141 à 345 € à 500 joueurs. FastAPI gardé, 88 % de
  la source survit. **Contradiction relevée : PostgreSQL managé chez Scaleway n'a pas de
  restauration à un instant donné**, contre le cadrage §13.11 et l'issue #48. Questions au
  mainteneur : fournisseur européen ou américain ; sauvegarde horaire ou base chez Neon. Issues :
  #47 et #48 à réécrire, #37 et #49 à retoucher, #80 et #92 inchangées. Question du lead à la
  session : le `worker`, sans requête entrante, garde-t-il son processeur pour se réveiller à
  l'heure ?

- **05/12/2026 — chantier 4 bis tranché par le mainteneur ; l'entrée précédente, qui
  recommandait les Serverless Containers de Scaleway, est remplacée** (`04-adr-backend.md` relu
  par le lead). Arrêté les 4 et 5 décembre : **une VM Hetzner CX23 à Nuremberg**, où le
  mainteneur a déjà un compte, sous `docker compose` — `caddy` seul exposé, `api` à processus
  unique, `worker` en boucle, **PostgreSQL 17 sur la VM**, sans port publié, archivé par WAL-G
  sur une Storage Box de Hetzner. **12,9 € TTC par mois**, dans un cadre de 10 joueurs
  simultanés au plus et des offres les moins chères ; environ 25 € à 500 joueurs. Restauration à
  la minute près sur 7 jours, **à construire**, avec un exercice de restauration avant le
  premier testeur. Les Serverless Containers sont écartés (le `worker` ne peut pas y être une
  boucle), Vercel et Neon aussi. FastAPI gardé. Contredit le cadrage §13.6 et §13.7 (base
  managée, Scaleway) : la décision l'emporte, l'amendement revient au chantier 9. Issues : #47 et
  #48 retouchées, #37 et #49 ajustées, #80 et #92 inchangées. Rien n'est commité ni provisionné.
- **05/12/2026 — archivage du studio demandé par le mainteneur.** Le dépôt du studio est propre à
  `187ba06`, ses cinq livrables y sont. Le lead a demandé à la session de copier d'abord dans
  `notes/` les fiches de son dossier de notes partagé (audit du kit, publication Google Play),
  introuvables sur le disque.

- **05/12/2026 — notes des sessions mises à l'abri.** Le « dossier de notes partagé » des
  sous-sessions est hors des dépôts, dans les données de l'application,
  rattaché à la session lead. Ses neuf fiches sont copiées et commitées dans
  `Arpendo-studio\notes\` (`e172eaf`, sans push) : l'audit du kit, la publication
  Google Play, le plan de migration du chantier 1, et les cinq relevés de sources de
  l'hébergement (Hetzner, Neon, Scaleway, Vercel, autres PaaS). Sessions archivées : le
  chantier 1, le chantier 4 bis, les études 01 à 04 et le montage du studio.

- **05/12/2026 — chantier 4 ter lancé, ancienne session du chantier 4 archivée.** Des douze
  décisions de backend visées le 1er décembre, onze sont tranchées par l'étude 04 et le
  chantier 4 bis ; reste l'authentification, que l'étude 04 renvoie « à l'ADR » et qu'aucun des
  sept ADR ne traite. Session « Refonte 4 ter — ADR authentification et sessions » lancée par le
  mainteneur ; livrables attendus : `adr/backend-08…` et `04-adr-authentification.md`. La
  session du 1er décembre, restée sans livrable, est archivée.

- **05/12/2026 — chantier 4 ter rendu** (`04-adr-authentification.md` et `adr/backend-08` à `12`,
  lus par le lead ; rien n'est commité, aucun identifiant ni secret créé). Le serveur vérifie
  lui-même le jeton Google (clés en cache, `aud` du client Web, nonce émis par l'api) et n'en
  garde que `sub`. Jeton d'accès : JWT de 15 min, confirmé par la lecture de sa session, donc
  révocable à la requête suivante. Jeton de rafraîchissement : opaque, seule son empreinte est
  stockée, 90 jours glissants, sans rotation, six garde-fous en compensation. Tables `account`,
  `pseudo_claim`, `auth_identity`, `auth_session`. Le processus `:capture` obtient le premier
  jeton et appelle seul les routes d'authentification ; le C# ne détient que le jeton d'accès.
  Quatorze menaces passées en revue : sept retenues, deux réduites, cinq acceptées. **Tranché
  par le mainteneur le 5 décembre** : une seule session vivante par compte ; app fermée, la
  notification de capture reste affichée après une session perdue ; le cadrage §12.1 sera amendé
  pour `account_id`. Contradictions relevées pour le chantier 9 : cadrage §12.1 (rotation,
  noms), §12.2 et §12.3 (suppression différée), spec UX §8 et §8.3. **La page de suppression de
  compte se connecte à Google** : cela corrige l'ADR backend-06, correction demandée par le lead
  à la session. À vérifier sur appareil : la notification détachée, le déchiffrement juste après
  le démarrage, l'empreinte de Play App Signing.
- **05/12/2026 — les ADR du backend sont au complet, tous à l'état « Proposé »** : `backend-01` à
  `backend-12`. Aucun n'est accepté ni commité.

- **06/12/2026 — chantier 3 rendu, session archivée** (`03-comptes-et-secrets.md`, lu par le
  lead ; aucune valeur, adresse ni identifiant n'y figure). Coffre KeePass unique, groupes
  `Comptes` et `Arpendo`. Constaté par le mainteneur : accès et double authentification actifs
  pour Google (Play Console), GitHub et Scaleway ; les deux domaines verrouillés, renouvellement
  manuel voulu. **Rectification de la décision du 01/12 : seule la Play Console est accessible
  par le compte développeur ; Google Cloud le refuse, faute d'adresse e-mail, et aucun projet
  Arpendo n'y existe.** Le compte développeur est un compte personnel dont la configuration
  n'est pas finie : trois actions requises avant de publier, et un statut à déclarer avant le
  1er février 2027. Non vérifiés : Hetzner, Mapbox, Sentry, Unity. **Dettes** : le coffre et
  les codes de secours sont en un seul exemplaire, sans sauvegarde constatée ; aucun code de
  secours pour Scaleway ; le jeton Mapbox `sk.` du DevKit n'est toujours pas révoqué. La liste
  des secrets de la passe 2 est écrite, par nom ; Valkey en sort, Hetzner y entre. Proposition
  pour le tri : #36 réduite à ses restes, #49 réécrite sur cette liste.

- **06/12/2026 — chantier 9a : PR [#145](https://github.com/plecart/Arpendo/pull/145) ouverte,
  prête à relire, non mergée.** 34 fichiers, aucun contenu modifié : le registre, le dossier de
  faits, les questions à Mapbox, les deux synthèses et les douze ADR du backend, les cinq
  livrables du studio (`etudes/`), ses neuf fiches (`notes/`), les deux comptes rendus d'essai
  (`essais/`). `03-comptes-et-secrets.md` est gardé hors du dépôt public. Balayage indépendant
  du diff par le lead : aucune adresse e-mail, aucun jeton, aucun chemin personnel. CI : `image`
  et `auteurs` verts, `ci` en cours au contrôle. Les neuf fichiers du chantier 8, écrits en
  parallèle, n'y sont pas : le lead a demandé à la session de les y ajouter.
- **06/12/2026 — chantier 8 rendu, questions tranchées par le mainteneur** (`08-adr-client.md` et
  `adr/client-01` à `08`, lus par le lead). **Un agent fait presque tout sans ouvrir l'éditeur** :
  la logique vit dans une assembly C# sans moteur, testée par `dotnet test` en quelques
  secondes ; le reste passe par le Unity CLI officiel en mode batch et par son paquet Pipeline.
  Projet dans `client/` ; SDK Mapbox référencé par URL git vers le dépôt public de Mapbox, donc
  jamais commité ; pas de LFS. Le SDK se cache derrière une interface `ICarte`. **CI : un job
  `client` sans Unity** (`dotnet test`, tests JVM) — pas de build Unity en CI, la licence Personal
  ne le permettant pas. Deux prototypes passent avant tout écran : le client SSE et la saisie de
  texte, avec seuils et replis. Du socle Flutter, on reprend les cas et les valeurs, pas le
  code. Pipeline : sortent les skills `flutter-*` et Mapbox (avec le MCP DevKit) ; entrent trois
  agents Unity du kit en consultants et le plugin Unity au niveau utilisateur. **Le mainteneur
  n'a qu'un téléphone, un Nothing Phone : un Xiaomi et un Samsung ARM64 restent à acheter ou à
  emprunter** pour l'essai de 72 h et le critère 2 du MVP. Sans seuil : la batterie. À demander à
  Mapbox en plus : le droit de référencer le SDK par son URL publique.

- **06/12/2026 — chantier 9b lancé à la demande du mainteneur** : session « Refonte 9b —
  Consolider : ADR, cadrage, PRD, issues ». Phase 0, l'inventaire de toutes les contradictions
  relevées par les livrables (`09-inventaire-des-contradictions.md`), le statut proposé des vingt
  ADR, le sort proposé des dix issues et des dix PR ouvertes. Phase 1, une série de questions
  groupée : la méthode de consolidation (le lead recommande des ADR acceptés devenant source de
  vérité, les sections techniques du cadrage réduites à un renvoi), le découpage en PR, le
  marquage de ce qui dépend d'Unity ou de Mapbox. Phase 2, l'exécution par les skills de la
  pipeline. Aucune branche avant le merge de la PR #145. Le chantier part sans que les deux
  verrous soient levés : le prix de Mapbox dans Unity reste inconnu, et aucun essai n'a tourné
  sur un vrai téléphone ; le brief exige que ce qui en dépend reste réversible.
- **06/12/2026 — session du chantier 8 archivée.** PR #145 à 43 fichiers, non mergée, le job
  `ci` encore en cours au dernier contrôle.

- **07/12/2026 — chantier 9b, phases 0 et 1 closes** (`09-inventaire-des-contradictions.md`, en-tête
  lu par le lead ; rien n'est commité). **125 contradictions** avec les documents de référence,
  dont 35 liées à Unity ou à Mapbox ; 69 des 121 stories du PRD touchées. **Réponses du
  mainteneur, le 7 décembre** : voie A — les ADR acceptés deviennent source de vérité dans
  `documents/adr/`, les § du cadrage qu'ils remplacent se réduisent à un renvoi, le reste est
  amendé en place ; **11 ADR acceptés, 9 acceptés sous réserve du contrat Mapbox** ; tout est
  amendé maintenant, les 35 lignes Unity/Mapbox à part dans une PR mergée en dernier, qu'un repli
  sur Flutter annulerait. **Découpage** : PR 1 `docs(adr)` (ADR, cadrage, chiffrage, glossaire —
  64 lignes), PR 2 `docs(spec-ux)` (spec et identité — 26 lignes), PR 3 `docs(refonte)` (lignes
  Unity/Mapbox — 35), puis le corps du PRD #4, puis les issues par `/triage` ; en parallèle, une
  PR `ci(deps)`. **Sort des issues et des PR** : aucune issue fermée ; la PR #115 fermée ; #132
  et #143 refusées par des règles `ignore` ; #136 et #139 se ferment au retrait de Valkey et
  d'`app/` ; #116, #124, #142 et #144 dégelées. **Tranché aussi** : les hexagones d'un compte
  supprimé redeviennent libres ; la page de suppression est connectée à Google ; « MVP fini » se
  juge sur le seul Nothing Phone, le risque Xiaomi et Samsung étant accepté ; tuiles avant
  points partout ; la feuille a un seul cran à 55 % ; « Recentrer » remet la position et le
  nord. Les questions à Mapbox ne sont pas envoyées. La session s'arrête là, comme convenu : la
  phase 2 part dans une session neuve par PR, après le merge de la PR #145.

- **07/12/2026 — PR #145 mergée (`52f6cce`) ; session du chantier 9a archivée.** Le dossier de la
  refonte est sur `main` : 43 fichiers. Le checkout principal est sur `main` à jour ; seul ce
  registre y reste modifié et non commité, sa version locale étant plus récente. Les trois
  sessions de la phase 2 sont lancées, chacune dans son worktree : PR 1 (ADR et cadrage), PR 2
  (spec et identité, qui attend le go du mainteneur sur son audit et quatre réponses), PR des
  dépendances (qui attend son go sur le briefing).
- **07/12/2026 — Mapbox a répondu par écrit : le premier verrou est levé.** Réponse reçue par le
  mainteneur et rapportée au lead : le SDK Mapbox pour Unity relève du **plan standard à
  l'usage, avec un palier gratuit et sans engagement minimum** ; à l'échelle décrite — un test
  fermé d'une dizaine de joueurs, puis quelques milliers d'utilisateurs mensuels —, le projet
  « devrait rester dans le palier gratuit », sans passer par le service commercial. Les tarifs
  et les seuils sont renvoyés à la page de tarification, qui, à la lecture du 4-5 décembre, ne
  mentionnait pas Unity : **le seuil exact du palier gratuit pour Unity n'est donc pas écrit**.
  Les quatre autres questions (jeton temporaire, télémétrie, lecture des conditions produit,
  dépôt public) n'ont pas reçu de réponse : elles sont renvoyées à la documentation, aux
  conditions et au support. Conséquence : le risque de contrat qui pouvait à lui seul renvoyer
  au repli Flutter tombe. La réserve des neuf ADR ne tient plus qu'à sa seconde condition,
  l'essai sur un vrai téléphone. À faire : garder le courriel hors du dépôt public ; poser
  l'alerte de facturation à la création du compte (#37) ; consigner la réponse dans
  `questions-mapbox.md` et dans les lignes Mapbox du chiffrage, avec la PR 3.

- **08/12/2026 — phase 2 du chantier 9b : trois PR ouvertes, aucune mergée.** Contrôle du lead
  sur l'état, la CI et le périmètre de chacune.
  [#146](https://github.com/plecart/Arpendo/pull/146) `docs(adr)` — étape 1, encore en
  brouillon : 33 fichiers, dont les vingt ADR dans `documents/adr/`, le cadrage, le chiffrage,
  le glossaire, `pipeline.config.md`, `decisions-vs-doc.md`, `CLAUDE.md` et l'inventaire ; sa
  deuxième passe de relecture tourne. [#148](https://github.com/plecart/Arpendo/pull/148)
  `docs(spec-ux)` — étape 2, prête : 3 fichiers, la spec, l'identité et le journal des
  décisions UX. [#147](https://github.com/plecart/Arpendo/pull/147) `ci(deps)` — prête :
  7 fichiers, les règles `ignore` et leurs tests. Aucune ne déborde sur le périmètre d'une
  autre. Reste après leur merge : la PR 3 des lignes Unity et Mapbox, le corps du PRD #4, les
  issues.

- **08/12/2026 — rectification du lead sur la réponse de Mapbox.** L'entrée du 7 décembre disait
  le premier verrou « levé » et la réserve des neuf ADR réduite à l'essai sur téléphone. C'était
  trancher à la place du mainteneur : `questions-mapbox.md` pose qu'« un renvoi à une page qui
  ne donne pas de prix ne lève pas le verrou », et la réponse renvoie à la page de tarification
  pour le seuil. Ce qui est acquis par écrit : plan à l'usage, palier gratuit, **aucun
  engagement minimum** — la question qui pouvait à elle seule renvoyer au repli Flutter. Ce qui
  ne l'est pas : le seuil chiffré, et les questions 3 à 6. La session de la PR #146 a donc écrit
  les faits sans conclure, gardé le statut des ADR, et soumis au mainteneur la question : cette
  réponse remplit-elle la condition « prix écrit » ? Avis du lead : oui pour le MVP, le coût
  étant borné par l'usage en l'absence de minimum, avec une alerte de facturation.

- **08/12/2026 — PR #146 prête à relire** (tête `48000ed`, non mergée ; relecture indépendante
  close après quatre passes, sans bloquant ni important). Les vingt ADR sont dans
  `documents/adr/` — **c'est là qu'ils font foi après le merge ; `documents/refonte/adr/` n'en
  garde que les brouillons** —, inscrits aux sources de vérité au rang 4, le chiffrage passant au
  rang 5 et les issues au rang 6 ; `CLAUDE.md` et `decisions-vs-doc.md` suivent (changements lus
  par le lead : cohérents). 64 lignes sur 64 résorbées dans le cadrage, le chiffrage et le
  glossaire. **Réponses du mainteneur du 8 décembre** : la réponse de Mapbox fait foi, la réserve
  des neuf ADR ne tient plus qu'à l'essai sur téléphone ; la rétention des sauvegardes est « à
  fixer » (#47, #48) ; deux reports inscrits au cadrage §20, le push et les entrées du flux.
- **08/12/2026 — trois points remontés par la session de la PR #146, à traiter plus loin.**
  (1) L'étude 02 écrit qu'une traque rapporte « +48 » tuiles par heure avec un verrou de 1 min,
  alors que sa propre formule (120/T − 48) donne **+72** ; la conclusion tient, et le cadrage
  §4.2 ne reprend pas ce chiffre. (2) **Pour #48 : une restauration de la base dans les sept
  jours rejoue un compte supprimé**, et aucune procédure ne le dit — à inscrire à l'issue lors
  du tri. (3) La PR #115 est à fermer une fois la #146 mergée, son objet y étant absorbé.

- **08/12/2026 — PR #146 mergée (`82a8c19`), sur le go du mainteneur.** Les vingt ADR font foi
  dans `documents/adr/` ; le cadrage, le chiffrage et le glossaire sont amendés hors lignes
  Unity et Mapbox ; l'inventaire est au dépôt. Le lead a remis le checkout principal sur `main`
  à jour (seul ce registre y reste modifié et non commité ; `03-comptes-et-secrets.md` reste
  hors index, comme voulu). La PR #148 (spec et identité) a sa relecture close sans constat et
  attend le go ; la PR #147 (dépendances) est ouverte. Carte déposée pour l'étape 3, à lancer
  après le merge de la #148. **Laissé par la session de la PR #146** : la passe `repercussions`,
  renvoyée à l'étape 5 (issues, par `/triage`) ; la PR #115 à fermer ; sa branche et son
  worktree à nettoyer ; et **un défaut de la pipeline** — `bilan-session.py` plante sur des
  `.meta.json` de sous-agents vides, le bilan chiffré du cycle n'a pas pu être produit — à
  remonter au Boilerplate avec les deux autres défauts déjà relevés.

- **09/12/2026 — PR #149 mergée (`c311891`)** : `bilan-session.py` ne plante plus sur un fichier
  de métadonnées vide ; le checkout principal est à jour. La PR #148 a ses trois contrôles verts
  et attend le go du mainteneur ; la session de la PR 3 est lancée et arrêtée jusqu'à ce merge.
- **09/12/2026 — `mutation.py` ne lit pas les commandes d'Arpendo.** Relevé par le relecteur de
  la PR #149 : avec la `pipeline.config.md` d'Arpendo, le script ne trouve « aucune commande »
  ou garde les accents graves, et les mutations se jouent par un pilote improvisé. Avis du lead,
  demandé par le mainteneur : ni maintenant ni abandonné — **en tête du chantier 12**, quand la
  section « Commandes du projet » prend sa forme définitive pour Unity, C# et Kotlin ; d'ici là,
  la refonte ne contient plus de code, donc aucune mutation à jouer. **Quatre défauts sont à
  remonter au Boilerplate** : les autorisations trop larges du modèle, les tests cités mais non
  livrés, `bilan-session.py` (corrigé ici), `mutation.py`.

- **09/12/2026 — PR #148 mergée (`bd3f1b9`), sur le go du mainteneur : l'étape 2 est close.** La
  spec d'interface et l'identité sont amendées hors lignes Unity et Mapbox : 26 lignes, deux
  défauts préexistants, 25 constats d'audit. **Tranché par le mainteneur dans la PR** : toutes
  les feuilles passent à un cran de 55 % ; « Recentrer » est visible aussi quand la carte est
  tournée ; les textes de la suppression de compte et de la session perdue ; la session perdue
  en priorité 4, en avertissement ; le flux réduit (S39) inscrit dans la spec. Le checkout
  principal est à jour. **Restent** : un brouillon d'issue pour les 57 constats d'audit
  renvoyés, à valider par le mainteneur (notes partagées,
  `chantier-9b-etape-2-brouillon-issue-audit.md`) ; `api/README.md` et
  `api/src/arpendo_api/core/version.py` citent encore « priorité 12, spec UX §2.4 », à
  reprendre à l'étape 5 ou avec l'ADR `backend-07` ; la session de relecture à nettoyer.
  L'étape 3 est débloquée, sa session lancée. Toujours ouvertes : la PR #147 des dépendances,
  qui attend le go, et la PR #115, à fermer.

- **09/12/2026 — session de la PR 2 archivée ; point d'étape.** Chantier 9b : étapes 1 et 2
  mergées, étape 3 en cours dans sa session, puis viendront le corps du PRD #4 (étape 4) et les
  issues par `/triage` (étape 5), toutes deux après le merge de l'étape 3. Le chantier 6 bis
  n'est plus à faire avant le MVP : les entrées du flux sont un report inscrit au cadrage §20.
  **Dernière condition de la réserve des neuf ADR : un essai sur un vrai téléphone**, proposé
  par le lead en parallèle de l'étape 3. **Ménage à faire, sur accord du mainteneur** : les
  worktrees des sessions archivées des PR 1 et 2 (`zen-tharp-88f112`, `kind-greider-e16913`),
  les branches locales mergées, et la branche distante `docs/spec-ux-refonte`.

- **09/12/2026 — essai 3 lancé à la demande du mainteneur** : session « Essai 3 — Unity et
  capture sur le Nothing Phone », dans `Arpendo-essai-unity`. Phase A, au bureau :
  build IL2CPP ARM64, rues, hexagones, jeton à chaud, cache disque ; temps de trame à 3 000
  hexagones (seuil 33 ms au 95e centile) ; batterie, sur un seuil à faire valider avant la
  mesure ; TalkBack réel et police à 200 % ; variante B (matériau à soi sur les bâtiments,
  hauteur plafonnée, position monde dans le shader). Phase B, sur le terrain : une journée de
  capture app fermée avec un redémarrage, puis l'analyse du journal — trous, reprise,
  distribution de la marge d'erreur face au seuil de 30 m, justesse des cellules H3. Livrable :
  `COMPTE-RENDU-TELEPHONE.md`, avec un verdict sur la dernière condition de la réserve des neuf
  ADR. Hors essai, restant dus : les prototypes SSE et saisie, la notification de session
  perdue, Sentry.

- **09/12/2026 — PR #150 mergée (`96d5297`), sur le go du mainteneur : les trois PR
  documentaires sont sur `main`.** Les lignes Unity et Mapbox du cadrage, de la spec, de
  l'identité et du chiffrage sont amendées ; relecture close sans constat ouvert. Le checkout
  principal est à jour. **Les documents de référence disent désormais ce que la refonte a
  décidé** ; un repli sur Flutter reviendrait à annuler cette PR. **Laissé ouvert par la PR** :
  le contour des hexagones en sombre, 30 % selon l'étude 03 §2 contre 25 % dans la spec §3.3,
  écrit « écart ouvert » ; l'erreur de jeton Mapbox renvoyée au bandeau 5 (spec §3.2) ; le
  cadrage §15, « panneau partagé avec le flux d'activité » ; les trois replis du §15.2, à
  arrêter au vu de l'essai 3. Les issues #4, #37, #39, #47 et #80 portent des ancres que la PR
  a déplacées : elles passent aux étapes 4 et 5, dont les cartes sont déposées. La PR #115 est
  toujours ouverte, la PR #147 aussi.

- **10/12/2026 — PR #147 mergée ; les PR #132 et #143 sont fermées par le bot, comme prévu.**
  La session des dépendances traite le dégel : #142 est rebasée, CI verte, prête pour le go ;
  #124 et #116 suivront ; #144 apparaît fermée. Session de la PR 3 archivée.
- **11/12/2026 — essai 3, phase A tenue sur le Nothing Phone (1), ARM64** (compte rendu lu par
  le lead : `Arpendo-essai-unity\COMPTE-RENDU-TELEPHONE.md`). **Tenus** : rues,
  hexagones sous les routes, jeton à chaud (même contournement) ; **cache disque**, y compris
  hors ligne ; **30 images/s avec 3 000 hexagones en MSAA 4x**, environ 10 ms de marge ;
  **TalkBack** — texte prononcé, double tap, focus gardé dans une modale — et police à 200 % sur
  l'écran Jeu ; **variante B sans toucher au SDK** — matériau à soi sur le bâti, hauteur
  plafonnée à 15 m, position monde reçue par le shader, toits coupés net à la frontière de la
  tuile. **Batterie** : l'écran livré, rendu à la demande, consomme 1,16 fois Google Maps pour
  un seuil de 1,25 fixé avec le mainteneur ; **la respiration du marqueur ajoute 70 %, pour 10 %
  admis : elle est à retirer**. Constats pour le vrai projet : les hexagones se battent en
  profondeur avec le sol en dézoom (ordonner par file de rendu, estomper le contour) ; h3-java
  demande une tâche Gradle pour sa bibliothèque ARM64 ; le réglage URP propre au projet reste à
  prototyper ; le « Mode jeu » de Nothing OS ajoute un bouton sans libellé que TalkBack parcourt.
  Les trois replis du §15.2 laissés « à arrêter au vu de l'essai 3 » n'ont donc pas à servir.
  **Phase B en cours** : capture app fermée lancée le 11 décembre à 0 h 33, journal à analyser au
  retour du mainteneur ; le verdict sur la réserve des neuf ADR l'attend. Restent dus hors
  essai : les prototypes SSE et saisie, le retour de capture par le relais, Sentry.

- **11/12/2026 — étapes 4 et 5 du chantier 9b lancées à la demande du mainteneur**, en
  parallèle : la réécriture du corps du PRD #4, et celle des neuf issues du socle par `/triage`,
  avec la fermeture de la PR #115. Chacune montre son diff et attend le go avant d'écrire sur
  GitHub. Le lead leur a transmis les résultats de la phase A de l'essai 3 : la respiration du
  marqueur, à retirer, n'est pas encore amendée dans les documents. **Carte déposée pour le
  chantier 11** : README, CONTRIBUTING, description et tags du dépôt. L'essai 3 est suspendu
  jusqu'au retour de marche du mainteneur. **Viendront ensuite** : une PR des suites de l'essai
  (respiration retirée, replis du §15.2 arrêtés, écart du contour à 30 ou 25 %, réserve des
  neuf ADR, compte rendu versé au dépôt) ; puis le découpage en nouvelles issues de ce qu'aucune
  issue ne possède — retrait du socle Flutter, amorçage du projet Unity, premier lot du backend,
  reconfiguration de la pipeline, `mutation.py` en tête.

- **11/12/2026 — étapes 4 et 5 : brouillons prêts, rien n'est écrit sur GitHub.** Étape 4 : le
  nouveau corps du PRD #4 reprend 65 stories (54 réécrites, 8 retirées avec leur numéro gardé,
  2 réécrites en place, la 75 gardée) et 48 passages ; quatre questions au mainteneur. Étape 5 :
  aucune des neuf issues n'est fermée, toutes restent au Socle technique et repassent par
  l'interrogatoire ; #47 et #48 changent de titre ; quatre questions au mainteneur, dont la
  rétention des sauvegardes et la restauration face à un compte supprimé.
  **Relevé de l'étape 5 pour la suite** (notes partagées, `chantier-9b-etape-5-revue.md`) :
  (a) six sujets qu'aucune issue ne possède — le premier lot du backend, l'amorçage du projet
  Unity avec ce que l'essai 3 y ajoute, la reprise puis le retrait du socle Flutter, la
  reconfiguration de la pipeline, **l'issue d'authentification**, les deux pages d'`arpendo.fr` ;
  (b) des écarts entre documents à passer en `/contradiction` — `fail2ban`, actif selon le
  cadrage §13.10 et inutile selon les ADR `backend-04` et `backend-07` ; la migration répétée sur
  la dernière sauvegarde ; les plantages natifs dans Sentry ; (c) des supports restés faux —
  `documents/setup/mapbox.md`, `documents/setup/google-oauth.md`, `api/README.md` et
  `core/version.py`, la section « Périmètre » de `pipeline.config.md`.
- **11/12/2026 — chantier 11 lancé par le mainteneur** : README rédigé, CONTRIBUTING corrigé pour
  s'ouvrir par le refus des contributions extérieures, rien de commité ; la session attend ses
  réponses sur la licence, les visuels, le ton, la description et les tags.

- **11/12/2026 — le chantier 9b est clos : étapes 4 et 5 faites sur le go du mainteneur, et
  contrôlées par le lead sur GitHub.** Le corps du PRD #4 est réécrit en une édition (71 811
  caractères), avec sa ligne au journal de spec ; 54 stories réécrites, 8 retirées en gardant
  leur numéro, 12 et 74 réécrites en place. La PR #115 est fermée et sa branche supprimée. Les
  neuf issues du socle sont réécrites et triées : huit en `needs-interrogation`, #80 laissée en
  `needs-triage` comme son corps l'exige ; #47, #48 et #49 changent de titre. **Tranché par le
  mainteneur** : sept jours d'archives WAL-G plus un instantané par jour de la Storage Box, sept
  gardés, soit quatorze jours au plus ; à la restauration, la procédure supprime de nouveau les
  comptes absents de la base courante. **Les documents de référence, les ADR, le PRD et les
  issues disent maintenant la même chose.** Restent des reliquats documentaires relevés par les
  étapes 4 et 5, à amender avec les suites de l'essai 3 : `fail2ban` (cadrage §13.10 contre
  `backend-04`), cadrage §12.6 contre `client-07`, §13.6 contre `backend-03`, §12.2 contre §4.4,
  trois passages de la spec, l'entrée « Bandeau » du glossaire, les deux guides de
  `documents/setup/`.
- **11/12/2026 — dépendances et README.** PR ouvertes restantes : #116 (rebasée, CI en cours),
  #136 et #139, qui se fermeront au retrait de Valkey et d'`app/`. Chantier 11 : le mainteneur a
  validé la licence (tous droits réservés), les visuels, le ton, la description et dix-sept
  tags ; une relecture indépendante des affirmations du README tourne avant la PR. À relire
  quand l'essai aura conclu : sa ligne « En cours : un essai sur un vrai téléphone ». Arpendo
  n'a pas de `THIRD_PARTY_NOTICES.md`, contrairement aux deux modèles.
- **Prochaine étape, carte déposée** : découper en issues les six sujets qu'aucune issue ne
  possède, par `/vers-issues`, pour que le développement reprenne.

- **11/12/2026 — chantier 11 : PR #152 `docs(readme)` ouverte, prête à relire, non mergée** ;
  elle ne touche que `README.md` et `CONTRIBUTING.md`. La description et dix-sept tags du dépôt
  sont posés sur GitHub après le oui du mainteneur. Une relecture à contexte vierge a relevé
  77 affirmations, 68 établies d'emblée ; les 8 corrections de fond n'ont pas eu de seconde
  relecture, et le rendu du schéma mermaid reste à regarder dans l'aperçu de la PR. Suivi
  possible : un `THIRD_PARTY_NOTICES.md`, que les deux modèles ont. **Dégel des dépendances** :
  #142, #151 (qui remplace #144) et #124 mergées ; #116 verte sur le `main` courant, dernière
  du dégel, attend le go. **Carte déposée** : Refonte 13, le découpage en issues.

- **11/12/2026 — dégel des dépendances clos** : #116 mergée (`076fe73`), après #142, #151 et
  #124 ; seules #136 et #139 restent ouvertes, jusqu'au retrait de Valkey et d'`app/`. PR #152
  du README : CI verte, attend la relecture du mainteneur.
- **11/12/2026 — Refonte 13 lancée par le mainteneur : huit brouillons d'issues pour les six
  sujets**, rien d'écrit sur GitHub (notes partagées, `revue-vers-issues.md`). T1 premier lot du
  backend ; T2 authentification, en deux lots, serveur puis client ; T3 pages d'`arpendo.fr` ;
  T4 amorçage Unity ; T5 et T6 prototypes SSE et saisie ; T7 reprise des cas Flutter puis
  retrait d'`app/` ; T8 reconfiguration de la pipeline. **Ne dépendent pas du verdict de
  l'essai** : T1, le lot serveur de T2, T3. Ordre conseillé : T1 tout de suite, puis le lot
  serveur de T2 et #47, puis T3, le test de #49 et le volet api de #80 ; au verdict, T4, puis T8,
  puis T5, T6 et la reprise de T7. **Arrêt relevé par le lead** : ouvrir le thème « Compte &
  identité » contredit le PRD #4 (« thème par thème, en commençant par Socle technique seul ») ;
  transmis à la session, le mainteneur tranche. **Restera sans issue après cette passe** : les
  CGU, Sentry dans le client Unity, le reste du socle client (stories 20 à 22).

- **12/12/2026 — Refonte 13 faite : huit issues créées, #153 à #160**, contrôlées par le lead
  sur GitHub (labels `enhancement` et `needs-triage`, thème posé). Socle technique : #153 premier
  lot du backend, #156 amorçage Unity, #157 prototype SSE, #158 prototype de la saisie, #159
  reprise des cas Flutter puis retrait d'`app/`, #160 reconfiguration de la pipeline. Compte &
  identité, milestone créé : #154 authentification en deux lots, #155 pages d'`arpendo.fr`.
  **Tranché par le mainteneur** : sortie 2 de l'arrêt — le PRD #4 est amendé, l'authentification
  et les pages passent avec le socle ; #156 à #160 publiées avec le verdict de l'essai pour
  bloqueur ; #80 se trie dès le lot serveur de #154 mergé. Bloqueurs mis à jour dans #47, #80,
  #49, #92, #39, #31 et #48. **Ordre** : #153 d'abord ; puis le lot serveur de #154 et #47 ; puis
  #155, le test de #49 et le volet api de #80 ; au verdict, #156, puis #160, puis #157, #158 et
  la reprise de #159. **Stories du PRD encore sans issue** : Partie 24, Territoire 20, Carte &
  rendu 17, Flux & notifications 9, Socle 7, Compte 2, Exploitation 2 ; plus les CGU, Sentry dans
  le client et les constats de l'essai sur l'écran Jeu.
- **12/12/2026 — ménage fait sur la demande du mainteneur.** Retirés : les trois worktrees des
  sessions archivées (`lucid-wu`, `mystifying-kalam`, `zen-tharp`), huit branches locales et
  cinq branches distantes, chacune après vérification que sa tête est celle d'une PR mergée —
  ou, pour la branche de #115, d'une PR fermée sur décision, au commit vide. `main` local est à
  `076fe73`. **Restent, liés à la session du README encore ouverte** : son worktree
  `relaxed-merkle-3261b1`, les branches `docs/readme`, `claude/sharp-borg-9f7ba4` et
  `claude/relaxed-merkle-3261b1` ; à retirer quand la PR #152 sera mergée et la session
  archivée. **Relevé** : GitHub donne `plecart/arpendo`, en minuscules, pour nom canonique du
  dépôt ; le remote local et `pipeline.config.md` écrivent `plecart/Arpendo`, que GitHub
  redirige. **Carte déposée** : tri et interrogatoire de #153.

- **12/12/2026 — essai 3 terminé : la condition « un essai a tourné sur un vrai téléphone » est
  remplie.** Nothing Phone (1), IL2CPP ARM64. Carte : tout tient, sauf la respiration du
  marqueur, à retirer. Capture : 47 h 10 app fermée sans être tuée par Nothing OS, reprise seule
  96 s après un redémarrage, 5 148 positions datées avec marge d'erreur et `isMock`, cellule H3
  juste sur toutes une fois h3-java contourné en ARM64. **Non mesuré**, sur le choix du
  mainteneur de conclure sans la marche : la marge d'erreur d'un joueur en ville, reportée aux
  premiers tests de jeu. **À retenir pour le jeu** : seul `GnssStatus` (satellites utilisés)
  distingue une position hybride d'un vrai fix GPS ; le seuil de 30 m rejette 63 % des positions
  prises à l'intérieur. **Restent dus** : les autres constructeurs (risque accepté), les
  prototypes SSE et saisie, la notification détachée, Sentry pour `:capture`, le SDK par URL git
  et le réglage URP propre au projet. Compte rendu hors du dépôt
  (`Arpendo-essai-unity/COMPTE-RENDU-TELEPHONE.md`), résumé dans les notes partagées
  (`essai-telephone-phase-B.md`). **La réserve des neuf ADR peut être levée** : c'est l'objet de
  la PR des suites de l'essai, carte déposée. À la main du mainteneur : révoquer les deux jetons
  Mapbox de l'essai.
- **12/12/2026 — PR #152 du README mergée** (`120f50e`). La session propose de corriger les
  renvois vers l'ancienne liste « Ce qui reste ouvert », devenus morts : un commentaire de
  `ci.yml` et les issues #4, #49 et #80. #153 : tri et interrogatoire lancés par le mainteneur.

- **13/12/2026 — #153 triée et interrogée : `ready-for-agent`**, dix décisions écrites dans
  l'issue ; le mainteneur a choisi de n'essayer aucune sauvegarde réelle dans ce lot. La session
  de tri a lancé, à sa demande, **la session PR de #153** (worktree `zen-bhabha-9a4b99`, branche
  `feat/premier-lot-backend`, effort `xhigh` — le barème demandait `max`, qu'une session lancée
  par une autre ne peut pas dépasser). Docker Desktop est à démarrer pour ses tests. **Le
  développement a repris.**
- **13/12/2026 — PR #161 mergée** (commentaire périmé de `ci.yml`), renvois morts corrigés dans
  #4, #49 et #80 par la session du README, qui a supprimé ses branches `docs/readme` et
  `docs/renvois-readme`. Essai 3 : session archivée.
- **13/12/2026 — Refonte 14, suites de l'essai : liste d'amendements prête, rien de modifié.**
  PR de l'essai, environ 470 lignes dont 340 de compte rendu : réserve des neuf ADR levée,
  respiration retirée (cadrage §13.1, spec §3.3, §3.4.1, §15, identité §1.6), positions hybrides
  au cadrage §13.2, ordre de rendu des hexagones à la spec §3.3, compte rendu versé sans les
  empreintes de jeton. Six questions au mainteneur, dont le contour en sombre (30 %) et en
  dézoom. Les dix écarts du 11 décembre partent dans une **seconde PR**, chacun en arrêt.
  **Relecture du lead transmise à la session** : « Aucune animation » au §13.1 dépasse la
  mesure, qui n'écarte que l'animation continue ; la condition Mapbox du `LISEZMOI` doit dire
  le seuil non écrit et la décision du 8 décembre. **Constat** : `COMPTE-RENDU.md` de l'essai 1,
  au dépôt depuis la PR #145, porte deux empreintes de jeton (quatre octets d'un SHA-256, sans
  valeur exploitable) que le balayage du lead n'avait pas relevées ; elles sortent avec cette PR.

- **13/12/2026 — trois PR ouvertes.** **#163** `docs(refonte)`, l'essai sur vrai téléphone
  (18 fichiers, +570 −62) : réserve des neuf ADR levée, respiration retirée, contour sombre à
  30 % et estompé avec la distance, positions hybrides au cadrage §13.2, replis de la spec §15
  arrêtés, compte rendu versé. **#164** `docs(refonte)`, les écarts du 11 décembre (6 fichiers,
  +101 −18), empilée sur #163 : `fail2ban` sorti du cadrage, §12.6 en table de textes, §12.2
  concilié avec le §4.4, encart « Tu peux voler une tuile au même joueur toutes les 3 min. »,
  entrée « Bandeau » du glossaire, `setup/mapbox.md`. Le mainteneur a répondu « Go,
  recommandations » sur toute la liste ; le merge attend son go. **Contrôle du lead sur les deux
  diffs** : périmètre conforme ; aucune adresse réseau, adresse e-mail, chemin personnel, jeton,
  empreinte de jeton, cellule H3 ni coordonnée dans les lignes ajoutées ; la seule position
  citée est publique, la place de la République ; les formulations demandées au §13.1 et au
  `LISEZMOI` y sont. Non relu ligne à ligne contre les documents. **#162**, premier lot du
  backend : PR en brouillon, bloc 1 en cours, session de relecture prête. **Après les merges** :
  `repercussions` lève le bloqueur « verdict de l'essai » de #156 à #160 et du lot client de
  #154, et touche #47 pour `fail2ban`. **Hors mandat, restés sans porteur** : `backend-10`
  « Conséquences », cadrage §11.1, spec §10.2, cadrage §5.2 contre §12.6, `pipeline.config.md`
  « Stack » et « Périmètre » — ces deux derniers relèvent de #160.

- **13/12/2026 — PR #163 et #164 mergées, contrôlées par le lead sur `main` (`d7045fb`)** : la
  réserve des neuf ADR est levée, le §13.1 dit « ni animation de squelette ni animation
  continue », `fail2ban` est sorti du cadrage, l'encart du vol est corrigé, le compte rendu de
  l'essai 3 est au dépôt. **La refonte documentaire est close ; les vingt ADR sont acceptés sans
  réserve.** La passe `repercussions` propose neuf éditions d'issues (#4, #39, #47, #80, #154,
  #156 à #160), dont la levée du bloqueur « verdict de l'essai » ; elle attend le go du
  mainteneur. **Restent dus sans issue pour les porter** : la notification détachée, Sentry pour
  `:capture`, le retour de capture par le relais IPC — à reprendre au prochain découpage.

- **13/12/2026 — session du README archivée** ; son worktree et ses deux branches locales sont
  retirés. `main` local est à `d7045fb`. Restent les worktrees de quatre sessions ouvertes : la
  PR de #153, sa relecture, Refonte 14 et sa passe `repercussions` ; les branches
  `docs/essai-telephone` et `docs/ecarts-11-decembre`, mergées, sont à retirer à la clôture de
  Refonte 14. **Carte déposée** : tri et interrogatoire de #156, l'amorçage Unity.
  **Disponibles ensuite, sur demande** : l'interrogatoire des issues à gestes du mainteneur
  (#36 comptes tiers, #37 alertes de coût, #31 Google Play) ; le découpage de la vague suivante
  du PRD ; le brouillon d'issue des constats d'audit de la spec ; la remontée des quatre
  défauts au Boilerplate.

- **13/12/2026 — les neuf éditions d'issues de la passe `repercussions` sont écrites**,
  contrôlées par le lead sur GitHub : le bloqueur « verdict de l'essai » est levé dans #156 à
  #160 et dans #154 ; #47 n'attend plus `fail2ban` ; #4, #39 et #80 suivent les documents.
  Refonte 14 et sa passe sont archivées par le mainteneur ; leurs deux worktrees et quatre
  branches locales sont retirés, après vérification que leur contenu est sur `main`. Il ne reste
  que les worktrees de la PR de #153 et de sa relecture. **#153** : bloc 1 poussé, vérifications
  vertes, environ +1 045 lignes pour 700 prévues, dans son périmètre ; relecture et bloc 2 en
  cours ; deux points attendront le mainteneur — l'image `postgres` et le texte des refus 426
  et 400. **#156** : passée en `needs-interrogation`, la session de tri attend le mainteneur.

- **13/12/2026 — question du mainteneur : réduire les tests pour accélérer ?** Mesuré sur
  `main` (`d7045fb`) : API, 2 148 lignes de source pour 4 599 de tests, 137 fonctions de test ;
  socle Flutter, 3 665 pour 4 338, 206 tests ; soit 61 % du code produit. Scripts de la
  pipeline : 10 809 lignes pour 606 de tests. CI : 5 à 7 min par run, dont 38 s de tests et
  217 s de build Flutter ; gratuite sur un dépôt public avec les runners standard (documentation
  GitHub lue le 13/12). Seuil de couverture : 85 % sur `api/`. PR #162, bloc 1 : +554 lignes de
  tests pour +491 de reste. **Avis du lead** : ne pas couper en bloc, trier en trois niveaux —
  strict pour les règles du jeu, le contrat d'API, la sécurité et les données ; léger pour la
  colle ; aucun test automatique pour les prototypes, le rendu et la configuration. Le plus gros
  poste à venir est la reprise des cas Flutter en C# (#159, environ trois blocs). **À trancher
  par le mainteneur**, de préférence à l'interrogatoire de #160. **Inscrit dans #160 sur son
  accord** (section « À trancher à l'interrogatoire », écriture relue) ; la question de la
  reprise de #159, qui contredit l'ADR `client-07`, n'est écrite que dans ce registre.

- **13/12/2026 — #156 triée et interrogée : `ready-for-agent`**, contrôlé par le lead (labels,
  brief en commentaire). Dix-sept décisions dans son corps ; estimation, environ trois blocs et
  1 900 lignes, un seul sujet. **Tranché par le mainteneur** : le domaine naît avec la machine
  de démarrage et de version, sortie de #159 ; un jeton public `arpendo-editeur` pour l'éditeur
  seulement, jamais dans l'AAB ; le rappel du 20 octobre 2027 devient un job planifié de la CI ;
  contradiction avec l'ADR `client-06` tranchée par la sortie 2 — `Pont.androidlib` naît avec
  son premier contenu, l'ADR est corrigé en place par la PR de #156. #159, #154, #157 et #39
  amendées. **Deux constats de la session, non revérifiés par le lead** : la carte et les
  gabarits Gradle de l'essai venaient du SDK et n'entrent pas au dépôt public ; Google Play
  exige l'alignement à 16 Ko des bibliothèques natives à partir du 1er février 2027 pour les
  apps ciblant l'API 35 (developer.android.com, lu par la session le 13/12) — #156 le mesure,
  le correctif éventuel est un critère de #39. **À préparer au poste par le mainteneur** : SDK
  .NET 10, Unity CLI 1.1.0 au moins, Hub connecté, module Android de l'éditeur. **Carte
  déposée** : la session PR de #156. #162 : première passe de relecture rendue, bloc 2 en cours.

- **13/12/2026 — session PR de #156 lancée par le mainteneur ; son briefing attend le go.**
  **Ré-estimation : cinq blocs et 3 000 à 3 500 lignes**, contre trois blocs et 1 900 au tri,
  toujours un seul sujet ; le mainteneur tranche au go (`taille-pr`, point 6). Poste : .NET 10
  manque (avant le bloc 3), Unity CLI 1.0.1 à mettre à jour (avant le bloc 1) ; Hub, licence,
  éditeur et module Android présents. Fichiers croisés avec #162 : `justfile`, `ci.yml`,
  `dependabot.yml`, `pipeline.config.md` — rebase si #162 passe avant. Le jeton de l'éditeur
  vit dans un worktree, la build part d'un autre, puisqu'un jeton présent fait refuser la
  construction de l'AAB. **Relevé du lead** : l'ADR `client-03` concentre déjà le TDD sur
  l'assembly du domaine et fait rejouer les mutations du `relecteur` aussi hors du domaine
  (point 6) ; le tri des tests inscrit dans #160 amenderait ce point.

- **13/12/2026 — #156 : PR #165 ouverte sur le go du mainteneur**, bloc 1 en cours, session de
  relecture prête. **#162, bloc 2 poussé** : 286 tests de l'api et 138 de la pipeline verts,
  rejoués par la session ; scan Trivy rapporté par le développeur, non rejoué. Revue de sécurité
  du bloc 2 : aucune vulnérabilité sûre. **Deux points sous le seuil, à ne pas perdre** :
  (1) la clé d'hôte SSH de la Storage Box, que WAL-G pourrait ne pas vérifier — la session la
  dit notée pour #47, mais le corps de #47 ne la porte pas au 13/12 : à contrôler au merge de
  #162, la passe `repercussions` doit en faire un critère ; (2) l'api et le `worker` se
  connectent à la base en superutilisateur, alors que l'ADR `backend-03` suppose un rôle
  applicatif sans `UPDATE` ni `DELETE` sur le journal — aucune issue ne le porte, à inscrire au
  découpage de Partie et Territoire.

- **13/12/2026 — #162 : relecture rendue en trois passes, CI verte sur le `main` courant,
  vérification d'avant-go en cours.** Taille : +2 627 −2 524, pour deux blocs estimés à environ
  1 300 lignes. `gosu` est retiré de l'image `postgres`, qui tourne sous l'uid 999 dans les deux
  composes — contrôlé par le lead dans le diff. **Arrêt ouvert sur la rétention** : le correctif
  du défaut I2 ajoutait `--after`, qui laissait vivre une archive 8 à 9 jours, contre les
  « 7 jours » du cadrage §12.3 et de l'ADR `backend-03`. Deux sorties, toutes deux reviennent à
  la commande de l'ADR : (1a) accepter que chaque redémarrage de `pg-backup` ajoute une
  sauvegarde et rogne la fenêtre de restauration ; (1b) ne sauvegarder au démarrage que si la
  dernière sauvegarde a plus de 24 h, la décision 4 de l'issue changeant de formulation. Avis du
  lead : (1b). Le mainteneur tranche, avec `gosu` et le texte des refus 426 et 400.
- **13/12/2026 — #165, bloc 1 poussé** : le SDK Mapbox se résout par URL git sans retouche, le
  repli n'est pas nécessaire ; 18 tests EditMode. Relecture, passe 1 : aucun bloquant, deux
  importants — la garde de build ne couvrait que `Construire.Aab()`, une build lancée du menu de
  l'éditeur aurait pu embarquer le fichier de jeton, et son câblage n'était pas testé ; corrigés
  dans le bloc 2, avant la première build. Un vide ira à #160 à la clôture : rien ne lie
  `Reglages.cs` au YAML commité. **Risque au poste** : 2,9 Go libres sur C:, à libérer avant la
  build IL2CPP.

- **13/12/2026 — #165, bloc 2 poussé : la première build passe sans toucher au SDK** — AAB
  IL2CPP ARM64 de 36,8 Mio en 392 s ; le prototype « SDK par URL git » est soldé sans repli.
  La garde du jeton refuse désormais toute build du joueur, quelle que soit la voie, mutations
  vues rouges ; elle s'élargit au bloc 3, le SDK acceptant un fichier de configuration dans
  n'importe quel dossier `Resources/`. **Constat pour #39** : aucun jeton de téléchargement
  Mapbox n'est nécessaire, Gradle ne lisant que `google()` et `mavenCentral()`. Un second
  worktree existe hors du dépôt, `Arpendo-156-b`, pour la build et le contrôle du
  verrou : à retirer à la clôture de la PR. Séance du jeton et du verrou imminente.

- **13/12/2026 — #165, blocs 3 et 4 poussés** ; passes de relecture 2 et 3 sans bloquant ni
  important. Bloc 3 : le domaine se teste par `dotnet test` et en EditMode ; la garde du jeton
  couvre tout dossier `Resources/` ; sur les 18 cas Flutter de la machine de démarrage, 4 sont
  repris et 14 abandonnés, chacun avec la décision qui l'écarte. Bloc 4 : `Capture.androidlib`,
  H3 juste sur les six tuiles de l'essai, `libh3-java.so` dans l'AAB, ADR `client-06` corrigé en
  place, `arpendo-editeur` inscrit dans `setup/mapbox.md`. Bloc 5 en cours. La séance du jeton
  et du verrou attend le mainteneur. **Point de sécurité signalé au mainteneur** : un jeton
  secret hérité de l'app Flutter est à révoquer ; le détail et la liste des jetons Mapbox à
  traiter sont dans le fichier des comptes, gardé hors du dépôt.

- **13/12/2026 — #165 : tout le code prévu est écrit**, cinq blocs poussés. Passe 4 : un
  constat important, corrigé — la CI vérifie maintenant que le plugin construit contient
  `libh3-java.so`. Bloc 5 : recettes `just` du client, job `client`, gardes `.meta` et 2 Mio,
  Dependabot, workflow mensuel du rappel du 20 octobre 2027. Seuils de durée de l'ADR
  `client-03` tenus (2 s pour un test du domaine, 9 à 12 s en EditMode à chaud, environ 30 s à
  froid). Restent : la passe 5, le nettoyage d'ensemble, la passe finale ; puis, avec le
  mainteneur, la séance du jeton et du verrou, et celle du téléphone avec la build finale et
  l'alignement à 16 Ko. **#162 attend toujours trois réponses du mainteneur** (rétention,
  `gosu`, texte des refus) ; à merger avant #165, qui se rebasera sur cinq fichiers communs.

- **13/12/2026 — #165 : build finale passée, AAB conforme à 16 Ko** (39,3 Mo, dix bibliothèques
  natives dont `libh3-java.so`, `zipalign -c -P 16` vert) : aucun correctif à porter par #39.
  Passe 5 sans constat ; nettoyage d'ensemble fait (55 fichiers relus, 7 corrigés ; 331
  affirmations, 5 non vérifiées). **Arrêt ouvert** : ADR `client-01`, décision 7 — « seule à
  référencer le SDK », montée « en trois lignes » — contre le code, où `Arpendo.Carte.Tests`
  le référence aussi et où la montée touche cinq lignes ; la session et le lead recommandent la
  sortie 2, une ligne « Corrigé le » dans la PR. Restent au mainteneur : cet arbitrage, la
  séance du jeton et du verrou, le téléphone. Vides rangés pour la clôture, vers #160 : le lien
  `Reglages` ↔ YAML, les fichiers qu'Unity ignore dans la garde `.meta`, l'option « Enter Play
  Mode » sans rechargement du domaine (entrée 9 fois plus rapide, non activée) ; le transport
  HTTP du client reste sans issue.

- **13/12/2026 — #162 prête pour le go de merge** : sortie (1b) appliquée sur la rétention,
  relecture close, CI verte, vérification d'avant-go rendue. **Contrôle du lead sur la tête
  `85230c9`** : 54 fichiers, +2 658 −2 524, tous dans `api/`, `infra/`, la configuration et la
  CI ; état `CLEAN` ; aucun secret, adresse e-mail ni chemin personnel dans les lignes ajoutées
  — les adresses IP relevées sont des plages de documentation ou de test, le mot de passe de
  `.env.example` est un bouche-trou. Le mainteneur doit encore confirmer le retrait de `gosu`
  et le texte des refus 426 et 400. À contrôler après le merge : la clé d'hôte de la Storage
  Box inscrite dans #47. **#165** : contrôle du verrou vérifié (ADR `client-02`, décision 2) ;
  restent le jeton collé par le mainteneur et les rues en Play Mode, puis le téléphone.

- **13/12/2026 — PR #162 mergée (`6bd7916`), issue #153 close : le premier lot du backend est
  sur `main`**, contrôlé par le lead — CI de `main` verte, PR Dependabot #136 (Valkey) fermée
  d'elle-même, `main` local à jour. Livré : Valkey retiré, journal `game_event`, contrôle de
  version par une réponse 426 sur toute route, image `postgres` avec WAL-G, `pg-backup` à
  rétention de sept sauvegardes et sauvegarde au démarrage seulement si la dernière a plus de
  24 h. **Répercussions proposées, en attente du go** : quatre éditions de corps — #47 (deux
  images à publier, variables de WAL-G, **clé d'hôte de la Storage Box à vérifier avant la
  première archive**, tag dans `/version`), #48 (marqueur et ordre de rétention après une
  restauration), #154 et #159 (en-tête `X-Client-Build`, 426 sur toutes les routes). Le rôle
  de base de données restreint reste sans issue, pour le découpage de Partie et Territoire.
  **#165** : séance du jeton soldée — rues affichées, carte centrée, console vide, trois tests
  PlayMode verts avec le vrai jeton ; défaut révélé, quatre fichiers suivis qu'Unity réécrit à
  l'ouverture de l'éditeur, en cours de correction ; puis le téléphone ; conflit avec `main`
  sur quatre fichiers, à résoudre par rebase. **Quatre nouvelles PR Dependabot** : #166 à #169.

- **13/12/2026 — #153 entièrement close.** Les quatre éditions de `repercussions` sont
  écrites (#47, #48, #154, #159), contrôlées par le lead ; la clé d'hôte de la Storage Box est
  bien dans #47. Les sessions de #153 sont archivées ; leurs worktrees et leurs branches, locales
  et distante, étaient déjà retirés par la session de tri. Le remote local pointe désormais sur
  `plecart/arpendo`, en minuscules ; seul `.claude/pipeline.config.md` écrit encore
  `plecart/Arpendo` — une ligne à aligner, de préférence dans #160. Restent ouverts : la PR #165
  avec ses deux sessions et ses deux dossiers hors dépôt (`Arpendo-156-b`, `Arpendo-156-c`), et
  les PR Dependabot #166 à #169.

- **13/12/2026 — #165 rebasée sur `main` et sortie du brouillon** (tête `7421599`, 31 commits,
  quatre conflits avec #162 résolus, relance de relecture sans constat). Séances du mainteneur
  faites : jeton, verrou, réouverture de l'éditeur sans fichier sali, téléphone (test H3
  instrumenté vert, d'après le corps de la PR). Les entrées passent par l'Input System seul.
  **Contrôle du lead sur le diff et le corps de la PR** : 163 fichiers, +9 543 −24, dont 109
  sous `client/Assets` et 24 sous `client/ProjectSettings` ; aucun secret, adresse, chemin
  personnel ni identifiant d'appareil ; aucun fichier du SDK Mapbox ni fichier de jeton ; un
  seul binaire, `gradle-wrapper.jar`, la distribution Gradle étant épinglée par sa somme
  SHA-256 ; `client/android/gradle.properties` ne porte qu'un réglage Kotlin. Non relu : le code
  lui-même. Restent : le premier run de la CI avec le job `client`, le `verificateur`, le go de
  merge, puis un `workflow_dispatch` du rappel du SDK.

- **13/12/2026 — PR #165 mergée (`1ee286a`), issue #156 close : le client Unity est sur
  `main`**, dans `client/`. Le rappel du SDK a tourné une première fois sur le runner, vert.
  **CI de `main` rouge au merge** (run 49108202576) : l'étape de build Flutter a reçu un 429 de
  Maven Central, la même panne passagère que sur #163 ; les jobs `client` et image sont verts ;
  le lead a relancé le job en échec. Répercussions proposées, en attente du go : une ligne de
  journal dans #39 (alignement à 16 Ko tenu, aucun jeton de téléchargement), quatre critères
  dans #160 (porte `Reglages` ↔ YAML, `garde-meta`, Input System et Enter Play Mode, adb à deux
  entrées sous Windows). **Laissés au mainteneur** : le propriétaire du transport HTTP du client
  — avis du lead, une issue neuve pour les stories 20 à 22 au prochain découpage, plutôt que
  #154 ou #159 ; `PackageManagerSettings.asset`, à suivre ou à ignorer — question technique, à
  trancher sur la documentation d'Unity. **Reliquat** : l'ADR `client-01` est corrigé en place,
  mais le guide des ADR ne prévoit toujours la correction en place que pour le statut, les
  renvois et les citations ; à compléter, de préférence avec #160.

- **13/12/2026 — `main` est vert à `1ee286a`** : la relance du job en échec est passée, les
  quatre jobs de la CI sont verts. Cycle de #156 clos par sa session : répercussions écrites
  dans #39 et #160 (contrôlé), session de relecture archivée, dossier B et journaux supprimés par
  elle sur l'accord du mainteneur. Ménage du lead, sur « nettoie tout » : branche distante
  `feat/amorce-client-unity` supprimée après vérification de sa tête. **Restent** : la session
  PR de #156, que l'application refuse d'archiver tant qu'un de ses processus de fond vit ; son
  worktree et ses deux branches locales ; le dossier vide des journaux, tenu par ce processus.
  Le lead lui a demandé d'arrêter ce qu'elle a lancé. **Les deux fondations sont posées : le
  premier lot du backend (#153) et le client Unity (#156).** Issues débloquées : #154 (lot
  serveur) et #47 côté backend ; #160, puis #157, #158 et #159 côté client.

- **13/12/2026 — ménage terminé.** Le verrou du dossier des journaux et le refus d'archivage
  venaient d'une commande `grep`, réécrite par le hook `rtk`, bloquée depuis le bloc 3 sous le
  processus de la session de #156 ; la session a arrêté elle-même ses cinq processus, puis
  supprimé le dossier. Session archivée ; worktree et branches retirés — git a buté sur des
  chemins trop longs du cache Unity, le reste du dossier est parti par son chemin long. Il ne
  reste aucun worktree ni aucune branche hors `main`, ni aucune session liée ouverte.
  **État pour la suite** : quinze issues ouvertes, huit en `needs-interrogation`, sept en
  `needs-triage`, aucune prête ; `pipeline.config.md` décrit encore Flutter et range les
  domaines sous `app/lib/` — **#160 passe seule, avant toute vague parallèle** ; carte de son
  tri déposée. Vague conseillée ensuite : #154 (lot serveur), #157, #158, puis #159 ; #47 attend
  la passe 2 des secrets. Ce registre est versé au dépôt par une PR de documentation ; la
  session lead qui l'a tenu s'arrête là.
