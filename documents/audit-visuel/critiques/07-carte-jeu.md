# 07 — La carte et l'écran Jeu

Images regardées : les dix captures `jeu-*` du téléphone, les deux recompositions de la spec (`outils/kit/carte-spec-*.png`), les planches de jeu des maquettes (nominal, sans delta ni recentrer, sombre, délai de reprise, feuille Joueurs, les SVG de carte, le marqueur). Mesures faites sur les pixels et avec `outils/carte.py`, sans rien écrire d'autre dans le dépôt.

Deux mots de métier reviennent partout ici :

- **Rapport de contraste** : l'écart de clarté entre deux couleurs. 1 pour 1, elles sont pareilles ; 3 pour 1 est le minimum admis pour une forme utile ; 21 pour 1 est le noir sur blanc.
- **ΔE** : l'écart de couleur perçu, teinte comprise. La spec demande au moins 15 entre une couleur du fond et une couleur de joueur.

## Verdict

Sur le téléphone, l'écran Jeu ressemble à une maquette d'architecte en carton : toute la carte tient dans un rapport de contraste de 1,47 pour 1, et la seule chose qui ressorte est le réseau des rues.
Le défaut ne partira pas tout seul quand les tuiles seront codées. Dans le rendu que la spec demande, les rues opaques coupent un territoire de 8 tuiles en 35 morceaux : on voit des pâtés de maisons peints, pas des hexagones.
Le jeu lui-même n'est pas dessiné : une tuile libre n'a aucun bord, donc rien ne dit où est la prochaine prise ni combien il reste à marcher.
La cause principale est dans les règles, pas dans le code. La spec a vérifié l'écart du fond avec les dix couleurs des joueurs, jamais l'écart des surfaces entre elles ; et elle a été jugée sur une maquette vue du dessus, presque sans rues ni bâtiments, qui ne ressemble pas à la vraie carte.
Le socle est bon : le relief, la caméra et la force des couleurs suffisent, une fois l'ordre des priorités remis à l'endroit. En sombre, c'est déjà presque un jeu.

## Forces, à garder

- **Le relief de la ville.** Bâti en volume, plafonné, sans étiquette : au téléphone, le quartier se reconnaît à sa forme seule (`captures/telephone/jeu-carte-loin-sombre.png`, le bâtiment en anneau vers x = 390, y = 410). C'est une vraie matière, rare dans ce genre de jeu.
- **La caméra.** L'angle de 60 degrés sans horizon donne une vue de plateau de jeu, stable, sans distorsion gênante.
- **Les dix couleurs en mode sombre.** Sur `outils/kit/carte-spec-sombre.png`, les territoires s'allument et les rues foncées passent derrière eux. C'est la meilleure image du projet.
- **La silhouette en dents des territoires, sur la maquette.** Quand le bord en zigzag se voit (`captures/maquettes/jeu-etat-nominal-clair.png`, masse bleue), on comprend « hexagones » en une seconde, sans grille.
- **Peu de choses posées sur la carte.** Deux puces, une pile, deux boutons : la carte garde la vedette. Le principe est juste.
- **La tuile en pointillé de la planche « délai de reprise ».** C'est la seule tuile de tout le projet qui dise quelque chose au joueur (`captures/maquettes/jeu-tuile-adverse-en-delai-de-reprise-clair.png`, x 438 à 597, y 757 à 920). La spec §3.3 ne liste plus cet état ; l'idée mérite de survivre.

## Constats

### 07-1 — Les rues découpent le territoire : on voit des pâtés de maisons, pas des hexagones

- **Image** : `outils/kit/carte-spec-clair.png`, aussi `outils/kit/carte-spec-sombre.png`
- **Zone** : tout le territoire bleu, x 0 à 1080, y 450 à 1890 ; le pire est au centre, x 300 à 785, y 996 à 1424, la tuile même du joueur.
- **Mesure** : 8 tuiles bleues, d'un seul tenant, apparaissent en **35 morceaux** de plus de 1 000 pixels ; les 6 magenta en 22 ; les 5 ocre en 13. La tuile du joueur est couverte à 46 % par des rues. Le bleu touche une rue sur 24 121 pixels et un autre territoire sur 3 486, soit sept fois plus. 37 % du bord des territoires est caché par une rue ou un mur. Le blanc sur le bleu fait 4,49 pour 1, le bleu sur le sol 3,63 : la coupure est plus forte que la limite du territoire.
- **Cause** : `02-specification-ux.md` §3.2 (routes « au-dessus des hexagones », en `#FFFFFF`) et cadrage §7.2 (« les routes passent par-dessus à 100 % d'opacité ») ; §3.3 pour le contour de 1 dp à 25 %, trop faible pour compenser.
- **Effet ressenti** : l'œil suit les rues et lit « un quartier peint en bleu ». L'hexagone, qui est la règle du jeu et le signe de la marque, a disparu de l'écran.
- **Gravité** : 4
- **Piste** : dans un territoire, donner à la rue la couleur du joueur éclaircie (en clair) ou assombrie (en sombre), au lieu du blanc ou du gris, et porter la limite entre deux joueurs à 2 ou 3 dp bien foncés, tracée par-dessus les rues. Pas besoin de transparence : la texture que lira le shader du bâti (#215, décision 7) peut aussi servir aux rues. Essayé avec `outils/carte.py` (rue mêlée à 65 % de la couleur du joueur) : les 35 morceaux redeviennent un seul et l'hexagone isolé se lit d'un coup, dans les deux modes. La décision 1 de #215 (« l'aspect est confirmé ») serait à revoir sur cette comparaison.

### 07-2 — La tuile d'à côté n'existe pas à l'écran

- **Image** : `captures/telephone/jeu-repos-clair.png`, `captures/maquettes/jeu-etat-nominal-sans-delta-ni-recentrer-clair.png`, `outils/kit/carte-spec-clair.png`
- **Zone** : tout ce qui n'est pas colorié. Sur la maquette, le vide autour de la masse bleue, x 0 à 720, y 400 à 540 et y 1060 à 1220. Sur la recomposition, la zone libre en bas à gauche, x 0 à 440, y 1800 à 2300.
- **Mesure** : la vue de départ (zoom 16) montre 28 tuiles occupant chacune plus de 1 % de l'écran. Dans une partie neuve, une seule est colorée : **27 tuiles à prendre, zéro trait pour les voir**. Une tuile fait 45 % de la largeur de l'écran ; le joueur ne peut pas deviner où passe son bord.
- **Cause** : §3.3, « États de la couche » : « la couche n'a aucune cellule, et la carte est simplement celle du monde […] le vide est l'état de départ normal et il est explicite par lui-même ». Il ne l'est pas.
- **Effet ressenti** : aucune envie immédiate. On ne voit ni le but, ni la distance, ni le « plus que vingt mètres ». L'écran d'une partie neuve est un plan de ville avec une tache.
- **Gravité** : 4
- **Piste** : dessiner les tuiles libres autour du joueur, sur une ou deux couronnes, d'un trait discret qui s'efface avec la distance, et marquer davantage la tuile sous ses pieds. Le trait doit passer au-dessus des rues : à 16 % d'encre et sous les rues, mon essai se perdait. C'est du dessin, pas une fonction nouvelle.

### 07-3 — Le fond est d'une seule valeur : sol, toits et eau se confondent

- **Image** : `captures/telephone/jeu-repos-clair.png`, `captures/telephone/jeu-carte-loin-sombre.png`
- **Zone** : tout l'écran ; en clair, l'eau en haut à droite, x 595 à 1050, y 200 à 700 ; les toits partout.
- **Mesure** : les dix écarts entre surfaces sont dans le tableau 1. En clair, toit contre eau 1,01 pour 1, sol contre toit 1,07, sol contre eau 1,06 ; le plus fort des dix, mur contre route, 1,47. En sombre, sol contre eau 1,07, sol contre toit 1,12, le plus fort 1,73. Sur l'écran, du point le plus foncé au plus clair : 1,47 en clair, 1,62 en sombre. Les toits seuls couvrent 49 % de l'écran.
- **Cause** : table des couleurs du §3.2. La contrainte écrite (« aucune couleur du fond à moins de ΔE 15 d'une couleur joueur ») ne regarde que les joueurs ; aucune règle ne demande que le sol, le toit et l'eau se distinguent entre eux. `03-identite-visuelle.md` §0.2 (« Décor — contraste doux ») a été appliqué à toute la carte.
- **Effet ressenti** : fade, crayeux, inachevé en clair ; bouché en sombre. Dehors, au soleil, le bâti disparaîtra (hypothèse : aucune capture au soleil n'existe).
- **Gravité** : 4
- **Piste** : ajouter la règle manquante — un écart minimal entre surfaces voisines — et étaler les valeurs. La place existe surtout sur les murs, qui touchent toujours leur toit : la spec les dispense déjà du ΔE 15 quand ils sont colorés, la même dispense vaut quand ils sont libres. Mur nettement plus foncé, eau un peu plus foncée et plus bleue, rue moins blanche.

### 07-4 — La maquette montre une carte qui n'existe pas

- **Image** : `captures/maquettes/svg-carte-jeu-clair.png`, comparée à `captures/telephone/jeu-repos-clair.png`
- **Zone** : les deux images entières.
- **Mesure** : rues 4 % de l'image sur la maquette, 24 % au téléphone. Toits 2 % contre 49 %. Murs 0 % contre 10 %. Une tuile fait 22 % de la largeur sur la maquette, 45 % au téléphone. La maquette est vue du dessus, l'app à 60 degrés.
- **Cause** : `documents/maquettes/claude-design-v2/carte-jeu.svg` : quatre rues, cinq pavés, aucune perspective. Les choix « opaque », « contour de 1 dp » et « aucune grille » y fonctionnent parce qu'elle est vide.
- **Effet ressenti** : c'est sans doute une part de la déception. On a aimé une image calme avec de belles taches découpées, et l'app rend une ville dense où ces taches n'ont plus de bord.
- **Gravité** : 3
- **Piste** : ne plus juger la carte que sur la vraie capture du téléphone, au moins en trois lieux (centre dense, banlieue, campagne), et refaire les planches de jeu dessus.

### 07-5 — Toutes les voies ont la même largeur, et le blanc le plus pur est pour elles

- **Image** : `captures/telephone/jeu-repos-clair.png`
- **Zone** : la place, x 380 à 680, y 1100 à 1300 ; plus largement y 900 à 1500.
- **Mesure** : 70 % du carré central de 300 × 200 pixels est blanc, 34 % de la bande y 900 à 1500, 24 % de l'écran. Ailleurs, dans un quartier plus lâche, 16 à 19 %. La rue est la couleur la plus claire de la palette et le blanc pur n'est employé nulle part ailleurs sur la carte.
- **Cause** : `client/Assets/Arpendo/Carte/ProductionDeLaCarte.cs:98-112` (« une seule largeur pour toutes les routes », `Width = 3.6f`, un style « Toutes » sans filtre) ; §3.2, `#FFFFFF`. Trottoirs, contre-allées et voies parallèles se collent en flaque.
- **Effet ressenti** : une tache blanche brûlée au centre exact de l'écran, là où est le joueur. Aucune hiérarchie entre un boulevard et une allée : on ne sait pas où l'on est.
- **Gravité** : 3
- **Piste** : trois largeurs (grande voie, rue, chemin), les voies de service et les trottoirs affinés ou retirés, et un blanc cassé plus proche du sol. À noter : la place de la République, vue de départ provisoire, est un cas extrême.

### 07-6 — Le marqueur est conçu pour une tuile bleue, or on marche sur une rue blanche

- **Image** : `captures/maquettes/jeu-etat-nominal-clair.png`, `captures/maquettes/marqueur-carte-sur-fond-clair.png`, `outils/kit/carte-spec-clair.png`
- **Zone** : maquette, x 335 à 385, y 745 à 850 ; sur la vraie carte, le point central (540, 1200), au milieu des rues.
- **Mesure** : la coque crème `#FDFBF6` sur une rue blanche fait **1,03 pour 1** : seul le liseré reste. À l'échelle du téléphone, 24 × 40 dp font 56 × 94 pixels : 0,2 % de l'écran, 12 % de la largeur d'une tuile.
- **Cause** : §3.4.1, « le joueur se tient presque toujours sur sa propre tuile, donc sur sa propre couleur ». Vrai de la tuile, faux du sol : on marche dans une rue, dessinée par-dessus la tuile. La taille vient de la même section et de #214, décision 2.
- **Effet ressenti** : on se cherche. Mon jugement : la capsule moitié blanche moitié bleue se lit comme une gélule, et comme elle est immobile au repos, « la seule chose vivante » de la carte ne vit pas.
- **Gravité** : 3
- **Piste** : l'agrandir (autour de 40 × 68 dp), et surtout lui donner un socle : un disque ou un hexagone de sa couleur, cerné de sombre, posé sur la rue. Le contraste ne dépend plus alors de ce qui passe dessous. Autre piste, si 07-1 est suivi : la rue teintée règle déjà la moitié du problème.

### 07-7 — Sur une tuile prise, la ville s'efface : toit et sol ont la même couleur

- **Image** : `outils/kit/carte-spec-clair.png`
- **Zone** : le grand îlot bleu, x 120 à 540, y 1200 à 1700, et l'îlot magenta, x 750 à 1080, y 1700 à 2300.
- **Mesure** : toit contre sol, **1,00 pour 1**, couleur identique au pixel près. Les toits font 49 % du territoire bleu, les murs 9 % : il ne reste de la ville que ces miettes de mur.
- **Cause** : §3.2 : « un toit prend exactement la couleur du joueur » et « les hexagones au sol » la prennent aussi. Rien ne sépare les deux.
- **Effet ressenti** : un grand aplat griffé de petits traits foncés, comme des rayures. Prendre une tuile appauvrit l'image au lieu de l'enrichir : le relief, première force de la carte, disparaît là où l'on joue.
- **Gravité** : 3
- **Piste** : garder la couleur exacte sur les toits, et décaler le sol de la tuile d'un cran (un peu plus foncé, ou un peu plus clair). Essayé avec un sol à 82 % de couleur : les cours et les volumes réapparaissent, la teinte reste celle du joueur.

### 07-8 — Dès qu'on recule, le jeu disparaît : les territoires des amis ne se voient jamais ensemble

- **Image** : `captures/maquettes/jeu-etat-nominal-clair.png` (aucune capture de carte dézoomée n'existe : celles nommées « loin » sont déplacées, pas dézoomées)
- **Zone** : les trois territoires adverses collés aux bords, x 0 à 148, y 92 à 394 ; x 606 à 720, y 206 à 440 ; x 550 à 720, y 1240 à 1505.
- **Mesure** : calcul du tableau 4. La vue de départ montre **318 m** de large. Une tuile fait 3 dp au zoom 10, moins de 1 dp au zoom 8, 0,2 dp au zoom 6. Un territoire compact de 124 tuiles, le score de la maquette, fait 2 dp au zoom 6 : un grain de poussière. Le zoom va pourtant de 6 à 18 ; à 18, une seule tuile dépasse la largeur de l'écran.
- **Cause** : §3.3, « toutes les tuiles […] à tous les zooms, sans agrégation », et cadrage §7.1. Le contour doit même s'estomper avec la distance. Le même cadrage, §2, dit que le jeu vise « des joueurs à distance, qui ne se croisent pas souvent ».
- **Effet ressenti** : la maquette promet des rivaux à portée de vue ; dans la partie réelle, chacun est seul sur son écran. L'image qui raconterait la partie — nos quatre taches sur la région — n'existe à aucun zoom.
- **Gravité** : 3
- **Piste** : une taille minimale à l'écran. Sous un certain zoom, un territoire devient un hexagone plein à la couleur du joueur, jamais plus petit que 10 ou 12 dp. C'est une règle de dessin, sans envoi de données en plus ; elle demande d'amender la phrase « sans agrégation ».

### 07-9 — Mon territoire et ceux des autres ont exactement la même voix, et une prise ne se fête pas

- **Image** : `outils/kit/carte-spec-clair.png`, `captures/maquettes/jeu-etat-nominal-clair.png`
- **Zone** : le magenta en bas à droite, x 435 à 1080, y 1270 à 2400, contre le bleu du joueur ; sur la maquette, la pastille « ↓ 200 », x 303 à 391, y 136 à 184.
- **Mesure** : même opacité, même contour, même assombrissement des murs pour les quatre joueurs. Le magenta est la couleur la plus vive des dix (chroma — force de la couleur — 0,24 contre 0,21 pour le bleu) et l'emporte sur le joueur. Une prise, c'est 300 ms de couleur et un contour qui passe de 1 à 3 dp pendant 400 ms ; un gain et une perte de points ont la même pastille grise.
- **Cause** : §3.3 (« Les trois états visuels », aucun ne dit « à moi ») et §7.1, « hausse et baisse ont exactement le même traitement ».
- **Effet ressenti** : au premier coup d'œil, on ne sait pas qui l'on est ni où ça se joue. La limite avec un rival, l'endroit le plus tendu du jeu, est un trait de 1 dp. Et après cent mètres de marche, la récompense est la même que la punition.
- **Gravité** : 3
- **Piste** : donner au territoire du joueur un signe que les autres n'ont pas — un liseré clair à l'intérieur de sa limite, par exemple — et rendre la prise plus visible à l'instant où elle a lieu (tuile qui part plus claire puis se pose, contour franc). La règle « même durée, même place » peut rester ; le même silence, non.

### 07-10 — Un parc, une zone vide et une zone pas encore chargée ont la même couleur

- **Image** : `captures/telephone/jeu-carte-loin-clair.png`, `captures/telephone/jeu-tuiles-manquantes-clair.png`, `captures/telephone/jeu-carte-vide-clair.png`
- **Zone** : le grand aplat, x 0 à 800, y 1100 à 1750 (sans doute un parc ou un cimetière) ; puis, tuiles manquantes, tout le haut, y 0 à 768.
- **Mesure** : le sol nu couvre 64 % de l'écran sur la première image, dont un aplat d'un seul tenant de 316 000 pixels, 12 % de l'écran. Sur la deuxième, 78 %, avec une coupure droite à y = 768 où les rues finissent en moignons. Sur la troisième, le fond d'ouverture est `#F1EDE2`, pas le sol `#E9E7E1` : la carte change de couleur en arrivant.
- **Cause** : §3.2, « les parcs fondent dans le sol : leur vert heurte le vert pomme et l'émeraude », et « Chargement : […] rien à spécifier ». Or le premier argument ne tient pas à la mesure : un vert-gris clair comme `#D6DECB` est à ΔE **16,2** de la couleur de joueur la plus proche, au-dessus du plancher de 15 que la spec se fixe ; en sombre, `#1F2B1E` est à 23,9.
- **Effet ressenti** : on croit à une panne. Un jeu de marche dont les parcs sont des trous perd ses meilleurs terrains, et l'identité « carte de randonnée » perd le dehors.
- **Gravité** : 3
- **Piste** : remettre les parcs dans un vert-gris très pâle, sous le plancher de ΔE déjà écrit ; faire apparaître les zones chargées en fondu court ; ouvrir la carte sur la couleur du sol.

### 07-11 — En sombre, le bouton et la plaque ont la couleur du sol ; en clair, celle des rues

- **Image** : `captures/telephone/jeu-decentre-sombre.png`, `captures/telephone/jeu-decentre-clair.png`
- **Zone** : bouton Recentrer, x 911 à 1042, y 2044 à 2174 ; plaque Mapbox, x 38 à 797, y 2325 à 2399.
- **Mesure** : en sombre, fond du bouton `#1A1E1A` contre sol `#191D1A`, 1,01 pour 1 ; son contour `#3A403A` contre une rue `#3C403C`, 1,01 aussi : quand il touche une rue, il n'a plus de bord. En clair, fond contre rue 1,03, contre sol 1,20 ; contour contre sol 1,43. Aucune ombre n'est rendue au téléphone, alors que §7.2 donne `elev-3` au bouton.
- **Cause** : §1.5 et §3.2 : l'interface et la carte ont été tirées de la même famille de gris verts et de crèmes ; §1.3 compte sur un contour de 1 dp en `outline` pour les séparer.
- **Effet ressenti** : le bouton est un rond percé dans la carte, pas un objet posé dessus. L'icône verte se voit bien et sauve l'usage, d'où la gravité modérée.
- **Gravité** : 2
- **Piste** : en sombre, monter la surface des éléments flottants d'un ou deux crans au-dessus du sol et des rues ; en clair, un contour plus foncé que `outline`, réservé à ce qui flotte sur la carte.

### 07-12 — La pastille de variation barre le score

- **Image** : `captures/maquettes/jeu-etat-nominal-clair.png`, `captures/maquettes/jeu-mode-sombre-sombre.png`
- **Zone** : x 303 à 391, y 136 à 184, sur la puce de gauche.
- **Mesure** : la pastille fait 88 × 48 pixels et couvre la moitié basse des deux derniers zéros de « 12 400 » et le « p » de « pts », pendant 3 s à chaque variation. Le nombre mangé vaut toujours 100 fois celui de gauche : la puce de 192 dp écrit deux fois la même information.
- **Cause** : §7.1, « Le score vivant », point 3 : « une surimpression […] posée par-dessus le bloc de score ». La maquette l'aggrave (l'animation déplace la pastille vers le bas, relevé de la phase 1), mais la règle demande bien de couvrir le chiffre.
- **Effet ressenti** : on croit à un bug d'affichage, au moment précis où le joueur regarde son score.
- **Gravité** : 2
- **Piste** : poser la pastille sous la puce, dans la carte, ou lui faire prendre la place des points pendant 3 s au lieu de les barrer.

### 07-13 — L'attribution est l'objet le plus lourd de l'écran, et il est coupé au ras du bas

- **Image** : `captures/telephone/jeu-repos-clair.png`
- **Zone** : x 38 à 797, y 2325 à 2399.
- **Mesure** : 759 × 74 pixels, 70 % de la largeur, quatre fois la surface du bouton Recentrer. 38 pixels de marge à gauche, **zéro en bas** : le contour inférieur occupe les deux dernières lignes de l'écran. Logo blanc sur plaque crème : 2,6 pour 1 (relevé de la phase 1).
- **Cause** : §7.0 (« tout en bas », plaque opaque et contour) ; `client/Assets/Arpendo/Client/Interface/Attribution.uss:10-16`, `margin: 0 var(--space-4)`.
- **Effet ressenti** : aujourd'hui, le seul élément d'interface de l'écran de jeu est une mention légale en anglais, posée comme un bandeau de cookies. Avec la pile et le bouton Partie au-dessus, le bas gauche fera deux étages de plaques.
- **Gravité** : 2
- **Piste** : la garder, mais en faire un murmure : marge égale en bas, plaque moins haute et moins large, contour retiré, logo foncé en mode clair. À vérifier dans les conditions de Mapbox : certains de ses SDK rangent les liens derrière un petit « i ».

### 07-14 — Le lointain crie plus fort que le centre

- **Image** : `captures/telephone/jeu-repos-clair.png`, `captures/telephone/jeu-repos-sombre.png`
- **Zone** : la bande haute, y 0 à 460.
- **Mesure** : part de pixels posés sur un bord entre deux surfaces, par cinquième d'écran, du haut vers le bas : **17,7 %**, 13,5 %, 10,7 %, 10,4 %, 9,3 %. Le haut est deux fois plus chargé que le bas, avec les mêmes contrastes.
- **Cause** : §3.2, « sans éclairage, en couleurs globales » : chaque surface a une couleur unique quelle que soit sa distance (`Fond.shader:34-37`, `Bati.shader:38-41`).
- **Effet ressenti** : le regard part en haut, dans un fouillis de petits murs où il ne se passe rien, puis redescend chercher le joueur. La perspective est là, la profondeur non.
- **Gravité** : 2
- **Piste** : fondre le bâti et les rues vers la couleur du sol avec la distance, comme une brume. Quelques lignes dans les deux shaders, sans lumière ni ombre ; les territoires, eux, gardent leur couleur.

## Mesures

### 1. Contraste entre les cinq surfaces du fond

| Paire | Clair | Clair, ΔE | Sombre | Sombre, ΔE |
|---|---|---|---|---|
| sol / eau | 1,06 | 2,6 | 1,07 | 3,4 |
| sol / toit | 1,07 | 2,2 | 1,12 | 4,2 |
| sol / mur | 1,19 | 5,5 | 1,32 | 8,9 |
| sol / route | 1,24 | 7,3 | 1,62 | 14,1 |
| eau / toit | 1,01 | 2,3 | 1,20 | 7,3 |
| eau / mur | 1,12 | 4,5 | 1,41 | 11,9 |
| eau / route | 1,31 | 9,1 | 1,73 | 17,0 |
| toit / mur | 1,11 | 3,4 | 1,18 | 4,7 |
| toit / route | 1,32 | 9,4 | 1,44 | 9,9 |
| mur / route | 1,47 | 12,8 | 1,22 | 5,2 |

Aucune des vingt paires n'atteint 3 pour 1, ni même 2 pour 1.

### 2. Les dix couleurs contre le sol et les rues

| Joueur | Sol clair | Rue claire | Sol sombre | Rue sombre | Contour (25 %) contre sol clair |
|---|---|---|---|---|---|
| 1 rouge clair | 2,05 | 2,53 | 6,73 | 4,17 | 3,18 |
| 2 brique | 4,68 | 5,78 | 2,95 | 1,82 | 6,42 |
| 3 ocre | 2,86 | 3,54 | 4,82 | 2,98 | 4,20 |
| 4 vert pomme | 1,66 | 2,05 | 8,31 | 5,14 | **2,64** |
| 5 émeraude | 4,60 | 5,69 | 2,99 | 1,85 | 6,20 |
| 6 cyan | 1,67 | 2,07 | 8,23 | 5,10 | **2,66** |
| 7 bleu | 3,63 | 4,49 | 3,80 | 2,35 | 5,14 |
| 8 lilas | 2,15 | 2,65 | 6,42 | 3,97 | 3,30 |
| 9 prune | 5,97 | 7,38 | 2,31 | 1,43 | 7,55 |
| 10 magenta | 3,08 | 3,81 | 4,48 | 2,77 | 4,59 |

§3.1 dit que le contour règle le cas des quatre couleurs claires, sous 3 pour 1. Pour le vert pomme et le cyan, il ne suffit pas : 2,64 et 2,66. Raison de plus pour une limite plus épaisse et plus foncée (07-1). En sombre, c'est la prune et l'émeraude qui se fondent dans les rues.

### 3. Part de chaque surface à l'écran (hors plaque du bas)

| Image | Sol | Eau | Toits | Murs | Rues |
|---|---|---|---|---|---|
| Téléphone, repos, clair | 11,6 % | 1,4 % | 48,5 % | 10,2 % | 23,6 % |
| Téléphone, déplacée, clair | 11,8 % | 0,8 % | 49,8 % | 10,2 % | 22,3 % |
| Téléphone, « loin », clair | 63,9 % | 0 % | 12,8 % | 2,8 % | 16,3 % |
| Téléphone, « loin », sombre | 36,1 % | 0 % | 32,5 % | 8,5 % | 19,1 % |
| Maquette (le reste : territoires) | 62,3 % | 6,3 % | 1,7 % | 0 % | 4,0 % |

### 4. Taille d'une tuile selon le zoom, au centre de l'écran du téléphone

Calcul à partir de la tuile centrale (483 pixels au zoom 16) ; le territoire est supposé compact, en rond.

| Zoom | Largeur vue | Une tuile | Territoire de 124 tuiles |
|---|---|---|---|
| 18 | 80 m | 822 dp, 1,8 écran | hors écran |
| 16 (départ) | 318 m | 206 dp, 45 % de l'écran | hors écran |
| 14 | 1,3 km | 51 dp | 557 dp, déborde |
| 12 | 5 km | 13 dp | 139 dp |
| 10 | 20 km | 3 dp | 35 dp |
| 8 | 81 km | 0,8 dp | 9 dp |
| 6 | 325 km | 0,2 dp | 2 dp |

Les zooms où l'on voit à la fois l'hexagone et la forme de son territoire tiennent entre 12 et 14. Le départ est à 16.

### 5. Morcellement par les rues, rendu de la spec

| Territoire | Tuiles | Morceaux visibles (plus de 1 000 pixels) | Sans la coupure des rues |
|---|---|---|---|
| bleu | 8 | 35 | 1 |
| magenta | 6 | 22 | 1 |
| ocre | 5 | 13 | 1 |

## Limites

- Les tuiles, le marqueur et le header ne sont pas codés. Tout ce qui les concerne est jugé sur la recomposition de l'outil et sur les maquettes, pas sur l'app.
- La recomposition coupe toits et murs de façon approchée (12 m de haut pour tous) : les petites marches le long des limites viennent de l'outil et ne sont pas comptées.
- La vue de départ, place de la République, est provisoire et très chargée en rues. Les chiffres de 07-1 seraient meilleurs dans un quartier plus lâche.
- Les planches de jeu montrent une pile de quatre lignes ; la spec §7.2.1 n'en garde qu'une. Je ne l'ai pas comptée comme défaut.
- Rien n'a été vu en mouvement ni au soleil.
