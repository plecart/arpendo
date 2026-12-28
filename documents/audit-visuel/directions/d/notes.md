# Direction d — « Maquette »

Écrit le 27 décembre 2026, puis corrigé une fois le soir même, après l'avis du jury (élégance 6,8 ; dehors 5,7 ;
faisabilité 4,8). Ce que la correction a changé, refusé et laissé est au §9. Le mainteneur était absent : mes
hypothèses sont au §8.

## 1. Le parti pris, en trois phrases

Arpendo est ton quartier en modèle réduit, posé sur une table, que tu peins en marchant.
Chaque écran est fait de couches de carton empilées, découpées dans la courbe du signe ; la carte et
l'interface sont le même objet, une feuille n'est qu'une couche de plus qui glisse sur la maquette.
Le caractère tient à deux choses qui n'appartiennent qu'à cette direction : la **tranche**, un trait de 2 dp d'un
seul côté de chaque couche, qui dit l'épaisseur du carton sans aucune ombre ; et la **mini-maquette**, sept tuiles
avec leurs petits immeubles, qu'on retrouve nue à l'entrée et peinte au choix de la couleur.

Quelques mots employés ici :

- **Aplat** : une surface d'une seule couleur unie. **Ton** : une des cinq couleurs de carton d'un mode (clair ou sombre).
- **Couche** : un aplat au bord découpé, posé sur un autre. **Tranche** : son bord vu de côté, un trait de 2 dp.
- **Facette** : un coup de lame droit. Le bord d'une couche n'est pas une courbe lisse mais une suite de facettes.
- **Grain** : la texture du papier, une petite image répétée par-dessus les aplats.
- **Étiquette** : un petit rectangle de papier collé à un bord de l'écran (le score, le temps).
- **Jeton** : l'hexagone de carton peint qui représente un joueur. **Logement** : le trou qui attend une pièce.
- **Lèvre** : la bande de carton fixe au bas de l'écran Jeu (dernière nouvelle, bouton « Partie », attribution).
- **Apprêt** : la couche de blanc qu'on passe sur une pièce de maquette avant de la peindre.
- **Graisse** : l'épaisseur du trait d'une police (légère, normale, grasse). **Chapeau** : le premier paragraphe d'une page, écrit plus gros.
- **dp** : l'unité de taille d'Android. **Cible tactile** : la surface qui répond au doigt (48 dp au moins).
- **Contraste** : l'écart de clarté entre deux couleurs (4,5 pour lire un texte, 3 pour voir un bord).

### Ce qui la définit

| | |
|---|---|
| Le geste reconnaissable | La tranche de carton ; les anneaux du signe devenus un terrain en couches ; la mini-maquette |
| Les tons | Cinq par mode. Clair : papier `#FDFBF6`, crème `#F1EDE2`, vert-gris `#B7BFAF`, vert moyen `#6B836C`, vert `#123D1E`. Sombre : `#101310`, `#1A1E1A`, vert nuit `#112A18`, vert `#123D1E`, vert levé `#285331`. Tous sont des couleurs de marque ou leurs mélanges (vert-gris et vert moyen : le vert dans la crème ; vert nuit : le vert dans le noir ; vert levé : le vert avec 12 % du vert clair `#C9F7BE`) |
| L'échelle des textes | 12 (attribution), 13, 14, 15 à 16 (courant), 17 à 18 (noms, onglets), 20 (titre de groupe), 22 à 28 (les nombres du score et du temps, selon la largeur de l'écran), 24 à 28 (titre d'écran), 44 (le nom, sur la Connexion). Lato en trois graisses : légère pour la seule accroche, normale, grasse |
| La grille | Les couches vont d'un bord à l'autre de l'écran ; le texte et les contrôles gardent 20 dp. Tout est aligné à gauche. Trois distances : 8, 16 à 24, 40 dp |
| Le vide | Il n'y en a plus : la place libre est une couche de couleur, et sur la colline, la mini-maquette. Sur un écran plus grand, le dessin grandit (la colline, la bande, la maquette, les jetons), puis les écarts entre les groupes |
| Qui porte la couleur | Connexion et Pseudo : la colline (78 % de l'écran). Accueil : la bande de couches (un tiers). Couleur : la mini-maquette. Jeu et Partie : la carte. Site : la bande, en haut sur mobile, debout à gauche sur bureau |
| La carte | Une maquette de carton que les joueurs peignent : toits à la couleur exacte, sol et rues plus pâles mais teintés ; limites droites, tracées par-dessus les toits ; tuiles voisines à prendre apprêtées en blanc |
| Les formes | Petits contrôles à angles nets (rayon 0). Une pièce posée a sa tranche en bas ; un trou (champ, rail, logement) a la sienne en haut. Les grandes couches ont un bord découpé à la main, en facettes |

Interdits tenus : aucun pavage d'hexagones hors des tuiles du jeu (carte et mini-maquette) ; aucune courbe au trait
seul (les deux anneaux du signe sont le logo, intact) ; aucune couleur de joueur en grande surface hors de la carte et
de l'aperçu ; aucune ombre floue, aucun dégradé ; cinq tons par mode ; aucune tache qui ne vienne pas du signe ; aucune
bande droite de pleine largeur.

## 2. Ce que chaque écran change, et pourquoi

Les causes sont celles de `refutation/causes-racines.md`.

| Écran | Ce qui change | Cause visée |
|---|---|---|
| **Connexion** | Une colline de trois couches vertes, centrée sur le signe, descend du haut et couvre 78 % de l'écran. Le signe (clair sur vert) est au sommet, le nom et l'accroche dessous, alignés à gauche. Sous eux, le quartier en carton pas encore peint : la mini-maquette de l'écran Couleur, nue, large des deux tiers de l'écran. Le bouton Google et les deux liens sont posés sur la table crème, en bas, au-dessus de la barre de gestes | 1 (rien n'était peint), 3 (la colline et la maquette prennent la place libre, à 360 × 800 comme à 461 × 1024), 7 (un objet du jeu dès la première seconde) |
| **Pseudo** | La même colline, sommet en haut à droite, le titre écrit sur le vert. La même maquette nue, plus petite, et le pion posé dessus, sans couleur encore. Le champ, le verdict et « Continuer » sont groupés en bas, sous le pouce. Clavier ouvert, c'est la colline qui se tasse, pas le formulaire | 1, 3, 5 (le clavier ouvert est prévu) |
| **Accueil** | Une bande de couches en haut porte la marque et l'icône Paramètres. « Rejoindre » est sur la couche crème, « Créer » sur la couche de papier, plus basse : une découpe et sa tranche les séparent, « ou » est posé juste sous la découpe. Le champ du code devient six logements, ceux des six tuiles de l'onglet Inviter. « Rejoindre », éteint, n'a qu'un contour : un seul bouton plein à la fois. La durée choisie est en 22 dp gras, l'encart de fin de partie en 15 dp | 1, 3, 4 (deux groupes de poids différents), 6 (bord du champ à 5,4 pour 1) |
| **Couleur** | La feuille est une couche de papier au haut découpé, haute comme son contenu. L'aperçu est la mini-maquette, peinte : toits à la couleur, sol plus pâle, bande plus foncée au bord, socle avec sa tranche. Les dix pastilles sont dix jetons hexagonaux dans leur boîte (48 × 56 dp visibles, dans une case de 64) : la choisie se lève (contour d'encre, coche), les deux prises ne laissent que leur logement vide, un reste de leur couleur au fond et une barre en travers | 1 (l'aperçu faisait 0,67 % de l'écran), 3 (plus de trou sous les pastilles), 7 (on choisit un hexagone, on possède des hexagones) |
| **Jeu** | La carte est pleine. Le score et le temps sont deux étiquettes de papier collées dans les coins du haut ; la barre d'état du système est posée sur leur papier, leurs nombres sont en 22 dp (28 dp sur un écran de 461 dp). La variation « +100 » est une petite étiquette **sous** le score. Sur la carte, chaque limite est droite, par-dessus les toits : une bande plus soutenue à l'intérieur (6 dp chez moi, 4 dp chez les autres) et, entre deux joueurs, un trait de découpe de 3 dp, blanc en clair, noir en sombre. Les tuiles libres qui touchent mon territoire sont apprêtées en blanc, avec leur contour : c'est là qu'on peut aller. En bas, la lèvre, une bande de carton fixe : la dernière nouvelle, le bouton « Partie » (icône et mot), et au pied l'attribution Mapbox en 12 dp sur son papier. « Recentrer » est un carré de 48 dp, cerné, au-dessus. Aucun grain sur la carte | 2, 5 (la feuille ne sort plus de nulle part), 6 (rien ne flotte sans fond ; en sombre, toute pièce a une tranche claire à 5,6 pour 1 du sol), 7 |
| **Partie · Joueurs** | Deux couches de carton, et deux onglets de carton côte à côte, hauts de 48 dp : l'onglet ouvert est un morceau de la couche de devant (même papier, sa tranche en haut, un bord coupé de biais), l'autre est écrit sur la couche de derrière. Le joueur est un jeton hexagonal. La ligne « Théo (toi) » est une étiquette, la même que celle du score sur la carte. Aucun filet | 4, 6, 7 |
| **Partie · Inviter** | L'onglet « Inviter » passe devant. Le code est le sujet : six tuiles de carton, une lettre chacune (police à largeur fixe gardée). « Copier le code » plein, « Partager » en contour | 1, 4 |
| **Paramètres** | Une couche plus haute, par-dessus la carte voilée. L'identité est une étiquette (jeton, pseudo, compte). Les trois intertitres (« Permissions », « Informations », « Cette partie ») ont un seul style : 14 dp gras, gris. « Cette partie » est sur une couche plus basse, séparée par une découpe : la portée de ce qu'on va détruire se voit. « Quitter la partie » est le seul rouge | 4, 6 |
| **CGU, mobile** | En tête, une bande de couches avec le logo clair sur vert. Titre en 34 px, date en 14 px gris, premier paragraphe en chapeau (20 px, graisse normale), 48 px avant chaque section, liens soulignés en gras. Le titre se réduit plutôt que de couper un mot, même à 200 % | 1 (le site n'avait ni signe ni couleur), 4 |
| **CGU, bureau** | La même bande, debout : elle occupe le tiers gauche, le haut et le bas de la page la coupent, et elle reste en place pendant qu'on lit. Le logo est dans sa partie la plus large. Le texte occupe une colonne de 650 px à droite. Titre en 52 px | 1, 3 |
| **Suppression** | Les conséquences sont réunies sur une étiquette de papier ; la phrase sans retour, « Ton compte est effacé immédiatement. », est le seul rouge de la page. 48 px séparent lire et agir. Le champ est un trou, comme dans l'app. Après la suppression (vignette en bas de la planche), « Ton compte Arpendo a été supprimé. » prend la place du titre, dans l'étiquette | 4, 5 |

**À 461 × 1024.** La colline de la Connexion et du Pseudo grandit avec l'écran, la maquette aussi. Sur l'Accueil, la
place en plus va pour un peu plus de la moitié à la bande (le signe passe de 68 à 113 dp, le nom de 30 à 40) et pour
le reste aux écarts entre les groupes. Les feuilles prennent la hauteur de leur contenu : la mini-maquette, les jetons
(de 64 à 71 dp), les tuiles du code et les lignes des joueurs grandissent, la carte garde le reste. Les nombres du
score passent de 22 à 28 dp.

**À 200 %.** Tout se replie sans coupure, la page défile. Le rayon de la colline se calcule sur le texte : la couche
qui le porte le contient toujours en entier. Sur l'écran Jeu, l'étiquette du temps passe sous celle du score.

**Le mode sombre** est dessiné, pas inversé. Il n'a qu'une famille de vert, celle du vert de marque `#123D1E` : la
colline va du vert nuit, en bas, au vert levé, en haut, et sa couche la plus large est la plus claire ; il n'y a plus
de tache claire derrière le signe, qui passe au vert clair `#C9F7BE`. Les feuilles et les étiquettes posées sur la
carte sont dans ce même vert `#123D1E`, pour se détacher du sol presque noir. La tranche change de sens : en clair
c'est un trait plus foncé, en sombre un trait plus clair, comme un bord qui prend la lumière ; les jetons suivent la
même règle.

**Le mouvement.** Les couches glissent l'une après l'autre : 620 ms chacune, 90 ms d'écart, départ et arrivée doux. De la
Connexion à l'Accueil, le signe ne saute plus : il suit la couche du sommet, qui rétrécit en bande (vignette animée en
bas de la planche ; `direction.html#mouvement=0.5` la fige à mi-course). Une feuille monte en 420 ms, la couche de
derrière d'abord. Une étiquette entre par son bord en 260 ms. Sur la planche, les textes se relaient par un fondu
rapide : dans l'app, ils voyageraient avec leur couche. Tout respecte « réduire les animations » du système : l'état
final s'affiche alors directement. Durées à caler sur les jetons de la spec UX §1.6.

## 3. Les règles transgressées

| Règle | Document et § | Ce qu'on gagne | Ce qu'on perd | Variante si la lisibilité y perd |
|---|---|---|---|---|
| « Aucune surface pleine autre que la carte, aucun bloc de couleur » | `03-identite-visuelle.md` §1 et §0.1 | La fadeur disparaît : une masse verte par écran sans carte (essai 1 + 6 de l'expérience) | Le « beaucoup de blanc » de « Relevé » | La colline en deux tons seulement (crème et vert-gris), le nom en vert sur crème |
| Le relief limité à l'écran Pseudo ; aucune illustration à la Connexion | Spec UX §1.8, §4 ; journal §18.19 | Un décor commun, tiré du signe, de la Connexion au site ; un objet du jeu, la maquette nue, dès l'entrée | Un dessin de plus sur deux écrans | La colline seule, sans maquette |
| Police système (Roboto), échelle de 12 à 24 dp | Spec UX §1.2 ; identité §1.3 ; questionnaire, duel 1 | Lato est plus ronde et plus chaude ; trois graisses donnent trois rangs ; des nombres de 22 à 28 dp sur la carte | Une police à embarquer (trois fichiers, 1,8 Mo) ; le duel 1 est retourné ; ses lettres liées (« ti », « fi ») ne s'afficheront pas dans l'app | Deux graisses (l'accroche en normale) ; ou garder Roboto : les couches portent seules le caractère |
| Rayons de 8, 16, 28 dp et « ∞ » ; trois hauteurs d'ombre | Spec UX §1.3 | Angles nets (duel 2), une seule règle pour ce qui est posé : la tranche | L'air « Android » familier | Rayon de 2 dp sur les boutons si l'angle vif paraît dur au doigt |
| Bouton désactivé en fond plein ; bord du champ en `outline` ; champ du code d'un seul tenant | Spec UX §1.9, §5.2 | Un seul bouton plein à la fois ; bord du champ à 5,4 pour 1 ; six logements qui rappellent les six tuiles du code | Un champ moins standard (à tester au clavier) | Un champ d'un seul tenant, six traits au fond |
| Feuille à hauteur fixe de 55 %, coins de 28 dp | Spec UX §2.5 | Plus de trou sous le contenu ; le haut est une découpe | La feuille Couleur monte à 63 % de l'écran à 360 × 800 (58 % à 461 × 1024) | Plafond à 55 % et défilement dans la feuille |
| Barre d'onglets de 48 dp, soulignée, dans la feuille Partie | Spec UX §7.4 | Les deux noms restent côte à côte, mais ce sont deux onglets de carton : l'ouvert fait corps avec sa couche | Le soulignement Material | Revenir au soulignement de 2 dp sous l'onglet ouvert |
| Header en deux puces flottantes arrondies ; pastille de variation sur le score | Spec UX §7.1 | Deux étiquettes collées dans les coins, qui portent la barre d'état : l'heure n'est plus perdue sur la carte ; la variation ne cache plus le score | 12 dp de marge autour des puces ; 66 dp de carte en haut dans les deux coins | Étiquettes de 56 dp, nombres en 20 dp |
| Bouton « Partie » rond, icône seule ; pile d'activité de quatre lignes ; attribution posée sur la carte | Spec UX §7.2 et §7.2.1 ; `Attribution.uss` | Le geste principal a un nom et une place sous le pouce ; une seule nouvelle, la dernière ; l'attribution est assise sur un papier opaque, encre pleine | Environ 120 dp de carte en bas, barre de gestes comprise ; trois nouvelles de moins à l'écran (elles restent dans la modale Activité) ; l'attribution n'est plus sur la carte même (à vérifier, §8) | Lèvre réduite à 72 dp, sans la nouvelle |
| Routes en blanc pur, opaques, par-dessus les tuiles ; parcs de la couleur du sol | Spec UX §3.2 ; cadrage §7.2 | Un territoire tient en une masse ; l'eau et les parcs se distinguent | Le fond n'est plus neutre au sens du §3.2 : l'écart avec les dix couleurs est à recalculer | Rues teintées à 25 % au lieu de 40 % |
| Contour unique de 1 dp à 25 % ; aucune tuile libre dessinée | Spec UX §3.3 | La limite se relit en hexagone (droite, par-dessus les toits) ; deux joueurs sont séparés par un trait franc de 3 dp ; le mien se reconnaît (bande de 6 dp) ; on voit où aller (tuiles apprêtées) | Plus de traits sur la carte ; des tuiles libres dessinées, sur une couronne | Apprêt sans contour |
| Marqueur coupé en deux couleurs | Spec UX §3.4.1 ; identité §1.6 | La capsule reste claire sur toutes les couleurs ; la couleur est sur le socle, cerné d'encre et de crème | Un objet 3D à refaire (#214) | — |
| Disques pour choisir, aperçu de trois hexagones ; couleur prise affichée en disque atténué | Spec UX §5.3 | Une seule forme pour « joueur » ; l'aperçu montre ce qu'on aura sur la carte ; une couleur prise est un logement vide et barré, lisible sans la couleur | Un dessin de plus à produire (voir §6) | Trois tuiles au lieu de sept |
| Jeu d'icônes Phosphor tel quel | Spec UX §1.8 | Icônes à angles nets ; l'écrou des Paramètres a l'hexagone du signe au centre | Sept icônes à redessiner | Garder Phosphor en trait de 2 dp |
| Couleurs de chrome : `surface`, `outline`… un emploi par jeton ; en sombre, conteneurs en `#23331F` | Spec UX §1.5 ; identité §1.4 | Cinq tons nommés par leur rôle dans la pile ; en sombre, une seule famille de vert | Deux mélanges nouveaux par mode ; le vert de marque `#123D1E` employé aussi en sombre ; `#23331F` n'est plus employé | Feuilles sombres en vert nuit `#112A18` (texte secondaire à 5,7 pour 1 au lieu de 4,6) |
| Le site sans image ni signe, colonne unique | `infra/site/site.css` ; identité §1.5 | Les pages sont celles du jeu ; le bureau emploie son tiers libre | Une image de grain (72 Ko), deux images vectorielles fixes et une police à servir | Bande de tête seule, sans grain |
| Apostrophes droites | `Textes.cs`, `infra/site/*.html` | Apostrophes courbes partout (correction rapide n° 23) | Rien | — |
| « Dense » (duel 4) ; refus du relief (duel 10 et rejet 2.2) | Questionnaire | Les tons empilés et la maquette suggèrent un relief sans une seule ombre | Les écrans d'entrée sont peu denses | — |

## 4. Les § à amender si cette direction est retenue

- `03-identite-visuelle.md` : §0.1 et §1 (la phrase « aucun bloc de couleur »), §1.3 (typographie), §1.4 (jetons), §1.5
  (logo clair sur vert, usage hors app), §1.6 (marqueur).
- `02-specification-ux.md` : §0 (règle pour un écran plus grand que 360 × 800), §1.2, §1.3, §1.5, §1.6 (durées des
  couches), §1.8, §1.9, §2.5, §3.2, §3.3, §3.4.1, §4, §4.1, §5 à §5.3, §7.1, §7.2, §7.2.1, §7.4, §8.
- `01-cadrage.md` §7.2 (la rue ne passe plus en blanc opaque par-dessus un territoire).
- `journal-decisions-ux.md` §18.12 (la transition du logo, enfin dessinée) et §18.19.

Rien n'a été modifié : c'est au mainteneur de décider, par la voie prévue.

## 5. Les issues ouvertes touchées

| Issue | Ce que la direction y change |
|---|---|
| #215 — couche des tuiles, toits à la couleur du territoire et capture animée | Tout le rendu des territoires : sol et rues teintés ; limites tracées droit, après les immeubles ; trait de découpe entre deux joueurs ; apprêt des tuiles voisines ; parcs, eau |
| #214 — écran Jeu en partie, header et marqueur | Deux étiquettes dans les coins du haut, sous la barre d'état, nombres de 22 à 28 dp ; pion sur socle |
| #213 — caméra suivie ou libre et bouton « Recentrer » | Le bouton devient un carré de papier cerné, avec sa tranche. Ses gestes ne changent pas |
| #230 — la partie sur la carte, score vivant et onglet Joueurs | Variation sous le score ; ligne « toi » en étiquette ; jetons |
| #194 — feuille « Partie », onglets Inviter et Joueurs | Deux onglets de carton côte à côte ; code en six tuiles. Sur l'écran Jeu, la lèvre est une bande fixe, sans geste : la feuille garde ses deux états, ouverte ou fermée |
| #191 — modale Paramètres | Couche haute, identité en étiquette, bloc « Cette partie » sur sa couche |
| #193 — départ définitif depuis les Paramètres | Place et forme de « Quitter la partie » |
| #229 et #231 — permissions, carte masquée ; capture immédiate et ses explications | Rien n'est dessiné ici : ni les bandeaux (ils deviendraient une étiquette de pleine largeur sous la barre d'état), ni le délai de reprise d'une tuile |

## 6. La faisabilité

**UI Toolkit (Unity 6.3).**

- **Les couches.** Un `VisualElement` qui dessine dans `generateVisualContent` avec `Painter2D` : le même polygone deux
  fois, d'abord dans la couleur de la tranche, décalé de 2 dp, puis dans le ton. La courbe est celle du signe (96
  points), agrandie et tournée ; le coup de lame n'en garde qu'un point sur deux à quatre, avec une graine fixe. Six
  couches au plus par écran, environ 200 sommets pour une colline de trois couches : négligeable.
- **La tranche des contrôles.** USS n'a pas d'ombre : c'est un `border-bottom-width: 2px` plus foncé sur une pièce, un
  `border-top-width: 4px` sur un trou. Aucune image.
- **Le grain.** Une image de 256 px (`grain.png`, 72 Ko) répétée sur un seul élément posé par-dessus les fonds, qui ne
  prend pas le toucher. Opacité 0,42 en clair, 0,36 en sombre. **Jamais sur la carte.**
- **Les étiquettes** : un rectangle dont un bout est coupé de biais de 3 à 5 dp ; `Painter2D`, ou une image en neuf
  tranches (une image dont seuls les bords gardent leur dessin quand on l'étire).
- **La lèvre** : un élément fixe au bas de l'écran Jeu, sans geste ni position intermédiaire. Le bouton « Partie » ouvre
  `FeuilleModale` telle qu'elle est aujourd'hui.
- **Les onglets** : deux boutons dans une rangée. L'ouvert prend le papier de la couche de devant et une bordure de 2 dp
  en haut ; pour le lecteur d'écran, ce sont deux onglets ordinaires.
- **La mini-maquette** : un seul dessin pour trois écrans. Quatre images superposées, chacune d'une seule teinte (sol,
  bande, murs, toits), teintées en USS (`-unity-background-image-tint-color`) : carton sur la Connexion et le Pseudo,
  couleur du joueur sur l'écran Couleur. Ni seconde caméra ni tracé à l'exécution. À défaut, `Painter2D` (166
  polygones sur la planche).
- **Les jetons, les pastilles, les icônes** : des images vectorielles teintées, ou `Painter2D`.
- **Les polices** : trois fichiers Lato (OFL 1.1), 587 à 603 Ko chacun ; Roboto Medium reste pour le nom du logo et le
  bouton Google, Roboto Mono pour le code. Le jury compte 1,1 Mo par `FontAsset` : la variante à deux graisses en
  épargne un. Dans la planche, les lettres liées sont coupées sur les écrans d'app, pour ne pas promettre ce que
  l'app n'affichera pas.
- **Les six logements** : un seul `TextField` invisible, six `Label` qui affichent ses caractères.
- **Le mouvement** : interpoler le centre, le rayon et la rotation de chaque couche, puis `MarkDirtyRepaint()`.

**Le site.** Dans la planche, un script dessine la bande ; sur le site, la règle de sécurité des pages interdit les
scripts, et il n'en faut pas : la bande de tête et la bande debout sont **deux images vectorielles fixes**, à exporter
une fois (la première s'étire en largeur, la seconde est fixée à gauche). Le grain est un fond d'image répété.

**La carte, dans un shader URP sans éclairage.** Recette dans `faire_carte.py`, à partir de `outils/carte.py`.

- Cinq aplats par surface : sol `#D6D0BE`, rue `#E8E3D5`, toit `#F5F1E7`, mur `#BDB7A4`, eau `#A9B3BD` ; parc
  `#AEB4A0` (couche « landuse » des tuiles Mapbox).
- Territoire : `lerp` entre l'aplat et la couleur du joueur, avec une part par surface (toit 1, sol 0,64, rue 0,40,
  eau 0,50 ; mur = couleur × 0,70).
- Limites : les six côtés de chaque tuile sont ajoutés au maillage des tuiles (#215), en rubans. Ceux qui bordent un
  territoire sont dessinés **après** les immeubles, sans test de profondeur : c'est ce qui les garde droits par-dessus
  les toits. Ruban intérieur de 6 dp pour le joueur, 4 dp pour les autres ; entre deux joueurs, un ruban de 3 dp à
  cheval sur le côté (papier en clair, presque noir en sombre). Aucune lecture de voisin dans le shader.
- Apprêt : les tuiles libres qui touchent le territoire du joueur (une seule couronne) portent un drapeau dans la
  couleur de leurs sommets ; le shader y mêle du blanc (sol 0,52, rue 0,62, toit 0,90 en clair) et leur contour est un
  ruban de plus. Plus aucun joint entre les autres tuiles libres.
- Un trait léger sépare les tuiles d'un même joueur, au sol seulement.
- Berge de l'eau : le maillage de l'eau dessiné deux fois, décalé de 2 dp.
- En sombre, la bande s'éclaircit de 30 % vers le crème au lieu de foncer (les couleurs foncées ne font plus un trou).

## 7. Ce qui a été mesuré

- **Contrastes** : `python mesurer_contrastes.py`, qui lit les tons dans `style.css`. 67 paires, aucune sous son seuil.
  Les plus basses : tranche d'une étiquette contre un toit libre 3,55 (seuil 3) ; étiquette contre le magenta 3,68 ;
  tranche d'une étiquette sombre 4,11 ; tranche du jeton prune en sombre 4,13 ; texte secondaire sur une feuille
  sombre 4,60 (seuil 4,5) ; sous-titre du Pseudo en sombre 4,82. Un repère hors seuil : la face d'une étiquette sombre
  contre le bleu vaut 2,73 ; c'est sa tranche claire (5,6 contre le sol) qui fait le bord.
- **Mise en page** : `python mesurer_ecrans.py`, 64 cas (8 écrans d'app × 2 modes × 3 formats, 4 pages × 2 modes × 2
  tailles de police), aucun souci : aucun écran d'app plus haut que sa fenêtre à 100 %, aucun texte hors de la largeur
  ou rogné, aucun mot coupé, rien sous la barre d'état ni sous la barre de gestes, aucune cible sous 48 dp. L'outil ne
  voit pas deux éléments qui se recouvrent : cela s'est regardé sur les images.
- **Captures** : 24 à 360 × 800 et aux tailles du site, 16 à 461 × 1024, 24 à 200 %, toutes refaites après le dernier
  assemblage et toutes regardées.
- **Part de vert** (captures claires, chaque point rangé dans le ton le plus proche, boutons compris) : couches vertes
  78 % de la Connexion et du Pseudo, 39 % de l'Accueil, 25 % de la première vue des CGU sur mobile, 35 % sur bureau.

## 8. Hypothèses, et ce qui n'a pas pu être vérifié

Hypothèses, toutes réversibles :

1. Le nom « Arpendo » garde Roboto Medium : c'est le tracé du logo (`logo-arpendo.svg` l'écrit ainsi). Tout le reste
   est en Lato, y compris l'accroche.
2. Lato n'est pas à l'adresse donnée par le contrat mais dans `C:/Windows/Fonts/` (fichiers `LatoWeb-*.ttf`, installés
   par l'utilisateur, licence OFL). Les trois graisses sont copiées dans `polices/`.
3. La page de suppression est montrée mot écrit, bouton Google visible.
4. Le bouton « Partie » reçoit son mot ; une seule nouvelle est montrée sur la carte.
5. L'aperçu a sept tuiles (le parti pris le demande), pas trois.
6. La maquette nue de la Connexion et du Pseudo, et le pion posé dessus, sont un décor fait d'objets du jeu : ils
   n'ajoutent ni fonction ni information.
7. La lèvre de l'écran Jeu est une bande fixe, pas une feuille à demi sortie.
8. L'attribution Mapbox est au pied de la lèvre, sur son papier, et son logo est en encre unie (sombre en clair, crème
   en sombre) ; le tracé vient de la capture sombre du téléphone.
9. En sombre, les feuilles prennent le vert de marque `#123D1E` à la place du `#23331F` de la spec.
10. Le square de la place des Vosges est placé à la main sur la carte, et deux zones que l'interface cachait sur la
    capture sont recopiées en miroir : la capture ne donne ni les parcs ni ces zones.

Non vérifié :

- Rien n'a été essayé dans Unity : ni `Painter2D`, ni le grain répété, ni les rubans tracés après les immeubles.
- Le mouvement n'a été vu qu'en images fixes, jamais en continu ni sur un téléphone.
- La carte n'existe que sur un lieu, la place de la République. Banlieue, campagne et vue dézoomée restent à voir.
- Dehors, en plein soleil : aucun essai. Le jury mesurait la limite entre 1,3 et 1,5 ; elle a maintenant un trait franc, mais
  je n'ai pas refait sa mesure.
- Les daltoniens : le parc vert-gris contre l'émeraude et le pomme, les tons de la colline, l'émeraude sur une feuille
  sombre (sa tranche claire fait le bord).
- Les conditions de Mapbox : une attribution posée sur une bande au pied de la carte, et un logo recoloré.
- Les six logements avec le clavier, le collage d'un code et un lecteur d'écran.
- Les états d'erreur, d'attente, de bandeau et de délai de reprise ne sont pas dessinés.
- Le coût en blocs de travail : je n'ai pas refait l'estimation du jury (6,5 blocs).

## 9. Après le jury

Une seule passe de correction, le 27 décembre au soir. Ordre suivi : lisibilité, texte coupé et contrat ; puis
finition ; puis caractère.

### Fait

| Demande | Juré | Ce qui a été fait |
|---|---|---|
| Connexion à 360 × 800 : liens sous la barre de gestes, barre disparue | dehors, faisabilité | Les couches de la colline se resserrent avant de pousser le bas : l'écran fait 800 dp, la barre de gestes est là, les liens sont au-dessus. Le lien « CGU » fait 48 dp de large |
| Titre des CGU coupé au milieu d'un mot à 200 % | dehors | Le titre se réduit à la largeur de la colonne ; l'adresse de contact, qui sortait de la page à 200 %, peut passer à la ligne avant « @ » |
| Limites illisibles, joueurs qui se fondent | élégance, dehors | Limites droites par-dessus les toits ; trait de découpe de 3 dp entre deux joueurs, en plus de la bande intérieure |
| On ne voit pas où aller | dehors | Tuiles libres voisines apprêtées en blanc, sur une couronne |
| Score en 16 dp | dehors | Nombres en 22 dp, 28 dp à 461 dp de large |
| Heure perdue sur la carte | élégance, dehors | Score et temps dans les coins du haut : la barre d'état est sur leur papier, leur texte commence sous elle |
| Attribution au milieu de la carte, en 10 dp, logo pâle | les trois | Au pied de la lèvre, 12 dp, encre pleine ; logo détouré à neuf, plein |
| « Recentrer » sans contour | dehors | Carré cerné de 1,5 dp |
| Couleur prise réduite à un point ; jetons petits | dehors | Logement barré ; jetons de 48 × 56 dp visibles |
| Chapeau des pages en graisse légère | dehors | Graisse normale |
| Trois styles d'intertitre dans les Paramètres | élégance | Un seul |
| Onglet fermé peu lisible | élégance, faisabilité | Deux onglets de carton côte à côte |
| Feuille qui dépasse au repos | faisabilité | La lèvre est une bande fixe, sans geste |
| Grain sur la carte, joints jusqu'à la septième couronne | faisabilité | Plus de grain sur la carte ; joints réduits à la couronne apprêtée |
| Colline du site dessinée par un script | faisabilité | Deux images vectorielles fixes sur le site (à exporter : voir « Ce qui reste ») |
| Pages de bureau : trois cercles en cible | élégance | Plus de colline : la bande du mobile, debout, coupée par le haut et le bas de la page |
| Mode sombre terne, tache claire derrière le signe | élégance | Une seule famille de vert ; la couche la plus large est la plus claire ; feuilles et étiquettes dans le même vert ; cinq tons au lieu de six |
| Plage de vert uni sur la Connexion et le Pseudo | élégance | La mini-maquette, nue, y entre ; sur le Pseudo, le pion est posé dessus |

Ce que la correction avait cassé, et qui est réparé : la barre d'état passait sur les nombres du score ; à 200 %, la
nouvelle touchait le bord de la lèvre, l'accroche de l'Accueil touchait le bord de la bande, et le pion se lisait comme
un chiffre à côté du temps ; à 461 dp, la feuille Couleur coupait en deux le titre de l'écran de derrière.

### Refusé

| Demande | Pourquoi |
|---|---|
| Aperçu de couleur : trois tuiles à plat au lieu de sept en volume (faisabilité) | La mini-maquette est le seul objet que cette direction ne partage avec aucune autre, et le juré de l'élégance la tient pour le plus charmant de l'audit. Elle sert maintenant sur trois écrans, et le §6 donne une façon de la faire sans caméra ni tracé : quatre images teintées |
| « Un seul vert profond » en sombre, pris à la lettre (élégance) | Un aplat unique supprimerait les couches, qui sont le parti pris. Il y a une seule famille de vert, en trois tons ; l'olive et la tache claire, eux, sont partis |
| Le nom du logo en Lato (élégance : « logotype Roboto à côté ») | Le contrat garde le tracé du logo intact, et le logo écrit son nom en Roboto Medium. Si le mainteneur accepte de redessiner le logo, le nom passe en Lato grasse et il ne reste qu'une famille |
| Tireté à ma couleur sur les tuiles à prendre (dehors, une des deux options) | J'ai pris l'autre option, le fond pâli, dans le vocabulaire de la maquette : l'apprêt. Un tireté est un trait seul, que cette direction s'interdit |
| Nommer les dix couleurs à l'écran (dehors) | Dix mots de plus : l'audit n'ajoute aucun texte. Les noms existent pour le lecteur d'écran |
| Les emprunts proposés : l'hexagone dont la taille dit le territoire, le trait long comme le score, l'en-tête qui prend la couleur choisie, le cadre en marge de carte | Ce sont les signatures d'autres directions |
| La maquette « en grand », coupée par le bord de l'écran | Elle occupe les deux tiers de la largeur et reste entière : plus grande, la Connexion ne tient plus dans 800 dp, et un sujet coupé par le bord est la mise en page d'une autre direction |

### Ce qui reste

- **Le caractère reste le plus discret des six.** La maquette et la tranche sont à elle ; l'Accueil et la tête du site
  restent, en vignette, une bande verte au bord découpé, qu'on a vue ailleurs. Vert, crème et grain sont la palette de
  marque : l'air « nature » ne part pas, les facettes et la maquette l'éloignent seulement du gabarit.
- **Le coût reste le plus haut.** Deux onglets, une lèvre, six logements, une police, une couche de parcs, des rubans
  sur la carte, et une maquette de plus sur deux écrans. La lèvre fixe et les quatre images teintées en retirent une
  part, que je n'ai pas chiffrée.
- **Le soleil n'est pas mesuré.** Entre mon territoire et une tuile libre, il n'y a pas de trait de découpe : la bande
  de 6 dp et l'apprêt blanc font la limite.
- **Les jetons font 48 dp de large**, pas 56 : un hexagone pointe en haut de 56 dp de haut. Cinq jetons de 56 dp de
  large tiendraient ; la feuille monterait d'environ 20 dp.
- **À 200 %**, les onglets et l'icône Paramètres se rangent sur deux lignes, et la carte visible au-dessus de la
  feuille Partie ne fait plus qu'environ 200 dp de haut, dont l'étiquette du temps prend la moitié : le pion y est
  déplacé à la main sur la planche.
- **Les deux images vectorielles du site ne sont pas exportées** : la planche les dessine encore par script.
- **Le logo Mapbox vient d'une capture d'écran** : dans l'app, il faudra celui du SDK.
- Le parc posé à la main et les deux zones en miroir de la carte sont toujours là (§8, hypothèse 10).

## 10. Les fichiers

| Fichier | Rôle |
|---|---|
| `source.html`, `style.css`, `script.js`, `cgu.frag.html`, `suppression.frag.html` | La source ; `python outils/assembler.py directions/d/source.html directions/d/direction.html` |
| `direction.html` | Le fichier rendu, autonome (3,9 Mo) |
| `faire_carte.py` → `carte-clair.webp`, `carte-sombre.webp` | La carte (`--png` pour la regarder) |
| `faire_ressources.py` → `grain.png`, `mapbox-clair.png`, `mapbox-sombre.png` | Le grain et le logo Mapbox détouré |
| `mesurer_contrastes.py` | Les contrastes, paire par paire, d'après `style.css` |
| `mesurer_ecrans.py` | La mise en page des 64 cas, dans Chrome sans fenêtre |
| `polices/` | Lato Light, Regular, Bold |
