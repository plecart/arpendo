# Critique 01 — La première impression

Angle : quelqu'un qui installe l'app ou ouvre une page du site sans rien savoir. Je n'ai ouvert que les images, leur index et, après coup, les relevés des photographes. Ni code, ni doc, ni source de maquette.

Méthode : chaque écran regardé 5 secondes, dans l'ordre où un nouveau joueur les rencontre. J'ai noté la sensation d'abord, puis cherché dans l'image ce qui la produit, puis mesuré. Quand c'est un jugement et non une mesure, c'est écrit.

**Hypothèses.** (1) L'écran Jeu du téléphone est un état d'avancement : les hexagones, le score et le pion existent dans les maquettes, pas encore dans la version installée, et la localisation n'y était pas accordée. Je juge ce qu'on voit, en le rappelant. (2) Le pion du joueur, en forme de gélule, ne figure pas dans la liste des éléments fixes : je le critique. (3) Les nuances de la carte sont considérées comme fixes : je ne critique que leurs surfaces.

## Verdict

Arpendo est propre, calme et cohérent, mais il ne ressemble pas à un jeu : au premier regard, on croit à une app de randonnée ou de bien-être, puis à un formulaire, puis à un plan d'architecte. Le sujet (marcher, prendre du terrain, le voler à ses amis) n'est jamais montré avant l'écran Jeu, et sur le téléphone l'écran Jeu lui-même est une carte vide. Les dix couleurs des joueurs, seule chose vraiment joyeuse du produit, n'apparaissent qu'au moment de les choisir, puis disparaissent. La maquette du jeu, elle, donne envie en deux secondes : l'idée est bonne, c'est tout ce qui l'entoure qui la cache. Le site ne paraît pas laid, il paraît sans mise en forme, et rien ne le relie à l'app.

## Les 5 premières secondes, écran par écran

| Écran | Ce que je ressens, dans l'ordre | À quoi ça ressemble | Où va l'œil | Où il ne trouve rien |
|---|---|---|---|---|
| Démarrage Unity | « Ce n'est pas l'app que j'ai ouverte » | un outil de développeur | le cube Unity | partout ailleurs |
| Attente | propre, muet, un peu long | une marque de cosmétique bio, une app de méditation | l'hexagone vert | 42 % de l'écran sous l'accroche, d'un seul tenant |
| Connexion | sérieux, vide ; « c'est quoi ? » | une app de service avec compte obligatoire | l'hexagone, puis le bouton Google | la moitié de l'écran, entre les deux |
| Pseudo | enfin un dessin ; on lit une consigne | une inscription | le titre, puis le petit hexagone | sous le champ |
| Accueil | un formulaire ; « il faut un code ? » | un écran de réglages | le bouton vert du bas, puis l'hexagone | le tiers haut, et le champ blanc sans exemple |
| Avertissement | un texte à valider | des conditions d'utilisation | le titre | la moitié grise du haut |
| Couleur | premier plaisir | un nuancier | les dix pastilles | entre les pastilles et le bouton |
| Jeu (téléphone) | « ça a planté ? où suis-je ? » | un plan d'architecte en papier | les croisements de rues blancs | partout : rien à lire, rien à faire |
| Jeu (maquette) | « ah, c'est ça ! », puis « c'est à moi, le bleu ? » | un jeu de conquête, façon plateau | la masse bleue, tout de suite | la pastille du score, brouillée |
| Classement (maquette) | clair et sage | un relevé de compte | les chiffres à droite | qui gagne |
| Site | « la page n'a pas fini de charger » | un document texte | le titre noir | les deux côtés de la colonne sur grand écran (60 % de la largeur), et le bas de page |

La meilleure première seconde est celle de la maquette du jeu ; la pire, celle de l'écran Jeu réel. C'est le même écran.

## Ce qui marche et qu'il faut garder

- **La maquette du jeu se comprend en deux secondes.** Couleurs franches sur carte pâle : le bleu couvre 16,3 % de l'écran et tranche à 3,6 pour 1 sur le sol. L'œil trouve « son » territoire sans chercher.
- **Le ton des textes.** « prends du terrain », « Alice t'a pris 2 tuiles », « Joue prudemment » : court, tutoyé, complice. Les mots sont plus joueurs que les images.
- **Les dix pastilles de couleur** : franches, grandes, bien distinctes. C'est le seul moment du téléphone qui donne envie de toucher.
- **Le relief du Pseudo** (les courbes fines, comme sur une carte de randonnée) : l'idée graphique la plus personnelle du produit. Elle ne sert qu'une fois.
- **Le mode sombre a plus de caractère que le clair** (jugement) : le vert menthe sur presque noir donne un air de jeu de nuit que le vert sapin sur crème n'a pas.
- **La discipline** : mêmes marges, même bouton, mêmes formes d'un écran à l'autre, textes lisibles. Rien n'est brouillon ; il y a une base saine à animer.
- **Les bâtiments en volume** de la carte réelle, vus de biais : un vrai début de plateau de jeu.

---

## 01-1 — L'écran Jeu du téléphone est une carte sans jeu

- **Image** : `captures/telephone/jeu-repos-clair.png`, `captures/telephone/jeu-repos-sombre.png`, `captures/telephone/jeu-decentre-clair.png`
- **Zone** : tout l'écran (1080 × 2400) ; seule plaque lisible en bas à gauche, x 38 à 797, y 2325 à 2399.
- **Mesure** : 0,00 % de pixels nettement colorés, contre 22,7 % sur la maquette au repos. Éléments de jeu visibles : 0 (ni hexagone, ni pion, ni score, ni temps restant, ni nom d'ami). Le seul texte est l'attribution de la carte, dont « Improve this map », en anglais.
- **Cause** : l'image ne contient que le fond de carte et la plaque Mapbox. Je viens pourtant de choisir une couleur : elle n'est nulle part. État d'avancement probable (hypothèse 1), mais c'est ce que voit quelqu'un aujourd'hui.
- **Effet ressenti** : « ça a planté », « où suis-je ? », « je fais quoi ? ». La promesse retombe au moment précis où elle devait être tenue.
- **Gravité** : 4
- **Piste** : ne jamais ouvrir la carte seule. Le pion, la couleur choisie et la pastille de score arrivent en même temps qu'elle, même à zéro tuile ; et si la position manque, l'écran le dit.

## 01-2 — Rien ne dit que c'est un jeu, ni ce qu'on y fait

- **Image** : `captures/telephone/demarrage-attente-clair.png`, `captures/unity/connexion-normal-clair.png`, `captures/telephone/accueil-repos-clair.png`, `captures/site/confidentialite-mobile-clair.png`
- **Zone** : Connexion, tout l'écran, surtout la bande vide y 824 à 2016 ; sur le site, le paragraphe y 340 à 610.
- **Mesure** : 0,00 % de pixels nettement colorés sur l'Attente, le Pseudo et l'Accueil, 0,07 % sur la Connexion, et ce sont ceux du logo Google. La première couleur de joueur arrive au 6e écran du parcours. Le mot « rue » n'apparaît qu'au 5e, dans un avertissement de danger. La phrase qui explique tout (« tu marches, et les zones que tu traverses prennent ta couleur sur la carte ») n'est lisible que sur les pages juridiques du site.
- **Cause** : quatre écrans de suite montrent un hexagone vert, un nom et trois mots d'accroche. « Prends du terrain » est une bonne formule quand on connaît déjà le jeu ; seule, elle peut parler d'immobilier ou de randonnée.
- **Effet ressenti** : calme et sérieux, aucune envie. On me demande mon compte Google avant de m'avoir dit pourquoi.
- **Gravité** : 3 (l'écran n'est pas raté, il est muet ; c'est pourtant, à mon avis, la cause principale de la déception)
- **Piste** : montrer du terrain pris dès la Connexion. Une composition d'hexagones de plusieurs couleurs de joueurs remplit la moitié vide, sans changer ni le logo, ni l'accroche, ni le bouton.

## 01-3 — Le vide paraît subi, pas choisi

- **Image** : `captures/telephone/demarrage-attente-clair.png`, `captures/unity/connexion-normal-clair.png`, `captures/telephone/accueil-repos-clair.png`, `captures/unity/pseudo-disponible-clair.png`
- **Zone** : Connexion, y 824 à 2016 ; Accueil, y 0 à 481 et y 881 à 1263 ; Pseudo, y 828 à 2184.
- **Mesure** : plus grande bande d'un seul tenant sans rien : 50 % de la hauteur sur la Connexion, 56 % sur le Pseudo, 42 % sur l'Attente (98,8 % de l'image d'une seule couleur). Sur l'Accueil du téléphone, le premier texte utile commence à 1263 px : 53 % de l'écran passe avant lui. Le signe (le dessin du logo, sans le nom) fait 225 px, soit 21 % de la largeur.
- **Cause** : un petit bloc centré, un bouton collé en bas, et rien entre les deux qui les relie. Un vide choisi met quelque chose en valeur ; ici l'objet du milieu est trop petit pour tenir l'espace. L'effet est plus fort au téléphone qu'au banc, parce que l'app s'y dessine 22 % plus petite : au banc, la plus grande bande vide de l'Accueil n'est que de 9 %.
- **Effet ressenti** : écran d'attente, contenu pas encore livré. On cherche ce qui manque.
- **Gravité** : 3
- **Piste** : choisir, écran par écran, entre une grande image qui occupe la place et un contenu regroupé et remonté ; ne plus laisser flotter un petit logo au milieu.

## 01-4 — L'Accueil est un formulaire, pas une porte d'entrée

- **Image** : `captures/telephone/accueil-repos-clair.png`, `captures/telephone/accueil-code-saisi-clair.png`
- **Zone** : moitié basse, y 1263 à 2362 ; bouton « Rejoindre » y 1566 à 1697 ; bouton « Créer une partie » y 2231 à 2362.
- **Mesure** : le bouton inactif couvre 5,5 % de l'écran, le bouton actif 5,6 % : même taille, même poids. « Créer une partie » est écrit deux fois, 1839 et 2296 px, pour le même geste. Onze éléments se suivent en une colonne (titre, champ, aide, bouton, « ou », titre, étiquette, curseur, bornes, note, bouton). Libellé du bouton : 32 px de haut dans une barre de 131 px. Le champ est une boîte de 1004 px de large pour six caractères, sans exemple.
- **Cause** : les deux chemins (rejoindre, créer) ont la même forme et la même importance. Dès que le code est complet, deux barres vertes identiques se font concurrence. La règle « Tu peux voler une tuile au même joueur toutes les 5 min » arrive en petits caractères, alors que le mot « tuile » n'a encore jamais été expliqué.
- **Effet ressenti** : je remplis un dossier. L'œil tombe d'abord sur le bouton du bas, puis remonte chercher par où commencer. Rien ne parle d'amis ni de partie en cours.
- **Gravité** : 3
- **Piste** : donner à chaque chemin une forme différente et un ordre clair (un geste principal, un geste second), sortir la barre grise inactive du premier plan, et ne dire qu'une fois « Créer une partie ».

## 01-5 — L'ouverture change quatre fois de visage

- **Image** : `captures/telephone/demarrage-unity-clair.png`, `captures/telephone/demarrage-attente-clair.png`, `captures/telephone/jeu-carte-vide-clair.png`, `captures/telephone/jeu-tuiles-manquantes-clair.png`
- **Zone** : écrans entiers ; carte incomplète de y 0 à 766.
- **Mesure** : gris presque noir avec la marque d'un autre, même téléphone en clair ; puis crème avec le logo ; puis crème sans rien (97 % de la hauteur vide, seule la plaque Mapbox) ; puis la carte. Une capture montre encore l'attente vers 12 s, sans aucun signe d'activité. En glissant vite, 32 % du haut de l'écran reste un aplat.
- **Cause** : quatre images sans rien de commun, et aucune ne dit que ça avance.
- **Effet ressenti** : bricolage au premier lancement, puis doute : « c'est bloqué ? ». L'attribution de la carte s'affiche avant la carte : la mention légale est la première chose que le jeu me montre.
- **Gravité** : 3
- **Piste** : un seul décor du lancement à la carte. L'écran Unity retiré si la licence le permet (Unity 6 le rend facultatif, à vérifier), sinon mis à la couleur du fond ; le logo reste jusqu'à ce que la carte soit prête, avec un signe discret d'activité.

## 01-6 — La vraie carte est pâle et dense ; la maquette l'a dessinée presque vide

- **Image** : `captures/telephone/jeu-repos-clair.png`, `captures/telephone/jeu-carte-loin-clair.png`, `captures/maquettes/jeu-etat-nominal-clair.png`
- **Zone** : tout l'écran ; le nœud de rues le plus dense est vers x 300 à 900, y 900 à 1450.
- **Mesure** : contraste (écart de clarté ; 1 pour 1 veut dire identique) entre immeubles et rues : 1,32 pour 1 ; sur l'image entière, 1,47 pour 1 en clair, 1,73 en sombre. Le blanc des rues couvre 23,1 % de l'écran réel, contre 3,7 % sur la maquette. Aucun nom de rue ni repère.
- **Cause** : la maquette montre une poignée de routes et quelques rectangles ; la carte réelle, des centaines d'arêtes de même force. Rien n'y domine, sauf les croisements blancs.
- **Effet ressenti** : une maquette de papier, élégante et anonyme. On ne reconnaît pas son quartier, et l'œil glisse. J'ajoute un doute, non vérifiable sur ces images : posés là-dessus, les territoires seront bien plus découpés par le blanc que sur la maquette.
- **Gravité** : 2
- **Piste** : juger la carte avec de vrais hexagones posés dessus, puis alléger ce qui couvre trop (largeur des rues secondaires, détails des toits) et garder quelques repères qui situent le joueur.

## 01-7 — Le territoire est une tache : on ne voit ni les hexagones ni ce qu'on vient de prendre

- **Image** : `captures/maquettes/jeu-etat-nominal-clair.png`, `captures/telephone/feuille-couleur-3-clair.png`
- **Zone** : masse bleue, x 58 à 720, y 545 à 1058 ; aperçu de la feuille, x 455 à 626, y 1327 à 1500.
- **Mesure** : 16,3 % de l'écran en un seul bleu uni #3B6DF4, sans aucune ligne intérieure. Seul le bord extérieur trahit la forme en hexagones. Même chose pour l'aperçu : trois hexagones fondus en un trèfle.
- **Cause** : couleur opaque, sans trame, sans épaisseur, sans différence entre une tuile ancienne et une tuile prise à l'instant. Le compteur dit « 124 hex », le dessin montre une flaque.
- **Effet ressenti** : on comprend « j'ai une zone », pas « j'ai gagné des cases ». C'est propre et plat, sans récompense. Dès qu'une tuile adverse apparaît (`captures/maquettes/jeu-tuile-adverse-en-delai-de-reprise-clair.png`), l'image devient aussitôt plus lisible et plus vivante : c'est la preuve que la case fait le jeu.
- **Gravité** : 3
- **Piste** : laisser deviner chaque case à l'intérieur du territoire (joint fin, léger relief, dernière prise un peu différente), sans toucher aux dix couleurs.

## 01-8 — Le joueur est une gélule

- **Image** : `captures/maquettes/jeu-etat-nominal-clair.png`, `captures/maquettes/marqueur-carte-sur-fond-clair.png`
- **Zone** : centre de l'écran, x 335 à 385, y 745 à 833.
- **Mesure** : 50 × 88 px, soit 7 % de la largeur. Moitié basse du même bleu que le territoire, donc contraste 1 pour 1 : seuls le contour noir et la moitié blanche se détachent.
- **Cause** : une capsule bicolore coupée net au milieu, c'est le dessin exact d'un médicament (jugement, mais la ressemblance est immédiate). Ni direction, ni visage, ni lien avec le signe de la marque.
- **Effet ressenti** : « c'est moi, ça ? ». On sourit, puis on ne s'attache pas. Le personnage du jeu est son objet le plus froid.
- **Gravité** : 2
- **Piste** : un pion qui se lit comme une présence sur le terrain, plus grand, détaché de sa propre couleur par un vrai liseré clair, et parent de l'hexagone de la marque.

## 01-9 — Sur la planche vedette, le score est brouillé

- **Image** : `captures/maquettes/jeu-etat-nominal-clair.png`, `captures/maquettes/jeu-mode-sombre-sombre.png`
- **Zone** : pastille « ↓ 200 », x 303 à 390, y 136 à 183, posée sur « 12 400 pts ».
- **Mesure** : elle couvre 26 % de l'encre de « 12 400 pts » : le bas des deux zéros et le « p » de « pts » disparaissent.
- **Cause** : la pastille de perte de points se pose sur le nombre qu'elle commente. D'après les photographes, c'est un instant d'une animation ; il reste visible environ un quart du temps, et c'est lui que montre la planche « état nominal ».
- **Effet ressenti** : un défaut d'affichage, à l'endroit le plus regardé de la meilleure image du projet. Tout le reste paraît moins sûr ensuite.
- **Gravité** : 3
- **Piste** : faire apparaître la variation à côté ou sous la pastille de score, dans une place réservée, jamais sur les chiffres.

## 01-10 — Le site ressemble à un document sans mise en forme

- **Image** : `captures/site/confidentialite-bureau-clair.png`, `captures/site/cgu-bureau-clair.png`, `captures/site/suppression-du-compte-bureau-clair.png`, `captures/site/suppression-du-compte-supprime-clair.png`
- **Zone** : bureau, haut de page x 432 à 725, y 32 à 101 ; suppression, y 466 à 900 vide ; suppression réussie (mobile), dernière ligne vers y 754.
- **Mesure** : fond nu à 95,3 %, 96,4 % et 96,5 % des trois premières vues de bureau. Aucune image, aucun logo dessiné : « Arpendo » est un mot noir, 81 px de large, de la même taille que les sous-titres. Suppression réussie : le résultat a la même taille, la même couleur et la même graisse que le reste, sous un titre qui dit encore « Supprimer ton compte Arpendo ».
- **Cause** : du texte noir sur la bonne couleur crème, et c'est tout. L'app a son hexagone, son relief et ses dix couleurs ; aucun n'arrive jusqu'ici. Seuls le gras et trois tailles de lettres séparent les titres du texte.
- **Effet ressenti** : page honnête, mais abandonnée ; on peut croire que le style n'a pas chargé, ou douter que ce soit bien l'éditeur du jeu. Et après la suppression : « c'est fait, ou pas ? ».
- **Gravité** : 3
- **Piste** : le même en-tête de marque sur les trois pages (signe, nom, relief discret), une vraie échelle de titres, et un message de résultat qui prend la place du formulaire et du titre.

## 01-11 — Au premier toucher, une bande rose coupe la tête du logo

- **Image** : `captures/telephone/accueil-clavier-clair.png`, `captures/telephone/accueil-clavier-sombre.png`
- **Zone** : haut de l'écran, x 0 à 1080, y 0 à 135 ; hexagone coupé à y 136.
- **Mesure** : un aplat rose #FFEDEB de 135 px, le même en clair et en sombre. En sombre, il tranche à 16,5 pour 1 sur le fond : c'est la chose la plus lumineuse de l'écran. L'hexagone perd près des deux tiers de sa hauteur (il en reste 42 px sur 112).
- **Cause** : clavier ouvert, l'écran remonte ; une bande d'une couleur étrangère à l'app apparaît et le logo passe dessous.
- **Effet ressenti** : « c'est cassé ». Et c'est le premier geste de presque tout le monde : taper le code reçu d'un ami.
- **Gravité** : 3
- **Piste** : la bande prend la couleur de fond de l'app, et le logo sort tout entier ou reste tout entier, jamais tranché.

## 01-12 — Le choix de la couleur, seul moment joyeux, est coincé sous un voile gris

- **Image** : `captures/telephone/feuille-couleur-aucune-clair.png`, `captures/telephone/feuille-couleur-3-clair.png`, `captures/unity/feuille-avertissement-clair.png`
- **Zone** : voile gris y 0 à 1080 ; pastilles x 176 à 904, y 1564 à 1844 ; vide y 1844 à 2231.
- **Mesure** : 43,6 % de l'écran en gris-vert éteint #9B9A91, contre 5,2 % en couleurs de joueurs. L'aperçu de « mon » territoire fait 171 px, 16 % de la largeur. Après le choix, une seule chose change de couleur en dehors de la pastille : ce petit aperçu. 387 px restent vides sous les pastilles.
- **Cause** : la feuille (le panneau qui monte du bas) assombrit l'Accueil sans le cacher : on y voit encore le logo, et au banc le code coupé au milieu des lettres. La moitié haute, la mieux placée, montre donc un écran mort.
- **Effet ressenti** : je choisis un crayon dans une boîte, pas mon camp pour le mois qui vient. Le gris salit le moment.
- **Gravité** : 3
- **Piste** : faire du choix un événement : la couleur choisie envahit la moitié haute, en territoire d'hexagones, à la place du logo éteint.

## 01-13 — Le classement se lit comme un relevé de compte

- **Image** : `captures/maquettes/partie-joueurs-ouvert-par-le-bouton-d-action-clair.png`
- **Zone** : liste, y 340 à 980 ; vide dessous, y 980 à 1574.
- **Mesure** : cinq lignes de même hauteur, aucun rang écrit, aucun signe pour la première. La couleur des joueurs tient en cinq hexagones de 32 px : 1,5 % de l'écran. Les deux nombres disent la même chose sur les cinq lignes : les points valent exactement 100 fois les hexagones (312 et 31 200, 268 et 26 800, 124 et 12 400, 96 et 9 600, 41 et 4 100). 37 % de la hauteur est vide dessous.
- **Cause** : tout est au même niveau, et la donnée qui fait l'enjeu (l'écart avec le voisin) doit se calculer de tête.
- **Effet ressenti** : exact, utile, sans tension. Je ne sens ni qui mène, ni que je suis troisième, ni combien il me manque.
- **Gravité** : 2
- **Piste** : rendre l'écart visible d'un coup d'œil (longueur, surface ou place proportionnelle au territoire, dans la couleur du joueur) et donner au premier un traitement à part. Garder un seul nombre fort par ligne.

## 01-14 — De petites salissures sur ce qu'on voit le plus

- **Image** : `captures/telephone/accueil-repos-clair.png`, `captures/unity/connexion-normal-clair.png`, `captures/unity/connexion-en-cours-clair.png`
- **Zone** : courbe extérieure du logo, x 428 à 653, y 481 à 706 au téléphone ; bouton Google en cours, « G » x 252 à 310, indicateur x 504 à 576.
- **Mesure** : 222 pixels parasites dans la courbe au téléphone, plus discrets, 132 au banc, plus marqués, zéro sur la maquette. Pendant la connexion, le « G » reste à 194 px de l'indicateur qui tourne, à la place d'un texte disparu.
- **Cause** : le tracé du logo est bon, c'est son dessin par l'app qui laisse de fins traits, comme une règle graduée. Dans le bouton, une moitié du contenu s'efface et l'autre reste où elle était.
- **Effet ressenti** : presque inconscient au téléphone, mais « pas tout à fait net ». Or ce logo occupe cinq des sept premiers écrans.
- **Gravité** : 1
- **Piste** : afficher le signe à partir d'une image propre, ou d'un tracé sans raccords visibles, et centrer ensemble le « G » et l'indicateur.

---

## Tableaux de mesure

Fait sur les captures d'origine. La languette du système et le texte « Development Build » sont neutralisés. « Nettement coloré » : écart d'au moins 61 sur 255 entre le canal le plus fort et le plus faible ; le vert de la marque n'y compte pas, ce que l'œil confirme. « Contraste » : formule des règles d'accessibilité du web, de 1 (identique) à 21 (noir sur blanc).

### Couleur et vide

| Écran | Fond uni | Nettement coloré | Plus grande bande vide (hauteur) |
|---|---|---|---|
| Attente, téléphone | 98,8 % | 0,00 % | 42 % |
| Connexion, banc | 91,4 % | 0,07 % (logo Google) | 50 % |
| Pseudo vide, banc sans clavier | 85,3 % | 0,00 % | 54 % |
| Pseudo disponible, banc sans clavier | 85,4 % | 0,00 % | 56 % |
| Accueil, téléphone | 81,9 % | 0,00 % | 20 % |
| Accueil, banc | 76,4 % | 0,00 % | 9 % |
| Couleur sans choix, téléphone | 43,8 % (voile) | 5,20 % | 20 % |
| Carte pas encore chargée, téléphone | 97,8 % | 0,00 % | 97 % |
| Jeu au repos, téléphone | 47,7 % (immeubles) | 0,00 % | 0 % |
| Jeu au repos, maquette | 55,6 % (sol) | 22,71 % | 0 % |
| Classement, maquette | 80,3 % | 1,50 % | 37 % |
| Inviter, maquette | 76,3 % | 0,70 % | 44 % |
| Confidentialité, bureau | 95,3 % | non retenu | 4 % |
| Conditions, bureau | 96,4 % | non retenu | 4 % |
| Suppression, bureau | 96,5 % | non retenu | 48 % |
| Suppression réussie, mobile | 96,3 % | non retenu | 54 % |

« Non retenu » : le lissage des lettres sur le poste colore le bord du texte (0,8 à 2,9 %) ; ce n'est pas une couleur de la page.

### Contrastes

| Couple | Rapport |
|---|---|
| Carte claire, immeuble et rue | 1,32 |
| Carte sombre, immeuble et rue | 1,44 |
| Carte claire, immeuble et eau | 1,0 (seule la teinte les sépare) |
| Territoire bleu et sol de la carte (maquette) | 3,63 |
| Bas du pion et territoire (maquette) | 1,0 |
| Bouton inactif et fond | 1,51 |
| Champ vide et fond | 1,13 |
| Bande rose et fond sombre | 16,5 |

### Le même bloc logo dans le parcours d'un nouveau joueur

| Écran | Attente | Connexion | Pseudo | Accueil | Avertissement | Couleur | Jeu |
|---|---|---|---|---|---|---|---|
| Logo + nom + accroche | oui | oui | non (relief) | oui | oui, sous voile | oui, sous voile | non |
| Couleur de joueur | non | non | non | non | non | **oui** | non (téléphone) |

Cinq écrans sur sept montrent la marque ; un seul montre ce qui fait le jeu.

## Ordre que je conseillerais

1. 01-1 et 01-2 ensemble : montrer le terrain et ses couleurs, dès la Connexion et sans trou jusqu'à la carte.
2. 01-7 et 01-12 : donner corps à la case et au choix de la couleur.
3. 01-5, 01-9, 01-11 : trois moments où l'app paraît cassée ; ce sont les correctifs les plus courts.
4. 01-3, 01-4, 01-10 : la mise en page qui suit.
5. 01-6, 01-8, 01-13, 01-14.
