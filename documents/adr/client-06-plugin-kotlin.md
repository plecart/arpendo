# ADR client-06 — Le plugin Kotlin dans le dépôt : où, comment il se construit et se teste

**Statut : Accepté** le 7 décembre 2026 · proposé le 6 décembre 2026 · chantier 8 · voie T.

**Corrigé le** 13 décembre 2026 : statut « Accepté sous réserve du contrat Mapbox » devenu
« Accepté ». La réserve est levée par l'essai 3, en IL2CPP ARM64 sur le Nothing Phone (1) du
mainteneur (`documents/refonte/essais/COMPTE-RENDU-TELEPHONE.md`, `documents/adr/LISEZMOI.md`). La
capture y a tenu 47 h app fermée. Le point « h3-java trouve sa bibliothèque native sur la JVM de
test et sur ARM64 » de « Conséquences » a sa réponse : sur le téléphone, `H3Core.newInstance()`
échoue, l'empaquetage d'Android écartant la bibliothèque du jar ; le contournement — la bibliothèque
extraite du jar par une tâche Gradle, chargée par `newSystemInstance()` — est porté par #156. La
remontée des plantages de `:capture` dans Sentry reste ouverte.

**Corrigé le** 13 décembre 2026 : `Pont.androidlib` naît avec son premier contenu, dans la première
PR qui y écrit, le lot client de #154 ou #157 s'il passe au candidat OkHttp ; #156 ne crée que
`Capture.androidlib` (décision 1 de #156, tranchée par le mainteneur). Jusque-là, le harnais
n'inclut que `:capture`, et le point « le harnais construit et teste les deux modules » de
« Conséquences » se vérifie à la PR qui crée `Pont`. La décision ne change pas : deux
bibliothèques, un harnais, l'option 3.

## Contexte

- **Essai 2** (`Arpendo-essai-unity/COMPTE-RENDU-CAPTURE.md`, relu le 6 décembre 2026).
  - Le plugin est un dossier `CaptureGps.androidlib` sous `Assets/Plugins/Android/` : un
    `build.gradle` Groovy (`apply plugin: 'com.android.library'`, `compileSdk 36`, `minSdk 26`,
    Java 17), un manifeste, et 4 fichiers Kotlin, 357 lignes, sans classe Unity. Il est construit
    par l'export Gradle d'Unity.
  - Unity ne pose qu'un `.meta`, celui du dossier ; les fichiers du dedans n'en ont pas.
  - Contournement : `gradleTemplate.properties` remet `android.builtInKotlin=true`, car Unity écrit
    `false` et le plugin Kotlin classique échoue avec AGP 9.1.1.
  - Aucun test : le code n'était exécuté que par l'APK.
- **Unity 6000.3.26f1 et suivantes** livrent Gradle 9.3.1, AGP 9.1.1, le JDK 17 et le NDK r27c
  (page « Gradle version compatibility », lue le 6 décembre 2026). La doc Android donne Kotlin
  intégré par défaut depuis AGP 9.0, en KGP 2.2.10 pour AGP 9.0 à 9.5, la version mesurée à
  l'essai.
- **ADR backend-11** : deux rôles en Kotlin.
  - Dans le **processus Unity** : Credential Manager, le relais `Messenger` vers `:capture`, la
    lecture de `uiMode`, `ANIMATOR_DURATION_SCALE` et des autorisations.
  - Dans **`:capture`** : le service de premier plan, la file des lots, le calcul H3, les routes
    `/v1/auth/*` et le magasin du jeton de rafraîchissement.
  - « La classe qui garde le jeton n'existe que dans le module de `:capture`. »
- **La CI** a un JDK 17 et le SDK Android sans rien installer (ADR client-04).

## Options

1. **Des `.androidlib` sous `Assets/`, construits par Unity seulement** (comme l'essai) : aucun
   test hors d'un export Unity.
2. **Un projet Gradle autonome qui produit des AAR**, copiés dans `Assets/` : un binaire de plus
   dans le dépôt ou une étape de copie, et des dépendances transitives qu'Unity ne résout pas
   seul.
3. **Les `.androidlib` restent la source, et un petit harnais Gradle les inclut** comme modules
   pour les tests JVM, sans Unity.

## Décision

**[T] Option 3.**

1. **Deux bibliothèques, deux processus**, sous `client/Assets/Plugins/Android/` :
   - `Capture.androidlib`, pour `:capture` : service, récepteur de démarrage, file, lots, H3,
     client HTTP d'authentification, magasin du jeton ;
   - `Pont.androidlib`, pour le processus Unity : Credential Manager, relais `Messenger`, lectures
     système, et, si les prototypes y conduisent, le client SSE de repli (OkHttp) et le repli
     natif de saisie (ADR client-05).

   `Pont` ne dépend pas de `Capture`. Le jeton de rafraîchissement est hors d'atteinte du
   processus Unity par la structure même, comme le veut l'ADR backend-11. Chaque bibliothèque
   déclare ses dépendances Maven (h3-java, OkHttp, `androidx.credentials`) dans son
   `build.gradle` : l'export d'Unity les résout comme le harnais.
2. **Le harnais, `client/android/`**, hors d'`Assets/`, qu'Unity ignore. Il ne contient que :
   - `settings.gradle.kts`, qui inclut `:capture` et `:pont` par leur dossier `.androidlib` ;
   - un `build.gradle.kts` racine, qui déclare AGP sans l'appliquer ;
   - le wrapper Gradle et `gradle.properties` (`android.builtInKotlin=true`).

   Les `build.gradle` des modules ne déclarent aucune version d'outil : ils reçoivent celles
   d'Unity à l'export, et celles du harnais en test.
3. **Les tests sont des tests JVM** (`src/test/kotlin` de chaque module), lancés par `./gradlew
   test`, en local comme en CI. Ils couvrent la logique :
   - la file : ordre, identifiant idempotent, rejeu sans double ;
   - le découpage en lots : 300 points, 64 Kio ;
   - le décalage d'horloge `d` ;
   - la machine du rafraîchissement : réponses 200, 401, 403, 429, 5xx et 426 de l'ADR backend-11 ;
   - l'espacement de 1 s à 30 s ;
   - la cellule H3 ;
   - les états du texte de la notification.

   Les classes du système (service, `LocationManager`, Keystore, `Messenger`) restent minces. Elles
   se vérifient sur téléphone, par la liste de contrôle de la synthèse.
4. **L'alignement sur Unity : une valeur, un endroit, un test.**
   - **Outils.** Le harnais épingle les versions de la page de compatibilité d'Unity pour
     6000.3.30f1 : Gradle 9.3.1, AGP 9.1.1, JDK 17. Changer d'éditeur, c'est relire cette page et
     changer ces trois lignes dans le même commit que `ProjectVersion.txt`. Kotlin suit AGP par
     construction (Kotlin intégré).
   - **SDK Android.** `minSdk 26` et `compileSdk 36` des modules sont épinglés, avec les réglages
     du joueur posés par `Reglages.Appliquer()`, par un test EditMode qui lit les deux sources
     (ADR client-02).
   - **Contrats entre langages**, dans `contrats/pont.json` :
     - les codes `what` et les clés de `Bundle` du `Messenger`, entre `Pont` et `Capture` ;
     - les noms de méthodes et de rappels que le C# appelle par `AndroidJavaObject` et
       `AndroidJavaProxy`.

     Un test JVM de chaque module et un test du domaine C# vérifient leurs constantes contre ce
     fichier. Ces appels sont des chaînes : sans table, une faute de frappe ne se verrait que sur
     le téléphone.
   - **Version de l'app** : le plugin est construit dans le même export Gradle que le reste, sous le
     même `versionCode`. Aucun versionnage propre.

## Conséquences

- **Commandes** : `just test-android` et `just test-one-android <filtre>` (ADR client-08).
- **À vérifier au premier PR** :
  - le harnais construit et teste les deux modules ;
  - l'export Unity les construit sans `.meta` dans les dossiers, avec leurs dépendances Maven ;
  - h3-java trouve sa bibliothèque native sur la JVM de test et sur ARM64.
- **Toujours ouvert, hérité de l'étude 04 (question 5)** : le SDK Sentry du processus Unity
  remonte-t-il les plantages de `:capture` ? À vérifier à l'intégration.
- **Contradiction** : aucune nouvelle. Le remplacement de Tracelet par un plugin maison (cadrage
  §13.2) est déjà relevé par l'étude 01.

## Sources (lues le 6 décembre 2026)

- `Arpendo-essai-unity/capture/projet/Assets/Plugins/Android/CaptureGps.androidlib/` (build.gradle,
  manifeste, sources) et `gradleTemplate.properties`.
- Unity, compatibilité Gradle, 6000.3 :
  https://docs.unity.com/en-us/engine/6000.3/manual/android/… (« Gradle version compatibility »),
  relevé dans la fiche `chantier-8-sources-unity-cli-tests.md`.
- Android, Kotlin intégré : https://developer.android.com/build/migrate-to-built-in-kotlin.
- `backend-11-client-deux-processus.md` ; `livrables/04-architecture-mvp.md` §1 et question 5
  (studio).
- Les pages Unity sur les `.androidlib` et les `.aar` n'ont été lues qu'en extraits de recherche :
  le comportement « un seul `.meta` » vient de l'essai 2, pas de la doc.
