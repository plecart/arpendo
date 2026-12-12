# ADR client-08 — Ce que le client Unity impose à la pipeline

**Statut : Accepté** le 7 décembre 2026 · proposé le 6 décembre 2026 · chantier 8, pour le chantier 12 · voie T, sauf deux entrées
à la carte (voie V, tranchées par le mainteneur le 6 décembre 2026).

**Corrigé le** 13 décembre 2026 : statut « Accepté sous réserve du contrat Mapbox » devenu
« Accepté ». La réserve est levée par l'essai 3, en IL2CPP ARM64 sur le Nothing Phone (1) du
mainteneur (`documents/refonte/essais/COMPTE-RENDU-TELEPHONE.md`, `documents/adr/LISEZMOI.md`). Rien
de propre à cet ADR ne reste dû.

## Contexte

- **`.claude/pipeline.config.md`**, relu le 6 décembre 2026.
  - Son profil de stack nomme Dart, Flutter, `mapbox_maps_flutter`, Tracelet et FVM.
  - Ses commandes Flutter : `just l10n`, `test-one-app`, `run`.
  - Ses domaines pointent `app/lib/…`.
  - La ligne « Langue » met le code Dart en français.
- **Skills tiers liés à Flutter ou à Mapbox GL**, inscrits à `skills-lock.json` :
  - 5 `flutter-*` ;
  - `mapbox-flutter-patterns` ;
  - `mapbox-style-patterns` et `mapbox-data-visualization-patterns`, que `CLAUDE.md` réserve au
    style Standard et à une couche `FillLayer` ;
  - `mapbox-style-quality`, qui dépend du serveur MCP DevKit.

  Le SDK pour Unity n'a ni style Standard ni couche GL : la carte est faite de maillages, et les
  hexagones sont un shader (étude 01, étude 03 §1).
- **`CLAUDE.md`**, table « Design et UI » : `design-system` y étend « le thème Dart des jetons ».
  La section « Documentation des bibliothèques » donne context7 en priorité. Or context7 n'indexe
  pas la doc 6000.3 d'Unity : il sert la 6000.6 et un corpus générique (constat du relevé du
  6 décembre 2026).
- **Kit du studio** : cinq agents Unity.
  - `unity-specialist`, qui prescrit les Addressables (« never `Resources.Load()` ») ; l'étude 04
    §4 les sort du MVP.
  - `unity-ui-specialist` : UI Toolkit, UXML et USS.
  - `unity-shader-specialist` : URP, HLSL, Shader Graph, VFX ; l'étude 03 retire VFX et
    post-traitement.
  - `unity-addressables-specialist` et `unity-dots-specialist`.
- **Plugin officiel Unity pour Claude Code** : 35 skills, 0.1.10-beta, Unity Companion License
  (ADR client-02). Il s'installe au niveau de l'utilisateur, donc pour tous ses projets.

## Décision

1. **[T] Le profil de stack** (section « Stack »).
   - **Langages** : C# 9 (Unity), Kotlin (plugins Android), Python 3.13.
   - **Frameworks** :
     - Unity 6.3 LTS, URP, UI Toolkit ;
     - SDK Mapbox pour Unity 3.2.0, par URL git (ADR client-01) ;
     - Sentry pour Unity ;
     - côté serveur, ce que fixent les ADR backend.
   - **Paquets** : UPM, Gradle, NuGet (tests du domaine seulement), `uv`.
   - **Versions, une source chacune** :
     - éditeur : `client/ProjectSettings/ProjectVersion.txt` (6000.3.30f1), installé par
       `unity install` avec le module Android ;
     - SDK .NET : `client/dotnet/global.json` ;
     - outils Android : le wrapper et le `build.gradle.kts` du harnais (ADR client-06).
   - FVM, `.fvmrc` et les lignes Flutter sortent avec `app/`.
2. **[T] Les commandes** (section « Commandes du projet », toutes par `just`) :

   | Commande | Recette | Où |
   |---|---|---|
   | test | `just test` : api, `test-client` (`dotnet test`), `test-android` (`./gradlew test`), pipeline | poste et CI |
   | test ciblé client | `just test-one-client <filtre>` | poste |
   | test ciblé Kotlin | `just test-one-android <filtre>` | poste |
   | **test Unity** | `just test-unity [filtre]` : Unity CLI, EditMode puis PlayMode ; palier 2 si un éditeur Pipeline est ouvert sur ce projet, palier 1 sinon | **poste seul** |
   | lint | `dotnet build -warnaserror` du domaine ; `./gradlew lint` | poste et CI |
   | format:check | `dotnet format --verify-no-changes` | poste et CI |
   | typecheck | compris dans la compilation (`dotnet build`, et `just test-unity` pour le reste) | — |
   | build | `just build-client` : script `Construire.Aab()` (ADR client-02), éditeur fermé sur ce projet | **poste seul** |
   | run | `just run-client` : build, puis `adb install` | **poste seul** |

   `just l10n` et `test-one-app` sortent avec `app/`. Pas de formateur Kotlin au MVP. Les durées
   et les seuils sont dans l'ADR client-03.
3. **[T] Les portes.** Bloquant en CI : le job `client` (ADR client-04), puis lint et format.
   Bloquant avant `gh pr ready`, pour une PR qui touche `client/` hors du domaine : le résumé de
   `just test-unity` dans le plan de test. C'est la seule porte de ce code ; `cycle-pr` (Étapes 3
   et 5) et le `verificateur` doivent l'exiger.
4. **[T] Les domaines** se rangent par dossier de fonction dans chaque assembly
   (`client/Assets/Arpendo/Domaine/Partie/`, `…/Client/Partie/`). Le mapping exact se fixe avec
   le premier code. Les zones sensibles ne changent pas : l'écran assemblé se valide dans
   l'éditeur à 360 × 800, puis sur téléphone, dans les deux modes.
5. **[T] La langue.** Les identifiants C# et Kotlin sont en français, comme le Dart : `Amorce`,
   `Reglages`, `Capture.demarrer`. Les identifiants techniques fixés par le cadrage (tables,
   colonnes, champs JSON) restent en anglais, ainsi que les noms imposés par Unity et Android.
   Les tests sont nommés en français.
6. **[T] Les skills qui sortent** :
   - les 5 `flutter-*` et `mapbox-flutter-patterns` ;
   - `mapbox-style-patterns` et `mapbox-data-visualization-patterns`, dont le seul usage autorisé
     par `CLAUDE.md` n'existe plus dans le SDK pour Unity ;
   - `mapbox-style-quality`, avec le serveur MCP DevKit de `.mcp.json` qui ne sert qu'à lui ;
   - `mapbox-cartography` : la palette et la mise en scène de la carte sont closes (étude 03), et
     un skill ne les choisit pas.

   `mapbox-token-security` reste : la route du jeton reste. `design-system` reste, pour des
   variables USS au lieu d'un thème Dart. `game-ui-ux`, `mobile-design` et
   `design-motion-principles` restent, avec leurs limites actuelles. La table « Design et UI » de
   `CLAUDE.md` est réécrite en ce sens.
7. **[T] La doc Unity se lit à la source.** `CLAUDE.md` ajoute une exception à « context7 en
   priorité » : pour Unity, la doc versionnée https://docs.unity.com/en-us/engine/6000.3/, tant que
   context7 n'indexe pas cette version.
8. **[T] Une règle conditionnelle, `.claude/rules/client-unity.md`** (`paths: client/**`). Elle
   porte :
   - les paliers et les conventions de l'ADR client-02 ;
   - le sous-ensemble NUnit 3.5 (ADR client-03) ;
   - l'absence de texte en dur dans l'UXML (ADR client-07) ;
   - ce que les études ont retiré : Addressables, DOTS, VFX, post-traitement, éclairage.

   Le `developpeur` la reçoit sans rôle de plus.
9. **[V, tranchée par le mainteneur le 6 décembre 2026] Trois agents du kit entrent**, en
   consultants : `unity-ui-specialist`, `unity-shader-specialist` et `unity-specialist`.
   - **[T] Leur forme.** Leur mandat est un avis sans décision, donc Sonnet. Leurs outils sont
     réduits à la lecture et à context7, sans `Write`, `Edit`, `Bash` ni `Agent`. La session les
     appelle et tranche, puis porte leur avis dans le brief du `developpeur` : celui-ci n'a pas
     l'outil `Agent`.
   - **[T] Ce qui est retiré de leur texte avant l'entrée**, parce que les études le contredisent :
     - pour `unity-specialist`, les Addressables (« never `Resources.Load()` », étude 04 §4) et
       l'orientation vers DOTS ; il garde sa règle sur le YAML, qui est aussi celle de l'ADR
       client-02 ;
     - pour `unity-shader-specialist`, Shader Graph, VFX Graph et le post-traitement (étude 03
       §1, ADR client-02) ;
     - pour les trois, tout choix de palette, de police, de durée ou de style : la spec décide
       (`CLAUDE.md`, « Design et UI »).
   - `unity-dots-specialist` et `unity-addressables-specialist` n'entrent pas : quelques milliers
     d'hexagones en quelques maillages n'appellent pas d'ECS, et les Addressables sont hors MVP.
10. **[V, tranchée par le mainteneur le 6 décembre 2026] Le plugin officiel Unity pour Claude Code
    est installé au niveau de l'utilisateur**, par le mainteneur.
    - **[T] Son arbitrage dans `CLAUDE.md`**, sur le modèle de la section « Plugin
      `engineering` ».
      - Le plugin ne publie qu'un skill, `using-unity`, qui renvoie vers 35 références.
      - **Servent** : `unity-cli` et `unity-pipeline`, pour les paliers 1 et 2 ; `create-ui`,
        pour l'UXML et l'USS, sous la spec ; `unity-package-management`.
      - **Écartées**, parce qu'une étude ou un ADR a tranché autrement :
        - `urp-postprocessing` (étude 03) ;
        - `localize-unity-project` (ADR client-07) ;
        - `shader-graph-create-custom-node` (ADR client-02, HLSL) ;
        - `migrate-birp-to-urp` et `new-unity-project` (le projet naît en URP, une fois).
      - Le reste (2D, XR, multijoueur, audio, achats, web) est hors sujet.
    - **[T] Les recettes `just` restent la porte** de `cycle-pr` et de la CI : le plugin informe
      l'agent, il ne remplace pas une commande du projet.
    - **[T] La limite de l'ADR client-02, point 3, prime sur ses skills** : dans l'éditeur du clone
      principal, lecture et tests seulement.

## Conséquences

- **CI** : le job `ci` perd l'installation de Flutter et `just build` ; le job `client` arrive
  (ADR client-04). Dependabot gagne `nuget` et `gradle`, avec NUnit gardé en 3.x.
- **`pr-paralleles`**, provisionnement d'un worktree, geste 2 : `just install-client` fait l'import
  Unity en batch, précédé de `just install-sdk` sous le repli B de l'ADR client-01. Le temps et
  la taille de `Library/` par worktree sont **à mesurer** ; seuil 10 min (ADR client-02). Le nettoyage d'un worktree emporte sa `Library/`.
- **`.gitignore`, `.gitattributes`** et la garde de taille : ADR client-01.
- **`UBIQUITOUS_LANGUAGE.md`** n'a rien à changer : les termes du jeu ne dépendent pas du moteur.
- Contradiction : aucune. `pipeline.config.md` et `CLAUDE.md` ne sont pas des sources de vérité au
  sens de la table « Sources de vérité ».

## Sources (lues le 6 décembre 2026)

- `.claude/pipeline.config.md` ; `CLAUDE.md` ; `skills-lock.json` ; `.github/workflows/ci.yml`.
- `Arpendo-studio/.claude/agents/unity-*.md` (en-têtes et règles relues) ;
  `livrables/03-da-ux.md` §1 et `04-architecture-mvp.md` §4 (studio).
- Plugin Unity pour Claude Code : https://github.com/Unity-Technologies/unity-agent-plugin ;
  https://docs.unity.com/en-us/ai/unity-plugin/claude-code.md (14 octobre 2026).
- Fiches `chantier-8-sources-unity-cli-tests.md` (constat sur context7) et
  `chantier-8-sources-agents-editeur.md`.
