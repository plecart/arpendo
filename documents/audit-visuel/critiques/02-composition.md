# 02 — La composition

Angle : comment les masses se répartissent sur chaque écran, où l'œil entre, dans quel ordre il lit, et ce
que fait le vide.

**Les mots employés.**

- **Masse** : une zone qui pèse à l'œil, parce qu'elle est grande, foncée ou colorée.
- **Point focal** : l'endroit où l'œil se pose en premier. Un écran réussi en a un, choisi.
- **Image floutée** : la capture réduite à 60 px de large puis floutée. On ne lit plus rien ; ce qui reste
  est ce que l'œil perçoit en une demi-seconde.
- **Poids à l'œil flou** : la part de chaque masse dans le contraste total de l'image floutée. 100 % = tout
  ce qui se voit.
- **Vide voulu / vide subi** : voulu, il entoure quelque chose et le met en valeur ; subi, c'est le reste
  de la soustraction, quand on a posé le contenu en haut et le bouton en bas.
- **dp** : l'unité de mesure d'Android, indépendante de la finesse de l'écran.

## Verdict

Les écrans sont propres et bien rangés, mais ils ne sont pas composés : le contenu est posé à une hauteur
fixe, le bouton au ras du bas, et le vide est ce qui reste entre les deux. Avant la partie, presque rien ne
montre le jeu : un petit logo sur du beige, puis un formulaire, qui iraient aussi bien à une application de
notes ou de banque. À l'œil flou, le bouton du bas prend 73 à 97 % du poids sur l'Accueil, l'attente en
échec, le pseudo et l'avertissement, et le message, le titre ou le champ à remplir disparaît. L'écran Jeu, tel qu'il est construit
aujourd'hui, n'a aucun point focal : la seule chose foncée y est la mention « © Mapbox ». La maquette du
Jeu prouve que l'identité tient quand une grande masse de couleur prend l'écran ; c'est cette masse qui
manque partout ailleurs, site compris.

## Ce qui marche, à garder

1. **La maquette du Jeu** (`captures/maquettes/jeu-etat-nominal-sans-delta-ni-recentrer-clair.png`). Le
   territoire bleu pèse 70 % à l'œil flou ; les voisins sortent du cadre et disent que la carte continue ;
   les informations sont dans les coins. C'est la seule vraie composition du lot, et elle ne doit rien à un
   modèle d'application.
2. **Une seule action foncée par écran** sur Attente en échec, Mise à jour, Pseudo et les feuilles : on ne
   cherche jamais où appuyer.
3. **Les marges et les largeurs sont tenues** : 16 dp partout, des boutons tous alignés, aucun débordement.
   Le défaut est dans la répartition, pas dans l'exécution.
4. **Le relief de l'écran Pseudo** (`captures/unity/pseudo-vide-clair.png`). C'est le seul endroit avant la
   partie où le motif de la marque sort du logo et où l'écran n'est pas symétrique. L'idée est la bonne ;
   elle est timide.
5. **L'aperçu en hexagones du choix de la couleur** : montrer la couleur en territoire et pas seulement en
   pastille est juste. C'est sa taille qui ne va pas (02-6).
6. **La colonne du site** : 576 px, environ 80 signes par ligne, des écarts réguliers. Le texte se lit.

## Constats

### 02-1 — Écran Jeu : rien ne domine, l'œil entre par la mention légale

- **Image** : `captures/telephone/jeu-repos-clair.png`, `captures/telephone/jeu-repos-sombre.png` ; à
  comparer à `captures/maquettes/jeu-etat-nominal-sans-delta-ni-recentrer-clair.png`
- **Zone** : tout l'écran ; la plaque d'attribution, x 38 à 797, y 2325 à 2399.
- **Mesure** : hors poignée du système et « Development Build », tous les pixels nettement foncés
  (luminance sous 200 sur 255) sont dans la plaque Mapbox : 8 177 sur 8 177. À l'œil flou, l'écart le plus
  fort de l'écran est de 24 niveaux sur 255 (19 en sombre), contre 167 dans la maquette. Pixels de couleur
  vive : 0,0 %, contre 22,7 % dans la maquette. Les routes blanches couvrent 23 % de l'écran et contrastent
  à 1,32 pour 1 avec les toits.
- **Cause** : la couche des tuiles, le marqueur et le bandeau de score ne sont pas construits (issues #215,
  #214, #230) ; `client/Assets/Arpendo/Carte/` n'a que `Fond.shader` et `Bati.shader`. Mais une part
  restera : la spécification UX §3.3 dit qu'une partie neuve n'a aucune tuile, que « le vide est l'état de
  départ normal » et qu'aucun message ne l'accompagne. Et §3.2 classe les routes au rang 3, alors qu'elles
  sont aujourd'hui la première chose qu'on voit.
- **Effet** : on arrive dans le jeu et on voit un plan de ville pâle, uniforme. Rien ne dit « tu es là »,
  ni « c'est à toi », ni « commence ici ».
- **Gravité** : 4. Le chantier est en cours, donc ce constat vaut surtout pour ce qu'il faudra vérifier
  quand les tuiles arriveront : la première minute d'une partie neuve.
- **Piste** : composer d'abord l'état « partie neuve » — le marqueur et la première tuile prise au centre
  optique, assez grands pour gagner à l'œil flou —, et amincir les routes pour qu'elles couvrent moins de
  surface, sans changer leur teinte.

### 02-2 — Avant la partie, aucun écran ne montre le jeu

- **Image** : `captures/telephone/demarrage-attente-clair.png`, `captures/unity/connexion-normal-clair.png`,
  `captures/telephone/accueil-repos-clair.png`, `captures/unity/mise-a-jour-normal-clair.png`
- **Zone** : tout l'écran ; le signe occupe x 428 à 653, soit 21 % de la largeur sur le téléphone.
- **Mesure** : pixels de couleur vive, 0,0 à 0,1 % sur Attente, Connexion, Pseudo, Accueil, Mise à jour et
  l'avertissement. Lignes d'écran entièrement unies : 86 % sur Attente, 74 % sur Connexion, 65 % sur Pseudo,
  57 % sur Accueil. Test de la signature (le skill `interface-design` demande cinq endroits où l'écran ne
  peut être que celui de ce produit) : j'en trouve trois dans toute l'app — le signe, le relief de Pseudo,
  l'aperçu de la couleur —, zéro sur le site.
- **Cause** : `documents/reference/03-identite-visuelle.md` §1 : « Aucune surface pleine autre que la carte,
  aucun bloc de couleur ». La règle est bonne pour l'écran Jeu, où la carte remplit tout ; appliquée aux
  écrans sans carte, elle ne laisse que du papier vide. La spécification UX §4 y ajoute un bloc de marque
  de 96 dp, le même partout.
- **Effet** : on retire le nom « Arpendo », et rien ne dit qu'il s'agit d'un jeu, d'une ville ou d'une
  conquête. C'est, à mon avis, la première raison de la déception : l'app s'annonce comme un formulaire
  soigné.
- **Gravité** : 4. La mesure est un fait ; la conclusion est un jugement.
- **Piste** : donner une grande surface au sujet du jeu sur Attente, Connexion et Accueil — les courbes de
  niveau et les hexagones du signe agrandis jusqu'à sortir du cadre, ou un morceau de carte neutre — et
  limiter la règle de l'identité §1 à l'écran Jeu.

### 02-3 — Accueil : une affiche vide au-dessus, un formulaire tassé au-dessous

- **Image** : `captures/telephone/accueil-repos-clair.png`, `captures/telephone/accueil-repos-sombre.png`
- **Zone** : vide de y 0 à 481, puis de 881 à 1262 ; formulaire de y 1263 à 2361.
- **Mesure** : 863 px de vide autour du logo, soit 36 % de la hauteur ; en face, douze lignes de formulaire
  dans 1 098 px, séparées par des écarts de 15 à 53 px. Aucun écart intermédiaire entre 53 et 382 px.
  Centre de masse à 81 % de la hauteur ; 93 % de ce qui est dessiné est dans la moitié basse. Le logo est
  centré, les titres sont à gauche : deux axes sur un même écran.
- **Cause** : `Interface/Accueil.uss:20-22`, deux blancs élastiques autour du bloc de marque ; le
  commentaire de la ligne 4 le dit : « les écarts sont au plus court, et le reste va autour du bloc de
  marque ». Les écarts ont été serrés pour tenir à 360 × 800 dp ; le téléphone réel offre 460 × 1020 dp, et
  tout le gain part dans le vide du haut.
- **Effet** : l'écran est coupé en deux. Le haut a l'air d'attendre une image qui n'est pas venue, le bas a
  l'air entassé. Le vide est subi : il ne met rien en valeur.
- **Gravité** : 3.
- **Piste** : faire aller la place gagnée d'abord entre les deux blocs et autour de leurs titres, et
  réduire le bloc de marque, qui n'a plus à se présenter une fois le joueur connecté.

### 02-4 — Accueil : deux boutons du même poids, et le bouton mort pèse plus que le champ à remplir

- **Image** : `captures/telephone/accueil-code-saisi-clair.png`, `captures/telephone/accueil-repos-clair.png` ;
  à comparer à `captures/maquettes/accueil-rejoindre-ou-creer-apres-connexion-clair.png`
- **Zone** : « Rejoindre », x 38 à 1042, y 1566 à 1696 ; « Créer une partie », mêmes x, y 2231 à 2361 ;
  champ du code, y 1331 à 1461.
- **Mesure** : code saisi, les deux boutons pèsent 46 % et 45 % à l'œil flou, même taille et même couleur.
  Au repos, « Créer une partie » pèse 73 %, « Rejoindre » inactif 13 %, et le champ, premier geste attendu,
  disparaît : 1,13 pour 1 de contraste avec le fond, contre 1,51 pour le bouton qu'on ne peut pas toucher.
  Dans la maquette, « Rejoindre » pèse 87 % et « Créer » n'est qu'un contour.
- **Cause** : `Partie/EcranDAccueil.cs:46` et `:51`, deux fois `Bouton.DAction` ; `Interface/Boutons.uss:85-87`,
  un bouton inactif rempli en `outline`. La spécification UX §1.9 impose ce fond, et son §5.2 demande
  pourtant que celui qui arrive avec un code « n'ait rien à chercher ».
- **Effet** : au moment où l'on a tapé le code d'un ami, l'écran propose deux barres vertes identiques, dont
  l'une crée une autre partie. L'œil hésite.
- **Gravité** : 3.
- **Piste** : revenir à la hiérarchie de la maquette — un bouton plein, l'autre en contour —, et faire
  passer le plein à « Rejoindre » dès que le code est complet ; rendre le bouton inactif plus léger que le
  champ.

### 02-5 — Connexion et Pseudo : un trou d'un demi-écran entre le contenu et le bouton

- **Image** : `captures/unity/connexion-normal-clair.png`, `captures/unity/pseudo-disponible-clair.png`,
  `captures/unity/connexion-hors-ligne-clair.png`
- **Zone** : Connexion, y 824 à 2015 ; Pseudo, y 828 à 2183.
- **Mesure** : 1 192 px d'un seul tenant sur Connexion (50 % de la hauteur), 1 356 px sur Pseudo sans
  clavier (56 %). Sur le téléphone, plus haut de 220 dp à contenu égal, le trou de Connexion passerait à
  environ 60 % (calculé, pas photographié). Occupation : 12,5 % des carrés sur Connexion (méthode en fin de document). La
  maquette plaçait le logo plus bas : 36 % de vide au lieu de 50 %.
- **Cause** : `Interface/Connexion.uss:9-12` et `Interface/Pseudo.uss:9-13` : le contenu est à 104 dp du
  haut parce qu'un bandeau de deux lignes doit pouvoir tenir au-dessus. Un état rare — pas de réseau,
  session perdue — décide de la composition de tous les jours. Et il ne la réussit même pas : hors ligne, le
  bandeau finit à 24 px (8 dp) du signe.
- **Effet** : le logo flotte, trop haut pour être centré, trop bas pour être un en-tête ; l'œil saute d'un
  bout à l'autre de l'écran sans rien rencontrer. Pour Pseudo, l'état courant a le clavier ouvert et le trou
  tombe à 21 % : la gêne y est faible.
- **Gravité** : 3 pour Connexion, 2 pour Pseudo.
- **Piste** : composer Connexion pour son état normal — la marque en grand dans les deux tiers hauts —, et
  laisser le bandeau recouvrir ou pousser le contenu quand il paraît.

### 02-6 — Choisir sa couleur : le plus beau moment est composé comme un réglage

- **Image** : `captures/telephone/feuille-couleur-3-clair.png`,
  `captures/telephone/feuille-couleur-aucune-clair.png`, `captures/unity/feuille-couleur-sans-choix-clair-200.png`
- **Zone** : aperçu, x 428 à 653, y 1301 à 1525 ; grille, x 176 à 904, y 1564 à 1843 ; vide de y 1844 à
  2230 ; fond voilé, y 0 à 1080.
- **Mesure** : l'aperçu fait 21 % de la largeur ; ses trois hexagones ne couvrent que 1,3 fois l'aire d'une
  seule pastille, et 4 % du poids à l'œil flou contre 66 % pour les dix pastilles. Il s'ouvre gris. 387 px
  vides sous la grille, 29 % de la feuille. Trois alignements en 640 px : titre à gauche (x 38), aperçu au
  centre, grille en retrait de 138 px. Au-dessus, 45 % de l'écran montre un logo assombri. À 200 % de
  taille de texte, la feuille montre 5 couleurs sur 10, la rangée tombe juste au-dessus du bouton, et rien
  n'indique qu'il y en a d'autres.
- **Cause** : `Interface/Feuille.uss:25`, hauteur fixe de 55 %, imposée par la spécification UX §2.5 pour
  toutes les feuilles : « la carte restante rappelle qu'on est au-dessus du jeu ». Ici il n'y a pas de
  carte derrière. §5.3 fixe l'aperçu à 96 dp.
- **Effet** : la couleur va couvrir des rues pendant un mois, et le choix se fait dans un nuancier avec un
  échantillon grand comme un timbre. Rien ne donne envie.
- **Gravité** : 3.
- **Piste** : faire de l'aperçu la masse principale — un morceau de carte sur toute la largeur de la
  feuille, ou l'écran entier derrière elle, qui prend la couleur touchée —, et laisser cette feuille-là
  prendre la hauteur de son contenu.

### 02-7 — « Joue prudemment » : le bouton efface l'avertissement

- **Image** : `captures/unity/feuille-avertissement-clair.png` ; à comparer à
  `captures/maquettes/entree-en-partie-non-annulable-clair.png`
- **Zone** : texte, x 48 à 1015, y 1378 à 1702 ; bouton, x 48 à 1032, y 2184 à 2351 ; bande vide, y 1080
  à 1238.
- **Mesure** : dans la feuille, « J'ai compris » pèse 97 % à l'œil flou, le titre 3 %, le texte n'atteint
  pas le seuil. 351 px de vide séparent le lien du bouton, et 159 px restent vides au-dessus du titre, à la
  place d'une poignée que cette feuille n'a pas. La maquette ouvrait sur un bandeau illustré de 392 px de
  haut, avec un hexagone marqué d'un point d'exclamation.
- **Cause** : la spécification UX §6 (« une feuille modale, pas un écran ») a retiré l'image avec la forme ;
  `Partie/FeuilleDuParcours.cs:114` (`poignee: false`) garde la bande de 48 dp de `Interface/Feuille.uss:46-51`.
- **Effet** : on voit un pavé gris et un bouton : on appuie. C'est exactement l'« obstacle à balayer » que
  la spécification voulait éviter.
- **Gravité** : 3.
- **Piste** : rendre à cette feuille une image en tête, comme dans la maquette, et donner aux premiers mots
  (« Regarde autour de toi, pas ton téléphone ») la taille d'un titre.

### 02-8 — Quand quelque chose arrive, la nouvelle est l'élément le plus faible de l'écran

- **Image** : `captures/unity/attente-echec-clair.png`, `captures/unity/connexion-erreur-clair.png`,
  `captures/site/suppression-du-compte-supprime-clair.png`
- **Zone** : « Le serveur ne répond pas. », x 267 à 813, y 1441 à 1486 ; « La connexion a échoué. », y 1910
  à 1950 ; « Ton compte Arpendo a été supprimé. », y 741 à 771.
- **Mesure** : à l'œil flou, le message pèse environ 1 % sur Attente en échec (le bouton 85 %, le signe 9 %)
  et 9 % sur Connexion en erreur. Sur Attente, 697 px (29 % de la hauteur) le séparent du bouton qui y
  répond. Sur le site, la confirmation est le dernier paragraphe d'une page restée identique, à la même
  taille (16 px) et à la même graisse que le reste, sous un titre qui dit encore « Supprimer ton compte ».
- **Cause** : `Demarrage/EcranDAttente.cs:21` (message en style de corps, sans rôle propre) ; la
  spécification UX §2.1 : « le bloc de marque ne bouge pas », et ce qui paraît se glisse dessous ;
  `infra/site/suppression-du-compte.html:39`, un paragraphe ordinaire.
- **Effet** : l'écran d'échec ressemble à l'écran d'attente avec un bouton en plus. Sur le site, quelqu'un
  qui vient d'effacer son compte peut ne pas voir que c'est fait.
- **Gravité** : 3.
- **Piste** : quand un message est la raison d'être de l'écran, il en devient le titre, et le bouton le suit
  de près ; le logo s'efface. Sur le site, remplacer le titre et le contenu par la confirmation.

### 02-9 — Site : une colonne grise, sans entrée

- **Image** : `captures/site/cgu-bureau-clair.png`, `captures/site/confidentialite-bureau-pleine-clair.png`,
  `captures/site/cgu-mobile-clair.png`, `captures/site/suppression-du-compte-bureau-clair.png`
- **Zone** : bureau, colonne de x 432 à 1008 sur 1 440 ; en-tête, y 28 à 100.
- **Mesure** : à l'œil flou, l'écart le plus fort est de 20 à 25 niveaux sur 255 en bureau, 33 à 48 en
  mobile, contre 188 sur l'Accueil de l'app : aucune masse. Le nom « Arpendo » fait 20 px, comme un titre de
  section ; le titre de page 24 px, soit 1,2 fois plus seulement. La colonne occupe 40 % de la largeur ;
  5 455 px de haut sans un repère sur la page de confidentialité, et 48 % d'écran vide sous la page de
  suppression. Aucun signe, aucune image.
- **Cause** : `infra/site/site.css:62-82`, l'échelle de tailles de l'app (24, 20, 16) recopiée telle quelle
  sur un écran de bureau ; `infra/site/cgu.html:11`, le nom en simple paragraphe.
- **Effet** : une page sans mise en forme choisie, comme un document exporté. Un joueur qui arrive depuis
  l'app ne reconnaît rien, ce qui gêne surtout là où l'on demande de se connecter à Google pour tout effacer.
- **Gravité** : 3.
- **Piste** : un vrai haut de page, commun aux trois — le signe et le nom, puis un titre au moins deux fois
  plus grand que les titres de section, puis de l'air — et des sections plus nettement séparées. Le texte ne
  bouge pas.

### 02-10 — Sur la carte, les objets posés n'ont pas d'assise

- **Image** : `captures/telephone/jeu-decentre-clair.png`, `captures/telephone/jeu-decentre-sombre.png`
- **Zone** : « Recentrer », cercle x 911 à 1042, y 2044 à 2174 ; plaque Mapbox, x 38 à 797, y 2325 à 2399.
- **Mesure** : le fond du bouton contraste à 1,18 pour 1 avec la carte autour, dans les deux modes ; à l'œil
  flou, il disparaît. Dans la maquette, le bouton vert « Partie » est à 8,5 pour 1. La plaque a 38 px de
  marge à gauche et 0 en bas : son contour touche les deux dernières lignes de l'écran. Elle fait 70 % de la
  largeur, et c'est le plus grand objet posé sur la carte.
- **Cause** : la spécification UX §1.3 et §7.2 comptait sur une ombre (`elev-3`) ; UI Toolkit n'en dessine
  pas (`Interface/Jetons/Commun.uss:38`), et rien ne l'a remplacée. `Interface/Attribution.uss:10-15` : une
  marge à gauche et à droite, aucune en bas, avec « tout en bas de la zone sûre » pour consigne.
- **Effet** : le bouton utile se fond dans les immeubles ; la plaque a l'air coupée par le bord de l'écran.
- **Gravité** : 2.
- **Piste** : poser « Recentrer » en plein accent ou lui donner un contour franc, puisqu'il n'y aura pas
  d'ombre ; donner à la plaque la même marge en bas qu'à gauche, ou la coller franchement au bord, sans
  coins arrondis en bas.

### 02-11 — Le logo change de place à chaque écran

- **Image** : `captures/telephone/demarrage-attente-clair.png`, `captures/telephone/accueil-repos-clair.png`,
  `captures/unity/connexion-normal-clair.png`, `captures/unity/accueil-serveur-injoignable-clair.png`
- **Zone** : haut du signe à y 979 sur Attente et 481 sur Accueil (téléphone) ; à y 831, 312, 168 puis 120
  sur Attente, Connexion, Accueil, puis Accueil avec un message (banc).
- **Mesure** : saut de 498 px, 21 % de la hauteur, entre l'attente et l'Accueil, à chaque lancement. Quatre
  hauteurs pour un bloc strictement identique, et 16 dp de saut quand un message paraît sur l'Accueil.
- **Cause** : la spécification se contredit. §4 veut que les trois écrans sans carte « partagent une seule
  composition » ; §2.1 centre l'attente « et non en bande haute » et ajoute qu'« un logo qui remonte à
  chaque changement d'état se lit comme une instabilité de l'application ». C'est ce qui se passe entre
  deux écrans : `Interface/Marque.uss:55-65`, `Interface/Connexion.uss:9-12`, `Interface/Accueil.uss:20-22`.
- **Effet** : la répétition du même logo devrait donner de la continuité ; elle donne un sursaut. Je n'ai
  que des images fixes : je n'ai pas vu le passage lui-même.
- **Gravité** : 2.
- **Piste** : une hauteur commune à l'attente et à l'écran qui suit, ou un déplacement assumé et animé ; et
  sur l'Accueil, une marque réduite, qui ne prétend plus être le même bloc.

### 02-12 — Accueil, clavier ouvert : un demi-logo prend la place du champ

- **Image** : `captures/telephone/accueil-clavier-clair.png`, `captures/telephone/accueil-clavier-sombre.png`,
  `captures/telephone/accueil-code-complet-clair.png`
- **Zone** : signe tronqué, x 430 à 653, y 135 à 242 ; nom et accroche jusqu'à y 412.
- **Mesure** : 277 des 1 476 px laissés libres par le clavier et la bande du haut (19 %) vont à un logo dont
  il manque la moitié. Le haut du signe tombe à environ 18 px du haut de la colonne, soit sa marge normale
  de 8 dp : la colonne n'a pas défilé du tout. Le système couvre les 135 premiers pixels.
- **Cause** : la spécification UX §5 demande que le bloc de marque « défile hors de l'écran », et
  `Partie/EcranDAccueil.cs:134-138` le prévoit ; `Interface/Accueil.uss:82-85` réserve 96 dp pour cela. Sur
  le téléphone, l'effet n'y est pas. Raison exacte non établie.
- **Effet** : l'instant le plus fréquent de l'écran — taper un code — a l'air cassé en haut.
- **Gravité** : 2. La couleur de la bande du haut n'est pas comptée.
- **Piste** : clavier ouvert, retirer le bloc de marque de la colonne au lieu de compter sur le défilement.

### 02-13 — Maquettes « Joueurs » et « Inviter » : un classement où personne n'est devant

- **Image** : `captures/maquettes/partie-joueurs-ouvert-par-le-bouton-d-action-clair.png`,
  `captures/maquettes/partie-inviter-clair.png`
- **Zone** : cinq lignes identiques, y 342 à 979 ; vide de y 980 à 1573 ; sur Inviter, de y 868 à 1573.
- **Mesure** : à l'œil flou, la première (312 hexagones) et le dernier (41) ont presque le même poids :
  5 221 contre 4 840, pour 7,6 fois plus de territoire. Seule la ligne « toi » ressort (14 066), par son
  fond. Vide d'un seul tenant : 37 % et 44 % de l'écran ; centre de masse à 17 % et 27 % de la hauteur.
- **Cause** : la spécification UX §7.4, onglet « Joueurs » : une ligne de 64 dp par joueur, toutes
  semblables. La maquette ouvre la feuille à 92 % de la hauteur quand §2.5 impose 55 % : ce vide-là
  disparaîtra, la platitude non.
- **Effet** : c'est la page où l'on vient voir qui gagne et de combien, et elle se lit comme un carnet
  d'adresses.
- **Gravité** : 2.
- **Piste** : rendre l'écart visible sans le lire — un trait à la couleur du joueur dont la longueur dit le
  nombre d'hexagones, ou une première ligne plus haute — et faire du code, sur Inviter, la plus grande chose
  de la feuille.

### 02-14 — Maquette du Jeu : la pastille de variation cache le score qu'elle commente

- **Image** : `captures/maquettes/jeu-etat-nominal-clair.png`, `captures/maquettes/jeu-mode-sombre-sombre.png`
- **Zone** : pastille « ↓ 200 », x 303 à 390, y 136 à 183, sur « 12 400 pts ».
- **Mesure** : elle recouvre 26 % des pixels foncés de « 12 400 pts » : le bas des deux zéros et presque
  toute l'unité, et déborde de 8 px sous la puce. Elle reste 3 s à chaque variation, selon la spécification.
- **Cause** : la règle elle-même : spécification UX §7.1, « Le score vivant », point 3 — posée « par-dessus
  le bloc de score », pour que rien ne bouge. `ecran-jeu.html:14` ajoute un décalage : l'animation annule le
  centrage vertical.
- **Effet** : au moment où le score change, on ne peut pas le lire. La superposition ressemble à un défaut
  d'affichage.
- **Gravité** : 2.
- **Piste** : la faire paraître juste sous la puce, sur la carte : rien ne bouge non plus, et rien n'est
  caché.

## Mesures

**Méthode.** Python, Pillow et NumPy. Fond = la couleur la plus fréquente de l'image ; est « dessiné » tout
pixel qui s'en écarte de plus de 12 niveaux. « Carrés » : l'image découpée en 45 carrés de large, et la part
de ceux qui contiennent au moins un pixel dessiné ; un texte y compte pour la place qu'il prend. Centre de masse pondéré par l'écart de luminance, en % de la largeur et de la hauteur. La
poignée du système et « Development Build » sont exclus. Sur les feuilles et les modales, le fond retenu est
tantôt la feuille, tantôt le voile : ces lignes ne se comparent qu'entre elles.

### Occupation, centre de masse, vide

| Écran (source) | Dessiné | Carrés | Centre de masse x / y | Plus grand vide d'un seul tenant | Voulu ou subi |
|---|---|---|---|---|---|
| Attente (téléphone) | 1 % | 4 % | 50 / 49 | y 1380-2400, 42 % | Voulu : rien d'autre à dire |
| Attente en échec (banc) | 9 % | 12 % | 50 / 85 | y 0-831, 35 % ; 29 % entre message et bouton | Subi |
| Mise à jour (banc) | 10 % | 18 % | 50 / 82 | y 0-831, 35 % | Subi, supportable |
| Connexion (banc) | 9 % | 13 % | 50 / 52 | y 824-2016, 50 % | Subi |
| Connexion hors ligne (banc) | 12 % | 19 % | 48 / 23 | y 824-2016, 50 % | Subi |
| Pseudo, disponible (banc) | 15 % | 22 % | 49 / 78 | y 828-2184, 56 % (21 % clavier ouvert) | Subi |
| Accueil (téléphone) | 18 % | 31 % | 48 / 81 | y 0-481, 20 % ; 36 % avec le second | Subi |
| Accueil (banc) | 24 % | 37 % | 48 / 74 | y 680-895, 9 % | Équilibré à 360 × 800 dp |
| Couleur (téléphone) | 56 % | 58 % | 50 / 71 | y 1844-2230, 16 % de l'écran, 29 % de la feuille | Subi |
| Avertissement (banc) | 54 % | 63 % | 49 / 40 | y 1833-2184, 15 % | Subi |
| Jeu (téléphone, clair) | 39 % | 87 % | 49 / 56 | aucun | Ni vide ni plein : uniforme |
| Maquette Jeu au repos | 40 % | 49 % | 55 / 50 | aucun | Voulu : la carte entoure le territoire |
| Maquette Accueil | 16 % | 25 % | 49 / 53 | y 1370-1574, 13 % | Équilibré |
| Maquette Connexion | 9 % | 14 % | 51 / 58 | y 766-1334, 36 % | Voulu |
| Maquette Joueurs | 20 % | 33 % | 48 / 17 | y 980-1574, 37 % | Subi |
| Maquette Inviter | 24 % | 32 % | 49 / 27 | y 868-1574, 44 % | Subi |
| Site, CGU (mobile) | 9 % | 36 % | 40 / 51 | 5 % | Rythme régulier, sans temps fort |
| Site, suppression (bureau) | 4 % | 13 % | 43 / 29 | y 466-900, 48 % | Subi |
| Site, compte supprimé (mobile) | 4 % | 14 % | 40 / 24 | y 772-1688, 54 % | Subi |

### Où l'œil entre : poids des masses à l'œil flou

| Écran | 1re masse | 2e masse | 3e masse | Est-ce le bon ordre ? |
|---|---|---|---|---|
| Accueil au repos (téléphone) | « Créer une partie » 73 % | « Rejoindre » inactif 13 % | hexagone du signe 6 % | Non : le champ du code est absent |
| Accueil, code saisi (téléphone) | « Créer une partie » 46 % | « Rejoindre » 45 % | hexagone 4 % | Non : égalité |
| Maquette Accueil | « Rejoindre » 87 % | hexagone 6 % | nom 5 % | Oui |
| Connexion (banc) | hexagone 67 % | nom 33 % | bouton Google : sous le seuil | Oui pour la marque ; l'action se devine |
| Attente en échec (banc) | « Réessayer » 85 % | hexagone 9 % | nom 5 % ; message 1 % | Non : la cause est absente |
| Pseudo, disponible (banc) | « Continuer » 92 % | titre 6 % | hexagone du relief 2 % | Acceptable |
| Couleur, feuille seule (téléphone) | les dix pastilles 66 % | bouton inactif 25 % | aperçu 4 % | Non : l'aperçu devrait suivre les pastilles |
| Avertissement, feuille seule (banc) | « J'ai compris » 97 % | titre 3 % | texte : sous le seuil | Non |
| Jeu (téléphone, clair) | le nœud de routes blanches 60 % | routes du bas 11 % | routes 11 % | Non : il n'y a pas de sujet |
| Maquette Jeu au repos | territoire du joueur 70 % | ocre et bouton « Partie » 14 % | émeraude 11 % | Oui |
| Site, compte supprimé | tout le texte en un bloc 70 % | en-tête 30 % | — | Non : la confirmation est noyée |

### Contrastes utiles au constat

| Paire | Rapport |
|---|---|
| Bouton plein / fond | 10,49 |
| Bouton inactif / fond | 1,51 |
| Champ de saisie / fond (hors contour) | 1,13 |
| Route / toit, clair et sombre | 1,32 et 1,44 |
| Bouton « Recentrer » / carte autour | 1,18 |
| Maquette, bouton « Partie » / alentours | 8,53 |

### Le test d'échange

Si l'on remplace « Arpendo » et l'hexagone par une autre marque, que reste-t-il de propre au jeu ?

| Écran | Ce qui resterait propre à Arpendo |
|---|---|
| Attente, Connexion, Mise à jour, modales | Rien |
| Accueil | Le texte (« voler une tuile ») et la durée ; rien dans l'image |
| Pseudo | Le relief |
| Couleur | L'aperçu en hexagones |
| Jeu aujourd'hui | L'angle de vue et la carte sans noms ; rien du territoire |
| Maquette Jeu | Tout |
| Site | Rien |

## Hypothèses et limites

- Connexion, Pseudo, l'avertissement et les modales n'ont pas été photographiés au téléphone : je les juge
  au banc, à 360 × 800 dp. Sur le téléphone réel, plus grand en dp, les vides seraient plus marqués.
- Le poids à l'œil flou mesure le contraste de luminance, pas la couleur ni le sens : un rouge vif de
  luminance moyenne y est sous-estimé. Je m'en sers pour ordonner, pas pour noter.
- Le vide de la maquette Connexion et celui de l'Attente sont jugés « voulus » : c'est un jugement, pas une
  mesure.
- J'ai regardé en taille réelle 65 des 267 images : chaque écran, avec ses états principaux, surtout
  en clair, et les modes sombres et les 200 % qui changent la composition. Les autres sont des variantes de
  texte ou de mode, connues par l'index.
