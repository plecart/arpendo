# Arpendo — Spécification UX

> **Ce document ne porte que l'état courant.** Aucune décision abandonnée, aucune option écartée,
> aucun historique de révision : ce qui est écrit ici est ce qu'il faut construire. Le raisonnement
> et les décisions antérieures vivent dans `../archive/journal-decisions-ux.md`, qui n'est pas
> normatif.
>
> **Portée :** MVP. Unity 6.3 LTS, UI Toolkit, SDK Mapbox pour Unity v3.2, Android d'abord, français seul, 10 joueurs
> maximum, 2 écrans de fond + modales.
> **Source normative :** `01-cadrage.md`. Ce document **spécifie l'interface** de décisions déjà
> prises ; il n'en rouvre aucune.
> **Identité visuelle :** `03-identite-visuelle.md`. Ses valeurs sont **intégrées** ici — §1.2
> (typographie), §1.5 (couleurs de chrome), §1.6 (mouvement), §3.4.1 (marqueur 3D), §4 (marque à
> l'écran).

---

## 0. Comment lire ce document

Chaque composant est spécifié selon quatre rubriques, toujours dans cet ordre :

| Rubrique | Contenu |
|---|---|
| **Rôle** | À quoi il sert, et **le § du cadrage qui le justifie** |
| **États** | normal · vide · chargement · erreur · désactivé · hors ligne — les états non applicables sont écrits « sans objet », jamais omis |
| **Ergonomie** | Position à l'écran, **pourquoi cette position**, taille de cible |
| **Textes** | Le français exact |

**Ton.** Les textes suivent le registre arrêté dans `03-identite-visuelle.md` §1.7 : phrases
courtes, verbes au présent, aucun point d'exclamation, aucune interjection, aucun superlatif, aucun
emoji. **La mauvaise nouvelle s'explique** — ce qui se passe, puis ce qu'on peut faire ; **la bonne
nouvelle reste factuelle.** Les textes cités du cadrage — « Ta progression s'arrêtera si ton
téléphone redémarre » (cadrage §9.2), « aucune capture pour l'instant » (cadrage §7.5) — et
l'avertissement de sécurité du §6 ne bougent pas.

**Le moins de texte possible.** Un joueur qui marche ne lit pas : **une phrase au plus, ou une icône**. Ce
qu'une forme, une couleur accompagnée d'un signe ou un titre dit déjà ne s'écrit pas. Restent en toutes
lettres : ce que la loi ou Google imposent, les demandes de permission, une perte définitive et les
erreurs. Ce qui n'est pas écrit reste **dit au lecteur d'écran** : toute icône seule a un nom accessible.

**Convention typographique.** Un texte entre « guillemets français » est **définitif** : il provient
du cadrage mot pour mot, ou il est arrêté ici. Il devient une clé de ressource i18n (§12.6 du
cadrage : aucune chaîne en dur). Un texte en *italique* est un exemple d'affichage dynamique.

**Tolérance de longueur.** Une seule locale est livrée, mais tout conteneur de texte doit absorber
**+30 % de longueur** sans casser sa mise en page. Aucun texte
n'est centré verticalement dans une hauteur fixe ; les boutons grandissent, ils ne tronquent pas.
Cette règle est vérifiable dès le MVP en dupliquant la locale `fr` en `fr-XA` avec des chaînes
allongées.

**Unités.** Toutes les dimensions sont en **dp** (density-independent pixels). Écran de référence
de conception : **360 × 800 dp** — la médiane du parc Android, et le cas le plus contraint. Tout écran se
regarde aussi à **411 × 914** et à **461 × 1024 dp**, la taille du téléphone du mainteneur, coins arrondis
compris (§2.3).

**À partir de 410 dp de large, les textes et les nombres grandissent, pas le vide.** Un seul palier : une
valeur écrite « 58 / 64 » vaut 58 sous 410 dp, 64 au-delà.

**Dessin de référence.** `documents/audit-visuel/`, direction « g » : seize écrans et leurs états (`directions/g/cas.json`), de jour et de nuit. En
cas de divergence, ce document l'emporte. Un état qui n'y est pas dessiné suit les règles écrites ici, et
se montre au mainteneur avec l'écran qui le porte.

---

## 1. Socle — tokens de conception

Architecture à trois couches (`design-system`) : primitive → sémantique → composant. **Toutes les
valeurs ci-dessous sont définitives.** Deux d'entre elles ne relèvent pas du goût et ne se
renégocient pas sans repasser un validateur : la **palette joueur** (§3.1), contrainte par l'accessibilité, et la **couleur d'accent**
(§1.5), contrainte par sa séparation d'avec cette palette.

### 1.1 Espacements

Base **4 dp**. Échelle utilisée, sans valeur intermédiaire :

| Token | dp | Emploi |
|---|---|---|
| `space-1` | 4 | Écart intra-composant (icône ↔ libellé) |
| `space-2` | 8 | **Écart minimal entre deux cibles tactiles** |
| `space-3` | 12 | Rembourrage interne d'une carte |
| `space-4` | 16 | Rembourrage d'un composant, marge du bandeau |
| `space-5` | 20 | **Marge d'écran standard** (gauche/droite de toute page et de toute feuille) |
| `space-6` | 24 | Séparation entre blocs |
| `space-8` | 32 | Séparation entre sections d'une modale ; écart entre l'action d'une boîte de confirmation et « Annuler » (§2.6) |
| `space-12` | 48 | Écart entre la déconnexion et « Supprimer mon compte » (§8) |

### 1.2 Typographie

Famille : **Lato**, 400 et 700, embarquée dans l'APK (SIL OFL 1.1, ADR `client-07`). Deux emplois restent
à une autre police : **Roboto 500** pour le nom « Arpendo » et le bouton Google, **Roboto Mono 500** pour
le code de partie. Couverture française totale — `œ`, `Œ`, `Æ`, guillemets français, capitales
accentuées.

| Token | < 410 dp | ≥ 410 dp | Graisse | Emploi |
|---|---|---|---|---|
| `type-hero` | 27 % de la largeur au plus | idem | 700 | « Lève la tête » (§6), le pseudo en cours de saisie (§4.1), qui rapetisse avec sa longueur |
| `type-display` | 25 / 29 | 30 / 34 | 700 | Score, titre d'écran, durée choisie |
| `type-timer` | 19 / 23 | 23 / 27 | 700 | Temps restant (§7.1) |
| `type-number` | 23 / 26 | 26 / 29 | 700 | Nombre de tuiles dans une liste, pseudo de la modale Paramètres |
| `type-headline` | 21 / 25 | 24 / 29 | 700 | Titre de bloc |
| `type-body` | 17 / 24 | 19 / 27 | 400 ou 700 | Texte courant, bouton, onglet, ligne de liste |
| `type-news` | 15 / 20 | 17 / 23 | 400 | Nouvelle sur la carte (§7.2.1) |
| `type-label` | 14 / 18 | 16 / 20 | 400 | Texte secondaire, fraîcheur, unité |
| `type-caption` | 12 / 16 | 13 / 17 | 400 | Attribution Mapbox |
| `type-mono` | 24 / 30 | 24 / 30 | 500, monospace | **Saisie** du code de partie (§1.7) |
| `type-mono-display` | 30 / 36 | 30 / 36 | 500, monospace | **Affichage** du code dans l'onglet Inviter (§7.4) |

Aucun texte sous 12 dp. Le rendu doit suivre le réglage de taille de police du système jusqu'à
**200 %** sans troncature — c'est la raison de la tolérance +30 % du §0. `type-hero` suit la largeur de
l'écran, pas ce réglage : il est déjà plus grand que tout texte à 200 %. Une seule exception
à la règle de troncature, nommée : une nouvelle sur la carte (§7.2.1), dont le pseudo se tronque pour ne jamais
doubler de hauteur. Son texte entier reste annoncé par le lecteur d'écran et affiché dans l'onglet
« Activité » (§7.4).

**Un repli écrit « à 200 % » se mesure, il ne se choisit pas.** Partout où ce document dit qu'à 200 % un contenu
se replie, descend ou défile, il le fait dès qu'il ne tient plus dans sa place, mesuré sur les textes réels, à
toute taille de police et à toute largeur d'écran, et pas avant. « 200 % » dit où le regarder, pas où il se déclenche.

**Traitement propre à l'identité** — il ne touche pas à l'échelle ci-dessus, qui reste invariante :

- **Deux graisses, pas une de plus** : 400 pour lire, 700 pour ce qui compte — un titre, un nombre, une
  action, un nom.
- **Chiffres tabulaires** (fonctionnalité OpenType `tnum`) sur **le score, le temps restant, les scores de
  liste et le tableau des scores**. Sans eux, un score qui passe de 12 400 à 12 300 fait danser toute la
  ligne — un défaut particulièrement visible sur une valeur qui se met à jour en continu.
- **Lettres liées coupées** : le moteur de texte d'Unity ne les compose pas, et un « fi » lié à un seul
  endroit se remarquerait.
- Le **logotype est composé en Roboto w500**, capitale initiale, interlettrage `+0,02 em` — hors
  échelle : sur l'écran Connexion, il occupe toute la largeur (§4). C'est la
  composition de l'actif `logo-arpendo.svg`, livré avec l'identité (§1.5 de `03-identite-visuelle.md`).

### 1.3 Formes, contours et élévations

**Quatre formes, un rôle chacune.** Aucune ne vient d'ailleurs que du signe ou de la tuile.

| Forme | Rôle | Où |
|---|---|---|
| **Hexagone**, pointe en haut | Un joueur, une tuile, ce qu'on touche sur la carte | « Partie », « Recentrer », couleurs, lignes de liste, poignée du curseur, code partagé |
| **Pointe à 120°** | L'action, et le code | Boutons, champ du code. La pointe avance de 16 / 18 dp |
| **Courbe du signe** | La séparation entre deux zones d'une page | Pseudo, Accueil, couleur (§4) |
| **Coin rentrant**, 18 dp | Le bord de la carte : on la regarde par une fenêtre | Cadre de l'écran Jeu (§7.1), feuille ouverte sur la carte (§2.5) |

| Token | Valeur | Emploi |
|---|---|---|
| `corner-frame` | 18 | Coin rentrant du cadre, onglet choisi |
| `radius-md` | 16 | Bandeau (§2.4), boîte de confirmation (§2.6) |
| `radius-google` | 4 | Bouton Google |
| `elev-0` | 0 | Tout le reste : **ni ombre portée, ni relief d'interface** |
| `elev-1` | 1 dp | Bandeau |
| `elev-6` | 6 dp | Boîte de confirmation |

Une nouvelle sur la carte est une pilule : son rayon est la moitié de sa hauteur (§7.2.1).

Sur la carte, l'élévation ne suffit pas : une ombre portée disparaît sur un fond de couleur
franche. **Tout bouton posé sur la carte porte un contour de 2 dp** à la couleur `frame` (§1.5), sans quoi
un bouton clair devient invisible sur un hexagone clair.

**Une épaisseur dessinée, à deux endroits seulement** : les dix couleurs du choix (§5.3) et les six
hexagones du code (§7.4) ont une tranche plus sombre de 4 dp sous eux. C'est un dessin, pas une ombre.

### 1.4 Cibles tactiles et zones du pouce

Règles dures (`mobile-design`, plateforme Android) :

- **Cible minimale : 48 × 48 dp.** Une seule exception, nommée ci-dessous ; aucune autre, y compris
  pour une icône dessinée en 24 dp — la zone tactile est étendue autour du dessin.
- **La cible d'un bouton hexagonal est l'hexagone, pas le rectangle qui l'entoure** : « Partie » et
  « Recentrer » (§7.2) s'emboîtent, leurs rectangles se recouvrent, leurs hexagones non.
- **Écart minimal entre deux cibles : 8 dp.**
- **L'exception : les trois liens de l'attribution Mapbox (§7.0).** Imposés par Mapbox et rarement
  touchés, ils font **32 dp de haut**, sans écart avec les contrôles posés au-dessus d'eux ; entre
  eux, l'écart de 8 dp tient. Aucun autre élément ne s'en réclame.
- **Boutons de la carte** : « Partie » 86 × 99 dp, « Recentrer » 54 × 62 dp.
- **Marge de bord : 12 dp minimum** — un contrôle collé au bord entre en conflit avec les gestes
  système de retour arrière (balayage depuis le bord, Android 10+).

Découpage vertical de l'écran de référence (360 × 800 dp), pouce d'une main :

| Bande | Hauteur | Accessibilité | Ce qu'on y met |
|---|---|---|---|
| **Haute** | 0 → 200 dp | Difficile, nécessite de rattraper le téléphone | **Information à lire, jamais à toucher**, à deux exceptions près, toutes deux rares et non urgentes. **(1)** L'**icône Paramètres, en haut à droite de l'Accueil** (§5) — la convention Android l'y place. **(2)** Les **actions du bandeau** (§2.4) : il occupe l'emplacement unique z 200 sous le cadre du haut, donc dans cette bande, et sept de ses treize lignes portent un bouton. Elles ne peuvent pas descendre — les séparer de leur message les rendrait illisibles, et déplacer le bandeau rouvrirait le budget vertical du §2.2. La plus critique, « Réglages », est le **seul chemin de sortie** d'une permission refusée (cadrage §9.3, §12.2) : la rendre difficile à atteindre est le prix d'un message qu'on lit avant d'agir. **Hors ces deux cas, la bande haute de l'écran Jeu est inerte** — le cadre du haut ne porte aucune action (§7.1) |
| **Médiane** | 200 → 520 dp | Correcte | Carte, contenu de liste |
| **Basse** | 520 → 800 dp | **Zone du pouce** | Toutes les actions fréquentes : « Partie », Recentrer, le bouton d'une page |

Corollaire appliqué partout : **une action destructive est la dernière de sa liste, séparée par un filet,
et ne s'exécute qu'après une confirmation où l'on écrit un mot** (§2.6). « Quitter la partie » et
« Supprimer mon compte » peuvent donc être visibles sans défiler : c'est la confirmation qui protège, pas
la distance.

### 1.5 Couleurs de chrome — définitives

Valeurs de la direction **« Relevé »**. Le raisonnement et l'intégralité des calculs de séparation
sont dans `03-identite-visuelle.md` ; ce paragraphe n'en porte que le résultat.

**Mode clair** — le défaut.

| Token sémantique | Valeur | Rôle | Contrôle |
|---|---|---|---|
| `surface` | `#FDFBF6` | Fond de modale, de feuille | — |
| `surface-dim` | `#F1EDE2` | Fond d'écran hors carte, fond de la carte masquée | §3.1 rejoué, voir la note |
| `on-surface` | `#1A1D18` | Texte principal | 16,47:1 sur `surface` |
| `on-surface-muted` | `#5C6157` | Texte secondaire, horodatage | 6,15:1 sur `surface` · 5,44:1 sur `surface-dim` |
| `outline` | `#C7C3B5` | Contours, séparateurs | — |
| `scrim` | `#101310` à 50 % | Voile derrière une modale | — |
| `accent` | **`#123D1E`** | Action principale | blanc dessus 12,27:1 · **ΔE 18,3** de la couleur joueur la plus proche |
| `on-accent` | `#FDFBF6` | Texte posé sur `accent` | 11,86:1 sur `accent` |
| `accent-pressed` | `#052D11` | État pressé | ΔE 24,2 |
| `accent-light` | `#E3E8DD` | Bouton éteint | `on-surface-muted` dessus 5,10:1 · ΔE 19,1 |
| `stroke` | `#5C6157` | Contour d'un champ, trait d'une lettre à saisir | 6,15:1 sur `surface` |
| `band` | `#E2E1D2` | Bande de l'œuf du signe (§4) | ΔE 18,0 |
| `image` | `#123D1E` | Hexagone du signe vu de près, tuiles du code | — |
| `trame` | `#123D1E` | Anneau du signe vu de près | décoratif, jamais sur la carte |
| `page` | `#123D1E` | Fond des pages vertes (§4, §6, §12.3) | textes ci-dessous |
| `frame` | `#123D1E` | Cadre de la carte et des feuilles, contour des boutons de la carte | ΔE 18,3 |
| `on-frame` | `#FDFBF6` | Texte et icône sur `frame` | 11,86:1 |
| `on-frame-muted` | `#C3CEC1` | Points, onglet non choisi, horloge | 7,55:1 sur `frame` |
| `danger` | `#B3261E` | Action destructive, erreur bloquante | 6,32:1 sur `surface` — voir la règle ci-dessous |
| `danger-fill` | `#B3261E` | Fond du bouton destructif (§1.9) | voir la règle ci-dessous |
| `on-danger-fill` | `#FDFBF6` | Texte et icône sur `danger-fill` | 6,32:1 |
| `warning` | `#7A4F00` | Avertissement non bloquant | 6,89:1 sur `surface` |

> **Il n'existe volontairement aucun jeton `success`.** Le §16 établit qu'aucune teinte au-dessus de
> L 0,40 n'est à ΔE ≥ 15 des dix couleurs joueur : **tout vert de succès en mode clair serait donc
> un vert sombre**, c'est-à-dire un second vert sombre à côté d'`accent`, que rien ne distinguerait
> de lui. Un jeton de plus, une validation de plus, et deux couleurs confondues.
>
> **Ce qui remplace le jeton, en deux règles :**
>
> 1. **Un état positif est porté par le glyphe et le texte, jamais par une couleur propre.** Là où
>    une couleur est nécessaire — le ✓ « pseudo disponible » du §4.1 — c'est **`accent`**, déjà
>    validé à ΔE 18,3 des dix et à 12,27:1 sur `surface`.
> 2. **La pastille de delta du §7.1 est neutre dans les deux sens** : fond `on-surface`, texte
>    `surface`, direction portée par le signe seul. C'est l'application littérale
>    de la règle du §7.1 — « hausse et baisse ont exactement le même traitement » — que colorer la
>    hausse en vert et la baisse en `warning` contredisait.

**Les trois sévérités du bandeau (§2.4) ne créent aucun jeton non plus.** Elles se lisent à la
**forme du glyphe** (§1.8), la couleur n'étant qu'un renfort pris dans les jetons existants :

| `severite` | Glyphe | Couleur du glyphe | Couleur du texte |
|---|---|---|---|
| `info` | cercle « i » | `on-surface-muted` | `on-surface` |
| `avertissement` | triangle « ! » | `warning` | `on-surface` |
| `bloquant` | octogone « ! » | `danger` | `on-surface` |

Trois silhouettes distinctes — cercle, triangle, octogone — lisibles sans couleur et sans texte.

**Mode sombre** — disponible, **jamais imposé** : il suit le réglage système et rien d'autre.

| Token sémantique | Valeur | Contrôle |
|---|---|---|
| `surface` | `#1A1E1A` | — |
| `surface-dim` | `#101310` | — |
| `on-surface` | `#EDEAE0` | 14,02:1 sur `surface` |
| `on-surface-muted` | `#A9AEA3` | 7,45:1 sur `surface` |
| `outline` | `#3A403A` | — |
| `scrim` | `#101310` à 50 % | le même qu'en clair |
| `accent` | **`#C9F7BE`** | 15,62:1 sur `surface-dim` · **ΔE 19,4** |
| `on-accent` | `#101310` | 15,62:1 sur `accent` |
| `accent-pressed` | `#D2F8C8` | ΔE 20,2 |
| `accent-light` | `#2A3329` | ΔE 20,7 |
| `stroke` | `#9CA096` | 6,33:1 sur `surface` |
| `band` | `#202620` | ΔE 25,5 |
| `image` | `#25512F` | `#EDEAE0` dessus 7,60:1 ; jamais sur la carte (ΔE 11,3 de l'émeraude) |
| `trame` | `#5E8E69` | décoratif, jamais sur la carte |
| `page` | `#0E2B17` | `on-frame` dessus 12,7:1, `on-frame-muted` 7,5:1 |
| `frame` | `#173F21` | ΔE 17,5 |
| `frame-edge` | `#7FA386` | fin bord de 1 dp entre `frame` et la carte, sans lui de même clarté |
| `on-frame` | `#EDEAE0` | 9,86:1 sur `frame` |
| `on-frame-muted` | `#A9BBA8` | 5,86:1 sur `frame` |
| `danger` | `#F2B8B5` | 9,88:1 sur `surface` |
| `danger-fill` | `#B3261E` | la valeur du mode clair : le rouge pâle de `danger` n'alerte pas en fond |
| `on-danger-fill` | `#FDFBF6` | 6,32:1 sur `danger-fill` |
| `warning` | `#F5C77E` | 10,73:1 sur `surface` |

**Comment ces contrastes se mesurent.** Tous les ratios des deux tableaux ci-dessus valent sur un fond
**opaque**. Un texte posé sur une surface translucide au-dessus de la carte se mesure contre **le fond
composité**, au pire de tous : les dix couleurs joueur (§3.1) et les surfaces du fond de carte (§3.2).

**Conséquence, et c'est une règle dure : toute surface qui porte du texte au-dessus de la carte est
opaque.** Le cadre (§7.1) et le bandeau (§2.4) le sont. **Une seule exception, nommée : les nouvelles**
(§7.2.1), pour que la carte reste visible quand plusieurs s'affichent. Leur fond est `#0C2613` à 62 %, leur
texte `#FDFBF6`, dans les deux modes ; mesuré sur le fond composité, le pire cas est la rue la plus claire,
à **4,59:1**. Un fond plus transparent passerait sous 4,5:1 : cette valeur est un plancher. **Aucun flou,
nulle part** — un flou d'arrière-plan au-dessus d'une carte qui se repeint en continu est un coût de rendu
permanent que le §3.3 refuse déjà ailleurs.

**Sur une couleur de joueur, la coche et le texte sont en `#FDFBF6`, sauf sur le rouge clair, le vert
pomme, le cyan et le lilas, où ils passent à `#1A1D18`** : le crème n'y fait que 2,0 à 2,6:1, l'encre 6,4 à
8,3:1.

**Trois règles qui accompagnent ces valeurs et ne se déduisent pas du tableau.**

1. **L'état pressé s'inverse selon le mode.** En clair, `accent-pressed` **fonce** ; en sombre, il
   **éclaircit**. Ce n'est pas une préférence : foncer un accent pâle en mode sombre le fait
   retomber dans la bande de clarté des couleurs joueur — mesuré à ΔE 11 à 12, sous le plancher
   de 15. La méthode est celle des *state layers* de Material 3, appliquée ici par nécessité.
2. **La carte suit le mode.** En mode sombre, le fond de carte passe à ses couleurs sombres, au
   changement de mode, sans recharger la carte ni changer de matériau. Le coût est nul : les
   couleurs globales du §3.2 à poser, pas un second style. Détail en §3.2 ; mécanisme : ADR `client-06`
   (lecture du mode) et `client-02` (shaders).

   **L'accent de mode sombre garde néanmoins son seuil de ΔE 15.** Les toits d'un territoire portent la
   couleur du joueur exacte dans les deux modes (§3.2), et « Partie » et « Recentrer » flottent au-dessus
   d'eux.

   **Sur le sol sombre de la carte**, les trois couleurs joueur les plus sombres (`#BD3216`, `#007559`,
   `#773B95`) passent sous 3:1, et leur sol assombri plus encore. Le bord éclairci du territoire (§3.3) est
   le relief qui traite le cas, comme le bord assombri traite les quatre plus claires en mode clair.
3. **`danger`, `danger-fill` et `warning` ne servent jamais de couleur de remplissage sur la couche carte.**
   `#B3261E` est à **ΔE 3,1** du brique joueur `#BD3216` — pratiquement la même couleur. La
   collision est sans conséquence parce que `danger` et `warning` sont exclusivement des couleurs de
   texte et d'icône sur `surface`, dans des feuilles et des modales, et que `danger-fill` ne remplit qu'un
   bouton, dans une boîte opaque (§2.6) : jamais côte à côte avec un territoire. Elle n'est pas corrigeable : tout rouge de danger est proche d'un rouge sombre, et
   le brique joueur *est* un rouge sombre. C'est donc la règle d'emploi qui tient lieu de
   correction, et elle est dure. Sur `frame`, où `warning` ne se lirait pas, un avertissement prend
   `#F5C77E` dans les deux modes (7,5:1 au moins).

**Les trois surfaces claires ne se distinguent pas entre elles, et c'est assumé.**
`surface` `#FDFBF6`, `surface-dim` `#F1EDE2` et `accent-light` `#E3E8DD` sont trois blancs cassés.
Le document mesure des ΔE partout — palette joueur, accent, fond de carte — mais aucun **entre ses
propres surfaces**, et dehors, au soleil, l'écart entre deux d'entre elles est proche de rien.

**Ce n'est pas un défaut tant qu'aucune information ne repose sur cet écart.** La règle qui le
garantit :

> **Une surface ne porte jamais un état à elle seule.** Un fond teinté marque une sélection
> **en plus** d'un second signal non chromatique — contour, glyphe, forme ou graisse.
> C'est la règle « jamais la couleur seule » du §2.4, étendue aux fonds. Un joueur qui ne verrait
> pas la teinte doit voir l'état.

Deux emplois au MVP : `accent-light` sous un bouton éteint, dont le libellé change aussi, et **ma ligne dans
la liste des joueurs** (§7.4), au fond pâle tiré de ma couleur — 16 % sur `surface` en clair, 20 % en
sombre —, où le personnage dessiné sur l'hexagone dit déjà que c'est moi.

> **Note de méthode.** L'accent n'appartient pas à la même famille que les couleurs joueur et n'est
> pas soumis aux mêmes contrôles. Passé au validateur du skill `dataviz` **avec** les dix, il
> échoue volontairement les contrôles « bande de clarté » et « plancher de chroma » — ceux qui
> vérifient qu'une couleur est un slot de série de données. C'est précisément le fait d'être hors
> de cette bande qui le rend non confondable. Les deux contrôles qui gouvernent la confusabilité,
> `CVD separation` et `Normal-vision floor`, passent tous les deux.

### 1.6 Durées et courbes

| Token | Durée | Emploi |
|---|---|---|
| `motion-press` | **120 ms entrée / 90 ms sortie** | Retour d'appui sur toute cible tactile |
| `motion-fast` | 120 ms | Apparition d'une pastille |
| `motion-base` | **240 ms entrée / 180 ms sortie** | Ouverture/fermeture de feuille, bandeau |
| `motion-map` | 300 ms | Transition de couleur d'un hexagone capturé |
| `motion-camera` | 600 ms | Recentrage, glissement vers la tuile d'un joueur |
| `motion-news` | 8 s | Durée d'affichage d'une nouvelle (§7.2.1) ; elle entre et sort en `motion-base` |

**Deux courbes, pas une.** Une courbe *ease-out cubic* à **l'entrée**, *ease-in cubic* à la
**sortie**, et **la sortie dure 75 % de l'entrée**. C'est ce qui fait qu'une interface paraît vive :
un élément qui part aussi lentement qu'il arrive donne l'impression que l'application réfléchit.
La règle remplace la courbe unique retenue initialement.

**Le retour d'appui — `motion-press`.** Échelle **0,98** plus le passage de la surface à son
**état pressé** — `accent-pressed` (§1.5) sur une surface d'accent, qui **fonce en clair et
éclaircit en sombre** ; state layer Material par défaut ailleurs.
**Aucun changement d'élévation, aucune ombre, aucun enfoncement visible** : l'identité
retenue exclut le relief. Un composant qui réclamerait vraiment une profondeur d'appui ne dépasse
pas **1 dp**.

Toutes les durées de mouvement passent à **0 ms** si le réglage système d'accessibilité coupe les
animations (lu par le client, ADR `client-06`) ; `motion-news`, un temps de lecture, ne change pas. Une animation ne porte jamais seule une information — chaque transition
ci-dessous a un état final lisible à l'arrêt.

**Aucune exception, hormis celle nommée ci-dessous.** Le réglage désactive les animations, il
les désactive toutes — y compris le
vol de caméra du §7.4, qui devient un saut instantané, et le fondu du repère qui
l'accompagne. Un joueur qui a demandé zéro mouvement obtient zéro mouvement ; lui en concéder
« juste un peu » quelque part, c'est ne pas respecter le réglage tout en compliquant le code.

**Une seule exception, nommée : l'indicateur de progression indéterminé** (§13.2). Il anime en
continu, réglage compris — c'est un **état**, pas une transition : il n'a pas d'état final, sa
présence est l'information, et figé il serait indiscernable d'un gel de l'application. Il reste
rendu — jamais retiré — sous le réglage, et le délai qui borne son apparition (§13.2) borne déjà
le mouvement inutile. Toute nouvelle exception repasse par l'amendement de ce §, jamais par
analogie avec celle-ci.

**Le principe qui gouverne les formes d'entrée.** Un élément entre **par l'endroit où il va vivre**.
Une feuille ancrée en bas glisse depuis le bas ; une modale centrée grossit sur place, de 96 % à
100 %, avec le fondu de son voile. L'inverse — une modale centrée qui glisse, une feuille qui
grossit — produit l'impression d'une application mal réglée, et c'est le défaut le plus courant des
transitions inventées composant par composant.

### 1.7 Contrainte typographique du code de partie

Le code écarte **toutes les paires de glyphes confondables**, pas seulement `0`/`O` et `1`/`I`.
L'alphabet réel est de **28 caractères** : `ACDEFHJKLMNPQRTUVWXY23456789`.

| Écarté | Se confond avec | Motif |
|---|---|---|
| `O` · `I` | `0` · `1` | Exigence du cadrage §6 |
| `0` · `1` | `O` · `I` | Idem — les deux membres de la paire partent |
| **`S`** · **`B`** · **`Z`** · **`G`** | `5` · `8` · `2` · `6` | Même raison, une paire plus loin. **Le chiffre est gardé, la lettre part** |

**Pourquoi aller jusque-là.** Au MVP il n'y a ni QR code ni lien profond (§6) : le code se
transmet **à l'oral ou écrit à la main**. Un `S` lu pour un `5` produit un « Ce code n'existe
pas. » (§5.2) que personne ne sait diagnostiquer, et le joueur retape le même code indéfiniment.
Une lettre écartée coûte des combinaisons ; un code illisible coûte un joueur.

**Le coût est nul à cette échelle** : 28⁶ = **481 millions** de codes, pour un plafond de 10 joueurs
par partie. La règle de génération et la vérification côté serveur portent le même alphabet — un
code généré hors de cet alphabet serait insaisissable, puisque le champ le filtre à la frappe.

- Saisie en `type-mono`, affichage dans l'onglet Inviter en `type-mono-display`, un caractère par
  hexagone (§7.4), **majuscules forcées** dans les deux cas.
- **L'écart entre deux caractères saisis est exprimé en `em`, jamais en dp** (`0,30 em`) : il suit la
  taille de la police.
- Le champ **filtre à la frappe** : tout caractère hors alphabet est ignoré silencieusement. Ne pas
  afficher d'erreur pour un caractère qu'on refuse déjà.
- **Un seul champ**, pas six cases : six cases cassent le collage depuis le presse-papiers. **Six traits
  dans le champ** disent la longueur attendue, un par caractère à venir, et une icône « coller » à son
  bout colle le code du presse-papiers.

### 1.8 Icônes — jeu retenu et inventaire

Le §2.4 fait porter la sévérité d'un bandeau par le **glyphe** et non par la couleur : sans jeu
d'icônes nommé, cette règle n'est pas applicable.

**Jeu retenu : Phosphor, graisse `Regular`** (police d'icônes embarquée, licence MIT, ADR `client-07`).

Pourquoi celui-là plutôt que les Material Icons : l'identité « Relevé » est portée
**par le trait** — bord d'un territoire (§3.3), *backface hull* du marqueur (§3.4.1), courbes du relief
(§4). Phosphor est un jeu à trait uniforme dont la graisse se règle, donc il
parle la même langue que le reste de l'interface. Les Material Icons ont un trait plus épais et des
raccords arrondis qui jurent avec un fond de carte topographique. Le coût est une police d'icônes
embarquée, sous la garde de taille de l'ADR `client-01`.

**Règles d'emploi.** Dessin à **24 dp**, zone tactile à **48 dp** (§1.4). Couleur héritée du
contexte, jamais posée en dur. **Une icône remplace un libellé à deux conditions seulement** : le titre
juste au-dessus nomme déjà l'action — la flèche sous « Rejoindre une partie » et « Créer ta partie » —, ou
le geste est une convention (Paramètres, Recentrer, copier, coller). Partout ailleurs, elle l'accompagne.
Seule, elle a toujours un nom accessible.

| Usage | Glyphe Phosphor | § |
|---|---|---|
| Bandeau — sévérité `info` | `Info` (cercle) | 2.4 |
| Bandeau — sévérité `avertissement` | `Warning` (triangle) | 2.4 |
| Bandeau — sévérité `bloquant` | `WarningOctagon` (octogone) | 2.4 |
| Paramètres | `Gear` | 7.4, 5 |
| Recentrer | `CrosshairSimple` | 7.2 |
| Bouton « Partie » | `Ranking`, au-dessus du mot « Partie » | 7.2 |
| Temps restant | `Clock` | 7.1 |
| Rejoindre, créer | `ArrowRight` | 5 |
| Coller le code | `ClipboardText` | 5.2 |
| Pseudo définitif | `Lock` | 4.1 |
| Jamais au volant / dans un lieu privé | `SteeringWheel` / `HouseLine` | 6 |
| Pseudo — disponible / invalide / sans réponse ou hors ligne | `CheckCircle` / `XCircle` / `Warning` | 4.1 |
| Copier le code, puis code copié | `Copy`, puis `CheckCircle` | 7.4 |
| Partager | `ShareNetwork` | 7.4 |
| Ligne « Permissions » | `ShieldCheck` | 8.1 |
| Tout est autorisé | `CheckCircle` | 8.1 |
| « Quitter la partie », « Se déconnecter de Google » | `SignOut` | 8 |
| Lien qui sort de l'application | `ArrowUpRight` | 8 |
| Notification permanente (statut Android) | **silhouette d'hexagone monochrome**, ressource propre — `documents/assets/signe-arpendo.svg` | 10.1 |

**Les trois glyphes de sévérité sont non substituables.** Cercle, triangle et octogone sont trois
**silhouettes** différentes, donc lisibles en niveaux de gris, à petite taille et pour un daltonien.
Remplacer l'un des trois par une variante de même contour annulerait la règle du §2.4.

**Pas de jeu d'icônes secondaire.** Une seule famille, une seule graisse. Les seuls dessins hors
Phosphor sont ceux de l'identité — le signe, sa version vue de près et sa trame (§4), le relief de la
Connexion, l'horizon de « Lève la tête » (§6), le personnage (§3.4.1), l'icône d'app, la silhouette de notification —, décrits dans
`03-identite-visuelle.md` ; le logotype, lui, est du texte Roboto (§1.2).

### 1.9 Boutons et champ de saisie

| Bouton | Normal | Désactivé |
|---|---|---|
| **Action** | 58 / 64 dp, pleine largeur, **en pointe des deux côtés**, fond `accent`, libellé `on-accent` en 700 | Fond `accent-light`, libellé `on-surface-muted` |
| **Destructif** | Le bouton d'action, fond `danger-fill`, libellé `on-danger-fill` ; seulement l'action d'une confirmation à mot (§2.6) | Celui du bouton d'action |
| **Flèche** | 84 × 60 / 90 × 66 dp, en pointe, fond `accent`, icône seule | Celui du bouton d'action |
| **Secondaire** | 48 dp minimum, en pointe, sans fond, contour de 2 dp et libellé en `accent` | Contour `outline`, libellé `on-surface-muted` |
| **Texte** | 48 × 48 dp minimum, sans fond ni contour, libellé `accent`, sauf couleur nommée par son écran (§8) | Libellé `on-surface-muted` |

**Une seule action par page**, sauf l'Accueil, qui en a deux (§5). Sur une page verte (§4, §6, §12.3), le bouton
d'action s'inverse : fond `#FDFBF6` et libellé `#123D1E` en clair ; `accent` et `on-accent` en sombre. Son
texte est en `on-frame`. Le
bouton Google garde les couleurs de sa marque ; désactivé, il passe à 38 % d'opacité.

**Champ du code** : 60 / 66 dp de haut, contour de 2 dp en `stroke` au repos, `accent` au focus, `danger`
quand la saisie est refusée, focus ou non. Il finit en pointe, et le bouton flèche s'y emboîte, à 4 dp ; les
4 derniers dp du champ ne se touchent pas, pour garder 8 dp entre les deux cibles (§1.4).
**Champ du pseudo** (§4.1) : le texte sur un trait de 3 dp, aux mêmes couleurs. Le message est à `space-2`
sous le champ ; son icône se centre sur sa première ligne.

---

## 2. Architecture d'écran

### 2.1 Les deux écrans de fond et le routage

| Écran | Condition d'affichage |
|---|---|
| **Connexion** | Aucune session valide |
| **Menu** | Session valide **et** aucune partie active (§8.3) |
| **Jeu** | Session valide **et** une partie active (§8.3) |

Le Menu et le Jeu **ne coexistent jamais**. Entre les deux, le parcours d'entrée en partie est fait de
**pages** : Accueil → « Choisis ta couleur » (§5.3) → « Lève la tête » (§6) → carte. Le reste —
paramètres, participants, flux, invitation, scores, confirmations — s'ouvre **par-dessus**.

**Séquence de démarrage**, dans cet ordre exact :

1. Contrôle de version (§11) → écran bloquant si version minimale non atteinte, **avant tout appel
   authentifié**. Un client obsolète ne doit pas taper une API qu'il ne comprend plus.
2. Session → Connexion, ou suite ; puis, si le compte n'a pas de pseudo, choix du pseudo (§4.1).
3. Requête « ai-je une partie active ? » → Jeu, ou Menu.
4. Évaluation des permissions (§13), **à chaque passage au premier plan**, pas seulement ici.

**Pendant les étapes 2 à 3**, l'écran affiché est un **écran d'attente neutre** : la page Connexion
(§4) — relief, signe, nom, accroche « prends du terrain » —, sans son bouton ni ses liens. **Aucun
indicateur de progression** : le bloc affiché est déjà le signe que l'application démarre, et
l'attente est **bornée par le délai du client HTTP**, 10 s par tentative — l'écran ne peut pas
rester statique plus longtemps avant de basculer vers l'étape suivante ou vers l'échec. **Une
seule exception** : quand le serveur demande d'attendre (429 avec `Retry-After`) à une requête du
jeu lui-même, comme le contrôle de version, le client patiente puis réessaie, et ces pauses,
**10 s au plus en tout par requête**, s'ajoutent à la durée des tentatives ; au-delà, l'écran
bascule vers l'échec. Au renouvellement de la session, un 429 y mène aussitôt, sans pause. C'est
cette borne qui rend l'absence d'indicateur acceptable : un flux qui allongerait l'attente au-delà
(téléchargement, migration locale) rouvre la question.

**La marque ne bouge pas.** Relief, signe et nom ont la même position dans les trois états — attente,
échec, prêt — et sur la page Connexion. Ce qui apparaît sous eux prend sa place **sans les déplacer** : un
logo qui remonte à chaque changement d'état se lit comme une instabilité de l'application.

La place des boutons et des liens de la Connexion est **réservée en permanence**, y compris dans les états
qui n'en ont pas : rien ne bouge quand une action paraît ou disparaît. **Un message prend la place de l'accroche**, avec
son glyphe s'il dit une erreur ou un avertissement (§4) ; l'accroche revient quand il s'efface. Le nom est placé une fois pour toutes, assez haut pour
que le plus long message, celui de la mise à jour (§11.2), tienne entre lui et le bouton, et pour
la phrase d'acceptation sur ses deux lignes quand la largeur l'y oblige. À 200 %, ce qui est
sous le nom défile, bouton compris.

Serveur injoignable à l'étape 3 : « Le serveur ne répond pas. » + bouton « Réessayer » (réseau absent :
bandeau priorité 6).
Ne jamais router vers le Menu par défaut : un joueur dont la partie est en cours verrait
« Créer ta partie » et croirait la sienne perdue.

### 2.2 Pile de calques — le contrat de mise en page

C'est le contrat que tout composant respecte. Il résout le conflit signalé dans l'ancien
document entre header, bandeaux d'état et bandeau de mise à jour.

```
┌─ z 500 · Écran bloquant plein écran (mise à jour obligatoire)
├─ z 450 · Attribution Mapbox, avec sa bande de cadre, au-dessus de tout voile (§7.0) ; seul le clavier la recouvre
├─ z 400 · Modale de confirmation + voile
├─ z 300 · Feuille modale (Partie, Paramètres), avec son voile sauf pour Partie (§2.5)
├─ z 200 · Bandeau — EMPLACEMENT UNIQUE, un seul à la fois (§2.4)
├─ z 100 · Boutons posés sur la carte : « Partie », dont la pointe mord sur le cadre, et Recentrer (§7.2)
├─ z  50 · Cadre de l'écran Jeu (§7.1) : score, temps / titre (autres écrans)
├─ z  40 · Nouvelles (§7.2.1), inertes
└─ z   0 · Carte Mapbox
```

**Budget vertical sur 360 × 800 dp, écran Jeu :**

| Élément | Hauteur retirée à la carte |
|---|---|
| Encoche / barre d'état (safe area haute) | 24–48 |
| **Cadre, en haut** (§7.1) | **28** au milieu, barre d'état comprise ; **76 / 86** sous le score et le temps ; plus haut si l'encoche l'exige |
| Bandeau, s'il y en a un | **56 à 136** selon son contenu (§2.4) |
| **Cadre, en bas** (§7.0) | **66 / 72**, barre de gestes comprise |
| **Carte réellement visible** | **706 dp de haut au milieu (88 %), 658 dp sur les côtés (82 %)** sans bandeau ; **≈ 522 à 602 dp** sur toute la largeur avec un bandeau |

**Deux surfaces occultent la carte sans la réduire, et il faut les compter à part :**

| Surface | Occultation |
|---|---|
| « Partie » et « Recentrer » (§7.2) | ≈ **9 000 dp²**, en bas à droite |
| Nouvelles (§7.2.1) | ≈ **196 × 29 dp** chacune, cinq au plus, pendant 8 s, translucides |

C'est ce budget qui impose la règle du §2.4 : **empiler trois bandeaux ramènerait la carte sous
60 % de l'écran**, et la carte est le jeu.

### 2.3 Safe areas

- **Coins arrondis.** Rien d'utile sous l'arc de chaque coin de l'écran, ni à moins de 8 dp de lui : ni
  texte, ni logo, ni cible. Le texte du bas reste en plus à **30 dp au moins du bord**, même quand la barre du système est
  masquée, ce qui est le cas sur l'écran Jeu. Le rayon se lit sur Android 12 et plus
  (`WindowInsets.getRoundedCorner`) ; en dessous, ou s'il manque, on compte 48 dp.
- La zone sûre (safe area) enveloppe **tout sauf la carte, le cadre et les fonds de page**, qui vont
  jusqu'aux bords de l'écran, y compris sous l'encoche : rien de ce qui se lit ou se touche n'y vit.
- Les boutons et les nouvelles sont positionnés **par rapport au cadre du bas** (§7.1), qui contient
  lui-même la zone sûre, jamais par rapport au bord physique.
- Le rembourrage bas de toute feuille modale ajoute la hauteur du clavier **et**
  celle de la barre de gestes. Un bouton « Confirmer » sous le clavier est le
  défaut le plus fréquent des feuilles modales.

### 2.4 Le composant Bandeau — unique, paramétré

**Rôle.** Porter tout message d'état persistant : permissions (§9.3), session perdue (§12.1),
réseau (§10), explication d'action sans effet (§4.2 et §4.3). Le cadrage impose
explicitement **un seul composant** (§9.3, dernière puce) ; ce document l'étend aux trois autres
familles, parce qu'elles ont la même anatomie et le même emplacement.

**Anatomie.** Sous le cadre du haut, largeur pleine moins `space-4` de chaque côté, `radius-md`, `elev-1`,
fond `surface`, contour de 1 dp en `outline`, rembourrage interne `space-4`. **Sur une page, qui n'a pas de
cadre, il se pose sous la ligne du titre**, par-dessus le signe ou le relief : il ne recouvre ni le titre, ni
l'icône Paramètres de l'Accueil, seule porte vers les Permissions au Menu. Icône 24 dp à gauche,
**`space-3`** d'écart — et non `space-1`, qui vaut pour une icône accolée à son libellé dans un même contrôle (§1.1), là où l'icône et le message du bandeau
sont deux éléments distincts —, puis le texte `type-body`. Les actions sont des boutons texte de
**48 × 48 dp minimum** (§1.4), et **c'est leur nombre qui décide de leur
place** : une action **seule** partage la rangée du message, à sa droite, séparée de lui par
`space-2` ; **deux** actions descendent sur une **seconde rangée**, alignées à droite et séparées
du message par `space-2`.

**La hauteur est un résultat, jamais une consigne** (§0 : les conteneurs grandissent, ils ne
tronquent pas). Elle vaut `space-4` × 2 plus la hauteur du contenu, où une ligne de `type-body`
compte 24 dp sous 410 dp de large (§1.2) et une rangée d'actions 48 + `space-2` (§1.4). D'où, pour les cas courants :

| Contenu | Hauteur |
|---|---|
| une ligne, aucune action | **56 dp** |
| deux lignes, aucune action | **80 dp** |
| une ligne, **une** action | **80 dp** — la cible tactile de 48 dp remplace la ligne de 24 sur la même rangée ; davantage dès que le message ou le libellé se replie |
| une ligne, **deux** actions | **112 dp** |
| deux lignes, **deux** actions | **136 dp** |

Ce sont des **illustrations de la règle, pas une énumération** : un message plus long continue de
grandir de 24 dp par ligne, et les tests mesurent, ils ne recopient pas.

**La largeur dont on dispose, une fois pour toutes.** Sur l'écran de référence de 360 dp :
`360 − 2 × 16` de marges du bandeau `− 2 × 16` de rembourrage interne = **296 dp** pour le contenu ;
moins l'icône de 24 dp et son écart de 12 = **260 dp** pour le message ; moins `space-2` avant une
action = **252 dp** à partager. Ces trois nombres reviennent plus bas et dans le code : ils se
dérivent d'ici, ils ne se recalculent pas.

**Pourquoi deux actions ne partagent pas la rangée du message.** Il reste 260 dp une fois retirés
les marges, le rembourrage, l'icône et son écart. Les
deux actions des priorités 11 et 12 — « Réglages » et « Masquer pour cette partie » — les
consomment à elles seules. Elles descendent donc, et le message garde toute la largeur, ce qui le
rend insensible à la longueur des libellés comme à la tolérance de +30 % du §0.

**Une action seule reste sur la rangée**, et le seuil est donc le **nombre**, pas la présence :
la reléguer sous le message coûterait 32 dp de hauteur pour une rangée presque vide.

**À 200 %, elle descend aussi** : « Réglages » n'a plus sa place à côté du message. Le bandeau s'arrête au-dessus de
« Partie » et défile au-delà ; il peut couvrir le personnage tant qu'il est là, parce qu'il doit se lire en entier.

**Ce qui se passe quand elle n'y tient pas.** Elle y tient rarement en entier : à 360 dp, le
message de la ligne 3 dépasse à lui seul les 252 dp restants, et la locale allongée du §0 allonge
encore message et libellé. La règle n'est donc pas « ils tiennent », c'est **« ils se replient »** : le message et le libellé passent sur autant de lignes
qu'il faut, et la hauteur du bandeau suit. Aucun débordement, aucune troncature — le §0 est tenu
par le repli, pas par un pari sur la longueur des textes.

**Paramètres du composant :**

| Paramètre | Valeurs |
|---|---|
| `severite` | `info` · `avertissement` · `bloquant` |
| *(icône)* | **dérivée de `severite`**, pas un paramètre : cercle · triangle · octogone, 24 dp — la sévérité se porte par la **forme**, **jamais la couleur seule** |
| `texte` | chaîne i18n |
| `actions` | 0 à 2 boutons texte |
| `bloquant` | masque la carte et coupe les interactions de jeu |

**Règle d'unicité et priorité.** **Un seul bandeau est affiché à la fois.** Quand plusieurs
conditions sont vraies, la plus prioritaire gagne ; les autres sont muettes jusqu'à résolution.
Justification : le budget vertical du §2.2, et le fait qu'un joueur ne peut de toute façon
traiter qu'un problème à la fois — celui d'en haut est toujours la cause des suivants.

| Prio | Condition | Sévérité | Texte | Actions |
|---|---|---|---|---|
| 1 | Localisation de base refusée | bloquant | « Sans ta position, Arpendo ne sait pas où tu marches. » | « Réglages » |
| 2 | Localisation de base refusée, **après 2 refus** | bloquant | « Android ne redemandera plus. Ouvre les réglages pour autoriser la localisation. » | « Réglages » |
| 3 | Permission retirée **en cours de partie** | bloquant | « Tu es toujours dans la partie. Autorise la localisation pour reprendre la capture. » | « Réglages » |
| 4 | Session perdue, localisation accordée — **en cours de partie**, ou **constatée au démarrage**, sur l'écran Connexion (§2.1) | avertissement | « Capture interrompue : reconnecte-toi. » — si la session a été remplacée : « Ton compte est connecté sur un autre téléphone. » | « Se connecter » — aucune sur l'écran Connexion |
| 5 | Serveur injoignable, réseau présent, **coupure < 5 min** | avertissement | « Le serveur ne répond pas. Garde l'application ouverte, la reprise est automatique. » | — |
| 6 | Réseau absent, **coupure < 5 min** | avertissement | « Pas de réseau. La reprise est automatique. » | — |
| 7 | Coupure **≥ 5 min**, quelle qu'en soit la cause | avertissement | « Coupure de plus de 5 min. Tes pas ne comptent pas pour l'instant. » | « Réessayer » *(après ~30 s de plus)* |
| 8 | Vitesse au-dessus du plafond, **sur des hexagones capturables** (§7.3) | avertissement | « Trop vite : tes pas ne comptent pas. » | — |
| 9 | Verrou de vol actif, vol tenté | info | *« Cette tuile est à Alice. »* + *« Tu pourras la reprendre dans 1 min 12 s. »* | — |
| 10 | Connexion instable, **aucune coupure en cours** | info | « Connexion instable » | — |
| 11 | Arrière-plan refusé | avertissement | « Ta progression s'arrêtera si ton téléphone redémarre » | « Réglages » · « Masquer pour cette partie » |
| 12 | Notifications refusées | avertissement | « Arpendo ne peut pas t'avertir si la capture s'arrête. » | « Réglages » · « Masquer pour cette partie » |
| 13 | Captures perdues, au retour au premier plan | info | *« La coupure a duré trop longtemps : tes pas n'ont pas compté. »* | — *(disparaît seule après 6 s)* |

Notes de comportement :

- **Les conditions sont mutuellement exclusives**, et elles doivent le rester. Les entrées 5 et 6
  disent la **cause** pendant les cinq premières minutes de coupure ; l'entrée 7 dit la
  **conséquence** au-delà et prend la main sur les deux ; l'entrée 10 ne vaut que hors coupure.
- **Vérification opposable pour toute entrée ajoutée plus tard :** aucune condition ne doit pouvoir
  être vraie en même temps qu'une condition **plus prioritaire**, sauf le couple 1/2 ci-dessous qui
  est une exception écrite. Une condition qui est un sous-ensemble d'une condition mieux placée ne
  s'affiche jamais.
- **Priorité 2** : le texte change après le second refus, sinon le bouton « Réglages » semble ne
  rien faire (§9.3). C'est le seul couple d'entrées qui partage une condition logique, et
  l'exception est délibérée.
- **Priorité 4** : la session est morte hors de l'action du joueur — connexion sur un autre
  téléphone, compte supprimé depuis le web, 90 jours sans rafraîchissement, base restaurée avant
  la session, fichier ou clé de session perdus (ADR backend-11). La capture est arrêtée ; la carte
  reste affichée, figée comme hors ligne, et « Se connecter » mène à l'écran Connexion (§4). Un
  compte banni ne passe pas par ce bandeau : il reçoit la modale du §4. Le même état vit dans la
  notification (§10.2).
  Constatée au démarrage, la session perdue mène à l'écran Connexion (§2.1) : le bandeau s'y
  affiche avec les mêmes textes et sans action, le joueur y est déjà. Elle n'y vaut que **réseau
  présent** : hors ligne, l'entrée 6 s'affiche seule, et le bandeau revient avec le réseau (§4).
  C'est le seul canal d'un joueur sans `POST_NOTIFICATIONS` (ADR backend-11).
- **Priorités 8 et 9** : voir §7.3, elles sont transitoires et pilotées par l'événement.
- **Priorité 11 et 12** : « Masquer pour cette partie » est **par partie, jamais définitif**
  (§9.3). À la partie suivante, l'avertissement revient une fois.
- **Priorité 13** : c'est le seul bandeau à disparition automatique. Il n'a pas d'action possible.
- **Réévaluation** : les conditions 1, 2, 3, 11 et 12 sont recalculées **à chaque reprise du
  premier plan**. Android ne notifie aucun changement de permission ; sans cela le joueur autorise,
  revient, voit toujours le bandeau et conclut que l'app est cassée (§9.3).

**États du composant** — normal : affiché. Vide : aucun bandeau, la carte occupe la place libérée
avec une transition `motion-base` (jamais un saut). Chargement : sans objet. Erreur : sans objet,
le bandeau *est* l'affichage d'erreur. Désactivé : sans objet. Hors ligne : c'est son cas d'usage
principal.

### 2.5 La feuille modale — composant unique

**Rôle.** Support de tout contenu secondaire ouvert par-dessus un écran de fond : Partie (§7.4),
Paramètres (§8), Tableau des scores (§9).

**Anatomie.** Feuille ancrée en bas, ou sur l'attribution Mapbox quand la carte est derrière elle (§7.0) : **le bord bas du cadre vert monte**. Une bande `frame` de
**56 / 62 dp** porte les onglets ou le titre ; au-dessus d'elle, la carte garde ses deux coins rentrants
(§1.3), et sans carte derrière la feuille, au Menu, le bord de la bande est droit ; en dessous, le contenu, sur `surface`. **Pas de poignée** : la bande entière se saisit et se
glisse vers le bas.

**La feuille épouse son contenu, jusqu'à 55 % de la hauteur de l'écran**, clavier fermé, attribution Mapbox
comprise quand la carte est derrière elle (§7.0). Au-delà, son contenu **défile à l'intérieur**. **Il n'existe pas d'ancrage replié** : une feuille est ouverte ou fermée,
elle ne stationne jamais en bas de l'écran.

**Avec ou sans voile.** La feuille **Partie** n'en a pas : on la consulte en regardant la carte, qui remonte
pour garder le personnage au milieu de ce qui reste visible. **Paramètres** et le **tableau des scores**
posent le voile `scrim` : on n'y regarde plus la carte.

**Le titre.** Paramètres et le tableau des scores portent le leur dans la bande verte. La feuille
**Partie** n'en a pas : ses onglets se nomment eux-mêmes et son nom accessible est porté par l'arbre
d'accessibilité.

**Fermeture** : glissement de la bande vers le bas, tap au-dessus de la feuille, bouton retour
Android. Les trois doivent fonctionner. Une feuille qui ignore le bouton retour matériel est un défaut Android classique.

**Pourquoi une feuille et non une page** — décision du §15, point 2. Détail et
justification en §7.4.

### 2.6 La modale de confirmation — composant unique

**Rôle.** Toute action destructive : départ définitif (§4.4), suppression de compte (§12.2).

**Anatomie.** Boîte centrée dans ce que laissent l'attribution Mapbox (§7.0) et le clavier, largeur `min(320 dp, écran − 2×space-4)`, `radius-md`, `elev-6`,
contour de 1 dp en `outline` : la nuit, l'ombre ne la détache pas. Trop haute, elle défile.
Titre `type-headline`, corps `type-body` s'il y en a un, actions **empilées verticalement** — jamais côte à côte :
deux boutons côte à côte de 48 dp sur 360 dp de large produisent des cibles étroites, et
l'alignement horizontal met l'action destructive à un pouce de l'annulation.

Ordre imposé, du haut vers le bas : **l'action**, puis **« Annuler »**, à `space-8` l'une de l'autre.
L'annulation est en bas parce qu'elle est dans la zone du pouce — c'est l'action qu'on veut rendre
facile.

**Paramètre `saisieRequise`** : quand il vaut vrai, l'action destructive reste **désactivée** tant
que le champ ne contient pas le mot attendu (§4.4), puis devient rouge (§1.9, bouton destructif). Le mot attendu est comparé sans tenir compte
de la casse ni des accents. Le champ est un rectangle droit de 60 dp, contour de 2 dp en `stroke`, `accent` au focus :
aucun bouton ne s'y emboîte, il ne finit donc pas en pointe (§1.9).

**Pendant l'envoi**, l'indicateur remplace le libellé de l'action et « Annuler » s'éteint : la demande est partie.
**En échec**, « Le serveur ne répond pas. », ou « Pas de réseau. » hors ligne, s'écrit dans les 32 dp qui séparent l'action d'« Annuler » ; rien ne bouge.
À 200 %, cet écart grandit avec le message.

---

## 3. Palette joueur et rendu de la carte

### 3.1 Palette joueur — 10 couleurs, valeurs définitives

**Rôle.** Identifier un joueur sur la carte, dans la liste, dans le flux et dans le classement.
Justifie le plafond de 10 joueurs (§5.2).

La contrainte du cadrage est dure : distinguables sur une carte, **pour un daltonien** (8 % des
hommes). Les valeurs ci-dessous ne sont pas un choix esthétique, ce sont le résultat d'une
optimisation sous contrainte, **vérifiée par le validateur du skill `dataviz` en mode
`--pairs all`** — le mode explicitement destiné aux cartes, où **n'importe quelles deux couleurs
peuvent se toucher**, donc les 45 paires sont contrôlées et pas seulement les paires voisines.

| `color_id` | Nom (interne) | Hex | OKLCH (L, C) |
|---|---|---|---|
| 1 | rouge clair | `#E9878A` | 0.729 · 0.120 |
| 2 | brique | `#BD3216` | 0.529 · 0.180 |
| 3 | ocre | `#A6841D` | 0.629 · 0.120 |
| 4 | vert pomme | `#97C425` | 0.761 · 0.181 |
| 5 | émeraude | `#007559` | 0.500 · 0.100 |
| 6 | cyan | `#56C4CA` | 0.759 · 0.100 |
| 7 | bleu | `#3B6DF4` | 0.580 · 0.210 |
| 8 | lilas | `#BE85F9` | 0.720 · 0.171 |
| 9 | prune | `#773B95` | 0.470 · 0.149 |
| 10 | magenta | `#EB31A5` | 0.641 · 0.240 |

Rapport du validateur, fond de carte `#F2F0EB` *(valeur de `surface-dim` au moment de cette
mesure ; voir la note de revalidation après le rapport)* :

```
[PASS] Bande de clarté        les 10 dans L 0.43–0.77
[PASS] Plancher de chroma     les 10 >= 0.1
[PASS] Séparation daltonisme  pire paire (45) ΔE 9.1  — cible >= 8
[PASS] Plancher vision norm.  pire paire (45) ΔE 17.1 — plancher >= 15
[WARN] Contraste vs fond      4 couleurs sous 3:1 -> relief obligatoire
```

> **Séparation de l'accent.** Le même contrôle, rejoué avec `accent` `#123D1E` ajouté aux dix,
> laisse la pire paire inchangée à ΔE 17,1 : **l'accent est donc à plus de 17,1 de chacune des dix
> couleurs joueur.**

Deux conséquences portées dans le rendu :

- **Le `WARN` de contraste est traité par le contour d'hexagone** (§3.3). Quatre couleurs
  (`#E9878A`, `#97C425`, `#56C4CA`, `#BE85F9`) ne se détachent pas assez du fond clair : sans
  contour, une tuile capturée dans ces teintes ne se distingue pas d'une tuile neutre. Le contour
  est le « relief » que la méthode exige, et il sert deux fois — il marque aussi la limite entre
  deux territoires de teintes proches.
- **Niveaux de gris : la couleur ne suffit pas, et c'est normal.** Les clartés vont de 0.470 à
  0.761, avec des paires écartées de **0.002** (vert pomme / cyan) et **0.009** (rouge clair /
  lilas). En niveaux de gris ces paires sont indiscernables. La lisibilité en gris réclamée au
  §5.2 **est apportée par les motifs `pattern_id`**, pas par la palette — le cadrage a raison sur
  ce point, et ce chiffre est la preuve qu'il n'existe pas de palette de 10 qui s'en dispense.

**Ce que l'éclaircissement du sol coûte à cette palette** est mesuré au §3.3 : la valeur exacte ne vit plus
que sur les toits et dans l'interface.

**Attribution.** `color_id` est fixe pour toute la durée de la participation. La couleur suit
l'entité, jamais son rang au classement : un changement de classement ne repeint jamais la carte.
Une couleur libérée par un départ (§4.4) redevient disponible.

**Ordre d'affichage dans le sélecteur** : l'ordre du tableau, invariable. Un ordre qui change
entre deux parties empêche le joueur d'avoir « sa » couleur.

### 3.2 Style du fond de carte

**Rôle.** Support du jeu. Fond minimaliste sans texte, façon Pokémon Go (§7.2).

**Décision :** un fond **sans éclairage, en couleurs globales**, en quatre surfaces — sol, eau,
bâti, routes. Les parcs fondent dans le sol : leur vert heurte le vert pomme et l'émeraude. Ni bord
de route, ni libellé. **Dans un territoire, le sol prend une teinte tirée de la couleur du joueur, et la
rue la même, un peu plus claire** ; ailleurs, la rue garde sa couleur (§3.3).

**En mode sombre, les couleurs globales passent à leur jeu sombre** (table ci-dessous), sans
recharger la carte.

**Les toits d'un territoire ne suivent pas le mode.** Ils portent la couleur du joueur exacte, à opacité
pleine, dans les deux modes (§3.1) — un territoire ne change pas de propriétaire parce qu'il fait nuit. Son
sol et ses rues s'éclaircissent le jour et s'assombrissent la nuit.

Hiérarchie visuelle voulue (`mapbox-cartography`) :

| Rang | Élément | Traitement |
|---|---|---|
| 1 | Territoires | Opaques : les toits à la couleur exacte du joueur, ses murs plus foncés, le sol à une teinte adoucie, les rues un peu plus claires que lui (§3.3). Toits coupés à la frontière de la tuile — faisabilité établie à l'essai (§15.1) |
| 2 | Marqueur du joueur | La seule chose vivante : il suit le joueur (§3.4.1) |
| 3 | Routes et chemins | Formes uniquement ; neutres hors territoire ; dedans, un peu plus claires que le sol |
| 4 | Eau | Bleu-gris désaturé, **jamais une teinte de la palette joueur** ; une tuile possédée la couvre |
| 5 | Bâti | En relief, plafonné vers 15 m ; murs et toit neutres sur une tuile libre — faisabilité établie à l'essai (§15.1) ; sur une tuile possédée, rang 1 |

Contrainte du fond : **aucune couleur du fond de carte ne doit tomber à moins de ΔE 15 d'une
couleur joueur**. C'est le même plancher que le §3.1, appliqué au fond. La couleur de l'eau est le
risque principal, face au cyan `#56C4CA` et au bleu `#3B6DF4`.

Couleurs du fond, par mode, et leur plus petite distance aux dix couleurs joueur :

| Surface | Clair | Sombre | ΔE min. aux 10 joueurs, clair : normal / pire daltonisme | Sombre : idem |
|---|---|---|---|---|
| Sol | `#EAE5D8` | `#1B201B` | 19,6 / 12,9 | 27,8 / 21,1 |
| Eau | `#CCDCE4` | `#142F3D` | 15,0 / 9,6 | 22,8 / 17,2 |
| Toit d'une tuile libre | `#E3E0D7` | `#2A302A` | 18,1 / 11,4 | 21,7 / 15,2 |
| Mur d'une tuile libre | `#D7D2C5` | `#171B17` | 15,0 / 7,6 | 29,8 / 23,1 |
| Route hors territoire | `#FDFBF6` | `#3C433C` | 25,1 / 19,3 | 15,3 / 9,4 |

Sur une tuile possédée, un toit prend exactement la couleur du joueur, et ses murs la même couleur,
plus foncée : mêlée de **30 %** de `#1A1D18` en clair, de **44 %** de `#101310` en sombre. Moins foncé, un mur se confond
avec son toit le jour, avec son sol la nuit (choisi sur le téléphone le 31 décembre 2026). Un mur coloré n'est pas une couleur du fond :
la contrainte ci-dessus ne le vise pas. Il peut approcher la couleur d'un autre joueur, mais il touche
toujours son toit, à la couleur exacte.

**La contrainte est vérifiée pour les deux modes** (table ci-dessus) : le plancher de 15 tient pour
chaque surface en vision normale, de 15,0 à 29,8. L'eau et le mur de jour, comme la route de nuit, sont au
plancher : aucune de ces trois valeurs ne se rapproche d'une couleur joueur sans repasser la mesure.

**États.** Normal : tel que décrit. Chargement : les tuiles Mapbox arrivent progressivement, comportement natif, rien à spécifier. Hors ligne : les tuiles en cache s'affichent, les zones non mises en cache restent à la couleur du sol — **la carte reste navigable, jamais bloquée** (§10.2). Erreur (jeton invalide, quota dépassé) : bandeau priorité 5 ; avant l'ouverture de la carte, sur le fond `surface-dim` ; carte ouverte, elle reste, les zones chargées affichées et les autres à la couleur du sol, comme hors ligne. Vide, désactivé : sans objet.

### 3.3 La couche hexagones

**Rôle.** Le territoire. C'est l'élément central du jeu (§4.1, §7.1, §7.2).

**Implémentation retenue :** un maillage par
paquet de cellules, **pas un objet par tuile**, dessiné une fois par surface : sol, rue, toit, mur. `color_id` passe par les sommets, et **une table
globale porte les dix couleurs**, avec `outline` (§1.5) pour une donnée manquante (mécanisme :
étude 03 §1 ; shaders : ADR `client-02`, « Décision », point 7).

**L'appartenance se lit au point du sol**, pas à la hauteur du toit : le bord d'une tuile reste droit,
sous les immeubles comme sur les rues. **Les traits d'un territoire passent sous les immeubles** — son bord, le trait entre
deux tuiles d'un même joueur, la pulsation d'une capture : ils ne se voient qu'au sol et dans la rue, et un immeuble reste un
volume plein, sans trait ni sur son toit ni sur ses murs. Le joueur marche sur les tuiles, elles ne sont pas un
filtre posé sur la ville (comparé sur le téléphone le 31 décembre 2026).

**La couche est ordonnée par file de rendu, jamais par un décalage en hauteur.** Posée à 0,4 m au-dessus
du sol, elle se bat en profondeur avec lui en dézoom, la caméra à une vingtaine de kilomètres du sol (essai 3).

Une seule table de couleurs, alimentée par la même source que le reste de l'interface — les
hexagones de la liste des joueurs lisent la même table (DRY).

**Le remplissage.** Le sol d'un territoire a **une seule teinte** : la couleur du joueur
mêlée de **20 %** de `#FDFBF6` en clair, de **25 %** de `#101310` en sombre.

> **Ces parts sont choisies à l'œil, sur le Nothing Phone (1)** : le jour dehors, sous un ciel gris ; la nuit dans le noir ;
> chaque fois en vue normale et en vue daltonienne simulée (`documents/refonte/essais/COMPTE-RENDU-DESSIN.md`). Éclaircir
> rapproche les couleurs entre elles. Distances entre les sols de deux joueurs, pire paire, vision normale puis pire
> daltonisme (rouge-vert), là où le §3.1 demande 15 et 8 :
>
> | Part | Clair | Sombre |
> |---|---|---|
> | 0 % | 17,1 / 9,1 | 17,1 / 9,1 |
> | 10 % | 15,4 / 7,7 | 15,7 / 8,4 |
> | 15 % | — | 14,9 / 7,9 |
> | 20 % | **13,6 / 5,8** | 14,3 / 7,6 |
> | 25 % | — | **13,5 / 7,2** |
> | 30 % | 11,9 / 4,2 | 12,8 / 6,8 |
> | 36 % | — | 11,9 / 6,3 |
>
> Les parts retenues passent sous ces deux minimums : c'est accepté, parce que les toits, à la couleur exacte, et le bord
> séparent les territoires.

**La rue d'un territoire se détache un peu de son sol** : la teinte du sol, mêlée de **18 %** de `#FDFBF6` en clair, de
**10 %** de `#EDEAE0` en sombre. À la teinte exacte du sol, elle disparaît là où les immeubles sont rares ; au double,
elle hache les grandes places (`documents/refonte/essais/COMPTE-RENDU-DESSIN.md`). Le prix, pour un daltonien : entre la
rue d'un joueur et le sol d'un autre, 2,7 le jour et 1,6 la nuit au pire, sol à 20 et 25 %. Le bord et les toits
séparent. Vérifiée sur le téléphone, de jour et de nuit.

**Le bord d'un territoire.** Tracé par le shader, à l'intérieur du territoire, à la couleur du joueur
**assombrie en clair** (42 % de `#1A1D18`) et **éclaircie en sombre** (38 % de `#EDEAE0`) : **3,6 dp** pour
mon territoire, **3 dp** pour les autres. Un cheveu de **0,7 dp** le finit du côté du voisin, `#FDFBF6` en
clair, `#101310` en sombre. C'est le « relief » exigé par le §3.1.

**Entre deux tuiles d'un même joueur, presque rien** : un trait de 0,8 dp, `#1A1D18` à 10 % en clair,
`#101310` à 22 % en sombre. Le territoire d'un joueur se lit comme une masse, pas comme un quadrillage.
**Entre deux tuiles libres, rien** : la couche ne contient que les tuiles possédées et celles à prendre.

**La tuile à prendre.** Une tuile libre qui touche mon territoire est dessinée **comme un brouillon** : elle
pâlit en entier, rues et immeubles compris (55 % de `#FDFBF6` en clair, 14 % de ma couleur en sombre), et un tireté de
1,2 dp à ma couleur — mêlée de 36 % de `#EDEAE0` en sombre — la borde, sauf le long d'un bord déjà tracé. Entre deux
tuiles à prendre, chacune trace le sien : il y paraît deux fois plus épais. Ce voile et ce tireté se posent, eux,
par-dessus les immeubles : la tuile n'est encore à personne. Le tireté dit ce qu'on peut prendre ;
la teinte seule ne le dirait pas.

**Ces traits s'estompent avec la distance.** En dézoom, une cellule ne fait plus que quelques pixels,
et le moindre trait la mange presque entière (essai 3). Tous maigrissent ensemble, en proportion de la tuile, dès que
la moitié d'une tuile de taille moyenne — du centre au milieu d'un côté — fait moins de **24 dp** à l'écran.

**Les trois états visuels :**

| État | Rendu | Origine |
|---|---|---|
| **Normal** | Remplissage opaque et bord, tels que ci-dessus | §7.2 |
| **Hors ligne** | **Rendu normal**, opacité pleine. La coupure se dit par le bandeau (§2.4, priorités 6 et 7) et le score figé (§7.1) | §10 |
| **Carte masquée** | La couche n'existe pas — la carte n'est pas instanciée. Voir §12.2 | §9.3 |

La couche reste **opaque dans tous les états** : ni opacité réduite, ni désaturation. L'une comme
l'autre rapprochent des couleurs joueur, et c'est précisément pendant une coupure qu'on regarde la
carte (§10.2).

**Chargement — décision.** La partie arrive **entière**, compressée, puis par deltas (cadrage §7.1) :
toutes les tuiles de la partie sont dans la source, à tous les zooms, **sans agrégation** par
cellules parentes.

**Animation de capture (§4.1) — décision.**

- **La tuile prend la couleur du joueur en entier dès qu'il y entre**, depuis le neutre — ou
  depuis la couleur de l'ancien propriétaire —, en `motion-map`, sans remplissage radial.
- **Pulsation du bord** : les côtés de la seule tuile capturée s'épaississent jusqu'à **11 dp** puis reviennent, en
  400 ms — tous, même ceux que mon territoire entoure déjà. Elle attire l'œil sans déplacer la caméra.
- **Un retour haptique léger.** C'est le seul retour perçu quand le
  téléphone est en poche et l'écran allumé dans la même seconde.
- **Jamais sur un lot.** À la reprise du réseau, ou au rejeu d'un trajet, plusieurs dizaines de
  tuiles changent d'état d'un coup : elles apparaissent **sans animation**. On n'anime que la tuile
  courante, celle sur laquelle le joueur se trouve. Animer un lot produit un feu d'artifice
  illisible et effondre le rendu sur un téléphone bas de gamme.

**États de la couche.** Vide : une partie neuve n'a aucune tuile — la couche existe, la couche
n'a aucune cellule, et la carte est simplement celle du monde ; sans territoire, rien n'est à prendre. Aucun message ; le vide est
l'état de départ normal et il est explicite par lui-même. Chargement : voir §13.2. Erreur de
chargement : la couche conserve les dernières données connues et le bandeau réseau
prend le relais — ne jamais vider la couche sur une erreur, on effacerait un territoire qui existe.

### 3.4 Marqueur du joueur, et les autres

**Rôle.** Situer le joueur ; situer les autres uniquement via leur territoire (§5.2, §7.5).

- **Le joueur** : un **modèle en volume de la scène**, la capsule de l'identité. Il **ne suit pas le cap** et tourne
  avec la caméra quand la carte pivote. Le décor est en volume mais muet : le marqueur est la
  seule chose vivante, et c'est ce qui en fait un jeu et pas une carte.
  **Spécification complète du modèle en §3.4.1.**
- **Les autres joueurs** : **il n'y a pas de pastille de position.** Le cadrage est net : aucune
  position n'est jamais diffusée (§7.5). **Dans les listes** (participants, flux, classement), un joueur est
  un **hexagone** rempli de sa couleur, **bordé de 1 dp** de cette couleur assombrie en clair, éclaircie en
  sombre (§3.3) : quatre des dix se perdent sans lui sur `surface` (§3.1). **Aucun marqueur d'autre joueur n'apparaît sur la carte.**

#### 3.4.1 Le modèle du marqueur — spécification

Le rendu SVG de référence est dans `03-identite-visuelle.md` §1.6.

**Silhouette.** Une **capsule verticale posée sur sa pointe arrondie**, proportions **1 : 1,7**
(largeur : hauteur). Aucun membre, aucun visage, aucune articulation — **rien à animer, donc rien
qui puisse mal s'animer**. Elle **flotte** à 0,09 fois sa hauteur au-dessus du sol, **immobile au
repos** : une animation continue imposerait le rendu continu, qui ajoute 70 % à la consommation de
l'écran de jeu, pour 10 % admis (essai 3). Le flottement remplace la marche : c'est ce qui
permet de suivre les coordonnées GPS sans jamais avoir à poser un pied. Elle est **penchée vers
l'arrière, toujours face à la caméra** : vue d'en haut, à l'inclinaison de la carte, elle paraîtrait
trapue. Les proportions et la répartition ci-dessous sont celles
qu'on voit à l'écran.

**Budget et matériau.**

| Aspect | Valeur |
|---|---|
| Triangles | **320 à 400**, une seule mesh fermée |
| Ombrage | **deux tons peints par son shader** — sans ombrage, un objet en volume se lit comme un autocollant ; aucun spéculaire, aucune normal map |
| Contour | **deux coques inversées intégrées** — *backface hull* : copies agrandies de la mesh, normales inversées. La première donne un **liseré `#1A1D18`**, de 3 % de la hauteur ; la seconde, plus grande, un **contour `#FDFBF6`** autour du premier, presque deux fois plus large. Les mêmes dans les deux modes |
| Ombre portée | **aucune** |
| Taille | ≈ 83 dp de haut à l'écran, à l'inclinaison de la carte |
| Disque de contact | un disque posé au sol, vu à l'angle de la caméra, donc presque rond, en partie caché par le corps ; `#1A1D18` à **18 %**, **sans flou**, 36 dp de large |

Le contour par *backface hull* est indépendant de l'éclairage de la scène : c'est ce qui donne le
trait dessiné de la direction, et c'est ce qui rend le marqueur lisible sur n'importe quel fond.
Les deux coques triplent le nombre de triangles rendus — indolore à ce budget, à surveiller si le modèle
se complexifie.

**Répartition de la couleur joueur.**

| Zone | Traitement |
|---|---|
| **Corps entier** | **couleur du joueur** |
| Flanc droit | la même, assombrie : le second ton peint |
| Reflet | un trait `#FDFBF6` vertical, en haut à gauche |

**Pourquoi un contour crème.** Le joueur se tient presque toujours **sur sa propre tuile, donc sur sa
propre couleur** : du corps au sol, le contraste n'est que de 1,6:1. C'est le contour crème, doublé du
liseré sombre, qui détache le personnage : cette rupture ne dépend ni de la couleur du joueur ni du mode.
**Il ne se retire ni ne s'amincit** sans revoir la couleur du corps.

**Le personnage n'a jamais de socle** : ni hexagone sous lui, ni pion posé. Il se promène.

**Lisibilité à 40 px** — trois mécanismes, tous indépendants de la teinte : le contour crème, le liseré
sombre continu et le disque de contact. La silhouette se distingue **à la forme avant même la couleur**.

**Teinture.** Le modèle est teinté **par instance**, par remplacement de la couleur de base du
matériau du corps. Un seul fichier suffit.

**Point d'ancrage pour la personnalisation post-MVP.** Le sommet de la capsule est **plat sur 6 px
de diamètre** — imperceptible à l'œil, mais c'est une surface d'appui. Un accessoire futur
(chapeau, casque) s'y fixe par un nœud nommé **`socket_top`** dans le prefab du marqueur, sans retoucher la mesh
de base. Le prévoir maintenant coûte une face ; le rétrofitter coûterait le modèle entier.
**Rien d'autre n'est livré au MVP** — aucun accessoire, aucun sélecteur.

---

## 4. Écran Connexion

**Rôle.** Authentifier via Google SSO uniquement, puis, à la première connexion, faire choisir le
pseudo définitif (§12.1, §5.1).

**Contenu et ergonomie.** Une page verte, bord à bord, sur `page`. **Tout ce qui s'y écrit est en `on-frame`**, liens et
messages compris ; un message d'erreur ou d'avertissement y garde son glyphe (§1.8), en `#F5C77E`. Ni
`danger`, ni `on-surface-muted` : ils n'y font pas 2:1.

| Élément | Position | Taille |
|---|---|---|
| **Relief** — des courbes de niveau, éclairées en haut à gauche, dont le signe est le sommet | Toute la moitié haute ; il s'aplatit sous le nom | Sommet à 58 % de la largeur et 31 % de la hauteur |
| **Signe** | Au sommet du relief, `#FDFBF6` ; `accent` en sombre | 52 % de la largeur, 25 % de la hauteur au plus |
| **Logotype « Arpendo »** | Au-dessus du bouton, aligné à gauche, à la même place dans tous les états (§2.1) | Toute la largeur, marges déduites |
| Accroche « prends du terrain » | Sous le nom, `space-2` d'écart ; un message prend sa place (§2.1) | `type-body` |
| Bouton **« Se connecter avec Google »** | **Bande basse**, pleine largeur | 58 dp de haut |
| « En te connectant, tu acceptes les conditions d'utilisation. » | Sous le bouton, `type-label`, lisible dans tous les états du bouton ; ce n'est pas un lien | — |
| Liens « Confidentialité » · « CGU » | Dessous, soulignés, à gauche | `type-label`, 48 dp de haut chacun |

Le bouton d'authentification est en bande basse parce que c'est la seule action de l'écran et
qu'elle est fréquente à la réinstallation. Les liens juridiques sont obligatoires (§13.12) et
volontairement discrets.

**La place du signe.** Une fois connecté, on voit le signe **de tout près** : son hexagone plein porte le titre
de la page, son anneau tramé et son œuf séparent les zones. Aucune ligne droite, aucune forme qui ne
vienne de lui. **Il a une seule taille et une seule place sur le pseudo, l'Accueil et la couleur : d'une page
à l'autre, il ne bouge pas.** La trame est faite de points hexagonaux ; elle ne porte aucune information.
**À 200 %**, un titre prend deux lignes : le signe descend de ce qu'il faut pour le porter, du même écart sur les trois
pages. Tout ce qui est sous lui défile, bouton compris.
L'attente (§2.1) et la mise à jour obligatoire (§11.2) reprennent la page Connexion.

| Repère du signe vu de près | Place |
|---|---|
| Échelle | Une unité du tracé `signe-arpendo.svg` vaut 2,2 % de la hauteur de l'écran |
| Centre de l'hexagone | À 42 % de la largeur, 12 % de la hauteur **au-dessus** du bord haut |
| Pointe basse de l'hexagone · bas de l'anneau · bas de l'œuf | À 21 %, 33 % et 59 % de la hauteur |
| Haut de la ligne du pseudo | À 35,5 % de la hauteur |

 Les ressources sont
décrites dans `03-identite-visuelle.md` §1.5.

**États du bouton de connexion.**

| État | Rendu |
|---|---|
| Normal | Bouton officiel Google, libellé « Se connecter avec Google » |
| Chargement | Libellé remplacé par un indicateur, bouton **désactivé**, le reste de l'écran reste actif |
| Erreur — annulation par l'utilisateur | Retour au normal, **aucun message** : il a annulé, il le sait |
| Erreur — réseau | Bandeau priorité 6, bouton réactivé |
| Erreur — refus serveur (compte `banned`, §12.6) | Modale : « Ce compte ne peut plus accéder au jeu. » + « Fermer ». Aucun détail, aucun recours dans l'app |
| Erreur — serveur ou Google injoignable, réseau présent | Message à la place de l'accroche (§2.1) : « Le serveur ne répond pas. » Bouton réactivé |
| Erreur — toute autre, dont aucun compte Google sur le téléphone | Message à la place de l'accroche (§2.1) : « La connexion a échoué. Réessaie. » Bouton réactivé |
| Hors ligne | Bouton désactivé + bandeau priorité 6, aucun message en ligne. Tenter une authentification hors ligne échoue toujours |
| Session perdue constatée au démarrage | Bandeau priorité 4, sans action, retiré dès que le joueur touche le bouton ; bouton normal. Hors ligne, la ligne ci-dessus prend sa place, et le bandeau revient avec le réseau |
| Vide, désactivé | Sans objet |

### 4.1 Choix du pseudo — première connexion uniquement

**Rôle.** Le pseudo est unique mondialement et **définitivement immuable** (§5.1). Les garde-fous
sont exigés par le cadrage, pas optionnels.

**Ergonomie.** Une page (pas une modale) : c'est une étape du parcours d'inscription, pas une
digression, et le clavier occupera le bas de l'écran. **Le pseudo s'écrit en très grand, entre l'anneau et
l'œuf du signe, à la même hauteur clavier ouvert ou fermé.** Le bouton d'action est en bas, ou collé
au-dessus du clavier.

| Élément | Spécification |
|---|---|
| Titre | « Choisis ton pseudo » — `type-display`, sur l'hexagone du signe |
| Champ | Le pseudo en `type-hero` sur un trait de 3 dp (§1.9) ; sa taille diminue pour que 16 caractères tiennent sur la ligne. Autofocus, sans majuscule automatique |
| Sous le champ | **« Définitif »**, précédé d'un cadenas, `type-label`, `on-surface-muted` |
| Bouton | « Continuer » — pleine largeur, désactivé tant que le pseudo n'est pas valide **et** disponible |

**« Définitif » est toujours visible quand « Continuer » est actif** : on ne garde pas un pseudo sans l'avoir
eu sous les yeux. C'est le seul avertissement : il n'y a pas d'étape de confirmation (cadrage §5.1). « Continuer » réserve le pseudo aussitôt.

**États du champ.** L'icône est au bout de la ligne. Un message prend la place de « Définitif », qui revient
quand le message disparaît :

| État | Icône | Message |
|---|---|---|
| Vide (départ) | — | « 3 à 16 caractères, lettres, chiffres, tiret et souligné. » |
| Saisie en cours (< 400 ms d'inactivité) | — | Message d'aide maintenu |
| Vérification | indicateur | « Vérification… » |
| Format invalide | ✕ `danger` | « Pas de *é* dans un pseudo. » / « Il faut au moins 3 caractères. » |
| Refusé par le filtre | ✕ `danger` | « Ce pseudo n'est pas autorisé. » — **jamais de détail**, sinon le filtre devient un jeu |
| Déjà pris | ✕ `danger` | « *Alex* est déjà pris. » |
| Disponible | ✓ `accent` | Aucun : la coche suffit. Le lecteur d'écran annonce « *Alex* est disponible ». `accent`, jamais `#007559` : c'est la couleur joueur n° 5 (§1.5) |
| Erreur réseau | ⚠ `warning` | « Le serveur ne répond pas. » + « Réessayer », bouton secondaire (§1.9) de la largeur du champ, à `space-3` sous le message |
| Hors ligne | ⚠ `warning`, sauf champ vide | « Ton pseudo sera vérifié au retour du réseau. » si le format est valide, sinon le message d'aide. Bouton « Continuer » désactivé — on ne peut pas réserver un pseudo unique hors ligne |

La vérification de disponibilité (§5.1) est déclenchée **400 ms après la dernière frappe**, jamais
à chaque caractère.

---

## 5. Écran Accueil

> **Un seul écran, deux blocs.** Créer et Rejoindre ne sont pas deux feuilles : ce sont **deux
> blocs de cet écran**, collés en bas, spécifiés en §5.1 et §5.2. Le minimalisme visé porte sur le **nombre de
> pages**, pas sur la densité d'une page.

**Rôle.** Rejoindre une partie existante ou en créer une. Visible uniquement si aucune partie
n'est active (§8.3).

**Ergonomie**, de haut en bas :

| Élément | Position | Taille de cible |
|---|---|---|
| Nom **« Arpendo »** et accroche « prends du terrain » | En haut à gauche, sur l'hexagone du signe (§4) | — |
| Icône **Paramètres** | En haut à droite, sur l'hexagone | 48 dp |
| **Bloc « Rejoindre une partie »** — champ du code et sa flèche | Bas de l'écran (§5.2) | 60 / 66 dp |
| **Bloc « Créer ta partie »** — curseur de durée et sa flèche | Juste dessous (§5.1) | 60 / 66 dp |

**Rejoindre est au-dessus de Créer**, et c'est délibéré : un joueur qui arrive avec un code n'a rien à
chercher. Les deux blocs se ressemblent — un titre, un réglage, une flèche — pour qu'on lise un choix entre
deux gestes. Aucun « ou » entre eux.

**Le comportement au clavier.** L'Accueil est un **écran de fond** qui porte un champ de saisie dans sa
moitié basse, avec un curseur et un second bouton en dessous. Ce n'est pas une feuille modale,
donc la règle du clavier du §2.3 ne suffit pas — et un clavier Android occupe environ
300 dp sur les 800 de l'écran de référence.

**Règle retenue : les blocs montent, le signe ne bouge pas.**

| Aspect | Décision |
|---|---|
| Structure | Les deux blocs, dans l'ordre, dans un défilement que le clavier raccourcit |
| À l'ouverture du clavier | Le bloc **Rejoindre** est amené en vue, champ **et** bouton visibles ensemble — un champ visible dont le bouton ne l'est pas est le défaut du §2.3 |
| Rembourrage bas | Hauteur du clavier **et** de la barre de gestes, comme au §2.3 |
| Le signe, le nom, l'accroche | **Ne bougent pas.** Le bloc Rejoindre passe devant l'œuf du signe, un simple fond |
| Le bloc **Créer** | Reste en place dans le flux, atteignable par défilement clavier ouvert. **Il ne remonte pas** au-dessus du clavier : deux actions concurrentes à portée du pouce pendant une saisie, c'est une erreur de tap |
| À la fermeture du clavier | Retour à la disposition de repos, sans saut : `motion-base` |

**Pourquoi pas la solution du §4.1** (champ en bande médiane haute, bouton collé au-dessus du
clavier) : l'écran pseudo ne porte **qu'une** action, donc coller son bouton au clavier est sans
ambiguïté. L'Accueil en porte **deux**, dont une irréversible ; les coller ensemble au-dessus du
clavier les met à un pouce l'une de l'autre.

**Un message d'échec fait monter de sa hauteur ce qui est au-dessus de lui** (§5.1, §5.2) ; le signe, le nom et l'accroche ne bougent
pas.

**Aucun lien juridique sur cet écran.** La politique de confidentialité et les conditions
d'utilisation vivent sur l'écran Connexion (§4) et dans la modale Paramètres (§8) — deux endroits
suffisent.

**États de l'écran.** Normal : ci-dessus. Vide, désactivé : sans objet. Chargement : sans objet, on
n'arrive ici qu'après avoir su qu'aucune partie n'est active. Erreur / hors ligne : les deux
actions restent **actives** ; l'échec se manifeste au moment de l'action, avec un message précis,
plutôt que par deux boutons grisés sans explication.

> **Aucun des deux boutons n'est jamais grisé pour cause de réseau.** Un bouton désactivé n'apprend
> rien : il laisse le joueur chercher ce qu'il a mal fait. L'échec se dit au moment de l'action,
> avec son motif. Les états de §5.1 et §5.2 appliquent cette règle.

### 5.1 Bloc « Créer ta partie »

**Rôle.** Choisir la durée, qui fige tout le reste : `ends_at` et le verrou de vol (§8.2, §4.2).

**Contenu.**

- Titre de bloc « Créer ta partie », `type-headline`, et **la durée choisie** en `type-display` au bout de
  la même ligne.
- **Sélecteur de durée à 8 paliers fixes** — voir ci-dessous.
- **La fin de la partie**, qui se met à jour avec la durée : *« fin demain, 11 h 42 »*, en `type-body`,
  `on-surface-muted`. Le jour s'écrit « aujourd'hui », « demain », sinon la date : *« fin le 14 août, 18 h 42 »*.
- Bouton flèche (§1.9), à droite de cette ligne, nommé « Créer la partie » au lecteur d'écran.

Le verrou de vol, que la durée fixe aussi, n'est pas annoncé ici : il s'explique au moment où il joue
(§7.3).

**Le sélecteur de durée — un curseur à huit crans.**

**Ce qu'un curseur doit compenser ici.** Les huit valeurs — 30 min / 1 h / 2 h / 4 h / 24 h / 48 h /
1 semaine / 1 mois — sont **discrètes et non linéaires** : entre deux crans, l'écart va de trente
minutes à vingt-deux jours. Un rail continu suggère un continuum qui n'existe pas, et huit crans
sur 320 dp donnent des zones d'environ 45 dp, donc un geste de glissement peu précis. Quatre règles
rendent le curseur aussi sûr qu'une grille de puces :

| Règle | Valeur |
|---|---|
| **Zone tactile de la poignée** | **48 × 48 dp**, quelle que soit la taille dessinée. La poignée visible est un hexagone de 34 × 39 dp ; sa zone de saisie est étendue autour du dessin, ce que le §1.4 autorise explicitement |
| **Hauteur de la ligne du curseur** | **48 dp au minimum**, rail compris. C'est la ligne entière qui est saisissable, pas seulement la poignée |
| **Aimantation stricte** | Le curseur **ne prend que les huit valeurs**. Aucune position intermédiaire n'existe, ni pendant le glissement ni après le relâchement |
| **Tap sur le rail** | Un tap n'importe où sur le rail saute au cran le plus proche. C'est ce qui rend les huit valeurs atteignables **sans glisser**, et donc ce qui remplace vraiment la grille |

**Deux éléments de lecture, non négociables** — sans eux le curseur redevient un objet imprécis :

1. **Les huit crans sont dessinés** sur le rail, en points ; la partie parcourue du rail est en `accent`.
   C'est ce qui dit que les valeurs sont discrètes.
2. **La valeur courante est affichée en clair**, en `type-display`, au-dessus du rail, au bout de la ligne
   du titre. **C'est elle qui porte l'information, pas la position de la poignée.**

**Accessibilité.** Le composant expose une sémantique de curseur **à valeurs discrètes**, avec la
valeur courante annoncée sous forme de texte (« 24 heures »), pas d'index. Les huit valeurs sont
atteignables au clavier et aux services d'accessibilité.

**Le risque résiduel, assumé.** Glisser d'un cran à l'autre reste moins précis que taper une puce,
et l'écart entre « 48 h » et « 1 semaine » est de cinq jours. **C'est l'affichage en clair de la
valeur courante qui rattrape ce risque** : le joueur lit ce qu'il a choisi avant de valider, et
la ligne du dessous lui donne la fin de la partie.

**États.** Normal : un palier présélectionné — **« 24 h »**, la valeur médiane et le cas d'usage
décrit au §2 du cadrage (des joueurs à distance qui ne se croisent pas). Chargement : après le tap
sur la flèche, le bouton passe en indicateur et l'écran reste en place — on ne quitte
pas un écran sur une action non confirmée. Erreur réseau : « Le serveur ne répond pas. » sous le
bouton, qui redevient actif. La durée choisie est conservée. Hors ligne : le bouton **reste
actif** ; au tap, il passe en indicateur, échoue, et le message « Pas de réseau. La partie n'est
pas créée. » s'affiche sous le bouton, qui redevient actif. La durée choisie est conservée. Vide :
sans objet.

### 5.2 Bloc « Rejoindre une partie »

**Contenu.** Titre de bloc « Rejoindre une partie », `type-headline` · champ du code (§1.7, §1.9), avec six
traits et une icône « coller » · bouton flèche emboîté, nommé « Rejoindre » au lecteur d'écran.

**Le champ code est le premier élément tappable de l'écran.** Un joueur qui arrive avec un code
n'a rien à chercher.

**États du champ.**

| État | Message |
|---|---|
| Vide | Aucun message : les six traits le disent. Flèche éteinte |
| Incomplet | Bouton désactivé, aucun message — inutile de gronder quelqu'un qui est en train de taper |
| Complet | Bouton actif |
| Vérification | Bouton en indicateur |
| Code inconnu | « Ce code n'existe pas. » |
| Partie terminée | « Cette partie est terminée. » |
| Partie complète (10 joueurs) | « Cette partie a déjà 10 joueurs. » |
| Déjà dans une partie | « Tu es déjà dans une partie. » — cas de course : ne peut se produire que sur deux appareils |
| Erreur réseau | « Le serveur ne répond pas. » sous le bouton, qui redevient actif. Le code saisi est conservé |
| Hors ligne | Bouton **actif**. Au tap : indicateur, échec, puis « Pas de réseau. Le code n'est pas vérifié. » sous le champ. Le code saisi est conservé |

Quatre messages d'échec distincts, pas un seul générique. Un code refusé sans motif conduit le
joueur à le retaper indéfiniment.

### 5.3 Choix de la couleur

**Rôle.** Étape commune à la création et à la participation (§5.2). La couleur se choisit au
moment d'entrer dans une partie, pas à la création du compte.

**Forme.** Une page. Titre sur l'hexagone du signe ; dessous, entre l'anneau et l'œuf, **un vrai morceau
de carte** avec trois tuiles à la couleur choisie ; dessous, les dix couleurs ; en bas, le bouton. Le retour
Android ramène à l'Accueil, rien n'est créé ni rejoint. Le signe garde sa couleur : seule la carte change.

**Ergonomie.** Dix hexagones **en quinconce, cinq et cinq**, avec une tranche (§1.3). Largeur : 12,9 % de
l'écran, **48 dp au moins et 62 au plus** ; écart de 8 à 12 dp. À 360 dp, les deux rangs font 300 dp de
large et tiennent dans les 320 disponibles.

**États d'une couleur.**

| État | Rendu |
|---|---|
| Disponible | Hexagone plein, sur sa tranche plus sombre, qui lui tient lieu de contour |
| **Choisie** | Contour de 3 dp `on-surface`, écarté de l'hexagone, **+ coche** au centre (§1.5) — jamais la couleur seule |
| **Prise** | Hexagone **rayé en diagonale**, sans tranche, non tappable, annoncé comme désactivé |
| Chargement | Indicateur (§13.2) pendant la lecture des couleurs libres |
| Erreur | « Les couleurs disponibles ne sont pas arrivées. » + « Réessayer » |

**Aperçu.** Le morceau de carte montre ce que le joueur va réellement voir, ce qu'un hexagone isolé ne fait
pas — deux couleurs proches se comparent mieux sur un vrai territoire, avec ses toits, son sol et ses rues. Avant tout choix, ses trois
tuiles sont libres.

**Textes.** Titre « Choisis ta couleur » · bouton **« Suivant »** quand l'avertissement suit (§6),
**« Jouer »** quand le compte l'a déjà accepté. Les deux gardent la même place et la même forme. **C'est
« Jouer », sur l'une ou l'autre page, qui crée la partie ou la rejoint, en un seul envoi** : lui seul fait
entrer. Les flèches de l'Accueil ne font que vérifier : que le joueur n'a pas déjà une partie, que le code
existe et quelles couleurs restent (§5.1, §5.2).

**Serveur injoignable à la validation.** « Le serveur ne répond pas. » s'affiche au-dessus de « Jouer »,
qui redevient actif. Sur « Lève la tête », il tient dans l'écart entre les règles et le bouton : le titre ne bouge pas. La page reste ouverte, la couleur choisie est conservée.

**Deux cas de course, et ce sont deux cas distincts.** Le serveur est autoritaire, le client ne
réserve rien : entre l'affichage des couleurs et la validation, l'état peut avoir changé.

| Ce qui a changé | Ce qui s'affiche | Où l'on se retrouve |
|---|---|---|
| **Ma couleur a été prise, d'autres restent libres** — le cas courant, deux joueurs qui rejoignent depuis le même canapé | La couleur concernée passe en **Prise** avec sa transition `motion-fast`, un message sous les dix couleurs : *« Cette couleur vient d'être prise. Choisis-en une autre. »*, et le bouton redevient **inactif** | **Sur la page des couleurs** — « Lève la tête » y ramène —, rafraîchie ; aucun choix n'est fait à ma place |
| **Toutes les couleurs sont prises** — la partie est pleine, donc à 10 joueurs | « Cette partie a déjà 10 joueurs. » | Retour à l'Accueil, sous le champ du code |

**Aucune couleur n'est présélectionnée à ma place** dans le premier cas. Choisir pour le joueur
au moment où on lui retire son choix est la manière la plus sûre de lui faire valider une couleur
qu'il n'a pas voulue — et `color_id` est fixe pour toute la partie (§3.1).

**Les couleurs sont rafraîchies à l'ouverture de la page et au retour au premier plan**, jamais en
souscription continue : une couleur qui s'éteint sous le doigt au moment du tap est pire que
l'échec à la validation.

---

## 6. Entrée en partie — l'avertissement de sécurité

**Rôle.** Avertir sur la conduite dans la rue, au dernier moment avant de jouer.

**Ordre retenu — décision (§15, point 10).** Couleur → **« Lève la tête »** → carte. L'avertissement est la
dernière chose lue avant la rue, et son bouton est celui qui fait entrer dans la partie : on ne joue pas
sans l'avoir sous les yeux.

**Forme.** **Une page verte**, avec sa propre image, **l'horizon** : le terrain de la Connexion (§4) vu debout et
de côté, l'hexagone du signe en soleil, trois collines et un village. Au premier coup d'œil, on ne la confond ni
avec la Connexion, ni avec l'Accueil. L'image est un décor, muet pour le lecteur d'écran.

| Aspect | Décision |
|---|---|
| Place | Du haut de l'écran, sous la barre d'état, à 3 % de la hauteur au-dessus du titre. **Aucun texte ne passe dessus** |
| Quand la place manque | Elle se rogne sans se déformer : le ciel, le soleil et les collines se centrent, le village tient au bas |
| Ciel | `on-frame-muted` en clair, `surface-dim` en sombre |
| Soleil, qui est la lune en sombre | `#FDFBF6` en clair, `accent` en sombre |
| Collines, de la plus lointaine à la plus proche | `page` à 56, 74 et 88 %, mêlé d'`on-frame-muted`. Jamais sur la carte : celle du milieu approche l'émeraude (§3.1) |
| Village | `page` ; fenêtres à la teinte de la colline du milieu en clair, `accent` en sombre |
| Barre d'état du système | Heure et icônes foncées en clair, où le ciel est pâle ; elles redeviennent claires en quittant la page |

> **Titre** — « Lève la tête », en `type-hero`, sur deux lignes
> **Deux règles**, une icône chacune — « Jamais au volant » · « Jamais dans un lieu privé »
> **Action** — « Jouer »
> **Lien** — « Conditions d'utilisation », sous le bouton

Le §16 du cadrage exige cet avertissement ; son texte est arrêté ici. Les écoles et les lieux de soin,
qu'il ne nomme plus, sont nommés par les conditions d'utilisation.

**Fréquence.** **Une fois par compte** : il est accepté dès que « Jouer » est touché sur cette page, que
l'entrée réussisse ou non. L'avoir seulement vu ne suffit pas. Cet avertissement porte sur la personne et sa
conduite dans la rue, pas sur une partie donnée. Le répéter à chaque entrée le transformerait en obstacle à
balayer, ce qui détruirait sa fonction. Aux parties suivantes, la page des couleurs mène droit à la carte,
et son bouton dit « Jouer » (§5.3).

### 6.1 La visibilité des zones — portée par les documents juridiques

**Aucune modale n'annonce ce que les autres joueurs voient.** L'information vit dans les conditions
d'utilisation et la politique de confidentialité, pas dans le parcours d'entrée en partie. Trois
obligations en découlent :

1. **Le cadrage §16 exige une mention explicite dans les documents juridiques**, pas à l'entrée en
   partie.
2. **La politique de confidentialité et les CGU (cadrage §13.12) couvrent explicitement deux
   choses** : que les autres joueurs voient **les zones capturées**, et qu'ils voient **le moment**
   de la capture.
3. **Le lien « Conditions d'utilisation » de « Lève la tête » est le seul chemin
   d'information dans le parcours.** Il n'est pas décoratif et ne peut pas être retiré.

**Ce que ça coûte, et qui est assumé.** Le §4.4 — le départ définitif qui neutralise ses tuiles —
existe pour le joueur qui perd confiance dans le groupe. Un joueur qui n'a jamais lu les CGU
ignorera que ses zones sont visibles, donc ne pensera pas à s'en servir. Rien dans l'interface ne le
compense : la liste des joueurs dit de quand date une capture (§7.4), sans l'expliquer.

**États.** Normal. Chargement : « Jouer » en indicateur. Erreurs : celles du §5.3. **On n'entre pas dans la
partie sans passer par cette page** ; le retour Android ramène aux couleurs, et elle réapparaît ensuite tant
que « Jouer » n'a pas été touché.

---

## 7. Écran Jeu

Écran central. La carte est **le jeu** et **la surface tactile principale**. Toute la conception
qui suit découle de là : chaque contrôle posé sur la carte vole des pixels et des gestes.

### 7.0 Inventaire des éléments persistants — et ce qui a été retiré

| Élément | Position | Persistant ? |
|---|---|---|
| **Cadre** (couleur et score en haut à gauche, temps en haut à droite, attribution en bas) | Haut et bas, coins rentrants | Oui — **une surface d'affichage, pas un contrôle** (§7.1) |
| Bandeau | Sous le cadre du haut | Conditionnel, un seul (§2.4) |
| **Nouvelles** | Bas gauche, au-dessus du cadre du bas | Non — cinq au plus, 8 s chacune, **inertes** (§7.2.1) |
| Bouton « Recentrer » | En haut à droite de « Partie » | **Conditionnel** — visible ⇔ caméra libre ou carte tournée (§7.3) |
| **Bouton « Partie »** | Bas droite | Oui — ouvre la feuille Partie (§7.4) |
| **Attribution Mapbox** — logo, « © Mapbox », « © OpenStreetMap », « Improve this map » | Dans le cadre du bas, centrée | Oui, dès que la carte est ouverte — **mention légale, pas un contrôle du jeu** |
| Carte | Tout le reste | Oui |

**Un bouton permanent au-dessus de la carte, et un second conditionnel. C'est un plafond, pas un état de
fait.** Le cadre et les nouvelles n'entrent pas dans ce compte : ils ne consomment aucun geste.
L'attribution Mapbox non plus : ses trois liens sont une obligation légale, pas une fonction du jeu. Sur
360 dp de large, une colonne de boutons intercepte les gestes de déplacement de la carte — exactement le
geste dont dépend le mode caméra libre (§7.3). Tout ce qui pourrait vouloir un bouton flottant est donc logé
ailleurs :

| Fonction | Où elle vit |
|---|---|
| Paramètres | **Bout de la bande de la feuille Partie** (§7.4) |
| Inviter | **Onglet** de la feuille Partie (§7.4) |
| Liste des joueurs | **Onglet** de la feuille Partie |
| Flux d'activité | **Nouvelles** en bas à gauche de la carte (§7.2.1), et **onglet « Activité »** de la feuille Partie |
| Quitter la partie | **Dernière ligne de la modale Paramètres** (§8) |
| Code de la partie | **Onglet Inviter uniquement** |
| Compte à rebours du verrou de vol | **Bandeau réactif** (§7.3) |
| Indicateur de vitesse | **Même bandeau réactif** (§7.3) |

**Toute fonction ajoutée plus tard passe par ce tableau, jamais par un bouton de plus.**

**L'attribution Mapbox.** Mapbox exige son logo et ces trois liens sur toute carte de son SDK. Ils
tiennent sur une ligne en `type-caption`, `on-frame`, **centrés dans le cadre du bas**, donc sur un fond
opaque (§1.5) et hors des coins arrondis (§2.3). Le logo est celui du SDK, jamais redessiné. **Rien ne
recouvre l'attribution** : ni bouton, ni nouvelle. **Feuille ouverte en partie, la carte reste visible, donc la
mention aussi** : elle ne bouge pas, tout en bas de l'écran, et la feuille se pose au-dessus d'elle. Elle reste
par-dessus le voile, celui des Paramètres comme celui d'une confirmation. Chaque lien est un nœud distinct pour le lecteur
d'écran ; sa zone tactile est l'exception du §1.4.

**Aux grandes tailles de police**, l'attribution passe sur plusieurs lignes : le cadre du bas grandit, les
nouvelles et les deux boutons remontent d'autant.

### 7.1 Header — le cadre

**Rôle.** Porter en permanence l'état du joueur. Absent du §15 du cadrage, mais rendu nécessaire
par §4.1 (score à l'instant T), §8.2 (timer) et §5.2 (identité visuelle du joueur).

**On regarde la ville par une fenêtre.** Un cadre `frame` entoure la carte en haut et en bas ; ses coins
sont tournés vers l'intérieur (`corner-frame`). En haut, il descend plus bas aux deux bouts, pour porter le
score et le temps, et laisse la carte remonter entre eux.

| Partie du cadre | Contenu | Hauteur |
|---|---|---|
| Ligne du haut | La barre d'état du système, si elle est visible | **28 dp, ou la zone sûre du haut si elle est plus grande** |
| **À gauche** | Hexagone à la couleur du joueur, bordé de crème · **« 124 »** en `type-display` · sous lui **« 12 400 pts »** en `type-label`, `on-frame-muted` | 48 / 58 dp sous la ligne du haut |
| **À droite** | Horloge, `on-frame-muted` · temps restant, `type-timer` | Idem |
| Bas | Attribution Mapbox (§7.0) | **66 / 72 dp, ou la zone sûre du bas plus 40 dp si c'est davantage** |

En sombre, un fin bord `frame-edge` de 1 dp sépare le cadre de la carte : sans lui, les deux ont la même
clarté.

**Les cotes « du bas » de l'écran Jeu valent pour ces hauteurs** : quand le cadre grandit, pour une encoche, une
barre système ou une grande police, les boutons et les nouvelles suivent son bord.

**Chaque partie épouse son contenu, donc rien ne dérive.** Celle de gauche grandit vers la droite, celle de
droite vers la gauche, et l'écart entre elles est de la carte. Un score centré se décalerait à chaque
chiffre gagné ou perdu, et à chaque format du temps restant.

**L'unité du nombre est l'hexagone dessiné à côté de lui.** « ⬢ 124 » se lit comme une possession, donc
comme quelque chose qui se perd ; le mot « hex » ne s'écrit pas.

**Le cadre ne porte aucune cible tactile**, attribution exceptée. Il laisse passer le glissement de la
carte, **et il reste dans l'arbre d'accessibilité** : « 124 hexagones, 12 400 points », « Temps restant :
2 jours et 4 heures ». L'accès aux Paramètres passe par la bande de la feuille Partie (§7.4).

**Le score vivant — traitement (§4.1).** Le cadrage exige que l'interface montre que le score est
*vivant*, pas *acquis*, sinon la baisse passera pour un bug. Quatre décisions, aucune décorative :

1. **Le nombre d'hexagones est affiché avant les points, plus grand qu'eux, et jamais séparément.** C'est
   le levier principal. « 12 400 points » se lit comme un cumul acquis ; « ⬢ 124 » se lit comme une
   possession, et une possession, ça se perd.
2. **Hausse et baisse ont exactement le même traitement.** Même durée, même emplacement, même
   taille. Un delta discret à la baisse enseignerait que la baisse est anormale.
3. **La pastille de delta s'affiche au-dessus du personnage**, là où le joueur regarde, à chaque variation,
   pendant 3 s : *« +100 »* ou *« −200 »*. C'est une petite plaque en pointe (§1.3), fond `on-surface`,
   texte `surface`, en 700. Elle ne déplace rien. **Quand le personnage est hors de l'écran**, caméra libre,
   elle s'affiche sous le score.

   Entrée : fondu plus translation de 4 dp vers le haut, `motion-fast`. Sortie : fondu,
   `motion-fast` à 75 % (§1.6).

   **La direction est portée par le signe**, jamais par la couleur : la plaque est la même dans les deux
   sens. **Aucun vert ici** : voir §1.5, sur l'absence de jeton `success`.
4. **Le bilan de retour** : au retour au premier plan après plus de 15 minutes d'absence, la même plaque
   affiche une fois, pendant 6 s : *« −4 ⬢ pendant ton absence »*, en tuiles,
   l'hexagone dessiné. C'est le moment
   exact où la baisse serait prise pour un bug — le joueur rouvre l'app et voit un chiffre plus
   petit qu'à la fermeture. Rien à cet instant, et le doute s'installe pour toute la partie.

C'est le **même composant** que le message de captures perdues du §10.3, avec un texte différent.
Si les deux sont vrais au même instant, le bilan de score passe en premier et les captures perdues
prennent le bandeau priorité 13 — la cause y est, l'effet ici.

**Le timer.** Format adaptatif, couvrant toute l'amplitude de 30 min à 1 mois :

| Restant | Format | Exemple |
|---|---|---|
| **> 7 j** | jours seuls | *« 27 j »* |
| **48 h à 7 j** | jours + heures | *« 2 j 04 h »* |
| **2 h à 48 h** | heures seules | *« 18 h »* |
| 1 h à 2 h | heures + minutes | *« 1 h 12 »* |
| 10 min à 1 h | minutes seules | *« 47 min »* |
| < 10 min | minutes + secondes, **rafraîchi à la seconde**, en `#F5C77E` (§1.5) | *« 09:47 »* |
| Écoulé | — | *« Terminée »* en attendant la clôture serveur |

Au-dessus de 10 minutes, le timer se rafraîchit **à la minute**. Un compte à rebours à la seconde
pendant un mois n'informe personne et empêche l'écran de se mettre en veille de rendu.

**Le repli aux grandes tailles de police.**

Le §1.2 exige de suivre le réglage système jusqu'à **200 %** sans troncature.

**Règle de repli.** Tant que les deux parties tiennent côte à côte avec au moins 24 dp de carte entre
elles, elles y restent. Au-delà, **elles s'empilent à gauche** : le temps passe sous le score, au même bord,
et le cadre descend d'autant. **Le nombre de tuiles
ne quitte jamais la première ligne.** Le seuil se mesure sur les métriques réelles de Lato, avec la valeur
la plus large de chaque partie ; il ne se choisit pas. À « 3 000 » et « 300 000 pts » d'un côté, « Terminée » de
l'autre, l'empilement commence à **125 %** de taille de police à 360 dp de large, **129 %** à 411 dp et **159 %** à
461 dp (mesuré le 31 décembre 2026 dans Unity, à 1 px par dp, #214 ; à 2,34 px par dp, l'arrondi au pixel le
déplace de moins de trois points).

**Deux choses que ce repli refuse de faire, et pourquoi.**

1. **Aucune mise à l'échelle, aucune réduction de taille.** Rapetisser le texte pour le faire entrer
   annule le réglage d'accessibilité que l'utilisateur a délibérément posé, et franchit le plancher
   de 12 dp du §1.2. C'est la solution la plus simple à coder et la seule qui soit inacceptable.
2. **L'hexagone et « pts » ne disparaissent pas.** Ils disent ce que comptent les deux nombres.

**États du cadre.** Normal : ci-dessus. Chargement (première entrée, score non encore reçu) :
« — », « — pts », **jamais 0** — un zéro affiché est une information fausse. Erreur / hors ligne :
les valeurs restent affichées, le score figé, le temps restant qui continue, et le bandeau porte l'explication ; le cadre ne devient
jamais gris, il n'y a rien de faux dedans, juste du périmé. Vide, désactivé : sans objet.

### 7.2 Contrôles flottants sur la carte

Deux hexagones posés sur la carte, fond `surface` en clair et `accent` en sombre, icône en `accent` et en
`on-accent`, contour de 2 dp en `frame`. **Ils s'emboîtent comme deux tuiles voisines, sans se toucher.**

**Bouton « Partie ».** 86 × 99 dp, une icône et le mot « Partie » en 700, à 58 dp du bord droit et à
57 / 62 dp du bas : sa pointe mord sur le cadre, jamais sur l'attribution. Il ouvre la feuille (§7.4) et
reste actionnable dans tous les états dégradés (§8). À 200 %, il grandit avec son mot : 104 / 118 dp de large.

**Bouton « Recentrer »** — §7.3 du cadrage.

| Aspect | Décision |
|---|---|
| Rôle | Repasser en suivi **et remettre le nord en haut**. **Sert aussi d'indicateur d'état** : visible = caméra libre **ou carte tournée**. Un élément, deux fonctions |
| Position | **En haut à droite de « Partie »**, à 12 dp du bord droit et à 133 / 138 dp du bas, plus si l'attribution Mapbox (§7.0) ou « Partie » grandit |
| Pourquoi là | Zone du pouce, côté dominant de la majorité, et il ne recouvre pas le marqueur du joueur qui est au centre |
| Taille | Hexagone de 54 × 62 dp |
| Apparition | Fondu + translation de 8 dp, `motion-base`. **Jamais un surgissement** : il apparaît pendant que le doigt est sur la carte |
| Zoom au tap | **Gardé à 14 et plus, ramené à 16 en dessous** : revenir au marqueur depuis une vue de toute la région doit remontrer les rues |

**États.** Normal : visible en caméra libre ou carte tournée. Vide/masqué : caméra en suivi,
nord en haut. Chargement : sans
objet. Erreur : sans objet. Désactivé : sans objet — s'il n'est pas actionnable, il n'est pas là.
Hors ligne : **inchangé et pleinement fonctionnel** ; le GPS est indépendant du réseau (§7.3).

**Le tap sur un hexagone ne fait rien au MVP.** C'est le geste le plus instinctif sur une carte d'hexagones colorés (« c'est à qui, ça ? »), et le seul retour prévu
sur l'appartenance d'une tuile est le bandeau de priorité 9, qui suppose d'y **marcher**
physiquement. Le besoin est réel et il est déjà enregistré : le cadrage §7.6 spécifie une modale
« Mes hexagones », reportée après le MVP.

**Il est laissé vide volontairement, et pas par oubli.** Ajouter un tap sur la carte demande de
trancher ce qu'il ouvre, ce qu'il affiche pour une tuile neutre, et comment il coexiste avec les
gestes de la carte — trois décisions pour une fonction dont le §7.6 du cadrage dit qu'elle
n'est pas nécessaire pour jouer. **Aucun geste de tap n'est donc réservé sur la couche hexagones**,
et le jour venu il n'y aura rien à défaire.

**Bascule de mode caméra — précision d'implémentation.** Le cadrage impose que ni le zoom ni la
rotation ne cassent jamais le suivi, et que seul un déplacement latéral fasse basculer en mode libre. Sur un
écran tactile, un pincement de zoom produit presque toujours une composante de déplacement
parasite. La règle appliquée est donc : **bascule en mode libre uniquement sur un glissement à un
seul doigt d'au moins 24 dp.** Tout geste à deux doigts (zoom, rotation) est ignoré pour la
bascule. Sans ce seuil, la règle du cadrage serait vraie sur le papier et fausse à l'usage.

#### 7.2.1 La pile d'activité — les nouvelles sur la carte

**Rôle.** Rendre l'activité de la partie **perceptible sans geste**, puis rendre la carte.

**Ce qui la justifie.** L'activité est le contenu qui **bouge le plus** de la partie, et le seul qui
exigerait **deux tapes** pour qu'on découvre qu'il s'est passé quelque chose s'il ne vivait que dans un
onglet. Une nouvelle vient d'elle-même ; elle ne reste pas, parce que la carte est le jeu.

| Aspect | Décision |
|---|---|
| Position | **Bas gauche**, à 12 / 14 dp du bord, 12 / 14 dp au-dessus du cadre du bas |
| Nombre | **Cinq au plus**, la plus récente en bas, à `space-1` l'une de l'autre. Une sixième chasse la plus ancienne |
| Durée | **`motion-news`, 8 s chacune**, comptées à partir de son affichage |
| Forme | Une pilule de 29 / 33 dp de haut, qui épouse son texte. **Largeur au plus : celle de l'écran, moins 152 dp et la marge gauche, sans dépasser 272** — 196 dp à 360, 245 à 411 : elle ne touche jamais « Partie » |
| Fond | `#0C2613` à **62 %** — la seule surface translucide de l'interface, mesurée au §1.5 |
| Texte | `type-news`, une ligne, dans sa forme courte (§7.4). **Si la place manque, c'est le pseudo qui se tronque**, à l'ellipse, jamais ce qui le suit |
| En tête | Un hexagone de 15 dp à la couleur du joueur, bordé de crème ; l'horloge (§1.8) quand la nouvelle parle de la partie |

**Le geste.** Une nouvelle ne se touche pas : elle est transparente au toucher, le glissement de la carte la
traverse. La même règle gouverne ce qui se touche : « Partie », « Recentrer » et les liens de l'attribution
ne gardent que le tap, et **un glissement qui démarre dessus est gagné par la carte**.

Ce qui s'est effacé se relit dans l'onglet « Activité » (§7.4) ; aucune icône ne rappelle les nouvelles
passées.

**À 200 %**, une nouvelle ne tient plus à côté de « Partie » : la pile passe au-dessus des deux boutons, sur toute la
largeur, et s'arrête à **deux nouvelles, une seule quand la seconde toucherait le personnage**.

**Accessibilité.** Le lecteur d'écran annonce chaque nouvelle à son arrivée, sans interrompre ce qu'il lit.
L'onglet « Activité » en garde le texte entier : rien n'est réservé à qui lit vite.

**Comportement.**

| Événement | Rendu |
|---|---|
| Nouvelle entrée | Elle entre en bas, en fondu `motion-base` ; les autres montent |
| **Retour dans l'application** ou au réseau, avec des entrées manquées | **Une fois, les cinq plus récentes au plus**, d'un seul bloc et sans décalage |
| Aucune entrée | Rien. Aucun état vide sur la carte |
| Feuille ouverte | Aucune nouvelle ne s'affiche ; celles qui étaient là s'effacent |
| Bandeau affiché (§2.4) | Inchangé : le bandeau est en haut, elles sont en bas. À 200 %, il peut les recouvrir ; elles se relisent dans l'onglet « Activité » |
| Animations coupées par le système | Elles paraissent et disparaissent d'un coup, après la même durée |

**États.** Normal : ci-dessus. Vide, chargement, erreur : absentes — une surcouche de carte n'est pas un
endroit où signaler une panne ; l'onglet porte le message. Désactivé : sans objet. **Hors ligne** : aucune
nouvelle n'arrive, le bandeau réseau dit l'essentiel.

#### 7.2.2 La liste entière

Elle vit dans l'onglet **« Activité »** de la feuille Partie : contenu, formats, types d'entrée et états en
§7.4.

### 7.3 Le bandeau d'explication — verrou de vol et vitesse

**Rôle.** Expliquer une action sans effet. Le cadrage justifie explicitement le compte à rebours du
verrou de vol par : *« sans lui, marcher sur une tuile adverse sans rien obtenir passera pour un
bug »* (§4.2). **Le plafond de 25 km/h (§4.3) pose exactement le même problème et n'a aucun retour
prévu par le cadrage.** Les deux sont traités par le même composant, parce qu'ils ont le même
besoin.

**Décision de forme : réactif, pas permanent.** Le compte à rebours n'est pas un indicateur affiché
en continu sur la carte. Il apparaît **au moment où le joueur subit l'effet**, et disparaît quand
l'effet cesse. Motifs :

- Le cadrage exige un compte à rebours **visible**, pas **permanent**. Un compteur affiché en
  continu est du bruit dans plus de 99 % du temps de jeu, puisqu'un joueur ne tente un vol que
  rarement.
- Il occuperait une position fixe sur la carte, donc un élément permanent de plus (§7.0).
- Affiché en permanence, il est là **tout le temps sauf** au moment où il faudrait le remarquer :
  le joueur qui marche regarde la rue, pas l'écran. Déclenché par l'événement, il peut porter un
  retour haptique et une notification, ce qu'un compteur passif ne peut pas.

**Les deux cas :**

| Cas | Déclencheur | Texte | Fin |
|---|---|---|---|
| **Verrou de vol** | Le joueur entre dans un hexagone appartenant à un autre joueur moins d'une recharge après son dernier vol **à ce joueur** — 3 min pour une partie de 4 h au plus, 5 min au-delà | **Deux lignes.** *« Cette tuile est à Alice. »* en `type-body` 700, puis *« Tu pourras la reprendre dans 1 min 12 s. »* en `type-body`, décompté à la seconde | À 0, le message se remplace 3 s par « Tu peux la reprendre. » puis disparaît |
| **Vitesse** | La vitesse, mesurée sur 30 s de déplacement net, dépasse 25 km/h **et** le joueur traverse des hexagones capturables | « Trop vite : tes pas ne comptent pas. » | Dès que la vitesse repasse sous le seuil |

Le second déclencheur est doublement conditionné : afficher « trop rapide » à un passager de train
qui traverse un désert d'hexagones neutres qu'il ne voulait pas capturer serait une nuisance. Le
message n'a de sens que quand le joueur perd réellement quelque chose.

**Calcul.** Le verrou est calculé **localement**, avec la valeur `steal_cooldown_seconds` reçue à
l'entrée en partie (§4.2) — le client applique la même règle que le serveur. La vitesse est
calculée **côté serveur** (§4.3, non négociable) ; le client reçoit un drapeau et se contente de
l'afficher. **Ce drapeau fait partie du contrat serveur** (cadrage §4.3) : un booléen dans la
réponse aux lots de positions, aucun calcul déplacé côté client, donc aucune ouverture anti-triche
(cadrage §12.5).

**États.** Normal : affiché tant que la condition tient. Vide : absent — c'est le cas dominant.
Chargement, erreur, désactivé : sans objet. **Hors ligne** : le verrou reste affiché (calcul local,
horloge locale) ; **l'indicateur de vitesse disparaît**, parce que la capture est déjà en pause pour
une autre raison et que le bandeau réseau, plus prioritaire, dit déjà l'essentiel.

### 7.4 La feuille « Partie »

**Rôle.** Réunir en un seul composant ce qui se consulte à froid pendant une partie : liste des
participants (§7.5), code de partie (§6) et liste de l'activité (§11), plus l'entrée vers la modale
Paramètres (§8), où vit le départ définitif (§4.4).

**Décision (§15, points 2 et 3) : un panneau glissant à onglets, pas des modales séparées.**

Pourquoi un panneau glissant plutôt qu'une modale plein écran : le tap sur un joueur fait glisser
la caméra vers sa dernière tuile capturée (§7.5). Une modale plein écran cacherait le résultat de
l'action qu'on vient de déclencher — il faudrait la fermer pour voir, puis la rouvrir. Le panneau, haut
de 55 % de l'écran au plus, laisse la carte visible pendant que la caméra se déplace.

Pourquoi un seul panneau à onglets plutôt que trois panneaux : ce seraient trois composants
identiques à la donnée près. Le cadrage impose l'unicité de composant pour les bandeaux (§9.3) ; le
même raisonnement s'applique ici. Et trois panneaux, c'est trois boutons flottants sur la carte.

**Anatomie.**

```
      (la carte, ses coins rentrants)
╔══════════════════════════════════════╗
║  Joueurs    Inviter    Activité    ⚙ ║  bande verte, 56 / 62 dp : elle se glisse
╠──────────────────────────────────────╣
║         (contenu de l'onglet)        ║
╚══════════════════════════════════════╝
```

**La bande.** Trois onglets en 700, `on-frame-muted` ; **l'onglet choisi se fond dans la page** : fond
`surface`, texte `on-surface`, coins hauts en `corner-frame`. Rembourrage de 13 / 17 dp de chaque côté d'un
onglet : à 360 dp, les trois onglets et l'icône tiennent sur une ligne. Aux grandes tailles de police, les
onglets passent sur plusieurs lignes de la bande, qui grandit ; aucun ne se tronque ni ne défile.

**L'entrée Paramètres est au bout de la bande**, dans un emplacement de **48 × 48 dp**, glyphe `Gear`
(§1.8). **Ce n'est pas un quatrième onglet** : elle n'a pas d'état choisi, elle n'échange pas le contenu de
la feuille, elle **ouvre la modale Paramètres** (§8). C'est la seule porte vers les Paramètres pendant une
partie, et elle est **en bande basse**, donc atteignable au pouce sans rattraper le téléphone (§1.4).

**Trois onglets, dans cet ordre : Joueurs, Inviter, Activité.** La nouvelle qui vient de tomber s'affiche
sur la carte (§7.2.1) ; **cette feuille porte ce qui se consulte à froid** — qui joue, comment inviter, ce
qui s'est passé. La feuille s'ouvre sur Joueurs.

- **Le code de partie ne vit qu'à un seul endroit, l'onglet Inviter.** Le répéter ailleurs
  le dupliquerait, avec un second bouton copier — contraire au principe DRY que le cadrage §2 pose
  explicitement.
- **« Quitter la partie » vit dans la modale Paramètres** (§8) ; le raisonnement est au pied de ce
  paragraphe.

**Ouverture.** Par le bouton « Partie » (§7.2). La carte remonte, le personnage reste au milieu de ce qui
est visible, et il n'y a pas de voile (§2.5).

**Ce que ça coûte, et il faut le dire :** le classement n'est pas lisible sans geste. Le §7.5 du
cadrage réclame un classement vivant ; il l'est, mais il se consulte. **Compensation :** le score du joueur
et le temps restant sont portés par le cadre, qui reste permanent, feuille ouverte comprise.

**Ouverture automatique (§6).** À la **toute première** entrée en partie du créateur, la feuille
s'ouvre seule sur l'onglet **Inviter**. Une seule fois, jamais à la réouverture de
l'app — sinon elle devient une nuisance quotidienne sur une partie longue.

**Aucune pastille de non-lu n'est nécessaire.** Le signal d'activité est la nouvelle elle-même (§7.2.1).
Un compteur sur un onglet aurait dit « il s'est passé quelque chose » là où elle dit **quoi**.

#### Onglet « Joueurs » (§7.5)

Une ligne par joueur, **60 à 76 dp** de haut selon l'écran, tappable en entier. **Les hexagones s'emboîtent
en quinconce**, une ligne à gauche, la suivante d'une demi-tuile à droite : la liste ressemble à la carte.
Ni en-tête, ni pied : la bande dit déjà ce qu'on regarde.

```
⬢     Alice                          312
      il y a 2 h              31 200 pts
```

| Élément | Détail |
|---|---|
| Hexagone | Une vraie tuile, à la couleur du joueur |
| Pseudo | `type-body`, 700 |
| Score | À droite : tuiles en `type-number`, et sous elles les points en `type-label` |
| Fraîcheur | Sous le pseudo, `type-label`, `on-surface-muted` : « il y a 2 h », « hier » — **obligatoire** (§7.5) |
| **Ma ligne** | Le personnage sur son hexagone, et un fond pâle à ma couleur (§1.5). Le lecteur d'écran ajoute « toi » |
| Tri | Par nombre de tuiles décroissant. Le rang n'influence **jamais** la couleur |

Le lecteur d'écran lit une ligne d'un bloc : « Alice, 312 hexagones, 31 200 points, dernière capture il y a
2 heures ».

**Interaction.** Tap sur une ligne → la feuille **se ferme** et la caméra **glisse**
(`motion-camera`, 600 ms) vers la dernière tuile capturée de ce joueur, **jamais sa position en
direct**. La caméra passe en mode libre : le bouton « Recentrer » apparaît, ce qui indique
exactement comment revenir.

**Un repère marque l'arrivée.** Pendant que la feuille redescend et que la caméra glisse, un
repère — un hexagone de 16 dp à la couleur du joueur, bordé de crème — apparaît **en fondu** (`motion-fast`) sur la tuile de
destination. Motif : un glissement de caméra seul ne relie pas l'action à son résultat — le
joueur tape une ligne, l'écran bouge, et rien ne dit que ce qu'il voit **est** ce qu'il a demandé.
Le repère à sa couleur le dit sans un mot. Il disparaît en fondu après 2 s, ou au premier geste
sur la carte.

**Arrivée de la liste.** Les lignes arrivent avec la feuille, d'un seul bloc : pas d'apparition en
cascade. La même règle vaut pour l'onglet « Activité ».

**États.**

| État | Rendu |
|---|---|
| Normal | La liste |
| **Vide** | Un seul joueur : sa ligne est affichée, suivie de « Personne d'autre pour l'instant. » et d'un bouton « Inviter » qui bascule sur l'onglet Inviter. C'est le cas normal juste après la création (§9) |
| **Vide par joueur** | Un joueur qui vient de rejoindre : « aucune capture pour l'instant » à la place de la fraîcheur. La ligne est **non tappable** — jamais de saut vers des coordonnées nulles (§7.5) |
| Chargement | Indicateur (§13.2) |
| Erreur | « La liste des joueurs n'est pas arrivée. » + « Réessayer » |
| Désactivé | Une ligne sans capture, comme ci-dessus |
| Hors ligne | Dernières valeurs connues + mention en tête de liste : *« Mis à jour il y a 6 min »* |

#### Onglet « Activité » (§11)

Liste chronologique inverse, la plus récente en haut. Chaque entrée porte **un horodatage** (§11.2). **Les
hexagones se suivent comme des pas** : l'un à gauche, le suivant à droite, reliés par un trait fin en
`outline`. Dessin : `documents/audit-visuel/`, écran `activite`.

```
⬢     Sam part, 137 tuiles libres
 \    il y a 12 min
  ⬢   Chloé rejoint la partie
 /    8 h 20
```

| Élément | Format |
|---|---|
| Hexagone | 36 × 42 dp, à la couleur du joueur cité ; en `accent`, avec une horloge, pour la partie elle-même |
| Texte | `type-body`, 700 |
| Horodatage | `type-label`, `on-surface-muted`. Relatif sous une heure : *« il y a 12 min »*. Absolu au-delà : *« 8 h 20 »* le jour même, *« Hier 18 h 42 »* |

Les **quatre** types d'entrée — les événements de structure de la partie (§11.3) —, sans point final, et leur
forme courte pour la carte (§7.2.1), où la place est comptée :

| Type | Dans l'onglet | Sur la carte |
|---|---|---|
| Arrivée | *« Chloé rejoint la partie »* | Le même |
| Départ définitif | *« Bob part, 137 tuiles libres »* — le nombre est obligatoire (§11.3) ; *« Bob part »* s'il n'en a aucune | Le même ; sous 410 dp, *« Bob part, 137 libres »* |
| Fin imminente | *« La partie se termine dans 1 heure »* / *« …dans 10 minutes »* | *« Fin dans 1 h »* / *« Fin dans 10 min »* |
| Fin de partie | *« La partie est terminée »* | *« Partie terminée »* |

**Aucune entrée ne nomme un lieu** (§11.1), et aucune ne porte de repère spatial.

**États.**

| État | Rendu |
|---|---|
| Normal | La liste entière |
| **Vide** | « Rien à relever pour l'instant. » |
| Chargement | Indicateur (§13.2) |
| Erreur | « L'activité n'est pas arrivée. » + « Réessayer ». Les entrées déjà reçues restent |
| Hors ligne | Entrées en cache + mention en tête : *« Mis à jour il y a 6 min »* |
| Désactivé | Sans objet |

#### Onglet « Inviter » (§6)

**Contenu.** Deux éléments, sans phrase d'explication :

- **Le code, un caractère par hexagone** : six tuiles vertes (`image`, tranche `#04160A` en clair, `#0B1F11`
  en sombre), en `type-mono-display`, sur un terrain d'hexagones au trait `outline`. À leur droite, une icône
  « copier ». **Toute la plaque se touche et copie le code** ; l'icône devient une coche pendant 2 s, et le
  lecteur d'écran dit « Code copié ».
- **« Partager »**, bouton d'action, avec son icône : il ouvre la feuille de partage Android.

Le lecteur d'écran lit le code lettre à lettre. Que le code reste valide pendant toute la partie (cadrage §6)
n'est plus écrit : rien, à l'écran, ne laisse croire le contraire.

**Le texte partagé.** C'est, au MVP, **le seul vecteur d'acquisition du jeu** : sans QR ni lien
profond (§6), tout nouveau joueur arrive par ce message. Il doit donc nommer le jeu, donner le code, et dire où l'installer — un
message qui ne porte qu'un code de six caractères est illisible pour qui ne connaît pas Arpendo.

> *« Rejoins ma partie sur Arpendo, le code est **K7MQ4P**.*
> *Arpendo, c'est un jeu de territoire : tu colores les hexagones où tu marches.*
> *https://play.google.com/store/apps/details?id=… »*

| Règle | Motif |
|---|---|
| **Trois lignes, pas une** | Le code seul ne dit rien à qui ne connaît pas le jeu |
| **Le code est en gras et isolé sur la première ligne** | C'est ce qu'on recopie, et beaucoup de messageries tronquent l'aperçu après la première ligne |
| **Le lien du Play Store est en clair, en dernier** | Les messageries en font un aperçu ; placé au milieu, il coupe le texte en deux |
| **Aucun émoji** | §0, règle de ton |
| **Une seule chaîne i18n, avec le code en paramètre** | Le message est un texte, pas une concaténation de morceaux traduits séparément |

Le lien profond du post-MVP (§6) **remplacera la troisième ligne** sans toucher aux deux premières
— c'est ce que garantit le module d'invitation à interface unique, et c'est ce qui évite d'avoir à
réserver quoi que ce soit aujourd'hui.

**Pas d'emplacement réservé pour le QR code ni le lien profond.** Le cadrage les repousse
explicitement après le MVP (§6) et garantit leur ajout indolore par un **module d'invitation à
interface unique** — c'est-à-dire par l'architecture, pas par un trou dans la maquette. Un
emplacement vide est un composant qui n'existe qu'au cas où.

**États.** Normal. Chargement : le code arrive avec l'état de partie, donc jamais absent en
pratique ; si absent, indicateur (§13.2). Erreur : « Le code n'est pas arrivé. » + « Réessayer ».
Hors ligne : le code est en cache local et reste affiché — **c'est précisément la situation où on
veut le lire**, avec des amis autour de soi et un réseau saturé. Vide, désactivé : sans objet.

#### « Quitter la partie » — déplacé dans la modale Paramètres

**Rôle.** Départ définitif et irréversible (§4.4).

**Emplacement.** L'action ne vit **pas** au pied de la feuille Partie : c'est la dernière ligne de la modale
Paramètres (§8), atteignable par l'icône Paramètres de la bande de la feuille Partie. Motifs :

- **Un composant en moins.** Un pied de feuille qui n'existerait que pour porter ce seul bouton,
  avec son filet et son `space-12`, est un composant qui existe pour se justifier.
- **La garantie est la confirmation** : « Quitter la partie » demande un mot à écrire (§1.4). Que la ligne se voie
  ou non sans défiler ne protège de rien.
- **Une seule porte vers les Paramètres, et elle est ici.** L'icône vit dans la bande de cette feuille, pas
  dans le cadre du Jeu — qui est inerte (§7.1). Une seconde porte aurait recréé le défaut que §7.0 a passé
  son temps à supprimer.

**Ce que ça coûte, et pourquoi c'est acceptable.** Le chemin est « Partie → Paramètres → Quitter la partie »,
puis un mot à écrire : c'est une action qu'on veut **délibérée**, pas fluide.

**Ce que ça impose au §8.** « Quitter la partie » n'apparaît **que si une partie est active** ;
« Se déconnecter de Google » et « Supprimer mon compte » dans l'application, **qu'au Menu**. Les deux ne sont
jamais visibles ensemble.

**La modale de confirmation** (§2.6, `saisieRequise: true`) :

> **Titre** — « Quitter définitivement ? »
> **Corps** — « Tu laisses 1 247 hexagones derrière toi. Ils redeviennent libres, et tu ne les
> récupéreras pas. » *(le nombre est réel, jamais un exemple ; au singulier pour un seul hexagone ;
> phrase absente si le joueur n'en a aucun)*
> **Corps 2** — « Tu peux rejoindre à nouveau, mais tu repars de zéro. » Au dernier joueur de la
> partie : « Tu es le dernier joueur : la partie s'arrête avec toi. »
> **Champ** — libellé « Écris **définitivement** pour confirmer »
> **Action** — « Quitter définitivement » — désactivée tant que le champ ne correspond pas
> **Annuler** — « Annuler »

Le corps 1 dit la conséquence pour les autres ; le corps 2 dit la possibilité de revenir : sans lui,
le joueur ignore qu'il peut rejoindre, et le message ressemble à une suppression de compte. Le dernier
joueur, lui, ne peut pas revenir : son départ clôt la partie (cadrage §4.5).

**Après confirmation :** la modale Paramètres et l'écran Jeu se ferment **immédiatement**, route
vers le Menu. Le créneau de partie active se libère tout de suite ; la neutralisation continue en
tâche de fond (§4.4). Aucun écran d'attente : le joueur attendrait sans comprendre. Un message bref
de 4 s sur le Menu : *« Tu as quitté la partie. »*, en `type-display`, au milieu de l'Accueil, là où s'écrit le
pseudo (§4.1), sans fond ni icône. *« Cette partie est terminée. »*, au même retour, prend la même place.

### 7.5 États de l'écran Jeu — synthèse

| État | Ce qui est affiché |
|---|---|
| Normal | **Cadre** + carte + bouton « Partie », et des **nouvelles** quand il s'en produit |
| Chargement initial | Fond `surface-dim` jusqu'à l'ouverture de la carte, puis couleur du sol tant que les tuiles arrivent (§3.2), score « — » et « — pts », bouton « Partie » présent mais inactif, **aucune nouvelle**. **Aucun voile plein écran** : la carte doit apparaître dès qu'elle peut |
| Vide | Partie neuve, aucune tuile et aucune entrée : état normal. Le vide n'appelle aucun message ici |
| Erreur de chargement | Dernières données conservées + bandeau. **Ne jamais vider la couche** |
| Hors ligne | Bandeau 6 ou 7, carte navigable, capture selon la phase (§10.1) |
| Session perdue | Bandeau 4, carte et score figés comme hors ligne, le temps restant continue, capture arrêtée (§2.4) |
| Localisation refusée | Carte **non instanciée**, fond `surface-dim`, bandeau bloquant, **bouton « Partie » actionnable** — le seul chemin vers les Permissions (§12.2) |
| Désactivé | Sans objet — un écran de jeu n'est jamais désactivé, il est expliqué |

---

## 8. Modale Paramètres

**Rôle.** Composant **unique**, ouvert depuis le Menu comme depuis le Jeu (§15), avec **deux blocs
contextuels** qui s'excluent — voir ci-dessous. C'est le point de rattrapage permanent : un joueur
sans permission de localisation garde l'accès à cette modale, donc garde accès à ses **Permissions**
en toutes circonstances, et à la suppression de son compte — depuis le Menu directement, depuis une
partie par le lien web (§15, note de cohérence).

**Forme.** Feuille modale (§2.5). **Deux points d'ouverture, un par contexte :**
l'icône de la bande de la feuille Partie **en partie** (§7.4), l'icône en haut à droite de l'Accueil
**au Menu** (§5). Il n'y en a jamais deux à la fois.

**Contenu**, dans cet ordre. Les groupes sont séparés par un filet, **sans titre de section**.

| # | Groupe | Contenu | En partie | Au Menu |
|---|---|---|---|---|
| 1 | Identité | Le personnage sur son hexagone, si en partie · pseudo en `type-number`, **lecture seule** · **l'adresse du compte Google**, en `type-label` et `on-surface-muted` : *« theo@gmail.com »* | ✔ | ✔ |
| 2 | **Permissions** | Icône · « Permissions » · état à droite (§8.1) | ✔ | ✔ |
| 3 | Liens | « Confidentialité » · « Conditions d'utilisation » · « Signaler un joueur », qui ouvre un e-mail déjà adressé · **« Supprimer mon compte »**, qui ouvre la page web. Chacun porte la flèche « sort de l'application » | ✔ | ✔ |
| **4** | **Partie** | **« Quitter la partie »** — icône et texte en `danger` | ✔ **en dernier** | ✖ |
| **4** | **Compte** | « Se déconnecter de Google », en `on-surface`, puis après `space-12` **« Supprimer mon compte »** — `danger`, dans l'application | ✖ | ✔ **en dernier** |
| 5 | Version | *« Version 1.0 »*, la version de l'app, `type-label`, `on-surface-muted`, sous la dernière ligne | ✔ | ✔ |

Une ligne fait 56 / 62 dp de haut et se touche en entier. **Au Menu**, où l'action du groupe 4 porte déjà ce
nom, le lien du groupe 3 dit « Supprimer mon compte depuis le web ».

**« Signaler un joueur » est exigé par Google Play** dès qu'un contenu de joueur, ici le pseudo, est visible
par d'autres. Sans application d'e-mail sur le téléphone, le joueur n'est pas laissé sans réponse.

> **Les deux groupes contextuels occupent la même position, la dernière action**, et ils s'excluent. C'est
> ce qui rend la modale identique en structure dans les deux contextes.

**Pourquoi l'adresse du compte Google est affichée.** Le cadrage §5.2 exclut la photo de profil, et
c'est la seule donnée Google de l'interface. Elle est là pour une raison précise : **un joueur qui
possède plusieurs comptes Google doit pouvoir vérifier lequel il utilise.** C'est la seule donnée personnelle affichée à l'écran, elle n'est visible que
par son propriétaire, elle n'est jamais transmise à un autre joueur et ne figure dans aucune liste
ni aucun classement. À répercuter dans la politique de confidentialité (cadrage §13.12).

Le libellé de déconnexion devient **« Se déconnecter de Google »** plutôt que « Déconnexion » :
il nomme ce qu'on quitte, ce qui compte quand on a plusieurs comptes.

**La modale est contextuelle.** Deux groupes s'excluent mutuellement : « Quitter la partie » n'existe qu'en
partie, la déconnexion et la suppression dans l'application n'existent qu'au Menu. Le risque de confondre
« Quitter la partie » avec « Supprimer mon compte » est tenu par trois choses : le premier est seul en
`danger` et seul à porter une icône de sortie, le second porte la flèche qui dit qu'on quitte l'application,
et chacun demande son propre mot à écrire.

**Pourquoi la déconnexion et la suppression de compte disparaissent en partie.** Ce n'est pas une
question d'encombrement, c'est une question d'état. Pendant une partie, un **service de premier
plan tourne**, il capture des positions et il porte un jeton de session (cadrage §12.1). Se
déconnecter à cet instant tuerait la session sous un service actif, **par un geste du joueur** :
**ce geste-là, on le rend impossible.** La suppression de compte pose le même problème, en pire :
elle déclenche la libération des tuiles et de la couleur (cadrage §12.2) pendant que le service
continue d'en capturer.

**Une session meurt aussi de l'extérieur** — connexion sur un autre téléphone, compte supprimé
depuis le web, expiration. Le service de capture gère ce cas de toute façon : il arrête la
capture, et le joueur voit le bandeau de priorité 4 (§2.4) ou, app fermée, la notification de
session perdue (§10.2). Les boutons restent pourtant retirés en partie : ils feraient de cet arrêt
un geste ordinaire du joueur.

**Ce que ça ne doit surtout pas coûter, et la condition qui l'empêche.** Une partie peut durer
**un mois**. Retirer « Supprimer mon compte » de la modale en partie sans rien mettre à la place
reviendrait à dire à un joueur qui veut effacer ses données qu'il doit d'abord quitter sa partie —
ce qui n'est pas défendable. **La contrepartie est donc obligatoire : le lien vers la page web de
suppression est présent en permanence, dans les deux contextes.**
Le cadrage §12.2 garantit déjà cette voie sans installer l'app ; elle cesse ici d'être une note de
bas de page et devient la porte de secours en partie. Sans elle, ce retrait ne passe pas.

**Le bouton Permissions, lui, reste dans les deux contextes** (§9.3), y compris quand tout est
accordé. C'est le point de rattrapage permanent : un joueur en partie dont la localisation est
refusée voit une carte masquée, et **c'est son seul chemin de retour**. Un point de rattrapage qui
disparaît au moment où on en a besoin n'en est pas un.

**Ce que cela impose à l'écran Jeu.** Puisque l'unique porte vers cette modale en partie est
l'icône de la bande de la feuille Partie, **le bouton « Partie » et la feuille
qu'il ouvre restent présents et actionnables dans tous les états dégradés** — carte masquée
comprise (§12.2), hors ligne, permission retirée en cours de partie. Un bouton d'action désactivé
dans l'état « carte masquée » enfermerait le joueur : plus de carte, et plus de chemin vers ses
Permissions.

### 8.1 Ligne « Permissions »

| État | Rendu |
|---|---|
| Tout accordé | À droite, une coche et « Tout est autorisé », en `accent` · **aucune pastille** |
| Un niveau manquant | Pastille d'alerte 8 dp `warning` sur l'icône · sous « Permissions », le manque : *« Localisation en arrière-plan non autorisée »*, *« Notifications non autorisées »* |
| Plusieurs manquants | Au même endroit : *« 2 autorisations manquantes »* |
| Tap | Ouvre l'écran des réglages système de l'app, jamais une boîte de dialogue de l'app |

### 8.2 Historique des parties — hors MVP

L'écran d'historique n'est pas livré au MVP : la modale Paramètres n'a pas de ligne
« Historique ». L'instantané de fin, lui, reste écrit côté serveur (cadrage §8.4).

### 8.3 Modale « Supprimer mon compte » (§12.2)

Modale de confirmation (§2.6), `saisieRequise: true`, mot attendu « **supprimer** ».

**Accessible depuis le Menu uniquement.** En partie, la suppression passe par le lien web — voir le
raisonnement au §8.

> **Titre** — « Supprimer ton compte ? »
> **Champ** — « Écris **supprimer** pour confirmer »
> **Action** — « Supprimer définitivement »
> **Annuler** — « Annuler »

**Ni corps, ni liste** : le joueur sait ce qu'il demande. Ce que la suppression entraîne se lit sur la page web et
dans la politique de confidentialité.

Après confirmation : déconnexion et retour à l'écran Connexion, avec *« Ton compte a été
supprimé. »* à la place de l'accroche (§2.1). La suppression est aussi accessible par une URL web sans installer l'app (§12.2) —
hors périmètre de ce document.

---

## 9. Fin de partie et tableau des scores

**Rôle.** Clôturer (§4.5, §8.4).

**Décision de forme.** Le tableau des scores est une **feuille modale ouverte par-dessus le Menu**,
pas un troisième écran de fond. Motif : à la fin de la partie, il n'y a plus de partie active, donc
§8.3 route vers le Menu. La feuille s'ouvre par-dessus. C'est cohérent avec la règle des deux
écrans de fond, et cela veut dire que fermer la feuille laisse le joueur exactement là où il doit
être — devant « Créer ta partie ».

**Déclenchement.** App au premier plan : à la réception de l'événement de fin (SSE), l'écran Jeu
se ferme et la feuille s'ouvre. App en arrière-plan ou fermée : aucune notification n'est envoyée
(§11.1), la feuille s'ouvre à la réouverture de l'app. **Une seule fois.**

**Contenu.**

| Cas | Rendu |
|---|---|
| **Partie terminée par le timer** | Titre « Tableau des scores ». La liste complète, dans l'ordre du classement, sans podium. La ligne du joueur est mise en avant |
| **Partie abandonnée** | Aucune feuille ne s'ouvre : chacun a choisi de partir, et le dernier l'a lu avant de confirmer (§7.4 ; cadrage §4.5) |

Chaque ligne est celle de l'onglet « Joueurs » (§7.4) — hexagone, pseudo, **tuiles**, points en dessous —,
sans la fraîcheur : les tuiles avant les points, comme dans le cadre (§7.1).
Seuls les joueurs présents à la fin sont listés (§8.4). Un joueur parti n'apparaît pas — ce n'est
pas un oubli, c'est la décision du §8.4, et le texte de pied le dit : « Les joueurs ayant quitté la
partie n'apparaissent pas au classement. »

**Actions.** « Fermer », bouton d'action, fixe au bas de la feuille : la liste défile au-dessus. Pas de bouton « Rejouer » : il n'existe pas de
mécanisme de revanche au MVP, et proposer une action qui recrée une partie vide avec les mêmes
personnes serait un composant inventé.

**États.** Normal : ci-dessus. Vide : sans objet, une partie terminée par le timer a toujours au moins un joueur. Chargement : indicateur (§13.2). Erreur : « Le classement n'est pas
arrivé. » + « Réessayer ». Hors ligne : si l'instantané n'a pas été reçu, état d'erreur ; il est
figé côté serveur et ne changera plus, donc un réessai réussira. Désactivé : sans objet.

---

## 10. La notification permanente — spécification complète

**Rôle.** Interface du service de capture en arrière-plan. Imposée par Android (§9.1), mais le
cadrage lui donne un second rôle décisif : **« La notification permanente devient le canal
d'alerte »** (§10.3).

> **C'est la seule interface du cas dominant.** Le §10.3 le dit : le cas dominant du jeu est le
> téléphone en poche, app fermée. Pendant les heures — parfois les semaines — où c'est vrai, cette
> notification est **tout ce que le joueur voit d'Arpendo**. Elle mérite le même niveau de soin que
> l'écran de jeu.

### 10.1 Canal et comportement

| Propriété | Valeur | Motif |
|---|---|---|
| Canal | `capture` — « Capture en cours » | Un canal propre à la capture : des notifications de partie ajoutées plus tard (§11.1) auront le leur, et le joueur pourra couper l'un sans l'autre |
| Importance | **`IMPORTANCE_LOW`** | Pas de son, pas de vibration, pas d'apparition en surimpression. Une notification qui vit des semaines et qui sonne est une désinstallation |
| `ongoing` | vrai | Non balayable, comme l'exige un service de premier plan |
| `showWhen` | **faux** | Un horodatage sur une notification permanente vieillit et donne l'impression d'un service mort |
| `onlyAlertOnce` | vrai | Les changements de texte ne réalertent pas |
| Icône | Monochrome, silhouette d'hexagone | Contrainte Android : l'icône de statut est réduite à une silhouette |
| Tap | Ouvre l'app **sur l'écran Jeu**, sans recréer la pile de navigation | |

**Aucun bouton d'action.** Il n'existe aucune action utile depuis cette notification : « quitter la
partie » y serait irréversible et à un tap d'un balayage de poche, et « mettre en pause » n'existe
pas dans les règles du jeu.

### 10.2 Contenu, par état

Le titre est **stable**, le texte porte l'état. Un titre qui change fait perdre le repère visuel
dans un tiroir de notifications rempli.

| État | Titre | Texte |
|---|---|---|
| **Nominal, en mouvement** | « Arpendo » | *« 124 hex · 2 j 04 h restantes »* |
| **Nominal, immobile** | « Arpendo » | *« 124 hex · 2 j 04 h restantes »* — identique. Le mode veille (§9.1) n'est pas un incident, il n'a rien à signaler |
| **Localisation retirée** | « Arpendo » | « Sans localisation, la capture est arrêtée. » |
| **Session perdue** | « Arpendo » | « Session expirée : ouvre Arpendo pour reprendre. » — la capture s'arrête ; la notification **reste affichée**, devient balayable, et un tap ouvre l'app |
| **Serveur injoignable** | « Arpendo » | « Le serveur ne répond pas. La reprise est automatique. » |
| **Hors ligne au-delà de 5 min** | « Arpendo » | « Hors ligne : tes pas ne comptent pas. » |
| **Trop rapide** | « Arpendo » | « Trop vite : tes pas ne comptent pas. » |
| **Connexion instable** | « Arpendo » | « Connexion instable » |
| **Partie terminée** | « Arpendo » | *« Partie terminée »* — puis le service s'arrête et la notification disparaît |

**Les états suivent l'ordre de priorité du bandeau (§2.4)**, du plus prioritaire au moins
prioritaire, entre les deux états nominaux et la fin de partie. Même table de
vérité, deux rendus : bandeau au premier plan, notification en arrière-plan. C'est la même règle
métier écrite une seule fois — une divergence entre les deux produirait deux diagnostics
contradictoires pour un même incident.

Le texte nominal porte le **compte de tuiles et le temps restant**, pas le score en points — « hex » y reste
écrit, faute de pouvoir y dessiner l'hexagone du §7.1 — : c'est
la valeur qui bouge, elle tient en peu de caractères, et sur un écran verrouillé c'est la seule
chose qu'on lit. Il est mis à jour **au plus une fois par minute**, jamais à chaque capture — une
notification qui se réécrit en continu réveille l'écran et vide la batterie, ce que §9.1 interdit.

### 10.3 Le cas où elle n'existe pas

Depuis Android 13, afficher une notification exige une permission d'exécution. Si elle est refusée,
**le service tourne mais sa notification n'est pas affichée**. Toute la mécanique d'alerte de §10.3
tombe silencieusement.

Traitement retenu — **quatrième niveau du modèle de permissions** (§12) :

- L'autorisation est demandée **après** la localisation de base, à la première entrée en partie,
  avec une phrase d'amorce : « Arpendo t'avertit si la capture s'arrête. »
- Refusée : le jeu **fonctionne intégralement**, capture comprise. Bandeau priorité 12 :
  « Arpendo ne peut pas t'avertir si la capture s'arrête. » + « Réglages » · « Masquer pour cette
  partie ».
- Pastille d'alerte permanente sur « Permissions » dans la modale Paramètres (§8.1).
- **Compensation au premier plan** : pour ces joueurs, le bilan de retour du §7.1 et le bandeau de
  captures perdues (priorité 13) sont les seuls canaux restants. Ils ne sont donc **jamais**
  supprimés ni écourtés.

### 10.4 Le message de captures perdues (§10.3)

Au retour au premier plan, si des captures ont été perdues au-delà de la fenêtre de 5 minutes,
l'indiquer **une fois, sobrement** — c'est l'exigence littérale du cadrage.

- Bandeau priorité 13 : *« La coupure a duré trop longtemps : tes pas n'ont pas compté. »* Sans
  nombre : passé 5 minutes, le téléphone purge sa file (cadrage §10.1), et personne ne peut plus
  compter ce qu'elle portait.
- Disparaît seul après 6 s. Aucune action, aucune modale, aucune confirmation.
- **Une seule fois par épisode hors ligne**, constaté par le téléphone, et seulement si au moins une
  position a été purgée ou n'a pas été gardée : un joueur resté immobile n'a rien perdu.

Sans ce message, le joueur constate un score incohérent et conclut à un bug ou à de la triche.
Avec une modale, on transformerait une perte mineure en événement — la reprise doit rester
silencieuse (§10.1).

---

## 11. Notifications de partie et mise à jour

### 11.1 Notifications de partie (§14.2)

**Aucune au MVP.** Rien ne s'affiche dans le volet Android hors la notification permanente du
service de capture (§10) : ni push, ni notification locale à la fin de partie. Le joueur découvre
la fin et son classement en ouvrant l'app (§9). **Le push doit rester ajoutable** (cadrage §14.2) :
la notification permanente a déjà son propre canal (§10.1).

**Aucune notification pour le flux d'activité** (§14.2). Le flux ne réveille jamais le téléphone et
ne sort jamais de l'application.

> **Cette règle porte sur les notifications système**, pas sur ce que l'écran montre pendant qu'on
> le regarde. Les nouvelles (§7.2.1) s'affichent quelques secondes
> **dans** l'application, et ne contredisent donc rien ici : elles n'alertent pas, elles n'interrompent pas,
> elles ne survivent pas à la fermeture de l'app. Un joueur qui range son téléphone n'en entend jamais
> parler.

### 11.2 Mise à jour (§14.1)

**Version minimale — écran bloquant.** `z 500`, plein écran, pas de bouton retour, pas de
fermeture. Il reprend la **page Connexion du §4 — relief, signe, nom —**, exactement comme l'écran d'attente
et **à la même place que lui** : c'est le seul écran qui remplace l'attente en cours de séquence, et le
signe ne doit pas sauter en le faisant. Le texte s'écrit entre le nom et le bouton, qui prend la place de
celui de Google (§2.1).
Titre « Mise à jour nécessaire ». Corps « Cette version d'Arpendo n'est plus compatible
avec le serveur. Installe la dernière version pour continuer à jouer. » Bouton « Mettre à jour »
(bouton d'action) → Play Store.

**Pas de réassurance sur les données.** L'écran ne dit **pas** que la partie et la progression sont
conservées : une mise à jour ne fait perdre les données de personne, et l'écrire attire l'attention
sur un risque qui n'existe pas — on rassure sur une peur qu'on vient de créer.

**Si le magasin ne s'ouvre pas** — ni l'application du magasin ni un navigateur ne répond au lien —
**l'écran ne change pas** : aucun message, aucun état d'erreur, et le bouton reste tapable. C'est
l'exception à la règle du §13.3 (« toute erreur récupérable porte "Réessayer" »), et elle est
motivée : il n'y a **rien à récupérer dans l'application**. Le seul geste utile — installer la
mise à jour — se fait dehors, et un message qui ne propose aucune action n'ajouterait que de
l'inquiétude à un écran déjà bloquant.

Cet écran s'affiche **avant** tout appel authentifié (§2.1).

**Un seul niveau.** Le serveur ne connaît que la version minimale (cadrage §14.1) : il n'y a pas de
version recommandée, donc pas de bandeau de mise à jour.

---

## 12. Permissions — parcours complet

**Rôle.** Le cadrage définit un modèle unique à réévaluer à chaque passage au premier plan (§9.3).
Ce document en spécifie l'interface, **quatrième niveau compris** — celui qu'exige §10.3.

### 12.1 Les quatre niveaux

| Niveau | Effet sur le jeu | Interface |
|---|---|---|
| **Localisation de base refusée** | Carte masquée. **Création et participation bloquées.** Modale Paramètres toujours accessible | Bandeau bloquant, priorité 1, 2 ou 3 |
| **Base accordée, arrière-plan refusé** | **Jeu complet.** Perte de la seule reprise après redémarrage du téléphone | Bandeau non bloquant, priorité 11, masquable pour la partie · pastille permanente sur « Permissions » |
| **Notifications refusées** | **Jeu complet.** Perte du canal d'alerte | Bandeau non bloquant, priorité 12, masquable pour la partie · pastille permanente |
| **Tout accordé** | — | Aucun bandeau, aucune pastille |

Le message du second niveau est **« Ta progression s'arrêtera si ton téléphone redémarre »** — mot
pour mot le cadrage (§9.2), et surtout **pas** « si tu fermes l'app », ce qui est faux et
pousserait le joueur à garder l'app ouverte, vidant sa batterie pour rien.

### 12.2 L'état « carte masquée » — décision (§15, point 8)

**La carte n'est pas instanciée.** L'écran affiche :

- Un fond `surface-dim` uni, avec un motif d'hexagones très pâle (`outline` à 20 %) — assez pour
  que l'écran ait une identité, assez peu pour qu'on ne le confonde pas avec une carte.
- Le **bandeau bloquant** (priorité 1, 2 ou 3), centré verticalement plutôt que collé en haut :
  c'est le seul contenu de l'écran, le mettre en haut laisserait un grand vide sous lui.
- Le **cadre reste affiché**, le score figé, le temps restant qui continue, sans attribution Mapbox : il n'y a pas de carte. Il
  est inerte (§7.1), il ne porte donc aucun chemin de sortie.
- **Le bouton « Partie » reste présent et actionnable**, et c'est lui qui porte la
  garantie de cohérence du §15 : il ouvre la feuille, dont la bande porte l'icône
  Paramètres, d'où l'on atteint ses **Permissions** — le seul chemin de retour — et le lien web de
  suppression de compte. Il est en bande basse, donc à portée du pouce d'un joueur qui vient de
  comprendre qu'il ne peut pas jouer.

Deux raisons de ne pas instancier la carte plutôt que de la masquer derrière un voile :

1. Une carte sous un voile continue de charger des tuiles et **consomme du quota MAU Mapbox** —
   le risque financier n°1 du projet (§13.10). Un joueur qui ne peut pas jouer ne doit rien coûter.
2. Le retour de permission doit faire **réapparaître la carte automatiquement, sans quitter et
   rouvrir l'app** (§9.3). Instancier proprement à ce moment-là est plus fiable que de réveiller une
   carte restée en vie derrière un voile pendant des heures.

**Transition de retour.** À la réévaluation qui détecte l'autorisation, la carte est instanciée et
apparaît en fondu (`motion-base`), la caméra déjà en suivi sur la position. Aucun message de
succès : le retour de la carte **est** le message.

### 12.3 Séquence de demande

**Une amorce est une page verte**, sur le relief de la Connexion : la phrase, en
`type-display`, puis un bouton d'action, « Continuer », qui ouvre la boîte d'Android.

1. **Localisation de base** — demandée à la première entrée en partie, avec une amorce interne
   avant la boîte système : « Arpendo a besoin de ta position pour colorer les hexagones où tu
   marches. » Une amorce n'est pas une politesse : c'est ce qui évite le premier refus, et **deux
   refus consécutifs déclenchent le refus définitif d'Android** (§9.3).
2. **Notifications** — juste après, avec l'amorce du §10.3.
3. **Arrière-plan** — **jamais dans la même séquence.** Demandée quand le joueur revient dans l'app
   après une première session de jeu, avec l'amorce « Arpendo collecte ta localisation même quand
   l'application est fermée, pour que la capture reprenne toute seule après un redémarrage de ton
   téléphone. » **Google impose ce qu'elle dit** : le mot « localisation », et l'usage application
   fermée. Enchaîner trois demandes système à l'inscription maximise les refus, et le refus de la
   localisation d'arrière-plan est définitif au second essai.
4. **Exemption d'optimisation de batterie** — proposée depuis la ligne « Permissions » et dans le
   bandeau de niveau 2, jamais en interruption. C'est un réglage constructeur, pas une permission
   Android standard.

Cela fait **quatre autorisations distinctes** à obtenir, et la séquence ci-dessus les étale pour ne
pas aggraver le taux de refus.

---

## 13. États vides, chargement et erreur — table transverse

Récapitulatif consolidé de tous les états vides, de chargement et d'erreur du document.

### 13.1 États vides

| Où | Texte | Action |
|---|---|---|
| Liste des participants | « Personne d'autre pour l'instant. » | « Inviter » |
| Joueur sans capture | « aucune capture pour l'instant » *(§7.5, littéral)* | Ligne non tappable |
| Onglet « Activité » (§7.4) | « Rien à relever pour l'instant. » | — |
| Nouvelles sur la carte (§7.2.1) | **Aucun texte.** Un état vide posé sur le jeu serait du bruit | — |
| Couche hexagones | Aucun texte — le vide est l'état de départ normal | — |

### 13.2 États de chargement

Règle générale : **un seul indicateur, jamais de squelette.** Il prend la place du contenu attendu ;
dans un bouton, il remplace le libellé.

**Le délai de 600 ms ne s'applique qu'à l'attente subie.** Les deux cas ne posent pas le même
problème :

| Cas | Délai | Motif |
|---|---|---|
| **Attente subie** — le joueur n'a rien déclenché : chargement d'un écran, d'une liste | **600 ms** avant tout indicateur | En dessous, il clignote et fabrique une impression de lenteur là où il n'y en a pas |
| **Attente provoquée** — le joueur vient de taper un bouton | **Aucun délai**, l'indicateur remplace le libellé immédiatement | C'est l'accusé de réception du tap. 600 ms de bouton inerte se lisent comme un tap perdu, et le joueur retape |

| Où | Forme |
|---|---|
| Hexagones au pan/zoom (§3.3) | **Rien.** La partie est déjà chargée entière, les deltas arrivent par-dessus. Un indicateur à chaque déplacement de carte serait insupportable |
| Entrée en partie / création | Indicateur **dans le bouton**, page maintenue ouverte |
| Vérification du pseudo (§5.1) | Indicateur dans le champ, après 400 ms d'inactivité de frappe |
| Listes (joueurs, flux) | Indicateur, à la place de la liste |
| Démarrage de l'app | Écran d'attente (§2.1), **aucun indicateur** — la page de marque tient ce rôle, et le client HTTP borne l'attente, pauses demandées par le serveur comprises |

### 13.3 États d'erreur

Trois formes, et pas une de plus :

| Forme | Quand | Exemple |
|---|---|---|
| **Bandeau** (§2.4) | État persistant, extérieur à l'action du joueur | Réseau, serveur, permission |
| **Message en ligne** | Échec local à un champ, à une liste ou à un bouton | « Ce code n'existe pas. » |
| **Modale** | Échec bloquant et définitif seulement | Compte banni |

Toute erreur récupérable porte **« Réessayer »**, sauf quand le bouton qui a échoué reste offert :
le toucher de nouveau, c'est réessayer (§4). Aucune erreur n'affiche de code technique ni de
trace : ils partent à Sentry (§13.10), pas à l'écran.

**Une exception, nommée : le magasin qui ne s'ouvre pas** (§11.2). L'écran bloquant de mise à jour
ne montre alors ni message ni « Réessayer » — il n'y a rien à récupérer *dans* l'application, le
seul geste utile se fait dehors. La règle ci-dessus vaut pour tout le reste, et toute exception
nouvelle s'écrit ici **et** dans le § qui la porte : une exception inscrite d'un seul côté est
invisible au lecteur qui arrive par l'autre.

### 13.4 Pagination

**Aucune au MVP** (cadrage §12.4) : les listes — participants, flux d'activité — arrivent
entières, sans page suivante.

---

## 14. Récapitulatif des décisions

Index des décisions structurantes, avec leur renvoi. Il ne remplace aucune section : il sert à
retrouver où une décision est spécifiée.

| # | Sujet | Décision | Où |
|---|---|---|---|
| 1 | Placement des boutons d'action sur l'écran Jeu | Un cadre qui porte score, temps et attribution ; bouton « Partie » ; Recentrer conditionnel | §7.0, §7.2 |
| 2 | Participants : modale ou panneau glissant | **Panneau glissant**, onglet « Joueurs » | §7.4 |
| 3 | Flux d'activité : modale ou panneau | **Des nouvelles** en bas à gauche de la carte, effacées après 8 s, et un **onglet « Activité »** pour la liste entière | §7.2.1, §7.4 |
| 4 | Dessin des motifs `pattern_id` | Recette de rendu spécifiée, **rien livré au MVP** | §15.2 |
| 5 | Fond de carte | **Sans éclairage, couleurs globales**, quatre surfaces, sans libellé ; dans un territoire, sol à la teinte du joueur, rue un peu plus claire | §3.2 |
| 6 | Traitement visuel de la variation de score | Tuiles avant points · symétrie hausse/baisse · pastille de delta au-dessus du personnage · bilan de retour | §7.1 |
| 7 | Rendu de l'agrégation au dézoom | **Sans objet au MVP** — la partie arrive entière, sans agrégation | §3.3 |
| 8 | Rendu de l'état « carte masquée » | Carte non instanciée | §12.2 |
| 9 | Animation de capture d'un hexagone | Tuile entière colorée en 300 ms + pulsation du bord + haptique, **jamais sur un lot** | §3.3 |
| 10 | Réapparition des écrans d'entrée en partie | **Une seule page, « Lève la tête », après la couleur, une fois par compte.** La mention de visibilité est retirée de l'interface et portée par les documents juridiques | §6, §6.1 |
| 11 | **Retour visuel du plafond de 25 km/h** | Bandeau réactif partagé avec le verrou de vol | §7.3 |
| 12 | **Jeu d'icônes** | **Phosphor `Regular`**, 24 dp de dessin, 48 dp de cible ; trois silhouettes de sévérité non substituables | §1.8 |
| 13 | **Le mode sombre habille-t-il la carte ?** | **Oui** — le fond passe à ses couleurs sombres ; les toits d'un territoire gardent la couleur exacte | §1.5, §3.2 |
| 14 | **Comportement au clavier de l'écran Accueil** | Les blocs montent, le signe ne bouge pas, le bloc Créer ne passe pas devant | §5 |
| 15 | **Course sur la couleur choisie** | Retour à la page des couleurs, la couleur passe en « Prise », aucun choix à la place du joueur | §5.3 |
| 16 | **Texte du message de partage** *(seul vecteur d'acquisition au MVP)* | Trois lignes : code en gras, phrase de présentation, lien Play Store | §7.4 |
| 17 | **Tap sur un hexagone** | **Rien au MVP**, et aucun geste réservé sur la couche | §7.2 |

---

## 15. Faisabilité SDK

Le cadrage impose de signaler ce qui n'est pas réalisable plutôt que de le spécifier dans le vide.

### 15.1 Confirmé

Par deux essais sur émulateur Android, le 4 décembre 2026 : la carte (essai 1), puis la capture
app fermée (essai 2). Puis par l'essai 3, en IL2CPP ARM64 sur un vrai téléphone, un Nothing
Phone (1) de 2022, achevé le 12 décembre 2026
(`documents/refonte/essais/COMPTE-RENDU-TELEPHONE.md`). Enfin par l'essai 4, le dessin du 28 décembre, sur le même
téléphone, le 30 décembre 2026 (`documents/refonte/essais/COMPTE-RENDU-DESSIN.md`).

| Élément | Base |
|---|---|
| Rues réelles en maillages, hexagones sous les routes | Essais 1 et 3 |
| Jeton changé à chaud : invalide, il coupe les tuiles ; le suivant les rétablit | Essais 1 et 3 |
| Cache disque : une zone déjà vue s'affiche entière sans réseau (§3.2, état hors ligne) | Essais 3 et 4 |
| **Temps de trame à 3 000 hexagones, MSAA 4x** : la cadence de 30 images/s tient, intervalle au 95e centile de 33,5 à 33,7 ms — la période de 33,3 ms plus la gigue —, avec environ 10 ms de marge. En vue de jeu, 60 images/s ne tiennent pas en MSAA 4x (≈ 43) | Essai 3 |
| **Temps de trame du dessin** (§3.2, §3.3, §3.4.1, §7.1) : 3 000 tuiles H3 sur la vraie carte, MSAA 4x, cadre et personnage compris. 30 images/s tiennent en vue de jeu et en vue large, carte immobile ou déplacée : 33,6 à 33,7 ms au 95e centile, 1 image en retard sur 12 130. Sans plafond, près de 59 images/s | Essai 4 |
| **La carte du dessin** (§3.2, §3.3) : sol, rue, bord, cheveu, tireté, de jour et de nuit, place de la République, au Vésinet, à Giverny et de loin. Le bâti écrit toit ou mur au stencil, et les tuiles se dessinent ensuite au plan du sol : la coupe des toits est nette, sans texture de propriété | Essai 4 |
| **Le cadre** (§7.1), **le personnage** (§3.4.1) et **les nouvelles** (§7.2.1), lisibles dehors sous un ciel gris et dans le noir | Essai 4 |
| **Le signe vu de près, sa trame et le relief** (§4), en maillage : nets, 0,4 Mio de mémoire et 54 Ko dans l'APK, affichés aussi vite qu'une page vide. Une texture reste nette pour environ 6 Mio ; l'image vectorielle abîme des courbes du relief | Essai 4 |
| **Batterie** : l'écran de jeu, rendu à la demande au repos, marqueur immobile, consomme 1,16 fois Google Maps à la même place et au même zoom, pour un plafond de 1,25. Une animation continue y ajoute 70 % (§3.4.1) | Essai 3 |
| **Toits à la couleur du territoire** (§3.2) : matériau du bâti remplacé sans toucher au SDK, hauteur plafonnée, toits coupés net à la frontière de la tuile. Sur une frontière oblique, la découpe fait des marches de 2 m, un texel de la texture de propriété ; la cellule calculée dans le shader, ou une texture plus fine près de la caméra, les efface | Essai 3 |
| **Lecteur d'écran** : chaque nœud prononcé avec son rôle, double tap reçu sur chaque nœud activable, focus gardé dans une modale et rendu à la fermeture. Le test d'accessibilité reste obligatoire : le point ne se vérifie pas à l'œil | Essais 1 et 3 |
| Taille de police système à 200 %, appliquée à chaud : l'écran d'essai passe à la ligne, sans troncature | Essais 1 et 3 |
| Capture app fermée, `isMock` lu sur chaque position ; 47 h sur le téléphone sans que le système tue le service, reprise seule au redémarrage | Essais 2 et 3 |
| **Gestes de la carte** (§7.2) : déplacement, pincement, rotation, bascule en caméra libre, « Recentrer » | Essayés avec l'écran Jeu sur le même téléphone, le 27 décembre 2026 (PR #242) |
| Notification permanente de service de premier plan, texte modifiable | Android standard |

### 15.2 À vérifier au démarrage de l'implémentation

Les essais ne couvrent pas ces points ; aucun ne bloque la conception. Ils sont à lever avant d'écrire
l'écran de jeu, pas avant de valider ce document.

| Point | Risque | Repli |
|---|---|---|
| **Mise en page à 200 %**, et métriques réelles de Lato pour les trois onglets | Les onglets (§7.4) n'ont pas encore été mesurés à 200 % ; le cadre l'est (§7.1) | Mesurer à 1,0, puis en déduire le seuil. **Jamais de mise à l'échelle** (§7.1) |
| **Rayon des coins de l'écran** (§2.3) | Lu par Android 12 et plus : 115 px, soit 49 dp, sur le Nothing Phone (1) (PR #246) ; aucun autre téléphone n'est mesuré | 48 dp partout |
| **Saisie de texte Android** | Pseudo (§4.1), code de partie (§5.2) | Ces deux champs seuls passent aux replis de saisie de l'ADR `client-05`, « Prototype 2 — la saisie en UI Toolkit » |
| **Lisibilité au soleil** | L'essai 4 l'a jugée bonne dehors, mais sous un ciel gris | La juger en plein soleil, avec #230 et aux premiers tests de jeu |
| **Mode jeu de Nothing OS** | Il ajoute une fenêtre système à bouton sans libellé, que le lecteur d'écran parcourt, modale ouverte comprise | Hors de portée de l'app : à surveiller au test d'accessibilité |
| **Motifs `pattern_id`** | Le passage à 50 joueurs (cadrage §5.2) | **Rien n'est livré au MVP** (§15.3) |

### 15.3 Recette de rendu des motifs — pour plus tard, pas pour le MVP

Le cadrage veut pouvoir passer de 10 à 50 joueurs sans refonte (§5.2). La recette est écrite ici
pour que la promesse tienne ; **rien n'est livré au MVP**, parce qu'un calque qui ne dessine rien
est un composant qui n'existe qu'au cas où.

- **Ne pas** produire 50 images (10 couleurs × 5 motifs) : la couleur serait dupliquée dans les
  ressources, et la palette cesserait d'avoir une seule source de vérité.
- **Ajouter un second `FillLayer` de motif** au-dessus du calque de couleur, alimenté par la même
  source, avec `fill-pattern` piloté par `['get', 'pattern_id']` et **5 images monochromes à fond
  transparent**. La couleur vient du calque du dessous, le motif du calque du dessus.
- Coût le jour venu : 5 fichiers, une couche, zéro migration de données, zéro changement de
  palette.

---

---

## 16. Deux contraintes à ne pas rouvrir

1. **`accent` ne peut pas être clair.** Les dix couleurs joueur occupent toute la roue chromatique
   entre L 0,470 et 0,761 : **aucune teinte au-dessus de L 0,40 n'est à ΔE ≥ 15 des dix.** Tout
   accent de mode clair est donc sombre, et tout accent de mode sombre est pâle. Ce n'est pas un
   goût, c'est le résultat d'un balayage complet de l'espace OKLCH.
2. **La palette joueur (§3.1) ne fait pas partie de l'identité de marque.** Elle est contrainte par
   l'accessibilité et validée. Toute modification future doit repasser le validateur en mode
   `--pairs all` **et** revérifier la séparation de l'accent.

Le raisonnement complet, les directions écartées et les calculs de séparation sont dans
`03-identite-visuelle.md`.
