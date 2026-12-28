# Contrat des six directions

Même contenu, mêmes données, mêmes tailles pour les six : ce qui change est le dessin, rien d'autre.
Le mainteneur compare écran par écran ; un écran manquant ou un texte inventé fausse la comparaison.

## Ce qui est fixe

- Le logo et le signe : `documents/assets/signe-arpendo.svg`, `logo-arpendo.svg`. Tracé intact. Taille, emplacement et
  couleur (dans la palette de marque) libres.
- Les couleurs : palette de marque (clair `#FDFBF6 #F1EDE2 #1A1D18 #5C6157 #C7C3B5 #123D1E #052D11 #E8EFE9 #B3261E
  #7A4F00` ; sombre `#1A1E1A #101310 #EDEAE0 #9CA096 #3A403A #C9F7BE #D2F8C8 #23331F #F2B8B5 #F5C77E`) et les dix
  couleurs des joueurs (1 `#E9878A`, 2 `#BD3216`, 3 `#A6841D`, 4 `#97C425`, 5 `#007559`, 6 `#56C4CA`, 7 `#3B6DF4`,
  8 `#BE85F9`, 9 `#773B95`, 10 `#EB31A5`). Teintes intermédiaires obtenues par mélange ou transparence de ces
  valeurs : permises. Une nouvelle famille de teinte : non. Leur **dosage**, leur **emplacement** et les **surfaces**
  qu'elles couvrent sont libres.
- Les fonctions, les textes, le sens des textes juridiques. Aucun écran, bouton, onglet, chiffre, slogan ou
  illustration qui ajouterait une fonction ou une information. Aucun emoji.
- Le bouton Google : logo « G » intact, libellé « Se connecter avec Google », fond blanc, `#F2F2F2` ou `#131314` selon ses
  règles de marque ; rayon libre. Le logo : `client/Assets/Arpendo/Client/Interface/Images/logo-google.png`.
- L'attribution Mapbox, visible sur la carte : logo « mapbox », « © Mapbox », « © OpenStreetMap », « Improve this map »
  (le logo se recadre dans `captures/telephone/jeu-repos-sombre.png` ou `jeu-repos-clair.png`).

Tout le reste — composition, typographie, espacements, bordures, rayons, ombres, dégradés, conteneurs, icônes, textures,
mouvement, style du fond de carte — peut transgresser n'importe quelle règle du projet, si l'écran y gagne.

## Le fichier rendu

`directions/<id>/direction.html`, un seul fichier autonome (aucune ressource externe, polices et images en `data:`), produit
par `python outils/assembler.py directions/<id>/source.html directions/<id>/direction.html`.

- Sans paramètre : une planche qui montre tous les écrans, clair et sombre, avec le nom de la direction.
- Avec `#ecran=<nom>&mode=<clair|sombre>` : CET écran seul, qui remplit exactement la fenêtre, sans marge ni légende. C'est
  ce que capturent le jury et la page finale. Le script lit `location.hash` au chargement et sur `hashchange`.
- Les animations se jouent à l'ouverture de la planche et respectent `prefers-reduced-motion` ; avec `#ecran=`, l'état
  FINAL s'affiche tout de suite.

Police à 200 % : ajouter `&police=200` doit doubler les textes d'interface de l'écran sans rien couper (la page défile).

| `ecran` | Fenêtre | Contenu |
|---|---|---|
| `connexion` | 360 × 800 | Écran Connexion, au repos |
| `pseudo` | 360 × 800 | Choix du pseudo, « Théo » saisi et disponible, clavier fermé |
| `accueil` | 360 × 800 | Accueil au repos, durée « 24 h » |
| `couleur` | 360 × 800 | Feuille du choix de la couleur, par-dessus l'Accueil ; bleu choisi, brique et ocre prises |
| `jeu` | 360 × 800 | Écran Jeu en partie |
| `partie` | 360 × 800 | Feuille Partie, onglet Joueurs, par-dessus la carte |
| `inviter` | 360 × 800 | Feuille Partie, onglet Inviter |
| `parametres` | 360 × 800 | Modale Paramètres, ouverte depuis la partie |
| `cgu` | 390 × 844 | Page CGU, première vue mobile |
| `cgu-bureau` | 1440 × 900 | Page CGU, première vue bureau |
| `suppression` | 390 × 844 | Page de suppression du compte, mobile, section de confirmation visible |
| `suppression-bureau` | 1440 × 900 | La même, bureau |

**Une seconde taille compte autant : 461 × 1024.** Le téléphone du mainteneur affiche 461 × 1024 dp (densité 375, son réglage de
taille d'affichage) ; un téléphone courant, 411 × 914. L'app d'aujourd'hui, dessinée pour 360 × 800, y laisse toute la place en
plus dans un seul trou. Chaque écran d'app doit donc se tenir aussi à 461 × 1024 : l'espace gagné va au dessin ou au contenu,
jamais à un vide. `python outils/capturer_directions.py <id> --taille 461x1024` les capture.

1 px = 1 dp. Écran d'app : barre d'état Android 24 dp en haut (heure 11:42, réseau, batterie), barre de gestes 24 dp en bas ;
le contenu ne passe pas dessous, le fond si. Cible tactile : 48 dp au moins. Les deux pages web défilent en entier.

## Les textes et les données

Textes de l'app : `client/Assets/Arpendo/Domaine/Interface/Textes.cs` (Connexion, pseudo, Accueil, couleur) — les reprendre mot
pour mot. Pages : `infra/site/cgu.html` et `suppression-du-compte.html`, texte intégral. Les éléments de chaque écran :
`documents/reference/02-specification-ux.md` §4, §4.1, §5 à §5.3, §7 à §7.4, §8 ; `documents/maquettes/claude-design-v2/`.
En cas d'écart entre la maquette et la spec, la spec dit QUOI montrer ; personne ne dit COMMENT.

- **accueil** : icône Paramètres en haut à droite ; signe, « Arpendo », « prends du terrain » ; bloc « Rejoindre une partie »
  (champ code vide, aide, « Rejoindre ») ; « ou » ; bloc « Créer une partie » (« Durée de la partie », « 24 h », curseur à huit
  crans 30 min / 1 h / 2 h / 4 h / **24 h** / 48 h / 1 semaine / 1 mois ; encart « La partie démarre tout de suite et se termine
  le 28 décembre à 11 h 42. Tu peux voler une tuile au même joueur toutes les 5 min. » ; « Créer une partie »).
- **couleur** : « Choisis ta couleur », aperçu de trois hexagones, dix pastilles, « Entrer dans la partie ».
- **jeu** : le joueur est Théo, bleu (7), au centre. En haut à gauche : hexagone bleu, « 124 hex · 12 400 pts », pastille
  « ↑ +100 » ; à droite « 2 j 04 h ». En bas : dernière activité « Chloé rejoint la partie. » (pastille magenta), bouton
  Recentrer, bouton « Partie » (icône seule aujourd'hui), attribution Mapbox. Marqueur du joueur au centre :
  `documents/assets/marqueur-face.svg` (redessinable : une capsule, sans visage).
- **partie** : onglets « Joueurs », « Inviter », icône Paramètres ; « 5 joueurs · fin dans 2 j 04 h » ; « hex · pts » ; Alice
  (émeraude) 312 · 31 200, dernière capture il y a 2 h ; Bob (ocre) 268 · 26 800, il y a 40 min ; Théo (toi) (bleu) 124 ·
  12 400, il y a 6 min ; Chloé (magenta) 96 · 9 600, il y a 3 h ; Nour (cyan) 41 · 4 100, hier ; « Le classement se
  met à jour à chaque capture. Personne ne voit la position de personne. »
- **inviter** : « Donne ce code à tes amis pour qu'ils rejoignent la partie. », `K7MQ4P`, « Le code reste valide pendant toute
  la partie. », « Copier le code », « Partager ».
- **parametres** : « Paramètres » ; pastille bleue, « Théo », « compte Google · theo@gmail.com », « Ton pseudo est définitif. » ;
  « Permissions », « Tout est autorisé. » ; « Informations » : « Version 1.0.0 », « Politique de confidentialité »,
  « Conditions d'utilisation », « Supprimer mon compte depuis le web » ; « Cette partie » : « Quitter la partie ».

## La carte

`python outils/carte.py --style mon-style.json [--sombre] --sortie …` repeint la **vraie** carte capturée sur le téléphone, avec les
territoires du scénario commun en perspective. Lire sa docstring : couleurs du fond, opacités, contours, liseré, maille, et une
API Python pour les trames, courbes ou dégradés. Le rendu que demande la spec d'aujourd'hui : `outils/kit/carte-spec-clair.png` et
`carte-spec-sombre.png`. Ne pas changer les territoires. Exporter en `.webp`, 1080 de large. Tout effet de carte doit pouvoir se
faire dans un shader URP mobile sans éclairage ; dire comment dans les notes.

## Polices

Aucun téléchargement. Peuvent s'embarquer en `data:`, toutes libres (OFL ou Apache) et déjà sur le poste :

- `client/Assets/Arpendo/Client/Interface/Polices/` : Roboto Regular, Medium, SemiBold, Bold ; Roboto Mono Medium ; Phosphor (icônes)
- `E:/Projets/Badge Mie/node_modules/@expo-google-fonts/` : Inter, Space Grotesk (toutes graisses)
- `.claude/skills/schema-architecture/rendu/polices/` : Manrope variable, Shantell Sans variable (tracé à la main)
- `E:/Projets/Hexa word extract/app/src/main/res/font/` : Chakra Petch Regular, SemiBold
- `E:/Projets/Wizard-Army/web/static/web/fonts/` : Cinzel
- `C:/Users/pacom/AppData/Local/Microsoft/Windows/Fonts/` : Lato (Light à Bold, italiques), Ubuntu Mono
- `C:/Users/pacom/.claude/skills/synced/5f9c1cec-4ee3-477e-9e94-ed8b32bb7c08_2f10905d-3e00-43ae-af65-03f807491f6d/morning/assets/fonts/` : Fraunces 600

Jamais une police de Windows (Georgia, Bahnschrift…), non redistribuable. Une direction qui en voudrait une autre la nomme dans
ses notes (libre, avec son lien) et dessine avec la plus proche de cette liste. Attention : Inter, Space Grotesk et Fraunces sont
des réflexes d'IA ; les choisir se justifie.

## Les notes

`directions/<id>/notes.md`, en français simple, dans cet ordre : le parti pris en trois phrases ; ce que chaque écran change et
pourquoi (cause racine visée) ; **le tableau des règles transgressées** (règle, document et §, ce qu'on gagne, ce qu'on perd,
variante si la lisibilité ou l'accessibilité y perd) ; les § à amender ; les issues ouvertes touchées ; la faisabilité UI Toolkit
et shader ; ce qui n'a pas pu être vérifié.
