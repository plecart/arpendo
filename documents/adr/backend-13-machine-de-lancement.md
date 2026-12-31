# ADR backend-13 — La machine de lancement

**Statut : Accepté** le 31 décembre 2026 · proposé le 31 décembre 2026 · lot 3 de #47 · tranché par
le mainteneur. Remplace le type de VM de l'ADR backend-01 (« Décision », points 1 et 4) et, dans
l'ADR backend-05 (« Décision »), la ligne « VM » et le total du point 1, et la taille visée au point 2.
La taille visée du point 4 ne vaut que depuis une CPX12.

**Corrigé le** 31 décembre 2026 : au moment du « Rescale », la CX23 était revenue, et la clause du
point 1 de la « Décision » a joué. La VM est une CX23 à Helsinki, 2 vCPU et 3 815 Mo, disque gardé à
20 Go, IPv4 gardée. Le coût redevient celui de l'ADR backend-05 : 10,72 € HT, environ 12,9 € TTC par
mois. Les plafonds du point 3, dimensionnés pour une CPX12, restent à 1 536 Mo et tiennent dans les
4 Go. « Conséquences » est corrigé ; aucune décision ne change. Le point 4 visait une montée depuis la
CPX12 : depuis une CX23, la taille visée est de nouveau celle de l'ADR backend-05, point 2, la CX33.

## Contexte

- **L'ADR backend-01 retient une CX23**, 2 vCPU et 4 Go. Le 31 décembre 2026, elle est grisée au
  « Rescale » de la CPX02 en service, serveur éteint compris ; à la création, elle manque à Helsinki
  et n'est restée sélectionnable à Nuremberg que quelques minutes (console Hetzner, relevé du
  mainteneur).
- **La CPX02 en service, 1 vCPU et 1 Go, ne loge pas la pile** (ADR backend-05, « Décision »,
  point 1).
- **Aucun joueur avant la publication** : le mainteneur veut la dépense la plus basse qui fasse
  tourner la pile.
- **Mémoire au repos** : `api`, `worker` et `postgres` occupent ensemble 230 à 315 Mo (`docker stats`
  sur la pile locale, sans joueur, trois relevés du 31 décembre 2026). L'hôte, Docker, `caddy` et
  `pg-backup` ajoutent environ 500 Mo, estimés et non mesurés.

## Options

| | Option | € TTC par mois, IPv4 comprise | Pourquoi |
|---|---|---|---|
| 1 | **CPX12**, 1 vCPU, 2 Go | environ 12,0 | sélectionnable au « Rescale » ; tient la pile au repos |
| 2 | CPX22, 2 vCPU, 4 Go | environ 20,4 | tient aussi, plus chère sans joueur à servir |
| 3 | CX23, 2 vCPU, 4 Go | environ 7,2 | la moins chère, indisponible |
| 4 | Attendre la CX23 sur la CPX02 | environ 6,6 | aucun déploiement d'ici là |

Prix lus dans la console Hetzner les 30 et 31 décembre 2026.

## Décision

1. **[V] Une CPX12 à Helsinki jusqu'au lancement**, par « Rescale » de la CPX02, juste avant
   l'amorçage. **Si la CX23 est au « Rescale » ce jour-là, elle est prise à sa place.**
2. **[T] Le disque reste à 20 Go.** Hetzner ne réduit pas un disque : porté aux 80 Go d'une CPX22, il
   interdirait la CX23, qui en a 40 (FAQ Hetzner, « Servers »).
3. **[T] Les plafonds de mémoire des conteneurs tiennent dans 2 Go** (`infra/compose.prod.yml`).
4. **La montée de taille garde les signaux de l'ADR backend-05** (« Décision », point 2) : CPU
   au-dessus de 70 % en pointe, mémoire sous tension ou disque rempli à plus de 70 %. Elle se fait
   par « Rescale », vers la CX23 si elle est disponible, la CPX22 sinon. Pour le signal du disque, le
   Rescale l'agrandit, ce qui ferme les types au disque plus petit.

## Conséquences

- **Le total mensuel est celui de l'ADR backend-05 : 10,72 € HT, soit environ 12,9 € TTC.** Une CPX12
  l'aurait porté à 14,72 € HT, environ 17,7 € TTC.
- **Au repos, sans joueur, la VM occupe 768 Mo sur 3 815** : `api` 80 Mo, `worker` 73, `postgres` 44,
  `caddy` 14, `pg-backup` 1, le reste à l'hôte et à Docker (31 décembre 2026). La charge avec des
  joueurs n'est pas mesurée : la mémoire se surveille aux premiers tests.
- Le reste des ADR backend-01 et backend-05 vaut : fournisseur, pays, pile, sauvegardes.

## Sources

- https://docs.hetzner.com/cloud/servers/faq/ : « you can only rescale to server plans with a disk
  size equal to or larger than the current disk of your server », lue le 30 décembre 2026.
- Disques des types : `documents/refonte/notes/hebergement-faits-hetzner.md`, relevé du 4 décembre 2026.
