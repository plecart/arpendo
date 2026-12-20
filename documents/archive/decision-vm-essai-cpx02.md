# Décision — la VM d'essai en CPX02 jusqu'au déploiement

*Archive non normative. L'état courant est au cadrage §13.7 et §18.17 ; ce fichier conserve le
raisonnement, pour qu'il ne soit pas rouvert sans élément nouveau.*

**Date :** 20 décembre 2026. **Déclencheur :** la passe `repercussions` de #157, arrêtée à son
étape 1 : la VM de production créée par #157 (PR #178) n'est pas celle dont le cadrage annonce le
coût.

## La contradiction

- **Avant** — cadrage §13.7 : « Engagé d'ici là : 5,99 € HT, environ 7,2 € TTC par mois (ADR
  `backend-05`). » ; §18.15 : « Environ 7,2 € TTC par mois engagés jusqu'au déploiement (ADR
  `backend-05`) ».
- **Après** — CX23 était indisponible à Nuremberg et à Helsinki à la création : la VM est une
  CPX02 à Helsinki. Le mainteneur a tranché le 15 décembre 2026, puis le 20, la sortie (1b) de
  l'arrêt sur l'ADR `backend-01` (« Décision », point 1) : la CPX02 sert à l'essai, et #47 la passe
  en CX23 (« Rescale ») avant le déploiement, sans dépense de plus d'ici là.

## Les options

- **(1a) Abandonner** : passer la VM en CX23 maintenant. Écartée par le mainteneur : aucune
  dépense de plus avant le déploiement.
- **(1b) Déplacer** : sans objet — c'est le chiffre engagé lui-même qui est faux.
- **(2) Amender** : retenue par le mainteneur le 20 décembre 2026.

## Ce qui a été retenu

- Jusqu'au déploiement, la VM de production est une CPX02 à Helsinki ; #47 la passe en CX23. La
  machine de production reste une CX23 (ADR `backend-01`, `backend-05`), qui ne changent pas.
- Coût : 5,49 € HT par mois, IPv4 comprise, soit environ 6,6 € TTC (20 % de TVA non récupérable,
  cadrage §13.7). L'IPv4 primaire étant facturée à part, 0,50 € HT, le serveur seul revient par
  différence à 4,99 € HT. Le mainteneur a relevé environ 6,59 € TTC par mois dans la console : les deux
  sources concordent.

## Sources

- https://www.hetzner.com/cloud/regular-performance/, lue le 20 décembre 2026 : CPX02 à 5,49 €
  HT par mois à Helsinki (HEL1), 6,49 € HT à Falkenstein et Nuremberg ; « Price incl. IPv4 » en
  pied de tableau, sans interrupteur.
- https://docs.hetzner.com/general/others/ipv4-pricing/, lue le 20 décembre 2026 : « Cloud Primary
  IPv4 », 0,50 € HT par mois.
- https://docs.hetzner.com/cloud/billing/faq, lue le 20 décembre 2026 : les IP primaires et les
  serveurs sont facturés séparément.

## Ce qui a été répercuté

- `documents/reference/01-cadrage.md` : §13.7 (l'état courant), §18.17 (le journal). Le §18.15
  reste en l'état, entrée datée que le §18.17 remplace.
- Parcourus sans écart : ADR `backend-01`, `backend-05`, `backend-06` ; `04-chiffrage.md` ; cadrage
  §13.7 (tableau), §16, §18.11, §19 ; `.env.example` ; `infra/README.md`, déjà à jour depuis la
  PR #178 ; `.claude/pipeline.config.md`, `CLAUDE.md`.
- Issue #47, qui décrit sa VM comme une CX23 créée par #157 : passe `repercussions` de #157.
