# Causes racines — synthèse de l'audit visuel

Écrit le 27 décembre 2026, après les dix critiques à l'aveugle (139 constats) et les deux
contre-expertises (`1-faits.md`, `2-gout-et-causes.md`). Le mainteneur était absent : mes hypothèses
sont notées au §8.

## En bref

- **Arpendo n'est pas mal fait, il est vide là où il devrait se montrer.** Sept causes expliquent
  presque tout. Les trois premières pèsent le plus : hors de la carte rien n'est peint ni dessiné ;
  la carte a été réglée sur une maquette qui ne ressemble pas à la vraie carte ; la mise en page ne
  sait pas quoi faire d'un écran plus grand que 360 × 800.
- **L'hypothèse du mainteneur est confirmée en partie.** Le §1 de l'identité cause bien la fadeur,
  par une seule de ses phrases (« aucun bloc de couleur »). Il ne cause pas le vide : un simple
  dessin au trait, qu'il autorise, suffit à le combler. Ce dessin a été limité à un écran par une
  autre règle (spec UX §1.8).
- **Ce §1 a suivi ce que le mainteneur a dit de lui, et retourné ce qu'il a coché.** Il avait coché
  aplats pleins, écran dense, texture visible et bord à bord. Aucune de ces quatre réponses n'est
  citée dans l'identité, et les quatre sont retournées.
- **« L'app est 22 % trop petite » est faux.** L'app suit exactement l'échelle d'Android. C'est la
  composition qui laisse toute la place en plus dans un seul trou.
- **Trois décisions sont à prendre avant de coder** : l'aspect des territoires sur la vraie carte
  (avant #215), la forme du pion (avant #214), la pastille posée sur le score (avant #230).
- Quatre directions libres sont décrites au §4, une vingtaine de corrections rapides au §5.

## Comment j'ai tranché

J'ai regardé moi-même 34 images, une par une, avant de lire les relevés : 10 du téléphone, 7 du banc
Unity, 4 du site, 8 des maquettes, les 2 recompositions de carte (`outils/kit/`) et 3 de
l'expérience. J'ai relu les passages cités de l'identité, de la spec UX, du cadrage, du journal et
du questionnaire, et vérifié les lignes de code qui servent de cause.

Règle suivie : un constat écarté par un contre-expert **sur un fait vérifié** est écarté. Un
constat écarté **sur le goût** est rejugé sur l'image.

Quelques mots employés partout :

- **dp** : l'unité de taille d'Android. Un dp fait la même taille pour l'œil sur tous les écrans.
- **Contraste** : l'écart de clarté entre deux couleurs, noté « 3 pour 1 ». À 1 pour 1 elles sont
  identiques ; il faut environ 3 pour 1 pour voir le bord d'un bouton, 4,5 pour lire un texte.
- **Aplat** : une surface d'une seule couleur unie.
- **Jeton** : une valeur partagée par tout le projet (une couleur, un écart, une taille).
- **Feuille** : le panneau qui monte du bas de l'écran. **Modale** : la boîte au centre.

---

## 1. Les désaccords tranchés

### 1.1 Le désaccord qui change le diagnostic : l'échelle (05-8, 09-9)

Le volet goût en fait « la cause commune la plus rentable » : le code prendrait la taille physique
de l'écran au lieu de l'unité d'Android. Le volet faits doutait. **Le fait donne raison au doute.**

- L'app dessine à 2,344 pixels par dp (16 dp = 38 px, 56 dp = 131 px, 96 dp = 225 px).
- Le téléphone a une densité réglée à 375, soit 375 / 160 = 2,344. Sa densité physique est de 403
  (mesure de la session, `etat.md`, « Rectifié par la session »).

L'app suit donc l'échelle d'Android au millième. Les autres apps du même téléphone sont à la même
taille. Le téléphone du mainteneur affiche 461 × 1024 dp ; un téléphone courant, 411 × 914 ; la spec
a tout réglé pour 360 × 800. **La piste « caler l'échelle sur Android » ne changerait rien. La cause
est la composition** (cause 3).

### 1.2 Constats écartés

| Constat | Faits | Goût | Tranché |
|---|---|---|---|
| 01-1, 02-1, 06-1, 09-1, 10-1 — l'écran Jeu vide | écartés (issues #214, #215, #229 à #231) | 02-1 et 09-1 gardés comme doublons | **Écartés.** Le cadrage §4.1 capture la tuile de départ dès l'arrivée : une partie neuve ne sera pas vide. Ce qui reste vrai vit en 07-2 à 07-5 et 07-10 |
| 05-5 — le code de partie sans présence | confirmé | déjà prévu | **Écarté** : les 40 dp sont dans la spec §1.2 et dans #194 |
| 10-13 — la voix choisie ne parle pas | confirmé | faux | **Écarté, sur un fait.** La phrase choisie existe à la priorité 7 (spec §2.4), après 5 minutes de coupure. Avant, les pas comptent encore : elle mentirait. Reste vrai : aucun clin d'œil (duel 15) |
| 10-5 — les idées de mouvement retirées | confirmé | déjà prévu | **Écarté comme défaut** : la pulsation de la tuile prise est dans #215. Gardé comme matière pour les directions (duel 12) |
| 06-6 — le voile gris « sale » | confirmé | goût | **Écarté** : le voile proposé est à peine différent de l'actuel (écart de couleur de 2,1, invisible) |
| 05-13 — les maquettes parlent une autre langue | corrigé | goût | **Écarté** : c'est écrit, la spec l'emporte, et l'app la suit |
| 05-3 — la police ne dit rien | confirmé | goût | **Écarté comme défaut** : il a coché « police système » (duel 1). Les directions libres peuvent y toucher, en le disant |
| 05-6 — libellé de bouton plus petit que l'aide | confirmé | goût | **Écarté** : c'est l'usage d'Android, et l'image ne choque pas |
| 05-11 — marque et titre se disputent | corrigé | goût | **Écarté** : l'écran de mise à jour se lit dans l'ordre (vu) |
| 04-3 — en sombre, la feuille n'a plus de bord | confirmé | goût | **Écarté** : en sombre la feuille se lit (vu : coins, poignée, fond plus clair). Le contour reste en 09-3 |
| 04-5 — la même boîte pour tout | corrigé | goût | **Écarté comme constat.** Son noyau, une seule couleur pour tous les traits, vit dans la cause 6 |
| 04-9 — les maquettes découpent tout au filet | confirmé | goût | **Écarté** : l'expérience innocente les séparateurs |
| 03-9 — cinq bords gauches | confirmé | goût | **Écarté** : des écarts de 2 dp, et un curseur en retrait est la forme courante |
| 06-10 — le sombre traduit le clair | confirmé | goût | **Écarté** ; sa part utile (les boutons sur la carte) est en 04-2 |
| 07-14 — le lointain crie plus fort | confirmé | goût | **Écarté** : sur l'image, l'œil va au nœud blanc du centre |
| 08-9 — une colonne de téléphone sur ordinateur | confirmé | goût | **Écarté** : une colonne étroite est l'usage pour lire |
| 08-13 — le vert des liens | confirmé | goût | **Écarté** pour le site, où le lien est souligné. Reste : trois liens aux mêmes mots vers trois sociétés (§5) |
| 01-13 — le classement comme un relevé de compte | corrigé | goût | **Écarté**, fondu dans 02-13 : il veut un tableau « sobre et clair » (5.6) |

Gardés **en partie**, contre l'avis du volet goût :

- **05-1** : le gros score tombe (« pas de GROS CHIFFRES », trois fois). Mais la spec se contredit
  (§1.2 lui donne 32 dp, §7.1 lui donne 20) : à trancher pour le petit.
- **07-9** : fêter la prise tombe (il a demandé du discret et du neutre). La question « mon
  territoire se distingue-t-il de celui des autres ? » reste, à essayer à l'arrêt visuel de #215.
- **08-11** : les puces serrées ne sont pas un défaut, mais c'est une ligne de style (§5).

### 1.3 Constats gardés, cause ou gravité rectifiée

| Constat | Désaccord | Tranché |
|---|---|---|
| 02-2 | Le §1 est-il la cause ? Faits : oui, mot pour mot. Goût : à moitié, c'est le §1.8 de la spec | Les deux. Le §1 interdit la masse (fadeur), le §1.8 rationne le dessin (vide) |
| 02-11, 03-6, 09-10 — le logo saute | « La spec se contredit » | Non : elle prévoit deux places, et le journal (§18.12) assume le saut en attendant une transition jamais livrée. Le saut de 498 px est réel, vu à chaque lancement sans partie en cours |
| 04-2 — les boutons sur la carte | Faits : les deux modes. Goût : le sombre seulement | **Le sombre.** En clair le bouton est pâle mais se voit ; en sombre il a la couleur du sol (1,01 pour 1) |
| 04-1 — le bord du champ à 1,5 pour 1 | Cause du fade ? | Non (essai « contrastes entre fonds » : aucun effet). C'est un défaut de lisibilité, à corriger quand même |
| 02-8 — la nouvelle plus faible que le décor | Gravité | Moyenne dans l'app (le message se voit, vu), forte sur le site (08-1) |
| 03-2, 03-3 | Gravité | Faible : on comprend qu'il y a deux choix ; l'îlot de pastilles centré sous un titre à gauche se voit |
| 03-7, 09-6 — messages à six places | « Le même échec » | Trois vues sur six portent un autre message. Reste à unifier : place, icône, largeur de « Réessayer » |
| 09-3 — élévation promise, jamais rendue | Ombre ou contour ? | Contour. « Tout à plat » est son choix (duel 10) : rayer les ombres de la spec |
| 07-3 — le fond de carte trop égal | Tout écarter ? | Non : une carte calme est un atout sous les territoires. Écarter l'eau, les murs et les parcs |
| 08-2, 08-5 | Gravité | Moyenne : taper « supprimer » est déjà un vrai garde-fou ; des ancres de section avant un sommaire |
| 10-2 — la texture perdue | Remède | L'abandon du duel 11 est vérifié. Un grain fin serait invisible ; un dessin ou une trame visible fait le travail |
| 10-12 — les premières secondes | Portée | L'écran sombre d'Unity en mode clair : oui. L'attente immobile est une décision bornée à 10 s |

### 1.4 Bilan

Sur 139 constats : **22 écartés**, 3 gardés en partie, 114 gardés. Une fois les doublons fondus, il
reste une soixantaine de sujets (ordre de grandeur : les deux volets ne fusionnent pas tout à fait
les mêmes). Les chiffres des critiques sont fiables : le volet faits les a retrouvés presque tous au
pixel près. Ce qui tombe tient à la portée, à la cause ou au goût.

---

## 2. Les sept causes racines

Classées par ce qu'elles pèsent dans l'impression de vide, de fadeur et d'étrangeté. « Trouvée par »
compte les critiques qui y sont arrivés seuls, sans se lire.

### Cause 1 — Hors de la carte, rien n'est peint ni dessiné

**En clair.** Avant d'arriver sur la carte, l'app ne montre que du beige, un petit logo et un
formulaire. Une règle écrite interdit toute grande surface de couleur hors de la carte, et une autre
limite le seul dessin de la marque à un écran. Rien n'attire l'œil, et rien ne dit qu'il s'agit d'un
jeu de territoire.

**Ce qu'on voit.**
- Aucune couleur de joueur avant le sixième écran. Un seul beige couvre 99 % de l'attente, 91 % de
  la connexion, 82 % de l'accueil. Le vert de la marque y pèse 0,5 à 5,6 %.
- La phrase qui explique le jeu n'existe que dans les pages juridiques.
- Le seul écran qui a reçu un dessin, le Pseudo, est le seul qui a un visage. Il est vu une fois par
  compte.
- L'expérience (§3) : une surface verte derrière la marque fait disparaître la fadeur, un dessin au
  trait fait disparaître le vide, les deux ensemble donnent le meilleur essai.
- Le site n'a ni signe, ni couleur, ni image. Sur les maquettes, les feuilles « Joueurs » et
  « Inviter » montrent 0,25 % et 0 % de couleur de joueur. Dans l'app, l'aperçu de la couleur choisie
  fait 0,67 % de l'écran.

**D'où ça vient.**
- `03-identite-visuelle.md` §1 : « Aucune surface pleine autre que la carte, aucun bloc de couleur »,
  et §0.1 : « aucune surface colorée large ».
- `02-specification-ux.md` §1.8 et `journal-decisions-ux.md` §18.19 : le relief du Pseudo est une
  exception « limitée à cet écran ».
- Le questionnaire (duels 3, 4, 11 et 14) demandait l'inverse ; l'identité ne cite pas ces réponses.
- `infra/site/` : cinq fichiers, aucune image ; le logo prévu pour l'« usage hors app » (identité
  §1.5) ne sert nulle part.

**Constats expliqués.** 01-2, 02-2, 06-7, 09-7, 10-2 (le cœur) ; 01-3, 02-5, 03-10 ; 06-3, 02-13 ;
02-6, 01-12, 06-5, 10-4 ; 02-7, 09-2, 06-14, 10-9 ; 08-7, 01-10, 05-7, 06-13, 09-5, 10-10 ; 04-14,
10-6.

**Trouvée par** 9 critiques sur 10 (tous sauf celui de la carte). Cinq nomment le §1 d'eux-mêmes
(composition, bordures, couleur, cohérence, personnalité) ; trois citent la phrase même de
l'interdiction.

**Remède.** Autoriser une masse de marque par écran sans carte (le vert sombre en grande surface),
et lever la limite du §1.8 : le dessin tiré du signe devient le décor commun de l'attente, de la
connexion, de l'accueil, de l'avertissement et de l'en-tête du site. C'est un amendement de deux
documents, à faire par la voie prévue (`decisions-vs-doc`).

### Cause 2 — La carte a été réglée sur une image qui n'existe pas

**En clair.** Les règles de dessin de la carte ont été choisies sur une maquette plate et presque
vide. La vraie carte est dense et vue de biais : ses couleurs sont presque toutes pareilles, et ses
rues blanches passent par-dessus les territoires et les découpent. On verra des pâtés de maisons
peints, pas des hexagones, et rien ne montre la tuile à prendre.

**Ce qu'on voit.**
- Sur la recomposition (`outils/kit/carte-spec-clair.png`), un territoire de 8 tuiles apparaît en
  37 morceaux. La tuile du joueur est couverte à 46 % par des rues. Un seul lieu, très dense : la
  place de la République.
- Toute la carte tient dans un contraste de 1,47 pour 1 en clair, 1,73 en sombre. L'eau et les toits
  sont à 1,01 : identiques. Aucune des vingt paires de surfaces n'atteint 2 pour 1.
- Les rues couvrent 23 % de l'écran réel contre 4 % sur la maquette ; les toits 48 % contre 3 %.
- Une tuile libre n'a aucun bord : dans une partie neuve, 27 tuiles à prendre restent invisibles.
- Les parcs ont la couleur du sol : un jeu de marche dont les parcs sont des trous.
- Sous le zoom 10, une tuile fait moins de 3 dp : les territoires d'amis lointains ne se voient
  jamais ensemble (calculé, aucune capture dézoomée).

**D'où ça vient.**
- `documents/maquettes/claude-design-v2/carte-jeu.svg` : quatre rues, cinq pavés, vue du dessus.
- Spec UX §3.2 : l'écart est vérifié entre le fond et les couleurs des joueurs, jamais entre les
  surfaces du fond. « Les parcs fondent dans le sol » : le motif donné est réfuté par la mesure
  (un vert-gris tient à 16,2 du joueur le plus proche, pour un plancher de 15, en vision normale ;
  le cas des daltoniens reste à vérifier).
- Cadrage §7.2 et spec §3.2 : les routes passent par-dessus les tuiles, opaques, en blanc pur.
- `client/Assets/Arpendo/Carte/ProductionDeLaCarte.cs:98-112` : une seule largeur pour toutes les
  voies.
- Spec §3.3 : aucune tuile libre dessinée, « sans agrégation » à tous les zooms.

**Constats expliqués.** 07-1 à 07-8, 07-10 ; 01-6, 01-7, 04-13, 06-2 ; le reste de 02-1, 09-1 et
10-1.

**Trouvée par** 7 critiques sur 10.

**Remède.** Ne plus juger la carte que sur le téléphone, en trois lieux (centre dense, banlieue,
campagne). Écrire la règle qui manque : un écart minimal entre deux surfaces voisines. Dans un
territoire, donner à la rue la couleur du joueur éclaircie ; tracer la limite entre deux joueurs
par-dessus les rues ; montrer les tuiles libres autour du joueur ; trois largeurs de voie ; des
parcs en vert-gris. À arrêter **avant #215**, parce que cela touche le cadrage §7.2.

### Cause 3 — Une mise en page faite pour un seul écran

**En clair.** Chaque écran a été réglé pour un téléphone de 360 sur 800 dp, le plus petit cas. Sur
un écran plus grand, toute la place en plus tombe dans un seul trou, pendant que le contenu reste
tassé. L'app n'est pas trop petite : elle ne sait pas quoi faire de la place.

**Ce qu'on voit.**
- Accueil du téléphone : 863 px vides autour du logo (36 % de la hauteur), puis un formulaire dont
  les dix écarts font 22 à 53 px.
- Connexion, au banc : 1 192 px vides d'un seul tenant, la moitié de l'écran.
- Feuille de la couleur : 387 px vides entre les pastilles et le bouton ; avertissement : 351 px.
- Le même vide fait 72 dp au banc et 163 dp au téléphone, alors que les écarts du formulaire ne
  bougent pas.

**D'où ça vient.**
- Spec UX §0 : « Écran de référence : 360 × 800 dp […] le cas le plus contraint », sans règle pour
  un écran plus grand.
- `Accueil.uss:20-22` : seuls deux blancs autour de la marque s'étirent.
- `Feuille.uss:25` et spec §2.5 : hauteur fixe de 55 % pour toutes les feuilles, justifiée par « la
  carte restante », alors qu'il n'y a pas de carte derrière l'Accueil.
- `Connexion.uss:9-12`, `Pseudo.uss:9-13` : le contenu est placé pour laisser la place d'un bandeau
  rare. L'état ordinaire est dessiné autour de l'exception.
- `Feuille.uss:46-51` : 48 dp gardés pour une poignée absente.

**Constats expliqués.** 03-1, 02-3, 03-2, 03-3, 03-4, 02-5, 03-10, 05-8, 09-9, 04-8 ; une part de
02-6, 02-7, 09-2 et 01-3.

**Trouvée par** 6 critiques sur 10 (7 avec la boîte de 320 dp du constat 04-8).

**Remède.** Écrire où va la place en plus : au dessin et aux écarts entre les groupes, jamais à un
seul blanc. Regarder chaque écran à trois tailles (360 × 800, 411 × 914, 461 × 1024). Une feuille
prend la hauteur de son contenu, avec 55 % pour plafond. L'état normal se compose pour lui-même ; le
bandeau pousse ou recouvre.

### Cause 4 — Tout a le même poids

**En clair.** Presque tout a la même taille et la même force : les titres dépassent à peine le
texte, deux boutons verts identiques se suivent, un message important s'écrit comme une phrase
ordinaire. L'œil ne sait pas par où entrer : c'est l'air de formulaire. Sur le site, on peut
supprimer son compte sans voir que c'est fait.

**Ce qu'on voit.**
- Code saisi, l'Accueil montre deux barres vertes pareilles, dont l'une crée une autre partie. Au
  repos, le bouton éteint (une dalle grise) pèse plus que le champ à remplir.
- Hors du logo, tout tient entre 12 et 24 dp. La date de fin de partie, décision sans retour, est
  dans le plus petit texte de l'Accueil.
- Site : nom du jeu 20 px, titre 24, intertitre 20. Après la suppression, le titre dit encore
  « Supprimer ton compte Arpendo » et le résultat est la dernière ligne, en texte courant.
- Un échec du site a la forme d'une consigne, placée sous le bouton.

**D'où ça vient.**
- Spec UX §1.2 : échelle de 12 à 24 dp et « le texte ne prend pas de poids pour exister » ; aucun
  style de message.
- Spec §1.9 : bouton désactivé en fond plein ; `EcranDAccueil.cs:46` et `:51` : deux boutons
  d'action pleins.
- Spec §5.1 : l'encart de fin de partie en plus petit texte.
- `infra/site/site.css:62-82` : l'échelle d'une boîte de téléphone recopiée sur un long document ;
  `suppression.js:130-133` : le résultat écrit sans toucher au titre.

**Constats expliqués.** 02-4, 01-4, 04-6, 06-11, 09-4 ; 02-8, 05-10 ; 05-2, 05-4, 09-11 ; 08-1,
08-2, 08-4, 04-12 ; 08-6, 02-9, 05-12, 03-14 ; 02-13 ; 04-4.

**Trouvée par** 8 critiques sur 10.

**Remède.** Trois rangs visibles par écran. Un seul bouton plein à la fois ; un bouton éteint plus
léger que le champ qui le débloque. Quand un message est la raison d'être de l'écran, il en devient
le titre. Trois distances bien distinctes (8, 16 et 40 dp). L'essai « typographie seule » agit peu :
ce rang-là se gagne par la place et la forme autant que par la taille.

### Cause 5 — Les passages ne sont pas dessinés

**En clair.** Les écrans ont été dessinés au repos, un par un. Ce qui se passe entre deux états n'a
pas été dessiné : ouvrir le clavier, attendre, changer d'écran, rater une action. C'est là que l'app
sursaute ou paraît cassée.

**Ce qu'on voit.**
- Clavier ouvert : une bande rose de 135 px en haut de l'écran, dans les deux modes, et le logo
  tranché en deux. C'est le premier geste de presque tout le monde : taper le code d'un ami.
- Au lancement : un écran Unity presque noir en mode clair, puis le logo qui saute de 498 px entre
  l'attente et l'Accueil.
- Un échec fait monter de 32 dp le bouton qu'on vient de toucher.
- Le message d'échec change de place et d'alignement d'un écran à l'autre ; « Réessayer » a trois
  formes dans l'app et une quatrième sur le site.
- Neuf changements d'écran sans transition (lu dans le code, jamais filmé).
- Site : pendant la suppression, le bouton disparaît et rien ne le remplace, jusqu'à 15 s.

**D'où ça vient.**
- `ProjectSettings.asset:19-20` (écran Unity, fond sombre) et `:73-74` (plein écran : la barre
  d'état revient avec le clavier ; cause de la teinte rose non prouvée).
- `EcranDAccueil.cs:134-138`, `Accueil.uss:82-85` : la marque devait défiler hors de l'écran ; la
  colonne ne défile pas.
- Journal §18.12 : la transition du logo, promise, jamais livrée.
- `ActionEtMessage.cs:29-37` : le message ne prend de la place que quand il paraît.
- `PiloteDuDemarrage.cs`, `Montrer()` : on vide puis on remplit, sans passage.
- Spec §2.1, §4, §4.1, §5.1 à §5.3 : chaque message décrit écran par écran, jamais comme une seule
  chose. `suppression.js:88-116`.

**Constats expliqués.** 06-12, 01-11, 04-11 ; 03-5, 02-12 ; 09-10, 02-11, 03-6 ; 03-8 ; 03-7, 09-6,
09-13 ; 10-12, 01-5 ; 10-3 ; 08-3, 08-8 ; 02-14 et ses cinq doublons ; 01-14.

**Trouvée par** 8 critiques sur 10.

**Remède.** Traiter chaque passage comme un état à dessiner : clavier ouvert, attente, échec,
changement d'écran. Un seul composant « message d'échec », à une place réservée. Le signe se déplace
au lieu de sauter. La zone de la barre d'état est peinte par l'app.

### Cause 6 — Rien ne se détache du fond

**En clair.** Pour qu'un objet se détache, il faut un trait, une différence de teinte ou une ombre.
Ici les trois sont presque éteints en même temps, et la même couleur pâle sert à tout : filet, bord
de champ, bouton éteint. En mode sombre, les boutons posés sur la carte ont exactement la couleur du
sol.

**Ce qu'on voit.**
- Le bord du champ : 1,51 pour 1 en clair, 1,76 en sombre ; son fond : 1,13. Aucune ombre dans toute
  l'app.
- En sombre, « Recentrer » : fond à 1,01 du sol, contour à 1,01 des rues. Il reste une icône verte
  qui flotte.
- La plaque Mapbox : 38 px de marge à gauche, 0 en bas, coins arrondis contre le bord de l'écran.
- La spec promet trois hauteurs d'ombre ; l'app n'en rend aucune, et la feuille n'a pas reçu le
  contour qui devait les remplacer.

**D'où ça vient.**
- Spec UX §1.5 : le jeton `outline` n'a jamais été contrôlé comme bord de contrôle ; il a dix
  emplois. Spec §1.9 : `outline` au champ au repos et en fond du bouton désactivé.
- Spec §1.3, §2.5, §2.6 promettent `elev-1` à `elev-6` ; l'identité §0.1 dit « aucune ombre
  portée » ; `Commun.uss:38`, `Feuille.uss:2-3`, `Modale.uss:2-3`.
- Deux tables de couleurs jamais comparées : `Jetons/Sombre.uss` (interface) et
  `Domaine/Carte/CouleursDuFond.cs` (carte).
- `Attribution.uss:10-15` : aucune marge en bas.

**Constats expliqués.** 04-1, 08-10 ; 04-2, 02-10, 06-9, 07-11, 09-8 ; 09-3 ; 03-11, 04-7, 07-13,
09-14 ; 06-8.

**Trouvée par** 6 critiques sur 10.

**Remède.** Trois forces de trait, chacune avec son rôle : séparation légère, bord d'un contrôle
(3 pour 1 au moins), état actif. Plus de fond `outline` pour un bouton éteint. Une seule règle pour
ce qui est posé au-dessus : un contour, pas d'ombre, et rayer les ombres de la spec. En sombre, tout
ce qui flotte sur la carte est plus clair que le sol.

### Cause 7 — Les formes viennent d'Android, pas du jeu

**En clair.** Là où personne n'a choisi, les réglages habituels d'Android ont rempli : coins ronds,
pastilles rondes, icônes de série. Le jeu, lui, parle hexagone. Si l'on cache le logo, une seule vue
sur onze ne pourrait appartenir qu'à Arpendo, et elle n'est pas encore construite.

**Ce qu'on voit.**
- Feuille à coins de 28 dp, bandeau et modale à 16, boutons à 8, pastilles et bouton de carte en
  cercles : le questionnaire refuse les coins très arrondis trois fois (duel 2, rejet 2.2, 8-B).
- On choisit un rond, on possède des hexagones : la spec dit « disque » au §5.3 et « hexagone » au
  §7.1.
- Le pion coupé net en deux couleurs se lit comme une gélule ; sur sa propre tuile, son bas a un
  contraste de 1,00.
- Six icônes, toutes de statut, prises telles quelles ; aucune ne vient de l'hexagone ou du signe.
- Les maquettes portent des bulles de messagerie, des petites capitales et 22 ombres, que le
  questionnaire écartait : à ne pas recopier.

**D'où ça vient.**
- Spec UX §1.3 : rayons 8, 16, 28 et « ∞ » (28 est la valeur d'office de Material, le style par
  défaut d'Android).
- Spec §5.3 contre §7.1 ; `Couleurs.uss:86-94`.
- Identité §1.6 et spec §3.4.1 : la capsule vient du mainteneur (« un tic-tac »), pas la coupe en
  deux couleurs.
- Spec §1.8 : « pas de jeu d'icônes secondaire ».
- La seule phrase gardée de la direction « Signalétique » (8-D) : « les hexagones et l'interface
  parlent le même langage ».

**Constats expliqués.** 10-8, 04-14 ; 09-12, 10-4 ; 10-7, 01-8, 07-6 ; 10-6 ; 10-14, 03-13, 06-4.

**Trouvée par** 6 critiques sur 10.

**Remède.** Une seule forme pour « joueur » (l'hexagone). Baisser tous les rayons, ou tirer de
l'hexagone un coin coupé. Deux épaisseurs de trait nommées. Décider le pion **avant #214**.

---

## 3. L'hypothèse du mainteneur sur le §1 de « Relevé »

**L'hypothèse.** Le §1 de `03-identite-visuelle.md` (« aucune surface pleine autre que la carte,
aucun bloc de couleur, des séparateurs plutôt que des cartes ») cause lui-même l'effet vide et fade.

**Verdict : confirmée en partie.**

### Ce que dit l'expérience

Le volet goût a redessiné l'Accueil clair aux cotes de la capture, puis changé une chose à la fois
(`experience/planche.png`). J'ai regardé la planche : je vois le même ordre.

| Essai | Vide (on cherche ce qui manque) | Fadeur (rien n'attire l'œil) |
|---|---|---|
| Une surface pleine verte derrière la marque | diminue un peu | **disparaît** |
| La même surface en beige | rien | rien |
| La même en noir | un peu | presque autant que le vert |
| Des blocs à la place des filets | rien | rien |
| Des titres plus grands et plus gras | un peu | un peu |
| Le vide mieux réparti | un peu | rien |
| Des fonds plus contrastés | rien | rien |
| Un dessin au trait, sans aplat | **disparaît** | presque rien |
| Surface verte et dessin | **disparaît** | **disparaît** |

- **La fadeur : oui, le §1 en est la cause**, par une seule phrase, « aucun bloc de couleur ». Ce
  qui manque est une grande masse foncée ou colorée.
- **Le vide : non.** Le §1 promet « du papier, un trait » : un dessin au trait suffit à combler le
  vide, et il est permis. Ce qui l'a empêché est ailleurs : le §1.8 de la spec et le journal §18.19
  (le relief limité à un écran), et la mise en page (cause 3).
- **Les séparateurs sont innocents.**

Preuve indépendante : les critiques n'étaient pas prévenus, et cinq sur dix ont nommé ce §1 seuls.

Limites, à garder en tête : un seul regard (plus le mien), qui connaissait l'hypothèse ; un seul
écran, en clair, en image fixe, sur ordinateur ; le dessin d'essai gêne la lecture du nom. Ce n'est
pas une étude. Une mesure est à ne plus employer seule : « X % d'une seule couleur ». Le beige la
fait tomber de 81 à 48 % sans rien changer à l'œil.

### Le §1 face au questionnaire : goûts suivis ou retournés ?

L'identité cite 7 duels sur 18 (1, 7, 8, 10, 13, 16, 17). Voici les 18.

| Duel | Sa réponse | Ce que « Relevé » en a fait | Cité |
|---|---|---|---|
| 1 | Police système, invisible | Suivi (Roboto) | oui |
| 2 | Coins nets, angles francs | **Retourné** : rayons de 8, 16, 28 dp et cercles | non |
| 3 | Aplats de couleur pleins | **Retourné** : « aucun bloc de couleur », soit l'autre case du duel | non |
| 4 | Dense | **Déplacé** : « le chrome se retire au maximum », la densité renvoyée à la feuille Partie | non |
| 5 | Chiffres discrets | Suivi | non |
| 6 | Icônes en trait fin | Suivi | non |
| 7 | Une seule couleur vive | À moitié : une seule, mais pas vive (le calcul du §0 l'impose sombre) | oui |
| 8 | Fond sombre | Arbitré : clair par défaut, sombre selon le téléphone | oui |
| 9 | Bas de casse | Suivi | non |
| 10 | Tout à plat | Suivi dans l'app ; la spec promet encore des ombres | oui |
| 11 | Texture visible | **Abandonné sans un mot** : un aplat lisse | non |
| 12 | Animations perceptibles | **Peu suivi** : deux ouvertures animées, neuf changements d'écran sans transition (lu dans le code) | non |
| 13 | Symbole géométrique | Suivi | oui |
| 14 | Bord à bord | **Retourné** : marges partout, blocs centrés | non |
| 15 | Un clin d'œil de temps en temps | **Non suivi** : ton d'arbitre | non |
| 16 | Organique | Dans le signe seulement | oui |
| 17 | Contraste doux | Suivi, jusqu'à l'excès (cause 6) | oui |
| 18 | Le nom seul, sans symbole | Retourné, mais par sa propre réponse 9.3 | non |

**Lecture.** Huit duels suivis, deux à moitié, sept retournés ou perdus, un retourné par
lui-même. Les quatre réponses qui auraient rempli l'écran (aplats, dense, texture, bord à bord) sont
toutes retournées, et aucune n'est citée.

Le §1 n'a pas trahi le mainteneur au hasard. Il a suivi ce qu'il **dit** de lui : calme 2, sobre 2,
discret 1, intérieur « minimaliste », un ami « apaisé », et son choix de la direction
« Topographique », décrite avec « beaucoup de blanc ». Il a retourné ce qu'il a **coché** par
réflexe. Le questionnaire disait pourtant que les duels étaient son « cœur », et le mainteneur avait
laissé la contradiction ouverte (§13 : « débrouille-toi »). L'identité a tranché pour les mots, sans
dire qu'elle retournait les réflexes.

Un détail compte : l'aplat a bien été proposé, dans la direction écartée « Cadastre ». Elle est
tombée pour trois raisons qui ne concernaient pas l'aplat (le poids d'une police, la lisibilité du
pion, la froideur). **Lever l'interdiction du §1 ne trahit donc pas le questionnaire : cela rend au
mainteneur ce qu'il avait coché.** Avec une limite, qui vient aussi de lui : une seule couleur vive
(duel 7), pas « trop de couleurs en même temps » (2.2).

---

## 4. Quatre directions libres

Deux directions existent déjà : (a) l'évolution prudente de « Relevé », (b) la version audacieuse,
où la couleur du joueur couvre de grandes surfaces. Les quatre qui suivent partent chacune d'une
autre idée de ce qu'est Arpendo. Aucune ne reprend les courbes de niveau au trait fin (c'est a), ni
la couleur du joueur en grande surface hors de la carte (c'est b).

| | c — Plateau | d — Maquette | e — Balisage | f — Tirage |
|---|---|---|---|---|
| Arpendo, c'est… | un jeu de société posé sur la ville | ton quartier en modèle réduit, qu'on peint | une marche balisée | une image imprimée qu'on montre |
| L'écran se remplit par… | un pavage de petites tuiles | des couches de carton empilées | des bandes peintes, de bord à bord | un seul sujet énorme, coupé par les bords |
| La carte et l'interface | la carte dans un cadre : l'interface est le bord du plateau | le même objet : l'interface est une couche de plus | la carte pleine : des panneaux plantés aux bords | la carte est l'image : le texte est imprimé dessus, sans boîte |
| La typographie | Chakra Petch, aux angles coupés | Lato, ronde et chaude | Roboto, en deux graisses, comme un panneau | Manrope très grasse, en petit |
| Texture | toile de plateau de jeu | grain et tranche du carton | coup de pinceau | trame d'impression |

Toutes gardent : le tracé du logo et du signe, les teintes, les fonctions, les textes, le bouton
Google, l'attribution Mapbox. Aucune n'emploie de gros chiffres, de bulles, de dégradé, d'emoji,
d'ombre floue, ni de police à empattements. Toutes doivent se tenir à 461 × 1024 dp : la place en
plus va au dessin.

Faisabilité commune (à faire confirmer par le consultant UI Toolkit) : les formes non
rectangulaires se dessinent avec Painter2D (l'outil de tracé d'UI Toolkit) ou avec des images en
neuf tranches (une image dont seuls les bords gardent leur dessin quand on l'étire) ; les effets de
carte se font dans le shader (le petit programme qui colore la carte), sans éclairage.

### c — « Plateau »

**L'idée.** Arpendo est un jeu de société posé sur la ville. Tout ce qui est à l'écran est une
pièce de ce jeu : une tuile, un pion, le bord du plateau. C'est la seule phrase que le mainteneur
avait gardée de la direction « Signalétique » : les hexagones et l'interface parlent le même
langage.

**Remplir l'écran.** Un pavage (des hexagones posés bord à bord, comme un carrelage) couvre le haut
des écrans sans carte, coupé par les bords de l'écran. La plupart des tuiles sont crème, avec un
joint fin. Un groupe de 7 à 12 tuiles en vert sombre fait la masse. L'hexagone du signe est l'une
des tuiles. Sur un écran plus grand, il y a plus de tuiles, jamais plus de vide. Dans la feuille de
la couleur, les dix pastilles deviennent dix tuiles en nid d'abeille, et le groupe vert du haut
prend la couleur touchée.

**Formes.** Plus aucun coin rond. Les boîtes ont un coin coupé à 120° (le coin de l'hexagone). Un
bouton est une tuile allongée, pointue aux deux bouts. Un bouton éteint n'a qu'un contour. Trait de
2 dp, foncé, sur ce qui se touche.

**Carte et interface.** Le plateau a un bord : une bande opaque en haut (ma tuile, « 124 hex ·
12 400 pts », le temps) et une en bas (la dernière nouvelle, Recentrer, l'attribution Mapbox enfin
assise). Le bouton Partie est une tuile à moitié sortie du bord bas, sous le pouce. Sur la carte,
les tuiles libres se voient par leur joint sur deux couronnes autour du joueur. Dans un territoire,
la rue prend la couleur du joueur éclaircie, pour que la masse tienne ; la limite entre deux
joueurs est un trait foncé de 2 à 3 dp par-dessus les rues. Le pion a une section d'hexagone, sa
couleur sur un socle.

**Typographie.** Chakra Petch demi-grasse pour les titres, les libellés et les chiffres : ses lettres
ont des angles coupés, comme les tuiles. Roboto pour les phrases. Si elle fait trop « science-
fiction » sur planche, garder Roboto et laisser les formes porter l'idée.

**Texture et mouvement.** Un grain de toile, comme sur un plateau de jeu cartonné. Une tuile « se
pose » (120 à 200 ms) : c'est le seul geste signé.

**Site.** En tête, une bande de pavage avec le logo. Une petite tuile devant chaque intertitre. Le
résultat de la suppression dans un panneau à coins coupés.

**Suit** : coins nets, aplats, dense, bord à bord, géométrique. **Bouscule** : la police système
(duel 1), l'organique (duel 16, absent ici), et le sérieux (elle est plus joueuse). Risque : la
froideur qui a fait écarter « Cadastre » ; le crème et la toile sont là pour la réchauffer.

### d — « Maquette »

**L'idée.** Arpendo est ton quartier en modèle réduit, posé sur une table, que tu peins en
marchant. La carte du téléphone a déjà cet air de maquette d'architecte en carton : deux critiques y
voient une force à qui il manque sa matière. Cette direction la lui donne.

**Remplir l'écran.** Des couches de carton empilées, comme le terrain d'une maquette d'architecte.
Chaque couche est un aplat, du crème au vert sombre, en cinq tons au plus (des mélanges des deux).
Son bord est découpé à la main, légèrement irrégulier, et souligné d'une « tranche » : un trait de
2 dp plus foncé d'un seul côté, qui dit l'épaisseur sans ombre. Un grain de papier couvre tout.
Chaque couche est une courbe du signe agrandie, jamais une tache libre. Connexion : les couches
montent d'un coin et occupent plus de la moitié de l'écran, le signe au sommet. Accueil : une bande
de couches en haut, puis chaque groupe du formulaire sur sa propre couche. Couleur : l'aperçu est
une mini-maquette, sept tuiles en volume dont les toits prennent la couleur.

**Formes.** Petits contrôles à angles nets. Grandes couches à bord découpé. Le haut d'une feuille
est une découpe, pas deux coins de 28 dp.

**Carte et interface.** Le même objet. Une feuille est une couche de carton de plus, qui glisse
sur la maquette. Le score et le temps sont des étiquettes de papier épinglées au bord. Sur la
carte : l'eau est une couche plus basse, enfin distincte ; les parcs une couche vert-gris ; les rues
des bandes de papier un peu plus claires que le sol, plus de blanc pur. Un territoire est de la
peinture : toits à la couleur exacte, sol un cran plus pâle pour que les volumes reviennent, et une
bande plus foncée de 4 à 6 dp à l'intérieur de sa limite. Le pion garde sa forme de « tic-tac »,
la couleur sur un socle.

**Typographie.** Lato : une police sans empattements aux formes plus rondes et plus chaudes que
Roboto, en trois graisses (légère pour l'accroche, normale, grasse).

**Texture et mouvement.** Le grain et la tranche. Les couches glissent l'une après l'autre quand on
change d'écran : le signe ne saute plus, ce sont les couches qui bougent.

**Site.** En tête, une bande de couches avec le logo clair sur vert. Le texte sur crème. Le
résultat dans une étiquette de papier.

**Suit** : texture visible, organique, aplats, bord à bord, à plat, « nature, dehors », apaisé.
**Bouscule** : « dense » (elle ne l'est pas), le refus du relief (les tons empilés en suggèrent un)
et celui des dégradés : cinq tons francs, chacun large d'au moins 24 dp, jamais un fondu.

### e — « Balisage »

**L'idée.** Arpendo est une marche balisée. « Arpenter », pour le mainteneur, c'est marcher en
montagne. Les signes sont ceux du sentier : la marque de peinture (deux barres), la croix (mauvaise
direction), le panneau de poteau (un lieu et une durée).

**Remplir l'écran.** L'écran est une pile de bandes peintes qui vont d'un bord à l'autre, sans marge
de côté (le texte, lui, garde 16 dp). Une bande de marque en vert sombre en haut, qui prend toute la
hauteur en plus. Des bandes crème pour le formulaire. L'action est une bande pleine largeur, collée
au bas de l'écran, sans coin rond. Le bord d'une bande est peint au pinceau : irrégulier de 2 dp au
plus, avec la trace des poils aux deux bouts.

**Les signes.** Réussi : deux barres. Refusé : la croix. Changement : la double barre en angle. Trois
silhouettes différentes, lisibles sans couleur. Ils s'ajoutent aux trois signes des bandeaux
(cercle, triangle, octogone), ils ne les remplacent pas.

**Carte et interface.** La carte est pleine. L'interface est faite de panneaux fixés aux bords de
l'écran, pointe vers l'intérieur (un rectangle terminé par une pointe à 120°). En haut à gauche :
ma tuile et le score. En haut à droite : « 2 j 04 h », exactement comme une durée de marche sur un
poteau. En bas à gauche : la dernière nouvelle. Au bord droit : Recentrer, petit, et Partie, grand.
L'attribution Mapbox est une bande fine tout en bas, de bord à bord. Sur la carte, on ne montre que
ce qui sert à un marcheur : un boulevard est une seule bande, les voies de service disparaissent,
les parcs reçoivent des hachures vert-gris. **Mon** territoire porte la marque : un double liseré
(deux traits parallèles) à l'intérieur de sa limite ; ceux des autres, un seul. Une tuile adverse en
délai de reprise est hachurée dans sa couleur, pas pâlie. Les tuiles libres voisines se devinent à
de petites marques à leurs coins.

**Typographie.** Roboto, la seule des quatre qui respecte le duel 1. Mais deux graisses seulement
(normale et grasse), et tous les nombres (durées, heures, compteurs, code) en Roboto Mono, la police
où chaque signe a la même largeur, comme les temps de marche d'un panneau.

**Texture et mouvement.** Le coup de pinceau. Une bande se peint de gauche à droite en 200 à 300 ms ;
la marque se trace en deux gestes.

**Site.** Une bande verte en tête avec le logo. La marque à deux barres devant chaque intertitre.
Un filet vert vertical sur les phrases de sécurité. Le résultat de la suppression en bande pleine
largeur, qui remplace le titre.

**Suit** : bord à bord, aplats, coins nets, texture, organique, police système, chiffres discrets,
« une trace, un chemin » (9.3). **Bouscule** : le contraste doux (un balisage est franc) et
« discret 1 ».

### f — « Tirage »

**L'idée.** Arpendo est une image imprimée, qu'on montre : une sérigraphie (une affiche tirée encre
par encre) en trois encres, crème, noir et vert, plus l'encre du joueur. Chaque écran doit tenir
comme une affiche. Le mainteneur a dit que la capture d'écran est sa carte de visite, et ses
références aimées (Shine, la pochette de *Cult of the Lamb*) font exactement cela.

**Remplir l'écran.** Un seul sujet par écran, imprimé hors d'échelle et coupé par les bords.
Connexion : le signe agrandi trois fois, ses anneaux sortent du cadre ; le nom et l'accroche restent
petits, dans un coin, comme la légende d'une estampe. Accueil : l'hexagone seul, coupé par le coin
haut. Couleur : les trois hexagones de l'aperçu, sur toute la largeur, dans l'encre choisie.
Inviter : le code est le sujet.

**Texture.** La trame : des points ou des hachures qui font une demi-teinte, comme dans un journal.
Elle remplace toute transparence et tout dégradé, et elle sert à dire un état. Un léger décalage
entre deux encres (un demi-dp à un dp) sur les grands sujets donne l'imperfection du fait main.

**Carte et interface.** La carte est l'image, et l'interface est imprimée dessus : **aucune boîte
sur la carte**. Le score, le temps et la dernière nouvelle sont composés à même la carte, en encre
noire, avec une « réserve » crème (un contour clair de 2 dp autour des lettres) qui les garde
lisibles sur n'importe quelle couleur. Les deux boutons sont deux tampons en hexagone : Recentrer en
contour, Partie plein. Sur la carte, un territoire est une encre posée par-dessus : la rue y devient
une teinte plus claire de la même couleur ; la limite entre deux joueurs est un trait d'encre épais.
Un point au centre de chaque tuile libre voisine montre où aller, sans grille. L'eau en lignes
horizontales, les parcs en trame de points vert-gris, la tuile en délai de reprise en hachures.

**Typographie.** Manrope, très grasse pour ce qui est posé sur la carte (il faut des lettres
solides sous une réserve), moyenne pour le texte. Petites tailles ; c'est la forme qui est grande,
pas la lettre.

**Mouvement.** Une encre arrive : les points de trame grossissent jusqu'à l'aplat, en 200 ms. Entre
l'attente et l'accueil, le signe ne saute pas : on s'en approche.

**Site.** Le signe coupé par le coin haut droit. Le résultat de la suppression en bloc d'encre noire,
texte crème, à la place du titre. Le rouge sur un seul filet, à gauche des conséquences.

**Suit** : aplats, texture (le duel 11 dit « trame »), bord à bord, une seule couleur vive, « beau
plutôt que lisible » (10.1). **Bouscule** : « dense » (peu d'éléments), le contraste doux, « discret
1 », et un code de partie plus grand que tout le reste (c'est un code, pas un score). Si un texte
sans boîte échoue au soleil, la variante est une plaque crème sans contour derrière lui.

---

## 5. Corrections rapides

Ce qui se corrige en peu de lignes, quelle que soit la direction choisie. « Spec » signale qu'une
ligne de la spec UX est à amender en même temps, par la voie prévue.

| # | Quoi | Où | Ce qu'on y gagne |
|---|---|---|---|
| 1 | Après la suppression, la phrase « Ton compte Arpendo a été supprimé. » remplace le titre ; la liste des conséquences s'efface | `infra/site/suppression.js:130-133` | On voit que c'est fait (08-1, le défaut le plus net du site) |
| 2 | Le message d'échec passe au-dessus du bouton, avec un filet rouge à gauche et une graisse plus forte | `suppression-du-compte.html:34-39`, `site.css` (règle pour `#message`) | Un échec ne ressemble plus à une consigne (08-4) |
| 3 | Préparation manquée : écrire « Ton compte n'a pas été supprimé. » | `suppression.js:108` | Plus de fausse inquiétude (08-8) |
| 4 | Pendant la préparation et la suppression : une attente visible à la place du bouton, et le champ grisé | `suppression.js:88-116`, `site.css` | La page ne se tait plus jusqu'à 15 s (08-3) |
| 5 | Le logo (signe et nom en vert) en tête des trois pages, et le signe en icône d'onglet | `cgu.html:11`, `confidentialite.html:11`, `suppression-du-compte.html:12`, `site.css:62-66` ; `documents/assets/logo-arpendo.svg` | Les pages sont celles du jeu (08-7, relevé par 6 critiques) |
| 6 | Une adresse par section, le renvoi « Ce qui reste un temps » vers la bonne ; 8 px entre deux puces ; chaque lien étendu au nom de la société ; l'adresse de contact sur la page de suppression | `confidentialite.html` (13 `h2`), `suppression-du-compte.html:22`, `site.css:53-59` | On trouve la réponse promise (08-5, 08-11, 08-13, 08-12) |
| 7 | Titre de page à 32 px, date en petit gris, 48 px avant chaque section | `site.css:62-82` ; spec §1.2 | Une page a une entrée (08-6) |
| 8 | Clavier ouvert : retirer le bloc de marque au lieu de compter sur le défilement | `EcranDAccueil.cs:134-138`, `Accueil.uss:82-85` | Plus de logo tranché (03-5) |
| 9 | Bande rose : faire peindre la zone de la barre d'état par l'app. Cause non prouvée : à diagnostiquer d'abord sur le téléphone | `ProjectSettings.asset:73-74` | Plus d'écran « cassé » à chaque saisie de code (06-12) |
| 10 | Écran de lancement d'Unity : lui donner le fond du mode. Le retirer dépend de la licence, à vérifier | `ProjectSettings.asset:19-20` | Plus d'éclair sombre en mode clair (10-12) |
| 11 | Accueil : un seul bouton plein à la fois (« Rejoindre » dès que le code est complet), l'autre en contour | `EcranDAccueil.cs:46` et `:51` | On ne crée plus une partie par erreur (02-4) |
| 12 | Bouton éteint : contour seul, sans fond | `Boutons.uss:85-87` ; spec §1.9 | La dalle grise ne domine plus le champ (04-6) |
| 13 | Bord du champ au repos dans la couleur du texte secondaire (5,4 pour 1 en clair, 7,0 en sombre) | `Champs.uss:33-35`, `site.css:161-172` ; spec §1.9 | On voit où écrire, dehors comme en sombre (04-1, 08-10) |
| 14 | Réserver la place du message d'échec : le bouton ne bouge plus | `ActionEtMessage.cs:29-37` | Plus de bouton qui se dérobe (03-8) |
| 15 | Accueil : plafonner le blanc au-dessus du logo, donner le reste aux écarts entre groupes | `Accueil.uss:20-22` et `:38-42` | L'écran n'est plus coupé en deux (03-1, 03-2) |
| 16 | Feuille à la hauteur de son contenu, 55 % en plafond ; pas de bande de 48 dp sans poignée | `Feuille.uss:25` et `:46-51`, `FeuilleDuParcours.cs:114` ; spec §2.5 | Plus de trou entre les pastilles et le bouton (03-4) |
| 17 | Plaque Mapbox : la même marge en bas qu'à gauche | `Attribution.uss:10-15` | Elle n'a plus l'air de glisser hors de l'écran (03-11) |
| 18 | En sombre, bouton de carte et plaque : un fond plus clair que le sol, un contour dans la couleur du texte secondaire | `Boutons.uss` (branche de la PR #242), `Attribution.uss:24-26` ; à régler dans #213 | Le bouton redevient un objet (04-2) |
| 19 | Le signe : même tracé, en couleur pleine déjà mélangée au fond, au lieu d'une transparence | `Images/signe-arpendo.svg` | Plus de petites marques sur la courbe (10-11) |
| 20 | Bouton Google en cours : centrer ensemble le « G » et l'indicateur | `Connexion.uss:59-90` | Un détail net sur le premier écran (01-14) |
| 21 | Encart de fin de partie en texte courant (16 dp) | `Accueil.uss:55-58` ; spec §5.1 | La décision sans retour se lit (05-4) |
| 22 | Souligner « Lire les conditions d'utilisation » | `Boutons.uss:61-75` | On voit que ça se touche (09-13) |
| 23 | Apostrophes courbes (12 dans l'app, 88 sur le site) ; pas de mot court seul en fin de phrase | `Textes.cs`, `infra/site/*.html` | Le fini d'un texte soigné (05-14) |
| 24 | Spec seule : le score en 20 dp partout (§1.2 contre §7.1) ; l'hexagone pour « joueur » partout (§5.3 contre §7.1) ; rayer les ombres (§1.3, §2.5, §2.6) | `02-specification-ux.md` | Trois contradictions de moins avant #194, #214 et #230 (05-1, 09-12, 09-3) |

À ne pas recopier des maquettes en codant #191 et #194 : les bulles du Journal, le fond vert de
« toi », les petites capitales espacées, les ombres (03-13, 06-4, 10-14).

## 6. À décider avant de coder

Ces sujets ne sont pas des corrections rapides : ils demandent l'œil du mainteneur, et une issue
prête à coder les figerait.

1. **Avant #215 — l'aspect des territoires (07-1, gravité la plus forte du Jeu).** Le mainteneur l'a
   confirmé le 27 décembre sur des captures simulées. Sur la vraie carte, les rues hachent le
   territoire. Lui montrer `outils/kit/carte-spec-clair.png`, sur deux lieux de plus. Touche le
   cadrage §7.2.
2. **Avant #215 — les tuiles libres (07-2), les parcs (07-10), la largeur des voies (07-5), l'écart
   entre les surfaces (07-3), le sol sous un territoire (07-7).**
3. **Avant #214 — le pion (10-7).** Garder la forme de « tic-tac », changer la coupe en deux
   couleurs ; ajouter le cas « sur une rue blanche » (07-6).
4. **Avant #230 — la pastille de variation (02-14, relevée par 6 critiques).** La spec la pose sur
   le score. La poser sous la puce.
5. **La règle de la place en plus** (cause 3) et **l'amendement du §1 et du §1.8** (cause 1) : ce
   sont les deux décisions dont dépend le choix d'une direction.

## 7. À garder

- Les dix couleurs franches sur un fond neutre, et le territoire lu comme une masse : la maquette du
  Jeu se comprend en deux secondes. En sombre avec territoires, c'est la meilleure image du projet.
- Le relief de l'écran Pseudo : la preuve que le remède de la cause 1 marche.
- Le ton des textes : tutoiement, phrases courtes, « prends du terrain ». Les mots sont plus joueurs
  que les images.
- La discipline : marge de 16 dp partout, un seul bouton d'action, 91 emplois des valeurs communes
  contre 3 hors échelle, le bouton principal toujours au même endroit.
- Le champ de saisie : repos, saisie et refus se distinguent ; une erreur a un trait, une icône et un
  texte. Aucun état ne repose sur la couleur seule.
- Les refus tenus : aucun dégradé, aucune ombre, aucun emoji, aucune grille de cartes.
- La caméra à 60° et le bâti en volume : un vrai début de plateau de jeu.
- Le texte courant (16 dp, interligne de 24, contraste de 14,6), les chiffres de même largeur, le
  code en police à largeur fixe.
- Sur le site : une lecture de base solide, des intertitres dans la langue du lecteur, des tableaux
  qui s'empilent bien sur mobile, un mécanisme de suppression sérieux, deux modes complets.
- La hiérarchie de la modale du pseudo (un bouton plein, un en contour) : c'est celle qui manque à
  l'Accueil.

## 8. Hypothèses et limites

- **Images.** 34 regardées une par une, dont 29 des 267 captures. Les états rares (200 %, erreurs)
  ont été vus par les contre-experts, en planches pour l'un. Les chiffres viennent des critiques,
  refaits par le volet faits ; je n'en ai refait aucun.
- **L'échelle.** Je m'appuie sur la mesure de la session (`etat.md`) et sur le calcul 375 / 160. Je
  n'ai pas interrogé le téléphone.
- **Les causes dans le code.** Vérifiées par lecture pour `SceneDeJeu.cs`, `Accueil.uss`,
  `Feuille.uss`, `Attribution.uss`, `ProductionDeLaCarte.cs`, `ProjectSettings.asset` et `site.css`.
  Les autres lignes citées sont celles des critiques, confirmées par le volet faits.
- **Jamais vu en mouvement** : les changements d'écran (10-3), l'attente du site (08-3). Jamais vu
  dézoomé : 07-8. Vue sur un seul téléphone : la bande rose, dont la cause reste à trouver.
- **Le compte des critiques par cause** est le mien : un critique compte dès qu'un de ses constats
  gardés relève de la cause.
- **Le classement des causes** est un jugement, appuyé sur l'expérience pour les causes 1, 3, 4 et 6.
  L'expérience n'a porté que sur l'Accueil.
- **Les directions.** Aucune n'a été dessinée : ce sont des partis pris. Chakra Petch, Lato, Manrope
  et Roboto sont déjà sur le poste et libres. La faisabilité dans UI Toolkit s'appuie sur les trois
  moyens donnés (Painter2D, images en neuf tranches, shader de carte) ; rien n'a été essayé.
- **Amendements.** Les remèdes des causes 1, 2, 3 et 6 et plusieurs corrections rapides touchent des
  documents clos (identité §1, spec §1.2, §1.3, §1.8, §1.9, §2.5, §3.2, §3.3, §5.1, §7.1, cadrage
  §7.2). Rien n'a été modifié : c'est au mainteneur de décider, par la voie prévue.
