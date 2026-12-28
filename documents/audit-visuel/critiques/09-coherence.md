# 09 — La cohérence

Le même élément, posé côte à côte sur les trois surfaces et sur chaque écran : ce qui diverge, ce qui
s'est perdu entre la maquette et l'app, ce que la spécification promet et que l'écran ne rend pas.

**Méthode.** Celle du skill `audit-spec-ui` : les tableaux d'abord, le jugement ensuite. J'ai regardé les
images, monté des planches comparatives ramenées à la même échelle, mesuré les pixels, puis lu l'USS (la
feuille de style d'Unity), le C#, le CSS du site et les § de la spec. Les relevés des photographes n'ont
été lus qu'après. Trois échelles : téléphone 2,35 px par dp, banc 3, maquettes et site 2.

**Quelques mots.** Un **dp** est l'unité de taille d'Android, indépendante de la finesse de l'écran. Un
**rapport de contraste** compare la clarté de deux couleurs : 1 pour 1 veut dire identiques, 21 pour 1 noir
sur blanc ; sous 3 pour 1, une forme se distingue mal. L'**élévation** est l'effet qui fait paraître une
surface posée au-dessus d'une autre. Un **jeton** est une valeur nommée et partagée (une couleur, un écart).

---

## Verdict

L'app respecte ses jetons avec une rigueur rare, et c'est justement ce qui trompe : elle est cohérente avec
elle-même dans le vide, pas avec ce qu'on lui avait promis. Entre la maquette et l'app, tout ce qui donnait
du corps est tombé en silence : la couleur, l'illustration de « Joue prudemment », les ombres, les icônes, la
différence entre bouton principal et bouton secondaire. Rien ne les a remplacés, alors que les documents
continuent de les annoncer. Le site, lui, ne porte de la marque que des couleurs de fond : ni signe, ni vert,
ni lien visuel avec l'app. On ne regarde donc pas trois surfaces d'un même jeu, mais une belle promesse (la
maquette), un squelette bien aligné (l'app) et un document (le site).

## Forces — à garder

1. **Les couleurs sont exactement les mêmes partout.** Les six couleurs du site (`site.css`, lignes 18 à 23 et
   28 à 33) sont celles de l'app (`Clair.uss`, `Sombre.uss`), au code près, dans les deux modes.
2. **La marge de 16 dp tient sur tous les écrans pleins, la feuille, le site et la maquette** : 38 px au
   téléphone, 48 au banc, 32 au site.
3. **Un seul bouton d'action, réellement unique** : 56 dp de haut, angle de 8 dp, mêmes couleurs sur Attente,
   Mise à jour, Pseudo, Accueil, feuille et modale. Une seule classe USS le porte.
4. **Le champ de saisie est un vrai composant** : repos, focus et refus se distinguent, et le site reprend le
   même dessin (fond, contour, angle, trait de 2 px au focus).
5. **Le relief du choix du pseudo.** C'est le seul endroit de l'app où le langage propre à Arpendo (les courbes
   de niveau) sert à autre chose qu'au logo. Il prouve que ce langage marche.
6. **Le mode sombre des écrans pleins** : le signe, le nom et les boutons passent au vert pâle avec justesse.
7. **Le code de partie garde sa police à lettres de même largeur** sur la maquette, le banc et le téléphone. Je
   l'avais cru perdu sur le téléphone ; la mesure dit le contraire (pas constant entre les lettres).
8. **Le tutoiement et les phrases courtes** sont les mêmes dans l'app et sur le site, jusqu'au titre « Joue
   prudemment », repris dans les CGU.

---

## Constats

### 09-1 — L'écran Jeu : la maquette promet de la couleur, le téléphone montre un plan beige

- **Image** : `captures/telephone/jeu-decentre-clair.png`, `captures/telephone/jeu-decentre-sombre.png`,
  `captures/maquettes/jeu-etat-nominal-clair.png`
- **Zone** : tout l'écran ; au téléphone, seuls objets : le rond (x 911-1042, y 2044-2174) et la plaque Mapbox
  (x 38-797, y 2325-2399).
- **Mesure** : pixels de couleur franche (écart entre canaux supérieur à 70) : 21,8 % dans la maquette, 0,0 % au
  téléphone, dans les deux modes. Rapports de contraste entre surfaces de la carte claire : sol et eau 1,06 ;
  sol et toit 1,07 ; sol et mur 1,19 ; sol et route 1,24 ; le plus fort de tous, mur et route, 1,47. Au centre de
  Paris, les toits couvrent 47 % des quatre cinquièmes hauts de l'image, contre 1,5 % du bâti dans la maquette.
- **Cause** : deux causes à ne pas confondre. (a) **La couche des hexagones n'est pas encore dans le code**
  (aucune mention dans `client/Assets/Arpendo/Carte/`) : c'est un état d'avancement, pas une faute de dessin.
  (b) La règle, elle, est en cause : `03-identite-visuelle.md` §1 réserve la couleur aux joueurs (« La couleur
  […] appartient exclusivement aux joueurs ») et la spec §3.2 choisit cinq teintes de fond presque égales
  (`CouleursDuFond.cs`). Tant qu'aucun joueur ne possède rien, l'écran n'a aucune couleur : ce sera aussi le cas
  de **toute partie neuve** (§3.3 : « une partie neuve n'a aucune tuile »). Enfin, la maquette montre une ville
  presque sans bâtiments, vue à plat ; la vraie carte est dense et en perspective. Aucune maquette ni
  aucune capture ne montre donc les puces, la pile et les hexagones sur la carte réelle.
- **Effet** : on croit voir un fond de plan qui n'a pas fini de charger. C'est l'écart le plus fort entre
  l'image qu'on a en tête et ce qu'on tient dans la main.
- **Gravité** : 4
- **Piste** : refaire la maquette du Jeu sur une vraie capture de la carte en perspective, avec les hexagones et
  l'habillage, en deux états (partie neuve, partie avancée), puis régler l'écart de clarté entre sol, bâti et
  routes sur cette image-là.

### 09-2 — « Joue prudemment » : le seul écran illustré de la maquette est devenu un bloc de texte

- **Image** : `captures/unity/feuille-avertissement-clair.png`,
  `captures/maquettes/entree-en-partie-non-annulable-clair.png`
- **Zone** : app, la feuille entière (y 1080-2400), et sa bande vide au-dessus du titre (y 1080-1230) ; maquette,
  l'en-tête brun (y 113-506).
- **Mesure** : en-tête de 196 dp avec un hexagone blanc de 88 dp et un quadrillage d'hexagones ; dans l'app, 0.
  Couleur franche : 20,7 % de l'image contre 0,0 %. Titre : 30 dp très gras dans la maquette, 24 dp demi-gras dans
  l'app. Coche du bouton disparue. Entre le lien et le bouton, 117 dp vides (relevé des photographes) ; au-dessus
  du titre, 48 dp gardés pour une poignée qui n'existe pas.
- **Cause** : la feuille unique à 55 % (spec §2.5, décision du 7 décembre au journal, « Un seul cran de
  feuille ») n'a plus la hauteur de la carte de la maquette. Le §6 décrit le titre, le texte, le lien et le
  bouton, et ne dit rien de l'illustration : elle a disparu sans être discutée. La bande vide vient de
  `parcours__avertissement` ouverte avec `poignee: false` (`FeuilleDuParcours.cs`, ligne 115), choix du 27
  décembre.
- **Effet** : c'est la première chose que voit un joueur en entrant dans sa première partie, et le seul message
  de sécurité du jeu. Il a l'air d'une boîte de dialogue ordinaire, qu'on ferme sans lire.
- **Gravité** : 3
- **Piste** : rendre à cette feuille un en-tête dessiné, plus bas que celui de la maquette (la bande vide de
  48 dp et une partie des 117 dp le paient), avec l'hexagone « ! » dans les couleurs de la marque.

### 09-3 — Trois niveaux d'élévation promis, aucun rendu, et la feuille n'a même pas son contour

- **Image** : `captures/telephone/feuille-couleur-3-sombre.png`, `captures/unity/modale-compte-banni-sombre.png`,
  `captures/unity/modale-pseudo-clair.png`, `captures/maquettes/parametres-modale-au-menu-hors-partie-clair.png`
- **Zone** : le bord haut de la feuille (y 1080) ; le pourtour de la modale (x 60-1020) ; dans la maquette, le bord
  de la feuille (y 583) et le dégradé d'ombre au-dessus (y 544-583).
- **Mesure** : la spec attribue une élévation à quatre familles : puces et bandeau (`elev-1`), bouton flottant
  (`elev-3`), feuille et modale (`elev-6`). Rendues dans l'app : 0 sur 4. La maquette en dessine 22, hors cadre
  des planches. Contour de 1 dp : présent sur le bandeau, le rond et la plaque Mapbox ; **absent de la feuille et
  de la modale**, alors que la maquette le trace. En sombre, la feuille contre son voile : 1,18 pour 1.
- **Cause** : trois textes qui se contredisent. Spec §1.3 et §2.5 et §2.6 : `elev-6`. Spec §1.6 : « l'identité
  retenue exclut le relief ». Identité §0.1 : « Aucune ombre portée. L'élévation passe par le contour 1 dp ».
  L'app a retiré l'ombre (`Commun.uss`, ligne 38 ; `Feuille.uss`, lignes 2 et 3 ; `Modale.uss`, lignes 2 et 3)
  sans mettre le contour qui devait la remplacer.
- **Effet** : en clair, un rectangle découpé aux ciseaux ; en sombre, une tache à peine plus claire dont on ne
  voit pas où elle commence. Rien n'est « posé » sur rien : c'est une grande part du sentiment de plat.
- **Gravité** : 3
- **Piste** : choisir une seule règle et l'écrire. La moins chère : contour de 1 dp sur toute surface posée
  au-dessus d'une autre, feuille et modale comprises, un peu plus clair en sombre ; et rayer les `elev-*` de la
  spec. Si une ombre est voulue, une image étirée la rend dans UI Toolkit, sans propriété dédiée.

### 09-4 — Accueil : les deux boutons ont le même poids, la maquette avait un premier et un second

- **Image** : `captures/telephone/accueil-code-saisi-clair.png`,
  `captures/maquettes/accueil-rejoindre-ou-creer-apres-connexion-clair.png`
- **Zone** : téléphone, « Rejoindre » (y 1566-1697) et « Créer une partie » (y 2231-2362) ; maquette, « Rejoindre »
  plein (y 798-910) et « Créer une partie » à contour (y 1254-1370).
- **Mesure** : app, deux pavés pleins identiques de 56 dp, même vert ; les aplats verts (boutons, signe, nom)
  couvrent 13,5 % de l'écran au banc (10,6 % au téléphone), contre 7,4 % dans la maquette. Au repos, c'est pire dans l'autre sens : « Rejoindre »
  est un pavé gris et « Créer une partie » le seul bouton plein, alors que la spec fait du code « le premier
  élément » de l'écran (§5.2). « Créer une partie » est écrit deux fois dans le même bloc, en titre et en bouton.
- **Cause** : `EcranDAccueil.cs`, lignes 46 et 51 : deux `Bouton.DAction`. La spec §5 et §5.1 demande « 56 dp,
  pleine largeur » pour les deux sans dire lequel domine, et le bouton secondaire est entré plus tard (§1.9, le 24
  décembre) sans que l'Accueil soit relu.
- **Effet** : l'œil ne sait pas où aller ; l'écran le plus important hors partie ressemble à un formulaire.
- **Gravité** : 3
- **Piste** : « Créer une partie » en bouton secondaire, à contour, comme dans la maquette, et un titre de bloc qui
  ne répète pas le bouton.

### 09-5 — Le site ne porte pas la marque

- **Image** : `captures/site/cgu-mobile-clair.png`, `captures/site/confidentialite-bureau-clair.png`,
  `captures/telephone/accueil-repos-clair.png`
- **Zone** : site mobile, « Arpendo » en haut à gauche (x 32-195, y 62-102) ; site bureau (x 432-514, y 30-50) ; app,
  bloc de marque (x 384-694, y 481-880).
- **Mesure** : app : signe de 96 dp, nom de 34 dp en vert, accroche. Site : le nom seul, 20 px, dans le noir du
  texte, plus petit que le titre qui le suit (24 px) et de la même taille que les intertitres (20 px). Signe : 0 sur
  3 pages. Vert de marque : 0,2 à 0,3 % de la page, les liens seuls. Aucune icône d'onglet.
- **Cause** : `cgu.html` ligne 11, `confidentialite.html` ligne 11, `suppression-du-compte.html` ligne 12 : un
  simple paragraphe ; `site.css`, lignes 61 à 66 : ni couleur, ni signe. Pourtant le logo horizontal existe et a
  été dessiné exactement pour cela (`documents/assets/logo-arpendo.svg` ; identité §1.5 : « usage hors app »). Il
  ne sert nulle part.
- **Effet** : un joueur qui touche « CGU » dans l'app arrive sur une page anonyme. Pour la page qui supprime son
  compte après une connexion Google, ce doute compte double.
- **Gravité** : 3
- **Piste** : poser le logo horizontal en tête des trois pages, en vert dans les deux modes, à la taille où il
  domine l'intertitre, et le signe en icône d'onglet.

### 09-6 — « Le serveur ne répond pas. » s'affiche de quatre façons, « Réessayer » de cinq

- **Image** : `captures/unity/attente-echec-clair.png`, `captures/unity/pseudo-serveur-injoignable-clair.png`,
  `captures/unity/accueil-serveur-injoignable-clair.png`, `captures/unity/feuille-couleur-echec-clair.png`,
  `captures/unity/bandeau-action-clair.png`, `captures/site/suppression-du-compte-preparation-en-echec-clair.png`
- **Zone** : message : Attente y 1435-1490 ; Pseudo y 770-830 ; Accueil y 1390-1440. Bouton : Attente y 2184-2352 ;
  Pseudo y 870-1014 ; feuille x 391-689, y 1860-2004 ; bandeau x 764-959 ; site x 32-224, y 1112-1208.
- **Mesure** : voir le tableau 3. Message centré, noir, sans icône (3 lieux), ou à gauche, gris, avec triangle ambre
  (1 lieu), ou dans une plaque (bandeau). « Réessayer » : plein de 56 dp ; à contour sur 328 dp ; à contour sur
  99 dp ; texte seul ; à contour de 96 px à gauche sur le site.
- **Cause** : chaque écran a été décidé séparément (§2.1, §4.1, §5.2, §5.3, §2.4) et la spec n'a pas de règle
  unique du message d'échec. Dans l'USS : `.ecran-de-marque__textes`, `.champ__message`, `.action__message`,
  `.couleurs__echec`, `.bandeau__message`.
- **Effet** : la même panne paraît tantôt grave, tantôt anodine. Le message centré sans icône se lit comme une
  légende, pas comme un problème.
- **Gravité** : 3
- **Piste** : un seul composant « message d'échec » (triangle, texte à gauche, même couleur) et une seule règle
  pour « Réessayer » : à contour et pleine largeur, sauf quand il est la seule action de l'écran.

### 09-7 — Le langage du trait, annoncé comme l'identité, ne sort presque jamais du logo

- **Image** : `captures/unity/connexion-normal-clair.png`, `captures/telephone/accueil-repos-clair.png`,
  `captures/unity/pseudo-disponible-clair.png`, `captures/maquettes/partie-inviter-clair.png`,
  `captures/maquettes/parametres-modale-au-menu-hors-partie-clair.png`
- **Zone** : Pseudo, le relief (x 648-1032, y 0-384), seul décor de l'app ; Connexion (y 830-2010) et le haut de
  l'Accueil au téléphone (y 0-480), vides ; maquettes, les icônes des boutons et des lignes.
- **Mesure** : icônes affichées à l'état normal : 0 sur Attente, Mise à jour, Connexion (hors logo Google), Pseudo
  vide, Accueil, avertissement et modale ; 1 sur le Jeu, si la carte est déplacée. Les glyphes chargés sont 6, tous
  de statut. Les maquettes en montrent 1 à 6 par planche. Courbes de niveau en décor : 1 écran de l'app, 0 page
  du site.
- **Cause** : la spec §1.8 justifie Phosphor (le jeu d'icônes) parce que « l'identité “Relevé” est portée par le
  trait », puis son inventaire ne prévoit aucune icône pour les écrans livrés, sauf « Paramètres », pas encore
  là. Le journal §18.19 raconte la suite : le mainteneur a trouvé le Pseudo « plat : rien n'y évoquait Arpendo »,
  a ajouté le relief, et la règle a aussitôt fermé la porte : « l'exception reste limitée à cet écran ». Le même
  reproche vaut pour les autres écrans. (`Icone.cs`, lignes 18 à 37 ; `Pseudo.uss`, lignes 15 à 48.)
- **Effet** : l'écran vu une seule fois par compte est le plus habité ; ceux qu'on revoit chaque jour sont nus.
  Sans le nom, rien ne dirait de quel jeu il s'agit.
- **Gravité** : 3
- **Piste** : lever la limite du §1.8 et faire des courbes de niveau le décor commun d'Attente, Connexion et
  Accueil (et de l'en-tête du site), avec une composition par écran.

### 09-8 — Le mode sombre a été converti, pas dessiné

- **Image** : `captures/telephone/jeu-decentre-sombre.png`, `captures/telephone/feuille-couleur-aucune-sombre.png`,
  `captures/unity/connexion-normal-sombre.png`, `captures/maquettes/jeu-mode-sombre-sombre.png`
- **Zone** : le rond « Recentrer » (x 911-1042, y 2044-2174) et la plaque Mapbox (y 2325-2399) ; le bord de la
  feuille (y 1080) ; le bouton Google (y 2016-2184).
- **Mesure** : rond et plaque contre le sol de la carte : 1,01 pour 1. Leur contour contre les routes : 1,01 pour 1
  (`#3A403A` et `#3C403C`). Contour contre plaque : 1,59 dans l'app, 2,30 dans la maquette, qui employait un gris
  plus clair (`#555751`). Champ contre fond : 1,11. Une seule planche sombre sur onze maquettes.
- **Cause** : `Sombre.uss`, lignes 7 et 11 ; spec §1.5 (`surface` `#1A1E1A`, `outline` `#3A403A`) et §3.2 (sol
  `#191D1A`, route `#3C403C`). La route a changé après la maquette pour rester loin des couleurs des joueurs ;
  elle est tombée sur la couleur du contour, et le contour n'a pas été relu. La spec vérifie les textes et les
  couleurs des joueurs, jamais les surfaces entre elles, et l'assume (§1.5, « Les trois surfaces claires ne se
  distinguent pas »), mais seulement pour le mode clair.
- **Effet** : le soir, les contrôles se fondent dans la carte ; il reste une icône verte qui flotte. L'ensemble
  paraît éteint plutôt que sombre.
- **Gravité** : 3
- **Piste** : sans toucher aux teintes de marque, donner au contour un usage plus clair en sombre (celui de la
  maquette) partout où une surface est posée sur la carte ou sur un voile, et dessiner les écrans en sombre avant
  de les coder.

### 09-9 — L'app se dessine plus petite que sa propre maquette

- **Image** : `captures/telephone/accueil-repos-clair.png`, `captures/unity/accueil-repos-clair.png`,
  `captures/maquettes/accueil-rejoindre-ou-creer-apres-connexion-clair.png`
- **Zone** : tout l'écran ; en particulier l'encart (y 2125-2200), les libellés de boutons, et le vide au-dessus du
  signe (y 0-480).
- **Mesure** : 2,35 px par dp au téléphone au lieu de 3 sur l'écran de référence : 460 × 1020 dp au lieu de
  360 × 800. Texte courant : 38 px au lieu de 48. Libellé de bouton : 33 au lieu de 42. Petit texte : 28 au lieu de
  36. Le signe occupe 21 % de la largeur au lieu de 27 %. Les 220 dp gagnés en hauteur vont au vide : 20 % de
  l'écran au-dessus du signe.
- **Cause** : `SceneDeJeu.cs`, lignes 69 à 71 : le panneau suit la taille physique de l'écran
  (`ConstantPhysicalSize`), pas la densité qu'annonce Android. Lien probable, non vérifié. La spec §0 conçoit tout
  à 360 × 800 et n'a aucune règle pour un écran plus grand.
- **Effet** : tout paraît un peu petit et flottant, sans qu'on sache dire pourquoi. Les pages du site, elles,
  suivent la densité d'Android : leur texte devrait donc paraître plus grand que celui de l'app sur le même
  téléphone (hypothèse, non mesurée).
- **Gravité** : 3
- **Piste** : caler l'échelle du panneau sur la densité d'Android, puis décider, écran par écran, ce qui grandit
  quand il y a plus de place, au lieu de tout laisser au vide.

### 09-10 — Le bloc de marque change de place à chaque écran, et saute au démarrage

- **Image** : `captures/telephone/demarrage-attente-clair.png`, `captures/telephone/accueil-repos-clair.png`,
  `captures/unity/connexion-normal-clair.png`, `captures/unity/accueil-serveur-injoignable-clair.png`
- **Zone** : le signe : y 979-1204 sur Attente, y 481-706 sur Accueil, au téléphone ; y 312-600 sur Connexion et
  y 120-408 sur l'Accueil en panne, au banc.
- **Mesure** : centre de l'hexagone au téléphone : 45 % de la hauteur sur Attente, 24 % sur Accueil, soit un saut de
  498 px (212 dp) d'un écran au suivant. Au banc : 40 % (Attente, Mise à jour), 19 % (Connexion), 13 % (Accueil),
  11 % (Accueil en panne : le message fait remonter la marque de 16 dp). Dans la maquette : 32 % (Connexion) et 19 %
  (Accueil), avec un signe réduit à 77 dp sur l'Accueil.
- **Cause** : trois règles de placement. Spec §2.1 : centré ; §4 : « tiers haut » ; §5 : « bande haute ». Le §2.1 dit
  pourtant qu'« un logo qui remonte à chaque changement d'état se lit comme une instabilité ». USS : `Marque.uss`,
  lignes 55 à 65 ; `Connexion.uss`, lignes 9 à 12 ; `Accueil.uss`, lignes 20 à 22.
- **Effet** : à chaque lancement, la marque apparaît au milieu puis se retrouve plus haut. Le lien entre les écrans
  se casse au moment où il devrait se créer.
- **Gravité** : 2
- **Piste** : une seule hauteur du signe pour Attente, Connexion et Accueil (en part de l'écran), ou un déplacement
  animé entre les deux, voulu et court.

### 09-11 — Le bloc « Créer » a perdu ses repères : curseur sans parcours, encart sans encart

- **Image** : `captures/telephone/accueil-repos-clair.png`,
  `captures/maquettes/accueil-rejoindre-ou-creer-apres-connexion-clair.png`
- **Zone** : téléphone, le curseur (y 1976-2028) et le texte d'information (y 2125-2200) ; maquette, le curseur
  (y 1122-1170).
- **Mesure** : maquette : trait vert jusqu'à la poignée, graduations verticales, poignée claire cerclée de vert avec
  ombre. App : trait beige d'un bout à l'autre, huit pastilles beiges de 8 dp (1,51 pour 1 sur le fond), poignée
  pleine ; rien ne montre la distance parcourue. Le rail commence à 11 dp du bord, donc hors de la marge que tout le
  reste tient. Le texte d'information : 12 dp, gris, sans fond.
- **Cause** : `Curseur.uss`, lignes 23 à 57. Pour l'encart, la spec le nomme « encart » (§5.1) et lui réserve la
  couleur `accent-light` (§1.5) ; `Accueil.uss`, lignes 55 à 58, ne lui donne que des marges. Ce jeton est déclaré
  (`Clair.uss`, ligne 15) et **utilisé nulle part** dans l'app.
- **Effet** : la seule vraie décision de l'écran (30 minutes ou un mois) ressemble à une ligne de points, et sa
  conséquence à une mention légale.
- **Gravité** : 2
- **Piste** : remettre le trait vert jusqu'à la poignée et aligner le rail sur la marge ; donner à l'encart le fond
  teinté que la spec lui a réservé.

### 09-12 — La couleur d'un joueur est un rond dans l'app et un hexagone dans la maquette

- **Image** : `captures/telephone/feuille-couleur-3-clair.png`,
  `captures/maquettes/partie-joueurs-ouvert-par-le-bouton-d-action-clair.png`,
  `captures/maquettes/journal-modale-depuis-la-pile-d-activite-clair.png`
- **Zone** : app, la grille de dix ronds (x 176-904, y 1564-1844) sous trois hexagones (y 1328-1498) ; maquettes, les
  hexagones devant chaque nom (x 32-64) ; dans le journal, hexagone et rond sur la même ligne (y 550-616).
- **Mesure** : maquettes : hexagone dans le score, la liste, l'activité, le journal et les paramètres, et un petit
  rond pour la victime dans le journal. App : 10 ronds de 56 dp.
- **Cause** : spec §5.3 (« Disque plein ») et §3.4 (« pastille de 16 dp ») contre §7.1 (« Hexagone 20 dp dans la
  couleur du joueur ») ; `Couleurs.uss`, lignes 86 à 94.
- **Effet** : on choisit un rond, on possède des hexagones. Le geste le plus personnel du parcours a l'air d'une
  palette de logiciel de dessin. Le lien couleur-territoire est mon jugement ; la divergence, elle, est un fait.
- **Gravité** : 2
- **Piste** : des pastilles en hexagone dans la grille, et une seule forme pour « joueur » dans toute l'app.

### 09-13 — Un lien a quatre apparences

- **Image** : `captures/unity/connexion-normal-clair.png`, `captures/unity/feuille-avertissement-clair.png`,
  `captures/maquettes/parametres-modale-au-menu-hors-partie-clair.png`,
  `captures/site/suppression-du-compte-mobile-clair.png`
- **Zone** : Connexion x 238-830, y 2255-2305 ; avertissement x 48-618, y 1795-1840 ; maquette Paramètres x 32-470,
  y 1120-1205 ; site x 460-628, y 610-690.
- **Mesure** : (1) gris, 12 dp, non souligné ; (2) vert, 14 dp, demi-gras, non souligné ; (3) maquette : vert,
  souligné ; (4) site : vert, souligné, 16 px. Sur Connexion, le point qui séparait les deux liens a disparu : il
  reste 28 dp de blanc entre « confidentialité » et « CGU ».
- **Cause** : `Boutons.uss`, lignes 67 à 75 (le lien est traité comme un bouton de texte) ; spec §4
  (« volontairement discrets ») ; `site.css`, lignes 146 à 148.
- **Effet** : dans l'app, rien ne dit que ces mots se touchent ; « Lire les conditions d'utilisation », que le §6.1
  tient pour le seul chemin d'information, se lit comme un sous-titre.
- **Gravité** : 2
- **Piste** : un lien qui sort de l'app est souligné, partout, comme sur le site ; sa couleur seule varie.

### 09-14 — La plaque Mapbox est collée au bas de l'écran, seule de toute l'app

- **Image** : `captures/telephone/jeu-decentre-clair.png`, `captures/telephone/jeu-carte-vide-clair.png`
- **Zone** : x 38-797, y 2325-2399.
- **Mesure** : 38 px (16 dp) à gauche, 0 px en bas : son contour occupe les deux dernières lignes de l'image. Partout
  ailleurs, le dernier élément s'arrête à 38 px du bas (boutons de l'Accueil et de la feuille). Elle est absente de
  toutes les maquettes du Jeu, alors que sa présence est obligatoire.
- **Cause** : `Attribution.uss`, ligne 11 : `margin: 0 var(--space-4)`. La spec §7.0 la veut « tout en bas » de la
  zone sûre (la partie de l'écran libre des barres du système) ; les barres étant masquées, cette zone finit au
  dernier pixel. Le §1.4 demande pourtant 16 dp au minimum.
- **Effet** : une étiquette oubliée, à moitié sortie du cadre, sur le seul écran où l'on joue.
- **Gravité** : 2
- **Piste** : garder la plaque, avec une marge basse égale aux autres (ou, à défaut, 8 dp), et l'ajouter aux
  maquettes du Jeu pour composer la pile et les boutons avec elle.

---

## Tableaux de mesure

### 1. Le même élément, surface par surface (en dp ou px CSS)

| Élément | Maquette | App | Site | Spec |
|---|---|---|---|---|
| Bouton principal | 56, angle 8, libellé 14 (16 gras sur « J'ai compris ») | 56, angle 8, libellé 14 | aucun | 56 |
| Bouton secondaire | 58, fond clair, contour beige ou vert | 48, sans fond, contour vert | 48, sans fond, contour vert | 48 au moins |
| Champ | trait en bas seul, sans fond | 56, cadre, fond clair | 48, cadre, fond clair | 56 |
| Titre de feuille ou de page | 20 (Journal), 30 (Joue prudemment) | 24 | 24 | 24 |
| Intertitre | 11 à 12, gris, parfois en capitales | 20, noir | 20, noir | 20 |
| Signe | 93 (Connexion), 77 (Accueil) | 96 | absent | 96 |
| Nom « Arpendo » | 34, vert | 34, vert | 20, noir | 34 environ, sans couleur dite |
| Feuille : contour, ombre | oui, oui | non, non | sans objet | ombre `elev-6` |
| Poignée de feuille | 32 × 4, beige, à 9 du bord, 1,71 pour 1 | 32 × 4, gris foncé, à 22 du bord, 6,15 pour 1 | sans objet | 32 × 4 |
| Marge de bord | 16 | 16 | 16 | 16 |
| Marge basse | 16 et plus | 16, sauf la plaque Mapbox : 0 | sans objet | 16 au moins |

### 2. Ce que la spec promet et que l'app ne rend pas

| Promesse | § | Dans l'app |
|---|---|---|
| `elev-1`, `elev-3`, `elev-6` | §1.3, §2.4 à §2.6 | aucune ombre ; contour seulement sur bandeau, rond et plaque |
| Fond `accent-light` de l'encart de durée | §1.5, §5.1 | jeton déclaré, jamais employé ; texte nu |
| `type-display`, 32 dp | §1.2 | taille déclarée, jamais employée : hors nom de marque, rien ne dépasse 24 dp |
| Icône Paramètres de l'Accueil | §5 | absente (pas encore livrée) |
| Bloc de marque « une seule composition » pour trois écrans | §4 | même bloc, trois hauteurs |
| Aperçu : « un petit fragment de carte » | §5.3 | trois hexagones sur un carré uni, sans route ni sol de carte |
| Marge de bord de 16 dp | §1.4 | non tenue par la plaque Mapbox en bas |

### 3. La même panne, écran par écran

| Lieu | Alignement | Couleur du texte | Icône | « Réessayer » |
|---|---|---|---|---|
| Attente | centré | noir | aucune | plein, 56 × 328 |
| Pseudo | gauche | gris | triangle ambre | à contour, 48 × 328 |
| Accueil | centré, sous le bouton | noir | aucune | aucun : on retouche « Rejoindre » |
| Feuille, couleurs | centré | noir | aucune | à contour, 48 × 99 |
| Feuille, entrée | centré, sous le bouton | noir | aucune | aucun |
| Connexion | centré, au-dessus du bouton | noir | aucune | aucun |
| Bandeau | gauche, dans une plaque | noir | triangle ambre | texte seul, à droite |
| Site | gauche, sous le bouton | noir | aucune | à contour, 48 × 96, à gauche |

### 4. Les icônes : trois inventaires

| Usage | Spec §1.8 | Maquette | App |
|---|---|---|---|
| Paramètres | engrenage | réglettes sur l'Accueil, engrenage dans la feuille | absent |
| Recentrer | `CrosshairSimple`, cercle à quatre crans | cible avec point central et branches sorties | conforme à la spec |
| Partie | trois personnes | barres de classement | absent |
| Permissions | bouclier | épingle de carte | absent |
| Famille | Phosphor partout | dessinées à la main, aucune mention de Phosphor | Phosphor, 6 glyphes, tous de statut |

### 5. Contrastes entre surfaces

| Paire | Clair | Sombre |
|---|---|---|
| Feuille et son voile | 2,73 | 1,18 |
| Champ et fond d'écran | 1,13 | 1,11 |
| Contour et champ | 1,71 | 1,59 |
| Contour et route de la carte | 1,76 | 1,01 |
| Plaque et sol de la carte | 1,20 | 1,01 |
| Sol et toit | 1,07 | 1,12 |
| Sol et eau | 1,06 | 1,07 |
| Sol et route | 1,24 | 1,62 |

---

## Écarts mineurs, relevés sans en faire des constats

- **Le même objet a trois noms visibles** : « tuile » dans l'app et la maquette, « hex » dans le score de la
  maquette, « zone » et « hexagone » sur le site. Le glossaire donne « tuile » pour terme préféré et range « zone »
  parmi les synonymes à éviter, mais sa portée est le code et les issues, pas le site : à trancher.
- **Le signe a des éclats parasites** dans l'app : de fins traits sur la courbe extérieure, nets au banc
  (`captures/unity/connexion-normal-clair.png`, x 396-684, y 312-600), faibles au téléphone. La maquette n'en a pas.
- **Dans la modale du pseudo, les deux boutons empilés n'ont pas la même hauteur** (56 et 48 dp,
  `captures/unity/modale-pseudo-clair.png`, y 1197-1365 et y 1401-1545). La spec le veut ainsi.
- **« Compte banni » est la seule modale sans titre** (`captures/unity/modale-compte-banni-sombre.png`).
- **Le délai du vol et la date de fin** sont dits en 12 dp alors que le §5.1 en fait l'information qui rend la
  décision intelligible.
- **Dans la maquette, la pastille « 200 » cache « pts » et une partie du score**
  (`captures/maquettes/jeu-etat-nominal-clair.png`, x 304-390, y 136-184). Défaut de la maquette, pas de l'app.

## Hypothèses et limites

- Connexion, Pseudo, avertissement, modales et bandeau n'ont pas été vus au téléphone : je les juge au banc, à
  3 px par dp. Au téléphone, ils auront plus de vide encore (constat 09-9).
- Je n'ai pas compté comme défauts l'absence des hexagones, du score, de l'activité et des paramètres : ces parties
  ne sont pas livrées. Je juge ce qu'on voit aujourd'hui, et la règle qui le produit.
- La densité annoncée par le téléphone n'a pas été relevée : la cause de l'échelle (09-9) reste probable.
- Le compte de « couleur franche » dépend d'un seuil que j'ai choisi (écart de 70 entre canaux). Il exclut les deux
  verts de la marque, trop doux ; il sert à comparer, pas à mesurer une qualité.
