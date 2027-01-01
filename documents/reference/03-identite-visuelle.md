# Arpendo — Identité visuelle

> **Statut : clos.** Direction **« Relevé »** retenue le 13 août 2026, **redessinée le 28 décembre 2026**
> (§4.7), et **ses valeurs sont la
> seule palette du projet** — reprises au §1.5 de `02-specification-ux.md`, qui fait foi. Les deux
> directions écartées sont résumées au §2 **sans leurs valeurs**, pour qu'aucun autre jeu de
> couleurs ne subsiste dans le projet. Les répercussions du §4 sont appliquées.
> **Portée :** couleur d'accent et jetons de chrome, typographie, logotype, icône d'app, marqueur 3D,
> ton d'écriture. MVP, Android d'abord, français seul.
> **Source normative :** `01-cadrage.md` et `02-specification-ux.md`, tous deux clos.
> **Entrée :** `brief-identite-visuelle.md`, rempli le 13 août 2026.
> **Ce document ne décide plus rien.** Il conserve le raisonnement, les calculs de séparation et
> les ressources SVG. **En cas de divergence avec `02-specification-ux.md`, c'est elle qui fait
> foi.**

---

## 0. Le fait qui commande tout le reste

Avant de choisir quoi que ce soit, une question devait être tranchée par le calcul : **où reste-t-il
de la place chromatique ?** Les dix couleurs joueur du §3.1 occupent la roue presque entière dans la
bande de clarté L 0,470 – 0,761. J'ai balayé l'espace OKLCH complet — 13 bandes de clarté × 12
familles de teinte × toutes les chromas atteignables en sRGB — en mesurant pour chaque point sa
distance minimale aux dix.

**Résultat : au-dessus de L 0,40, il n'existe aucune teinte à ΔE ≥ 15 des dix couleurs joueur.**

```
ΔE minimal atteignable, par bande de clarté × famille de teinte (chroma libre 0,02–0,32)
L        rouge  orange  ambre  olive   vert  vert-eau  cyan  bleu-cyan  bleu  indigo  violet  magenta
0.20      30.2   31.0   31.6   31.6   31.3    31.1    31.0    31.1     30.6   30.2    29.9    29.9
0.30      21.8   23.7   24.0   22.6   21.8    21.6    21.5    21.8     22.2   21.7    21.4    21.4
0.35      18.1   19.6   21.0   18.4   17.4    17.1    17.0    17.3     18.4   19.2    17.6    17.7
0.40      15.3   16.4   17.3   15.3   13.3    12.9    12.8    13.2     14.6   18.8    14.7    14.8
0.50      12.9   13.3   13.2   12.7    8.8     8.2     8.1     8.6     11.7   11.7    12.3    11.9
0.60      13.9   11.4   10.7   10.4   10.7    12.4    12.5    13.2     14.3   15.2    15.9    15.8
0.70      10.5   10.5   11.0   11.9   11.5    10.7    10.1    10.0     12.1   11.7    12.2    12.0
0.80      12.4   12.3   12.3   13.6   11.5    10.2     9.1     9.0      9.5   12.2    13.2    12.1
```

Trois conséquences, non négociables et communes aux trois directions :

1. **L'accent en mode clair est nécessairement sombre** (L ≤ 0,40). Ce n'est pas un parti pris
   esthétique, c'est le seul espace libre. La direction « Topographique » du questionnaire décrivait
   déjà « une seule couleur d'accent sombre » — le calcul confirme qu'il n'y avait pas d'alternative.
2. **En mode sombre, l'accent doit remonter au-dessus de L 0,84**, en chroma modérée. Un accent
   sombre serait invisible sur une surface sombre, et un accent de clarté moyenne retomberait dans
   la bande des joueurs. Les accents sombres des trois directions sont donc des teintes pâles, pas
   des versions « éclaircies » de l'accent clair.
3. **L'état pressé s'inverse selon le mode.** En clair il fonce ; **en sombre il éclaircit**
   (voile blanc de 16 %). Foncer un accent pâle en mode sombre le ferait retomber dans la bande des
   joueurs — vérifié, ΔE 11 à 12, échec. C'est la méthode des *state layers* de Material 3, et ici
   ce n'est pas une préférence : c'est la seule sortie.

### 0.1 Ce que le questionnaire a produit comme lecture

| Signal | Source | Conséquence retenue |
|---|---|---|
| Sobre 2, calme 2, discret 1, intemporel 1, intérieur « minimaliste » | §4 | Chrome nu, une seule couleur d'accent, aucune surface colorée large |
| Nature/dehors 1, « arpenter = la marche, l'Auvergne, un champ de baies » | §4.2, §12.1 | Registre du dehors, pas du tableau de bord |
| Artisanal→technique 4, « pantalon de costume avec t-shirt » | §4, §1.8 | Structure formelle, port décontracté. Ni raide, ni bricolé |
| Rejet : trop de couleurs, dégradés, tout arrondi, ombres marquées, emojis, « AI slop » | §2.2, §2.4 | Aucun dégradé, aucune ombre décorative, aucun emoji, arrondis sobres |
| Duel 7 A — une seule couleur vive, le reste neutre | §3 | Un accent unique, jamais deux |
| Duel 17 B — contraste doux ; 10.1 — « beau » plutôt que « lisible » | §3, §10 | **Contraste doux dans le décor, dur dans l'information.** Voir §0.2 |
| Duel 8 B — fond sombre ; mais §2.2 rejette « fond sombre imposé » | §3, §2.2 | Thème clair par défaut, sombre disponible et **suivant le réglage système**, jamais imposé |
| Duel 10 B — tout à plat ; mais §3.4 impose un marqueur 3D | §3 | Aucune ombre portée. L'élévation passe par le contour 1 dp déjà prévu au §1.3 |
| Duel 13 A + duel 16 B — géométrique **et** organique | §3 | Formes régulières, tracé légèrement irrégulier |
| 9.3 — hexagone **et** « une trace, un pas, un chemin » | §9 | Le chemin est le sujet du signe, l'hexagone en est le résultat |
| 5.2 — le soir, on veut lire ce qui s'est passé | §5 | La densité va dans la feuille Partie, pas sur la carte |
| 5.3 — plein soleil : seuls les hexagones doivent rester lisibles | §5 | Le contraste dur est réservé au texte et aux contours d'hexagone |
| 7.1 B + 7.2 A + 7.3 arbitre | §7 | **Arbitre neutre, mais humain dans la mauvaise nouvelle.** Voir §0.3 |
| 6.1 pion sans visage, 6.3 « c'est moi », « une forme qui flotte, un tic-tac » | §6 + précisions orales | Capsule flottante, sans membres, avec un point d'ancrage pour les futurs accessoires |
| La capture d'écran est un livrable marketing | précision orale | L'écran Jeu doit être frappant sur une fiche Play Store |

### 0.2 La règle de contraste, arbitrée

Tu as coché « beau » plutôt que « lisible » (10.1) et « contraste doux » (duel 17), tout en disant
que sous le soleil, seuls les hexagones doivent survivre (5.3). Ces réponses ne s'opposent pas si on
sépare le décor de l'information :

- **Décor — contraste doux.** Surfaces, séparateurs, contours, fonds teintés se parlent en nuances
  rapprochées. C'est ce qui donne le calme.
- **Information — contraste dur, sans exception.** Tout texte reste ≥ 4,5:1 sur son fond, et le
  contour d'hexagone conserve son rôle de relief exigé par le §3.1. C'est gratuit
  esthétiquement — un texte à 15:1 n'est pas plus laid qu'un texte à 3:1 — et c'est ce qui empêche
  l'app de devenir illisible à midi.

Les contrastes de chaque direction sont mesurés et reportés dans son tableau de jetons.

### 0.3 La règle de ton, arbitrée

Tu as choisi la formulation **conversationnelle** pour la mauvaise nouvelle (7.1 B : « On a perdu le
réseau. Tes pas ne comptent plus pour l'instant. ») et la formulation **factuelle** pour la bonne
(7.2 A : « Bob passe en tête. »), en te décrivant comme voulant un arbitre (7.3).

C'est une règle précise, et elle est inhabituelle dans le bon sens : **l'app est plate quand tout va
bien, et elle explique quand quelque chose ne va pas.** L'inverse — s'enthousiasmer sur un succès et
rester sèche sur une panne — est le défaut standard des applications de jeu. Les trois directions
appliquent cette règle ; elles diffèrent par le registre, pas par le principe.

---

## 1. Direction A — **Relevé**

> **Principe.** *Une carte de randonnée qu'on aurait apprise par cœur : du papier, un trait, et la
> couleur réservée à ce qui compte — le territoire.*

**L'écran est le signe vu de très près.** Son hexagone porte le titre d'une page, son anneau et son œuf en
séparent les zones ; en jeu, un cadre aux coins tournés vers l'intérieur montre la ville comme par une
fenêtre. Aucune ligne droite en tête de page, et aucune forme qui ne vienne du signe ou de la tuile
(`02-specification-ux.md` §1.3). Une seule exception : l'horizon de « Lève la tête », ses collines et ses maisons (§1.5).

**Un seul vert, et du papier crème.** Le vert forêt peut couvrir une page — la Connexion, « Lève la tête » —
ou encadrer la carte ; il reste la seule couleur de l'interface. Toutes les autres appartiennent aux
joueurs : l'accent est si sombre qu'il se lit comme de l'encre plutôt que comme une couleur.

### 1.1 Couleur d'accent

| Rôle | Hex | OKLCH (L, C, H) |
|---|---|---|
| `accent` | **`#123D1E`** | 0,321 · 0,072 · 150° |
| `accent-pressed` (état pressé, mode clair) | **`#052D11`** | 0,261 · 0,066 · 150° |
| `accent-light` (bouton éteint, mode clair) | **`#E3E8DD`** | 0,924 · 0,016 · 127° |
| `accent` (mode sombre) | **`#C9F7BE`** | 0,930 · 0,090 · 140° |
| `accent-pressed` (mode sombre — voile blanc 16 %) | **`#D2F8C8`** | 0,942 · 0,077 · 140° |
| `accent-light` (bouton éteint, mode sombre) | **`#2A3329`** | 0,309 · 0,021 · 142° |

### 1.2 Vérification ΔE — calcul exécuté

**Distances individuelles de l'accent aux dix couleurs joueur** (OKLab ×100, vision normale) :

```
                          accent #123D1E    accent sombre #C9F7BE
  vs rouge clair #E9878A        44.4               27.1
  vs brique      #BD3216        30.4               45.8
  vs ocre        #A6841D        32.5               31.5
  vs vert pomme  #97C425        45.6               19.4  <- pire
  vs émeraude    #007559        18.3  <- pire      43.3
  vs cyan        #56C4CA        44.5               19.5
  vs bleu        #3B6DF4        35.9               44.3
  vs lilas       #BE85F9        46.5               33.3
  vs prune       #773B95        26.5               51.8
  vs magenta     #EB31A5        44.5               43.2
```

**Accent clair : ΔE min = 18,3. Accent sombre : ΔE min = 19,4. Plancher exigé : 15. PASS.**
Dérivés vérifiés : `accent-pressed` clair 24,2 · `accent-light` clair 19,1 · `accent-pressed`
sombre 20,2 · `accent-light` sombre 20,7. Tous ≥ 15.

**Sortie du validateur** — `scripts/validate_palette.py` du skill `dataviz`, mode `--pairs all`
(celui des cartes, où n'importe quelles deux couleurs peuvent se toucher), palette = les 10 couleurs
joueur **+ l'accent**, surface `#F1EDE2` :

```
Palette (light, surface #F1EDE2, categorical): 11 slots
  [FAIL] Lightness band         outside band: [["#123D1E",0.321]]
  [FAIL] Chroma floor           below floor (reads gray): [["#123D1E",0.072]]
  [PASS] CVD separation         worst all-pairs #56C4CA↔#E9878A ΔE 9.1 (deutan) · tritan 10.0
  [PASS] Normal-vision floor    worst all-pairs #A6841D↔#E9878A ΔE 17.1 (normal)
  [WARN] Contrast vs surface    below 3:1 — relief required: [["#E9878A",2.16],["#97C425",1.75],
                                ["#56C4CA",1.77],["#BE85F9",2.27]]
```

**Lecture honnête de ce rapport.** Les deux `FAIL` portent sur l'accent et sont **attendus** : ce
sont les contrôles « bande de clarté » et « plancher de chroma », qui vérifient qu'une couleur est
un *slot de série de données* comparable aux autres. L'accent n'est pas une onzième série — il est
délibérément hors de la bande, et c'est précisément ce qui le rend non confondable. Les deux
contrôles qui gouvernent la confusabilité passent tous les deux.

**La preuve décisive est dans la ligne `Normal-vision floor`** : la pire paire des 55 reste
`#A6841D ↔ #E9878A` à ΔE 17,1 — **exactement la même paire et la même valeur que dans le rapport
de référence du §3.1 à 10 couleurs.** Ajouter l'accent n'a créé aucune paire plus proche : il est
donc à plus de 17,1 de chacune des dix.

**Le `WARN` de contraste est inchangé** par rapport au §3.1 (2,22 / 1,80 / 1,82 / 2,33 sur
`#F2F0EB`, contre 2,16 / 1,75 / 1,77 / 2,27 sur `#F1EDE2`). Il reste traité par le contour
d'hexagone du §3.3. La nouvelle surface ne dégrade rien :

```
=== 10 joueurs seuls sur #F1EDE2 (nouvelle surface-dim) ===
  [PASS] Lightness band         all 10 inside L 0.43–0.77
  [PASS] Chroma floor           all 10 >= 0.1
  [PASS] CVD separation         worst all-pairs #56C4CA↔#E9878A ΔE 9.1 (deutan) · tritan 10.0
  [PASS] Normal-vision floor    worst all-pairs #A6841D↔#E9878A ΔE 17.1 (normal)
  [WARN] Contrast vs surface    4 couleurs sous 3:1 -> relief obligatoire
```

Structure identique au rapport du §3.1. **La palette joueur n'est pas touchée et son rapport reste
valide.**

### 1.3 Typographie

**Lato**, 400 et 700, embarquée dans l'APK (SIL OFL 1.1). Roboto 500 reste au nom « Arpendo » et au bouton
Google, Roboto Mono 500 au code de partie.

- **Pourquoi Lato.** Retenue par le mainteneur le 28 décembre 2026, dessin en main : plus ronde et plus
  chaleureuse que Roboto, elle tient de très grands corps — le pseudo, « Lève la tête » — sans devenir
  froide. Elle s'efface dans les petits.
- **Coût d'APK : deux fichiers de police**, 1,2 Mo avant compression. Aucun chargement à l'exécution.
- **Couverture française : totale**, y compris `œ`, `Œ`, `Æ`, `«` `»`, et les capitales accentuées
  `À É È Ê Ç Ù`. Vérifiée dans les fichiers.
- **Échelle** : §1.2 de la spec. Deux graisses, chiffres **tabulaires** — vérifiés dans les fichiers, tous
  de même largeur — sur le score et le temps, pour que les valeurs ne dansent pas quand elles changent ;
  lettres liées coupées.
- Le logotype **est** composé en Roboto w500, capitale initiale, interlettrage `+0,02 em`
  (§1.5) — la composition de l'actif `logo-arpendo.svg`.

### 1.4 Jetons de chrome

**Les deux tables de la spec §1.5 font foi** et ne sont plus recopiées ici : deux listes de vingt valeurs
divergent toujours. Ce qui a changé le 28 décembre 2026 : `on-accent`, `accent-light` et `scrim` dans les
deux modes, `on-surface-muted` en sombre, et six jetons nouveaux — `stroke`, `band`, `image`, `frame`,
`on-frame`, `on-frame-muted`, plus `frame-edge` en sombre seulement. Le 29 décembre 2026 s'y ajoute
`trame`, l'anneau du signe vu de près, plus clair la nuit.

> **La carte suit le mode.** En mode sombre, le fond de carte passe à ses couleurs sombres
> (`02-specification-ux.md` §3.2). Le coût est de quelques couleurs globales, pas d'un second style — et
> un jeu de marche joué le soir afficherait sans cela une carte blanche plein écran sous un chrome
> sombre, c'est-à-dire l'exact cas d'usage où le mode sombre sert.
>
> **`accent` en mode sombre garde néanmoins son plancher de ΔE 15** : les toits d'un territoire portent la
> couleur du joueur exacte dans les deux modes, et « Partie » et « Recentrer » flottent au-dessus d'eux.
>
> Le contraste des dix couleurs sur chaque fond est traité par le bord du territoire
> (`02-specification-ux.md` §1.5 et §3.3).

### 1.5 Logotype et icône d'app

**Le signe : des courbes de niveau dont le sommet est un hexagone.**

Trois tracés emboîtés, de plus en plus serrés, exactement comme un relief sur une carte
topographique. L'extérieur est un œuf calculé, pointé vers le haut-gauche, le médian un cercle
parfait — c'est ton duel 16, l'organique. Le troisième, au centre, s'est refermé en hexagone
régulier — c'est ton duel 13, le géométrique. L'hexagone n'est **pas** le sujet du signe : il en est
le point d'arrivée, le sommet du relief. On lit d'abord une carte, ensuite seulement un hexagone.

C'est la réponse à ta double contrainte : l'hexagone est indispensable puisque le jeu est bâti
dessus, mais il ne doit pas être ce qu'on voit en premier.

```svg
<svg viewBox="24.3 22.3 62 62" xmlns="http://www.w3.org/2000/svg" role="img"
     aria-label="Arpendo — courbes de niveau refermées sur un hexagone">
  <g fill="none" stroke="#123D1E" stroke-width="3" stroke-linejoin="round">
    <path d="M75.21 73.21 … L76.59 71.74 Z" opacity="0.26"/>
    <!-- l'œuf calculé : le tracé complet est celui de `signe-arpendo.svg`,
         identique point à point à celui de l'icône ci-dessous -->
    <circle cx="54" cy="51" r="19" opacity="0.52"/>
  </g>
  <path d="M54.0 36.0 L67.0 43.5 L67.0 58.5 L54.0 66.0 L41.0 58.5 L41.0 43.5 Z"
        fill="#123D1E"/>
</svg>
```

**Le logotype.** `Arpendo` en capitale initiale (ta réponse 9.1), composé en **Roboto w500**,
interlettrage `+0,02 em` — la composition de l'actif `logo-arpendo.svg`, que l'app rend en texte
plutôt qu'en SVG (amendement du 3 septembre 2026, archive §18.8 : le lettrage dessiné envisagé au
premier jet n'a jamais été réalisé). Dans le **logo horizontal** (`logo-arpendo.svg`, usage hors
app), le signe se place à gauche du mot, hauteur égale à la hauteur de capitale.
L'accroche « prends du terrain » vient **sous** le mot, en `type-body`, bas de
casse, sans point final — discrète, conformément à ta réponse 9.2.

**À l'écran, le signe a trois vues** (spec UX §4 et §6) :

- **De loin, en relief** — Connexion, attente, mise à jour, demandes de permission. Le signe est le sommet d'un terrain en
  courbes de niveau. Chaque courbe est épaisse là où sa pente regarde la lumière, en haut à gauche, ou lui
  tourne le dos ; le terrain s'aplatit là où un mot se pose. Deux masques, lumière et ombre, à teinter :
  les mêmes dans les deux modes. Tracé : `documents/audit-visuel/directions/a/relief.py`.
- **De tout près** — pseudo, Accueil, couleur. On ne voit que le bas de l'hexagone, un arc de l'anneau et
  un arc de l'œuf. L'anneau est une **trame** de points hexagonaux, plus dense vers la droite. Tracé :
  `documents/audit-visuel/directions/g/trames_g.py`.
- **Debout, à l'horizon** — « Lève la tête ». Le même terrain, vu de côté et en aplats : l'hexagone du signe est
  le soleil, la lune la nuit, au-dessus de trois collines et d'un village. Tracé :
  `documents/audit-visuel/directions/g/etats/leve.js`.

```svg
<svg viewBox="0 0 260 64" xmlns="http://www.w3.org/2000/svg" role="img"
     aria-label="Arpendo — prends du terrain">
  <g transform="translate(-22,-18.2) scale(0.897)">
    <!-- le signe A″2 — œuf calculé, cercle parfait, hexagone — repris point à
         point de `signe-arpendo.svg` ; le fichier `logo-arpendo.svg` fait foi -->
    <g fill="none" stroke="#123D1E" stroke-width="3" stroke-linejoin="round">
      <path d="M75.21 73.21 … L76.59 71.74 Z" opacity="0.26"/>
      <circle cx="54" cy="51" r="19" opacity="0.52"/>
    </g>
    <path d="M54.0 36.0 L67.0 43.5 L67.0 58.5 L54.0 66.0 L41.0 58.5 L41.0 43.5 Z"
          fill="#123D1E"/>
  </g>
  <text x="66" y="34" font-family="Roboto, Arial, sans-serif" font-size="27"
        font-weight="500" letter-spacing="0.5" fill="#123D1E">Arpendo</text>
  <text x="67" y="52" font-family="Roboto, Arial, sans-serif" font-size="13"
        font-weight="400" fill="#5C6157">prends du terrain</text>
</svg>
```

**L'icône d'app.** Forme **et** couleur (ta réponse 9.4). Fond `surface-dim` crème, les deux courbes
de niveau en vert forêt à opacité réduite, l'hexagone plein au centre — décalé de 2 % vers le haut
pour compenser l'illusion optique de chute dans un masque rond. Aucun dégradé, aucune ombre.
À 48 px, les deux courbes fusionnent visuellement en une auréole ; **l'hexagone plein reste le
signal**, et c'est ce qui rend l'icône reconnaissable dans un tiroir rempli.

```svg
<svg viewBox="0 0 108 108" xmlns="http://www.w3.org/2000/svg" role="img"
     aria-label="Icône Arpendo — direction Relevé">
  <rect width="108" height="108" rx="24" fill="#F1EDE2"/>
  <g fill="none" stroke="#123D1E" stroke-width="3" stroke-linejoin="round">
    <path d="M75.21 73.21 L73.74 74.59 L72.19 75.87 L70.57 77.04 L68.88 78.10 L67.14 79.04 L65.35 79.85 L63.52 80.53 L61.67 81.07 L59.80 81.48 L57.92 81.74 L56.04 81.86 L54.16 81.84 L52.31 81.67 L50.48 81.35 L48.68 80.89 L46.92 80.30 L45.20 79.57 L43.53 78.70 L41.93 77.71 L40.38 76.60 L38.90 75.37 L37.49 74.04 L36.16 72.61 L34.91 71.09 L33.74 69.49 L32.65 67.81 L31.65 66.08 L30.74 64.28 L29.92 62.45 L29.19 60.58 L28.55 58.68 L28.02 56.77 L27.57 54.85 L27.23 52.94 L26.98 51.04 L26.84 49.16 L26.79 47.31 L26.84 45.50 L26.99 43.73 L27.24 42.02 L27.59 40.36 L28.04 38.76 L28.59 37.24 L29.24 35.78 L29.98 34.41 L30.82 33.11 L31.76 31.91 L32.79 30.79 L33.91 29.76 L35.11 28.82 L36.41 27.98 L37.78 27.24 L39.24 26.59 L40.76 26.04 L42.36 25.59 L44.02 25.24 L45.73 24.99 L47.50 24.84 L49.31 24.79 L51.16 24.84 L53.04 24.98 L54.94 25.23 L56.85 25.57 L58.77 26.02 L60.68 26.55 L62.58 27.19 L64.45 27.92 L66.28 28.74 L68.08 29.65 L69.81 30.65 L71.49 31.74 L73.09 32.91 L74.61 34.16 L76.04 35.49 L77.37 36.90 L78.60 38.38 L79.71 39.93 L80.70 41.53 L81.57 43.20 L82.30 44.92 L82.89 46.68 L83.35 48.48 L83.67 50.31 L83.84 52.16 L83.86 54.04 L83.74 55.92 L83.48 57.80 L83.07 59.67 L82.53 61.52 L81.85 63.35 L81.04 65.14 L80.10 66.88 L79.04 68.57 L77.87 70.19 L76.59 71.74 Z" opacity="0.26"/>
    <circle cx="54" cy="51" r="19" opacity="0.52"/>
  </g>
  <path d="M54.0 36.0 L67.0 43.5 L67.0 58.5 L54.0 66.0 L41.0 58.5 L41.0 43.5 Z" fill="#123D1E"/>
</svg>
```

### 1.6 Le marqueur 3D

**Silhouette.** Une **capsule verticale posée sur sa pointe arrondie**, proportions 1 : 1,7
(largeur : hauteur) — la forme de galet dressé que tu as décrite comme un « tic-tac ». Aucun
membre, aucun visage, aucune articulation : rien à animer, donc rien qui puisse mal s'animer. Elle
**flotte** à 0,09 fois sa hauteur au-dessus du sol, **immobile au repos** : une animation continue
imposerait le rendu continu, qui ajoute 70 % à la consommation de l'écran de jeu, pour 10 % admis
(essai 3). Le flottement remplace la marche ; c'est ce qui permet de suivre le GPS sans jamais
poser un pied. Elle est **penchée vers l'arrière, toujours face à la caméra** : vue d'en haut, à
l'inclinaison de la carte, elle paraîtrait trapue.

**Niveau de détail.** 320 à 400 triangles. Une seule mesh fermée, un seul matériau, sans normal map.
Ombré en **deux tons peints par son shader** : sans ombrage, un objet en volume se lit comme un
autocollant. Plus un liseré sombre obtenu par une **coque inversée intégrée** — la technique du
*backface hull* : une copie de la mesh agrandie de 3 %, normales inversées, matériau `#1A1D18`.
C'est un contour propre, indépendant de l'éclairage de la scène, et c'est ce qui donne le trait
dessiné de la direction. **Une seconde coque, crème et plus grande, entoure la première** : deux liserés, les
mêmes dans les deux modes. Aucune ombre portée, aucun spéculaire : ta réponse 2.2 les exclut.

**Comment il porte la couleur du joueur.** **Entièrement.** Le corps est à la couleur du joueur, avec un flanc
plus sombre et un reflet crème. Il y a un piège : **le joueur se tient presque toujours sur sa propre tuile,
donc sur sa propre couleur** — 1,6:1 entre le corps et le sol. C'est le contour crème qui le détache, quelle
que soit la tuile.

| Zone | Traitement |
|---|---|
| Corps | couleur du joueur ; flanc droit assombri, reflet `#FDFBF6` en haut à gauche |
| Premier liseré | `#1A1D18`, 3 % de la hauteur, continu |
| Contour | `#FDFBF6`, presque deux fois plus large, continu |
| Disque de contact | `#1A1D18` à 18 %, posé au sol et vu à l'angle de la caméra, donc presque rond, **sans flou** |

**Jamais de socle** : c'est un personnage qui se promène, pas un pion qu'on pose.

**Lisibilité à 40 px sur carte colorée.** Trois mécanismes, tous indépendants de la teinte :

1. **Le contour crème** est plus clair que les dix couleurs joueur (L 0,98 contre 0,470–0,761). Le
   contraste de clarté fonctionne même sur la tuile de même teinte.
2. **Le liseré sombre continu** sépare le corps de son contour. C'est le même principe que le bord d'un
   territoire (spec §3.3), et pour la même raison.
3. **Le disque de contact** ancre la forme au sol et crée une seconde rupture de valeur sous elle.

À 40 px, la capsule reste une capsule : l'ensemble se distingue à la forme avant même la couleur.

**Le point d'ancrage pour le MVP 2.** Le sommet de la capsule est **plat sur 6 px de diamètre** —
imperceptible à l'œil, mais c'est une surface d'appui. Un accessoire futur (chapeau, casque,
antenne) s'y visse par un nœud nommé `socket_top` dans le prefab du marqueur, sans retoucher la mesh de base. Le
prévoir maintenant coûte une face ; le rétrofitter coûterait le modèle entier.

**Vue de face** *(hexagone de fond = tuile du joueur, pour montrer le cas le plus défavorable)* :

```svg
<svg viewBox="0 0 120 140" xmlns="http://www.w3.org/2000/svg" role="img"
     aria-label="Marqueur Relevé, vue de face, sur une tuile de sa propre couleur">
  <defs>
    <clipPath id="relCaps">
      <rect x="36" y="18" width="48" height="88" rx="24"/>
    </clipPath>
  </defs>
  <path d="M60 6 L104 31 L104 81 L60 106 L16 81 L16 31 Z" fill="#3B6DF4" opacity="0.9"/>
  <ellipse cx="60" cy="114" rx="19" ry="16.5" fill="#1A1D18" opacity="0.18"/>
  <rect x="36" y="18" width="48" height="88" rx="24" fill="none" stroke="#FDFBF6" stroke-width="14"/>
  <g clip-path="url(#relCaps)">
    <rect x="36" y="18" width="48" height="88" fill="#3B6DF4"/>
    <rect x="73" y="18" width="11" height="88" fill="#1A1D18" opacity="0.3"/>
    <path d="M50 40v34" stroke="#FDFBF6" stroke-width="5" stroke-linecap="round"/>
  </g>
  <rect x="36" y="18" width="48" height="88" rx="24" fill="none"
        stroke="#1A1D18" stroke-width="3.2"/>
</svg>
```

### 1.7 Ton d'écriture

**Le registre : le carnet de relevé.** Phrases courtes, verbes au présent, aucun point
d'exclamation, aucune interjection, aucun superlatif. On énonce ce qui est. Quand quelque chose ne
marche pas, on dit **ce qui se passe** puis **ce qu'on peut faire** — jamais l'inverse, et jamais
d'excuse.

**Trois textes de la spécification, avant et après la passe de ton du 28 août 2026 (#29) :**

| § | Avant | Après la passe |
|---|---|---|
| §2.4, priorité 7 | « Capture en pause — tes déplacements ne comptent plus » | **« Coupure de plus de 5 min. Tes pas ne comptent pas pour l'instant. »** — sans nommer de cause : le bandeau vaut pour le réseau absent comme pour le serveur en panne, que le cadrage §10.3 impose de distinguer |
| §7.4, modale de départ | « Tu perds tes 1 247 hexagones et tes 124 700 points. Cette action est irréversible. » | **« Tu laisses 1 247 hexagones derrière toi. Ils redeviennent libres, et tu ne les récupéreras pas. »** |
| §13.1, flux vide | « Rien ne s'est encore passé. Le premier bilan arrive dans 5 minutes. » | **« Rien à relever pour l'instant. Le premier bilan tombe dans 5 minutes. »** |

Les trois obéissent à la règle du §0.3 : la panne dit sa conséquence, la perte se constate sans
dramatiser, l'attente se date.

**Le moins de texte possible — ajouté le 28 décembre 2026.** Un joueur qui marche ne lit pas : une phrase au
plus, ou une icône. La règle et ses exceptions sont au §0 de la spec UX.

### 1.8 Ce que cette direction rend impossible ou difficile

1. **L'accent partage sa famille de teinte avec le joueur émeraude.** ΔE 18,3, donc validé — mais
   c'est la marge la plus étroite des dix distances de cette direction, et l'écart tient surtout à
   la clarté (L 0,321 contre 0,500). Quand le joueur 5 est en partie, l'œil verra du vert dans le
   chrome **et** du vert sur la carte. Ils ne se confondent pas ; ils se ressemblent.
2. **Le crème plafonne le contraste maximal.** `surface` à `#FDFBF6` au lieu du blanc pur coûte
   environ 3 % de contraste sur tout l'écran. Négligeable en valeur, mais c'est un plafond
   définitif : cette direction ne pourra jamais aller plus loin en lisibilité.
3. **Aucune place pour un second niveau de couleur.** Un jour, si le produit veut signaler un
   événement, une saison, un mode spécial, il n'y a plus de couleur libre — l'accent est déjà le
   seul survivant du balayage, et la palette joueur occupe le reste. Il faudra passer par la forme
   ou le mouvement.
4. **C'est la direction la moins immédiatement remarquable des trois.** Sur une fiche Play Store, à
   côté de captures saturées, une carte crème avec des taches de couleur demande une seconde de
   plus pour être comprise. Elle gagne à l'usage, pas à la vignette.
5. **Les deux liserés du marqueur 3D sont un coût de rendu réel.** La technique du *backface hull* triple
   le nombre de triangles du modèle. Sur 400 triangles c'est indolore ; c'est à savoir si le modèle
   se complexifie un jour.

### 1.9 Note sur `danger` et `warning`

En mesurant l'accent, j'ai contrôlé les autres jetons de couleur de la spec par acquit de
conscience. **Deux collisions non signalées au §1.5 :**

```
danger   #B3261E  ΔE  3,1 du brique  #BD3216   <-- quasi-identique
warning  #8A5A00  ΔE 12,2 du brique  #BD3216   <-- sous le plancher
```

`#B3261E` et le brique joueur sont pratiquement la même couleur. Ce n'est **pas** aussi grave que
la collision de l'accent, pour une raison précise : `danger` et `warning` n'apparaissent jamais en
remplissage sur la carte — ce sont des couleurs de texte et d'icône sur `surface`, dans des feuilles
et des modales, et le rouge ne remplit qu'un bouton, celui d'une confirmation à mot, dans une boîte opaque
(`danger-fill`, spec UX §1.5). Le joueur ne les voit jamais côte à côte avec un territoire.

**Et il n'existe pas de correction possible sans perdre plus qu'on ne gagne** : le rouge est une
convention universelle pour le danger, et tout rouge de valeur moyenne est proche du brique, qui
*est* un rouge sombre. J'ai cherché — le meilleur candidat à ΔE ≥ 15 est `#684231`, un brun boueux
qui ne dit plus « danger » du tout.

**Décision : garder `danger` = `#B3261E`, assombrir légèrement `warning` à `#7A4F00`** (contraste
7,05:1 au lieu de 4,58:1, utile au soleil), et **inscrire au §5 la règle qui rend la collision
inoffensive** : ni `danger` ni `warning` ne peuvent servir de couleur de remplissage sur la couche
carte. Cette règle vaut pour les trois directions.

### 1.10 Les pages d'`arpendo.fr`

Confidentialité, conditions d'utilisation, suppression du compte : trois pages statiques, qui suivent le
mode du navigateur. Dessin : `documents/audit-visuel/`, écrans `cgu` et `suppression`, sur téléphone et sur
ordinateur.

- **Le signe vu de près**, en haut à droite. Sur ordinateur, à partir de 1100 px de large, il est plus grand
  et reste en place pendant que le texte défile ; sa taille se calcule sur la place que laisse la colonne.
  Un texte peut passer sur l'œuf, jamais sur l'anneau ni sur l'hexagone.
- **Fond et couleurs de la spec UX §1.5**, Lato embarquée dans le site : aucune police n'est demandée à un
  tiers. Texte à 17 px, 1,58 d'interligne ; colonne de 600 px au plus sur ordinateur.
- **Titres** : titre de page à 36 px sur téléphone, 44 sur tablette (dès 640 px), 54 sur ordinateur ; titre
  de section à 1,3 fois le texte ; date à 0,88 fois, en `on-surface-muted`. Tout suit la taille de texte du
  navigateur, sauf le nom « Arpendo », fixe, et le titre de page, plafonné à 1,5 fois et à la largeur de
  l'écran.
- **Chaque titre de section** commence par un petit hexagone ; chaque puce de liste aussi.
- Un bouton a la même forme que dans l'application (spec UX §1.9). Le champ est un rectangle droit de 60 px,
  au contour de 2 px : la pointe est celle du champ du code, où s'emboîte un bouton.
- **Le texte ne change pas** : la règle du moins de texte ne vaut pas pour un document juridique.

---

## 2. Les deux directions écartées

> **Leurs valeurs ont été retirées de ce document le 13 août 2026.** Elles avaient été spécifiées
> aussi complètement que « Relevé » — accent, jetons de chrome en clair et en sombre, typographie,
> logotype, marqueur, ton d'écriture. **Ces tableaux ont été supprimés**, parce qu'un document qui
> présente trois jeux de couleurs également crédibles fait choisir le mauvais. **Le projet ne
> contient plus qu'une seule palette : celle du §1, reprise au §1.5 de la spécification UX.**
>
> Ce qui suit conserve ce qui sert encore : **pourquoi** elles ont été écartées.

### 2.1 « Cadastre » — l'aplat

*Un plan de parcelles : des aplats, des limites franches, et rien d'autre. La carte et l'interface
dessinées par la même main, avec le même outil.* Neutres purs, angles francs, aucune texture,
hexagone plein, accent terre brûlée. C'était la seule direction à tenir la promesse « les hexagones
et l'interface parlent le même langage », le seul trait que le questionnaire avait retenu de la
direction « Signalétique ».

**Écartée sur trois motifs cumulés.** Elle embarquait une police de marque — environ 128 Ko d'APK
et une dépendance à maintenir, contre le §2 du cadrage qui veut un MVP volontairement petit. Son
marqueur était le moins lisible des trois sur sa propre tuile : le corps entièrement teinté ne se
détachait que par une calotte blanche. Et c'était la direction la plus froide, alors que le
questionnaire répondait « chaleureux 2 ».

### 2.2 « Terrain » — le jeu désamorcé

*La vitalité d'un jeu débarrassée de ses tics : rien n'est rond, rien ne s'enfonce, rien n'est
énorme, mais tout est franc.* Fond clair franc, formes pleines, angles nets, et le seul accent
réellement **vif** que le balayage du §0 laissait disponible — un indigo profond.

**Écartée sur deux motifs, dont un mesuré.** Son accent était un bleu, et le joueur 7 est un bleu :
séparés de ΔE 18,7, donc non confondables au sens de la mesure, mais l'écran aurait contenu deux
bleus dont l'un est un bouton et l'autre un territoire — le défaut exact que le §1.5 de la
spécification demandait de corriger, corrigé sur le fond et seulement atténué sur la forme. En mode
sombre, son accent devenait **la pire paire du jeu de couleurs**, à ΔE 8,3 du cyan joueur en
protanopie, contre un plancher de 8 et contre 9,1 pour les deux autres directions. S'ajoutait un
motif de goût : un indigo saturé sur blanc bleuté décrit aussi beaucoup d'applications de 2026, et
la réponse 10.2 du questionnaire demandait « une identité qu'on garde dix ans ».

**Le verdict du porteur, à la vue des trois maquettes :** *« la couleur Terrain me semble un peu
trop flashy, un peu trop bleu ».*

---

## 3. Pourquoi « Relevé »

**Ce paragraphe était une recommandation ; elle a été suivie.** Il est conservé parce qu'il dit
pourquoi, et que la question reviendra.

1. **Elle correspond à ce que tu as dit ET à ce que tu as coché.** C'est ta réponse 8.1 (« la A »),
   et elle est cohérente avec calme 2, sobre 2, discret 1, nature 1, intemporel 1, ainsi qu'avec
   « intérieur : minimaliste » et « une promenade en montagne ».
2. **Elle ne coûte presque rien.** Deux familles de police embarquées (§1.3), zéro dépendance, zéro composant supplémentaire — ta
   réponse 10.3, et le §2 du cadrage (« MVP volontairement petit »).
3. **Sur la vignette Play Store, elle est plus distinctive que Terrain, pas moins.** Dix couleurs
   franches sur un papier crème, c'est une image qu'aucune autre application de carte ne produit.
   Un indigo sur blanc bleuté, si.
4. **Son marqueur est le plus sûr à lire** sans être le plus complexe à modéliser, et son
   contour crème résout le problème de la tuile de même couleur par construction plutôt que par
   compensation.
5. **Le seul reproche sérieux** est la parenté de teinte entre l'accent vert forêt et le joueur
   émeraude. Elle est mesurée à ΔE 18,3 — trois points au-dessus du plancher — et l'écart tient à la
   clarté, la dimension que l'œil sépare le mieux. C'est un inconvénient d'ambiance, pas de lecture.
6. **Cadastre est la meilleure des trois formellement**, et la seule qui tienne la promesse « la
   carte et l'interface parlent le même langage ». Elle est écartée sur trois motifs cumulés : le
   poids d'APK, la lisibilité du marqueur, et le fait qu'elle soit froide quand tu as répondu
   chaleureux 2.
7. **Terrain est la plus frappante et la plus fragile.** Si tu veux privilégier la capture d'écran
   au-dessus de tout, c'est elle — mais elle réintroduit un bleu face au bleu joueur, et elle
   vieillira comme les applications que tu ne veux pas imiter.

---

## 4. Répercussions — **appliquées le 13 août 2026**

Toutes les modifications ci-dessous ont été **portées** dans `02-specification-ux.md` et
`01-cadrage.md` après l'arbitrage en faveur de « Relevé ». La liste est conservée telle quelle
comme trace de ce qui a bougé et où.

### 4.1 Dans `02-specification-ux.md`

| § | Modification | Nature |
|---|---|---|
| **§1.5** | Remplacer les neuf valeurs provisoires par le tableau de jetons de la direction retenue, **en clair et en sombre**. Supprimer l'encadré ⚠️ sur la collision de `accent` : elle est résolue et mesurée | Obligatoire |
| **§1.5** | Ajouter trois jetons absents du tableau actuel : `accent-pressed`, `accent-light`, et la mention explicite que l'état pressé **fonce en clair et éclaircit en sombre** | Obligatoire |
| **§1.5** | Ajouter la règle issue du §1.9 ci-dessus : **`danger` et `warning` ne servent jamais de couleur de remplissage sur la couche carte**, parce que `danger` est à ΔE 3,1 du brique joueur. Assombrir `warning` à `#7A4F00` | Obligatoire |
| **§1.2** | Nommer la famille retenue et son traitement (graisse par défaut, chiffres tabulaires, interlettrage). Si direction B : ajouter la dépendance Archivo et le repli `fontFamilyFallback: ['Roboto']` | Obligatoire |
| **§3.1** | Ajouter une note : le rapport du validateur a été **rejoué sur la nouvelle `surface-dim`** et sa structure est inchangée (mêmes PASS, même pire paire à ΔE 17,1, mêmes 4 couleurs en WARN). La palette n'est pas modifiée | Recommandé |
| **§3.4** | Remplacer « modèle glTF » par la spécification complète du marqueur de la direction retenue : silhouette, budget de triangles, matériau, répartition de la couleur joueur, disque de contact, nœud `socket_top` | Obligatoire |
| **§1.6** | **Différencier les courbes d'entrée et de sortie** : `easeOutCubic` à l'entrée, `easeInCubic` à la sortie, la sortie à 75 % de la durée d'entrée. Aujourd'hui le document impose une courbe unique | Recommandé — c'est la seule répercussion issue de la recherche sur le mouvement |
| **§1.6** | Ajouter `motion-press` = 120 ms (entrée) / 90 ms (sortie), échelle 0,98 + assombrissement de surface, **sans changement d'élévation** | Recommandé |
| **§3.3** | Préciser que le remplissage de la tuile capturée est **radial depuis le point de contact du marqueur**, et non un fondu uniforme. La durée de 300 ms et l'interdiction d'animer un lot sont inchangées | Recommandé |
| **§7.4** | Préciser que le tap sur une ligne joueur utilise une **transition d'élément partagé** (`Hero`) : la pastille de couleur de la ligne devient le repère sur la carte, en même temps que la caméra glisse | Recommandé |
| **§7.4** | Listes de la feuille Partie : **cascade de 30 ms par ligne, plafonnée à 8 lignes** | Recommandé |
| **§4** | Ajouter le logotype et l'accroche à l'écran Connexion, avec leur hiérarchie : accroche discrète sous le nom (réponse 9.2) | Obligatoire |

### 4.2 Dans `01-cadrage.md`

| § | Modification | Nature |
|---|---|---|
| **§1** | Ajouter une ligne « Identité visuelle » renvoyant à ce document et nommant la direction retenue | Obligatoire |
| **§7.2** | Ajouter la contrainte de réglage du style Mapbox : **aucune couleur du fond de carte à moins de ΔE 15 d'une couleur joueur**, l'eau étant le risque principal face au cyan et au bleu. Elle figure déjà au §3.2 de la spec UX mais pas dans le cadrage | Recommandé |
| **§13.1** | Préciser le budget du modèle glTF (260 à 450 triangles selon la direction), le matériau unlit, et le fait que **le modèle est teinté par instance** — ce qui lève par avance le risque §15.2 de la spec UX (« si le modèle n'est pas teintable, il faut 10 fichiers ») | Recommandé |
| **§18.2** | Entrée de journal datée | Obligatoire |

### 4.3 Ce que ce document n'a pas tranché

- **Le style Mapbox réglé.** Le §3.2 de la spec impose la vérification ΔE du fond de carte ; elle se
  fait sur le style réel, dans l'application, pas ici.
- **Les cinq motifs `pattern_id`** du post-MVP. La recette est en §15.3 de la spec UX ; leur dessin
  dépendra de la direction retenue.
- **Les accessoires du marqueur MVP 2.** Seul le nœud d'ancrage est spécifié.
- **La fiche Play Store** : captures, bannière, texte de description.

### 4.4 Refonte — appliquée le 8 décembre 2026

Décisions de l'étude `documents/refonte/etudes/03-da-ux.md` (4 décembre 2026), portées dans ce
document et dans `02-specification-ux.md`. Raisonnement : `documents/archive/journal-decisions-ux.md`,
§18.13.

| § | Modification |
|---|---|
| **§1.6** (miroir : spec §3.4.1) | L'ombrage `KHR_materials_unlit` — un aplat pur — devient **deux tons peints dans la texture**. Le contour est une **coque inversée intégrée**, avec un **liseré unique** pour les deux modes. Le bandeau bas n'est plus un aplat pur |
| **§1.7** | La colonne « En vigueur » devient « Après la passe » : le texte du flux vide a changé depuis. Le renvoi au bandeau passe de la priorité 6 à la 7, son nouveau numéro |
| Spec **§3.3** | Le remplissage radial du §4.1 est retiré : la tuile se colore **en entier** dès que le joueur y entre |
| Spec **§7.4** | La transition d'élément partagé (`Hero`) du §4.1 devient un **fondu** du repère ; la cascade de 30 ms est retirée, avec le jeton `motion-stagger` (§1.6 de la spec) |

### 4.5 Client Unity — appliquée le 9 décembre 2026

Le client passe de Flutter à Unity (étude `documents/refonte/etudes/01-moteur.md`) : ce qui passait
par le style Mapbox Standard ou par la police système change de mécanisme, pas de règle.
Raisonnement : `documents/archive/journal-decisions-ux.md`, §18.14.

| § | Modification |
|---|---|
| **§1.3** (miroir : spec §1.2) | Roboto n'est plus la police système à 0 octet : elle est **embarquée** (Apache 2.0). La famille et son traitement ne changent pas |
| **§1.4** (miroir : spec §1.5) | Le mode sombre de la carte ne passe plus par le `lightPreset` du style Standard : le fond passe à ses **couleurs sombres**. Le rapport du validateur a été rejoué sur le sol sombre (étude 03 §2) ; il demande le contour à 30 %, contre 25 % à la spec §3.3, écart ouvert |
| **§3** | « Zéro octet d'APK » devient « une police embarquée » |

### 4.6 Essai sur vrai téléphone — appliquée le 13 décembre 2026

L'essai 3, en IL2CPP ARM64 sur le Nothing Phone (1) du mainteneur, s'est achevé le 12 décembre 2026
(`documents/refonte/essais/COMPTE-RENDU-TELEPHONE.md`). Raisonnement :
`documents/archive/journal-decisions-ux.md`, §18.15.

| § | Modification |
|---|---|
| **§1.4** (miroir : spec §1.5) | L'écart de contour est tranché : `#EDEAE0` à 30 % en mode sombre, 25 % en mode clair |
| **§1.6** (miroir : spec §3.4.1) | Le marqueur flotte, **immobile au repos** : la respiration de ±3 % sur 2,4 s est retirée. Elle imposait le rendu continu, qui ajoute 70 % à la consommation de l'écran de jeu, pour 10 % admis |

### 4.7 Le dessin du 28 décembre 2026

Un audit visuel de l'application et du site, six directions, puis une septième qui réunit les choix du
mainteneur : `documents/audit-visuel/`. Raisonnement :
`documents/archive/decision-dessin-du-28-decembre.md`.

| § | Modification |
|---|---|
| **§1** | Le vert forêt peut couvrir une page ou encadrer la carte ; l'écran est le signe vu de près |
| **§1.3** (miroir : spec §1.2) | Lato remplace Roboto, qui garde le nom et le bouton Google |
| **§1.4** (miroir : spec §1.5) | Six jetons nouveaux, quatre valeurs changées ; les tables ne vivent plus que dans la spec |
| **§1.5** (miroir : spec §4) | Deux vues du signe à l'écran, en relief et de tout près. Le logo et l'icône d'app ne changent pas |
| **§1.6** (miroir : spec §3.4.1) | Personnage entièrement à la couleur du joueur, deux liserés |
| **§1.7** | Le moins de texte possible |
| **§1.10** | Les pages d'`arpendo.fr`, qu'aucun document ne décrivait |

### 4.8 L'image de « Lève la tête » — 30 décembre 2026

La page se confondait avec la Connexion, dont elle avait le fond. Raisonnement :
`documents/archive/decision-horizon-de-leve-la-tete.md`.

| § | Modification |
|---|---|
| **§1** | L'horizon est la seule forme en tête de page qui ne vienne ni du signe ni de la tuile |
| **§1.5** (miroir : spec §6) | Une troisième vue du signe, debout, à l'horizon ; « Lève la tête » quitte le relief |

---

*Document produit le 13 août 2026. Tous les ΔE sont en OKLab ×100. Le validateur est
`scripts/validate_palette.py` du skill `dataviz`, exécuté en mode `--pairs all`, celui destiné aux
cartes où n'importe quelles deux couleurs peuvent se toucher.*
