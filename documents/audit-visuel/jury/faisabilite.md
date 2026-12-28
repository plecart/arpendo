# Jury — faisabilité et coût

Écrit le 27 décembre 2026. Mon regard : ce qu'Unity 6.3 saura rendre, ce que cela coûte à écrire, et ce
que cela coûte au téléphone. Je ne juge ni la beauté ni le goût.

## En bref

| Rang | Direction | Note | En une phrase |
|---|---|---|---|
| 1 | **b — Emprise** | **8,3** | Tout est du polygone simple et de la couleur plate ; sa carte est la plus honnête des six |
| 2 | **a — Relevé** | **7,5** | Le moins de code neuf dans l'interface ; la carte a été un peu nettoyée à la main |
| 3 | **e — Balisage** | **6,0** | Une interface étonnamment simple à faire, sur une ville que l'app ne sait pas dessiner |
| 4 | **c — Plateau** | **5,3** | Aucun obstacle technique, mais presque chaque composant est à réécrire |
| 5 | **d — Maquette** | **4,8** | Faisable, avec un geste neuf (la feuille qui dépasse) et beaucoup de petits dessins |
| 6 | **f — Tirage** | **4,1** | Ses trois idées fortes sont les trois moins sûres dans Unity |

Trois choses valent pour les six, et comptent plus que le classement :

1. **Aucune n'est impossible.** Ce qui sépare les six est la quantité de travail et le nombre d'effets à essayer.
2. **Montrer les tuiles libres demande une ligne d'ADR.** L'ADR `client-10` ne laisse demander à la bibliothèque H3
   que le contour d'une tuile connue. Une tuile libre voisine n'est dans aucune liste : il faut aussi lui demander
   les voisines. Les six directions en ont besoin, aucune ne l'a vu.
3. **Un site avec une police à soi ne marche pas aujourd'hui.** La règle de sécurité du serveur
   (`infra/Caddyfile:84-85`) bloque toute police servie par le site, et tout script sur la page CGU.

## Les mots employés

- **USS** : la feuille de style d'Unity, cousine du CSS du web, avec moins de choses dedans.
- **Painter2D** : l'outil d'Unity pour tracer des formes dans l'interface, par du code.
- **Neuf tranches** : une image dont seuls les bords gardent leur dessin quand on l'étire.
- **Shader** : le petit programme qui choisit la couleur de chaque pixel. **Maillage** : les triangles qui font la ville.
- **FontAsset** : le fichier qu'Unity fabrique à partir d'une police. Il porte une seule graisse (épaisseur des lettres) et un seul interligne.
- **Bloc** : environ 650 lignes de code, l'unité du projet.
- **Trame** : des points serrés que l'œil lit comme une teinte.

## Ce que j'ai vérifié, et comment

- **Images.** Les 144 captures aux tailles du contrat, et les 36 de Connexion, Accueil et Jeu à 461 × 1024, clair et
  sombre. Je les ai regardées réunies par quatre (deux pour le bureau et le Jeu agrandi), plus deux Jeu en pleine taille.
  Je n'ai pas regardé les images à 200 %, ni les autres écrans à 461 × 1024.
- **Code.** Les deux shaders, `ProductionDeLaCarte.cs`, `PolicesDInterface.cs`, `ApercuDeLaCouleur.cs`,
  `PastilleDeCouleur.cs`, toutes les feuilles USS utiles, les ADR `client-02`, `-07`, `-08`, `-10`, l'essai 3 sur téléphone.
- **Scripts des auteurs.** Ceux qui peignent les six cartes : c'est là que se voient les retouches.
- **Doc 6000.3.** Liste des propriétés USS, Painter2D, masques, filtres, effets de texte, balises de texte, stencil.
- **Rien n'a été essayé dans Unity.** Les coûts sont des estimations, à un quart près au mieux.

### Ce que dit la doc 6000.3

| Effet | Dans Unity 6.3 | Remarque |
|---|---|---|
| Ombre, dégradé, `clip-path`, `mask` | **Absents d'USS** | Aucune ligne dans la liste des 99 propriétés |
| Forme non rectangulaire | Painter2D : remplir, tracer, pointillé, texture, dégradé, découpe | Déjà employé par `ApercuDeLaCouleur.cs` |
| Bords peints, coins coupés | Neuf tranches (`-unity-slice-*`, étirées ou répétées) | Teintables en USS |
| Texture répétée | `background-repeat` | La teinte se règle à part |
| Découpe par une forme | `overflow: hidden` avec une image vectorielle | Rectangle gratuit ; forme libre plus chère, sept niveaux au plus |
| Flou, teinte | `filter`, neuf en 6.3 | Dessine l'élément dans une image à part : à éviter sur la carte. Aucune direction n'en a besoin |
| Matériau à soi sur un élément | `-unity-material` | Documenté par Shader Graph, que l'ADR `client-02` écarte. Aucune direction n'en a besoin |
| Contour de texte | `-unity-text-outline` | **Limité par la marge du FontAsset** |
| Numéroter les surfaces (*stencil*) | Oui, 16 valeurs libres dans l'URP | Le plan de « f » tient dedans |

## Les mensonges communs aux six maquettes

1. **Le crénage** (le rapprochement de certaines paires de lettres). Le navigateur le fait. Nos FontAssets l'ont
   perdu volontairement : ses 9 742 paires les porteraient à 5 Mio (`PolicesDInterface.cs`). À 14 dp on ne le voit
   pas ; sur un titre de 50 à 130 dp, si. Il faut une police de titre à part, avec peu de lettres et leurs paires.
2. **L'interligne.** Un seul par graisse. Un titre serré demande une balise `<line-height>` ou un FontAsset de plus.
3. **Les traits de la carte sont calculés deux fois plus fin, puis réduits** (e, f). Dans l'app, le lissage des bords
   ne touche pas un trait dessiné par le shader : il faut l'adoucir à la main. Faisable, à ne pas oublier.
4. **Une image fixe ne scintille pas.** Hachures, lignes d'eau, points et poils de pinceau bougeront avec la carte.
5. **Un seul zoom.** De loin, une tuile fait 3 dp : aucun de ces bords ne tient. Personne n'a dessiné ce cas.
6. **À 461 × 1024, la carte est agrandie** ; l'app montrera plus de ville, pas une ville plus grosse.

### Le bord net sur les toits : pas un mensonge, un choix à faire

a, c, e et f lisent la couleur au point du **sol** que vise le pixel. Le bord reste droit par-dessus les immeubles.
b et d lisent la couleur à la hauteur du **toit** : le bord se casse à chaque immeuble. C'est ce que prévoit #215.

La première façon se code aussi bien. Son défaut n'apparaît sur aucune image fixe : **quand la carte tourne, la
limite glisse sur les toits.** Au centre de l'écran, un toit de 15 m décale le bord de 8,7 m, donc de 17 m après un
demi-tour, pour une tuile de 130 m (calculé). À voir en mouvement avant de choisir.

### La recette de carte des auteurs est plus chère que nécessaire

a, b, c et d proposent de retrouver la tuile par un calcul d'arrondi dans le shader. Cela suppose une grille parfaitement
régulière, ce que H3 n'est pas : le bord dessiné s'écarterait des vraies tuiles. #215 a déjà mieux : un maillage au
contour exact. Il suffit d'y ajouter, par tuile, **six oui ou non** : « ce côté est-il une frontière ? ». On en tire
tous les traits des six directions, y compris les filets de « a », sans ses sept lectures par pixel.

## Une ville nettoyée : qui a retouché quoi

C'est le mensonge le plus lourd, parce que le calme de l'image en dépend.

| | Ce que le script fait à la ville | Ce qu'il faudrait dans l'app |
|---|---|---|
| **b** | Rien. Dans un territoire, sol et rue ont la même teinte : le boulevard paraît d'un seul tenant | Une ligne de shader |
| **c** | Rien | Rien |
| **d** | Un parc placé à la main ; les zones cachées par l'interface recopiées en miroir | Une couche « parc » |
| **a** | Boulevards fondus ; petits volumes des toits à moitié effacés | Une largeur par classe de voie, un seuil de taille : 0,5 bloc |
| **f** | Boulevards fondus, cours et édicules retirés, rues prolongées et passage effacé à la main, jardin supposé | Refaire les maillages : 1,5 à 2,5 blocs, sans certitude |
| **e** | **Toute la ville redessinée** : îlots pleins, contours ramenés à des segments, petites voies supprimées | Écrire un généralisateur de carte : 2,5 à 4 blocs, à faire tourner sur le téléphone à chaque tuile |

Le `RoadStyle` du SDK accepte des filtres et une largeur par style (`ProductionDeLaCarte.cs`) : la partie de « a » est à
portée. Fondre les immeubles d'un pâté, non : le SDK les livre un par un.

## Le coût

En blocs **de plus** que les issues ouvertes, dont les neuf qui touchent ces écrans en comptent déjà environ 17. Chaque total
comprend environ deux blocs incompressibles : reprendre les écrans déjà livrés, et ranger la place en plus d'un grand téléphone.

| | Interface | Carte | **App** | **Site** | Ce qui pèse |
|---|---|---|---|---|---|
| **b** | 3 | 1 | **≈ 4** | 0,5 | Un seul composant de masse, réemployé partout |
| **a** | 3 | 1,5 | **≈ 4,5** | 0,5 | Deux images teintées, des bordures ordinaires |
| **e** | 3,5 | 1,5, puis 2,5 à 4 pour la ville | **≈ 5**, ou 8 à 9 | 0,8 | La ville |
| **c** | 5,5 | 1,3 | **≈ 7** | 0,8 | Bouton, champ, code, curseur, onglets, liste, pion, icônes : tout |
| **d** | 5 | 1,5 | **≈ 6,5** | 1 | Feuille qui dépasse, onglets en deux couches, mini-maquette |
| **f** | 3,5 | 1,8, puis 1,5 à 2,5 pour la ville | **≈ 5,5**, ou 7 à 8 | 0,6 | Texte sans boîte, trames, ville |

**Le site.** Tout le CSS des maquettes est réel, donc rien n'y ment. Mais les trois quarts d'un petit chantier sont
communs : autoriser les polices du site, sortir images et styles des pages, et ajuster le test de la règle.
« d » dessine sa colline par script : sur la page CGU, ce script est bloqué. Un dessin fixe règle le cas.

## Le risque sur un téléphone moyen

Mesures de l'essai 3, sur un Nothing Phone (1) : la vue de jeu prend 23 ms par image, pour un plafond de 33. Il reste
**environ 10 ms**. Au repos, l'app dessine une image par seconde ; le rendu continu consomme 65 % de plus.

- **Au repos, aucune direction ne coûte.** Aucune ne demande d'animation permanente. Le point à garder écrit.
- **En mouvement**, les traits sont peu de chose. Ce qui pèse : redessiner tout l'écran une fois de plus.
- **c peut faire gagner** : ses deux bandes sont opaques et cachent 24 % de l'écran. Si la caméra ne dessine que le reste, on
  économise d'autant. Même remarque pour la bande du bas de a, b et e, en plus petit.
- **d** pose un grain sur tout l'écran, par-dessus la carte, et ajoute une couche de parcs et une berge.
- **e** ajoute une texture de poils et des hachures ; ses îlots pleins allégeraient la ville, une fois calculés.
- **f** repasse les tuiles une fois par type de surface, et ses motifs fins sont ceux qui scintillent le plus.

## Direction par direction

### b — Emprise · 8,3

| Effet | Moyen | Avis |
|---|---|---|
| Masses, bord en dents, tuile libre | Painter2D | **Sûr.** Une vingtaine d'hexagones ; se recalcule à chaque taille d'écran |
| Boutons, champs, angles droits | USS seul | Sûr |
| Pastilles, pouce du curseur | Painter2D ou image vectorielle teintée | Sûr |
| Titres en Manrope de 46 à 68 dp | FontAsset | Le `.ttf` manque sur le poste. À cette taille, prévoir un FontAsset plus fin : le nôtre part de lettres de 64 points |
| Prise des tuiles | Painter2D redessiné moins d'une seconde | À mesurer |
| Rue teintée, bandes, anneau | Shader de carte | Sûr |
| Grille des tuiles libres | Shader et voisines H3 | Dessinée sur **tout** l'écran : la limiter à une couronne |

**Ce qui ment.** Presque rien. Le bord de sa carte est cassé par les immeubles : c'est ce que rendra vraiment #215.
**À voir.** Le bandeau dans les dix couleurs : le texte passe du clair au foncé selon la couleur.
**Contrat.** Logo Mapbox à peine visible en clair.
**Issues.** Simplifie #194 et #191 (une seule sorte de panneau). #214 est à revoir : la contrainte des deux puces qui
s'empilent disparaît, remplacée par le bandeau. #191 parle de modale : à corriger.

### a — Relevé, la carte dépliée · 7,5

| Effet | Moyen | Avis |
|---|---|---|
| Couverture et relief | Deux images en transparence, teintées | **Sûr.** `Pseudo.uss` fait déjà exactement cela |
| Cadre et onglets du Jeu | USS seul (bordures) | Sûr, au pixel de jonction près |
| Espace vide autour du nom | Contour de texte | Tout juste : 5 dp pour 54, notre marge s'arrête à 9 % |
| Espace vide autour du code | Contour de texte | **Non, en l'état** : 14 dp pour 56, soit 25 %. Une police du code à marge large, ou une plaque |
| Barre d'échelle, hexagones, tireté | Painter2D (pointillé natif) | Sûr |
| Filets en rivage | Shader de carte | Sûr, avec les six oui ou non par tuile |
| Aperçu de la couleur | Deux images fixes et un masque teinté | Sûr |

**Ce qui ment.** Les boulevards d'un seul tenant et les toits lisses. L'anneau de copies d'ombre qui fait la réserve
des mots : Unity n'accepte qu'une ombre par texte. Et la carte recentrée au-dessus de la feuille : la caméra ne sait
pas encore viser plus haut que le centre (petit ajout à #213).
**Issues.** #213 presque intacte ; #194 garde sa barre d'onglets et sa poignée ; #230 simplifiée (le « +100 » a sa place) ;
#214 à revoir ; #215 à compléter.

### e — Balisage · 6,0

| Effet | Moyen | Avis |
|---|---|---|
| Barres peintes, coups de pinceau | Neuf tranches, teintées | **Sûr.** Quelques Ko chacune |
| Poils sur la bande verte | Image répétée, en transparence | Sûr |
| Panneaux à pointe | Painter2D | Sûr ; la zone de toucher reste un rectangle |
| Barre qui se peint | Largeur d'un conteneur qui coupe | Correct ; mieux vaut faire glisser qu'élargir |
| Polices | Roboto et Roboto Mono déjà là | **Aucune à ajouter** |
| Double trait, branches, hachures, poils au sol | Shader de carte et une texture | Faisable, à voir bouger |
| Ville simplifiée | **Ni shader ni SDK** | Un programme de généralisation à écrire |

**Ce qui ment.** La ville, entièrement. Avec la vraie, on aura la peinture de « e » sur le fouillis de « c » : la direction
tient, moins calme. À redessiner ainsi avant de la choisir.
**Contrat.** Une tuile de Chloé est hachurée « en délai de reprise », ce que le scénario ne dit pas.
**Issues.** #213 : le bouton touche le bord droit, là où Android prend le geste « retour ». #194 et #191 : simples.
#215 gagne les hachures dont #231 aura besoin.

### c — Plateau · 5,3

| Effet | Moyen | Avis |
|---|---|---|
| Pavage | Painter2D ou maillage | **Sûr**, une centaine de tuiles |
| Boutons et champs en pointe | Painter2D pour chacun, avec tous ses états | Sûr, mais `Bouton` et `ChampDeSaisie` perdent leurs bordures |
| Six tuiles du code | Un champ caché et six étiquettes | Curseur, collage et lecteur d'écran à refaire |
| Curseur en huit tuiles, onglets, chaîne de joueurs | Painter2D | Sûr, trois composants neufs |
| Grain de toile | Image répétée | Sûr |
| Chakra Petch | FontAsset | Fichier présent sur le poste ; **chiffres de largeur inégale**, les scores alignés à droite bougent |
| Pion à pans | Maillage neuf | #214 en produit déjà un par script : pas plus cher |
| Film et joints sur deux couronnes | Shader et voisines H3 | Sûr |

**Ce qui ment.** Peu : c'est, avec « b », la maquette la plus honnête. Seul le bord net sur les toits est à choisir.
**Contrat.** « hex » et « pts » répétés à chaque ligne du classement ; l'accroche ajoutée en tête du site.
**Issues.** #214 : l'écran Jeu change de structure, et le joueur n'est plus au centre de l'écran. #213 : « Recentrer »
quitte la carte ; sa règle de remontée à 200 % tombe. #194 : tout est à dessiner. #230 : simplifiée pour le « +100 ».

### d — Maquette · 4,8

| Effet | Moyen | Avis |
|---|---|---|
| Couches découpées et leur tranche | Painter2D, deux polygones décalés | **Sûr** |
| Grain | Image répétée par-dessus les fonds | Sûr ; à éviter sur la carte en mouvement |
| Tranche des boutons et des champs | USS seul (une bordure) | Sûr, presque gratuit |
| Mini-maquette de sept tuiles | Painter2D, ou une seconde caméra | Faisable, un dessin à elle seule |
| Feuille qui dépasse au repos | Deux positions pour une feuille | **Neuf.** `FeuilleModale` ne connaît qu'ouverte ou fermée |
| Onglets en deux couches qui passent l'une devant l'autre | Painter2D et ordre d'affichage | Faisable, moins évident au lecteur d'écran |
| Lato, trois graisses | FontAsset | 3,3 Mo de plus dans le dépôt (1,1 Mo pièce, mesuré sur Roboto) |
| Parc, berge, joints jusqu'à la septième couronne | Couche de plus, eau dessinée deux fois, H3 | Faisable, le plus de morceaux des six |

**Ce qui ment.** Le parc, posé à la main. Les lettres liées de Lato (« ti » dans « confidentialité ») : nos FontAssets ne les ont pas.
**Contrat.** Logo Mapbox à peine visible en clair. **À 360 × 800 en clair, les deux liens de la Connexion tombent dans la zone des gestes** et la barre du
système a disparu. Refait à neuf : même résultat. En sombre, tout va bien.
**Issues.** #194 est la plus compliquée des six : la feuille vit en permanence sur l'écran Jeu, donc #213 (gestes),
#214 et l'attribution changent aussi. #215 : le plus de surfaces à régler.

### f — Tirage · 4,1

| Effet | Moyen | Avis |
|---|---|---|
| Texte sur la carte, sans boîte | Contour de texte, deux étiquettes superposées | **À essayer d'abord.** 2 dp autour d'un texte de 12 à 20 dp : 10 à 17 %, au-delà de notre marge de 9 % |
| Anneaux en trame | Une image par écran, ou 3 000 à 3 900 points tracés | Une image se brouille si on l'agrandit ; le tracé est lourd |
| Voile tramé | Image répétée | Sûr |
| Boutons en hexagone, tuiles | Painter2D | Sûr |
| Code géant | Taille automatique du texte (neuve en 6.3) et un FontAsset à part | Faisable ; les lettres du nôtre s'arrondiraient à cette taille |
| Bloc noir, filets, listes | USS seul | Sûr et peu coûteux |
| Encre par surface | *Stencil*, une passe par surface | Bien pensé, et dans les limites de l'URP. Toit et murs sont un seul maillage : il faudra le dessiner deux fois |
| Eau en lignes, jardin en points | Shader de carte | Faisable ; scintille en mouvement |

**Ce qui ment.** Le halo : dans le navigateur il est tout entier dehors, dans Unity il mord sur la lettre (l'auteur le
dit). La ville nettoyée. La trame, qui ne bouge jamais sur la planche.
**Issues.** #214 : le score sans puce demande de prouver qu'il se lit sur les dix couleurs. #213 et #230 : simples. #215 : la
plus réécrite des six, parce que l'ordre de dessin change.

## Les notes

Chaque critère sur 10, 10 étant le meilleur (le moins cher, le moins risqué, le plus réemployé).

| | a | b | c | d | e | f |
|---|---|---|---|---|---|---|
| Faisabilité | 8 | 9 | 7,5 | 6,5 | 5,5 | 4,5 |
| Coût, app | 7,5 | 8,5 | 3 | 3,5 | 6 | 4,5 |
| Coût, site | 8,5 | 8,5 | 6,5 | 5 | 6,5 | 7,5 |
| Risque de performance | 7,5 | 8,5 | 8 | 5,5 | 6,5 | 4 |
| Réemploi de l'existant | 8,5 | 7 | 3,5 | 4,5 | 7 | 4,5 |
| Issues ouvertes | 7 | 7,5 | 4,5 | 3,5 | 5,5 | 3,5 |
| **Note** | **7,5** | **8,3** | **5,3** | **4,8** | **6,0** | **4,1** |

La note n'est pas la moyenne : la faisabilité et le coût de l'app comptent plus que le reste. « e » est notée sans sa ville
simplifiée ; avec elle, elle tombe à 4,5.

## À mélanger

1. **Le sol et la rue de la même teinte, de « b », dans toutes les autres.** C'est ce qui calme les boulevards sans toucher
   aux maillages. « a » et « f » peuvent alors renoncer à leur ville retouchée.
2. **Les six oui ou non par tuile** pour dessiner les filets de « a », le double trait de « e » ou la bande de « b ».
3. **Le point au centre de la tuile à prendre, de « f »**, à la place d'une grille : le moins cher des six signes.
4. **Les hachures du délai de reprise, de « e »**, partout : #231 en aura besoin et aucune autre ne les a dessinées.
5. **Le cadre de « c »**, si l'on veut gagner du temps de calcul : la seule idée qui rend de la performance.
6. **La tranche de « d »** (une bordure plus foncée d'un seul côté) : du relief en une ligne d'USS.
7. **Les barres peintes de « e »** : du caractère pour quelques Ko, sans police à ajouter.

## Avant de choisir : quatre essais courts

1. **La carte en mouvement**, bord au sol contre bord au toit, sur le téléphone. Il tranche pour a, c, e et f.
2. **Le texte à contour sur la carte**, dehors. Il décide de « f ».
3. **La vraie ville sous « a » et « e »**, sans retouche : refaire leur image avec les surfaces brutes de la capture.
4. **Un titre de 60 dp** dans un FontAsset à soi, avec et sans crénage.

## Face à l'app d'aujourd'hui

- **Aujourd'hui gagne sur le coût** : zéro bloc, des composants testés, un champ standard, un bouton que TalkBack lit.
- **Aujourd'hui perd sur la carte, quoi qu'on choisisse.** Telle qu'elle est écrite, #215 donnera des territoires hachés par
  les rues. Teinter la rue est le premier geste des six, et le moins cher : moins d'un demi-bloc.
- **Les corrections rapides** du diagnostic (§5) ne dépendent d'aucune direction et peuvent partir avant.

## Hypothèses et limites

- J'ai compté un coût sans relecture ni arrêts visuels.
- La réserve « H3 n'est pas une grille régulière » est un raisonnement, pas une mesure.
- Non trouvé dans la doc : une limite de sommets pour Painter2D, et si un shader écrit à la main est admis comme matériau
  d'interface.
- Les performances sont déduites de l'essai 3. Aucun des effets n'a tourné sur un téléphone.
