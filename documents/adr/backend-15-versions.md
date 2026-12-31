# ADR backend-15 — Les versions et leurs pages

**Statut : Accepté** le 31 décembre 2026 · proposé le 31 décembre 2026 · tri de #273 · arrêt
`decisions-vs-doc` tranché par le mainteneur. Remplace l'origine du tag au point 2 de la
« Décision » de l'ADR backend-04 ; le reste de ce point vaut.

**Corrigé le** 31 décembre 2026 (#273) : le skill `release` existe, les trois points de la
« Décision » ne se font plus à la main.

## Contexte

- **Le cadrage §14.1 voulait un versioning automatique**, tiré des commits, et l'ADR backend-04
  confiait le tag à `release-please`. L'outil n'a jamais été installé : `v0.1.0` et `v0.1.1` ont été
  posés à la main.
- **Un tag `v*` met le serveur à jour** (ADR backend-04, « Décision », point 2). Le poser est donc une
  mise en production, pas une étiquette.
- **La page d'une version s'adresse à un joueur** (#273). Or, sur les 67 PR mergées du 14 au
  31 décembre 2026, 33 étaient de type `docs`, `chore` ou `refactor` (`gh pr list --state merged
  --search "merged:>=2026-12-14"`, relevé le 31 décembre 2026 à 13 h, population vivante).

## Options

| | Option | Écartée parce que |
|---|---|---|
| 1 | **Une version par palier, sa page rédigée** | retenue |
| 2 | `release-please` | son texte vient des titres de commits ; il faut un jeton de plus, un tag posé avec le `GITHUB_TOKEN` ne déclenchant aucun workflow |
| 3 | `semantic-release` | peut publier à chaque commit de la branche, sans personne pour valider |
| 4 | Notes générées par GitHub | une liste de PR, sans explication |

## Décision

1. **[V] Une version part par palier**, quand le mainteneur le choisit. Son numéro suit le versioning
   sémantique ; il est proposé, pas calculé par la CI.
2. **[V] Chaque version a sa page de release GitHub**, rédigée en français pour un joueur.
3. **[V] Le tag `vX.Y.Z` se pose après l'accord explicite du mainteneur**, sur un commit de `main` dont
   le job `publication` est vert. Il déclenche ensuite `deploy`, comme avant.

Le skill `release` (#273) propose le numéro, rédige la page, et pose le tag après l'accord.

## Conséquences

- Ni outil, ni jeton, ni secret de plus dans la CI.
- Une correction mergée n'atteint pas les joueurs avant la version suivante : le rythme tient au
  mainteneur.
- Les commits gardent leur format conventionnel, qui sert à lire l'historique, plus à calculer un
  numéro.

## Sources

Lues le 31 décembre 2026, au tri de #273 :

- https://github.com/googleapis/release-please et https://github.com/googleapis/release-please-action
- https://semantic-release.gitbook.io/semantic-release/
- https://docs.github.com/en/repositories/releasing-projects-on-github/automatically-generated-release-notes
- https://keepachangelog.com/en/1.1.0/
- https://semver.org/
