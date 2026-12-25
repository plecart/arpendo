# ADR client-09 — Les niveaux d'exigence des tests du client

**Statut : Accepté** le 13 décembre 2026 · proposé le 13 décembre 2026 · interrogatoire de #160 ·
voie V, tranchée par le mainteneur le 13 décembre 2026. Remplace les points 5 (sa portée) et 6 de
l'ADR client-03.

**Corrigé le** 25 décembre 2026 : « Conséquences » ne dit plus que l'effort des sessions suit le
niveau. Le mainteneur a réservé `xhigh` aux sujets qu'il accorde (`CLAUDE.md`, « Orchestration ») —
hors de la décision.

## Contexte

- **Tout se teste avec la même rigueur** : TDD, tables de cas, mutations du `relecteur` (ADR
  client-03, « Décision », points 5 et 6).
- **Le coût, mesuré le 13 décembre 2026 sur `main`** : les tests font 61 % des lignes du produit
  (`api/` : 4 599 lignes de tests pour 2 148 de source ; `app/` : 4 338 pour 3 665) ; la CI dure
  5 à 7 min (corps de #160, « À trancher à l'interrogatoire »).
- **Côté Unity, chaque pas coûte** : `just test-unity` vise moins de 3 min au palier 1 et moins de
  30 s au palier 2 (ADR client-03, point 5), et chaque mutation rejoue la suite visée.
- **Le projet est un MVP développé seul** : le coût fixe d'un cycle doit tenir à cette échelle.

## Options

1. **Tout strict**, comme l'ADR client-03.
2. **Des niveaux hors du client seulement** (`api/`, scripts de `.claude/`), le code Unity gardant
   TDD et mutation. Gain faible : le coût est surtout côté Unity.
3. **Trois niveaux par nature de code, client compris.**

## Décision

Option 3. Chaque niveau est une **exigence minimale** : rien n'interdit un test de plus.

| Niveau | Exigence | Code du client |
|---|---|---|
| **strict** | TDD, tables de cas, mutations du `relecteur` | `Domaine/`, `contrats/`, la logique de `Capture` (plugin Kotlin, ADR client-06) |
| **léger** | TDD sur un cas nominal et un cas d'échec ; pas de mutation | `Client/`, `Carte/`, `Editeur/` |
| **aucun test exigé** | vérifié à l'arrêt visuel ou sur téléphone | USS et UXML, shaders, prototypes (ADR client-05), YAML de `ProjectSettings/` et d'`Assets/Settings/` |

1. **La boucle du point 5 de l'ADR client-03** vaut pour le code des niveaux strict et léger ; ses
   commandes et ses durées ne changent pas.
2. **Mutations du `relecteur`** : au niveau strict seulement — sur le domaine par `dotnet test`,
   dans `Capture` par `just test-one-android`. Hors du niveau strict, aucune mutation n'est exigée.
3. **Un fichier relève du niveau de son dossier.** Un dossier absent de la table relève du niveau
   strict jusqu'à ce qu'on l'y inscrive.

## Conséquences

- **Ce que la CI voit ne change pas** (ADR client-04).
- **La pipeline inscrit les niveaux** — `.claude/pipeline.config.md` (« Qualité »), `cycle-pr`,
  le `relecteur` —, avec ceux d'`api/` et des scripts de `.claude/`, que cet ADR ne fixe pas
  (#160).
- **Les passes de relecture suivent le niveau** : décision de #160, hors de cet ADR.
- **Les tests déjà écrits restent** : un niveau ne retire rien.
- Contradiction : l'ADR client-03, « Décision », points 5 et 6, dont cet ADR remplace la portée et
  les mutations (`documents/archive/decision-niveaux-de-tests.md`).

## Sources (lues le 13 décembre 2026)

- ADR client-03, client-04, client-05 et client-06.
- Corps de #160, « À trancher à l'interrogatoire ».
