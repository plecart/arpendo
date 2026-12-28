# Direction a — Relevé, la carte dépliée

## Le parti pris

Relevé promettait une carte de randonnée ; il n'en a livré que le papier blanc. Cette direction garde le
papier, le trait et Roboto, et ajoute ce qui manquait : **la couverture** (un vert sombre plein, avec un vrai
relief) et **une carte vraiment dessinée**. D'écran en écran la carte se déplie : fermée à la Connexion, à
moitié ouverte au Pseudo, ouverte à l'Accueil, puis on est dessus.

**Le geste reconnaissable, en deux moitiés.** Hors de la carte, le relief part toujours de ce qui compte sur
l'écran : le signe, l'hexagone, le code. Sur la carte, un territoire est bordé comme un rivage sur une
carte ancienne : un bord franc, puis des filets qui s'espacent vers l'intérieur. C'est la même idée des deux
côtés, des lignes qui se referment sur un hexagone, soit exactement ce que dessine le logo.

Quelques mots, une fois pour toutes :

- **courbe de niveau** : la ligne qui relie les points de même altitude sur une carte ;
- **courbes éclairées** : une courbe épaisse et claire du côté de la lumière, épaisse et foncée à l'opposé,
  fine entre les deux. Le relief se voit sans dégradé ni ombre. Procédé de cartographe (Tanaka, 1950) ;
- **terrain plat** : une zone du relief sans aucune courbe. C'est là que se posent les mots ;
- **hachure** : des traits parallèles et serrés. Sur une carte, elle dit « zone fermée » ;
- **graisse** : l'épaisseur des lettres, de 400 (texte) à 700 (gras) ;
- **contraste** : l'écart de clarté entre deux couleurs. 4,5 pour lire un texte, 3 pour voir un objet utile ;
- **ΔE** : l'écart entre deux couleurs tel que l'œil le perçoit. La spec en demande 15 au moins.

## Le système

| | Choix |
|---|---|
| Tailles | 12 (mention Mapbox), 14 (fraîcheur, durées du curseur), 16 (texte), 18 (onglets, pseudos), 20 (petit titre), 24 (titre de bloc, score ; 28 pour le score dès 411 dp de large), 32 (titre d'écran), 39 à 51 (titre du pseudo). Le nom, à la Connexion, a la largeur du bouton : 84 à 110 |
| Voix | Deux voix qui s'opposent : 700 serré pour les titres et les nombres, 400 pour le texte. 500 et 600 pour les seules commandes. Le nom « Arpendo » reste en 500 : c'est le logotype |
| Relief | Deux forces : plein quand il est le seul sujet (Connexion, Pseudo, Inviter), deux tons du même vert ailleurs. Aucun relief dans Paramètres |
| Écarts | 8 à l'intérieur d'un groupe, 16 au bord, 24 à 60 entre deux groupes. Seuls ces derniers grandissent |
| Coins | 0 pour une couverture ou une feuille, 4 pour ce qui se touche. Plus aucun rond : « joueur » s'écrit en hexagone partout |
| Traits | Trois forces : 1 px `#C7C3B5` pour séparer, 1,5 px `#5C6157` pour un champ, 1,5 px encre pour le **cadre** de la carte |
| Sombre | Couverture `#0E2B17` (mélange de `#123D1E` et `#101310`), signe et courbes en `#C9F7BE`. Sur la carte, tout s'inverse : rues plus sombres que le territoire, bords plus clairs que leur couleur |

**Où va la place en plus** (461 × 1024). À la couverture, donc au dessin, pour Connexion, Pseudo et Accueil ; à
l'aperçu de carte pour Couleur ; à la vraie carte pour Partie et Paramètres. Les écarts entre groupes en
prennent une part, plafonnée. Aucun blanc ne s'étire seul.

## Écran par écran

| Écran | Ce qui change | Cause visée |
|---|---|---|
| **Connexion** | Couverture pleine, au lieu de 91 % de beige. Le signe est le sommet, cadré de près. Le nom est aussi large que le bouton, sur un terrain plat : aucune courbe ne le touche. Le bouton Google est le grand objet clair, de jour comme de nuit (en sombre, le thème neutre de Google, `#F2F2F2`) | 1, 3 |
| **Pseudo** | Même relief ; un hexagone nu à la place du signe. Le titre a la largeur du champ. « Continuer » remonte sous le champ : plus de trou de 300 dp | 1, 3 |
| **Accueil** | Couverture en tête, relief éteint ; formulaire sur papier. Champ et « Rejoindre » sur une ligne ; éteint, le bouton est un simple fond pâle : un seul bouton plein. Le curseur est une **réglette graduée** : pleine jusqu'au pouce, vide après, une encoche par durée. Les durées s'écrivent en 14 sur une ligne. Date de fin en gras | 1, 3, 4, 7 |
| **Couleur** | La feuille remplace le formulaire et s'arrête au bas de la couverture. L'aperçu devient une bande de vraie carte, de bord à bord. Dix hexagones en quinconce ; une couleur prise est hachurée dans sa propre couleur | 1, 3, 7 |
| **Jeu** | L'interface est la **marge** de la feuille : un cadre à l'encre, trois onglets de papier (score, temps, nouvelle) et la légende Mapbox tout en bas. Hexagones et points l'un sous l'autre, dans le même corps que le temps restant. Le « +100 » pend sous le score. « Partie » est le gros geste, « Recentrer » le petit | 2, 4, 6 |
| **Partie, Joueurs** | Pas de voile : la carte reste vive au-dessus. Pastilles dessinées comme les territoires. **Ma ligne est un morceau de mon territoire** : elle en a le bord franc et le filet, d'un bord à l'autre de l'écran | 1, 6, 7 |
| **Partie, Inviter** | Le code est un sommet : il a son propre relief, un plateau à sa mesure, et les pentes autour | 1, 4 |
| **Paramètres** | En tête, mon hexagone sur un aplat de papier foncé. « Quitter la partie » isolé sous un filet | 1, 4 |
| **CGU, suppression** | Mobile : couverture avec le logo et le titre. Bureau : la couverture occupe le tiers gauche, reste quand on défile, et reprend la composition de la Connexion (le signe en grand, les mots dessous) ; elle remplace les deux vides de 432 px. Premier paragraphe plus grand, 48 px avant chaque section. Suppression : une seule phrase en rouge, « Ton compte est effacé immédiatement. » | 1, 3, 4 |

**La carte.** Le fond a retrouvé des écarts : rue contre mur 1,8 (contre 1,47 pour toute la carte). Dans un
territoire, **rue et sol ont la même teinte**, celle du joueur, éclaircie en clair, assombrie en sombre : les
terre-pleins des boulevards disparaissent d'eux-mêmes et le territoire bleu ne se casse plus en 37 morceaux.
La ville est celle du téléphone, sans retouche. Les bords passent **par-dessus** rues et immeubles, droits. Un trait clair
entoure le mien. Une tuile libre qui touche mon territoire est un **blanc de la carte**, bordé d'un tireté à ma
couleur : sur une carte, un tireté dit « limite pas encore fixée ». C'est elle qui donne envie d'avancer.
Le tireté ne court que sur les côtés tournés vers une autre tuile libre, et sur une seule couronne : les tuiles qui
touchent mon territoire, jamais celles d'après.

**Le pion.** Toujours le « tic-tac » sans visage, aux mêmes proportions (1 : 1,7). La coupe en deux, qui faisait
gélule, laisse place à quatre bagues, comme un **jalon d'arpenteur**. Un bord crème autour du trait noir le
détache de sa propre tuile. L'embase est un hexagone.

## Le mouvement

La planche montre les quatre premiers. Tout passe à zéro si le téléphone coupe les animations.

- **Le relief se déploie** depuis le sommet, une fois, à l'ouverture (900 ms visés ; 1,5 s sur la planche).
- **La tuile prise** passe à ma couleur en 300 ms, en entier, comme la spec le demande déjà.
- **Le « +100 »** descend de l'onglet du score en 240 ms, reste 3 s, remonte.
- **Une feuille** monte en 240 ms, descend en 180.
- **Entre deux écrans sans carte** (non montré), la couverture se replie : elle passe de 100 à 70 puis 35 % de
  hauteur, et le signe glisse et rapetisse au lieu de sauter de 498 px. Clavier ouvert, elle se replie aussi,
  jusqu'à laisser le champ et son bouton visibles.

## Règles transgressées

| Règle | Où | On gagne | On perd | Variante si c'est trop |
|---|---|---|---|---|
| « Aucune surface pleine autre que la carte, aucun bloc de couleur » | Identité §1, §0.1 | La fadeur disparaît (essai 1 de la planche d'expérience) | Un peu de discrétion | — |
| Le relief limité au choix du pseudo | Spec UX §1.8, §4.1 ; journal §18.19 | Le vide disparaît, la marque a un visage partout | Un motif vu souvent peut lasser : il est plein sur trois écrans, presque éteint sur les autres, absent du Jeu et des Paramètres | Aplat vert sans relief à l'Accueil et sur les pages |
| Graisse 600 au plus, sauf le score ; « le texte ne prend pas de poids pour exister » | Spec UX §1.2 ; identité §1.3 | Des titres qui ont une voix, sans ajouter de police | Un peu de la sobriété voulue. Le gras est déjà embarqué | 600, avec les mêmes tailles |
| Même bloc de marque centré, signe de 96 dp, partout | Spec UX §4, §5, §2.1 | Une vraie composition par écran | L'identité au pixel entre les écrans ; le signe doit glisser | — |
| Routes à 100 % par-dessus les tuiles, une couleur | Cadrage §7.2 ; spec UX §3.2, §3.3 | Le territoire se lit comme une masse | La rue se repère un peu moins : 1,26 à 2,11 contre son toit | Mélange du blanc à 45 % au lieu de 33 |
| Contour unique de 1 dp à 25 % ; rien entre deux tuiles d'un même joueur | Spec UX §3.3 | Chaque frontière se voit, chaque hexagone aussi, « le mien » saute aux yeux | Une carte plus chargée ; tout doit s'estomper en dézoom (seuils plus bas) | Retirer les traits entre mes tuiles |
| Aucune tuile libre dessinée | Spec UX §3.3 | On voit quoi prendre, même dans une partie neuve | Un signe de plus à comprendre | Le blanc seul, sans tireté |
| ΔE de 15 entre le fond et les joueurs | Spec UX §3.2 | Un bâti et des rues qui se distinguent | Mur clair à 12,1, rue sombre à 12,9 (gris contre couleurs franches, et chaque territoire a son bord) | Reprendre les valeurs d'aujourd'hui pour ces deux-là |
| Puces flottantes, rayon 16, marge de 16 | Spec UX §7.1, §1.3 | Barre d'état lisible, cadre qui a un sens | Environ 25 000 dp² de carte en plus sont cachés (9 % de l’écran), dont les deux tiers sous les barres du système | Onglets seuls, sans la bande du bas |
| Score sur une ligne, unités en 12 ; temps restant en 14, gris | Spec UX §7.1 | Trois nombres du même corps (24, puis 28 dès 411 dp de large), lus d'un coup d'œil dehors | L'onglet du score prend 73 dp de haut au lieu de 49 | Tout en 22 |
| Pastille de variation posée sur le score, neutre et ronde | Spec UX §7.1 | Le score n'est plus jamais couvert | 29 dp de carte pendant 3 s | — |
| Bouton « Partie » : icône seule, rond de 56 | Spec UX §7.4 | Le geste principal se lit et se trouve | 88 × 72 dp de carte au lieu de 56 × 56 | — |
| Feuille à 55 % ; coins de 28 ; voile derrière Partie | Spec UX §2.5, §1.3 | Une feuille à la hauteur de son contenu, la carte vive derrière | Le voile disait « touche ici pour fermer » : le toucher sur la carte doit fermer quand même | Voile à 15 % |
| Disques pour les couleurs | Spec UX §5.3 | L'hexagone partout. Cibles de 54 × 62 dp : plus grandes que 48 | Rien de mesuré | — |
| Couleur prise : pâle à 30 %, barrée d'une diagonale | Spec UX §5.3 | On reconnaît encore quelle couleur est prise ; le pâle tirait vers le rose et le beige | La diagonale, signe connu : la hachure seule s'apprend. Elle reste annoncée « prise » au lecteur d'écran | Hachure **et** diagonale |
| Pastille de 16 dp dans la liste ; ma ligne ne change que de graisse | Spec UX §7.4 | Je me trouve d'un coup d'œil : bord à 8,4 contre le papier, 3,4 en plein soleil | 10 dp de hauteur en plus | Un seul bord, sans filet |
| Curseur : crans en `outline`, extrémités seules étiquetées | Spec UX §5.1 | On lit les durées voisines sans glisser | « 1 h » et « 1 semaine » n'ont pas la place : une encoche sans mot. À 200 %, seuls restent les bouts et le choix, soit la règle d'aujourd'hui | Les bouts et le choix, à toute taille |
| Bord du champ et bouton éteint en `outline` ; encart en 12 | Spec UX §1.9, §5.1 | Champ à 6,1 contre 1,5 ; le bouton éteint pèse moins que le champ | — | — |
| Pion : crème en haut, couleur en bas (55 / 45) | Spec UX §3.4.1 ; identité §1.6 | Il ne ressemble plus à une gélule et se détache de sa tuile | Moins de crème en haut : c'est le bord crème qui fait le travail | Bague du haut en crème |
| Code en 40 dp | Spec UX §1.2 | Le code est le sujet de son écran | — | — |
| Taille 32 réservée au score ; titres en 20 et 24 | Spec UX §1.2 | Trois rangs visibles par écran | Une échelle un peu plus longue. En échange, « 16 dp, plancher de tout texte lisible » est mieux tenu qu'avant | — |

**Ce que je bouscule dans tes goûts** : « discret 1 » (un vert plein n'est pas discret) et l'accroche
« discrète ». **Ce que je te rends** : aplats pleins, texture visible, bord à bord, coins nets, que tu avais
cochés. **Ce que je n'ai pas touché** : police système, aucun gros chiffre de score, tout à plat, aucun
dégradé, une seule couleur vive de marque, textes en bas de casse.

## Les § à amender

- `03-identite-visuelle.md` §0.1, §1, §1.3 (graisse), §1.4 (ajouter les teintes mélangées), §1.6.
- `02-specification-ux.md` §0 (où va la place en plus), §1.2, §1.3 (rayons ; rayer les ombres), §1.8, §1.9, §2.1,
  §2.5, §3.2, §3.3, §3.4.1, §4, §4.1, §5, §5.1, §5.3, §7.0, §7.1, §7.2, §7.4, §8.
- `01-cadrage.md` §7.2 : les routes par-dessus les tuiles.
- ADR `client-07` : l'image du relief et ses deux teintes dans les feuilles USS.

## Les issues ouvertes touchées

- **#215** (couche des tuiles) : la plus touchée, à trancher avant de la coder.
- **#214** (écran Jeu, header, marqueur) et **#213** (Recentrer) : cadre, onglets, pion, bouton.
- **#230** (score vivant, onglet Joueurs), **#194** (feuille Partie), **#191** et **#193** (Paramètres, départ).
- **#192** (tableau des scores) hériterait des mêmes lignes ; non dessiné.
- Les écrans Connexion, Pseudo, Accueil et Couleur sont déjà livrés : une issue neuve, à proposer.

## Faisabilité

**Interface (UI Toolkit, Unity 6.3).**
- Le relief est deux dessins (`relief-…svg` et `relief-code-…svg`), chacun en deux masques, lumière et ombre, produits
  par `relief.py` puis teintés en USS, comme `Pseudo.uss` le fait déjà. **Le dessin entier est trop grand pour une
  seule texture nette** (corrige ma première note). On exporte donc un cadrage par écran, calé sur le signe. À
  461 × 1024 : Connexion 461 × 1024 dp, sommet à (286, 307), signe de 230 dp ; Pseudo 461 × 740 environ ; tête de
  l'Accueil 461 × 418 ; code 461 × 205. Environ 3 Mo de textures compressées en tout (calculé, ASTC 8 × 8).
- **Plus aucune réserve autour des lettres** : le terrain est plat sous les mots, dessiné ainsi. Aucun contour de
  texte, aucune plaque, rien à demander aux FontAssets.
- Les durées du curseur : une boucle C# qui garde les bouts et le choix, puis chaque durée qui a 12 dp d'air.
- Le cadre et les onglets sont des éléments ordinaires, avec bordures. Les hexagones, les hachures, la réglette et les
  tirets du champ se tracent avec Painter2D.
- `text-wrap`, `cqh` et `color-mix` n'existent pas en USS : les hauteurs se calculent en C# au changement de taille,
  les teintes mélangées se calculent une fois dans la table des couleurs, les espaces insécables vivent dans les textes.

**Carte (shader sans éclairage).** Tout tient dans une fonction commune aux surfaces, écrite en Python dans `carte_a.py` :
1. depuis le pixel, prolonger le regard jusqu'au sol, trouver sa tuile (arrondi d'hexagone) ;
2. mesurer la distance aux **six côtés** de cette tuile : un calcul, pas une lecture ;
3. le maillage de #215 dit, par tuile, lesquels des six côtés séparent deux propriétaires, touchent mon territoire ou
   donnent sur une tuile libre : trois fois six oui ou non. **Aucune lecture de voisin dans le shader** ;
4. la distance aux bons côtés donne le trait clair, le bord franc, les filets et le tireté, en dp, adoucis au pixel ;
5. chaque surface prend la couleur du joueur à sa façon : toit exact, rue et sol éclaircis, mur foncé.

**Quand on dézoome** (proposé, à régler à l'œil) : une tuile fait environ 147 dp de large au zoom normal. Sous 72 dp,
les filets et les traits entre tuiles s'éteignent ; sous 48, le tireté ; sous 32, le blanc des tuiles à prendre. Restent
le bord franc et le trait clair, qui ne descendent jamais sous un pixel.

**Partie et Inviter : la carte remontée.** Le pion passe de 50 à 29 % de la hauteur. C'est un décalage de l'image, pas
un déplacement de la caméra : `Camera.lensShift`, ou une matrice de projection décalée. La perspective ne change pas, et
ce qui entre par le bas est sous la feuille. Le code ne le fait pas encore. Sans lui, la carte reste en place et la feuille
couvre le pion.

L'ordre « tuiles sous les routes » n'a plus de rôle : c'est le shader de la route qui se colore. L'aperçu de la
feuille Couleur est une image fixe avec un masque teinté : pas besoin d'une seconde carte.
Rien n'est à changer dans `ProductionDeLaCarte.cs` : ni largeur de voie, ni seuil de hauteur.

## Mesuré

- 24 captures sur 24 ; 16 sur 16 en 461 × 1024 ; 24 sur 24 en police à 200 %, sans mot coupé vu sur les images.
- Texte : 5,4 au plus bas en clair (gris sur le bouton éteint), 6,3 en sombre. Bord d'un champ : 6,1 et 6,3.
- Cadre contre le fond de carte : 11,3 au plus bas en clair ; 3,4 en sombre, sur une rue.
- Bord d'un territoire contre le sol libre : 3,4 au plus bas en clair, 5,2 en sombre, pour les dix couleurs.
- Ma ligne dans le classement : texte à 13,4 et 11,7 ; bord à 8,4 et 6,7 contre le papier. En plein soleil (voile de
  0,3, la méthode du jury), le bord reste à 3,4 en clair et 2,1 en sombre, contre 1,1 et 1,0 pour l'ancienne teinte.
- « hex », « pts » et l'attribution en mode sombre : 14,0, soit 3,6 au soleil, contre 2,06 avant.
- Hachure d'une couleur prise, contre le papier : brique 5,6 et ocre 3,4 en clair ; 2,9 et 4,8 en sombre.
- Carte cachée au Jeu, en 360 × 800 : environ 64 700 dp² en tout, relevés sur la page (60 300 avant la correction).
- Courbes sur la couverture : 3,3 côté lumière ; éteintes, 1,6. C'est un décor : rien ne se perd à ne pas les voir.

## Non vérifié

- Rien n'a tourné dans Unity ni sur le téléphone, ni dehors au soleil. Le coût du shader reste
  à mesurer sur un appareil modeste. `lensShift` n'a pas été essayé avec le rendu URP du projet.
- La carte n'est jugée que sur un lieu, la place de la République, et à un seul zoom. Banlieue, campagne et dézoom
  restent à voir ; les seuils qui éteignent les traits au loin sont proposés, pas essayés.
- Les parcs ne sont pas dessinés : l'outil ne les distingue pas du sol. Je proposerais un vert-gris.
- La tuile adverse en délai de reprise n'est pas dessinée. Son tireté noir de la maquette se confondrait avec le
  mien : des hachures dans la couleur du propriétaire iraient mieux, les mêmes que pour une couleur prise.
- Vision des daltoniens : non recalculée pour les fonds et les rues colorées. Le trait clair entre territoires ne
  dépend d'aucune teinte.
- États non dessinés : clavier ouvert, erreur, attente, hors ligne, compte supprimé.
- Le logo Mapbox est teinté en encre en mode clair ; à vérifier dans ses règles de marque.

## Hypothèses prises

- « Partie » s'écrit sous son icône : le mot est le nom du bouton, pas un texte neuf.
- Les durées sous le curseur existent déjà dans `Textes.cs`.
- Le « · » entre hexagones et points n'est plus dessiné, le retour à la ligne le remplace ; il reste lu par le lecteur
  d'écran. La liste des joueurs empilait déjà ces deux nombres.
- Les six tirets du champ de code sont un dessin, pas un texte. À retirer sans dommage.
- Les apostrophes sont courbes, comme le conseille l'audit (§5, ligne 23).
- Page de suppression : l'état dessiné est celui d'aujourd'hui au repos, mot pas encore écrit, donc sans bouton Google.

## Après le jury

**Fait.**
- *Lisibilité dehors* : les trois nombres du Jeu au même corps, 24 dp, 28 dès 411 dp de large ; unités et attribution en
  clair franc la nuit ; ma ligne du classement bordée ; texte des formulaires de 14 à 16.
- *Finition* : aucune courbe ne touche plus un mot, à la taille normale ; le curseur est plein jusqu'au pouce, ses durées tiennent sur une
  ligne et ne se touchent plus ; les pointes des hexagones ne sont plus coupées ; une couleur prise garde sa couleur ;
  à 200 %, l'onglet du temps s'efface quand la feuille Partie est ouverte : elle le tranchait, et elle écrit déjà
  cette durée.
- *Contrôle en plus* : à la Connexion, en sombre, le bouton Google était noir sur vert nuit ; il est clair.
- *Caractère* : titres en 700 ; à la Connexion, le nom a la largeur du bouton et le signe est cadré de près ; le code a son
  propre sommet ; la couverture des pages, sur bureau, reprend la Connexion ; relief éteint à l'Accueil et sur les
  pages, retiré des Paramètres.
- *Faisabilité* : la ville n'est plus retouchée ; frontières décrites par les six côtés ; plus de contour de texte ;
  tireté sur une couronne, avec ses seuils ; carte remontée et image du relief expliquées.

**Refusé, et pourquoi.**
- *Un point au centre des tuiles à prendre, à la place du tireté.* C'est l'idée d'une autre direction, et le jury se
  contredit : le juré « dehors » donne mon tireté pour la tuile à prendre la plus claire des six. Je l'ai allégé.
- *Inverser ma ligne (encre sur papier).* Une barre noire romprait le calme, et ce n'est pas mon langage. Le défaut
  était juste ; je l'ai réglé avec le bord de mon territoire.
- *Pastilles à la taille du territoire.* Idée d'une autre, et la liste perdrait son alignement et ses cibles égales.
- *Un nom « Arpendo » très gras.* C'est le logotype : le contrat le veut intact. Il gagne en taille, pas en graisse.
- *Trois durées seulement sous le curseur.* Le juré « dehors » compte comme une force de les lire sans glisser. J'en
  garde six ; « 1 h » et « 1 semaine » cèdent la place.
- *Réduire le cadre et la bande du bas.* C'est le geste de l'écran Jeu, et la bande porte une mention obligatoire.

**Ce qui reste.**
- La mise en page image en tête, formulaire dessous, est attendue. C'est le prix de l'évolution prudente.
- Les courbes de niveau se voient ailleurs, dans les marques de plein air. Ici elles viennent du signe ; cela ne les
  rend pas rares.
- Roboto reste Roboto : le gras donne une voix, pas une signature.
- Sur la vraie ville, les cours et les petits volumes des toits piquettent les territoires ; c'est moins calme que
  l'image retouchée, mais c'est ce que l'app sait produire.
- Le cadre cache un peu plus de carte qu'avant la correction : 9 % de l'écran de plus que l'app d'aujourd'hui, au lieu
  de 7. C'est le prix des trois grands nombres.
- À 200 %, les lignes plus hautes débordent du terrain plat : quelques courbes repassent derrière un titre. Elles y
  sont presque éteintes.
- Quand la carte tourne, un bord posé au sol glisse sur les toits qu'il traverse, jusqu'à 17 m pour un toit de 15 m
  (calcul du jury). Il ne bouge pas par rapport aux rues. Le calculer à la hauteur du toit le casserait en marches.
- Aux angles rentrants d'un territoire, les filets de deux tuiles voisines s'arrêtent net au lieu de se rejoindre :
  c'est le prix de la lecture par six côtés.
- En sombre, la hachure brique est à 2,9 contre le fond ; son contour, à 5,4, la rattrape.
