# Audit visuel d'Arpendo

27 décembre 2026. Les six directions se comparent écran par écran dans [index.html](index.html).

**Ma recommandation : la direction « a », Relevé, la carte dépliée.** Elle est première ou deuxième chez les trois jurés, la seule dans ce cas. Elle guérit le vide et la fadeur sans changer ton app d'idée, et elle coûte à peu près 4,5 blocs de travail pour l'app et un demi pour le site (un bloc vaut environ 650 lignes).

**Avant de coder #215, tranche l'aspect des territoires sur la carte.** C'est la décision la plus urgente, quelle que soit la direction : telle que la spec l'écrit, les rues blanches hacheront les territoires. Les six directions font le même premier geste, donner à la rue la couleur du joueur.

## Les causes racines, par ordre de poids

Dix critiques ont regardé les écrans sans se lire : 139 constats. Deux contradicteurs les ont tous contestés, une synthèse a gardé sept causes. Le nombre entre parenthèses dit combien de critiques sur dix ont trouvé la cause seuls.

Trois mots reviennent. Un **dp** est l'unité de taille d'Android. Le **contraste** est l'écart de clarté entre deux couleurs : à 1 pour 1 elles sont identiques, il faut 3 pour voir le bord d'un bouton et 4,5 pour lire un texte. Un **aplat** est une surface d'une seule couleur unie.

### 1. Hors de la carte, rien n'est peint ni dessiné (9 sur 10)

Du beige, un petit logo, un formulaire. Rien n'attire l'œil, et rien ne dit qu'il s'agit d'un jeu de territoire.

- Un seul beige couvre 99 % de l'écran d'attente, 91 % de la connexion et 82 % de l'accueil. Aucune couleur de joueur n'apparaît avant le sixième écran.
- Le site n'a ni image ni logo.
- L'écran du pseudo est le seul à avoir reçu un dessin, et le seul qui ait un visage : `captures/unity/pseudo-disponible-clair.png`.
- D'où ça vient : `03-identite-visuelle.md` §1 (« aucun bloc de couleur ») ; `02-specification-ux.md` §1.8, qui réserve le dessin du signe à un seul écran.

### 2. La carte a été réglée sur une image qui n'existe pas (7 sur 10)

Les règles viennent d'une maquette plate, presque sans rues. La vraie carte est dense et vue de biais.

- Les cinq couleurs du fond se confondent : 1,07 entre le sol et les toits, 1,01 entre les toits et l'eau, 1,47 au mieux.
- Les rues blanches passent par-dessus les territoires. Recomposé sur la vraie carte, un territoire de 8 tuiles se voit en 37 morceaux : `outils/kit/carte-spec-clair.png`. On lit des pâtés de maisons peints, pas des hexagones. Mesuré sur un seul lieu, très dense : la place de la République.
- Une tuile libre n'a aucun bord. Rien ne montre la tuile à prendre.
- D'où ça vient : spec §3.2 et §3.3, cadrage §7.2, `ProductionDeLaCarte.cs:98-112` (une seule largeur pour toutes les rues).

### 3. La mise en page ne connaît qu'un écran (6 sur 10)

Tout a été composé pour 360 × 800 dp. Ton téléphone affiche 461 × 1024 dp, et la place en plus tombe dans un seul trou.

- Sur l'accueil, 863 pixels sont vides autour du logo, soit 36 % de la hauteur, pendant que le formulaire reste tassé en bas.
- La feuille du choix de la couleur a une hauteur fixe de 55 % : 387 pixels vides entre les pastilles et le bouton.
- D'où ça vient : spec §0 et §2.5, `Accueil.uss:20-22`, `Feuille.uss:25`.

### 4. Tout a le même poids (8 sur 10)

Les titres dépassent à peine le texte, et les boutons se ressemblent. L'œil ne sait pas par où entrer.

- Code saisi, l'accueil montre deux barres vertes identiques, dont l'une crée une autre partie : `captures/telephone/accueil-code-saisi-clair.png`.
- Au repos, le bouton éteint se voit plus (1,51) que le champ à remplir (1,13).
- Sur le site, après la suppression, le titre dit encore « Supprimer ton compte Arpendo ». Le résultat est la dernière ligne de la page.
- D'où ça vient : spec §1.2, §1.9 et §5.1, `EcranDAccueil.cs:46` et `:51`, `site.css:62-82`.

### 5. Les passages entre deux états ne sont pas dessinés (8 sur 10)

Les écrans ont été dessinés au repos. C'est quand ils changent que l'app paraît cassée.

- Clavier ouvert, une bande rose de 135 pixels apparaît en haut et le logo est coupé en deux : `captures/telephone/accueil-clavier-sombre.png`. La cause de la bande n'est pas prouvée.
- L'écran de lancement d'Unity est presque noir, même en mode clair.
- Un message d'échec fait monter de 32 dp le bouton qu'on vient de toucher.

### 6. Rien ne se détache du fond (6 sur 10)

C'est l'origine des bordures étranges. La même couleur pâle sert de filet, de bord de champ et de fond de bouton éteint, à 1,51 du fond.

- En sombre, le bouton « Recentrer » a presque la couleur du sol (1,01) et son contour celle des rues : il n'en reste qu'une icône verte.
- La spec promet des ombres, l'app n'en rend aucune, et rien ne les a remplacées.
- La plaque Mapbox a 38 pixels de marge à gauche et aucune en bas.
- D'où ça vient : spec §1.3, §1.5 et §1.9, `Attribution.uss:10-15`.

### 7. Les formes viennent d'Android, pas du jeu (6 sur 10)

Coins très ronds, pastilles rondes, icônes de série. On choisit un rond, puis on possède des hexagones. Le pion coupé en deux couleurs se lit comme une gélule.

- D'où ça vient : spec §1.3, §3.4.1 et §5.3. Ton questionnaire refusait les coins très arrondis trois fois.

## Ton hypothèse sur « Relevé » : à moitié vraie

Un essai a redessiné l'accueil en changeant une seule chose à la fois : `refutation/experience/planche.png`.

- **La fadeur vient bien du §1**, mais d'une seule de ses phrases : « aucun bloc de couleur ». Une grande surface verte la fait disparaître. La même surface en beige ne change rien.
- **Le vide n'en vient pas.** Un simple dessin au trait, que le §1 autorise, le comble presque.
- **Les séparateurs sont innocents.** Les remplacer par des blocs ne change rien à l'impression.
- **Le §1 a retourné quatre de tes réponses** sans le dire : aplats pleins, écran dense, texture visible, bord à bord (duels 3, 4, 11 et 14 du questionnaire).

Cinq critiques ont nommé ce §1 sans être prévenus de ton hypothèse. L'essai a ses limites : un seul écran, en clair, jugé par un seul regard.

## Les corrections rapides, sans choisir de direction

Aucune n'a été faite. « Spec » signale celles qui demandent d'abord d'amender la spécification.

| Quoi | Où | Ce qu'on y gagne |
|---|---|---|
| Après la suppression, le résultat remplace le titre | `infra/site/suppression.js:130-133` | On voit que c'est fait |
| Attente visible pendant la suppression, échec distinct d'une consigne | `suppression.js:88-116`, `site.css` | La page ne reste plus muette |
| Logo en tête des trois pages, signe en icône d'onglet | les trois pages, `site.css:62-66` | La page qui demande une connexion Google est reconnue |
| Titre à 32 px, date en petit, 48 px avant chaque section (spec §1.2) | `site.css:62-82` | On se repère dans un texte long |
| Un seul bouton plein à la fois sur l'accueil | `EcranDAccueil.cs:46` et `:51` | On ne crée plus une partie par erreur |
| Bouton éteint : un contour, sans fond (spec §1.9) | `Boutons.uss:85-87` | Il ne domine plus le champ |
| Bord de champ plus foncé, 5,4 pour 1 (spec §1.9) | `Champs.uss:33-35` | On voit où écrire |
| Retirer le bloc de marque quand le clavier s'ouvre | `EcranDAccueil.cs:134-138` | Plus de logo coupé en deux |
| Réserver la place du message d'échec | `ActionEtMessage.cs:29-37` | Le bouton ne bouge plus sous le doigt |
| Répartir la place en plus entre les groupes | `Accueil.uss:20-22` | L'écran n'est plus coupé en deux |
| Feuille à la hauteur de son contenu, 55 % au plus (spec §2.5) | `Feuille.uss:25` | Plus de trou sous les pastilles |
| Même marge en bas qu'à gauche pour la plaque Mapbox | `Attribution.uss:10-15` | Elle ne glisse plus hors de l'écran |
| En sombre, contrôles plus clairs que le sol de la carte | `Attribution.uss:24-26`, #213 | Le bouton redevient visible |
| Encart de fin de partie en 16 dp (spec §5.1) | `Accueil.uss:55-58` | Une décision sans retour se lit |

La liste complète, avec les petites finitions, est au §5 de [causes-racines.md](refutation/causes-racines.md).

## À garder dans tous les cas

Les dix couleurs franches et le territoire lu comme une masse, la caméra inclinée et le bâti en volume, le ton des textes, la marge de 16 dp tenue partout, le champ de saisie et ses états, l'absence de dégradé et d'emoji.

## Les six directions

Notes du jury sur 10. **Elles datent d'avant la correction** : chaque auteur a ensuite repris sa direction une fois, et le jury ne l'a pas renotée. Les défauts cités plus bas sont ceux qui restent. Le coût est en blocs, estimé par le jury, en plus de ce que comptent déjà les issues ouvertes.

| Direction | Unity et coût | Dehors | Élégance | Moyenne | Coût app | Coût site |
|---|---|---|---|---|---|---|
| **a. Relevé, la carte dépliée** | 7,5 | 8,4 | 7,6 | **7,8** | 4,5 | 0,5 |
| **b. Emprise** | 8,3 | 6,6 | 7,2 | **7,4** | 4 | 0,5 |
| **e. Balisage** | 6 | 7,9 | 5,5 | **6,5** | 5 | 0,8 |
| **c. Plateau** | 5,3 | 8,2 | 5,8 | **6,4** | 7 | 0,8 |
| **f. Tirage** | 4,1 | 6,8 | 8 | **6,3** | 5,5 | 0,6 |
| **d. Maquette** | 4,8 | 5,7 | 6,8 | **5,8** | 6,5 | 1 |

### a. Relevé, la carte dépliée

Les courbes de niveau du signe deviennent un paysage vert plein écran, et chaque territoire est bordé comme un rivage de carte ancienne. Tu reconnais ton app, enfin finie.

- **Pour** : la meilleure dehors, aucune police à ajouter, des pages web de la même famille que l'app.
- **Contre** : c'est la moins surprenante. Les courbes de niveau se voient ailleurs, et Roboto reste Roboto. Le cadre de l'écran Jeu cache environ 8 % de carte en plus.

### b. Emprise

Une masse de tuiles géantes entre par un bord de chaque écran, verte avant la partie, à ta couleur ensuite.

- **Pour** : la plus sûre à réaliser, une silhouette en dents reconnaissable en vignette.
- **Contre** : angles durs, boutons noirs, deux bandes sombres sur la carte. C'est loin de « calme » et « chaleureux ». Il faut une police de plus, Manrope.

### c. Plateau

Un jeu de société posé sur la ville : pavage, coins coupés, bouton « Partie » en tuile à moitié sortie du bord.

- **Pour** : le système de formes le plus complet, et la meilleure carte de nuit.
- **Contre** : presque chaque composant est à réécrire. C'est la plus froide, et un pavage d'hexagones est l'idée la plus attendue pour ce jeu.

### d. Maquette

Ton quartier en carton : des couches découpées, soulignées d'un trait d'un seul côté.

- **Pour** : la plus douce. Son aperçu de couleur, une mini-ville de sept tuiles, est l'objet le plus charmant de l'audit.
- **Contre** : le caractère le plus discret des six, pour un des coûts les plus hauts. Elle ajoute un décor à la connexion, la mini-ville sans couleur.

### e. Balisage

La marque de peinture à deux barres des sentiers sert de signe partout, et des panneaux à pointe bordent la carte.

- **Pour** : l'idée la plus liée à la marche. Le double trait blanc de ton territoire se reconnaît sans se rappeler sa couleur.
- **Contre** : la plus voyante. Les bouts de pinceau rappellent des bandeaux déjà vus ailleurs.

### f. Tirage

Une affiche imprimée en trois encres. Un seul sujet par écran, trop grand et coupé par les bords.

- **Pour** : la plus élégante et la plus mémorable selon le jury, avec la plus belle liste de joueurs.
- **Contre** : la moins sûre à réaliser. Ses points d'imprimerie peuvent scintiller en mouvement, et le noir domine en partie.

## Ce que je prendrais aux autres pour « a »

1. **De f, l'hexagone dont la taille dit le territoire**, dans la liste des joueurs. C'est l'écran le moins changé de « a ».
2. **De d, la mini-ville en relief** comme aperçu de la couleur, si tu la préfères au morceau de carte.
3. **De e, les hachures** sur une tuile en délai de reprise. « a » n'a pas dessiné cet état, et #231 en aura besoin.
4. **De c, l'en-tête de l'accueil qui prend la couleur** que tu touches au moment du choix.

## Ce qui n'a pas pu être vérifié

- **Rien n'a tourné dans Unity.** Les directions sont des pages web. Les coûts sont des estimations, à un quart près au mieux.
- **Aucun essai dehors.** Le soleil et la marche ont été simulés sur les images.
- **Un seul lieu et un seul zoom pour la carte** : la place de la République. Banlieue, campagne et vue de loin restent à regarder.
- **Les dix couleurs** n'ont été vues que par quatre joueurs sur la carte, et le joueur est toujours bleu.
- **Les états rares** ne sont pas redessinés : clavier ouvert, attente, erreur, hors ligne.
- **La bande rose** au-dessus du clavier n'a été vue que sur ton téléphone, et sa cause reste à trouver.
- **Les captures du site** sont en Segoe UI, la police de Windows : le site n'embarque pas Roboto.

Le jury n'a pas revu les directions après leur correction. Chaque auteur dit dans ses notes ce qu'il a fait, ce qu'il a refusé et ce qui reste (« Après le jury »).

## Le détail par direction

Ces tableaux viennent des notes de chaque auteur.

### Direction a : Relevé, la carte dépliée

Notes complètes : [directions/a/notes.md](directions/a/notes.md).

**Règles transgressées**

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

**Paragraphes à amender**

- `03-identite-visuelle.md` §0.1, §1, §1.3 (graisse), §1.4 (ajouter les teintes mélangées), §1.6.
- `02-specification-ux.md` §0 (où va la place en plus), §1.2, §1.3 (rayons ; rayer les ombres), §1.8, §1.9, §2.1,
  §2.5, §3.2, §3.3, §3.4.1, §4, §4.1, §5, §5.1, §5.3, §7.0, §7.1, §7.2, §7.4, §8.
- `01-cadrage.md` §7.2 : les routes par-dessus les tuiles.
- ADR `client-07` : l'image du relief et ses deux teintes dans les feuilles USS.

**Issues touchées**

- **#215** (couche des tuiles) : la plus touchée, à trancher avant de la coder.
- **#214** (écran Jeu, header, marqueur) et **#213** (Recentrer) : cadre, onglets, pion, bouton.
- **#230** (score vivant, onglet Joueurs), **#194** (feuille Partie), **#191** et **#193** (Paramètres, départ).
- **#192** (tableau des scores) hériterait des mêmes lignes ; non dessiné.
- Les écrans Connexion, Pseudo, Accueil et Couleur sont déjà livrés : une issue neuve, à proposer.

### Direction b : Emprise

Notes complètes : [directions/b/notes.md](directions/b/notes.md).

**Règles transgressées**

| Règle | Document et § | Ce qu'on gagne | Ce qu'on perd | Variante si la lisibilité y perd |
|---|---|---|---|---|
| « Aucune surface pleine autre que la carte, aucun bloc de couleur » ; « aucune surface colorée large » | `03-identite-visuelle.md` §1 et §0.1 | La fadeur disparaît (expérience de la réfutation). L'app dit « territoire » dès la première seconde. | Le calme du papier. La Connexion n'est plus « apaisée » (réponse 5.1), elle est affirmée. | Garder la masse sur Connexion, Pseudo et Accueil seulement, et laisser les feuilles sur papier. |
| « La couleur appartient exclusivement aux joueurs » : rien dans l'interface ne prend une couleur de joueur | `03-identite-visuelle.md` §1 ; `02-specification-ux.md` §1.5 | « C'est à moi » se lit sur l'en-tête d'une feuille, sur les trois tuiles de l'aperçu, sur le bord du bandeau et sur l'hexagone du score. | Dix apps un peu différentes : un en-tête cyan ou vert pomme est très clair, un magenta très vif. Sur six couleurs le texte de l'en-tête passe à l'encre (§8). Le bord prune, brique ou émeraude ressort peu sur l'encre du bandeau (2,3 à 3,0). | En-tête des feuilles à l'encre lui aussi, avec seulement la lisière à la couleur du joueur. |
| Le relief dessiné est « limité à cet écran » (le Pseudo) | `02-specification-ux.md` §1.8 ; `journal-decisions-ux.md` §18.19 | Un décor commun à tous les écrans sans carte et au site. | Le Pseudo n'a plus rien de particulier. | Aucune. |
| Police Roboto, « définitive » ; « la typographie doit se taire » ; graisse 600 au plus | `02-specification-ux.md` §1.2 ; `03-identite-visuelle.md` §1.3 | Des titres qui tiennent sur un aplat et se lisent de loin. | Une police de plus dans l'APK ; le duel 1 du questionnaire (« police système ») est retourné. | Tout en Roboto, titres en Bold 700 : l'idée tient, avec moins de caractère. |
| Échelle de 12 à 32 dp | `02-specification-ux.md` §1.2 | Trois rangs francs ; un titre géant de 83 à 106 dp sur la Connexion et sur le Pseudo, qui prend la place vide de la masse. | Un titre plus fort que le pseudo qu'on saisit (32 dp). Une police de titre à préparer à part (§6). | Titre à 44 dp, comme avant la correction : le vert vide revient au-dessus. |
| Tous les textes doublent à 200 % | `CONTRAT.md`, « Le fichier rendu » | Le titre géant reste entier à l'écran. | Il ne grandit presque pas (83 dp, puis 90 : il est plafonné à 25 % de la largeur). Tous les autres textes doublent. | Titre à 44 dp, qui double. |
| Rayons de 8, 16, 28 dp et cercles | `02-specification-ux.md` §1.3 | Angles nets (duel 2), une famille de formes : rectangle et hexagone. | La douceur ; l'air d'Android. | Rayon de 2 dp sur les boutons. |
| Trois hauteurs d'ombre | `02-specification-ux.md` §1.3, §2.5, §2.6 | Tout à plat (duel 10). Ce qui flotte se détache par un fond plein et un contour de 2 dp. | Rien : l'app n'en rendait aucune. | Aucune. |
| Voile : encre à 40 % (noir à 55 % en sombre) | `02-specification-ux.md` §1.5 | Sous une feuille de partie : encre à 72 % (noir à 66 %) et carte en gris, la feuille porte seule la couleur. Sous la feuille de la couleur : vert à 90 %, l'Accueil devient la masse. | On ne lit plus l'écran du dessous ; on n'y voit plus à qui est un territoire. | Carte en gris, voile de la spec. |
| Bouton d'action sur fond `accent` (vert) ; bouton éteint sur fond `outline` | `02-specification-ux.md` §1.9 | Le vert devient la masse ; le bouton à l'encre se voit sur tout. Le bouton éteint ne pèse plus. | Le vert ne dit plus « action ». Des boutons noirs : moins de chaleur. | Bouton vert sur papier, papier sur la masse. |
| Feuille : coins de 28 dp, poignée, hauteur fixe de 55 % | `02-specification-ux.md` §2.5 | La feuille a la hauteur de son contenu : plus de vide sous les pastilles. Son haut est une lisière. | La poignée, signe connu qu'on peut tirer la feuille vers le bas. Les dents laissent voir la carte entre elles : **la zone de toucher de la feuille est un rectangle droit, qui commence à la pointe des dents** ; les creux en font partie. | Remettre une poignée de 32 × 4 dp sur la bande. |
| Paramètres : une modale, boîte au centre | `02-specification-ux.md` §8, §2.6 | Une seule famille de panneaux. | L'écart entre « feuille de partie » et « réglages du compte ». | Garder la boîte au centre, avec la même bande en tête. |
| « Le header n'est pas une barre : ce sont deux puces flottantes » | `02-specification-ux.md` §7.1 | Le score et le temps se lisent à bout de bras, papier sur encre (16,5), pour les dix couleurs. La barre d'état est peinte par l'app (cause 5). | 68 dp de carte en haut, plus 42 dp de dents. Un bandeau sombre en mode clair. | Bandeau sans dents, de 68 dp : c'est déjà son dessin à 200 %. |
| Bouton « Partie » : une icône seule ; « Recentrer » : rond | `02-specification-ux.md` §7.2 | Le geste principal a un nom et une taille. « Recentrer » garde ses 56 dp, en carré. | 110 dp de large au lieu de 56. À 200 %, les deux boutons passent au-dessus de la nouvelle. | Icône seule au-delà de 130 % de taille de police. |
| Attribution Mapbox : une plaque flottante | `02-specification-ux.md` §7.0 | Une bande assise, bord à bord, à l'encre dans les deux modes : le logo blanc s'y voit (il était presque effacé en clair), les mentions tiennent à 9,6 et 6,3. Elle porte aussi la barre de gestes. | 24 dp de carte en bas, et une seconde bande sombre en mode clair. | La plaque d'aujourd'hui, en fond encre. |
| Fond de carte : valeurs du §3.2 ; routes « au-dessus des hexagones », gris neutre | `02-specification-ux.md` §3.2 ; `01-cadrage.md` §7.2 | Un territoire reste d'un seul tenant ; l'eau se voit. | La rue blanche qui aidait à se repérer dans un territoire : elle n'est plus qu'un ton plus clair (contraste de 1,15 à 1,58 avec les toits en clair, de 1,33 à 1,67 en sombre, selon la couleur). | Rue à 40 % de papier au lieu de 20 %. |
| « Toits coupés à la frontière de la tuile » : un toit prend la couleur de la tuile qu'il couvre | `02-specification-ux.md` §3.2 et §15.1 | Des limites droites, d'un seul trait, par-dessus les immeubles : on voit où finit un territoire. | L'exactitude au toit près : au bord d'un territoire, la couleur d'un toit glisse d'environ 7 m quand la caméra tourne. Le résultat de l'essai du §15.1 est à refaire. | Toits à la couleur de leur tuile, et la bande de limite seule tracée par-dessus : des bouts de toit débordent de la ligne. |
| Contour de 1 dp à 25 %, commun à tous ; pas de trait entre deux tuiles d'un même joueur ; aucune tuile libre dessinée | `02-specification-ux.md` §3.3 | Limites lisibles sur les dix couleurs ; tuiles qu'on compte ; tuile à prendre visible, d'un seul contour. | Plus de traits : la carte est moins calme. En vue lointaine, tout doit s'estomper (non dessiné). | Joints éteints sous le zoom 14. |
| Les territoires ne se distinguent que par la couleur | `02-specification-ux.md` §3.3 | Le mien a un signe de plus, sans affaiblir les autres. | Un filet clair de 2 dp de plus. | Bande plus large seule, sans filet. |
| Pastilles de couleur : des disques de 56 dp, grille 5 × 2 | `02-specification-ux.md` §5.3 | Hexagones de 49 × 56 dp, en nid d'abeille. | 7 dp de largeur de cible ; la grille n'est plus alignée en colonnes. | Hexagones de 56 dp de large, sur trois rangs. |
| Marqueur : capsule coupée en deux couleurs | `02-specification-ux.md` §3.4.1 ; `03-identite-visuelle.md` §1.6 | Lisible sur sa propre couleur (son bas avait un contraste de 1,00), et plus grand : 40 × 66 dp. | Le « tic-tac » à deux couleurs ; un peu plus de carte cachée au centre. | Aucune. |
| Icônes : le jeu Phosphor, « pas de jeu d'icônes secondaire » | `02-specification-ux.md` §1.8 | Six icônes redessinées à angles vifs ; « Recentrer » et l'engrenage partent de l'hexagone. | Six dessins à tenir à la main. | Garder Phosphor. |
| Site : une colonne étroite, sans image | `infra/site/site.css` | Le site a un visage, le même que l'app. | Sur bureau, la colonne de gauche prend 35 % de la largeur. | Bandeau en tête sur bureau aussi. |

Ce que la direction **suit** du questionnaire : coins nets (duel 2), aplats (3), dense (4), chiffres
discrets (5), une seule couleur vive (7), bas de casse (9), tout à plat (10), animations perceptibles
(12), bord à bord (14). Ce qu'elle **bouscule**, en le sachant : police système (1), contraste doux
(17), l'organique (16 : ici tout est géométrique, parce que le jeu l'est), et le tempérament
« discret » et « calme » (§4 du questionnaire).

**Paragraphes à amender**

- `03-identite-visuelle.md` : §0.1 et §1 (surfaces pleines, couleur réservée aux joueurs), §1.3
  (police), §1.4 (jetons : les rôles « masse », « sur la masse », « libre », « bandeau »), §1.6
  (marqueur).
- `02-specification-ux.md` : §1.2 (police et échelle), §1.3 (rayons, ombres rayées), §1.5 (rôles de
  couleur, voile), §1.8 (dessin de marque, icônes), §1.9 (boutons, champ), §2.5 (feuille, zone de
  toucher), §3.2 (fond de carte, toits), §3.3 (limites, joints, tuile à prendre, signe du mien),
  §3.4.1 (marqueur), §4 et §4.1 (Connexion, Pseudo), §5 à §5.3 (Accueil, couleur), §7.0 à §7.2
  (bandeau, commandes, attribution), §7.4 (feuille Partie), §8 (Paramètres), §15.1 (essai des toits).
- `01-cadrage.md` §7.2 : les rues prennent la couleur du territoire.
- Une règle qui manque partout : **ce que fait chaque écran de la place en plus**, jusqu'à 461 × 1024.

**Issues touchées**

- **#215** (couche des tuiles, toits à la couleur, capture animée) : la plus touchée. Couleur lue au
  sol le long du regard, rues teintées, bande de limite, joints, tuile à prendre, signe du mien. À
  décider avant de coder : c'est une autre règle que celle de l'essai.
- **#214** (écran Jeu : header et marqueur) : le bandeau à l'encre à la place des deux puces ; le pion
  de 40 × 66 dp.
- **#213** (caméra et bouton « Recentrer ») : forme et contour du bouton.
- **#230** (score vivant et onglet Joueurs) : la place de la pastille « ↑ +100 », le classement.
- **#194** (feuille « Partie », onglets Inviter et Joueurs) : l'en-tête, le code en grand, la carte
  en gris.
- **#191** (modale Paramètres) : une feuille au lieu d'une boîte au centre.
- **#193** (départ définitif depuis les Paramètres) : le bouton « Quitter la partie ».
- **#192** (tableau des scores) : non dessiné ici ; il reprendrait le classement.
- **#229**, **#231** : non touchées par le dessin ; leurs bandeaux d'explication et le délai de
  reprise d'une tuile restent à dessiner.

### Direction c : Plateau

Notes complètes : [directions/c/notes.md](directions/c/notes.md).

**Règles transgressées**

| Règle | Où | Ce qu'on gagne | Ce qu'on perd | Variante |
|---|---|---|---|---|
| « Aucune surface pleine autre que la carte, aucun bloc de couleur » | identité §1, §0.1 | La fadeur disparaît : une masse verte par écran | Le côté « papier », l'extrême discrétion | Réduire le groupe à la fleur de sept tuiles |
| Le dessin de marque limité à l'écran Pseudo | spec §1.8 et §4.1 | Une famille d'écrans | La rareté de ce dessin | — |
| Rayons 8, 16, 28 et cercles ; ombres | spec §1.3 | Des formes à nous, tirées de l'hexagone ; tout est à plat | La familiarité d'Android ; un peu de douceur | — |
| Échelle des tailles, graisse 600 au plus | spec §1.2, identité §1.3 | Titres à 26 et 21 dp en 700 ; score à 22, 28 dès 411 dp de large | L'échelle est à réécrire ; le score perd ses 32 dp | Garder l'échelle, monter les titres à 700 |
| La marque centrée, signe au-dessus du nom | spec §4 et §5 | Un point d'entrée, moins de vide | La même composition exacte sur trois écrans | — |
| Champ au contour pâle de 1 dp ; bouton éteint en fond plein ; second bouton au contour | spec §1.9 | On voit où écrire et quoi faire ; moins de cadres | Au focus, le contour ne peut plus s'épaissir : il passe en vert | Contour de 1,5 dp au repos |
| « Un seul champ, pas six cases » ; code en chasse fixe | spec §1.7, §5.2, §7.4 | On compte six places d'un coup d'œil ; même forme que le code reçu | Un dessin de plus | **Accessibilité** : c'est toujours un seul vrai champ, invisible, sous le dessin ; TalkBack n'annonce qu'un champ, coller un code marche |
| Pastilles à 8 dp d'écart, aperçu de 96 dp | spec §1.4, §5.3 | Dix tuiles qui se voient ; on voit le vrai résultat | 4 dp d'écart ; une image à teinter | Pastilles de 52 dp, écart de 8 |
| Feuille limitée à 55 % de l'écran, avec poignée | spec §2.5 | Pas de trou, tout tient sans défiler | Moins d'écran visible derrière | Rajouter la poignée |
| Deux puces flottantes | spec §7.1 | Plus aucune boîte sur la carte ; le score se lit dehors | La carte a 644 dp de haut : à peine sous la fourchette que la spec donnait avec un bandeau (648 à 696) | — |
| Bouton « Partie » rond de 56 dp, icône seule | spec §1.4 et §7.4 | Le geste principal est grand, nommé et sous le pouce | 90 × 104 dp, dont 66 de haut pris sur la carte | — |
| « Recentrer » au-dessus de « Partie », visible seulement au besoin | spec §7.2 | Il sort du même bord, à côté du pouce | Au repos, il dépasse pour rien | Le faire monter du bord au besoin, redescendre ensuite |
| Pastille de variation posée sur le score | spec §7.1 | Elle ne cache plus un chiffre | Elle couvre 30 dp de carte pendant 3 s | — |
| Routes opaques par-dessus les tuiles | cadrage §7.2, spec §3.2 | Le territoire tient en un seul morceau | La rue se voit un peu moins chez un joueur | Remonter la rue à 50 % de clair |
| Un trait de 1 dp à 25 %, rien entre deux tuiles d'un joueur, tuiles libres invisibles | spec §3.3 | On voit les hexagones, et la tuile à prendre | Une carte plus chargée ; à alléger en vue lointaine | Une seule couronne |
| Capsule bicolore qui flotte, sur une ombre | identité §1.6, spec §3.4.1 | Elle se voit sur sa propre tuile et dit « jeu » | Le flottement ; les arrondis | La capsule lisse, crème, sur le même socle |
| Icônes de la bibliothèque Phosphor | spec §1.8 | Des icônes à angles, de la même famille | Huit icônes à dessiner et à tenir à jour | Garder Phosphor, en trait fin |

**Goûts bousculés**, à savoir avant de choisir : l'organique (duel 16), « discret 1 » et « sérieux 2 ». La police système (duel 1), elle, est désormais respectée. **Goûts rendus** : aplats, coins nets, dense, bord à bord, texture, animation perceptible, un clin d'œil, tout à plat dans l'interface (seul le pion a trois tons par face).

**Paragraphes à amender**

- **Identité** : §0.1, §1 (la phrase de principe), §1.3 (graisses et tailles), §1.6, §1.8.
- **Spec UX** : §0 (écran de référence : dire où va la place en plus), §1.2, §1.3, §1.4, §1.7, §1.8, §1.9, §2.2, §2.4 (le bandeau : il se glisserait sous la bande du haut), §2.5, §3.2, §3.3, §3.4, §3.4.1, §4, §4.1, §5 à §5.3, §7.0, §7.1, §7.2, §7.2.1, §7.4, §8.
- **Cadrage** : §7.2.
- **Projet** : rien pour les polices, Roboto Bold est déjà dans le client.

**Issues touchées**

- **#215** (couche des tuiles) : la première à revoir, avant d'écrire le shader.
- **#214** (en-tête et marqueur) : bandes du cadre, pion.
- **#213** (« Recentrer ») : sa place, et son état au repos.
- **#194** (feuille Partie) et **#191** (Paramètres) : onglets, chaîne de tuiles, code en tuiles.
- **#230** (score vivant, vraies tuiles) : la languette « +100 ». **#229** (carte masquée, position réelle) et **#231** (explications de la capture) : place des bandeaux dans le cadre.
- **#192** (tableau des scores), **#193** (départ définitif) : mêmes pièces, non dessinées ici.

### Direction d : Maquette

Notes complètes : [directions/d/notes.md](directions/d/notes.md).

**Règles transgressées**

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

**Paragraphes à amender**

- `03-identite-visuelle.md` : §0.1 et §1 (la phrase « aucun bloc de couleur »), §1.3 (typographie), §1.4 (jetons), §1.5
  (logo clair sur vert, usage hors app), §1.6 (marqueur).
- `02-specification-ux.md` : §0 (règle pour un écran plus grand que 360 × 800), §1.2, §1.3, §1.5, §1.6 (durées des
  couches), §1.8, §1.9, §2.5, §3.2, §3.3, §3.4.1, §4, §4.1, §5 à §5.3, §7.1, §7.2, §7.2.1, §7.4, §8.
- `01-cadrage.md` §7.2 (la rue ne passe plus en blanc opaque par-dessus un territoire).
- `journal-decisions-ux.md` §18.12 (la transition du logo, enfin dessinée) et §18.19.

Rien n'a été modifié : c'est au mainteneur de décider, par la voie prévue.

**Issues touchées**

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

### Direction e : Balisage

Notes complètes : [directions/e/notes.md](directions/e/notes.md).

**Règles transgressées**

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

**Paragraphes à amender**

- `03-identite-visuelle.md` : §0.1, §1, §1.3, §1.6.
- `02-specification-ux.md` : §0 (où va la place en plus), §1.1 à §1.4, §1.6, §1.7, §1.8, §1.9, §2.5, §2.6, §3.2, §3.3, §3.4.1, §4, §4.1,
  §5, §5.1, §5.3, §7.0, §7.1, §7.2, §7.2.1, §7.4, §8.
- `01-cadrage.md` : §7.2 (la rue dans un territoire).
- ADR `client-07`, « Jetons d'interface » : la peinture, les bords, les verts des secondes barres.

**Issues touchées**

- **#215** (tuiles, toits, capture) : la plus touchée. À figer après le choix de la direction.
- **#214** (score, temps, pion) et **#213** (Recentrer) : panneaux, étiquettes et pion.
- **#230** (score vivant, onglet Joueurs) : « +100 » sous le score, marques du classement.
- **#231** (délai de reprise) : les hachures de la planche.
- **#194** (feuille Partie) : onglets, code, classement.
- **#191** et **#193** (Paramètres, départ) : bandes, signes, place de « Quitter ».
- **#192** (tableau des scores) : devra reprendre les marques du classement.
- **#229** (permissions, carte masquée) : son écran sans carte prend la bande verte.

### Direction f : Tirage

Notes complètes : [directions/f/notes.md](directions/f/notes.md).

**Règles transgressées**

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

**Paragraphes à amender**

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
