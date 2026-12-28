# Audit visuel — état

Démarré le 27 décembre 2026. Fichier relu au démarrage : reprendre à la première phase non faite.

## Valeurs d'origine à rétablir (notées avant tout geste)

| Quoi | Valeur d'origine | Rétabli ? |
|---|---|---|
| `game.ends_at`, partie KDDNJF (`infra-postgres-1`) | `2026-12-28 12:32:06.971027+00` | modifié à 13 h 53, **rétabli** et relu en base par la session à 13 h 57 et 14 h 11 |
| Thème du téléphone (`cmd uimode night`) | `no` | rétabli, relu par la session à 14 h 11 |
| `settings get global stay_on_while_plugged_in` | `2` (déjà « usb ») | rétabli, relu par la session à 14 h 11 |

Vérifié avant de commencer : aucun code de `api/src` n'écrit `ended_by_timer` ; la partie n'est
filtrée que par `ends_at > now` (`participation.py`). Remettre `ends_at` suffit donc à la rétablir.

## Phases

| Phase | État | Fichiers |
|---|---|---|
| 1a téléphone | **fait** (41 images) | `captures/telephone/` |
| 1b banc Unity | **fait** (154 images), worktree supprimé | `captures/unity/` |
| 1c site et maquettes | **fait** (72 images) | `captures/site/`, `captures/maquettes/`, `outils/capture.py` |
| 2 critique à l'aveugle | **fait** : 10 critiques, 139 constats | `critiques/` |
| 3 références | **fait** | `references/` |
| 4 réfutation | **fait** : 7 causes racines (`causes-racines.md`, `phase4.json`), expérience sur le §1 | `refutation/` |
| 5 directions | **fait** : a Relevé, la carte dépliée ; b Emprise ; c Plateau ; d Maquette ; e Balisage ; f Tirage | `directions/` |
| 6 jury et correction | **fait** : 3 avis, 6 corrections (`jury/phase5-6.json`) | `jury/`, `directions/` |
| Livrables | **faits** le 27 décembre à 20 h 15 ; se régénèrent par `outils/page_finale.py` et `outils/rapport.py` | `index.html`, `rapport.md` |

## Préparé pour la suite

- `outils/carte.py` : repeint la vraie carte du téléphone avec des territoires en perspective ; `outils/kit/carte-spec-*.png`, le rendu que demande la spec.
- `outils/assembler.py`, `outils/capturer_directions.py` ; `directions/CONTRAT.md` : écrans, textes et données communs aux six directions.

## Hypothèses prises à la place du mainteneur

- Les « corrections par l'auteur » de la phase 6 sont faites par un agent neuf du même modèle, qui relit son parti pris et son fichier : un agent de workflow ne survit pas à sa tâche.
- Les phases 2 et 3 tournent ensemble : elles ne dépendent pas l'une de l'autre.
- Aucune police téléchargée : l'accord ne couvre pas les téléchargements. Les directions dessinent avec les polices libres déjà sur le poste.
- Les critiques de la phase 2 ne sont pas prévenus de l'hypothèse sur le §1 de « Relevé » : s'ils y arrivent seuls, c'est une preuve ; elle est testée en phase 4.

## Actions refusées ou en repli

- 1a : le pincement de zoom n'a pas pu être simulé (« Permission denied ») ; le double appui ne zoome pas. Les autres niveaux de zoom ne sont pas vus.
- 1a : la feuille « Joue prudemment » ne s'affiche plus pour ce compte ; vue au banc Unity.
- 1a : à 13 h 48, l'agent a trouvé le téléphone en thème sombre et `stay_on` à 0, alors que la session avait lu `no` et `2` à 13 h 46 : autre chose que l'audit a pu y toucher. Les valeurs de 13 h 46 ont été rétablies.
- 1a : un appui sur « © Mapbox » a ouvert Chrome sur le téléphone ; un onglet peut y rester. Gboard a retenu le faux code XY2XY3.
- 1a : en listant les processus, la sortie a montré un jeton d'accès Unity Hub (ligne de commande de l'éditeur d'une autre session). Ni utilisé ni recopié, mais présent dans la transcription locale de l'agent.
- 1a : batterie du téléphone à 7 %.
- 1c : le bouton Google et les réponses de l'API de la page de suppression sont des bouchons.

## Rectifié par la session

- **« L'app est 22 % trop petite » est faux** (constat 05-8, repris par les réfutations). Mesuré : l'app dessine à 2,344 px par dp ; le téléphone a une densité forcée de 375, soit 375 / 160 = 2,344 ; sa densité physique est de 403. L'app suit donc exactement l'échelle d'Android. Le téléphone affiche 461 × 1024 dp, l'écran de référence de la spec 360 × 800 : c'est la composition qui ne sait pas employer la place en plus.

## Fin

- Coupures de la session à 15 h 27, 16 h 53 environ et 19 h 42 : les agents ont repris leur propre dossier, rien n'a été refait de zéro. La correction de « c » s'est faite en deux fois.
- Relu à la fin : `git status` ne montre que `documents/audit-visuel/` et le fichier non suivi présent au départ.
- Docker était arrêté à la reprise de 16 h 33 ; `ends_at` avait été relu juste à 14 h 11.
- Le dossier pèse environ 330 Mo, presque tout en captures : ne pas le commiter tel quel.
- 27 décembre au soir : `catalogue.html` (par `outils/catalogue.py`), 16 éléments à garder ou à jeter en images, à la demande du mainteneur. Ses choix reviennent en texte collé dans la conversation.
- 27 décembre, 23 h : choix rendus (`choix-du-mainteneur.md`), direction « g » dessinée (`directions/g/`), page de relecture `proposition.html`. On attend ses retours, écran par écran.
- 28 décembre : deuxième tour (`proposition.html` ; la première version est `proposition-1.html`). Validés : connexion, joueurs, pages web, pion plein, tuiles sans ligne. On attend le reste.
- 28 décembre : troisième tour (`proposition.html` ; le deuxième est `proposition-2.html`). Paramètres validés.
- 28 décembre : quatrième tour (`proposition.html` ; le troisième est `proposition-3.html`). Restent l'accueil, le pseudo et l'avertissement.
- 28 décembre : dessin validé, relecture dans `relecture-finale.md`. Suite : ses décisions sur la relecture, puis les cas restants, les amendements et les issues.
- 28 décembre au soir : corrections de la relecture appliquées au dessin (voir la suite dans `relecture-finale.md`), page finale `proposition.html`.
- 28 décembre, clôture : #214, #215 et #193 sont repassées en `needs-triage` avec un renvoi vers `relecture-finale.md`. Suite dans une session neuve : version légère du dossier, amendements, issues. Reste à dessiner : l'onglet « Activité » et les cas d'erreur, d'attente, hors ligne et de texte agrandi.
