# 03 — La grille, les alignements, les espacements

**La grille** : les lignes invisibles sur lesquelles les éléments s'alignent. Quand elles sont peu nombreuses et
partagées, un écran paraît rangé, même vide. Quand elles se multiplient, il paraît bricolé, même si chaque élément est
juste.

**Unités.** `px` = pixels de l'image. `dp` = l'unité d'Android, la même taille physique sur tous les téléphones. Au
téléphone, 1 dp = 2,35 px ; au banc Unity, 3 px ; sur le site mobile et les maquettes, 2 px. Les écarts sont mesurés
**d'encre à encre** (de la dernière ligne de pixels visibles d'un élément à la première du suivant) : c'est ce que voit
l'œil, et c'est toujours plus que la valeur écrite dans le code, parce qu'une ligne de texte a du vide au-dessus et
au-dessous d'elle.

**Hypothèses.** Le téléphone de l'audit (460 × 1020 dp) est pris comme un cas normal, pas comme une exception.
Connexion, Pseudo, Mise à jour, la modale et le bandeau n'ont pas été photographiés au téléphone : ce que j'en dis vient
du banc, à 360 × 800 dp. Quand j'en déduis ce qui se passerait au téléphone, je l'écris.

---

## Verdict

Les marges de côté sont tenues au pixel près : 16 dp partout. Le problème est ailleurs. La mise en page a été
**réglée pour un seul écran, 360 × 800 dp**, puis figée : sur le vrai téléphone, plus grand, toute la place gagnée tombe
en un seul bloc de vide, pendant que le contenu reste serré comme sur le petit. À l'intérieur du contenu, **presque
tous les écarts se ressemblent**, si bien que rien ne dit ce qui va ensemble. Et d'un écran à l'autre, la même chose
(le logo, un message d'échec, « Réessayer ») change de place et d'alignement, sans que le joueur puisse en deviner la
raison. C'est réparable sans toucher aux couleurs, au logo ni aux fonctions.

---

## Ce qui marche, et qu'il faut garder

- **La marge de 16 dp ne ment jamais** : 38 px au téléphone, 48 px au banc, 32 px sur le site mobile et les maquettes,
  à gauche comme à droite.
- **Le code n'invente pas ses espacements** : 91 emplois des valeurs communes dans les feuilles de style de l'app, contre
  3 valeurs hors de l'échelle. La discipline est là ; ce sont les choix qu'elle applique qu'il faut revoir.
- **Le bouton principal est au même endroit** sur cinq vues du banc (y = 2184 à 2351) et sur l'Accueil et la feuille au
  téléphone (y = 2231 à 2361). Le pouce apprend une seule place.
- **Le message sous un champ garde sa ligne en réserve** : entre « repos », « code faux » et « code saisi », ni le champ
  ni les boutons ne bougent d'un pixel (1331, 1566, 2231).
- **Le logo ne bouge pas** entre l'attente, l'échec et la mise à jour (y = 831 dans les trois).
- **Le relief de l'écran Pseudo est posé avec soin** : le bas des courbes (y = 383) tombe à 2 px de la ligne de base
  du titre (la ligne sur laquelle les lettres reposent, y = 381), et leur bord droit est sur la marge.
- **Le rythme du site est le meilleur des trois surfaces** : 40 px avant un intertitre, 18 après, soit 2,2 fois plus.
  On voit où commence chaque partie, sans aucun trait. C'est ce qui manque à l'Accueil.
- **La liste des joueurs, en maquette, a de vraies colonnes** : noms à x = 88, nombres calés à droite sur x = 687.

---

## Constats

### 03-1 — Accueil : toute la place gagnée va au logo, rien au formulaire

- **Image** : `captures/telephone/accueil-repos-clair.png` (et `captures/unity/accueil-repos-clair.png` pour comparer)
- **Zone** : tout l'écran ; le vide va de y = 0 à 480 et de y = 881 à 1262, le formulaire de y = 1263 à 2361.
- **Mesure** : 481 px vides au-dessus du signe et 382 px sous l'accroche, soit 863 px : 36 % de la hauteur. Dans le
  formulaire, dix écarts de 22 à 53 px (9 à 23 dp). Le vide sous l'accroche vaut 7 fois le plus grand écart du
  formulaire. Au banc, à 360 × 800, ce même vide n'est que de 215 px (72 dp contre 163 au téléphone), et les écarts du
  formulaire sont les mêmes en dp.
- **Cause** : `client/Assets/Arpendo/Client/Interface/Accueil.uss`:20-22 : seuls les deux blocs `accueil__blanc`
  s'étirent, l'un au-dessus du logo, l'autre au-dessous (`Partie/EcranDAccueil.cs`:68-70). Le commentaire de tête
  (lignes 2 à 4) l'assume : à 360 × 800, « les écarts sont au plus court, et le reste va autour du bloc de marque ».
- **Effet ressenti** : deux écrans collés l'un sur l'autre. En haut, un logo qui flotte dans le vide ; en bas, un
  formulaire tassé contre le bord. On a l'impression d'un écran pas fini plutôt que d'un écran aéré.
- **Gravité** : 4
- **Piste** : fixer le vide au-dessus du logo (48 dp) et donner la place restante d'abord aux écarts entre les groupes,
  jusqu'à 48 dp autour de « ou » et 24 dp dans « Créer » ; le reste seulement va entre le logo et le formulaire.

### 03-2 — Accueil : rien ne dit ce qui va ensemble

- **Image** : `captures/telephone/accueil-repos-clair.png`
- **Zone** : de « Rejoindre » (y = 1566) à « Créer une partie » (y = 2361).
- **Mesure** : entre les deux groupes, 56 px du bouton « Rejoindre » au trait, 65 px du trait au titre suivant. À
  l'intérieur d'un groupe, jusqu'à 43 px. Le rapport est de 1,3 à 1,5 ; il en faut au moins 2 pour que l'œil sépare sans
  réfléchir. Dans « Créer une partie », cinq écarts de suite : 34, 39, 40, 39 et 33 px, donc 3 dp de différence au plus.
  « 30 min » et « 1 mois » sont à 40 px du curseur qu'ils légendent et à 39 px du paragraphe qui n'a rien à voir.
- **Cause** : `Accueil.uss`:38-42, `space-3` (12 dp) de part et d'autre de « ou », alors que la spécification §1.1 donne
  `space-6` (24 dp) à la « séparation entre blocs » ; et `Curseur.uss`:23-27, une ligne de 48 dp pour une poignée de
  22 dp, qui éloigne les légendes de leur curseur de 13 dp invisibles.
- **Effet ressenti** : une pile uniforme. Il faut lire chaque ligne pour comprendre qu'il y a deux choix. Le trait et
  les deux titres font à la main le travail que l'espace devrait faire seul.
- **Gravité** : 3
- **Piste** : trois distances seulement, bien distinctes : 8 dp entre un élément et sa légende, 16 dp entre deux
  éléments d'un groupe, 40 dp ou plus entre les groupes ; remonter « 30 min » et « 1 mois » contre le curseur sans
  réduire sa zone tactile.

### 03-3 — Trois largeurs de colonne presque égales, et une feuille sans axe

- **Image** : `captures/telephone/feuille-couleur-3-clair.png`, `captures/unity/feuille-couleur-choisie-clair.png`,
  `captures/unity/modale-pseudo-clair.png`
- **Zone** : la feuille « Choisis ta couleur » (le panneau qui monte du bas), de y = 1205 à 2361 au téléphone ; au banc,
  les bords gauche et droit de la grille de couleurs et de la modale (la boîte de confirmation).
- **Mesure** : au téléphone, le titre part à x = 40 (17 dp), l'aperçu à x = 428 (182 dp), les couleurs à x = 176 (75 dp),
  le bouton à x = 38 (16 dp) : quatre bords gauches pour quatre éléments. Au banc, la grille des couleurs fait 312 dp
  (x = 72 à 1007), la modale 320 (x = 60 à 1019), tout le reste 328 (x = 48 à 1031) : des retraits de 8 et 4 dp.
- **Cause** : `Couleurs.uss`:30-37, `width: 320px` ; `Couleurs.uss`:7-10, aperçu centré ; `Modale.uss`:27-29,
  `width: 320px`. Les règles viennent de la spécification §5.3 (« 312 dp, ce qui tient dans 360 dp ») et §2.6
  (« min(320 dp, …) ») : des calculs faits pour un seul écran.
- **Effet ressenti** : à 360 dp, des bords qui se ratent de peu, ce qui se lit comme une erreur et non comme un choix.
  Au téléphone, les couleurs sont un îlot au milieu d'un titre calé à gauche et d'un bouton qui prend toute la largeur :
  l'œil fait un zigzag.
- **Gravité** : 3
- **Piste** : la grille prend toute la colonne (cinq pastilles réparties de marge à marge), la modale les mêmes marges
  de 16 dp que le reste, et l'aperçu se cale sur la grille : même bord gauche, ou même largeur.

### 03-4 — Les feuilles ont une hauteur fixe : un trou au milieu

- **Image** : `captures/telephone/feuille-couleur-3-clair.png`, `captures/unity/feuille-avertissement-clair.png`
- **Zone** : au téléphone, y = 1844 à 2230, entre les couleurs et « Entrer dans la partie » ; au banc, y = 1833 à 2183,
  entre le lien et « J'ai compris », et y = 1080 à 1238, au-dessus de « Joue prudemment ».
- **Mesure** : 387 px vides sur les 1320 px de la feuille au téléphone (29 %, 165 dp), contre 42 dp au banc pour le même
  contenu. Sur l'avertissement, 351 px (117 dp) vides avant le bouton, et 159 px (53 dp) au-dessus du titre alors que la
  marge de côté en fait 16 : la bande de la poignée est gardée, sans poignée dedans.
- **Cause** : `Feuille.uss`:20-25, `height: 55%` pour toutes les feuilles (spécification §2.5, « un seul point
  d'ancrage ») et `Feuille.uss`:46-51, 48 dp réservés à la poignée même quand il n'y en a pas (§6).
- **Effet ressenti** : on dirait qu'il manque quelque chose entre les couleurs et le bouton. Le bouton n'a plus l'air de
  valider ce qu'on vient de choisir.
- **Gravité** : 3
- **Piste** : contester la règle du §2.5 : la feuille prend la hauteur de son contenu, 24 dp avant le bouton, avec 55 %
  comme plafond et non comme valeur ; sans poignée, 24 dp au-dessus du titre.

### 03-5 — Accueil, clavier ouvert : le logo est coupé en deux

- **Image** : `captures/telephone/accueil-code-faux-clavier-clair.png`, `captures/telephone/accueil-clavier-sombre.png`
  (au banc, `captures/unity/accueil-clavier-clair.png` est propre)
- **Zone** : haut de l'écran, y = 136 à 242, au centre.
- **Mesure** : il reste 106 px des 225 px du signe, et 40 px des 111 px de l'hexagone, tranché net à y = 136.
  « Rejoindre une partie » commence à y = 475 au lieu de venir en haut. Au banc, le même état montre le titre à y = 61
  et plus rien du logo.
- **Cause** : la spécification §5 veut que le logo « défile hors de l'écran ». `Accueil.uss`:82-85 ajoute pour cela
  96 dp de vide sous la colonne « sur un écran plus haut que 360 × 800 » : ce n'est pas assez ici, le défilement
  s'arrête en chemin. (Au téléphone, « Créer une partie » finit même à 16 dp du clavier : ces 96 dp n'ont pas l'air
  appliqués. Raison exacte non vérifiée.)
- **Effet ressenti** : un défaut franc. C'est l'instant où l'on tape son code, donc le premier geste d'un invité, et la
  marque y paraît abîmée.
- **Gravité** : 3
- **Piste** : clavier ouvert, retirer le bloc de marque du flux (il disparaît, en fondu), au lieu de compter sur un
  défilement dont la longueur dépend de l'écran.

### 03-6 — Le logo change de place à chaque écran du parcours

- **Image** : `captures/telephone/demarrage-attente-clair.png` et `captures/telephone/accueil-repos-clair.png` ;
  `captures/unity/attente-normal-clair.png`, `captures/unity/connexion-normal-clair.png`,
  `captures/unity/accueil-repos-clair.png`, `captures/unity/accueil-creer-injoignable-clair.png`
- **Zone** : le bloc signe, « Arpendo », « prends du terrain ».
- **Mesure** : haut du signe, au téléphone : y = 979 à l'attente, 481 à l'Accueil, soit un saut de 498 px (21 % de la
  hauteur) entre deux écrans qui se suivent. Au banc : 831, puis 312 (Connexion), puis 168 (Accueil), puis 120 quand un
  message d'échec paraît, puis 24 à 200 % de police.
- **Cause** : trois mécanismes pour un seul bloc : centré (`Marque.uss`:55-65), hauteur fixe de 104 dp
  (`Connexion.uss`:9-12), vide étiré (`Accueil.uss`:20-22). Or la spécification §2.1 dit elle-même qu'« un logo qui
  remonte à chaque changement d'état se lit comme une instabilité », et le §4 veut « une seule composition » pour ces
  trois écrans.
- **Effet ressenti** : au lancement, le logo saute vers le haut au moment où l'écran change. Rien ne relie l'attente à
  la suite ; on perd le seul point fixe du démarrage.
- **Gravité** : 3
- **Piste** : une seule hauteur pour le signe sur Attente, Connexion et Accueil, et c'est le contenu qui apparaît dessous.
  Si l'Accueil a besoin d'un logo plus haut, une transition courte qui le fait glisser d'une place à l'autre.

### 03-7 — Le même échec s'affiche à six endroits différents

- **Image** : `captures/unity/pseudo-serveur-injoignable-clair.png`, `captures/unity/attente-echec-clair.png`,
  `captures/unity/connexion-erreur-clair.png`, `captures/unity/accueil-serveur-injoignable-clair.png`,
  `captures/unity/feuille-couleur-echec-clair.png`, `captures/unity/feuille-couleur-prise-clair.png`
- **Zone** : le message d'échec et le bouton « Réessayer » de chaque vue (tableau ci-dessous).
- **Mesure** : six couples place et alignement pour sept vues. « Réessayer » a quatre formes : plein, 984 × 168 px en bas ;
  contour, 984 × 144 px sous le champ ; contour, 298 × 144 px centré ; texte seul à droite dans le bandeau. Sur le site,
  une cinquième : 192 × 96 px calé à gauche.
- **Cause** : chaque écran a sa règle : `Champs.uss`:67-75 (à gauche, avec icône), `Boutons.uss`:107-111 (centré, sous le
  bouton), `Connexion.uss`:27-29 (centré, au-dessus), `Couleurs.uss`:45-59 (centré à la place de la grille, ou à gauche
  sous elle), `Marque.uss`:73-75. La spécification les décrit écran par écran (§2.1, §4, §4.1, §5.1 à 5.3), jamais comme
  une seule chose.
- **Effet ressenti** : on ne sait pas où regarder quand ça rate. Une phrase noire centrée sous un bouton ne se lit pas
  comme un problème, et le joueur retape.
- **Gravité** : 3
- **Piste** : une seule règle : le message d'échec est juste au-dessus du bouton qui a échoué, aligné à gauche, avec son
  icône ; « Réessayer » a toujours la largeur de la colonne.

| Vue (banc) | Où est le message | Alignement | Icône | « Réessayer » |
|---|---|---|---|---|
| Pseudo | sous le champ, y = 768 | gauche, x = 133 | oui | contour, pleine largeur |
| Accueil, code faux | sous le champ, y = 1179 | gauche, x = 133 | oui | — |
| Accueil, serveur | **sous** le bouton, y = 1393 | centré, x = 269 | non | — |
| Connexion | **au-dessus** du bouton, y = 1912 | centré, x = 183 | non | — |
| Attente | sous le logo, y = 1441 | centré, x = 269 | non | plein, tout en bas |
| Feuille, couleurs absentes | au milieu, y = 1768 | centré, x = 52 | non | contour, 298 px, centré |
| Feuille, couleur prise | sous la grille, y = 2008 | gauche, x = 50 | non | — |

### 03-8 — Le bouton qu'on vient de toucher se dérobe quand il échoue

- **Image** : `captures/unity/accueil-repos-clair.png` contre `captures/unity/accueil-creer-injoignable-clair.png` ;
  `captures/unity/feuille-couleur-choisie-clair.png` contre `captures/unity/feuille-couleur-entree-injoignable-clair.png`
- **Zone** : le bouton du bas, et toute la colonne au-dessus de lui.
- **Mesure** : le bouton passe de y = 2184 à 2088 : 96 px, 32 dp, plus de la moitié de sa hauteur. Sur l'Accueil, tout
  monte avec lui : « Rejoindre une partie » de 895 à 799, le logo de 168 à 120. Sur la feuille, la grille monte de 18 px.
  À l'inverse, le champ du code garde la place de son message : code saisi, il reste 104 px vides (44 dp) entre lui et
  « Rejoindre » (`captures/telephone/accueil-code-saisi-clair.png`, y = 1462 à 1565).
- **Cause** : `Interface/ActionEtMessage.cs`:29-37 : le message n'a pas de place tant qu'il est vide, puis il en prend ;
  la colonne étant calée en bas, tout remonte. Le champ, lui, garde sa ligne. Deux règles opposées sur le même écran.
- **Effet ressenti** : tout l'écran sursaute au moment où ça rate, et un second appui au même endroit tombe sous le
  bouton. L'app paraît fragile justement quand elle devrait rassurer.
- **Gravité** : 3
- **Piste** : écrire l'échec dans une place qui existe déjà : la ligne sous le champ pour « Rejoindre », la place de
  l'encart pour « Créer » ; le bouton ne bouge jamais.

### 03-9 — Accueil : cinq bords gauches dans une même colonne

- **Image** : `captures/telephone/accueil-code-faux-clair.png`
- **Zone** : bord gauche, de x = 38 à 104, de y = 1331 à 2090.
- **Mesure** : champ et boutons à x = 38 ; icône d'erreur à x = 43 ; premier point du curseur à x = 54 ; code saisi à
  x = 66 ; message d'erreur à x = 104. Sans erreur, l'aide est à x = 39 : le texte saute donc de 65 px vers la droite
  quand l'icône paraît. Le curseur s'arrête 16 px avant la colonne de chaque côté, et « 30 min » est centré à x = 80 sous
  un point placé à x = 63 ; « 1 mois », à x = 999 sous un point à 1015.
- **Cause** : `Curseur.uss`:22-27, un retrait de 11 dp égal à la demi-poignée ; `Champs.uss`:67-75, l'icône devant le
  message. La maquette, elle, posait le curseur de marge à marge (x = 32 à 687).
- **Effet ressenti** : le bord gauche tremble. On ne sait pas dire quoi, mais la colonne n'a pas l'air droite.
- **Gravité** : 2
- **Piste** : le rail va de marge à marge et la poignée dépasse d'un demi-diamètre ; le message s'aligne sur le texte du
  champ (même x), ou l'icône passe à droite du message : deux bords gauches au plus.

### 03-10 — Connexion : la place gardée pour un message rare, et la moitié de l'écran vide

- **Image** : `captures/unity/connexion-normal-clair.png`, `captures/unity/connexion-bandeau-clair.png`,
  `captures/unity/pseudo-hors-ligne-clair.png`
- **Zone** : y = 0 à 311 au-dessus du signe ; y = 824 à 2015 entre l'accroche et le bouton Google.
- **Mesure** : 1192 px vides d'un seul tenant, la moitié de la hauteur (397 dp). La hauteur du
  logo, 312 px, vient du calcul du bandeau et non de la composition. Quand le bandeau (le message posé en haut) paraît, il finit à
  24 px du signe, soit 8 dp : la réserve ne suffit même pas à le détacher. Sur Pseudo, il recouvre le relief.
- **Cause** : `Connexion.uss`:9-12 : 104 dp = la hauteur d'un bandeau de deux lignes plus 8 dp ; le même calcul est repris
  dans `Pseudo.uss`:8-13. L'état ordinaire est dessiné autour de l'exception.
- **Effet ressenti** : le tout premier écran de l'app n'a pas de composition : deux objets, chacun dans son coin, sans
  rien qui les tienne. (Au téléphone, plus haut, le vide serait plus grand encore : déduit, pas photographié.)
- **Gravité** : 3
- **Piste** : placer le logo pour l'état normal, au tiers de la hauteur utile par exemple ; quand le bandeau paraît, il
  pousse le logo ou passe devant, une fois sur cent.

### 03-11 — La plaque Mapbox est collée au bas de l'écran

- **Image** : `captures/telephone/jeu-repos-clair.png`, `captures/telephone/jeu-decentre-clair.png`
- **Zone** : bas gauche, x = 38 à 797, y = 2325 à 2399.
- **Mesure** : 38 px de marge à gauche, 0 en bas : le contour est sur les deux dernières lignes de l'image. Les coins
  arrondis du bas butent contre le bord. Dedans, 8 à 10 px (4 dp) entre le contour et ce qu'il entoure, 10 px entre le
  logo et « © Mapbox », mais 21 à 23 px entre les liens. « Recentrer » finit à y = 2174 : 151 px plus haut, sans lien avec la plaque.
- **Cause** : `Attribution.uss`:10-15, `margin: 0 var(--space-4)` et `padding: 0 var(--space-1)` ; spécification §7.0,
  « tout en bas ».
- **Effet ressenti** : une étiquette qui a glissé. Comme c'est le seul élément fixe de la carte aujourd'hui, c'est lui
  qui donne le ton de l'écran de jeu.
- **Gravité** : 2
- **Piste** : ou bien une vraie pastille, à 8 dp du bas et 16 dp du côté, avec 8 dp dedans ; ou bien une bande qui touche
  franchement les deux bords, sans coins arrondis. Pas un entre-deux.

### 03-12 — Maquette du Jeu : la pastille « ↓ 200 » est posée sur le score

- **Image** : `captures/maquettes/jeu-etat-nominal-clair.png`, `captures/maquettes/jeu-mode-sombre-sombre.png`
- **Zone** : puce du haut à gauche ; pastille de x = 303 à 391, y = 136 à 184.
- **Mesure** : « 12 400 » occupe x = 245 à 351, y = 122 à 147 : la pastille en couvre 48 px sur 106 en largeur, sur la
  moitié basse des chiffres, et une bonne part de « pts ». Elle dépasse la puce de 8 px par le bas, à cheval sur son contour.
- **Cause** : spécification §7.1, point 3 : la pastille « n'occupe aucune largeur propre », elle est posée « par-dessus
  le bloc de score ». La maquette aggrave : l'animation la décale vers le bas
  (`documents/maquettes/claude-design-v2/ecran-jeu.html`:14, `translateY(0)` au lieu de `-50%`).
- **Effet ressenti** : on ne peut pas lire le nombre au moment précis où il change. Deux étiquettes l'une sur l'autre se
  lisent comme un bug d'affichage.
- **Gravité** : 3
- **Piste** : contester la règle : la pastille se pose sous la puce, calée sur son bord droit à 4 dp, dans la carte ; elle
  ne pousse rien non plus, et elle ne cache rien.

### 03-13 — Maquettes : des listes sans colonnes communes

- **Image** : `captures/maquettes/journal-modale-depuis-la-pile-d-activite-clair.png`,
  `captures/maquettes/parametres-modale-depuis-la-partie-clair.png`, `captures/maquettes/jeu-etat-nominal-clair.png`
- **Zone** : Journal, les heures à droite des bulles, x = 375 à 630 ; Paramètres, x = 96 à 104 et y = 870 à 1455 ; Jeu, la
  pile de messages et le bouton rond du bas.
- **Mesure** : dans le Journal, huit lignes, six départs différents pour l'heure (375, 403, 407, 417, 436, 444) et cinq
  fins (489, 519, 530, 623, 630). Dans Paramètres, « Théo » part à x = 104 et les lignes à x = 96 ; les lignes font 128 ou
  112 px ; « CETTE PARTIE » a 50 px au-dessus et un trait 21 px au-dessous, qui le sépare de la ligne qu'il annonce,
  quand « INFORMATIONS » n'en a pas. Sur le Jeu, la pile finit à y = 1463 et le bouton à y = 1535 : 36 dp d'écart, alors
  que la spécification §7.2.1 leur demande la « même ligne de base ». Six espacements sur dix écrits dans la maquette
  (169 sur 286) sont hors de l'échelle du projet : 5, 3, 2, 10, 9, 7, 6…
- **Cause** : `ecran-jeu.html`:472-493 (chaque bulle épouse son texte, l'heure suit), :551-583 (icônes de 24 et 20 dp avec
  le même écart ; trait au-dessus de chaque ligne), :39 et :74 (`bottom:68px` et `bottom:32px`).
- **Effet ressenti** : le Journal se lit mot à mot, on ne peut pas descendre du regard la colonne des heures. Paramètres a
  l'air d'un assemblage.
- **Gravité** : 2
- **Piste** : Journal : une colonne d'heures fixe, à gauche ou calée à droite, et des lignes de même largeur. Paramètres :
  une case d'icône de 24 dp partout, une seule hauteur de ligne, un trait entre les sections et jamais sous un titre.

### 03-14 — Site : l'en-tête n'en est pas un, et les deux tableaux ne s'accordent pas

- **Image** : `captures/site/cgu-bureau-clair.png`, `captures/site/suppression-du-compte-mobile-clair.png`,
  `captures/site/confidentialite-bureau-pleine-clair.png`
- **Zone** : haut de page, y = 32 à 141 au bureau ; les tableaux de la politique, vers y = 1510 et y = 3300.
- **Mesure** : 25 px entre « Arpendo » et le titre, 35 px entre le titre et son texte (29 sur la page de suppression) : la marque est plus près du titre
  que le titre ne l'est de ce qu'il annonce. Même bord gauche (x = 432), taille d'un intertitre. Sur la même page, la
  deuxième colonne commence à x = 665 dans le premier tableau et à x = 725 dans le second : 60 px d'écart.
- **Cause** : `infra/site/site.css`:53-55 et :62-66, `.logotype` est un paragraphe comme un autre, à 16 px du titre ;
  :96-108, aucune largeur de colonne, donc le navigateur les choisit tableau par tableau.
- **Effet ressenti** : on lit « Arpendo Supprimer ton compte Arpendo » d'une traite. La page a l'air d'un texte collé, pas
  d'une page du jeu.
- **Gravité** : 2
- **Piste** : séparer la marque du titre par 48 px (deux fois l'écart titre-texte), et donner aux deux tableaux la même
  première colonne (40 % de la largeur).

---

## Tableaux de mesure

`mg` et `md` : marges gauche et droite, en dp. « Écart » : distance à l'élément du dessus, d'encre à encre. L'encre d'un
texte commence 1 ou 2 dp après sa boîte : 16 et 17 sont le même bord.

### Accueil, téléphone (`accueil-repos-clair.png`, 2,35 px par dp)

| Élément | y (px) | mg | md | Axe | Écart au-dessus |
|---|---|---|---|---|---|
| Signe | 481–705 | 182 | 182 | centre | 481 px (205 dp), depuis le haut de l'écran |
| « Arpendo » | 740–816 | 163 | 164 | centre | 34 px (14,5) |
| Accroche | 845–880 | 170 | 170 | centre | 28 px (11,9) |
| « Rejoindre une partie » | 1263–1308 | 17 | — | gauche | **382 px (162,7)** |
| Champ | 1331–1461 | 16 | 16 | colonne | 22 px (9,4) |
| Aide | 1494–1522 | 17 | — | gauche | 32 px (13,6) |
| « Rejoindre » | 1566–1696 | 16 | 16 | colonne | 43 px (18,3) |
| « ou » (trait à y ≈ 1753) | 1746–1766 | 16 | 16 | centre | 49 px (20,9) |
| « Créer une partie » | 1820–1864 | 17 | — | gauche | 53 px (22,6) |
| Durée / 24 h | 1899–1936 | 17 | 17 | deux bords | 34 px (14,5) |
| Curseur | 1976–2027 | **23** | **23** | en retrait | 39 px (16,6) |
| 30 min / 1 mois | 2068–2088 | 17 | 17 | deux bords | 40 px (17,0) |
| Encart, deux lignes | 2128–2197 | 17 | 45 | gauche | 39 px (16,6) |
| « Créer une partie » | 2231–2361 | 16 | 16 | colonne | 33 px (14,1) |

Treize écarts, **onze valeurs différentes**, alors que la feuille de style n'en écrit que trois (8, 12, 16) : la hauteur
des lignes ajoute à chaque fois un reste que l'œil voit et que le code ne compte pas. Sans le grand vide, tout tient
entre 22 et 53 px.

### Feuille « Choisis ta couleur », téléphone (`feuille-couleur-3-clair.png`)

| Élément | y (px) | mg | md | Écart au-dessus |
|---|---|---|---|---|
| Titre | 1205–1247 | 17 | — | 125 px (53) depuis le haut de la feuille |
| Aperçu | 1301–1525 | **182** | 182 | 53 px (22,6) |
| Couleurs, rang 1 | 1564–1694 | **75** | 75 | 38 px (16,2) |
| Couleurs, rang 2 | 1713–1843 | **75** | 75 | 18 px (7,7) |
| « Entrer dans la partie » | 2231–2361 | 16 | 16 | **387 px (164,8)** |

### Connexion, banc (3 px par dp)

| Élément | y (px) | mg | md | Décalage du centre | Écart au-dessus |
|---|---|---|---|---|---|
| Signe | 312–599 | 132 | 132 | 0 | 312 px (104) |
| « Arpendo » | 645–741 | 114 | 115 | −1,5 px | 45 px (15) |
| Accroche | 778–823 | 121 | 121 | 0 | 36 px (12) |
| Bouton Google | 2016–2183 | 16 | 16 | 0 | **1192 px (397)** |
| Liens | 2265–2299 | 80 | 84 | −5,5 px | 81 px (27) |

### Pseudo, banc (`pseudo-disponible-clair.png`)

| Élément | y (px) | mg | md | Écart au-dessus |
|---|---|---|---|---|
| Relief | 0–383 | 216 | 16 | 0 : il touche le haut de l'écran |
| Titre | 327–395 | 17 | — | 57 px au plus près des courbes |
| Sous-titre | 442–488 | 17 | — | 46 px (15,3) |
| Champ | 570–737 | 16 | 16 | 81 px (27) |
| Message / compteur | 768–827 | 18 (icône), 44 (texte) | 17 | 30 px (10) |
| « Continuer » | 2184–2351 | 16 | 16 | 1356 px (452), clavier fermé |

### Attente et Mise à jour, banc

| Élément | Attente, échec | Mise à jour |
|---|---|---|
| Signe, y | 831–1118 | 831–1118 |
| Accroche → texte suivant | 98 px (32,7) | 97 px (32,3) |
| Titre → texte | — | 57 px (19) |
| Texte → bouton | 697 px (232) | 426 px (142) |
| Alignement des textes | centré | centré (les seuls titre et paragraphe centrés de l'app) |

### Feuille « Joue prudemment » et modale du pseudo, banc

| Élément | y (px) | mg | md | Écart au-dessus |
|---|---|---|---|---|
| Feuille : titre | 1239–1307 | 16 | — | **159 px (53)** depuis le haut de la feuille |
| Feuille : paragraphe, cinq lignes | 1378–1702 | 16 | 22 à 57 | 70 px (23,3) |
| Feuille : lien | 1800–1832 | 17 | — | 97 px (32,3) |
| Feuille : « J'ai compris » | 2184–2351 | 16 | 16 | **351 px (117)** |
| Modale : boîte | 783–1616 | **20** | **20** | — |
| Modale : titre | 869–938 | 45 | — | 86 px (28,7) |
| Modale : texte | 997–1115 | 44 | — | 58 px (19,3) |
| Modale : action | 1197–1364 | 44 | 44 | 81 px (27) |
| Modale : « Modifier » | 1401–1544 | 44 | 44 | 36 px (12) |

### Écran Jeu, téléphone (`jeu-decentre-clair.png`)

| Élément | x (px) | y (px) | Marges |
|---|---|---|---|
| Plaque Mapbox | 38–797 | 2325–2399 | gauche 38 px, **bas 0** |
| Dans la plaque | logo 47–159, « © Mapbox » 170, « © OpenStreetMap » 321, « Improve » 569 | — | 8 à 10 px au contour et après le logo, 21 à 23 px entre les liens |
| « Recentrer » | 911–1042 | 2044–2174 | droite 38 px, 151 px au-dessus de la plaque |

### Site

| Écart | CGU mobile | CGU bureau | Suppression |
|---|---|---|---|
| « Arpendo » → titre | 25 px | 25 px | 25 px |
| Titre → texte | 35,5 px | 35 px | 29 à 30 px |
| Texte → intertitre | 40 px | 40 px | — |
| Intertitre → texte | 19 px | 18 px | — |
| Entre paragraphes | 28 px | 28 px | 24 px |

Colonne de 576 px au bureau (x = 432 à 1007), 358 px au mobile. Dans la même place de la page de suppression, le bouton
Google est à 53 px du texte et « Réessayer » à 21 px : l'un remplace l'autre 32 px plus bas.

### Maquettes (2 px par dp)

| Écran | Ce qui est aligné | Ce qui ne l'est pas |
|---|---|---|
| Accueil | tout sur x = 32 et 687 ; curseur compris ; 31 à 37 dp autour de « ou » contre 12 à 20 dedans | poignée du curseur 4 px sous son rail (y = 1145,5 contre 1141,5) |
| Partie, Joueurs | noms à x = 88, nombres à droite sur 687, lignes de 128 px | — |
| Partie, Inviter | tout sur x = 32 et 687 | — |
| Journal | bulles à x = 108 | heures : 6 départs, 5 fins ; cinq largeurs de bulle |
| Paramètres | icônes à x = 34 à 39 | textes à x = 96 et 104 ; lignes de 128 et 112 px |
| Avertissement | tout sur x = 82 et 637 | 349 px (175 dp) vides avant le bouton |
| Jeu | puces à x = 32 et 687 | pile et bouton du bas décalés de 72 px (36 dp) |

La maquette de l'Accueil sépare mieux ses deux moitiés que l'app : 37 et 31 dp autour de « ou », contre 12 à 20 entre le
champ, le bouton, le curseur et ses légendes. L'app a perdu ce contraste en ajoutant deux titres, une aide et un encart sans agrandir
les écarts.

---

## Regardé et laissé de côté

- « Durée de la partie » et « 24 h » reposent sur la même ligne à 1 px près au téléphone : juste.
- L'hexagone du signe est 4,5 px à gauche du centre de l'écran (2 dp) parce que le dessin est asymétrique : le tracé est
  fixe, et l'œil ne le voit pas.
- Les deux liens de Connexion sont décalés de 5,5 px vers la gauche, parce que « CGU » (24 dp) flotte dans une cible de
  48 dp (`Boutons.uss`:61-65), et le point médian de la maquette a disparu : un détail, à reprendre avec 03-10.
- Le bandeau avec action tombe à sept lignes et coupe « autom / atique » à 200 % de police
  (`captures/unity/bandeau-action-clair-200.png`). L'app ne montre pas encore cet état ; à régler avant de le lever :
  l'action passe sous le message dès que celui-ci dépasse deux lignes.
