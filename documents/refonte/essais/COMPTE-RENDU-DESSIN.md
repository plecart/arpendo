# Essai 4 : le dessin du 28 décembre 2026 dans Unity — compte rendu

**Essai achevé le 30 décembre 2026** (issue #247), sur émulateur puis sur le Nothing Phone (1) du mainteneur.

**Verdict : le dessin tient dans Unity**, en changeant deux choses, la teinte des rues et la part d'éclaircissement.
- **La carte tient 30 images/s**, cadre et personnage compris (« Sur le téléphone »).
- Hors d'une ville dense, les rues disparaissaient dans un territoire : elles sont maintenant un peu plus claires que le sol
  (« 1. La carte »).
- Le signe, sa trame et le relief se superposent à la maquette ; le cadre et la hauteur du personnage suivent la spec là où
  elle en diffère.

Un temps ou une mémoire lus sur l'émulateur ne valent rien : ceux de ce compte rendu viennent du téléphone. Le poids ne
dépend pas de l'appareil.

## Versions et conditions

- **App d'essai** : « Essai dessin », `com.arpendo.essai.dessin`, à côté d'Arpendo. Unity 6000.3.30f1, URP
  17.3.0, IL2CPP **ARM64 seul**, build de release, OpenGL ES 3, MSAA 4x. APK de 42,1 Mo.
- **Code** : branche `essai/dessin-unity`, poussée et **jamais mergée**. L'APK du téléphone est celle du commit
  `de7a88d`, SHA-256
  `ba4979e2a53acca4f9286d9d2c1573e5a860012180bb5931b91feea69c3b063d`. #214, #215 et #250
  peuvent lire la branche ; elle se supprime à la clôture de la dernière des trois. Rien n'en entre dans l'AAB du jeu.
- **Émulateur** : `Pixel_9_Pro_XL`, Android 16 (API 36), x86_64. Il fait tourner l'APK ARM64 par traduction :
  la même APK sert aux deux. Captures à la taille du Nothing Phone
  (1) : 1080 × 2400, densité 375, soit 461 × 1024 dp. Trois builds s'y succèdent :
  `873ba51` pour le personnage et la netteté, `c287a18` pour les autres planches, où la rue est encore à la teinte du sol, `239af90` pour celles des rues.
  La deuxième corrige les traits plus fins qu'un pixel, la troisième ajoute le réglage des rues.
- **Tuiles** : 3 000 tuiles H3 réelles de résolution 10 par lieu, calculées d'avance par h3-py, plus les tuiles
  à prendre. Lieux publics : place de la République, Le Vésinet, Giverny.
- **Carte** : la vraie, celle du SDK Mapbox 3.2.0, avec un jeton collé dans l'app par le mainteneur. Effacé de l'émulateur, et parti
  du téléphone avec l'app, désinstallée après l'essai. Il ne figure ni dans les captures, ni dans le journal d'Android, ni dans la branche.
- **© Mapbox © OpenStreetMap** pour toutes les cartes de ce compte rendu.

## Les cinq points

| Point | Verdict | Capture | Coût mesuré sur le téléphone |
|---|---|---|---|
| 1. La carte repeinte (UX §3.2, §3.3) | **Tient en changeant ceci** : la rue d'un territoire est un peu plus claire que son sol. À la même teinte, elle disparaissait hors des villes denses | `telephone-lieux`, `rues-jour`, `rues-nuit` | 30 images/s tenues à 3 000 tuiles et MSAA 4x |
| 2. La part d'éclaircissement | **Tient en changeant ceci** : 20 % le jour et 25 % la nuit, au lieu de 30 et 36 % | `telephone-jour` à 20 %, `telephone-nuit` à 25 % ; les trois niveaux : `niveaux-jour`, `niveaux-nuit` | Aucun : une couleur dans une table |
| 3. Le cadre (§7.1) | **Tient** | `telephone-jour`, `telephone-nuit` | 0,2 à 0,5 ms du fil principal, carte immobile |
| 4. Le signe, sa trame et le relief (§4) | **Tient**, en maillage | `telephone-jour`, `telephone-nettete` | 0,4 Mio de mémoire, 54 Ko dans l'APK, premier affichage d'une page vide |
| 5. Le personnage (§3.4.1) | **Tient** | `telephone-jour`, `telephone-nuit` | Aucun ralentissement mesuré |

Les captures sont dans `dessin/`. Celles qui suivent, jusqu'à « Sur le téléphone », viennent de l'émulateur,
sauf `telephone-nettete`.

![Jour : l'app d'essai à gauche de chaque paire, la maquette à droite](dessin/comparaison-jour.webp)
![Nuit : idem](dessin/comparaison-nuit.webp)

### 1. La carte

**L'appartenance se lit au point du sol sans aucun calcul.** Le fond et le bâti se dessinent d'abord ; le bâti
écrit au stencil « toit » ou « mur ». Les tuiles se dessinent ensuite au plan du sol, par file de rendu,
sans test de profondeur, une fois par valeur du stencil. Conséquences :
- un toit est coupé à la frontière sans marche d'escalier, avec le lissage du MSAA : ni texture de propriété, ni
  cellule calculée dans le shader (les marches de 2 m de l'essai 3, UX §15.1) ;
- la couche ne se bat plus en profondeur avec le sol, en dézoom compris (UX §3.3) ;
- le SDK reste intact : seuls les matériaux du bâti et de la rue sont remplacés ; la rue écrit elle aussi sa valeur au
  stencil.

Chaque petit trait est une variante de shader. Coupé, il n'est plus dans le shader dessiné : les replis de la
décision 3 auraient pu se mesurer un par un. Aucun n'a servi.

![République de jour, de nuit, de loin de jour, de loin de nuit, à 30 et 36 % ; Le Vésinet et Giverny, à 20 %](dessin/lieux.webp)

**Sur la vraie carte**, la coupe des toits tient aux trois lieux, de jour comme de nuit : le bâti du SDK distingue bien toit et
mur. La République s'ouvre entière sans réseau, l'app relancée : le cache disque sert. Une erreur du SDK, une seule fois,
en dessinant des bâtiments (`BuildingComponentVisualizer`, indice hors du tableau) ; elle n'est pas revenue en repassant
aux mêmes lieux.

**Les rues disparaissent dans un territoire quand les immeubles ne les dessinent pas.** UX §3.2 donnait au sol et à la rue
la même teinte. Place de la République, les façades montrent la rue. Au Vésinet, elle se perd par endroits ; à Giverny, il
ne reste qu'un aplat et quelques maisons. L'app a donc un réglage de plus : la rue à la teinte du sol, un peu plus claire,
ou nettement plus claire (18 et 36 % de `#FDFBF6` le jour, 10 et 20 % de `#EDEAE0` la nuit). Le revers se voit place de la
République : chaque voie et chaque trottoir se redessine, et hache la place.

**Tranché par le mainteneur** le 29 décembre 2026 : la rue un peu plus claire. Cadrage §7.2 et UX §3.2 et §3.3 amendés ;
raisonnement dans `documents/archive/decision-rues-dans-un-territoire.md`.

![De jour, sol à 20 % : rues fondues (la règle d'avant), douces (retenues), nettes, à Giverny, au Vésinet et place de la République](dessin/rues-jour.webp)
![De nuit, sol à 25 % : idem](dessin/rues-nuit.webp)

**Un trait plus fin qu'un pixel demande sa couverture exacte.** La première version du shader atténuait deux fois
le trait entre deux tuiles d'un même joueur, qui sortait à 59 % de l'encre voulue. En vue de loin, le cheveu
était touché aussi. Trouvé en relecture, corrigé
(`c287a18`) et revu à l'écran.

**Pour #215 :**
- La rue plus claire coûte une passe de plus sur les tuiles possédées : quatre au lieu de trois.
- La spec donne 0,5 dp à ce trait ; la maquette que le mainteneur a validée le trace deux fois plus large, 0,55 dp
  de chaque côté du bord. L'essai suit la spec.
- En vue de loin, tous les traits s'amincissent ensemble quand une demi-tuile passe sous 24 dp. C'est une
  hypothèse de l'essai, pas la loi d'estompage.
- Entre deux tuiles à prendre, chacune trace son tireté : il y paraît deux fois plus épais. La maquette fait de même.

### 2. La part d'éclaircissement

Prune contre magenta, puis ocre contre vert pomme, de jour :

![Trois niveaux de jour, trois vues](dessin/niveaux-jour.webp)

De nuit :

![Trois niveaux de nuit, trois vues](dessin/niveaux-nuit.webp)

Distances entre les sols de deux joueurs (OKLab × 100), vision normale puis pire des deux daltonismes
rouge-vert. La spec demande 15 et 8 (UX §3.1).

| Mode, part | Pire des 45 paires | Prune et magenta | Ocre et vert pomme |
|---|---|---|---|
| Jour, 10 % | 15,5 / 7,8 | 19,6 / 7,8 | 15,5 / 11,8 |
| Jour, 20 % | 13,6 / 5,8 | 16,8 / 5,8 | 13,6 / 10,3 |
| Jour, 30 % | 11,9 / 4,2 | 14,1 / 4,2 | 11,9 / 9,1 |
| Nuit, 15 % | 14,9 / 7,9 | 19,4 / 8,6 | 14,9 / 11,4 |
| Nuit, 25 % | 13,5 / 7,2 | 17,5 / 7,6 | 13,5 / 10,3 |
| Nuit, 36 % | 11,9 / 6,1 | 15,1 / 6,1 | 11,9 / 9,1 |

Calcul du 29 décembre 2026, avec les matrices du validateur du skill `dataviz` (Machado, sévérité 1), chaque
sol arrondi à 8 bits par canal, comme à l'écran. La table de UX §3.3 se retrouve à 0,2 près ; elle n'avait ni
15 ni 25 %.

**Choisi par le mainteneur sur son téléphone** : 20 % le jour, dehors ; 25 % la nuit, dans le noir (« Sur le téléphone »). C'était
déjà son avis sur ces captures.

### 3. Le cadre

Le cadre du haut est un seul tracé au Painter2D, à la manière de `BordDuCadre`. Sa ligne du haut suit la
zone sûre, comme le veut UX §7.1 : il descend donc plus bas que sur la maquette, qui n'a pas d'encoche.

**Pour #214 :** à 360 dp de large, « Sam part, 137 tuiles libres » déborde de sa pilule. La troncature du
pseudo (UX §7.2.1) n'est pas codée dans l'essai.

### 4. Le signe, sa trame et le relief

| | Image vectorielle | Texture | Maillage |
|---|---|---|---|
| Netteté à 1080 px de large | Nette | Nette, la plus proche de la maquette | **Crénelée** sur les courbes |
| À 1344 px de large, taille d'origine de l'émulateur (sans planche ici) | Nette | Un peu floue : l'image est faite pour 1080 px | Crénelée |
| Défauts | **Losanges clairs et fentes sur plusieurs courbes du relief** ; éclats au bord de la trame | Aucun vu | Aucun trou |
| Poids dans l'APK, trame puis relief | 214 et 89 Ko | 93 et 156 Ko | 36 et 18 Ko |

Le poids est la taille compressée de chaque ressource dans l'APK. Mémoire de la texture, calculée et non
mesurée : 1,3 Mo pour la trame, 4,2 Mo pour le relief, en ASTC 4×4.

![Le relief grossi six fois : vectorielle, texture, maillage, maquette](dessin/nettete-relief.webp)
![Le défaut du relief vectoriel, à gauche ; texture et maillage au même endroit](dessin/defauts-relief.webp)
![La trame grossie six fois, dans le même ordre](dessin/nettete-trame.webp)

La nuit, l'anneau est en `#5E8E69`, le jeton `trame` de UX §1.5.

**Retenu : le maillage**, d'après le téléphone. Il y est lissé : le crénelage du tableau ci-dessus est propre à l'émulateur.
La décision 10 garde la voie la moins chère qui reste nette. La texture reste nette aussi, pour environ 6 Mio de mémoire ;
la vectorielle garde son défaut sur le téléphone.

| Sur le téléphone | Témoin sans forme | Vectorielle | Texture | Maillage |
|---|---|---|---|---|
| Premier affichage, trame, médiane de 5 | 5,9 ms | 13,3 ms | 5,8 ms | 6,0 ms |
| Premier affichage, relief, médiane de 5 | 5,4 ms | 7,1 ms | 8,3 ms | 6,0 ms |
| Mémoire physique ajoutée, trame | 0 | 1,9 Mio | 1,6 Mio | 0,1 Mio |
| Mémoire physique ajoutée, relief | 0 | 0,7 Mio | 4,1 Mio | 0,05 Mio |

Le temps va de la création de l'élément à la fin de l'image côté processeur ; le travail du GPU n'y est pas. Les 0,4 Mio
retenus pour le maillage sont la mémoire que compte Unity, plus haute que sa mémoire physique (0,15 Mio) ; les 6 Mio de la
texture sont de la mémoire physique.

![Sur le téléphone, grossi quatre fois : vectorielle, texture, maillage ; le relief, puis la trame](dessin/telephone-nettete.webp)

### 5. Le personnage

368 triangles, dessinés trois fois avec ses deux coques. Il suit la carte quand on la glisse et garde sa taille à
tout zoom.

![Les dix couleurs de jour : sol à gauche, toit à droite](dessin/personnage-jour.webp)
![Les dix couleurs de nuit](dessin/personnage-nuit.webp)

La spec et la maquette donnent deux images un peu différentes. L'essai suit la spec pour la hauteur, et la
géométrie pour le disque :
- il flotte à un quart de sa hauteur au-dessus du point suivi, donc plus haut que sur la maquette, où il est centré ;
- son disque de contact est la vraie projection au sol, presque ronde et détachée du corps ; la spec le
  veut aplati, et la maquette le montre aplati et collé dessous. À trancher à #214.

## Ce que l'essai a appris pour le client

- **Un champ de saisie d'Unity écrit ce qu'on tape dans le journal d'Android.** Vu avec un faux jeton, au
  clavier : la couche native d'Unity y recopie le texte du champ. L'app d'essai n'a donc qu'un bouton « Coller »,
  et vide ensuite le presse-papiers. Vu dans la build de release de l'essai ; les champs du client n'ont pas été vérifiés.
- **Deux ressources de même nom dans `Resources`** se chargent ensemble par `Resources.Load`, et faussent une
  mesure de mémoire.
- **L'import SVG d'Unity ne garde pas la fenêtre du dessin** : l'essai place chaque tracé par ses bornes.

## Sur le téléphone

Nothing Phone (1), Android 15, Nothing OS 3.2, écran 1080 × 2400 à 60 Hz, 461 × 1024 dp. Le 30 décembre 2026 vers minuit,
téléphone branché, à 25 ou 26 °C.

![De jour, sol à 20 % : la carte, la Connexion, le pseudo, les dix couleurs](dessin/telephone-jour.webp)
![De nuit, sol à 25 % : idem](dessin/telephone-nuit.webp)
![Le Vésinet, Giverny, la vue de loin, et la République sans réseau](dessin/telephone-lieux.webp)

### Temps de trame

Méthode de l'essai 3 (`COMPTE-RENDU-TELEPHONE.md`, « Temps de trame ») : l'app se mesure elle-même, 45 s par cas au lieu de
60. Place de la République, vraie carte, 3 000 tuiles possédées, MSAA 4x, rues plus claires, donc quatre passes sur les
tuiles. Intervalle entre deux images, en millisecondes. Une image est en retard au-delà de 1,5 période.

| Vue | Carte | Cadre | Personnage | Plafond | p50 / p95 / max | En retard |
|---|---|---|---|---|---|---|
| Large | immobile | non | oui | 30 | 33,4 / **33,7** / 34,4 | 0 sur 1 348 |
| Large | déplacée | non | oui | 30 | 33,4 / **33,7** / 34,2 | 0 sur 1 348 |
| Large | immobile | oui | oui | 30 | 33,4 / **33,7** / 34,3 | 0 sur 1 348 |
| Large | déplacée | oui | oui | 30 | 33,4 / **33,7** / 34,7 | 0 sur 1 348 |
| Jeu | immobile | non | oui | 30 | 33,4 / **33,6** / 33,8 | 0 sur 1 348 |
| Jeu | déplacée | non | oui | 30 | 33,4 / **33,6** / 34,0 | 0 sur 1 348 |
| Jeu | immobile | oui | oui | 30 | 33,4 / **33,6** / 33,9 | 0 sur 1 348 |
| Jeu | déplacée | oui | oui | 30 | 33,4 / **33,6** / 100,3 | 1 sur 1 346 |
| Jeu | déplacée | oui | non | 30 | 33,4 / **33,6** / 34,1 | 0 sur 1 348 |
| Jeu | déplacée | oui | oui | sans | 16,7 / 16,8 / 67,0 | 42 sur 2 644 |

- **30 images/s : tenu partout.** Le p95 vaut la période de 33,3 ms plus la gigue de l'horloge, comme à l'essai 3. Une seule
  image en retard sur 12 130, carte déplacée ; cause non cherchée.
- **Marge** : sans plafond, 2 644 images en 45 s, soit près de 59 par seconde pour un écran à 60 Hz. L'essai 3 en rendait
  43 dans la même vue. Les deux applications diffèrent trop pour dire d'où vient le gain.
- **Le cadre et le personnage** ne changent aucun intervalle à 30 images/s. Carte immobile, le cadre ajoute 0,2 à
  0,5 ms au temps médian du fil principal : 5,1 à 5,3 ms en vue de jeu, 11,0 à 11,5 en vue large. Carte déplacée, l'écart du
  cadre, comme celui du personnage, se perd dans le bruit.
- **Aucun repli de la décision 3** n'est nécessaire : trait entre tuiles, cheveu et tireté restent.
- `gpuFrameTime` reste inexploitable sous OpenGL ES, comme à l'essai 3 : il compte l'attente.

### Sans réseau

Réseau de l'app coupé, puis app relancée : les trois lieux s'ouvrent entiers, depuis le cache disque.

### La partie nuit

Dans une pièce noire, le mainteneur a comparé les niveaux, les rues et les vues daltoniennes sur son téléphone :
- **sol à 25 %** ;
- rues plus claires : il retrouve son chemin, au Vésinet et à Giverny ;
- bord clair du cadre : visible, sans gêner ;
- score, temps, nouvelles et personnage : lisibles ;
- prune et magenta : distincts dans les deux vues daltoniennes.

### La sortie de jour

Dehors, en plein jour, **sous un ciel gris**, le mainteneur a refait la comparaison :
- **sol à 20 %** ;
- prune et magenta, ocre et vert pomme : distincts, en vue normale et dans les deux vues daltoniennes ;
- rues plus claires : gardées ;
- score, temps, nouvelles et personnage : lisibles ;
- Connexion, pseudo et dix couleurs : bons.

**Le plein soleil n'est pas jugé** (décision 1) : la ligne « Lisibilité au soleil » de UX §15.2 reste, et #215 en porte le
critère.
