# Audit visuel d'Arpendo

27 décembre 2026. Les six directions se comparent écran par écran dans [index.html](index.html).

@@RECOMMANDATION@@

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
