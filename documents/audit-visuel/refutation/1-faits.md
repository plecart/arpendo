# Réfutation 1 — les faits

J'ai ouvert les images citées, refait les mesures avec Pillow (une bibliothèque Python qui lit les pixels), relu les fichiers et les lignes cités, et comparé avec les issues ouvertes. Ce volet ne juge pas le goût : « confirmé » veut dire « le fait est vrai et sa cause tient », pas « il faut le changer ».

## Résultat

| Verdict | Nombre |
|---|---|
| Confirmé | 111 |
| Confirmé, corrigé (juste, mais un chiffre, une cause ou une portée à rectifier) | 23 |
| Écarté : déjà prévu par une issue | 5 |
| Total | 139 |

55 constats en répètent un autre. Il reste **83 sujets distincts**.

Les relevés des critiques sont fiables : presque tous les chiffres se retrouvent au pixel près. Ce qui tombe ou se corrige tient surtout à la portée donnée au chiffre.

## Ce qui tombe

**L'écran Jeu vide (01-1, 02-1, 06-1, 09-1, 10-1).** Les cinq critiques le mettent en gravité 4. Le vide vient de ce qui n'est pas encore codé :

- le pion, le score et le temps restant : #214 ;
- la couche des tuiles et les toits colorés : #215 ;
- la position réelle : #229 ;
- les vraies tuiles de la partie : #230 ;
- la prise de tuile sous les pas : #231.

L'argument « toute partie neuve aura ce visage » est faux. Le cadrage, §4.1, dit que l'hexagone de départ est « capturé immédiatement à l'arrivée en partie ». Une partie neuve montrera donc un pion, un en-tête et une tuile large de 45 % de l'écran. Ce qui reste vrai est gardé ailleurs : 07-2 (les tuiles voisines ne se voient pas), 07-3 (le fond trop égal), 07-4 (la maquette trop vide) et 07-5 (les routes trop larges).

**Des morceaux de constats, qui sont des artefacts de capture :**

- le fond sans carte et la carte incomplète (01-5, 07-10) : des tuiles pas encore chargées ;
- l'égalité d'encre entre « Arpendo » et un titre du site (05-7, 05-12) : la police de remplacement du poste ;
- le grand vide du Pseudo (01-3) : l'état sans clavier, propre au banc ;
- « Réessayer » dans un bandeau (03-7, 09-6) : un état que l'app ne montre pas encore.

## Causes et chiffres à rectifier

| Constat | Écrit | Ce que je trouve |
|---|---|---|
| 01-4 | boutons à 5,5 et 5,6 % de l'écran | 5,1 % chacun |
| 01-13 | couleurs des joueurs à 1,5 % | 0,25 % ; le reste était la carte voilée et l'onglet vert |
| 02-11, 03-6 | la spec se contredit sur la place du logo | non : elle prévoit deux places (§2.1), et le journal (§18.12) assume le saut en attendant une transition jamais livrée |
| 03-5 | 96 dp de défilement insuffisants | vrai par le calcul, mais surtout la colonne ne défile pas du tout au téléphone |
| 03-7 | « le même échec » à six endroits | trois des six vues portent un autre message |
| 05-8, 09-9 | 22 % trop petit | vrai contre l'écran de référence ; l'écart avec les autres apps du téléphone n'est pas mesuré |
| 05-11 | 42 % d'encre en plus | 26 à 36 % selon le seuil |
| 05-13 | écarts de la maquette jamais tranchés | tranchés : la spécification l'emporte (`trace-maquette.md`) |
| 07-9 | une prise = une couleur et un contour | plus une vibration |
| 08-2 | « Supprimer définitivement » dans l'app | dans la spec (§8.3), l'app ne l'a pas encore (#191) |
| 10-14 | 33 ombres | 22, sans les cadres qui entourent les planches |

**Des maquettes déjà dépassées.** 03-13, 04-5, 05-13, 06-4 et 10-14 critiquent des choses que la spécification a remplacées depuis : le Journal en bulles, la pile de quatre messages, le fond vert de « toi », les petites capitales. Elles servent à dire quoi ne pas recopier, pas à décrire le produit.

## Les répétitions

Le premier numéro est celui à garder, sauf 01-1, écarté avec ses quatre répétitions.

| À garder | Sujet | Répété par |
|---|---|---|
| 02-14 | Maquette du Jeu : la pastille de variation cache le score qu'elle commente | 01-9, 03-12, 04-10, 05-9, 07-12 |
| 08-7 | Rien ne dit que ces pages sont celles du jeu | 01-10, 05-7, 06-13, 09-5, 10-10 |
| 01-1 | L'écran Jeu du téléphone est une carte sans jeu | 02-1, 06-1, 09-1, 10-1 |
| 02-4 | Accueil : deux boutons du même poids, et le bouton mort pèse plus que le champ à remplir | 01-4, 04-6, 06-11, 09-4 |
| 04-2 | Sur la carte, le bouton rond et la plaque se fondent dans le décor | 02-10, 06-9, 07-11, 09-8 |
| 02-6 | Choisir sa couleur : le plus beau moment est composé comme un réglage | 01-12, 06-5, 10-4 |
| 03-11 | La plaque Mapbox est collée au bas de l'écran | 04-7, 07-13, 09-14 |
| 07-3 | Le fond est d'une seule valeur : sol, toits et eau se confondent | 01-6, 04-13, 06-2 |
| 09-2 | « Joue prudemment » : le seul écran illustré de la maquette est devenu un bloc de texte | 02-7, 06-14, 10-9 |
| 02-5 | Connexion et Pseudo : un trou d'un demi-écran entre le contenu et le bouton | 01-3, 03-10 |
| 06-12 | Une bande rose pâle surgit en haut de l'écran quand on tape un code | 01-11, 04-11 |
| 08-6 | Titre, intertitre et nom du jeu se confondent | 02-9, 05-12 |
| 09-10 | Le bloc de marque change de place à chaque écran, et saute au démarrage | 02-11, 03-6 |
| 02-13 | Maquettes « Joueurs » et « Inviter » : un classement où personne n'est devant | 01-13 |
| 02-2 | Avant la partie, aucun écran ne montre le jeu | 01-2 |
| 02-8 | Quand quelque chose arrive, la nouvelle est l'élément le plus faible de l'écran | 05-10 |
| 03-1 | Accueil : toute la place gagnée va au logo, rien au formulaire | 02-3 |
| 03-5 | Accueil, clavier ouvert : le logo est coupé en deux | 02-12 |
| 05-8 | Sur le téléphone, tout est un cran sous la taille prévue | 09-9 |
| 08-4 | Un échec a l'apparence d'une consigne | 04-12 |
| 09-3 | Trois niveaux d'élévation promis, aucun rendu, et la feuille n'a même pas son contour | 04-3 |
| 09-6 | « Le serveur ne répond pas. » s'affiche de quatre façons, « Réessayer » de cinq | 03-7 |
| 09-7 | Le langage du trait, annoncé comme l'identité, ne sort presque jamais du logo | 10-6 |
| 10-11 | Le signe est sale : de petites marques parasites sur sa courbe extérieure | 01-14 |
| 10-12 | Les premières secondes appartiennent à Unity, puis à une image fixe | 01-5 |
| 10-7 | Le marqueur du joueur ressemble à une gélule de médicament | 01-8 |

## À montrer au mainteneur avant de coder

- **07-1** : il a confirmé l'aspect des tuiles le 27 décembre, sur captures simulées (#215, décision 1). La recomposition sur la vraie carte montre un territoire de 8 tuiles coupé en 37 morceaux par les rues. Le lieu, la place de la République, est un cas très dense : un second lieu serait utile.
- **02-14** : la pastille qui cache le score est voulue par la spec (§7.1, point 3). Elle sera codée telle quelle par #230.
- **10-7** : la forme du pion est fixée et #214 est prête à coder.
- **10-12** : l'attente sans signe d'activité est une décision écrite (journal, §18.12).

## Verdict par constat

### 01 — La première impression

| Constat | Verdict | Motif | Preuve | Répète |
|---|---|---|---|---|
| **01-1** L'écran Jeu du téléphone est une carte sans jeu | écarté : déjà prévu par une issue | La mesure est juste, mais le vide vient de la couche des tuiles, du pion et du score pas encore codés (#214, #215, #229, #230, #231). Une partie neuve ne sera pas vide non plus : la tuile de départ est « capturée immédiatement ». | 0,00 % de pixels colorés contre 22,71 % ; cadrage §4.1, « Hexagone de départ » | — |
| **01-2** Rien ne dit que c'est un jeu, ni ce qu'on y fait | confirmé | Reproduit : aucune couleur de joueur avant le 6e écran ; la phrase qui explique le jeu n'est que dans les CGU et la politique de confidentialité. | 0,00 % sur Attente, Pseudo et Accueil, 0,07 % sur Connexion ; cgu.html:15, confidentialite.html:15 | 02-2 |
| **01-3** Le vide paraît subi, pas choisi | confirmé, corrigé | Vides réels. Mais 56 % pour le Pseudo est l'état sans clavier, propre au banc : dans l'app le champ prend le focus et le vide tombe à 21-24 %. | Connexion 1 192 px (49,7 %), Attente 42,5 %, Pseudo clavier ouvert 499 à 568 px ; note de l'index | 02-5 |
| **01-4** L'Accueil est un formulaire, pas une porte d'entrée | confirmé, corrigé | Deux chemins de même forme, c'est vrai. Chaque bouton couvre 5,1 % de l'écran, pas 5,5 ni 5,6 : le relevé y ajoutait les traits et le logo. | 1 004 × 131 px sur 1 080 × 2 400 | 02-4 |
| **01-5** L'ouverture change quatre fois de visage | confirmé, corrigé | Restent deux faits : l'écran sombre d'Unity et une attente immobile. Le fond sans carte et la carte incomplète sont des chargements saisis entre deux captures : artefacts. | Index, notes « transitoire » ; tuiles comblées en 5 s au plus | 10-12 |
| **01-6** La vraie carte est pâle et dense ; la maquette l'a dessinée presque vide | confirmé | Contrastes et surfaces refaits. L'absence de noms de rue est une règle du cadrage (§7.2), pas un oubli. | Toit et route 1,32 ; blanc 23,1 % contre 3,7 % ; maximum 1,47 en clair, 1,73 en sombre | 07-3 |
| **01-7** Le territoire est une tache : on ne voit ni les hexagones ni ce qu'on vient de prendre | confirmé, corrigé | Vrai de la maquette et de l'aperçu : la règle interdit le trait entre deux tuiles du même joueur. Sur la vraie carte, la recomposition montre l'inverse, un territoire haché (07-1). | Bleu uni 16,3 % ; spec §3.3, « une masse, pas un quadrillage » | — |
| **01-8** Le joueur est une gélule | confirmé | Capsule bicolore, bas du même bleu que la tuile. La ressemblance avec une gélule est un jugement. | x 335-384, y 745-832 ; contraste 1,00 | 10-7 |
| **01-9** Sur la planche vedette, le score est brouillé | confirmé | Reproduit. | 27 % de l'encre de « 12 400 pts » perdue | 02-14 |
| **01-10** Le site ressemble à un document sans mise en forme | confirmé | Reproduit sur les trois pages ; le volet « suppression réussie » est traité en 08-1. | Fond nu 95,3, 96,4 et 96,5 % ; aucune image dans infra/site | 08-7 |
| **01-11** Au premier toucher, une bande rose coupe la tête du logo | confirmé | Reproduit. La partie « logo coupé » est traitée en 03-5. | #FFEDEB sur 136 lignes ; reste 41 px de l'hexagone | 06-12 |
| **01-12** Le choix de la couleur, seul moment joyeux, est coincé sous un voile gris | confirmé | Reproduit. | Voile #9B9A91 43,6 % ; couleurs 5,2 % ; 387 px vides | 02-6 |
| **01-13** Le classement se lit comme un relevé de compte | confirmé, corrigé | Classement plat, oui. Mais les couleurs des joueurs font 0,25 % de l'écran, pas 1,5 % : ce chiffre comptait aussi la carte voilée et l'onglet vert. | Cinq hexagones de 26 × 30 px | 02-13 |
| **01-14** De petites salissures sur ce qu'on voit le plus | confirmé | Reproduit ; le nombre exact dépend du seuil choisi. Le « G » reste bien à gauche pendant que l'indicateur tourne au centre. | Agrandissement × 4 ; 275 px foncés au téléphone, 150 au banc, 6 sur la maquette ; 194 px | 10-11 |

### 02 — La composition

| Constat | Verdict | Motif | Preuve | Répète |
|---|---|---|---|---|
| **02-1** Écran Jeu : rien ne domine, l'œil entre par la mention légale | écarté : déjà prévu par une issue | Rien ne domine parce que tuiles, pion et score manquent (#214, #215, #230). Ce qui reste, des routes trop présentes, est compté en 07-5. | 8 177 pixels foncés sur 8 177 dans la plaque Mapbox | 01-1 |
| **02-2** Avant la partie, aucun écran ne montre le jeu | confirmé | Reproduit. La cause citée existe mot pour mot. | Lignes unies 86, 74, 65 et 57 % ; identité §1 | — |
| **02-3** Accueil : une affiche vide au-dessus, un formulaire tassé au-dessous | confirmé | Reproduit. | 481 + 382 px vides ; 93 % du dessiné dans la moitié basse | 03-1 |
| **02-4** Accueil : deux boutons du même poids, et le bouton mort pèse plus que le champ à remplir | confirmé | Reproduit : deux boutons pleins identiques une fois le code saisi ; au repos, le bouton inactif se voit plus que le champ. | À l'œil flou, 44 et 42 % ; 1,51 contre 1,13 ; EcranDAccueil.cs:46 et 51 | — |
| **02-5** Connexion et Pseudo : un trou d'un demi-écran entre le contenu et le bouton | confirmé | Reproduit, et la cause est bien la place gardée pour un bandeau de deux lignes. | 1 192 px ; Connexion.uss:9-12, Pseudo.uss:9-13 ; maquette 35,5 % | — |
| **02-6** Choisir sa couleur : le plus beau moment est composé comme un réglage | confirmé | Reproduit. L'aperçu vaut 1,4 pastille et non 1,3. Les « 5 couleurs sur 10 » valent sur 360 × 800 dp à 200 %. | Feuille.uss:25 ; aperçu 225 px ; 387 px vides | — |
| **02-7** « Joue prudemment » : le bouton efface l'avertissement | confirmé | Reproduit. | 351 px et 159 px vides ; FeuilleDuParcours.cs:114 | 09-2 |
| **02-8** Quand quelque chose arrive, la nouvelle est l'élément le plus faible de l'écran | confirmé | Reproduit dans l'ordre ; le poids exact du message varie avec le réglage du flou (1 à 3 %). | 697 px entre message et bouton ; EcranDAttente.cs:21 | — |
| **02-9** Site : une colonne grise, sans entrée | confirmé | Reproduit. | Écart à l'œil flou 25 à 33 en bureau contre 192 pour l'Accueil ; site.css:62-82 | 08-6 |
| **02-10** Sur la carte, les objets posés n'ont pas d'assise | confirmé | Reproduit ; la moitié « plaque » est traitée en 03-11. | Fond du bouton contre la carte autour : 1,22 en clair, 1,15 en sombre | 04-2 |
| **02-11** Le logo change de place à chaque écran | confirmé, corrigé | Le saut est réel. La cause est fausse : la spec ne se contredit pas, le §2.1 écrit « et non en bande haute comme au §4 » et le journal assume ce saut en attendant une transition. | 979 puis 481 px ; journal §18.12 | 09-10 |
| **02-12** Accueil, clavier ouvert : un demi-logo prend la place du champ | confirmé | Reproduit : la colonne n'a pas défilé. | Haut du signe à 18 px, soit sa marge de 8 dp | 03-5 |
| **02-13** Maquettes « Joueurs » et « Inviter » : un classement où personne n'est devant | confirmé | Reproduit, sur maquette. | Vides 37 et 44 % ; centre de masse à 17 et 27 % | — |
| **02-14** Maquette du Jeu : la pastille de variation cache le score qu'elle commente | confirmé | Reproduit. Voulu par la spec, aggravé par l'animation de la maquette. L'app ne l'affiche pas encore (#230) : à régler avant. | 27 % de l'encre perdue, 65 % de « pts » ; spec §7.1, point 3 ; ecran-jeu.html:14 | — |

### 03 — La grille

| Constat | Verdict | Motif | Preuve | Répète |
|---|---|---|---|---|
| **03-1** Accueil : toute la place gagnée va au logo, rien au formulaire | confirmé | Reproduit au pixel. | 863 px, 36 % ; dix écarts de 22 à 53 px ; Accueil.uss:20-22 | — |
| **03-2** Accueil : rien ne dit ce qui va ensemble | confirmé | Reproduit. | 56 et 65 px entre groupes, 43 px dedans ; spec §1.1, space-6 ; Accueil.uss:38-42 | — |
| **03-3** Trois largeurs de colonne presque égales, et une feuille sans axe | confirmé | Reproduit. | x = 38, 40, 176, 428 ; 312, 320 et 328 dp ; Couleurs.uss:34, Modale.uss:28 | — |
| **03-4** Les feuilles ont une hauteur fixe : un trou au milieu | confirmé | Reproduit. | 387 px au téléphone, 126 au banc, 351 et 159 sur l'avertissement ; Feuille.uss:25 | — |
| **03-5** Accueil, clavier ouvert : le logo est coupé en deux | confirmé, corrigé | Logo tranché : vrai. La cause se précise : la colonne ne défile pas du tout, et les 96 dp ajoutés ne suffiraient pas, il faut environ 426 px pour 187 possibles. | Reste 107 px du signe ; EcranDAccueil.cs:134-138, Accueil.uss:82-85 | — |
| **03-6** Le logo change de place à chaque écran du parcours | confirmé, corrigé | Saut réel. Il n'est pas contraire à la spec, qui le prévoit (§2.1, journal §18.12). | 831, 312, 168, 120 et 24 px au banc | 09-10 |
| **03-7** Le même échec s'affiche à six endroits différents | confirmé, corrigé | Six places, oui, mais pas « le même échec » : trois des six vues portent un autre message (connexion, couleurs non arrivées, couleur prise). | Textes.cs ; captures relues | 09-6 |
| **03-8** Le bouton qu'on vient de toucher se dérobe quand il échoue | confirmé | Reproduit. | Bouton de 2184 à 2088 ; titre de 894 à 798 ; ActionEtMessage.cs:29-37 | — |
| **03-9** Accueil : cinq bords gauches dans une même colonne | confirmé | Reproduit. | x = 38, 43, 54, 67 et 105 ; Curseur.uss:23-27 | — |
| **03-10** Connexion : la place gardée pour un message rare, et la moitié de l'écran vide | confirmé | Reproduit. | 1 192 px ; bandeau à 24 px du signe | 02-5 |
| **03-11** La plaque Mapbox est collée au bas de l'écran | confirmé | Reproduit : un fait du téléphone, barres masquées, pas un effet du banc. | x 38-797, y 2325-2399 ; Attribution.uss:10-15 | — |
| **03-12** Maquette du Jeu : la pastille « ↓ 200 » est posée sur le score | confirmé | Reproduit. | Pastille x 303-390, y 136-183 | 02-14 |
| **03-13** Maquettes : des listes sans colonnes communes | confirmé, corrigé | Vrai de la maquette seulement. La spec a déjà remplacé le Journal par une liste « Activité », heure en tête, et réduit la pile à une ligne au niveau du bouton. | Spec §7.2.1 et §7.4 ; ecran-jeu.html:39 et 74 | — |
| **03-14** Site : l'en-tête n'en est pas un, et les deux tableaux ne s'accordent pas | confirmé | Reproduit. | 25 px puis 35 px (29 sur la suppression) ; colonnes à 664 et 724 | — |

### 04 — Les bordures

| Constat | Verdict | Motif | Preuve | Répète |
|---|---|---|---|---|
| **04-1** Rien ne se détache : trait, fond et ombre sont presque nuls en même temps | confirmé | Reproduit. | Trait de 2 px, 1,51 et 1,76 ; fond 1,13 et 1,11 ; Champs.uss:33-35 | — |
| **04-2** Sur la carte, le bouton rond et la plaque se fondent dans le décor | confirmé | Reproduit sur quatre vues. Le code du bouton est sur la branche de la PR #242, pas sur main. | 360 points sur 360 sous 2:1, maximum 1,76 ; surface et sol sombres 1,01 | — |
| **04-3** En sombre, la feuille et la boîte de confirmation n'ont plus de bord | confirmé | Reproduit. | 1,18 en sombre contre 2,73 en clair ; route sous voile 1,01 | 09-3 |
| **04-4** La force des traits est à l'envers de l'importance | confirmé | Reproduit. | 15,6 contre 1,76 ; 10,5 contre 1,51 ; Google 3,87 | — |
| **04-5** La forme ne dit pas le rôle : la même boîte pour tout, et trois boîtes pour un seul rôle | confirmé, corrigé | Même boîte pour le bandeau, le champ, la plaque et le bouton rond : vrai. Les « trois dessins » du bouton secondaire opposent l'app à des maquettes périmées ; dans l'app il n'y en a qu'un. | Spec §1.9 ; Boutons.uss:54-59 | — |
| **04-6** Le bouton éteint est le bloc le plus lourd de l'écran | confirmé | Reproduit. | 1,51 contre 1,13 ; libellé 3,60 ; 10 emplois d'outline | 02-4 |
| **04-7** La plaque Mapbox est à moitié posée, à moitié collée au bord | confirmé | Reproduit. | 38 px à gauche, 0 en bas | 03-11 |
| **04-8** Les surfaces tranchent le texte sans rien pour l'annoncer | confirmé | Reproduit au banc, 360 × 800 dp ; trois vues sur quatre sont à 200 % de taille de texte. | Bandeau y 575 ; boîte x 60 contre colonne x 48 | — |
| **04-9** Les maquettes découpent tout au filet | confirmé | Reproduit, sur maquette. | Sept traits, y 266 à 979 ; 20 filets dans ecran-jeu.html | — |
| **04-10** La pastille de variation recouvre le score qu'elle commente | confirmé | Reproduit. | Dépasse la puce de 8 px | 02-14 |
| **04-11** Clavier ouvert, une bande rose coupe le haut de l'écran | confirmé | Reproduit. | #FFEDEB, y 0 à 135, dans les deux modes | 06-12 |
| **04-12** Sur le site, un succès, un échec et un paragraphe ont la même forme | confirmé | Reproduit ; le succès est traité en 08-1. | Aucune règle pour #message dans site.css | 08-4 |
| **04-13** La carte est une nappe : bâtiments, sol et eau se confondent | confirmé | Reproduit. | Toits 48 % ; dix contrastes refaits à l'identique | 07-3 |
| **04-14** Aucun bord ne vient d'Arpendo | confirmé | Faits exacts. Le lien avec la déception est un jugement, la critique le dit. | Anneaux 11 px, traits 2 px ; courbes 1,51 | — |

### 05 — La typographie

| Constat | Verdict | Motif | Preuve | Répète |
|---|---|---|---|---|
| **05-1** Le score, cœur du jeu, a la taille d'un intertitre | confirmé | Reproduit, et les deux § de la spec se contredisent bien. | 18 px, chiffres hauts de 26 px ; spec §1.2 (32/700) et §7.1 (type-headline) | — |
| **05-2** L'échelle est plate : rien n'est grand, donc rien n'est important | confirmé, corrigé | Échelle plate : vrai des écrans faits. Mais 32 dp, 40 dp et le gras attendent le score et l'onglet Inviter (#214, #230, #194) : ils ne sont pas abandonnés. | 43 px de haut au plus ; Typographie.uss ; PolicesDInterface.cs:50 | — |
| **05-3** La police ne dit rien du produit, et c'est écrit dans la règle | confirmé | Fait exact, règle citée mot pour mot. Le reste est un jugement. | Identité §1.3 | — |
| **05-4** L'information la plus grave de l'Accueil est écrite dans le plus petit texte | confirmé | Reproduit. | 12 dp, 74 signes, 5,44 ; spec §5.1 et §1.2 | — |
| **05-5** Le code de partie n'a aucune présence | confirmé | Reproduit ; la maquette Inviter est en retard sur la spec (40 dp). | Code x 67-277 sur 1 004 px ; 180 px sur 656 | — |
| **05-6** Les boutons parlent moins fort que l'aide qui les précède | confirmé | Reproduit. | Libellé 14 dp contre 16 ; 32 px dans 131 | — |
| **05-7** Sur le site, « Arpendo » n'est pas un logotype, c'est un titre de paragraphe | confirmé, corrigé | Nom noir, à la taille d'un intertitre : vrai par la feuille de style. L'égalité d'encre et de graisse vient de Segoe UI, police de remplacement du poste : artefact. | site.css:62-66 et 77-82 | 08-7 |
| **05-8** Sur le téléphone, tout est un cran sous la taille prévue | confirmé, corrigé | 2,35 px par dp : vrai. Mais « 22 % plus petit » se compte sur l'écran de référence de 360 dp ; l'écart avec les autres apps du même téléphone n'est pas mesuré et doit être moindre. | SceneDeJeu.cs:69-71 ; marge de 16 dp = 38 px | — |
| **05-9** La variation du score cache le score | confirmé | Reproduit. | 21 % de l'encre des chiffres, 65 % de « pts » | 02-14 |
| **05-10** Les messages importants ont la voix du texte ordinaire | confirmé | Reproduit. | EcranDeConnexion.cs:19 ; ActionEtMessage.cs:12 | 02-8 |
| **05-11** Marque et titre se disputent la première place | confirmé, corrigé | Concurrence réelle entre nom et titre. L'écart d'encre est de 26 à 36 % selon le seuil, pas de 42 %. | 720 contre 395 px ; à 200 %, 712 contre 395 | — |
| **05-12** Les pages légales n'ont ni police propre ni relief | confirmé, corrigé | Page longue et plate : vrai. 22 titres de ligne visibles sur mobile, pas 27 (les en-têtes de tableau y sont masqués). La police vue est celle du poste. | 7 438 px, 13 intertitres ; site.css:126-133 | 08-6 |
| **05-13** Les maquettes parlent une autre langue que l'app | confirmé, corrigé | Neuf tailles : vrai de la maquette. « Tranché dans aucun sens » est faux : la spécification l'emporte, c'est écrit, et l'app la suit. | trace-maquette.md, dernière ligne ; ecran-jeu.html | — |
| **05-14** Les finitions du texte français | confirmé | Reproduit à une unité près (88 apostrophes sur le site, plus 6 dans les messages). | 12 dans Textes.cs ; « 24 h » 1 px plus haut ; PolicesDInterface.cs:73 | — |

### 06 — La couleur

| Constat | Verdict | Motif | Preuve | Répète |
|---|---|---|---|---|
| **06-1** L'écran de jeu n'a aucune couleur | écarté : déjà prévu par une issue | Même absence que 01-1 : la couleur arrive avec #214, #215 et #230. Et la première tuile est prise dès l'arrivée. | 0,00 % ; intensité 0,009 et 0,010 | 01-1 |
| **06-2** Le fond de carte tient dans un écart si mince que ses éléments se confondent | confirmé | Reproduit, y compris la piste de l'eau plus bleue. | Eau et toit 1,01 ; cinq couleurs sous 3 ; #C9E2F7 à 16,1 du joueur le plus proche | 07-3 |
| **06-3** Les couleurs des joueurs n'existent que sur la carte | confirmé | Reproduit, sur maquettes. | 20,8 puis 0,25, 0,37, 0,11 et 0,00 % | — |
| **06-4** « Toi » est vert, alors que tu es bleu | confirmé | Reproduit, sur maquette. La spec exclut déjà cet emploi : accent-light n'y sert qu'à l'encart de l'Accueil. À ne pas recopier au codage de #194. | Teintes 150°, 265° et 169° ; spec §1.5 et §7.4 | — |
| **06-5** « Choisis ta couleur » est le plus beau moment de couleur, et il en montre 5 % | confirmé | Reproduit. | 0,67 % ; 0,84 % de pixels changés hors bouton | 02-6 |
| **06-6** Le voile derrière les feuilles est souvent la plus grande surface de l'écran, et la plus terne | confirmé | Reproduit. | 34,6, 43,6 et 54,9 % ; 72 % la nuit ; intensité 0,013 | — |
| **06-7** Un seul beige couvre presque tout ; la marque n'occupe jamais de surface | confirmé | Reproduit. | 98,7, 91,4 et 81,8 % ; vert 0,54, 0,89 et 5,6 % | — |
| **06-8** En clair, le vert de la marque se lit comme du noir dès qu'il est petit | confirmé | Reproduit. | 1,39 et 1,93 | — |
| **06-9** De nuit, les boutons posés sur la carte ont la couleur du sol et le contour des routes | confirmé | Reproduit. | 1,01 et 1,01 ; contour et toit 1,43 | 04-2 |
| **06-10** Le mode sombre traduit le clair couleur par couleur, il n'est pas composé | confirmé | Reproduit : murs plus foncés que les toits le jour, plus clairs la nuit. | 10,49 puis 15,62 ; clartés 87/91 et 31/27 | — |
| **06-11** À l'accueil, le bouton interdit pèse plus lourd que le champ à remplir | confirmé | Reproduit. | Bouton 4,99 %, contraste 1,51 ; champ 1,13 | 02-4 |
| **06-12** Une bande rose pâle surgit en haut de l'écran quand on tape un code | confirmé | Reproduit, sur un seul téléphone. La cause reste non prouvée ; la couleur vient sans doute du système, donc changera d'un appareil à l'autre. | 16,54 en sombre ; clavier #FFE9E7 ; aucun réglage de barre d'état dans client/ | — |
| **06-13** Le site raconte un jeu de couleurs sans en montrer une | confirmé | Reproduit. | Fond 91,2 %, vert 0,32 % | 08-7 |
| **06-14** « Joue prudemment » : un pavé brun sur la maquette, plus rien dans l'app | confirmé | Reproduit. | #7A4F00 18,5 % ; app 0,00 % | 09-2 |

### 07 — La carte et le jeu

| Constat | Verdict | Motif | Preuve | Répète |
|---|---|---|---|---|
| **07-1** Les rues découpent le territoire : on voit des pâtés de maisons, pas des hexagones | confirmé | Reproduit avec outils/carte.py. Un seul lieu, très dense : la place de la République. Le mainteneur a confirmé cet aspect le 27 décembre sur captures simulées (#215, décision 1) : à lui montrer. | 37 morceaux chez moi, 22 et 13 pour les autres ; tuile centrale couverte à 46 % | — |
| **07-2** La tuile d'à côté n'existe pas à l'écran | confirmé | Reproduit : même avec la tuile de départ prise, les voisines ne se devinent pas. | 28 tuiles de plus de 1 % ; 483 px de large ; spec §3.3 | — |
| **07-3** Le fond est d'une seule valeur : sol, toits et eau se confondent | confirmé | Les vingt contrastes sont refaits à l'identique. | Maximum 1,47 et 1,73 ; toits 48 % ; CouleursDuFond.cs:38-42 | — |
| **07-4** La maquette montre une carte qui n'existe pas | confirmé | Reproduit. | Routes 4 contre 23 % ; toits 3 contre 48 % ; murs 0 contre 10 % | — |
| **07-5** Toutes les voies ont la même largeur, et le blanc le plus pur est pour elles | confirmé | Reproduit, cause exacte. Le 70 % est un cas extrême, la place de la République ; ailleurs les rues font 16 % de l'écran. | 70,3 et 34,4 % ; ProductionDeLaCarte.cs:98-112 | — |
| **07-6** Le marqueur est conçu pour une tuile bleue, or on marche sur une rue blanche | confirmé | Contraste refait ; le contour sombre du pion tient quand même. | 1,03 ; 56 × 94 px ; spec §3.4.1 | — |
| **07-7** Sur une tuile prise, la ville s'efface : toit et sol ont la même couleur | confirmé | Reproduit : règle de la spec, pas encore codée (#215). | Toit et sol identiques ; toits 49 %, murs 9 % ; spec §3.2 | — |
| **07-8** Dès qu'on recule, le jeu disparaît : les territoires des amis ne se voient jamais ensemble | confirmé | Calcul refait ; aucune capture dézoomée n'existe pour le voir. | 318 m ; 3,2, 0,8 et 0,2 dp ; 1,8 largeur au zoom 18 ; spec §3.3 | — |
| **07-9** Mon territoire et ceux des autres ont exactement la même voix, et une prise ne se fête pas | confirmé, corrigé | Même traitement pour tous : vrai. Mais une prise s'accompagne aussi d'une vibration, oubliée ici. | Spec §3.3, « Animation de capture » | — |
| **07-10** Un parc, une zone vide et une zone pas encore chargée ont la même couleur | confirmé, corrigé | Deux images sur trois montrent des tuiles non chargées : artefact. Reste le vrai sujet, les parcs à la couleur du sol, et un vert-gris passe bien le plancher en vision normale. Daltonisme non vérifié. | Aplat de 316 607 px ; écarts 16,2 et 23,9 ; spec §3.2 | — |
| **07-11** En sombre, le bouton et la plaque ont la couleur du sol ; en clair, celle des rues | confirmé | Reproduit. | 1,01 et 1,03 | 04-2 |
| **07-12** La pastille de variation barre le score | confirmé | Reproduit. | Zone x 303-390, y 136-183 | 02-14 |
| **07-13** L'attribution est l'objet le plus lourd de l'écran, et il est coupé au ras du bas | confirmé | Reproduit. | 759 × 74 px, 4,2 fois le bouton | 03-11 |
| **07-14** Le lointain crie plus fort que le centre | confirmé | Reproduit à un point près. | 16,5, 12,7, 10,5, 10,0 et 10,0 % | — |

### 08 — Le site

| Constat | Verdict | Motif | Preuve | Répète |
|---|---|---|---|---|
| **08-1** Le compte est supprimé, et la page ne le montre pas | confirmé | Reproduit au pixel. | Première ligne différente : 741 ; suppression.js:130-133 | — |
| **08-2** Rien ne signale la gravité du geste | confirmé, corrigé | Rien ne marque la gravité : vrai. Mais « Supprimer définitivement » est dans la spec (§8.3, #191), pas encore dans l'app. | site.css:18-23 ; 0 occurrence de « danger » | — |
| **08-3** Entre le geste et la réponse, la page se tait | confirmé, corrigé | Silence réel, lu dans le code. Le bouton caché par le clavier est un calcul, non vérifiable sur ces images. | suppression.js:88-116 ; :10, 15 s | — |
| **08-4** Un échec a l'apparence d'une consigne | confirmé | Reproduit. | suppression-du-compte.html:34-39 ; cinq messages sans style | — |
| **08-5** Neuf écrans de texte sans plan, et des liens qui déposent en haut | confirmé | Reproduit. | 7 438 px, 13 h2, 0 id ; réponse vers 5 900 px | — |
| **08-6** Titre, intertitre et nom du jeu se confondent | confirmé | Reproduit. | 20, 24, 20 et 16 px ; site.css:62-82 | — |
| **08-7** Rien ne dit que ces pages sont celles du jeu | confirmé | Reproduit. | Cinq fichiers, 0 image ; identité §1.5, « usage hors app » | — |
| **08-8** Le même message pour « rien n'est parti » et « peut-être supprimé » | confirmé | Reproduit. Le texte ment dans le premier cas : aucune demande n'est partie. | 0 pixel différent ; suppression.js:108 | — |
| **08-9** Sur ordinateur, une colonne de téléphone au milieu d'un grand vide | confirmé | Reproduit. | 576 px sur 1 440 ; tableaux 30 % de la page | — |
| **08-10** Le champ se devine, et ne répond pas à ce qu'on écrit | confirmé | Reproduit. Même cause que 04-1 dans l'app. | 1,51 et 1,76 ; suppression.js:139-146 | — |
| **08-11** Les puces s'enchaînent sans respirer | confirmé | Reproduit. | Lignes à 24 px partout ; site.css:53-59 | — |
| **08-12** Les pages s'arrêtent net, sans signature | confirmé | Reproduit : ni pied de page, ni lien vers les CGU depuis les deux autres pages. | Trois fichiers html relus | — |
| **08-13** En clair, le vert des liens ne se voit pas | confirmé | Reproduit. | 1,39 ; confidentialite.html:127, 133 et 140 | — |

### 09 — La cohérence

| Constat | Verdict | Motif | Preuve | Répète |
|---|---|---|---|---|
| **09-1** L'écran Jeu : la maquette promet de la couleur, le téléphone montre un plan beige | écarté : déjà prévu par une issue | Écart dû à la couche des tuiles, prévue (#215, #230). « Toute partie neuve aura ce visage » est faux : la tuile de départ est capturée aussitôt. L'écart de densité avec la maquette est gardé en 07-4. | 21,8 contre 0,0 % ; cadrage §4.1 | 01-1 |
| **09-2** « Joue prudemment » : le seul écran illustré de la maquette est devenu un bloc de texte | confirmé | Reproduit. | En-tête 196 dp, hexagone 88 dp ; titre 30 contre 24 dp ; 48 et 117 dp vides | — |
| **09-3** Trois niveaux d'élévation promis, aucun rendu, et la feuille n'a même pas son contour | confirmé | Reproduit. | 22 ombres dans la maquette, 0 dans l'app ; Commun.uss:38, Feuille.uss:2-3, Modale.uss:2-3 | — |
| **09-4** Accueil : les deux boutons ont le même poids, la maquette avait un premier et un second | confirmé | Reproduit. | Aplats verts 13,5, 10,6 et 7,4 % | 02-4 |
| **09-5** Le site ne porte pas la marque | confirmé | Reproduit. | cgu.html:11 ; site.css:62-66 | 08-7 |
| **09-6** « Le serveur ne répond pas. » s'affiche de quatre façons, « Réessayer » de cinq | confirmé, corrigé | Incohérence réelle. Comptes à rectifier : le message a trois présentations, « Réessayer » trois formes dans l'app et une sur le site. Celle du bandeau n'est pas encore levée par l'app. | Index, note de bandeau-action ; Boutons.uss:108-111 | — |
| **09-7** Le langage du trait, annoncé comme l'identité, ne sort presque jamais du logo | confirmé | Reproduit. | Icone.cs:18-37 ; journal §18.19 | — |
| **09-8** Le mode sombre a été converti, pas dessiné | confirmé | Reproduit. | 1,01, 1,59 et 2,30 ; contour #555751 dans la maquette | 04-2 |
| **09-9** L'app se dessine plus petite que sa propre maquette | confirmé | Reproduit ; même réserve qu'en 05-8. | 460 × 1 020 dp ; signe 21 contre 27 % | 05-8 |
| **09-10** Le bloc de marque change de place à chaque écran, et saute au démarrage | confirmé | Reproduit, avec la bonne cause : trois règles de placement voulues, et une transition promise jamais livrée. | 979 puis 481 px ; spec §2.1, §4, §5 | — |
| **09-11** Le bloc « Créer » a perdu ses repères : curseur sans parcours, encart sans encart | confirmé | Reproduit. | Curseur.uss:23-57 ; accent-light déclaré, jamais employé | — |
| **09-12** La couleur d'un joueur est un rond dans l'app et un hexagone dans la maquette | confirmé | Reproduit. | Spec §5.3 « Disque plein » contre §7.1 « Hexagone 20 dp » | — |
| **09-13** Un lien a quatre apparences | confirmé | Reproduit. | 89 px entre les deux liens ; Boutons.uss:61-75 ; site.css:146-148 | — |
| **09-14** La plaque Mapbox est collée au bas de l'écran, seule de toute l'app | confirmé | Reproduit. | Contour sur les lignes 2398 et 2399 | 03-11 |

### 10 — La personnalité

| Constat | Verdict | Motif | Preuve | Répète |
|---|---|---|---|---|
| **10-1** L'écran Jeu ne montre rien d'Arpendo, et c'est aussi ce que verra toute partie neuve | écarté : déjà prévu par une issue | Même absence que 01-1 (#214, #215, #229 à #231), et une partie neuve aura sa première tuile. Le sujet des parcs est gardé en 07-10. | Zone vide à 92,4 % d'une seule valeur ; cadrage §4.1 | 01-1 |
| **10-2** Le papier promis est un aplat lisse : la texture demandée s'est perdue en route | confirmé | Reproduit : la réponse au duel 11 n'est reprise nulle part. | 98,7 % ; brief §3 ; l'identité cite 7 duels sur 18 | — |
| **10-3** Un joueur traverse neuf coupes sèches pour deux ouvertures animées, et entrer dans la partie le ramène au logo | confirmé | Lu dans le code, jamais filmé : neuf coupes comptées. | PiloteDuDemarrage.cs:126-133 ; PiloteDeLAccueil.cs:103-108 | — |
| **10-4** « Choisis ta couleur », le geste le plus Arpendo de l'app, est traité comme une étiquette d'agenda | confirmé | Reproduit. | Couleurs.uss:86-115 ; ApercuDeLaCouleur.cs:8 | 02-6 |
| **10-5** Toutes les idées de mouvement propres à Arpendo ont été retirées une à une ; il reste une recette standard | confirmé | Reproduit : une idée est tombée sur mesure de batterie, les autres par choix. | Journal §18.12, §18.13, §18.15 ; Indicateur.cs | — |
| **10-6** La signature graphique — les courbes, le trait — ne vit que sur un écran sur huit, et le trait n'a pas de règle | confirmé | Reproduit. | 1 dp contre 4,6 dp ; Indicateur.cs, trait de 2,5 | 09-7 |
| **10-7** Le marqueur du joueur ressemble à une gélule de médicament | confirmé | Faits exacts ; « médicament » est un jugement. Forme déjà fixée par la spec et par #214, prête à coder : à trancher avant. | Contraste 1,00 sur sa tuile ; spec §3.4.1 | — |
| **10-8** Les coins ronds partout, refusés trois fois dans le brief, et face à eux un hexagone | confirmé | Reproduit : trois refus dans le brief. | 28, 16 et 8 dp ; brief, duel 2, §2.2 et §8-B | — |
| **10-9** « Joue prudemment » : nu dans l'app, décoré de faux hexagones dans la maquette | confirmé | Reproduit : les hexagones de la bande ne se touchent que par la pointe. | Pas de 64 et 36 ; ecran-jeu.html:659 | 09-2 |
| **10-10** Le site n'a pas un trait de dessin | confirmé | Reproduit. | Aucune image, 91 % de crème | 08-7 |
| **10-11** Le signe est sale : de petites marques parasites sur sa courbe extérieure | confirmé | Reproduit à l'agrandissement. La cause par la transparence reste une déduction. | 215 px #ACB6A5 sur 6 622 ; tracé de 100 segments à 0,26 | — |
| **10-12** Les premières secondes appartiennent à Unity, puis à une image fixe | confirmé | Reproduit. L'absence d'indicateur est une décision écrite, bornée à 10 s par essai. | Contraste 14,1 ; ProjectSettings.asset:19-20 ; journal §18.12 | — |
| **10-13** La voix choisie n'est pas celle qui parle | confirmé | Reproduit. | Brief §7.1, réponse B ; Textes.cs:50 | — |
| **10-14** Les maquettes portent des tics d'IA que le mainteneur avait nommés | confirmé, corrigé | Vrai de la maquette seulement : la spec a déjà remplacé le Journal en bulles et fixé une seule icône de réglage. 22 ombres hors cadres de planche, pas 33. | Spec §7.4 et §1.8 ; ecran-jeu.html | — |

## Limites

- Les poids « à l'œil flou » dépendent du réglage du flou. J'en confirme l'ordre, pas le chiffre exact.
- Connexion, Pseudo, l'avertissement et les modales n'ont pas été vus au téléphone, seulement au banc Unity.
- La bande rose (06-12) n'a été vue que sur un téléphone, et sa cause n'est pas prouvée.
- Les états « en cours » du site (08-3) et les enchaînements d'écrans (10-3) sont lus dans le code, pas filmés.
- Les distances de couleur sont refaites pour une vision normale. Le contrôle pour les daltoniens reste à faire sur les teintes proposées en 06-2 et 07-10.
