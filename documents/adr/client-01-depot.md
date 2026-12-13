# ADR client-01 — Le dépôt du client et le SDK Mapbox

**Statut : Accepté** le 7 décembre 2026 · proposé le 6 décembre 2026 · chantier 8 · voie T.

**Corrigé le** 13 décembre 2026 : statut « Accepté sous réserve du contrat Mapbox » devenu
« Accepté ». La réserve est levée par l'essai 3, en IL2CPP ARM64 sur le Nothing Phone (1) du
mainteneur (`documents/refonte/essais/COMPTE-RENDU-TELEPHONE.md`, `documents/adr/LISEZMOI.md`). La
carte y tient avec la copie locale du SDK (`file:`), dont un asset URP a été réenregistré : le
prototype « SDK par URL git » de « Conséquences », avec le réglage URP global propre au projet et
sans réflexion, reste dû (#156).

**Corrigé le** 13 décembre 2026, par la PR de #156, sur décision du mainteneur :
- **Le prototype « SDK par URL git » est réussi, sans repli B.** Le lock fige `99aa155f…`. Un clone
  neuf et un worktree résolvent le SDK sans le modifier. Le projet se construit en IL2CPP ARM64 avec
  le réglage URP global du projet, sans réflexion.
- **Décision 7.** `Arpendo.Carte` est la seule assembly du jeu à référencer le SDK. Ses tests,
  `Arpendo.Carte.Tests`, le référencent aussi, sous la même contrainte (ADR client-03).
  - Chaque assembly qui lit `ARPENDO_MAPBOX` porte le même `versionDefines` : `Arpendo.Carte`,
    `Arpendo.Carte.Tests`, et `Arpendo.Editeur`, dont la garde de build lit le symbole.
  - Une montée de version change donc l'étiquette, le commit attendu et ces trois expressions.
  - Le test du rappel du SDK énumère ces asmdefs à partir du dépôt.
  - La version reste gardée trois fois.

## Contexte

- **Le dépôt est public** et monorepo : `api/`, `app/` (le socle Flutter, qu'un autre chantier
  retire), `infra/`, `documents/`, `.claude/`.
- **Étude 04, décision 7** : « SDK Mapbox hors du dépôt public ». Sa table des risques prévoit un
  « SDK en paquet local versionné » et l'essai 1 rejoué à chaque version.
- **Licence du SDK** (`LICENSE` de la 3.2.0, lu le 6 décembre 2026) : un développeur « with a
  current active Mapbox account » peut « use and modify » le logiciel. Aucun droit de
  redistribution n'est accordé, et le code de facturation et de collecte ne se modifie pas.
- **Le dépôt `mapbox/mapbox-unity-sdk` est public** (`gh api`, 6 décembre 2026). Son étiquette
  `v3.2.0` pointe le commit `99aa155f83a620c041a50dbbfeaf655c343aecfa`, avec `package.json` à la
  racine ; la version est publiée le 20 octobre 2026, sans archive jointe. Le README n'indique que
  l'installation « Add package from disk ». Le paquet pèse 164 Mo, dont 518 fichiers C#.
- **Unity Package Manager** (doc 6000.3, fiche `chantier-8-sources-unity-cli-tests.md`) :
  - une dépendance git s'écrit `URL.git#étiquette` ;
  - `packages-lock.json` en garde l'empreinte de commit ;
  - le clone est superficiel et mis en cache dans `%LOCALAPPDATA%\Unity\cache\upm` ;
  - une dépendance `file:` est relative au dossier `Packages` ;
  - un paquet embarqué (`Packages/<nom>`) est modifiable et l'emporte sur le manifeste.
- **Essai 1** : le premier contournement réenregistre l'asset `UniversalRenderPipelineGlobalSettings`
  livré par le SDK, « dans sa copie locale ».
- **Le jeton du SDK.** La fenêtre « Mapbox > Token Configuration » écrit le jeton dans
  `Assets/Resources/Mapbox/MapboxConfiguration.txt`, que `MapboxContext` charge par
  `Resources.Load` (code 3.2.0). Ce fichier finirait dans le dépôt public, et dans l'APK, alors
  que le critère 6 de « MVP fini » (étude 04) veut un APK qui ne contienne aucun jeton Mapbox.
- **Conditions Mapbox §2.9.2** : le SDK doit avoir été publié dans les 12 derniers mois (étude 01).
- **Gros fichiers** : GitHub avertit à 50 Mio et bloque à 100 Mio. Git LFS gratuit offre 10 Gio de
  stockage et 10 Gio de bande passante par mois ; les forks consomment la bande passante du dépôt
  parent ; au dépassement, LFS est coupé jusqu'au mois suivant. Les ressources prévues par l'étude
  03 (§3, « Ressources ») sont un modèle et sa texture, trois shaders, deux polices, le signe et
  l'icône : quelques mégaoctets.

## Options

- **Emplacement** : (a) un dossier neuf `client/` ; (b) le dossier `app/`, une fois Flutter retiré.
- **SDK** :
  - (A) une dépendance git vers le dépôt public de Mapbox, fixée par l'étiquette ;
  - (B) un paquet embarqué `client/Packages/com.mapbox.sdk/`, ignoré par git et posé par un script
    depuis la même étiquette ;
  - (C) une dépendance `file:` vers un dossier hors du dépôt ;
  - (D) un miroir privé.
- **Binaires** : (i) git seul, avec une garde de taille ; (ii) Git LFS.

## Décision

1. **[T] Le projet Unity vit dans `client/`** (`Assets/`, `Packages/`, `ProjectSettings/`), plugin
   Kotlin compris (ADR client-06). `app/` et `client/` ne partagent aucun chemin : le retrait de
   Flutter se fait sans toucher au client.
2. **[T] Ce qui se committe** : `Assets/**` avec chaque `.meta`, `Packages/manifest.json` et
   `Packages/packages-lock.json` (cadrage §13.11, « fichiers de verrouillage commités »), et
   `ProjectSettings/**`. Le projet `dotnet` des tests de domaine aussi (ADR client-03).
3. **[T] Ce qui s'ignore**, sur le gabarit `Unity.gitignore` de github/gitignore, ancré sur
   `client/` :
   - `Library/`, `Temp/`, `Obj/`, `Logs/`, `UserSettings/`, `Build/`, `Builds/`, `MemoryCaptures/`,
     `Recordings/` ;
   - les `*.csproj` et `*.sln` qu'Unity génère à la racine de `client/` ;
   - `*.apk`, `*.aab`, et les dossiers `build/` et `.gradle/` des bibliothèques Android et du
     harnais Gradle ;
   - les dossiers `bin/` et `obj/` du projet `dotnet` de `client/dotnet/` ;
   - **`client/Assets/Resources/Mapbox/MapboxConfiguration.txt` et son `.meta`.** La garde de build
     de l'ADR client-02 refuse en plus de construire si ce fichier existe : un jeton glissé
     ailleurs que dans ce chemin ne doit pas non plus atteindre l'APK.
4. **[T] Sérialisation** : Force Text et Visible Meta Files, les défauts d'Unity 6.3, épinglés par
   un test EditMode. `.gitattributes` :
   - les YAML d'Unity (`*.unity`, `*.prefab`, `*.asset`, `*.mat`, `*.meta`, `*.controller`,
     `*.anim`) en `text eol=lf`, le format qu'Unity écrit, pour éviter les faux changements sous
     `core.autocrlf=true` ;
   - les polices, images et modèles en `binary`.

   La fusion intelligente (UnityYAMLMerge) se règle dans la config git du poste, comme la doc 6.3
   le montre ; elle n'entre pas dans le dépôt.
5. **[T] Pas de Git LFS au MVP**, mais une garde en CI : un fichier ajouté ou modifié de plus de
   2 Mio fait échouer la PR (ADR client-04). LFS imposerait un outil de plus à chaque clone et à
   chaque worktree, et un quota partagé avec les forks qui se coupe au dépassement, pour quelques
   mégaoctets. On y revient si un fichier légitime dépasse le seuil.
6. **[T] Le SDK par l'option A**, sous condition du prototype ci-dessous. Le manifeste porte :

   `"com.mapbox.sdk": "https://github.com/mapbox/mapbox-unity-sdk.git#v3.2.0"`

   - Aucun octet du SDK n'entre dans le dépôt. Le manifeste ne contient qu'une adresse. Chaque
     clone et chaque worktree tire le SDK du dépôt public de Mapbox, puis du cache UPM.
   - **Repli : l'option B**, si le SDK ne compile ni ne se construit sans être modifié. Un
     `just install-sdk` clone l'étiquette en superficiel, vérifie le commit attendu et pose la
     copie dans `client/Packages/`, ignorée par git. Elle pèse 164 Mo par worktree, et le
     contournement 1 s'y applique comme à l'essai.
   - L'option C est écartée : un chemin hors du dépôt diffère d'un poste et d'un worktree à
     l'autre. L'option D aussi : un miroir serait une copie à héberger.
7. **[T] La bonne version, gardée trois fois** :
   - `packages-lock.json` fige le commit (`99aa155f…` attendu) ;
   - l'assembly `Arpendo.Carte`, seule à référencer le SDK, porte un `versionDefines` sur
     `com.mapbox.sdk`, d'expression `[3.2.0,3.2.0]`, qui définit `ARPENDO_MAPBOX`, et une
     `defineConstraints` sur ce symbole : avec une autre version, elle n'est pas compilée ;
   - la build refuse de partir sans `ARPENDO_MAPBOX` (ADR client-02).

   Une montée de version change donc trois lignes ensemble : l'étiquette, l'expression et le
   commit attendu. Elle rejoue l'essai 1 sur téléphone avant de passer.
8. **[T] Le SDK a moins de douze mois.** La 3.2.0 est publiée le 20 octobre 2026 : il faut l'avoir
   remplacée avant le **20 octobre 2027**. Le rappel est un jalon daté, à poser par le chantier 9.

## Conséquences

- **Premier geste du chantier client : le prototype « SDK par URL git ».** Réussi si :
  - un clone neuf et un worktree résolvent le SDK, temps de première résolution mesuré ;
  - le lock contient `99aa155f…` ;
  - le projet compile et se construit en IL2CPP ARM64 sans modifier le SDK, avec le réglage URP
    global propre au projet (`client/Assets/Settings/`), sans réflexion.

  Sinon, on bascule sur le repli B.
- **Question ajoutée pour Mapbox** (étude 04, question 1, qui demande déjà le droit de mettre le
  SDK dans un dépôt public) : référencer le SDK par son URL publique dans un dépôt public, et y
  faire obtenir le SDK par quiconque clone le dépôt.
- La version du SDK suit la règle des douze mois, à la main : rien ne la fait monter seule.
- **Contradiction avec `01-cadrage.md` §1 (rang 1)**, ligne « Cible Android ».
  - Avant : « `minSdk = 26` dans `app/android/app/build.gradle.kts` ».
  - Après : `minSdk` 26 est posé par le script de réglages d'Unity (ADR client-02) et par le
    `build.gradle` des bibliothèques Android de `client/` (ADR client-06).
  - L'API 26 reste ; seul son emplacement change. Amendement par le chantier 9.

## Sources (lues le 6 décembre 2026)

- `LICENSE`, `README.md`, `package.json`, `Editor/MapboxConfigurationWindow.cs`,
  `Runtime/Mapbox/BaseModule/Utilities/Constants.cs` et `Map/MapboxContext.cs` du SDK 3.2.0
  (copie locale, `D:\Downloads\mapbox-unity-sdk-3.2.0`).
- GitHub : `gh api repos/mapbox/mapbox-unity-sdk`, `…/tags`, `…/releases`,
  `…/git/ref/tags/v3.2.0`, `…/contents/?ref=v3.2.0`.
- UPM, dépendances git :
  https://docs.unity.com/en-us/engine/6000.3/manual/packages-list/upm-git-dependencies/upm-git ;
  assembly definitions, format de fichier (`versionDefines`, `defineConstraints`) : doc 6000.3.
- Smart Merge, 6000.3 :
  https://docs.unity.com/en-us/engine/6000.3/manual/get-started/project-configuration/version-control/smart-merge ;
  défauts Force Text et Visible Meta Files :
  https://docs.unity.com/en-us/engine/6000.3/manual/unity-editor/editor-settings-reference/comp-manager-group/class-editor-manager
  et …/class-version-control-settings.
- Gabarit : https://raw.githubusercontent.com/github/gitignore/main/Unity.gitignore.
- GitHub, gros fichiers et LFS :
  https://docs.github.com/en/repositories/working-with-files/managing-large-files/about-large-files-on-github ;
  https://docs.github.com/en/billing/concepts/product-billing/git-lfs.
- `Arpendo-essai-unity/COMPTE-RENDU.md` ; `livrables/01-moteur.md` et `04-architecture-mvp.md`
  (studio).
