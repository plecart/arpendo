# ADR backend-05 — Coût mensuel

**Statut : Accepté, ligne « VM » et total du point 1, et taille visée par une montée au point 2, de la
« Décision », remplacés par l'ADR backend-13** le 31 décembre 2026, dont la ligne « Corrigé le » dit
que la CX23 et la CX33 d'ici valent de nouveau ; accepté le 7 décembre 2026 · proposé les 4 et 5 décembre 2026 · chantier 4 bis · voie T pour le calcul. Le fournisseur et
le cadre de charge ont été fixés par le mainteneur.

**Corrigé le** 22 décembre 2026 : la VM CX23 est à Helsinki, le repli de l'ADR 01 (« Décision »,
point 4), et non à Nuremberg — « Décision », point 1, et « Conséquences » corrigés. Le prix ne
change pas : 5,99 € HT par mois pour une CX23, le même à Nuremberg et à Helsinki
(https://www.hetzner.com/cloud/cost-optimized/, lue le 22 décembre 2026). La Storage Box reste en
Allemagne, à Falkenstein, son seul site allemand — Falkenstein et Helsinki
(https://www.hetzner.com/storage/storage-box/, lue le même jour). Aucune décision ne change.

**Corrigé le** 31 décembre 2026 : le montant de l'alerte de coût, cité du cadrage §13.11 à la
« Décision », point 2, passe de « 50 € puis 100 € HT » à 30 € TTC sur le projet Arpendo (cadrage
§18.26). Les postes sous alerte ne changent pas.

## Contexte

L'étude 04 chiffre 27,05 € HT, soit 32,46 € TTC par mois, pour dix joueurs chez Scaleway : c'était le
tableau du cadrage §13.7 jusqu'au 7 décembre 2026 (§18.11). Le mainteneur a retenu le 4 décembre une VM Hetzner, avec PostgreSQL sur la
VM (ADR 01, ADR 03). **Le 5 décembre, il a fixé le cadre** : au plus 10 joueurs simultanés, les offres
les moins chères possibles, et une montée de taille seulement au vu du trafic. Le compte est celui
d'un particulier : la TVA de 20 % s'ajoute partout (§13.7).

## Charge retenue

Ce sont des ordres de grandeur, non mesurés.
- **10 joueurs simultanés au premier plan**, c'est le pire cas : un lot toutes les 3 s chacun, soit
  environ 3,3 lots par seconde, et 10 flux SSE ouverts. À 20 ms de CPU par lot, cela occupe moins
  de 7 % d'un cœur.
- **En dehors** : environ 1 lot par minute par joueur en déplacement, app fermée.
- **Base** : moins de 1 Go par an.

## Décision

1. **[T] Les plus petites offres qui tiennent la charge, soit 10,72 € HT, environ 12,9 € TTC par
   mois :**

   | Poste | Offre | € HT par mois |
   |---|---|---|
   | VM | CX23 : 2 vCPU, 4 Go, 40 Go NVMe, IPv4 comprise, Helsinki | 5,99 |
   | Archives WAL-G | Storage Box BX11 : 1 To, en Allemagne | 3,20 |
   | Domaines | `arpendo.fr` et `arpendo.com`, déjà payés chez Scaleway | 1,53 |
   | **Total** | | **10,72 HT, soit 12,86 TTC** |

   - **CX23 est le moins cher des serveurs utilisables.** CPX02 (1 vCPU, 1 Go) coûte 6,49 € à
     Nuremberg et ne loge pas PostgreSQL, l'`api`, le `worker` et `caddy` dans 1 Go.
   - **La Storage Box** coûte la moitié du minimum de l'Object Storage (6,49 €).
   - **La sauvegarde de la VM par Hetzner** (20 % du serveur, 1,20 €) n'est pas prise : la VM se
     reconstruit par le script d'amorçage, et la base par WAL-G (ADR 03).
   - Le trafic est inclus jusqu'à 20 To par mois dans l'UE, et celui de la Storage Box est illimité.
2. **[T] On ne monte de taille que sur un signal observé.** Par ordre :
   - CPU au-dessus de 70 % en pointe, ou mémoire sous tension : CX33 (4 vCPU, 8 Go, 8,99 € HT) ;
   - disque rempli à plus de 70 % : idem ;
   - plus de 40 lots/s en pointe, soit environ 120 joueurs simultanés au premier plan : plusieurs
     processus (ADR 01).
   
   La facture est bornée par la capacité provisionnée, mais pas ce qu'un jeton d'API fuité
   provisionnerait : le jeton de la CI est en lecture et écriture (ADR 04), et un tel jeton peut
   créer des ressources. Les alertes sont donc sur Mapbox, Sentry et le compte Hetzner : une alerte
   de coût à 30 € TTC sur le projet, qui envoie un courriel sans plafonner la dépense (§13.11).

## Les autres options, pour mémoire

Coût TTC par mois. Les colonnes 50 et 500 joueurs suivent le cadre du lead ; ce sont des projections
hors du cadre fixé par le mainteneur.

| Option | 10 joueurs | 50 joueurs | 500 joueurs |
|---|---|---|---|
| **H — VM Hetzner, PostgreSQL sur la VM (retenue)** | **12,9 €** | 12,9 € | ≈ 25 € (CX43) |
| A — VM et PostgreSQL managé Scaleway (étude 04) | 32,5 € | 32,5 € | ≈ 69 € |
| A′ — Serverless Containers Scaleway (écartée) | 32,9 € | 32,9 € | ≈ 92 € |
| B — Vercel Pro et Neon Launch | ≈ 34 € | ≈ 46 à 66 € | ≈ 141 à 345 € |
| C — VM Hetzner et Neon toujours actif | ≈ 29 € | ≈ 29 € | ≈ 96 € |
| D — Render, Francfort | ≈ 21 € | non relevé | non relevé |

Ces chiffres datent du 4 décembre : prix Scaleway relus à la source, CPU actif et mémoire de Vercel à
Paris (cdg1), 0,106 $ par CU-h chez Neon, change supposé à 1 $ ≈ 0,86 €.

## Conséquences

- **H coûte environ 20 € TTC de moins par mois que l'étude 04.** En contrepartie, la base est à
  exploiter (ADR 03).
- Les hausses de Hetzner de 2026 (1er avril et 15 juin) sont déjà dans les prix relevés.
- Les pages produits de Hetzner affichaient « currently unavailable » sans session : la disponibilité
  de CX23 à Nuremberg, puis à Helsinki en repli, se vérifie dans la console (ADR 01).
- Hors de ce budget : un CDN ou un WAF de bordure à la publication publique (le §13.7 prévoyait celui
  de Scaleway, à revoir), Mapbox, Sentry (gratuit). Mapbox était « sur devis » pour l'étude 04 §3 ;
  sa réponse écrite du 7 décembre range le SDK pour Unity au plan standard à l'usage, avec un palier
  gratuit, sans en donner le seuil (`documents/refonte/questions-mapbox.md`).

## Sources

- Hetzner : https://www.hetzner.com/cloud/cost-optimized/ (CX23, CX33, CX43) et
  https://www.hetzner.com/cloud/regular-performance/ (CPX02), consultées le 4 décembre 2026 ;
  https://www.hetzner.com/storage/storage-box/ (BX11), lue en direct le 5 décembre 2026 ;
  https://docs.hetzner.com/cloud/billing/faq (alertes de coût, posées dans le menu « Usage » de la
  console : « a convenience feature rather than a spending limit ») et https://docs.hetzner.com/cloud/api/getting-started/generating-api-token
  (jetons « Read » ou « Read & Write »), lues le 8 décembre 2026 ;
  https://www.hetzner.com/storage/object-storage ; https://docs.hetzner.com/cloud/billing/faq ;
  https://www.hetzner.com/pressroom/statement-price-adjustment/.
- Scaleway : https://www.scaleway.com/en/pricing/virtual-instances/ et
  https://www.scaleway.com/en/pricing/managed-databases/, lues en direct le 4 décembre 2026.
- Vercel : https://vercel.com/docs/functions/usage-and-pricing ;
  https://vercel.com/docs/pricing/regional-pricing/cdg1. Neon : https://neon.com/pricing. Render :
  https://render.com/pricing.
- `documents/reference/01-cadrage.md` §13.7, §13.11.
