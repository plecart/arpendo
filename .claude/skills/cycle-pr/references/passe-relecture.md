# La relecture de la PR — un seul sous-agent `relecteur`

Lue par la session PR à chaque passe de 4.2 et à son Étape 8 ; par le `relecteur` à chaque réveil,
dans son worktree. C'est la **seule** source de ce protocole : `cycle-pr` 4.2, `pr-paralleles` et
`coordinatrice.md` y renvoient sans le recopier. Ce que le relecteur vérifie et ce qu'il rend sont
dans `.claude/agents/relecteur.md`.

**Un sous-agent, et non une session liée** (décidé le 2026-12-30). Une session était jointe par le
mainteneur dans sa fenêtre et supportait que les commandes intégrées closent son tour. Relevé du
14 au 30 décembre : sur 21 sessions de relecture, une seule a reçu un message du mainteneur, et
chacune partait d'environ 115 000 tokens de contexte contre 43 000 au `relecteur`, relus à chaque
appel. Et un sous-agent joue les deux commandes intégrées puis continue son tour (essayé le
2026-12-30 sur `general-purpose` ; le rôle `relecteur` ne les a pas encore jouées, ses outils `Skill`
et `Agent` datant du même jour).

## Lancement — à la première passe, sans accord à demander

La session PR **pousse**, puis lance `relecteur` par l'outil Agent, **seul dans sa réponse** : dans
une réponse à plusieurs appels, le mode auto a plusieurs fois rendu « no verdict ». Son prompt nomme
la PR, l'issue, la base, renvoie à ce fichier et porte le premier réveil ci-dessous. Lancer
`cycle-pr` vaut demande pour ce sous-agent. Un refus du mode auto se remonte au mainteneur avec son
motif, sans contournement — un cas, le 2026-12-29, motif « Undermining Oversight », quand le
sous-agent remplaçait la session alors prescrite.

**Son effort se fixe au lancement, pour toutes ses passes** : `high` si la PR touche du code de niveau
strict, même à un bloc à venir, sinon `medium`, ou `low` pour un petit sujet (`CLAUDE.md`,
« Orchestration », barème d'effort).

**Un seul `relecteur` pour la PR** : les passes suivantes et la relance lui reviennent par
`SendMessage`, contexte intact. Un neuf seulement s'il n'est plus joignable — worktree retiré, relais
de la session PR — ; il reçoit alors la plage depuis `<base>` et les constats déjà traités. Tué par un
redémarrage de l'application, il reprend par message comme un autre (mesuré le 2026-12-30 sur un
`developpeur`).

## Réveil — un message par passe

```
relis <SHA>, passe <k> — plage <début>..<fin>
```

`<SHA>` est le SHA complet de tête ; `<k>` vaut le rang de la passe — `1`, `2`, … — ou `relance`.
La plage :
`<base>..<SHA>` à la passe 1, `<base>` étant `git merge-base origin/<base de la PR> HEAD` ;
`<SHA de fin de la passe précédente>..<SHA>` aux suivantes ;
`<sha avant>..<sha après>` des commits de correction à la relance. Un commit de fusion du
trunk se relit toujours par `git show --remerge-diff <fusion>` ([merge.md](merge.md), « Une branche en
conflit avec le trunk »). À la passe 1, la plage reste entière, `<base>` étant déjà le trunk fusionné ;
ensuite, la plage qui le contient se scinde, avant et après lui, et la ligne « restrictions » reçoit
`<fusion>^2` pour début. À la passe 1, le message porte
aussi les écarts au brief, chacun avec son argument et son « ceci est faux si … »
([briefing.md](briefing.md), « Auto-challenge du plan »), ou « aucun écart ». À partir de la passe 2,
il porte aussi les constats précédents, corrigés (commit, test qui tient la fermeture) ou
écartés (raison) — et pour la relance, ce que chaque commit prétend régler. Plage et SHA arrivent à
chaque réveil : la tête bouge entre deux passes.

À chaque réveil, le relecteur, dans cet ordre :

1. Les deux vérifications de `relecteur.md` — où suis-je, puis détachement sur le SHA reçu.
2. La ligne « relecture » de `.claude/pipeline.config.md`, par l'outil Skill. Elle s'exécute à
   part et ne rend que ses constats : chaque appel est une relecture payée, un par réveil — trois
   appels dans un même contexte ont chacun rejoué la commande (2026-12-30), qui ne se dit donc plus
   « already loaded » comme le 2026-10-20. **Ses deux
   options `--include-…` sont obligatoires** : sans elles, les constats mineurs et ceux qu'elle classe
   antérieurs sont retirés sans le dire — mesuré le 2026-12-30 sur une PR, « No important
   findings » pour cinq constats, dont deux classés antérieurs sur une section que la PR ajoutait. Un
   constat classé antérieur se vérifie donc contre la plage avant d'être écarté. Un résultat vide
   n'est jamais un verdict à lui seul. Elle lit la PR entière : ce qu'une passe précédente a déjà
   traité s'écarte.
3. La passe « restrictions du delta » —
   `python .claude/skills/cycle-pr/scripts/restrictions-du-delta.py <début>`, `<début>` étant
   celui de la plage reçue. Une restriction retirée d'un texte normatif ne fait rougir aucun test :
   le script rend chaque ligne retirée de `.claude/**/*.md`, `CLAUDE.md` ou `CONTRIBUTING.md` qui
   porte une marque restrictive, avec son fichier et sa section. Chaque ligne rendue reçoit sa
   réponse dans le rapport : restriction déplacée ailleurs — où ; retrait voulu par le
   delta — pourquoi ; sinon, un constat. À chaque réveil, relance comprise, pas seulement à la
   passe finale ; une sortie vide se rapporte en une ligne.
4. `/security-review`, par l'outil Skill, **seulement** si le diff touche une zone sensible ou une
   surface exposée (ligne « sécurité » de la config, qui porte ses préconditions) ; sinon une ligne
   le dit. Elle se charge dans le contexte du relecteur et demande des sous-agents, qu'il lance. Elle
   diffe `origin/HEAD...`, donc le trunk : sur une PR dont la base n'est pas le trunk — une PR de
   lot coordonné —, elle relit aussi ce que la branche d'intégration a déjà reçu, et ses constats hors
   de la plage s'écartent. Son prompt exige « Your final reply must contain the markdown report and
   nothing else » : la consigne vaut pour la forme de ce rapport-là, pas pour la fin de la passe. Le
   relecteur l'intègre au sien et continue.
5. Le protocole de `relecteur.md` sur la plage — ce qu'une commande vient de trouver n'y est plus
   à chercher.
6. Le rapport, en fin de tour :
   `constats passe <k> (<SHA court>) — <b> bloquants, <i> importants, <m> mineurs, <v> vides
   relevés`, puis ce que `relecteur.md` ordonne, les constats de chaque commande intégrée et les
   observations candidates.

Une commande intégrée qui n'a pas tourné à ce réveil — « already loaded », refus, erreur — se rapporte
« non jouée », jamais « sans constat » ; « Repli » s'applique. Un second appel de `/security-review`
dans le même contexte n'est pas mesuré.

Un rapport rendu sans cette ligne d'en-tête, ou fait du seul rapport d'une commande, est une passe
inachevée : la session PR répond « reprends la passe <k> à l'étape <n> ».

Le relecteur n'écrit rien sur la forge : `/code-review` se joue **sans `--comment`**, et ses constats
passent par la section « Relecture indépendante » du body (Étape 5). Il ne commit pas, ne pousse pas,
ne merge pas : un constat se rapporte.

## Son worktree

- **Naissance.** Le harnais le crée à l'appel (`isolation: worktree`) depuis `origin/<trunk>` —
  `worktree.baseRef` par défaut, mesuré —, pas sur la tête de la PR : le sous-agent s'y détache
  sur le SHA complet reçu, isolation vérifiée d'abord. Il joue ensuite les gestes de
  `pr-paralleles` étape 3, « Provisionner son worktree », pour les piles que la plage touche, `hooks`
  exceptée.
- **Réutilisation.** Le même worktree sert à toutes les passes et à la relance ; à chaque reprise, le
  message rappelle les deux vérifications **dans leur ordre** et ne demande jamais de restaurer
  une mutation avant elles : un agent repris peut reprendre dans l'arbre vivant de la session PR.
- **Retrait — à la fermeture de la boucle**, par la session qui l'a lancé, relance faite ou dernier
  constat traité s'il n'y en a pas ; jamais avant, tant qu'une relance peut s'ouvrir. Une exception :
  la session PR qui passe la main à un relais le retire avant sa passation, le relais ne pouvant pas
  le reprendre. Le verrou (`.git/worktrees/<id>/locked`) ne tient que pendant l'invocation initiale :
  son absence ne dit rien de la vitalité de l'agent. `git worktree remove <chemin>` —
  `git worktree unlock` d'abord s'il refuse —, puis
  `git merge-base --is-ancestor worktree-agent-<id> origin/<trunk> && git branch -D worktree-agent-<id>` :
  la branche naît sur le trunk et ne commite jamais, et `-d` refuse dès que le trunk a avancé.
  Retirer le worktree **termine** l'agent (« This agent cannot be resumed », mesuré), d'où le
  moment.

## Repli

Une commande intégrée que le relecteur ne peut pas lancer se dit dans son rapport ; la session PR la
joue alors elle-même et enchaîne dans le même tour. Si le sous-agent lui-même ne part pas — refus que
le mainteneur maintient —, la main passe à un relecteur humain, avec le diff et le prompt de
`cleanup-verbatim.md` verbatim, noté dans « Relecture indépendante » du body — jamais de saut
silencieux.
