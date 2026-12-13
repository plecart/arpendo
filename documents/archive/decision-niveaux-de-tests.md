# Décision — les niveaux d'exigence des tests

*Archive non normative. L'état courant est à l'ADR client-09 et dans `documents/adr/LISEZMOI.md` ;
ce fichier conserve le raisonnement, pour qu'il ne soit pas rouvert sans élément nouveau.*

**Date :** 13 décembre 2026. **Déclencheur :** une question du mainteneur, inscrite à #160
(« À trancher à l'interrogatoire ») : ramener le coût fixe d'un cycle au niveau d'un MVP développé
seul. L'interrogatoire de #160 a levé l'arrêt.

## La contradiction

- **Avant** — ADR client-03, « Décision », point 5 : « Rouge et vert, code Unity |
  `just test-unity <filtre>` » ; point 6 : « Sur le reste, par `just test-unity`. »
- **Après** — un niveau léger, sans mutation, pour le câblage du client ; aucun test exigé pour le
  rendu, les prototypes et le YAML de réglages.

## Les options

- **(1a) Abandonner** : tout reste strict. Écartée : le coût visé reste entier.
- **(1b) Déplacer** : des niveaux hors du client seulement (`api/`, scripts de `.claude/`).
  Écartée : le coût est surtout côté Unity, où chaque pas de boucle et chaque mutation rejouent
  `just test-unity`.
- **(2) Amender** : retenue par le mainteneur le 13 décembre 2026 (« 2, nouvel ADR »).

## Ce qui a été retenu

- L'ADR client-09, qui remplace les points 5 (sa portée) et 6 de l'ADR client-03.
- Le guide des ADR admet un remplacement partiel, et la correction en place d'un fait de mise en
  œuvre sans changement de la décision — déjà pratiquée par la PR de #156 sur client-01 et
  client-06.

## Ce qui a été répercuté

- `documents/adr/client-03-tests-tdd.md` (statut, renvois aux points 5 et 6),
  `documents/adr/LISEZMOI.md`, `.claude/pipeline.config.md` (« Sources de vérité », rang 4).
- Aux issues : passe `repercussions` au merge.
