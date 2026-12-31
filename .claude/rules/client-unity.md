---
paths:
  - "client/**"
---

# Règle — Le client Unity (`client/`)

Chargée au contact d'un fichier de `client/`. Elle renvoie aux ADR et au `client/README.md`, qui
font foi ; elle ne les recopie pas.

## Paliers et conventions
- **Ce qu'un agent fait, par palier** — sans éditeur, en batch, éditeur piloté : ADR `client-02`,
  « Ce qu'un agent peut faire, par palier », et « Décision », points 1 à 3 — le Unity CLI derrière
  les recettes `just` ; dans l'éditeur ouvert du clone principal, lecture et tests seulement.
- **Les conventions** : ADR `client-02`, « Décision », point 4, à relire avant d'écrire du C#,
  une scène, un prefab, de l'UXML, de l'USS, un shader ou un réglage — dont jamais d'édition à la
  main du YAML d'Unity (4.9), ni de `.meta` inventé (4.10).

## Réglages du projet
- Un réglage se change dans `Reglages.Appliquer()`, jamais dans le YAML (ADR `client-02`, point
  4.8), se rejoue, puis passe la porte **`just garde-reglages`** avant le commit : éditeur fermé
  sur `client/`, elle rougit si le rejeu change le YAML commité (`client/README.md`, « Réglages du
  projet »).
- **Entrées** : l'Input System seul — `activeInputHandler` = 1, posé par `Reglages`
  (`InputSystemSeul`, `client/Assets/Arpendo/Editeur/Reglages.cs`). Tout `EventSystem` UGUI prend `InputSystemUIInputModule` (PR
  #165, Notes ; UGUI est le repli 1 de l'ADR `client-05`).
- **« Enter Play Mode » sans rechargement du domaine**, posé par `Reglages`
  (`AppliquerEntreeEnPlayMode`) : tout état statique modifiable du jeu se remet à zéro par
  `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`, sous
  `UNITY_EDITOR` ; `EtatsStatiquesTests` le tient (`client/README.md`, « Réglages du projet »).
  Une montée du SDK Mapbox se revérifie dans ce mode, avec un jeton : ses statiques ne sont pas
  sous ce test.

## Tests
- **Le niveau d'exigence** d'un fichier est celui de son dossier : ADR `client-09`, « Décision »,
  qui remplace les points 5 (sa portée) et 6 de l'ADR `client-03`.
- **NUnit 3.5 seulement** : ADR `client-03`, « Décision », point 2.

## Interface
- **Aucun texte en dur dans l'UXML** : ADR `client-07`, « Décision », ligne « Les 9 textes ».

## Ce que les études ont retiré
Addressables, DOTS, VFX, post-traitement, éclairage : hors du MVP (ADR `client-08`, « Contexte »
et « Décision », points 8 et 9). Les shaders sont les trois shaders unlit de l'étude 03 et celui du
personnage, en HLSL (ADR `client-02`, point 4.7). Rouvrir l'un d'eux contredit un ADR : `decisions-vs-doc.md`.

## Langue
Identifiants C# et Kotlin en français, tests nommés en français ; les identifiants techniques du
cadrage et les noms imposés par Unity et Android restent en anglais : ADR `client-08`,
« Décision », point 5.
