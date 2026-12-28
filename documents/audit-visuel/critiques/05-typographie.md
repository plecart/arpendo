# 05 — Typographie

Critique d'un seul angle : les lettres. Police, tailles, graisses (l'épaisseur des traits d'une lettre), interlignes (la distance entre deux lignes), longueur des lignes, chiffres, code de partie, logotype (le mot « Arpendo » dessiné comme une marque).

Images : `documents/audit-visuel/captures/`, chemins donnés à partir de `documents/audit-visuel/`. Quand un constat est un jugement et non une mesure, il le dit.

## Verdict

La typographie d'Arpendo est propre, lisible, et muette : c'est ce que la spécification lui a demandé (« la typographie doit se taire », `03-identite-visuelle.md` §1.3). Le défaut principal est la platitude : hors logotype, tout ce que l'app affiche tient entre 12 et 24 dp, et les deux grandes tailles prévues, 32 et 40, ne servent nulle part, ni dans l'app ni dans les maquettes. Les tailles ne suivent pas non plus l'importance : la date de fin de partie est le plus petit texte de l'Accueil, le libellé d'un bouton est plus petit que la phrase d'aide au-dessus, le score a la taille d'un intertitre. Le site n'a même pas de police à lui : le mot « Arpendo » y est composé avec la police de l'ordinateur du visiteur, et rien ne le distingue d'un titre de paragraphe. Résultat : les écrans se lisent sans peine, mais ils se lisent comme un formulaire, et rien dans les lettres ne dit « jeu », « carte » ou « terrain ».

## Ce qui marche, à garder

- **Une seule famille, bien rendue.** Roboto est nette dans l'app, sans bavure, dans les deux modes et à 200 % (`captures/unity/accueil-repos-clair-200.png`). La police est embarquée : aucun saut d'affichage.
- **Le corps de texte est juste.** 16 dp avec un interligne de 24 (1,5) : « Joue prudemment » se lit bien (`captures/unity/feuille-avertissement-clair.png`), environ 40 signes par ligne.
- **Les chiffres ne dansent pas.** Dans le fichier Roboto livré, les dix chiffres ont la même largeur (562 millièmes du corps, mesuré). Le regret écrit dans `Jetons/Commun.uss` (« UI Toolkit n'applique pas tnum ») est donc sans effet : les chiffres sont déjà alignables.
- **L'alphabet du code** sans caractères confondables (`02-specification-ux.md` §1.7) et sa police à chasse fixe (chaque signe occupe la même largeur) sont de bonnes décisions, propres au produit. Il leur manque de la taille.
- **Les espaces insécables** (qui empêchent de couper « 13 h 55 » en deux) sont bien posées dans l'app et sur le site.
- **Aucune troncature** aux grandes tailles de police, dans les vues regardées.

## Mesures

### Tailles réellement utilisées, par écran (app)

Lecture : taille en dp / graisse. Sur le téléphone, 1 dp vaut environ 2,35 px ; la spécification comptait sur 3.

| Écran | Marque | Titre | Intertitre | Corps | Bouton | Petit | Plus grand écart titre / corps |
|---|---|---|---|---|---|---|---|
| Attente | 34/500 | — | — | 16/400 | 14/500 | — | — |
| Connexion | 34/500 | — | — | 16/400 | 14/500 | 12/400 | — |
| Mise à jour | 34/500 | 24/600 | — | 16/400 | 14/500 | — | 1,5 |
| Pseudo | — | 24/600 | — | 16/400 | 14/500 | 12/400 | 1,5 |
| **Accueil** | 34/500 | **aucun** | 20/600 (deux fois) | 16/400 et 16/500 | 14/500 | 12/400 | **1,25** |
| Feuille du parcours | — | 24/600 | — | 16/400 | 14/500 | — | 1,5 |
| Modale du pseudo | — | 24/600 | — | 16/400 | 14/500 | — | 1,5 |
| Modale « compte banni » | — | **aucun** | — | 16/400 | 14/500 | — | — |
| Bandeau | — | — | — | 16/400 | 14/500 | — | — |
| Jeu (téléphone) | — | — | — | — | — | 12/400 (attribution, en anglais) | — |

Rapport entre deux tailles voisines, de 12 à 24 : 1,17 — 1,14 — 1,25 — 1,20.

### Les mêmes tailles en pixels, sur le téléphone

| Rôle | dp | Prévu (3 px/dp) | Réel (2,35 px/dp) | Équivaut, dans l'échelle prévue, à |
|---|---|---|---|---|
| Logotype | 34 | 102 px | 80 px | 26,6 dp |
| Titre | 24 | 72 | 56 | 18,8 |
| Intertitre, code saisi | 20 | 60 | 47 | 15,7 |
| Corps | 16 | 48 | 37,6 | 12,5 |
| Bouton | 14 | 42 | 33 | 11,0 |
| Petit | 12 | 36 | 28 | **9,4** |

### L'échelle écrite, l'échelle des maquettes, l'échelle de l'app

| Emploi | Spécification | Maquette | App |
|---|---|---|---|
| Score du jeu | 32/700 (§1.2) **et** 20/600 (§7.1) : deux valeurs | 18/600 | pas encore affiché |
| Code dans « Inviter » | 40/500 | 20/500 | pas encore affiché |
| Code saisi | 20/500 | 20/500 | 20/500 |
| « Joue prudemment » | 24/600 | 30/700, lettres resserrées | 24/600 |
| Plancher | 12 | **11** (« hex », « pts », « INFORMATIONS ») | 12 |

Les planches de maquette emploient neuf tailles (11, 12, 13, 14, 16, 18, 20, 30, 34) et une vingtaine de combinaisons taille-graisse-interligne, pour huit styles écrits dans la spécification. La combinaison la plus fréquente, 51 textes, est 12 px en maigre.

### Site

| Élément | Taille / interligne / graisse | Écart avec le corps |
|---|---|---|
| Logotype | 20 / 30 / 500 | 1,25 |
| Titre de page (h1) | 24 / 30 / 600 | 1,5 |
| Titre de section (h2) | 20 / 26 / 600 | 1,25 |
| Titre de ligne de tableau (th, dt) | 16 / 24 / 600 | 1 |
| Corps | 16 / 24 / 400 | 1 |

« Arpendo » du logotype comparé au mot « Arpendo » dans le titre « Qui édite Arpendo », même page, même échelle (`captures/site/cgu-mobile-clair.png`) : hauteur 39 px contre 39 px, quantité d'encre 1 297 contre 1 296, largeur 162 px contre 156 px. Seuls 6 px d'espacement les séparent.

**La police réellement prise.** La feuille demande `Roboto, system-ui, sans-serif` et ne livre aucun fichier de police. Sur ce poste Windows, la page sort en Segoe UI : le titre mesure 500 px d'encre, là où Segoe UI demi-grasse en prévoit 508. Segoe UI n'a pas de graisse 500 : le logotype prend la 600, celle des titres. Sur un téléphone Android, ce serait la Roboto du système ; sur un iPhone ou un Mac, la police d'Apple (déduit de la règle CSS, non vérifié en image).

**Longueur des lignes** (relevé des photographes, recalculé avec Roboto) : sur ordinateur, 55 à 89 signes, 79 à 80 en moyenne ; repère habituel de confort, 45 à 75. Roboto n'y change rien : 76 à 85 signes par ligne pleine sur trois lignes essayées.

## Constats

### 05-1 — Le score, cœur du jeu, a la taille d'un intertitre

- **Image** : `captures/maquettes/jeu-etat-nominal-sans-delta-clair.png`, `captures/maquettes/jeu-mode-sombre-sans-delta-sombre.png`
- **Zone** : puce en haut à gauche, x 32 à 416, y 96 à 176 : « 124 hex · 12 400 pts ».
- **Mesure** : 18 px, graisse 600, pour les deux nombres ; chiffres hauts de 26 px sur une image de 1 600 (1,6 %). « hex » et « pts » à 11 px, sous le plancher de 12 que la spécification s'impose. Rapport score / corps de texte : 1,1. Sur le téléphone, avec 20 dp, les chiffres feraient environ 33 px sur 2 400.
- **Cause** : `02-specification-ux.md` se contredit : §1.2 donne `type-display` (32/700) au « score du header », §7.1 lui donne `type-headline` (20/600) ; la maquette est descendue à 18. Le §7.1 veut que les hexagones passent avant les points : la taille et la graisse les mettent à égalité.
- **Effet** : en marchant, au soleil, le regard ne tombe sur aucun nombre. Le score se lit comme une légende de carte, pas comme ce qu'on est venu gagner.
- **Gravité** : 3
- **Piste** : un nombre dominant, celui des hexagones, à 32 dp au moins, et les points nettement plus petits, à côté ou dessous ; trancher la contradiction §1.2 / §7.1 en faveur du grand.

### 05-2 — L'échelle est plate : rien n'est grand, donc rien n'est important

- **Image** : `captures/telephone/accueil-repos-clair.png`, `captures/telephone/feuille-couleur-3-clair.png`
- **Zone** : Accueil, y 1263 à 2314 : les deux intertitres, l'aide, la durée, les boutons. Feuille, « Choisis ta couleur », x 40 à 489, y 1205 à 1248.
- **Mesure** : cinq tailles, 12, 14, 16, 20, 24 dp ; rapport de 1,14 à 1,25 entre voisines. Sur l'Accueil, 1,25 entre l'intertitre et le corps. Le plus grand texte hors marque vu sur le téléphone, « Choisis ta couleur », a une encre de 43 px de haut sur 2 400. `type-display` et `type-mono-display` ne sont employés nulle part ; `Roboto-Bold` est fabriquée et aucune feuille de style ne l'appelle.
- **Cause** : `02-specification-ux.md` §1.2 : 24 dp pour un titre, et « le texte ne prend pas de poids pour exister ». Les emplois des deux grandes tailles (score, tableau des scores, code) sont tous dans des écrans qui ne sont pas encore faits.
- **Effet** : l'œil parcourt l'écran à vitesse constante, sans point d'entrée. C'est la sensation de « formulaire » : correct, mais personne n'a décidé ce qui compte. Jugement appuyé sur la mesure : je tiens cette platitude pour la première cause typographique de la déception.
- **Gravité** : 3
- **Piste** : ouvrir l'échelle par le haut : un seul grand texte par écran (32 à 40 dp), un corps à 16, un petit à 12 ou 13, et supprimer les paliers intermédiaires qui ne disent rien.

### 05-3 — La police ne dit rien du produit, et c'est écrit dans la règle

- **Image** : `captures/unity/connexion-normal-clair.png`, `captures/unity/mise-a-jour-normal-clair.png`, `captures/telephone/accueil-repos-clair.png`
- **Zone** : tous les textes ; le cas le plus net est Connexion, où il ne reste que le signe, un mot, une accroche et un bouton.
- **Mesure** : une seule famille, Roboto (Roboto Mono pour le code) : logotype, titres, boutons, aides. C'est la police par défaut d'Android, celle des réglages du téléphone.
- **Cause** : `03-identite-visuelle.md` §1.3 : « Assumée, sans réserve » et « la typographie doit se taire », car l'identité serait portée « par la couleur et le trait ». Or avant la partie, il n'y a ni couleur de joueur ni tracé : du crème, un vert, un signe de 96 dp. Il ne reste que les lettres, et on leur a demandé le silence.
- **Effet** : jugement, pas mesure : on croirait un écran d'administration bien tenu. Sans le signe, rien ne distingue ces écrans d'une application de banque ou d'un service public. Le relevé topographique, idée centrale de l'identité, n'a aucun écho dans les lettres, alors que la carte est justement un objet plein de lettrages reconnaissables.
- **Gravité** : 3
- **Piste** : rouvrir cette règle : garder Roboto pour lire, et ajouter une seconde police réservée aux titres et aux nombres, choisie sur planches comparées. Critères : esprit de carte ou de balisage, accents français complets, chiffres de même largeur, licence libre, un seul fichier (une Roboto pèse 156 Kio). Le logotype, fixe, n'est pas concerné.

### 05-4 — L'information la plus grave de l'Accueil est écrite dans le plus petit texte

- **Image** : `captures/telephone/accueil-repos-clair.png`, `captures/telephone/accueil-duree-1mois-clair.png`
- **Zone** : encart de deux lignes, x 38 à 975, y 2128 à 2198, entre les bornes du curseur et le bouton plein.
- **Mesure** : 12 dp en gris atténué, 28 px sur le téléphone ; 74 signes sur la première ligne ; contraste 5,4 pour 1. Juste au-dessus, le libellé « Durée de la partie » est à 16 dp en noir. Même style que « 30 min » et « 1 mois », simples repères du curseur.
- **Cause** : `02-specification-ux.md` §5.1 impose `type-caption` à l'encart, tout en disant qu'il « rend intelligible une décision que le joueur ne peut plus modifier ensuite ». Le §1.2 fait pourtant de 16 dp la « taille plancher pour tout texte lisible » et réserve 12 à l'horodatage et aux unités.
- **Effet** : la date de fin et la règle du vol passent pour des mentions légales : on les saute, puis on appuie sur le gros bouton vert. On découvre la durée de la partie une fois dedans.
- **Gravité** : 3
- **Piste** : faire de la fin de partie le grand texte du bloc (« jusqu'au 28 décembre, 13 h 55 »), qui change sous le doigt avec le curseur ; la règle du vol en dessous, en 16 dp.

### 05-5 — Le code de partie n'a aucune présence

- **Image** : `captures/telephone/accueil-code-saisi-clair.png`, `captures/telephone/accueil-code-faux-clair.png`, `captures/maquettes/partie-inviter-clair.png`
- **Zone** : Accueil, « X Y 2 X Y 3 », x 67 à 278, y 1380 à 1415, dans un champ de 1 004 px de large. Maquette Inviter, « K7MQ4P », x 267 à 447, dans un cadre de 656 px.
- **Mesure** : dans le champ, 20 dp, exactement la taille de l'intertitre « Rejoindre une partie » posé au-dessus ; il occupe 21 % de la largeur du champ. Dans la maquette Inviter : 20 px, moitié des 40 dp écrits, 27 % du cadre. Champ vide : aucun repère des six signes attendus, seulement la phrase d'aide dessous.
- **Cause** : `Interface/Champs.uss`, `.champ--code` (20 dp, aligné à gauche) ; `02-specification-ux.md` §1.7, qui écarte tout repère au motif que l'interlettrage (l'espace ajouté entre les lettres) suffit : vrai pour un code écrit, faux pour un champ vide. Maquette en retard sur §7.4.
- **Effet** : le code est l'objet qu'on se dicte entre amis, le seul moment social de ces écrans. Il a l'air d'un texte tapé dans une case trop grande. On doute d'avoir fini de le saisir.
- **Gravité** : 3
- **Piste** : le code à 32 ou 40 dp, centré, sur toute la largeur du champ, avec six traits qui se remplissent dans ce même champ unique ; même dessin à l'Accueil et dans Inviter, pour que ce qu'on reçoit ressemble à ce qu'on tape.

### 05-6 — Les boutons parlent moins fort que l'aide qui les précède

- **Image** : `captures/telephone/accueil-repos-clair.png`, `captures/telephone/feuille-couleur-3-clair.png`, `captures/unity/modale-pseudo-clair.png`
- **Zone** : « Rejoindre », x 472 à 609, y 1618 à 1650, sous « Saisis le code à 6 caractères. », y 1494 à 1523 ; « Créer une partie », x 423 à 657, y 2282 à 2314.
- **Mesure** : libellé 14 dp (33 px sur le téléphone) contre 16 dp (37,6 px) pour l'aide ; il occupe le quart de la hauteur d'un bouton de 131 px, et 14 % de sa largeur pour « Rejoindre ». « Créer une partie » est écrit deux fois dans le même bloc : l'intertitre à 20/600, l'action à 14/500 : l'action est la plus petite des deux.
- **Cause** : `02-specification-ux.md` §1.2, `type-label` 14/20 pour « libellé de bouton », sous un corps à 16, et §1.9, bouton d'action de 56 dp.
- **Effet** : une grande dalle verte avec un petit mot perdu au milieu : l'appel à jouer manque de conviction, et le bouton paraît vide plutôt que fort.
- **Gravité** : 3
- **Piste** : le libellé du bouton d'action à 18 dp, graisse 600, au-dessus du corps ; garder 14 pour les boutons secondaires et les liens. Et une seule fois « Créer une partie » par bloc.

### 05-7 — Sur le site, « Arpendo » n'est pas un logotype, c'est un titre de paragraphe

- **Image** : `captures/site/cgu-mobile-clair.png`, `captures/site/suppression-du-compte-mobile-clair.png`, `captures/site/cgu-bureau-clair.png`
- **Zone** : première ligne, x 32 à 194, y 64 à 103 (mobile) ; à comparer à « Qui édite Arpendo », y 644 à 683.
- **Mesure** : 20 px, comme les titres de section ; même hauteur (39 px d'image), même encre (1 297 contre 1 296) ; noir du texte et non vert de la marque ; suivi 16 px plus bas d'un titre de page à 24 px. Dans l'app, le même mot fait 34 dp, en vert, sous le signe.
- **Cause** : `infra/site/site.css`, `.logotype` : `font-size: 1.25rem; font-weight: 500`, sans couleur. Le tracé fixe du logotype (Roboto 500, §1.2) n'est pas garanti : aucun fichier de police ni dessin n'est livré, et Segoe UI n'a pas de graisse 500.
- **Effet** : deux titres empilés, sans savoir lequel est la marque. La page semble être un brouillon ou un document trouvé, pas la page officielle d'un jeu, à l'endroit précis où l'on confie ses données ou supprime son compte.
- **Gravité** : 3
- **Piste** : poser le logotype en dessin (le fichier `logo-arpendo.svg`, mot vectorisé), en vert de marque, à une taille qui ne soit celle d'aucun titre, et l'écarter du titre de page.

### 05-8 — Sur le téléphone, tout est un cran sous la taille prévue

- **Image** : `captures/telephone/accueil-repos-clair.png` comparé à `captures/unity/accueil-code-valide-clair.png`
- **Zone** : tous les textes ; le plus critique est l'encart de l'Accueil, y 2128 à 2198.
- **Mesure** : 2,35 px par dp au lieu de 3. Le corps passe de 48 à 37,6 px, le bouton de 42 à 33, le petit de 36 à 28 : soit 12,5, 11 et 9,4 dp dans l'échelle prévue. Un « x » de l'encart mesure environ 15 px, à peu près 1 mm (calculé : 2,35 × 160 = 376 pixels par pouce).
- **Cause** : `client/Assets/Arpendo/Editeur/SceneDeJeu.cs:69`, `ConstantPhysicalSize` à 160 points par pouce : l'app suit la taille physique de l'écran et non l'échelle que le téléphone donne à toutes ses autres apps.
- **Effet** : sur un téléphone tenu en marchant, l'app paraît fine et lointaine, avec beaucoup de fond autour de petits textes. Le plancher de 12 dp est respecté dans le code et perdu à l'écran.
- **Gravité** : 3
- **Piste** : caler l'échelle sur celle du système Android, pour que 16 dp d'Arpendo égalent 16 dp ailleurs ; regarder les tailles ensuite, pas avant.

### 05-9 — La variation du score cache le score

- **Image** : `captures/maquettes/jeu-etat-nominal-clair.png`
- **Zone** : pastille « ↓ 200 », x 303 à 390, y 136 à 183, sur « 12 400 pts ».
- **Mesure** : elle couvre 49 px sur les 107 de « 12 400 », soit le bas des derniers chiffres, et presque tout « pts ».
- **Cause** : deux causes. L'animation de la maquette la pose trop bas (relevé des photographes). Mais la règle suffirait : `02-specification-ux.md` §7.1, point 3, la veut « par-dessus le bloc de score, alignée sur son bord droit », donc sur les chiffres qui changent.
- **Effet** : au moment exact où l'on veut lire son nouveau score, il est masqué. On croit à un défaut d'affichage.
- **Gravité** : 3
- **Piste** : la pastille sous la puce ou accrochée dehors, sans toucher un chiffre ; ou le nombre lui-même qui défile vers sa nouvelle valeur.

### 05-10 — Les messages importants ont la voix du texte ordinaire

- **Image** : `captures/unity/connexion-erreur-clair.png`, `captures/unity/modale-compte-banni-clair.png`, `captures/site/suppression-du-compte-supprime-clair.png`
- **Zone** : « La connexion a échoué. Réessaie. », y 1910 à 1955 ; « Ce compte ne peut plus accéder au / jeu. », y 1020 à 1140 ; sur le site, « Ton compte Arpendo a été supprimé. », y 738 à 772.
- **Mesure** : tous en 16/400, la taille et la graisse du texte courant. La modale du bannissement est la seule sans titre. Sur le site, la confirmation est le dernier paragraphe d'une page inchangée, dans le même style que les quatre lignes de liste au-dessus.
- **Cause** : `Compte/EcranDeConnexion.cs:19` et `Interface/ActionEtMessage.cs:12` (`Texte.Corps`) ; `02-specification-ux.md` §1.2, qui n'a aucun style pour un message ; `infra/site/suppression.js` et `site.css`, sans style de résultat.
- **Effet** : on relit pour vérifier qu'il s'est passé quelque chose. Après une suppression définitive, l'absence de confirmation nette inquiète.
- **Gravité** : 2
- **Piste** : un style « message » : 16 dp en graisse 600 pour le fait, 400 pour la consigne ; un titre à la modale du bannissement ; sur le site, le résultat devient le titre de la page.

### 05-11 — Marque et titre se disputent la première place

- **Image** : `captures/unity/mise-a-jour-normal-clair.png`, `captures/unity/connexion-normal-clair-200.png`, `captures/unity/mise-a-jour-normal-clair-200.png`
- **Zone** : « Arpendo » (y 1165 à 1260) puis « Mise à jour nécessaire » (y 1440 à 1510) ; à 200 %, « prends du terrain », x 182 à 899.
- **Mesure** : même police, même alignement centré, graisses 500 et 600. Le titre, plus petit (24 contre 34), porte 42 % d'encre en plus et fait 720 px de large contre 395. À 200 %, l'accroche monte à 32 dp, le nom reste à 34, et l'accroche devient presque deux fois plus large que lui (712 contre 395 px).
- **Cause** : logotype composé comme un simple texte et exclu du réglage de taille (`Interface/BlocDeMarque.cs:21`), accroche soumise à ce réglage. Le §4 dit pourtant de l'accroche : « jamais à la taille du nom ».
- **Effet** : deux titres centrés l'un sous l'autre : on lit une phrase, « Arpendo, prends du terrain, mise à jour nécessaire ». Aux grandes tailles, la marque disparaît sous son accroche.
- **Gravité** : 2
- **Piste** : sur un écran qui a un message, réduire le bloc de marque et aligner titre et texte à gauche ; ailleurs, traiter signe, nom et accroche comme un seul dessin qui grandit d'un bloc.

### 05-12 — Les pages légales n'ont ni police propre ni relief

- **Image** : `captures/site/confidentialite-mobile-pleine-clair.png`, `captures/site/confidentialite-bureau-pleine-clair.png`, `captures/site/confidentialite-bureau-clair.png`
- **Zone** : page entière ; le cas net est « Ta position » (y 448, bureau), suivi de deux lignes grasses.
- **Mesure** : 7 438 px de haut sur mobile, 13 titres de section identiques à 20/600, 27 titres de ligne à 16/600, un paragraphe entier à 16/700 qui pèse plus que le titre au-dessus. Titre de page à 1,2 fois un titre de section. Lignes de 55 à 89 signes sur ordinateur, 79 à 80 en moyenne, au-delà du repère de 75. Trois polices possibles selon l'appareil.
- **Cause** : `infra/site/site.css` : `font: 400 1rem/1.5 Roboto, system-ui, sans-serif` sans fichier livré ; `max-width: 36rem` ; échelle de l'app, faite pour un petit écran, recopiée sur un long document.
- **Effet** : un mur de texte où l'on ne sait pas où l'on est. Trop de gras empêche le gras de signaler quoi que ce soit.
- **Gravité** : 2
- **Piste** : livrer la police (un ou deux fichiers), titre de page à 32 px au moins, colonne de 33 rem environ, et réserver le gras à la seule phrase qui l'exige.

### 05-13 — Les maquettes parlent une autre langue que l'app

- **Image** : `captures/maquettes/entree-en-partie-non-annulable-clair.png` comparé à `captures/unity/feuille-avertissement-clair.png` ; `captures/maquettes/parametres-modale-depuis-la-partie-clair.png`
- **Zone** : « Joue prudemment », y 565 à 620 (maquette), y 1240 à 1305 (app) ; « INFORMATIONS », x 32 à 206, y 1145 à 1163.
- **Mesure** : neuf tailles et une vingtaine de combinaisons pour huit styles écrits. « Joue prudemment » : 30/700 resserré dans la maquette, 24/600 dans l'app. Intertitres en capitales espacées de 11 et 12 px, style absent de la spécification. Unités à 11 px, sous le plancher.
- **Cause** : `documents/maquettes/claude-design-v2/ecran-jeu.html`, antérieure à l'échelle finale ; les écarts n'ont été tranchés dans aucun sens.
- **Effet** : le seul titre qui avait du caractère a été ramené à la taille commune. Et les petites capitales grises, qu'on voit partout, donnent à Paramètres un air de modèle tout fait (jugement).
- **Gravité** : 2
- **Piste** : refaire une seule échelle, courte, à partir de ce qui marchait dans les maquettes (le grand titre) et abandonner les capitales espacées et les 11 et 13 px.

### 05-14 — Les finitions du texte français

- **Image** : `captures/unity/modale-compte-banni-clair.png`, `captures/unity/bandeau-session-perdue-clair.png`, `captures/telephone/accueil-repos-clair.png`, `captures/site/cgu-bureau-clair.png`
- **Zone** : « jeu. » seul sur sa ligne (y 1095 à 1140) ; « reconnecte- / toi. » (y 110 à 225) ; « … 13 h 55. Tu / peux voler » (y 2128 à 2198) ; « entrer. » et « autre. » seuls (y 715 et 762, bureau).
- **Mesure** : apostrophe droite (') au lieu de la courbe (’) partout : 12 dans les textes de l'app, 87 sur le site. Un mot seul en fin de paragraphe dans quatre des vues regardées. « 24 h » posé 1 px plus haut que « Durée de la partie » sur le téléphone. Petit texte à 18 dp d'interligne au lieu de 16. Le crénage (le rapprochement de paires comme « Tu » ou « Ta ») est désactivé : 1,7 px d'écart sur « Tu », à peine visible, et nul sur « Arpendo ».
- **Cause** : `Domaine/Interface/Textes.cs` et `infra/site/*.html` ; `Editeur/PolicesDInterface.cs` (crénage retiré pour le poids, un seul interligne par graisse) ; aucun réglage des fins de ligne.
- **Effet** : rien ne saute aux yeux, mais l'ensemble perd le fini d'un texte composé avec soin.
- **Gravité** : 1
- **Piste** : apostrophes courbes (le caractère est déjà dans la police livrée), `text-wrap: pretty` sur le site, espace insécable avant le dernier mot court dans l'app, trait d'union insécable dans « reconnecte-toi ».

## Règles de la spécification que je conteste

| Règle | Où | Pourquoi |
|---|---|---|
| « La typographie doit se taire » | `03` §1.3, `02` §1.2 | Vraie sur la carte, fausse sur les six écrans d'avant la partie, où il n'y a que des lettres (05-3) |
| Bouton à 14 sous un corps à 16 | `02` §1.2 | Inverse l'ordre des voix (05-6) |
| Encart de l'Accueil en 12 | `02` §5.1 | Contredit son propre motif et le plancher du §1.2 (05-4) |
| Score à 20 | `02` §7.1 contre §1.2 | Les deux § se contredisent ; le plus timide l'a emporté (05-1) |
| Pastille de variation sur le score | `02` §7.1, point 3 | Elle masque ce qu'elle annonce (05-9) |
| Pas de repère des six signes du code | `02` §1.7 | L'interlettrage ne se voit pas dans un champ vide (05-5) |

## Ce que je n'ai pas pu vérifier

- Le rendu du site sur un vrai téléphone Android ou un iPhone : les captures viennent de ce poste.
- L'échelle propre du téléphone (son nombre de pixels par dp pour les autres apps) : je m'appuie sur les 3 px de l'écran de référence.
- Le score, la liste des joueurs et le code affiché n'existent qu'en maquette ; l'écran Jeu du téléphone ne porte aujourd'hui aucun texte d'Arpendo.
