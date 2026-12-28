# Critique 04 — Ce qui délimite

Bordures, coins arrondis, fonds, conteneurs, séparateurs, profondeur.

**Quelques mots expliqués une fois.**

- **dp** : l'unité de mesure d'Android. Sur le téléphone de l'audit, 1 dp fait 2,35 pixels ; sur le banc Unity, 3.
- **Rapport de contraste** : combien deux couleurs diffèrent en clarté. 1:1, c'est la même clarté ; 21:1, du noir sur du blanc. Pour le bord d'un contrôle qu'on doit repérer, les règles d'accessibilité demandent **3:1** (WCAG 1.4.11).
- **Conteneur** : toute surface qui en porte d'autres (carte, plaque, feuille, boîte).
- **Feuille** : le panneau qui monte du bas. **Voile** : la couche sombre posée sur l'écran derrière elle.
- **Jeton** : une valeur nommée une fois et réutilisée partout (`outline`, `surface`, `accent`…).
- **Élévation** : l'impression qu'un objet flotte au-dessus d'un autre, d'ordinaire donnée par une ombre.
- **Filet** : un trait fin qui sépare deux zones.

**Méthode.** Images regardées d'abord, relevés des photographes lus ensuite. Épaisseurs et couleurs relevées au pixel sur les captures ; contrastes calculés par la formule WCAG. Ce qui est un jugement est dit comme tel.

---

## Verdict

Pour détacher un objet de son fond, une interface a trois moyens : un trait, une différence de fond, une ombre. Ici les trois sont presque éteints **en même temps** : trait à 1,5:1, fonds à 1,1:1, aucune ombre. Chaque choix se défend seul ; ensemble, ils donnent un écran pâle où tout est posé à plat et où rien n'a l'air fini.

Les quelques bords francs sont au mauvais endroit : le bouton secondaire et le bouton Google sont bien dessinés, le champ où l'on tape le code ne l'est pas. Et la même boîte (fond clair, trait fin) sert au champ, au message, au bouton et à la mention légale.

La cause est surtout dans les documents : le jeton `outline` a un tiret à la place d'un contrôle de contraste, et l'identité promet « du papier, un trait » sans jamais vérifier que ce trait se voit.

---

## Forces, à garder

1. **Le bord au toucher du champ** est net : 5 px, 10,5:1 en clair et 15,6:1 en sombre. Le trait s'épaissit sans déplacer le texte (`Champs.uss:26-41`). C'est la preuve que le système sait dessiner un bord.
2. **L'erreur du champ** : trait rouge, icône et texte rouges, trois signaux d'accord entre eux (`telephone/accueil-code-faux-clair.png`).
3. **La pastille choisie** : anneau de 7 px et coche, impossible à confondre avec les neuf autres, dans les deux modes.
4. **La feuille en mode clair** : grands coins de 66 px et voile donnent 2,7:1. On comprend tout de suite qu'elle est au-dessus.
5. **Les coins suivent une échelle simple** (8, 16, 28, rond) et sont employés selon la taille de l'objet. Je n'ai trouvé aucun coin emboîté franchement faux : boîte à 16 avec boutons à 8 et 24 dp d'écart, c'est correct.
6. **Le territoire sans trait intérieur** entre deux tuiles du même joueur (maquettes et aperçu de couleur) : une masse, pas un quadrillage. À ne pas perdre.
7. **Le marqueur du joueur** (`maquettes/marqueur-carte-sur-fond-clair.png`) : le seul objet cerné d'un trait épais et foncé, et le seul qui a du caractère.

---

## Constats

### 04-1 — Rien ne se détache : trait, fond et ombre sont presque nuls en même temps

- **Image** : `captures/telephone/accueil-repos-clair.png`, `captures/telephone/accueil-repos-sombre.png`
- **Zone** : le champ du code, x 38 à 1042, y 1331 à 1462.
- **Mesure** : trait de 2 px (1 dp arrondi vers le bas), 1,51:1 avec l'écran en clair, 1,76:1 en sombre, pour 3:1 demandés. Fond du champ contre fond d'écran : 1,13:1 en clair, 1,11:1 en sombre. Ombre : aucune dans toute l'app.
- **Cause** : jeton `outline` (`Jetons/Clair.uss:10`, `Jetons/Sombre.uss:11`), employé par `Champs.uss:33-35`. Spec §1.5 : la colonne « Contrôle » de `outline` vaut « — », le contraste n'a jamais été vérifié. Le même § reconnaît que les trois surfaces claires « ne se distinguent pas entre elles, et c'est assumé », tant qu'aucune information n'en dépend. Or le bord du champ en dépend.
- **Effet ressenti** : on voit un écran beige avec des boîtes à peine dessinées. Vide, le champ passe pour une zone inactive. Dehors, au soleil, il disparaît.
- **Gravité** : 4. C'est la cause commune de la moitié des constats suivants.
- **Piste** : séparer deux rôles. `outline` reste pour les simples séparations ; le bord d'un contrôle prend une couleur qui tient 3:1. `on-surface-muted`, déjà dans la palette, donne 5,44:1 en clair et 7,02:1 en sombre.

### 04-2 — Sur la carte, le bouton rond et la plaque se fondent dans le décor

- **Image** : `captures/telephone/jeu-decentre-sombre.png`, `captures/telephone/jeu-carte-loin-sombre.png`, `captures/telephone/jeu-decentre-clair.png`
- **Zone** : bouton « Recentrer », x 911 à 1042, y 2044 à 2174 ; plaque Mapbox, x 38 à 797, y 2325 à 2399.
- **Mesure** : sur trois vues et deux modes, **100 % du tour du bouton reste sous 2:1**, en prenant à chaque degré le meilleur du trait et du fond. En sombre, le fond du bouton (`#1A1E1A`) et le sol (`#191D1A`) sont à 1,01:1, et le trait (`#3A403A`) et les routes (`#3C403C`) à 1,01:1 : l'un disparaît sur le sol, l'autre sur les routes. En clair, le fond du bouton sur une route est à 1,03:1.
- **Cause** : spec §1.3 demande un contour « dans le neutre **sombre** », « sans quoi un bouton blanc devient invisible » ; le code met `outline`, un beige pâle en clair (`Attribution.uss:24-26` ; `Boutons.uss:78-85` sur la branche `feat/camera-recentrer`, d'où vient la build). Spec §3.2 donne aux routes sombres presque la valeur d'`outline`.
- **Effet ressenti** : en sombre, on voit un viseur vert posé sur la carte, pas un bouton. En clair, un rond pâle parmi des formes pâles.
- **Nuance** : sur un territoire coloré, le bouton ressortira bien (maquette, sur l'ocre). Le défaut touche la carte neutre, donc le début de partie.
- **Gravité** : 3
- **Piste** : tenir la promesse du §1.3 : contour en `on-surface-muted`, soit 3,96:1 au pire (sur une route sombre) et de 4,3 à 6,4:1 sur les autres surfaces mesurées, et en sombre un fond de contrôle nettement plus clair que le sol.

### 04-3 — En sombre, la feuille et la boîte de confirmation n'ont plus de bord

- **Image** : `captures/telephone/feuille-couleur-3-sombre.png`, `captures/unity/modale-pseudo-sombre.png`
- **Zone** : bord haut de la feuille, y = 1080, sur toute la largeur ; boîte, x 60 à 1020, y 783 à 1617.
- **Mesure** : panneau contre voile, 1,18:1 en sombre contre 2,73:1 en clair. Ni trait ni ombre. Calculé, non vu : au-dessus d'une route sombre de la carte, l'écart tomberait à 1,01:1.
- **Cause** : spec §1.3, §2.5 et §2.6 promettent l'élévation la plus forte (`elev-6`) ; `Feuille.uss:2-3` et `Modale.uss:2-3` disent qu'Unity n'a pas de propriété d'ombre et que « le voile la détache du fond ». C'est vrai en clair, faux en sombre. Le bandeau, lui, a reçu un trait de secours ; pas ces deux-là. Les maquettes ont 22 ombres sur leurs composants et un trait au bord des feuilles, mais aucune feuille n'y est dessinée en sombre.
- **Effet ressenti** : la feuille ne semble pas passer devant, elle ressemble à un changement de teinte à mi-écran.
- **Gravité** : 3
- **Piste** : en sombre, un trait clair de 1 dp sur le bord haut de la feuille et autour de la boîte, et une surface plus claire quand l'objet est plus haut. L'ombre par une image étirée est à étudier : faisabilité non vérifiée ici.

### 04-4 — La force des traits est à l'envers de l'importance

- **Image** : `captures/unity/pseudo-serveur-injoignable-sombre.png`, `captures/unity/connexion-bandeau-clair.png`
- **Zone** : première image, champ y 570 à 738 et « Réessayer » y 870 à 1014 ; seconde, bandeau y 48 à 288 et bouton Google y 2016 à 2184.
- **Mesure** : même largeur, même coin, même épaisseur, mais « Réessayer » a un trait à 15,6:1 et le champ à 1,76:1, soit **neuf fois moins**. En clair, 10,5 contre 1,51. Sur Connexion, l'alerte est à 1,51:1 et le bouton Google à 3,87:1.
- **Cause** : spec §1.9 donne `accent` au contour du bouton secondaire et `outline` au champ au repos (`Boutons.uss:57-58`, `Champs.uss:33-35`). Le seul contour neutre qui atteint 3:1 dans l'app est celui que Google impose (`Connexion.uss:64`).
- **Effet ressenti** : l'œil va à l'action de secours, pas à la saisie. L'objet le mieux dessiné de l'écran d'entrée n'est pas d'Arpendo.
- **Gravité** : 3
- **Piste** : classer les traits en trois forces : séparation légère, contrôle, état actif. Le champ passe au deuxième rang, le secondaire y redescend, l'accent reste à l'état actif.

### 04-5 — La forme ne dit pas le rôle : la même boîte pour tout, et trois boîtes pour un seul rôle

- **Image** : `captures/unity/pseudo-hors-ligne-clair-200.png`, `captures/unity/connexion-bandeau-clair.png`, `captures/maquettes/partie-inviter-clair.png`, `captures/maquettes/accueil-rejoindre-ou-creer-apres-connexion-clair.png`
- **Zone** : première image, message y 48 à 576 et champ y 1056 à 1260 ; « Partager » y 752 à 868 ; « Créer une partie » y 1254 à 1370 ; ligne sous le code, y = 772, et filet « ou », y = 990.
- **Mesure** : bandeau (à lire), champ (à remplir), plaque Mapbox (mention légale) et bouton rond (à toucher) ont la même recette : fond `surface`, trait de 1 dp en `outline`. Bandeau et champ ont la même largeur, de 48 à 1032 px ; seul le coin change (16 contre 8 dp). À l'inverse, le bouton secondaire a trois dessins : transparent à trait vert dans l'app, fond clair à trait vert à l'Accueil des maquettes, trait beige à 1,71:1 sur « Partager ». Dans la maquette de l'Accueil, le champ est une simple ligne, identique au filet « ou » placé 218 px plus bas.
- **Cause** : spec §1.3 et §1.9 donnent la même recette à tout ce qui flotte et au champ ; les maquettes n'ont pas été reprises depuis.
- **Effet ressenti** : on lit chaque boîte pour savoir ce que c'est, au lieu de le reconnaître. L'ensemble paraît répétitif et provisoire.
- **Gravité** : 3
- **Piste** : une recette par rôle. Par exemple : on remplit un creux (fond plus foncé que l'écran, trait net), on touche un plein, on lit un message sans boîte de champ (une barre de couleur ou un fond teinté).

### 04-6 — Le bouton éteint est le bloc le plus lourd de l'écran

- **Image** : `captures/telephone/accueil-repos-clair.png`, `captures/telephone/feuille-couleur-aucune-clair.png`
- **Zone** : « Rejoindre », x 38 à 1042, y 1566 à 1697 ; « Entrer dans la partie », y 2231 à 2362.
- **Mesure** : 1004 × 131 px pleins en `#C7C3B5`, exactement la couleur du trait du champ juste au-dessus. Même surface que le champ, mais plus foncée : 1,51:1 avec l'écran, contre 1,13:1 pour le champ. Libellé à 3,60:1. Le jeton `outline` a 10 emplois sur `main` : quatre bords (champ, bandeau, plaque, secondaire éteint), un filet, un rail, les crans, le remplissage du bouton éteint, les hexagones sans couleur, les courbes du décor ; un onzième sur la branche du bouton rond.
- **Cause** : `Boutons.uss:85-87` ; spec §1.9, « Désactivé : fond `outline` ».
- **Effet ressenti** : au premier écran, on voit une dalle grise avant l'endroit où taper. L'objet qui ne sert pas encore domine celui qui le débloque.
- **Gravité** : 3
- **Piste** : un bouton éteint s'efface : sans fond, trait léger, libellé atténué ; ou un fond à mi-chemin entre l'écran et `outline`. Réserver `outline` aux traits.

### 04-7 — La plaque Mapbox est à moitié posée, à moitié collée au bord

- **Image** : `captures/telephone/jeu-decentre-clair.png`, `captures/telephone/jeu-carte-vide-clair.png`
- **Zone** : x 38 à 797, y 2325 à 2399.
- **Mesure** : 38 px de marge à gauche, **0 px en bas** : le trait bas occupe les deux dernières lignes de l'écran, sous deux coins arrondis. Dedans, 9 px entre le trait et le logo pour un coin de 19 px. 759 px de large, 70 % de l'écran : au repos, c'est le seul objet d'interface de l'écran Jeu.
- **Cause** : `Attribution.uss:10-15` : `margin: 0 var(--space-4)`, `padding: 0 var(--space-1)`. Elle est posée « tout en bas de la zone sûre » (`Attribution.uss:2-3`) ; en plein écran, cette zone finit au bord de la dalle.
- **Effet ressenti** : une boîte de saisie qui glisse hors de l'écran. La mention légale devient l'élément le plus dessiné de l'écran de jeu.
- **Gravité** : 3
- **Piste** : choisir. Soit elle flotte, avec la même marge en bas qu'à gauche ; soit elle s'accroche au bord, sans coin ni trait bas. Dans les deux cas, plus discrète : la règle du fond opaque (§1.5) n'impose ni un trait ni cette largeur.

### 04-8 — Les surfaces tranchent le texte sans rien pour l'annoncer

- **Image** : `captures/unity/pseudo-hors-ligne-clair-200.png`, `captures/unity/modale-pseudo-clair.png`, `captures/unity/feuille-avertissement-sombre-200.png`, `captures/unity/feuille-couleur-choisie-clair-200.png`
- **Zone** : bas du bandeau, y = 575 ; haut de la boîte, y = 783 ; bas du texte de la feuille, au-dessus de « J'ai compris » ; bas de la grille, y = 2184.
- **Mesure** : le bandeau coupe « pseudo » par le haut des lettres et cache « Choisis ton ». La boîte coupe la ligne « Camille_75 est disponible. » et, plus étroite de 12 px de chaque côté que la colonne, laisse dépasser des tranches de lettres et de cadre. À 200 %, le texte de la feuille est coupé à mi-lettre et la seconde rangée de couleurs est entièrement cachée : ni trait, ni fondu, ni ombre au bord.
- **Cause** : pas d'ombre (04-3) ; boîte de 320 dp sur une colonne de 328 (`Modale.uss:28`, spec §2.6) ; aucune marque de défilement dans `Feuille.uss:61-65`.
- **Effet ressenti** : cela ressemble à un défaut d'affichage plutôt qu'à deux couches. On peut ne jamais savoir que cinq couleurs restent plus bas.
- **Nuance** : à taille normale sur le téléphone, la feuille tombe dans un blanc et ne coupe rien. Les deux coupes de la feuille et celle du bandeau sont à 200 % ; celle de la boîte est à taille normale, sur le banc de 360 dp.
- **Gravité** : 3
- **Piste** : aligner la boîte sur la colonne (328 dp) ; poser un filet au-dessus du bouton fixe dès que le contenu continue dessous ; donner au bandeau une place qui pousse le contenu, au lieu de le recouvrir.

### 04-9 — Les maquettes découpent tout au filet

- **Image** : `captures/maquettes/partie-joueurs-ouvert-par-le-bouton-d-action-clair.png`, `captures/maquettes/parametres-modale-depuis-la-partie-clair.png`
- **Zone** : traits à y = 266, 340, 468, 596, 724, 852, 978 ; Paramètres, y = 869, 997, 1109, 1365, 1454.
- **Mesure** : 7 traits de bord à bord pour 5 joueurs, plus un trait vertical et le trait de l'onglet actif. Le dernier, y = 978, ne sépare Nour de rien. Dans Paramètres, 5 traits (6 hors partie) : le titre « CETTE PARTIE » est enfermé entre deux traits, « INFORMATIONS » n'en a qu'un au-dessus. Les traits partent de x = 0, le texte de x = 32.
- **Cause** : `ecran-jeu.html`, 20 `border-top:1px solid #C7C3B5` ; le principe de l'identité (`03-identite-visuelle.md` §1) : « des séparateurs plutôt que des cartes ».
- **Effet ressenti** : un classement entre amis qui ressemble à un tableau de gestion. Le regard bute sur les traits avant les noms.
- **Gravité** : 2
- **Piste** : les lignes ont déjà 64 dp de haut : l'espace suffit. Garder un filet là où le sujet change, et retirer celui qui suit le dernier joueur.

### 04-10 — La pastille de variation recouvre le score qu'elle commente

- **Image** : `captures/maquettes/jeu-etat-nominal-clair.png`, `captures/maquettes/jeu-mode-sombre-sombre.png`
- **Zone** : x 303 à 391, y 136 à 184, sur la puce de score x 32 à 417, y 96 à 176.
- **Mesure** : la pastille couvre « pts » presque entier et le bas des deux derniers chiffres de « 12 400 », puis dépasse de 8 px sous la puce. Deux contours presque pareils se croisent : coins de 16 dp contre demi-cercles de 12 dp, fonds à 1,13:1.
- **Cause** : spec §7.1, point 3 : « posée par-dessus le bloc de score », « ne consomme aucune largeur ». Dans la maquette, l'animation (`ecran-jeu.html:14`) remplace en plus le centrage vertical, d'où le débord.
- **Effet ressenti** : un autocollant mal placé, au moment précis où le joueur gagne ou perd, donc où il regarde.
- **Gravité** : 3, sur maquette : l'app ne l'affiche pas encore.
- **Piste** : la poser à côté ou sous la puce, à cheval sur aucun texte ; ou faire changer le nombre lui-même, sans second contenant.

### 04-11 — Clavier ouvert, une bande rose coupe le haut de l'écran

- **Image** : `captures/telephone/accueil-code-partiel-sombre.png`, `captures/telephone/accueil-code-complet-clair.png`
- **Zone** : y 0 à 135, sur les 1080 px de large.
- **Mesure** : aplat `#FFEDEB`, qui n'est pas une couleur d'Arpendo, le même en clair et en sombre. Bord droit net à travers le signe, dont l'hexagone et les deux anneaux sont tronqués. Présent sur les captures au clavier ouvert, donc à chaque saisie d'un code.
- **Cause** : non vérifiée. Piste sérieuse : l'app démarre en plein écran (`ProjectSettings.asset:73`, `androidStartInFullscreen: 1`) ; le clavier fait revenir les barres d'Android, et celle du haut est peinte par le système, sans que l'app s'en occupe.
- **Effet ressenti** : en sombre, une plaque claire au-dessus d'un écran noir : on croit à un bug.
- **Gravité** : 4
- **Piste** : garder l'app sous la barre d'état quand le clavier s'ouvre, ou lui donner la couleur de l'écran ; et ne pas laisser le signe à moitié visible.

### 04-12 — Sur le site, un succès, un échec et un paragraphe ont la même forme

- **Image** : `captures/site/suppression-du-compte-google-indisponible-clair.png`, `captures/site/suppression-du-compte-supprime-clair.png`, `captures/site/suppression-du-compte-preparation-en-echec-sombre.png`
- **Zone** : message d'échec, y 1310 à 1405 ; message de succès, y 730 à 780.
- **Mesure** : le message a la taille, la graisse, la couleur et la marge du texte courant : aucun fond, trait, icône ni couleur. L'espace avant « Ton compte Arpendo a été supprimé. » est celui de n'importe quel paragraphe. La zone qui efface le compte n'a ni bord ni fond propre ; son champ est à 1,51:1 (1,76 en sombre).
- **Cause** : `infra/site/site.css` ne contient aucune règle pour `#message` ; `suppression-du-compte.html` le pose comme un `<p>` ordinaire.
- **Effet ressenti** : après un geste irréversible, on cherche si c'est fait. La page paraît être un document brut, pas un service du jeu.
- **Gravité** : 3
- **Piste** : un vrai conteneur de résultat (icône, trait ou fond, distance franche avec le texte), et la zone de confirmation réunie dans un seul cadre.

### 04-13 — La carte est une nappe : bâtiments, sol et eau se confondent

- **Image** : `captures/telephone/jeu-repos-clair.png`, `captures/telephone/jeu-decentre-clair.png`
- **Zone** : l'îlot x 380 à 800, y 1160 à 1800 ; les toits en haut, y 0 à 500.
- **Mesure** : toit contre sol 1,07:1, toit contre mur 1,11:1, toit contre eau 1,01:1, route contre sol 1,24:1 ; en sombre 1,12, 1,18, 1,20 et 1,62. Les toits occupent 48 % de la vue au repos, d'une seule couleur : deux bâtiments qui se touchent n'ont aucune limite entre eux.
- **Cause** : couleurs du fond, spec §3.2, choisies pour rester loin des dix couleurs des joueurs ; l'écart **entre elles** n'est pas mesuré. `Bati.shader` peint le toit et les murs en aplat, sans lumière ni arête.
- **Effet ressenti** : l'écran principal ressemble à une maquette en carton blanc. On ne reconnaît pas sa rue, et rien ne donne envie d'y aller. En partie jugement : une carte calme est voulue, pour laisser parler les territoires, absents de ces captures.
- **Gravité** : 3
- **Piste** : garder les teintes neutres, écarter leurs clartés : murs plus foncés, eau franchement distincte, et une fine arête ou une lumière simple qui sépare deux toits. À revérifier contre les dix couleurs.

### 04-14 — Aucun bord ne vient d'Arpendo

- **Image** : `captures/telephone/feuille-couleur-aucune-clair.png`, `captures/unity/pseudo-disponible-clair.png`, `captures/telephone/accueil-repos-clair.png`
- **Zone** : l'aperçu, x 428 à 653, y 1301 à 1526 ; les courbes du Pseudo, x 648 à 1032, y 0 à 384 ; le signe, x 428 à 653, y 481 à 706.
- **Mesure** : la marque a deux figures, l'hexagone et la courbe de niveau. Aucun bouton, champ, feuille, bandeau ou plaque ne les reprend : tous sont des rectangles arrondis ou des ronds. Les anneaux du signe font 11 px d'épaisseur, les traits de l'interface 2 px. Là où la marque paraît, elle s'efface : courbes à 1,51:1, socle de l'aperçu à 1,13:1 (1,11 en sombre).
- **Cause** : `03-identite-visuelle.md` §1 promet « du papier, un trait » ; spec §1.3 n'en garde que des rayons d'angle standards et un trait de 1 dp. `Pseudo.uss:36`, `Couleurs.uss:12`.
- **Effet ressenti** : cachez le logo, et l'écran peut appartenir à n'importe quelle application Android. C'est un jugement, mais il explique en partie le « décevant sans savoir pourquoi ».
- **Gravité** : 3
- **Piste** : donner au trait un vrai rôle : une épaisseur de marque (2 à 3 dp) sur les objets importants, l'hexagone ou la courbe comme forme de séparation ou d'état. Un seul motif, bien visible, plutôt que partout.

---

## Tableaux de mesure

### Toutes les bordures

« Fond » : la surface sur laquelle l'objet est posé. « Dedans » : son propre remplissage. Contrastes du trait, clair / sombre.

| Objet | Épaisseur | Pixels au téléphone | Couleur | Contre le fond | Contre le dedans | Rôle | Avis |
|---|---|---|---|---|---|---|---|
| Champ au repos | 1 dp | 2 | `outline` | 1,51 / 1,76 | 1,71 / 1,59 | dire « tape ici » | trop faible |
| Champ actif | 2 dp | 5 | `accent` | 10,49 / 15,62 | 11,86 / 14,09 | état | bon |
| Champ en erreur | 1 dp (2 si actif) | 2 (5) | `danger` | 5,59 / 10,96 | 6,32 / 9,88 | état | bon |
| Bouton secondaire | 1 dp | 2 (déduit) | `accent` | 10,49 / 15,62 | transparent | dire « bouton » | plus fort que le champ |
| Secondaire éteint | 1 dp | 2 (déduit) | `outline` | 1,51 / 1,76 | transparent | état | non vu en image |
| Bouton Google | 1 dp | 2 (déduit) | `#747775` / `#8E918F` | 3,87 / 5,88 | sans objet (imposé) | imposé | bon |
| Bandeau | 1 dp | 2 (déduit) | `outline` | 1,51 / 1,76 sur l'écran ; 1,43 / 1,60 sur le sol | 1,71 / 1,59 | remplacer l'ombre | trop faible |
| Plaque Mapbox | 1 dp | 2 | `outline` | 1,20 à 1,76 / 1,01 à 1,60 | 1,71 / 1,59 | détacher de la carte | trop faible, coupée en bas |
| Bouton rond | 1 dp | 2 | `outline` | 1,20 à 1,76 / 1,01 à 1,60 | 1,71 / 1,59 | détacher de la carte | trop faible |
| Pastille de couleur | 1 dp à 25 % | 2 | `on-surface` | selon la couleur | 1,26 à 1,59 en clair | cerner | discret, sans gêne |
| Pastille choisie | 3 dp | 7 | `on-surface` | 16,47 / 14,02 | selon la couleur | état | bon |
| Aperçu, hexagones | 1 dp à 25 / 30 % | 2 | `on-surface` | — | comme la pastille | imiter la carte | discret |
| Feuille | aucune | 0 | — | 2,73 / **1,18** (fond contre voile) | — | — | manque en sombre |
| Boîte | aucune | 0 | — | 2,73 / **1,18** (fond contre voile) | — | — | manque en sombre |
| Filet « ou » | 1 dp | 2 | `outline` | 1,51 / 1,76 | — | séparer | acceptable, le mot fait le travail |
| Rail du curseur | 2 dp | 5 | `outline` | 1,51 / 1,76 | — | contrôle | faible pour un contrôle |
| Filets du site | 1 px CSS | — | `outline` | 1,51 / 1,76 | — | lignes de tableau | juste, à sa place |

Un trait de 1 dp devrait faire 2,35 px : il est rendu à 2, donc 15 % plus fin que prévu. Celui de 2 dp est rendu à 5 : l'écart entre repos et actif est plus grand que dans la spec (2,5 fois au lieu de 2).

### Tour du bouton rond, mesuré degré par degré (360 points)

Part du tour, en %. « Meilleur » : le plus fort du trait et du fond.

| Vue | Mode | Fond sous 1,1:1 | Trait sous 1,1:1 | Meilleur sous 1,5:1 | Meilleur sous 2:1 |
|---|---|---|---|---|---|
| jeu-decentre | clair | 12 | 0 | 88 | 100 |
| jeu-decentre | sombre | 31 | 10 | 59 | 100 |
| jeu-carte-loin | clair | 12 | 0 | 87 | 100 |
| jeu-carte-loin | sombre | 38 | 13 | 49 | 100 |
| jeu-carte-deplacee | clair | 49 | 0 | 50 | 100 |
| jeu-carte-deplacee | sombre | 5 | 16 | 79 | 100 |

### Fonds voisins

| Paire | Clair | Sombre | Où |
|---|---|---|---|
| `surface` / `surface-dim` | 1,13 | 1,11 | champ, bandeau, aperçu |
| `surface` / sol de la carte | 1,20 | **1,01** | bouton rond, plaque, bandeau |
| `surface` / route | **1,03** | 1,60 | bouton rond, plaque |
| `outline` / route | 1,76 | **1,01** | leur trait |
| `outline` / `surface-dim`, en aplat | 1,51 | 1,76 | bouton éteint |
| toit / sol | 1,07 | 1,12 | carte |
| toit / mur | 1,11 | 1,18 | carte |
| toit / eau | **1,01** | 1,20 | carte |
| route / sol | 1,24 | 1,62 | carte |

### Rayons

| Valeur | Pixels au téléphone | Objets |
|---|---|---|
| 2 dp | 5 | poignée de la feuille ; coin de la bulle du journal (maquettes) |
| 8 dp | 19 | boutons, champ, plaque Mapbox, bulles (maquettes) |
| 16 dp | 38 | bandeau, boîte, aperçu de couleur, puces (maquettes) |
| 28 dp | 66 | feuille ; journal et avertissement (maquettes) |
| rond | — | bouton rond, pastilles, crans, poignée du curseur, delta (maquettes) |
| angles vifs | — | hexagones |

Emboîtements vérifiés : boîte 16 et boutons 8 à 24 dp d'écart ; journal 28 et bulles 8 à 16 dp ; aperçu 16 et hexagones. Rien de choquant. La seule paire gênante est la puce de 16 dp sous la pastille ronde de 12 dp (04-10).

### Conteneurs, et ce qui les détache vraiment

| Conteneur | Trait | Fond | Ombre dans la spec | Ombre rendue |
|---|---|---|---|---|
| Champ | faible | nul | — | — |
| Bandeau | faible | nul | `elev-1` | aucune |
| Bouton rond | faible | nul à faible | `elev-3` | aucune |
| Plaque Mapbox | faible | nul à faible | — | — |
| Feuille | aucun | bon en clair, nul en sombre | `elev-6` | aucune |
| Boîte | aucun | bon en clair, nul en sombre | `elev-6` | aucune |
| Aperçu de couleur | aucun | nul | — | — |
| Pages du site | aucun | aucun conteneur, hors le champ | — | — |

Quatre composants livrés ont une ombre promise ; aucun ne l'a.

---

## Vu en passant, sans en faire un constat

- **Signe** : de fins traits parasites marquent l'anneau extérieur, sur le téléphone comme au banc (`accueil-repos-clair.png`, agrandi 4 fois). L'anneau est un tracé à 26 % d'opacité dans `signe-arpendo.svg` ; piste, non vérifiée : des morceaux du dessin qui se recouvrent. Le tracé n'est pas en cause, son rendu oui.
- **Feuille d'avertissement** : la poignée est masquée, mais sa bande de 48 dp reste vide au-dessus du titre (`FeuilleModale.cs:95`).
- **Poignée** : `on-surface-muted` dans l'app, `outline` dans les maquettes. L'app a raison.
- **Curseur** : poignée pleine dans l'app, blanche à trait vert dans la maquette, qui remplit aussi le rail jusqu'à elle ; ce remplissage manque dans l'app.

## Hypothèses et limites

- Le bouton « Recentrer » vient de la branche `feat/camera-recentrer` (commit 1fc35b2), pas de `main` ; je le juge parce que la build du téléphone le montre.
- « Déduit » : 2 px d'après les autres traits de 1 dp mesurés sur le téléphone ; ces objets n'ont été vus qu'au banc, où ils font 3 px.
- Aucun territoire n'est visible sur les captures du téléphone : le contour des hexagones n'est jugé que sur les maquettes et l'aperçu.
- Je n'ai pas essayé d'ombre dans UI Toolkit : ce que le code en dit est repris, pas vérifié.
- 59 captures ouvertes en grand, 24 en planches réduites. Les autres, variantes proches d'une vue déjà ouverte (autre mode, autre cran du curseur, 200 %), n'ont pas été ouvertes.
