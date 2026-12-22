# Décision — le 22 ouvert au porteur le temps d'une intervention

*Archive non normative. L'état courant est au cadrage §13.10 et §18.18 ; ce fichier conserve le
raisonnement, pour qu'il ne soit pas rouvert sans élément nouveau.*

**Date :** 22 décembre 2026. **Déclencheur :** l'arrêt `decisions-vs-doc` levé par le bloc de
documentation de #47 (PR #201), en écrivant l'accès d'administration à l'hôte hors déploiement — un
critère de #47 ajouté par la passe `repercussions` de #49 (PR #198).

## La contradiction

- **Avant** — cadrage §13.10, « Durcissement de l'hôte » : « Aucun `fail2ban` : en dehors d'un
  déploiement, le pare-feu ne laisse le 22 ouvert à personne. » ; ADR `backend-04`,
  « Conséquences » : « le port n'est ouvert à aucune IP en dehors d'un déploiement, si bien que
  `fail2ban` devient inutile. »
- **Après** — hors déploiement, le porteur s'ouvre le 22 à sa seule IPv4, le temps d'une
  intervention, par une règle du Cloud Firewall retirée ensuite : pour l'amorçage d'une VM
  reconstruite (déjà prévu par la décision 3 de #47, que la lettre du §13.10 contredisait aussi),
  et pour l'administration (rotation des secrets, migration répétée sur la dernière sauvegarde).

## Les options

1. **Abandonner l'accès par le 22 hors déploiement** : ne resterait que la console du serveur, qui
   exige un mot de passe — l'administrateur n'en a pas, `useradd` le laissant verrouillé — ou le
   système de secours à chaque geste. Chaque rotation se taperait dans la console.
2. **Passer par la console avec un mot de passe root réinitialisé** par l'API (`reset_password`) :
   ne marche que si l'agent invité qemu tourne, non vérifié sur l'image Ubuntu 24.04 de Hetzner.
3. **Amender le §13.10 et la conséquence de l'ADR `backend-04`** — retenue par le mainteneur le
   22 décembre 2026.

## Pourquoi `fail2ban` reste écarté

La raison du §18.14 tient : le 22 n'est jamais ouvert à tout Internet. Le runner l'ouvre à sa seule
IP le temps d'un déploiement, le porteur à la sienne le temps d'une intervention ; en dehors, aucune
règle ne l'ouvre. Un garde qui ne voit jamais de trafic hostile n'est jamais éprouvé ; la clé seule,
la connexion root interdite et la règle à une seule IP couvrent le cas.

## Ce qui a été répercuté

- `documents/reference/01-cadrage.md` : §13.10 (l'état courant), §18.18 (le journal). Les §18.11 et
  §18.14 restent en l'état, entrées datées.
- ADR `backend-04`, « Conséquences », corrigé en place avec sa ligne « Corrigé le » : la décision ne
  change pas.
- `documents/setup/rotation-des-secrets.md`, « Avant de commencer » ; `infra/README.md`, « Accès
  d'administration », qui décrit la voie.
- Parcourus sans écart : cadrage §13.10, « Pare-feu du fournisseur » (443 seul en permanence) ; ADR
  `backend-01`, « Décision », point 3 (ce que fait la CI) ; ADR `backend-07`, table des issues
  (historique) ; `.claude/pipeline.config.md`, `CLAUDE.md`.
