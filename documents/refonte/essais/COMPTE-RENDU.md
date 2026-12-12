# Essai Unity 6.3 + SDK Mapbox pour Unity v3.2.0 sur Android — compte rendu

**Verdict :** Unity 6.3 + SDK Mapbox v3.2.0 est viable : les quatre points tiennent, au prix de trois contournements locaux, sans toucher au code C# du SDK ; il n'y a pas lieu de revenir à Flutter + Mapbox.

## Versions

Unity **6000.3.30f1** (6.3 LTS), IL2CPP, cibles ARM64 et x86_64, OpenGL ES 3 · SDK Mapbox pour Unity **3.2.0** (`com.mapbox.sdk`, installé depuis le disque) · URP 17.3.0 · Burst 1.8.31, Input System 1.20.1, glTFast 6.21.0, meshopt.decompress 0.2.0-exp.1, Newtonsoft 3.2.2 (tous résolus par UPM, compilent sans erreur) · NDK r27c, OpenJDK 17.0.21, build-tools 36.0.0, targetSdk 36 · Émulateur Pixel 9 Pro XL, Android 16 (API 36), x86_64 · Unity Hub 3.22.6.

## Les quatre points (preuves dans `captures/`)

| Point | Résultat | Preuve |
|---|---|---|
| 1. Rues autour d'une position GPS | **Tenu** | `adb emu geo fix 2.36350 48.86745` : la carte vectorielle (module Components, Streets v8) se recentre sur la place de la République, rues et canal Saint-Martin. `01-rues-et-hexagones-jeton-A.png` |
| 2. Hexagones sous les routes | **Tenu** | 7 hexagones opaques de 66 m de côté, coordonnées fixes, posés à 0,4 m au-dessus des zones et sous les routes (repère local de la carte). Les voies et rues restent dessinées par-dessus. `01-…png` |
| 3. Jeton changé à chaud | **Tenu avec contournement** | Même processus (PID 13248) du début à la fin. Jeton invalide → tuiles suivantes en HTTP 401 (`03a-…png`). Jeton B lu dans le presse-papiers → 9/9 tuiles en HTTP 200 sous son empreinte, distincte de celle de A (`03b-…png`). |
| 4a. TalkBack lit un nœud `AssistiveSupport` | **Tenu, avec réserve** | Cadre de focus TalkBack sur le bouton Unity, `nodeFocusChanged` reçu avec son libellé, synthèse vocale déclenchée (`04a-…png`). Non vérifiés : le texte prononcé (pas d'enregistrement audio) et l'activation par double tap (gestes TalkBack non simulables par adb). `uiautomator dump` ne liste pas les nœuds Unity. |
| 4b. `AccessibilitySettings.fontScale` | **Tenu** | `settings put system font_scale 2.0` → `fontScaleChanged` → 2.00 à chaud, interface agrandie (`04b-police-systeme-2.0.png`, prise sur une compilation antérieure de l'essai, avant correction de la mise en page). Observé aussi, mais sans capture conservée : le cadre TalkBack suit le bouton redimensionné. |

L'attribution Mapbox est affichée en bas de l'écran : logo, « © Mapbox », « © OpenStreetMap », « Improve this map », chacun avec son lien.

## Incompatibilités avec Unity 6.3 et contournements

1. **Compatibility Mode d'URP : la compilation est refusée.** Le SDK livre `Runtime/Mapbox/Example/URP/UniversalRenderPipelineGlobalSettings.asset`, conçu pour 2022.3. URP 17.3 le migre avec le Compatibility Mode activé, mode qu'Unity 6.3 n'accepte plus. *Contournement* : remettre `m_EnableRenderCompatibilityMode` à `false` par réflexion. Le setter est bloqué et la classe est `internal` en 6.3. Le fichier ainsi réenregistré est celui du SDK, dans sa copie locale.
2. **Pas d'API pour changer le jeton.** `MapboxMapBehaviour` passe le jeton par valeur ; il est copié dans `ResilientWebRequestFileSource._accessToken`, un champ privé. *Contournement* sans modifier le SDK : un `DataFetchingManagerBehaviour`, point d'extension prévu, branche une source de tuiles qui relit le jeton à chaque requête (environ 100 lignes) : sous-classe de `ResilientWebRequestFileSource` avec `IFileSource.Request` réimplémenté explicitement, et sous-classe de `DataFetchingManager` qui remplace `_fileSource`. *Limites* : `MapboxContext.Configuration.AccessToken` et la télémétrie gardent l'ancien jeton, et le SDK ne valide le jeton qu'au démarrage.
3. **`libsqlite3.so` absent en x86_64** (seulement arm64-v8a, armeabi-v7a, x86). *Contournement* : cache mémoire seul, branché via `MapboxCacheManagerBehaviour` (`new MapboxCacheManager(ctx, new MemoryCache(), null, null)`). Le cache disque n'a été testé sur aucun appareil ARM64.
4. **Sans effet bloquant** : les gabarits Gradle « 6000 » du SDK fonctionnent tels quels, avec Managed Stripping à Low. 40 avertissements CS0618 (API obsolètes) dans le SDK. Le README nomme le menu « Mapbox > Setup », alors qu'il s'appelle « Mapbox > Token Configuration ».

## Écueils d'environnement (hors compatibilité Unity + SDK)

- L'installation de l'éditeur par le Hub, en ligne de commande comme dans l'interface, échoue avec `INSTALL_ERROR` : l'installeur demande l'élévation. Il a fallu lancer l'installeur à la main, sans élévation, puis décompresser le SDK, le NDK et le JDK aux emplacements du Hub.
- Le Hub télécharge sur C: par défaut. Le réglage `secondaryDownloadLocation.json` permet de le rediriger.
- Le Hub s'est mis à jour seul en 4.0.2 et s'est réinstallé en MSIX sur C:.
- L'émulateur `Medium_Phone` était plein, ce qui a imposé le passage sur `Pixel_9_Pro_XL`.

*Les détails sont dans les notes partagées de la session.*
