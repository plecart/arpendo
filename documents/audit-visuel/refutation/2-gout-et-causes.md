# Réfutation, volet goût et causes

Trois questions posées à chacun des 139 constats : la plupart des gens le sentiraient-ils ? La cause citée est-elle la vraie ? La correction rendrait-elle l'écran meilleur ? Puis une expérience sur l'hypothèse du §1 de `03-identite-visuelle.md`.

Images regardées : une par une pour les écrans principaux, en planches de six pour les états rares. Les mesures reprises des critiques sans être refaites ici ne sont pas garanties par ce volet.

## 1. L'expérience : qu'est-ce qui rend l'Accueil vide et fade ?

**Hypothèse testée.** Le §1 (« aucune surface pleine autre que la carte, aucun bloc de couleur, des séparateurs plutôt que des cartes ») cause lui-même l'effet vide et fade.

**Montage.** L'Accueil du téléphone, en clair, redessiné en HTML aux cotes de la capture, puis des variantes qui ne changent qu'une chose. Tout est dans `experience/` : `planche.png` (tout côte à côte), une image par variante, `accueil.html`, `mesures.py`.

Vide et fadeur sont jugés séparément : **vide**, on cherche ce qui manque ; **fade**, rien n'attire l'œil. Notes à l'œil, de 0 (rien ne change) à 3 (l'impression disparaît).

| Variante | Vide | Fadeur | Ce que je vois |
|---|---|---|---|
| 1. Une surface pleine verte derrière la marque | 1 à 2 | **3** | L'écran a enfin une couverture. Le haut reste un grand plan nu, un peu sévère |
| 1a. La même surface, en beige | 0 | 0 | Deux beiges au lieu d'un |
| 1b. La même, en noir | 1 | 2 | Marche presque autant, mais froid |
| 1c. La même, en bleu | 1 | 3 | Vif, mais ce n'est plus Arpendo, et c'est le bleu d'un joueur |
| 2. Des blocs sur fond distinct, sans filets | 0 | 0 | Mieux rangé, plus banal : un écran de réglages |
| 3. La typographie seule (titres 32, gras) | 1 | 1 | Le bas prend une voix, un peu forte ; le haut ne bouge pas |
| 4. Le vide réparti entre les groupes | 1 | 0 | Le formulaire respire, l'écran cesse d'être coupé en deux ; aussi pâle |
| 5. Les contrastes entre fonds seuls | 0 | 0 | Le champ ressort mieux ; l'ensemble devient terne, presque sale |
| 6. Un dessin au trait, sans aplat (courbes du signe agrandies) | **3** | 0 à 1 | Le haut n'est plus un trou, c'est un paysage. Toujours pâle |
| 1 + 6. Surface verte et dessin | **3** | **3** | Le meilleur des essais |
| 7. Hors test : un territoire aux couleurs des joueurs | 3 | 3 | Très vivant, mais plus du tout « apaisé » (brief, 5.1) |
| L'app à l'échelle prévue (capture du banc) | 1 | 0 | 22 % plus grande qu'au téléphone, donc moins de trous ; aussi pâle |

**Résultat.** L'hypothèse est à moitié vraie.

- **La fadeur : oui, le §1 en est la cause principale**, mais une seule de ses trois interdictions compte, « aucun bloc de couleur ». Ce qui manque est une grande masse foncée ou colorée, pas une surface en soi : la surface beige ne change rien, la noire fait presque autant que la verte.
- **Le vide : non.** Un simple dessin au trait, que le §1 autorise (« du papier, un trait »), le supprime. Les causes du vide sont ailleurs : le §1.8 de la spec UX réserve le relief à un seul écran, l'app se dessine 22 % trop petite, et `Accueil.uss` donne toute la place libre au logo.
- **Les séparateurs sont innocents** sur cet écran : les remplacer par des blocs ne change ni le vide ni la fadeur.
- **Typographie, répartition du vide, contrastes entre fonds** améliorent la lecture, pas l'impression d'ensemble.

**Une cause en amont du §1.** Le brief avait répondu l'inverse sur quatre points : aplats de couleur pleins (duel 3 A), écran dense (4 B), texture visible (11 A), bord à bord (14 A). Le tableau de lecture du §0.1 ne les cite pas, sans dire pourquoi ; sur 18 duels, le document en cite 7. Lever l'interdiction du §1 ne trahit donc pas le brief : cela rend au mainteneur ce qu'il avait coché.

**Une mesure trompeuse.** Plusieurs critiques prouvent le vide par « X % de l'écran d'une seule couleur ». Sur ces images, la surface beige fait tomber ce chiffre de 81 à 48 % sans rien changer à l'œil, et le dessin au trait le laisse à 79 % alors que le vide a disparu. Le plus grand carré sans aucun détail suit mieux l'œil : 46 % de la largeur sur le témoin, 22 % avec le dessin. Mais lui non plus ne voit pas la fadeur.

**Limites.**

- Un seul regard, le mien, qui connaissait l'hypothèse. Ce n'est pas une étude.
- Un seul écran, en clair, en image fixe, vu sur un écran d'ordinateur : ni soleil, ni mouvement, ni durée.
- La force de chaque effet dépend de ma dose : une autre taille de surface ou d'autres titres changeraient les notes, sans doute pas l'ordre.
- Trois variantes ont un effet de bord : sur le vert, le signe passe au clair ; dans les blocs, le champ prend le fond de l'écran ; les grands titres mangent 74 dp de vide.
- Le dessin au trait passe derrière le nom et l'accroche et gêne leur lecture : à écarter dans un vrai dessin.

## 2. Les causes communes

Neuf causes expliquent la plupart des constats gardés. Corriger la cause ferme la ligne ; corriger chaque symptôme, non.

| Cause | Constat à garder | Ce qu'elle explique aussi |
|---|---|---|
| L'app suit la taille physique de l'écran, pas l'échelle d'Android (`SceneDeJeu.cs:69`) | 05-8 | une part de 03-1, 03-3, 03-4, 03-10 |
| Ni dessin ni masse colorée sur les écrans sans carte | 01-2, 06-7, 09-7 | 01-3, 02-2, 10-2, 10-6 |
| Une seule couleur, `outline`, sert de filet, de bord de champ et de fond de bouton éteint | 04-1, 04-6 | 04-4, 06-11, 08-10 |
| Aucune règle d'écart entre les couleurs de la carte, ni entre elles et l'interface | 07-3, 04-2 | 01-6, 04-13, 06-2, 06-9, 07-11 |
| Les rues couvrent le territoire, toutes à la même largeur | 07-1, 07-5 | 01-7, 02-1 |
| Une feuille à hauteur fixe, règle pensée pour le Jeu, appliquée à l'Accueil | 03-4 | 02-6, 02-7 |
| Messages et logo décidés écran par écran | 03-6, 03-7, 02-8 | 02-11, 05-10, 09-6, 09-10 |
| La maquette du Jeu dessine une carte qui n'existe pas | 07-4 | 09-1 |
| Le site ne reçoit ni signe, ni échelle de titres, ni style de résultat | 08-1, 08-6, 08-7 | 01-10, 02-9, 03-14, 04-12, 05-7, 05-12, 06-13, 09-5, 10-10 |

**Un fait qui en corrige quatre.** Le cadrage (§4.1) capture la tuile de départ dès l'arrivée en partie. Au zoom de départ, une tuile fait 45 % de la largeur de l'écran. « Toute partie neuve aura ce visage vide » (02-1, 06-1, 09-1, 10-1) est donc faux : l'écran vide d'aujourd'hui est un chantier (#214, #215, #230).

## 3. Face au goût exprimé dans le brief

**Constats qui le contredisent, et qui tombent faute de preuve plus forte** : 05-1 (gros score, refusé trois fois : duel 5 B, 8-B, 8.2), 05-3 (police dessinée : duel 1 A), 07-9 (fêter la prise : 5.4 et 5.5), 01-13 (classement avec tension : 5.6, « sobre et clair »). Toute piste d'ombre tombe aussi (duel 10 B, 2.2).

**Constats qui le contredisent mais tiennent** : 04-1, contre « contraste doux » (duel 17 B). Le bord d'un champ n'est pas un décor, c'est ce qui dit où écrire.

**Constats que le brief renforce** : 10-8 (coins nets, trois réponses), 09-12 (« les hexagones et l'interface parlent le même langage », 8-D), 10-2 (texture, 11 A), 06-7 (aplats, 3 A), 07-1 (au soleil, « mes hexagones, où ils sont », 5.3), 07-10 (« nature, dehors »), 07-3 (ses cartes préférées, Waze et Pokémon Go, séparent franchement leurs surfaces).

## 4. Les verdicts

« = 02-4 » signifie doublon : le constat est vrai, l'autre le dit mieux. La gravité est la mienne, de 0 à 4.

### 01 — Première impression

| N° | Verdict | Grav. | Motif |
|---|---|---|---|
| 01-1 | écarté : déjà prévu | 0 | Marqueur, tuiles, score et carte masquée sont #214, #215, #230 et #229. C'est un chantier, pas un dessin raté |
| 01-2 | confirmé, corrigé | 4 | Le vrai manque : rien ne montre le jeu. Mais un nid d'hexagones multicolores casse « apaisé » (essai 7). Dessin au trait et une masse verte suffisent (essai 1 + 6) |
| 01-3 | confirmé, corrigé | 3 | Ressenti juste. Regrouper ne suffit pas (essai 4 : vide 1, fadeur 0). La cause est l'absence de dessin et l'échelle |
| 01-4 | confirmé, corrigé = 02-4 | 3 | « Formulaire » décrit la fonction, pas un défaut : il faut bien un champ et une durée. Reste l'ordre entre les deux boutons |
| 01-5 | confirmé, corrigé = 10-12 | 2 | Vrai à froid. Les 12 s viennent d'un premier lancement après arrêt forcé, sur une version de développement |
| 01-6 | confirmé, corrigé = 07-3 | 3 | Vrai. « Je ne reconnais pas mon quartier » est voulu en partie : ni nom ni texte (brief, 8.3) |
| 01-7 | confirmé, corrigé = 07-1 | 3 | Vu sur la maquette, où les bords disent encore l'hexagone. Sur la vraie carte, ce sont les rues qui l'effacent |
| 01-8 | confirmé, corrigé = 10-7 | 2 | La forme (« un tic-tac », sans visage) vient du mainteneur. Seule la coupe en deux couleurs fait la gélule |
| 01-9 | confirmé = 02-14 | 2 | Vu |
| 01-10 | confirmé, corrigé = 08-7 | 3 | Une page juridique a le droit d'être sobre. Le défaut est l'absence de marque |
| 01-11 | confirmé = 04-11 | 3 | Vu dans les deux modes |
| 01-12 | confirmé, corrigé = 02-6 | 3 | Le voile gris n'est pas la cause : tous les jeux et toutes les apps en ont un. C'est l'aperçu trop petit |
| 01-13 | écarté : goût | 1 | Le brief veut un tableau « sobre et clair » (5.6). Le rang se lit à l'ordre. Le reste utile est en 02-13 |
| 01-14 | confirmé = 10-11 | 1 | Visible en grossissant ; à taille réelle, presque personne ne le nommera |

### 02 — Composition

| N° | Verdict | Grav. | Motif |
|---|---|---|---|
| 02-1 | confirmé, corrigé = 07-5 | 3 | La moitié « partie neuve vide » est fausse (§2). Reste vrai : les rues dominent alors que la spec les place au rang 3 |
| 02-2 | confirmé, corrigé = 01-2 | 4 | Bon constat, cause à moitié juste : le §1 autorise le dessin au trait, c'est le §1.8 de la spec UX qui le limite à un écran |
| 02-3 | confirmé, corrigé = 03-1 | 3 | Même défaut, même code |
| 02-4 | confirmé | 3 | Code saisi, deux barres vertes identiques dont l'une crée une autre partie : un vrai risque d'erreur, pas une affaire de goût. La maquette faisait mieux |
| 02-5 | confirmé, corrigé = 03-10 | 2 | Vrai pour Connexion. Sur Pseudo, le clavier s'ouvre à l'arrivée et le vide tombe à 21 % : le cas cité est rare |
| 02-6 | confirmé, corrigé | 3 | L'aperçu est minuscule pour ce qu'il promet. Il doit devenir la masse principale. Le vide du bas vient surtout de l'échelle : 42 dp au banc, 165 au téléphone |
| 02-7 | confirmé, corrigé | 2 | Bande vide de 48 dp et aucune image : vrai. « L'image fera lire » n'est pas prouvé, et la feuille se voit une fois par compte. Un signe moyen suffit (06-14) |
| 02-8 | confirmé, corrigé | 2 | Exagéré pour l'app : seul sous le logo, en noir, le message se voit. Vrai pour l'erreur de Connexion, et surtout pour le site (08-1) |
| 02-9 | confirmé, corrigé = 08-6 | 3 | La hiérarchie plate est réelle ; « colonne étroite » est normal pour un texte long |
| 02-10 | confirmé, corrigé = 04-2 | 2 | En clair, le rond « Recentrer » se voit très bien. Le défaut est en sombre. L'ombre est exclue par le brief |
| 02-11 | confirmé, corrigé = 03-6 | 2 | « À chaque lancement » est faux : avec une partie en cours, l'attente mène à la carte, pas à l'Accueil |
| 02-12 | confirmé | 3 | Vérifié : le haut du signe tombe à 18 px, sa marge normale de 8 dp. La colonne n'a pas défilé du tout |
| 02-13 | confirmé, corrigé | 1 | Montrer l'écart d'un trait serait un plus, dans le ton sobre du brief. Ce n'est pas un défaut criant. Le grand vide vient d'une feuille trop haute, que la spec a déjà corrigée |
| 02-14 | confirmé, corrigé | 2 | La spec le veut : la pastille peut masquer les points, « jamais le nombre de tuiles ». Donc le score reste lisible. Mais des chiffres coupés à mi-hauteur se lisent comme une panne. La poser sous la puce, avant #230 |

### 03 — Grille

| N° | Verdict | Grav. | Motif |
|---|---|---|---|
| 03-1 | confirmé, corrigé | 3 | Cause exacte (`Accueil.uss:20-22`). Mais l'essai 4 le montre : mieux répartir ne guérit ni le vide ni la fadeur |
| 03-2 | confirmé, corrigé = 03-1 | 1 | « Il faut tout lire pour voir deux choix » est faux : deux titres gras et un « ou » entre filets le disent. Reste un tassement |
| 03-3 | confirmé, corrigé | 1 | Des retraits de 4 et 8 dp, personne ne les voit. L'aperçu et la grille centrés sous un titre à gauche, oui, surtout au téléphone : largeur fixe et échelle |
| 03-4 | confirmé, corrigé | 2 | Règle pensée pour la carte (« la carte restante rappelle le jeu »), appliquée où il n'y a pas de carte. Pour la couleur, l'échelle fait l'essentiel du trou |
| 03-5 | confirmé, corrigé = 02-12 | 3 | Cause fausse : les 96 dp ne sont pas « insuffisants », la colonne n'a pas défilé |
| 03-6 | confirmé, corrigé | 2 | Vrai entre l'attente et l'écran suivant. Les autres hauteurs ne se voient jamais l'une après l'autre |
| 03-7 | confirmé, corrigé | 2 | Personne ne voit les six versions ensemble, et « sous ce qui a échoué » est une règle qui se tient. À unifier : l'icône, l'alignement, la largeur de « Réessayer » |
| 03-8 | confirmé | 2 | Le bouton monte de 32 dp sous le doigt. Tout le monde le sent |
| 03-9 | écarté : goût | 0 | Des écarts de 2 dp ; un curseur en retrait d'un demi-diamètre est la forme courante. Rien ne saute aux yeux sur la capture |
| 03-10 | confirmé, corrigé | 3 | Les 104 dp fixent la hauteur du logo, pas le trou : deux objets dans 800 dp laisseront toujours un demi-écran. Il faut un dessin |
| 03-11 | confirmé | 2 | Vu : 38 px à gauche, 0 en bas. Cause exacte : barres masquées, la « zone sûre » finit au dernier pixel |
| 03-12 | confirmé = 02-14 | 2 | Même défaut, même règle |
| 03-13 | confirmé, corrigé | 1 | Vrai de la maquette, mais la spec (§7.4) a remplacé ce Journal par une liste simple. Rien à redessiner, ne pas recopier |
| 03-14 | confirmé, corrigé = 08-6 | 2 | L'en-tête, oui. Deux tableaux décalés de 60 px à deux écrans de distance, non |

### 04 — Bordures

| N° | Verdict | Grav. | Motif |
|---|---|---|---|
| 04-1 | confirmé, corrigé | 2 | Le bord du champ est trop pâle, défaut d'usage. Mais ce n'est pas la cause du fade : foncer les fonds ne change rien à l'impression (essai 5). Ne foncer que le bord des contrôles |
| 04-2 | confirmé, corrigé | 3 | En sombre seulement : un rond de la couleur du sol, contour de la couleur des rues. À régler dans #213, dont l'arrêt visuel est à venir |
| 04-3 | écarté : goût | 1 | Regardée en sombre, la feuille se lit : grands coins, poignée, titre. Le contour utile est en 09-3 ; l'ombre est exclue |
| 04-4 | confirmé, corrigé = 04-1 | 2 | Seul le champ est trop faible. Que « Réessayer » domine quand ça a échoué est juste, et le bouton Google est imposé |
| 04-5 | écarté : goût | 0 | Une même recette partout s'appelle de la cohérence. Personne ne prend un bandeau pour un champ. Le reste vient de maquettes dépassées |
| 04-6 | confirmé | 2 | Vu : une dalle grise pleine, plus forte que le champ qui la débloque. Cause exacte, spec UX §1.9 |
| 04-7 | confirmé = 03-11 | 2 | Même plaque |
| 04-8 | confirmé, corrigé | 2 | Un panneau qui coupe le texte derrière lui est normal. Reste réel, à 200 % : le bandeau cache le titre du pseudo, et cinq couleurs sur dix sont hors de vue sans indice |
| 04-9 | écarté : goût | 0 | Un filet entre deux lignes de liste est le dessin le plus ordinaire d'Android. L'essai 2 innocente les séparateurs |
| 04-10 | confirmé = 02-14 | 2 | Même pastille |
| 04-11 | confirmé | 3 | Choquant en sombre, à chaque saisie de code. La teinte vient sans doute du thème du téléphone : ailleurs, la bande aura une autre couleur |
| 04-12 | confirmé, corrigé = 08-1 | 3 | Vrai ; le succès d'abord, l'échec ensuite (08-4) |
| 04-13 | confirmé, corrigé = 07-3 | 3 | Même cause. Dessiner une arête entre deux toits ajouterait du bruit à une carte déjà chargée |
| 04-14 | confirmé, corrigé = 10-8 | 2 | Appuyé par 8-D. Mais l'hexagone en guise de séparateur tournerait vite au gadget : agir sur les coins et le relief |

### 05 — Typographie

| N° | Verdict | Grav. | Motif |
|---|---|---|---|
| 05-1 | écarté : goût | 0 | « Je ne veux pas de GROS CHIFFRES », dit trois fois ; et au soleil, il garde ses hexagones, pas son score (5.3). Reste à trancher la contradiction §1.2 contre §7.1 |
| 05-2 | confirmé, corrigé | 2 | L'essai 3 donne une voix au formulaire, mais agit bien moins que la surface ou le dessin. 32 gras crie ; un titre vers 26 ou 28 suffit |
| 05-3 | écarté : goût | 0 | Il a choisi « police système, sobre, invisible » (1 A) et le plus simple (10.3). Le caractère peut venir du dessin |
| 05-4 | confirmé, corrigé | 2 | Une décision définitive en 12 dp, lue à 9,4 au téléphone. L'encart en 16 dp suffit ; en faire le plus grand texte du bloc est un goût |
| 05-5 | écarté : déjà prévu | 0 | Le code à 40 dp est dans la spec (§1.2, §7.4) et #194. Dans le champ de l'Accueil, 20 dp se lisent bien |
| 05-6 | écarté : goût | 0 | Un libellé à 14 et graisse 500 sous un texte à 16 est l'usage d'Android. Le mot répété est traité en 02-4 |
| 05-7 | confirmé, corrigé = 08-7 | 3 | Vrai. L'argument de Segoe UI est un artefact du poste |
| 05-8 | confirmé | 3 | La cause commune la plus rentable : `SceneDeJeu.cs:69` prend la taille physique pour l'unité d'Android. À corriger avant de juger une taille ou un vide |
| 05-9 | confirmé = 02-14 | 2 | Même pastille |
| 05-10 | confirmé, corrigé = 02-8 | 2 | Vrai pour le site et le compte banni |
| 05-11 | écarté : goût | 0 | L'écran de mise à jour se lit dans l'ordre : marque, titre, explication, bouton. Personne n'y lit « une phrase continue » |
| 05-12 | confirmé, corrigé = 08-6 | 2 | Le manque de relief, oui. La police est un artefact : sur Android, ce sera Roboto |
| 05-13 | écarté : goût | 0 | L'écart est réel mais aucun joueur ne le verra : la spec prime. Préférer le titre à 30 gras est un goût |
| 05-14 | confirmé | 1 | « jeu. » et « toi. » seuls sur leur ligne se voient. Peu coûteux |

### 06 — Couleur

| N° | Verdict | Grav. | Motif |
|---|---|---|---|
| 06-1 | écarté : déjà prévu = 01-1 | 0 | La correction proposée est #214 et #215 |
| 06-2 | confirmé, corrigé = 07-3 | 3 | Bonne cause. Mais l'eau proposée (#C9E2F7) ne passe que de 1,06 à 1,08 de contraste avec le sol : plus bleue, pas plus visible au soleil |
| 06-3 | confirmé, corrigé | 2 | Cause juste. Gravité trop haute : il a coché « une seule couleur vive » (7 A) et rejette « trop de couleurs ». Une touche par écran, pas un aplat par ligne |
| 06-4 | confirmé, corrigé | 1 | Vrai de la maquette. La spec ne demande que le gras et « (toi) », et l'hexagone bleu lève le doute. Ne pas recopier le vert |
| 06-5 | confirmé, corrigé = 02-6 | 3 | Même défaut |
| 06-6 | écarté : goût | 0 | Le voile proposé diffère de l'actuel de 2,1 en ΔE (la distance entre deux couleurs) : à peine visible. Personne ne trouve un voile « sale » |
| 06-7 | confirmé, corrigé | 3 | L'essai 1 lui donne raison : c'est la variable qui agit le plus sur la fadeur. Mais « 98,7 % de beige » ne prouve rien, et le vert seul laisse un grand plan nu : lui joindre un dessin |
| 06-8 | confirmé, corrigé = 09-13 | 1 | Choix écrit et imposé par le calcul. Un succès se lit à sa coche. Seul le lien pose question |
| 06-9 | confirmé = 04-2 | 3 | Mêmes mesures |
| 06-10 | écarté : goût | 0 | Un bouton vert pâle sur fond noir est la forme courante du mode sombre, et l'écran se lit bien |
| 06-11 | confirmé, corrigé = 02-4 | 3 | Vrai, moins le chemin vert du curseur, qui est un goût. Le bouton éteint est en 04-6 |
| 06-12 | confirmé = 04-11 | 3 | Même bande |
| 06-13 | confirmé, corrigé = 08-7 | 3 | La marque, oui. Des couleurs de joueurs sur une page juridique, non |
| 06-14 | confirmé, corrigé = 02-7 | 2 | La meilleure des quatre pistes : un triangle moyen, sans pavé |

### 07 — Carte et écran Jeu

| N° | Verdict | Grav. | Motif |
|---|---|---|---|
| 07-1 | confirmé | 4 | Le constat le plus important du Jeu. Sur la recomposition, on voit des quartiers peints, plus un seul hexagone. À trancher avant #215. La correction touche le cadrage §7.2 |
| 07-2 | confirmé, corrigé | 3 | Vrai : on ne sait pas où commence la tuile d'à côté. Mais un trait de plus sur une carte chargée peut nuire : une couronne, à essayer à l'arrêt visuel de #215 |
| 07-3 | confirmé, corrigé | 3 | Cause exacte : l'écart n'est exigé qu'avec les joueurs. Une fois les territoires posés, une carte calme est un atout : écarter l'eau et les murs, pas tout |
| 07-4 | confirmé | 3 | Côte à côte, c'est flagrant. Explique une part de la déception, et pourquoi des règles justes sur la maquette échouent sur la carte |
| 07-5 | confirmé | 3 | `ProductionDeLaCarte.cs:98-112` : une seule largeur. La place vue ici est un cas extrême, la cause est générale |
| 07-6 | confirmé, corrigé | 2 | Le liseré noir garde le marqueur visible sur le blanc. Ajouter à #214 le cas « sur une rue » ; le mouvement au repos est exclu pour la batterie |
| 07-7 | confirmé, corrigé | 2 | Visible sur la recomposition. Mais le remède décale la couleur du joueur, que #215 veut exacte : à juger au téléphone |
| 07-8 | confirmé, corrigé | 3 | Le calcul suffit : sous le zoom 10, une tuile fait moins de 3 dp. « Jamais » est trop fort : toucher un joueur dans la liste y mène la caméra |
| 07-9 | écarté : goût | 0 | Il a demandé une « petite animation discrète » (5.4), une perte neutre (5.5), un arbitre (7.3). La pulsation prévue par #215 y répond |
| 07-10 | confirmé | 3 | Vu : un grand trou beige. Le motif de la spec est réfuté : #D6DECB est à 16,2 du joueur le plus proche, pour un plancher de 15 (recalculé). Et la nature est sa première image du jeu |
| 07-11 | confirmé, corrigé = 04-2 | 2 | En sombre ; en clair, le bouton se voit |
| 07-12 | confirmé, corrigé = 02-14 | 2 | Même pastille |
| 07-13 | confirmé, corrigé = 03-11 | 2 | « L'objet le plus lourd » seulement parce que les autres ne sont pas construits. La marge du bas, oui |
| 07-14 | écarté : goût | 0 | Mon œil va à la grande tache blanche du centre, comme le dit 07-5. Compter des bords n'est pas mesurer l'attention |

### 08 — Site

| N° | Verdict | Grav. | Motif |
|---|---|---|---|
| 08-1 | confirmé | 4 | Vu : après un geste sans retour, le titre propose encore de le faire. Le défaut le plus net des trois pages |
| 08-2 | confirmé, corrigé | 2 | Taper « supprimer » est déjà un vrai garde-fou, et la première phrase dit « effacé immédiatement ». Reste un bouton qui dit « se connecter » et qui supprime : la phrase juste au-dessus |
| 08-3 | confirmé | 3 | Lu dans `suppression.js:113-116` : bouton retiré, message vidé, jusqu'à 15 s. Non photographié |
| 08-4 | confirmé | 2 | Vu. L'ordre message puis bouton est déjà la règle du §1.7 |
| 08-5 | confirmé, corrigé | 2 | Une page juridique longue est normale. Un lien qui promet une réponse et dépose en haut ne l'est pas : des adresses de section d'abord, le sommaire ensuite |
| 08-6 | confirmé | 3 | 24 contre 20 px : à l'œil, un seul niveau. L'échelle vient d'une petite boîte de téléphone |
| 08-7 | confirmé | 3 | Aucun signe, le nom en noir, sur la page qui demande une connexion Google |
| 08-8 | confirmé | 2 | Code et images concordent. Défaut de message plus que de dessin, mais il inquiète pour rien |
| 08-9 | écarté : goût | 0 | Une colonne étroite centrée est l'usage pour un long texte. Le vide autour ne gêne personne |
| 08-10 | confirmé, corrigé = 04-1 | 1 | Le bord, oui. Le silence sur un mot faux est bénin : la consigne montre le mot en gras |
| 08-11 | écarté : goût | 0 | Réglage par défaut des navigateurs, lisible. À prendre en passant, une ligne de style |
| 08-12 | confirmé, corrigé | 1 | Le bas de page est un goût. L'adresse de contact absente de la page de suppression est un manque réel |
| 08-13 | écarté : goût | 0 | Un lien souligné se reconnaît sans sa couleur |

### 09 — Cohérence

| N° | Verdict | Grav. | Motif |
|---|---|---|---|
| 09-1 | confirmé, corrigé = 07-4 | 3 | « Toute partie neuve aura ce visage » est faux (§2). Refaire la maquette sur la vraie carte est la bonne piste |
| 09-2 | confirmé, corrigé = 02-7 | 2 | Même feuille |
| 09-3 | confirmé, corrigé | 1 | La contradiction entre les textes est réelle. Mais « à plat » est son choix (10 B), et l'expérience n'y voit pas la cause du fade. Rayer les ombres de la spec, un contour de 1 dp |
| 09-4 | confirmé = 02-4 | 3 | Même défaut |
| 09-5 | confirmé = 08-7 | 3 | Même défaut |
| 09-6 | confirmé, corrigé = 03-7 | 2 | Même défaut |
| 09-7 | confirmé | 3 | L'essai 6 lui donne raison : c'est la variable qui agit le plus sur le vide, sans toucher au §1. Cause exacte, spec UX §1.8 |
| 09-8 | confirmé, corrigé = 04-2 | 3 | Les mesures, oui ; « éteint plutôt que sombre » est un goût |
| 09-9 | confirmé = 05-8 | 3 | Cause vérifiée dans le code |
| 09-10 | confirmé, corrigé = 03-6 | 2 | Même défaut |
| 09-11 | confirmé, corrigé = 05-4 | 1 | L'encart, oui : sa couleur est déclarée et jamais employée. Le trait parcouru est un goût, la durée étant écrite en clair |
| 09-12 | confirmé | 2 | Deux formes pour « joueur », et la spec se contredit. Des hexagones partout, c'est la seule phrase qu'il a gardée de la direction D |
| 09-13 | confirmé, corrigé | 1 | Sur Connexion, la discrétion est voulue. Reste « Lire les conditions », seul accès à l'information, qui a l'air d'un sous-titre : le souligner |
| 09-14 | confirmé = 03-11 | 2 | Même plaque |

### 10 — Personnalité

| N° | Verdict | Grav. | Motif |
|---|---|---|---|
| 10-1 | écarté : faux | 0 | Une partie neuve n'ouvre pas sur cet écran : la tuile de départ est prise dès l'arrivée (cadrage §4.1), avec marqueur et score. Ce qui reste vrai, les parcs effacés, est en 07-10 |
| 10-2 | confirmé, corrigé | 2 | L'abandon sans explication du duel 11 est vérifié. Mais un grain fin serait invisible au téléphone ; le relief au trait (09-7) fait le travail |
| 10-3 | confirmé, corrigé | 2 | Lu dans le code, jamais filmé : coupes sèches, et l'entrée en partie repasse par l'attente. Appuyé par le duel 12 A. À voir en mouvement avant de fixer un remède |
| 10-4 | confirmé, corrigé = 02-6 | 3 | Même défaut ; les pastilles en hexagone sont en 09-12 |
| 10-5 | écarté : déjà prévu | 0 | La pulsation de la tuile prise est dans #215, et il a demandé « une petite animation discrète ». Un tourniquet d'attente standard ne déçoit personne |
| 10-6 | confirmé, corrigé = 09-7 | 3 | Le relief, oui. Redessiner les icônes, non : il a coché « trait fin » et le plus simple |
| 10-7 | confirmé | 3 | Vu : une gélule, sans hésitation. Garder sa forme de « tic-tac », changer la coupe. À décider avant #214 |
| 10-8 | confirmé, corrigé | 2 | Trois réponses concordantes du brief, contre une feuille à 28 dp. Baisser les rayons suffit ; le coin coupé à 120° est un pari à essayer |
| 10-9 | confirmé, corrigé = 02-7 | 2 | Les faux hexagones se voient, mais la spec a déjà abandonné cette planche |
| 10-10 | confirmé = 08-7 | 3 | Même défaut |
| 10-11 | confirmé | 1 | Vu au banc. Cause plausible, non testée. Réparation simple |
| 10-12 | confirmé, corrigé | 2 | L'écran sombre d'Unity en mode clair, oui. Une attente sans signe d'activité est une décision bornée à 10 s ; il déteste attendre (2.1), pas regarder un logo |
| 10-13 | écarté : faux | 0 | La phrase choisie existe, là où elle est vraie : après 5 min de coupure. Avant, et sur l'écran photographié, hors partie, elle mentirait |
| 10-14 | confirmé, corrigé | 1 | Vrai des maquettes. Ombres et capitales sont hors brief, les bulles hors spec : ne pas les recopier dans #191 et #194 |

## 5. Ce qui reste

À garder en tête, par ordre d'effet attendu sur la déception :

1. **07-1**, avec 07-5, 07-3 et 07-10 : sans cela, le Jeu décevra même terminé.
2. **01-2**, par 09-7 (le dessin, contre le vide) et 06-7 (la masse colorée, contre la fadeur).
3. **05-8** : l'échelle, avant tout réglage de taille ou d'espace.
4. **08-1**, avec 08-7 et 08-6 : le site.
5. **02-4, 02-6, 04-11, 02-12** : les gestes les plus fréquents de l'Accueil.
6. **10-7 et 02-14** : à décider avant que #214 et #230 ne les construisent.

Hypothèses prises : la gravité est jugée pour un joueur qui n'a pas lu la spec ; une maquette remplacée par la spec compte comme un avertissement, pas comme un défaut à réparer ; les issues citées ont été lues le 27 décembre 2026.
