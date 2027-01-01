# Arpendo — infra

Deux piles Docker Compose, un seul paquet applicatif (cadrage §13.0) :

| Fichier | Rôle | Qui la lève |
|---|---|---|
| `docker-compose.yml` | la pile **locale** : PostgreSQL en conteneur, `api` en `--reload`, `worker` ; la base publiée sur la boucle locale, l'api sur toutes les interfaces | `just up`, depuis la racine, avec le `.env` de la racine — README d'`api/` |
| `compose.prod.yml` + `Caddyfile` | la pile de **production**, une VM CX23 à Helsinki (ADR `backend-13`) : `caddy`, `api`, `worker`, et la base sur la même machine — `postgres` et `pg-backup` (ADR `backend-03`) | le workflow `deploy`, à chaque tag — voir « Le déploiement par la CI » |
| `site/` | les pages publiques d'`arpendo.fr`, servies telles quelles — voir « Topologie de production » | `caddy` ; sur le poste, « Servir les pages sur le poste » |
| `postgres/Dockerfile` | l'image `postgres` de production : l'officielle, plus WAL-G — voir « L'image `postgres` » | le job `image` de la CI la construit, le job `publication` la pousse sur `ghcr.io` |
| `deployer.sh` | le déploiement d'un tag sur le serveur — voir « Le déploiement, côté serveur » | le workflow `deploy`, par SSH |
| `amorcage.sh` | la préparation d'une VM neuve, jusqu'au premier déploiement — voir « L'amorçage d'une VM neuve » | le porteur, une fois, en root |

## Topologie de production

```
Internet ──443/tcp──▶ caddy ─┬─ API_DOMAIN ──▶ api:8000              réseau 10.89.45.0/24, interne
                      (TLS,  │                 worker                (sous-réseau fixé, hors du
                      X-Forwarded-For)                                pool par défaut de Docker)
                             └─ SITE_DOMAIN ─▶ /srv (infra/site/, lecture seule)
                                   /v1/auth/nonce, /v1/compte/suppression-web ──▶ api:8000
                                api, worker ──▶ postgres:5432
                                                  │ wal-g wal-push       ┐
                                pg-backup ──▶ postgres (backup-push)     ├─ SSH 23 ─▶ Storage Box
                                                                         ┘
```

**Ce qui est exposé : le port 443 de `caddy`, et rien d'autre.** `api`, `worker`, `postgres` et
`pg-backup` n'ont aucun `ports:` ; ils se joignent par nom de service sur le réseau du compose,
dont le sous-réseau est **fixé** (`ipam`) parce que `api` ne croit le `X-Forwarded-For` que d'un
pair de ce CIDR (`FORWARDED_ALLOW_IPS`, cadrage §13.7). Il est pris **hors** du pool que Docker
distribue lui-même (172.17–172.31.0.0/16, 192.168.0.0/16) : un /24 posé dedans entre en collision
avec tout projet voisin qui aurait décroché ce /16 (« Pool overlaps with other one », mesuré).

Le nom de projet est `arpendo` (`name:` en tête du fichier), jamais celui du répertoire : `infra`
est déjà le projet de la pile de développement, et un `down` sur ce fichier la viserait.
`COMPOSE_PROJECT_NAME` le surcharge : une préproduction, hors du MVP (ADR `backend-04`), serait un
second projet sur la même VM — second `.env`, second sous-réseau, second sous-domaine.

`caddy` ne dépend d'`api` que par `service_started`, pas `service_healthy` : un reverse proxy
réessaie à chaque requête, et conditionner son démarrage à la santé de l'api empêcherait
l'émission du certificat tant que la base n'est pas jointe — au premier déploiement, un site noir
au lieu d'un 502.

Caddy sert **deux sites** en TLS automatique, sur le même port 443 : `{$API_DOMAIN}` (l'api) et
`{$SITE_DOMAIN}` (`arpendo.fr`). Le port 80 étant fermé par le pare-feu du fournisseur (§13.10), le
défi ACME se fait en **TLS-ALPN-01 sur 443** ; HTTP/3 est désactivé (`protocols h1 h2`) puisque seul
TCP 443 est publié. Le `reverse_proxy` de l'api porte `flush_interval -1` sur toutes les réponses :
la SSE n'est jamais tamponnée (§13.7), sans dépendre du chemin de sa route ni de l'heuristique de
type MIME de Caddy.

**`arpendo.fr`, servi par le même `caddy`** (ADR `backend-07`, `backend-10`, `backend-12`) : ses
pages statiques, que `file_server` sert depuis `infra/site/` monté en lecture seule sur `/srv`, et
**deux routes de l'api relayées au chemin exact** — `/v1/auth/nonce` et `/v1/compte/suppression-web`
—, pour que la page de suppression de #155 appelle l'api depuis sa propre origine, sans CORS. Le
path matcher de Caddy est exact sans joker (doc Caddy « Request matchers », lue le 22 décembre
2026) : le reste de l'api ne s'atteint que par `API_DOMAIN`.

`infra/site/` porte les pages — politique de confidentialité, suppression du compte (#155),
conditions d'utilisation (#223), dont le pied cite la source de la carte de la page des couleurs et la date de ses
données (`client/README.md`, « L'interface ») —, sans étape de construction. Ses polices et ses images sont
commitées : « Refaire les polices et le signe » dit d'où elles viennent.

- **Les chemins sont sans extension** : `try_files` rend `suppression-du-compte.html` à
  `/suppression-du-compte`. L'adresse en `.html` de chaque page y renvoie, en 301 : une page
  ajoutée ajoute sa ligne `redir`. Un chemin inconnu rend 404, la racine `/` comprise.
- **`/configuration.json`** rend `{"google_web_client_id": …}`, l'identifiant que `caddy` reçoit par
  `GOOGLE_WEB_CLIENT_ID` : la page ne le recopie pas, et ne peut pas diverger de l'`aud` de l'api.
- **Les en-têtes** — partout, `X-Content-Type-Options: nosniff`, `Referrer-Policy:
  strict-origin-when-cross-origin` et une politique de sécurité du contenu **sans aucun script**, où
  polices, images et styles viennent du site seul. À `/suppression-du-compte`, la politique ajoute
  le script de la page et ce que demande Google Identity Services
  (`documents/setup/google-oauth.md` §3), avec
  `Cross-Origin-Opener-Policy: same-origin-allow-popups`. Caddy compare le chemin **normalisé** :
  `//suppression-du-compte`, `/x/../suppression-du-compte` ou `/suppression%2Ddu-compte` servent la
  même page avec la même politique. Une autre casse, une barre finale ou `.html` reçoivent la
  politique sans script (mesuré le 26 décembre 2026, Caddy 2.11.4).
- **La compression** : `encode` rend en Zstandard ou en gzip, au choix du navigateur, les pages, la
  feuille de style, le script, les licences et les SVG — le grand signe passe de 216 Ko à 16 au plus
  (mesuré le 29 décembre 2026). Les polices, déjà compressées, partent telles quelles. Les deux
  routes relayées en sortent, et le domaine de l'api n'a pas d'`encode`.

`api/tests/test_compose_prod.py` garde les deux relais et eux seuls, le montage en lecture seule,
les redirections, la compression et ses bornes, les en-têtes et l'ensemble exact des sources de
chaque politique, chaque variable du `Caddyfile` sous `:?` et la valeur de poste de `SITE_DOMAIN`,
distincte d'`API_DOMAIN` ; `api/tests/test_site.py`, les pages elles-mêmes : rien en ligne ni de
tiers, leurs textes, les caractères que couvrent les polices, les couleurs de la spec UX §1.5 et les
licences.

**Let's Encrypt seul.** Par défaut, Caddy essaie Let's Encrypt puis ZeroSSL (doc Caddy « Automatic
HTTPS », « Issuer fallback », lue le 22 décembre 2026). Le Caddyfile épingle l'émetteur dans ses
options globales — `acme_ca https://acme-v02.api.letsencrypt.org/directory`, le répertoire de
production (doc Let's Encrypt « ACME Protocol Updates », « API Endpoints ») —, si bien que
l'enregistrement CAA `0 issue "letsencrypt.org"` d'`arpendo.fr` suffit à le nommer, sans repli qui
le contredise (« Le DNS, chez Scaleway ») ; `arpendo.com`, qui n'héberge rien, n'autorise
aucun émetteur. `letsencrypt.org` est l'identifiant CAA de Let's Encrypt (doc Let's Encrypt
« CAA », lue le 22 décembre 2026 : « Let's Encrypt's identifying domain name for CAA is
letsencrypt.org »).

## Durcissement — la table du cadrage §13.10, ligne à ligne

Chaque service de `compose.prod.yml` porte, par l'ancre `x-durci` ou en propre :

| Mesure | Dans le fichier | Gardé par |
|---|---|---|
| Un seul port publié | `ports: ["443:443"]` sur `caddy` seul | `test_seul_caddy_publie_un_port_et_c_est_443` |
| Non-root | `user:` sur `caddy` (65534), `postgres` et `pg-backup` (999, l'utilisateur `postgres` de l'image) ; `USER arpendo` dans `api/Dockerfile` pour `api` et `worker` | `test_chaque_service_tourne_sous_un_utilisateur_non_root` |
| Lecture seule + tmpfs | `read_only: true` ; `/tmp` pour `api`, `worker` et `pg-backup`, `/var/run/postgresql` et `/tmp` pour `postgres`, `/config` (mode 1777) pour `caddy` | `test_chaque_service_a_un_systeme_de_fichiers_en_lecture_seule` |
| Aucune capacité superflue | `cap_drop: [ALL]`, `no-new-privileges` ; **un seul réajout**, `NET_BIND_SERVICE` sur `caddy` | `test_chaque_service_abandonne_toutes_les_capacites` |
| Socket Docker jamais monté | aucun volume `docker.sock` | `test_aucun_service_ne_monte_le_socket_docker` |
| Images épinglées par empreinte | `caddy:2@sha256:…` ; les images du dépôt sont `${ARPENDO_IMAGE:?…}` et `${POSTGRES_IMAGE:?…}`, publiées par #47 — l'empreinte de la base est sur le `FROM` de `postgres/Dockerfile` | `test_images.py` |
| Limites de ressources | `mem_limit` et `cpus` par service : 1 536 Mo en tout, dimensionnés pour les 2 Go d'une CPX12 et gardés sur les 4 Go de la CX23, et moins d'un vCPU chacun (« Dimensionnement », en tête du fichier) | `test_chaque_service_est_borne_redemarre_et_sonde`, `test_les_plafonds_de_tous_les_services_tiennent_dans_la_machine` |
| Redémarrage et sondes | `restart: unless-stopped` ; `healthcheck` sur chaque service — celui du `worker` redéclaré sur la fraîcheur de son battement, `pg_isready` pour `postgres` et pour `pg-backup`, qui y vérifie qu'il joint le serveur — sans s'authentifier | idem |
| Arrêt gracieux | `stop_grace_period: 30s` sur **chaque** service (§13.7 : « ne jamais s'en remettre au défaut », 1 s sur Docker 29.2.1) ; borne uvicorn sous `:?` pour `api`, `grace_period 25s` du Caddyfile pour `caddy` — tous deux sous le délai ; arrêt rapide de `postgres` (SIGINT, le `STOPSIGNAL` de l'image), piège SIGTERM de la boucle de `pg-backup` — mesuré le 13 décembre 2026, les deux sortent en 0 en moins d'une seconde | `test_compose_prod.py`, `test_compose.py` |

Les gardes tournent dans `just test` ; ils lisent le YAML, pas Docker.

**L'`api` tourne sur un seul processus** (ADR `backend-01`) : son limiteur compte en mémoire, et
deux processus tiendraient chacun leurs compteurs. `api/tests/test_rate_limit.py` refuse
`--workers`, `UVICORN_WORKERS` et `WEB_CONCURRENCY` dans l'image comme dans les services du paquet
des deux composes.

**Pourquoi `NET_BIND_SERVICE`, et pourquoi pas ailleurs.** Ce n'est pas pour le port : dans un
conteneur Docker, 443 n'est pas privilégié (`ip_unprivileged_port_start=0` dans l'espace réseau —
mesuré, un `bind` sous un uid quelconque sans aucune capacité réussit). La raison est que
`/usr/bin/caddy` porte une **capacité de fichier** (`getcap` → `cap_net_bind_service=ep`) et que le
noyau refuse l'`exec` d'un tel binaire quand la capacité manque à l'ensemble *bounding* :
`operation not permitted`, avant la première ligne de journal.

## Le volume de Caddy — nommé, jamais un bind, et rien à préparer

Caddy doit **persister** `/data` (certificats, clés, compte ACME — la doc officielle : « must not be
treated as a cache » ; le perdre à chaque redéploiement épuiserait la limite d'émission de Let's
Encrypt). C'est le volume nommé `caddy-data`, et `caddy` tourne sous `65534` sans qu'aucun `chown`
soit nécessaire : l'image officielle livre `/data/caddy` en **`1777`** (sticky), un volume **nommé**
neuf est initialisé depuis l'image et en hérite, et Caddy y crée `certificates/`, `pki/`, `locks/`
en `700 nobody` à son premier démarrage — mesuré. Le répertoire `/data` lui-même reste `root 755`,
Caddy n'y écrit jamais. Un **bind** vers un répertoire de l'hôte n'hériterait de rien : Caddy ne
pourrait pas y écrire, d'où le volume nommé et pas autre chose. `/config`, en tmpfs, est vide au
montage et porte pour cela un `mode` explicite.

Le constater, sur une machine où le volume existe (`arpendo_` est le nom de projet, que
`COMPOSE_PROJECT_NAME` changerait) :

```
docker run --rm -v arpendo_caddy-data:/data <image caddy du compose> stat -c '%u %a %n' /data/caddy /data/caddy/certificates
# → 0 1777 /data/caddy, puis 65534 700 /data/caddy/certificates après le premier démarrage
```

## La base — `postgres` et `pg-backup`

PostgreSQL vit sur la VM, en conteneur, archivé sur une Storage Box Hetzner par WAL-G (ADR
`backend-03`, décision 2). Deux services, une seule image — celle du dépôt, désignée par
`${POSTGRES_IMAGE:?…}` (voir « L'image `postgres` ») :

- **`postgres`** — le serveur, avec l'archivage continu sur sa ligne de commande :
  `archive_mode=on`, `archive_command=wal-g wal-push %p`, `archive_timeout=60`. Chaque WAL part
  chez WAL-G, un WAL incomplet au bout d'une minute : on perd au plus une minute environ. Ses
  données sont le volume nommé `postgres-data`. L'`api` et le `worker` le joignent par
  `postgres:5432` : le compose compose leur `DATABASE_URL` avec le même `POSTGRES_PASSWORD` que la
  base reçoit, et ils attendent qu'elle soit saine.
- **`pg-backup`** — la boucle `postgres/pg-backup.sh` : `wal-g backup-push` une fois par jour —
  au démarrage seulement si la dernière sauvegarde réussie a 24 h ou plus —, puis, seulement après
  une sauvegarde réussie, `wal-g delete retain FULL 7 --confirm` (voir « La rétention » plus bas).
  Il monte `postgres-data` **en lecture seule** : `backup-push` lit les fichiers et reçoit
  l'étiquette de sauvegarde par sa connexion (mesuré le 13 décembre 2026 : `backup-push`,
  `delete retain` et `backup-list` sortent en 0 sur le volume monté `:ro`). Il se connecte par
  `PGHOST=postgres` avec les identifiants de la base.

**Le marqueur.** Après chaque sauvegarde réussie, la boucle date le fichier
`/var/lib/arpendo-sauvegarde/marqueur` (`BACKUP_MARKER`), sur le volume nommé `backup-marker`. Le
`worker` monte ce volume **en lecture seule** au même chemin et en lit l'âge : il ne peut pas
faire taire l'alerte qu'il émet. L'image crée le répertoire à `postgres` ; un volume nommé neuf en
hérite, et `pg-backup` y écrit sans rien préparer (mesuré le 13 décembre 2026).

**La rétention.** La commande est celle de l'ADR `backend-03`, au mot près : `wal-g delete
retain FULL 7 --confirm`, qui garde les 7 dernières sauvegardes complètes **en nombre** (doc de
WAL-G, « delete ») et les WAL qui les suivent. Avec une sauvegarde par jour, la plus ancienne gardée
a de 6 à 7 jours selon l'heure : on restaure à la minute sur 6 à 7 jours, et rien n'est conservé
plus de 7 jours, hors des instantanés de la Storage Box — 14 jours au plus en tout (cadrage §12.3) — tant que la boucle
tourne et que ses sauvegardes réussissent. Une sauvegarde en échec, ou un service arrêté,
suspend la rétention : les archives vieillissent au-delà, et le `worker` alerte à 26 h. Ce qui
pourrait rogner la fenêtre, et ce qui le tient :

| Cas | Ce qui le tient |
|---|---|
| un redémarrage, qui pousserait une sauvegarde de plus dans le compte — sans alerte, le marqueur restant frais | la boucle finit d'abord le jour entamé : un marqueur de moins de 24 h la fait attendre ce qu'il en reste, au plus une sauvegarde par jour quel que soit le nombre de redémarrages |
| un marqueur daté du futur (horloge reculée, fichier touché à la main) | l'attente est bornée à 24 h |
| un marqueur absent, ou dont la date ou l'heure ne se lisent pas | sauvegarde tout de suite : une de trop plutôt qu'une de moins |
| une sauvegarde en échec | la rétention ne suit qu'une sauvegarde réussie : rien n'est effacé, et le `worker` alerte à 26 h |
| une restauration, qui recule le numéro de segment | la base restaurée prend une timeline plus haute, et `retain` range par timeline d'abord (« Restaurer la base ») |
| une base neuve, qui repart à la timeline 1 | `arpendo-deployer` refuse de la créer sur l'archive d'une autre (« Restaurer la base »). Une montée majeure, dont la base est déjà en place, lui échappe : lui donner un répertoire neuf |

`api/tests/test_compose_prod.py` joue la boucle avec un faux `wal-g` et une horloge arrêtée, un cas
par état du marqueur au démarrage ; la commande de rétention y est épinglée au mot près.

**Ce que surveille le `worker`**, chaque heure (README d'`api/`, « Le worker ») : il lit
`archive_mode` et `pg_stat_archiver` sur `postgres`, puis l'âge du marqueur, et émet une alerte
Sentry de niveau erreur, jamais échantillonnée, par cause — **archivage en échec** quand le dernier
échec est postérieur au dernier succès, **sauvegarde trop ancienne** quand le marqueur a plus de
26 h ou qu'il manque. Au tout premier démarrage, avant la première sauvegarde, la seconde part :
c'est attendu (relevé le 31 décembre 2026 : une fois, une seconde avant la fin de la sauvegarde).
Une base où `archive_mode` vaut `off` ne déclenche rien.

**WAL-G se règle par l'environnement**, le même pour les deux services (ancre `x-walg`) :

| Variable | Rôle | Dans le `.env` du serveur |
|---|---|---|
| `WALG_SSH_PREFIX` | `ssh://<hôte>/home/<répertoire>` de la Storage Box : WAL-G prend ce chemin comme absolu et crée le répertoire (source v3.0.10), et seul `/home/` y est inscriptible (doc Hetzner) ; confirmé à la première archive, le 31 décembre 2026 | oui |
| `SSH_PORT` | 23 pour une Storage Box | oui |
| `SSH_USERNAME` | l'utilisateur de la Storage Box | oui |
| `SSH_PRIVATE_KEY_PATH` | `/run/secrets/walg-ssh-key`, la clé dans le conteneur | non — fixé par le compose |
| `SSH_PRIVATE_KEY_HOST_PATH` | le chemin de la clé sur l'hôte, montée en lecture seule dans les deux services | oui |
| `WALG_LIBSODIUM_KEY` | la clé de chiffrement côté client, 32 octets en hexadécimal | oui |
| `WALG_LIBSODIUM_KEY_TRANSFORM` | `hex` | non — fixé par le compose |
| `WALG_PREVENT_WAL_OVERWRITE` | `true` : un WAL déjà archivé n'est jamais remplacé par un autre contenu, l'archivage échoue à sa place (« Restaurer la base », fin) | non — fixé par le compose |
| `POSTGRES_PASSWORD` | le mot de passe de la base, sans caractère réservé d'URL | oui |
| `POSTGRES_IMAGE` | la référence de l'image publiée | non — `deploiement.env`, écrit à chaque déploiement (« Le déploiement, côté serveur ») |

Toutes celles du `.env` sont exigées sous `:?` et portent une valeur de poste **factice** dans
`.env.example` — jamais réelle. `api/tests/test_compose_prod.py` garde le tout : les gardes de
durcissement sans exception, aucun port, les trois réglages d'archivage, un tour de la boucle joué
par `sh` avec un faux `wal-g` (l'ordre, le marqueur, l'arrêt sur SIGTERM), les données en lecture
seule dans `pg-backup`, le marqueur en lecture seule dans le `worker`, chaque garde `:?` et sa
valeur de poste.

**Ce que ces tests ne prouvent pas** (décision 7 de #153) : aucune sauvegarde réelle, ni Storage Box
simulée, ni restauration. L'archivage réel est relevé sur la machine (« Ce qui se vérifie sur la
machine »), et la restauration se joue à la main (« Restaurer la base »).

### La clé d'hôte de la Storage Box — que WAL-G ne vérifie pas

WAL-G joint la Storage Box par le client SSH de Go, et non par `ssh` : ni `known_hosts` ni
`StrictHostKeyChecking` ne le concernent. Ce client accepte **toute** clé d'hôte —
`HostKeyCallback: ssh.InsecureIgnoreHostKey()`, sous le commentaire `// TODO: Allow checking SSH
host keys if it's needed` (`pkg/storages/sh/storage.go`, `NewStorage`) —, et aucune variable ne
permet d'en épingler une : le stockage SSH ne lit que `SSH_PORT`, `SSH_PASSWORD`, `SSH_USERNAME` et
`SSH_PRIVATE_KEY_PATH` (`pkg/storages/sh/configure.go` ; `docs/STORAGES.md`, « SSH »). Dépôt
`wal-g/wal-g` au tag v3.0.10, celui de l'image, lu le 22 décembre 2026.

Ce qui tient quand même, face à un tiers placé entre la VM et la Storage Box :

- **il ne lit ni ne modifie une archive** : chacune est chiffrée côté client par libsodium
  (`WALG_LIBSODIUM_KEY`), avec l'algorithme `secretstream` (doc WAL-G, `docs/README.md`), qui
  détecte au déchiffrement un message modifié, tronqué, retiré ou réordonné (doc libsodium,
  « Encrypted streams and file encryption », lue le 22 décembre 2026) ;
- **il ne se fait pas passer pour la VM auprès de la vraie Storage Box** : l'authentification par
  clé signe l'identifiant de la session en cours (RFC 4252, §7) ; la clé privée ne quitte pas
  l'hôte, et sa signature ne sert dans aucune autre session.

Ce qui reste exposé : il peut **accepter puis jeter** les archives — raisonné, non éprouvé.
`wal-push` et `backup-push` réussiraient, `pg_stat_archiver` ne compterait aucun échec et le
`worker` n'alerterait pas : seule une restauration le verrait. Il pourrait
aussi resservir, à une restauration, une archive authentique mais ancienne ; que WAL-G le détecte
n'est pas vérifié. L'exercice du 1er janvier 2027 a relu toutes les archives qu'il a demandées, et aucune
version de WAL-G ne sait vérifier la clé, v3.0.11 et `master` compris (lus le 31 décembre 2026). Le
mainteneur garde donc ce risque jusqu'au prochain exercice (#48, décision 9).

**Une vérification à la main, avant la première archive d'une VM neuve** : sur la VM, après l'amorçage
et avant le premier déploiement, par « Accès d'administration ». Depuis la VM, parce que c'est
son chemin qu'on veut voir, et que la Storage Box ne répond hors du réseau de Hetzner que si
« External Reachability » est activé (doc Hetzner « Access with SSH/rsync/BorgBackup », modifiée
le 18 septembre 2026) ; il est désactivé, et la VM l'atteint (relevé le 31 décembre 2026). L'hôte est
celui de `WALG_SSH_PREFIX` :

```
ssh-keyscan -p 23 <hôte de la Storage Box> | ssh-keygen -lf -
```

Chaque empreinte `SHA256:` rendue doit figurer parmi celles que Hetzner publie pour ses Storage
Box (https://docs.hetzner.com/storage/storage-box/general, « SSH host keys », modifiée le
18 septembre 2026), relues à la source le jour même. Une empreinte absente de la liste : arrêt,
aucun déploiement. La page ne dit pas que le port 23 présente ces clés-là : c'est ce que la
comparaison établit, pour le jour où elle est faite et le chemin qu'elle a pris. Le 31 décembre 2026,
les trois empreintes du port 23 étaient celles que Hetzner publie.

## L'image `postgres` — l'officielle, plus WAL-G

`postgres/Dockerfile` (ADR `backend-03`, décision 2) part de `postgres:17` épinglée par empreinte
et y ajoute le binaire WAL-G, épinglé par sa version et sa somme SHA-256. `ADD --checksum` vérifie
la somme au téléchargement : une somme fausse fait échouer la construction, par le message
`digest mismatch` de BuildKit. Le job `image` de la CI construit l'image, rejoue la construction
avec une somme fausse et exige cet échec, lance `wal-g --version`, puis passe l'image aux deux
appels Trivy de la politique de #45 — rapport informatif, puis porte sur les critiques
corrigeables. Le job `publication` la pousse sur `ghcr.io` avec celle du paquet (« Le déploiement
par la CI »).

La même majeure partout : le compose local tire l'officielle `postgres:17` (le poste n'archive
rien), la CI teste sur `postgres:17`, et l'image de production en part. `api/tests/test_images.py`
tient les trois à la même majeure, jamais à la même empreinte : Dependabot monte le compose
(écosystème `docker-compose` sur `/infra`) et le Dockerfile (`docker` sur `/infra/postgres`) par
deux PR distinctes. Les majeures 18 et suivantes sont refusées sur les deux, et
`api/tests/test_dependabot.py` lit chaque refus dans son propre fichier.

**`gosu` est retiré de l'image.** Il portait la seule vulnérabilité critique corrigeable de la base
(CVE-2025-68121, `crypto/tls` de Go 1.24.6), et rien ne s'en sert : les conteneurs tournent sous
`999:999`, et l'entrypoint de l'image ne l'appelle qu'en root. Démarrée en root, l'image échoue
donc, au lieu de redescendre en `postgres`.

### Monter WAL-G — à la main

Dependabot ne suit pas un binaire téléchargé : la montée se fait à la main, en trois temps.

1. **Lire la version et sa somme.** La version sur la page des releases de `wal-g/wal-g` ; l'asset
   est `wal-g-pg-22.04-amd64` — x86-64, l'architecture de la VM. La somme est publiée deux fois,
   à comparer : par GitHub pour l'asset, et par le projet dans le fichier `.sha256` voisin.

   ```
   gh api repos/wal-g/wal-g/releases/tags/<version> \
     --jq '.assets[] | select(.name == "wal-g-pg-22.04-amd64") | [.name, .digest] | @tsv'
   gh release download <version> -R wal-g/wal-g -p 'wal-g-pg-22.04-amd64.sha256' -O -
   ```

2. **Changer les deux `ARG`** de `postgres/Dockerfile` : `WALG_VERSION` et `WALG_SHA256` (la somme
   sans le préfixe `sha256:`).

3. **Vérifier**, depuis la racine du dépôt :

   ```
   docker build --tag arpendo-postgres:dev infra/postgres
   docker run --rm --user 999:999 arpendo-postgres:dev wal-g --version
   docker run --rm --user 999:999 --entrypoint ldd arpendo-postgres:dev /usr/local/bin/wal-g
   ```

   La version lue doit être la nouvelle, et `ldd` ne doit lier que la libc et la libm de la base
   Debian (la v3.0.10 intègre libsodium) : une bibliothèque `not found` est un binaire qui
   n'archivera pas. Sous Git Bash, préfixer `MSYS_NO_PATHCONV=1` à la commande `ldd`, sans quoi
   le chemin du binaire est réécrit. La CI rejoue la construction, la somme fausse,
   `wal-g --version` et Trivy.

## Le déploiement, côté serveur

`deployer.sh`, que l'amorçage installe à `/usr/local/sbin/arpendo-deployer` et que le workflow
`deploy` lance par SSH, le tag pour seul argument (ADR `backend-04`, « Décision », 2). La clé de
déploiement ne peut rien lancer d'autre, en root : ce qui n'est pas un tag `vX.Y.Z` est refusé en
sortie 2, avant tout effet. Le commentaire de tête du script porte le contrat.

| Sous `/opt/arpendo` | Ce qu'il porte | Qui l'écrit |
|---|---|---|
| `depot/` | un clone du dépôt public, en tête détachée sur le tag déployé : le `compose.prod.yml` et le `Caddyfile` de ce tag | l'amorçage le clone ; chaque déploiement l'extrait |
| `.env` | les secrets et les réglages que `compose.prod.yml` interpole, hors des trois de `deploiement.env`, `root 600` (ADR `backend-04`, « Décision », 5) : absent ou autrement protégé, le script refuse de déployer | le porteur, à la main |
| `deploiement.env` | rien de secret : `ARPENDO_IMAGE` et `POSTGRES_IMAGE` (`ghcr.io/plecart/arpendo-api:<tag>`, `ghcr.io/plecart/arpendo-postgres:<tag>`), et `ARPENDO_VERSION`, le tag que rend `GET /version` | le script, à chaque déploiement |
| `migration.env` | rien de secret : `ARPENDO_MIGRE`, le plus haut tag migré — le schéma de la base, que le déploiement suivant compare à son tag ; absent avant le premier déploiement | le script, après chaque migration réussie |

Compose lit `--env-file .env --env-file deploiement.env` : à clé égale, le second l'emporte
(mesuré le 22 décembre 2026, Compose v5.0.2, par `config --images` sur deux fichiers).

L'ordre : lire le plus haut tag migré dans `migration.env` ; retenir le commit du clone ;
`git fetch --force --tags origin` ; vérifier que le tag existe et l'extraire ; écrire
`deploiement.env.candidat` ; avec le candidat, `pull`, le refus d'une base neuve sur l'archive d'une
autre, puis
`up --wait --no-recreate postgres`, qui ne démarre la base que si son conteneur manque (premier
déploiement), puis la migration éphémère `run --rm --no-deps api alembic upgrade head`, qui ne
touche pas aux dépendances, et le tag devient le plus haut tag migré (`migration.env`, écrit par
candidat puis renommage) ; le candidat remplace `deploiement.env` ; `caddy` seul est recréé
si son `Caddyfile` n'est pas celui du tag ; enfin `up --wait`, qui recrée ce qui manque ou a
changé ; après un `up` réussi seulement, le script se réinstalle depuis le clone du tag
(`install -m 755 depot/infra/deployer.sh /usr/local/sbin/arpendo-deployer`), pour le déploiement
suivant — même confiance que le compose et le `Caddyfile` du tag, déjà exécutés en root ; en
dernier, les vieilles images sont retirées. Chaque attente est bornée à 300 s. La migration ne
redémarre aucun service — mesuré le 22 décembre 2026 (Compose v5.0.2, Docker 29.2.1) sur un projet
jetable dont la base change d'étiquette d'image, comme `POSTGRES_IMAGE` d'un tag à l'autre :
`up --no-recreate` puis `run --no-deps` gardent le même conteneur ; sans `--no-deps`, `run` le
recrée ; sans conteneur, `up --no-recreate` crée la base et attend qu'elle soit saine.

**Un `Caddyfile` dont seul le contenu change.** Il est monté en fichier seul : `git checkout` le
remplace par un nouvel inode, le conteneur garde l'ancien, et `up` ne voit rien à recréer. Avant le
`up`, le script compare donc ce que voit le conteneur au fichier du clone ; autre ou illisible, il
recrée `caddy` seul, sans attendre sa santé (`up --detach --no-deps --force-recreate caddy`).

- **Avant le `up`, et non après** : un `caddy` que son `Caddyfile` rend malsain fait échouer le `up`,
  et le tag précédent ne le rattraperait pas.
- **Recréé, et non retiré** : `caddy` sert les pages pendant que le `up` relance la base et l'`api`,
  et encore si la base ne devient pas saine. La coupure se limite à la recréation : moins d'une
  seconde sans connexion ouverte, contre environ 9 s quand le `up` le recréait après un retrait. Un
  flux ouvert y ajoute jusqu'aux 25 s du `grace_period` (non mesuré ici).
- **Comparer au conteneur, et non au commit précédent**, rattrape un essai interrompu après
  l'extraction.

Les pages d'`infra/site/`, montées par leur répertoire, suivent l'extraction sans rien recréer.

Mesuré le 31 décembre 2026 sur un projet jetable, `caddy` à l'image et à la sonde de production, par
le script lui-même sous `dash` (Compose v5.8.1, Docker 29.10.2), une page demandée en continu. Le
volume `caddy-data` a survécu à toutes les recréations :

| État de `caddy` avant le déploiement d'un bon `Caddyfile` | Ce que fait le script |
|---|---|
| absent : premier déploiement, ou conteneur supprimé | créé, sain |
| sain, même contenu | gardé |
| sain, autre contenu | recréé, sain |
| en marche mais malsain (`admin off`), aussitôt et 20 s après | recréé, sain |
| redémarre en boucle (`Caddyfile` invalide), aussitôt et 20 s après | recréé, sain |
| arrêté, ou en pause | recréé, sain |

**Les vieilles images.** Chaque tag en tire deux, sur un disque de 20 Go. La pile en service et le
déployeur réinstallé, `docker image prune --all --force --filter until=336h` retire celles de plus de
14 jours qu'aucun conteneur n'emploie ; l'image d'un conteneur arrêté est gardée (doc Docker, « Prune
unused Docker objects », lue le 31 décembre 2026). Les 14 jours se comptent depuis l'arrivée de l'image
sur la machine, pas depuis sa construction : c'est la date que compare le magasin d'images containerd,
celui d'une installation neuve depuis Docker 29.0 (source de Docker 29.10.2, `image_list.go`, et
mesuré sur le poste le 31 décembre 2026 : une image construite en 2022, tirée à l'instant, n'est pas
retenue par le filtre). Les images du tag remplacé partent donc aussitôt s'il servait depuis plus de
14 jours ; le `pull` d'un retour arrière les retélécharge. Un échec se dit, et le déploiement
reste réussi. Le premier ménage a lieu au déploiement qui suit celui de ce script : le déployeur ne se
remplace que pour le suivant.

**Le retour arrière.** Un tag plus ancien que le plus haut tag migré, celui de `migration.env` —
comparé nombre par nombre : `v1.9.0` précède `v1.10.0` — se déploie sans la base ni la migration,
et le journal du script le dit. Ses scripts de migration ne connaissent pas la révision de la
base : `upgrade head` sortirait en erreur (mesuré le 22 décembre 2026, Alembic 1.20.1, « Can't
locate revision »), et le tag ne se redéploierait jamais. Il tourne sur le schéma en place, sans
migration descendante : « étendre, puis contracter » garantit que N − 1 tourne sur le schéma N
(ADR `backend-04`, « Décision », 3). La comparaison ne se fait pas contre le dernier tag déployé :
après un retour arrière, il est en retard sur la base, et le même tag redéployé — la vérification
d'une rotation de secret, la relance d'un run — ou un tag intermédiaire, après un retour de deux
versions, échoueraient. Tout autre tag migre — le premier déploiement, sans `migration.env`, un tag
plus récent que le plus haut migré, ou ce même tag redéployé — et devient le plus haut tag migré.
Un `migration.env` dont la ligne `ARPENDO_MIGRE=` est absente, en double ou autre chose qu'un tag
est une anomalie, pas un retour arrière : le script sort en 1 avant `git`, sans rien toucher. Il
le lit ligne à ligne, jamais en le sourçant.

**Limite connue : une base en avance sans `migration.env`.** Sur une VM reconstruite dont la base
est restaurée, `migration.env` manque alors que la base porte le schéma du dernier tag
migré : le script prend le déploiement pour le premier et migre — un tag plus ancien que la base
échouerait à la migration. « Reconstruire la VM » déploie donc d'abord le dernier tag migré, qui écrit
`migration.env`.

Ce qu'un échec laisse :

- **avant `git`** — `.env` absent ou mal protégé, `migration.env` illisible : rien n'est
  touché ;
- **jusqu'à la migration comprise** — `fetch`, tag absent, `pull`, base à restaurer, base, migration, ou
  interruption (HUP, INT, TERM) : le clone revient sur son commit, les candidats sont supprimés,
  `deploiement.env` et `migration.env` sont intacts, et le `up` de la pile n'est pas lancé ; une
  interruption pendant la migration la laisse finir — `dash` n'exécute le piège qu'au retour de
  `compose run` —, si bien que la base peut porter le schéma du tag alors que `migration.env` ne
  le dit pas : un retour arrière vers le tag d'avant échouerait alors à la migration, et se
  rattrape en redéployant d'abord ce tag-ci. Un `pull` en échec faute de place n'atteint pas le ménage
  de fin : `sudo docker image prune --all --filter until=336h`, par « Accès d'administration », puis
  relancer ;
- **à la recréation de `caddy`** — `deploiement.env` désigne déjà le nouveau tag, la migration est
  passée et `migration.env` le porte, mais le `up` n'est pas lancé : le reste de la pile tourne encore
  sur le tag précédent, mais `caddy` peut être arrêté, et plus rien n'est servi. Même rattrapage
  qu'au `up`, déployeur non réinstallé. Un script tué juste après la recréation laisse `caddy` en
  service ; relancer le même tag finit le déploiement (mesuré, même projet) ;
- **au `up`** — `deploiement.env`, la migration et `migration.env` comme ci-dessus : le rattrapage est
  le retour arrière, le déploiement du tag précédent, qui saute la migration. Le déployeur n'est pas
  réinstallé : un tag dont la pile ne démarre pas ne le remplace pas. Selon ce qui échoue (mesuré,
  même projet, chaque fois rattrapé par le tag précédent) :
  - la base ne devient pas saine : `caddy` sert les pages, l'`api` ne démarre pas ;
  - le `Caddyfile` rend `caddy` malsain sans l'arrêter (`admin off`) : les pages sont servies ;
  - le `Caddyfile` est invalide : `caddy` redémarre en boucle, plus rien n'est servi ;
- **à la réinstallation** — la pile tourne sur le nouveau tag, le script sort en 1 : le
  déployeur installé est à vérifier, et à reposer par l'accès d'administration s'il le faut ;
- **au retrait des images** — rien : le déploiement est réussi, le disque est à surveiller.

`api/tests/test_deployer.py` joue ces chemins avec de faux `git`, `docker`, `stat` et `install`.

## Le déploiement par la CI

Deux temps, deux workflows (ADR `backend-04`, « Décision », 1 à 3) : `main` publie, un tag
déploie. Le côté serveur est décrit plus haut, « Le déploiement, côté serveur ».

**Sur `main`, la publication.** Le job `publication` de `.github/workflows/ci.yml`, une fois les
jobs `ci`, `client` et `image` du run verts, pousse sur `ghcr.io` les deux images que le job `image`
a construites et scannées — passées d'un job à l'autre par `docker save`, jamais reconstruites :
`ghcr.io/plecart/arpendo-api:<empreinte complète du commit>` et
`ghcr.io/plecart/arpendo-postgres:<empreinte>`, liées au dépôt par le label
`org.opencontainers.image.source`. Rien n'est déployé. Les deux paquets sont publics (#47,
décision 12) : le serveur les tire sans identifiant. Ils sont nés ainsi, sans geste du porteur
(relevé le 22 décembre 2026) : un paquet créé par un workflow hérite de la visibilité du dépôt (doc
GitHub « Publishing and installing a package with GitHub Actions », lue le même jour), et non du
défaut privé d'un paquet poussé à la main.

**La première poussée d'un paquet a échoué**, pour chacun des deux : le registre l'a créé, puis a
refusé le manifeste — `error from registry: denied`. Ce n'est pas une course entre deux runs, leurs
jobs `publication` ne se chevauchaient pas ; la cause n'est pas documentée. La poussée suivante est
passée, pour les deux (relevé les 22 et 23 décembre 2026) : au paquet suivant, relancer le job en
échec dans la journée ; au-delà, tout le run, l'archive des images ne vivant qu'un jour
(`retention-days: 1` de `ci.yml`).

**Sur un tag `vX.Y.Z`, le déploiement** — `.github/workflows/deploy.yml`, dans cet ordre :

1. toute référence qui n'est pas un tag `vX.Y.Z` est refusée ;
2. les deux images sont réétiquetées de l'empreinte du commit du tag au tag, sans reconstruction
   (`docker buildx imagetools create`, copie conforme du manifeste) : un tag posé sur un commit
   dont la CI n'a rien publié échoue ici, avant le pare-feu et le serveur ;
3. `hcloud` v1.72.1 est installé, vérifié par sa somme SHA-256 ;
4. une règle du Cloud Firewall `arpendo` ouvre le 22, en TCP, à l'IPv4 publique du runner, lue
   par ipify ; sa description, `deploy-<run>-<tentative>`, nomme le run ;
5. le runner se connecte en `deploiement@<hôte>` et passe le tag : la commande forcée de la clé
   lance `arpendo-deployer`. Le délai d'application d'une règle n'est pas documenté : seule la
   connexion TCP se répète, en douze tentatives au plus ;
6. `https://api.arpendo.fr/health` doit répondre 200 et `https://api.arpendo.fr/version` rendre le
   tag, attentes bornées ;
7. la règle est retirée — après un échec ou une annulation aussi, dès que l'ajout a été tenté.

Un déploiement à la fois, jamais interrompu : un run demandé pendant un autre attend, et des runs
en attente seul le plus récent est gardé.

Un tag se pose après l'accord explicite du mainteneur (ADR `backend-15`, « Décision », point 3),
sur un commit de `main` dont le job `publication` est vert. C'est le skill `release` qui le pose,
après avoir vérifié le brouillon de sa page, le commit, sa CI et ses images
(`.claude/skills/release/SKILL.md`).

**Retour arrière** : relancer le workflow sur le tag précédent, qui exécute la définition de ce
tag, sans migration descendante (ADR `backend-04`, « Décision », 3) — `arpendo-deployer` voit ce
tag plus ancien que le plus haut tag migré et saute la migration (« Le déploiement, côté
serveur », « Le retour arrière ») :

```
gh workflow run deploy.yml --ref <tag précédent>
```

Le tag précédent est le plus haut, antérieur à celui qu'on quitte, qui s'est déjà déployé avec
succès et dont la page n'est pas « Retirée » : un tag au déploiement raté reste en place.

Relancer un ancien run depuis l'interface ne vaut que 30 jours (doc GitHub « Re-running
workflows and jobs ») ; `gh workflow run` crée un run neuf.

### Les trois secrets

Trois secrets d'Actions du dépôt, et rien d'autre (ADR `backend-04`, « Décision », 5). Où ils
vivent, comment les tourner : `documents/setup/rotation-des-secrets.md`, « Les secrets du workflow
`deploy` ».

| Secret | Forme |
|---|---|
| `DEPLOY_SSH_KEY` | la clé privée de déploiement, ed25519, sans phrase de passe ; sa publique est le second argument de `amorcage.sh` |
| `HCLOUD_TOKEN` | un jeton d'API du projet Hetzner d'Arpendo, « Read & Write » : le CLI le lit dans cette variable |
| `DEPLOY_KNOWN_HOSTS` | une ligne `known_hosts` : `api.arpendo.fr`, une espace, puis le contenu de `/etc/ssh/ssh_host_ed25519_key.pub` lu **sur l'hôte** — le nom en clair, jamais haché, le port 22. Elle nomme l'hôte et en épingle la clé : `StrictHostKeyChecking=yes`, jamais de `ssh-keyscan` |

La clé et la ligne `known_hosts` s'écrivent sous `$RUNNER_TEMP`, en 600 ; le jeton ne passe que
par l'environnement des deux pas `hcloud` ; aucun pas n'active `set -x`.

### Le pare-feu

Le workflow vise le Cloud Firewall nommé `arpendo` — constante `PARE_FEU` de `deploy.yml`, pas
un secret. Le porteur nomme ainsi celui que #157 a créé, une fois, par la console ou par
`hcloud firewall update <nom ou identifiant actuel> --name arpendo`.

`add-rule` et `delete-rule` lisent les règles du pare-feu, puis réécrivent l'ensemble (source du
CLI, `internal/cmd/firewall/add_rule.go` et `delete_rule.go`, v1.72.1) : une règle posée à la main
pendant un déploiement peut être perdue. Ne pas toucher au pare-feu pendant un run de `deploy`.

### Ce qu'un échec laisse

- **avant la règle** — référence refusée, image absente du registre, installation de `hcloud`, IP
  illisible : ni le pare-feu ni le serveur n'ont été touchés ;
- **après la règle** — connexion, déploiement, vérification : la règle est retirée par le dernier
  pas ; sur le serveur, ce que dit « Le déploiement, côté serveur » ;
- **le retrait lui-même en échec** — jeton révoqué, API indisponible : le run est rouge sur ce pas,
  et le 22 reste ouvert à l'IP du runner. Retirer la règle à la main, par la console (jusqu'à « Save changes ») ou avec les
  valeurs que montre `hcloud firewall describe arpendo` :

  ```
  hcloud firewall delete-rule arpendo --direction in --protocol tcp --port 22 \
    --source-ips <ip>/32 --description deploy-<run>-<tentative>
  ```

### Ce qui est relevé en production

Le 31 décembre 2026 :

- `deploy` écrit le tag dans les deux paquets, qu'un autre workflow a créés, puis ajoute et retire la
  règle du 22 ;
- le premier déploiement a pris 80 s, du run à la pile saine ;
- un échec volontaire (run 52949146760), le `.env` passé en 640, a été refusé avant `git` : la règle
  retirée, la pile intacte.

## L'amorçage d'une VM neuve

`amorcage.sh`, que le porteur lance une fois, en root, sur une VM Hetzner Ubuntu 24.04 fraîchement
reconstruite (cadrage §13.10, « Durcissement de l'hôte »). Il prépare l'hôte ; **la pile naît au
premier déploiement, et la base si son volume est vide**, par le workflow `deploy` et `arpendo-deployer` — le même
chemin que tout redéploiement. Le commentaire de tête du script porte le contrat.

**Ce que le porteur prépare avant**, le 22 ouvert à son IP par une règle du Cloud Firewall :

- `/opt/arpendo/.env`, les secrets et réglages du serveur (« Le déploiement, côté serveur »),
  `root 600` — ni sourcé ni réécrit par le script, qui n'en lit qu'une ligne ;
- la clé privée SSH de la Storage Box, posée sur l'hôte au chemin absolu que nomme la ligne
  `SSH_PRIVATE_KEY_HOST_PATH=` du `.env`, écrite une seule fois et sans guillemets ;
- la clé publique de déploiement, tirée de `ssh-keygen -t ed25519`, seule sur sa ligne dans un
  fichier : sa moitié privée est la clé SSH que détient le workflow `deploy`.

**La commande**, depuis un clone du dépôt sur le poste :

```
scp infra/amorcage.sh deploiement.pub root@<hôte>:
ssh root@<hôte>
sh amorcage.sh <administrateur> deploiement.pub
```

`<administrateur>` est le compte d'administration du porteur : `^[a-z][a-z0-9-]{0,31}$`, ni `root`
ni `deploiement`. Toutes les préconditions se vérifient avant le moindre changement — root,
Ubuntu 24.04, `/bin/sh` en `dash`, la clé `ssh-ed25519`, les clés de root, le `.env` en `root 600`,
la clé de la Storage Box : sortie 2 sur un appel mal formé, 1 sur une précondition, le message
nomme ce qui manque.

**Ce qu'il fait**, dans cet ordre :

| Étape | Ce qui en reste sur l'hôte |
|---|---|
| paquets | le système à jour (`apt-get upgrade`, sans question), `git`, et `unattended-upgrades` activé par `/etc/apt/apt.conf.d/20auto-upgrades` |
| journaux | `/etc/systemd/journald.conf.d/zz-arpendo.conf` et `/etc/docker/daemon.json`, posés avant Docker, dont le premier démarrage les lit — « Les journaux » |
| Docker | Docker Engine et le plugin Compose, par le dépôt officiel (`/etc/apt/sources.list.d/docker.sources`), selon https://docs.docker.com/engine/install/ubuntu/ |
| administrateur | le compte nommé, sans mot de passe, dans `sudo` sans mot de passe (`/etc/sudoers.d/arpendo-admin`) — comme l'utilisateur par défaut des images cloud d'Ubuntu —, avec les clés de root |
| `deploiement` | un compte hors de tout groupe, `docker` compris, dont la clé ne peut que lancer `sudo -n /usr/local/sbin/arpendo-deployer "$SSH_ORIGINAL_COMMAND"` (`restrict`), et dont le sudoers (`/etc/sudoers.d/arpendo-deployer`) n'autorise que ce script |
| dépôt et déployeur | `/opt/arpendo/depot`, un clone du dépôt public, et `arpendo-deployer`, installé depuis son `infra/deployer.sh` |
| clé de la Storage Box | `999:999` en `0400` : lisible par `postgres` et `pg-backup`, qui la montent en lecture seule |
| SSH, en dernier | par clé seule, root interdit (`/etc/ssh/sshd_config.d/00-arpendo.conf`) : quand il change, l'administrateur peut déjà se connecter |

Chaque sudoers est validé par `visudo -cf` avant d'être mis en place, et la configuration de SSH
par `sshd -t` avant le rechargement : un refus ne met rien en place et sort en 1.

**Ensuite**, le script le rappelle en finissant : ouvrir une session de l'administrateur dans un
second terminal et y passer `sudo true` avant de fermer celle de root, qui ne se connecte plus —
`sudo -v` exige un mot de passe dès qu'une règle du compte en demande un, celle du groupe `sudo` ici
(constaté le 1er janvier 2027) ;
redémarrer si `/var/run/reboot-required` existe ; **restaurer la base, si des archives existent**
(« Reconstruire la VM », étape 4) ; retirer la règle du 22 ; poser le tag `vX.Y.Z`,
ou relancer le workflow `deploy` sur le dernier : le premier déploiement crée la pile, et la base si son
volume est vide.

**Ce qu'il ne fait pas** : ni la base ni la pile (le premier déploiement) ; ni le `.env` ni la clé
de la Storage Box (le porteur) ; ni le pare-feu (la console Hetzner) ; aucun `fail2ban` (cadrage
§13.10).

**Le rejouer.** Une reconstruction ratée se relance par la même commande — depuis l'administrateur,
`sudo sh amorcage.sh …`, si SSH est déjà durci. Les comptes et le clone existants sont gardés : le
déployeur réinstallé est celui du tag que le clone porte. Tout le reste est réécrit à l'identique.
Docker redémarre à chaque passage, pour relire `daemon.json` : rejoué sur une machine en service,
l'amorçage coupe la pile le temps de ce redémarrage.

`api/tests/test_amorcage.py` le joue avec de faux binaires sur le `PATH` : chaque précondition
refusée avant tout changement, l'ordre, le contenu exact de chaque fichier écrit, un validateur qui
refuse, le rejeu. Sur la machine, le 31 décembre 2026, il a pris 67 s et posé Docker 29.10.2 et
Compose 5.8.1.

## Les journaux — effacés avant 30 jours

La politique de confidentialité promet 30 jours aux journaux du serveur, adresse IP comprise
(cadrage §12.2). Ils vivent tous dans le journal du système de la VM, dont ils ne sortent pas (ADR
`backend-14`). `amorcage.sh` pose deux réglages :

| Fichier | Ce qu'il dit |
|---|---|
| `/etc/docker/daemon.json` | `{"log-driver": "journald"}` : tout conteneur écrit dans le journal du système, migrations éphémères comprises. Un réglage de l'hôte, pas du compose, pour n'en oublier aucun ; un `logging:` au compose l'emporterait sur lui, et `api/tests/test_compose_prod.py` l'interdit à chaque service |
| `/etc/systemd/journald.conf.d/zz-arpendo.conf` | `Storage=persistent` ; un fichier par jour (`MaxFileSec=1day`) ; effacé passé 28 jours (`MaxRetentionSec=28day`) ; aucune copie vers `rsyslog` (`ForwardToSyslog=no`) |

**Pourquoi 28 jours, et non 30.** `journald` efface un fichier entier, à la rotation qui suit les
28 jours de sa plus vieille ligne : une ligne vit au plus 28 jours et la durée d'un fichier, soit 29,
tant que la VM tourne. Sans `MaxFileSec`, un fichier couvrirait jusqu'à un mois (`man
journald.conf`).

**Pourquoi `zz-`.** Entre deux fichiers de réglage, le dernier par ordre de nom l'emporte, de quelque
répertoire qu'il vienne (`man journald.conf`). Classé avant le
`/usr/lib/systemd/journald.conf.d/syslog.conf` d'Ubuntu, qui renvoie tout à `rsyslog`, un
`arpendo.conf` laisserait `/var/log/syslog` garder une copie sous sa propre rétention.

Mesuré le 31 décembre 2026 dans un conteneur jetable `ubuntu:24.04` (systemd 255.4-1ubuntu8.19),
`systemd-journald` lancé seul :

- **le nom** : sous `arpendo.conf`, le socket de `syslog` reçoit la ligne ; sous `zz-arpendo.conf`,
  non ;
- **la durée** : sous `MaxFileSec=3s` et `MaxRetentionSec=9s`, une ligne écrite chaque seconde pendant
  30 s, la plus vieille encore lisible, relevée toutes les 3 s, n'a pas dépassé 7 s.

**L'exception** : les journaux d'entretien de l'hôte sans donnée de joueur — paquets
(`/var/log/apt`, `/var/log/dpkg.log`), connexions d'administration (`/var/log/wtmp`), messages du
noyau, que `rsyslog` lit lui-même (`imklog`, `/etc/rsyslog.conf` d'Ubuntu 24.04) — suivent la
rotation d'Ubuntu et peuvent dépasser 30 jours (ADR `backend-14`, « Décision », point 3).

**Lire**, sur la VM, par « Accès d'administration » — les deux rendent les mêmes lignes (relevé le
31 décembre 2026) :

```
sudo docker logs --since 1h arpendo-api-1
sudo journalctl CONTAINER_NAME=arpendo-api-1 --since '1 hour ago'
```

`journalctl` garde aussi les lignes des conteneurs disparus : celles d'un `api` remplacé par un
déploiement, ou d'une migration. Un conteneur garde le pilote sous lequel il a été créé (doc Docker,
« Configure logging drivers », lue le 31 décembre 2026) : si `daemon.json` change un jour, la pile est
à recréer.

## Accès d'administration

Hors d'un déploiement, le porteur prend la main sur l'hôte **en s'ouvrant le 22 à sa seule IPv4,
le temps de l'intervention**, par une règle du Cloud Firewall qu'il retire ensuite — comme pour
l'amorçage. C'est la voie des procédures de `documents/setup/rotation-des-secrets.md` et de
« Répéter une migration sur la dernière sauvegarde ». SSH reste par clé seule, root interdit
(cadrage §13.10, « Durcissement de l'hôte »).

1. **Aucun run de `deploy` en cours ni en attente**, et aucun tag posé avant l'étape 4, hors celui que
   demande « Restaurer la base » ou « Reconstruire la VM », à leur étape 5 : le pare-feu ne se touche alors pas
   tant que le run tourne :
   `gh run list --workflow deploy.yml --limit 5`. Pendant un run, une règle ajoutée ou retirée
   peut effacer celle du runner, et l'inverse (« Le pare-feu »).
2. **Ouvrir** : dans la console Hetzner, projet Arpendo, pare-feu `arpendo`, une règle entrante
   TCP 22 depuis `<ip>/32` ; ou par `hcloud`, avec un jeton propre au poste, jamais celui de la
   CI :

   ```
   hcloud firewall add-rule arpendo --direction in --protocol tcp --port 22 \
     --source-ips <ip>/32 --description admin-<date>
   ```

   `<ip>` est l'IPv4 publique du poste (`curl -4 https://api.ipify.org`).
3. **Se connecter** par le compte d'administration qu'`amorcage.sh` a créé, avec la clé
   d'administration : `ssh <administrateur>@api.arpendo.fr`, puis `sudo`, sans mot de passe.
4. **Refermer**, l'intervention réussie ou non : la règle retirée dans la console — effective
   seulement après « Save changes », en bas de page —, ou les mêmes arguments passés à
   `delete-rule` :

   ```
   hcloud firewall delete-rule arpendo --direction in --protocol tcp --port 22 \
     --source-ips <ip>/32 --description admin-<date>
   ```

   La console, ou `hcloud firewall describe arpendo`, ne montre plus que le 443.

**La console du serveur** — son écran, ouvert depuis la console Hetzner — ne remplace pas cette
voie : l'administrateur n'a pas de mot de passe, `useradd` sans `-p` laisse le compte verrouillé
(`man useradd`), et root n'en a pas sur un serveur créé avec une clé SSH — l'API ne rend un mot de
passe root qu'« when not using SSH keys » (référence de l'API Cloud de Hetzner, action `rebuild`,
lue le 22 décembre 2026). Elle sert à regarder un serveur qui ne répond plus, à démarrer le
**système de secours** — activé dans la console, il donne un mot de passe root pour ce démarrage et
l'accès au disque (même référence, `enable_rescue`) —, et à la reconstruction.

**Après une reconstruction**, l'administrateur et ses clés ont disparu avec le disque. Celles que
root reçoit viennent de Hetzner, puis `amorcage.sh` les recopie à l'administrateur : ce sont les
clés choisies à la création du serveur (FAQ Hetzner, lue le 22 décembre 2026 ; remise constatée le
31). Une clé d'administration tournée depuis sur la VM seule
(`documents/setup/rotation-des-secrets.md`, « La clé SSH d'administration de la VM ») revient donc à
l'ancienne : `ssh root@<IPv4>` s'essaie dès la reconstruction faite, et un refus se répare par le
système de secours. La clé d'hôte de la VM change aussi : `ssh-keygen -R api.arpendo.fr` sur
le poste, et `DEPLOY_KNOWN_HOSTS` à reposer (même document).

## Fermer un compte

Un joueur qui ne respecte pas les conditions d'utilisation perd l'accès au jeu par une requête, sans
écran d'administration (cadrage §12.6). Le serveur refuse le compte dès sa requête suivante.

1. **Se connecter à la VM** (« Accès d'administration »), puis ouvrir `psql` dans le conteneur de la
   base :

   ```
   sudo docker compose -f /opt/arpendo/depot/infra/compose.prod.yml --env-file /opt/arpendo/.env \
     --env-file /opt/arpendo/deploiement.env exec postgres psql -U arpendo -d arpendo
   ```

2. **Fermer**, par le pseudo, sans tenir compte de la casse :

   ```sql
   UPDATE account SET status = 'banned' WHERE lower(pseudo) = lower('<pseudo>')
   RETURNING id, pseudo, status;
   ```

   Un compte peut n'avoir pas encore de pseudo : le désigner alors par son identifiant,
   `WHERE id = '<identifiant>'`.
3. **Vérifier** qu'une seule ligne est rendue, avec `banned`. Aucune ligne : le pseudo ou
   l'identifiant est faux, rien n'a changé.
4. **Refermer le 22** (« Accès d'administration », étape 4).

**Rouvrir** est la requête inverse, dont la ligne rendue porte `active` :

```sql
UPDATE account SET status = 'active' WHERE lower(pseudo) = lower('<pseudo>')
RETURNING id, pseudo, status;
```

Limite acceptée : un joueur qui supprime son compte fermé peut en recréer un avec le même compte
Google (ADR `backend-12`, « Menaces, à la mesure d'un jeu entre amis »).

## Restaurer la base

WAL-G restaure la base à la minute près, sur 6 à 7 jours (« La rétention »). On restaure **toujours à
côté** : un volume neuf, une instance temporaire, la base en service intacte jusqu'à l'échange de
l'étape 5. Trois cas :

- **Un accident dans les données**, la VM en marche : les étapes 1 à 6, à l'heure qui précède
  l'accident.
- **La VM perdue ou reconstruite** : « Reconstruire la VM », qui renvoie aux étapes 1 à 3.
- **Le volume de la base perdu ou vide, la VM en marche** : il n'y a rien à échanger. Après le bloc de
  l'étape 1, `compose down` **aussitôt** : `postgres` redémarre seul, et crée en moins de 10 s une base vide
  qui archive sur l'ancienne (redémarrage mesuré le 1er janvier 2027). Puis
  `docker volume rm -f arpendo_postgres-data arpendo_backup-marker` — le marqueur ferait attendre la première
  sauvegarde —, et « Reconstruire la VM », étapes 4 et 5. `HEURE` y reste vide : la dernière minute n'a pas été
  archivée, et une heure proche de la perte ne s'atteindrait pas. Seul réglage de plus, `SAUVEGARDE` : la
  dernière d'**avant** la perte, d'après les dates de `backup-list`, si la base vide a eu le temps d'en pousser
  une. Un écart au contrôle du rejeu, encore là après une reprise, dit que des WAL ont été écrasés ; alors
  seulement, un instantané de la Storage Box. Non joué.

**Ce qu'une restauration à une heure donnée perd**, tout ce qui a été écrit après elle :

- les comptes, captures et parties nés depuis ;
- les sessions ouvertes depuis : leurs joueurs se reconnectent (ADR `backend-09`, « Conséquences ») ;
- **ce qui avait été retiré depuis, et qui revient** : les comptes supprimés (cadrage §12.2), les comptes
  fermés, qui rouvrent, et les sessions révoquées, qui revivent. L'étape 4 reprend les trois avant la
  remise en service.

Une restauration au dernier point archivé, après la perte de la VM, rejoue ces suppressions : il ne peut
manquer que la dernière minute (`archive_timeout=60`).

**Avant de commencer** : « Accès d'administration », aucun run de `deploy` en cours, et un shell root
(`sudo -i`) sur la VM. Tout ce que la restauration crée porte le préfixe `arpendo-restauration`. Le disque
tient trois exemplaires de la base à l'étape 5 : `df -h /`, puis `du -sh` sur le volume en service.

**Un bloc, puis sa sortie, puis le suivant** : jamais deux collés ensemble. Ce qui écrit ou efface s'enchaîne
par `&&` jusqu'à un `echo` final, qui ne s'affiche que si tout a réussi. Sans lui, ne rien lancer de ce qui
suit. Jamais `set -e` à la place : bash l'ignore dans une fonction appelée devant un `&&`.

1. **Les réglages.** `HEURE` est l'instant visé, avec son fuseau ; vide, on va au dernier point archivé.
   Seules les variables de WAL-G entrent dans les conteneurs. La dernière commande ne rend rien : un volume
   `arpendo-restauration-avant` déjà là est l'ancienne base d'une restauration précédente, à finir d'abord par son
   étape 6 — **sauf si c'est cet essai-ci, repris dans un shell neuf** après une coupure : ne rien retirer,
   rendre aux variables les valeurs de cet essai (`HEURE`, `SAUVEGARDE`, `DONNEES`, `IMAGE_PG`), redéfinir `CLE`,
   `WALG` et les fonctions des étapes 2 à 5, puis reprendre à celle qui n'a pas affiché son message. Variables et
   fonctions ne vivent que dans le shell : jouer le tout dans `tmux`, s'il est sur la VM, évite ce cas.

   ```
   cd /opt/arpendo
   HEURE='<AAAA-MM-JJ HH:MM:SS>+00'
   IMAGE_PG=$(sed -n 's/^POSTGRES_IMAGE=//p' deploiement.env)
   IMAGE_API=$(sed -n 's/^ARPENDO_IMAGE=//p' deploiement.env)
   DONNEES=arpendo-restauration-data
   SAUVEGARDE=LATEST
   compose() { docker compose -f /opt/arpendo/depot/infra/compose.prod.yml --env-file /opt/arpendo/.env --env-file /opt/arpendo/deploiement.env "$@"; }
   docker volume ls -q | grep arpendo-restauration
   ```

2. **La sauvegarde.** La pile en marche, `compose stop pg-backup` d'abord : sa rétention pourrait effacer la
   sauvegarde dont on part. Il ne repart qu'à la réouverture. Puis la liste : il en faut une **finie avant** `HEURE`, et `SAUVEGARDE` prend son nom
   si la dernière ne l'est pas. Une `HEURE` antérieure à une rotation de `WALG_LIBSODIUM_KEY` demande l'ancienne clé
   (`documents/setup/rotation-des-secrets.md`), posée dans `/run/arpendo-restauration.env` une fois ce fichier
   écrit, jamais dans `/opt/arpendo/.env`, où la pile chiffrerait ses archives avec elle.

   ```
   CLE=$(sed -n 's/^SSH_PRIVATE_KEY_HOST_PATH=//p' .env)
   (umask 077; grep -E '^(WALG_|SSH_)' .env > /run/arpendo-restauration.env)
   WALG=(--user 999:999 --network arpendo-restauration --env-file /run/arpendo-restauration.env
         -e SSH_PRIVATE_KEY_PATH=/run/secrets/walg-ssh-key -e WALG_LIBSODIUM_KEY_TRANSFORM=hex
         -v "$CLE":/run/secrets/walg-ssh-key:ro -v "$DONNEES":/var/lib/postgresql/data)
   docker network create arpendo-restauration
   docker volume create "$DONNEES"
   docker run --rm "${WALG[@]}" --entrypoint wal-g "$IMAGE_PG" backup-list
   ```

   Puis l'extraction, et le signal de restauration :

   ```
   docker run --rm --memory 384m "${WALG[@]}" --entrypoint wal-g "$IMAGE_PG" backup-fetch /var/lib/postgresql/data "$SAUVEGARDE" &&
     docker run --rm "${WALG[@]}" --entrypoint touch "$IMAGE_PG" /var/lib/postgresql/data/recovery.signal &&
     echo "sauvegarde extraite"
   ```

3. **L'instance temporaire**, qui rejoue les WAL jusqu'à `HEURE`, puis s'ouvre :

   ```
   docker run -d --name arpendo-restauration-db --memory 256m "${WALG[@]}" "$IMAGE_PG" postgres \
     -c archive_mode=on -c archive_command= -c log_error_verbosity=terse \
     -c 'restore_command=wal-g wal-fetch %f %p' \
     ${HEURE:+-c "recovery_target_time=$HEURE" -c recovery_target_action=promote}
   docker logs arpendo-restauration-db 2>&1 | grep -E 'recovery (stopping|ended)|last completed|new timeline|PANIC'
   restauree() { docker exec arpendo-restauration-db psql -U arpendo -d arpendo -qtAc "$1"; }
   restauree 'SELECT pg_is_in_recovery()'
   ```

   Elle est prête quand la dernière commande rend `f`. `recovery stopping before commit …` et
   `last completed transaction …` encadrent l'heure visée ; la seconde manque si rien n'a été écrit entre
   la sauvegarde et `HEURE`. Une instance qui s'arrête sur `recovery ended before configured recovery
   target was reached` a vu son rejeu coupé — le contrôle ci-dessous le dit —, ou a reçu une `HEURE`
   postérieure au dernier WAL archivé.

   **Puis vérifier que le rejeu n'a pas été coupé.** Une erreur de réseau le finit en avance, sans échec
   (« Ce qu'elle ne prouve pas », plus bas) :

   ```
   docker logs arpendo-restauration-db 2>&1 | grep ERROR | grep -v 'does not exist'
   docker logs arpendo-restauration-db 2>&1 | grep -oE 'restored log file "[0-9A-F]{24}"' | tail -1
   docker run --rm "${WALG[@]}" --entrypoint wal-g "$IMAGE_PG" st ls wal_005/ 2>/dev/null | grep -oE '[0-9A-F]{24}\.lz4' | sort | tail -1
   ```

   La première ne rend rien. `HEURE` vide, et les écritures arrêtées ou la base perdue, les deux autres
   nomment le **même** WAL : sinon, il manque des données, et tout se reprend (« Recommencer », après
   l'étape 6). Avec une `HEURE`, c'est `recovery stopping before commit …` qui le prouve.

   **Une restauration déjà faite** a laissé une timeline de plus, que celle-ci suit : un instant postérieur à
   la première `HEURE`, et antérieur à son échange, ne s'atteint qu'avec
   `-c recovery_target_timeline=<la timeline d'alors>`.

   **`archive_command` vide, et non `archive_mode=off`** : l'instance n'envoie rien, mais garde ses WAL
   et l'historique de sa nouvelle timeline, que la pile archive après l'échange (doc PostgreSQL 17,
   « archive_command »). Avec `archive_mode=off`, ils manqueraient à l'archive.

4. **Comparer, puis retirer à nouveau ce qui l'avait été.** Les écritures s'arrêtent d'abord : un compte
   supprimé après la comparaison reviendrait.

   ```
   compose stop caddy api worker
   ```

   **Le schéma et le mot de passe.** `compose up` ne migre pas :

   ```
   restauree 'SELECT version_num FROM alembic_version'
   compose exec -T postgres psql -U arpendo -d arpendo -tAc 'SELECT version_num FROM alembic_version'
   ```

   La seconde est celle de la base en service — à défaut, celle de sa copie de référence, plus bas.

   D'abord le mot de passe : une `HEURE` antérieure à une rotation de `POSTGRES_PASSWORD` a ramené l'ancien. Le
   reposer par `docker exec -it arpendo-restauration-db psql -U arpendo -d arpendo -c '\password'`.

   Puis le schéma : deux révisions différentes, `HEURE` précède une migration. Migrer la copie par l'étape 3 de
   « Répéter une migration », vers `arpendo-restauration-db` et sur son réseau, avec l'image du tag que nomme
   `/opt/arpendo/migration.env` — ou, **si cette migration est
   l'accident**, prendre pour `IMAGE_API` celle du tag d'avant, et finir l'étape 5 par ce qu'elle en dit.

   **Les listes.** Trois fonctions, à définir telles quelles :

   ```
   service() { compose exec -T postgres psql -U arpendo -d arpendo -qtAc "$1"; }
   lister() (    # lister <nom> <service|restauree>
     mkdir -p -m 700 /root/restauration &&
       cd /root/restauration &&
       rm -f a-* "comptes.$1" "fermes.$1" "sessions.$1" &&
       "$2" 'SELECT id FROM account ORDER BY id' > "comptes.$1" &&
       "$2" "SELECT id FROM account WHERE status = 'banned' ORDER BY id" > "fermes.$1" &&
       "$2" 'SELECT id FROM auth_session WHERE revoked_at IS NULL ORDER BY id' > "sessions.$1" &&
       echo "listes $1 prêtes"
   )
   comparer() (
     export LC_ALL=C    # `comm` exige l'ordre que rend la base
     cd /root/restauration &&
       rm -f a-* perdus &&
       { [ -s comptes.service ] || [ ! -s comptes.copie ]; } &&
       comm -13 comptes.copie comptes.service > perdus &&
       comm -13 fermes.copie fermes.service | comm -12 - comptes.copie > a-fermer &&
       comm -23 fermes.copie fermes.service | comm -12 - comptes.service > a-rouvrir &&
       comm -23 sessions.copie sessions.service > a-revoquer &&
       comm -23 comptes.copie comptes.service > a-supprimer &&
       wc -l comptes.copie comptes.service a-supprimer perdus a-fermer a-rouvrir a-revoquer &&
       echo "comparaison faite"
   )
   ```

   Puis l'on compare :

   ```
   lister copie restauree && lister service service && comparer
   ```

   `a-supprimer` : les comptes de la copie que la base en service n'a plus, supprimés depuis `HEURE`.
   `perdus` : ceux qui sont nés depuis. **Arrêt : relire ces nombres, puis `a-supprimer` ligne à ligne, avant
   d'agir** ; seules les lignes qu'on y laisse seront supprimées, et cela ne se défait pas.

   **La base en service ne vaut pas comme référence** si elle ne répond plus, ou n'a plus aucun compte — la ligne
   s'arrête alors avant « comparaison faite » —, ou si **l'accident a touché `account`, `auth_session` ou leur contenu** : `a-supprimer`
   contiendrait les victimes, et la suite les effacerait une seconde fois. Elle ne vaut pas non plus si elle
   sort **elle-même d'une restauration** : les comptes nés entre son `HEURE` et son échange y manquent sans
   avoir été supprimés. La référence est alors une autre
   copie, faite **avant** celle-ci :

   1. les étapes 1 à 3 avec, pour `HEURE`, l'instant qui précède l'accident — vide si la base est perdue
      sans accident dans les données ;
   2. `lister service restauree` ;
   3. « Recommencer », qui garde `/root/restauration` ;
   4. les étapes 1 à 3 à l'`HEURE` voulue, puis `lister copie restauree && comparer`.

   Si cette `HEURE` est déjà l'instant qui précède l'accident, une seule copie suffit : elle porte tous les
   retraits d'avant. `lister copie restauree && lister service restauree && comparer` la compare à elle-même et
   rend les listes vides que le bloc suivant attend.

   Ce qui a été retiré **après** l'accident n'est dans aucune copie. Le journal de l'`api` en donne le nombre et
   l'heure, pas le compte :
   `journalctl CONTAINER_NAME=arpendo-api-1 --since '<AAAA-MM-JJ HH:MM:SS> UTC' | grep -E 'DELETE /v1/compte|suppression-web'`.

   Le bloc suivant se copie depuis la page rendue par GitHub : dans le fichier brut, `EOF_PY` est indenté, et le
   shell attendrait sans fin. D'abord, le journal des parties saute dix millions de numéros : la copie
   réattribuerait sinon ceux d'après `HEURE`, et un téléphone resté à l'un d'eux garderait à l'écran des captures
   annulées. La suppression passe par `delete_account`, le service des deux chemins de l'`api` (ADR `backend-10`) ;
   puis viennent les comptes à fermer, ceux à rouvrir et les sessions à révoquer. Listes vides ou non, ce bloc se
   joue toujours :

   ```
   (
     cd /root/restauration && LISTE=$(cat a-supprimer) &&
     restauree "SELECT setval('journal_seq', last_value + 10000000) FROM journal_seq" &&
     docker run --rm -i --network arpendo-restauration --memory 256m --read-only --tmpfs /tmp \
       --env-file /opt/arpendo/.env -e ARPENDO_VERSION=restauration "$IMAGE_API" \
       sh -c 'export DATABASE_URL="postgresql+asyncpg://arpendo:$POSTGRES_PASSWORD@arpendo-restauration-db:5432/arpendo"; exec python - "$@"' \
       sh $LISTE <<'EOF_PY' &&
   import asyncio, sys, uuid
   from datetime import UTC, datetime
   from sqlalchemy.ext.asyncio import AsyncSession, create_async_engine
   from arpendo_api.core.settings import Settings
   from arpendo_api.domains.compte.suppression import delete_account

   async def main() -> None:
       engine = create_async_engine(Settings().database_url.get_secret_value())
       for account_id in map(uuid.UUID, sys.argv[1:]):
           async with AsyncSession(engine) as session, session.begin():
               await delete_account(session, account_id, datetime.now(UTC))
           print("supprimé", account_id)
       await engine.dispose()

   asyncio.run(main())
   EOF_PY
     restauree "UPDATE account SET status = 'banned' WHERE id = ANY ('{$(paste -sd, a-fermer)}') RETURNING id" &&
     restauree "UPDATE account SET status = 'active' WHERE id = ANY ('{$(paste -sd, a-rouvrir)}') RETURNING id" &&
     restauree "UPDATE auth_session SET revoked_at = now(), revoked_reason = 'logout' WHERE id = ANY ('{$(paste -sd, a-revoquer)}') RETURNING id" &&
     echo "retraits rejoués"
   )
   ```

   Chaque identifiant est rendu, sauf les sessions parties avec un compte supprimé.

5. **Échanger**, une fois la copie vérifiée, par trois fonctions. Après un échec, reprendre à celle qui a
   échoué : `mettre_de_cote` efface une copie incomplète, et refuse d'en écraser une complète — celle d'une
   restauration précédente se retire d'abord, à la main, si l'on n'en veut plus. Une copie qui ne s'est pas
   arrêtée en 0 garde ce code : `docker start arpendo-restauration-db`, attendre `f`, et recommencer.

   ```
   arreter_la_copie() {
     docker stop -t 60 arpendo-restauration-db &&
       [ "$(docker inspect -f '{{.State.ExitCode}}' arpendo-restauration-db)" = 0 ] &&
       docker rm -v arpendo-restauration-db &&
       echo "copie arrêtée"
   }
   mettre_de_cote() {
     compose stop &&
       docker run --rm --user 0:0 --entrypoint sh -v arpendo_postgres-data:/base:ro -v arpendo-restauration-avant:/avant "$IMAGE_PG" -ec '
         test -s /base/PG_VERSION
         test ! -e /avant/complete
         rm -rf /avant/base
         cp -a /base /avant/base
         touch /avant/complete' &&
       echo "base en service mise de côté"
   }
   remplacer_par() {    # remplacer_par <volume> <répertoire de la base dans ce volume>
     compose stop &&
       docker run --rm --user 0:0 --entrypoint sh -e SOURCE="/source/$2" -v arpendo_postgres-data:/base -v "$1":/source:ro \
         -v arpendo-restauration-avant:/avant:ro -v arpendo_backup-marker:/marqueur "$IMAGE_PG" -ec '
           test -s "$SOURCE/PG_VERSION"
           test ! -e "$SOURCE/postmaster.pid"
           test ! -e "$SOURCE/recovery.signal"
           test -e /avant/complete
           find /base -mindepth 1 -delete
           cp -a "$SOURCE/." /base/
           rm -f /marqueur/marqueur' &&
       echo "base remplacée par $1"
   }
   ```

   ```
   arreter_la_copie && mettre_de_cote && remplacer_par arpendo-restauration-data . &&
     compose up -d --wait postgres
   ```

   **Le site reste fermé** : seule la base est relevée, et `pg-backup` n'entame pas l'archive, dont un second
   essai peut avoir besoin. Regarder la base d'abord — les comptes, les parties,
   ce que l'accident avait touché — par `service '<requête>'`. Puis rouvrir, `compose up -d --wait`, ou revenir en
   arrière.

   La base en service n'est effacée qu'une fois sa copie **complète**, et jamais par une source vide, encore
   ouverte ou pas finie de restaurer. Le marqueur de `pg-backup` part aussi, sans quoi la première sauvegarde
   de la base restaurée attendrait jusqu'à 24 h. **Dès que `remplacer_par` est lancée,
   `arpendo-restauration-avant` est la seule copie locale de l'ancienne base.**

   **Si une migration était l'accident**, la ligne s'arrête à `remplacer_par`, sans `compose up` : écrire `ARPENDO_MIGRE=<tag d'avant>` dans
   `/opt/arpendo/migration.env`, puis déployer ce tag (« Le déploiement par la CI », « Retour arrière »). Non
   joué.

   **Revenir en arrière** ne se fait que là, avant de rouvrir : personne n'a encore rien écrit, il n'y a donc
   rien à rejouer. Site rouvert, on corrige en avant. Jamais en recopiant telle quelle l'ancienne base :
   l'archive porte maintenant la timeline de la base restaurée, plus haute, que la restauration suivante
   prendrait pour la bonne. L'ancienne prend donc d'abord une timeline neuve :

   ```
   AVANT=(--user 999:999 --network arpendo-restauration --env-file /run/arpendo-restauration.env
          -e SSH_PRIVATE_KEY_PATH=/run/secrets/walg-ssh-key -e WALG_LIBSODIUM_KEY_TRANSFORM=hex -e PGDATA=/avant/base
          -v "$CLE":/run/secrets/walg-ssh-key:ro -v arpendo-restauration-avant:/avant)
   docker run --rm "${AVANT[@]}" --entrypoint touch "$IMAGE_PG" /avant/base/recovery.signal &&
     docker run -d --name arpendo-restauration-db --memory 256m "${AVANT[@]}" "$IMAGE_PG" postgres \
     -c archive_mode=on -c archive_command= -c log_error_verbosity=terse \
     -c 'restore_command=wal-g wal-fetch %f %p' -c recovery_target_timeline=current
   restauree 'SELECT pg_is_in_recovery()'
   ```

   Elle rend `f`, et le contrôle du rejeu de l'étape 3 ne montre aucune erreur : `selected new timeline ID`
   dépasse la timeline de la base restaurée. Alors :

   ```
   arreter_la_copie && remplacer_par arpendo-restauration-avant base && compose up -d --wait
   ```

   Joué sur le poste le 1er janvier 2027, pas en production.

6. **Vérifier, puis nettoyer.** `https://api.arpendo.fr/health` rend 200 ; la sauvegarde de base est
   partie, sur la nouvelle timeline — son nom commence par `base_0000000N` — ; aucun échec d'archivage :

   ```
   compose exec -T pg-backup wal-g backup-list
   compose exec -T postgres psql -U arpendo -d arpendo -tAc 'SELECT last_archived_wal, archived_count, failed_count FROM pg_stat_archiver'
   ```

   Les copies portent les données personnelles de la production : elles ne survivent pas à l'intervention.

   ```
   docker volume rm arpendo-restauration-data arpendo-restauration-avant
   docker network rm arpendo-restauration
   rm -rf /run/arpendo-restauration.env /root/restauration
   ```

   Puis refermer le 22.

**Recommencer, ou abandonner, avant `remplacer_par`.** `backup-fetch` exige un volume vide, et une copie
oubliée garde les données des joueurs :

```
docker rm -f arpendo-restauration-db
docker volume rm -f arpendo-restauration-data arpendo-restauration-avant
docker network rm arpendo-restauration
```

`arpendo-restauration-avant` n'est alors qu'une copie de la base en service, restée intacte. Si cette base est en
place, `compose up -d --wait postgres` : l'étape 5 l'a arrêtée, et l'étape 4 la lit. Puis l'étape 1.

Pour abandonner : `rm -rf /run/arpendo-restauration.env /root/restauration`, et `compose up -d --wait`, qui relève
la pile — **seulement si la base en service est encore en place**. Volume perdu, la pile reste arrêtée jusqu'à
une restauration réussie : la relever ferait naître une base vide sur l'archive.

**Joué le 1er janvier 2027** en production, base presque vide, avant que la relecture n'y ajoute les blocs
gardés, les comptes fermés et les sessions, et le contrôle du rejeu ; joués ensuite sur le poste,
refus compris, avec les images de `v0.1.1`. En production : 16 s de l'extraction à l'instance ouverte,
arrêtée juste avant la première transaction postérieure à `HEURE` ; 23 s de l'arrêt de la pile à la pile
saine, à l'étape 5. Un compte supprimé après `HEURE` est revenu, puis a été supprimé à nouveau ; un compte et
une session nés après ont disparu. Le `worker` émet une alerte `sauvegarde-trop-ancienne` si son premier
tour précède la sauvegarde : elle se résout à la main.

**Prochain exercice** : la semaine qui précède la publication publique, au plus tard le 30 juin 2027 (#48,
décision 8).

**La rétention reste juste.** Une base restaurée prend une timeline plus haute que toutes celles de son
archive, et `delete retain` range par timeline, puis par segment : ses sauvegardes sont les dernières,
même quand leur numéro de segment recule. Celle qui suit l'échange compte dans les sept : pendant une
semaine, la fenêtre de restauration perd jusqu'à un jour. Joué : `base_0000000200…0E`, prise après
`base_0000000100…11`, est celle que `delete retain FULL 1`, à blanc, garde. `--use-sentinel-time` ne
sert donc pas.

**Une base neuve n'archive jamais dans le répertoire d'une autre.** Elle repart à la timeline 1 et au
segment 1 : ses WAL et sa première sauvegarde portent les noms des anciens, que WAL-G **écrase sans
erreur** ; puis la rétention range ses sauvegardes avant celles de l'ancienne (joué sur le poste le
31 décembre 2026, avec les images de `v0.1.1`). `arpendo-deployer` refuse donc de déployer quand aucune base
n'est en place et que l'archive porte une sauvegarde, ou ne se lit pas (« Le déploiement, côté serveur »).

Un `compose up` tapé à la main, ou le redémarrage automatique de `postgres` sur un volume vidé, échappent à
cette garde. `WALG_PREVENT_WAL_OVERWRITE` les rattrape : le premier WAL de la base vide diffère de l'ancien, son
archivage échoue, et le `worker` alerte. Joué sur le poste le 1er janvier 2027, volume vidé sous `postgres` en
marche : les WAL archivés sont intacts, et la sauvegarde de la base vide, qui attend cet archivage, ne se
termine pas — ni marqueur, ni rétention. Un arrêt brutal, un WAL renvoyé à l'identique et deux restaurations de
suite archivent, eux, sans échec. Deux limites : les fichiers d'une ancienne sauvegarde de base **du même nom**
peuvent encore être remplacés ; et le réglage n'agit que si l'archive porte encore des WAL de la timeline 1.
Celle de la production est à la timeline 3 depuis le 1er janvier 2027 : une fois la 1 sortie de la rétention, une
base vide n'y écraserait rien, mais ses WAL passeraient à côté des anciens, sans alerte. Le serveur n'a la garde
et le réglage qu'une fois déployé un tag qui les porte.

## Répéter une migration sur la dernière sauvegarde

Il n'y a pas de préproduction (ADR `backend-04`) : une migration se répète d'abord sur la dernière
sauvegarde, restaurée par `wal-g backup-fetch` dans un conteneur temporaire de la VM, supprimé
ensuite (cadrage §13.11 ; ADR `backend-04`, « Décision », 4). On répète la migration du **commit
candidat**, avant de poser le tag qui la déploierait : son image,
`ghcr.io/plecart/arpendo-api:<empreinte du commit>`, existe dès que la CI l'a publiée depuis
`main` (« Le déploiement par la CI »). Ce n'est pas « Restaurer la base » : on ne vise
aucune heure et on ne compare rien, on demande si la migration passe sur les données du jour.

**Les gardes.** Sur la VM, par « Accès d'administration », dans un shell root (`sudo -i`). Tout
ce que la répétition crée porte le préfixe `arpendo-repetition` et disparaît à la fin :

- un réseau Docker à part, `arpendo-repetition`, et **aucun port publié** : l'instance n'est jointe
  que par le conteneur de la migration ;
- un volume neuf, `arpendo-repetition-data` — jamais `postgres-data` ;
- **jamais d'archivage depuis l'instance temporaire** : `archive_mode=off` sur sa ligne de
  commande. Promue, une instance qui archiverait pousserait ses WAL et l'historique de sa nouvelle
  timeline dans le préfixe de la production — deux serveurs dans une même archive, l'erreur dont
  un archivage doit se garder (doc PostgreSQL 17, §25.3.1 : « sending the output of two different
  servers to the same archive directory ») ; et `wal-push` ne vérifie l'existence d'un fichier de
  même nom que si `WALG_PREVENT_WAL_OVERWRITE` est posé (doc WAL-G, `docs/PostgreSQL.md`,
  v3.0.10), ce que fait le compose, pas ces conteneurs. La production pose `archive_mode=on` sur sa ligne de commande, pas dans ses données :
  le `off` explicite garde contre un `ALTER SYSTEM` futur, que la restauration ramènerait ;
- des limites sur les trois conteneurs qui travaillent, en plus des 1 536 Mo de la pile
  (« Dimensionnement », en tête de `compose.prod.yml`) : 384 Mo à `backup-fetch`, soit 1 920 Mo ; puis
  256 Mo à l'instance temporaire et 256 à la migration, qui tournent ensemble, soit 2 048 Mo sur les
  3 815 de la CX23. Lire `free -m` avant chaque étape, répéter à une heure creuse, jamais pendant un
  déploiement. Relevé le 1er janvier 2027, base presque vide : 876 Mo utilisés sur l'hôte après la
  migration ;
- de la place : un second exemplaire de la base doit tenir sur le disque (`df -h /`).

**Les commandes**, jouées telles quelles le 1er janvier 2027 : 28 s en tout, nettoyage compris, sur une
base presque vide et un candidat sans migration neuve. Elles sont écrites pour `bash`,
le shell de `sudo -i`. `docker run --env-file` lit chaque ligne telle quelle — un `#` hors début
de ligne appartient à la valeur (doc Docker, `docker container run`, « Set environment
variables », lue le 22 décembre 2026) : le `.env` du serveur s'écrit sans commentaire en fin de
ligne, et sans guillemets — qu'ils soient retirés n'est pas décrit.

```
cd /opt/arpendo
IMAGE_PG=$(sed -n 's/^POSTGRES_IMAGE=//p' deploiement.env)
IMAGE_API=ghcr.io/plecart/arpendo-api:<empreinte du commit candidat>
CLE=$(sed -n 's/^SSH_PRIVATE_KEY_HOST_PATH=//p' .env)
WALG=(--env-file .env -e SSH_PRIVATE_KEY_PATH=/run/secrets/walg-ssh-key
      -e WALG_LIBSODIUM_KEY_TRANSFORM=hex -v "$CLE":/run/secrets/walg-ssh-key:ro)
docker pull "$IMAGE_API"
docker network create arpendo-repetition
docker volume create arpendo-repetition-data
```

L'image du candidat se tire d'avance : tirée par l'étape 3, son téléchargement entrerait dans la durée.

1. **La dernière sauvegarde**, extraite dans le volume par l'image `postgres` en place, avec
   l'environnement de WAL-G du `.env` et la clé de la Storage Box en lecture seule, puis le signal
   de restauration :

   ```
   docker run --rm --user 999:999 --network arpendo-repetition \
     --memory 384m --cpus 0.5 "${WALG[@]}" -v arpendo-repetition-data:/var/lib/postgresql/data \
     --entrypoint wal-g "$IMAGE_PG" backup-fetch /var/lib/postgresql/data LATEST
   docker run --rm --user 999:999 -v arpendo-repetition-data:/var/lib/postgresql/data \
     --entrypoint touch "$IMAGE_PG" /var/lib/postgresql/data/recovery.signal
   ```

2. **L'instance temporaire**, qui rejoue les WAL jusqu'au dernier archivé, puis s'ouvre
   (`recovery.signal` et `restore_command` : doc PostgreSQL 17, §25.3.5 ; `wal-fetch` est fait pour
   `restore_command`, doc WAL-G) :

   ```
   docker run -d --name arpendo-repetition-db --user 999:999 --network arpendo-repetition \
     --memory 256m --cpus 0.5 "${WALG[@]}" -v arpendo-repetition-data:/var/lib/postgresql/data \
     "$IMAGE_PG" postgres -c archive_mode=off -c 'restore_command=wal-g wal-fetch %f %p'
   docker logs -f arpendo-repetition-db
   ```

   Un message « fichier introuvable » à la fin du rejeu est normal, comme un premier pour un
   fichier `.history` (même §25.3.5). La ligne `last completed transaction was at log time …` date
   les données restaurées. Le rejeu fini, la requête suivante rend `f` — avant, l'instance accepte
   déjà les lectures, pas une migration :

   ```
   docker exec arpendo-repetition-db psql -U arpendo -d arpendo -tAc 'SELECT pg_is_in_recovery()'
   ```

3. **La migration du commit candidat**, chronométrée. `Settings` exige tous les réglages de l'`api`
   (`core/settings.py`) : le conteneur reçoit le `.env` entier, compose sa `DATABASE_URL` vers
   l'instance temporaire avec le mot de passe qu'il y lit, et ne garde rien — il n'écoute rien et
   disparaît avec la commande :

   ```
   time docker run --rm --network arpendo-repetition --memory 256m --cpus 0.5 \
     --read-only --tmpfs /tmp --env-file .env \
     -e ARPENDO_VERSION=repetition "$IMAGE_API" sh -c 'export DATABASE_URL="postgresql+asyncpg://arpendo:$POSTGRES_PASSWORD@arpendo-repetition-db:5432/arpendo"; exec alembic upgrade head'
   ```

   Sortie 0, la révision de tête du candidat doit être en place :

   ```
   docker exec arpendo-repetition-db psql -U arpendo -d arpendo -tAc 'SELECT version_num FROM alembic_version'
   ```

4. **Nettoyer — toujours, même après un échec.** Le volume est une copie complète des données
   personnelles de la production : il ne survit pas à la répétition.

   ```
   docker rm -f arpendo-repetition-db
   docker volume rm arpendo-repetition-data
   docker network rm arpendo-repetition
   ```

   `docker ps -a`, `docker volume ls` et `docker network ls` ne montrent plus `arpendo-repetition`.
   Puis refermer le 22 (« Accès d'administration », étape 4).

**Ce qui en sort.**

- **Le verdict**, par le code de sortie de l'étape 3 : 0, la migration passe sur les données du
  jour ; autre chose, elle échoue, l'erreur est dans la sortie, et le tag ne se pose pas.
- **La durée** (`real`) : l'ordre de grandeur du temps où, au déploiement, la migration tourne
  pendant que la version en place sert encore (`arpendo-deployer` migre avant le `up`, « Le
  déploiement, côté serveur ») — une migration qui verrouille une table bloque d'autant les
  requêtes qui la lisent ou l'écrivent.

**Ce qu'elle ne prouve pas.**

- **La restauration** à une heure donnée, comparée à la production : « Restaurer la base ».
- **Que le rejeu est allé jusqu'au dernier WAL archivé** : `wal-fetch` sort en 74 sur un WAL
  absent, mais en 1 sur toute autre erreur, qui finit aussi le rejeu au lieu d'arrêter PostgreSQL
  (doc WAL-G, « wal-fetch ») — une coupure réseau l'arrête en avance, sans échec. La ligne
  `last completed transaction` dit jusqu'où il est allé.
- **La durée en production** : ici, un demi-cœur et un cache froid ; là-bas, trois quarts de cœur
  et la pile qui sert. Un ordre de grandeur, pas une mesure.
- **Le geste du déploiement** : `arpendo-deployer` passe par le compose de production
  (`run --rm --no-deps api alembic upgrade head`), son réseau et ses limites, que la répétition
  n'emprunte pas.
- **La version en place sur le schéma migré** (« étendre, puis contracter », ADR `backend-04`,
  « Décision », 3) : la répétition ne lance pas l'ancienne `api` contre la base migrée.

## Comment vérifier, sans rien lever

Depuis la racine du dépôt. Les valeurs de poste (`ARPENDO_IMAGE=arpendo-api:dev`,
`API_DOMAIN=localhost`, `SITE_DOMAIN=site.localhost`, `POSTGRES_IMAGE=arpendo-postgres:dev`, et
des valeurs factices pour les secrets de la base et de WAL-G) sont dans `.env.example` ; un `.env`
qui ne porte pas la section « Production » est refusé sous `:?` — la recopier.

```
# Le compose interpolé, tel que Compose le lit — chaque `:?` doit être satisfait :
docker compose -f infra/compose.prod.yml --env-file .env config

# Le Caddyfile, validé par l'image épinglée du compose, sous l'utilisateur et les contraintes du
# service (des tmpfs remplacent le volume : `validate` provisionne une CA interne pour localhost
# et site.localhost) :
IMAGE_CADDY=$(docker compose -f infra/compose.prod.yml --env-file .env config --images | grep '^caddy')
docker run --rm --user 65534:65534 --cap-drop ALL --cap-add NET_BIND_SERVICE --read-only \
  --tmpfs /data:mode=1777 --tmpfs /config:mode=1777 \
  -v "$PWD/infra/Caddyfile:/etc/caddy/Caddyfile:ro" \
  -e API_DOMAIN=localhost -e SITE_DOMAIN=site.localhost \
  "$IMAGE_CADDY" caddy validate --config /etc/caddy/Caddyfile --adapter caddyfile
```

La CI joue ces deux commandes à chaque PR (job `image`, avec `.env.example`). Sous Git Bash,
préfixer `MSYS_NO_PATHCONV=1` pour que le chemin du `-v` ne soit pas réécrit.

**Sur une machine où la pile tourne**, les options de durcissement se lisent sur les conteneurs,
pas dans le fichier :

```
docker inspect <conteneur> --format \
  'user={{.Config.User}} ro={{.HostConfig.ReadonlyRootfs}} drop={{.HostConfig.CapDrop}} add={{.HostConfig.CapAdd}} sec={{.HostConfig.SecurityOpt}} mem={{.HostConfig.Memory}} cpus={{.HostConfig.NanoCpus}}'
```

### Refaire les polices et le signe

```
uv run infra/ressources_du_site.py
```

Le script écrit `infra/site/polices/` et `infra/site/images/`, qui se commitent. Ses dépendances sont
épinglées dans son en-tête (fontTools 4.69.1, Brotli 1.2.1) et `uv` les pose à part : rien n'entre
dans `api/`. Deux lancements rendent les mêmes octets.

| Fichier servi | Source |
|---|---|
| `arpendo-texte-400.woff2`, `-700.woff2` | Lato, `documents/audit-visuel/directions/d/polices/`, réduite à la plage (`unicode-range`) que déclare `infra/site/site.css`, crénage gardé, lettres liées coupées (UX §1.2) |
| `roboto-nom.woff2` | Roboto 500, celle du client Unity, réduite aux lettres d'« Arpendo » |
| `signe-petit-*.svg`, `signe-grand-*.svg` | les tracés de `documents/assets/signe-arpendo.svg` et la trame de la direction « g », aux couleurs de la spec UX §1.5, de jour et de nuit ; le grand sert à partir de 1100 px de large |
| `warning.svg`, `x-circle.svg` | les icônes `Warning` et `XCircle` de Phosphor, celles du client Unity |

Lato réserve son nom : la clause 3 de sa licence interdit à un fichier réduit de le porter. Il
s'appelle donc « Arpendo Texte », dans ses tables comme dans la feuille de style. Roboto ne réserve
aucun nom. Les trois licences sont servies à côté de ce qu'elles couvrent.

À relancer quand une page emploie un caractère neuf — la plage s'élargit d'abord dans la feuille, et
`api/tests/test_site.py` rougit tant qu'elle ne le couvre pas — ou quand une couleur du signe change
dans la spec. Ce test lit la plage déclarée, pas le fichier de police : une plage élargie sans
relancer le script ne se voit pas.

### Servir les pages sur le poste

`just up` ne lève pas `caddy`. Un conteneur jetable sert `infra/site/` par le vrai `Caddyfile`, en
clair sur la boucle locale, et relaie les deux routes à l'api de `just up`, jointe par l'hôte.
`IMAGE_CADDY` se lit comme ci-dessus :

```
docker run --rm --name arpendo-site -p 127.0.0.1:8090:8090 --add-host api:host-gateway \
  -v "$PWD/infra/Caddyfile:/etc/caddy/Caddyfile:ro" -v "$PWD/infra/site:/srv:ro" \
  -e SITE_DOMAIN=http://localhost:8090 -e API_DOMAIN=localhost \
  -e GOOGLE_WEB_CLIENT_ID=<client Web> "$IMAGE_CADDY"
```

Les pages sont à http://localhost:8090/confidentialite, http://localhost:8090/cgu et
http://localhost:8090/suppression-du-compte ; Ctrl+C les arrête. Le bouton Google exige le vrai
identifiant, le même que celui de l'api, et les deux origines locales du client Web
(`documents/setup/google-oauth.md` §3). **La suppression y est réelle** : elle efface le compte de la
base locale.

## Reconstruire la VM — les gestes du porteur, dans l'ordre

Le code ne crée aucune ressource : le porteur fait ces gestes. **Une reconstruction efface le disque** :
la base, les certificats, le `.env`, la clé de la Storage Box, la clé publique de déploiement. Les
données des joueurs ne reviennent que par l'étape 4, **avant le premier déploiement** : la base
restaurée attend alors le déploiement dans son volume, et reprend son archive là où elle s'arrêtait.
L'IPv4 est gardée, et le DNS ne change donc pas.

1. **Sauver ce que le disque emporte**, aucun run de `deploy` en cours ni en attente. Sur la VM, par
   « Accès d'administration », tant qu'elle répond :
   - le tag en service, que rend `https://api.arpendo.fr/version`, et le plus haut tag migré :
     `sudo cat /opt/arpendo/migration.env`. Ils diffèrent après un retour arrière ;
   - la clé publique de déploiement, dans un fichier `deploiement.pub` du poste : les deux derniers
     champs, type et clé, que rend
     `sudo awk '{print $(NF-1), $NF}' /home/deploiement/.ssh/authorized_keys` ;
   - le `.env` et la clé de la Storage Box, **refaits sur le poste depuis KeePass, puis comparés à ceux de
     la VM avant d'effacer**, variable par variable, sans afficher une valeur. Les réglages sans secret se
     recopient de la VM. Deux pièges rencontrés : le `=` final d'`AUTH_ACCESS_TOKEN_KEY`, qu'un
     double-clic ne sélectionne pas, et le saut de ligne final de la clé SSH, sans lequel elle ne se lit
     pas. Les secrets : `POSTGRES_PASSWORD`, `AUTH_ACCESS_TOKEN_KEY`, `WALG_LIBSODIUM_KEY`, la clé privée
     de la Storage Box, `MAPBOX_TOKENS_SECRET` et `SENTRY_DSN`, jamais régénérés ;
   - en dernier, la fin de la base : `compose stop caddy api worker` (`compose` : « Restaurer la base »,
     étape 1) ; lire **une fois** `SELECT pg_walfile_name(pg_switch_wal() - 1)`, qui ferme le dernier WAL et
     le nomme, et attendre que `last_archived_wal` de `pg_stat_archiver` rende ce nom ou un plus récent ; puis **prouver la
     sauvegarde** : « Restaurer la base », étapes 1 à 3, `HEURE` vide, et les mêmes lignes dans chaque
     table, des deux côtés, par la requête ci-dessous. Différentes, on n'efface rien. Identiques, `compose stop`, et
     la copie de la preuve se retire (« Recommencer, ou abandonner », son bloc seul) : la pile reste arrêtée.

     ```sql
     SELECT relname, (xpath('/row/n/text()', query_to_xml('SELECT count(*) AS n FROM ' || quote_ident(relname), false, true, '')))[1]
     FROM pg_class WHERE relkind = 'r' AND relnamespace = 'public'::regnamespace ORDER BY 1;
     ```

   **Disque déjà perdu** : une paire de déploiement neuve, dont la privée se pose dans `DEPLOY_SSH_KEY`
   avant l'étape 5 (`documents/setup/rotation-des-secrets.md`), sans le redéploiement qui l'y vérifie : l'étape 5
   le fait ; le plus haut tag de
   `gh run list --workflow deploy.yml --limit 100`, runs en échec compris, qui ont pu migrer ; le répertoire des archives, lu sur la Storage Box ; le reste,
   dans la table du `.env`. L'ancienne VM ne doit plus jamais démarrer : deux bases écriraient dans la
   même archive.
2. **Reconstruire**, dans la console Hetzner : Ubuntu **24.04**, la version relue avant de valider —
   une reconstruction est déjà partie par erreur en 22.04. Les clés que root reçoit : « Accès
   d'administration », « Après une reconstruction ».
3. **Amorcer**, le 22 ouvert à son IP (« Accès d'administration », étapes 1 et 2) :
   - en root sur la VM, ce que « L'amorçage d'une VM neuve » demande de préparer : `/opt/arpendo`, à
     créer, et son `.env` ; la clé de la Storage Box, au chemin de `SSH_PRIVATE_KEY_HOST_PATH` ;
     `deploiement.pub`, copié avec `amorcage.sh` ;
   - dans ce `.env`, `WALG_SSH_PREFIX` garde **le même répertoire** quand l'étape 4 restaure. **Rien à
     restaurer : un répertoire neuf, daté**, jamais l'ancien (« Restaurer la base », fin) ;
   - `amorcage.sh`, puis les deux premiers points de la suite qu'il affiche — la session de
     l'administrateur, le redémarrage s'il le faut ;
   - par l'administrateur, la clé d'hôte de la Storage Box vérifiée (« La clé d'hôte de la Storage
     Box ») ;
   - le secret `DEPLOY_KNOWN_HOSTS`, lu sur l'hôte (`documents/setup/rotation-des-secrets.md`) : la
     clé d'hôte de la VM a changé. Sans le redéploiement qui l'y vérifie : l'étape 5 le fait.
4. **Restaurer, avant tout déploiement**, dans le volume que la pile prendra. « Restaurer la base »,
   étapes 1 à 3. Trois réglages se posent **après** le bloc de l'étape 1, qui sinon les écraserait —
   `deploiement.env` n'existe pas encore, et ses deux lectures y échouent, sans effet :

   ```
   HEURE=
   IMAGE_PG=ghcr.io/plecart/arpendo-postgres:<plus haut tag migré>
   DONNEES=arpendo_postgres-data
   ```

   Puis, avant l'étape 2, le volume créé avec les étiquettes de Compose, qui le reconnaît alors pour sien :

   ```
   docker volume create --label com.docker.compose.project=arpendo --label com.docker.compose.volume=postgres-data "$DONNEES"
   ```

   **Le contrôle du rejeu, fin de l'étape 3, décide** : le dernier WAL rejoué est le dernier de la Storage Box.
   Sur un disque déjà perdu, c'est le seul qui dise qu'aucune donnée ne manque, et la rétention effacera les
   archives d'avant en une semaine. Un écart : `docker rm -f arpendo-restauration-db`,
   `docker volume rm "$DONNEES"`, puis reprendre à la création de ce volume. Il s'y ajoute, quand l'étape 1 a pu se faire, les mêmes lignes dans chaque
   table. Alors seulement, l'instance s'arrête et se retire :

   ```
   restauree "SELECT setval('journal_seq', last_value + 10000000) FROM journal_seq"
   ```

   ```
   docker stop -t 60 arpendo-restauration-db &&
     [ "$(docker inspect -f '{{.State.ExitCode}}' arpendo-restauration-db)" = 0 ] &&
     docker rm arpendo-restauration-db &&
     docker network rm arpendo-restauration &&
     rm -f /run/arpendo-restauration.env && echo "prêt à déployer"
   ```

   Sans « prêt à déployer », pas d'étape 5 : deux serveurs s'ouvriraient sur le même volume, et rien ne les en
   empêcherait. Arrêtée avec un autre code que 0, la copie se relance (`docker start arpendo-restauration-db`),
   puis le bloc se rejoue ; déjà retirée, il n'en reste que les deux dernières lignes. Le saut du journal est celui
   de l'étape 4 de « Restaurer la base ».
5. **Déployer le plus haut tag migré** (étape 1), qui trouve la base en place, écrit `migration.env` et
   lève la pile : `gh workflow run deploy.yml --ref <tag>`. La règle du 22 peut rester ouverte pendant ce
   run, à condition de ne pas toucher au pare-feu tant qu'il tourne (joué trois fois le 1er janvier 2027).
   Après un retour arrière, redéployer ensuite le tag qui était en service. Le marqueur de `pg-backup` a disparu avec le disque : une
   sauvegarde de base part aussitôt.
6. **Vérifier** : « Ce qui se vérifie sur la machine », et l'étape 6 de « Restaurer la base ». Refermer le
   22, et effacer du poste les secrets de l'étape 1.

**Sans restauration**, l'ancien répertoire des archives s'efface à la main dès la première sauvegarde faite
dans le neuf : aucune rétention n'y passe plus, et ses archives ont déjà jusqu'à 7 jours (cadrage §12.3).

**Joué le 1er janvier 2027**, de bout en bout, base presque vide. Le cadrage §13.11 vise moins d'une heure
pour la machine entière :

| Geste | Durée |
|---|---|
| preuve de la sauvegarde, écritures arrêtées | 23 s |
| « Rebuild », jusqu'à la première connexion SSH | un peu plus d'une minute |
| `amorcage.sh` | 63 s |
| restauration, image tirée comprise | 27 s |
| déploiement, du run à la pile saine | 52 s |
| **de l'arrêt des écritures au site de nouveau servi** | **moins de 6 minutes** |

La reprise des secrets depuis KeePass, faite avant, n'y est pas comptée. La base restaurée était identique :
mêmes comptes de lignes sur les 15 tables, mêmes comptes de joueur.

### Ce qui vit hors de la VM

Une reconstruction n'y touche pas :

- **La Storage Box** BX11 à Falkenstein, son seul site allemand (ADR `backend-05`) : « SSH support »
  activé, « External Reachability » désactivé, son mot de passe dans KeePass. Une clé neuve s'y pose
  avec ce mot de passe, depuis la VM : `ssh-keygen -t ed25519 -N '' -f <chemin>`, une copie dans
  KeePass, puis `sudo cat <chemin>.pub | ssh -p 23 <utilisateur>@<hôte> install-ssh-key` (doc Hetzner
  « Add SSH Keys », option 1) — l'empreinte que `ssh` montre se compare comme celles de « La clé d'hôte
  de la Storage Box ».
- **Le Cloud Firewall** `arpendo` (« Le pare-feu »).
- **Les secrets d'Actions** `DEPLOY_SSH_KEY`, sauf paire neuve, et `HCLOUD_TOKEN` (« Les trois
  secrets »).
- **Le moniteur d'uptime Sentry** `api.arpendo.fr`, sur `https://api.arpendo.fr/health` : toutes les
  5 minutes, une alerte après 3 échecs.
- **Le DPA**, conclu dans le compte Hetzner : https://accounts.hetzner.com/account/dpa (doc Hetzner
  « Data protection at Hetzner », modifiée le 9 décembre 2026, lue le 22).

### Le DNS, chez Scaleway

Un enregistrement A d'`arpendo.fr` et un d'`api.arpendo.fr`, vers l'IPv4 de la VM. Puis, sur
`arpendo.fr` **et** `arpendo.com`, qui n'envoient aucun courriel (#47, décision 2) :

| Nom | Type | Valeur | Ce qu'il dit |
|---|---|---|---|
| le domaine | MX | `0 .` | aucun serveur de courrier — préférence 0, échangeur « . », et aucun autre MX (RFC 7505, §3) |
| le domaine | TXT | `v=spf1 -all` | aucune machine n'envoie pour lui (RFC 7208) |
| `_dmarc` | TXT | `v=DMARC1; p=reject` | rejeter ce qui s'en réclame ; sans `sp`, ses sous-domaines suivent `p` (RFC 9989, mai 2026, qui remplace la RFC 7489) |
| `arpendo.fr` | CAA | `0 issue "letsencrypt.org"` | Let's Encrypt seul émet — l'émetteur que le `Caddyfile` épingle ; il vaut pour `api.arpendo.fr`, la recherche remontant l'arbre (RFC 8659, §3 et §4.2) |
| `arpendo.com` | CAA | `0 issue ";"` | aucun émetteur : le domaine n'héberge rien (RFC 8659, §4.2) |

Scaleway accepte chacun sous cette forme (31 décembre 2026). Son import de zone **remplace toute la
zone**, et refuse `$TTL`.

### Changer le type de la VM

Par « Rescale », dans la console Hetzner, sur un signal de l'ADR `backend-13` (« Décision », point 4) :

- **Éteindre le serveur d'abord** : le Rescale l'exige (référence de l'API Cloud de Hetzner, action
  `change_type`, lue le 22 décembre 2026). L'IPv4 est gardée (relevé le 31 décembre 2026).
- **Ne pas agrandir le disque**, hors du signal du disque — `upgrade_disk` à faux dans la même
  référence ; dans la console, le choix qui ne touche qu'au processeur et à la mémoire (libellé non
  vérifié). Un disque agrandi ne se réduit plus, et ferme les types qui en ont un plus petit. Il est
  resté à 20 Go au passage en CX23.
- **Rester en x86**, l'architecture des images, comme la CX23.

### Le `.env` du serveur

Toutes les variables que `compose.prod.yml` interpole, hors des trois que le déploiement écrit dans
`deploiement.env` (« Le déploiement, côté serveur ») ; `api/tests/test_compose_prod.py` tient cette
égalité. Une par ligne, sans guillemets ni commentaire en fin de ligne (« Répéter une migration »).
Un secret va du générateur ou de la console à ce fichier, et à KeePass quand sa section de
`documents/setup/rotation-des-secrets.md` le dit ; jamais ailleurs.

| Variable | D'où vient sa valeur |
|---|---|
| `API_DOMAIN` | `api.arpendo.fr` |
| `SITE_DOMAIN` | `arpendo.fr` |
| `POSTGRES_PASSWORD` | **secret** — `openssl rand -hex 32` : sans caractère réservé d'URL |
| `AUTH_ACCESS_TOKEN_KEY` | **secret** — `openssl rand -base64 32` |
| `AUTH_ACCESS_TOKEN_TTL_SECONDS` | `900`, 15 minutes |
| `AUTH_REFRESH_IDLE_SECONDS` | `7776000`, 90 jours |
| `GOOGLE_WEB_CLIENT_ID` | l'identifiant du client OAuth **Web**, console Google Cloud (`documents/setup/google-oauth.md` §4) |
| `MAPBOX_USERNAME` | le nom d'utilisateur du compte Mapbox (`documents/setup/mapbox.md` §1) |
| `MAPBOX_TOKENS_SECRET` | **secret** — le jeton `arpendo-api-tokens`, console Mapbox (même §1) |
| `SENTRY_DSN` | **secret** — « Client Keys (DSN) » du projet `api`, console Sentry ; un seul DSN, que le `worker` partage. Vide, Sentry se tait sans rien refuser : à relire |
| `SENTRY_SAMPLE_RATE` | `0.25` (#47, décision 4) |
| `RATE_LIMIT_IP_REQUESTS`, `RATE_LIMIT_IP_WINDOW_SECONDS` | celles de `.env.example` |
| `CLIENT_BUILD_MIN` | `1` tant qu'aucun build n'est à refuser (README d'`api/`, « Contrôle de version du client ») |
| `CAPTURE_MAX_ACCURACY_METERS` | `30`, à ajuster aux premiers tests de jeu (cadrage §13.2) |
| `UVICORN_TIMEOUT_GRACEFUL_SHUTDOWN` | celle de `.env.example`, sous les 30 s du `stop_grace_period` |
| `WALG_SSH_PREFIX` | `ssh://<hôte>/home/<répertoire>` : l'hôte, page de la Storage Box dans la console Hetzner ; le répertoire, au choix (« La base ») |
| `SSH_PORT` | `23` |
| `SSH_USERNAME` | l'utilisateur de la Storage Box, même page |
| `SSH_PRIVATE_KEY_HOST_PATH` | le chemin absolu, sur l'hôte, de la clé de la Storage Box |
| `WALG_LIBSODIUM_KEY` | **secret** — `openssl rand -hex 32` ; perdue, plus aucune archive ne se lit |

Une variable oubliée arrête le premier déploiement avant le `up` de la pile, sauf `SENTRY_DSN` :
Compose refuse de lire le fichier sans celles sous `:?`, et la migration, qui charge `Settings`, sort
en erreur sans les autres.

## Ce qui se vérifie sur la machine — et que rien ici ne prouve

À rejouer après une reconstruction. Les relevés sont du 31 décembre 2026, sur la CX23, sauf date
contraire ; TLS, pages, archivage, SSH, `unattended-upgrades` et `journald` ont été relevés de nouveau sur la
VM reconstruite le 1er janvier 2027 :

- **TLS** : un certificat public émis par Let's Encrypt pour `API_DOMAIN` et pour `SITE_DOMAIN`, et
  l'enregistrement CAA en place (« Le DNS, chez Scaleway »). *Relevé : les deux certificats.* **Non
  vérifié** : leur renouvellement sans intervention — donc le volume `caddy-data` conservé entre deux
  déploiements, `certificates/` sous 65534.
- **`arpendo.fr`** : les trois pages répondent, sans message en console, avec les en-têtes de
  « Topologie de production » ; `/v1/auth/nonce` et `/v1/compte/suppression-web` répondent par l'api,
  tout autre chemin par `file_server`. *Relevé : les trois pages en 200, console vide ; la suppression
  de compte en ligne répond 404 sans compte.* **Non vérifié** : son 204 (#39).
- **IP réelle** : le limiteur de #41 compte l'adresse du client, pas celle de `caddy`. Ses
  compteurs vivent dans la mémoire de l'`api`, sans rien à inspecter : cela se constate à deux
  clients d'adresses publiques distinctes, dont la rafale de l'un, refusée en 429, ne refuse pas
  l'autre. *Relevé : sur 640 requêtes d'une même adresse, 600 réponses 200, puis 429 ; l'`api`
  journalise l'adresse réelle de chaque visiteur ; à 11:40:10 UTC, un contrôle de Sentry était servi en
  200 pendant que l'adresse du poste recevait 429.* Sous cette rafale, 640 requêtes en moins de 5 s,
  `/health` a rendu 3 fois 503.
- **Archivage réel** : `pg_stat_archiver` compte des WAL archivés et aucun échec, et
  `wal-g backup-list`, joué dans `pg-backup`, liste la première sauvegarde de base — la clé de la
  Storage Box lisible par l'uid 999, le préfixe, l'utilisateur et la clé libsodium du `.env`
  justes. Jusque-là, le `worker` alerte « sauvegarde trop ancienne » : c'est attendu. *Relevé : 7 WAL
  archivés, aucun échec, la sauvegarde listée.*
- **La mémoire et le disque** : `free -m`, `sudo docker stats --no-stream`, le `memory.peak` du cgroup
  de chaque conteneur, et `df -m /`. *Relevé au repos : 768 Mo utilisés sur 3 815 (ADR `backend-13`,
  « Conséquences »). Pics, du premier déploiement à une heure plus tard, première sauvegarde comprise,
  base presque vide et sans joueur : `pg-backup` 30 Mo sur 320, `postgres` 186 sur 640, `api` 100 sur
  320, `worker` 78 sur 160, `caddy` 23 sur 96 ; aucun arrêt faute de mémoire. Disque : 3 149 Mo utilisés
  sur 18 881, dont 1,012 Go d'images. Pendant un déploiement sur la pile en service, migration
  éphémère comprise (1er janvier 2027, relevé chaque seconde) : 882 Mo au plus, contre 801 au repos.
  `v0.1.1` a ajouté 0,2 Go d'images à celles de `v0.1.0`.* **Non vérifié** : le premier retrait des images de
  plus de 14 jours, au plus tôt au déploiement qui suit le 15 janvier 2027 (#39).
- **SSH** : par clé seule, root interdit. *Relevé.*
- **`unattended-upgrades` actif** : `apt-config dump | grep Periodic` rend `Update-Package-Lists`
  et `Unattended-Upgrade` à `"1"`, le fichier que pose l'amorçage. *Relevé.*
- **Les journaux effacés avant 30 jours** (« Les journaux ») : `sudo docker info --format
  '{{.LoggingDriver}}'` rend `journald` ; `systemd-analyze cat-config systemd/journald.conf` montre
  les réglages de `zz-arpendo.conf` en dernier. *Relevé : `journald` pour les cinq conteneurs,
  `zz-arpendo.conf` lu en dernier. Le lendemain, `sudo journalctl --header` montre un fichier fermé
  24 h, à la seconde près, après le précédent.* **Non vérifié** : l'effacement à 28 jours, à partir du
  30 janvier 2027 (#39) ; que `/var/log/syslog` ne reçoit plus que les messages du noyau.
- **Un `Caddyfile` changé par un tag** s'applique (« Le déploiement, côté serveur »). *Relevé : celui de
  `v0.1.1`, appliqué par son déploiement (run 52955824263, 64 s).*
- **Le moniteur d'uptime Sentry**, sur `https://api.arpendo.fr/health`, vert dès le premier
  déploiement.

**Parties ailleurs : les vérifications qui exigent un flux SSE de l'`api`** — un flux reçu sans
tampon de bout en bout, un client qui se reconnecte pendant un déploiement, l'arrêt gracieux avec
un flux ouvert. La route existe, `GET /v1/partie/{id}/flux` (#227) ; ces vérifications sont portées
par le PRD #4, story 9 (#47, décision 5). « SSE sans tampon » à travers ce `Caddyfile` est déjà
établi par #157 (PR #178), sur son serveur d'essai. Et l'arrêt gracieux est mesuré sur le poste,
avec un flux `text/event-stream` tenu ouvert **à travers** `caddy` : sans `grace_period`,
`docker stop -t 30` tue au SIGKILL après 29 s (code 137) ; avec `grace_period 25s`, arrêt propre en
24 s (code 0).
Caddy journalise alors une ligne de niveau `error` — `server graceful shutdown 25s timeout` — tout
en sortant en 0 : c'est le comportement attendu à chaque déploiement avec des flux ouverts, pas
une alerte à câbler.
