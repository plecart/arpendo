# Direction b — « Emprise »

La version audacieuse, corrigée une fois après l'avis du jury (§9). Fichiers : `source.html` (la
source), `direction.html` (le fichier assemblé), `peindre_carte.py` (le dessin de la carte),
`carte-clair.webp`, `carte-sombre.webp`, `mapbox-sombre.png` (le logo, employé dans les deux modes ;
`mapbox-clair.png` ne sert plus). Captures : `captures/directions/b/`, 64 images : 24 aux tailles du
contrat, 16 à 461 × 1024, 24 avec la police à 200 %.

Quelques mots employés partout :

- **dp** : l'unité de taille d'Android. Sur les captures, 1 dp = 1 px de la page.
- **Aplat** : une surface d'une seule couleur unie.
- **Masse** : ici, un grand aplat fait de tuiles hexagonales géantes, qui entre par un bord de l'écran.
- **Lisière** : le bord en dents de cette masse. C'est le contour d'un territoire, vu de très près.
- **Encre** : le presque-noir de la palette (`#1A1D18`). **Papier** : son presque-blanc (`#FDFBF6`).
- **Bord à bord** : la surface touche les bords de l'écran, sans marge.
- **Graisse** : l'épaisseur des lettres (500 = normale, 800 = très grasse).
- **Voile** : la couche sombre posée sur l'écran du dessous quand une feuille s'ouvre.
- **Contraste** : l'écart de clarté entre deux couleurs. Il faut 4,5 pour lire un texte, 3 pour voir un
  bouton ou un gros titre (règle WCAG, la norme d'accessibilité du web).

## 1. Le parti pris en trois phrases

L'interface est un territoire vu de très près : sur chaque écran, une seule masse de tuiles géantes
entre par un bord et prend la place, comme un joueur prend du terrain. Cette masse est au vert
d'Arpendo tant qu'on n'est pas en partie ; en partie, la couleur du joueur tient la carte, et elle
ne sort de la carte qu'à un seul endroit à la fois : le bord du bandeau, ou l'en-tête d'une feuille.
Les mots s'écrivent gros et gras, en bas de casse, directement sur la masse, et tout le reste se
tait : fond uni, angles nets, aucun dégradé, aucune ombre, aucun gros chiffre.

Ce qu'on doit retenir après un coup d'œil dans la rue : **une lisière en dents**, et **la tuile d'à
côté, encore libre**, dessinée au contour. Ce sont les deux seuls motifs de la direction, et ils
viennent du jeu : le premier est un territoire, le second est ce qu'on a envie de prendre.

### Ce qui vaut pour tous les écrans

- **Une seule taille de tuile.** Sa largeur vaut 40 % de la largeur de l'écran (144 dp à 360, 184 dp à
  461). Elle grandit avec l'écran.
- **Une seule couleur vive à la fois.** Vert `#123D1E` avant la partie (en sombre `#24502E`, soit
  90 % de ce vert et 10 % de `#C9F7BE`). Couleur du joueur pendant. Jamais les deux sur le même
  écran, sauf la feuille de la couleur, qui est le moment du passage.
- **La part de l'écran couverte** (mesurée sur les captures claires, à 360 × 800) : vert, Connexion
  59 %, Pseudo 66 %, Accueil 48 %, CGU mobile 23 %, CGU bureau 35 %. Bleu du joueur : feuille de la
  couleur 16 %, feuilles Partie, Inviter et Paramètres 8 à 9 %. Écran Jeu : 17 % d'encre (bandeau,
  bouton « Partie », bande du bas) ; le bleu y est tout entier sur la carte. Aujourd'hui le vert pèse
  0,5 à 5,6 % (cause 1).
- **L'échelle des tailles**, en dp : 11 (mentions sur la carte), 13 (données du classement), 14 et 15
  (phrases secondaires), 16 (texte courant), 17 et 22 (intertitres, onglets), 20 (score), 28 à 43
  (titre d'une feuille, pseudo saisi, code de partie), 83 (le titre géant de la Connexion et du
  Pseudo). Le titre géant vaut 23 % de la largeur de l'écran : 106 dp à 461. Le score passe de 20 à
  26 dp et les deux titres de l'Accueil de 22 à 32 dp entre 360 et 461 de large.
- **La police** : Manrope, en deux graisses, 500 pour lire et 800 pour les titres. Le logotype
  « Arpendo » garde son tracé d'origine, en Roboto : le contrat l'impose.
- **La grille** : une marge de texte de 24 dp à gauche et à droite ; les masses, les bandeaux, le
  code de partie et la ligne « toi » du classement vont bord à bord. Tout est aligné à gauche.
- **Le vide** : la masse n'a plus de traits fins à l'intérieur ; c'est un aplat. La place qui reste
  est prise par le titre géant (Connexion, Pseudo) ou dessinée par la lisière et la tuile libre
  (Accueil).
- **Les contrôles** : angles droits, aucun rayon. Un bouton d'action est un rectangle plein, à
  l'encre sur le papier, en papier sur la masse. Un champ a un contour de 2 dp à l'encre. Un bouton
  éteint est une dalle pâle sans contour, plus légère que le champ qui le débloque. Hauteur : 56 dp
  sur un écran de 800 de haut, 68 dp sur un écran de 1024.
- **« Joueur » a une seule forme : l'hexagone** (pastilles, classement, identité, score, pion, puces
  du site).
- **Le voile** prolonge la masse de l'écran qu'il couvre : vert sombre sur l'Accueil, encre sur la
  carte, qui passe alors en gris. La seule couleur vive qui reste est celle de la feuille.

### La carte

Elle part de la vraie carte capturée sur le téléphone (`outils/carte.py`, territoires communs).

- **Le fond** : la rue et le sol ne font qu'un réseau clair (`#FDFBF6` et `#F3F0E6`), le bâti est un
  relief discret (toit `#E2DED1`, mur `#CBC7B9`), l'eau se voit (`#A9B1C4`, contraste 1,88 avec le
  sol). En sombre : sol `#161A16`, rue `#101310`, toit `#262B26`, mur `#343A34`, eau `#1F3260`.
- **Un territoire est un aplat posé sur la ville.** Chaque point de l'image prend la tuile que le
  regard atteint au sol derrière lui, toits et murs compris. La limite d'un territoire est donc une
  ligne droite, d'un seul trait, qui passe par-dessus les immeubles. Avant la correction, chaque
  toit prenait la tuile qu'il couvre, et les immeubles déchiquetaient la limite.
- **Les tons** : toits à la couleur exacte, sol et rues dans la même couleur mêlée à 20 % de papier
  (26 % de nuit en sombre), murs plus foncés. La rue ne coupe plus le territoire.
- **Les tuiles se comptent** : un joint fin, clair, entre deux tuiles du même joueur.
- **La limite est une bande à l'intérieur du territoire** : 3 dp, la couleur foncée de 42 % en clair,
  éclaircie de 42 % en sombre. Contraste de cette bande avec le sol libre, pour les dix couleurs :
  4,06 au moins en clair, 5,57 au moins en sombre.
- **« C'est à moi » se voit avant « c'est à qui »** : mon territoire seul a une bande plus large
  (4,5 dp) doublée d'un filet clair de 2 dp. L'en-tête des feuilles porte exactement ce bord.
- **La tuile à prendre** : une tuile libre qui touche mon territoire porte un seul contour à ma
  couleur, en retrait de son bord (contraste 3,94 en clair, 3,92 en sombre). Les autres tuiles
  libres ne portent plus rien : l'app n'a pas à connaître des tuiles que personne ne possède.
- **Le pion** : une capsule de 40 × 66 dp, contour à l'encre, corps clair, et l'hexagone du joueur
  en haut. Il se lit sur son propre territoire, de jour comme de nuit.

### Le mouvement

- **La prise** (montrée sur la planche) : à l'arrivée d'un écran, les tuiles de la masse se posent
  l'une après l'autre depuis le bord par lequel elle entre. Chaque tuile passe de 72 % à 100 % de sa
  taille en 340 ms, avec 55 ms d'écart entre deux rangs ; la tuile libre et le bord paraissent
  ensuite, en 400 ms. Si le téléphone demande moins de mouvement, rien ne bouge.
- **D'un écran à l'autre** (décrit, non montré) : la masse ne disparaît pas. Entre Connexion, Pseudo
  et Accueil, seules les tuiles qui changent sont prises ou rendues ; le signe glisse à sa place.
- **Choix de la couleur** : toucher une pastille repeint les trois tuiles géantes, une par une
  (120 ms d'écart). « Entrer dans la partie » : elles montent et deviennent le bord du bandeau.
- **Sur la carte** : une tuile capturée se remplit depuis son centre en 200 ms, puis sa bande se
  trace. C'est la même animation que la prise, en petit.
- **Une feuille** monte avec sa lisière en 240 ms, pendant que la carte perd sa couleur.

## 2. Ce que chaque écran change, et pourquoi

| Écran | Ce qui change | Cause racine visée |
|---|---|---|
| **Connexion** | La masse verte descend du haut et couvre 59 % de l'écran. « prends du terrain » y est écrit sur trois lignes, en géant (83 dp à 360, 106 dp à 461), posé juste au-dessus de la lisière. Sous la lisière, une tuile libre au contour. Le signe et le logotype restent petits, en haut à gauche. | Cause 1 (rien n'est peint) : l'écran était beige à 91 %. Cause 3 : le trou de la moitié de l'écran devient la masse et son titre. Cause 4 : un seul texte domine. |
| **Pseudo** | Même masse, même voix : « Choisis ton pseudo » en géant, sur trois lignes. Le pseudo saisi est écrit dessous, sur un trait épais, sans boîte. Le verdict « Théo est disponible. » et le bouton sont sur le papier, sous la lisière. Clavier ouvert, la masse se tasse : c'est elle qui absorbe la place, pas le contenu. | Causes 1 et 3. Le dessin du Pseudo n'est plus une exception : il est le décor commun. |
| **Accueil** | Deux moitiés nettes. En haut, sur le papier : la marque, puis « Rejoindre une partie ». En bas, « Créer une partie » est écrit sur la masse verte, qui monte d'une marche vers la droite. Le mot « ou » se tient dans la tuile libre, à gauche de la marche. Le curseur a un pouce hexagonal. À 461 × 1024, les deux titres, les champs et les boutons grandissent, et l'air entre les blocs aussi : la place en plus va au contenu. | Cause 3 : plus de trou autour du logo. Cause 4 : les deux choix n'ont plus le même poids ni la même couleur ; un seul bouton plein au repos ; le bouton éteint pèse moins que le champ. Cause 1. |
| **Couleur** | Trois tuiles géantes à la couleur choisie débordent du haut de la feuille : c'est l'aperçu, et c'est la première fois que la couleur du joueur prend l'écran. Derrière, l'Accueil est couvert d'un voile vert sombre. Les dix pastilles sont dix hexagones en nid d'abeille. Une couleur prise est pâlie, cernée et barrée ; la couleur choisie a un double contour et une coche. La feuille prend la hauteur de son contenu. | Cause 3 : 387 px vides sous les pastilles. Cause 7 : on choisissait un rond, on possédait des hexagones. Cause 1 : l'aperçu faisait 0,67 % de l'écran. |
| **Jeu** | En haut, un bandeau bord à bord **à l'encre**, qui englobe la barre d'état et finit en lisière. Seul son bord est à ma couleur (6 dp), avec l'hexagone devant le score. « 124 hex · 12 400 pts » et « 2 j 04 h » en 20 dp gras, papier sur encre ; la pastille « ↑ +100 » est accrochée à une dent. En bas : la dernière nouvelle dans une boîte au contour franc, « Recentrer » (56 × 56 dp) et le bouton « Partie » à l'encre, avec son libellé. L'attribution Mapbox est une bande à l'encre assise au bas de l'écran. La carte : voir plus haut. | Cause 2 (la carte réglée sur une image qui n'existe pas). Cause 6 : en sombre, les boutons avaient la couleur du sol ; ici le fond d'un bouton est plein et son contour tient à 14,6. Cause 7 : le pion, l'icône seule. |
| **Partie, Joueurs** | La carte passe en gris sous un voile à l'encre. L'en-tête de la feuille est une bande à ma couleur, dont le haut est une lisière : c'est la seule couleur vive de l'écran. Les onglets y sont écrits en 22 dp. Le classement est un tableau sobre : hexagone, nom, dernière capture, « hex · pts » à droite. Ma ligne est une bande pleine à l'encre, bord à bord. | Cause 1 : 0,25 % de couleur de joueur sur la maquette. Cause 4 : ma ligne se trouve d'un coup d'œil. Cause 6 : la feuille se détache par une masse, pas par une ombre. |
| **Partie, Inviter** | Le code `K7MQ4P` est le sujet : 43 dp à 360 (55 dp à 461), seul sur une bande bord à bord de 110 dp de haut. Un bouton plein, « Copier le code », un bouton au contour, « Partager ». | Cause 4 : quand une chose est la raison d'être de l'écran, elle en devient le titre. |
| **Paramètres** | La même feuille que « Partie », titre « Paramètres » sur la bande. L'identité avec un hexagone ; trois sections titrées ; les liens soulignés ; « Quitter la partie » au contour rouge. | Cause 7 (une famille de formes) ; cause 6. |
| **CGU** | Mobile : un bandeau vert avec le signe, le logotype et le titre en 38 dp, fini en lisière ; puis le texte, avec un chapeau plus grand et des intertitres gras. Bureau : la masse devient une colonne à gauche, sur toute la hauteur, qui reste en place pendant qu'on lit ; sa lisière est verticale, avec une tuile libre. Les puces sont de petits hexagones. | Cause 1 : le site n'avait ni signe, ni couleur. Cause 4 : nom 20 px, titre 24, intertitre 20. |
| **Suppression** | Même page. « Ton compte est effacé immédiatement. » devient la première phrase, en rouge et en gras (22 dp, 28 sur bureau). La confirmation est séparée par un filet épais ; le champ a le contour de 2 dp de l'app. | Cause 4 : la conséquence se lisait comme une phrase ordinaire. |

## 3. Les règles transgressées

| Règle | Document et § | Ce qu'on gagne | Ce qu'on perd | Variante si la lisibilité y perd |
|---|---|---|---|---|
| « Aucune surface pleine autre que la carte, aucun bloc de couleur » ; « aucune surface colorée large » | `03-identite-visuelle.md` §1 et §0.1 | La fadeur disparaît (expérience de la réfutation). L'app dit « territoire » dès la première seconde. | Le calme du papier. La Connexion n'est plus « apaisée » (réponse 5.1), elle est affirmée. | Garder la masse sur Connexion, Pseudo et Accueil seulement, et laisser les feuilles sur papier. |
| « La couleur appartient exclusivement aux joueurs » : rien dans l'interface ne prend une couleur de joueur | `03-identite-visuelle.md` §1 ; `02-specification-ux.md` §1.5 | « C'est à moi » se lit sur l'en-tête d'une feuille, sur les trois tuiles de l'aperçu, sur le bord du bandeau et sur l'hexagone du score. | Dix apps un peu différentes : un en-tête cyan ou vert pomme est très clair, un magenta très vif. Sur six couleurs le texte de l'en-tête passe à l'encre (§8). Le bord prune, brique ou émeraude ressort peu sur l'encre du bandeau (2,3 à 3,0). | En-tête des feuilles à l'encre lui aussi, avec seulement la lisière à la couleur du joueur. |
| Le relief dessiné est « limité à cet écran » (le Pseudo) | `02-specification-ux.md` §1.8 ; `journal-decisions-ux.md` §18.19 | Un décor commun à tous les écrans sans carte et au site. | Le Pseudo n'a plus rien de particulier. | Aucune. |
| Police Roboto, « définitive » ; « la typographie doit se taire » ; graisse 600 au plus | `02-specification-ux.md` §1.2 ; `03-identite-visuelle.md` §1.3 | Des titres qui tiennent sur un aplat et se lisent de loin. | Une police de plus dans l'APK ; le duel 1 du questionnaire (« police système ») est retourné. | Tout en Roboto, titres en Bold 700 : l'idée tient, avec moins de caractère. |
| Échelle de 12 à 32 dp | `02-specification-ux.md` §1.2 | Trois rangs francs ; un titre géant de 83 à 106 dp sur la Connexion et sur le Pseudo, qui prend la place vide de la masse. | Un titre plus fort que le pseudo qu'on saisit (32 dp). Une police de titre à préparer à part (§6). | Titre à 44 dp, comme avant la correction : le vert vide revient au-dessus. |
| Tous les textes doublent à 200 % | `CONTRAT.md`, « Le fichier rendu » | Le titre géant reste entier à l'écran. | Il ne grandit presque pas (83 dp, puis 90 : il est plafonné à 25 % de la largeur). Tous les autres textes doublent. | Titre à 44 dp, qui double. |
| Rayons de 8, 16, 28 dp et cercles | `02-specification-ux.md` §1.3 | Angles nets (duel 2), une famille de formes : rectangle et hexagone. | La douceur ; l'air d'Android. | Rayon de 2 dp sur les boutons. |
| Trois hauteurs d'ombre | `02-specification-ux.md` §1.3, §2.5, §2.6 | Tout à plat (duel 10). Ce qui flotte se détache par un fond plein et un contour de 2 dp. | Rien : l'app n'en rendait aucune. | Aucune. |
| Voile : encre à 40 % (noir à 55 % en sombre) | `02-specification-ux.md` §1.5 | Sous une feuille de partie : encre à 72 % (noir à 66 %) et carte en gris, la feuille porte seule la couleur. Sous la feuille de la couleur : vert à 90 %, l'Accueil devient la masse. | On ne lit plus l'écran du dessous ; on n'y voit plus à qui est un territoire. | Carte en gris, voile de la spec. |
| Bouton d'action sur fond `accent` (vert) ; bouton éteint sur fond `outline` | `02-specification-ux.md` §1.9 | Le vert devient la masse ; le bouton à l'encre se voit sur tout. Le bouton éteint ne pèse plus. | Le vert ne dit plus « action ». Des boutons noirs : moins de chaleur. | Bouton vert sur papier, papier sur la masse. |
| Feuille : coins de 28 dp, poignée, hauteur fixe de 55 % | `02-specification-ux.md` §2.5 | La feuille a la hauteur de son contenu : plus de vide sous les pastilles. Son haut est une lisière. | La poignée, signe connu qu'on peut tirer la feuille vers le bas. Les dents laissent voir la carte entre elles : **la zone de toucher de la feuille est un rectangle droit, qui commence à la pointe des dents** ; les creux en font partie. | Remettre une poignée de 32 × 4 dp sur la bande. |
| Paramètres : une modale, boîte au centre | `02-specification-ux.md` §8, §2.6 | Une seule famille de panneaux. | L'écart entre « feuille de partie » et « réglages du compte ». | Garder la boîte au centre, avec la même bande en tête. |
| « Le header n'est pas une barre : ce sont deux puces flottantes » | `02-specification-ux.md` §7.1 | Le score et le temps se lisent à bout de bras, papier sur encre (16,5), pour les dix couleurs. La barre d'état est peinte par l'app (cause 5). | 68 dp de carte en haut, plus 42 dp de dents. Un bandeau sombre en mode clair. | Bandeau sans dents, de 68 dp : c'est déjà son dessin à 200 %. |
| Bouton « Partie » : une icône seule ; « Recentrer » : rond | `02-specification-ux.md` §7.2 | Le geste principal a un nom et une taille. « Recentrer » garde ses 56 dp, en carré. | 110 dp de large au lieu de 56. À 200 %, les deux boutons passent au-dessus de la nouvelle. | Icône seule au-delà de 130 % de taille de police. |
| Attribution Mapbox : une plaque flottante | `02-specification-ux.md` §7.0 | Une bande assise, bord à bord, à l'encre dans les deux modes : le logo blanc s'y voit (il était presque effacé en clair), les mentions tiennent à 9,6 et 6,3. Elle porte aussi la barre de gestes. | 24 dp de carte en bas, et une seconde bande sombre en mode clair. | La plaque d'aujourd'hui, en fond encre. |
| Fond de carte : valeurs du §3.2 ; routes « au-dessus des hexagones », gris neutre | `02-specification-ux.md` §3.2 ; `01-cadrage.md` §7.2 | Un territoire reste d'un seul tenant ; l'eau se voit. | La rue blanche qui aidait à se repérer dans un territoire : elle n'est plus qu'un ton plus clair (contraste de 1,15 à 1,58 avec les toits en clair, de 1,33 à 1,67 en sombre, selon la couleur). | Rue à 40 % de papier au lieu de 20 %. |
| « Toits coupés à la frontière de la tuile » : un toit prend la couleur de la tuile qu'il couvre | `02-specification-ux.md` §3.2 et §15.1 | Des limites droites, d'un seul trait, par-dessus les immeubles : on voit où finit un territoire. | L'exactitude au toit près : au bord d'un territoire, la couleur d'un toit glisse d'environ 7 m quand la caméra tourne. Le résultat de l'essai du §15.1 est à refaire. | Toits à la couleur de leur tuile, et la bande de limite seule tracée par-dessus : des bouts de toit débordent de la ligne. |
| Contour de 1 dp à 25 %, commun à tous ; pas de trait entre deux tuiles d'un même joueur ; aucune tuile libre dessinée | `02-specification-ux.md` §3.3 | Limites lisibles sur les dix couleurs ; tuiles qu'on compte ; tuile à prendre visible, d'un seul contour. | Plus de traits : la carte est moins calme. En vue lointaine, tout doit s'estomper (non dessiné). | Joints éteints sous le zoom 14. |
| Les territoires ne se distinguent que par la couleur | `02-specification-ux.md` §3.3 | Le mien a un signe de plus, sans affaiblir les autres. | Un filet clair de 2 dp de plus. | Bande plus large seule, sans filet. |
| Pastilles de couleur : des disques de 56 dp, grille 5 × 2 | `02-specification-ux.md` §5.3 | Hexagones de 49 × 56 dp, en nid d'abeille. | 7 dp de largeur de cible ; la grille n'est plus alignée en colonnes. | Hexagones de 56 dp de large, sur trois rangs. |
| Marqueur : capsule coupée en deux couleurs | `02-specification-ux.md` §3.4.1 ; `03-identite-visuelle.md` §1.6 | Lisible sur sa propre couleur (son bas avait un contraste de 1,00), et plus grand : 40 × 66 dp. | Le « tic-tac » à deux couleurs ; un peu plus de carte cachée au centre. | Aucune. |
| Icônes : le jeu Phosphor, « pas de jeu d'icônes secondaire » | `02-specification-ux.md` §1.8 | Six icônes redessinées à angles vifs ; « Recentrer » et l'engrenage partent de l'hexagone. | Six dessins à tenir à la main. | Garder Phosphor. |
| Site : une colonne étroite, sans image | `infra/site/site.css` | Le site a un visage, le même que l'app. | Sur bureau, la colonne de gauche prend 35 % de la largeur. | Bandeau en tête sur bureau aussi. |

Ce que la direction **suit** du questionnaire : coins nets (duel 2), aplats (3), dense (4), chiffres
discrets (5), une seule couleur vive (7), bas de casse (9), tout à plat (10), animations perceptibles
(12), bord à bord (14). Ce qu'elle **bouscule**, en le sachant : police système (1), contraste doux
(17), l'organique (16 : ici tout est géométrique, parce que le jeu l'est), et le tempérament
« discret » et « calme » (§4 du questionnaire).

## 4. Les § à amender si cette direction est retenue

- `03-identite-visuelle.md` : §0.1 et §1 (surfaces pleines, couleur réservée aux joueurs), §1.3
  (police), §1.4 (jetons : les rôles « masse », « sur la masse », « libre », « bandeau »), §1.6
  (marqueur).
- `02-specification-ux.md` : §1.2 (police et échelle), §1.3 (rayons, ombres rayées), §1.5 (rôles de
  couleur, voile), §1.8 (dessin de marque, icônes), §1.9 (boutons, champ), §2.5 (feuille, zone de
  toucher), §3.2 (fond de carte, toits), §3.3 (limites, joints, tuile à prendre, signe du mien),
  §3.4.1 (marqueur), §4 et §4.1 (Connexion, Pseudo), §5 à §5.3 (Accueil, couleur), §7.0 à §7.2
  (bandeau, commandes, attribution), §7.4 (feuille Partie), §8 (Paramètres), §15.1 (essai des toits).
- `01-cadrage.md` §7.2 : les rues prennent la couleur du territoire.
- Une règle qui manque partout : **ce que fait chaque écran de la place en plus**, jusqu'à 461 × 1024.

## 5. Les issues ouvertes touchées

- **#215** (couche des tuiles, toits à la couleur, capture animée) : la plus touchée. Couleur lue au
  sol le long du regard, rues teintées, bande de limite, joints, tuile à prendre, signe du mien. À
  décider avant de coder : c'est une autre règle que celle de l'essai.
- **#214** (écran Jeu : header et marqueur) : le bandeau à l'encre à la place des deux puces ; le pion
  de 40 × 66 dp.
- **#213** (caméra et bouton « Recentrer ») : forme et contour du bouton.
- **#230** (score vivant et onglet Joueurs) : la place de la pastille « ↑ +100 », le classement.
- **#194** (feuille « Partie », onglets Inviter et Joueurs) : l'en-tête, le code en grand, la carte
  en gris.
- **#191** (modale Paramètres) : une feuille au lieu d'une boîte au centre.
- **#193** (départ définitif depuis les Paramètres) : le bouton « Quitter la partie ».
- **#192** (tableau des scores) : non dessiné ici ; il reprendrait le classement.
- **#229**, **#231** : non touchées par le dessin ; leurs bandeaux d'explication et le délai de
  reprise d'une tuile restent à dessiner.

## 6. La faisabilité

### Interface (UI Toolkit, Unity 6.3)

- **Les masses** : un élément qui dessine lui-même, avec Painter2D (l'outil de tracé d'UI Toolkit),
  dans `generateVisualContent`. Une dizaine d'hexagones remplis, la bande et le filet de lisière :
  des polygones et des lignes, rien d'autre. La taille de tuile se recalcule quand l'élément change
  de taille (`GeometryChangedEvent`).
  Variante sans code de tracé : une image de « dent » répétée à l'horizontale
  (`background-repeat: repeat-x`), posée sous un rectangle plein.
- **Angles et contours** : `border-radius: 0`, `border-width: 2px`. Aucune ombre, aucun flou, aucun
  dégradé : rien à remplacer.
- **Hexagones** (pastilles, pouce du curseur, puces, score, pion) : une image vectorielle teintée par
  `-unity-background-image-tint-color`, ou Painter2D. Le curseur est le `Slider` d'UI Toolkit, dont
  on remplace le pouce et la piste.
- **Texte sur la masse** : des `Label` ordinaires. La police est un FontAsset (le fichier de police
  qu'Unity fabrique à partir d'un `.ttf`). Il en faut deux pour lire, Manrope 500 et 800, et **un
  troisième pour le titre géant** : peu de lettres (celles de « prends du terrain » et de « Choisis
  ton pseudo »), dessinées en grand, avec leur crénage (le rapprochement de certaines paires de
  lettres). **Le `.ttf` statique n'est pas sur le poste** : seul un `.woff2` variable y est, et
  rien n'a été téléchargé. À prendre sur https://github.com/sharanda/manrope (licence OFL).
- **Tailles liées à l'écran** (titre géant, score, titres et commandes de l'Accueil) : calculées en C#
  au même moment que la tuile ; USS n'a pas d'unité liée à la largeur.
- **Le voile** : une couleur unie. **La carte en gris** sous une feuille : une valeur commune aux
  matériaux de la carte, qui mêle chaque couleur à son gris.
- **La zone de toucher d'une feuille** : un rectangle droit qui part de la pointe des dents.
- **La prise** : chaque tuile a un rang ; une valeur de temps avance et l'élément se redessine
  (`MarkDirtyRepaint`) pendant moins d'une seconde. À mesurer sur le téléphone.
- **Police à 200 %** : rien n'est coupé sur les 24 captures. Les lisières du bandeau et des feuilles
  deviennent des bords droits, « 12 400 pts » reste d'un seul tenant, le gain se range sur la ligne
  du temps, les boutons du Jeu passent au-dessus de la nouvelle, la feuille de la couleur met ses
  tuiles au-dessus du titre.
- **Le site** : le jury a relevé que la règle de sécurité du serveur (`Caddyfile`) bloque aujourd'hui
  toute police servie par le site ; elle est à ouvrir pour Manrope. Non relu ici.

### Carte (shader URP mobile, sans éclairage)

Tout ce que fait `peindre_carte.py` est une couleur plate choisie par pixel :

1. Le shader (le petit programme qui colore la carte) prolonge le rayon qui va de la caméra au pixel
   jusqu'au sol : une division. Il en tire la tuile et la distance à son bord. Les toits, les murs,
   le sol et les rues font le même calcul : la limite est donc la même ligne sur tous.
2. Une texture d'une case par tuile donne le propriétaire. Une seconde valeur dans cette texture,
   calculée sur le processeur à chaque capture, dit « libre et voisine de mon territoire » : l'app
   ne demande à H3 que les voisines de mes tuiles.
3. La surface (sol, eau, toit, mur, rue) vient du maillage, comme aujourd'hui, et choisit le ton.
   **Le matériau des rues lit aussi la texture des propriétaires**, pour prendre la teinte du
   territoire.
4. Les traits (joint, bande, filet, contour de la tuile à prendre) sont des seuils sur la distance
   au bord, convertie en dp par les dérivées d'écran (`fwidth`) : leur largeur reste constante.
   Aucun maillage de plus.
5. La limite demande le propriétaire de la tuile voisine la plus proche : une lecture de plus.

Coût : deux à trois lectures de texture sans filtrage par pixel, aucun éclairage, aucune passe de
plus. Le prix de la limite droite : près d'un bord, la couleur glisse sur les toits quand la caméra
tourne (environ 7 m pour un toit de 12 m, caméra à 60 degrés). L'estompage des traits en vue
lointaine reste à régler.

## 7. Ce qui n'a pas pu être vérifié

- **Rien n'a été vu sur un téléphone, ni dehors, ni dans Unity.** Ce sont des pages web capturées.
- **La carte** : un seul lieu (très dense), un seul zoom, un seul scénario de quatre joueurs. Ni
  banlieue, ni campagne, ni partie neuve, ni vue lointaine. **Le glissement de la couleur sur les
  toits** quand la caméra tourne n'a pas été vu : l'image est fixe.
- **Les dix couleurs** : le bandeau du Jeu et l'en-tête d'une feuille sont dessinés aux dix couleurs,
  en clair et en sombre, au bas de la planche (`direction.html` sans paramètre). Ce sont des
  vignettes, pas des écrans entiers ; les contrastes sont calculés (§8).
- **Daltonisme** : aucune simulation.
- **Les passages** (cause 5) : clavier ouvert, attente, échec, bandeau d'alerte, hors ligne, délai de
  reprise d'une tuile. Ils sont décrits, pas dessinés. Les écrans d'attente et d'avertissement non
  plus.
- **Les règles de Mapbox** sur l'attribution posée dans une bande sombre au bas de la carte : non
  relues.
- **Manrope dans Unity** : aucun FontAsset n'a été fabriqué (pas de `.ttf`).
- **Le coût du tracé Painter2D** et du shader sur le téléphone : non mesuré.
- **La police à 200 %** est simulée en doublant les tailles de la page, pas par le réglage d'Android.
- **Cibles tactiles** : 48 dp au moins partout, sauf les trois liens de l'attribution Mapbox (24 dp de
  haut) et les liens dans le texte des pages web.
- **La planche** : son animation d'entrée a été vue arrivée à son état final sur une capture, pas
  regardée en mouvement.

## 8. Mesures et hypothèses

### Contrastes mesurés (clair / sombre)

| Paire | Clair | Sombre | Seuil |
|---|---|---|---|
| Texte sur le fond | 16,47 | 15,54 | 4,5 |
| Texte secondaire sur le fond | 6,15 | 7,02 | 4,5 |
| Texte sur la masse verte | 11,86 | 7,71 | 4,5 |
| Texte secondaire sur la masse verte | 6,64 | 4,99 | 4,5 |
| Encart de l'Accueil sur la masse verte | 9,17 | 6,17 | 4,5 |
| Lien sur le fond | 11,86 | 15,62 | 4,5 |
| Rouge de « Quitter » et de la suppression | 6,32 | 10,96 | 4,5 |
| Libellé du bouton éteint | 5,44 | 6,33 | 4,5 |
| Score et temps sur le bandeau du Jeu | 16,47 | 14,02 | 4,5 |
| Mentions de l'attribution Mapbox sur leur bande | 9,56 | 6,33 | 4,5 |
| Onglets sur l'en-tête bleu d'une feuille (22 dp gras) | 4,34 | 4,34 | 3 |
| Contour du champ | 16,47 | 15,54 | 3 |
| Contour du bouton Google | 4,38 | 5,88 | 3 |
| Contour de la tuile à prendre, sur le sol libre | 3,94 | 3,92 | 3 |
| Contour de la tuile libre de l'interface | 2,99 | 2,98 | décor |
| Masse verte contre le fond | 11,86 | 2,01 | décor |

**Le bord du bandeau, pour les dix couleurs.** Contre l'encre du bandeau : rouge clair 6,73, brique
2,95, ocre 4,82, vert pomme 8,30, émeraude 2,99, cyan 8,23, bleu 3,80, lilas 6,42, prune 2,31,
magenta 4,47. Contre le sol libre, en clair : 2,22, 5,07, 3,10, 1,80, 4,99, 1,82, 3,94, 2,33, 6,48,
3,34. Chaque couleur ressort d'un côté au moins en mode clair. En sombre, brique, émeraude, bleu et
prune ressortent peu des deux côtés (2,3 à 3,9) : le filet clair de 2 dp les souligne, et c'est
l'hexagone cerné de papier, devant le score, qui dit la couleur.

**Sur l'en-tête d'une feuille**, le texte est en papier pour brique (5,59), émeraude (5,50), bleu
(4,34) et prune (7,14) ; à l'encre pour rouge clair (6,73), ocre (4,82), vert pomme (8,30), cyan
(8,23), lilas (6,42) et magenta (4,47). Le bleu et le magenta sont sous 4,5 : **sur cet en-tête,
jamais de texte de moins de 20 dp gras**. C'est le cas (onglets, titre). L'heure de la barre d'état
n'est plus sur la couleur du joueur.

### Hypothèses prises à la place du mainteneur

- **Manrope** plutôt que Roboto pour les textes. La plus réversible des entorses : la variante en
  Roboto Bold est dans le tableau.
- **Le bandeau du Jeu à l'encre**, et non au vert de marque que le jury proposait aussi : le vert
  d'Arpendo voisinerait avec l'émeraude ou le vert pomme d'un joueur.
- **La couleur lue au sol le long du regard**, pour des limites droites. La variante qui garde la
  règle d'aujourd'hui est dans le tableau.
- **Paramètres en feuille**, parce que le contrat la montre « ouverte depuis la partie ». Depuis
  l'Accueil, la même feuille aurait sa bande en vert.
- **La pastille « ↑ +100 »** est accrochée à une dent du bandeau, sous le score : c'est une
  proposition pour la décision attendue avant #230, pas un arbitrage.
- **Aucun texte ajouté.** Le bouton « Partie » porte le mot que le contrat lui donne. Le curseur garde
  ses deux seules bornes écrites, « 30 min » et « 1 mois ». Le compteur « 4 / 16 » du Pseudo est
  celui de la spec (§4.1). Les noms des dix couleurs (« bleu », « prune »…) viennent de `Textes.cs` :
  le lecteur d'écran les dit, l'écran ne les écrit pas.
- **Le vert sombre du mode sombre** (`#24502E`) et les deux voiles verts sont des mélanges de valeurs
  de la palette, permis par le contrat.

### Les risques

- Trop pour un joueur qui voulait du calme : la Connexion est une affiche, pas une salle d'attente.
- Dix couleurs, dix humeurs : un en-tête de feuille vert pomme ou magenta n'a été vu qu'en vignette.
- L'hexagone partout peut lasser. Il n'apparaît que sous deux formes (la lisière, la tuile libre) et
  sur les objets qui sont des joueurs ; il ne faut pas en ajouter.
- Le bandeau du Jeu prend de la carte, contre un choix écrit et motivé de la spec (§7.1).
- La limite droite change la règle des toits que l'essai du §15.1 avait établie.

## 9. Après le jury

Notes reçues : élégance 7,2, dehors 6,6, faisabilité 8,3. Une seule correction, dans l'ordre
demandé : la lisibilité, les textes coupés et le contrat, puis la finition, puis le caractère.

### Fait

| Défaut relevé | Correction | Où le voir |
|---|---|---|
| Score blanc sur bleu, le moins contrasté des six au soleil (2,61) | Bandeau à l'encre : le score est en papier sur encre, 16,5 pour les dix couleurs | `jeu-*.png` |
| L'hexagone bleu demandé devant le score avait disparu (contrat) | Il est revenu, cerné de papier | `jeu-*.png` |
| La couleur du joueur quatre fois (bandeau, voile, bande de feuille, territoire) | Une fois hors de la carte : le bord du bandeau, ou l'en-tête de la feuille. Sous une feuille, la carte passe en gris et le voile est neutre | `partie-*`, `inviter-*`, `parametres-*` |
| Neuf couleurs sur dix non dessinées ; mon territoire sous le bandeau non dessiné | Les dix couleurs, clair et sombre, sur le sol libre et sur mon territoire, au bas de la planche | `direction.html` sans paramètre |
| Limites déchiquetées par les toits | Limite droite, d'un seul trait, par-dessus les immeubles | `jeu-*.png` |
| Double contour des tuiles libres ; grille des tuiles libres sur tout l'écran | Plus aucun joint de tuile libre ; un seul contour, sur les tuiles qui touchent mon territoire | `jeu-*.png` |
| Pion petit (26 × 41), bleu sur bleu | 40 × 66 dp, corps clair, hexagone du joueur | `jeu-*.png` |
| « Recentrer » de 48 × 48 | 56 × 56 | `jeu-*.png` |
| Logo Mapbox presque effacé en clair ; liens de 15 dp de haut | Bande à l'encre dans les deux modes, logo blanc ; liens de 24 dp de haut | `jeu-clair.png` |
| À 200 % : bandeau sur près d'un tiers de l'écran, « pts » seul sur sa ligne, dents sur l'heure, nouvelle en colonne de quatre lignes, « ou » au bord de sa tuile | Plus de dents à 200 % (bandeau et feuilles), « 12 400 pts » d'un seul tenant, barre d'état à part, gain sur la ligne du temps (bandeau : 190 dp, soit 24 % de la hauteur), nouvelle sur toute la largeur, « ou » dans sa tuile | `*-200.png` |
| Pastilles sans nom de couleur | Nom donné au lecteur d'écran, état « prise » aussi | `source.html` |
| Grand vert vide au-dessus du titre (Connexion, Pseudo) | Le titre monte : géant, sur trois lignes. Entre la marque et le titre, le vert uni passe de 290 dp à 180 dp (Connexion) et à 125 dp (Pseudo) à 360 × 800 ; de 440 et 460 dp à 275 et 230 dp à 461 × 1024 | `connexion-*`, `pseudo-*` |
| Voile gris sale sur l'Accueil, derrière la feuille de la couleur | Voile vert sombre | `couleur-*.png` |
| Lignes d'hexagones très pâles dans la masse, proches d'un motif de fond | Retirées. Seules les trois tuiles de l'aperçu gardent leur joint : là, on les compte | tous les écrans à masse |
| Paragraphe blanc un peu lourd sur le vert (Accueil) | 15 dp au lieu de 16, ton adouci (9,2) | `accueil-*.png` |
| Grande zone de décor au milieu de l'Accueil à 461 × 1024 | Les titres (32 dp), les champs et les boutons (68 dp) et l'air entre les blocs grandissent ; il reste une marche et la tuile « ou » | `accueil-*-461x1024.png` |
| Aucune direction n'agrandit le score sur le téléphone réel | 20 dp à 360, 23 à 411, 26 à 461, sur une seule ligne | `jeu-*-461x1024.png` |
| Titre géant : prévoir une police à part ; zone de toucher des feuilles | Écrit au §6 et dans le tableau | ces notes |

Trois défauts que la correction avait créés, vus à la relecture et repris : un cheveu d'encre au
bord du bandeau (le filet clair le couvre), le sous-titre du Pseudo collé au jambage du titre, et le
pion qui dépassait entre deux dents de la feuille Inviter (la bande du code a pris de la hauteur).
L'animation de la planche repartait de zéro à chaque nouveau tracé ; elle reprend maintenant où elle
en était.

### Refusé

- **Arrondir les angles, adoucir les boutons noirs, rendre la Connexion apaisante** (tempérament
  noté 5). C'est le parti pris lui-même : une affiche, des angles nets, une voix forte. Le mainteneur
  ne veut pas non plus de bulles très arrondies. Ce que la correction fait à la place : elle retire
  la couleur saturée du bandeau et du voile, donc le Jeu est plus calme sans que la direction change
  de caractère.
- **Le logotype en Manrope** (« logotype Roboto à côté ») : le contrat demande un tracé intact.
- **Écrire le nom des couleurs sous les pastilles** : ce serait un texte de plus à l'écran, que le
  contrat interdit. Le nom existe pour le lecteur d'écran ; la forme (barre, coche, double contour)
  dit déjà l'état sans la couleur.
- **Le score en 28 dp dès 411 dp de large** : il passerait sur deux lignes et ferait un gros chiffre,
  ce que le mainteneur ne veut pas. Il grandit, mais reste sur une ligne.
- **Le bandeau au vert de marque** : voir les hypothèses, §8.
- **Faire entrer une tuile libre en haut de la masse** (Connexion, Pseudo) : essayé, puis retiré. La
  tuile ne trouve sa place à aucune des deux tailles du contrat sans passer sous le titre ou sous la
  barre d'état. Le titre géant répond au même défaut.
- **Garder le bord cassé par les immeubles**, que le jury de faisabilité trouvait honnête : deux jurés
  sur trois ne voyaient plus la limite. La lisibilité passe devant ; le prix est écrit au §6.
- **Les idées des autres directions** (point au centre de la tuile à prendre, hexagone ou trait dont
  la taille dit le territoire, code en lettres séparées, cadre de carte, hachures, double trait
  blanc) : non reprises, la consigne était de ne pas emprunter.

### Ce qui reste

- **Le tempérament** : toujours affirmé, ni calme ni chaleureux. C'est voulu, et c'est le risque
  principal de la direction.
- **À 461 × 1024, la Connexion garde 275 dp de vert uni** entre la marque et le titre, et le Pseudo
  230 dp : 27 % et 22 % de la hauteur, contre 22 % et 16 % à 360 × 800.
- **À 461 × 1024, une feuille garde la hauteur de son contenu** : la carte grise occupe le haut de
  l'écran, de 38 % (Paramètres) à 48 % (Joueurs) de sa hauteur, et le pion se trouve à cheval sur le
  bord de la feuille Inviter. C'est un cas réel : le pion n'est pas toujours au centre.
- **Le bord du bandeau en prune, brique ou émeraude** ressort peu sur l'encre (2,3 à 3,0).
- **Les dix couleurs** ne sont dessinées qu'en vignettes ; un écran entier en vert pomme ou en
  magenta reste à voir.
- **À 200 %**, le bandeau du Jeu tient encore sur trois lignes, et le titre géant ne double pas.
- **La règle des toits** change : à essayer dans Unity avant #215, avec la caméra qui tourne.
- **Non dessinés** : le délai de reprise d'une tuile (#231), les bandeaux d'explication, la vue
  lointaine, la simulation du daltonisme.
- **Trois liens de l'attribution Mapbox** font 24 dp de haut, pas 48.
