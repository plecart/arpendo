# Client Unity d'Arpendo

Le client Android d'Arpendo : un projet Unity 6.3 en URP, avec le SDK Mapbox pour Unity. Ses
décisions vivent dans les ADR `client-01` à `client-08` (`documents/adr/`).

## Éditeur

Unity **6000.3.30f1** et son module Android : la version de `ProjectSettings/ProjectVersion.txt`.

## Le SDK Mapbox

Le manifeste (`Packages/manifest.json`) résout le SDK par son URL git, à l'étiquette `v3.2.0` ;
`Packages/packages-lock.json` en fige le commit. Rien du SDK n'entre dans le dépôt : chaque clone et
chaque worktree le tire du dépôt public de Mapbox au premier import, puis du cache d'Unity.

## Code

| Assembly (`Assets/Arpendo/…`) | Contenu | Tests |
|---|---|---|
| `Arpendo.Client` | `Amorce`, la seule racine de composition ; `ICarte`, la carte vue du client, sans aucun type Mapbox ; `Cartes`, le point où la carte s'enregistre ; `CarteAbsente` | `Arpendo.Client.Tests`, EditMode |
| `Arpendo.Carte` | `CarteMapbox`, la carte du SDK derrière `ICarte`. Seule assembly qui référence le SDK, compilée seulement sous `ARPENDO_MAPBOX` | `Arpendo.Carte.Tests`, PlayMode, même contrainte |
| `Arpendo.Editeur` | `Reglages`, `Construire`, `SceneDeJeu` | `Arpendo.Editeur.Tests`, EditMode |

Au démarrage, `Amorce` choisit la carte que `Cartes` a reçue au chargement, ou `CarteAbsente`, un
plan uni, si aucune ne s'y est enregistrée. Puis elle l'affiche sur la vue de départ de l'essai 3 :
place de la République, zoom 16, inclinaison 30°.

Le symbole `ARPENDO_MAPBOX` est posé par le `versionDefines` des asmdefs `Arpendo.Carte`,
`Arpendo.Carte.Tests` et `Arpendo.Editeur`, quand le SDK résolu est en 3.2.0 exactement. Sans lui,
`Arpendo.Carte` n'est pas compilée, rien ne s'enregistre, et `Amorce` prend `CarteAbsente`.

## La carte

`Arpendo.Carte` s'enregistre au chargement (`RuntimeInitializeOnLoadMethod`, avant la première
scène). `CarteMapbox` construit la carte par le code, sous un objet `Carte` : la carte du SDK
(`MapboxMapBehaviour`), son module vectoriel avec les couches de l'essai (routes, eau, parcs, bâti)
et sa caméra 3D, qui place la caméra principale sur la vue puis la déplace au doigt. Trois
sous-classes, `CarteDuSdk`, `ModuleDesCouches` et `CameraDeCarte`, ouvrent au code les champs que
le SDK ne laisse régler que par l'inspecteur.

Ses réglages, matériaux et couches, sont les sous-assets de
`Assets/Carte/Resources/ReglagesCarte.asset`, produits par un script d'éditeur. Il vit dans
`Arpendo.Carte`, sous `UNITY_EDITOR`, pour ne compiler qu'avec le SDK. Rien n'est copié du SDK :
ni scène, ni échantillon, ni matériau. Chaque passage garde le GUID de l'asset et réécrit ses
sous-assets.

```
Unity.exe -batchmode -nographics -quit -projectPath <dossier client> -executeMethod Arpendo.Carte.ProductionDeLaCarte.Produire -logFile <journal>
```

Sans fichier de jeton, le SDK journalise deux erreurs au démarrage de la carte, « Need Mapbox
Access Token » puis une `Exception` sans message (`MapboxContext.LoadAndParseConfig`), et la carte
reste sans tuiles.

## La scène

`Assets/Scenes/Jeu.unity` est la seule scène, et la seule de la liste de build. Elle contient la
caméra principale et la racine `Amorce`, qui porte `Amorce` et un `UIDocument` sur
`Assets/Interface/Panneau.asset` ; aucun UXML tant qu'aucune vue n'existe. La carte n'y est pas :
`Amorce` la crée au démarrage.

La scène et la liste de build sont produites par `Arpendo.Editeur.SceneDeJeu.Produire()`, jamais
écrites à la main : elles se changent dans ce script, puis se rejouent. Chaque passage réécrit toute
la scène, car Unity tire au hasard les identifiants locaux des objets qu'il crée.

```
Unity.exe -batchmode -nographics -quit -projectPath <dossier client> -executeMethod Arpendo.Editeur.SceneDeJeu.Produire -logFile <journal>
```

À la création du `PanelSettings`, Unity lui a donné son thème par défaut,
`Assets/UI Toolkit/UnityThemes/UnityDefaultRuntimeTheme.tss`.

## Réglages du projet

`Arpendo.Editeur.Reglages.Appliquer()` (`Assets/Arpendo/Editeur/`) est la source des réglages du
joueur, d'Android, des graphismes, de l'URP et de la sérialisation. Le YAML de `ProjectSettings/` et
les assets de `Assets/Settings/` en sont la conséquence : un réglage se change dans ce script, puis
se rejoue.

```
Unity.exe -batchmode -nographics -quit -projectPath <dossier client> -executeMethod Arpendo.Editeur.Reglages.Appliquer -logFile <journal>
```

L'URP lit les réglages globaux de `Assets/Settings/`, propres au projet : sans eux, il prendrait ceux
que livre le SDK et les migrerait dans le cache du paquet.

## Build

`Arpendo.Editeur.Construire.Aab()` est la build du projet : elle rejoue `Reglages.Appliquer()`,
puis construit l'AAB IL2CPP ARM64 des scènes de la liste de build vers `Build/Arpendo.aab`, ignoré
par git.

```
Unity.exe -batchmode -nographics -quit -projectPath <dossier client> -executeMethod Arpendo.Editeur.Construire.Aab -logFile <journal>
```

Toute build du joueur refuse de partir dans deux cas ; `Aab()` sort alors avec le code 1 :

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

  Le motif du refus nomme le fichier trouvé.

Ces refus sont joués par un rappel de pré-build (`IPreprocessBuildWithReport`), donc quelle que soit
la voie qui lance la build : `Aab()`, File > Build Profiles, un script qui appelle
`BuildPipeline.BuildPlayer`, l'export du projet Gradle.

La build réécrit quelques assets d'Unity, qui se committent : les drapeaux de préfiltrage des
variantes de shader de `Assets/Settings/URP.asset`, les réglages d'exécution de
`URP_GlobalSettings.asset`, le profil de volume par défaut et le batching d'Android.

### Gabarits Gradle

`Assets/Plugins/Android/` porte deux gabarits : `mainTemplate.gradle` et `launcherTemplate.gradle`
d'Unity 6000.3.30f1 (`Editor/Data/PlaybackEngines/AndroidPlayer/Tools/GradleTemplates/`), complétés
des seules lignes que le SDK exige : ses huit dépendances Maven et le `pickFirsts` de
`libc++_shared.so`. Chacune porte en commentaire son origine, les gabarits
`Runtime/AndroidBuildSettings/6000/Plugins/Android/` du SDK 3.2.0. Les gabarits du SDK eux-mêmes
n'entrent pas dans le dépôt.

Unity les prend à l'export dès qu'ils sont là : le projet Gradle de la build, sous
`Library/Bee/Android/Prj/IL2CPP/Gradle/`, porte ces lignes. Une montée de version d'Unity dont les
gabarits changent impose de refaire les nôtres à partir des nouveaux (manuel d'Unity, « Gradle
template files »).

## Tests

```
Unity.exe -batchmode -nographics -projectPath <dossier client> -runTests -testPlatform EditMode -assemblyNames "Arpendo.Client.Tests;Arpendo.Editeur.Tests" -testResults <résultats.xml> -logFile <journal>
Unity.exe -batchmode -nographics -projectPath <dossier client> -runTests -testPlatform PlayMode -assemblyNames Arpendo.Carte.Tests -testResults <résultats.xml> -logFile <journal>
```

`-assemblyNames` prend une liste séparée par des points-virgules. `-quit` est incompatible avec
`-runTests`. Le code de sortie vaut 0 quand tout passe, 2 quand un test
échoue. Sans `-assemblyNames`, les tests EditMode que le SDK livre tournent aussi.
