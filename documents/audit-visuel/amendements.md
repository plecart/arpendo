# Amendements proposés — le dessin « g » entre dans les documents

28 décembre 2026. **Acceptés par le mainteneur le même jour**, avec les quatre propositions qui les accompagnaient :
la part d'éclaircissement des rues se choisit à l'essai ; les couleurs du fond sont corrigées ; « Signaler un joueur »,
la phrase d'acceptation et la version restent ; « Lève la tête » s'affiche une fois par compte.
**Avant** cite la ligne exacte. **Après** donne la règle qui la remplace ; le texte complet se lira dans la PR.
★ = passage que `relecture-finale.md` ne listait pas.

## 1. Cadrage (rang 1)

### C §1 — Identité du projet ★
- Avant : « typographie Roboto (embarquée, SIL OFL 1.1) »
- Après : typographie **Lato** (embarquée, SIL OFL 1.1) ; Roboto reste pour le nom « Arpendo » et le code de partie (Roboto Mono).

### C §5.1 — Pseudo
- Avant : « **Écran de confirmation explicite** (« ce pseudo sera définitif »). Sans lui, une faute de frappe »
- Après : le mot **« Définitif »** est affiché sous le pseudo pendant la saisie, sans étape de confirmation. Une faute de frappe ne se corrige que par la suppression du compte : c'est accepté.

### C §7.2 — Rendu de la carte
- Avant : « **Les hexagones sont insérés comme un calque SOUS les couches de routes et de chemins** »
- Après : **dans un territoire, le sol et la rue prennent la même teinte, tirée de la couleur du joueur** — éclaircie le jour, assombrie la nuit ; le toit garde la couleur exacte. L'appartenance se lit au sol : le bord d'une tuile reste droit sous les immeubles et les rues. Hors territoire, la rue garde la couleur du fond.
- Avant : « Les routes passent par-dessus à 100 % »
- Après : retiré, avec la phrase voisine sur le contraste « contre les routes ». La règle « aucune couleur du fond à moins de ΔE 15 d'une couleur joueur » reste (question 2).

### C §7.5 — Liste des participants ★
- Avant : « **Fraîcheur affichée obligatoirement** : « dernière capture il y a 2 h ». »
- Après : fraîcheur affichée obligatoirement, « il y a 2 h », sous le nom du joueur.

### C §11.1 — Où vit le flux d'activité
- Avant : « il vit **en permanence en bas à gauche de la carte**, sous la forme d'une pile »
- Après : chaque nouvelle **flotte en bas à gauche de la carte, à plusieurs, puis s'efface après 8 s** ; la liste entière est le **troisième onglet, « Activité »**, de la feuille « Partie ». Le motif « ne pas devoir aller chercher sous deux tapes » tient : la nouvelle vient d'elle-même.

### C §13.1 — Budget du marqueur ★
- Avant : « Coque inversée intégrée, liseré unique, aucune ombre portée. »
- Après : coque inversée intégrée, **deux liserés — sombre, puis crème autour** —, aucune ombre portée.

### C §15 — Écrans
- Avant : « choix du pseudo + confirmation « définitif » »
- Après : choix du pseudo, avec la mention « Définitif ».

### C §16 — Zones sensibles, et diffusion des zones
- Avant : « avertissement de sécurité à l'onboarding + clause CGU »
- Après : avertissement court **à la première entrée en partie, après la couleur** (« Lève la tête · Jamais au volant · Jamais dans un lieu privé ») + clause CGU. Vérifié : les CGU en ligne citent déjà propriétés privées, écoles et hôpitaux.
- Avant : « Le lien « Lire les conditions d'utilisation » de la modale de sécurité (spec UX §6) »
- Après : le lien « Conditions d'utilisation » de l'écran « Lève la tête » (spec UX §6).

### C §18, §19, §20
- §18.21 ajouté : le journal de tout ce qui précède.
- §19, point 5 ★ — Avant : « **Une maquette de référence existe** : `documents/maquettes/claude-design-v2/ecran-jeu.html`, » — Après : la référence visuelle est `documents/audit-visuel/`. En cas de divergence, la spécification l'emporte, comme aujourd'hui.
- §20 ★ — Avant : « le §2.1 le centre verticalement, le §4 et le §5 le posent en bande haute » — Après : le cas attente → Connexion disparaît (même composition). L'animation entre écrans reste reportée : le signe fixe n'en demande pas.

## 2. Spec UX (rang 2)

### UX §0 — Comment lire
- Avant : « l'avertissement de sécurité du §6 ne bougent pas »
- Après : la citation suit le nouveau §6.
- Ajout : **« Le moins de texte possible. Un joueur qui marche ne lit pas : une phrase au plus, ou une icône. »** Une icône seule garde un nom pour le lecteur d'écran. Restent en toutes lettres : la loi, Google, les permissions, une perte définitive et les erreurs.
- Avant : « **360 × 800 dp** — la médiane du parc Android, et le cas le plus contraint. »
- Après : 360 × 800 reste le cas le plus contraint ; tout écran se regarde aussi à **411 × 914** et **461 × 1024**. À partir de **410 dp** de large, les nombres et les textes grandissent, pas le vide.

### UX §1.1 et §1.4 — Marges, cibles ★
- Avant : « **Marge d'écran standard** (gauche/droite partout) »
- Après : la marge d'écran devient `space-5`, **20 dp**. `space-4` reste pour l'intérieur des composants et sur la carte.
- Avant : « **FAB principal : 56 dp.** »
- Après : pièces hexagonales — « Partie » 86 × 99 dp, « Recentrer » 54 × 62 dp. **La cible est l'hexagone, pas le rectangle qui l'entoure** : les deux rectangles se recouvrent.
- Avant : « **une action destructive n'est jamais dans la bande basse.** »
- Après : une action destructive est **la dernière de sa liste**, séparée par un filet, et demande une confirmation avec un mot à écrire. « Quitter la partie » est donc visible en bas des Paramètres : c'est la confirmation qui protège, plus la distance.

### UX §1.2 — Typographie
- Avant : « Famille : **Roboto**, embarquée dans l'APK »
- Après : **Lato**, 400 et 700, chiffres de même largeur (vérifié dans le fichier), lettres liées coupées. Roboto 500 pour « Arpendo » et le bouton Google, Roboto Mono 500 pour le code.

| Jeton | < 410 dp | ≥ 410 dp | Graisse | Emploi |
|---|---|---|---|---|
| `type-hero` | ≤ 27 % de la largeur | idem | 700 | « Lève la tête », le pseudo (réduit selon sa longueur) |
| `type-display` | 25 | 30 | 700 | score, titre d'écran, durée |
| `type-number` | 23 | 26 | 700 | nombres d'une liste |
| `type-headline` | 21 | 24 | 700 | titre de bloc |
| `type-body` | 17 | 19 | 400 / 700 | texte, boutons, onglets, lignes |
| `type-news` | 15 | 17 | 400 | nouvelle sur la carte |
| `type-label` | 14 | 16 | 400 | texte secondaire |
| `type-caption` | 12 | 13 | 400 | mention Mapbox |
| `type-mono` · `type-mono-display` | 24 · 30 | 24 · 30 | 500 | code saisi · code partagé |

  La feuille de style de la maquette a des valeurs voisines (17 et 18, 14 et 14,5) : elles sont ramenées à cette échelle, à 1 dp près.
- L'exception « ligne tronquée à l'ellipse » cite désormais l'onglet « Activité ».

### UX §1.3 — Rayons et élévations
- Avant : « | `radius-sm` | 8 | Champ de saisie, bouton, pastille de couleur | »
- Après : **quatre formes, un rôle chacune** — l'**hexagone** (un joueur, une tuile, ce qu'on touche sur la carte), la **pointe à 120°** (l'action, le code), la **courbe du signe** (la séparation), le **coin rentrant** de 18 dp (le bord de la carte). `radius-sm`, `radius-lg` et `radius-full` sortent ; `radius-md` reste au bandeau et à la boîte de confirmation, pas encore redessinés.
- Avant : « **Tout élément flottant au-dessus de la carte porte en plus un contour de 1 dp** dans le »
- Après : tout **bouton** posé sur la carte porte un contour de 2 dp à la couleur du cadre.

### UX §1.5 — Couleurs
- Avant : « | `on-surface-muted` | `#9CA096` | 6,33:1 sur `surface` | » — Après : `#A9AEA3`, 7,45:1.
- Avant : « | `on-accent` | `#FFFFFF` | Texte posé sur `accent` | 12,27:1 sur `accent` | » — Après : `#FDFBF6`, 11,86:1.
- Avant : « | `scrim` | `#1A1D18` à 40 % | Voile derrière une modale | — | » — Après : `#101310` à 50 %, les deux modes.
- Avant : « | `accent-light` | `#E8EFE9` | Fond teinté (sélection, encart) | » — Après : `#E3E8DD` le jour, `#2A3329` la nuit (bouton éteint, 5,10:1).
- Ajouts (jour · nuit) : `frame`, le cadre de la carte et des feuilles `#123D1E` · `#173F21` ; `frame-edge`, son fin bord `—` · `#7FA386` ; `on-frame-muted` `#C3CEC1` · `#A9BBA8` ; `image`, le grand hexagone `#123D1E` · `#25512F` ; `band` `#E2E1D2` · `#202620` ; `stroke`, les champs `#5C6157` · `#9CA096`.
- Avant : « toute surface qui porte du texte au-dessus de la carte est »
- Après : la règle reste, avec **une exception nommée** : les nouvelles, sur `#0C2613` à 62 %, texte crème — 4,59:1 sur la rue la plus claire, le pire cas. Toujours aucun flou.
- Ajout : sur une couleur de joueur, la coche et le texte sont crème, **sauf rouge clair, vert pomme, cyan et lilas, où ils passent à l'encre** (crème : 2,0 à 2,6:1).

### UX §1.6 — Mouvement
- Ajout : `motion-news`, 8 s d'affichage d'une nouvelle, entrée et sortie en `motion-base`.

### UX §1.7 — Code de partie
- Avant : « Saisie en `type-mono`, affichage dans l'onglet Inviter en `type-mono-display`, **majuscules »
- Après : **un seul champ, en pointe, six traits et une icône « coller »** ; affichage en six hexagones. L'alphabet et le filtre ne changent pas.

### UX §1.8 — Icônes ★
- Avant : « Une icône ne remplace jamais un libellé sur une action nommée »
- Après : une icône remplace un libellé **quand un titre nomme déjà l'action** (la flèche sous « Rejoindre une partie » et « Créer ta partie ») ou quand le geste est la convention (copier, coller).
- Avant : « | Bouton d'action « Partie » | `UsersThree` | 7.4 | » — Après : `Ranking`, avec le mot « Partie ».
- Ajouts : horloge, coller, cadenas, volant, maison, flèche, lien vers l'extérieur ; `SignOut` devient celle de « Quitter la partie ». Dessins hors Phosphor : le relief, le signe vu de près et sa trame, le personnage.

### UX §1.9 — Boutons et champ
- Avant : « | **Action** | 56 dp, fond `accent`, libellé `on-accent` | »
- Après : 58 dp (64 à partir de 410), **en pointe**. Champ du code : 60 dp (66), contour de 2 dp. Bouton Google : ses couleurs, angle de 4 dp. Le bouton secondaire, pas dessiné, prend la pointe et un contour de 2 dp.

### UX §2.1 et §11.2 — Démarrage, mise à jour ★
- Avant : « Il est **centré dans la zone utile**, et non en bande haute comme au §4 et au §5 »
- Après : l'attente, l'échec et la mise à jour obligatoire reprennent la composition de la Connexion, relief et nom à la même place, sans ses boutons. Les textes de l'échec et de la mise à jour restent à dessiner.
- Avant : « ### 2.1 Les deux écrans de fond et le routage » — Après : le Menu et le Jeu restent les deux écrans de fond ; **« Choisis ta couleur » et « Lève la tête » deviennent des pages**, sur le parcours Accueil → couleur → avertissement → carte.

### UX §2.2 — Budget de la carte ★
- Avant : « | Puces de header (§7.1) | ≈ **300 × 40 = 12 000 dp²**, en haut | »
- Après : le cadre retire 28 dp en haut, 76 dp sous le score et le temps, 66 dp en bas : à 360 × 800, la carte garde **706 dp de haut au milieu (88 %), 658 dp sur les côtés (82 %)**.

### UX §2.3 — Zone sûre et coins arrondis
- Ajout : **rien d'utile dans le carré du rayon de chaque coin**. Le texte du bas reste à 30 dp au moins du bord, même barre du système masquée. Le rayon se lit sur Android 12 et plus ; en dessous, 48 dp.

### UX §2.5 — Feuille modale
- Avant : « Poignée de 32 × 4 dp centrée en haut »
- Après : pas de poignée : **le bord bas du cadre vert monte**, coins rentrants compris, et c'est lui qu'on glisse.
- Avant ★ : « **Un seul point d'ancrage, à mi-hauteur (55 %), pour toutes les feuilles** »
- Après : la feuille **épouse son contenu, 55 % de l'écran au plus**, puis il défile.
- Après ★ : la feuille « Partie » n'a **pas de voile** (la carte remonte et le personnage reste visible) ; Paramètres en a un. Fermer se fait toujours de trois façons : glisser, toucher la carte, retour.

### UX §2.6 — Boîte de confirmation ★
- Avant : « confirmation du pseudo (§5.1). » — Après : retiré, avec l'écart de `space-3` : il ne reste que des actions destructives.

### UX §3.2 — Fond de carte
- Avant : « La couche hexagones est dessinée **sous les routes**, par l'ordre de rendu »
- Après : comme C §7.2. Couleurs de jour : sol `#EAE5D8`, eau `#CCDCE4`, toit `#E3E0D7`, mur `#D7D2C5`, rue `#FDFBF6`. De nuit : sol `#1B201B`, eau `#142F3D`, toit `#2A302A`, mur `#171B17`, rue `#3C433C`. (Eau, toit et mur de jour, rue de nuit : corrigés pour tenir la règle, question 2.)

### UX §3.3 — Territoires
- Avant : « **Le contour.** Tracé par le shader de la couche, largeur **1 dp**, couleur `on-surface` »
- Après : le bord d'un territoire est **sa couleur, assombrie le jour et éclaircie la nuit** : 3,6 dp pour moi, 3 dp pour les autres, puis un cheveu de 0,7 dp couleur papier (nuit : noir). Entre deux tuiles d'un même joueur, un trait de 0,5 dp presque invisible (10 % le jour, 22 % la nuit).
- Ajout : **la tuile à prendre**, libre et voisine de la mienne : sol pâli et tireté léger à ma couleur.
- Avant ★ : « la largeur du contour de la seule tuile capturée passe de 1 à 3 dp » — Après : le contour s'épaissit puis revient, 400 ms ; de combien se règle sur le téléphone.

### UX §3.4 et §3.4.1 — Personnage
- Avant : « | **Bandeau bas** | **couleur du joueur** | ~45 % | »
- Après : **tout le corps à la couleur du joueur**, un reflet crème, un flanc plus sombre. Le liseré sombre est entouré d'un **contour crème** : c'est lui qui détache le personnage de son propre terrain (sans lui, 1,6:1). Un quart plus grand. Flottement, inclinaison, disque de contact et `socket_top` ne changent pas.
- Avant ★ : « une pastille de 16 dp remplie de sa couleur » — Après : dans les listes, un joueur est un **hexagone** de sa couleur.

### UX §4 — Connexion
- Avant : « | **Signe** — courbes de niveau refermées sur un hexagone | Centré, tiers haut | 96 dp de côté | »
- Après : le relief en grand sur fond vert, le signe à son sommet, « Arpendo » sur toute la largeur, l'accroche, le bouton, « Confidentialité » et « CGU ».
- Avant : « Ce même bloc — signe, nom, accroche — sert » — Après : retiré. **Du pseudo à la couleur, le signe vu de près ne bouge pas d'une page à l'autre.**

### UX §4.1 — Pseudo
- Avant : « | Sous-titre | « Il sera visible par les autres joueurs. » — `type-body`, `on-surface-muted` | » — Après : retiré, ainsi que le compteur et le relief d'aujourd'hui.
- Avant : « > **Titre** — « Ce pseudo sera définitif » » — Après : toute la confirmation est retirée ; « Définitif », avec un cadenas, sous le nom.
- Après : disponible = la coche seule. Les messages d'erreur, d'attente et hors ligne gardent leur texte et prennent la place de « Définitif ».

### UX §5, §5.1, §5.2 — Accueil
- Avant : « | Séparateur **« ou »** | Filet horizontal avec le mot centré | — | » — Après : retiré. « Rejoindre une partie » et « Créer ta partie », deux blocs en bas, chacun avec une flèche.
- Avant : « *« La partie démarre tout de suite et se termine le 14 août à 18 h 42. Tu peux voler une tuile au même joueur toutes les 3 min. »* » — Après : « fin demain, 11 h 42 ». Le verrou de vol s'explique quand il se produit (§7.3).
- Avant ★ : « **Les deux extrémités sont étiquetées** — « 30 min » à gauche, « 1 mois » à droite » — Après : retiré ; la durée choisie est affichée en grand. La poignée est un hexagone.
- Avant : « | Vide | « Saisis le code à 6 caractères. » | » — Après : aucun message.
- Avant ★ : « **Défile hors de l'écran.** » (le bloc de marque, clavier ouvert) — Après : le signe ne bouge pas ; les blocs montent au-dessus du clavier.

### UX §5.3 — Couleur
- Avant : « Grille **5 colonnes × 2 lignes**, pastilles de **56 dp** avec `space-2` d'écart »
- Après : une page ; dix hexagones en quinconce, cinq et cinq, sous un vrai morceau de carte. Prise = **rayée** ; choisie = contour écarté et coche. ★ À 360 dp, la maquette les fait de 46 dp : ils passent à **48**, le minimum tactile, et tiennent.
- Avant : « bouton « Entrer dans la partie » » — Après : **« Suivant »** avant l'avertissement, **« Jouer »** quand il a déjà été vu (question 4).
- Après ★ : si la couleur est prise entre-temps, « Jouer » ramène à la page des couleurs, avec le message actuel.

### UX §6 — Avertissement
- Avant : « Modale d'entrée → choix de la couleur → carte. » — Après : couleur → « Lève la tête » → carte.
- Avant : « > **Titre** — « Joue prudemment » » — Après : « Lève la tête » · « Jamais au volant » · « Jamais dans un lieu privé » · « Jouer » · « Conditions d'utilisation ». Une page, sur le relief.
- Avant : « **Une fois par compte.** » — Après : inchangé. ★ Retour ramène aux couleurs : on ne joue toujours pas sans l'avoir vu.
- §6.1 ★ — Avant : « est la ligne de réassurance en pied de la liste des joueurs (§7.4) » — Après : cette phrase n'est plus dans la liste des joueurs ; l'information reste dans les CGU et la politique, liées depuis cet écran.

### UX §7.0, §7.1, §7.2 — Écran Jeu
- Avant : « **Le header n'est pas une barre : ce sont deux puces flottantes.** » — Après : **un cadre vert aux coins rentrants**, « on regarde la ville par une fenêtre » : score à gauche, temps à droite, mention Mapbox en bas.
- Avant ★ : « **Les unités « hex » et « pts » ne disparaissent pas.** » — Après : l'hexagone à ma couleur remplace « hex » ; « pts » reste. Lu à voix haute : « 124 hexagones, 12 400 points ».
- Avant ★ : « Elle est posée **par-dessus le bloc de score** » — Après : « +100 » s'affiche **au-dessus du personnage**, même traitement pour une perte ; hors de l'écran, sous le score. Le bilan de retour suit la même place.
- Le temps sous 10 min passe en `#F5C77E` sur le cadre (7,5:1) ★. Le repli aux grandes tailles de police garde son principe ; son seuil se remesure avec Lato.
- Avant : « | Bouton « Recentrer » | Bas droite, 96 dp du bas | » — Après : hexagone **en haut à droite de « Partie »**, sans le toucher. Son rôle et ses règles (visible si la carte est libre ou tournée) ne changent pas.
- Avant : « Ils tiennent en `type-caption` sur une plaque `surface` **opaque**, `radius-sm` » — Après : dans le bas du cadre, centrée, hors des coins arrondis, 12 dp au moins. Rien ne la recouvre.

### UX §7.2.1 et §7.2.2 — Nouvelles
- Avant : « | Profondeur | **Une seule ligne** : l'entrée la plus récente | » — Après : **cinq au plus**, la plus récente en bas, 8 s chacune.
- Avant : « La ligne porte sa **plaque** `surface` **opaque**, `radius-sm`, plus le contour de 1 dp du §1.3. » — Après : fond translucide mesuré.
- Avant : « **Tap → la modale « Activité »** » — Après : une nouvelle ne se touche pas ; la modale disparaît, son contenu devient l'onglet. ★ À la réouverture, les nouvelles manquées passent une fois, cinq au plus. Le lecteur d'écran les annonce ; l'onglet les garde.

### UX §7.4 — Feuille « Partie »
- Avant : « **Deux onglets, pas trois.** » — Après : **Joueurs, Inviter, Activité**, et l'icône Paramètres. Mesuré : tout tient à 360 dp (`proposition-activite.png`).
- **Joueurs** — Avant : « *« 5 joueurs · fin dans 2 j 04 h »* » — Après : retiré, avec l'en-tête de colonne et la phrase du bas. Ma ligne : fond teinté **et** personnage sur l'hexagone.
- **Inviter** — Avant : « « Donne ce code à tes amis pour qu'ils rejoignent la partie. » » — Après : le code en six hexagones, une icône « copier » qui devient une coche, « Partager ». Le message partagé ne change pas.
- **Activité** — Avant : « *« Bob quitte la partie. 137 tuiles sont libérées. »* » — Après : « Bob part, 137 tuiles libres », le même texte que sur la carte. Les autres textes et les états sont ceux déjà écrits, sans point final.

### UX §8 — Paramètres
- Avant : « | 3 | Informations | Version de l'app · « Politique de confidentialité » · « Conditions d'utilisation » · **« Supprimer mon compte depuis le web »** | » — Après : « Confidentialité », « Conditions d'utilisation », « Supprimer mon compte », chacun avec la flèche « vers l'extérieur » ; ni titre de section ni « Ton pseudo est définitif. ». Restent dus : « Signaler un joueur » et la version (question 3).
- Au Menu, « Se déconnecter » et « Supprimer mon compte » gardent leur place et leurs règles : pas encore dessinés.

### UX §7.5, §9, §12.2, §13, §14, §15.2 ★
- Tables de synthèse mises d'accord : « puces » → cadre, « pile » → nouvelles, « modale Activité » → onglet, « feuille » → page pour la couleur.
- §9 : le tableau des scores reprend les lignes de l'onglet « Joueurs ».
- §15.2, à vérifier sur le téléphone : la carte repeinte, le cadre, la trame du signe, l'arrondi des coins.

## 3. Identité (rang 3)

- **§1** — Avant : « Aucune surface pleine autre que la carte, aucun bloc de couleur, » — Après : le vert forêt peut couvrir une page (Connexion, « Lève la tête ») ou encadrer la carte ; il reste la seule couleur de l'interface.
- **§1.3** — Avant : « **Roboto**, embarquée dans l'APK (SIL OFL 1.1). Assumée, sans réserve. » — Après : Lato, comme UX §1.2.
- **§1.4** : le miroir de UX §1.5.
- **§1.5** ★ — Avant : « le bloc de marque suit la spec UX §4 — signe de 96 dp au-dessus du nom. » — Après : le relief en grand ; ailleurs, le signe vu de très près. Le logo et l'icône d'app ne changent pas.
- **§1.6** : le miroir de UX §3.4.1, dessin compris.
- **§1.7** : la règle « le moins de texte possible ».
- **§1.10 ajouté** : les pages d'`arpendo.fr` (téléphone et ordinateur), qu'aucun document ne décrit.
- **§4.7 ajouté** : le relevé de ces changements.

## 4. ADR client (rang 4) — aucune décision ne change ★

- `client-07`, « Conséquences » — Avant : « **Polices** : Roboto (SIL OFL 1.1) et Phosphor entrent comme fichiers binaires » — Après : Lato s'y ajoute, avec une ligne « Corrigé le ».
- `client-10`, « Contexte » — Avant : « puisque le contour ne se trace pas entre deux tuiles du même propriétaire » — Après : « puisque le bord ne se trace qu'entre deux propriétaires », même ligne « Corrigé le ». Le calcul retenu fournit tout ce que le nouveau dessin demande.

## 5. Glossaire et réglages de la pipeline

- **Feuille « Partie »** — Avant : « Panneau glissant de l'écran Jeu à **deux onglets** — « Joueurs » et « Inviter » » — Après : trois onglets, « Joueurs », « Inviter » et « Activité ».
- **Pile d'activité** — Avant : « réduite à une ligne : la dernière entrée du flux, lue comme un seul nœud » — Après : cinq nouvelles au plus, effacées après 8 s.
- `CLAUDE.md` ★ — Avant : « empilement Connexion → Accueil → Avertissement → Jeu → Paramètres » — Après : Connexion → Accueil → Couleur → Avertissement → Jeu → Paramètres.
- `.claude/pipeline.config.md` ★ : `documents/audit-visuel/` rejoint les dossiers non normatifs.
- `.claude/agents/unity-ui-specialist.md` ★ : les deux tailles ajoutées à 360 × 800.
- `documents/archive/journal-decisions-ux.md` et une fiche d'archive : le pourquoi, daté.
