# ADR client-03 — Les tests du client et la boucle TDD

**Statut : Accepté** le 7 décembre 2026 · points 5 (sa portée) et 6 remplacés par l'ADR client-09 le 13 décembre 2026 · proposé le 6 décembre 2026 · chantier 8 · voie T.

**Corrigé le** 13 décembre 2026 : statut « Accepté sous réserve du contrat Mapbox » devenu
« Accepté ». La réserve est levée par l'essai 3, en IL2CPP ARM64 sur le Nothing Phone (1) du
mainteneur (`documents/refonte/essais/COMPTE-RENDU-TELEPHONE.md`, `documents/adr/LISEZMOI.md`). Rien
de propre à cet ADR ne reste dû.

**Corrigé le** 13 décembre 2026 : la portée du point 5 et le point 6 sont remplacés par l'ADR client-09
(niveaux d'exigence des tests) ; renvois ajoutés aux deux points.

**Corrigé le** 31 décembre 2026 (PR #283) : « Conséquences », « Réglages de test » : l'option est
activée. L'entrée en Play Mode passe de 2,9 s à 0,3 s (médianes de 12) ; la scène se recharge
toujours ; `EtatsStatiquesTests` tient la remise à zéro des états statiques.

## Contexte

- **`cycle-pr`** fait tourner une boucle test rouge, test vert, sur une cible unique (`just
  test-one…`), puis la suite complète avant chaque commit. Un test lent ralentit chaque pas.
- **Unity 6.3** (fiche `chantier-8-sources-unity-cli-tests.md`, lue le 6 décembre 2026) :
  - C# 9.0 par Roslyn, profil .NET Standard 2.1 par défaut ; 6000.3 reste sur Mono ;
  - le Test Framework est un paquet cœur, série 1.6, et « currently uses a custom version of NUnit
    based on version 3.5 » ;
  - `[Test]` est du NUnit simple ; `[UnityTest]` tourne en coroutine en PlayMode ;
  - une assembly de test se déclare par asmdef ; `-testPlatform` vaut EditMode, PlayMode ou une
    cible de build ;
  - un asmdef peut interdire les références au moteur (`noEngineReferences`), et n'être compilé
    que si ses symboles sont définis (`defineConstraints`, `versionDefines`).
- **Ce qui ralentit un test Unity** : l'éditeur doit démarrer, importer et compiler (palier 1 de
  l'ADR client-02), ou être déjà ouvert (palier 2). Aucune durée officielle n'est publiée.
- **Le SDK Mapbox** est absent de la CI et peut manquer sur un clone neuf (ADR client-01).
- **ADR backend-02** : la règle de capture s'écrit deux fois, en C# pour l'affichage immédiat et
  en Python, qui fait autorité. « Une table de cas partagée … lue par les deux suites de tests,
  garde les deux écritures alignées. »

## Options

1. **Tout tester dans Unity** (EditMode et PlayMode), en batch ou dans un éditeur ouvert.
2. **Séparer un noyau C# pur, testé par `dotnet test`**, et ne garder à Unity que ce qui en
   dépend.

## Décision

**[T] Option 2 : quatre assemblies, chacune testée là où elle peut l'être.**

| Assembly (`client/Assets/Arpendo/…`) | Contenu | Tests | Où ils tournent |
|---|---|---|---|
| `Arpendo.Domaine`, `noEngineReferences` | Règle de capture locale (cadrage §4.2), état des tuiles et des verrous, parseur SSE, contrat REST (classification 401, 403, 426, 429 avec `Retry-After`, 5xx, espacement), bandeau et ses priorités, filtrage des événements Sentry, table des textes | `Arpendo.Domaine.Tests`, NUnit | `dotnet test` (poste et CI) **et** Unity EditMode |
| `Arpendo.Client` | MonoBehaviours, racine `Amorce`, transport `UnityWebRequest`, vues UI Toolkit, maillages des hexagones, pont Android | EditMode et PlayMode | Unity, poste seul |
| `Arpendo.Carte`, `defineConstraints: ARPENDO_MAPBOX` | Adaptateur du SDK : source de tuiles qui relit le jeton, cache en mémoire, matériaux du bâti | PlayMode, même contrainte | Unity, poste seul, SDK présent |
| `Arpendo.Editeur` | `Reglages`, `Construire`, vérification de la scène | EditMode | Unity, poste seul |

1. **Le noyau se compile deux fois, sans copie.** `client/dotnet/` porte un `global.json`, qui
   épingle le SDK .NET 10, et deux projets :
   - `Arpendo.Domaine.csproj` cible `netstandard2.1`, en `LangVersion` 9.0, comme Unity. Il inclut
     les `.cs` de `Assets/Arpendo/Domaine/` ;
   - `Arpendo.Domaine.Tests.csproj` cible `net10.0`, avec NUnit 3.x. Il inclut les `.cs` de
     `Assets/Arpendo/Domaine.Tests/`.

   Unity ignore ce dossier, hors d'`Assets/`. Le même fichier de test tourne dans les deux
   exécuteurs.
2. **Les tests s'en tiennent à NUnit 3.5** : `[Test]`, `[TestCase]`, `[TestCaseSource]`,
   `Assert.That` et ses contraintes, `Assert.Throws`. Un test qui sort de ce sous-ensemble ne
   compile plus dans Unity, et `just test-unity` le voit. Le projet `dotnet` reste en NUnit 3.x,
   la série de la base d'Unity.
3. **Le SDK est isolé derrière une interface.**
   - `Arpendo.Client` définit `ICarte` : centrer, convertir une coordonnée en position monde,
     signaler un changement de vue. Elle ne connaît aucun type Mapbox.
   - `Arpendo.Carte` l'implémente et s'enregistre au chargement
     (`RuntimeInitializeOnLoadMethod`).
   - Sans le SDK, `Amorce` prend `CarteAbsente`, un plan uni. Le projet compile, les tests du
     client tournent sur un faux `ICarte`, et l'interface se travaille dans l'éditeur sans jeton.
4. **Tables de cas partagées, dans `contrats/` à la racine** : la règle de capture, avec positions
   et résultats attendus (ADR backend-02) ; les messages du pont Kotlin (ADR client-06). Elles sont
   lues par `pytest`, `dotnet test` et Gradle. Une table modifiée rougit chez tous ceux qu'elle
   contredit.
5. **La boucle de `cycle-pr`** *(sa portée : ADR client-09, « Décision »)* :

   | Pas | Commande | Durée attendue, **à mesurer** |
   |---|---|---|
   | Rouge et vert, domaine | `just test-one-client <filtre>` → `dotnet test --filter` | quelques secondes ; seuil 15 s à chaud |
   | Rouge et vert, code Unity | `just test-unity <filtre>`, palier 2 si un éditeur est ouvert, palier 1 sinon | palier 2 < 30 s ; palier 1 < 3 min |
   | Rouge et vert, Kotlin | `just test-one-android <filtre>` → Gradle `--tests` | dizaines de secondes |
   | Avant commit | `just test` (api, domaine, Kotlin, pipeline) ; `just test-unity` si le commit touche `client/` hors du domaine | — |
   | Sur téléphone | listes de contrôle de la synthèse, jamais dans la boucle | — |

   La lenteur d'Unity pousse la logique vers le domaine : c'est voulu. Une règle qui n'y entre pas
   fait payer chaque pas de sa boucle.
6. **Mutations du `relecteur`** *(remplacé par l'ADR client-09, « Décision »)* : sur le domaine, une
   mutation se rejoue par `dotnet test` en quelques secondes. Sur le reste, par
   `just test-unity`.

## Conséquences

- **Ce que la CI voit** : tout le domaine et ses tables de cas (ADR client-04). **Ce qu'elle ne voit
  pas** : `Client`, `Carte`, `Editeur`, que `just test-unity` couvre sur le poste.
- **Réglages de test** : l'option « Enter Play Mode » sans rechargement de domaine raccourcit
  l'entrée en PlayMode. Elle impose de remettre à zéro tout état statique, ce que tient
  `EtatsStatiquesTests`.
- **Le domaine n'a pas le droit** : ni `UnityEngine`, ni horloge ou aléa implicites. Le temps et
  l'aléa sont injectés, ce qui rend testables les durées (pulsation, bandeau, espacement des
  reprises).
- **Les noms de tests et d'identifiants suivent la ligne « Langue » de `pipeline.config.md`**, à
  étendre au C# (ADR client-08).
- Contradiction : aucune.

## Sources (lues le 6 décembre 2026)

- Compilateur C# :
  https://docs.unity.com/en-us/engine/6000.3/manual/programming-environment/overview-of-dot-net-in-unity/csharp-compiler ;
  profil .NET : …/overview-of-dot-net-in-unity/dotnet-profile-support.
- Test Framework :
  https://docs.unity.com/en-us/engine/6000.3/manual/programming-environment/test-framework-introduction
  (NUnit 3.5) ; ligne de commande : …/test-framework-introduction/reference-command-line ;
  assemblies de test : …/getting-started/workflow-create-test-assembly.
- Assembly definitions, format de fichier (`noEngineReferences`, `defineConstraints`,
  `versionDefines`) : documentation 6000.3, section « Assembly definitions ».
- CoreCLR : fils de l'équipe Unity sur discussions.unity.com du 6 mars et du 16 juin 2026 ; le
  plus récent vise Unity 7.0. Aucun effet sur 6000.3.
- `backend-02-langage.md`, « Conséquences ».
