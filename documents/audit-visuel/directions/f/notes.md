# f — Tirage

Écrit le 27 décembre 2026, corrigé le soir même après le jury (§ 10). Fichiers : `source.html` (la page), `tirage.js` (ce
qu'elle fabrique), `direction.html` (la page assemblée), `tirer_la_carte.py` et `carte-*.webp` (la carte),
`tirer_les_trames.py`, `trames.svg` et `logo-mapbox.png` (les points du signe, le logo détouré). Images :
`captures/directions/f/`.

## 1. Le parti pris

Arpendo est une image imprimée qu'on montre : une sérigraphie (une affiche tirée encre par encre) en trois encres,
crème, noir et vert, plus l'encre du joueur. Chaque écran a un seul sujet, trop grand pour lui, que ses bords coupent ;
les mots restent petits, comme la légende d'une estampe. Sur la carte, le score, le temps et la dernière nouvelle ne sont
pas dans des boîtes : ils sont sur du papier laissé nu, de la couleur des rues, qui part du bord de l'écran.

Quatre mots reviennent dans ces notes :

- **Aplat** : une surface d'une seule couleur unie.
- **Trame** : des points assez serrés pour que l'œil voie une teinte, comme dans un journal. Ici, le point est un
  hexagone. Quand il grossit, il touche ses voisins et l'aplat est fait : c'est exactement une tuile qu'on prend. La trame
  sert au signe et à dire un état (éteint, prise en cours, délai), nulle part ailleurs.
- **Réserve** : le papier laissé nu sous un texte. Ici, une bande par ligne, sans contour ni ombre ni coin rond, collée au
  bord de l'écran, dont le bout est coupé à l'angle de l'hexagone.
- **Décalage** : deux encres qui ne tombent pas tout à fait au même endroit. Un liseré plus clair d'environ 1 dp, à
  gauche et en bas des grands sujets, donne le fait main.

**La grille.** Une marge de 20 dp porte tout le texte. Ce qui est une surface — bouton, filet, ligne du joueur, réserve de
l'attribution — touche les **deux** bords ; ce qui est un champ s'arrête aux deux marges. Rien ne sort d'un seul côté, sauf
les images. **Le bouton principal est le socle de l'affiche** : une bande pleine qui descend jusqu'au bas de l'écran.
**Les tailles** : 12, 14, 16 et 20 dp, 25 pour le nom, et un seul très grand texte, le code.

**Les encres.** Avant la partie, l'encre est verte. Dès qu'une couleur de joueur est à l'écran (Couleur, Jeu, Partie,
Inviter, Paramètres), elle est noire, pour ne pas la concurrencer.

## 2. Ce que chaque écran change

Les numéros de cause sont ceux de `refutation/causes-racines.md`.

| Écran | Le sujet, et la surface qui porte la couleur | Pourquoi (cause) |
|---|---|---|
| **Connexion** | Le signe entier, 6 fois plus grand que dans l'app (96 dp aujourd'hui, 595 ici). Ses deux anneaux sortent du cadre. La transparence des anneaux devient une trame qui s'éclaircit d'un côté. Le nom et l'accroche sont une légende, en bas à gauche | 1 : l'écran était à 91 % d'un seul beige. 3 : la place en plus va au signe |
| **Pseudo** | Le même signe, plus gros encore, qui sort de derrière le socle vert. Le champ a un trait noir de 2 dp ; « Théo est disponible » se lit par la coche et la graisse, pas par une couleur | 1, 6 |
| **Accueil** | Le signe vu de près : l'hexagone, 1,2 fois la largeur de l'écran, coupé par le haut, et son premier anneau tout entier dessous. Un seul bouton plein, le socle vert. « Rejoindre », éteint, est une trame pâle collée au champ : il pèse moins que lui. Les huit crans du curseur grossissent avec la durée. La fin de partie, décision sans retour, passe de 12 à 16 dp, sa date en gras | 1, 3, 4, 7 |
| **Couleur** | Les trois hexagones de l'aperçu sur toute la largeur, avec les rues qu'on verra en jeu. Les dix pastilles sont dix tuiles en nid d'abeille ; une couleur prise est hachurée | 1 : l'aperçu passe de 0,67 % de l'écran à environ un quart. 7 : une seule forme pour dire « joueur » |
| **Jeu** | La carte est l'image. Voir § 3 | 2, 6, 7 |
| **Partie** | Le classement. La taille de l'hexagone dit celle du territoire, et les plus grands sont coupés par le bord. Ta ligne est un bloc d'encre noire, de bord à bord | 1 : 0,25 % de couleur sur la maquette. 4 : on se trouve d'un coup d'œil |
| **Inviter** | Le code, seul texte géant de l'app, sur deux lignes de trois. « Copier le code » est une bande pleine, « Partager » une ligne : on voit laquelle est la première | 4. L'exception assumée à « pas de gros chiffres » : c'est un code, pas un score |
| **Paramètres** | Ta tuile, coupée par le coin haut. Trois filets noirs séparent les groupes ; « Quitter la partie » est le seul rouge | 1, 4 |
| **CGU**, **suppression** | Le signe coupé par le coin haut droit, dans une tête de 172 px, puis une colonne de texte (16 px sur téléphone, 18 sur bureau). Un seul filet rouge, au-dessus des conséquences | 1, 4 : aucune image sur le site aujourd'hui |
| **Suppression faite** (sur la planche) | « Ton compte Arpendo a été supprimé. » remplace le titre, en bloc d'encre noire ; ce qui n'a plus de sens s'efface, et l'image prend la place | 4 : aujourd'hui, on peut supprimer son compte sans voir que c'est fait |

**Sous une feuille**, l'écran s'assombrit d'un seul aplat, un noir vert à 68 % (60 % la nuit). Les commandes de dessous
disparaissent, seule l'image reste.

**À 411 × 914 et 461 × 1024**, l'espace gagné va au sujet : plus de signe, plus de vert, des tuiles plus grandes, un code
plus grand ; le score passe de 20 à 24 dp. Le formulaire, lui, ne s'étire pas.

**Le mode sombre** n'est pas un clair inversé. Le papier devient noir, les rues de la carte aussi : la ville se lit en
creux et les territoires s'allument. Le vert de marque s'éclaircit (`#33603C`, mélange de `#123D1E` et de `#C9F7BE`), parce que
l'original disparaîtrait. Un liseré plus clair cerne les couleurs sombres (émeraude, prune).

## 3. La carte

- **La ville est celle du SDK, sans retouche.** Aucune cour retirée, aucun boulevard fondu, aucun jardin supposé. Trois
  teintes suffisent : le sol et la rue n'en font qu'une, le toit, le mur. Boulevards et trottoirs se lisent d'un seul tenant.
- **Le territoire est une encre posée par-dessus tout.** Dans une tuile prise, la rue garde sa forme mais prend une teinte
  plus claire de la même couleur (plus foncée la nuit), le mur une teinte plus foncée. La masse tient.
- **Le mur s'efface au loin** : en haut de l'écran il rejoint la teinte du toit, sinon il grouille.
- **Un trait d'encre noire** : 3 dp entre deux joueurs, 2 dp entre un joueur et le terrain libre. Ni une rue ni un toit ne
  le coupe. Mon territoire seul porte, en plus, un trait crème à l'intérieur : on sait lequel est le sien.
- **Un joint de papier de 1 dp** entre deux tuiles d'un même joueur : on compte ses hexagones.
- **Un point évidé, au trait bleu, au centre de chaque tuile libre voisine** : la place y est, l'encre pas encore. C'est là
  qu'on peut aller. Le reste du terrain libre est du papier, sans grille.
- **L'eau** en lignes horizontales de près, en aplat de la même teinte moyenne au loin. En délai de reprise, une tuile sera
  hachurée de papier (montré sur la planche : le scénario commun n'en a pas).
- **Le pion** : la même capsule, en deux encres, dans une réserve crème, avec son ombre en hachures. Il ne se confond plus
  avec sa propre tuile.
- **Le score, le temps, la nouvelle** : une bande de papier par ligne, de la couleur des rues. Celle du score part du bord
  gauche, celle du temps du bord droit ; leurs deux bouts sont parallèles et la carte passe entre les deux. La nouvelle
  est posée sur la marge basse.
- **L'attribution Mapbox** : une marge de papier de 52 dp en bas, barre de gestes comprise, là où une estampe porte son crédit.
- **Les deux boutons sont des tampons** en hexagone : Recentrer en contour, Partie plein, avec son nom en 16 dp. L'icône de
  Partie est un podium de trois barres.
- **Police à 200 %** : les bandes du haut deviennent un seul bandeau d'un bord à l'autre, la nouvelle et l'attribution un
  second en bas, et Recentrer passe au-dessus de Partie, contre le bord droit. Le pion et ses tuiles restent libres.

## 4. Le mouvement

| Moment | Ce qui se passe | Durée |
|---|---|---|
| Entrer dans une tuile | Le point évidé se remplit et s'étend en trame, les points grossissent jusqu'à l'aplat (montré sur la planche) | 200 ms |
| Attente, Connexion → Accueil | On s'approche du signe : l'hexagone et son anneau grossissent jusqu'à sortir du cadre par le haut. Il ne saute plus | 520 ms |
| Ouvrir une feuille | La feuille monte, l'aplat sombre arrive en fondu, l'image de dessous remonte de quelques dizaines de dp avec elle | 240 ms, 180 au retour |
| Choisir une couleur | La nouvelle encre arrive en trame sur l'ancienne, dans les trois hexagones | 200 ms |
| Animations coupées dans Android | Tout passe à 0 ms, l'état final suffit | 0 |

Sur la planche, seuls le signe qui s'approche et la tuile qu'on prend sont animés ; le reste est décrit.

## 5. Les règles transgressées

« UX » = `02-specification-ux.md`, « Identité » = `03-identite-visuelle.md`, « Cadrage » = `01-cadrage.md`.

| Règle | Où | Ce qu'on gagne | Ce qu'on perd | Variante |
|---|---|---|---|---|
| « Aucune surface pleine autre que la carte, aucun bloc de couleur », « aucune surface colorée large » | Identité §1, §0.1 | La fin de la fadeur : une masse par écran | Le calme du papier nu ; la couleur n'est plus réservée au jeu | Le vert seul ; jamais une couleur de joueur avant la feuille Couleur |
| « Contraste doux dans le décor » | Identité §0.2, duel 17 | Des bords francs : on voit où écrire et où toucher | Un caractère plus affirmé que « discret 1 » | Filets à 1 dp au lieu de 2 |
| Roboto partout, « définitive » ; graisse 600 au plus | UX §1.2, Identité §1.3, ADR client-07, duel 1 | Des mots petits mais solides ; une voix | La police invisible qu'il avait cochée ; 2 ou 3 fichiers de plus | Roboto Bold sur la carte, Roboto ailleurs : l'idée tient |
| Score en 32 dp | UX §1.2 (contredit déjà §7.1, qui dit 20) | 20 dp (24 sur grand écran), gras : discret, comme demandé | Rien | |
| Code en chasse fixe de 40 dp, centré, sur un fond | UX §1.2, §1.7, §7.4 | Le code est l'affiche ; on le dicte sans plisser les yeux | La chasse fixe, et les six signes sur une seule ligne | Une ligne en Roboto Mono, sur toute la largeur, si une police de plus est refusée |
| Coins de 8, 16 et 28 dp, pastilles rondes | UX §1.3 | Des angles francs (duel 2), une seule forme | La douceur d'Android | Aucune : c'est le cœur du style |
| Un seul jeu d'icônes, Phosphor ; « Partie » = trois personnes | UX §1.8 | Sept icônes à angles vifs ; le podium dit « classement » | Sept dessins à entretenir | Phosphor en gras : perd les angles, garde l'idée |
| Bouton vert partout ; éteint = fond gris ; secondaire = contour de 1 dp | UX §1.9 | Vert avant la partie, noir dès qu'une couleur de joueur est là ; l'éteint est plus léger que le champ | Deux couleurs de bouton au lieu d'une | Vert partout |
| 16 dp de marge partout, bouton compris | UX §1.4 | Le bord à bord du duel 14 : le bouton est le socle de l'écran, 84 dp de haut dont 24 sous la barre de gestes | Aux deux extrémités, il touche la zone du geste « retour » ; un appui n'est pas un balayage, à vérifier | Arrêter le bouton aux deux marges |
| 8 dp entre deux cibles | UX §1.4 | Le nid d'abeille des couleurs ; cibles d'environ 59 × 55 dp | Entre 1 et 6 dp entre deux tuiles ; Recentrer et Partie se touchent | Deux rangées écartées de 8 dp |
| Feuille à 55 %, coins hauts ronds, poignée | UX §2.5 | La feuille prend la hauteur de son contenu | Moins de carte derrière Couleur et Inviter ; rien ne dit qu'elle se tire | Un trait d'encre de 32 dp comme poignée |
| Voile noir à 40 %, 55 % la nuit | UX §1.5 ; Identité §3 (`scrim`) | 68 et 60 %, en noir vert : la feuille se détache, l'heure reste à 5,2 | Une carte plus sombre derrière la feuille | 55 % dans les deux modes |
| Routes par-dessus les tuiles, opaques, en blanc | Cadrage §7.2, UX §3.2 | L'hexagone se lit, la masse tient (cause 2) | En ville, une rue prise est moins visible qu'une rue libre | Éclaircir la rue de 46 à 60 % |
| Chaque couleur du fond à 15 au moins des joueurs | UX §3.2 | Des murs qui dessinent les îlots, de l'eau qu'on voit | Mur : 11,8 en clair, 14,7 en sombre. Eau : 8,2 à 8,8 en clair, 8,4 pour ses lignes en sombre. Pire en vision daltonienne | Mur plus clair ; l'eau reste lisible par ses lignes, jamais par sa teinte seule |
| Contour de 1 dp à 25 % ; rien entre deux tuiles d'un joueur ; aucune tuile libre dessinée | UX §3.3 | Frontières nettes, tuiles qu'on compte, envie de la suivante | Un peu plus de traits | Retirer le joint, garder le reste |
| Pion à bandeau, en deux tons | UX §3.4.1, Identité §1.6 | Ne se perd plus sur sa tuile, ne se lit plus comme une gélule | Un modèle à refaire | |
| Signe de 96 dp, centré, tiers haut ; relief réservé au Pseudo | UX §4, §1.8 ; journal §18.19 | Un sujet par écran | La symétrie | |
| Transparence des anneaux du signe | Identité §1.5 | Pas de transparence du tout ; le tracé est intact | À petite taille, la trame bouche | Un aplat pâle pour chaque anneau ; obligatoire sous 200 dp |
| Pastilles en disque ; prise = 30 % d'opacité et une diagonale ; aperçu de 96 dp | UX §5.3 | La même forme partout ; « prise » se voit sans couleur | | |
| Deux puces de 40 dp : coins ronds, contour de 1 dp, ombre, marge de 16 dp ; « +100 » dans une pastille posée dessus | UX §7.1, §1.3 | Du papier nu, fendu à l'angle de l'hexagone, collé au bord : on lit une image, pas une interface | Aucune lisibilité (16,5 en clair, 15,5 en sombre). Au-delà de 999 hexagones, les deux bandes se touchent à 360 dp de large | Le temps descend alors à la hauteur de « +100 » |
| La nouvelle dans une puce ; attribution sans fond, en 32 dp | UX §7.2.1, §7.0 | Une seule marge basse, lisible à 16,5 au lieu de 1,7 au soleil sur le magenta | 52 dp de carte en bas, et 40 de plus à gauche tant qu'une nouvelle est là | |
| Bouton Partie rond de 56 dp, icône seule | UX §7.4 | 92 × 106 dp, avec son nom | Il couvre plus de carte | 72 dp de large |

**Ses goûts, bousculés en le disant** : « dense » (un sujet par écran, peu d'éléments), « contraste doux », « discret 1 »,
la police invisible, et un code plus grand que tout le reste. **Suivis** : aplats, texture visible (le duel 11 dit
« trame »), bord à bord, coins nets, une seule couleur vive, tout à plat, symbole géométrique, « beau plutôt que lisible ».

## 6. Les mesures

Contraste (WCAG : 4,5 pour lire un texte, 3 pour voir un élément utile). Mesuré sur les images par le script du jury « dehors »,
recopié et relancé sur les 20 écrans clairs et sombres (280 textes) : **aucun texte
sous 4,5**, même dans son pire endroit ; trois y descendaient avant. Les deux pages de bureau n'ont pas été passées au script.

| Paire | Clair | Sombre |
|---|---|---|
| Texte sur papier ; sur feuille | 14,6 ; 16,5 | 15,5 ; 14,0 |
| Texte secondaire sur papier ; sur feuille | 5,4 ; 6,2 | 7,9 ; 7,1 |
| Score, temps, nouvelle, attribution, sur leur papier | 16,5 | 15,5 |
| Les mêmes, au soleil (calcul du jury ; score à 3,21 et nouvelle à 1,68 avant) | 4,06 | 3,67 |
| Bouton noir ; bouton vert | 14,6 ; 10,5 | 15,5 ; 6,2 |
| « Rejoindre » éteint, dans le creux et sur un point | 5,4 ; 4,6 | 7,9 ; 6,5 |
| Nom et accroche sur le vert | 10,5 | 6,2 |
| Heure sur l'écran assombri, sous une feuille | 5,2 | 5,0 |
| « Quitter la partie » | 6,3 | 9,9 |
| Point bleu d'une tuile voisine sur sa réserve | 4,3 | 3,7 |
| Hexagone vert sur le fond | 10,5 | 2,6 (un décor : il ne porte aucune information) |

Police à 200 % : les vingt-quatre images de première vue, plus quatre écrans relus en page entière (Accueil, Partie,
Inviter, Paramètres) : rien n'est coupé, aucun débordement de côté, la page défile. Cibles de 48 dp ou plus, sauf les trois liens
de Mapbox (32 dp, l'exception écrite de l'UX §1.4).

## 7. Ce qu'il faudrait amender

- **Identité** : §0.1, §0.2, §1 (le principe), §1.3, §1.5 (anneaux en trame), §1.6 (le pion), §3 (`scrim`).
- **Spécification UX** : §1.2, §1.3, §1.4, §1.5, §1.6, §1.7, §1.8, §1.9, §2.5, §3.2, §3.3, §3.4.1, §4, §4.1, §5, §5.1, §5.3, §7.0, §7.1,
  §7.2, §7.2.1, §7.4, §8.
- **Cadrage** : §7.2 (hexagones sous les routes, routes à 100 %).
- **ADR client-07** (polices) : une ligne, et sa conséquence sur la taille de l'app.

**Issues ouvertes touchées.** #215 (tuiles : avant de coder, c'est la plus touchée), #214 (header et pion), #213
(Recentrer), #194 (feuille Partie), #230 (score, onglet Joueurs), #231 (capture, délai de reprise), #227 (rien à changer
au contrat, seulement au rendu), #191 et #193 (Paramètres, départ), #192 (tableau des scores : même langage que Joueurs),
#229 (permissions : l'écran Avertissement, hors du contrat des douze, est à dériver de la Connexion), #218 (captures de la
fiche Play). Le site n'a pas d'issue ouverte.

## 8. Faisabilité

**Interface (UI Toolkit).**

- *Réserve du texte* : une étiquette ordinaire posée sur un quadrilatère uni, tracé en quatre points (Painter2D). **Plus aucun
  contour de lettre** dans toute la direction : la marge de 9 % de nos polices ne compte plus.
- *Voile* : une couleur de fond avec sa transparence, comme aujourd'hui.
- *Trame du signe* : une image par écran, calculée une fois à la taille exacte de l'écran, pour qu'un point tombe sur un nombre
  entier de pixels ; agrandie, elle se brouillerait. Repli : un aplat pâle par anneau, en Painter2D.
- *« Rejoindre » éteint* : une petite image blanche, répétée par `background-repeat`, teintée par
  `-unity-background-image-tint-color`.
- *Hexagones, tampons, tuiles de couleur* : Painter2D, avec une zone de toucher rectangulaire autour.
- *Le code* : un FontAsset à part, limité aux signes que le code emploie et tiré à une grande taille, sinon ses angles
  s'arrondissent. La taille se calcule sur la largeur mesurée, car `W` et `J` n'ont pas la même.
- *Polices* : Manrope en deux graisses (500, 800), en FontAsset. Le sous-ensemble latin du dépôt pèse 24 Ko ; il faut le
  fichier complet, en TTF, pour Unity. Licence OFL. Roboto reste pour le nom et le bouton Google.

**Carte (shader sans éclairage).**

- Chaque surface du fond écrit son numéro au *stencil* (une petite mémoire par pixel) : sol et rue ensemble, mur, eau, reste.
- Le maillage des hexagones, à plat, se dessine **après** le fond, sans test de profondeur, une passe par numéro : teinte
  exacte, plus claire sur la rue, plus foncée sur le mur. Aucune transparence, donc aucun mélange coûteux.
- La distance au bord de la tuile passe par les sommets ; divisée par sa variation d'un pixel à l'autre, elle donne des
  traits de largeur constante en dp. Un second attribut dit, pour chacun des six côtés, si la voisine a le même propriétaire.
- L'eau lit la position au sol et se fond en aplat avec la distance, ce qui évite le moiré (des vagues parasites) ; le mur
  se fond de même dans le toit. Les hachures du délai suivent la même règle.
- Les points des tuiles voisines : le même maillage, réduit à 21 % de la tuile, percé par un seuil sur la distance au bord.

**Site** : le signe tramé pèse environ 47 Ko une fois compressé (mesure du jury), en SVG dans la page.

## 9. Hypothèses, et ce qui n'est pas vérifié

- **Rien n'a tourné sous Unity.** Les passes de *stencil*, la mémoire des images de trame et la tenue à 60 images par seconde
  restent à essayer. C'est le premier essai à faire, avant tout choix.
- **Au soleil** : un calcul du jury, pas un essai dehors.
- **La trame en mouvement** : quand on s'approche du signe (520 ms), les points peuvent scintiller. À voir sur le téléphone.
- **Un seul lieu** : la place de la République, très dense. À revoir en banlieue et à la campagne, où les rues ne
  dessinent plus d'îlots.
- **Une seule retouche à la main** dans `tirer_la_carte.py` : les rues sous l'attribution, masquées sur la capture. Le reste
  est calculé sur la ville du téléphone.
- **Les parcs** : la capture n'en a pas. Hypothèse : un aplat vert-gris de près comme de loin.
- **L'heure du téléphone sur la carte** est dessinée par Android : l'app ne choisit que clair ou foncé, sans réserve.
  Sur une tuile prune ou brique en mode clair, elle descendrait à 2,3 et 2,9 de contraste.
- **Daltonisme** : simulé pour les couleurs du fond de la première version (matrices de Machado, 2009), pas refait pour l'eau en
  aplat, ni fait pour les écrans.
- **La date en gras** dans la phrase de fin de partie est la seule mise en forme ajoutée à un texte. Aucun mot n'a changé ; les
  apostrophes sont courbes.
- **Hypothèse gardée** : la taille d'un hexagone du classement suit la surface du territoire. Si on la trouve trop
  parlante, la même taille pour tous ne change rien au reste.
- **Écrans hors contrat** non dessinés : attente, avertissement, mise à jour, tableau des scores, clavier ouvert, erreurs.

## 10. Après le jury

Notes reçues : élégance 8, dehors 6,8, faisabilité 4,1. Une seule passe de correction.

### Fait

| Demande | Ce qui a changé |
|---|---|
| Score, temps, nouvelle sur une plaque ; attribution dans une bande (les trois jurés) | La réserve autour des lettres devient une réserve pleine : une bande de papier par ligne, de la couleur des rues, sans contour, coupée à l'angle de l'hexagone. L'attribution est la marge basse de la feuille. C'est la variante écrite d'avance : le jury a mesuré l'échec au soleil, elle s'applique |
| Jeu à 200 % : un bandeau, Recentrer contre le bord droit | Fait ; un défaut de ma correction (le temps passait à gauche de « +100 ») corrigé ensuite |
| Trame derrière les feuilles : un voile uni | Fait, à 68 et 60 %. La trame ne sert plus qu'au signe et aux états |
| Boutons qui sortent par un seul bord | Ils touchent les deux bords, et descendent jusqu'au bas de l'écran. « Rejoindre » s'arrête à la marge ; le filet « ou » traverse tout |
| Vert de marque au lieu du noir hors de la carte | Pseudo et Accueil. Couleur reste noir : le bleu choisi y est le sujet |
| Accueil : signe reconnaissable, deux côtés de l'hexagone et un anneau | Fait. Les rues dessinées dans l'hexagone ont disparu : le tracé du signe est intact, comme l'exige le contrat |
| CGU et suppression sur mobile : tête de 150 px, texte plus haut | Tête de 172 px : le titre passe d'environ 40 % à 20 % de la première vue ; deux intertitres (trois sur la page d'aujourd'hui) ou le champ de confirmation y tiennent |
| Pages de bureau : texte trop petit | 18 px, intertitres à 22 |
| Tuile libre : un point plein se lit « à moi » | Point évidé |
| Ville brute, sol et rue de la même teinte | Fait : carte recalculée sans retouche (sauf sous l'attribution), jardin supposé retiré |
| Eau et jardin en aplat, motif de près seulement | Fait pour l'eau ; plus de jardin |
| « Partie » en 16 dp ; score plus grand à partir de 411 dp | 16 dp ; score à 24 dp au lieu des 28 suggérés : à 28, il toucherait le temps sur un téléphone de 411 dp de large |
| Code : une police à part | Prévu au § 8 (un FontAsset limité aux signes du code) |

Corrigés en plus : le lien « CGU » de la Connexion ne faisait que 30 dp de large, il en fait 48 ; à 200 %, deux écrans débordaient de
côté et une adresse sortait de la page ; la barre de gestes disparaissait sur la feuille Couleur de nuit.

### Refusé

| Demande | Pourquoi |
|---|---|
| Un contour tireté autour des tuiles libres | Les tirets ajoutent six côtés à chaque tuile et brouillent les limites, la première force de cette carte. Le point évidé répond au même défaut (« ce n'est pas encore à moi ») et raconte la suite : il se remplit |
| Le code sur une seule ligne en Roboto Mono | Il tomberait d'environ 120 à 60 dp de haut : l'écran perdrait son sujet. Gardé comme variante, si une police de plus est refusée |
| Des anneaux en aplat pâle au lieu de la trame | La trame du signe est ce que le jury « élégance » demande de garder. L'aplat reste le repli technique, écrit au § 8 |
| Une direction plus calme, moins noire partout | Le vert réchauffe les écrans d'avant la partie ; en partie, le noir est l'encre du tirage. L'adoucir davantage ferait une autre direction |

### Ce qui reste

- **Le coût.** Les tuiles se dessinent encore une fois par type de surface, et la direction demande une police, sept icônes et
  un pion nouveaux. Le jury comptait 5,5 blocs (7 à 8 avec la
  ville nettoyée) ; sans ville nettoyée ni contour de lettre, mon estimation est de 5, non vérifiée.
- **Les cours d'immeuble** mouchettent les îlots des tuiles prises : c'est le prix de la ville brute. Leurs murs ont été
  adoucis ; elles restent visibles de près.
- **La nouvelle cache un point évidé** en bas à gauche, à 360 × 800, tant qu'elle est affichée.
- **Le score de quatre chiffres** ne tient pas à côté du temps à 360 dp : la solution est écrite au § 5, pas dessinée.
- **En sombre, le texte secondaire** (gris) reste sous 2,5 au soleil, comme dans une grande partie des listes. Il ne porte rien
  d'urgent.
- **À 461 × 1024, l'Accueil** a un grand aplat vert au-dessus du nom : c'est le sujet, mais certains y verront du vide.
- **Le tempérament** : cette direction reste la plus affirmée des six, pas la plus calme.
