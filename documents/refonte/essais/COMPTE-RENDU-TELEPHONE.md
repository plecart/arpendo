# Essai 3 : les deux essais sur un vrai téléphone (Nothing Phone (1), ARM64) — compte rendu

**Verdict :** les deux essais ont tourné sur le Nothing Phone (1) du mainteneur, en IL2CPP ARM64.

**Essai 1 (carte)** : il tient ses points, et aussi ce que l'émulateur ne pouvait pas montrer :
- le cache disque ;
- le texte prononcé par TalkBack, le double tap et le focus gardé dans une modale ;
- la police à 200 % ;
- la variante B ;
- 30 images/s avec 3 000 hexagones en MSAA 4x.

L'écran de jeu livré consomme 1,16 fois Google Maps, pour un seuil de 1,25. La respiration du
marqueur échoue (+70 % pour +10 % admis) et doit être retirée.

**Essai 2 (capture)** :
- 47 h 10 app fermée, sans que Nothing OS tue le service ;
- reprise seule après redémarrage ;
- 5 148 positions conservées sur l'appareil, datées, avec leur marge d'erreur et `isMock` ;
- cellule H3 juste sur toutes, une fois h3-java contourné en ARM64.

Le téléphone n'est jamais sorti : la marge d'erreur d'un joueur en ville n'est pas mesurée.

## Versions et conditions

- **Téléphone** : Nothing Phone (1), modèle A063, Snapdragon 778G+ (SM7325), 12 Go de mémoire, Android 15 (API 35), Nothing OS 3.2, écran 1080 × 2400. Batterie de 4 500 mAh à l'origine, **3 665 mAh de capacité apprise** (81 %, relevée par `dumpsys batterystats`). TalkBack 17.2. Langue : français.
- **Liaison** : débogage sans fil d'Android (`adb pair` puis `adb connect`), faute de câble. Le code d'association a été tapé par le mainteneur dans un terminal, jamais dans la conversation.
- **Unity 6000.3.30f1**, IL2CPP **ARM64 seul**, build de release (non Development), OpenGL ES 3 · SDK Mapbox pour Unity **3.2.0** par `file:` (la copie locale de l'essai 1) · URP 17.3.0 · Gradle 9.3.1, AGP 9.1.1, NDK r27c, JDK 17 de Unity · APK de 37,0 Mo, construite en 67 à 277 s.
- **App de capture** : le projet de l'essai 2 copié dans `telephone/capture-projet` (l'essai 2 n'est pas modifié), IL2CPP ARM64, build Development (débogable, pour `run-as`), **h3-java 4.5.1** (Maven Central) · APK de 16,3 Mo.
- **Après l'essai** (12 décembre, accord du mainteneur) : journal brut des positions supprimé (seules
  restent les analyses statistiques `journaux/60` à `62`), apps d'essai désinstallées du téléphone,
  jeton A retiré du projet avec l'APK et le cache `Library/` qui en gardaient copie. Pour reconstruire
  l'essai, ressaisir le jeton dans « Mapbox > Token Configuration ».
- **Projet de l'essai 1 reconstruit.** Il avait été effacé le 4 décembre à la demande du mainteneur. Son code a été retrouvé dans le transcript de la session d'essai et reconstruit à l'identique dans `telephone/projet`, puis étendu (voir « Ce qui a été ajouté »).

## Phase A — au bureau (preuves dans `telephone/captures/` et `telephone/journaux/`)

Les captures sont prises sur une position fixe publique, la place de la République à Paris (extras
`lat`/`lon` de l'intent). La ligne « GPS » de l'en-tête, qui affichait la position du téléphone
arrondie à 0,01°, y est masquée.

### 1. Rendu, jeton, cache disque

| Point | Résultat | Mesure / seuil | Preuve |
|---|---|---|---|
| Rues autour de la position réelle | **Tenu** | La carte suit `Input.location` ; le mainteneur reconnaît ses rues et ses bâtiments, marqueur à sa place (fix réseau ±100 m, à l'intérieur). | Constat du mainteneur. **Aucune capture conservée** : elle situerait son domicile. |
| Rues à une position fixe | **Tenu** | Place de la République, zoom 16, inclinaison 30°, bâti du SDK. | `01-republique-variante-A.png` |
| Hexagones sous les routes | **Tenu** | 3 000 hexagones posés à 0,4 m (unités Mercator), sous les contours de route ; les routes restent dessinées par-dessus. Couche construite en 8 ms. | `06-variante-B-3000-hexagones-jeu.png` |
| Jeton changé à chaud | **Tenu avec contournement** (celui de l'essai 1) | Même processus du début à la fin (PID 17588). Jeton invalide : 6 tuiles sur 6 en **HTTP 401**. Jeton B lu dans le presse-papiers **du téléphone** (copié par le mainteneur depuis son navigateur) : 9 tuiles sur 9 en **HTTP 200**, sous la même empreinte qu'à l'essai 1. | `03a-…png`, `03b-…png` |
| **Cache disque** (jamais essayé) | **Tenu** | `libsqlite3.so` arm64 chargée ; le SDK crée `Mapbox/` (SQLite et fichiers) sous `persistentDataPath` : 8 Mo, puis 11 Mo. Deuxième visite de la République : **0 tuile demandée** au réseau (16 à la première). Réseau de l'app coupé (`cmd connectivity set-package-networking-enabled false`) : la carte s'affiche entière depuis le cache. | `02-republique-mise-en-page.png` (0 tuile demandée), `04-cache-disque-hors-ligne.png` |

*Observé hors ligne :* le SDK passe alors un jeton **vide** à la source de tuiles (empreinte
« (vide) ») ; le rendu depuis le cache n'en souffre pas. Cause non cherchée.

### 2. Temps de trame (3 000 hexagones, MSAA 4x)

**Méthode** : l'app mesure elle-même pendant 60 s, après 25 s de chargement, `Time.unscaledDeltaTime`
(intervalle entre images) et `FrameTimingManager` (temps du fil principal). Place de la République,
3 000 hexagones, variante B, marqueur qui respire, téléphone en charge (batterie de 36 à 39 °C).
« Sans plafond » veut dire `targetFrameRate` 120, mais le système plafonne l'affichage de l'app à
60 Hz (`render: 0–60` dans `dumpsys display`).

**Vue de jeu** : zoom 16, inclinaison 30°. Une part des 3 000 hexagones est à l'écran, la couche
entière est dessinée. **Vue large** : zoom 12,5, les 3 000 hexagones sont à l'écran. Série sans la
sphère de brouillard de l'échantillon (voir plus bas), comme sera le jeu.

| Vue | MSAA | Plafond | Intervalle p50 / p95 / max (ms) | Fil principal p95 (ms) | Lecture |
|---|---|---|---|---|---|
| Jeu | 4x | 30 | 33,4 / **33,5** / 34,5 | 10,7 | cadence tenue, aucune image perdue |
| Jeu, carte déplacée en continu | 4x | 30 | 33,4 / **33,5** / 50,1 | 15,1 | une seule image perdue en 60 s (chargement de tuiles) |
| Large (3 000 hexagones à l'écran) | 4x | 30 | 33,4 / **33,7** / 35,1 | 11,5 | cadence tenue |
| Jeu | 4x | 60 Hz | 16,7 / 33,5 / 66,8 (moyenne 23,2) | 6,9 | **ne tient pas 60** : ≈ 43 images/s |
| Jeu | 1x | 60 Hz | 16,7 / 16,8 / 33,5 | 6,5 | tient 60 |
| Large | 4x | 60 Hz | 16,7 / 16,8 / 33,5 | 5,1 | tient 60 |
| Large | 1x | 60 Hz | 16,7 / 16,9 / 33,3 | 6,0 | tient 60 |

- **Seuil (33 ms au p95, le plafond de 30 images/s) : tenu au sens du plafond.** À 30 images/s,
  l'intervalle au p95 vaut 33,5 à 33,7 ms. C'est la période de 33,3 ms plus la gigue de l'horloge :
  aucune image n'atteint deux périodes, sauf une en carte déplacée. Pris à la lettre, un p95 sous
  33 ms est impossible sous un plafond dont la période vaut 33,3 ms.
- **Marge** : la vue de jeu en MSAA 4x tourne à 23 ms par image quand on la laisse filer, donc
  environ 10 ms de marge sous le plafond. Le MSAA 4x coûte l'écart entre 60 et 43 images/s, soit
  environ 6 ms par image, sur ce téléphone de milieu de gamme de 2022. La vue large est plus légère que
  la vue de jeu : moins de bâti aux petits zooms.
- `gpuFrameTime` est rapporté mais **inexploitable** sous OpenGL ES : il suit la cadence (16 ms à
  60 images/s, 25 à 30 ms à 30 images/s), donc il compte l'attente.
- Une première série, avec la sphère de brouillard de l'échantillon, donne les mêmes intervalles
  en vue de jeu (`40-trames-serie1-brouillard-echantillon.txt`). En vue large, elle n'affichait
  rien (voir « Constats »).
- Journaux : `42-trames-serie2-sans-brouillard.txt` ; captures `42-trames-*.png`,
  `41-vue-large-zoom12-5-sans-brouillard.png`.

**Constats du rendu en dézoom** (`41-…png`) :
- **La sphère de brouillard de l'échantillon cache tout au-delà de 5 km de la caméra.** Le matériau
  `MapFog` est posé sur une sphère de 5 km de rayon, fille de la caméra. Au zoom 13, la caméra est
  à 9,8 km du sol : l'écran est entièrement couleur ciel. C'est la « carte toute bleue » que voyait
  le mainteneur en dézoomant au doigt. Arpendo n'aura pas ce brouillard : l'étude 03 exclut tout
  post-traitement.
- **Les hexagones se battent en profondeur avec le sol en dézoom** (z-fighting). Leur décalage de
  0,4 m ne résiste pas quand la caméra est à 20 km : le plan proche est à 10 m, si bien que la précision
  de profondeur se compte en mètres. Le contour de 1 dp mange aussi presque toute la cellule quand
  elle ne fait que quelques pixels. Le vrai projet doit ordonner la couche par file de rendu plutôt
  que par hauteur, et estomper le contour avec la distance.

### 3. Batterie, écran de jeu, avec et sans respiration

**Seuil fixé avec le mainteneur avant la mesure (10 décembre)** : l'écran de jeu tel qu'il serait
livré (sans respiration, `OnDemandRendering` au repos) ne consomme pas plus de **1,25 fois Google
Maps** affichant la même place au même zoom ; la respiration est gardée si elle ajoute **moins de
10 %** à l'écran de jeu sans elle. Le mainteneur a précisé que sa batterie est usée : le seuil,
relatif au même téléphone, n'en dépend pas ; les % par heure, si.

**Méthode** : téléphone débranché, luminosité manuelle fixe, Wi-Fi actif (adb sans fil), économie
d'énergie coupée, place de la République, 3 000 hexagones et variante B ; 10 min par condition
après 1 min de mise en route ; compteur de charge du système (`dumpsys battery`) relevé toutes les
15 s depuis le PC, pente par moindres carrés, puissance avec la tension relevée. Le courant
instantané lu par l'app (`BatteryManager.CURRENT_NOW`) concorde (324 mA pour C).

| Condition | Images rendues/s | Courant | Puissance | Rapport à Google Maps | %/h (3 665 mAh) |
|---|---|---|---|---|---|
| **C** — écran livré : sans respiration, à la demande | 1,0 | 316 mA | 1,20 W | **1,16** | 8,6 |
| **A** — respiration, 30 images/s | 29,9 | 547 mA | 2,04 W | 1,98 | 14,9 |
| **B** — sans respiration, 30 images/s | 29,9 | 530 mA | 1,97 W | 1,90 | 14,5 |
| **R** — Google Maps, même place, zoom 16 | — | 276 mA | 1,03 W | 1 | 7,5 |

- **Écran de jeu livré : tenu**, 1,16 fois Google Maps pour un seuil de 1,25.
- **Respiration : retirée.** Elle ajoute **+70 %** à l'écran livré (seuil : +10 %). L'animation
  elle-même ne coûte presque rien (A contre B : +4 %) : c'est le rendu continu à 30 images/s
  qu'elle impose qui coûte. Une respiration qui ne réveillerait le rendu que par moments
  reste à essayer, si on y tient.
- **`OnDemandRendering` fonctionne sous Android** (l'étude 03 le disait « discuté ») : 1,0 image
  rendue par seconde au repos, et −39 % de puissance par rapport au rendu continu (C contre B).
- Journaux : `30-batterie.csv`, `31-batterie-app-*.txt` ; référence : `30-reference-google-maps.png`.
- *Limite de la référence* : Google Maps s'est ouvert en 2D, sa moitié basse couverte par le volet
  « Ambiance locale ». La référence rend donc moins de carte que l'écran de jeu, en 3D plein
  écran : le rapport de 1,16 est plutôt défavorable à Arpendo.

### 4. TalkBack et police à 200 %

TalkBack 17.2, réglé par le mainteneur en journalisation détaillée : le texte prononcé est relevé
dans le journal de TalkBack (`action=SPEAK text="…"`), mot pour mot. Gestes faits par le
mainteneur au doigt (balayages, double tap), pas par adb.

| Point | Résultat | Mesure / seuil | Preuve |
|---|---|---|---|
| Texte réellement prononcé | **Tenu** | Les 6 nœuds de l'écran Jeu et les 4 de la modale sont prononcés avec leur rôle : « Partie du jeudi · 12 joueurs. Titre », « Ton territoire : 214 tuiles · 3e sur 12 », la ligne GPS, « Recentrer. Bouton », « Partie. Bouton », « Carte © Mapbox, © OpenStreetMap. Improve this map. », puis « Quitter la partie ?. Titre », le texte, « Annuler. Bouton », « Quitter. Bouton » ; l'indication « Appuyer deux fois pour activer » suit chaque bouton. | `22-talkback-prononce.txt`, `20-talkback-unity.txt` |
| Activation par double tap | **Tenu** | `AccessibilityNode.invoked` reçu pour « Partie », « Recentrer », « Annuler » et « Quitter » (seuil : chaque nœud activable). | `20-talkback-unity.txt` |
| Focus gardé dans une modale | **Tenu** | Modale ouverte : hiérarchie active remplacée par celle de la modale (4 nœuds), focus posé sur son titre par `SendScreenChanged`. Balayages répétés dans les deux sens : le focus ne retombe jamais sur un nœud de l'écran Jeu. À la fermeture, il revient sur « Partie ». | `20-…`, `22-…` |
| Cadre de focus | **Tenu** | Le cadre vert entoure le bon élément (constat du mainteneur) ; cadres calculés depuis `VisualElement.worldBound`. | Constat |
| Police à 200 % (écran Jeu) | **Tenu** | `fontScaleChanged → 2,00` reçu à chaud ; l'en-tête passe à la ligne, aucune troncature, boutons agrandis, attribution sur trois lignes. Jugé par le mainteneur à l'écran. | `05a-police-200-ecran-jeu.png` |
| Police à 200 % (écran de test, 4 boutons de plus) | **Échec, hors écran Jeu** | Le panneau de test déborde : il recouvre la fin de l'en-tête et son dernier bouton passe sous « Recentrer ». Rien ne défile. | `05b-police-200-ecran-essai.png` |

*Constat Nothing OS :* le téléphone classe l'app d'essai comme un jeu et active son « Mode jeu »
(notification lue par TalkBack). Il ajoute une fenêtre système **« NtGameDashboard » avec un bouton
sans libellé**, que TalkBack parcourt entre le dernier et le premier nœud de l'app, modale ouverte
comprise. Hors de portée de l'app ; à surveiller pour Arpendo, qui sera aussi pris pour un jeu.

### 5. Variante B — toits à la couleur du territoire

| Point | Résultat | Mesure | Preuve |
|---|---|---|---|
| Matériau à soi sur le bâti du SDK | **Tenu, sans toucher au SDK** | `BuildingComponentVisualizerObject.Settings.Material` (champ public) remplacé au démarrage par un matériau au shader `Essai/BatiVarianteB` (HLSL URP, sans éclairage). | Journal : `variante B : matériau « BatiVarianteB » (Essai/BatiVarianteB)` |
| Hauteur plafonnée | **Tenu** | `ExtrusionOptions.extrusionType = MaxHeight`, `maximumHeight = 15` sur les deux réglages d'extrusion (simple et chanfreiné). | Idem |
| Le shader reçoit la position monde | **Tenu** | Le fragment lit une texture de propriété 1024² (2 m par texel, 38 ms à calculer) par `mul(_MondeVersTerritoire, positionWS)`. Les toits prennent la couleur de la tuile et sont **coupés net à sa frontière**, alignés sur les hexagones du sol ; murs neutres, toits libres neutres. | `06-variante-B-3000-hexagones-jeu.png` |

*Limite visible :* sur les frontières obliques, la découpe fait des marches de 2 m (échantillonnage
au plus proche). Un calcul de la cellule dans le shader, ou une texture plus fine près de la caméra,
l'effacerait.

## Phase B — deux jours de capture app fermée (11 et 12 décembre)

### Mise en place (11 décembre, 0 h 33)

- **App de capture** : l'essai 2 en mode « terrain ». Rien n'est envoyé. Chaque position est ajoutée
  à `files/journal-positions.jsonl`, qui n'est jamais tronqué : heure du fix et heure de réception,
  marge d'erreur annoncée, `isMock`, satellites utilisés, cellule H3 de résolution 10 calculée sur
  l'appareil. Les événements du service vont dans `journal-evenements.jsonl` : création, premier
  plan, `BOOT_COMPLETED`, chargement de H3, et un battement toutes les 5 min qui donne batterie,
  Doze, économie d'énergie, satellites et autorisations. Le battement distingue un trou « sans fix »,
  service vivant, d'un trou « service mort ». Même réglage GPS qu'à l'essai 2 : `GPS_PROVIDER`
  toutes les 5 s, sans distance minimale.
- **Autorisations accordées par adb** (accord du mainteneur), les boîtes système ayant été testées
  à l'essai 2 : localisation précise et « Toujours », notifications, exemption d'optimisation de la
  batterie. Capture démarrée depuis l'app, puis **app balayée des récentes** : il ne reste que le
  processus `fr.essai.capturegps:capture`, au premier plan, type location
  (`50-capture-demarrage.txt`).
- **h3-java 4.5.1 sur ARM64** :
  - `H3Core.newInstance()` échoue sur le téléphone, avec
    `UnsatisfiedLinkError: No native resource found at /android-arm64/libh3-java.so`. Le jar
    contient bien cette bibliothèque, mais AGP écarte les `.so` des ressources Java à l'empaquetage.
  - Contournement : la bibliothèque est copiée du jar dans `jniLibs/arm64-v8a` et chargée par
    `H3Core.newSystemInstance()`, en 10 ms.
  - **Six positions publiques connues** (République, tour Eiffel, Vieux-Port, (0, 0), près de
    l'antiméridien, Sydney) donnent **6 cellules sur 6 identiques** à h3-py 4.5.1, calculé sur le PC
    (`51-h3-positions-connues.txt`).
- Premières positions, à l'intérieur : le fournisseur « gps » livre des fixes de 39 à 62 m avec
  **0 satellite utilisé**, sans doute un calcul hybride de la puce. `isMock` est faux.
- **Économie d'énergie** : la politique « full » de ce téléphone a `location_mode=3`, la localisation
  réservée au premier plan, ce qui inclut les services de premier plan. Android la coupe pendant la
  charge. Elle n'a finalement pas été activée pendant l'essai.

### La journée du 11 décembre (journal récupéré à 18 h 53, batterie à 2 %)

Le téléphone est resté toute la journée avec le mainteneur, **à l'intérieur, sans sortie**.
L'économie d'énergie n'a pas été activée et l'app n'a jamais été ouverte. Le redémarrage, oublié
dans la journée, a été fait le soir (voir plus bas). Analyse : `journaux/60-analyse-journee.md`
(statistiques seules, sans coordonnées), produite par `outils/analyse_journee.py`. Journal brut,
qui contient des positions précises : `telephone/journal-brut-prive/`, hors des preuves.

| Point | Résultat | Mesure | Preuve |
|---|---|---|---|
| Capture app fermée, dans la durée | **Tenu, 18 h 15** | De 0 h 33 à 18 h 48 : **un seul processus `:capture`** du début à la fin, jamais tué par Nothing OS. 156 battements, un toutes les 5 min (médiane 300 s, au plus 769 s quand Doze les retarde). Doze actif sur 47 battements, sans effet sur la vie du service. | `60-analyse-journee.md` |
| Positions conservées, datées, avec marge d'erreur et `isMock` | **Tenu** | **1 805 positions**, toutes avec l'heure du fix, l'heure de réception (délai médian 1,2 s), la marge d'erreur, `isMock` (0 simulée), les satellites utilisés et la cellule H3. | Idem |
| Trous de capture | **Expliqués : pas de fix à l'intérieur** | 104 trous de plus de 60 s, 12 h 51 cumulées sur 18 h 15. 75 trous courts, sous 5 min. 18 trous où le service est vivant sans fix (7 h 46), le GPS voyant **27 à 36 satellites sans en utiliser aucun**. 7 trous à battements retardés par Doze (2 h 11). 4 trous de 6 à 9 min sans battement : des battements retardés, puisque le processus n'a pas changé. **Le plus long : 2 h 13 la nuit.** | Idem |
| Nature des positions | **Constat** | 1 803 positions sur 1 805 ont **0 satellite utilisé** : la puce livre, sous le fournisseur « gps », des positions hybrides (Wi-Fi, réseau). Elles cessent quand le téléphone dort (0 position de 10 h à 11 h, Doze). 95 % des positions sont à moins de 27 m d'un même point : **4 cellules H3** dans la journée. | Idem |
| Marge d'erreur, seuil de 30 m | **À l'intérieur seulement** | Médiane **45 m**, p90 80 m, p95 115 m. Le seuil de 30 m en rejette **74,9 %**, 39,7 % à 50 m, 6,4 % à 100 m. C'est la mesure d'un téléphone à l'intérieur, **pas d'un joueur en ville** (voir plus bas). | Idem |
| Cellule H3 calculée sur l'appareil | **Tenu** | **1 805 cellules sur 1 805 identiques** à h3-py, plus les 6 positions publiques connues. | Idem, `51-h3-positions-connues.txt` |
| Batterie de tout le téléphone | **Constat, sans seuil** | Débranché de 6 h 36 à 18 h 53 : de 99 % à 2 % en 12 h 17, soit 7,9 %/h. La capture garde le GPS allumé en continu toutes les 5 s, et il cherche sans fin à l'intérieur. L'usage du mainteneur s'y ajoute, et rien ne les sépare. Le GPS adaptatif du cadrage (§9.1) n'est pas dans l'essai. | Idem |

### Reprise après redémarrage (11 décembre, 18 h 57)

Le téléphone, branché, a été redémarré par `adb reboot` ; le mainteneur l'a déverrouillé sans
ouvrir l'app.

| Point | Résultat | Mesure |
|---|---|---|
| Relance sans ouvrir l'app | **Tenu** | `BOOT_COMPLETED` reçu **96 s** après le démarrage du système, après le déverrouillage (partie active, « Toujours autoriser » présent). Service créé 0,1 s plus tard, au premier plan 0,3 s après le `BOOT_COMPLETED` (`origine=BOOT_COMPLETED`, nouveau processus). h3-java rechargé par le même contournement (15 ms). Battements repris toutes les 5 min. |
| Positions après le redémarrage | **Revenues après 6 h 18** | Pendant 6 h 18, aucune position à l'intérieur : jusqu'à 12 satellites visibles, aucun utilisé. Les positions hybrides ne reviennent qu'à 1 h 17. |

### Après le redémarrage : 28 h 45 de plus (11 décembre 18 h 58 → 12 décembre 23 h 44)

La capture a tourné jusqu'au 12 décembre au soir, téléphone toujours à l'intérieur, puis elle a été
arrêtée depuis l'app (`service_detruit`, 3 343 positions). Analyse : `61-analyse-apres-redemarrage.md`.
L'ensemble des deux jours : `62-analyse-complete.md`.

| Point | Résultat | Mesure |
|---|---|---|
| Tenue | **Tenu, 28 h 45** | Un seul processus du `BOOT_COMPLETED` à l'arrêt. Au total : **47 h 10 de capture app fermée, 2 processus**, le seul changement étant le redémarrage. |
| Doze | **Constat** | Doze actif sur 103 battements sur 190. Les battements, posés par un `Handler` sans verrou de réveil, sont souvent retardés : médiane 482 s au lieu de 300, jusqu'à 20 min. Le plus long trou, 6 h 20 l'après-midi du 12, compte 45 battements sur 76 attendus : le service est vivant mais le processeur dort, et aucune position n'arrive. |
| Positions | **3 343**, dont 3 à vrais fixes satellites | Marge médiane 31,6 m ; rejetées par le seuil de 30 m : 56,0 %. Cellules H3 : **3 343 sur 3 343** identiques à h3-py. |
| Batterie de tout le téléphone | **Constat** | Débranché du 11 à 22 h 28 au 12 à 19 h 34 : de 100 % à 1 % en 21 h 05, soit 4,7 %/h. Le soir du 12 : 8,9 %/h. |

### Marge d'erreur et seuil de 30 m : ce que le journal dit, et ce qu'il ne dit pas

Sur les deux jours, 5 148 positions, toutes prises **à l'intérieur** :
- médiane 35,6 m, p90 60,7 m, p95 78,5 m ;
- le seuil de 30 m en rejette **62,6 %**, celui de 50 m 23,9 %, celui de 100 m 2,9 % ;
- 5 143 positions sur 5 148 sont **hybrides**, avec 0 satellite utilisé : le fournisseur « gps » de
  ce téléphone livre aussi des positions Wi-Fi et réseau, sous la même étiquette.

Deux enseignements pour le jeu :
- **Le seuil de 30 m rejette la majorité des positions prises à l'intérieur.** C'est le comportement
  voulu : on ne capture pas une tuile depuis son salon.
- **Rien d'autre ne distingue ces positions.** `isMock` est faux et le fournisseur s'appelle « gps » ;
  seul `GnssStatus` (satellites utilisés) les sépare d'un vrai fix.

**Non mesuré : la marge d'erreur d'un joueur qui marche en ville.** La marche prévue n'a pas eu
lieu : le mainteneur a choisi de conclure sans elle, le 12 décembre. Le seuil est réglable, et
l'étude 02 le dit « à ajuster pendant les tests » : cette mesure passe aux premiers tests de jeu.

## Ce qui a été ajouté à l'essai 1 pour cet essai

- Réglages par extras d'intent (`Reglages.cs`) : vue, zoom, MSAA, plafond, respiration, rendu à la
  demande, variante, position fixe, mesure, brouillard.
- Couche de N hexagones par paquets de 500 (`CoucheHexagones.cs`, shader `Essai/Hexagone`). Couleur
  par les sommets, contour par dérivée écran. Grille hexagonale régulière d'arête 75,9 m, **pas la
  grille H3**.
- Marqueur capsule qui respire, mesure des temps de trame et du courant batterie, journal du cache.
- Interface en **UI Toolkit** (le choix de l'étude 03) et son pont TalkBack (`InterfaceEssai.cs`) :
  6 nœuds sur l'écran Jeu, modale à 4 nœuds, tailles multipliées par `fontScale`.
- Variante B : shader `Essai/BatiVarianteB` et texture de propriété.

## Contournements, et ce qu'ils coûteraient dans le vrai projet

1. **Jeton à chaud** (repris de l'essai 1) : environ 100 lignes qui sous-classent
   `ResilientWebRequestFileSource` et réimplémentent `IFileSource.Request`. Le vrai projet en
   dépend aussi : à revérifier à chaque mise à jour du SDK, faute d'API publique.
2. **Compatibility Mode d'URP** (essai 1) : la réflexion n'a rien eu à changer ici (`False -> false`),
   car l'asset global du SDK avait déjà été réenregistré à l'essai 1, **dans la copie locale du SDK**.
   Avec le SDK par URL git, l'asset reviendra intact. Il faut l'asset URP global propre au projet
   prévu par l'ADR client-01, sans réflexion : c'est son prototype, toujours dû.
3. **h3-java en ARM64** : un `.so` de 165 Ko copié à la main du jar dans `jniLibs/arm64-v8a`, et
   `newSystemInstance()` au lieu de `newInstance()`. Dans le vrai projet, c'est une tâche Gradle qui
   l'extrait du jar de la version épinglée, plus deux chemins de chargement, `newInstance` en test JVM
   et `newSystemInstance` sur Android. Sans cela, `H3Core.newInstance()` plante au démarrage du
   service.
4. **Recentrage explicite après la création de la carte** : au premier lancement, la position fixe
   posée sur `MapInformation` avant l'initialisation n'a pas été prise (carte ailleurs, cause non
   trouvée). Un `ChangeView` après la création règle le problème. Peu coûteux, mais la position de
   départ ne peut pas être confiée au seul `MapInformation`.
5. **Boutons en `white-space: nowrap`** : UI Toolkit coupait « Partie » en « Parti / e », la largeur
   mesurée au pixel près. Coût : à 200 %, ce sont les rangées qui passent à la ligne, pas le texte
   d'un bouton.
6. **Pour l'essai seulement**, sans équivalent dans le vrai projet :
   - brouillard de l'échantillon coupé ;
   - autorisations accordées par adb ;
   - app de capture débogable, pour `run-as` ;
   - liaison adb sans fil, faute de câble.

## Ce que cet essai ne prouve pas

- **D'autres téléphones.** Un seul Nothing Phone (1) de 2022, à la batterie usée (81 %).
  Xiaomi, Samsung et les autres surcouches ne sont pas essayés : risque accepté par le mainteneur
  le 7 décembre.
- **Le SDK par URL git et le réglage URP propre au projet** (prototype de l'ADR client-01). Le build
  utilise la copie locale `file:` de l'essai 1, dont un asset a été réenregistré. Vulkan n'est pas
  essayé : OpenGL ES 3 seule, comme à l'essai 1.
- **La direction artistique réelle** : fond unlit aux couleurs globales, palette « Relevé », contour
  absent entre deux tuiles du même joueur, mode sombre. La couche n'est pas la grille H3. Les
  couleurs de joueur sont indicatives.
- **La lisibilité au soleil** : mesures faites de nuit, non jugée.
- **Les gestes de la carte** (déplacement, pincement, rotation) : seulement le constat du brouillard.
- **La batterie au-delà d'un passage** : une mesure de 10 min par condition, charge descendant de
  35 à 26 %. Le « Mode jeu » de Nothing OS était actif pour l'app d'essai, pas pour Google Maps.
- **Les temps de trame à froid et sur batterie** : séries faites en charge, à 36–39 °C, sous un
  affichage plafonné à 60 Hz par le système.
- **Les prototypes de l'ADR client-05** (flux SSE, saisie de texte), la notification détachée et le
  déchiffrement juste après `BOOT_COMPLETED` (ADR backend-11), Sentry pour `:capture`, le retour de
  capture en moins de 1 s par le relais IPC. Ils demandent un serveur, une authentification ou un
  relais qui n'existent pas encore : **ils restent dus**.
- **La revue Google Play** de la localisation en arrière-plan.
- **La capture dehors.** Aucune donnée ne vient de l'extérieur : ni la marge d'erreur d'un joueur
  en ville face au seuil de 30 m, ni la venue de vrais fixes satellites téléphone en poche et app
  fermée, ni la vitesse de 25 km/h des cyclistes (étude 02). C'est à mesurer aux premiers tests de
  jeu, en séparant les vrais fixes des positions hybrides par `GnssStatus`.
- **72 h de capture**, et sur Xiaomi ou Samsung (tableau des mesures dues) : 47 h, sur ce seul
  téléphone.
- **Le redémarrage à la main** : il a été lancé par `adb reboot`. Le chemin `BOOT_COMPLETED` est le
  même, mais un utilisateur qui tarde à déverrouiller retarde d'autant la reprise, ce que l'essai
  ne mesure pas.
- **La part de la capture dans la batterie** : elle n'est pas séparée de l'usage du téléphone. Le
  GPS adaptatif et la détection d'immobilité du cadrage §9.1 ne sont pas dans l'essai.

---

**La condition « un essai a tourné sur un vrai téléphone » est remplie.** Les deux essais ont tourné
en IL2CPP ARM64 sur le Nothing Phone (1) du mainteneur. Ce qu'ils devaient prouver y tient, à une
exception près : la respiration du marqueur, qui doit être retirée. Ce qui n'est pas prouvé ne
dépend pas de cette condition, et reste dû : la marge d'erreur en ville, les autres constructeurs,
les prototypes qui demandent un serveur, et le SDK par URL git sans réflexion.
