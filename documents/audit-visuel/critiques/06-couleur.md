# Critique 06 — Le dosage de la couleur

Angle : la quantité de couleur, sa place et les surfaces qu'elle couvre. Les teintes elles-mêmes sont
hors critique. Les mesures sont faites au pixel sur les captures ; un jugement est annoncé comme tel.

**Quatre mots, une fois pour toutes.**

- **Saturation** : la force d'une couleur. Un gris vaut 0 %.
- **Intensité** (« chroma » dans la spec) : la même idée, mais mesurée comme l'œil la perçoit. Un gris
  vaut 0 ; la couleur de joueur la moins vive vaut 0,10, la plus vive 0,24. C'est la mesure à croire :
  la saturation classique monte toute seule sur un fond presque noir, sans qu'on voie plus de couleur.
- **Contraste** : rapport de luminosité entre deux couleurs, de 1 (identiques) à 21 (noir sur blanc).
  Il faut 4,5 pour un texte courant et 3 pour un bouton, une icône ou le bord d'un champ.
- **Accent** : la couleur réservée aux actions, ici le vert `#123D1E` le jour, `#C9F7BE` la nuit.

## Verdict

La palette est bonne ; elle n'est presque pas utilisée. Hors de la feuille « Choisis ta couleur », aucun
écran de l'app livrée ne montre une seule couleur de joueur : 0,00 % des pixels. Un beige unique couvre
82 à 99 % des écrans de démarrage, de connexion et d'accueil, et le seul vert du mode clair est si foncé
qu'il se lit comme du noir dès qu'il est petit. Les maquettes prouvent que le jeu peut être vif (21 % de
couleurs franches sur la carte), mais la couleur s'éteint dès qu'on ouvre une feuille : 0,25 % sur la
liste des joueurs. Le mode sombre est soigné, mais c'est une traduction couleur par couleur du mode
clair, pas un dessin : la nuit, les boutons posés sur la carte ont la couleur du sol et le contour des
routes.

## Forces à garder

- **Les dix couleurs des joueurs.** Franches et reprises nulle part ailleurs dans l'interface, elles
  font exister l'écran dès qu'elles ont de la surface (`jeu-etat-nominal-clair.png`,
  `feuille-couleur-aucune-clair.png`).
- **La carte neutre comme principe.** Rien n'y rivalise avec un territoire. C'est son étroitesse qui est
  en cause (06-2), pas l'idée.
- **La maquette du Jeu de nuit.** Les territoires y sont plus beaux que de jour : vert pomme et cyan
  passent d'un contraste de 1,7 sur le sol clair à plus de 8 sur le sol sombre.
- **Les textes courants sont lisibles.** 14,6 pour le texte principal, 5,4 pour le texte secondaire en
  clair ; 7,0 pour le secondaire en sombre. Un seul texte mesuré passe sous 4,5 : la ligne la plus
  ancienne de la pile d'activité, estompée exprès sur la maquette (3,1).
- **Les états ne reposent jamais sur la couleur seule** : coche et anneau épais sur la couleur choisie,
  diagonale sur la couleur prise, croix et texte sur un code refusé.
- **Une seule couleur d'action.** Un aplat vert large est toujours un bouton. À préserver si l'on suit
  06-7 : une bande de marque verte ne doit pas ressembler à un bouton.
- **L'aperçu en trois hexagones** montre la couleur en surface, pas en pastille. L'idée est la bonne ;
  c'est sa taille qui est timide (06-5).

## Constats

### 06-1 — L'écran de jeu n'a aucune couleur

- **Image** : `captures/telephone/jeu-repos-clair.png`, `captures/telephone/jeu-repos-sombre.png`,
  `captures/telephone/jeu-carte-loin-clair.png`
- **Zone** : l'écran entier, 0 à 1080 px sur 0 à 2400 px.
- **Mesure** : 0,00 % de pixels vifs, 0,00 % de couleurs de joueur. Intensité moyenne 0,009 en clair et
  0,010 en sombre ; la couleur de joueur la moins vive en a 0,10. La maquette du même écran est à 21 %
  de couleurs franches et 0,049.
- **Cause** : `client/Assets/Arpendo/Carte/` ne contient que `Fond.shader` et `Bati.shader` : la couche
  des hexagones n'est pas encore là. C'est l'état du chantier. Mais la spec fait aussi de ce vide un état
  normal : §3.3, « Vide : une partie neuve n'a aucune tuile […] Aucun message ». Une partie neuve ouvrira
  donc sur cette image, avec pour seules couleurs la capsule et l'hexagone de 20 dp de l'en-tête.
- **Effet ressenti** : on vient de choisir sa couleur, on entre, et elle a disparu. On croit voir un plan
  qui n'a pas fini de charger, pas un jeu.
- **Gravité** : 4.
- **Piste** : livrer d'abord ce qui porte la couleur du joueur — la capsule et sa première tuile — et
  dessiner la carte vide de début de partie comme un vrai écran, avec une surface de sa couleur, au lieu
  de la laisser à ce que la carte donne.

### 06-2 — Le fond de carte tient dans un écart si mince que ses éléments se confondent

- **Image** : `captures/telephone/jeu-repos-clair.png`, `captures/telephone/jeu-carte-loin-clair.png`,
  `captures/maquettes/jeu-etat-nominal-clair.png`
- **Zone** : le canal, de (480, 0) à (1080, 760) ; les toits et le sol partout ; sur la seconde image, le
  grand vide de (130, 1080) à (820, 1800).
- **Mesure** : contrastes eau sur toit 1,01, eau sur sol 1,06, toit sur sol 1,07, mur sur toit 1,11, route
  sur sol 1,24. Toutes les surfaces sont entre 87 et 100 % de clarté. Cinq des dix couleurs de joueur
  sont sous 3 sur ce sol `#E9E7E1` (rose 2,05, ocre 2,86, vert pomme 1,66, cyan 1,67, lilas 2,15) ; la
  spec en compte quatre, mesurées sur un autre fond.
- **Cause** : spec UX §3.2, table des couleurs du fond, recopiée dans
  `client/Assets/Arpendo/Domaine/Carte/CouleursDuFond.cs`. La spec vérifie l'écart de chaque surface avec
  les joueurs, jamais entre les surfaces. Le même § dit « Ni bord de route » : la maquette en a un
  (`#E3E1DA`), et ses routes se lisent mieux.
- **Effet ressenti** : une feuille de papier délavée. On ne repère pas l'eau, donc on ne se situe pas ;
  dehors au soleil, il ne restera que les routes. C'est aussi ce qui fait « brouillon ».
- **Gravité** : 3.
- **Piste** : garder un fond neutre mais l'étirer : une eau nettement plus bleue et un bord fin sous les
  routes. La place existe : un bleu clair comme `#C9E2F7` est deux fois plus loin du sol et des toits que
  l'eau d'aujourd'hui (écart perçu de 5,4 et 5,1, contre 2,6 et 2,3) et reste à 16 des dix couleurs, pour
  un plancher de 15 — en vision normale ; le contrôle daltonien reste à refaire.

### 06-3 — Les couleurs des joueurs n'existent que sur la carte

- **Image** : `captures/maquettes/partie-joueurs-ouvert-par-le-bouton-d-action-clair.png`,
  `captures/maquettes/journal-modale-depuis-la-pile-d-activite-clair.png`,
  `captures/maquettes/parametres-modale-depuis-la-partie-clair.png`,
  `captures/maquettes/partie-inviter-clair.png`
- **Zone** : sur « Joueurs », cinq hexagones entre x = 33 et 63, de y = 388 à 933 ; tout le reste de la
  feuille, de y = 130 à 1600, est crème.
- **Mesure** : couleurs exactes des joueurs, 20,8 % de la maquette du Jeu, puis 0,25 % sur la liste des
  joueurs, 0,37 % dans le Journal, 0,11 % dans les Paramètres, 0,00 % sur « Inviter ». Chaque hexagone de
  la liste mesure environ 13 × 15 dp, soit 0,05 % de l'écran. En moyenne la liste est aussi grise que la
  carte vide : intensité 0,009.
- **Cause** : spec UX §3.4 et §7.4, « Pastille : 16 dp » ; et surtout `03-identite-visuelle.md` §1,
  « Aucune surface pleine autre que la carte, aucun bloc de couleur », avec au §0.1 « aucune surface
  colorée large ». La même page dit que la couleur « appartient exclusivement aux joueurs », puis ne leur
  laisse que des points.
- **Effet ressenti** : le classement entre amis, le moment le plus chaud du jeu, ressemble à une liste de
  contacts. Alice domine avec 312 tuiles et rien ne le montre.
- **Gravité** : 4.
- **Piste** : amender cette règle : une surface pleine est permise si elle est à la couleur d'un joueur.
  Dans la liste, un aplat de sa couleur au bord de chaque ligne, dont la largeur suit son nombre de
  tuiles, déjà écrit à droite ; dans le Journal, le bord de la bulle à la couleur de son auteur.

### 06-4 — « Toi » est vert, alors que tu es bleu

- **Image** : `captures/maquettes/partie-joueurs-ouvert-par-le-bouton-d-action-clair.png`,
  `captures/maquettes/journal-modale-depuis-la-pile-d-activite-clair.png`
- **Zone** : la ligne « Théo (toi) », y = 598 à 724 ; les bulles « Tu as pris 3 tuiles à Alice »,
  (107, 631) à (653, 733), et « Tu as pris 6 tuiles à Nour », (107, 1091) à (653, 1193).
- **Mesure** : fond `#E8EFE9`, teinte 150° sur le cercle des couleurs ; Théo est à 265° (bleu `#3B6DF4`),
  Alice à 169° (émeraude `#007559`). Le fond qui dit « toi » est donc de la famille de l'adversaire. En
  plus il se voit à peine : contraste 1,13 sur la feuille et 1,00 contre les bulles beiges des autres.
- **Cause** : le jeton `accent-light` (spec UX §1.5, « Fond teinté (sélection, encart) »), employé pour
  désigner une personne dans `documents/maquettes/claude-design-v2/ecran-jeu.html`. La spec §7.4 ne
  demande que la graisse et « (toi) ».
- **Effet ressenti** : un instant d'hésitation à chaque lecture — la bulle verte, c'est moi ou c'est
  Alice ? Et sa propre couleur n'est jamais fêtée.
- **Gravité** : 3.
- **Piste** : teinter la ligne et les bulles du joueur avec un voile léger de sa propre couleur. À 16 %
  sur `#FDFBF6`, les dix couleurs gardent un texte secondaire entre 4,8 et 5,5 de contraste (calculé) ;
  en sombre, rester sous 20 %.

### 06-5 — « Choisis ta couleur » est le plus beau moment de couleur, et il en montre 5 %

- **Image** : `captures/telephone/feuille-couleur-3-clair.png`,
  `captures/telephone/feuille-couleur-8-sombre.png`, `captures/telephone/feuille-couleur-aucune-clair.png`
- **Zone** : aperçu, (428, 1300) à (653, 1526) ; pastilles, (176, 1564) à (904, 1844) ; voile gris, y = 0 à
  1080 ; vide crème sous la grille, y = 1844 à 2230.
- **Mesure** : 43,7 % de l'écran en gris de voile, 42,4 % en crème, 5,45 % de couleurs de joueur. L'ocre
  choisi remplit 0,67 % de l'écran dans l'aperçu. Avant et après le choix, l'écran est le même à 0,8 % de
  pixels près, bouton mis à part.
- **Cause** : spec UX §5.3 (aperçu fixé à 96 dp) et §2.5 (feuille unique) ;
  `client/Assets/Arpendo/Client/Interface/Couleurs.uss:7` pour l'aperçu.
- **Effet ressenti** : on choisit son camp pour un mois comme on coche une option. Le geste n'a pas de
  réponse à sa mesure.
- **Gravité** : 3.
- **Piste** : laisser la couleur choisie prendre de la place — l'aperçu en bande large, bord à bord, au
  sommet de la feuille, comme un vrai morceau de carte qui se remplit au toucher — et garder le bouton
  vert, qui reste la couleur de l'action.

### 06-6 — Le voile derrière les feuilles est souvent la plus grande surface de l'écran, et la plus terne

- **Image** : `captures/unity/modale-pseudo-clair.png`, `captures/telephone/feuille-couleur-3-clair.png`,
  `captures/maquettes/parametres-modale-depuis-la-partie-clair.png`,
  `captures/unity/modale-compte-banni-sombre.png`
- **Zone** : tout ce qui entoure la modale ; sur les Paramètres, la carte de y = 0 à 695.
- **Mesure** : le voile donne `#9B9A91`, un gris olive d'intensité 0,013, sur 34 % (Paramètres au menu),
  44 % (couleur) et 55 % (modale du pseudo) de l'écran. Sur la carte, le bleu tombe de 0,21 à 0,134
  d'intensité, le magenta de 0,24 à 0,161, l'émeraude de 0,10 à 0,074. La nuit, `#070907` couvre jusqu'à
  72 % : du noir, hors de toute palette.
- **Cause** : jeton `--scrim`, `Jetons/Clair.uss` et `Jetons/Sombre.uss` ; spec UX §1.5, `#1A1D18` à
  40 % : du presque noir sur du crème donne forcément du gris.
- **Effet ressenti** : chaque fois qu'on ouvre quelque chose, l'écran se salit. L'entrée dans une partie
  — l'avertissement, puis la couleur — se passe tout entière devant ce gris.
- **Gravité** : 3.
- **Piste** : faire le voile avec le vert foncé de la marque : `#052D11`, déjà dans la palette, à 40 %,
  donne `#93A08E`, deux fois plus coloré (0,030), pour le même assombrissement. Le magenta voilé y perd un
  peu (0,145 au lieu de 0,161). Jugement : c'est peu à changer pour beaucoup de surface.

### 06-7 — Un seul beige couvre presque tout ; la marque n'occupe jamais de surface

- **Image** : `captures/telephone/demarrage-attente-clair.png`, `captures/unity/connexion-normal-clair.png`,
  `captures/telephone/accueil-repos-clair.png`
- **Zone** : attente, tout sauf (384, 979)–(694, 1378) ; connexion, y = 830 à 2010 d'un seul tenant ;
  accueil, y = 0 à 480 et 880 à 1260.
- **Mesure** : `#F1EDE2` couvre 98,7 % de l'attente, 91,4 % de la connexion, 81,8 % de l'accueil. L'accent
  y pèse 0,54 %, 0,89 % et 5,60 %, dont 4,96 pour le seul bouton « Créer une partie ». Aucune autre
  couleur. L'écart entre ce fond et la surface la plus claire est de 1,13.
- **Cause** : `Interface/Accueil.uss:7`, `Connexion.uss:6`, `Marque.uss:48`, tous en `--surface-dim` ;
  `03-identite-visuelle.md` §1, « un fond de papier crème », « aucun bloc de couleur ». Le document s'en
  doutait, §1.8, point 4 : « la direction la moins immédiatement remarquable des trois ».
- **Effet ressenti** : propre, calme et sans envie. Rien n'annonce un jeu, encore moins un jeu où l'on
  se dispute des couleurs. Ces trois écrans pourraient être ceux d'une banque ou d'un carnet de notes.
- **Gravité** : 4.
- **Piste** : donner à la marque une grande surface assumée au lieu de petits accents : au démarrage et à
  la connexion, un fond vert `#123D1E` avec le signe clair, dont les deux teintes existent déjà ; à
  l'accueil, la bande de marque seule sur ce vert, le formulaire restant sur crème.

### 06-8 — En clair, le vert de la marque se lit comme du noir dès qu'il est petit

- **Image** : `captures/unity/feuille-avertissement-clair.png`, `captures/telephone/jeu-decentre-clair.png`,
  `captures/unity/pseudo-disponible-clair.png`
- **Zone** : lien « Lire les conditions d'utilisation », (48, 1800)–(618, 1838) ; icône « Recentrer »,
  (954, 2087)–(999, 2132) ; « Camille_75 est disponible. », (55, 770)–(690, 826).
- **Mesure** : `#123D1E` contre le texte noir `#1A1D18` : contraste 1,39. Contre le gris du texte
  secondaire : 1,93. Le vert a une intensité de 0,072 pour 32 % de clarté. En sombre, le vert clair a la
  clarté du texte (1,00) mais sa teinte se voit.
- **Cause** : choix écrit, `03-identite-visuelle.md` §1 : « si sombre qu'il se lit comme de l'encre
  plutôt que comme une couleur ». Le calcul du §0 l'impose pour la teinte ; il n'impose pas de s'en
  servir en petit.
- **Effet ressenti** : on ne voit pas ce qui se touche. Un succès, « disponible », n'a pas l'air d'une
  bonne nouvelle. Le mode clair paraît en noir et beige.
- **Gravité** : 2.
- **Piste** : réserver ce vert aux surfaces pleines, où il se voit, et signaler un lien ou un succès par
  la forme : soulignement, comme sur la maquette des Paramètres, ou glyphe plein posé sur un rond vert.

### 06-9 — De nuit, les boutons posés sur la carte ont la couleur du sol et le contour des routes

- **Image** : `captures/telephone/jeu-decentre-sombre.png`, `captures/telephone/jeu-carte-loin-sombre.png`,
  `captures/unity/attribution-sombre.png`, `captures/maquettes/jeu-mode-sombre-sombre.png`
- **Zone** : « Recentrer », (911, 2044)–(1042, 2174) ; plaque d'attribution, (38, 2325)–(797, 2399) ; sur la
  maquette, les deux puces du haut, (32, 96)–(416, 176) et (552, 96)–(688, 176).
- **Mesure** : fond du bouton `#1A1E1A` contre sol `#191D1A` : 1,01. Contour `#3A403A` contre route
  `#3C403C` : 1,01. Contour contre toit : 1,43, pour 3 requis. En clair, 1,20 et 1,76 : mieux, mais faible.
- **Cause** : `Jetons/Sombre.uss` (`--surface`, `--outline`) et `CouleursDuFond.cs` (`Sol`, `Route`) : deux
  tables écrites séparément, jamais comparées. La spec §1.3 exige un contour « sans quoi un bouton […]
  devient invisible », puis lui donne la couleur d'une rue.
- **Effet ressenti** : « Recentrer » a l'air d'un rond-point avec une cible dedans. Les commandes ne sont
  pas posées sur la carte, elles sont trouées dedans.
- **Gravité** : 3.
- **Piste** : de nuit, éclaircir d'un cran le fond de tout ce qui flotte sur la carte, et tirer son
  contour du texte clair à faible dose, comme le font déjà les hexagones (`#EDEAE0` à 30 %).

### 06-10 — Le mode sombre traduit le clair couleur par couleur, il n'est pas composé

- **Image** : `captures/telephone/accueil-code-saisi-sombre.png`,
  `captures/unity/modale-compte-banni-sombre.png`, `captures/telephone/jeu-carte-loin-sombre.png`
- **Zone** : les deux boutons, (38, 1566)–(1042, 1697) et (38, 2231)–(1042, 2362) ; « Fermer »,
  (132, 1224)–(948, 1392) ; les immeubles de (480, 460) à (780, 1140).
- **Mesure** : douze couleurs remplacées une à une, mêmes surfaces au dixième de point près. Le bouton
  passe de 10,5 à 15,6 de contraste sur son fond, pour la même taille : 5 % de l'écran chacun, 10,6 % à
  deux. « Fermer », sur un compte banni, devient l'objet le plus lumineux de l'écran. Les murs sont plus
  foncés que les toits le jour (87 contre 91 % de clarté) et plus clairs la nuit (31 contre 27 %) : la
  lumière change de côté.
- **Cause** : `Jetons/Sombre.uss`, « Clair.uss déclare les mêmes variables » ; spec UX §1.5 et §3.2.
  Rien, dans la spec, ne dit quelle surface porte l'écran la nuit.
- **Effet ressenti** : confortable, mais un peu brutal : des dalles vert menthe dans le noir. Les
  hiérarchies du jour ne sont pas celles qu'on voit la nuit.
- **Gravité** : 2.
- **Piste** : composer deux ou trois écrans de nuit pour eux-mêmes : l'accent en plus petite surface,
  des fonds qui s'éclaircissent quand ils montent, et la couleur du joueur en vedette, puisque c'est la
  nuit qu'elle est la plus belle.

### 06-11 — À l'accueil, le bouton interdit pèse plus lourd que le champ à remplir

- **Image** : `captures/telephone/accueil-repos-clair.png`, `captures/telephone/accueil-code-saisi-clair.png`,
  `captures/maquettes/accueil-rejoindre-ou-creer-apres-connexion-clair.png`
- **Zone** : champ, (38, 1331)–(1042, 1462) ; « Rejoindre » inactif, (38, 1566)–(1042, 1697) ; curseur,
  (54, 1976)–(1026, 2028).
- **Mesure** : bouton inactif, aplat `#C7C3B5`, 5,0 % de l'écran, contraste 1,51 sur le fond ; champ, 1,13,
  avec un contour à 1,51 pour 3 requis. Rail du curseur : 1,51 aussi, 1,76 en sombre, et aucune partie
  colorée, là où la maquette remplit le chemin parcouru en vert. Une fois le code saisi, deux aplats verts
  identiques de 4,96 % se disputent l'écran ; la maquette en remplissait un et cernait l'autre.
- **Cause** : spec UX §1.9 (« Désactivé : fond `outline` », et deux boutons d'action pleins),
  `Boutons.uss:85` ; `Champs.uss:35` ; `Curseur.uss:31` et `:45`, spec §5.1 (« crans en `outline` »).
- **Effet ressenti** : l'œil va d'abord sur « Rejoindre », qui ne répond pas, saute le champ, et finit
  sur « Créer ». Quand le code est bon, rien ne dit lequel des deux boutons est le sien.
- **Gravité** : 3.
- **Piste** : vider le bouton inactif (contour seul, sans aplat), foncer le contour du champ, remplir en
  vert le chemin du curseur, et ne garder qu'un bouton plein à la fois : « Rejoindre » dès que le code
  est complet, « Créer » sinon.

### 06-12 — Une bande rose pâle surgit en haut de l'écran quand on tape un code

- **Image** : `captures/telephone/accueil-clavier-sombre.png`, `captures/telephone/accueil-clavier-clair.png`
- **Zone** : toute la largeur, y = 0 à 135.
- **Mesure** : `#FFEDEB` dans les deux modes, 136 px sur 2400, soit 5,7 % de l'écran. Contraste avec le
  fond de l'app : 16,5 en sombre, 1,03 en clair. C'est la plus grande tache claire de l'écran sombre ; elle
  n'appartient à aucune palette d'Arpendo.
- **Cause** : non prouvée. Aucun réglage de couleur de barre d'état ni de fond de fenêtre n'existe dans
  `client/Assets` ou `client/ProjectSettings`. Hypothèse : la barre d'état revient avec le clavier, avec
  la couleur que le téléphone tire de son fond d'écran, proche de celle de son clavier (`#FFE9E7`). Un
  autre téléphone donnerait donc une autre couleur.
- **Effet ressenti** : en sombre, l'app paraît cassée, au moment exact où l'on rejoint ses amis. La bande
  coupe aussi le signe.
- **Gravité** : 4.
- **Piste** : faire peindre cette zone par l'app, à la couleur de son fond et dans le bon mode, clavier
  ouvert ou non.

### 06-13 — Le site raconte un jeu de couleurs sans en montrer une

- **Image** : `captures/site/cgu-mobile-clair.png`, `captures/site/cgu-bureau-clair.png`,
  `captures/site/suppression-du-compte-mobile-clair.png`
- **Zone** : le nom « Arpendo », (32, 64)–(195, 100) sur mobile ; la page entière ; sur bureau, les marges de
  x = 0 à 432 et de 1008 à 1440.
- **Mesure** : 91,2 % de beige, 0,32 % d'accent dans les seuls liens, 0,00 % de couleur de joueur. Le nom est
  en `#1A1D18`, presque noir, alors que l'app l'écrit en vert. Le lien ne se distingue du texte que par son
  soulignement (1,39).
- **Cause** : `infra/site/site.css` : `.logotype` n'a pas de couleur propre, `body` n'a qu'un fond ;
  aucune image ni signe dans les trois pages.
- **Effet ressenti** : le deuxième paragraphe dit « les zones que tu traverses prennent ta couleur » sur
  une page qui n'en a aucune. On doute d'être au bon endroit, surtout sur la page qui supprime un compte.
- **Gravité** : 3.
- **Piste** : sans toucher aux textes ni ajouter de page : un bandeau haut plein en vert de la marque avec
  le signe et le nom en clair, sur les trois pages.

### 06-14 — « Joue prudemment » : un pavé brun sur la maquette, plus rien dans l'app

- **Image** : `captures/maquettes/entree-en-partie-non-annulable-clair.png`,
  `captures/unity/feuille-avertissement-clair.png`
- **Zone** : maquette, (34, 114)–(686, 506) ; app, feuille de y = 1080 à 2400.
- **Mesure** : sur la maquette, `#7A4F00` couvre 18,5 % de l'écran : c'est la plus grande surface colorée de
  toute l'interface, hors territoires, et elle est brune. Dans l'app, 0,00 % : titre, texte et lien, avec
  6,4 % de vert pour le bouton.
- **Cause** : maquette, `ecran-jeu.html` ; app, spec UX §6, qui fixe la forme et les textes et ne dit rien
  de la couleur. La spec §1.5 limite pourtant `warning` au texte et aux icônes.
- **Effet ressenti** : la maquette gronde en brun au moment d'entrer en partie ; l'app, elle, donne un
  texte qu'on ferme sans l'avoir vu. Aucun des deux dosages n'est juste.
- **Gravité** : 2.
- **Piste** : un signe de taille moyenne — le triangle ambre qui sert déjà au bandeau, en grand, sur le
  crème — au-dessus du titre : assez pour arrêter l'œil, sans pavé.

## Réponses directes aux questions de l'angle

- **Où la couleur manque** : sur les écrans d'arrivée (06-7), dans les listes de joueurs (06-3), sur le
  site (06-13) et, tant que les hexagones ne sont pas là, sur le jeu lui-même (06-1).
- **Où elle est mal placée** : du vert d'interface sur « toi » (06-4), un gris plein sur un bouton qui ne
  marche pas (06-11), un rose étranger en haut de l'écran (06-12), un pavé brun d'avertissement (06-14).
- **Les couleurs des joueurs existent-elles ailleurs que sur la carte ?** Presque pas : 5,45 % sur la
  feuille du choix, 0,11 à 0,37 % sur les autres feuilles dessinées, rien sur les écrans d'arrivée ni sur
  le site.
- **Le mode sombre** : une traduction soignée, pas un dessin (06-9, 06-10).
- **La règle en cause** : `03-identite-visuelle.md` §1 et §0.1, « aucun bloc de couleur ». Elle est
  cohérente avec le calcul qui réserve les teintes vives aux joueurs, mais elle va plus loin que lui : le
  calcul interdit une deuxième couleur vive, pas une grande surface du vert de la marque ni une surface à
  la couleur d'un joueur. C'est elle qu'il faut amender en premier.

## Relevés mineurs, hors constats

- `captures/telephone/demarrage-unity-clair.png` : la toute première image est un gris `#1F1F20` sur
  98,8 % de l'écran, même en clair, puis le crème arrive d'un coup : de 24 à 94 % de clarté. Réglage
  `m_SplashScreenBackgroundColor`, `client/ProjectSettings/ProjectSettings.asset:19`, sans doute celui d'origine.
- `captures/unity/accueil-serveur-injoignable-clair.png` : « Le serveur ne répond pas. » n'a ni icône ni
  couleur d'alerte, alors qu'un code refusé, juste au-dessus, a les deux.
- Trois couleurs passent sous 3 sur la feuille sombre : prune 2,29, brique 2,92, émeraude 2,96. Leur
  contour à 25 % les tient ; je ne le compte pas comme un défaut.
- La coche sur une pastille est toujours au-dessus de 3 si l'on prend la plus contrastée des deux
  versions ; les deux cas vus, ocre 4,8 et lilas 6,4, sont bons.
- Libellé d'un bouton inactif : 3,60 en clair, 3,99 en sombre. Un bouton inactif est dispensé du seuil.

## Tableaux de mesure

Méthode : Pillow et NumPy, sur les captures en taille réelle. Écartés du calcul : la poignée du système
(x < 24, y de 280 à 560), le texte « Development Build », et le clavier. Une couleur compte si le pixel
est à 6 unités au plus de la couleur nommée (8 pour l'accent et l'alerte) : les bords adoucis des formes
et des lettres sont donc exclus, et les parts de texte un peu sous-estimées.

### Part de chaque couleur, par écran et par mode

| Vue | Première couleur | Deuxième | Accent vert | Couleurs des joueurs | Rouge ou brun d'alerte | Saturation moyenne | Intensité moyenne |
|---|---|---|---|---|---|---|---|
| `telephone/demarrage-unity-clair` | `#1F1F20` 98,8 % | `#797979` 0,5 % | 0,00 % | 0,00 % | 0,00 % | 3,1 % | 0,002 |
| `telephone/demarrage-attente-clair` | `#F1EDE2` 98,7 % | `#123D1E` 0,5 % | 0,54 % | 0,00 % | 0,00 % | 6,6 % | 0,016 |
| `telephone/demarrage-attente-sombre` | `#101310` 98,7 % | `#C9F7BE` 0,5 % | 0,54 % | 0,00 % | 0,00 % | 15,9 % | 0,008 |
| `unity/connexion-normal-clair` | `#F1EDE2` 91,4 % | `#FFFFFF` 5,8 % | 0,89 % | 0,00 % | 0,00 % | 6,5 % | 0,015 |
| `unity/connexion-normal-sombre` | `#101310` 91,4 % | `#131314` 5,8 % | 0,89 % | 0,00 % | 0,00 % | 15,2 % | 0,009 |
| `unity/pseudo-disponible-clair` | `#F1EDE2` 85,4 % | `#123D1E` 6,6 % | 6,60 % | 0,00 % | 0,00 % | 10,4 % | 0,019 |
| `unity/pseudo-disponible-sombre` | `#101310` 85,5 % | `#C9F7BE` 6,6 % | 6,60 % | 0,00 % | 0,00 % | 16,0 % | 0,013 |
| `telephone/accueil-repos-clair` | `#F1EDE2` 81,8 % | `#123D1E` 5,6 % | 5,60 % | 0,00 % | 0,00 % | 9,9 % | 0,018 |
| `telephone/accueil-repos-sombre` | `#101310` 81,8 % | `#C9F7BE` 5,6 % | 5,60 % | 0,00 % | 0,00 % | 15,6 % | 0,013 |
| `telephone/accueil-code-saisi-clair` | `#F1EDE2` 82,0 % | `#123D1E` 10,6 % | 10,62 % | 0,00 % | 0,00 % | 13,0 % | 0,021 |
| `telephone/accueil-code-saisi-sombre` | `#101310` 82,1 % | `#C9F7BE` 10,6 % | 10,62 % | 0,00 % | 0,00 % | 16,3 % | 0,017 |
| `unity/feuille-avertissement-clair` | `#FDFBF6` 45,6 % | `#9B9A91` 39,0 % | 6,43 % | 0,00 % | 0,00 % | 9,5 % | 0,014 |
| `unity/feuille-avertissement-sombre` | `#1A1E1A` 45,6 % | `#070907` 39,0 % | 6,43 % | 0,00 % | 0,00 % | 17,4 % | 0,014 |
| `telephone/feuille-couleur-aucune-clair` | `#9B9A91` 43,7 % | `#FDFBF6` 42,4 % | 0,00 % | 4,87 % | 0,00 % | 8,7 % | 0,019 |
| `telephone/feuille-couleur-3-clair` | `#9B9A91` 43,7 % | `#FDFBF6` 42,4 % | 4,96 % | 5,45 % | 0,00 % | 12,2 % | 0,022 |
| `telephone/feuille-couleur-3-sombre` | `#070907` 43,7 % | `#1A1E1A` 42,4 % | 4,96 % | 5,45 % | 0,00 % | 21,2 % | 0,021 |
| `telephone/jeu-repos-clair` | `#E3E0D7` 47,2 % | `#FFFFFF` 23,2 % | 0,00 % | 0,00 % | 0,00 % | 3,9 % | 0,009 |
| `telephone/jeu-repos-sombre` | `#232722` 47,2 % | `#3C403C` 23,2 % | 0,00 % | 0,00 % | 0,00 % | 11,6 % | 0,010 |
| `telephone/jeu-carte-loin-clair` | `#E9E7E1` 62,6 % | `#FFFFFF` 16,0 % | 0,02 % | 0,00 % | 0,00 % | 3,2 % | 0,008 |
| `telephone/jeu-carte-loin-sombre` | `#191D1A` 34,5 % | `#232722` 31,4 % | 0,02 % | 0,00 % | 0,00 % | 11,7 % | 0,010 |
| `maquettes/jeu-etat-nominal-sans-delta-clair` | `#E9E7E1` 54,8 % | `#3B6DF4` 16,3 % | 0,85 % | 20,81 % | 0,00 % | 20,3 % | 0,049 |
| `maquettes/jeu-mode-sombre-sans-delta-sombre` | `#191D1A` 55,0 % | `#3B6DF4` 16,3 % | 0,85 % | 20,73 % | 0,00 % | 28,4 % | 0,050 |
| `maquettes/partie-joueurs-ouvert-par-le-bouton-d-action-clair` | `#FDFBF6` 80,3 % | `#E8EFE9` 7,3 % | 0,14 % | 0,25 % | 0,00 % | 4,1 % | 0,009 |
| `maquettes/journal-modale-depuis-la-pile-d-activite-clair` | `#FDFBF6` 43,9 % | `#F1EDE2` 15,4 % | 0,00 % | 0,37 % | 0,00 % | 7,0 % | 0,013 |
| `maquettes/partie-inviter-clair` | `#FDFBF6` 76,3 % | `#F1EDE2` 7,0 % | 6,36 % | 0,00 % | 0,01 % | 8,0 % | 0,013 |
| `maquettes/parametres-modale-au-menu-hors-partie-clair` | `#FDFBF6` 59,8 % | `#9B9A91` 33,6 % | 0,31 % | 0,11 % | 0,20 % | 5,3 % | 0,011 |
| `maquettes/entree-en-partie-non-annulable-clair` | `#FDFBF6` 48,7 % | `#7A4F00` 18,5 % | 5,16 % | 0,00 % | 18,49 % | 27,0 % | 0,031 |
| `site/cgu-mobile-clair` | `#F1EDE2` 91,2 % | `#1A1D18` 2,9 % | 0,32 % | 0,00 % | 0,03 % | 9,1 % | 0,019 |
| `site/cgu-mobile-sombre` | `#101310` 91,1 % | `#EDEAE0` 3,0 % | 0,33 % | 0,00 % | 0,01 % | 17,2 % | 0,012 |
| `site/suppression-du-compte-mobile-clair` | `#F1EDE2` 90,2 % | `#FDFBF6` 5,0 % | 0,17 % | 0,00 % | 0,01 % | 7,5 % | 0,017 |
| `site/suppression-du-compte-mobile-sombre` | `#101310` 90,1 % | `#1A1E1A` 5,0 % | 0,17 % | 0,00 % | 0,00 % | 16,4 % | 0,010 |

### Contrastes entre fonds voisins et éléments utiles

| Couple | Clair | Sombre | Requis |
|---|---|---|---|
| Texte principal / fond d'écran | 14,56 | 15,54 | 4,5 |
| Texte secondaire / fond d'écran | 5,44 | 7,02 | 4,5 |
| Bouton d'action / fond d'écran | 10,49 | 15,62 | 3 |
| Bouton inactif / fond d'écran | 1,51 | 1,76 | dispensé |
| Libellé inactif / bouton inactif | 3,60 | 3,99 | dispensé |
| Champ / fond d'écran | 1,13 | 1,11 | — |
| Contour du champ / fond d'écran | 1,51 | 1,76 | 3 |
| Rail du curseur / fond d'écran | 1,51 | 1,76 | 3 |
| Fond « toi » (`accent-light`) / feuille | 1,13 | 1,26 | — |
| Fond « toi » / bulle des autres | 1,00 | non dessiné | — |
| Bouton flottant / sol de la carte | 1,20 | 1,01 | — |
| Contour flottant / route | 1,76 | 1,01 | 3 |
| Contour flottant / toit | 1,34 | 1,43 | 3 |
| Route / sol | 1,24 | 1,62 | — |
| Route / toit | 1,32 | 1,44 | — |
| Toit / sol | 1,07 | 1,12 | — |
| Mur / toit | 1,11 | 1,18 | — |
| Eau / sol | 1,06 | 1,07 | — |
| Eau / toit | 1,01 | 1,20 | — |

### Les dix couleurs des joueurs contre le sol de la carte

| Couleur | Sol clair `#E9E7E1` | Sol sombre `#191D1A` |
|---|---|---|
| rose | **2,05** | 6,73 |
| brique | 4,68 | **2,95** |
| ocre | **2,86** | 4,82 |
| vert pomme | **1,66** | 8,31 |
| émeraude | 4,60 | **2,99** |
| cyan | **1,67** | 8,23 |
| bleu | 3,63 | 3,80 |
| lilas | **2,15** | 6,42 |
| prune | 5,97 | **2,31** |
| magenta | 3,08 | 4,48 |

En gras, sous 3. Le contour des hexagones est prévu pour ces cas ; il n'est pas encore visible dans l'app.

### Ce que le voile fait aux couleurs, maquette des Paramètres

| Couleur | Intensité nue | Sous le voile | Couleur obtenue |
|---|---|---|---|
| bleu | 0,210 | 0,134 | `#2E4D9C` |
| magenta | 0,240 | 0,161 | `#97296D` |
| émeraude | 0,100 | 0,074 | `#0A523F` |
| fond crème | 0,015 | 0,013 | `#9B9A91` |

## Hypothèses

- L'écran Jeu du téléphone est jugé tel qu'il est livré ; l'absence d'hexagones est l'état du chantier, et
  la maquette sert de cible.
- Les couleurs du fond de carte ne sont ni la palette de marque ni les couleurs des joueurs : je les
  tiens pour discutables dans leur clarté et leur dosage.
- Les pistes chiffrées (voile vert, voile à la couleur du joueur, eau plus bleue) sont calculées, pas
  essayées à l'écran.
