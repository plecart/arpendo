# 08 — Les trois pages du site

Pages jugées : Conditions d'utilisation (`/cgu`), Politique de confidentialité (`/confidentialite`), Supprimer ton compte (`/suppression-du-compte`), sur mobile (390 × 844) et sur ordinateur (1440 × 900), en clair et en sombre, avec tous les états de la page de suppression.

## Verdict

Les deux pages juridiques sont honnêtes et lisibles, mais ce sont des textes posés sur un fond : rien n'aide à s'y repérer, et rien ne dit de quel jeu elles viennent. La page de suppression est la plus faible des trois : un geste sans retour y a l'air d'un paragraphe de plus, et la réussite, l'échec et l'attente s'y ressemblent. La cause est la même partout. La direction « Relevé » confie son identité à la couleur et au trait, et demande à la lettre de se taire ; le site n'a repris ni la couleur ni le trait, il ne reste donc que la lettre qui se tait. Ce n'est pas laid, c'est inachevé, et cela se corrige sans page ni fonction nouvelle.

## Ce qui marche et qu'il faut garder

- **La lecture de base est bonne.** Texte à 16 px, interligne (distance d'une ligne à la suivante) de 24 px, contraste (écart de clarté entre texte et fond) de 14,6 pour 1 en clair et 15,5 en sombre.
- **Les intertitres parlent la langue du lecteur** : « Ce que les autres joueurs voient », « Combien de temps nous les gardons ». Un sommaire peut les reprendre tels quels.
- **Les tableaux s'empilent bien sur mobile** : une donnée en gras, puis « Pourquoi » et « Base légale » en petit gris. Rien ne défile de côté (`confidentialite-mobile-pleine-clair.png`, y = 4160 à 6965).
- **La phrase en gras de « Ta position »** (`confidentialite-mobile-clair.png`, y = 1145 à 1325) : c'est la seule phrase forte de la page, et c'est la bonne.
- **Le champ actif** : son contour passe à 2 px verts sans que le texte bouge.
- **Le mécanisme de suppression est sérieux** : un mot à écrire, rien de Google avant ce mot, 48 px de marge avant le bouton, et un code qui sait dire « je ne sais pas » au lieu de mentir. C'est l'habillage qui ne suit pas.
- **Les deux modes sont complets**, dans les mêmes teintes que l'app.

## Constats, du plus grave au plus léger

Gravité : 4 = l'écran paraît raté ; 3 = nuit nettement ; 2 = gêne ; 1 = détail. Les y des images mobiles sont en pixels d'image, à diviser par 2 pour les px de la page.

### 08-1 — Le compte est supprimé, et la page ne le montre pas

- **Image** : `captures/site/suppression-du-compte-supprime-clair.png`, `captures/site/suppression-du-compte-supprime-sombre.png`
- **Zone** : dernière ligne, x = 32 à 557, y = 741 à 771 ; à comparer au titre, y = 153 à 200.
- **Mesure** : la page est identique, au pixel près, à la page d'arrivée jusqu'à y = 740. Le résultat est une ligne de 16 px, graisse (épaisseur des lettres) 400, à 16 px du paragraphe précédent. Le titre reste « Supprimer ton compte Arpendo », et la première phrase « Ton compte est effacé immédiatement. » La même place et le même style servent au message « Cette page a besoin de JavaScript » (`suppression-du-compte-sans-javascript-clair.png`) : les deux images ne diffèrent que de y = 741 à 819.
- **Cause** : `infra/site/suppression.js:130-133` écrit le message et retire le formulaire, sans toucher au titre ni à la liste ; `infra/site/suppression-du-compte.html:39` pose `#message` en simple paragraphe ; aucune règle pour lui dans `site.css`.
- **Effet** : on vient de faire un geste sans retour, et le titre propose encore de le faire. On doute, on recharge, on recommence. La fin est le moment dont on se souvient, et elle est vide.
- **Gravité** : 4
- **Piste** : à la réussite, mettre la phrase existante « Ton compte Arpendo a été supprimé. » à la place du titre, retirer la liste, et ne garder dessous que la ligne « Ce qui reste un temps ».

### 08-2 — Rien ne signale la gravité du geste

- **Image** : `captures/site/suppression-du-compte-mot-ecrit-clair.png`, `captures/site/suppression-du-compte-bureau-clair.png`
- **Zone** : mobile, paragraphe et bouton, y = 949 à 1259 ; ordinateur, toute la colonne, y = 130 à 465.
- **Mesure** : la seule phrase qui avertit que ce bouton supprime, « Ton compte est supprimé aussitôt. », est la fin d'un paragraphe de 16 px, graisse 400, 54 px au-dessus du bouton. Le seul mot mis en valeur sur la page est « supprimer ». `site.css` contient 0 fois le rouge `danger` de la charte. Les mots « définitif » et « irréversible » n'y figurent pas, alors que la modale de l'app a un bouton « Supprimer définitivement » (spec UX §8.3).
- **Cause** : `infra/site/site.css:18-23` ne reprend que six couleurs et laisse de côté `danger` (spec UX §1.5, « Action destructive ») ; la page ne reprend pas l'anatomie de la confirmation (§2.6), et le bouton final, imposé par Google, a l'air d'une connexion ordinaire.
- **Effet** : le geste ressemble à une connexion. On peut le finir sans avoir senti le moment où il devient définitif.
- **Gravité** : 3
- **Piste** : réunir le champ et le bouton dans un seul cadre au contour `danger`, y numéroter les deux gestes, et sortir la phrase d'avertissement de son paragraphe pour la poser juste au-dessus du bouton, en `danger`. Une ligne suffit : la charte veut une perte « constatée sans dramatiser » (`03-identite-visuelle.md` §1.7), pas une page rouge.

### 08-3 — Entre le geste et la réponse, la page se tait

- **Image** : `captures/site/suppression-du-compte-mot-ecrit-clair.png` (l'instant d'avant), `captures/site/suppression-du-compte-mobile-clair.png` (ce que l'écran redevient)
- **Zone** : bas de page, x = 32 à 748, y = 1068 à 1688 : vide.
- **Mesure** : j'ai figé cet état à partir du code, il n'avait pas été photographié. Pendant la suppression, le bouton disparaît et aucun texte ne le remplace ; l'écran ne diffère de la page d'arrivée que par le mot « supprimer » dans le champ, soit 0,1 % des pixels. Le champ est bloqué mais ne change pas d'aspect (`disabled` : 0 occurrence dans `site.css`). L'attente peut durer 15 s. Même silence entre le mot écrit et l'arrivée du bouton Google. Calculé, non observé : ce bouton naît à 588 px, sous le haut d'un clavier qui occupe le tiers bas de l'écran (vers 567 px).
- **Cause** : `infra/site/suppression.js:113-116` (bouton retiré, champ bloqué, message vidé) et `:88-111` (préparation sans aucun signe) ; `:10` pour les 15 s.
- **Effet** : au moment le plus tendu, l'écran paraît revenu au début. On croit que rien n'a marché, et on risque de fermer l'onglet pendant l'envoi.
- **Gravité** : 3
- **Piste** : réserver dès le départ la place du bouton, y montrer une attente visible (indicateur et phrase courte) pendant la préparation et pendant la suppression, et griser le champ bloqué.

### 08-4 — Un échec a l'apparence d'une consigne

- **Image** : `captures/site/suppression-du-compte-google-indisponible-clair.png`, `captures/site/suppression-du-compte-preparation-en-echec-clair.png`, à comparer à `captures/unity/pseudo-pris-clair.png`
- **Zone** : message, y = 1321 à 1399 ; dans le cas « Réessayer », bouton y = 1112 à 1207 puis message y = 1253 à 1324.
- **Mesure** : les cinq messages d'échec ont la taille, la graisse et la couleur du texte courant (#1A1D18, 16 px, 400), sans icône, sous le bouton. Avec « Réessayer », le bouton passe avant son explication. Dans l'app, un refus porte un contour rouge, une icône et un texte rouge, collés au champ.
- **Cause** : `infra/site/suppression-du-compte.html:34-39` place `#message` après le bouton ; aucun style d'erreur dans `site.css`, alors que la spec UX §1.9 en prévoit un. L'ordre contredit aussi `03-identite-visuelle.md` §1.7 : dire ce qui se passe, puis ce qu'on peut faire, « jamais l'inverse ».
- **Effet** : l'œil passe dessus. On rappuie sans avoir lu que le compte existe toujours.
- **Gravité** : 3
- **Piste** : placer le message entre le champ et le bouton, avec l'icône et le rouge que l'app utilise déjà ; « Réessayer » vient après lui.

### 08-5 — Neuf écrans de texte sans plan, et des liens qui déposent en haut

- **Image** : `captures/site/confidentialite-mobile-pleine-clair.png`, `captures/site/suppression-du-compte-mobile-clair.png`
- **Zone** : toute la page de confidentialité (780 × 14876) ; page de suppression, lien y = 613 à 689.
- **Mesure** : 7438 px sur mobile, soit 8,8 écrans, 13 intertitres, aucun sommaire, aucune adresse de section (`id` : 0). Le lien « Ce qui reste un temps » mène en haut de la page ; la réponse est à 5900 px, 7 écrans plus bas. « L'hébergeur est nommé dans la politique de confidentialité » (CGU) : il est dans le tout dernier paragraphe, vers 7340 px. Le renvoi « Ce que les autres joueurs voient » (y = 8860 à 8940) n'est même pas un lien.
- **Cause** : `infra/site/confidentialite.html` (13 `<h2>` sans `id`), `infra/site/suppression-du-compte.html:22`, `infra/site/cgu.html:22`.
- **Effet** : on vient avec une question précise et on reçoit un rouleau. Pour une page qui promet de tout dire, ne pas trouver ressemble à ne pas être dit.
- **Gravité** : 3
- **Piste** : donner une adresse à chaque section, faire pointer les renvois sur la bonne, et ouvrir la page par un sommaire fait des 13 intertitres existants, repliable sur mobile. Cela marche sans script, ce que la politique de sécurité de ces pages exige.

### 08-6 — Titre, intertitre et nom du jeu se confondent

- **Image** : `captures/site/cgu-bureau-clair.png`, `captures/site/cgu-mobile-clair.png`
- **Zone** : ordinateur, x = 432 à 725, y = 30 à 295 ; mobile, y = 64 à 680.
- **Mesure** : nom du jeu 20 px, titre de page 24 px, intertitre 20 px, texte 16 px, le tout dans la même couleur #1A1D18. Le titre ne dépasse l'intertitre que de 1,2 fois. Le nom du jeu a la taille d'un intertitre. Sur la page de suppression, « Arpendo » apparaît deux fois en 47 px de haut. La date de version, seul repère juridique du haut de page, a exactement le style du paragraphe qui suit. Le blanc entre deux sections (32 px) n'est que le double de celui entre deux paragraphes (16 px).
- **Cause** : `infra/site/site.css:62-82` recopie l'échelle de l'app, dont le 24 px est défini comme « Titre de modale » (spec UX §1.2). Une petite boîte sur un téléphone n'a pas besoin du même titre qu'une page de neuf écrans. C'est ici la règle qui est en cause, plus que son application.
- **Effet** : en plissant les yeux, on voit une colonne grise uniforme. Rien n'ouvre la page, et les sections défilent sans se détacher.
- **Gravité** : 3
- **Piste** : titre de page à 32 px (la taille existe dans l'échelle), davantage sur ordinateur ; nom du jeu traité en marque et non en titre ; date en petit gris ; 48 px avant chaque section.

### 08-7 — Rien ne dit que ces pages sont celles du jeu

- **Image** : `captures/site/suppression-du-compte-mobile-clair.png`, `captures/site/confidentialite-bureau-sombre.png`, à comparer à `captures/unity/connexion-normal-clair.png` et `captures/maquettes/logo-arpendo-roboto-sur-fond-clair.png`
- **Zone** : haut de page, mobile x = 32 à 195, y = 64 à 102 ; ordinateur x = 432 à 513, y = 32 à 51.
- **Mesure** : 0 image, 0 signe, 0 icône d'onglet (le navigateur reçoit une erreur 404) sur les trois pages. Le nom « Arpendo » y est presque noir (#1A1D18) ; dans l'app et dans le logo, il est vert (#123D1E, et #C9F7BE en sombre).
- **Cause** : `infra/site/` contient cinq fichiers et aucune image ; `site.css:62-66` ne donne pas de couleur au nom. Pourtant `03-identite-visuelle.md` §1.5 réserve justement `logo-arpendo.svg` à l'« usage hors app », et la politique de sécurité autorise déjà les images du site.
- **Effet** : en cachant le mot « Arpendo », ces pages pourraient être celles de n'importe quel service. C'est gênant sur les textes ; c'est plus grave sur une page qui demande une connexion Google : un inconnu prudent cherche une preuve, et il n'y en a pas.
- **Gravité** : 3
- **Piste** : le logo horizontal en vert, dans sa version claire et sa version sombre, en tête des trois pages, et le signe en icône d'onglet. Les courbes de niveau de l'écran du pseudo peuvent entrer dans l'en-tête, jamais derrière le texte.

### 08-8 — Le même message pour « rien n'est parti » et « peut-être supprimé »

- **Image** : `captures/site/suppression-du-compte-preparation-en-echec-clair.png`, `captures/site/suppression-du-compte-sort-inconnu-clair.png`
- **Zone** : message, y = 1253 à 1324 dans la première, y = 1321 à 1392 dans la seconde.
- **Mesure** : les deux blocs de texte sont identiques au pixel près : « Nous n'avons pas pu confirmer la suppression. Vérifie ta connexion et réessaie. » Dans le premier cas, aucune demande n'est partie et le compte est intact ; dans le second, il est peut-être effacé.
- **Cause** : `infra/site/suppression.js:108` emploie le cas « autre » pour une simple préparation manquée, alors que la variable `sortInconnu` (`:31`) sait distinguer les deux.
- **Effet** : quelqu'un qui n'a rien envoyé se demande si son compte existe encore.
- **Gravité** : 2
- **Piste** : dans le premier cas, employer la phrase déjà écrite pour les autres échecs, « Ton compte n'a pas été supprimé. »

### 08-9 — Sur ordinateur, une colonne de téléphone au milieu d'un grand vide

- **Image** : `captures/site/confidentialite-bureau-pleine-clair.png`, `captures/site/suppression-du-compte-bureau-clair.png`
- **Zone** : colonne x = 432 à 1008 ; marges x = 0 à 432 et 1008 à 1440 ; tableau y = 1490 à 2314.
- **Mesure** : 576 px utiles sur 1440, soit 40 %. Le texte a des lignes de 79 à 80 caractères en moyenne (relevé des photographes ; le confort admis est de 60 à 75), pendant que les colonnes « Pourquoi » et « Base légale » n'ont que 175 et 169 px : « Contrat : sans elles, le / jeu ne peut pas / fonctionner » prend trois lignes. Les deux tableaux occupent environ 1650 px sur 5455, soit 30 % de la page. Sur la page de suppression, tout finit à y = 465 sur 900.
- **Cause** : `infra/site/site.css:47-51` : une seule largeur, 36rem, pour le texte comme pour les tableaux, et un seul point de bascule (`:112`), pensé pour le mobile.
- **Effet** : la page paraît non prévue pour cet écran. La colonne étroite est un bon choix pour lire ; c'est le vide autour, alors qu'il manque un plan, qui paraît négligé.
- **Gravité** : 2
- **Piste** : resserrer un peu le texte, placer le sommaire dans la marge gauche où il reste visible, et laisser les tableaux prendre 800 px environ.

### 08-10 — Le champ se devine, et ne répond pas à ce qu'on écrit

- **Image** : `captures/site/suppression-du-compte-mobile-sombre.png`, `captures/site/suppression-du-compte-bureau-sombre.png`
- **Zone** : mobile, x = 32 à 748, y = 808 à 903 ; ordinateur, x = 432 à 1008, y = 356 à 403.
- **Mesure** : contour du champ contre le fond, 1,51 pour 1 en clair et 1,76 en sombre ; intérieur, 1,13 et 1,11. Les règles d'accessibilité du web (WCAG 1.4.11) demandent 3 pour 1. Un mot faux, comme « suprimer », ne change rien à l'écran, et un mot juste non plus tant que le bouton n'est pas arrivé.
- **Cause** : `infra/site/site.css:161-172` applique fidèlement la spec UX §1.9 (« 1 dp en `outline` au repos ») : la règle elle-même est trop pâle. L'écoute du champ (`suppression.js:139-146`) n'affiche aucun verdict.
- **Effet** : dehors ou en sombre, on cherche où écrire ; une faute de frappe laisse devant une page muette.
- **Gravité** : 2
- **Piste** : un contour au repos en `on-surface-muted` (5,4 pour 1 en clair), et la coche verte de l'app quand le mot est juste.

### 08-11 — Les puces s'enchaînent sans respirer

- **Image** : `captures/site/confidentialite-bureau-clair.png`, `captures/site/confidentialite-mobile-pleine-clair.png`
- **Zone** : ordinateur, x = 432 à 990, y = 540 à 775 ; mobile, liste « Ta position », à partir de y = 1370.
- **Mesure** : 0 px entre deux puces : toutes les lignes sont à 24 px l'une de l'autre, à l'intérieur d'une puce comme d'une puce à la suivante, contre 16 px entre deux paragraphes. « Ta position » aligne ainsi 5 puces en 10 lignes, sur le sujet le plus sensible.
- **Cause** : `infra/site/site.css:53-59` règle la marge des listes, jamais celle des `li`.
- **Effet** : la liste se lit comme un pavé percé de points. On perd l'avantage d'avoir découpé les idées.
- **Gravité** : 2
- **Piste** : 8 px (`space-2`) entre deux puces, sauf dans les listes d'une seule ligne.

### 08-12 — Les pages s'arrêtent net, sans signature

- **Image** : `captures/site/cgu-bureau-pleine-clair.png`, `captures/site/confidentialite-bureau-pleine-clair.png`
- **Zone** : CGU, y = 2260 à 2344 ; confidentialité, y = 5370 à 5455.
- **Mesure** : aucun bas de page. Les CGU finissent sur le droit applicable, la confidentialité sur le numéro de téléphone de l'hébergeur. Aucune des deux autres pages ne mène aux CGU. La page de suppression, elle, ne donne ni éditeur ni adresse de contact : un seul lien en tout.
- **Cause** : aucun `<footer>` ni `<nav>` dans les trois fichiers de `infra/site/`.
- **Effet** : arrivé en bas, on ne sait pas si la page est finie, ni à qui écrire. Sur la page de suppression, quelqu'un qui bute sur un échec n'a personne à joindre.
- **Gravité** : 2
- **Piste** : un même bas de page partout, séparé par un filet : les trois liens, l'éditeur et l'adresse, déjà écrits dans les textes.

### 08-13 — En clair, le vert des liens ne se voit pas

- **Image** : `captures/site/cgu-mobile-clair.png`, `captures/site/confidentialite-bureau-pleine-clair.png`
- **Zone** : CGU mobile, y = 815 à 945 ; confidentialité, y = 2610 à 2980.
- **Mesure** : lien #123D1E contre texte #1A1D18 : 1,39 pour 1. Seul le soulignement fin du navigateur les distingue. Dans « Qui reçoit tes données », trois liens portent les mêmes mots, « politique de confidentialité », et mènent à Google, Mapbox et Sentry.
- **Cause** : `infra/site/site.css:146-148` ne règle que la couleur ; `infra/site/confidentialite.html:127`, `:133`, `:140`.
- **Effet** : la seule touche de couleur de la page passe pour du noir, et trois liens identiques se lisent comme le même.
- **Gravité** : 1
- **Piste** : le vert de marque est fixe, donc agir sur le trait : un soulignement plus épais et un peu décollé. Étendre chaque lien au nom de l'entreprise.

## Mesures

### Contrastes (calculés sur les couleurs de `site.css`)

| Couple | Clair | Sombre |
|---|---|---|
| Texte / fond | 14,56 | 15,54 |
| Lien / fond | 10,49 | 15,62 |
| Lien / texte voisin | **1,39** | 1,00 (teinte différente, nettement verte) |
| Petit texte gris / fond | 5,44 | 7,02 |
| Contour du champ / fond | **1,51** | **1,76** |
| Intérieur du champ / fond | 1,13 | 1,11 |
| `danger` / fond (absent du site) | 5,59 | 10,96 |

### Tailles et blancs (`site.css`, identiques sur les trois pages)

| Élément | Taille / graisse | Blanc au-dessus |
|---|---|---|
| Nom du jeu | 20 px / 500 | 24 |
| Titre de page | 24 px / 600 | 16 |
| Date de version | 16 px / 400 | 24 |
| Intertitre | 20 px / 600 | 32 |
| Texte | 16 px / 400 | 12 après un intertitre, 16 sinon |
| Puce | 16 px / 400 | **0** |

### Où se trouve la réponse

| Question | Position mobile | Écrans à parcourir | Lien direct |
|---|---|---|---|
| Qui est responsable | 346 px | 0,4 | non |
| Pourquoi nous utilisons tes données | 2034 px | 2,4 | non |
| Combien de temps nous les gardons | 4772 px | 5,7 | non |
| Supprimer ton compte, et ce qui reste | 5900 px | 7,0 | non |
| Tes droits | 6298 px | 7,5 | non |
| L'hébergeur | vers 7340 px | 8,7 | non |

### Les états de la page de suppression

| État | Ce qui change à l'écran | Signe propre à l'état |
|---|---|---|
| Arrivée | — | — |
| Mot faux | rien | aucun |
| Mot juste, préparation en cours | rien | aucun |
| Mot juste, prêt | le bouton Google paraît | le bouton |
| Suppression en cours | le bouton disparaît | aucun |
| Supprimé | le formulaire disparaît, une ligne paraît | aucun |
| Cinq messages d'échec | une ou deux lignes sous le bouton | aucun |
| Sans JavaScript | une phrase à la place du formulaire | aucun |

## Méthode et limites

- Toutes les images de `captures/site/` ont été regardées, les pages longues par tranches ; deux exceptions : les images « pleine page » de la suppression, identiques aux premières vues selon l'index, et le haut des pages longues de confidentialité en sombre, jugé sur leur première vue.
- Trois états absents des captures (préparation, suppression en cours, réussite sur ordinateur) ont été figés hors du dépôt à partir d'une copie des pages et de la lecture de `suppression.js`. Le délai réel n'a pas été chronométré : 15 s est la limite écrite dans le code.
- Le nombre de caractères par ligne vaut pour Segoe UI, la police du poste ; avec Roboto il bougera un peu.
- Ne sont pas comptés : la police de remplacement, le bouton Google (blanc en mode sombre compris), les teintes, le sens des textes juridiques, l'absence de page d'accueil.
- Le détecteur automatique du skill `impeccable`, passé sur une copie des pages, ne relève que deux choses : la police Roboto et le fond crème. Le fond est hors critique. Pour la police, je ne la compte pas comme un défaut du site : elle ne pèse ici que parce que rien d'autre ne porte l'identité (08-7).
- Relèvent du jugement et non d'une mesure : l'impression d'inachevé, le doute sur la confiance (08-7), l'effet de vide sur ordinateur (08-9).
