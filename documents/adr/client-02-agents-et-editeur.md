# ADR client-02 — Ce qu'un agent fait dans Unity, et ce qui vit hors du code

**Statut : Accepté** le 7 décembre 2026 · proposé le 6 décembre 2026 · chantier 8 · voie T, sauf l'accès des agents à l'éditeur
ouvert du mainteneur (voie V, tranchée par le mainteneur le 6 décembre 2026).

**Corrigé le** 13 décembre 2026 : statut « Accepté sous réserve du contrat Mapbox » devenu
« Accepté ». La réserve est levée par l'essai 3, en IL2CPP ARM64 sur le Nothing Phone (1) du
mainteneur (`documents/refonte/essais/COMPTE-RENDU-TELEPHONE.md`, `documents/adr/LISEZMOI.md`). Rien
de propre à cet ADR ne reste dû.

**Corrigé le** 14 décembre 2026 : « Décision », point 10, ne vise que ce qu'Unity importe, comme
le contrôle de l'ADR client-04 corrigé le même jour. La décision ne change pas.

**Corrigé le** 31 décembre 2026 : « Décision », point 7, compte aussi le shader du personnage, écrit par #214 selon la
même règle. La décision ne change pas.

## Contexte

- **La pipeline** : tout le développement passe par des agents Claude Code, en TDD, souvent dans
  des worktrees (`cycle-pr`, `pr-paralleles`). Un diff doit se relire, et un test doit tourner
  sans intervention humaine.
- **Précédent mesuré, essai 2** (4 décembre 2026). La build de l'essai a été lancée par un agent en
  mode batch : `Unity.exe -batchmode -quit -projectPath … -executeMethod
  ConstruireCapture.Exporter`. Le script d'éditeur créait la scène, posait les réglages du joueur,
  puis construisait (`Assets/Capture/Editor/ConstruireCapture.cs`).
- **Faits relevés le 6 décembre 2026** (fiche `chantier-8-sources-agents-editeur.md`) :
  - **Mode batch.** « You can't open a project in batch mode while the Editor has the same project
    open ». `-quit` est incompatible avec `-runTests`, et `-executeMethod` rend 1 sur une exception.
  - **Unity CLI**, officiel et gratuit : version 1.1.0 du 25 novembre 2026. Il sert à installer un
    éditeur et ses modules, ce que le CLI du Hub 4 ne fait plus. Ses commandes :
    - `build` passe par l'éditeur déjà ouvert depuis la beta.16 ;
    - `test` lance son propre éditeur batch et rend 6 si le projet est déjà ouvert (codes : 0 vert,
      8 échecs, 14 délai dépassé) ; il écrit un rapport NUnit XML ;
    - `open --batchmode --until-ready` lance un éditeur sans fenêtre, à piloter ensuite.
  - **Paquet `com.unity.pipeline`** (1.0.1 du 20 novembre 2026, Unity 6.0 et plus). Il expose
    l'éditeur ouvert sur 127.0.0.1 seulement, derrière un jeton tiré à chaque démarrage et rangé
    dans `Library/`. Ses commandes : recompiler, lancer les tests, lire la console, créer ou
    modifier scènes, GameObjects, prefabs et assets. `script eval` compile et exécute du C#
    arbitraire.
  - **Plugin officiel Unity pour Claude Code** (`Unity-Technologies/unity-agent-plugin`,
    0.1.10-beta, Unity Companion License, 35 skills). Il pilote le CLI et Pipeline. Sa règle :
    « When an Editor is available, drive it instead of hand-editing scene or asset files. »
  - **Le serveur MCP de `com.unity.ai.assistant` est déprécié** au profit du CLI (note Unity du
    6 novembre 2026).
  - **Ponts communautaires** : CoplayDev/unity-mcp (MIT, v10.3.0) et IvanMurzak/Unity-MCP
    (Apache-2.0, 2.0.1) exposent tests, console, scènes, prefabs et exécution de code. Coplay
    écoute en HTTP local sans authentification lue ; le mode local d'IvanMurzak n'en a aucune par
    défaut.
  - **Fichiers d'Unity.** Scènes et prefabs sont du YAML d'Unity, liés par `fileID` et par le
    `guid` du `.meta` voisin. Pour l'interface : « If you prefer to define your UI in a text file,
    you can edit the UXML ». UI Builder est l'une de trois voies, pas une obligation (doc 6000.3).
  - **Kit du studio**, `unity-specialist` : ne jamais éditer à la main le YAML d'une scène, d'un
    prefab ou d'un asset quand un éditeur est joignable.

## Ce qu'un agent peut faire, par palier

| Palier | Ce qu'il faut | Ce que l'agent fait |
|---|---|---|
| **0 — sans éditeur** | rien | écrire C#, asmdef, UXML, USS, shaders HLSL, Kotlin, Gradle, `manifest.json` ; lancer `dotnet test` (domaine) et `./gradlew test` (plugin) |
| **1 — éditeur batch** | le projet fermé ailleurs | importer (`.meta` neufs), compiler tout le projet, tests EditMode et PlayMode, scripts d'éditeur rejouables (`-executeMethod`), build de l'AAB |
| **2 — éditeur piloté** | un éditeur ouvert avec Pipeline, fenêtré ou sans fenêtre | recompiler et tester sans redémarrer, lire la console, modifier scènes et prefabs par l'éditeur |
| **Humain** | le mainteneur | validation visuelle (zone sensible) ; essais sur téléphone (TalkBack, GPS, batterie, 72 h) ; signature et Play Console ; comptes Unity et Mapbox ; installation de l'éditeur et licence |

## Options pour piloter l'éditeur

1. **Mode batch seul** (palier 1).
2. **Unity CLI et paquet Pipeline**, officiels (paliers 1 et 2).
3. **Un pont MCP communautaire.**
4. **Le serveur MCP d'Unity AI Assistant.**

## Décision

1. **[T] Option 2.** Le Unity CLI est la seule porte des paliers 1 et 2, derrière des recettes
   `just` (ADR client-08). Le paquet Pipeline entre dans le manifeste du projet. Les options 3 et 4
   sont écartées :
   - l'option 3 est un code tiers avec exécution de C# et un port local sans authentification,
     alors qu'une voie officielle et authentifiée existe ;
   - l'option 4 est dépréciée.
2. **[T] Chaque agent travaille dans son worktree**, qui est un projet Unity à part, avec sa
   `Library/`. Il y ouvre au besoin son propre éditeur sans fenêtre (`unity open --batchmode
   --until-ready`) et le pilote au palier 2. Le verrou du mode batch porte sur le projet ouvert :
   l'éditeur du mainteneur, sur le clone principal, ne doit donc pas bloquer un agent dans son
   worktree. **À vérifier au premier PR** : la doc ne le dit que pour « the same project ».
3. **[V, tranchée par le mainteneur le 6 décembre 2026] L'éditeur ouvert du mainteneur** : un
   agent peut y lire la console et y lancer les tests, mais n'y modifie ni scène ni asset. Les
   modifications se font dans son worktree.
4. **[T] Conventions : la logique est du C#, l'éditeur ne porte que des assemblages.**
   1. **Toute règle, tout état et toute décision** vivent dans `Arpendo.Domaine`, une assembly
      sans référence au moteur (`noEngineReferences`). C'est le compilateur qui le garantit
      (ADR client-03).
   2. **Les MonoBehaviours sont minces** : cycle de vie, entrées et rendu, puis délégation au
      domaine. Une seule racine de composition, `Amorce`, construit le graphe en code. Aucun
      `UnityEvent` câblé dans l'inspecteur.
   3. **Une seule scène**, `Jeu.unity`. Les cinq écrans de la spec UX (§2) sont des vues UI Toolkit
      dans un seul `UIDocument`, pas des scènes. Elle contient la caméra et la racine (`Amorce`,
      `UIDocument`). Un test EditMode épingle cette liste : noms et types de composants. La
      carte du SDK n'y est pas : `Arpendo.Carte` la crée au chargement quand le SDK est présent,
      sinon `Amorce` prend `CarteAbsente` (ADR client-03). Ainsi la scène s'ouvre et le projet
      compile sans le SDK.
   4. **Les champs sérialisés ne référencent que des assets** : UXML, USS, matériaux, maillages,
      `PanelSettings`. Aucune valeur de réglage ne vit dans une scène : durées, seuils et couleurs
      sont dans le code, recopiés de la spec.
   5. **Prefabs** : seulement ce qui assemble un visuel, d'abord le marqueur (modèle et matériau).
      Ni variante, ni imbrication porteuse de logique. Les hexagones sont des maillages construits
      en code.
   6. **Interface** : UXML et USS écrits comme du texte. UI Builder reste un outil du mainteneur.
   7. **Shaders** : les trois shaders unlit de l'étude 03, et celui du personnage, en HLSL pour l'URP,
      en fichiers `.shader` courts et relisibles, sans Shader Graph.
   8. **Réglages du projet** (joueur, Android, graphismes, URP) : posés par un script d'éditeur,
      `Reglages.Appliquer()`, rejoué en batch comme à l'essai 2, et épinglés par des tests
      EditMode. Le YAML de `ProjectSettings/` en est la conséquence, pas la source.
   9. **Jamais d'édition à la main du YAML d'Unity** (`.unity`, `.prefab`, `.asset`, `.mat`,
      `.meta`). Une modification passe par l'éditeur (palier 2), par un script d'éditeur
      (palier 1) ou par le mainteneur. Un `.meta` ne s'invente pas.
   10. **Tout fichier ajouté sous `Assets/` qu'Unity importe se committe avec son `.meta`**,
       produit par un import ; ce qu'il n'importe pas, et le contenu d'un dossier `.androidlib`,
       n'en a pas. La CI vérifie les paires et ces exemptions (ADR client-04, « Décision »,
       point 1) : un `.meta` absent ferait tirer à chaque clone un
       `guid` différent, et casserait les références.
   11. **La build ne part que d'un script**, `Construire.Aab()`. Il refuse si `ARPENDO_MAPBOX` n'est
       pas défini, ou si `Assets/Resources/Mapbox/MapboxConfiguration.txt` existe (ADR client-01).

## Conséquences

- **Ce qui reste manuel, par construction** : regarder l'écran et tenir le téléphone. Tout le reste
  a une commande. La validation visuelle de `.claude/rules/contraintes.md` (« Points d'arrêt
  humains ») s'applique à l'écran assemblé, sur l'éditeur ou sur le téléphone.
- **À mesurer au premier PR du client**, chacun avec son seuil :
  - premier import d'un worktree : moins de 10 min ;
  - `just test-unity` en batch, à chaud : moins de 3 min ;
  - une recompilation et les tests EditMode au palier 2 : moins de 30 s.

  Si le palier 2 tient son seuil, il devient la boucle des tests Unity (ADR client-03).
- **Ce que le Unity CLI change à l'installation** : l'éditeur 6000.3.30f1 et son module Android
  s'installent par `unity install`. Le CLI du Hub 4 n'a plus de mode sans interface. La version
  attendue est celle de `client/ProjectSettings/ProjectVersion.txt`.
- **Plugin officiel Unity pour Claude Code** : installé au niveau de l'utilisateur, sur décision du
  mainteneur (ADR client-08). Sa règle, piloter l'éditeur plutôt qu'éditer le YAML, est celle du
  point 4.9. La limite du point 3 s'y ajoute : dans l'éditeur du clone principal, lecture et tests
  seulement.
- Le paquet Pipeline exécute du C# arbitraire dans l'éditeur. Ce n'est pas un pouvoir de plus : un
  agent écrit déjà du C# que l'éditeur compile. La porte reste locale, authentifiée par un jeton
  lisible par l'utilisateur seul.

## Sources (lues le 6 décembre 2026)

- Arguments de ligne de commande, 6000.3 :
  https://docs.unity.com/en-us/engine/6000.3/manual/unity-editor/command-line-arguments/editor.
- Unity CLI : https://docs.unity.com/en-us/unity-cli/use-unity-cli.md (3 décembre 2026) ; notes de
  version de novembre 2026 ; https://docs.unity.com/en-us/unity-cli/replace-mcp-server-unity-cli.md
  (6 novembre 2026) ; codes de sortie et `build-run-test.md` du dépôt
  https://github.com/Unity-Technologies/unity-agent-plugin.
- Paquet Pipeline : https://packages.unity.com/com.unity.pipeline ;
  https://docs.unity3d.com/Packages/com.unity.pipeline@1.0/manual/connectivity.html.
- Format des scènes :
  https://docs.unity.com/en-us/engine/6000.3/manual/working-with-scenes/text-scene-format/format-description ;
  flux UI Toolkit :
  https://docs.unity.com/en-us/engine/6000.3/manual/uitoolkits/uielements/uie-simple-ui-toolkit-workflow.
- Ponts communautaires : https://coplaydev.github.io/unity-mcp/reference/tools ;
  https://github.com/IvanMurzak/Unity-MCP.
- `Arpendo-essai-unity/capture/projet/Assets/Capture/Editor/ConstruireCapture.cs` ;
  `Arpendo-studio/.claude/agents/unity-specialist.md`, « Scene, Prefab and Asset Files ».
- Méthode : les pages ont été lues par un outil qui en rend un résumé ; les citations sont
  rapportées, pas relues mot à mot.
