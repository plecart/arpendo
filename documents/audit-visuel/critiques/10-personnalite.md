# Critique 10 — La personnalité

Angle : mouvement, icônes, texture, détails qui signent un produit. La question posée à chaque écran : qu'est-ce qui, ici, n'appartient qu'à Arpendo ?

Les images sont citées depuis `documents/audit-visuel/`. Les mesures viennent des pixels des captures ou du code ; quand c'est un jugement, c'est écrit.

## Verdict

Arpendo n'est pas laid, il est muet. L'app a très bien respecté la liste de ce que le mainteneur refuse (pas de dégradé, pas d'ombre, pas d'emoji, pas de gros chiffres) et presque rien de ce qu'il demandait en plus : une texture visible, des animations qui se voient, des angles francs, de la densité, un clin d'œil. Une fois tout retiré, il reste un fond crème, un vert sombre, la police d'Android et des boutons pleine largeur : exactement ce qu'une IA produit quand on lui dit « calme, nature, sobre ». Deux choses n'appartiennent qu'à Arpendo : la masse de couleur du territoire, réduite dans l'app d'aujourd'hui à un aperçu de 96 dp, et les courbes de niveau, présentes hors du logo sur un écran sur huit. La bonne nouvelle : la matière existe déjà, dans le signe et dans la maquette de l'écran Jeu ; il faut la monter en volume, pas en inventer une autre.

## Forces, à garder

- **La masse de territoire de la maquette Jeu** (`captures/maquettes/jeu-etat-nominal-clair.png`) : 21,5 % de pixels vifs, un contour en dents d'hexagones, les routes blanches qui passent par-dessus. C'est la seule image de tout le lot qu'on reconnaîtrait sans logo.
- **Le relief de l'écran du pseudo** (`captures/unity/pseudo-disponible-clair.png`, en haut à droite) : quatre courbes de niveau et leur sommet. Le mainteneur l'a voulu le 25 décembre parce que l'écran était « plat » ; le remède marche.
- **Quelques phrases** : « prends du terrain », « Tu peux voler une tuile au même joueur toutes les 5 min », et, dans la spec, « Sans ta position, Arpendo ne sait pas où tu marches ». Elles ont un caractère que le dessin n'a pas.
- **Les refus tenus dans l'app** : aucun dégradé, aucune ombre portée, aucun flou décoratif, aucun emoji, aucune carte dans une carte. C'est une base propre.
- **La règle de mouvement « un élément entre par l'endroit où il va vivre »** (spec §1.6), la sortie plus courte que l'entrée, et le respect complet du réglage qui coupe les animations.
- **La carte en maquette de papier, en mode sombre surtout** (`captures/telephone/jeu-decentre-sombre.png`) : le parti « maquette d'architecte » est bon ; il lui manque sa matière.

## Le test de l'échange

On remplace le nom et le logo. À quelle autre app l'écran conviendrait-il sans rien changer d'autre ?

| Écran | Conviendrait à | Ce qui reste propre à Arpendo |
|---|---|---|
| Démarrage, Connexion | une app de méditation, une marque de thé, une banque verte | rien hors du bloc de marque |
| Mise à jour | n'importe quelle app | rien |
| Pseudo | une app de randonnée | les courbes de niveau |
| Accueil | un quiz entre amis, une réunion en visio (« rejoindre avec un code » ou « créer ») | une phrase : « voler une tuile » |
| Feuille « Joue prudemment » | la location de trottinettes | rien |
| Feuille « Choisis ta couleur » | un agenda, un suivi d'habitudes (choisir la couleur d'une étiquette) | l'aperçu de trois hexagones, 96 dp |
| Jeu, tel qu'il est au téléphone | une carte immobilière, un taxi, une livraison | rien |
| Jeu, maquette | seulement Arpendo, ou un concurrent direct | la masse de couleur |
| Joueurs, maquette | tout classement d'amis | la pastille en hexagone, 15 dp |
| Journal, maquette | une messagerie | la pastille en hexagone |
| Site, trois pages | tout modèle de page juridique | le mot « Arpendo » |

Sur onze lignes, une seule passe vraiment le test, la maquette du Jeu, et elle n'est pas construite. L'écran du pseudo le passe à moitié.

## Constats

### 10-1 — L'écran Jeu ne montre rien d'Arpendo, et c'est aussi ce que verra toute partie neuve

- **Image** : `captures/telephone/jeu-repos-clair.png`, `captures/telephone/jeu-carte-loin-clair.png`, `captures/telephone/jeu-repos-sombre.png`
- **Zone** : tout l'écran ; sur « carte loin », le grand espace vide de x = 140 à 780, y = 1030 à 1800.
- **Mesure** : 0,00 % de pixels vifs (chroma, l'intensité d'une couleur, au-dessus de 0,10 en OKLab), contre 21,5 % dans la maquette. Trois beiges et un blanc font 91,5 % de l'image. Contraste sol/toit 1,07 ; toit/mur 1,11 ; sol/eau 1,06. L'espace de « carte loin » est à 92 % d'une seule valeur, `#E9E7E1`.
- **Cause** : les hexagones, le marqueur et le bandeau de score ne sont pas construits (#214, #215, #229 à #231) — ce n'est pas un défaut en soi. Mais la spec §3.3 dit qu'une partie neuve « n'a aucune tuile […] la carte est simplement celle du monde » : cet écran est donc bien la première image de chaque partie. S'y ajoute la spec §3.2, « les parcs fondent dans le sol », et des matériaux strictement unis (`Fond.shader`, `Bati.shader`).
- **Effet ressenti** : on entre dans le jeu et on tombe sur un plan de promoteur. Rien ne dit qu'on va prendre du terrain. Le brief répondait « Nature, dehors » 1 sur 5 et « une promenade en montagne » : on a une ville beige où la nature est effacée.
- **Gravité** : 4
- **Piste** : faire parler le sol lui-même, par le motif et non par la teinte, puisque toutes les teintes sont prises : quadrillage d'hexagones à peine visible autour du joueur, semis de points ou hachures de carte pour les parcs, courbes ou lignes d'eau pour l'eau.

### 10-2 — Le papier promis est un aplat lisse : la texture demandée s'est perdue en route

- **Image** : `captures/unity/connexion-normal-clair.png`, `captures/telephone/demarrage-attente-clair.png`, `captures/telephone/accueil-repos-clair.png`, `captures/site/cgu-mobile-clair.png`
- **Zone** : tout le fond ; sur Connexion, le vide d'un seul tenant de y = 825 à 2015.
- **Mesure** : part de l'écran couverte par une seule valeur, `#F1EDE2` : 98,7 % (démarrage), 91,4 % (Connexion), 91,2 % (site), 81,4 % (Accueil). Aucune image de fond, aucun motif, aucun grain dans les USS ni dans les shaders : zéro occurrence.
- **Cause** : duel 11 du brief, réponse « Texture visible (grain, papier, trame) ». `03-identite-visuelle.md` §0.1, le tableau qui résume les réponses, ne la cite pas ; aucun document ne dit pourquoi. Sur 18 duels, ce document en nomme 7 (1, 7, 8, 10, 13, 16, 17) et passe les 11 autres sous silence. Le principe du §1 promet pourtant « du papier, un trait ».
- **Effet ressenti** : du crème sans matière ne se lit pas comme du papier, mais comme le fond par défaut d'une app « bien-être ». C'est le motif d'IA le plus visible du lot, parce que c'est la plus grande surface. L'écran paraît vide, pas calme.
- **Gravité** : 3
- **Piste** : donner au sol une vraie trame de carte (courbes de niveau à très faible contraste, ou graduation de bord de carte), en un seul dessin réutilisé partout, jamais sous un texte long ; pas un grain ajouté au hasard.

### 10-3 — Un joueur traverse neuf coupes sèches pour deux ouvertures animées, et entrer dans la partie le ramène au logo

- **Image** : `captures/telephone/feuille-couleur-3-clair.png`, `captures/telephone/demarrage-attente-clair.png`, `captures/telephone/jeu-carte-vide-clair.png`, `captures/telephone/jeu-repos-clair.png`, `captures/telephone/accueil-repos-clair.png`
- **Zone** : plein écran, d'une image à la suivante ; le signe, de y = 979 (démarrage) à y = 481 (Accueil).
- **Mesure** : à une première ouverture, lu dans le code et non filmé : attente → Connexion → attente → Pseudo → attente → Accueil → (feuille) avertissement → couleur → attente → fond nu → carte, soit 9 changements instantanés ; seules la boîte du pseudo et la feuille s'ouvrent en mouvement. Le signe saute de 498 px (212 dp) entre le démarrage et l'Accueil.
- **Cause** : `PiloteDuDemarrage.Montrer` : `_calques[Calque.Ecran].Clear(); Add(ecran)`. `PiloteDeLAccueil.Quitter` retire la feuille « sans attendre sa sortie », puis relance la séquence, qui affiche d'abord l'écran d'attente. `Amorce.OuvrirLaCarte` pose la carte d'un coup. Le saut du logo avait été accepté le 4 septembre « à reprendre avec la transition animée » (journal §18.12) ; la transition n'est jamais venue.
- **Effet ressenti** : le brief disait « Animations perceptibles, ça glisse » (duel 12). Ici les écrans clignotent. Et le moment le plus fort du parcours — j'ai ma couleur, j'entre — se termine par un logo, un écran vide et une carte sans moi : l'impression que l'app a redémarré.
- **Gravité** : 3
- **Piste** : un seul passage signé, réutilisé partout : le signe ne saute plus, il se déplace ; et de la couleur à la carte, l'hexagone choisi reste à l'écran et devient le sol, sans repasser par l'écran d'attente.

### 10-4 — « Choisis ta couleur », le geste le plus Arpendo de l'app, est traité comme une étiquette d'agenda

- **Image** : `captures/telephone/feuille-couleur-3-clair.png`, `captures/telephone/feuille-couleur-aucune-clair.png`, `captures/unity/feuille-couleur-prise-clair.png`
- **Zone** : aperçu, x 428 à 653, y 1301 à 1526 ; grille, y 1564 à 1844 ; vide, y 1844 à 2230.
- **Mesure** : 10 disques contre 1 seul motif en hexagones, qui occupe 2 % de l'écran ; 386 px (164 dp) de vide entre la grille et le bouton. Au toucher, une pastille de 56 dp passe à 98 % : 1,1 dp en tout, 2,6 px, cachés sous le doigt. L'aperçu change de couleur sans aucune transition, le contour passe de 1 à 3 dp d'un coup.
- **Cause** : spec §5.3 : « Disque plein », aperçu de « 96 dp » ; `Couleurs.uss` (`border-radius: var(--radius-full)`, aucune transition sur la sélection) ; `ApercuDeLaCouleur.cs` (« un fond uni », alors que la spec demandait « un petit fragment de carte »). Le brief demandait que « toutes les tuiles » aient « une animation discrète quand elles se transforment » (5.4), et que « les hexagones et l'interface parlent le même langage » (8-D, seul trait retenu de cette direction).
- **Effet ressenti** : c'est la couleur qu'on portera un mois devant ses amis, et on la choisit comme la couleur d'un rendez-vous. Trois hexagones soudés sans séparation se lisent comme un trèfle ou une toupie (jugement). Le reste de la feuille est vide au moment où il y aurait le plus à montrer.
- **Gravité** : 3
- **Piste** : dix tuiles hexagonales à la place des dix disques, posées sur un vrai morceau de carte qui prend toute la place libre, et qui change de couleur tuile par tuile, en moins de 300 ms, au toucher.

### 10-5 — Toutes les idées de mouvement propres à Arpendo ont été retirées une à une ; il reste une recette standard

- **Image** : `captures/unity/accueil-chargement-creer-clair.png`, `captures/unity/feuille-couleur-chargement-clair.png`, `captures/maquettes/jeu-tuile-adverse-en-delai-de-reprise-clair.png`
- **Zone** : l'arc tournant, x 505 à 577, y 2232 à 2304 (Accueil) et y 1845 à 1915 (feuille) ; la tuile qui change de main, x 340 à 600, y 650 à 920 (maquette).
- **Mesure** : six idées écrites en août et septembre, cinq retirées ou reportées : remplissage de la tuile depuis le point de contact, pastille du joueur qui devient le repère sur la carte, cascade des lignes, respiration du marqueur, pulsation du signe au démarrage. Il reste la pulsation du contour de la tuile prise, 400 ms, pas encore construite. Dans l'app : glissement de feuille et de bandeau, boîte de 96 à 100 %, appui à 98 %, arc de 270° en un tour par seconde.
- **Cause** : journal §18.12 et §18.13, étude `refonte/etudes/03-da-ux.md` §1 et §3 ; spec §1.6 et §13.2. La respiration est tombée pour une bonne raison mesurée (elle ajoutait 70 % à la consommation). Les autres sont tombées comme « simplifications », ou par décision du mainteneur pour le remplissage.
- **Effet ressenti** : chaque coupe était raisonnable, leur somme ne l'est pas. Aucun geste de l'app ne resterait en mémoire ; l'attente ressemble à l'attente de toutes les apps. « Un verre de confiture renversé » (12.2) était l'image exacte d'une couleur qui se répand : elle n'est citée nulle part après le brief.
- **Gravité** : 3
- **Piste** : fixer un seul mouvement signature, celui des courbes qui s'écartent autour d'un hexagone, et le jouer seulement sur événement (tuile prise, code accepté, attente) : au repos, rien ne tourne, donc la batterie ne le paie pas.

### 10-6 — La signature graphique — les courbes, le trait — ne vit que sur un écran sur huit, et le trait n'a pas de règle

- **Image** : `captures/unity/pseudo-disponible-clair.png`, `captures/unity/connexion-normal-clair.png`, `captures/telephone/jeu-carte-loin-clair.png`
- **Zone** : le relief, x 648 à 1032, y 0 à 384 ; le signe de Connexion, x 396 à 684, y 312 à 600 ; le viseur, x 953 à 1000, y 2086 à 2132.
- **Mesure** : 1 vue sur 8 porte le relief (Attente, Mise à jour, Connexion, Pseudo, Accueil, deux feuilles, Jeu). Le même motif y fait 1 dp de trait et 4,7 dp dans le signe, soit près de 5 fois plus. Autour : icônes 1,5 dp, arc d'attente 2,5 dp, champ 1 puis 2 dp, couleur choisie 3 dp. L'app porte 6 icônes, toutes de statut (info, triangle, octogone, croix, deux coches), plus le viseur de Recentrer dans la build du téléphone, prises telles quelles dans Phosphor, aux bouts arrondis face à des hexagones à angles vifs.
- **Cause** : spec §1.8 : « l'identité est portée par le trait », puis « Pas de jeu d'icônes secondaire », et le relief limité au §4.1 (journal §18.19 : « l'exception reste limitée à cet écran »). Aucun jeton d'épaisseur de trait n'existe.
- **Effet ressenti** : le seul écran qui a reçu un dessin propre est aussi le seul qui a un visage ; les autres ont l'air de ne pas être finis. Les icônes ne choquent pas, elles pourraient venir de n'importe où (jugement).
- **Gravité** : 3
- **Piste** : faire du relief le décor commun de tous les écrans sans carte, cadré et coupé autrement à chaque fois, avec deux épaisseurs de trait nommées ; et redessiner sur la grille de l'hexagone les deux ou trois icônes propres au jeu (Recentrer, Partie), pas les autres.

### 10-7 — Le marqueur du joueur ressemble à une gélule de médicament

- **Image** : `captures/maquettes/marqueur-carte-sur-fond-clair.png`, `captures/maquettes/jeu-etat-nominal-clair.png`, `captures/maquettes/jeu-mode-sombre-sombre.png`
- **Zone** : le marqueur, x 335 à 385, y 745 à 832 dans la maquette Jeu.
- **Mesure** : capsule de 1 pour 1,7, coupée net en deux à 55/45, haut crème, bas de couleur, cerclée de noir. Dans son territoire, le bas du marqueur et la tuile ont la même valeur, `#3B6DF4` : contraste 1,00. La moitié colorée disparaît, il reste une demi-gélule blanche et un contour vide.
- **Cause** : `03-identite-visuelle.md` §1.6 et spec §3.4.1. La forme vient du mainteneur (« une forme qui flotte, un tic-tac »), pas la coupe en deux couleurs à mi-hauteur, qui est précisément le code des gélules. Rien n'est construit : #214 va le produire.
- **Effet ressenti** : c'est l'objet qui « portera le plus d'identité » (brief §6), et « c'est moi ». On regardera une pilule marcher sur sa carte, et sur la fiche Play Store aussi. Jugement, mais je ne crois pas être seul à le voir.
- **Gravité** : 3
- **Piste** : garder un pion sans visage qui flotte, mais lui donner une section d'hexagone et porter la couleur par une bague ou un socle étroit cerclé de crème, qui ne touche jamais la tuile de même couleur. À décider avant #214.

### 10-8 — Les coins ronds partout, refusés trois fois dans le brief, et face à eux un hexagone

- **Image** : `captures/telephone/feuille-couleur-3-clair.png`, `captures/unity/connexion-hors-ligne-clair.png`, `captures/maquettes/jeu-etat-nominal-clair.png`, `captures/maquettes/journal-modale-depuis-la-pile-d-activite-clair.png`
- **Zone** : les deux coins hauts de la feuille, x 0 à 65 et 1015 à 1080, y 1080 à 1145 ; dans la maquette, les puces du haut et les bulles, x 70 à 445, y 1222 à 1464.
- **Mesure** : feuille à 28 dp, 65 px au téléphone ; bandeau, boîte et aperçu à 16 ; boutons et champs à 8 ; pastilles et bouton Recentrer en cercles. Dans la maquette : 15 rayons « 999px », 20 bulles à trois coins ronds et un pointu, 6 feuilles ou boîtes à 28.
- **Cause** : spec §1.3 (`radius-lg` 28, `radius-md` 16, `radius-full`). 28 dp est la valeur que Material donne d'office à une feuille. Le brief : « Coins nets, angles francs » (duel 2), « Des coins très arrondis, tout est en bulles » dans les rejets (2.2), « Pas les coins très arrondis » (8-B).
- **Effet ressenti** : l'interface parle rond, le jeu parle hexagone. Rien de laid, mais deux familles de formes qui ne se connaissent pas, et la plus grande des deux vient d'ailleurs.
- **Gravité** : 3
- **Piste** : descendre toute l'échelle (0 à 4 dp, 8 au plus pour la feuille) ou, mieux, tirer un coin coupé à 120° de l'hexagone, comme forme commune aux boutons, à la feuille et aux pastilles.

### 10-9 — « Joue prudemment » : nu dans l'app, décoré de faux hexagones dans la maquette

- **Image** : `captures/unity/feuille-avertissement-clair.png`, `captures/maquettes/entree-en-partie-non-annulable-clair.png`
- **Zone** : la feuille, y 1080 à 2400, avec un vide de y 1840 à 2184 ; dans la maquette, la bande brune, y 112 à 506.
- **Mesure** : app : zéro dessin dans la feuille, aucune couleur hors du vert du bouton et du lien, cinq lignes de texte. Maquette : une bande de 18,5 % de l'écran, avec dix hexagones qui ne se touchent que par la pointe et laissent des triangles entre eux : ce n'est pas un nid d'abeille, le motif est posé avec le mauvais décalage (64 et 36 au lieu de 32 et 54).
- **Cause** : spec §6, qui ne décrit que des textes ; `FeuilleDuParcours.Avertissement`. Maquette : `ecran-jeu.html`, premier `<svg>` de la planche.
- **Effet ressenti** : c'est la première feuille que le jeu ouvre, et la seule fois où il s'adresse à la personne. On la passera comme des conditions générales. L'autre version est l'erreur inverse : un décor d'hexagones que personne n'a vérifié, dans un jeu dont le sol est fait d'hexagones. C'est le genre de détail qui trahit une image faite par une machine.
- **Gravité** : 2
- **Piste** : un seul dessin qui dit la chose — un bout de rue de la carte, un hexagone, le pion —, sur la vraie grille du jeu, et le texte raccourci à l'œil par une première phrase plus forte (« Regarde autour de toi, pas ton téléphone. »).

### 10-10 — Le site n'a pas un trait de dessin

- **Image** : `captures/site/cgu-bureau-clair.png`, `captures/site/suppression-du-compte-mobile-clair.png`, `captures/site/confidentialite-mobile-sombre.png`
- **Zone** : le haut des pages, y 20 à 105 au bureau ; les marges de 432 px de chaque côté.
- **Mesure** : 0 image, 0 SVG, 0 filet hors tableaux, pas d'icône d'onglet (404). « Arpendo » est un paragraphe de 20 px, plus petit que le titre de la page (24), et écrit en encre `#1A1D18` alors que l'app l'écrit toujours en vert `#123D1E`. 91 % d'une seule valeur de crème.
- **Cause** : `infra/site/site.css`, `.logotype` (ni couleur ni signe) ; les trois `.html`, sans `<img>`, sans `<link rel="icon">`.
- **Effet ressenti** : un document exporté d'un traitement de texte, sur fond crème. Celui qui vient de l'app se demande s'il est au bon endroit, et c'est là qu'on lui propose d'effacer son compte.
- **Gravité** : 3
- **Piste** : le signe à côté du nom, en vert, une icône d'onglet, et le relief de l'écran du pseudo coupé en haut de page ; rien d'autre, ce sont des textes à lire.

### 10-11 — Le signe est sale : de petites marques parasites sur sa courbe extérieure

- **Image** : `captures/telephone/demarrage-attente-clair.png`, `captures/unity/connexion-normal-clair.png`
- **Zone** : la courbe pâle, x 428 à 653, y 979 à 1204 (téléphone) ; x 396 à 684, y 312 à 600 (banc).
- **Mesure** : des dizaines de traits d'un pixel, en travers de la courbe, sur tout son tour, visibles à l'agrandissement et devinés à l'œil nu au téléphone ; environ 215 pixels d'une teinte parasite (`#ACB6A5`) pour 6 600 pixels de courbe.
- **Cause** : `Images/signe-arpendo.svg` : la courbe est faite de 100 segments droits, dessinée en transparence à 26 % ; les morceaux se chevauchent aux joints et la transparence s'y additionne. Le relief du pseudo, sans transparence, n'a pas ce défaut.
- **Effet ressenti** : le dessin le plus grand et le plus répété de l'app a l'air mal imprimé, sans qu'on sache dire pourquoi.
- **Gravité** : 2
- **Piste** : même tracé, mais en couleur pleine déjà mélangée au fond au lieu d'une transparence, ou en quelques courbes au lieu de 100 segments.

### 10-12 — Les premières secondes appartiennent à Unity, puis à une image fixe

- **Image** : `captures/telephone/demarrage-unity-clair.png`, `captures/telephone/demarrage-attente-clair.png`, `captures/telephone/demarrage-attente-sombre.png`
- **Zone** : plein écran ; le logo Unity, x 195 à 883, y 1118 à 1282.
- **Mesure** : fond `#1F1F20` en mode clair, puis `#F1EDE2` : un saut de luminosité de 14 pour 1. Ensuite un écran à 98,7 % vide, immobile, encore là vers 12 s une fois sur les lancements relevés.
- **Cause** : `ProjectSettings.asset` (`m_ShowUnitySplashScreen: 1`, fond 0,12) ; spec §2.1, « et rien d'autre », sans indicateur.
- **Effet ressenti** : la question 5.1 du brief demandait un ami « apaisé » pendant ces deux secondes. Il voit une autre marque, un éclair, puis rien qui bouge. Détail cruel : le premier hexagone qu'on voit en ouvrant Arpendo est le cube d'Unity.
- **Gravité** : 3
- **Piste** : retirer l'écran d'Unity, ou au moins lui donner le fond crème du mode (à vérifier : de mémoire, Unity 6 permet de l'ôter même en édition gratuite) ; et faire du signe l'indicateur d'attente, ses courbes se traçant une à une.

### 10-13 — La voix choisie n'est pas celle qui parle

- **Image** : `captures/unity/connexion-hors-ligne-clair.png`, `captures/telephone/accueil-repos-clair.png`, `captures/unity/attente-echec-clair.png`
- **Zone** : le bandeau, y 48 à 288 ; sur l'Accueil, « Créer une partie » à y 1840 et de nouveau à y 2295.
- **Mesure** : à la question 7.1, le mainteneur a choisi B, « On a perdu le réseau. Tes pas ne comptent plus pour l'instant. », contre C, « Hors ligne. Capture suspendue. » L'app dit « Pas de réseau. La reprise est automatique. » et « Capture interrompue : reconnecte-toi. » : c'est C. Clin d'œil demandé (duel 15) : zéro dans les textes en place. L'Accueil écrit deux fois « Créer une partie » dans le même bloc.
- **Cause** : spec §2.4, priorités 4 à 6 ; `Textes.cs`. La moitié de la phrase choisie survit à la priorité 7, qu'on ne voit qu'après 5 minutes de coupure.
- **Effet ressenti** : une app polie et administrative. Le nom et l'accroche promettent un jeu où l'on se charrie, la suite parle comme un guichet.
- **Gravité** : 2
- **Piste** : reprendre la formule B pour les coupures, et choisir trois endroits, pas plus, où l'arbitre se permet une phrase sèche et drôle.

### 10-14 — Les maquettes portent des tics d'IA que le mainteneur avait nommés

- **Image** : `captures/maquettes/journal-modale-depuis-la-pile-d-activite-clair.png`, `captures/maquettes/parametres-modale-depuis-la-partie-clair.png`, `captures/maquettes/partie-inviter-clair.png`, `captures/maquettes/accueil-rejoindre-ou-creer-apres-connexion-clair.png`
- **Zone** : Journal, les bulles, x 66 à 654, y 434 à 1274, et « AUJOURD'HUI », y 402 ; Paramètres, « INFORMATIONS », y 1154, « CETTE PARTIE », y 1425 ; Inviter, la moitié basse vide, y 870 à 1560.
- **Mesure** : 33 ombres portées ; 6 petits titres en capitales espacées sur les planches Journal et Paramètres ; 20 bulles de messagerie ; deux icônes différentes pour le même réglage (curseurs sur l'Accueil, roue dentée dans Partie).
- **Cause** : `ecran-jeu.html`. Le brief : « Tout à plat, aucune ombre » (duel 10), « Textes en bas de casse », donc sans capitales (duel 9).
- **Effet ressenti** : on se croit dans une messagerie, puis dans les réglages de n'importe quel service. Le Journal, que le mainteneur ouvrira le soir pour savoir « qui a fait quoi dans la journée » (5.2), mérite sa forme à lui.
- **Gravité** : 2
- **Piste** : le Journal comme un vrai relevé — l'heure en marge, un filet, des lignes — au lieu de bulles ; titres en minuscules, zéro ombre, une seule icône par sens.

## Le brief face à ce qui est construit

« Suivie » : visible dans l'app. « Perdue » : aucune trace, ni explication. « Retournée » : c'est l'inverse qui est construit.

| Réponse du mainteneur | Dans l'app et le site | Verdict |
|---|---|---|
| Duel 1 — police système, sobre | Roboto partout | suivie |
| Duel 2, rejet 2.2, 8-B — coins nets, pas de bulles | 28, 16, 8, cercles ; bulles dans la maquette | **retournée** |
| Duel 3 — aplats de couleur pleins | vrai sur la carte de la maquette ; l'interface n'a que ses boutons | en partie |
| Duel 4 — dense | 74 % de vide sur Connexion, 82 % sur l'attente (relevé des photographes) | **retournée** |
| Duel 5, 8.2 — pas de gros chiffres | aucun | suivie |
| Duel 6 — icônes en trait fin | Phosphor, 1,5 dp | suivie, sans caractère |
| Duel 7 — une seule couleur vive | le vert, si sombre qu'il se lit comme de l'encre | suivie |
| Duel 8, 1.2 — fond sombre, mais pas imposé | suit le téléphone | suivie |
| Duel 9 — bas de casse | l'app oui, la maquette a 6 titres en capitales | en partie |
| Duel 10 — aucune ombre | l'app oui, la maquette en a 33 | en partie |
| Duel 11 — texture visible | aucune | **perdue** |
| Duel 12 — animations perceptibles | 2 ouvertures animées, 9 coupes sèches | **perdue** |
| Duels 13 et 16 — géométrique et organique, tracé à la main | dans le signe et le relief seulement | en partie |
| Duel 14 — bord à bord | la carte seule | en partie |
| Duel 15 — un clin d'œil de temps en temps | aucun | **perdue** |
| Duel 17 — contraste doux | oui, jusqu'à 1,07 sur la carte | suivie, trop |
| Duel 18 — le nom seul, sans symbole | le signe fait 96 dp et « domine » (spec §4) ; la réponse 9.3 demandait aussi un hexagone | arbitrée sans le dire |
| 4 — nature, dehors, 1 sur 5 ; 12.1, promenade en montagne | carte de ville, parcs effacés ; relief sur un écran | **retournée** |
| 5.1 — « apaisé » | logo d'Unity sur fond noir, puis immobilité | en partie |
| 5.4 — toutes les tuiles animées discrètement | rien dans l'aperçu de la couleur, la seule tuile visible | pas encore, et déjà réduite dans la spec |
| 7.1 B — « On a perdu le réseau… » | « Pas de réseau. La reprise est automatique. » | **retournée** |
| 7.4 — pas d'emoji, « des images et des icônes, pourquoi pas » | pas d'emoji, pas d'image non plus | à moitié |
| 8-A — topographique | crème et accent sombre oui ; traits fins et taches d'aquarelle, sur un écran | en partie |
| 8-D — « les hexagones et l'interface parlent le même langage » | `03-identite-visuelle.md` §2.1 reconnaît que seule la direction écartée le tenait | **perdue** |
| 8-E — papier et encre, texture légère | aucune | **perdue** |
| 12.2 — « un verre de confiture renversé » | cité nulle part | **perdue** |

La lecture d'ensemble : les réponses qui retirent (sobre, discret, sans ombre, sans dégradé, une couleur) sont passées presque toutes. Celles qui ajoutent (texture, mouvement, densité, angles, humour, image de la confiture) sont tombées presque toutes ; pour la texture, l'humour ou la confiture, aucun document ne dit que quelqu'un l'a décidé. Le mainteneur a demandé une chose sobre avec du caractère ; il a reçu la sobriété.

## Motifs d'IA par défaut

La grille `critique-rubric.md` ne porte pas de liste de motifs ; je me suis servi de `craft-floor.md` et de `new-work.md`, dans le même dossier, et de `anti-checklist.md` du skill de mouvement.

| Motif | Là ? | Où |
|---|---|---|
| Fond crème chaud, un seul accent sombre | **oui**, partout | 81 à 99 % de l'écran. Les teintes sont fermées, c'est leur nudité qui fait le cliché |
| Logo centré, accroche dessous, bouton pleine largeur en bas | **oui** | Attente, Connexion, Mise à jour, Accueil |
| Deux blocs séparés par « ou » entre deux filets | **oui** | Accueil |
| Feuille à grands coins ronds et petite poignée | **oui** | Feuilles, 28 dp |
| Rond de chargement générique | **oui** | Boutons, feuille, pseudo |
| Recette d'animation toute faite : appui 0,98, boîte 0,96 à 1, 240 ms | **oui** | `Mouvement.cs`, `Modale.uss` |
| Jeu d'icônes courant, repris sans retouche | **oui** | Phosphor |
| Petits titres en capitales espacées | maquettes seulement | Journal, Paramètres |
| Ombres douces sous des boîtes rondes | maquettes seulement | 33 |
| Boutons-pilules, bulles | maquettes surtout | Jeu, Journal |
| Décor d'hexagones non vérifié | maquette | « Joue prudemment » |
| Dégradés, verre dépoli, violet néon, emojis, grilles de cartes, chiffres géants | **non** | à mettre au crédit du projet |

## Audit du mouvement

Contexte : app mobile et jeu ; on privilégie le soin et un peu de jeu dans les moments rares, la retenue dans les gestes répétés.

| Moment | Ce qui se passe | Fréquence | Avis |
|---|---|---|---|
| Changer d'écran | rien, coupe instantanée | rare | à animer (10-3) |
| Ouvrir, fermer une feuille | monte en 240 ms, descend en 180 | rare | bon, gardé |
| Passer de l'avertissement à la couleur | contenu remplacé d'un coup | rare | à animer (10-3) |
| Ouvrir la boîte du pseudo | 96 à 100 % et voile, 240 ms | une fois dans la vie | bon |
| Bandeau | glisse du haut, 240 ms | occasionnelle | bon |
| Appui sur un bouton | 98 %, 120 ms, et la teinte change | fréquente | bon |
| Appui sur une pastille de couleur | 98 % de 56 dp, soit 1,1 dp | une fois par partie | invisible (10-4) |
| Choisir une couleur | contour, coche et aperçu instantanés | une fois par partie | à animer (10-4) |
| Glisser la durée | saut de cran en cran | rare | volontaire (spec §5.1) ; sans vibration ni accusé de réception, un peu sec |
| Attente au démarrage | image fixe jusqu'à 12 s | chaque lancement | à animer (10-12) |
| Attente dans un bouton | arc de 270°, un tour par seconde | occasionnelle | correct, anonyme (10-5) |
| Ouverture de la carte | la carte apparaît d'un coup sur un fond nu | chaque partie | à animer (10-3) |
| Tuile capturée | non construit ; prévu : 300 ms, contour qui pulse, vibration | le cœur du jeu | bonne base, à rendre reconnaissable (10-5) |
| Animations coupées par le système | tout passe à 0 ms, sauf l'arc | — | bon |

## Tableau des mesures

| Capture | Pixels vifs (chroma > 0,05) | Valeur dominante |
|---|---|---|
| `telephone/jeu-repos-clair.png` | 0,00 % | `#E3E0D7` 47,3 % |
| `telephone/jeu-repos-sombre.png` | 0,00 % | `#232722` 47,3 % |
| `telephone/jeu-carte-loin-clair.png` | 0,02 % | `#E9E7E1` 62,5 % |
| `telephone/demarrage-attente-clair.png` | 0,57 % | `#F1EDE2` 98,7 % |
| `unity/connexion-normal-clair.png` | 0,99 % | `#F1EDE2` 91,4 % |
| `telephone/accueil-repos-clair.png` | 5,73 % (les boutons) | `#F1EDE2` 81,4 % |
| `telephone/feuille-couleur-3-clair.png` | 11,0 % | voile `#9B9A91` 43,8 % |
| `unity/feuille-avertissement-clair.png` | 6,47 % (le bouton et le signe) | `#FDFBF6` 45,6 % |
| `maquettes/jeu-etat-nominal-clair.png` | 22,8 % | `#E9E7E1` 54,8 % |
| `site/cgu-mobile-clair.png` | 4,25 % (bords de lettres colorés par le lissage du navigateur) | `#F1EDE2` 91,2 % |

Contrastes de luminosité : sol/toit 1,07 ; toit/mur 1,11 ; toit/route 1,32 ; sol/eau 1,06 ; crème/surface 1,13 ; crème/courbes du relief 1,51 ; écran d'Unity/écran d'attente 14,1.

## Hypothèses et limites

- Le parcours des coupes sèches est lu dans le code. « J'ai compris » et « Entrer dans la partie » n'ont pas été touchés au téléphone, donc la fin du parcours n'a pas été vue en mouvement.
- L'écran Jeu est jugé tel qu'il est, en tenant compte de ce qui est prévu. Ses manques ne sont pas comptés comme des défauts ; ce qu'il montre sans eux, si.
- Le marqueur et l'écran Jeu complet n'existent qu'en maquette : les critiques 10-7 et 10-14 visent une cible, pas un produit fini.
- La possibilité de retirer l'écran d'Unity est citée de mémoire et reste à vérifier.
