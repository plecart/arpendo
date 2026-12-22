# Serveur d'essai SSE — prototype 1 de l'ADR `client-05`

Le serveur contre lequel l'issue #157 mesure le transport SSE du client C# : une route
`text/event-stream` servie **derrière le `Caddyfile` de production**, monté sans modification, et
les commandes qui provoquent les cas des neuf seuils de l'ADR `client-05` (« Prototype 1 »).

**Ce qu'il n'est pas** : une partie du produit. Il ne parle ni à la base ni à `api/`, ses jetons
sont des chaînes aléatoires en mémoire, et rien de ce dossier n'est déployé par la CI. Il est
gardé pour **rejouer les mesures** de #157 ; #47 reprend ensuite la VM qui le porte, puis la
reconstruit par son script d'amorçage (cadrage §18.15).

| Fichier | Rôle |
|---|---|
| `serveur.py` | le serveur, bibliothèque standard de Python 3.13 seule |
| `Dockerfile` | son image : `python:3.13-slim` épinglée par empreinte, utilisateur non root |
| `compose.yml` | le projet `arpendo-essai-sse` : `api` (ce serveur) et `caddy`, recopie du service de production |
| `analyser.py` | relit un fichier de mesures et imprime chaque seuil qui s'en calcule |

## Les routes

| Route | En-tête | Effet |
|---|---|---|
| `GET /essai/flux` | `Authorization: Bearer <jeton>` | 401 si le jeton est inconnu, révoqué ou expiré ; sinon le flux. Avec `Last-Event-ID: <n>`, rejoue d'abord les événements d'id > n. Un commentaire `: battement` toutes les 20 s sans écriture. Fermé à l'`exp` du jeton qui l'a ouvert, et à sa révocation |
| `POST /essai/jeton` | `X-Essai-Cle` | `{"jeton": …, "exp": <secondes Unix>}`, valable `ESSAI_SSE_DUREE_JETON` secondes (900 par défaut) |
| `POST /essai/revoquer` | `X-Essai-Cle` | 204 ; révoque tous les jetons émis jusque-là et ferme leurs flux |
| `POST /essai/emettre` | `X-Essai-Cle` | corps facultatif `{"t": <nombre>}` ; l'événement suivant, données `{"t": <t ou null>}`, part à tous les flux ouverts ; rend `{"id": n}` |
| `POST /essai/silence` | `X-Essai-Cle` | corps `{"secondes": s}`, s > 0 ; 204, puis pendant s secondes aucun flux n'écrit un octet — ce qui est émis entre-temps part ensuite |
| `POST /essai/redemarrer` | `X-Essai-Cle` | 202, puis le processus sort ; `restart: unless-stopped` le relance |

Une clé fausse rend 403, un corps invalide 400 — un champ inconnu compris. Les événements sont
numérotés à partir de 1 et journalisés sur le volume `evenements` : la reprise traverse un
redémarrage. Les jetons, eux, n'y survivent pas — le client reçoit un 401 et redemande le sien,
ce qui est voulu. Le journal du serveur (`docker compose logs api`) porte une ligne par flux
ouvert et par flux fermé, avec le motif de la fermeture : `exp`, `révocation`, `client parti` —
celui-là constaté à l'écriture suivante, donc horodaté en retard ; un
redémarrage commandé y est écrit avant la sortie. Jamais le jeton ni la clé.

## Le fichier de mesures

Le contrat entre le banc de mesure de l'appli et `analyser.py` — **source unique** de ce format.
Le banc a été retiré avant le merge de #157 (instrumentation de mesure, décision « Ce qui reste
après la PR ») : pour rejouer les mesures, on le reprend de l'historique de `main`, dossiers
`client/Assets/Arpendo/Client/Flux/Banc/` et `client/Assets/Arpendo/Editeur/Banc/` du parent du
commit qui les retire — `git log -1 --format=%H --diff-filter=D -- client/Assets/Arpendo/Editeur/Banc`
le nomme, `git checkout <ce commit>^ -- <dossiers>` les rend. Sa build passe, comme toute build,
par `ConfigurationDeBuild` : `API_BASE_URL` (en `https://` pour une release) et
`GOOGLE_WEB_CLIENT_ID` dans l'environnement, en plus d'`ESSAI_SSE_CLE`. Elle peut laisser
`client/ProjectSettings/ProjectSettings.asset` modifié : une entrée de batching `Standalone`, trois
lignes écrites par l'éditeur hors de `Reglages`. Cet écart ne se commite pas ; il se retire après le
rejeu par `git checkout -- client/ProjectSettings/ProjectSettings.asset`.

Texte UTF-8, une ligne par enregistrement, champs séparés par `;`, nombres en culture invariante
(point décimal). Première colonne `t_ms` : l'horloge monotone de l'appli en millisecondes
(`Time.realtimeSinceStartupAsDouble × 1000`). Seconde colonne : le type.

| Ligne | Sens |
|---|---|
| `t_ms;evenement;<id>;<latence_ms>;<cout_ms>` | un événement reçu. Latence : `t_ms` de réception moins le `t` renvoyé par le serveur, vide si l'événement n'a pas de `t`. Coût : le temps de thread principal passé sur cet événement |
| `t_ms;battement` | un commentaire de battement reçu |
| `t_ms;ouverture` | une connexion demandée |
| `t_ms;connecte` | le flux ouvert, réponse 200 reçue |
| `t_ms;fin;<code>` | le flux terminé : le code HTTP, 0 sur une erreur réseau |
| `t_ms;morte;<ms>` | une connexion déclarée morte, en ms depuis le dernier octet reçu |
| `t_ms;pause` / `t_ms;reprise` | l'appli passe en arrière-plan / revient |
| `t_ms;rattrape;<ms>` | entre la reprise et la réception de l'événement émis à la reprise |
| `t_ms;jeton;<0 ou 1>` | un jeton obtenu du relais ; 1 s'il a été forcé |
| `t_ms;refus401` | un 401 reçu |
| `t_ms;memoire;<octets>` | une fois par minute |
| `t_ms;images;<images par seconde>` | une fois par minute |
| `t_ms;envoi;<id>` | une émission demandée au serveur, avec l'id que `/essai/emettre` a rendu |

Un événement est livré **en direct** si son émission, `t_ms - latence_ms`, n'est pas antérieure à
la dernière `ouverture` qui le précède ; sinon il est **rattrapé** : émis avant la connexion qui le
livre, il a attendu qu'elle s'ouvre, et sa latence mesure cette attente. L'instant retenu est
`ouverture`, pas `connecte`, qui n'arrive qu'aux premiers octets reçus. Un événement retardé par un
silence auquel la connexion survit reste en direct. Celui qu'émet la reprise précède l'`ouverture`
de moins d'une milliseconde et son `t` est arrondi à la milliseconde : il tombe d'un côté ou de
l'autre.

`python essais/sse/analyser.py <fichier>` imprime une ligne par seuil : livraison (p95 de la
latence, minimum d'images par seconde), fins de flux par code, détection de connexion morte (max),
événements perdus — un id manquant entre le premier et le dernier reçus, ou envoyé et jamais
reçu — et appliqués deux fois, rattrapage (max), coût par événement (p95 et max), écart de mémoire
entre la première et la dernière mesure après la première minute, puis les 401 et les jetons
forcés. Il ne juge pas : une fin de flux n'est imprévue que si le journal du serveur ne la
commande pas. Le p95 de la latence ne porte que sur les événements en direct ; une ligne sans seuil
donne à part le nombre des rattrapés et leur latence maximale.

## Installer sur la VM

Une VM Ubuntu 24.04 neuve, `api.arpendo.fr` pointé vers elle, le 22 ouvert à la seule IP du
mainteneur le temps de l'installation (décision « Le serveur des mesures » de #157). Par SSH :

```
sudo apt-get update
sudo apt-get install -y docker.io docker-compose-v2 git
git clone https://github.com/plecart/arpendo.git
cd arpendo/essais/sse
umask 077
{ echo "API_DOMAIN=api.arpendo.fr"; echo "ESSAI_SSE_CLE=$(openssl rand -hex 32)"; } > .env
sudo docker compose up -d --build
sudo docker compose logs api
```

La clé est générée sur place et jamais affichée. La dernière ligne doit dire « serveur d'essai
SSE sur le port 8000 ». Avant de refermer le 22, recopier la clé dans le `.env` du poste, à la
place de la ligne vide `ESSAI_SSE_CLE=` — depuis la racine du dépôt, sous Git Bash :

```
CLE=$(ssh root@api.arpendo.fr "sed -n 's/^ESSAI_SSE_CLE=//p' arpendo/essais/sse/.env")
sed -i "s/^ESSAI_SSE_CLE=.*/ESSAI_SSE_CLE=$CLE/" .env
unset CLE
grep -c '^ESSAI_SSE_CLE=.' .env
```

La dernière commande doit rendre `1`. Puis refermer le 22.

**Jamais de `down -v` sur la VM** : le volume `caddy-data` porte les certificats, et le perdre à
chaque redéploiement épuiserait la limite d'émission de Let's Encrypt (`infra/README.md`).

## Mesurer, depuis le poste

Sans ouvrir le 22 : tout passe par le 443. Depuis la racine du dépôt, sous Git Bash, la clé lue
dans le `.env` — jamais tapée :

```
export ESSAI_SSE_CLE=$(sed -n 's/^ESSAI_SSE_CLE=//p' .env | tr -d '[:space:]')
essai() { curl -sS -X POST -H "X-Essai-Cle: $ESSAI_SSE_CLE" "https://api.arpendo.fr/essai/$1" ${2:+-d "$2"}; echo; }
```

```
# un jeton, puis un flux — direct seul, ou repris après l'id 12
JETON=$(essai jeton | python -c "import json, sys; print(json.load(sys.stdin)['jeton'])")
curl -N -H "Authorization: Bearer $JETON" https://api.arpendo.fr/essai/flux
curl -N -H "Authorization: Bearer $JETON" -H "Last-Event-ID: 12" https://api.arpendo.fr/essai/flux

# le 401
curl -i https://api.arpendo.fr/essai/flux

# émettre, sans ou avec l'horloge de l'émetteur
essai emettre
essai emettre '{"t": 1234.5}'

# 60 s de silence, la révocation, un redémarrage
essai silence '{"secondes": 60}'
essai revoquer
essai redemarrer

# 10 redémarrages, espacés de 30 s : le client se reconnecte et rattrape avant la coupure suivante
for i in $(seq 10); do essai redemarrer; sleep 30; done
```

**TLS 1.2** (ADR `client-05`, « Conséquences ») : la poignée a réussi si la sortie porte
`New, TLSv1.2, Cipher is <suite>` ; `Cipher is (NONE)` est un échec, même suivi de
`Protocol  : TLSv1.2`. `-servername` n'est pas facultatif : sans lui, la poignée contre
`localhost` échoue ainsi (mesuré le 15 décembre 2026, OpenSSL 3.2.3).

```
openssl s_client -connect api.arpendo.fr:443 -servername api.arpendo.fr -tls1_2 < /dev/null
```

## Rejouer sur le poste

`API_DOMAIN=localhost` : Caddy sert alors un certificat de sa CA interne, d'où `curl -k`. Une clé
de session, jamais écrite dans un fichier suivi :

```
export API_DOMAIN=localhost ESSAI_SSE_CLE=$(openssl rand -hex 32)
docker compose -f essais/sse/compose.yml up -d --build
docker compose -f essais/sse/compose.yml down -v
```

Les commandes de mesure ci-dessus valent avec `https://localhost` et `curl -k`. Le `down -v` est
de rigueur sur le poste : un conteneur qui monte un fichier d'un worktree supprimé casse à son
prochain redémarrage.
