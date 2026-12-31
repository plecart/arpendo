# Avant le merge — détail de `cycle-pr`

Passages déplacés mot pour mot de `cycle-pr/SKILL.md`, chacun sous le titre que
cite son renvoi. Les liens `references/…` qu'ils portent se lisent depuis le dossier du skill,
et leurs renvois de position (« ci-dessous », « plus bas ») depuis l'emplacement du renvoi.

## Une porte est une commande dont le code de sortie porte la condition

**Une porte est une commande dont le code de sortie porte la condition ; `&&` est ce qui la rend
bloquante.** Trois incidents, une seule classe. Une commande qui **imprime** n'est pas une porte,
enchaînée ou non — `git rev-parse main origin/main` a affiché deux SHA différents en sortant en 0,
et la branche a été créée quand même ; `git fetch && git rev-parse origin/main &&
gh pr merge` a affiché une base nouvelle, puis mergé. Et **une lecture suivie d'une
seconde commande n'en est pas une non plus** : la fenêtre entre les deux est exactement là où
l'état change quand plusieurs écrivains visent la même cible. La forme à substitution de
commande — `test "$(git rev-parse origin/<trunk>)" = "<sha>" && …` — est **refusée** par le garde
d'une session isolée en worktree ; `--is-ancestor` est la forme acceptée, et elle vaut l'égalité
parce que le trunk n'avance que vers l'avant. Mesuré le 2026-10-13, témoin de chaque côté : **1**
quand le trunk a avancé, **0** sur deux références égales. La porte de merge vers le trunk chaîne **trois**
prédicats, chacun par son `&&` : `--is-ancestor` pour le trunk éprouvé,
`<répertoire de ce skill>/scripts/porte-merge.py fiche <n>` pour les cases et les métadonnées, puis
`<répertoire de ce skill>/scripts/porte-merge.py conversation <n>` pour la conversation depuis le
relevé du verdict (`cycle-pr` Étape 7, « Le go, puis le merge »).

## Et cinq contrôles restent des lectures, par construction

**Et cinq contrôles de ce skill et de `pr-paralleles` restent des lectures, par construction.**
Une porte n'a de sens que devant **une commande** : les deux auto-vérifications du `relecteur`
(4.2) précèdent une **phase entière** de travail, il n'y a rien à quoi se chaîner ; la
comparaison entre l'état de la forge et une référence locale avant `git branch -D` (`pr-paralleles`
Étape 8) porte sur les valeurs
de **deux outils**, donc exige la substitution que le garde refuse ; et les deux contrôles que la
coordinatrice lit avant d'ouvrir un lot — passation présente, `merge-tree` à 0 — précèdent un
`SendMessage`, un outil et non une commande
([references/coordinatrice.md](references/coordinatrice.md)). Elles se lisent, et elles le disent.
