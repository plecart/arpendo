# Client Unity d'Arpendo

Le client Android d'Arpendo : un projet Unity 6.3 en URP, avec le SDK Mapbox pour Unity. Ses
décisions vivent dans les ADR `client-01` à `client-08` (`documents/adr/`).

## Éditeur

Unity **6000.3.30f1** et son module Android : la version de `ProjectSettings/ProjectVersion.txt`.

## Le SDK Mapbox

Le manifeste (`Packages/manifest.json`) résout le SDK par son URL git, à l'étiquette `v3.2.0` ;
`Packages/packages-lock.json` en fige le commit. Rien du SDK n'entre dans le dépôt : chaque clone et
chaque worktree le tire du dépôt public de Mapbox au premier import, puis du cache d'Unity.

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
- `Assets/Resources/Mapbox/MapboxConfiguration.txt` existe. C'est là que « Mapbox > Token
  Configuration » écrit le jeton de l'éditeur : ignoré par git ; s'il existe, la build refuse de
  partir, pour qu'il n'atteigne jamais l'AAB.

Ces refus sont joués par un rappel de pré-build (`IPreprocessBuildWithReport`), donc quelle que soit
la voie qui lance la build : `Aab()`, File > Build Profiles, un script qui appelle
`BuildPipeline.BuildPlayer`, l'export du projet Gradle.

## Tests EditMode

```
Unity.exe -batchmode -nographics -projectPath <dossier client> -runTests -testPlatform EditMode -assemblyNames Arpendo.Editeur.Tests -testResults <résultats.xml> -logFile <journal>
```

`-quit` est incompatible avec `-runTests`. Le code de sortie vaut 0 quand tout passe, 2 quand un test
échoue. Sans `-assemblyNames`, les tests EditMode que le SDK livre tournent aussi.
