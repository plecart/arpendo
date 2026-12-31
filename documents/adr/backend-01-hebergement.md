# ADR backend-01 — Modèle d'hébergement

**Statut : Accepté, points 1 (type de VM) et 4 de la « Décision » remplacés par l'ADR backend-13** le
31 décembre 2026 ; accepté le 7 décembre 2026 · proposé le 4 décembre 2026 · chantier 4 bis. Le fournisseur et la base ont été choisis par
le mainteneur le 4 décembre : Hetzner, et PostgreSQL sur la VM. Le modèle d'exécution relève de la
voie T.

**Corrigé le** 22 décembre 2026 : la VM est à Helsinki (HEL1), en Finlande, et non à Nuremberg —
le repli du point 4 de la décision. CX23 était indisponible à Nuremberg comme à Helsinki quand #157
a créé la VM, une CPX02 à Helsinki, que #47 passe en CX23 sur place (cadrage §13.7, §18.17).
« Options », H, et « Décision », point 1, sont corrigés ; aucune décision ne change. Les archives
WAL-G restent en Allemagne (#47, décision 1), sur une Storage Box à Falkenstein, le seul site
allemand des Storage Box (ADR backend-05, « Corrigé le » du même jour).

## Contexte

L'étude 04 du studio (`livrables/04-architecture-mvp.md`, statuée) arrête un flux poussé en SSE,
repris par `Last-Event-ID` depuis `game_event`, avec un battement toutes les 15 à 30 s et une
interrogation au même curseur en repli. Valkey et FCM sortent. L'`api`, à processus unique, diffuse
depuis sa mémoire les captures qu'elle applique et apprend les événements du `worker` par
`LISTEN/NOTIFY`. Ses compteurs de débit et le jeton `tk.` partagé vivent aussi en mémoire : l'étude
l'écrit comme **une hypothèse liée à l'hébergement**, seule pièce rouverte ici. Le `worker` passe la
partie à « terminée » à `ends_at` et rejoue le journal, neutralise, et purge les positions chaque
heure. Un joueur au premier plan envoie un lot toutes les 3 s environ.

Le mainteneur a demandé de challenger Vercel et Neon, qu'il emploie sur Spell Army. Il a ensuite
préféré Hetzner, où il a déjà un compte et un projet.

## Options

- **H — VM Hetzner** : `docker compose` (`caddy`, `api`, `worker`, PostgreSQL), à Helsinki.
- **A — VM Scaleway et PostgreSQL managé**, sur réseau privé : c'est l'étude 04.
- **A′ — Serverless Containers de Scaleway** et la même base.
- **B — Fonctions Vercel et Neon.**
- **C — Une VM et Neon.**
- **D — Render**, PaaS américain à processus durable, relevé pour comparaison.

### Ce que devient chaque pièce de l'étude 04

| Pièce | H et A : processus durable sur une VM | A′ : conteneurs gérés | B : fonctions et Neon |
|---|---|---|---|
| Flux SSE et reprise | Inchangé : `flush_interval -1` est déjà dans le Caddyfile | Une requête dure 60 min au plus ; la passerelle reste à éprouver | Coupé à la durée maximale (300 s en Hobby, 800 s en Pro), puis reconnexion toutes les 5 à 13 min. Chaque reconnexion compte dans le débit « 20 ouvertures par 10 min » |
| Diffusion, `LISTEN/NOTIFY` | Mémoire du processus ; connexion locale | Mémoire de l'`api` ; le `worker` pose problème (ligne « fin ») | Pas de mémoire commune. `LISTEN` exige l'URL directe et un calcul toujours actif, et la mise en veille coupe l'écoute sans erreur. Il faut faire interroger le journal par chaque flux |
| Compteurs, `tk.` | En mémoire : l'hypothèse de l'étude tient | En mémoire | En base |
| Verrou par partie | `SELECT … FOR UPDATE` sur la partie (ADR 03) | Le même | Le même, à travers le pooler |
| Fin à `ends_at`, à l'heure et une fois | Boucle du `worker`, transition idempotente (ADR 03) | Le `worker` ne peut pas être une boucle : ces conteneurs ne sont « pas conçus » pour une tâche de fond. Il faut des déclencheurs cron qui appellent des routes | Schedules, en bêta : Hobby toutes les 15 min avec 15 min de gigue, Pro chaque minute. Doublons possibles |
| Rejeu, purge horaire | Le `worker` | Déclencheurs cron | Planifications |
| Démarrage à froid | Aucun | Aucun pour l'`api` | Aucun chiffre publié pour Python ; Neon se réveille en quelques centaines de ms |
| Migrations hors démarrage | `compose run --rm`, déclenché par SSH | Les Serverless Jobs n'ont pas de réseau privé : il faut une route protégée | Depuis la CI, sur l'URL publique de Neon |

**A′ est écarté par la vérification que le lead a demandée.**
- La FAQ des Serverless Containers (mise à jour le 1er décembre 2026) les dit conçus pour des
  requêtes HTTP, pas pour des tâches de fond, et renvoie vers les Serverless Jobs. Aucune page ne dit
  si une instance tenue par un minimum de 1 garde son processeur hors requête.
- Les Serverless Jobs ne prennent pas en charge les réseaux privés (FAQ mise à jour le
  6 novembre 2026 ; aucune annonce contraire au journal des nouveautés). Ils ne peuvent donc joindre
  la base ni pour le `worker`, ni pour les migrations.
- Il resterait des déclencheurs cron appelant des routes, et une route de migration protégée par
  jeton : deux mécanismes de plus que sur une VM, pour le même prix.

**B est écarté** pour trois mécanismes de plus (interrogation par flux, coupures, tâches en bêta) et
un palier payant dès le premier joueur : le DPA de Vercel ne vise que Pro et Enterprise, et Hobby est
limité à un « personal or non-commercial use ». **C et D** sont écartés par le choix du mainteneur
(ADR 03, ADR 06).

## Décision

1. **[V, tranché le 4 décembre 2026] Une VM Hetzner Cloud CX23** (2 vCPU, 4 Go, IPv4 comprise), à
   Helsinki (HEL1), dans le compte Hetzner du mainteneur, dans un projet dédié à Arpendo.
2. **[T] Le compose de production de l'étude 04, sans Valkey et avec la base** :
   - `caddy`, seul exposé en 443 ;
   - `api`, un seul processus uvicorn (sans `--workers`) ;
   - `worker`, une boucle ;
   - `postgres`, sans port publié (ADR 03) ;
   - `pg-backup`, pour la sauvegarde de base quotidienne (ADR 03).
3. **[T] Le Cloud Firewall de Hetzner n'ouvre que le 443.** La CI ouvre le 22 à sa propre IP le temps
   d'un déploiement, puis le referme (ADR 04).
4. **[T] Le premier geste** : vérifier dans la console que CX23 est disponible à NBG1. La page
   produit affichait « currently unavailable » sans session. Sinon : Helsinki (HEL1), dans l'UE.

## Conséquences

- **L'étude 04 tient sans retouche** : le `worker` reste une boucle, et `LISTEN/NOTIFY` et les
  migrations restent locaux. Les règles 2 et 3 du cadrage §13.9 sont satisfaites comme il les
  décrit.
- **Plafond du processus unique**, estimé et non mesuré : un cœur, environ 20 ms par lot, soit près de
  50 lots/s, c'est-à-dire environ 500 joueurs à 30 % au premier plan. Au-delà, l'extension se fait
  sans Valkey : N processus, un `NOTIFY` à chaque capture validée, un `LISTEN` par processus.
- **La mémoire se perd à chaque redémarrage** : compteurs remis à zéro, `tk.` réémis, flux reconnectés
  par `Last-Event-ID`. Le journal fait foi.
- **La VM n'est plus jetable** au sens du §13.11 : elle porte la base. Sa reconstruction passe par le
  script d'amorçage, puis par la restauration depuis la Storage Box (ADR 03).
- **Aucun PaaS chez Hetzner** : rien de géré au-dessus de la VM, mais rien à contourner non plus.

## Sources (consultées le 4 décembre 2026)

- Hetzner : https://www.hetzner.com/cloud/cost-optimized/ (CX23) ; https://docs.hetzner.cloud/whats-new
  (journal des nouveautés, dernière entrée le 1er décembre 2026, sans PostgreSQL managé) ;
  https://docs.hetzner.com/cloud/firewalls/overview.
- Scaleway, dépôt `scaleway/docs-content` : `pages/serverless-containers/faq.mdx` (« Can I use
  Serverless Containers for background tasks? », mis à jour le 1er décembre 2026) ;
  `pages/serverless-jobs/faq.mdx` (réseau privé non pris en charge, mis à jour le 6 novembre 2026) ;
  `changelog/may2025/2025-05-07-containers-added-request-timeout-up-to-1h.mdx`.
- Vercel : https://vercel.com/docs/functions/limitations ; https://vercel.com/docs/schedules/limits ;
  https://vercel.com/docs/schedules/concepts ; https://vercel.com/docs/functions/websockets ;
  https://vercel.com/legal/terms (section 4) ; https://vercel.com/legal/dpa.
- Neon : https://neon.com/docs/connect/connection-pooling ; https://neon.com/docs/introduction/scale-to-zero.
