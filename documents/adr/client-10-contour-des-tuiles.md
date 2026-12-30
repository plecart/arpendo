# ADR client-10 — Le contour des tuiles dans le processus Unity

**Statut : Accepté** le 27 décembre 2026 · point 1 remplacé par l'ADR client-11 le 30 décembre 2026 · proposé
le 27 décembre 2026 · interrogatoire de #215 · voie T, acceptée par le mainteneur au merge de sa PR.

**Corrigé le** 28 décembre 2026 : ce que la couche dessine (« Contexte »), d'après la nouvelle spec UX §3.3.
Le bord large ne se trace qu'entre deux propriétaires ; un trait presque invisible sépare deux tuiles du même
joueur. Les sommets et les voisines fournis par cette décision suffisent aux deux. **La tuile à prendre, elle,
est libre : l'index des voisines libres n'est pas couvert ici.** D'où il vient se décide avec l'issue qui la
dessine, par un ADR qui complète celui-ci. La décision ne change pas.

## Contexte

- **La couche des tuiles dessine un maillage** : il faut au processus Unity les sommets de chaque
  tuile, connue par son index H3 de résolution 10 (cadrage §4.1 ; spec UX §3.3). Il lui faut aussi ses
  voisines, puisque le bord d'un territoire ne se trace qu'entre deux propriétaires.
- **H3 ne vit aujourd'hui que dans `:capture`**, en Kotlin, par h3-java 4.5.1 (ADR client-06,
  « Décision », point 1), et dans l'API, par h3-py.
- **Trois endroits calculent la couche** : le téléphone, l'éditeur Unity sous Windows, et `dotnet test`
  sous Windows et sous Linux, en CI (ADR client-03). Une solution qui ne marche que sur le téléphone
  laisse la couche sans test et sans rendu dans l'éditeur.
- **Les voisines n'ont pas besoin de H3** : deux tuiles sont voisines quand elles partagent une arête,
  et l'arête se lit dans les contours. Mesuré le 27 décembre 2026 avec h3-py 4.5.1 : autour de cinq
  positions publiques, dont une près de l'antiméridien, 14 850 paires de voisines retrouvées par leurs
  sommets communs arrondis à 1e-6 degré, zéro écart avec `grid_ring`.
- **Toute tuile a six sommets**, sauf les douze pentagones de la résolution : aucune sur 20 012
  cellules n'en a plus (même mesure).

## Options

| | Option | Taille | Éditeur et `dotnet test` | Risque |
|---|---|---|---|---|
| 1 | **`pocketken.H3`**, portage C# de H3, paquet NuGet | 408 Ko, plus NetTopologySuite, 903 Ko, qu'il exige ; avant le retrait du code mort par IL2CPP | oui, les mêmes DLL partout | un seul mainteneur ; IL2CPP non essayé |
| 2 | **Appeler l'API C de `libh3-java.so`**, déjà dans l'AAB | 0 dans l'AAB ; 587 Ko (Windows) et 173 Ko (Linux) dans le dépôt | oui, avec une bibliothèque native par système | l'export de l'API C par h3-java n'est pas documenté : une version peut le retirer |
| 3 | **h3-java par JNI**, un appel groupé dans `Pont` | 0 | non : ni éditeur, ni test du domaine | la couche ne se verrait que sur le téléphone |
| 4 | **Écrire notre portage** de `cellToBoundary` | quelques centaines de lignes et ses tables | oui | du code de bibliothèque à tenir, au niveau de test strict |
| 5 | **Le serveur envoie les contours** | six sommets par tuile sur le réseau | oui | une tuile capturée hors ligne n'aurait pas de contour ; écartée |

Mesures du 27 décembre 2026, essai jetable hors du dépôt, poste Windows, .NET SDK 10.0.405 : 20 012
cellules de résolution 10 — les six positions publiques et leurs alentours, les douze pentagones, des
points tirés au hasard sur le globe — comparées aux contours de h3-py 4.5.1.

| Option | Contours au nombre de sommets faux | Écart le plus grand | 3 000 contours |
|---|---|---|---|
| 1, version 4.5.0.1 | 0 | 0 µm | 10 ms, à chaud |
| 2, version 4.5.1 | 0 | 0,013 µm | 3,8 ms, à chaud |

Une autre bibliothèque C#, `H3Lib`, est écartée : dépôt sans activité depuis septembre 2021, sur
H3 3.7.

## Décision

**[T] Option 1**, `pocketken.H3` 4.5.0.1, épinglée.

1. **Pour le contour seulement.** Le domaine du client en expose une fonction : un index de tuile
   donne ses sommets, en degrés. Aucun autre code ne référence la bibliothèque : la remplacer ne touche
   qu'un fichier.
2. **Les voisines se déduisent des arêtes communes**, sans la bibliothèque.
3. **La position d'un joueur ne passe pas par elle.** La tuile où il se trouve reste calculée par
   `:capture` (ADR client-06), et une capture validée, par le serveur.
4. **Les deux DLL, cible .NET Standard 2.1, sont dans le dépôt** sous `client/Assets/`, avec leurs
   licences. Côté `dotnet test`, la même version vient de NuGet, et un test vérifie que les deux sont le
   même fichier. Aucun gestionnaire NuGet n'entre dans Unity.
5. **Un test compare les contours à une table écrite par h3-py 4.5.1.**
6. **Repli : l'option 2**, si l'AAB IL2CPP ne sait pas appeler la bibliothèque.

## Conséquences

- **À vérifier dans la PR de #215** : un contour calculé sur le téléphone, en IL2CPP ARM64 ; le poids
  ajouté à l'AAB, mesuré. Le README de la bibliothèque annonce la compatibilité avec Unity et IL2CPP,
  sans la prouver (« should be IL2CPP/AOT friendly »).
- **Licences** : Apache-2.0 pour `pocketken.H3`, comme H3 ; BSD-3-Clause pour NetTopologySuite. Les
  deux permettent la redistribution avec leur texte.
- **Une montée de version n'a pas d'urgence** : la grille H3 est figée. Elle suit la table de h3-py.
- **Contradiction** : aucune. Le cadrage §13.6 place dans le backend le calcul de la cellule d'une
  position, l'ADR client-06 dans `:capture` ; ni l'un ni l'autre ne parle du contour.

## Sources (lues le 27 décembre 2026)

- https://github.com/pocketken/H3.net — README, `CHANGES.md`, `H3.csproj`, publications 4.5.0
  (10 juillet 2026) et 4.5.0.1 (15 juillet 2026), dernier commit du 21 décembre 2026.
- Fichier `.nuspec` de NetTopologySuite 2.6.0 : `BSD-3-Clause`.
- https://github.com/uber/h3 et https://github.com/uber/h3-java — licence Apache-2.0.
- Symboles exportés par `libh3-java` du jar `com.uber:h3:4.5.1`, en ARM64 et sous Windows, lus par
  `llvm-nm` et `llvm-readobj` : `cellToBoundary`, `latLngToCell`, `gridDisk`.
- https://github.com/RichardVasquez/h3net — dernier commit du 19 septembre 2021.
