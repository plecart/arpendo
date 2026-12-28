# Direction c — « Plateau »

*Version corrigée après le jury, le 27 décembre 2026. Ce qui a changé est dans « Après le jury », en fin de page.*

## Le parti pris

1. Arpendo est un jeu de société posé sur la ville : chaque chose à l'écran est une pièce, une tuile, un pion ou le bord du plateau.
2. L'écran se remplit d'un pavage (des hexagones posés bord à bord, coupés par les bords de l'écran) où un groupe de tuiles vert sombre fait la masse ; sur un écran plus grand, le pavage grandit, jamais un trou.
3. On reconnaît l'app sans logo à deux choses : ses angles à 120°, et la tuile « Partie » à moitié sortie du bord du plateau.

**Une langue à trois mots, la même partout** : tuile crème = libre, tuile verte = Arpendo, tuile de couleur = un joueur.

**Une forme par rôle.** La tuile allongée, pointue aux deux bouts : l'action principale, une seule par écran. La plaque, un rectangle à deux coins coupés : tout le reste (champ, second bouton, bouton Google, panneau).

**Un contour franc de 2 dp, trois emplois seulement** : là où on écrit, la couleur choisie, une pièce posée sur la carte. Les boutons n'ont plus de contour. Restent trois traits fins : la plaque Google (1 dp), la plaque éteinte (1,5 dp, gris), et le liseré de même teinte des tuiles de joueur.

**Une trouvaille de dessin.** Le signe tombe juste sur le pavage : son hexagone a la taille d'une tuile, et ses deux anneaux tiennent dans la fleur de sept tuiles qui l'entoure (à l'échelle 0,94, joint compris). Le tracé n'a pas bougé. Le logo n'est donc plus posé *sur* le décor : il en fait partie.

**Un geste répété** : une pièce à moitié sortie d'un bord. La tuile « Partie », « Recentrer », la languette « +100 », l'onglet ouvert, le « ou » de l'Accueil.

## Ce que chaque écran change, et pourquoi

Les numéros renvoient aux causes de `refutation/causes-racines.md` : 1 rien n'est peint ; 2 carte réglée sur une image qui n'existe pas ; 3 mise en page pour un seul écran ; 4 tout a le même poids ; 5 passages non dessinés ; 6 rien ne se détache ; 7 formes venues d'Android.

| Écran | Ce qui change | Cause |
|---|---|---|
| **Connexion** | Le pavage prend plus de la moitié de l'écran ; douze tuiles vertes sortent par la droite. Une treizième, de travers, est en train de se poser : c'est tout le jeu, sans une phrase. Nom et accroche en bas à gauche, au-dessus du bouton. | 1, 3 |
| **Pseudo** | Le groupe entoure une place, et ta tuile claire s'y pose. La réponse « Théo est disponible. » est juste sous le champ. | 1, 3, 7 |
| **Accueil** | Le nom est dans le groupe vert ; les Paramètres sont une tuile du pavage. Le champ du code a la forme du code reçu : six tuiles, un seul contour. Deux surfaces séparent les deux choix, à la place d'un filet. Un seul bouton plein. « 24 h » en 26 dp, la date de fin en couleur de texte normale. La poignée du curseur est une tuile. | 1, 3, 4, 6, 7 |
| **Couleur** | Le groupe de l'Accueil ne bouge pas d'un pixel et prend la couleur choisie. La feuille monte jusque sous lui. L'aperçu est un vrai morceau de carte, avec les trois tuiles entières. Dix tuiles en nid d'abeille, de 56 dp de large, 4 dp entre deux. | 1, 3, 7 |
| **Jeu** | La carte est dans un cadre vert : ma tuile, le score et le temps en haut ; la nouvelle et l'attribution en bas. Aucune boîte ne flotte : « Partie » et « Recentrer » sortent du bord bas. « Partie » est écrit en toutes lettres sous son icône. | 2, 6, 7 |
| **Partie** | Les pastilles deviennent cinq tuiles entières, en quinconce comme sur le plateau. La mienne s'allonge jusqu'au bord et porte ma ligne en blanc sur bleu, avec mon pion. « hex · pts » n'est écrit qu'une fois. | 1, 4, 7 |
| **Inviter** | Le code EST le groupe vert du pavage, une lettre par tuile. Même hauteur de feuille que l'autre onglet, pour que rien ne saute. | 1, 4 |
| **Paramètres** | Ma tuile et mon pion en tête, trois blocs, « Quitter la partie » en rouge sur une plaque rosée. | 1, 4, 6 |
| **CGU** | Bande de pavage avec le logo ; titre de 32 px (54 au bureau), date en petit, introduction en 20 px. Une petite tuile devant chaque intertitre. Au bureau, intertitres à gauche et texte à droite. Le même plateau reprend sous le texte et sort par le bas de la page. | 1, 4 |
| **Suppression** | Ce qu'on perd est dans un panneau à coins coupés, avec une seule phrase rouge ; l'action est à part. Les puces sont des hexagones vides : des tuiles rendues. Au bureau, le plateau reprend en bas et dans les marges. Sur la planche seulement, l'état « supprimé » : le résultat devient le titre. | 1, 4 |

### La carte (cause 2)

Fichier : `ressources/carte_plateau.py`, qui réemploie `outils/carte.py`. Territoires inchangés.

- **La tuile est une feuille posée à plat sur la ville.** L'hexagone se calcule partout au niveau du sol, même sous un toit. Son bord reste droit au lieu de se casser à chaque immeuble. C'est ce changement qui fait lire les hexagones.
- **Dans un territoire**, le toit a la couleur exacte du joueur, le sol est éclairci de 13 %, la rue de 40 %, le mur assombri de 26 %. En sombre, le sol et la rue s'assombrissent : la couleur reste ce qui éclaire.
- **Entre deux tuiles d'un même joueur**, un joint clair de 1,4 dp. **Entre deux propriétaires**, un trait de 2,6 dp, foncé le jour et clair la nuit, par-dessus les rues et les toits.
- **Mon territoire** a en plus un second trait, crème, juste à l'intérieur : « à moi » se lit avant « à qui ». Chez les autres, ce second trait est dans leur couleur, éclaircie (assombrie en mode sombre).
- **Une tuile à prendre** — libre, et collée à mon territoire — est couverte d'un film crème et cernée de **ma** couleur, un peu foncée. Un seul trait entre deux tuiles libres. La couronne suivante garde un joint gris ; au-delà, la ville reste brute. Écart avec le parti pris, qui disait « autour du joueur » : autour de son seul hexagone, presque tout est déjà pris. Avec les couleurs claires (rouge clair, vert pomme, cyan, lilas), foncer ce trait de 32 % au lieu de 15 %, comme le liseré des pastilles.
- **Le fond** : trois beiges plus écartés, une eau plus foncée que le sol. Pas de parc sur cette capture, donc rien de décidé pour eux.
- **Le pion** : la capsule de l'identité, taillée à six pans, crème, sans visage, posée sur un socle à la couleur du joueur, cerné de crème. Sur sa propre tuile, le bas coloré de la capsule d'aujourd'hui disparaît (contraste de 1,0) ; ici, c'est le corps clair qui se voit.
- **Le joueur est au milieu de la fenêtre de la carte**, pas au milieu de l'écran.

### Typographie

Roboto partout, comme aujourd'hui. Les titres, les boutons et les nombres sont en gras (600 et 700), les phrases en maigre. Le caractère vient des formes, pas de la lettre.

### Mouvement

Une tuile se pose : elle arrive un peu trop grande (1,22), se cale en 180 ms, et ses voisines suivent à 55 ms d'écart. La tuile « Partie » monte de son bord en 200 ms, la languette « +100 » descend du sien en 160 ms, la feuille monte en 200 ms. Entre Connexion et Accueil, le groupe rétrécit et glisse : le signe ne saute plus (décrit, pas montré). Rien ne bouge si le téléphone demande moins d'animations.

### Mesures

- **Textes** (contraste : l'écart de clarté entre un texte et son fond ; il en faut 4,5) : de 5,3 à 16,5 pour 1 dans les deux modes, hors couleurs de joueur. L'accroche et ma ligne, sur bleu : 5,1. Sur les neuf autres couleurs, ma ligne va de 5,0 (magenta) à 9,1 : le texte passe en encre quand le crème se lirait mal.
- **Contour d'un champ** : 14 pour 1 au moins. **Liseré d'une pastille** : 3,6 au moins sur la feuille. Contour d'un bouton éteint : 2,3 (clair), 3,0 (sombre), voulu discret ; son libellé reste à 5,4.
- **Limite des territoires** : sur la couleur du joueur seule, de 1,7 (vert pomme, sombre) à 8,3 ; avec le second trait, au moins 7,0 en clair et 8,3 en sombre, sur les dix couleurs.
- **La carte** : 644 dp de haut sur 800 (68 en haut et 88 en bas, barres du système comprises), 868 sur 1024. C'était 603.
- **Cibles** (mesurées dans la page, à 360 dp de large) : 48 dp ou plus partout. « Partie » 90 × 104, « Recentrer » 55 × 64, Paramètres 59 × 68, une pastille de couleur 56 × 65. Les liens de l'attribution gardent leur exception de 32 dp (spec §1.4).
- **Le groupe vert en mode sombre** se détache mieux des tuiles voisines : 1,75 contre 1,4 avant.
- **Police à 200 %** : tout grandit, nom, accroche et code compris ; rien n'est coupé sur les huit écrans et les deux pages, mobile et bureau. Le nom passe alors sous le groupe ; le code, reçu ou saisi, se range en deux rangées de trois. Exception : dans la feuille Couleur, l'en-tête de l'Accueil, qui dépasse derrière, perd son nom.

## Règles transgressées

| Règle | Où | Ce qu'on gagne | Ce qu'on perd | Variante |
|---|---|---|---|---|
| « Aucune surface pleine autre que la carte, aucun bloc de couleur » | identité §1, §0.1 | La fadeur disparaît : une masse verte par écran | Le côté « papier », l'extrême discrétion | Réduire le groupe à la fleur de sept tuiles |
| Le dessin de marque limité à l'écran Pseudo | spec §1.8 et §4.1 | Une famille d'écrans | La rareté de ce dessin | — |
| Rayons 8, 16, 28 et cercles ; ombres | spec §1.3 | Des formes à nous, tirées de l'hexagone ; tout est à plat | La familiarité d'Android ; un peu de douceur | — |
| Échelle des tailles, graisse 600 au plus | spec §1.2, identité §1.3 | Titres à 26 et 21 dp en 700 ; score à 22, 28 dès 411 dp de large | L'échelle est à réécrire ; le score perd ses 32 dp | Garder l'échelle, monter les titres à 700 |
| La marque centrée, signe au-dessus du nom | spec §4 et §5 | Un point d'entrée, moins de vide | La même composition exacte sur trois écrans | — |
| Champ au contour pâle de 1 dp ; bouton éteint en fond plein ; second bouton au contour | spec §1.9 | On voit où écrire et quoi faire ; moins de cadres | Au focus, le contour ne peut plus s'épaissir : il passe en vert | Contour de 1,5 dp au repos |
| « Un seul champ, pas six cases » ; code en chasse fixe | spec §1.7, §5.2, §7.4 | On compte six places d'un coup d'œil ; même forme que le code reçu | Un dessin de plus | **Accessibilité** : c'est toujours un seul vrai champ, invisible, sous le dessin ; TalkBack n'annonce qu'un champ, coller un code marche |
| Pastilles à 8 dp d'écart, aperçu de 96 dp | spec §1.4, §5.3 | Dix tuiles qui se voient ; on voit le vrai résultat | 4 dp d'écart ; une image à teinter | Pastilles de 52 dp, écart de 8 |
| Feuille limitée à 55 % de l'écran, avec poignée | spec §2.5 | Pas de trou, tout tient sans défiler | Moins d'écran visible derrière | Rajouter la poignée |
| Deux puces flottantes | spec §7.1 | Plus aucune boîte sur la carte ; le score se lit dehors | La carte a 644 dp de haut : à peine sous la fourchette que la spec donnait avec un bandeau (648 à 696) | — |
| Bouton « Partie » rond de 56 dp, icône seule | spec §1.4 et §7.4 | Le geste principal est grand, nommé et sous le pouce | 90 × 104 dp, dont 66 de haut pris sur la carte | — |
| « Recentrer » au-dessus de « Partie », visible seulement au besoin | spec §7.2 | Il sort du même bord, à côté du pouce | Au repos, il dépasse pour rien | Le faire monter du bord au besoin, redescendre ensuite |
| Pastille de variation posée sur le score | spec §7.1 | Elle ne cache plus un chiffre | Elle couvre 30 dp de carte pendant 3 s | — |
| Routes opaques par-dessus les tuiles | cadrage §7.2, spec §3.2 | Le territoire tient en un seul morceau | La rue se voit un peu moins chez un joueur | Remonter la rue à 50 % de clair |
| Un trait de 1 dp à 25 %, rien entre deux tuiles d'un joueur, tuiles libres invisibles | spec §3.3 | On voit les hexagones, et la tuile à prendre | Une carte plus chargée ; à alléger en vue lointaine | Une seule couronne |
| Capsule bicolore qui flotte, sur une ombre | identité §1.6, spec §3.4.1 | Elle se voit sur sa propre tuile et dit « jeu » | Le flottement ; les arrondis | La capsule lisse, crème, sur le même socle |
| Icônes de la bibliothèque Phosphor | spec §1.8 | Des icônes à angles, de la même famille | Huit icônes à dessiner et à tenir à jour | Garder Phosphor, en trait fin |

**Goûts bousculés**, à savoir avant de choisir : l'organique (duel 16), « discret 1 » et « sérieux 2 ». La police système (duel 1), elle, est désormais respectée. **Goûts rendus** : aplats, coins nets, dense, bord à bord, texture, animation perceptible, un clin d'œil, tout à plat dans l'interface (seul le pion a trois tons par face).

## Les paragraphes à amender

- **Identité** : §0.1, §1 (la phrase de principe), §1.3 (graisses et tailles), §1.6, §1.8.
- **Spec UX** : §0 (écran de référence : dire où va la place en plus), §1.2, §1.3, §1.4, §1.7, §1.8, §1.9, §2.2, §2.4 (le bandeau : il se glisserait sous la bande du haut), §2.5, §3.2, §3.3, §3.4, §3.4.1, §4, §4.1, §5 à §5.3, §7.0, §7.1, §7.2, §7.2.1, §7.4, §8.
- **Cadrage** : §7.2.
- **Projet** : rien pour les polices, Roboto Bold est déjà dans le client.

## Les issues ouvertes touchées

- **#215** (couche des tuiles) : la première à revoir, avant d'écrire le shader.
- **#214** (en-tête et marqueur) : bandes du cadre, pion.
- **#213** (« Recentrer ») : sa place, et son état au repos.
- **#194** (feuille Partie) et **#191** (Paramètres) : onglets, chaîne de tuiles, code en tuiles.
- **#230** (score vivant, vraies tuiles) : la languette « +100 ». **#229** (carte masquée, position réelle) et **#231** (explications de la capture) : place des bandeaux dans le cadre.
- **#192** (tableau des scores), **#193** (départ définitif) : mêmes pièces, non dessinées ici.

## Est-ce faisable ?

**Interface (UI Toolkit).**
- *Pavage* : un seul élément qui génère son maillage (`generateVisualContent`), avec un petit fichier de grain comme texture. Un hexagone fait quatre triangles : le pavage le plus grand, une centaine de tuiles, reste très léger. Le contour en escalier vient du calcul, pas d'une image : il s'adapte à tout écran.
- *Tuile allongée, plaque, onglets* : `Painter2D`, un tracé de six points. La pointe se calcule sur la hauteur, donc elle reste à 120° quand la police grandit. Deux composants suffisent : `Tuile` et `Plaque`.
- *Champ du code* : le champ d'aujourd'hui, au texte invisible, sous un seul dessin (six tuiles, un contour, cinq joints) qui affiche les lettres. Curseur, collage et lecteur d'écran restent ceux du champ.
- *Curseur de durée* : celui d'aujourd'hui ; seuls le rail et la poignée sont redessinés.
- *Grain* : une image de 48 px qui se répète, à 8 % en clair et 6 % en sombre.
- *Aperçu de la couleur* : une image du fond et une image par surface du territoire, teintées ; ou une petite vue de la vraie carte.
- *Nombres* : les chiffres de Roboto ont tous la même largeur (`tnum`, déjà réglé dans la spec) : la colonne de droite ne bouge pas quand un score change.

**Carte (shader sans éclairage).**
- **La caméra ne dessine que la fenêtre de la carte.** Les deux bandes sont opaques : régler la zone de dessin de la caméra (`Camera.rect`) sur la fenêtre, et y recentrer le joueur. Une dalle de 156 dp n'est plus calculée pour rien, 19 % de l'écran. La carte coûte moins qu'aujourd'hui, à mesurer. Sous une feuille ouverte, la fenêtre se réduit encore.
- Une petite texture dit à qui est chaque hexagone. Les quatre matériaux de la ville (sol, toit, mur, rue) lisent la même fonction : couper le rayon de vue par le sol, trouver l'hexagone et la distance à son bord, choisir la couleur et le trait. Une lecture de texture et une vingtaine d'opérations par pixel (estimé).
- Le trait se lisse par les dérivées du shader ; son épaisseur se règle donc en dp à tout zoom.
- La capture animée : la couleur grandit du centre au bord de la tuile, en faisant varier un seul nombre par hexagone.

**Site** : du CSS (`clip-path`) et un pavage en SVG, sans script.

## Ce qui n'a pas pu être vérifié

- **Rien n'a été vu sur un téléphone**, ni dehors. Deux doutes : le cerne des tuiles à prendre au soleil avec une couleur claire, et la couleur vive en très grande surface la nuit.
- **Une seule carte**, la place de la République, à un seul zoom. En banlieue, à la campagne ou de loin, il faut revoir les couronnes et l'épaisseur des traits.
- Le coût réel du shader, et les API d'Unity 6.3 citées ici (de mémoire, sans consultant).
- La limite entre deux joueurs pour une personne daltonienne : j'ai mesuré les clartés, pas simulé la vision.
- La plaque Google a deux coins coupés et un contour gris de 1 dp : ses règles laissent le rayon libre, mais ne parlent pas de coin coupé. Repli : un rectangle.
- Les états non demandés : erreurs, clavier ouvert, bandeaux, hors ligne, tuile en délai de reprise.

**Hypothèses prises en l'absence du mainteneur.** (1) « Suppression, section de confirmation visible » : je montre le mot écrit et le bouton Google, qui n'apparaît qu'à ce moment-là. Sur mobile, le bouton est sous le premier écran, il faut défiler. (2) « Recentrer » est montré, comme le demande le contrat, alors que la spec le cache en suivi. (3) Le groupe de l'Accueil compte treize tuiles avec celle du signe, une de plus que prévu, pour porter le nom. (4) Le libellé « Partie » reprend le nom du bouton dans le contrat.

## Après le jury

Notes reçues : élégance 5,8, dehors 8,2, faisabilité 5,3.

### Fait

1. **Police** : Chakra Petch est retirée, Roboto partout. C'était le repli prévu ; les formes portent l'idée seules. Les chiffres ont maintenant tous la même largeur.
2. **Contours** : retirés de tous les boutons. Il en reste là où on écrit, sur la couleur choisie et sur les deux pièces de la carte. Le bouton éteint est plus pâle.
3. **Boutons** : la pointe est réservée à l'action principale ; les autres sont des rectangles à deux coins coupés.
4. **Accueil** : la durée redevient un curseur à huit crans, avec une tuile pour poignée. Le code est un seul champ, avec six places au fond.
5. **Mode sombre** : le pavage se voit (tuiles vert très sombre), le groupe est plus clair. L'effet « jeu vidéo » venait surtout de la police et des contours.
6. **Jeu** : bande du haut à 44 dp, une seule ligne en bas au-dessus de l'attribution. La carte gagne 41 dp de haut. Le joueur est recentré dans la fenêtre. Score à 28 dp sur le téléphone réel.
7. **Pion** : redevenu une capsule, comme le veut le contrat, sans tête.
8. **Tuiles à prendre** : cernées de ma couleur au lieu d'un trait gris. Un premier essai doublait les traits, comme des rails ; il n'en reste qu'un.
9. **Couleur** : tuiles plus petites, dans les marges, 4 dp entre deux, sans noir. Chacune a son nom pour le lecteur d'écran (« brique, prise »). La feuille monte : l'aperçu montre ses trois tuiles entières à toutes les tailles.
10. **Classement** : cinq tuiles entières (Bob et Chloé étaient coupés de moitié), ma ligne en blanc sur bleu, « hex » et « pts » dits une seule fois.
11. **Site** : l'accroche ajoutée en tête est retirée, elle n'était pas dans le contrat.
12. **Police à 200 %** : le nom, l'accroche et le code grandissent ; « Recentrer » reste à côté de « Partie » ; « pts » ne tombe plus seul à la ligne ; au bureau, une seule colonne.
13. **Cassé puis réparé** : après le changement de police, le « o » d'Arpendo sortait du vert sur les pages web, crème sur crème.

### Refusé

- **« Pas de bande en bas ».** C'est la moitié du cadre, donc du parti pris. L'attribution Mapbox et la dernière nouvelle doivent bien se poser quelque part : sans elle, elles redeviennent des boîtes sur la carte. Elle est réduite à une ligne.
- **« Rectangles simples » pour tous les boutons et champs.** Sans aucun coin coupé, la direction n'a plus de forme à elle. Compromis : la pointe une seule fois par écran.
- **Le trait en tireté autour des tuiles à prendre.** C'est l'idée d'une autre direction. Ici, une tuile a toujours un bord plein ; c'est sa couleur qui parle.
- **Retirer le pavage du fond**, cité comme signe d'« effet IA ». C'est le parti pris même. Le risque est réel et il reste (voir plus bas).
- **Descendre à moins de six places dans le champ du code** : le jury d'élégance demandait de les garder, celui de faisabilité de garder un seul champ. Les deux sont tenus.

### Ce qui reste, franchement

- Un pavage d'hexagones pour un jeu d'hexagones reste l'idée la plus attendue des six. Elle est tenue avec rigueur, elle ne surprend pas.
- L'Accueil reste le plus chargé : six places de code sous treize tuiles vertes.
- La direction est nette et géométrique, donc plus froide que les autres ; elle ne dit ni le papier, ni le dehors.
- Elle coûte cher : environ six blocs de travail au lieu de sept (estimé), presque chaque composant étant à redessiner.
- Au repos, « Recentrer » occupe sa place pour rien ; à trancher avec #213.
- Dans la feuille Couleur à 200 %, le nom « Arpendo » disparaît de l'en-tête, derrière la feuille.

## Refaire les fichiers

```
cd documents/audit-visuel/directions/c
python -X utf8 ressources/images.py            # grain de toile, logo Mapbox
python -X utf8 ressources/carte_plateau.py     # carte et aperçu, clair et sombre
python ../../outils/assembler.py source.html direction.html
```

`ressources/cgu.html` est le texte intégral de `infra/site/cgu.html`, découpé en sections.
