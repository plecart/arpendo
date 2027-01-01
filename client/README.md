# Client Unity d'Arpendo

Le client Android d'Arpendo : un projet Unity 6.3 en URP, avec le SDK Mapbox pour Unity. Ses
décisions vivent dans les ADR `client-01` à `client-11` (`documents/adr/`).

## Éditeur

Unity **6000.3.30f1** et son module Android : la version de `ProjectSettings/ProjectVersion.txt`.

Le projet se pilote par les recettes `just` de la racine (`.claude/pipeline.config.md`,
« Commandes du projet »), et Unity par le Unity CLI (`unity`), seule porte des paliers 1 et 2 (ADR
`client-02`, décision 1). Les recettes trouvent l'éditeur de cette version par le Unity CLI : aucun
chemin du poste n'est écrit dans le dépôt.

Un clone ou un worktree s'importe par `just install-client` : en batch, il résout les paquets, SDK
Mapbox compris, importe et compile le projet, puis rend la main, sans tests. Comme toute recette en
batch, elle exige l'éditeur fermé sur ce dossier ; son journal est `Logs/install-client.log`.

## Le SDK Mapbox

Le manifeste (`Packages/manifest.json`) résout le SDK par son URL git, à l'étiquette `v3.2.0` ;
`Packages/packages-lock.json` en fige le commit. Rien du SDK n'entre dans le dépôt : chaque clone et
chaque worktree le tire du dépôt public de Mapbox au premier import, puis du cache d'Unity.

## Code

| Assembly (`Assets/Arpendo/…`) | Contenu | Tests |
|---|---|---|
| `Arpendo.Client` | `Amorce`, la seule racine de composition ; `EcranJeu` (« L'écran Jeu ») ; `ICarte`, la carte vue du client, sans aucun type Mapbox ; `Cartes`, le point où la carte s'enregistre ; `CarteAbsente` ; `RythmeDuRendu`, `Carte/SuiviDeLaVue`, `Carte/SurfaceDeLaCarte`, `Carte/CessionDuDoigt`, `Carte/FondDeCarte`, `Carte/TeintesDesTuiles`, `Carte/Personnage`, `Carte/VueDeRecentrer`, `Carte/VueDeLAttribution` et `Carte/HabillageDeLaCarte` (« La carte ») ; les champs de saisie, les composants de l'entrée en partie et le cadre de l'écran Jeu sous `Partie/` et leurs outils d'interface (« L'interface ») ; `Demarrage/PiloteDuDemarrage`, `Compte/PiloteDeConnexion`, `Compte/PiloteDuPseudo`, `Compte/PiloteDesParametres`, `Partie/PiloteDeLAccueil` et `Carte/PiloteDuJetonDeCarte` (« Le démarrage ») ; `Demarrage/Configuration`, le relais et le client du compte sous `Compte/`, `Partie/ClientDeLaPartie`, `Carte/ClientDuJetonDeCarte`, `Reseau/ClientAuthentifie` et `Reseau/TransportUnity` (« Le compte ») ; `Flux/`, le transport du flux SSE | `Arpendo.Client.Tests`, EditMode ; `Arpendo.Client.Rendu.Tests`, PlayMode, pour ce qui demande le thème et une mise en page |
| `Arpendo.Carte` | `CarteMapbox`, la carte du SDK derrière `ICarte` ; `ConfigurationEnMemoire` et `SourceDeTuiles`, son jeton ; `CoucheDesTuiles` et `MaillageDeTuiles` ; les deux shaders du fond et celui des tuiles (« La carte »). Seule assembly du jeu qui référence le SDK, avec ses tests ; compilée seulement sous `ARPENDO_MAPBOX` | `Arpendo.Carte.Tests`, PlayMode, même contrainte |
| `Arpendo.Editeur` | `Reglages`, `Construire`, `ConfigurationDeBuild`, `SceneDeJeu`, `PolicesDInterface`, `ProductionDuPersonnage` | `Arpendo.Editeur.Tests`, EditMode |
| `Arpendo.Domaine` | Le noyau en C# pur, sans référence au moteur (`noEngineReferences`) : `Carte/JetonDeCarte`, `Carte/AccesAuxTuiles`, `Carte/BandeauDeLaCarte`, `Carte/CouleursDuFond`, `Carte/CameraDeCarte` et ses types, `Carte/GrilleH3`, `Carte/Territoires` et ses types, `Carte/EstompageDesTraits`, `Carte/CouleursDesTuiles`, `Carte/AnimationDeCapture`, `Compte/Pseudo`, `Compte/ChoixDuPseudo` et la session vue du C# sous `Compte/` (« Le compte »), `Demarrage/` (la séquence de démarrage, ses étapes et `ControleDeVersion`), `Flux/LecteurSse`, `Interface/Textes`, `Interface/LocaleAllongee`, `Interface/Mouvement`, `Interface/Bandeau`, `Interface/IconeDeMessage`, `Partie/` (le code, les durées, la palette, la partie vue du serveur, l'entrée en partie, le score, le temps restant et la session perdue en partie), `Rapports/FiltrageSentry`, `Reseau/ClassificationDesEchanges`, `Reseau/DateHttp`, `Reseau/Reprises`, `Reseau/ClientHttp` | `Arpendo.Domaine.Tests`, par `dotnet test` **et** en EditMode |

Le démarrage fini (« Le démarrage »), `EcranJeu` attend le premier jeton de carte ; dans l'éditeur, il
n'attend rien. Il choisit alors la carte que `Cartes` a reçue au chargement, ou `CarteAbsente`, un
plan uni, si aucune ne s'y est enregistrée, et lui fait suivre sa caméra, `Amorce.CameraDeLaCarte` (« Le
domaine »), puis y met le personnage. La caméra part de la place de la République, zoom 16, comme à l'essai 3,
mais inclinée de 30° depuis la verticale — 60° dans `CameraDeCarte.Inclinaison`, qui part de l'horizon, comme le SDK.

Le symbole `ARPENDO_MAPBOX` est posé par le `versionDefines` des asmdefs `Arpendo.Carte`,
`Arpendo.Carte.Tests` et `Arpendo.Editeur`, quand le SDK résolu est en 3.2.0 exactement. Sans lui,
`Arpendo.Carte` n'est pas compilée, rien ne s'enregistre, et `EcranJeu` prend `CarteAbsente`.

## La carte

`Arpendo.Carte` s'enregistre au chargement (`RuntimeInitializeOnLoadMethod`, avant la première
scène). `CarteMapbox` construit la carte par le code, sous un objet `Carte` : la carte du SDK
(`MapboxMapBehaviour`) et son module vectoriel avec ses couches (routes, eau, bâti). Deux
sous-classes, `CarteDuSdk` et `ModuleDesCouches`, ouvrent au code les champs que le SDK ne laisse régler
que par l'inspecteur. `CarteDuSdk` reprend aussi sa séquence d'initialisation, sans la demande de
localisation qu'elle porte : l'application la fait à son moment (spec UX §12.3). À relire à chaque montée du
SDK.

Les réglages de la carte — matériaux et couches — sont les sous-assets de
`Assets/Carte/Resources/ReglagesCarte.asset`, produits par un script d'éditeur. Il vit dans
`Arpendo.Carte`, sous `UNITY_EDITOR`, pour ne compiler qu'avec le SDK. Rien n'est copié du SDK :
ni scène, ni échantillon, ni matériau. Chaque passage garde le GUID de l'asset et réécrit ses
sous-assets. Le logo de l'attribution y est une référence à l'image du paquet du SDK. Il n'y a pas de
couche des parcs, qui ont la couleur du sol, et le bâti est plafonné à 15 m (spec UX §3.2).

```
unity run client --log-file client/Logs/<journal> --no-tail -- -nographics -executeMethod Arpendo.Carte.ProductionDeLaCarte.Produire
```

Sur Android, notre code ne garde le jeton Mapbox temporaire (« Le domaine ») qu'en mémoire.
`ICarte.Afficher` reçoit l'accès aux tuiles, `AccesAuxTuiles` (« Le domaine »), et deux classes en donnent le
jeton au SDK :

- `ConfigurationEnMemoire` rend le premier jeton à la place du fichier `MapboxConfiguration`, que le SDK
  ne sait lire que par `Resources.Load` : un `ResourcesAPI.overrideAPI` posé au démarrage de la carte,
  retiré dès cette lecture ou à la destruction de la carte. Le SDK y lit aussi `TelemetryEnabled` à
  faux. Sa validation du jeton et son comptage de l'utilisateur ne sont pas surchargés.
- `SourceDeTuiles` remplace la source de tuiles du SDK, qui garderait le jeton de sa création. Chaque
  tentative, reprise comprise, porte le jeton courant ; sans jeton valide, elle attend le suivant, et
  garde sa place parmi les 30 requêtes que le SDK mène de front. Refusée par Mapbox — 401, 403 ou 429 —, elle
  attend de même et repart, avec six tentatives neuves : le SDK, qui abandonnerait la tuile jusqu'au prochain
  mouvement de la carte, n'en sait rien. Une seule requête n'attend jamais, la description du jeu de tuiles : sans jeton,
  pendant un refus ou refusée elle-même, elle échoue aussitôt, sans quoi la carte ne finirait pas de s'initialiser et ne
  montrerait pas même ses tuiles en cache. L'adresse que le SDK journalise après
  ses six tentatives ne porte pas le jeton. Le cache de tuiles non plus : un nouveau jeton ne le vide
  pas.

La bibliothèque native de Mapbox, elle, écrit ce jeton : dans une base de `files/.mapbox/deferred_delivery`,
le dossier privé de l'application, avec l'événement qui compte l'utilisateur actif (relevé sur le
Nothing Phone le 24 décembre 2026, SDK 3.2.0). Une fois la ligne effacée, ses octets y restent. On
le laisse faire : ce comptage est la base de la facturation, et le jeton expire en une heure au plus.

Dans l'éditeur, `Afficher` reçoit `null` : le SDK lit le fichier de jeton du poste et garde sa source.
Sans ce fichier, il journalise deux erreurs au démarrage de la carte, « Need Mapbox Access Token »
puis une `Exception` sans message (`MapboxContext.LoadAndParseConfig`), et la carte reste sans tuiles.

Le fond est en quatre surfaces unies, sans éclairage, par deux shaders HLSL : `Fond.shader`, le sol,
l'eau et les routes, dont chaque matériau nomme sa surface, et `Bati.shader`, qui distingue le toit du mur
par la normale. Aucun matériau ne porte de couleur : `Client/Carte/FondDeCarte` pose celles de
`CouleursDuFond` (« Le domaine ») dans un tableau global de shader, `_CouleursDuFond`, au rang de
`SurfaceDuFond`, et les change avec le mode du téléphone, sans toucher aux tuiles. Le projet est en
espace gamma, sans conversion. Une surface de plus allonge ce tableau dans les deux shaders.

Tout se dessine dans l'ordre du peintre : `ProductionDeLaCarte` donne une file de rendu à chaque
matériau, le sol, l'eau, les routes, le bâti, puis les tuiles. Les décalages en hauteur des couches,
ceux de l'échantillon du SDK, ne décident plus de rien. Chaque surface écrit aussi au stencil ce
qu'elle devient dans un territoire, un rang d'`AplatDeTuile`.

La couche des tuiles (spec UX §3.3) se peint au plan du sol, par-dessus le reste. `CoucheDesTuiles`
donne un maillage à chaque paquet de `Territoires` (« Le domaine »), et ne reconstruit que ceux qu'un
changement touche. `Tuiles.shader` lit au stencil s'il colore du sol, une rue, un toit ou un mur : un
toit à cheval est coupé net à la frontière, sans que rien n'ait à calculer dans quelle tuile il est.
Une tuile possédée se dessine donc quatre fois, une par aplat, chacune avec son matériau ; une tuile à
prendre, une fois, mêlée au fond. Les couleurs et les largeurs de `CouleursDesTuiles` lui viennent de
`Client/Carte/TeintesDesTuiles`, en valeurs globales de shader, comme celles du fond.

Une capture s'anime sans réécrire de maillage à chaque image : son paquet garde la tuile telle qu'elle
était, et un maillage de plus, la tuile seule telle qu'elle devient, se fond par-dessus. Deux valeurs
globales de shader, tirées d'`AnimationDeCapture`, y suffisent.

Les tuiles entrent par `ICarte`, avant ou après l'affichage : `RemplacerLesTuiles` pour l'ensemble,
`ChangerLesTuiles` pour un lot, `CapturerLaTuile` pour celle où je me trouve, la seule qui s'anime et
fasse vibrer le téléphone. `Amorce` tire la vibration du Pont (« Le plugin Android »), et `EcranJeu` la donne à
`Afficher` ; la carte l'appelle elle-même, pour qu'aucune capture ne s'anime sans vibrer.

Les vraies tuiles viennent avec #230. D'ici là, `Client/Carte/TerritoireDeDemonstration` en montre
dans l'éditeur et la build de développement, captures rejouées en boucle ; la build de production ne
le contient pas.

`Client/Carte/Personnage` est le joueur (spec UX §3.4.1), sur la carte du SDK comme sur `CarteAbsente` : une capsule au
point suivi par la caméra, même quand elle est libre. À la fin de chaque image, il se tourne face à elle et se met à
l'échelle où une unité de son prefab fait un dp à l'écran ; il ne réveille le rendu que pour changer de couleur.
`Teindre` lui donne celle d'un `color_id`, autant de fois qu'il le faut : un rang, par instance, dans les couleurs que
pose `TeintesDesTuiles`, où le rang 0 est `outline`. `Personnage.shader` peint tout d'une fois et sans profondeur, dans
l'ordre des triangles — le disque de contact, le contour crème, le liseré sombre, le corps —, dans la file des
transparents, après toutes celles de `ProductionDeLaCarte` : le personnage passe devant les tuiles et les immeubles.

Son maillage, son matériau et son prefab, avec le nœud `socket_top` où s'accrochera un accessoire, sont produits sous
`Assets/Personnage/` par un script d'éditeur, qui porte toutes ses mesures, en dp : sa hauteur au-dessus du sol s'y
change en une ligne, et son disque suit l'inclinaison de la caméra, `Amorce.Inclinaison`. Un passage garde les GUID ; sans changement du script, il
n'écrit rien de neuf.

```
unity run client --log-file client/Logs/<journal> --no-tail -- -nographics -executeMethod Arpendo.Editeur.ProductionDuPersonnage.Produire
```

La vue est celle de `CameraDeCarte` (« Le domaine »), jamais celle du SDK. `Client/Carte/SuiviDeLaVue`,
commun aux deux cartes, pose la caméra d'Unity dessus, au plus une fois par image, quand la vue ou les
proportions de l'écran ont changé : le centre de la vue à l'origine du monde, 1 unité pour 1 000 m Mercator,
et les plans de coupe à 0,5 et 2 fois la distance au centre. Il donne ensuite la vue à la carte, dont le SDK
tire les tuiles de la caméra déjà posée. Avant la fin de l'initialisation du SDK, la caméra seule bouge.

`Client/Carte/SurfaceDeLaCarte` est ce que les doigts touchent : tout l'écran, au rang 0 des calques. Ce qui
est au-dessus et capte le toucher garde ses gestes ; le reste arrive à la caméra, à qui elle donne aussi la
hauteur de la vue et le temps qui passe. UI Toolkit dit quels doigts sont à elle ; où ils sont, et s'ils sont
encore posés, elle le lit à chaque image sur l'écran tactile de l'Input System (`Client/Interface/EcranTactile`),
car les événements accumulés pendant une image longue arrivent mélangés. Elle relit leur place avant chaque doigt
qui arrive ou s'en va, où la caméra commence un geste neuf. Sans écran tactile, à la souris de l'éditeur, les
événements suffisent. Elle lève elle-même les doigts dont le système perd la levée, et les reprend, une image plus
tard, aux contrôles qui les garderaient. Un tap, un double tap et un appui long ne font rien.

Un contrôle posé sur la carte ne garde que le tap : `Client/Carte/CessionDuDoigt`, un manipulateur qu'on lui
ajoute, donne à la surface un doigt qui y glisse de 24 dp, si la carte est juste dessous, et le contrôle ne
s'actionne pas. Il mesure ce glissement sur l'écran tactile, lui aussi. « Recentrer », l'attribution et ses liens la
portent ; le bandeau, les feuilles et les boîtes modales gardent tous leurs gestes.

`Client/Carte/HabillageDeLaCarte` est l'interface autour de la carte : le cadre ; le bandeau, qui dit pourquoi elle
tarde, puis, une fois ouverte, que Mapbox refuse ses tuiles (« Le démarrage »), et, avant l'un et l'autre, que la
session est perdue ; à son ouverture, `SurfaceDeLaCarte`, `VueDeRecentrer` et
`VueDeLAttribution` (`Attribution.uss`), le logo de Mapbox et ses trois liens, que Mapbox exige sur toute carte
de son SDK (spec UX §7.0). Le logo vient de `ICarte.Logo`, montré tel quel ; `CarteAbsente` n'en a pas, donc pas
d'attribution. Le cadre, le bandeau, « Recentrer » et les trois liens partagent, dans cet ordre, une seule hiérarchie de
lecteur d'écran, dans le calque de l'écran. Tout se retire d'un bloc (`Retirer`), et se repose tel quel (`Poser`).

Le cadre, lui, n'attend pas la carte : il est là dès l'entrée en partie, dans son calque. `Partie/CadreDuHaut`
(`Cadre.uss`) montre la couleur du joueur, son score et le temps restant de la partie, dans deux parties à la largeur
de leur contenu, sous une ligne qui contient la barre d'état. Le score y entre par `CadreDuHaut.Score`, `null` tant
qu'il n'est pas reçu : rien ne l'envoie avant #230. Le temps se relit à l'instant que donne
`TempsRestant.ProchainChangement`, au moins une fois par minute, et au retour au premier plan ; au-dessus de dix minutes,
il ne réveille donc pas le rendu. Les deux parties s'empilent à gauche quand leurs valeurs les plus larges
(`Score.LePlusLarge`, `TempsRestant.LesPlusLarges`), mesurées dans leur police à la taille du système, laisseraient moins
de 24 dp de carte entre elles : ni un score qui grandit, ni un format qui change ne déplacent rien en cours de partie.
`CadreDuHautTests` donne la taille de police où cela commence, à chaque largeur d'écran. Le bandeau se pose sous ce
cadre.

`Partie/CadreDuBas` fait 66 dp de haut, 72 à partir de 410 dp de large, ou la zone sûre du bas plus 40 dp si c'est
davantage. Sa hauteur (`layout.height`) et chacun de ses changements (`GeometryChangedEvent`) placent ce qui se pose
au-dessus de lui. `Client/Interface/ContourDuCadre` dessine l'un et l'autre d'un seul tracé, d'après leurs coins : le
fond, chaque coin arrondi de 18 dp, moins quand deux coins sont plus proches, et, en sombre, le trait de 1 dp. Tout le
cadre se touche au travers.

La mention est centrée dans ce cadre, à 30 dp au moins du bas de l'écran et hors de ses coins arrondis (`ZoneSure`,
« L'interface ») ; sur plusieurs lignes, aux grandes polices, elle l'agrandit (`CadreDuBas.Mention`). Elle vit dans son
propre calque, au-dessus des voiles, sur une bande à la couleur du cadre qui s'arrête à 9 ou 10 dp de son bord, sous la
place où mordra la pointe de « Partie ». Au-dessus d'une boîte modale, elle ne lui prend ni la lecture, ni le focus, et
un doigt qui y glisse ne déplace pas la carte.

`Client/Carte/VueDeRecentrer` (`Recentrer.uss`) est le bouton de la spec UX §7.2, dans le calque des contrôles
flottants : un hexagone de 54 × 62 dp, qui suit le bord du cadre du bas ; un doigt posé dans un coin de son rectangle
atteint la carte. Il est affiché tant que `CameraDeCarte.RecentrerVisible`. Il se retire dès le tap, et sa place garde
le toucher le temps du retour, qu'un double tap n'arrête donc pas.

`Client/RythmeDuRendu` règle le rendu une fois la carte ouverte, pour la batterie : 30 images par seconde
tant que l'écran change, une par seconde (`OnDemandRendering`) après une seconde sans changement,
l'application tournant toujours à 30, pour lire les doigts. Au repos, elle dort elle-même entre deux tours,
sous une cible de 1 000 images par seconde : à la cible de 30, Unity attendait la seconde entière d'un bloc,
sans lire un doigt (mesuré sur le téléphone le 27 décembre 2026). L'essai de décembre 2026 a mesuré, à une
image par seconde, 39 % de puissance en moins qu'à 30 images rendues
(`documents/refonte/essais/COMPTE-RENDU-TELEPHONE.md`). Un doigt, la caméra, une transition d'interface, un
texte, la relecture du système, le bandeau de la carte, la couleur du personnage, une tuile du SDK et la couche des
tuiles le réveillent. Tout autre changement à l'écran — une animation menée par le code, par exemple — appelle
`RythmeDuRendu.Reveiller()`, ce que `Indicateur` ne fait pas. Avant la carte, rien ne change, et l'écran Jeu retiré, il rend au moteur ses réglages : les écrans d'entrée ont des
indicateurs et un curseur de saisie.

### L'écran Jeu

`Client/EcranJeu` tient l'écran Jeu : son cadre dès l'entrée en partie (`Entrer`), puis, au premier jeton, la carte, son
habillage, le personnage et le rythme du rendu, créés une seule fois (`OuvrirLaCarte`).

La session peut se perdre en partie : `EcranJeu` reçoit l'issue de chaque échange de `ClientAuthentifie` (« Le
compte »), quel que soit l'appel, s'il est parti l'écran affiché : un échange d'avant a pu partir avec une session perdue
depuis. Au retour au premier plan, il relit la partie : son terme suit l'heure du téléphone, qui a pu être corrigée, et
l'issue de l'échange dit si la session vit encore ; un jeton d'accès encore frais ne dirait rien d'une session remplacée,
que le serveur vérifie à chaque requête.
`SessionEnPartie` (« Le domaine ») dit ce que devient chaque issue :

| Issue, en partie | Rendu |
|---|---|
| session perdue, sauf compte banni | le bandeau de priorité 4, au texte de sa cause, avec « Se connecter » ; la carte et le score restent, le temps continue, et plus aucun jeton de carte ne se demande |
| compte banni, du relais ou du serveur ; aucune session ; mise à jour requise | aussitôt, la séquence de démarrage, qui retrouve la cause : la modale, l'écran Connexion, ou l'écran bloquant |
| toute autre | rien |

« Se connecter » retire tout l'écran Jeu, à l'écran comme au lecteur d'écran, et relance la séquence. Elle ramène en
partie, à la couleur et au terme relus, ou à l'Accueil. L'objet d'`EcranJeu` n'est actif que tant qu'il est affiché, avec
le pilote du jeton et le rythme du rendu, qu'il porte. La carte, elle, reste active sans être rendue — la caméra ne voit
plus aucune couche — : la désactiver couperait l'initialisation du SDK, qui est une de ses coroutines. Les requêtes de
tuiles en route finissent, retiré ou non : elles sont des coroutines de `Runnable`, un objet du SDK que rien ne détruit.

## La scène

`Assets/Scenes/Jeu.unity` est la seule scène, et la seule de la liste de build. Elle contient la
caméra principale et la racine `Amorce`, qui porte `Amorce` et un `UIDocument` sur
`Assets/Interface/Panneau.asset` ; aucun UXML, les vues se construisent en C#. La carte n'y est pas :
`EcranJeu` la crée.

La scène et la liste de build sont produites par `Arpendo.Editeur.SceneDeJeu.Produire()`, jamais
écrites à la main : elles se changent dans ce script, puis se rejouent. Chaque passage réécrit toute
la scène, car Unity tire au hasard les identifiants locaux des objets qu'il crée.

```
unity run client --log-file client/Logs/<journal> --no-tail -- -nographics -executeMethod Arpendo.Editeur.SceneDeJeu.Produire
```

Chaque passage pose aussi sur le panneau son thème, `Assets/Arpendo/Client/Interface/Theme.tss`, et
son échelle : taille physique constante à 160 dpi de référence, la densité où un dp vaut un pixel
sous Android (« L'interface »).

## L'interface

`Assets/Arpendo/Client/Interface/` porte les composants que les écrans assemblent, et ce qu'ils
lisent.

`Theme.tss` : le thème du panneau, écrit comme du texte. Il importe le thème par défaut d'Unity
(`unity-theme://default`), puis les jetons, `Typographie.uss` et une feuille par famille de
composants.

`Systeme` : ce que l'interface lit du système — le mode clair ou sombre, l'échelle des animations,
celle de la police —, au rattachement d'une vue, à chaque retour au premier plan, et application
ouverte quand le mode (`AndroidApplication.onConfigurationChanged`) ou l'échelle de police change.
Les animations se lisent par JNI (`animator_duration_scale`), et rien ne signale leur changement. La
hauteur du clavier logiciel aussi (`ClavierDAndroid`) : `TouchScreenKeyboard.area` est nul sur Android. Et le
plus grand rayon des coins de l'écran (`CoinsDAndroid`), à partir d'Android 12 ; `null` si le système ne le
donne pas. L'interface n'y règle qu'une chose, ses barres (`Page`, plus bas).
Un test y met le sien (`FauxSysteme`), à chaud.

`Apparence` en tire deux classes, sur la racine de l'interface : `sombre`, que `Jetons/Sombre.uss`
attend pour redéclarer les couleurs, et `sans-animation`, que `Jetons/SansAnimation.uss` attend pour
mettre toutes les durées à 0. Elle y pose une troisième classe, `grand-palier`, d'après la largeur de
l'écran, à partir de 410 dp : `Jetons/GrandPalier.uss` l'attend pour agrandir le texte et les boutons
(spec UX §1.2). Les vues ne lisent que des variables : elles changent de mode ou de palier sans être
recréées. L'éditeur est en mode clair, animé.

`Calques` : la pile de calques de la spec UX §2.2, racine de l'interface dans le seul `UIDocument`.
Un calque par rang z, plein écran, qui ne capte aucun toucher par lui-même ; un de plus est une ligne
de l'énumération `Calque`. Elle est seule à poser la hiérarchie du lecteur d'écran : une vue lui offre
la sienne (`Calques.Offrir`), celle du calque le plus haut l'emporte — la modale sur l'écran —, et elle
la repose chaque fois que le lecteur s'allume. Le calque qui s'offre peut nommer un porteur du focus : tant
qu'il est le plus haut, le focus lui revient dès que plus rien ne l'a, sans quoi le retour Android se
perdrait. `ZoneSure` : le cadre de tout ce qui se lit ou se touche
(§2.3), dans chaque vue ; les fonds et le voile restent dehors, bord à bord. Sur un écran qui peut porter une saisie,
`new ZoneSure(suitLeClavier: true)` garde aussi son contenu au-dessus du clavier logiciel qui sert l'un de ses champs, et
porte la classe `zone-sure--clavier` tant que ce clavier est ouvert ; sa hauteur se relit à chaque image.
`enHaut: false` ôte la marge du haut, pour un parent qui n'y touche pas ; `enBas: false`, celle du bas, pour un
contenu dont la place la compte déjà. `horsDesCoins: true` garde ce qui est posé au bas de l'écran, à 16 dp
au moins de ses côtés, à 30 dp au moins du bord et à 8 dp de l'arc des coins (§2.3), même barre du système masquée ; un rayon
inconnu compte 48 dp.

`Page` : la base des pages qui couvrent la carte — l'attente, la Connexion, le pseudo, l'Accueil, les couleurs, « Lève la
tête », la mise à jour. Les barres du système, d'état et de navigation, y sont visibles, et masquées sur l'écran Jeu.
`Calques` seul en décide, sur ce que portent ses calques, chaque fois qu'une vue s'offre et à chaque relecture du système :
une page de plus hérite de `Page`, et n'a rien à demander. Chaque barre prend sa teinte de ce que la page met
dessous. L'heure et les icônes de la barre d'état sont claires, foncées là où `Page.HautPale` : le ciel de « Lève la tête »,
de jour (spec UX §6). Les boutons de la barre de navigation sont clairs, foncés là où `Page.BasPale` : les pages sur le
signe, de jour.

`ISysteme.PoserLesBarres` les pose par JNI (`FenetreDAndroid`), sur le fil d'interface d'Android : `WindowInsetsController`
depuis l'API 30, les drapeaux de la vue racine avant. `Screen.fullScreen` n'y suffit pas : à faux, Unity 6000.3 garde la
barre d'état masquée quand le rendu passe sous l'encoche, et arrête la page au-dessus de la barre de navigation. L'application
démarre donc en plein écran (`Reglages`), et les barres se posent par-dessus des fonds bord à bord. Unity les masque chaque fois
que la fenêtre reprend le focus ; la relecture qui suit les remet.

`Screen.safeArea` ne compte que les encoches : `ISysteme.ZoneSure` en retire aussi ce que couvrent les barres, dès qu'elles
sont demandées, et `Calques` fait relire l'interface quand elles paraissent ou se masquent. `ZoneSure` écarte donc le contenu,
jamais les fonds.

`FondDeLaCamera` : la caméra principale s'efface sur `surface-dim`, unie, et suit le mode à chaud. C'est
ce qu'on voit avant la carte, et derrière elle. Le C# ne lit une variable
que sur l'élément qu'une règle USS vise : `Calques.uss` y reprend le jeton, seule source de la couleur.

`Texte` et `Bouton` (`Typographie.uss`, `Boutons.uss`) : tout texte affiché, à son style et à l'échelle
de police du système, et les boutons : celui d'action (58 / 64 dp, accent), le secondaire (48 dp, contour
et libellé en accent), le bouton texte (48 dp), le lien, son pendant en petit, celui de
Google (`Connexion.uss`), et trois à icône seule, que leur libellé nomme au lecteur d'écran : la flèche (84 × 60 /
90 × 66 dp, accent), le geste de convention sans fond (48 dp), et le flottant, un hexagone de 54 × 62 dp sur la carte
(`Recentrer.uss`). Un texte se replie, un bouton grandit avec lui. Désactivé (§1.9), un
bouton prend des couleurs en retrait, sans l'opacité du thème d'Unity ; celui de Google garde les siennes, à
38 % d'opacité. Sous la classe `page-verte`, celle d'un fond vert bord à bord, le texte est en `on-frame`, le
bouton d'action s'inverse le jour (§1.9), un lien est souligné et le glyphe d'un avertissement a sa couleur (§1.5).
`Pointe` dessine au `Painter2D` la surface de l'action, du secondaire et de la flèche, en pointe des deux côtés
(§1.3) : son fond, son contour et l'avancée de ses pointes lui viennent de l'USS, et l'avancée ne change pas quand le
bouton grandit. `--pointe-gauche` dit son bord gauche : 1, une pointe ; 0, un bord droit ; -1, une entaille où une autre
pointe s'emboîte. Un bouton en porte deux, son état pressé sur son état normal : l'appui ne change que l'opacité du
premier, rien ne se redessine. La cible tactile reste le rectangle.
`SurfaceHexagonale`, sur la même base (`Polygone`), est l'hexagone d'un joueur, dont la vue donne la couleur, celui du
bouton flottant et la puce d'une boîte modale ; lui seul se touche, et non son rectangle.
`Texte.CentrerSurLaPremiereLigne` tient une icône au milieu de la première ligne du texte
qu'il accompagne, à toute échelle de police ; `Texte.AmenerEnVue` fait défiler jusqu'au
message qui paraît, ou jusqu'à ce qui se lit avec lui.
`Bouton.EnCours` y remplace le libellé ou l'icône par un `Indicateur` (§13.2), qui tourne même animations coupées.
`LigneDeMessage` est le message sous un champ ou une action (§1.9), en `type-label`, derrière l'icône de son état, ou
une phrase à icône que la page place, en `type-body` ; vide, elle ne prend aucune place.
`Hexagone` porte la géométrie de l'hexagone, en fonctions pures : ses sommets, ce qu'il contient, ce qu'une droite en
coupe.
`DoubleAppui.Ignorer` rend une page, ou un contenu, sourde aux doigts les 500 ms qui suivent son apparition : le second
appui d'un double appui ne prend pas le bouton qui vient d'en remplacer un autre à la même place. Le lecteur d'écran
n'attend pas. Dès leur fermeture, le temps de leur sortie, la boîte modale et la feuille sont sourdes aussi, et
`DoigtsPoses.Annuler` y reprend le geste des doigts déjà posés, qui appuieraient encore un bouton en se levant.

`Icone` : un dessin de Phosphor à 24 dp (§1.8), sa couleur à la feuille de qui le porte. Une icône de
plus est une constante, ajoutée à `Icone.Glyphes`, que l'atlas de la police porte (« `Polices/` »).

`VueDuBandeau` et `Modale` (`Bandeau.uss`, `Modale.uss`), dans leur calque : le bandeau unique, à qui
l'écran donne toutes les conditions vraies et leurs textes, et qui montre celle que `Bandeau.Resoudre`
retient. Sur une page qui a un titre en haut, il se pose sous sa ligne (`LigneAuDessus`), à toute échelle de police.
Une action seule est à côté du message, et descend dessous dès qu'un mot, de l'un ou de l'autre, s'y
couperait, mesuré sur les textes (§2.4) ; plus haut que la zone sûre, il s'y arrête et défile. Puis la boîte modale
(§2.6), qui reçoit tous ses textes : un titre s'il en faut un, un corps, des conséquences à puce et un mot à écrire
s'il y en a, une action et son annulation. Celle-ci se désigne au constructeur : elle est sous l'action, à `space-12`,
et le retour Android l'appuie ; sans elle, il ne ferme rien. `saisieRequise` ajoute la
consigne, le mot en gras, et `ChampDuMot` : l'action attend que `MotAConfirmer` (« Le domaine ») y reconnaisse le mot, et la
boîte se centre au-dessus du clavier, le champ et les boutons en vue. Trop haute, tout son contenu défile. `Modale.EnCours`
montre l'indicateur dans l'action et tait le reste. `Modale.Echec` s'écrit dans l'écart des deux boutons, qui ne grandit que
si le message n'y tient pas, et s'annonce ; la frappe et le nouvel envoi l'effacent. Chaque ouverture repart d'un champ vide,
sans échec, du haut.
`OuvertureAnimee` porte leur entrée et leur sortie, en `motion-base`, et celles de la feuille et de
« Recentrer ». Deux choses restent à l'écran : la disparition seule du bandeau
(`EntreeDuBandeau.DisparitionSeuleMs`), et le délai de son « Réessayer ».

`FeuilleModale` (`Feuille.uss`), dans son calque, entre le bandeau et la boîte modale : la feuille unique
de la spec UX §2.5, au bas de l'écran. Une bande verte porte son titre, sous les deux coins rentrants que dessine
`ContourDuCadre` ; dessous, le corps que lui donne qui l'ouvre, d'un bord à l'autre, avec de quoi l'ajouter au lecteur
d'écran après le titre. Elle a la hauteur de son contenu, jusqu'à 55 % de l'écran ; au-delà, le corps défile. Il peut en
changer, feuille ouverte. Le glissement de la bande, un appui au-dessus de la feuille et le retour Android ne la ferment
pas : ils lèvent `FermetureDemandee`, et qui la tient appelle `Fermer` ou non. `Annulable` à faux coupe les trois, et la
bande ne bouge plus. Fermée ou rendue non annulable sous le doigt, elle abandonne le glissement en cours ; rouverte, son
corps repart du haut. `GlissementDeFermeture` porte le geste et son seuil, que la spec ne fixe pas : un tiers de la
hauteur, ou un geste vif. Elle suit le clavier d'un champ de son corps (§2.3), pas celui d'une boîte ouverte au-dessus d'elle.

`EcranDeMarque` (`Marque.uss`) : la page verte de la spec UX §2.1, §4 et §11.2, base de
`Demarrage/EcranDAttente`, attente puis échec, de `Compte/EcranDeConnexion` et de
`Demarrage/EcranDeMiseAJour`, dont le bouton ouvre la fiche Google Play de l'application. Le relief et le signe
se placent d'après l'écran ; le nom, au-dessus d'une réserve invisible, la même sur tous ces écrans, où le plus
long message, la phrase d'acceptation, le bouton et les liens sont composés à 100 % (`Texte`, `fixe`). Tous trois
sont donc au même pixel dans tous les états et à toute échelle de police, et l'action à la même hauteur tant que
le message tient dans sa place. Ce que l'écran affiche se pose sur la réserve, et défile s'il la dépasse, l'action
comprise. Un message prend la place
de l'accroche, avec son glyphe.

- `Signe` : le signe, dessiné au `Painter2D` dans son carré, celui du `viewBox` de `signe-arpendo.svg`.
  `Signe.Carre` donne ce carré d'après le centre de l'hexagone, et le tracé — `Hexagone`, `Oeuf`,
  `RayonDeLAnneau` — se lit par qui le dessine autrement.
- `Forme` : une forme en maillage déjà triangulé, d'une teinte, que l'USS lui donne avec son fichier et son
  opacité. Elle se pose sur le carré du signe et en déborde ; elle ne se redessine que si sa taille, son fichier
  ou sa teinte change, et refuse un fichier mal formé.
- `SigneDePres` : le signe vu de tout près (§4), fond du pseudo, de l'Accueil et de la couleur, à la même place :
  l'œuf et l'hexagone au `Painter2D`, l'anneau par la `Forme` de la trame. Il descend de ce qu'il lui manque pour porter la plus
  haute des têtes de ces trois pages, qu'il compose, invisibles, dans la zone sûre, et mesure ligne à ligne
  (`Texte.Lignes`) ; à 100 %, sous une barre d'état de 24 dp, il ne lui manque rien. `PoserDessous` fait suivre ce qui est sous lui, et
  `PoserDansLOeuf` pose un dessin sur son œuf, sous sa trame. La classe `tete` place un titre où il l'a mesuré ;
- `EcranDuSigne` : la page posée sur lui, base du pseudo, de l'Accueil et de la couleur. Sa tête est sur l'hexagone ; ce qui
  défile, dessous, s'arrête au-dessus du clavier, ou à la marge du bas du dessin, 34 dp ou 5 % de la hauteur, hors des coins ;
- `Logotype` : le nom sur toute la largeur qu'on lui donne, du trait de sa première lettre à celui de sa
  dernière, d'après les métriques de la police.

`Compte/EcranDeConnexion` (`Connexion.uss`) : l'écran Connexion de la spec UX §4, une vue sans logique —
`Afficher` lui donne son état, elle lève `ConnexionDemandee`, et `PiloteDeConnexion` la mène. Sous l'action, la
phrase d'acceptation et les deux liens. Le bouton de Google, blanc dans les deux modes,
prend ses couleurs, son contour et ses écarts aux règles de marque de Google, et son logo,
`Images/logo-google.png`, à la page qui les porte, tel quel ; sa police reste Roboto, quand ces règles
demandent Google Sans.

`Compte/EcranDuPseudo` (`Pseudo.uss`) : la page du choix du pseudo (§4.1), une vue sans logique, que
`PiloteDuPseudo` mène, sur `SigneDePres`. Le champ est à la même hauteur clavier ouvert ou fermé ; « Continuer » est en
bas, ou au-dessus du clavier. Quand ce qui est sous le signe n'y tient plus, à 200 % clavier ouvert surtout, tout
défile, « Continuer » compris, et un message qui change ramène en haut. Toucher « Continuer » ou « Réessayer »
laisse le focus au champ : le clavier, en se fermant, ôterait le bouton de sous le doigt, et Unity
perdrait l'appui.

`Compte/VueDesParametres` (`Parametres.uss`) : le corps des Paramètres (§8), une vue sans logique, que
`PiloteDesParametres` mène, dans une `FeuilleModale`. L'identité, « Permissions », les liens et leur flèche, puis, au Menu
seulement, « Se déconnecter de Google » et « Supprimer mon compte » ; en partie, ce dernier nom est celui du lien vers la
page web. Une ligne est un `Bouton.Ligne`, touché d'un bord à l'autre, et lève `LigneTouchee` ; un message paraît sous la
sienne. « Permissions » ne dit pas encore ce qui est autorisé (#229). En partie, rien n'ouvre encore cette feuille.

`SortiesDAndroid` ouvre, par une intention Android et JNI, les réglages de l'application et un e-mail déjà adressé, ou dit
qu'aucune application n'a pu l'ouvrir ; les pages web passent par `Application.OpenURL`.

`Partie/EcranDAccueil` (`Accueil.uss`) : l'Accueil (§5), une vue sans logique, que `PiloteDeLAccueil` mène, sur
`SigneDePres` : le nom et l'accroche sur l'hexagone, « Rejoindre une partie » puis « Créer ta partie » collés en bas,
chacun avec son message. L'icône Paramètres est en haut à droite, dans les 48 dp que lui laisse la tête de la page :
elle lève `ParametresDemandes`. Le clavier passe devant les blocs, qui gardent leur place dans la colonne : tant que la
saisie a le focus, elle défile de ce qu'il faut pour que « Rejoindre une partie » reste au-dessus de lui, chaque fois
que la place visible ou la hauteur de ce bloc change, ou qu'il bouge sans que le joueur ait défilé ; trop haut pour la
place qui reste, à 200 %, il s'y montre à partir du champ, sa flèche avec lui. Fermé, tout revient en `motion-base`.
Toucher la colonne ailleurs que la saisie lui laisse le focus, pour la raison de « Continuer », et pour que « Créer ta
partie » s'atteigne en défilant.

`Partie/EcranDeLaCouleur` (`Couleurs.uss`) : la page des couleurs (§5.3), une vue sans logique elle aussi, sur
`SigneDePres` : `MorceauDeCarte` entre l'anneau et l'œuf, `GrilleDesCouleurs`, et « Suivant » ou « Jouer » en bas. Les
couleurs sont au milieu de la place qui va de l'œuf au bouton. Le message, ⚠, paraît sous elles ou au-dessus du bouton, et se
prend sur le vide du bas : elles ne bougent que s'il n'y tient pas. À 200 %, tout défile, bouton compris.

`Partie/EcranLeveLaTete` (`Leve.uss`) : « Lève la tête » (§6), une page verte sans relief. `Horizon`, son image, prend la
place que le texte laisse, du haut de l'écran à 3 % de la hauteur au-dessus du titre, un quart de l'écran au moins : au-delà, le
texte défile sous elle. Le titre est en `type-hero`, plus petit s'il ne tient pas, coupé après son premier mot. La place du
message, entre les règles et « Jouer », est gardée tant qu'il ne paraît pas : le titre ne bouge à aucune échelle de police.

`Arpendo.Client.Rendu.Tests` vérifie chaque écran en `fr-XA`, la police du système à 200 %, dans les deux
modes à 360 × 800, et en clair à 461 × 1024 : tout texte entier, rien hors de son parent, aucun
recouvrement, et chaque bouton atteignable, en défilant s'il le faut. Un écran de plus est une ligne de la table `Ecrans` de
`LocaleAllongeeTests`.

À une densité où un dp n'est pas un nombre entier de pixels, UI Toolkit arrondit la largeur et la hauteur d'un élément selon sa
place. Un `GeometryChangedEvent` qui pose une place d'après la mesure de ce qu'il déplace peut donc le faire à chaque image,
sans fin : mesurer autre chose, ou ne changer qu'au-delà de 1 dp. `MiseEnPageStableTests` met en page chaque état des pages à
une telle densité ; un état de plus est une ligne de sa table `Etats`, ou d'`EtatsDuJeu` pour l'écran Jeu, dont il vérifie
aussi qu'une relecture du système ne déplace rien.

Les champs de saisie, celui du choix du pseudo (spec UX §4.1), celui du code, sur l'Accueil (§5.2), et celui du mot
d'une confirmation (§2.6), `ChampDuMot`, un rectangle en `type-body` dans la boîte modale :

- `ChampDeSaisie`, leur base : une `SaisieFiltree` sans autocorrection, son clavier logiciel et sa longueur
  maximale, `hideMobileInput` vrai, la valeur retenue au banc (#158, décision 7), puis une `LigneDeMessage`. Il expose
  la saisie, le message, et `AjouterA`, qui donne à la saisie et à ce qui la suit leurs nœuds dans la
  hiérarchie d'accessibilité de l'écran. Son contour, un élément derrière le texte que chaque champ dessine, dit le
  focus et le refus sans rien déplacer. Un texte que l'application remet dans la saisie passe par `Remplacer`, qui
  l'écrit aussi au lecteur d'écran et au clavier logiciel : ouvert, celui-ci remet le sien dans la saisie toutes les
  100 ms. `SaisieFiltree` est un `TextField` qui filtre ce relevé sans l'écrire au clavier, ce que ferait celui d'Unity :
  l'écriture remplace tout son texte, et perd une lettre tapée depuis. Quand le texte retenu n'a pas la longueur de celui du
  clavier — caractère écarté, refus, coupe —, il s'y écrit 500 ms après la dernière frappe. Un
  toucher du champ l'y écrit aussitôt, même si seule la casse diffère ;
- `Compte/ChampDuPseudo`, sous `Assets/Arpendo/Client/` : clavier `Default`, 16 caractères, le
  pseudo en `type-hero` sur un trait de 3 dp, à 24 % de la largeur de l'écran, plus petit dès qu'il ne tient plus sur sa ligne, mesuré.
  L'icône de l'état, ou l'`Indicateur` d'une vérification, est au bout de la ligne.
  À côté de ✓, « Définitif » et son cadenas prennent la place du message. Il ne juge rien : il signale la frappe et la validation — touche d'action,
  soumission de navigation, perte du focus —, et `ChoixDuPseudo` (« Le domaine ») lui donne son
  message ;
- `Partie/ChampDuCode`, avec sa flèche, son icône « coller » et leur message : un seul champ en pointe (`Pointe`), où
  six traits tiennent la place des lettres à venir. La flèche s'y emboîte à 4 dp ; la saisie et « Coller » s'arrêtent à
  8 dp de sa cible. Dès que le code, entier, n'a plus sa place à côté de « Coller », mesuré, la flèche passe dessous ;
  elle ne remonte que s'il a 1 dp de plus.
  S'il ne l'a toujours pas, à 200 % sur un petit écran, il rapetisse de ce qu'il faut (`MesureDeTexte.Ajuster`).
  « Coller » lève `CollerDemande` : `PiloteDeLAccueil` lit le presse-papiers (`GUIUtility.systemCopyBuffer`), et
  `EntreeEnPartie.Coller` y cherche le code. Clavier `ASCIICapable`, `CodeDePartie.Saisir` à chaque
  changement — `Normaliser`, qui coupe à 6 caractères, sauf qu'un code complet refuse la frappe qui
  l'allongerait au lieu de perdre son dernier caractère ; la saisie brute n'est pas bornée, pour
  qu'un collage « K7M P2Q » garde son dernier caractère —, curseur recalé sur les caractères gardés ;
  une simple mise en majuscules n'y touche pas. Il signale la frappe, filtrée ; `EntreeEnPartie` lui
  donne son message. Vide, il n'en a pas : son aide ne se lit qu'au lecteur d'écran.

Dans une build de release, la bibliothèque de saisie d'Android que livre Unity (GameTextInput, étiquette
`gti.InputConnection`) peut écrire au journal d'Android, en niveau D, le texte d'un champ. Mesuré sur
l'émulateur le 31 décembre 2026, au clavier tactile, par `logcat -b all` : le code de partie y paraît
(`setState: 'KWYHUX'`) ; le pseudo aussi, à une frappe pendant l'envoi, mais pas quand on ne fait que le taper ; un curseur
déplacé au doigt n'a pas été essayé. Ce journal ne se lit que par l'application elle-même, par adb ou dans un
rapport de bug. Aucun réglage du client ne le coupe sans la réduction du code (R8), qui n'est pas activée.

`Champs.uss` porte leurs styles, chaque valeur en variable de `Jetons/` hors les mesures que son en-tête nomme. La saisie du code est en `type-mono` : Roboto
Mono, interlettrée de 0,30 em.

Les autres composants de l'entrée en partie, sous `Partie/`. Chacun affiche l'état qu'on lui donne et
n'en change pas de lui-même : il lève le geste du joueur, et qui le tient répond.

- `CurseurDeDuree` (`Curseur.uss`, §5.1) : le titre « Créer ta partie », la durée choisie au bout de sa ligne, et les
  huit crans, en points sur le rail, la partie parcourue en accent, sous une poignée hexagonale. Toute la ligne du rail
  se saisit ; `CranLePlusProche` aimante l'appui comme le glissement. Un `ScrollView` reprend le doigt que
  capture l'un de ses éléments : le curseur arrête l'événement avant lui. Flèches au clavier, un seul nœud
  `AccessibilityRole.Slider` au lecteur d'écran, qui lit la durée en toutes lettres et l'incrémente ;
- `GrilleDesCouleurs` (`Couleurs.uss`, §5.3) : les dix `PastilleDeCouleur`, en quinconce, cinq et cinq ; `Places` en donne
  la taille et l'écart d'après la largeur de l'écran. En lecture, l'indicateur les remplace après 600 ms, aussitôt si
  c'est « Réessayer » qui relit ; en échec, le message et « Réessayer ». Elle garde sa hauteur ;
- `PastilleDeCouleur` : un hexagone au `Painter2D`, dont la cible est l'hexagone et non son rectangle (§1.4). Prise, son
  dessin rayé remplace le plein en `motion-fast`. La coche est crème, ou à l'encre sur les quatre couleurs les plus claires
  (§1.5) ;
- `MorceauDeCarte` (`Couleurs.uss`, §5.3) : un quartier de Paris entre l'anneau et l'œuf du signe vu de près. Il remplit
  le carré du signe, comme une `Forme`, et son fichier donne, couche par couche, ce qui s'y dessine. `Teinte` donne à chaque
  surface sa couleur sur la carte du jeu, `CouleursDuFond` ou `CouleursDesTuiles`, dans le mode du système ; sans couleur
  choisie, les trois tuiles sont libres ;
- `Horizon` (`Leve.uss`, §6) : le soleil, trois collines et un village au `Painter2D`, au tracé de
  `documents/audit-visuel/directions/g/etats/leve.js`, que `HorizonTests` compare nombre par nombre. Il se rogne sans se
  déformer, le fond centré, le village au bas, et ne se redessine que si sa taille ou le mode change.

Les couleurs des joueurs viennent de `PaletteDesJoueurs`, par `CouleurDuJoueur`, jamais d'une feuille de style.

Quatre outils, réutilisables par les vues :

- `Accessibilite.AjouterLeChamp` : le nœud `AccessibilityRole.TextField` d'un champ, son libellé et
  son indication, sa valeur, son cadre suivi à chaque mise en page, le focus donné au champ quand le
  lecteur d'écran l'active. UI Toolkit n'a pas de pont vers TalkBack : la hiérarchie se construit à
  la main (ADR `client-05`, « Contexte »), par le module intégré `com.unity.modules.accessibility`
  du manifeste. `Accessibilite.AjouterLeTexte` et `Bouton.AjouterA` donnent le leur à un texte et à
  un bouton, `Accessibilite.Ajouter` à un élément d'un autre rôle ; celui d'un élément masqué ou sans texte est
  inactif, et le lecteur d'écran passe outre. `Accessibilite.Annoncer` lui fait lire un texte apparu, sans déplacer son focus ;
- `EchelleDePolice.Suivre` : la taille que l'USS donne à un texte, multipliée par l'échelle de police
  de `Systeme`, à chaud. UI Toolkit ne suit pas celle d'Android, que la spec UX §1.2 veut suivie
  jusqu'à 200 %. La règle USS donne cette taille en `--taille-du-texte`, sans unité, que lit le C# : la
  taille posée suit aussi un changement de palier ou de classe. Un `font-size` pris à un jeton de taille n'aurait aucun effet ;
- `MesureDeTexte` : la taille d'un contenu sur une seule ligne, le plus grand corps où ses lignes tiennent dans une
  largeur, et les métriques de ses lettres dans une police ;
- `Ecran` : le passage des unités du panneau aux pixels de l'écran.

`Jetons/` : les jetons de la spec UX §1 en variables USS (ADR `client-07`, « Jetons d'interface »),
aux noms des jetons de la spec. `Commun.uss` porte les espacements, les tailles du texte, les
formes, les cibles tactiles et le mouvement d'interface ; `GrandPalier.uss`, ce qui change à partir de 410 dp
de large ; `Clair.uss` et `Sombre.uss`, les couleurs de chrome de chaque mode, sous les mêmes variables, toutes
celles de la spec ; `SansAnimation.uss`, les durées à 0. Une taille de texte y entre avec son premier emploi. Une
mesure de l'ancien dessin, qui n'a plus de jeton, est écrite dans la feuille de l'écran qui l'emploie encore.
Une valeur se relit dans la spec, jamais ailleurs. 1 px y vaut 1 dp : `Assets/Interface/Panneau.asset` est en
taille physique constante à 160 dpi de référence (« La scène »). Ce qu'USS ne sait pas porter —
l'interligne, une graisse autre que `bold`, l'ombre d'une élévation, les chiffres tabulaires — est dit
en commentaire, au jeton. `letter-spacing` s'y écrit en px mais se compte en centièmes de cadratin :
`2px` vaut 0,02 em (mesuré par `EcransDeMarqueTests`, 6000.3.30f1).

`Formes/` : le relief de la page verte, une forme par teinte, la trame du signe vu de près (§4), et le quartier du
morceau de carte (§5.3). Les scripts de `Formes/Outils~/`, que l'éditeur ignore, les écrivent, au format que dit
`formes.py` ; ils les refont à l'octet près. `preparer_formes.py` tire les trois premières des tracés de
`documents/audit-visuel`, `preparer_quartier.py` le quartier d'un extrait versionné de la BD TOPO® de l'IGN,
`bd-topo/extrait.json`. Depuis la racine :

```
uv run "client/Assets/Arpendo/Client/Interface/Formes/Outils~/preparer_formes.py"
uv run "client/Assets/Arpendo/Client/Interface/Formes/Outils~/preparer_quartier.py"
```

Avec `--telecharger`, le second refait d'abord l'extrait depuis le service de l'IGN. La licence exige de citer la source
et la date des données : `bd-topo/LICENCE.md` et le pied des conditions d'utilisation (`infra/site/cgu.html`) les
portent, et `api/tests/test_site.py` compare ces dernières à l'extrait.

`Polices/` : Lato en `Regular` et `Bold`, soit 400 et 700, pour tout le texte — les fichiers de
`documents/audit-visuel/directions/d/polices/`, sans changement : la licence réserve le nom à la police
intacte —, Roboto en `Medium`, soit 500, pour le logotype et le bouton Google, Roboto Mono en `Medium`, pour le
code de partie (dépôt `googlefonts/RobotoMono`, commit `111eb14`), et Phosphor, graisse Regular (v2.1.2), avec
leurs licences : `Lato-OFL.txt`, `Roboto-OFL.txt` et `RobotoMono-OFL.txt`, la SIL Open Font License 1.1, et
`Phosphor-LICENSE.txt`, MIT. Elles sont importées par défaut.

À côté de chacune, son `FontAsset`, que désigne `-unity-font-definition`, et ses variantes d'interligne.
`Arpendo.Editeur.PolicesDInterface.Produire()` les écrit, jamais une main ; un passage de plus garde
leurs GUID :

```
unity run client --log-file client/Logs/<journal> --no-tail -- -nographics -executeMethod Arpendo.Editeur.PolicesDInterface.Produire
```

Une feuille de style importée avant l'asset qu'elle désigne ne le voit pas : elle se réimporte, un
changement de son texte suffit.

Ils sont statiques : leur atlas, le français complet et « © » pour Lato et Roboto, l'alphabet du code
(`CodeDePartie.Alphabet`) pour Roboto Mono, `Icone.Glyphes` pour Phosphor, est dessiné par ce script.
Dynamiques, ils se rempliraient dans l'asset du projet, qu'un Play Mode suivi d'un enregistrement
salirait. Un caractère hors de l'atlas se dessine dans une police du système. Le crénage n'y est pas :
celui de Roboto aurait porté chaque asset au-delà de `garde-taille`.

Chacun porte aussi l'interligne de la spec UX §1.2, qu'USS n'a pas, en part de la taille. Un autre rapport est
une variante, une ligne de `PolicesDInterface.Variantes` : `Lato-Bold-headline.asset` a les tables de
`Lato-Bold.asset` et son interligne à elle, sans copier ni l'atlas ni le matériau, qu'elle désigne.
`Lato-Regular.asset` désigne `Lato-Bold.asset` pour sa graisse 700 : un `<b>` dans un texte en `type-body` prend la
vraie graisse. Un seul rapport sert les deux paliers d'un jeton quand la hauteur de ligne, qu'UI Toolkit arrondit au
pixel supérieur, tombe juste à chacun, à 100 % comme à 200 % ; `type-display`, `type-timer` et `type-label` en
demandent deux, et leur règle sous `.grand-palier` désigne le second. `Lato-Bold-hero` et `Roboto-Medium-nom`
servent `type-hero` et le nom en tête de l'Accueil, dont la spec ne dit pas l'interligne : c'est celui du dessin validé.

`Typographie.uss` porte les styles de texte : une classe par jeton de la spec UX §1.2 et par graisse, sa
taille et son `FontAsset`. Un jeton y entre avec le premier texte qui l'emploie.

Les gardes de ces fichiers vivent dans `dotnet/Domaine.Tests/Depot/InterfaceTests.cs` et tournent
par `just test-client`, donc en CI :

- `Clair.uss` et `Sombre.uss` déclarent le même ensemble de variables, commentaires retirés ;
- `GrandPalier.uss` ne redéclare que des variables de `Commun.uss` ;
- aucune feuille ne donne un jeton de taille à `font-size`, qui l'ignorerait ;
- l'application ne remplace une saisie que par `ChampDeSaisie.Remplacer` ;
- `SansAnimation.uss` met à 0 chaque durée de `Commun.uss`, et rien d'autre ;
- les variables `--motion-*` de `Commun.uss` ont les valeurs des constantes de `Mouvement`, sorties
  comprises, et chacune a la sienne — `MapMs`, `CameraMs` et la profondeur d'appui n'animent pas
  l'interface et restent en C# ;
- aucun `.uxml` sous `Assets/` ne porte un attribut `text`, `label` ou `tooltip` non vide : les textes
  viennent de `Textes` (ADR `client-07`, « Les 9 textes »).

Le tracé du signe que porte `Signe` est comparé, nombre par nombre, à `documents/assets/signe-arpendo.svg` par
`FormeTests`, dans l'éditeur (`just test-unity`).

## Réglages du projet

`Arpendo.Editeur.Reglages.Appliquer()` (`Assets/Arpendo/Editeur/`) est la source des réglages du
joueur, d'Android, des entrées, des graphismes, de l'URP, de la sérialisation et de l'entrée en Play
Mode. Le YAML de `ProjectSettings/` et les assets de `Assets/Settings/` en sont la conséquence : un
réglage se change dans ce script, puis se rejoue.

```
unity run client --log-file client/Logs/<journal> --no-tail -- -nographics -executeMethod Arpendo.Editeur.Reglages.Appliquer
```

`just garde-reglages`, depuis la racine, éditeur fermé sur ce dossier, en est la porte : partie de
ces deux dossiers identiques à l'index et sans fichier non suivi, elle rejoue `Appliquer()` en batch
(journal `Logs/garde-reglages.log`) et rougit, chemins nommés, si le YAML a changé — le YAML commité
ne suit plus le script. La CI n'a pas Unity : elle ne se joue qu'au poste.

L'URP lit les réglages globaux de `Assets/Settings/`, propres au projet : sans eux, il prendrait ceux
que livre le SDK et les migrerait dans le cache du paquet.

Le YAML commité doit déjà être dans l'état qu'y écrirait un éditeur ouvert sur le projet, pour que
l'ouvrir ne le salisse pas. L'URP recopie son MSAA dans le niveau de qualité courant à sa création,
et active la température de couleur des lumières à chaque rendu : `Reglages` pose le MSAA sur chaque
niveau, et la température de couleur.

Le frame pacing optimisé d'Android est coupé : en OpenGL ES, il vise 20, 30 ou 60 images par seconde (doc
d'Unity, « OnDemandRendering »), et il figeait l'application près d'une seconde au réveil d'un rendu au repos
(« La carte » ; mesuré sur le téléphone le 27 décembre 2026).

L'application démarre en plein écran et rend sous l'encoche : c'est ce qui met les fonds bord à bord, sous les barres du système
que chaque page montre (« L'interface », `Page`).

Les entrées passent par l'Input System seul, « Input System Package (New) » : le paquet propose sinon à
chaque ouverture de l'éditeur d'activer ses entrées, en gardant celles de l'Input Manager. Le manifeste le
déclare, bien que le SDK Mapbox le tire aussi : `Arpendo.Client` le référence, et compile sans le SDK (ADR
`client-03`, « Décision », point 3). UI Toolkit donne les doigts au code du projet, qui ne lit lui-même que
leur place, et s'ils sont posés, pour la carte (`EcranTactile`, « La carte »). Une lecture de l'Input Manager
par `UnityEngine.Input` y lève une `InvalidOperationException` (CHANGELOG du SDK, 3.1.1).

L'éditeur entre en Play Mode sans recharger le domaine : 0,3 s au lieu de 2,9 s (médianes de 12 entrées,
31 décembre 2026). Un champ statique y garde sa valeur d'une entrée à l'autre, un événement statique ses abonnés.
Toute classe du jeu qui porte un état statique modifiable le réaffecte donc dans une méthode
`[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`, sous `UNITY_EDITOR` : sur le
téléphone, le domaine est toujours neuf. `EtatsStatiquesTests` rougit sans elle, comme devant un abonnement à un
événement statique sans son désabonnement. La scène, elle, se recharge : `Amorce` crée la caméra de la carte dans son
constructeur, qu'Unity ne rappellerait pas (doc 6000.3, « Enter Play mode with scene reload disabled »).

## Build

`Arpendo.Editeur.Construire.Aab()` est la build du projet : elle rejoue `Reglages.Appliquer()`,
puis construit l'AAB IL2CPP ARM64 des scènes de la liste de build vers `Build/Arpendo.aab`, ignoré
par git. `just build-client` la lance en batch, éditeur fermé sur ce dossier, journal sous
`Logs/build-client.log`. C'est une build de release : sans `--developpement`, `just build-client` et
`just run-client` exigent une `API_BASE_URL` en `https://`. `just run-client --developpement` est la
build où le clair est permis (plus bas).

`just run-client` construit l'AAB, puis l'installe sur l'appareil branché par le bundletool que livre
l'éditeur : `build-apks --connected-device` en tire les APK de cet appareil, signés par la clé de
débogage du poste (`~/.android/debug.keystore`), et `install-apks` les pousse par l'adb de
`ANDROID_HOME`. Sans appareil, bundletool refuse : « No connected devices found ». Avec plusieurs,
`--device-id <série>` nomme celui d'`adb devices` à viser — le nom mDNS quand adb liste un même
téléphone deux fois sous Windows, par son adresse `IP:port` et par ce nom (commentaire de la
recette dans le `justfile`) ; `just test-android-appareil` prend la même option.

`Arpendo.Editeur.Construire.AabDeDeveloppement()` est la même build, mêmes refus et même chemin, en
build de développement (`BuildOptions.Development`) ; `--developpement` la choisit, à
`just build-client` comme à `just run-client`. Elle seule permet une `API_BASE_URL` en `http://`.

Toute build du joueur refuse de partir dans trois cas ; `Aab()` sort alors avec le code 1 :

- le symbole `ARPENDO_MAPBOX` n'est pas défini : le `versionDefines` de l'asmdef `Arpendo.Editeur`
  ne le pose que si le SDK résolu est à la version attendue ;
- un jeton Mapbox est dans le projet, pour qu'il n'atteigne jamais l'AAB. La garde le cherche par
  deux voies :
  - la question que pose le SDK, `Resources.Load<TextAsset>("Mapbox/MapboxConfiguration")` : ce nom
    sous tout dossier `Resources/`, avec n'importe laquelle des dix extensions d'un `TextAsset`
    (`.bytes`, `.csv`, `.fnt`, `.htm`, `.html`, `.json`, `.md`, `.txt`, `.xml`, `.yaml`). Elle ne
    voit que les fichiers importés ;
  - le disque, à `Assets/Resources/Mapbox/MapboxConfiguration.txt`, avant tout import. C'est là que
    « Mapbox > Token Configuration » écrit le jeton de l'éditeur, ignoré par git. Le
    `TelemetryConfigurationButton` du SDK y écrit aussi, en Play Mode ; rien du projet ne l'emploie.

  Le motif du refus nomme le fichier trouvé ;
- `API_BASE_URL`, `GOOGLE_WEB_CLIENT_ID`, `URL_CONFIDENTIALITE`, `URL_CGU` ou
  `URL_SUPPRESSION_COMPTE` manque à l'environnement ou y est vide ; `API_BASE_URL` n'est pas une
  adresse absolue en `https://` — en `http://`, une build de développement seulement (cadrage
  §14.1) ; l'une des trois autres adresses, les pages publiques qu'ouvre l'application (spec UX §4,
  §8), n'est pas une adresse absolue en `https://`, même pour une build de développement. Le motif
  nomme la variable, jamais sa valeur.

Ces refus sont joués par un rappel de pré-build (`IPreprocessBuildWithReport`), donc quelle que soit
la voie qui lance la build : `Aab()`, `AabDeDeveloppement()`, File > Build Profiles, un script qui
appelle `BuildPipeline.BuildPlayer`, l'export du projet Gradle.

Ces cinq variables sont la configuration de la build (`ConfigurationDeBuild`), sans valeur dans le
dépôt, hors les adresses des pages publiques que porte `.env.example`. Le `justfile` les
charge du `.env` de la racine (`set dotenv-load`) ; une build lancée depuis l'éditeur ne les a que si
l'éditeur les a reçues de son propre environnement. Après les refus, la build les écrit dans
`Assets/Arpendo/Client/Demarrage/Resources/Configuration.json`, que `Configuration.Lire()`
lit sur le téléphone, puis supprime ce dossier, `.meta` compris, une fois la build finie. Le dossier
est ignoré par git : une build qui échoue entre-temps le laisse, et la suivante le réécrit.

Le HTTP en clair n'est permis qu'en build de développement, des deux côtés : `UnityWebRequest` par
`insecureHttpOption`, que `Reglages` pose à `DevelopmentOnly` (« Réglages du projet ») ; le `HttpURLConnection` de
`:capture`, qui suit la politique réseau d'Android, par
`android:usesCleartextTraffic="true"`, que la build pose sur le manifeste de `unityLibrary` du projet
Gradle généré. Le manifeste d'une build de release ne le porte pas : la build le retire s'il reste
d'une build de développement précédente.

La build réécrit quelques assets d'Unity, qui se committent : les drapeaux de préfiltrage des
variantes de shader de `Assets/Settings/URP.asset`, les réglages d'exécution de
`URP_GlobalSettings.asset`, le profil de volume par défaut et le batching d'Android.

### Gabarits Gradle

`Assets/Plugins/Android/` porte trois gabarits d'Unity 6000.3.30f1
(`Editor/Data/PlaybackEngines/AndroidPlayer/Tools/GradleTemplates/`) :

- `mainTemplate.gradle` et `launcherTemplate.gradle`, complétés des seules lignes que le SDK exige :
  ses huit dépendances Maven et le `pickFirsts` de `libc++_shared.so`. Chacune porte en commentaire
  son origine, les gabarits `Runtime/AndroidBuildSettings/6000/Plugins/Android/` du SDK 3.2.0. Les
  gabarits du SDK eux-mêmes n'entrent pas dans le dépôt ;
- `gradleTemplate.properties`, suivi de `android.builtInKotlin=true`. Unity écrit `false`, qui
  priverait les bibliothèques `.androidlib` de leur Kotlin (« Le plugin Android ») ; la dernière
  valeur d'une clé l'emporte.

Unity les prend à l'export dès qu'ils sont là : le projet Gradle de la build, sous
`Library/Bee/Android/Prj/IL2CPP/Gradle/`, porte ces lignes. Une montée de version d'Unity dont les
gabarits changent impose de refaire les nôtres à partir des nouveaux (manuel d'Unity, « Gradle
template files »).

## Le domaine

`Arpendo.Domaine` est compilé deux fois, sans copie (ADR `client-03`, décision 1) : par Unity, et
par `client/dotnet/`, hors d'Unity, que l'éditeur ignore. Ce dossier porte :

- `global.json`, qui épingle le SDK .NET 10 : `10.0.100` ou toute bande de fonctionnalités
  ultérieure de la 10.0 (`rollForward: latestFeature`) ;
- `Domaine/Arpendo.Domaine.csproj`, en `netstandard2.1` et C# 9, comme Unity. Il compile les `.cs`
  d'`Assets/Arpendo/Domaine/`. Un membre public sans commentaire XML y lève CS1591 ;
- `Domaine.Tests/Arpendo.Domaine.Tests.csproj`, en `net10.0` et C# 9. Il compile les `.cs`
  d'`Assets/Arpendo/Domaine.Tests/`, avec NUnit 3.14.0, la dernière 3.x ;
- `Arpendo.Domaine.slnx`, la solution des deux, que lisent les commandes sans argument.

Le même fichier de test tourne donc par `dotnet test` et en EditMode, dans `Arpendo.Domaine.Tests`.
Il s'en tient au sous-ensemble de NUnit 3.5, celui d'Unity (ADR `client-03`, décision 2) : `[Test]`,
`[TestCase]`, `[TestCaseSource]`, `Assert.That` et ses contraintes, `Assert.Throws`.

Le domaine a une seule bibliothèque, `pocketken.H3`, qui exige NetTopologySuite (ADR `client-10` et
`client-11`). Unity prend les DLL du dépôt, `Assets/Plugins/H3/` ; `client/dotnet/` les prend de NuGet,
et un test vérifie que ce sont les mêmes fichiers : une montée de version change les DLL et le
`.csproj` ensemble. Leur « Auto Reference » est décoché, et seul l'asmdef du domaine les nomme.

Les tests qui lisent le dépôt — une table de `contrats/` à la racine (`contrats/LISEZMOI.md`), par
exemple — vivent à part, dans `dotnet/Domaine.Tests/Depot/`, et ne tournent que par `dotnet test` :
Unity ne compile pas ce dossier, et n'a pas `System.Text.Json`. `Racine.Chemin(…)` y donne le
chemin d'un fichier sous la racine du dépôt, trouvée en remontant depuis l'assembly de test, sans
chemin écrit ni répertoire courant ; `Contrats.Lire(…)`, l'objet JSON d'une table de `contrats/`.

Les recettes se lancent dans `client/dotnet/`, où `dotnet` trouve `global.json` :

```
just test-client                # dotnet test
just test-one-client <filtre>   # dotnet test --filter <filtre>
just lint-client                # dotnet build -warnaserror --no-incremental
just fmt-check-client           # dotnet format --verify-no-changes
just fmt-client                 # dotnet format
```

`--no-incremental` est nécessaire au lint : une compilation à jour ne réémet pas ses
avertissements, et un CS1591 compilé par `dotnet test` passerait. `dotnet format`, lancé sur un
seul projet, saute les projets qu'il référence : d'où la solution.

Les dossiers suivent les fonctions (ADR `client-08`, décision 4). `Demarrage/` porte la séquence de
démarrage (spec UX §2.1) : `SequenceDeDemarrage`, une table d'étapes menées dans l'ordre jusqu'à la
première qui s'arrête sur un écran — mise à jour, serveur injoignable, Connexion, choix du
pseudo ou Accueil —, toutes passées, la séquence est terminée ; ajouter une étape, c'est ajouter une
ligne à `DuJeu`, la table du jeu : version, session, pseudo, puis partie active. « Réessayer » la redéroule depuis la première étape ; un second
appel pendant un déroulé rend le même, et l'arrêt sur la mise à jour ne se quitte pas.
`EtapeDeVersion` lit `GET /version` à la racine de l'api par le client HTTP, puis le contrôle de
version, `ControleDeVersion` : la réponse 426 exige la mise à jour, un 2xx accepte la version, quel
que soit son corps, toute autre issue rend le serveur injoignable. `EtapeDeSession` demande le
jeton d'accès au relais : un jeton passe ; aucune session mène à Connexion ; une session perdue
aussi, avec la modale pour un compte banni, le bandeau de priorité 4 de sa cause sinon ; la mise à
jour requise, à son écran ; le jeton indisponible faute de réseau est repris par `Reprises`, toute
autre réponse rend le serveur injoignable. `EtapeDuPseudo` lit le compte : un pseudo passe, un compte
sans pseudo mène à l'écran de son choix, et tout échec est traité comme à l'étape de session
(`EchecDEtape`). `EtapeDePartieActive` lit la partie active : une partie passe, son absence, dite par
le serveur, mène à l'Accueil, qui porte la lecture de l'avertissement et le pseudo que `EtapeDuPseudo`
a lu ; un échec ou une réponse illisible, comme à l'étape du pseudo, jamais à l'Accueil (spec UX §2.1). La
partie trouvée est rendue par un rappel de `DuJeu`, à chaque déroulé : l'écran Jeu en tire la couleur du joueur et
la fin de la partie.

`Carte/` porte `JetonDeCarte`, les règles du jeton Mapbox temporaire de `GET /v1/map-token`
(`documents/setup/mapbox.md`, §3), gardé en mémoire seulement. Il reçoit l'heure à chaque
image (« Le démarrage ») : il demande un jeton à la première, puis 4 minutes avant l'expiration, une
demande à la fois ; un jeton expiré n'est plus rendu, et la première image au retour au premier plan
le redemande. Un essai manqué — un échec, une exception, un jeton reçu déjà à renouveler — ne retire
pas un jeton encore valide ; le suivant attend 30 s, puis 1, 2, 4, 8 et 15 min (`Espacement`), ou le délai d'un
429 s'il est plus long, pour qu'une panne tienne sous les 10 demandes par heure et par compte de la route.
Après une reconnexion en partie, la demande n'attend pas (`SessionRetrouvee`), sauf si la dernière a eu un 429.
L'expiration y est à l'heure du téléphone, où `Carte/ClientDuJetonDeCarte` la ramène (« Le compte ») :
une horloge fausse ne change pas la durée du jeton. Deux cas y échappent : une horloge changée après
l'envoi de la demande, jusqu'au jeton suivant, et une réponse sans l'heure du serveur. La carte relit
le jeton à chaque requête (« La carte »). `DernierEchec` et `DemandeEnException` disent comment a fini la
dernière demande ; `BandeauDeLaCarte` en tire, avec le réseau absent des `Reprises`, la condition du
bandeau tant que la carte n'est pas ouverte (spec UX §2.4 et §3.2) : pas de réseau, serveur
injoignable, ou aucune quand l'issue ne tient ni à l'un ni à l'autre — aucune session, session
perdue, compte banni, mise à jour requise. Carte ouverte, elle est « serveur injoignable » pendant un refus de
Mapbox, aucune sinon.

`AccesAuxTuiles` dit à la source de tuiles si une requête peut partir, et avec quel jeton ; la source lui rend
le statut de chacune. Un 401 ou un 403 retire le jeton, et compte pour `JetonDeCarte` comme un essai manqué ; un
429 le garde. Après un refus, une seule requête essaie, à des attentes comptées comme celles du jeton, ou après le
délai que donne le 429 ; les autres attendent, et partent toutes dès que Mapbox accepte son jeton : livrée (2xx ou
304), ou absente (404), car il contrôle le jeton avant de chercher la tuile. En panne, sur tout autre statut, l'essai
laisse la place au suivant, après l'attente suivante ; sans réponse — hors ligne, délai dépassé, requête annulée —, la
même attente recommence. Le serveur peut rendre un jeton refusé, qu'il garde en cache : il se réessaie. Un jeton accepté
remet à zéro les attentes des essais, jamais celles des demandes de jeton : seul un jeton qui vit jusqu'à son
renouvellement sans être refusé le fait, et, après un refus ou une reconnexion, `JetonDeCarte` ne lance jamais plus de
10 demandes par heure, à l'horloge du téléphone. Une requête partie avant le refus n'y change rien, qu'elle soit refusée
ou acceptée. Le refus dure tant qu'aucune requête n'est acceptée, même si le joueur n'en demande plus.

`CouleursDuFond` est la table des dix couleurs du fond de carte, hors de tout territoire, cinq surfaces dans deux modes
(spec UX §3.2).

`GrilleH3` donne le contour d'une tuile et l'index de ses voisines. La tuile d'une position ne se
calcule pas ici : c'est le travail de `:capture` et du serveur (ADR `client-10`).

`Territoires` tient les tuiles possédées et ma couleur, et en déduit ce que dessine la couche des
tuiles (spec UX §3.3) : les bords, les tuiles à prendre, et les paquets qu'un changement oblige à
reconstruire. Les tuiles à prendre se trouvent par `GrilleH3.Voisines` ; tout le reste vient des arêtes
communes (`AretesCommunes`), appariées par le milieu de leurs côtés, dans une case de 1,2 m : les sommets
calculés sur le téléphone s'écartent de ceux de h3-py, de 3,2 nm au plus (mesuré le 30 décembre 2026, sur les six positions
publiques). `AnimationDeCapture` donne les courbes d'une capture, et `EstompageDesTraits` l'épaisseur
que gardent les traits en dézoom.

`CouleursDesTuiles` donne les teintes et les largeurs de cette couche, tirées de `PaletteDesJoueurs` par
mélange. Une couleur qui manque y est `outline`, que `Depot/InterfaceTests` compare aux feuilles USS.

`CameraDeCarte` est la logique de la caméra (spec UX §7.2), sans vue ni moteur. Elle reçoit le point à
suivre, les doigts, « Recentrer » et le temps qui passe ; elle rend la vue — centre, zoom et orientation —,
l'état, suivi ou libre, et la visibilité de « Recentrer », et lève `Changee` quand l'un d'eux change. `Amorce`
la crée, l'interface la mène et la carte la suit (« La carte »). Un doigt la libère à 24 dp, puis tient le sol
sous lui. Deux doigts zooment, de 6 à 18, et tournent, passé 10°, sans jamais changer l'état ; au dernier doigt
levé, une carte à moins de 7° du nord y revient seule. « Recentrer » reprend le suivi aussitôt, puis glisse au
point, nord en haut, en gardant un zoom d'au moins 14, sinon vers 16 ; un doigt posé en route l'interrompt et
rend l'état d'avant. Les seuils de 10° et de 7° ont été essayés sur le téléphone, avec de vrais doigts. Le
calcul est en mètres Web Mercator (`PointMercator`), et `ProjectionAuSol` donne le sol sous un point de
l'écran.

`Compte/` porte la session vue du C# (« Le compte »), et `Pseudo`, le format du pseudo, seule règle
que le client en vérifie : de 3 à 16 caractères, `A-Z`, `a-z`, `0-9`, tiret et souligné, ASCII seul
— la contrainte `CHECK` de l'ADR `backend-10`. Son verdict : valide, trop court, trop long, ou hors
du jeu avec le premier élément textuel fautif, entier, que le message « Pas de é dans un pseudo. »
affiche s'il a un glyphe — un espace, un contrôle ou un caractère de format n'en ont pas, et le
message est « Pas d'espace dans un pseudo. », texte retenu par le mainteneur (PR #181) ; un
caractère hors du jeu l'emporte sur la longueur. `ChoixDuPseudo` rend ce verdict après 400 ms sans
frappe (`InactiviteDeFrappeMs`, spec UX §4.1), ou à sa validation. Le filtre de grossièretés et la
disponibilité restent au serveur. La table `contrats/pseudo.json` en épingle les cas, que lit aussi
le serveur.

`ChoixDuPseudo` est la logique de l'écran du choix du pseudo (spec UX §4.1), sans vue ni minuterie ;
`Compte/PiloteDuPseudo` la mène (« Le démarrage »). Elle reçoit la saisie, les gestes et, à chaque
image, l'heure et l'état du réseau ; elle rend l'état du champ, son icône, son message composé et
l'envoi en cours. Une vérification de disponibilité part 400 ms après la dernière frappe, si le
format est valide, et sans frappe au retour du réseau, que le message annonce d'ici là ; une frappe ou
une coupure périme la précédente. « Continuer » enregistre le pseudo aussitôt, sans confirmation, en un
seul envoi ; d'ici à la réponse, aucune entrée n'a d'effet. Après un envoi sans réponse exploitable, le
compte est relu avant la vérification suivante, puis avant tout « déjà pris » : l'envoi a pu être
enregistré, ou peut l'être encore, et la disponibilité dirait pris le pseudo du joueur lui-même. Un
compte qui a son pseudo, une session perdue, un compte banni ou une mise à jour requise rendent la
main à la séquence de démarrage. Le serveur lui arrive par `ICompteDuJoueur` : le compte, la
disponibilité, l'enregistrement.

`Partie/` porte `CodeDePartie`, l'alphabet du code de partie — 28 caractères, sans paire de
glyphes confondables (spec UX §1.7) —, sa longueur, 6, et la normalisation d'une saisie, que le
champ applique à la frappe : majuscules, tout caractère hors de l'alphabet ignoré sans message
(`Filtrer`), coupe à 6 (`Normaliser`) ; `Saisir` y ajoute qu'un code complet refuse la frappe qui
l'allongerait. `Trouver` lit un texte collé, sans le filtrer : le code qu'est le texte entier, blancs et
tirets ôtés, ou son premier mot qui en est un en majuscules, celui du message de partage (§7.4). La table
`contrats/code-partie.json` épingle l'alphabet, la longueur et les cas de `Normaliser`,
pour le client comme pour le serveur, qui génère les codes. `DureeDePartie` est la table des huit durées
et de leur verrou de vol, en secondes, dans l'ordre du sélecteur, 24 h présélectionnée (spec UX §5.1) ;
`contrats/durees-partie.json` en épingle les paires. `PaletteDesJoueurs` est celle des dix couleurs, de
`color_id` 1 à 10 (spec UX §3.1). `IPartieDuJoueur` est la partie vue du serveur : lire sa partie
active, vérifier un code, créer, rejoindre, dater la lecture de l'avertissement. Un refus y est une
issue, son code dans `Echange.Raison` ; une réponse qui ne se lit pas ne dit jamais « aucune partie »
(`ReponseDeMaPartie.Lue`). La partie active se lit avec les reprises au démarrage, qui attend le
réseau ; une lecture que lance un geste du joueur n'a qu'une tentative, et échoue aussitôt hors
ligne. `LigneDeFin` compose la fin de la partie, au bloc « Créer ta partie », dans le fuseau donné, changement
d'heure compris : « aujourd'hui », « demain » ou la date, comparés en jours du calendrier ; les mois viennent
des textes, pas de la culture du système. `TempsRestant` donne, pour la fin de la partie et une heure donnée, le temps qui reste au
format de la spec UX §7.1, ce que le lecteur d'écran en dit, s'il reste moins de dix minutes, et l'instant
du prochain changement d'affichage : d'ici là, qui le montre n'a rien à recalculer. `LesPlusLarges` en donne un
texte par format, le plus long, pour en réserver la place. `ScoreAffiche` compose de même un `Score`, ses tuiles et
ses points, et ce que le lecteur d'écran en dit ; un score pas encore reçu est un tiret, jamais 0.

`EntreeEnPartie` est la logique du parcours d'entrée en partie (spec UX §5 à §6), sans vue ;
`Partie/PiloteDeLAccueil` la mène (« Le démarrage »). Elle reçoit les gestes et le retour au premier plan ; elle
rend la page — l'Accueil, la couleur ou « Lève la tête » —, la durée, le code, la grille des couleurs, l'action en
cours, les boutons actifs, si le bouton de la couleur dit « Suivant » ou « Jouer », et un message à la fois, à sa
place : sous « Rejoindre une partie » ou « Créer ta partie », sous la grille, ou au-dessus de « Jouer ». Un refus
du code porte ✕ et met le champ en `danger` ; une panne à l'Accueil porte ⚠ et ne refuse rien.

- **Les pages.** « Créer la partie » lit la partie active, « Rejoindre » vérifie le code, et chacun ouvre la page
  des couleurs ; « Coller » remplace le code par celui du presse-papiers, s'il en porte un. « Suivant » mène à
  « Lève la tête » sans rien envoyer. « Jouer », sur l'une ou l'autre page, crée la partie ou la rejoint.
- **L'avertissement** est accepté dès que « Jouer » est touché sur sa page. Sa date et l'entrée partent sans
  s'attendre ; chaque nouvel appui la renvoie, et son échec ne se voit pas. L'avertissement accepté, la page des
  couleurs dit « Jouer », qui renvoie la date lui aussi tant qu'aucun envoi n'a abouti.
- **Une seule action à la fois** : pendant elle, tout geste est sans effet, sauf le retour quand la grille se
  relit. Le retour ramène de « Lève la tête » aux couleurs, puis à l'Accueil.
- **Les couleurs** d'une partie à rejoindre se relisent à l'ouverture de leur page, au retour de « Lève la tête »,
  au premier plan sur leur page seulement, et après une couleur prise entre-temps, qui n'est plus choisie et y
  ramène. Tout refus du code ramène à l'Accueil, le code gardé.
- **Une entrée sans réponse exploitable** fait relire la partie active avant tout message : le joueur a pu être
  inscrit. Un « déjà dans une partie » reçu à l'entrée la fait relire aussi ; reçu à la vérification du code,
  seulement tant qu'un tel envoi reste sans réponse. Un joueur qui a une partie, une session perdue, un compte
  banni ou une mise à jour requise rendent la main à la séquence de démarrage.

`SessionEnPartie` dit ce que l'écran Jeu fait de l'issue d'un échange authentifié (« L'écran Jeu ») : la clé du texte de
son bandeau, ou si la main revient à la séquence de démarrage. Son test passe en revue toutes les issues.

`Reseau/` porte `ClassificationDesEchanges`, la règle des échanges HTTP (ADR `backend-11`) :
d'une réponse — statut, `Retry-After`, octets du corps — ou d'une panne — délai dépassé ou non,
réseau présent ou non —, une issue parmi succès — dont le 204, sans corps —, réponse invalide, 401,
403, compte banni, 426, 429, 5xx, autre statut, délai dépassé, pas de réseau, serveur injoignable. Elle rend aussi le code
d'erreur du corps et, sur une 429, le délai demandé. Une 426 vaut mise à jour requise d'où qu'elle
vienne. Ses noms d'issue sont aussi ceux du client HTTP de `:capture` (« Le plugin Android »).
Elle ne réessaie rien : c'est `Reprises`, une instance par processus, qui rejoue une tentative sans
réseau après 1 s, doublée à chaque coupure consécutive jusqu'à 30 s (cadrage §10.2), et un 429
après son `Retry-After`, sans le compter comme une coupure, tant que ces attentes tiennent ensemble
en 10 s — au-delà, ou sans `Retry-After`, il est rendu, et mène au démarrage à « Réessayer » (spec
UX §2.1) ; la vue y lit le réseau absent, pour le bandeau de priorité 6, qu'une reprise finie,
même sur une exception, éteint. `ClientHttp` est le client HTTP unique
du processus : derrière `ITentativeHttp`, l'interface d'une tentative de `GET`, de `PUT` ou de `POST`
bornée à 10 s et classée par le moteur, il pose `X-Client-Build` sur chaque requête, n'envoie un `PUT`
ou un `POST` qu'une fois, sans `Reprises` — une écriture irréversible ne repart pas d'elle-même —, de
même un `GET` à qui l'appelant les retire, rend le serveur injoignable dès
la première tentative — au démarrage, « Réessayer » (spec UX §2.1) —, et, à la première 426, passe
en mise à jour requise pour la vie du processus : plus aucune route n'est appelée. Il ne détient
aucun jeton : une route à jeton passe par `Compte/EchangeAuthentifie`. `DateHttp` lit la date d'un
en-tête : l'heure du serveur, dans `Date`. L'échange porte, avec son corps, l'avance du téléphone sur
elle.

`Interface/` porte ce que les vues tiennent du domaine (ADR `client-07`) : `Textes`, la table des
textes par langue — `fr` seule, aux clés de l'ARB du socle Flutter, puis à celles de l'écran du choix
du pseudo et du parcours d'entrée en partie (spec UX §4.1 et §5 à §6), des noms
des dix couleurs (§3.1), du score et du temps restant (§7.1), des bandeaux de priorité 4 et 5, de l'écran Connexion et de la modale du
compte banni (spec UX §2.4 et §4), de l'attribution Mapbox (§7.0), de « Recentrer » (§7.2), des
Paramètres (§8) et de la suppression du compte (§2.6 et §8.3) ;
`MotAConfirmer`, la comparaison du mot écrit dans une confirmation au mot attendu, sans la casse, les
accents ni les blancs autour (§2.6) ;
`Mouvement`, les durées en millisecondes, l'échelle et la profondeur d'appui de la spec UX §1.6 ;
`Bandeau`, les 14 entrées des 13 lignes de la table de la spec UX §2.4 — sévérité, actions,
disparition seule — et leur résolution : la plus prioritaire des conditions vraies l'emporte, sauf
la 1 quand la 2, qui la précise, est vraie aussi, l'exception écrite de la spec ; sans condition
vraie, pas de bandeau. La ligne 4 a deux entrées, la session perdue en partie, avec « Se
connecter », et constatée au démarrage, sur l'écran Connexion, sans action ; `TexteDeSessionPerdue`
choisit leur texte selon la cause, le compte banni n'en ayant pas — il reçoit la modale. Les
conditions lui sont données, les textes sont lus par la vue. `IconeDeMessage` est l'icône devant le
message d'un champ, que la vue dessine. Et, pour les tests,
`LocaleAllongee`, la locale `fr-XA`, qui dérive d'une table la même table allongée de 30 % (spec UX
§0), sans fichier.

`Rapports/` porte `FiltrageSentry`, ce qu'un événement Sentry perd avant de partir : les coordonnées
voisines ou nommées, les jetons `Bearer` et les adresses e-mail, partout où ils logent. Sa règle est celle de
`scrub` dans `api/src/arpendo_api/core/sentry.py`, qui fait foi (ADR `client-07`) ; leurs bornes
sont épinglées des deux côtés par la table `contrats/filtrage-sentry.json`. La fonction
reçoit l'événement en arbre neutre — cartes à clés textuelles, listes, chaînes, nombres, booléens,
`null` —, en rend une copie assainie, et abandonne ce qu'elle ne sait pas filtrer, sans jamais lever.
Le SDK Sentry n'est pas encore dans le client : son branchement sur `SetBeforeSend` y ramènera son
événement.

`Flux/` porte le lecteur du flux SSE (ADR `client-05`, prototype 1), selon l'interprétation d'un
flux d'événements de la spécification WHATWG HTML. `LecteurSse` reçoit les octets en morceaux
coupés n'importe où — au milieu d'une ligne, d'un caractère UTF-8 ou d'un CRLF — et rend les
événements complets, `EvenementSse`. Il signale le battement de cœur, une ligne de commentaire, et
tient `DernierId`, à renvoyer en `Last-Event-ID` : il ne suit un `id` qu'à la ligne vide qui termine
son événement, et un événement coupé avant la fin est donc redemandé à la reconnexion.
Chaque connexion prend un lecteur neuf, avec l'id dont elle reprend. Ses tests rejouent chaque cas sous plusieurs
découpages du flux : en un morceau, octet par octet, et coupé en deux à chaque position.

## Le transport du flux

`Arpendo.Client`, sous `Flux/`, porte le transport du flux SSE autour de `LecteurSse` (ADR
`client-05`, prototype 1) :

- `FluxSse`, la logique, sans moteur : il demande le jeton à une `ISourceDeJeton` — le relais de
  l'ADR `backend-11` —, ouvre une `IConnexionSse`, passe les octets reçus au lecteur et lève ses
  événements. Une connexion sans octet depuis 35 s est morte ; une connexion morte, ou terminée sur
  un autre code que 401, est rouverte au dernier id, en `Last-Event-ID` : celui du dernier
  événement levé, si bien qu'un événement lu mais pas levé, l'abonné d'un événement précédent ayant
  fermé le flux, est redemandé. La réouverture attend 1 s, puis le double à chaque fin de suite,
  jusqu'à 30 s (cadrage §10.2) ; le premier octet reçu ou `Ouvrir()` la ramènent à 1 s.
  Sur un 401, il redemande aussitôt le jeton en forçant et rejoue une fois ; seul un 401 sur ce
  jeton forcé le refuse, et tant que le relais ne l'a pas rendu, chaque demande de jeton force.
  `Fermer()` ne laisse rien se rouvrir, même appelé par l'abonné d'un de ses événements, après qui
  plus rien n'est levé. L'heure lui arrive par `Tic` ;
- `ConnexionUnityWebRequest`, le candidat (a) : `UnityWebRequest` et un `DownloadHandlerScript` à
  tampon préalloué, sans `timeout`, en HTTP/2 ou en HTTP/1.1 forcé. `Fermer()` ne fait
  qu'abandonner la requête, libérée à sa complétion : il peut venir d'un rappel de cette requête ;
- `PiloteDuFlux`, le `MonoBehaviour` qui le fait vivre : `Tic` à chaque image, fermé à la pause,
  rouvert à la reprise.

Ses tests EditMode jouent `FluxSse` sur une fausse connexion et une fausse source de jeton.

## Le plugin Android

Deux bibliothèques Android en Kotlin, une par processus (ADR `client-06`, décision 1) :
`Assets/Plugins/Android/Capture.androidlib/`, pour le processus `:capture`, et
`Assets/Plugins/Android/Pont.androidlib/`, pour le processus Unity. `Pont` ne dépend pas de
`Capture` : le jeton de rafraîchissement reste hors d'atteinte du processus Unity par la structure
même.

`Capture` porte :

- `Tuiles` : l'index H3 de la tuile d'une position, en résolution 10 (cadrage §4.1), par h3-java
  4.5.1, épinglé dans son `build.gradle` ;
- `ClientHttp` : le client HTTP des routes `/v1/auth/…` et `/v1/compte` (ADR `backend-11`), par
  `HttpURLConnection` et `org.json` de la plateforme. Chaque requête porte `X-Client-Build`. Chaque
  échange se classe en une `Issue`, aux règles et aux noms d'`IssueDEchange` du domaine (« Le
  domaine »). Seuls une configuration refusée (`UnknownServiceException`) et un fil interrompu
  lèvent, au lieu d'une panne qu'on reprendrait ;
- `Espacement` : l'attente entre deux reprises, 1 s doublée à chaque échec jusqu'à 30 s ;
- `Magasin` : la session de `:capture` — racine de l'api et jeton de rafraîchissement —, chiffrée
  par un `Chiffre`, écrite dans un temporaire puis renommée, dans `noBackupFilesDir` ; et, en clair,
  la raison de la dernière session perdue. `ChiffreKeystore` chiffre en AES-256-GCM, par une clé
  d'`AndroidKeyStore` d'alias fixe, sans authentification de l'utilisateur ni StrongBox ;
- `Session` : la session du joueur dans `:capture` (ADR `backend-11`) — le nonce, la connexion,
  le jeton d'accès, la déconnexion et la suppression du compte. Un seul verrou sérialise ses
  méthodes : un seul rafraîchissement à la fois, et le second demandeur trouve le jeton frais. Le
  jeton se garde tant qu'il lui reste plus de 60 s, ou plus du quart de sa durée si ce quart est
  plus court. Au rafraîchissement, un 401 ou un 403 `compte_banni` perd la session : le magasin
  l'efface et garde la raison, qu'une `Session` neuve rend encore après un redémarrage. Un 429
  attend `Retry-After`, un 426 rend `MiseAJourRequise`, toute autre panne attend l'`Espacement` ;
  la session est gardée. La connexion écrit le magasin avant de répondre ;
- `Capture` : le point unique qui crée la `Session` du processus, une fois, avec son magasin, ses
  clients HTTP — le `versionCode` lu au `PackageManager`, le réseau au `ConnectivityManager` — et
  l'horloge du système ; et le fil où elle travaille, que partagent le service et le récepteur ;
- `ServiceCapture` : le service du relais, dans `:capture`, non exporté. `Pont` s'y lie par son nom
  et lui parle par `Messenger` : `what` porte la nature de la demande ou de la réponse (`Nature`),
  `arg1` l'identifiant de la demande, renvoyé dans sa réponse, et le `Bundle` les valeurs (`Cle`).
  Le `Guichet`, hors d'Android, traite chaque demande sur le fil de la session, code sa réponse et
  écrit sa ligne de journal, sous l'étiquette `ArpendoCapture` : les noms de la demande et de la
  réponse, et seulement l'issue, la raison ou le code, jamais un jeton
  (`demande_jeton_acces → reseau(PasDeReseau)`). Une exception, une demande mal formée ou inconnue
  rendent `echec(interne)`, et le journal ne nomme que la classe de l'exception ;
- `DemarrageRecu` : au démarrage du téléphone (`BOOT_COMPLETED`), `:capture` lit son magasin et,
  s'il porte une session, la rafraîchit une fois, sans Unity ; sa ligne de journal commence par
  `démarrage : `. Le service de premier plan, la localisation et la file des lots viendront avec
  l'issue de la capture.

`Pont` porte :

- `Pont` : la façade que le C# appelle par `AndroidJavaObject` — `seConnecter`, `jetonAcces`,
  `seDeconnecter`, `supprimerCompte`, `numeroDeBuild`, `vibrer` —, et `Rappel`, l'interface que le C#
  implémente par `AndroidJavaProxy`. Les méthodes rendent la main aussitôt ; le travail et les
  rappels passent sur le fil principal d'Android. Le jeton de Google va de Credential Manager à
  `:capture` sans que le C# le voie ; l'adresse du compte lui revient avec la session ouverte. Une
  réponse mal formée de `:capture` rend `echec(interne)` au rappel, sans lever ;
- `Demarches`, hors d'Android : les enchaînements de la façade — le nonce, la feuille de Google puis
  la connexion ; la déconnexion ou la suppression, puis l'oubli de Google sur `fait` seulement.
  `Pont` ne fait que les construire et les appeler sur le fil principal ;
- `Relais`, hors d'Android : l'identifiant de chaque demande, son attente, sa réponse à son rappel,
  et le renvoi des demandes sans réponse quand `:capture`, tué, est relancé. `LiaisonCapture` le lie
  au service par `BIND_AUTO_CREATE`, depuis le contexte de l'application ;
- `ConnexionGoogle`, l'interface de la connexion Google que `Demarches` emploie, et
  `ConnexionCredentialManager`, qui la porte sur le téléphone : `GetSignInWithGoogleOption` sous le
  nonce de `:capture`, et l'effacement de son état à la déconnexion et à la suppression du compte.
  Ses dépendances, `androidx.credentials` 1.6.0 et `googleid` 1.2.0, sont épinglées dans son
  `build.gradle` : la 1.2.1 de `googleid` porte les métadonnées de Kotlin 2.4, que le Kotlin 2.2
  d'AGP 9.1.1 refuse.

Les noms que les deux bibliothèques et le C# se passent en chaînes sont épinglés par
`contrats/pont.json` (`contrats/LISEZMOI.md`) : issues, raisons, codes `what`, clés de `Bundle`,
nom du service, codes d'échec propres à chacun, et les signatures de la façade et de ses rappels —
nom et types des paramètres, dans l'ordre.

Unity ne pose qu'un `.meta` par bibliothèque, celui du dossier. À la build, il les copie dans
l'export Gradle, sous `unityLibrary/Capture.androidlib/` et `unityLibrary/Pont.androidlib/`, où
elles se construisent avec leurs dépendances Maven.

h3-java range sa bibliothèque native dans son jar, et l'empaquetage d'Android écarte les `.so` des
ressources Java. Une tâche du `build.gradle` de `Capture` extrait donc `android-arm64/libh3-java.so` du jar que
résout chaque variante, vers ses jniLibs `arm64-v8a`, dans toute build du module, celle d'Unity
comprise. `Tuiles.surAndroid()` charge la bibliothèque par `H3Core.newSystemInstance()` ; les tests
JVM, par `H3Core.newInstance()`, qui la tire du jar.

Le test JVM resterait donc vert si la bibliothèque extraite n'atteignait plus l'AAR. Une tâche du même
`build.gradle`, dont `test` dépend, exige l'entrée `jni/arm64-v8a/libh3-java.so` dans l'AAR release.
Sa présence dans l'AAB construit par Unity se vérifie au poste.

Chaque module exige `android.builtInKotlin=true`, le Kotlin intégré d'AGP. Sans lui, AGP construirait
le module sans ses sources Kotlin, en silence : son `build.gradle` refuse alors de construire.

Le `minSdk` et le `compileSdk` de chaque dossier `.androidlib` sont ceux du joueur, 26 et le niveau
d'API cible, 36 : `AndroidlibTests` (`Arpendo.Editeur.Tests`) les lit dans chaque `build.gradle`,
écrits `minSdk = 26` ou `minSdk 26`, seuls sur leur ligne, et les compare aux réglages du projet. Une
bibliothèque ajoutée y entre sans retouche du test.

### Le harnais

`android/`, hors d'`Assets/`, construit et teste les deux bibliothèques sans Unity (ADR `client-06`,
décision 2). Il les inclut là où elles vivent, comme modules `:capture` et `:pont`, déclare AGP 9.1.1
sans l'appliquer et porte le wrapper de Gradle 9.3.1 : les versions d'Unity 6000.3.30f1 (page
« Gradle version compatibility »). Le `build.gradle` d'un module ne déclare aucune version d'outil.
Les sorties vont sous `android/build/<module>/`, jamais dans le dossier `.androidlib`, qu'Unity
verrait.

Le harnais tourne sur le JDK 17 livré par l'éditeur du projet, que les recettes trouvent par le
Unity CLI, et sans lui sur `JAVA_HOME`, comme en CI ; le SDK Android est celui de `ANDROID_HOME`,
plateforme 36 :

```
just test-android               # ./gradlew test : tests JVM, et la .so dans l'AAR release
just test-one-android <filtre>  # ./gradlew :<module>:testDebugUnitTest --tests <filtre>, module par module
just lint-android               # ./gradlew lint
just test-android-appareil      # ./gradlew :capture:connectedDebugAndroidTest, sur l'appareil branché ou --device-id <série>
```

Une autre tâche Gradle se lance depuis `android/`, avec `JAVA_HOME` sur le JDK que rend
`just --evaluate jdk`. Gradle fait échouer la tâche d'un module où rien ne répond à `--tests` : la
recette `test-one-android` lance donc chaque module à part, tolère ce refus dans l'un, et échoue si
aucun des deux n'a de test qui réponde au filtre.

Les six positions publiques de l'essai 3 et leurs tuiles selon h3-py vivent dans
`src/testCommun/kotlin/`, que lisent le test JVM et le test instrumenté ; la commande qui produit
les tuiles attendues est notée en tête du fichier.

Les tests JVM du client HTTP, de la session et du guichet parlent à un faux serveur, `HttpServer` du
JDK, sur `127.0.0.1`, ceux de la session sous une horloge réglable ; ceux du magasin chiffrent par
AES-GCM du JDK. Ceux de `Pont` éprouvent le relais, la réception des réponses et les enchaînements
de la façade hors d'Android, sans `Messenger`, Credential Manager joué par une `ConnexionGoogle`
factice. La JVM de test n'a d'`org.json` que les bouchons d'`android.jar` : les deux modules
prennent celui de Maven, en dépendance de test seulement. Le `PontContratTest` de chaque module lit
`contrats/pont.json` en remontant du dossier du module jusqu'à la racine du dépôt — celui de `Pont`
compare aussi, par réflexion, les signatures de la façade et de ses rappels ; Gradle ne compte pas
ce fichier parmi les entrées de la tâche, et les tests JVM tournent donc à chaque lancement, jamais
« à jour ».

Les classes du système restent minces et se vérifient sur l'appareil. Les tests instrumentés de
`Capture`, dans `src/androidTest/`, éprouvent le chiffre du Keystore — ce qu'une instance chiffre,
une autre le déchiffre ; un octet altéré lève — et `:capture` tué puis relancé : une session écrite
vers une racine injoignable, `demande_jeton_acces` rend `reseau` par le service, le processus
`:capture` est tué, la liaison `BIND_AUTO_CREATE` le relance, et `demande_jeton_acces` rend encore
`reseau` — la session relue du magasin, pas `aucune_session`. `ConnexionCredentialManager` se
vérifie sur le téléphone.

**Le redémarrage, sans Unity** (ADR `backend-11`, décision 6) n'est pas un test instrumenté : il se
joue à la main, sur un appareil où une build de développement s'est connectée.

1. Ouvrir l'app et se connecter, puis la fermer.
2. Suivre le journal de `:capture` : `adb logcat -s ArpendoCapture:I`.
3. Redémarrer le téléphone, `adb reboot`, sans rouvrir l'app, et le déverrouiller une fois :
   `BOOT_COMPLETED` n'arrive qu'à l'utilisateur déverrouillé (javadoc d'`Intent`, sources
   d'`android-36`).
4. Attendu, dans le journal relancé : `démarrage : demande_jeton_acces → jeton`, et une requête
   `POST /v1/auth/refresh` dans le journal de l'api. Sans réseau,
   `démarrage : demande_jeton_acces → reseau(PasDeReseau)` ; une session perdue,
   `… → session_perdue(<raison>)`. Une ligne `… → aucune_session` dirait le magasin non lu.

## Le compte

La session du joueur vue du C# (ADR `backend-11`, décisions 2, 3 et 7). Le C# ne détient que le
jeton d'accès, en mémoire : rien ne l'écrit sur le disque ni au journal.

`Domaine/Compte/` :

- `IRelaisDeSession`, le relais par `Task` — `SeConnecter`, `JetonAcces(forcer)`, `SeDeconnecter`,
  `SupprimerCompte` — et ses réponses, une classe par rappel de `Pont` : `SessionOuverte`, `Annule`,
  `Echec`, `Jeton`, `AucuneSession`, `SessionPerdue`, `JetonIndisponible` pour `reseau`,
  `MiseAJourRequise`, `Fait`. Leur texte, celui du journal, porte le nom du rappel et ce qu'il
  porte hors du jeton et de l'adresse : `reseau(PasDeReseau)`, `jeton(exp=…)` ;
- `ReponseDuRelais.DuRappel`, qui lit un rappel tel que `AndroidJavaProxy` le livre — son nom et
  ses arguments ; des arguments d'une autre signature que la sienne, ou illisibles, rendent
  `echec(interne)`, un nom qui n'est pas un rappel ne se lit pas ;
- `SessionPerdue.Cause`, le message que la raison donne au joueur : autre téléphone pour
  `session_remplacee`, banni pour `compte_banni`, générique pour toute autre, connue ou non ;
- `EchangeAuthentifie`, une requête à jeton : le jeton du relais, puis la requête ; sur un 401, un
  jeton forcé et la requête rejouée une seule fois ; sur un second 401, la session perdue, de la
  raison de ce 401 si c'en est une, `session_fermee` sinon, comme `:capture` ; sans jeton, la
  réponse du relais, sans requête ;
- `LectureDeLaConnexion`, ce que l'écran Connexion fait de la réponse de `SeConnecter`, une
  `IssueDeConnexion` : une panne y arrive en `Echec(code)`, le code étant celui du serveur, le nom d'une
  `IssueDEchange`, ou un code de `:capture` ou de `Pont` ; un code inconnu est un échec ;
- `LectureDeLaSuppression`, où mène la réponse de `SupprimerCompte` : un `ArretDuDemarrage`, ou le
  message à écrire dans la boîte de confirmation, qui reste ouverte. `session_inconnue` vaut
  suppression faite ; `SessionMorte` dit quand ne rien garder du compte Google sur le téléphone ;
- `NomsDuPont`, les chaînes que le C# échange avec Android — classes, méthodes, rappels, codes,
  raisons — et les signatures des méthodes et des rappels, épinglées par `contrats/pont.json`
  (`Depot/PontContratTests.cs`) ; `Methodes.Arguments` vérifie les arguments de chaque appel de la
  façade contre sa signature.

`Arpendo.Client` :

- `Compte/RelaisAndroid`, le relais sur le téléphone : la façade `Pont` par `AndroidJavaObject`, sur
  l'activité d'Unity, et un `AndroidJavaProxy` de `Rappel` par appel, dont la réponse revient sur le
  fil d'Unity ; `NumeroDeBuild()`, le `versionCode` que rend `Pont` ; `Vibrer()`. Chaque appel, constructeur
  compris, passe ses arguments par `NomsDuPont.Methodes.Arguments` ;
- `Compte/RelaisAvecAdresse`, qui garde l'adresse du compte Google dans les `PlayerPrefs` à la
  session ouverte, et l'efface une fois la déconnexion ou la suppression faite (story 31) ; une
  suppression qui tombe sur une session morte l'efface aussi, et demande une déconnexion, qui efface ce
  qui reste de la session et l'état de Credential Manager ;
- `Reseau/ClientAuthentifie`, un `GET`, un `PUT` ou un `POST` sur une route à jeton, par
  `EchangeAuthentifie` et le `ClientHttp` du domaine, avec `Authorization: Bearer` — `X-Client-Build`,
  c'est `ClientHttp` qui le pose. Le `GET` rend l'issue, le corps JSON d'un succès et l'avance du
  téléphone sur le serveur ; le `PUT`, d'un corps JSON, l'issue seule ; le `POST`, d'un corps JSON,
  autant que le `GET`. Une date d'un corps s'y lit à l'heure du téléphone, par cette avance. Il n'y en a
  qu'un, que chaque client d'un domaine reçoit : `EchangeFini` signale l'issue de chacun de leurs échanges, et une
  session perdue en partie s'y constate (« L'écran Jeu ») ;
- `Compte/ClientDuCompte`, l'`ICompteDuJoueur` du domaine : `GET /v1/compte`, l'identifiant et le
  pseudo ; `GET /v1/compte/pseudo/disponibilite` ; `PUT /v1/compte/pseudo`. La séquence de
  démarrage et l'écran du choix du pseudo (« Le démarrage ») le partagent ;
- `Partie/ClientDeLaPartie`, l'`IPartieDuJoueur` du domaine : `GET` et `POST /v1/partie`, `GET` et
  `POST /v1/invitation`, `PUT /v1/compte/avertissement`. La vérification d'un code part sans reprise :
  hors ligne, elle échoue (spec UX §5.2). Une partie à qui manque un champ, ou dont un champ est hors de
  ses valeurs, n'est ni rendue ni tenue pour absente. Son terme est à l'heure du téléphone.
  La séquence de démarrage et l'Accueil le partagent ;
- `Carte/ClientDuJetonDeCarte`, `GET /v1/map-token` : la demande qu'attend `JetonDeCarte` (« Le
  domaine »), le jeton Mapbox et son expiration, ou l'issue. L'expiration est ramenée à l'heure du
  téléphone par l'avance que mesure `Reseau/TransportUnity` ; sans en-tête `Date`, elle est prise
  telle quelle. Un succès sans jeton, ou sans expiration lisible, lève une exception qui ne dit rien
  du corps. `Carte/PiloteDuJetonDeCarte` la mène (« Le démarrage ») ;
- `Reseau/TransportUnity`, la tentative par `UnityWebRequest` derrière `ITentativeHttp`, seul
  transport des requêtes REST — le flux SSE a le sien, sous `Flux/` — : un `GET`, un `PUT` ou un `POST`
  borné au délai que lui donne `ClientHttp` (10 s), sans suivre de redirection — elle emporterait ailleurs
  l'en-tête `Authorization` —, avec la validation TLS par défaut de la plateforme, aucun `certificateHandler`.
  Une réponse HTTP, même d'erreur, est classée par `ClassificationDesEchanges` avec son corps et
  l'avance du téléphone : son heure, lue juste avant l'envoi de chaque tentative, moins l'en-tête
  `Date`. Lue après la réponse, elle compterait comme avance le temps passé en arrière-plan. Tout
  autre échec — pas de connexion, délai dépassé, corps coupé en route — est une panne sans corps, avec
  `Application.internetReachability`. Ses tests parlent à un faux serveur TCP de la boucle locale ;
- `Demarrage/Configuration`, la racine de l'api, le client Web et les trois pages publiques écrits par
  la build (« Build »), `null` dans l'éditeur. Aucune build ne part sans elle, et l'application refuse
  de démarrer sans elle (cadrage §14.1) : sur Android, `Amorce` lève, sans écran ni carte.

La déconnexion et la suppression du compte se font dans les Paramètres, ouverts depuis l'Accueil (« Le démarrage »). Pour
revenir à l'écran Connexion depuis une partie, sur un téléphone d'essai, effacer les données de l'application :
`adb shell pm clear com.arpendo.game`.

## Le démarrage

`Amorce` compose, sur Android, la séquence de démarrage du domaine (`SequenceDeDemarrage.DuJeu` : la
version, la session, le pseudo, puis la partie active) et ce qui la mène. Hors d'Android, dans
l'éditeur, elle affiche l'écran Jeu d'une partie de démonstration et ouvre la carte directement.

- `Demarrage/PiloteDuDemarrage` déroule la séquence sous l'écran d'attente et montre l'écran de son
  arrêt : l'échec et « Réessayer », Connexion, le choix du pseudo, l'Accueil, ou la mise à jour, qui s'ouvre
  aussi à tout moment sur une 426, par-dessus l'écran affiché. Séquence finie, il retire ses écrans,
  et `Amorce` affiche l'écran Jeu de la partie trouvée (« L'écran Jeu »). Une session perdue en partie la
  relance : elle retrouve ses écrans et son bandeau. Il montre aussi l'arrêt où mènent les Paramètres, sans
  la redérouler. Le réseau absent pendant l'attente est le bandeau de priorité 6.
- `Compte/PiloteDeConnexion` mène l'écran Connexion (spec UX §4) :

  | Issue de `SeConnecter` | Rendu |
  |---|---|
  | session ouverte | la séquence, de nouveau, depuis la première étape |
  | annulée | l'état normal, sans message |
  | pas de réseau | le bandeau de priorité 6 |
  | compte banni | la modale |
  | mise à jour requise | l'écran bloquant |
  | serveur ou Google injoignable, 429 | « Le serveur ne répond pas. » à la place de l'accroche |
  | tout autre échec | « La connexion a échoué. Réessaie. » à la place de l'accroche |

  Le geste suivant efface le message et les bandeaux du précédent, celui de la session perdue compris.
  Hors ligne, le bouton est désactivé sous le bandeau de priorité 6 : `Application.internetReachability`,
  relu chaque seconde tant que l'écran est affiché, Unity ne signalant pas le changement. Le message
  s'efface à la perte du réseau et ne revient pas avec lui ; le bandeau de la session perdue, lui,
  se tait hors ligne et revient avec le réseau. Après une suppression, « Ton compte a été supprimé. » prend la place de
  l'accroche, sans glyphe, réseau ou non, jusqu'au geste suivant.
- `Compte/PiloteDuPseudo` mène l'écran du choix du pseudo (spec UX §4.1) : une `ChoixDuPseudo` neuve
  par arrivée, à qui il donne la frappe, les gestes et, à chaque image, l'heure et le réseau. Il
  annonce chaque verdict, et le hors ligne, une fois au lecteur d'écran. Pendant l'envoi, « Continuer »
  montre son indicateur, et le champ remet le pseudo envoyé à chaque frappe ; la touche d'action du
  clavier ne rend que le verdict du format, elle n'envoie jamais. Le champ a le focus à l'arrivée ; un
  envoi qui échoue le lui rend s'il l'a perdu : le clavier se rouvre, le curseur en fin de texte. Hors
  ligne, l'envoi compris, le bandeau de priorité 6 vient du réseau qu'il lit lui-même, l'écran ne
  lançant aucune requête. Le compte ayant son pseudo, la séquence se redéroule depuis la première
  étape.
- `Partie/PiloteDeLAccueil` mène le parcours d'entrée en partie (spec UX §5 à §6) : une `EntreeEnPartie` neuve par
  arrivée, et ses trois pages, l'Accueil, la couleur et « Lève la tête », qu'il met l'une à la place de l'autre dans le calque
  de l'écran, d'un coup, chacune avec sa hiérarchie du lecteur d'écran. Hors de l'Accueil, la page garde le focus et le
  retour Android ramène à la précédente. Une page qui paraît ignore un double appui parti sur la précédente. Il donne à `EntreeEnPartie` la frappe, les gestes et le retour au premier plan
  (`OnApplicationPause`, que lui passe `Amorce`, et non le focus, que le clavier prend aussi), recompose la ligne de fin chaque seconde, à l'heure et au
  fuseau du téléphone, et annonce chaque échec au lecteur d'écran. Un échec s'y dit près de son action, jamais dans
  un bandeau. « Créer la partie », toute page qui remplace l'Accueil et le départ ferment le clavier. Le joueur entré en
  partie, la séquence se redéroule : elle trouve sa partie et mène à la carte. L'icône Paramètres ferme le clavier et donne le
  pseudo à qui les ouvre ; elle ne répond pas pendant une action.
- `Compte/PiloteDesParametres` mène les Paramètres ouverts depuis l'Accueil (spec UX §8 et §8.3) : une feuille et une
  confirmation, réutilisées, qui repartent de zéro à chaque ouverture, sans requête. Sans application d'e-mail, « Signaler
  un joueur » affiche l'adresse sous sa ligne jusqu'à la fermeture. La déconnexion part sans confirmation ; la suppression,
  après le mot écrit. Pendant l'une ou l'autre, rien ne répond. Un échec se dit sous la ligne, ou dans la boîte, et
  s'annonce ; sinon tout se ferme, et `SessionQuittee` porte l'arrêt que `PiloteDuDemarrage` montre : Connexion, ou la mise à
  jour. La séquence qui repart depuis l'Accueil les ferme aussi.

`Carte/PiloteDuJetonDeCarte` donne l'heure à `JetonDeCarte` à chaque image et ouvre la carte au premier
jeton, une seule fois. D'ici là, le cadre entoure le fond uni de la caméra (`FondDeLaCamera`, « L'interface »), et le
bandeau de `HabillageDeLaCarte` montre la condition de `BandeauDeLaCarte` (« Le domaine »), relue à chaque image : pas de
réseau, ou le serveur ne répond pas. Carte ouverte, cette condition n'est plus que le refus de Mapbox. Session perdue,
le pilote s'arrête jusqu'à la reconnexion. Chaque échec va une fois au journal, par le nom de son issue
(`jeton de carte : ErreurServeur`), ou par la réponse du relais quand il n'a pas rendu de jeton d'accès.

Une exception est un échec comme un autre à l'écran, et le journal d'Unity n'en porte que la classe
(`démarrage : …`, `connexion : …`, `choix du pseudo : …`, `déconnexion : …`, `suppression du compte : …`,
`sortie de l'application : …`, `entrée en partie : …`, `jeton de carte : …`) : son message
pourrait porter un jeton ou une adresse.

## Tests

```
just test-unity [filtre]
```

EditMode puis PlayMode, nos seuls tests : ceux dont le nom complet commence par `Arpendo.`. Les
tests que livre le SDK restent dehors. Un filtre, fragment du nom d'un test, remplace cette
sélection.

- **Palier 2**, si un éditeur avec le paquet Pipeline est ouvert sur ce dossier (`unity status`) :
  `unity recompile`, puis les tests sans redémarrer. EditMode y tourne en synchrone, et un échec y
  nomme ses tests. PlayMode ne s'y lance qu'en asynchrone, et un run qui échoue n'y rend qu'une
  « Unknown error » (Pipeline 1.1.0) : son détail est au palier 1.
- **Palier 1** sinon : `unity test`, un éditeur en batch par mode. Rapport NUnit et journal sous
  `Logs/tests-EditMode.*` et `Logs/tests-PlayMode.*` ; les tests en échec sont nommés.

Un vert vide ne prouverait rien. Sans filtre, chaque mode doit trouver des tests : sans le SDK, par
exemple, `Arpendo.Carte.Tests` ne compile pas, et PlayMode n'en trouverait aucun. Avec un filtre,
il suffit que l'un des deux modes en trouve.

Le palier 1 ouvre Unity sans carte graphique (`-nographics`), où rien ne se rend : les tests qui lisent
des pixels, ceux de `BancDeLaCarte` (`Arpendo.Carte.Tests`) et de `DessinDuCadreTests`
(`Arpendo.Client.Rendu.Tests`), s'y ignorent. Après un changement de shader, de matériau, de file de rendu ou du
contour du cadre, ils se jouent à part, depuis la racine, éditeur fermé sur `client/`, le filtre nommant leur assembly
ou leur classe :

```
unity test client --mode PlayMode --filter Arpendo.Carte.Tests --output client/Logs/rendu.xml -- -logFile client/Logs/rendu.log
```

Le domaine se teste aussi hors d'Unity, par `just test-client` (« Le domaine »), et le plugin
Android par son harnais (« Le plugin Android »).

## La CI et les gardes

Le job `client` de `.github/workflows/ci.yml` vérifie ce qui ne demande ni Unity ni le SDK Mapbox
(ADR `client-04`) : `test-client`, `test-android`, le lint et le format du client, et deux gardes
du dépôt (`.github/scripts/gardes.py`) :

- `just garde-meta` : tout fichier et tout dossier suivis sous `Assets/` ont leur `.meta`, et tout
  `.meta` a son fichier ou son dossier. En sont exemptés ce qu'Unity n'importe pas — un nom en `.`
  hors du `StreamingAssets/` racine d'`Assets/`, en `~` ou `cvs`, un fichier `.tmp`, et ce que contient un dossier
  ainsi nommé —, dont un `.meta` suivi est un orphelin, et le contenu d'un dossier `.androidlib`,
  où un `.meta` suivi est un refus ;
- `just garde-taille [base]` : aucun fichier ajouté ou modifié depuis la base, `origin/main` par
  défaut, ne dépasse 2 Mio (ADR `client-01`, décision 5).

Leur population est celle de git, jamais l'arbre de travail : le jeton du poste n'y entre pas. Les
tests EditMode et PlayMode, la build IL2CPP et tout comportement sur l'appareil ne se vérifient
qu'au poste.
