# ADR client-04 — Ce que la CI vérifie du client

**Statut : Accepté** le 7 décembre 2026 · proposé le 6 décembre 2026 · chantier 8 · voie T.

**Corrigé le** 13 décembre 2026 : statut « Accepté sous réserve du contrat Mapbox » devenu
« Accepté ». La réserve est levée par l'essai 3, en IL2CPP ARM64 sur le Nothing Phone (1) du
mainteneur (`documents/refonte/essais/COMPTE-RENDU-TELEPHONE.md`, `documents/adr/LISEZMOI.md`). Rien
de propre à cet ADR ne reste dû.

**Corrigé le** 14 décembre 2026 : la population du contrôle des `.meta` (« Décision », point 1)
est celle qu'Unity importe, mesurée par la garde de la PR #172 : les dossiers en sont, les
« Hidden assets » de son manuel 6000.3 n'en sont pas, et un `.meta` suivi dans un `.androidlib`
est refusé. La décision, une garde des `.meta` en CI, ne change pas.

## Contexte

- **Étude 04, décision 7** (statuée le 5 décembre 2026) : « AAB construit en local, SDK Mapbox hors
  du dépôt public. La CI ne construit que le backend. » Le motif est la licence du SDK, qui ne
  permet pas de le copier dans un dépôt public (ADR client-01).
- **La CI actuelle** (`.github/workflows/ci.yml`) a trois jobs sur `ubuntu-latest` : `ci` (Python,
  et Flutter par `just`), `image` et `auteurs`. Le dépôt est public.
- **Ce que l'ADR client-03 rend possible** : la logique du client vit dans une assembly sans
  référence au moteur (`noEngineReferences`), compilée et testée aussi par `dotnet test`, hors
  d'Unity. Le plugin Kotlin se teste sur la JVM par Gradle (ADR client-06).
- **Faits relevés le 6 décembre 2026** (fiche `chantier-8-sources-ci-licence.md`) :
  - **Licence Personal.** La documentation d'Unity dit des procédures d'activation en ligne de
    commande : « don't apply to Unity Personal. To activate a license for Unity Personal, log in to
    the Unity Hub. » L'activation manuelle par fichier `.ulf` ne prend pas Personal en charge non
    plus ; `-serial` est réservé à Pro.
  - **Conditions.** Les Unity Software Additional Terms, mises à jour le 16 novembre 2026, disent :
    « You may not use Unity Build Server with the Unity Personal tier ». Leur §2.8 limite l'éditeur
    à un ordinateur par siège et son exécution sur un serveur distant par un tiers. Elles ne nomment
    pas la CI : qu'un runner GitHub soit un « Build Server » n'est pas tranché par le texte.
  - **GameCI** (source secondaire) fait tourner Unity Personal en CI avec trois secrets : le `.ulf`
    tiré du Hub, l'adresse et le mot de passe du compte Unity. Ses images `unityci/editor` pour
    6000.3.30f1 pèsent 5,36 Go (`base`) et 8,80 Go (`android`) sur Docker Hub.
  - **Unity Build Automation** a un palier gratuit depuis le 1er mars 2026 : 100 min Linux et
    200 min Windows par mois. Au-delà, l'accès est bloqué jusqu'à l'ajout d'une carte.
  - **GitHub Actions** : les runners standard sont gratuits pour un dépôt public. L'image
    ubuntu-24.04 (20261129.29.1) porte les SDK .NET 8 à 11, le JDK 17 par défaut, le SDK Android et
    Gradle : rien à installer pour `dotnet test` ni pour Gradle.

## Options

1. **La CI ne voit pas le client**, comme l'écrit l'étude 04.
2. **La CI teste ce qui ne dépend ni d'Unity ni du SDK** : `dotnet test` sur l'assembly de domaine
   et ses tests, Gradle sur les tests JVM du plugin Kotlin, et deux contrôles de dépôt (ADR
   client-01 et client-02). Ni Unity, ni licence, ni SDK Mapbox.
3. **Unity dans la CI par GameCI**, avec la licence Personal du mainteneur en secrets, pour les
   tests EditMode.
4. **Unity Build Automation** pour la compilation et les tests Unity.

## Décision

**[T] Option 2 : un job `client`, sans Unity.**

1. **Il lance, par `just` :**
   - les tests de domaine (`dotnet test`, ADR client-03) ;
   - les tests JVM du plugin (`./gradlew test` dans le harnais de l'ADR client-06) ;
   - le contrôle des `.meta` : tout fichier et tout dossier qu'Unity importe sous `client/Assets/`
     ont leur `.meta`, et tout `.meta` a son fichier ou son dossier (ADR client-02). Ce qu'Unity
     n'importe pas — les « Hidden assets » de son manuel 6000.3, dont la garde
     `.github/scripts/gardes.py` tient la liste — n'en a pas. Le contenu d'un dossier `.androidlib`
     non plus : Unity ne pose qu'un `.meta`, celui du dossier (ADR client-06), et un `.meta` suivi
     à l'intérieur est refusé ;
   - la garde de taille des fichiers ajoutés (ADR client-01).
2. **Il suit le gabarit des jobs existants** : pas de run sur une draft, tête extraite puis
   fusion explicite du trunk par l'ancre `*fusion`.
3. **Ce que l'option 2 n'est pas** : une construction du client. Elle ne compile ni le code qui
   référence UnityEngine ni l'adaptateur du SDK, ne produit ni APK ni AAB et ne télécharge pas le
   SDK. Elle précise la décision 7 de l'étude 04 sans la contredire : le motif de celle-ci, garder
   le SDK hors du dépôt et de la CI, est entier.

**Pourquoi pas les options 3 et 4.**
- **Option 3.** La seule voie qui la rend possible n'est pas celle qu'Unity documente pour Personal.
  Elle demande de confier à GitHub le mot de passe du compte Unity, et elle laisse ouverte la
  question du « Build Server » sous Personal. Elle coûterait aussi une image de plusieurs gigaoctets
  par run. Le gain, compiler l'adaptateur et les MonoBehaviours, ne vaut pas ce doute pour un
  dépôt public.
- **Option 4.** 100 minutes Linux par mois ne couvrent que quelques runs, chacun ouvrant un projet
  Unity complet (durée **à mesurer**). Elle reste la voie propre si une build hébergée devient
  nécessaire un jour : la licence n'y est pas en doute, et le SDK s'y obtient par la même URL git
  qu'en local (ADR client-01). Hors MVP.

## Conséquences

- **Vérifié en CI** : la logique de jeu, le parseur SSE, la classification des erreurs, le filtrage
  Sentry, les tables de cas partagées avec le serveur (ADR client-03) ; la logique JVM du plugin ;
  l'intégrité des `.meta`.
- **Vérifié seulement sur le poste** : la compilation de `Arpendo.Client`, `Arpendo.Carte` et des
  scripts d'éditeur ; les tests EditMode et PlayMode ; l'adaptateur du SDK ; la build IL2CPP ; le
  pont C# et Kotlin ; tout comportement sur appareil. `cycle-pr` doit donc exiger, pour une PR qui
  touche `client/` hors du domaine, le compte rendu de `just test-unity` dans son plan de test
  avant `gh pr ready` (ADR client-08). C'est la seule porte de ce code : la CI ne le voit pas.
- **Coût** : 0 €. Durée du job **à mesurer** ; on attend une à trois minutes, restauration NuGet et
  Gradle comprises.
- **Dépendances** : Dependabot gagne les écosystèmes `nuget` et `gradle`. NUnit reste en 3.x, car
  le Test Framework d'Unity repose sur un NUnit 3.5 modifié (ADR client-03). Le refus de la 4.x
  s'écrit en règle `ignore`, sur le modèle de `taille-pr.md` (« Refuser une PR de bot »).
- **Contradiction** : aucune nouvelle. La publication par la CI (cadrage §13.0, schéma « Tag →
  release → piste interne Play », et §14.1) est déjà contredite par l'étude 04, décision 7.

## Sources (lues le 6 décembre 2026)

- Unity, gestion de licence :
  https://docs.unity.com/en-us/engine/current/manual/get-started/install-and-upgrade/licenses-and-activation/managing-your-unity-license
  et activation manuelle :
  https://docs.unity.com/en-us/engine/current/manual/get-started/install-and-upgrade/licenses-and-activation/manual-license-activation/manual-activation-cmd-win.
- Unity Software Additional Terms, mises à jour le 16 novembre 2026 :
  https://unity.com/legal/terms-of-service/software. La fin du texte n'a pas été lue.
- GameCI (secondaire) : https://game.ci/docs/github/activation,
  https://game.ci/docs/github/test-runner ; Docker Hub, `unityci/editor`, étiquettes 6000.3.
- Unity Build Automation : https://unity.com/products/pricing-updates ;
  https://docs.unity.com/en-us/devops/pricing/free-plan.
- GitHub Actions : https://docs.github.com/en/billing/concepts/product-billing/github-actions ;
  image ubuntu-24.04 :
  https://raw.githubusercontent.com/actions/runner-images/main/images/ubuntu/Ubuntu2404-Readme.md.
- `livrables/04-architecture-mvp.md` (studio), décision 7.
- Méthode : les pages ont été lues par un outil qui en rend un résumé ; les citations sont
  rapportées, pas relues mot à mot.
