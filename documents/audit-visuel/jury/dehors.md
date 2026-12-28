# Jury « dehors » : l'usage en marchant et au soleil

Écrit le 27 décembre 2026. Je n'ai pas lu les deux autres jurés.

## En bref

| Rang | Direction | Note | En une phrase |
|---|---|---|---|
| 1 | **a — Relevé** | **8,4** | La plus sûre partout : limites de territoire qui tiennent le mieux en marchant, aucun texte faible, 200 % propre |
| 2 | **c — Plateau** | **8,2** | Le meilleur score et la meilleure carte de nuit, au prix d'un quart de la hauteur de carte et d'un 200 % à reprendre |
| 3 | **e — Balisage** | **7,9** | Le signe « à moi » le plus reconnaissable et les plus grandes cibles, mais des chiffres un peu petits |
| 4 | f — Tirage | 6,8 | Très belle carte, mais le texte sans boîte dépend de ce qui passe dessous, et casse à 200 % |
| 5 | b — Emprise | 6,6 | Le score est gros, mais blanc sur bleu : le moins contrasté des six au soleil |
| 6 | d — Maquette | 5,7 | Limites effacées au soleil, petits chiffres, police maigre, texte Mapbox en 10 |

Aucune direction n'a de défaut qui la condamne. Les écarts viennent de l'écran Jeu et de la police à 200 %.

**Un reproche commun aux six** : le score est trop petit pour le bras tendu. Le plus gros (22 dp) fait 13 minutes d'arc
à 60 cm sur le téléphone du mainteneur ; on vise d'habitude 16 au moins (chiffre d'ergonomie cité de mémoire, non vérifié).
Il faudrait 28 dp. À 461 × 1024, aucune direction n'agrandit ces chiffres, alors que la place existe.

## Les mots employés

- **dp** : l'unité de taille d'Android ; un dp a la même taille pour l'œil sur tous les écrans.
- **Contraste** : l'écart de clarté entre deux couleurs. 1 = identiques ; 4,5 pour lire un texte ; 3 pour voir un objet.
- **Contraste au soleil** : le même, avec un voile de lumière réfléchie, (L1 + 0,3) / (L2 + 0,3). Le maximum possible tombe à 4,3 ; sous 2, un petit texte se devine.
- **Minute d'arc** : la taille d'une chose dans l'œil, selon sa distance.
- **Limite** : le trait entre mon territoire et le voisin. **Tuile libre** : une tuile sans propriétaire.
- **Deutéranopie, protanopie** : les deux daltonismes rouge-vert les plus courants.

## Comment j'ai mesuré

- **Vu** : les 24 captures de chaque direction, clair et sombre ; Connexion, Accueil et Jeu à 461 × 1024 ; cinq écrans à 200 %. Regardées en planches clair et sombre côte à côte.
- **Textes** : 1 818 morceaux de texte relevés dans les pages (écrans d'app et pages mobiles), contraste pris sur les pixels.
- **Limites** : 6 000 profils de 26 dp en travers des limites de mon territoire. Je garde le trait qui se détache des **deux** côtés.
- **Marche** : traînée verticale de 5 dp et flou de 1 dp. **Daltonisme** : matrices de Machado, à pleine force.
- **Note** : moyenne de sept critères ; le coup d'œil et le soleil comptent double.

Images dans `jury/dehors/` : `soleil-jeu`, `soleil-bas-ecran-jeu`, `soleil-accueil`, `soleil-partie`, `mouvement-jeu`, `marche-et-soleil-jeu`,
`dalton-deuteranopie`, `dalton-protanopie`, `tuiles-libres`, `police-200`.

## Les notes

| Critère (sur 10) | a | b | c | d | e | f |
|---|---|---|---|---|---|---|
| Bout de bras, coup d'œil d'une seconde (×2) | 8,5 | 6,5 | **9** | 6 | 8 | 7,5 |
| Plein soleil (×2) | **8,5** | 6 | **8,5** | 5 | 7,5 | 6 |
| Cibles et pouce, d'une main | **8,5** | 7 | **8,5** | 6,5 | **8,5** | 8 |
| Dix couleurs et daltonisme | **8,5** | 6,5 | **8,5** | 5,5 | 8 | 8 |
| Police à 200 % | **8** | 6 | 6 | 5,5 | 7,5 | 4,5 |
| Accessibilité | **8** | 6,5 | 7,5 | 5,5 | 7,5 | 6 |
| Pages web sur mobile | **9** | 8,5 | 8 | 6 | 8,5 | 7,5 |
| **Note** | **8,4** | **6,6** | **8,2** | **5,7** | **7,9** | **6,8** |

## Les mesures qui décident

### L'écran Jeu

| | a | b | c | d | e | f |
|---|---|---|---|---|---|---|
| « 124 », taille en dp | 22 | 20 | **22** | 16 | 17 | 20 |
| « 12 400 », taille en dp | 16 | 20 | **22** | 16 | 17 | 20 |
| Temps restant, taille en dp | 17 | 20 | **22** | 16 | 17 | 20 |
| Score au soleil, clair / sombre | **4,06** / 3,59 | 2,61 / 2,61 | 3,77 / 3,47 | 4,06 / 3,42 | 4,06 / 3,59 | 3,21 / 3,43 |
| Score au soleil **en marchant**, clair | **2,95** | 2,15 | 2,86 | 2,12 | 2,11 | 2,24 |
| Dernière nouvelle, pire endroit au soleil, clair | 4,06 | 4,06 | 3,77 | 3,68 | 4,06 | **1,68** |
| Limite au soleil, clair | **2,34** | 2,15 | 2,18 | 1,89 | 2,13 | 2,28 |
| Limite au soleil, sombre | 2,41 | 2,36 | **2,66** | 1,46 | 2,15 | 2,51 |
| Limite, marche et soleil, clair | **1,85** | 1,58 | 1,57 | 1,43 | 1,63 | 1,61 |
| Limite, marche et soleil, sombre | 1,74 | 1,72 | **1,78** | 1,30 | 1,58 | 1,40 |
| Pion, largeur × hauteur en dp (lu sur l'image) | 40 × 70 | 26 × 41 | **56 × 82** | 38 × 62 | 29 × 56 | 46 × 77 |
| « Partie », en dp | 88 × 72 | 109 × 56 | **94 × 108** | 109 × 52 | 121 × 64 | 92 × 106 |
| « Recentrer », en dp | 56 × 56 | 48 × 48 | 48 × 56 | 48 × 48 | 60 × 48 | **58 × 67** |

Repère : le rendu demandé par la spec d'aujourd'hui, aux mêmes endroits, donne au soleil 1,22 contre le magenta en clair, et 1,34 en
moyenne en sombre. **Les six font mieux que la spec**, mais d en sombre n'y gagne presque rien.

Dans b, la limite est coupée par les toits : un dixième de son tracé est à 1,30 ou moins au soleil, contre le magenta et l'ocre.

### Les textes et les couleurs

- **Sous 4,5** : a 0, c 0, f 0 (pris au milieu du fond) ; e 2 (« Théo » blanc sur bleu, 4,49) ; d 1 (l'heure sur la carte voilée, 3,21) ; b 16, tous sur le bandeau bleu (4,34). Pour b, c'est permis en grand et gras, pas pour l'heure en 12 dp.
- **Sous 2 au soleil** : d 20, dont 18 textes gris en sombre et l'heure posée sur la carte en clair (1,78) ; e 10, tous sur la seconde barre verte du mode sombre (1,94) ; les autres 0.
- **Les dix couleurs** sont les mêmes partout, donc le même problème partout : au soleil, six paires deviennent très proches pour un deutéranope, quatre pour un protanope (magenta et prune, brique et émeraude, brique et ocre). **Aucune direction ne le résout** : il faut un signe en plus de la couleur. Seules les limites aident, et le signe « à moi » de a et de e.
- **Ma ligne au classement** : b et f l'inversent (contraste 16 et 14 à 16, 3,6 à 4,1 au soleil). a et d la teintent à 1,1 : invisible dehors.

### Les cibles

- Toutes les commandes de l'app font 48 dp ou plus, sauf le lien « CGU » (28 à 30 de large) dans b, c, d et f, et les liens Mapbox : 15 de haut dans b, 24 dans c, 32 dans f. Dans a, d et e, ces liens ne sont pas déclarés comme des cibles.
- Pastilles de couleur : e 69 × 69 (les plus grandes), c environ 65 × 73 mais collées, f 59 × 64, a 54 × 63, b 49 × 57, d des jetons d'environ 33 de large à l'œil.

## Direction par direction

### a — Relevé (8,4)

**Ce qui marche.** La limite se lit même floue : bord foncé, trait clair, filets. La tuile à prendre est la plus claire des six (tireté bleu, fond pâli).
Rien sous le seuil de lecture. Huit durées écrites sous le curseur. Le chapeau des CGU en 20 px se lit très bien.

**Ce qui gêne.** « 12 400 » en 16 dp à côté de « 124 » en 22. « hex » et « pts » en gris 14 dp, 2,06 au soleil en sombre. Les durées en 12 dp sur
deux lignes (« 24 / h »). Ma ligne presque invisible dehors.

### c — Plateau (8,2)

**Ce qui marche.** Le meilleur coup d'œil : trois nombres en 22 dp sur un fond uni, un pion qu'on ne confond avec rien, un trait noir (blanc la
nuit) entre les joueurs, un bouton « Partie » énorme sous le pouce.

**Ce qui gêne.** La carte n'a plus que 603 dp de haut sur 800. Les tuiles libres se voient peu en clair. À 200 %, « Arpendo », l'accroche et le
code de partie **ne grandissent pas du tout**, l'engrenage touche le bord droit, et « Recentrer » part en bas à gauche, loin du pouce.

### e — Balisage (7,9)

**Ce qui marche.** Le double trait blanc : on reconnaît le sien sans se rappeler sa couleur. À 200 %, le score tient sur une ligne. Actions sur
toute la largeur, champ à 11,9, croix et barres lisibles sans couleur.

**Ce qui gêne.** Chiffres en 17 dp. Beaucoup de rues ont disparu : on se repère moins. « Quitter la partie » est dans la zone du pouce. La barre
de couleur du classement est sous le nom : on hésite à qui elle est. En sombre, la seconde barre tombe à 1,94 au soleil.

**Écart au contrat.** Une tuile magenta est hachurée (délai de reprise) : cet état n'est pas dans le scénario commun.

### f — Tirage (6,8)

**Ce qui marche.** Les limites les plus nettes à l'arrêt (4,3). Une couleur prise est hachurée dans sa couleur : la meilleure réponse des six.
Ma ligne est un bloc noir. Icônes pleines, très lisibles.

**Ce qui gêne.** Le texte sans boîte : au soleil, « la partie. » et « Improve this map » tombent à 1,68 dès que le magenta passe dessous. À 200 %,
quatre lignes de texte se posent sur l'ocre et « Recentrer » arrive au pied du pion. Un point bleu sur une tuile libre se lit « à moi ». La trame
derrière les feuilles vibre.

### b — Emprise (6,6)

**Ce qui marche.** On sait sa couleur sans chercher. Tous les nombres ont la même force. Ma ligne inversée est la plus lisible avec f. Bonnes pages
mobiles.

**Ce qui gêne.** Blanc sur bleu : 4,34, puis 2,61 au soleil. Le pion est le plus petit. La limite est en dents de scie. À 200 %, le
bandeau prend près d'un tiers de la hauteur, « pts » reste seul sur sa ligne, « ou » touche le bord de sa tuile, et les dents des feuilles passent sur l'heure.

**Écarts au contrat.** L'hexagone bleu devant le score a disparu, remplacé par le bandeau. Le logo Mapbox est presque effacé en clair.

### d — Maquette (5,7)

**Ce qui marche.** Des étiquettes opaques, une carte haute, le mot « Partie » bien visible, un 200 % correct sur l'écran Jeu.

**Ce qui gêne.** La limite la plus faible dans tous les cas (1,30 en marchant au soleil, en sombre). Tuiles libres presque invisibles. Score en
16 dp. Le chapeau des CGU en Lato Light perd un tiers de sa force (1,97 contre 2,5 à 3,1 ailleurs, léger flou et soleil). Mapbox en 10 dp. L'heure se perd sur la carte.

**Écarts au contrat.** Connexion en clair à 360 × 800 : le contenu fait 830 dp, les liens passent **sous la barre de gestes**. CGU à 200 % : le
titre est coupé au milieu d'un mot, « d'utilisatio / n ».

## À côté de l'état actuel

- **Mieux partout** : le bord du champ (5,4 à 16 contre 1,5), l'encart de fin de partie (14 à 16 dp contre 12), « Partie » avec son nom, et une limite entre joueurs qui se voit.
- **Moins bien** : a, b, c et e couvrent plus de carte (c un quart de la hauteur). b et f lisent le score moins bien que les puces opaques prévues par la spec (4,06). d écrit plus maigre et plus petit que l'app et le site d'aujourd'hui.

## Ce que je mélangerais

1. Les trois nombres en 22 dp de **c** dans l'onglet de **a** : a deviendrait la première sans discussion au coup d'œil.
2. Le double trait blanc « à moi » de **e**, avec le bord foncé de **a** : il se voit sur les dix couleurs et de nuit.
3. Les hachures de **f** pour une couleur prise, dans toutes les directions.
4. Ma ligne inversée de **b** ou de **f** dans le classement de **a**, **c** et **e**.
5. Le trait noir ou blanc de **c** entre joueurs dans **b** et **d**, tracé par-dessus les toits.
6. La tuile à prendre de **a** (fond pâli et tireté) dans **c** et **d**.

## Limites

- Le soleil est une formule, pas une mesure : v = 0,3 est l'hypothèse donnée. Rien n'a été vu sur un téléphone, dehors.
- La carte n'a qu'un lieu, dense, et un zoom. La mesure des limites compte aussi les murs voisins : elle compare les directions, elle ne vaut pas en absolu.
- Seul le joueur bleu est dessiné : les neuf autres bandeaux de b ne sont pas jugés.
- Les 200 % doublent les tailles de la page ; ce n'est pas le réglage d'Android.
- c et d dessinent leurs dix couleurs sans nommer chacune ; je l'ai noté peu sévèrement, une maquette n'est pas l'app.
- Hypothèses prises : pondération double des deux premiers critères ; distance de lecture de 60 cm.
