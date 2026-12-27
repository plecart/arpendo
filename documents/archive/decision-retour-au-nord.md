# Décision — la carte relâchée près du nord y revient

*Archive non normative. L'état courant est au cadrage §7.4 et à la dernière révision du §18 qui le cite ;
ce fichier conserve le raisonnement, pour qu'il ne soit pas rouvert sans élément nouveau.*

**Date :** 27 décembre 2026. **Déclencheur :** l'arrêt `decisions-vs-doc` levé par la relecture de la
PR #242 (issue #213, décision 7).

## La contradiction

- **Avant** — cadrage §7.4 : « La carte ne tourne jamais seule, ni selon la boussole ni selon la
  direction de marche : elle pivote à deux doigts, et « Recentrer » remet le nord (§7.3). »
- **Après** — une carte relâchée à quelques degrés du nord y revient.

## Les options

1. **Abandonner le retour** : une carte lâchée à 3° reste à 3°, et « Recentrer » reste affiché jusqu'au tap.
2. **Le déplacer dans le geste** : la carte s'aligne sur le nord pendant que les doigts la tournent encore.
   Elle ne tourne alors jamais seule, mais elle accroche près du nord.
3. **Amender le §7.4.**

## Ce qui a été retenu

Le mainteneur retient l'option 3. Le §7.4 vise la boussole et la direction de marche ; ici, la carte finit
le geste du joueur. Sans ce retour, un pincement un peu tourné laisserait la carte de travers et
« Recentrer » affiché sans raison visible. L'angle se règle sur le téléphone et vit dans le code.

## Ce qui a été répercuté

- `documents/reference/01-cadrage.md` : §7.4 (l'état courant), §18 (le journal).
- Parcouru sans écart : cadrage §7.3 ; spec UX §3.4.1 et §7.2 ; `UBIQUITOUS_LANGUAGE.md` ; les ADR du
  client. Aucun ne dit que la carte ne tourne jamais d'elle-même.
