# Avant le merge — détail de `cycle-pr`

Passages déplacés mot pour mot de `cycle-pr/SKILL.md`, plus « Une branche en conflit avec le
trunk », chacun sous le titre que cite son renvoi. Les liens `references/…` qu'ils portent se lisent depuis le dossier du skill,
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

## Et quatre contrôles restent des lectures, par construction

**Et quatre contrôles de ce skill et de `pr-paralleles` restent des lectures, par construction.**
Une porte n'a de sens que devant **une commande** : les deux auto-vérifications du `relecteur`
(4.2) précèdent une **phase entière** de travail, il n'y a rien à quoi se chaîner ; et les deux
contrôles que la coordinatrice lit avant d'ouvrir un lot — passation présente, `merge-tree` à 0 —
précèdent un `SendMessage`, un outil et non une commande
([references/coordinatrice.md](references/coordinatrice.md)). Elles se lisent, et elles le disent.

## Une branche en conflit avec le trunk

**La branche fusionne le trunk, et la PR se merge en squash.** C'est la seule voie : la PR garde son
numéro, ses Notes, sa relecture et sa conversation. Le `--rebase` ordinaire laisserait tomber le commit
de fusion, et la résolution avec ; le force-push est interdit ; rejouer les commits sur une branche
neuve oblige à remplacer la PR, ce qu'une même vague a payé trois fois. La voie ne sert **que** sur un
conflit de texte, `git merge-tree --write-tree origin/<trunk> HEAD` en **1** : un trunk qui a seulement
avancé relance la CI, sans commit de fusion (`cycle-pr` Étape 7, « Rejouer les vérifications périmées »).

**Ne la prennent pas** : une PR de lot vers sa branche d'intégration, dont `merge-lot.py` refuse un
commit de fusion, et une branche d'intégration, que la coordinatrice remonte au mainteneur
([references/coordinatrice.md](references/coordinatrice.md), « Ouvrir le lot suivant »).

1. Arbre propre, puis `git fetch origin`, puis `git merge --no-ff --no-commit origin/<trunk>` : il sort
   en 1 sur le conflit, et c'est attendu.
2. Résoudre, `git add` les fichiers résolus, jouer les tests que le cycle demande (`cycle-pr` 3.2) ;
   rouge → pas de commit.
3. `git commit -m "chore: fusionne <trunk> dans la branche"`, puis un push ordinaire.
4. Inscrire aux Notes, **dans le même geste** : « Merge en squash : la branche porte un commit de fusion
   (<SHA>). » C'est ce que lit la session qui mergera, relais compris.
5. La résolution est du code neuf : le relecteur de la PR la relit, par
   `git show --remerge-diff <SHA>`, qui ne montre que ce qu'elle ajoute à la fusion automatique — pas par
   la plage `<sha avant>..HEAD`, qui ramènerait tout le trunk. Cette passe suit la boucle de
   `cycle-pr` Étape 4.
6. Les preuves du Test plan se redatent sur la nouvelle base (`cycle-pr` Étape 7, « Rejouer les
   vérifications périmées »).
7. Au go, la porte de merge garde ses prédicats ; seule sa dernière commande change :

   ```
   gh pr merge <n> --squash --subject "<titre de la PR>" --body "" --match-head-commit <SHA de tête vérifié>
   ```

   Un backtick, un `$` ou un guillemet double du titre s'échappe. `--subject` et `--body ""` sont dus : sans eux, le dépôt met la liste des commits dans le corps du
   message (réglage `COMMIT_MESSAGES`, lu le 2027-01-02), que `taille-pr.md` interdit.

**Ce que la voie coûte** : la PR entre au trunk en un seul commit ; le détail reste lisible sur la PR.
