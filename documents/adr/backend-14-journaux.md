# ADR backend-14 — Les journaux de la production

**Statut : Accepté** le 31 décembre 2026 · proposé le 31 décembre 2026 · lot 3 de #47 · arrêt
`decisions-vs-doc` tranché par le mainteneur. Remplace le point 3 de la « Décision » de l'ADR
backend-06.

## Contexte

- **Le cadrage §12.2 et la politique de confidentialité promettent 30 jours** aux journaux du
  serveur, adresse IP comprise.
- **L'ADR backend-06 retenait le pilote `json-file` de Docker et sa rotation par taille.** Ce pilote
  n'a aucune rétention par âge : une pile calme garderait ses lignes des mois.
- **Docker réserve les fichiers de `json-file` à son démon** : un outil externe qui y touche « should
  be avoided ».

## Options

| | Option | Écartée parce que |
|---|---|---|
| 1 | **Pilote `journald`**, rétention par `journald.conf` | retenue |
| 2 | `json-file` et un script qui taille ses fichiers | contre la consigne de Docker ; des lignes se perdent pendant la taille |
| 3 | `json-file` et des conteneurs recréés chaque mois | une coupure de la pile, base comprise |

## Décision

1. **[V] Les journaux restent sur la VM, dans le journal du système** : pilote `journald` pour tous
   les conteneurs, par la configuration du démon Docker. Ils ne portent aucune coordonnée ni aucun
   jeton (#92) et ne quittent pas la VM.
2. **[T] Le journal tourne chaque jour et s'efface par fichier entier, à 28 jours.** `journald`
   supprime un fichier à la rotation qui suit les 28 jours de sa plus vieille ligne : la marge de
   2 jours couvre le fichier en cours. La configuration que pose `infra/amorcage.sh` tient ainsi la
   purge à 30 jours de l'étude 04 (décision 5).
3. **[V] Les journaux d'entretien de l'hôte sans donnée de joueur** — paquets, connexions
   d'administration — peuvent dépasser 30 jours.

## Conséquences

- `docker logs` marche toujours, et `journalctl` lit les mêmes lignes.
- Le journal n'est pas renvoyé à `syslog`, qui en garderait une copie sous une autre rétention.
- `journald` limite le débit par service — 10 000 lignes en 30 s par défaut, davantage selon le disque
  libre —, et tous les conteneurs partagent celui de Docker : un emballement perdrait des lignes.

## Sources

Lues le 30 décembre 2026 :

- https://docs.docker.com/engine/logging/drivers/json-file/ et
  https://docs.docker.com/engine/logging/drivers/journald/
- https://manpages.ubuntu.com/manpages/noble/en/man5/journald.conf.5.html (`MaxRetentionSec`,
  `MaxFileSec`, `ForwardToSyslog`, `RateLimitBurst` ; systemd 255)
