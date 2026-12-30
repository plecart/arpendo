# Décision — la fin d'une partie abandonnée

*Archive non normative. L'état courant est au cadrage §4.5 et dans la spec UX §9 et §13.1 ; ce fichier conserve le
raisonnement, pour qu'il ne soit pas rouvert sans élément nouveau.*

**Date :** 30 décembre 2026. **Déclencheur :** l'arrêt `decisions-vs-doc` levé par l'interrogatoire de #192 (décision 11).

## La contradiction

- **Avant** — cadrage §4.5 : « dans le second on affiche « partie abandonnée », sans podium » ; spec UX §9 : une feuille
  titrée « Partie abandonnée », avec « Tous les joueurs ont quitté la partie. »
- **Après** — aucune feuille ne s'ouvre.

## Les options

| Option | Effet |
|---|---|
| Garder la feuille | Un joueur parti de lui-même voit s'ouvrir, plus tard, une feuille sans joueur ni score |
| Ne le dire que dans l'historique | L'historique est hors MVP ; la spec UX §9 et §13.1 change quand même |
| **Ne rien montrer, retenue** | Rien à construire ni à maintenir |

## Ce qui a été retenu

Le mainteneur retient que personne ne voit cette feuille. Une partie n'est abandonnée que si tous l'ont quittée, chacun par
un choix confirmé, et le dernier a lu avant de confirmer : « Tu es le dernier joueur : la partie s'arrête avec toi. »
(spec UX §7.4).

## Ce qui a été répercuté

- `documents/reference/01-cadrage.md` : §4.5, §18.23.
- `documents/reference/02-specification-ux.md` : §9 (contenu, états), §13.1.
- À suivre : l'issue #192, critère de son lot 2 et images ; l'issue #4, story 57.
- Inchangés : le cadrage §8.4, qui parle de l'historique ; la distinction `ended_by_timer` / `abandoned` en base ; le glossaire,
  « Classement » ; l'écran `scores-abandonnee` de `documents/audit-visuel/`, support non normatif sur lequel la spec l'emporte.
