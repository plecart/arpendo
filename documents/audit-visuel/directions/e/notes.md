# e — « Balisage »

## Le parti pris

Arpendo est une marche balisée : tout ce qui a un nom est écrit dans la marque de peinture à deux barres que l'on voit sur les
arbres d'un sentier. Hors de la carte, l'écran est une pile de bandes unies, d'un bord à l'autre ; sur la carte, des panneaux
de sentier. La même marque dit « à moi » (le double trait de mon territoire) et « c'est fait » (deux barres) ; son contraire
est une croix.

**Le geste reconnaissable** : la marque à deux barres. Une barre claire porte le nom, une barre plus basse porte la réponse :
Arpendo / prends du terrain ; Théo / Théo est disponible ; K7MQ4P / Le code reste valide.

### Les réglages communs

- **Tailles** (en dp) : 13 pour l'aide, 16 pour le texte, 18 pour une action, 22 pour un titre de bloc et les nombres du jeu, 32
  pour un titre d'écran, puis un seul très grand mot par écran, dans la marque (de 41 à 83 selon la place).
- **Graisses** (l'épaisseur des lettres) : normale et grasse. Deux exceptions fixes : le nom « Arpendo », en moyenne, comme dans le
  logo, et le bouton de Google, comme le demande sa marque.
- **Une seule police**, Roboto, aussi pour les nombres. Ses chiffres ont tous la même largeur : un score qui change ne bouge pas.
- **Grille** : les bandes n'ont aucune marge de côté ; le texte commence toujours à 16 dp du bord gauche (20 sur le site au
  téléphone, 96 sur ordinateur). Les boutons aussi sont à 16 dp des bords.
- **La peinture** : des aplats nets. Pas de grain, pas de strie, pas de transparence. Ce qui dit « pinceau », c'est le bout d'une
  barre, où trois ou quatre brins s'arrêtent à des longueurs différentes, et deux dp de tremblement en haut et en bas.
- **La pointe à 120°** veut dire « ça va par là » : elle est aux boutons, au champ du code, au score et à la durée. Le reste (temps,
  dernière nouvelle, Recentrer) est une étiquette droite.
- **Le vide** : la place en plus va à la bande verte, dont le signe et la marque grandissent avec elle.
- **Deux jeux de couleurs dessinés à part.** Le jour, la bande est verte ; la peinture est papier, puis un vert gris. La nuit, la
  bande est presque noire et la seconde barre devient vert tendre : une balise prise dans une lampe.

| Écran | La surface qui porte la couleur |
|---|---|
| Connexion, Pseudo | la bande verte, sur tout l'écran |
| Accueil | la bande verte en haut, l'action verte en bas |
| Couleur | la vue de la carte dans la couleur choisie |
| Jeu | les territoires ; l'interface reste crème et verte |
| Joueurs | une marque par joueur, dans sa couleur |
| Inviter | la barre du code |
| Paramètres | la barre du pseudo, dans ma couleur |
| Site | la bande verte en tête |

## Ce que chaque écran change, et pourquoi

Les numéros sont ceux des causes de `refutation/causes-racines.md`.

- **Connexion** (1, 3, 4). Tout l'écran est vert. Le signe prend jusqu'à 84 % de la largeur ; le nom est écrit dans la marque. Le
  bouton de Google est un rectangle blanc (noir la nuit), avec son trait et son « G » : une seule chose à toucher.
- **Pseudo** (1, 4, 5). Le même écran que la Connexion, au même endroit : là où l'on lisait « Arpendo », on lit son pseudo, là
  où l'on lisait l'accroche, la réponse. Refusé, la seconde barre n'est pas peinte et une croix prend sa place : la forme change,
  pas seulement la couleur, et rien ne bouge puisque la hauteur est la même.
- **Accueil** (1, 3, 4). Trois bandes : la marque, Rejoindre (crème), Créer (terre). Le champ du code est un panneau dont la pointe
  s'emboîte dans « Rejoindre » ; éteint, ce bouton est plus léger que le champ. La phrase qui dit la date de fin passe de 12 à
  16 dp. La durée choisie est écrite sur un petit panneau, comme un temps de marche.
- **Couleur** (1, 3, 7). L'aperçu n'est plus trois pictogrammes : c'est la vraie carte, avec trois tuiles prises, sur toute la
  largeur. Les dix choix sont dix coups de pinceau. Choisie : deux barres. Prise : une croix, sur une couleur délavée. Une couleur
  trop proche du fond reçoit un trait autour. Sur un écran haut, la feuille s'arrête entre les deux barres de la marque.
- **Jeu** (2, 6, 7). Voir « La carte ». Score en haut à gauche, temps en haut à droite, dernière nouvelle en bas à gauche, Recentrer
  petit et Partie grand à droite, à 16 dp du bord. Les nombres font 22 dp, et 28 dès que l'écran a 400 dp de large. « +100 » est
  **sous** le score, qu'il ne couvre plus. L'attribution est une bande tout en bas, avec la zone des gestes.
- **Joueurs** (1, 4). À gauche de chaque nom, une marque plantée au bord, dans sa couleur, longue comme son nombre de tuiles : on lit
  le classement sans lire les chiffres. Ma ligne a un fond et deux barres. Aucun nombre n'est ajouté : la marque redit celui qui
  est écrit.
- **Inviter** (1, 4). Le code est la raison d'être de l'onglet : il a la grande barre. Copier est l'action, Partager le même panneau, vide.
- **Paramètres** (1, 4). Mon pseudo est peint dans ma couleur. « Tout est autorisé » reçoit les deux barres, Quitter la croix. Un lien
  qui sort de l'app garde la flèche habituelle.
- **CGU** (1, 4). Le titre dans la marque, la version dans la seconde barre. Au téléphone, la marque est devant l'intertitre ;
  sur ordinateur, elle est peinte **au bord de la page**, comme sur les arbres du chemin, et l'intertitre est dans une colonne à
  part. Un filet vert ne sert qu'aux deux phrases de sécurité.
- **Suppression** (1, 4, 5). La seconde barre est rouge et porte « Ton compte est effacé immédiatement. » Sur ordinateur, ce
  qui va se passer est à gauche, ce qu'il faut faire à droite, et le titre monte à 80 px : la place en plus va à lui. Une fois le
  compte supprimé (`&etat=supprime`), la phrase du résultat remplace le titre et la seconde barre est peinte dessous.

## La carte

`ressources/carte_balisage.py` la dessine à partir de la vraie carte du téléphone. **Les immeubles sont ceux de la capture, un par un**,
avec leurs cours et leurs reliefs de toit : rien n'est redessiné.

1. **Régler les voies**, avec ce que le SDK Mapbox (la bibliothèque qui livre la carte) offre par type de rue. Les files d'un
   boulevard se touchent ; les passages de moins de 1,5 m, ou isolés, ne sont pas dessinés. Les rues qui servent à se repérer sont là.
   L'eau est un gris-bleu, le parc a des hachures vert-gris.
2. **Peindre.** Les toits ont la couleur exacte du joueur ; la rue, la même éclaircie de 27 % (22 % la nuit) ; les murs, la même foncée.
   Le trait entre deux tuiles d'un même joueur est fin et sombre : les hexagones se comptent.
3. **Baliser.** Mon territoire a **deux traits** francs à l'intérieur de sa limite, celui des autres **un seul**, plus pâle. Les tuiles
   libres autour de moi se devinent à trois petites branches à chaque coin : on voit la forme de la tuile à prendre, sans grille.
4. **Le pion** est un petit poteau balisé : coque crème, deux barres de ma couleur, contour sombre. Il garde la forme de capsule.

**Quand on dézoome.** À l'échelle de l'image (zoom 16), un trait fait 3,4 dp et une tuile 147 dp au centre de l'écran. À zoom 15, 1,7 dp,
séparés d'autant : on voit encore deux traits. **En dessous de zoom 15, il n'en reste qu'un, de 2 dp constants**, le mien en clair
franc, celui des autres pâle ; les branches des tuiles libres disparaissent au même moment.

Un trait crème ne se voit pas sur une couleur claire (2,0 pour 1 sur le vert pomme et le cyan). Les couleurs 1, 4, 6 et 8 ont donc
des traits vert sombre. La planche montre les dix.

**Une tuile en délai de reprise** garde sa couleur et reçoit des hachures obliques. C'est sur la planche seulement : le scénario commun
n'en a pas.

**En sombre**, la carte n'est pas inversée : le pâté de maisons devient le plus sombre et la rue le plus clair, comme sous des
réverbères ; les branches des tuiles libres sont vert tendre.

### Les mesures (rapport de contraste, puis écart aux couleurs des joueurs)

Relevées sur les images finales : 326 textes sur 20 écrans (les huit de l'app et les deux pages au téléphone, clair et sombre). Le
plus faible est « Théo » en blanc sur le bleu, 4,49, en 28 dp gras (3 suffisent à cette taille). « Rejoindre » éteint : 5,0. Le code
reste valide : 5,5. La seconde barre sur la bande : 7,2 le jour, 11,0 la nuit ; son texte : 8,8 et 10,1. Contour des panneaux et du
champ : 11,9 le jour. Aucun texte ne tombe sous 2 en plein soleil simulé ; 28 sont entre 2 et 2,5, presque tous des
textes d'aide de 13 dp, la nuit.

À 360 × 800 et à 461 × 1024 en police normale, et à 360 × 800 à 200 % : aucun texte coupé ni collé au bord, rien ne déborde de côté.
Toutes les cibles de l'app font 48 dp ou plus, sauf les liens Mapbox (32, l'exception de la spec §1.4) ; sur le site, les liens au fil
du texte gardent la hauteur de leur ligne.

| Surface | Clair | Écart au joueur le plus proche | Sombre | Écart |
|---|---|---|---|---|
| Rue | `#FDFBF6` | 25,1 | `#3E443E` | 15,0 |
| Sol | `#E9E5DA` | 19,5 | `#2B302B` | 21,8 |
| Pâté de maisons | `#D6D2C5` | 15,0 | `#1B1F1B` | 28,1 |
| Mur (tranche fine) | `#ABAA9D` | **10,8** | `#101310` | 32,7 |
| Eau | `#B9C4CD` | **10,3** | `#213D3D` | 17,5 |
| Hachures du parc | `#7B8B76` | **10,0** | `#3A4538` | **14,6** |

Le plancher du projet est 15. Mon calcul redonne exactement les valeurs publiées par la spec (19,8 pour son sol, 16,2 pour sa
rue sombre). Les valeurs en gras passent dessous : c'est le prix d'une eau et de parcs qui se voient enfin. Rue contre pâté : 1,46
pour 1 en clair (1,32 aujourd'hui), 1,67 en sombre. On reste sous les 2 pour 1 : la forme des volumes fait le reste.

## Le mouvement

- **Une barre se peint** de gauche à droite en 280 ms ; la seconde part 220 ms après la première. C'est l'arrivée de chaque écran et
  de chaque réponse.
- **Une tuile prise** se peint du même geste, et ma limite passe autour d'elle. À voir sur la planche.
- **Le score et le temps** glissent depuis le bord où ils sont plantés, en 240 ms.
- **De l'attente à la Connexion, puis à l'Accueil**, la marque ne saute plus : la bande verte se raccourcit, les barres la suivent. Décrit ici, pas montré.
- **Un bouton touché** fonce. Rien ne grossit, rien ne rebondit.
- Animations coupées dans le téléphone : tout est posé d'emblée. Le script respecte ce réglage et l'ouverture par `#ecran=`.

## Les règles transgressées

| Règle | Document et § | Ce qu'on gagne | Ce qu'on perd | Variante |
|---|---|---|---|---|
| « Aucune surface pleine autre que la carte, aucun bloc de couleur » | Identité §1 ; §0.1 « aucune surface colorée large » | La fadeur disparaît ; l'app a un visage | Le calme du papier ; « discret 1 » du questionnaire est bousculé | Garder la bande verte sur Connexion et Accueil seulement |
| Le dessin tiré du signe est réservé au Pseudo | Spec UX §1.8, §4.1 ; journal §18.19 | Le signe habite aussi la Connexion | Le relief en courbes du Pseudo disparaît | — |
| Marge de 16 dp partout | Spec §1.1 | Bandes, barres, score et temps vont au bord (duel 14) | Les boutons, eux, gardent la marge : la règle §1.4 du contrôle à 16 dp du bord est **tenue** | — |
| Rayons de 8, 16, 28 dp et ronds | Spec §1.3, §1.9, §2.5, §7.1 | Coins nets (duel 2) ; une seule forme, la pointe à 120° | L'air familier d'Android | — |
| Ombres `elev-1` à `elev-6` | Spec §1.3, §2.5, §2.6 | Un contour franc de 2 dp, lisible en plein soleil | Rien : l'app n'en rend aucune | — |
| Échelle de 12 à 32 dp, « le texte ne prend pas de poids », graisses 500 et 600 | Spec §1.2 | Trois rangs visibles ; deux graisses à retenir | Un titre long coupe plus vite à la ligne | — |
| Une seule famille d'icônes | Spec §1.8 | Deux signes à soi : fait, refusé | Deux dessins de plus à tenir ; ✓, ✕ et le bouclier des permissions s'effacent | Garder l'icône Phosphor et ajouter le signe |
| « Un seul champ, pas six cases » | Spec §1.7 | On voit d'emblée six signes à taper | — C'est toujours un seul champ : six tirets au fond | Un seul filet |
| Bouton éteint en fond gris ; champ à 1 dp gris pâle | Spec §1.9 | Le champ domine enfin ; bord à 11,9 pour 1 | Un champ au repos a déjà un trait de 2 dp : la saisie se marque par le curseur et un fond, pas par le trait | Trait de 1 dp au repos |
| Feuille à 55 % fixes, poignée de 48 dp | Spec §2.5 | Plus de trou ; tout se voit sans défiler | Paramètres couvre 78 % d'un petit écran ; sans poignée, on ferme en touchant la carte ou par retour | Remettre la poignée dans la bande verte |
| « Cette partie » en dernier dans Paramètres | Spec §8 ; §1.4 « placés en fin de liste » | « Quitter la partie » finit à 228 dp du bas d'un écran de 800, hors du pouce ; la règle « jamais dans la bande basse » est **tenue** | Les liens d'information passent après une action | Garder l'ordre de la spec et laisser la liste défiler |
| Puces de 40 dp, pastille « +100 » posée sur le score | Spec §7.1 | Le score reste lisible ; hausse et baisse gardent la même place | 28 dp de carte en plus sont couverts, pendant 3 s | — |
| « Partie » : une icône ronde de 56 dp | Spec §7.0, §7.4 | Le mot dit ce que fait le bouton (le nom existe déjà dans l'app) | 116 dp de large au lieu de 56 | Icône seule, même panneau |
| Attribution sur une plaque arrondie | Spec §7.0 | Une bande assise en bas, liens à 32 dp comme la règle le veut | 32 dp de carte en bas | — |
| Les rues passent par-dessus les tuiles, à 100 % | Cadrage §7.2 ; spec §3.2 | Le territoire redevient une masse | On voit un peu moins le tracé des rues chez soi | Éclaircir la rue de 40 % au lieu de 27 % |
| « Les parcs fondent dans le sol » ; plancher de 15 | Spec §3.2 | On trouve les parcs, où l'on marche | Quatre teintes entre 10 et 14,6. Un daltonien peut prendre l'eau pour du cyan pâle : une eau n'a jamais de trait, un territoire toujours | Eau `#C4D0DC` : 12,8, presque confondue avec les maisons |
| Contour unique de 1 dp ; rien entre deux tuiles du même joueur ; aucune tuile libre dessinée | Spec §3.3 | On reconnaît le sien sans se souvenir de sa couleur ; on compte ; on voit où aller | L'image est plus chargée | Retirer le trait entre tuiles, garder les branches |
| Coque crème et bandeau bas à 45 % | Spec §3.4.1 ; identité §1.6 | Le pion ne se lit plus comme une gélule | La couleur ne touche plus le sol | — |
| Capture en fondu uniforme, 300 ms ; curseur rond | Spec §3.3, §5.1 | Un seul geste dans toute l'app | — | — |

Trois règles que la première version cassait sont de nouveau **tenues** : les chiffres en Roboto à largeur fixe (§1.2), le contrôle à
16 dp du bord (§1.4), l'action destructive hors de la bande basse (§1.4).

Règle **tenue**, à vérifier au moment de coder : les trois signes des bandeaux (cercle, triangle, octogone, spec §2.4) ne bougent pas.
Aucun des douze écrans n'en montre un : je ne les ai pas dessinés.

## Les § à amender

- `03-identite-visuelle.md` : §0.1, §1, §1.3, §1.6.
- `02-specification-ux.md` : §0 (où va la place en plus), §1.1 à §1.4, §1.6, §1.7, §1.8, §1.9, §2.5, §2.6, §3.2, §3.3, §3.4.1, §4, §4.1,
  §5, §5.1, §5.3, §7.0, §7.1, §7.2, §7.2.1, §7.4, §8.
- `01-cadrage.md` : §7.2 (la rue dans un territoire).
- ADR `client-07`, « Jetons d'interface » : la peinture, les bords, les verts des secondes barres.

## Les issues ouvertes touchées

- **#215** (tuiles, toits, capture) : la plus touchée. À figer après le choix de la direction.
- **#214** (score, temps, pion) et **#213** (Recentrer) : panneaux, étiquettes et pion.
- **#230** (score vivant, onglet Joueurs) : « +100 » sous le score, marques du classement.
- **#231** (délai de reprise) : les hachures de la planche.
- **#194** (feuille Partie) : onglets, code, classement.
- **#191** et **#193** (Paramètres, départ) : bandes, signes, place de « Quitter ».
- **#192** (tableau des scores) : devra reprendre les marques du classement.
- **#229** (permissions, carte masquée) : son écran sans carte prend la bande verte.

## Comment le faire

J'ai vérifié les propriétés dans la documentation d'Unity 6000.3. **USS** est la feuille de style d'Unity ; **neuf tranches**
veut dire une image dont seuls les bords gardent leur taille ; **Painter2D** est son outil de tracé ; un **shader** est le petit programme
qui colore la carte.

- **La marque** : des tracés pleins, sans grain (`ressources/pinceau.py`). Le corps s'étire, le bout garde sa forme : la maquette le
  fait déjà en deux morceaux, comme le feront les neuf tranches (`-unity-slice-right`). Teintée par `-unity-background-image-tint-color`.
- **Le bord des bandes** : seulement sur le site, une petite image répétée. Dans l'app, une bande a un bord droit : rien à faire.
- **Les panneaux** : `clip-path` n'existe pas en USS. Cinq points tracés par Painter2D (`Fill`, puis `Stroke`), comme le fait déjà
  `ApercuDeLaCouleur.cs`. La zone tactile reste le rectangle. Les étiquettes sont de simples rectangles à bordure.
- **Se peindre** : un conteneur qui coupe ce qui dépasse, dont la largeur s'anime.
- **Les signes** : des images vectorielles, comme le signe d'Arpendo aujourd'hui.
- **Le pion** : le même maillage ; seule sa texture change.
- **Les voies** : filtre et largeur par type de rue, dans `ProductionDeLaCarte.cs`. Aujourd'hui, un seul style prend
  toutes les rues à la même largeur ; il en faut deux ou trois, avec un filtre chacun. Pas de programme à écrire.
- **La carte, dans le shader, sans éclairage** : la distance au bord de l'hexagone et l'identité du voisin donnent les traits,
  les coins et la limite ; les hachures sont une bande calculée sur la position au sol. Pour que la limite traverse les toits, le
  toit lit la même position que le sol, sur le rayon de la caméra. Autre voie, sans lire les voisins : écrire les six côtés de chaque
  tuile dans le maillage de #215.
- **Le site** : CSS courant et cinq tracés, moins de 2 Ko en tout. `mask` et `clip-path` marchent dans les navigateurs récents.

## Hypothèses, faute de mainteneur

- Le mot « Partie » est écrit à côté de l'icône : le contrat nomme ainsi ce bouton, et demande qu'il soit le plus grand.
- Le « ou » entre les deux blocs est resté, écrit en gris devant « Créer une partie ».
- Un seul parc est hachuré, celui dont je suis sûr : la capture ne distingue pas les parcs du sol.
- L'aperçu de couleur est une vraie carte de quartier. Avant d'entrer dans une partie, l'app n'a pas encore de position : ce
  serait une image fixe, teintée.

## Après le jury

Trois avis : élégance 5,5, dehors 7,9, faisabilité 6. Une seule passe de correction.

### Fait

- **La peinture** : plus de strie ni de grain. Un corps uni, un bout net en trois ou quatre brins. Les bandes de l'app ont un bord droit.
- **Les chiffres** : Roboto partout, zéro sans barre. C'était ma signature de panneau ; en pleine phrase, elle faisait technique. Deux jurés
  l'ont vu, l'idée est abandonnée.
- **Le vert menthe du jour** : la seconde barre est un vert gris (`#B3CDAD`) sur la bande, un vert moyen (`#466F4B`) sur le papier. La nuit,
  elle est éclaircie : 11,0 pour 1 sur la bande.
- **Les boutons** : 16 dp de marge, 60 dp de haut, libellé centré, pointe à droite. Google a son rectangle, son trait et son « G ».
- **Le jeu, plus calme** : la pointe reste au score et à « Partie » ; temps, nouvelle et Recentrer sont des étiquettes droites. Plus de
  hachures dans le scénario commun. Recentrer et Partie sont à 16 dp du bord. Les nombres passent de 17 à 22 dp, et à 28 dès 400 dp.
- **La ville** : c'est celle de la capture, immeuble par immeuble, sur le Jeu comme dans l'aperçu de couleur. Les rues sont revenues. La direction
  tient : la peinture et le double trait font l'essentiel.
- **Le double trait** : la règle de zoom est écrite (« Quand on dézoome »).
- **Le classement** : la couleur est à gauche du nom ; ma ligne a un fond.
- **Les Paramètres** : la flèche habituelle pour un lien sortant ; « Quitter la partie » remonte au-dessus d'Informations.
- **Les pastilles de couleur** : un trait autour des couleurs trop proches du fond, dans les deux modes. La fente du coup de pinceau ne touche
  plus les deux barres ni la croix.
- **Les bouts de barre** gardent leur forme quand la barre s'allonge, comme dans Unity.
- **En plus** : le titre de la page de suppression monte à 80 px sur ordinateur, où un grand vert restait vide ; les six tirets du code
  occupent leur champ sur le téléphone réel ; à 200 %, les titres du site ne frôlent plus le bord de leur barre.

### Refusé

- **Rendre une marge à tout, ou baisser la voix.** La pile de bandes et la grande marque sont la direction. J'ai retiré ce qui était du
  bruit (grain, chiffres, pointes en trop), pas ce qui est le sujet.
- **Retirer les branches des tuiles libres.** Sans elles, on ne sait plus où aller ; ce sont les seules marques posées hors des territoires.
- **Un fond inversé pour la ligne « Théo (toi) »**. Un aplat vert y ferait un second bouton ; les deux barres et le fond disent déjà « moi ».
- **Souligner les liens des Paramètres.** Ce sont des rangées entières de 48 dp avec une flèche, pas des mots dans une phrase.
- **« Arpendo » plus grand à 200 % sur l'Accueil.** Le nom fait déjà 48 dp dans un en-tête qui doit laisser la place au formulaire.

### Ce qui reste

- C'est encore la direction la plus voyante des six. Qui veut du calme avant tout choisira une autre.
- Un bout de barre en brins rappelle des bandeaux déjà vus ailleurs. Le lien au sentier le justifie ; il ne le rend pas unique.
- En sombre, la feuille Couleur a une tête verte ; en clair, une tête crème, parce que le vert se perdrait sur l'Accueil. C'est une exception.
- Dans le classement, la marque d'un joueur qui a peu de tuiles est un petit bout de couleur : 12 dp pour Nour.
- L'eau, les murs et les parcs restent sous le plancher d'écart aux joueurs.

## Ce que je n'ai pas pu vérifier

- Rien n'a tourné dans Unity ni sur un téléphone, et rien n'a été vu dehors, au soleil : le soleil est calculé.
- La carte vient d'une seule capture, un centre dense. Ni banlieue, ni campagne, ni vue dézoomée : la règle de zoom est un calcul.
- Le réglage des voies est imité sur l'image. Le SDK classe les rues par type, pas par largeur : quelques passages différeront.
- Le coût du shader (deux lectures de voisin par pixel), et le scintillement des traits et des hachures en mouvement.
- Le bord peint du site, répété tous les 640 px : on pourrait voir le motif revenir sur un très grand écran.
- Le fond bleuté de l'eau pour un daltonien est calculé, jamais montré à quelqu'un.
- À 461 × 1024, la carte de mes images est agrandie. Dans l'app, on verrait plus de carte, pas une carte plus grosse.
- Clavier ouvert, attente, hors ligne et bandeaux ne font pas partie des douze écrans : non dessinés.
- Les mouvements ont été écrits et non filmés ; je n'ai regardé que leur état final.
