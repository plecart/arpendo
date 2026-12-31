# Arpendo — api

Paquet Python `arpendo_api` : la **couche de services** du jeu, indépendante du transport
(cadrage §12.6), servie aujourd'hui par un hôte HTTP FastAPI et demain, à l'identique, par le
worker — un seul paquet, deux points d'entrée, deux conteneurs (cadrage §13.0).

## Lancer

Deux façons, pour deux besoins.

**La pile complète, en conteneurs** — PostgreSQL 17, l'api et le worker, décrits par
`infra/docker-compose.yml`. C'est le mode de référence : c'est cette pile que la production
reproduit, à deux écarts près documentés en tête du fichier compose.

```
cp .env.example .env    # une fois, à la racine
just up
```

Un `.env` qui date d'avant le délai d'arrêt fait échouer `just up` sur une variable manquante —
voir « Arrêter » plus bas.

Les sources sont montées dans le conteneur `api` et uvicorn tourne en `--reload` : éditer
`src/` recharge le serveur sans rien reconstruire. Un changement de dépendance, lui, demande une
image neuve — `just up` la rebâtit, et ne coûte rien quand rien n'a bougé.

**Le conteneur `worker` monte les mêmes sources mais ne recharge pas** : il n'y a pas d'équivalent
de `--reload` pour une boucle asyncio, et en inventer un serait du code de production qui ne sert
qu'au poste. Après avoir édité une tâche : `just restart-worker`.

**L'api seule, sur le poste** — pour attacher un débogueur ou un profileur au processus.

```
just install-api
cd api && uv run --env-file ../.env uvicorn arpendo_api.main:create_app --factory --reload
```

`--env-file` n'est pas décoratif : `Settings` ne lit que l'environnement (cadrage §13.9 règle 5) et
n'ouvre aucun fichier. Partout ailleurs c'est le justfile qui charge le `.env` de la racine — ici on
est hors justfile, donc sans ce drapeau l'api s'arrête sur `database_url Field required`.

Dans les deux cas, `GET http://localhost:8000/health` répond **200**
`{"status": "ok", "postgres": "ok"}`, ou **503** avec `"status": "degraded"` et la dépendance
fautive marquée `"unreachable"` — le verdict pour un moniteur d'uptime, le détail pour la
personne qui diagnostique. Chaque sonde est bornée à une seconde (`PROBE_TIMEOUT`) : une base
injoignable se constate au plus tard au bout de ce délai, et non des 60 secondes qu'asyncpg
s'accorde par défaut pour se connecter.

## Arrêter

`docker compose stop` envoie un SIGTERM, puis tue au SIGKILL après un délai. Le défaut de Docker
est trop court pour fermer proprement des flux ouverts (cadrage §13.7, §13.9 règle 6) : `api` et
`worker` déclarent donc leur propre `stop_grace_period` dans `infra/docker-compose.yml`.

Ce délai seul ne suffirait pas, parce qu'**uvicorn attend les connexions ouvertes sans borne** :
une requête longue tiendrait jusqu'au SIGKILL, et le délai n'aurait fait que retarder la mort
brutale. `UVICORN_TIMEOUT_GRACEFUL_SHUTDOWN`, dans le `.env`, lui donne cette borne.

**Les flux finissent d'eux-mêmes, sans attendre cette borne.** uvicorn n'envoie la fin du cycle de
vie qu'une fois les réponses finies : c'est donc le signal qui leur apprend l'arrêt.
`on_exit_signal` (`core/exit_signals.py`) se chaîne devant le gestionnaire d'uvicorn le temps du
cycle de vie, et finit la diffusion ; chaque client reçoit une réponse complète, puis rouvre au même
curseur. La borne ne sert plus qu'à une requête bloquée, ou à un client qui ne lit plus.

**L'ordre est tout le sujet** : la borne d'uvicorn doit rester **sous** le `stop_grace_period`,
sinon c'est encore Docker qui tranche et la marge n'aura servi à rien. Les deux valeurs vivent dans
deux fichiers que rien ne relie — `api/tests/test_compose.py` les compare, et rougit si l'ordre
s'inverse ou si un maillon disparaît. Ne pas recopier ces chiffres ailleurs : les lire là.

Le worker n'a rien à borner : sa boucle s'arrête d'elle-même sur SIGTERM, il lui faut seulement le
temps de finir le tour en cours.

**Sur un `.env` plus ancien que ce réglage, toute commande `docker compose` échoue** — donc
`just up`, et par ricochet `just test`, qui exige la pile levée — avec un message qui nomme la
variable manquante. C'est délibéré : Compose n'aurait sinon transmis qu'une chaîne vide, qu'uvicorn
ignore, et la borne aurait disparu sans que rien ne le signale. Recopier la ligne depuis
`.env.example` suffit.

Ce qu'on doit observer : `docker compose stop api` rend la main **dans le délai déclaré** avec le
code de sortie **0**. Un `137` signifierait un SIGKILL — c'est-à-dire l'inverse de ce que cette
configuration existe pour obtenir.

`tests/test_exit_signals.py` arrête un vrai serveur qui tient quatre flux ouverts, et vérifie qu'ils
finissent proprement, loin de la borne. La borne elle-même est configurée, pas testée en exécution.

## L'image

`Dockerfile` construit une seule image pour les deux points d'entrée, en deux étapes : `uv` installe
les dépendances dans la première, sur l'interpréteur de l'image de base ; la seconde n'embarque que
le résultat et tourne sous l'utilisateur `arpendo`, jamais root (cadrage §13.10).

**Le code et le venv appartiennent à root** : l'utilisateur d'exécution les lit et les exécute, il
n'y écrit pas. Un processus compromis ne peut ni altérer une dépendance ni déposer un module. Rien
dans l'image n'a besoin d'écrire — le worker écrit son battement sous `/tmp`, et les `.pyc` sont
compilés au build. Le job `image` de la CI construit l'image et vérifie qu'un `touch` sous `/app`,
`/app/src` et `/app/.venv` échoue depuis le conteneur.

**Toute image tirée d'un registre est épinglée `tag@sha256:…`** — les `FROM` du Dockerfile comme
`postgres` du compose local. Le tag reste lisible et dit la version voulue ; l'empreinte
fige celle qu'on a réellement eue, et le commentaire au-dessus de chaque épinglage nomme la version
que le tag résolvait le jour où l'empreinte a été lue. `arpendo-api:dev`, construite ici et jamais
tirée, n'en porte pas.

Ces empreintes ne se mettent pas à jour à la main : **Dependabot** les suit, écosystème `docker` sur
`/api` pour le Dockerfile et `docker-compose` sur `/infra` pour le compose, et propose la suivante
quand le tag bouge. Dans un Dockerfile, il ne lit que les lignes `FROM` — d'où une étape nommée
pour l'image `uv` plutôt qu'un `COPY --from=<image>`, et deux `FROM python` identiques plutôt qu'un
`ARG`. Pour relire une empreinte à la source : `docker buildx imagetools inspect <image:tag>`
(l'empreinte de l'index multi-architectures, pas celle d'une plateforme).

Le bot propose aussi les **tags voisins** — `python:3.14-slim`, `postgres:18` — et un tel build
passerait en vert. `tests/test_images.py` tient ce que le bot ne voit pas : toute image tirée porte
une empreinte, tout `COPY --from` nomme une étape, le `FROM python` est la version d'`.python-version`,
et les `services:` de la CI (qu'aucun écosystème ne suit) sont exactement les images tirées du
compose, au même `image:tag`. Une PR Dependabot qui monte `python` ou `postgres` serait donc
rouge : c'est à un humain de monter les deux côtés ensemble. Seule `uv` n'est tenue par rien —
`uv sync --locked` rend le résultat identique quelle que soit sa version.

Les montées de `python` et de `postgres` sont refusées en amont : `.github/dependabot.yml` les
refuse par des règles `ignore` (ADR `backend-02` et `backend-03`), qui laissent passer les
empreintes du tag épinglé. `tests/test_dependabot.py` fige ces règles et lit leur cause —
`.python-version`, le tag `postgres` du compose : il rougit le jour où l'épingle rattrape la plage
refusée, pour qu'on réexamine la règle en montant la version.

**Le même job scanne l'image avec Trivy**, en deux passes : un rapport de toutes les gravités, qui
ne bloque jamais, puis une porte qui rougit sur une vulnérabilité **critique et corrigeable** —
jamais sur une critique sans correctif amont, qui laisserait la PR rouge sans geste possible. Une
porte rouge se lève en reconstruisant l'image sur une empreinte plus récente (Dependabot la
propose) ou en montant la dépendance Python fautive. Pour rejouer la porte sur le poste, sur
l'image que `just up` a construite — `//var/run/…` et non `/var/run/…` : sous Git Bash, MSYS
réécrirait le chemin simple en `C:\Program Files\Git\var\…`, et Linux lit les deux formes :

```
docker run --rm -v //var/run/docker.sock:/var/run/docker.sock aquasec/trivy:0.70.0 \
  image --severity CRITICAL --ignore-unfixed --exit-code 1 arpendo-api:dev
```

## Tester et vérifier

**`just test` exige `just up`.** Les tests parlent à un vrai PostgreSQL, jamais à un double : une
connexion simulée ne prouverait rien de ce que cette configuration existe pour garantir. Ils
lisent ses coordonnées dans le `.env` de la racine, que le justfile charge dans l'environnement
des recettes. En CI, ce sont le conteneur `services:` du workflow et les variables du job qui
jouent ce rôle — le même code, sans `.env`.

> **Chaque suite crée sa propre base PostgreSQL**, `arpendo_test_<jeton>`, sur le serveur et avec les
> identifiants de `DATABASE_URL` — la fixture de session `magasins` la crée avant que quoi que ce
> soit ne lise la configuration, et la détruit à la fin. Deux suites lancées **en parallèle** depuis
> deux worktrees visaient sinon la même base (#94) : la purge du journal, qui portait alors sur le
> préfixe de type, effaçait les lignes de la voisine en plein test, et le test des migrations redescendait
> à `base` le schéma sous ses pieds. On ne partitionne pas une table par une clé de ligne quand
> c'est la table qu'on supprime — d'où une base par suite, et non une clé de suite.
>
> `just test-api` répartit les fichiers de tests entre plusieurs processus (`pytest-xdist`), et une
> fixture de session se joue une fois **par processus** : chacun a donc sa base, montée à `head`. Un
> fichier reste entier dans un seul processus. Un test n'a ainsi de voisins qu'en dehors de la base :
> un port se prend libre, un fichier s'écrit sous `tmp_path`, jamais dans le dépôt.
>
> Le nom porte un **jeton aléatoire** tiré au lancement, et non le pid. Un pid n'est unique que
> parmi les processus vivants d'un même espace de nommage, et le système le **réattribue** : il
> faudrait alors détruire avant de créer pour survivre à la collision, et cette destruction ne
> saurait pas distinguer le résidu d'une suite morte de la base d'une voisine vivante — deux espaces
> de pid qui joignent le même serveur (WSL, un conteneur, un runner) peuvent porter le même. Un nom
> qui n'est jamais réattribué supprime la collision, donc la destruction, donc le risque.
>
> Écarté pour la même raison, à l'interrogatoire : un nom **stable par worktree**, recréé à chaque
> lancement — deux terminaux du même worktree se détruiraient, c'est-à-dire le cas même qu'on
> cherche à rendre vert. Et le **balayage** de toutes les bases `arpendo_test_*` au démarrage : une
> suite entre deux tests peut n'avoir aucune connexion ouverte, le balayage la tuerait.
>
> Conséquence : un `kill -9` ne passe pas par la fin de session et laisse une base derrière lui, mais
> elle est **inoffensive** — aucune suite ne reprendra jamais son nom. En contrepartie rien ne force
> la main : elles s'accumulent en silence. Pour les balayer, de temps en temps :
>
> ```sql
> SELECT 'DROP DATABASE ' || quote_ident(datname) || ' WITH (FORCE);'
> FROM pg_database WHERE datname LIKE 'arpendo_test_%';
> ```


| Commande | Rôle |
|---|---|
| `just test-api` | suite complète en quatre processus, avec couverture, seuil 85 % ; `just processus=2 test-api` en prend deux |
| `just test-one tests/test_health.py` | une seule cible, en un processus, pour la boucle TDD |
| `just lint-api` | `ruff check` |
| `just fmt-api` / `just fmt-check-api` | `ruff format` |
| `just typecheck` | `mypy --strict` sur `src/` et `tests/` |

Les tests HTTP passent par la fixture `client` de `tests/conftest.py` : un `httpx.AsyncClient`
branché sur l'application sans réseau. La chaîne est `settings` → `app` → `client`, et c'est
`app` qui **entre réellement dans le cycle de vie** : `ASGITransport` ne le déclenche pas, donc
sans ce contexte les tests parleraient à une application sans moteur — en silence. Un test qui
veut un environnement dégradé surcharge `settings` par paramétrisation indirecte et hérite du
reste de la chaîne, comme le fait le test du 503 de `/health`, sur un PostgreSQL injoignable.
Les tests asynchrones n'ont besoin d'aucun marqueur (`asyncio_mode = "auto"`).

`ASGITransport` rend une réponse entière d'un coup : il ne voit pas un flux. La fixture `suivre`
sert donc la même application par un vrai serveur uvicorn, sur un port libre de la boucle locale
(`tests/flux.py`).

## Journaux

**Un objet JSON par ligne, sur la sortie standard, pour tous les loggers du processus** — le nôtre,
celui d'uvicorn, celui d'Alembic, ceux des bibliothèques. Docker collecte la sortie standard : il
n'y a ni fichier, ni rotation, ni second flux à déclarer ailleurs.

```json
{"event": "Running upgrade -> fd46b4ed367d", "logger": "alembic.runtime.migration",
 "level": "info", "timestamp": "2026-09-03T08:41:35.751365Z"}
```

Les clés sont **stables** : `timestamp` (ISO, UTC, suffixé `Z`), `level`, `logger`, `event`, plus
ce que l'appelant a lié. Elles le sont parce qu'une **seule liste de processeurs** sert aux deux
origines — la chaîne structlog et la `foreign_pre_chain` du formateur. Deux listes divergeraient au
premier ajout, et la divergence ne se verrait que dans l'agrégateur.

Un seul processeur échappe à cette liste, et c'est instructif : **le rendu de la pile**.
`stack_info=True` doit produire la clé `stack` des deux côtés, mais `StackInfoRenderer` ne
transporte pas la pile — il la **recalcule depuis sa propre frame**. Juste au moment de l'appel,
faux au moment du formatage, où il capturerait la plomberie du handler à la place du point d'appel.
La stdlib garde donc la sienne, qu'on renomme (`_rename_stack_info`) plutôt que de la recalculer.
Un test couvre les deux origines.

Les valeurs sont **échappées en ASCII**, défaut de `json.dumps` que le rendu conserve : tout
caractère non ASCII part sous sa forme `\uXXXX`, donc l'événement « partie créée » sort avec ses
deux `é` remplacés chacun par une séquence de six caractères. Sans conséquence pour un agrégateur,
moins lisible pour un œil humain devant `docker logs`.

**`configure_logging()` est appelée par chaque point d'entrée** : `create_app`, le worker, `env.py`
et la révocation des sessions. Deux propriétés en découlent, toutes deux éprouvées par `tests/test_logs.py` :

- **idempotente** — le second appel ne fait rien. Sans quoi chaque ligne serait doublée, ce qui ne
  casse rien de visible et se paie en volume d'agrégation ;
- **elle n'enlève le handler de personne** — un `basicConfig(force=True)` vide le handler de
  capture de pytest (mesuré). Elle ajoute le sien, elle ne fait pas le ménage. Les loggers
  d'uvicorn font seule exception : lui les configure **avant** d'appeler la fabrique, et les
  laisser en place mettrait deux formats sur la même sortie.

**Journaliser depuis le code du paquet** — un logger de la stdlib suffit, il passe par le même
rendu :

```python
import structlog

_journal = structlog.get_logger(__name__)
_journal.info("partie créée", hexagones=3)
```

**Ajouter un contexte à toutes les lignes d'une unité de travail** — un `bind_contextvars` dans le
domaine qui le connaît ; `merge_contextvars` est en tête de la chaîne et le verse dans chaque
ligne. Rien à changer dans `core/logs.py`.

**Ni jeton ni coordonnée n'atteignent une ligne** (décision 1 de #154 ; ADR `backend-14`,
« Décision », point 1). Le dernier processeur de la chaîne partagée, `redact_line`
(`core/redaction.py`), voit la ligne entière, pour les deux origines — message, valeurs liées,
arguments, trace d'exception, pile — et la descend à toute profondeur : toute correspondance, liste
ou tuple. Un autre objet — ni chaîne, ni nombre, ni conteneur descendu — est écrit par son `repr` :
il est remplacé par son `repr` assaini si ce `repr` portait une valeur à retirer. `[retiré]` prend
la place d'un **jeton** :

- la valeur des clés `authorization`, `id_token`, `refresh_token`, `access_token`, sans la casse ;
- dans toute chaîne, `Bearer …`, un jeton Mapbox (`pk.`, `sk.` ou `tk.`, puis deux segments
  base64url, le premier en `eyJ` — le secret de la Tokens API voyage dans l'URL que `httpx`
  journalise), un JWT (trois segments base64url, l'en-tête en `eyJ`), et une suite isolée de
  **exactement 43** caractères base64url — la forme de `secrets.token_urlsafe(32)`, celle du jeton
  de rafraîchissement et du nonce. Faux positif assumé : un identifiant de 43 caractères
  exactement ; 42 ou 44 traversent.

Et celle d'une **coordonnée** (#226, décision 12), par la règle que Sentry applique (« Deux filets
d'assainissement »), définie une seule fois :

- la valeur des clés `lat`, `lon`, `latitude`, `longitude`, sans la casse, quelle qu'elle soit ;
- dans toute chaîne, une suite d'au moins deux décimales de quatre chiffres ou plus, séparées par 1
  à 20 caractères non numériques : elle part entière ;
- dans toute chaîne, une décimale précédée de `lat`, `lon`, `latitude` ou `longitude`, sans la
  casse, à la même distance : elle part même seule, et même à une décimale — `lat=48.8`,
  `start_lat=48.8`, `latitude=Decimal('48.85')`. « latence » et « selon » ne nomment rien. Faux
  positif assumé : `lat=None, precision=12.5` perd sa précision ;
- en nombres, les flottants de forme géographique — au plus 180 en valeur absolue, quatre décimales
  au moins — dès qu'ils sont deux dans le même conteneur, la ligne elle-même comprise. Faux positif
  assumé : deux durées fines sur une même ligne sont retirées. Un horodatage, un index H3, un
  numéro de build et un flottant isolé restent — sauf, dans un même texte, un horodatage suivi à
  moins de 21 caractères d'une décimale fine : il perd ses secondes.

**Un gabarit et des arguments qui ne s'accordent pas** (`"position %s"` et deux arguments) font
écrire à la stdlib une trace et « Arguments: (…) » sur stderr, hors de la chaîne. `JsonHandler`
réémet la ligne une fois, par la même chaîne : le gabarit, et `"positional_args": "[retiré]"`. Si
cette ligne échoue aussi — flux fermé, valeur liée que rien ne rend —, une ligne fixe part sur
stderr (`LOST_LINE`), sans donnée.

**Une erreur de base n'écrit pas ses paramètres** : `hide_parameters=True`, dans `db/engine.py`.
PostgreSQL, lui, cite des valeurs dans son message (« Failing row contains (…) ») : la règle y
retire les coordonnées qu'elle reconnaît, dont celles d'un lot, nommées dans son JSON.

**Ce que cette garantie ne couvre pas** :

- une coordonnée isolée que rien ne nomme : une valeur liée sous une autre clé (`start_lat`), un
  argument que seul son gabarit nomme — structlog écrit `positional_args` sans le rendre —, la
  valeur refusée qu'une `ValidationError` de pydantic cite sous `input_value`, loin de son nom (un
  modèle qui en reçoit pose `hide_input_in_errors`, comme `Settings` et le corps d'un lot) ;
- deux coordonnées sous quatre décimales que rien ne nomme, et la seconde quand un seul nom les
  précède : `lat/lon : 48.85, 2.29` garde `2.29` ;
- dans un texte, un degré nommé sans décimale (`lat=48`), un nom collé à une lettre (`startLat`,
  `latitudes`), ou séparé de sa décimale par un chiffre (`lat1=48.8`, `lat%3D48.8`) ;
- une position qui sert de **clé** à une correspondance : seules les valeurs sont relues ;
- deux degrés que la règle ne voit pas voisins : dans deux lignes ; dans deux chaînes, dont deux
  `Decimal`, chacun écrit par son `repr` ; dans deux conteneurs ; l'un en texte et l'autre en
  nombre ; ou, dans une même chaîne et sans nom, séparés par plus de 20 caractères ou par un
  chiffre — la précision écrite entre les deux dans le `repr` d'un objet, la virgule encodée `%2C`
  d'une URL.

`tests/test_masquage_jetons.py` et `tests/test_masquage_positions.py` l'éprouvent sur la ligne
écrite, pour chaque place et chacune des deux origines.

Aucun `--log-config` n'est passé à uvicorn : ce serait une troisième déclaration à tenir à jour
dans le Dockerfile, dans le compose et sur le poste.

**Hors de la ligne perdue ci-dessus, une seule exception : le refus de démarrage.** Chaque point
d'entrée lit sa configuration **avant** d'ouvrir les journaux, donc une `ConfigurationError` sort en
traceback Python sur stderr, pas en objet JSON sur stdout. L'ordre est délibéré : à ce moment-là la
chaîne de rendu n'existe pas, et c'est ce qui garantit que la valeur fautive ne la traverse pas — ni
elle, ni Sentry, qui s'y branchera. Le traceback ne porte que le nom du champ et la nature du
défaut, jamais la valeur (`from None`, voir « Structure »). Un agrégateur qui n'indexe que du JSON
ne verra donc pas cette ligne-là : c'est dans `docker logs` qu'on lit pourquoi un conteneur a refusé
de démarrer.

### L'identifiant de requête

Chaque requête HTTP reçoit un **`uuid4` généré par le serveur**. Il est lié au contexte pour toute
la durée de la requête — donc présent sous la clé `request_id` dans chaque ligne qu'elle produit —
et annoncé sur la réponse par l'en-tête `X-Request-ID`. C'est ce qui permet de partir d'une erreur
signalée par un joueur et de retrouver dans l'agrégateur exactement les lignes de *sa* requête,
plutôt que tout ce que les autres faisaient à la même seconde.

**L'en-tête entrant n'est jamais repris.** C'est une entrée non fiable, et le journal est un lieu
de confiance : la reprendre laisserait un appelant choisir la clé sur laquelle ses requêtes sont
regroupées — se confondre avec un autre, ou déposer une chaîne de son choix, où un saut de ligne
suffit à fabriquer une fausse entrée. Le jour où un identifiant de corrélation venu d'un client
légitime aura un sens, il aura son propre en-tête et sa propre validation.

**`RequestIdMiddleware` est empilé au-dessus du limiteur de débit** (donc déclaré après lui dans
`create_app` : Starlette enveloppe, le dernier déclaré est traversé le premier). Un 429 est produit
par le limiteur sans que la requête atteigne l'application ; dans l'ordre inverse, exactement les
réponses qu'on cherche à diagnostiquer seraient les seules sans identifiant. Un test l'éprouve.

Le contexte est **restauré** à la sortie, et non supprimé (`bound_contextvars`) : il appartient au
fil d'exécution, pas à la requête. Une requête qui lève laisserait sa clé derrière elle, et une
tâche de fond se verrait rattachée à un travail qui ne l'a pas demandée ; et le jour où un contexte
englobant liera `request_id`, la valeur d'avant sera rendue plutôt qu'effacée.

**Une limite mesurée : une 500 non rattrapée ne porte pas l'en-tête.** Starlette monte son
`ServerErrorMiddleware` **au-dessus** de la pile de middlewares de l'application ; la réponse
d'erreur qu'il fabrique ne repasse donc pas par le nôtre. Les lignes de journal émises *pendant*
la requête portent bien l'identifiant — c'est le plus utile — mais la réponse que le client voit
n'en porte aucun. Structurel, non contournable par `add_middleware` : à savoir avant de chercher
un identifiant sur un rapport d'erreur 500.

## Sentry

**Rien n'est envoyé tant que `SENTRY_DSN` est vide** — et c'est le défaut du poste comme de la CI.
« Désactivé » veut dire *aucun appel* à `sentry_sdk.init`, et non un `init` avec un DSN vide : ce
dernier installerait quand même les intégrations, les handlers de journalisation et le hook
d'exceptions non rattrapées.

| Réglage | Rôle |
|---|---|
| `SENTRY_DSN` | le point de collecte. **Vide = désactivé.** Masqué : l'URL porte la clé du projet |
| `SENTRY_SAMPLE_RATE` | part des erreurs envoyées, dans `]0, 1]` — sauf les alertes, toujours envoyées. `1.0` sur le poste ; **`0.25` en production**, pour l'`api` et le `worker`, dès le premier déploiement — l'échantillonnage du jour 1 (cadrage §13.11, garde-fou n° 2), revu sur l'alerte de quota (#47, décision 4) |

⚠️ **Un `SENTRY_DSN` posé dans le `.env` d'un poste fait aussi partir les événements de `just
test`** : la suite construit de vraies applications, qui appellent `configure_sentry`. Et le SDK les
étiquette `production`, comme ceux du serveur : aucun compose ne passe `SENTRY_ENVIRONMENT`, et son
défaut, `production` (doc Sentry pour Python, « Options », `environment`, lue le 22 décembre 2026),
est celui du seul environnement déployé — il n'y a pas de préproduction (ADR `backend-04`). La CI
est protégée, elle pose `SENTRY_DSN` vide explicitement ; un poste ne l'est pas. Laisser le DSN vide
localement est le défaut, et le bon.

`configure_sentry(settings)` est appelée par les **deux hôtes qui servent du trafic** — la fabrique
d'application et le worker — après `configure_logging()`. Cet ordre est une **convention, pas une
contrainte** : mesuré, le SDK n'installe aucun handler sur la racine, il remplace
`logging.Logger.callHandlers`, ce qui le rend insensible à l'ordre. On va du moins effectif au plus
effectif — les réglages, les journaux, puis le seul des trois qui ouvre une porte vers le réseau.
L'environnement des migrations ne l'appelle pas : un processus court, sans requête, dont l'échec se
lit dans le code de retour.

**Le taux passe par un échantillonneur, `error_sampler`, et non par `sample_rate`.** Posé, il le
remplace (doc Sentry pour Python, « Sampling ») : `core/sentry.py` rend `SENTRY_SAMPLE_RATE` pour
toute erreur, et **1 pour une alerte** — un événement émis par `capture_alert(cause, message)`, de
niveau erreur par défaut, dont l'empreinte `["alerte", <cause>]` groupe toutes les occurrences d'une
cause en un seul ticket. Une panne de sauvegarde vue une fois sur cent serait une panne invisible ;
le garde-fou de coût du cadrage (§13.11) reste entier pour tout le reste. `tests/test_sentry.py` le
montre sur le vrai client, au taux de 0,01, le tirage fixé de part et d'autre.

Cinq causes aujourd'hui : les deux de la surveillance des sauvegardes et `classement-divergent`
(voir « Le worker »), `captures-nombreuses` (voir « Territoire »), et `session-perdue-en-partie`, de
niveau avertissement — un rafraîchissement refusé à un joueur qui a une partie active, sauf après
une déconnexion (ADR `backend-09`, décision 6), une fois par heure et par compte : un jeton refusé
qu'on rejoue ne vide pas le quota de Sentry. Son message ne porte que la raison du refus. Elle part
**avant** la ligne `auth.refresh_refuse`, que le SDK joindrait à l'événement comme fil d'Ariane,
avec le compte et la session qu'elle nomme.

**Les lignes de journal atteignent Sentry**, et pas seulement stdout : l'intégration de
journalisation du SDK en fait des breadcrumbs à partir de `INFO` et des événements à partir de
`ERROR`. Elles passent donc par `scrub`, **message rendu comme paramètres bruts** : un
`logger.error("echec a %s, %s", lat, lon)` expédie le message formaté *et* la liste `params`, et
c'est la règle de la paire sur les nombres qui couvre la seconde — le rendu seul aurait masqué une
donnée voyageant à côté de lui. Un argument seul y reste, même nommé par le gabarit : dans
`logger.error("lat=%s", lat)`, `params` garde le nombre. Un gabarit fautif n'envoie rien : le SDK
échoue à rendre la ligne avant de construire l'événement ou le fil d'Ariane.

**Le corps d'une requête en erreur est joint** à l'événement, jusqu'à 10 000 octets : un JSON
décodé ou un formulaire ; tout autre corps est remplacé par une annotation du SDK. Les coordonnées
d'un lot y sont retirées par leur clé, quel que soit leur nombre de décimales.
`tests/test_sentry_positions.py` l'éprouve de bout en bout, avec la ligne de journal de l'erreur,
jusque sur `POST /v1/positions`.

### Deux filets d'assainissement, parce qu'aucun ne suffit seul

Le cadrage §13.10 est explicite : « le scrubbing PII doit être configuré explicitement, sinon on
reconstruit exactement l'historique de localisation que §12.3 interdit ».

- **`EventScrubber`** (fourni par le SDK) travaille **par clé** : `password`, `token`,
  `authorization`, `cookie`… plus les clés que ce projet ajoute — `latitude`, `longitude`, `lat`,
  `lon`, `email`, et les trois champs de jeton, `refresh_token`, `id_token`, `access_token`, que
  `token` ne couvre pas (comparaison exacte). Attention, **il remplace son denylist par défaut
  quand on lui en passe un** : `DENYLIST` reprend donc les 33 du SDK avant d'ajouter les huit
  nôtres. Un test l'épingle, parce que l'erreur inverse — croire ajouter et en fait retirer — ne se
  voit nulle part. (Les quatre clés d'adresse IP font exception : le SDK les ajoute de lui-même dès
  que `send_default_pii` est faux.)
  Il est posé sous la forme de `TokenScrubber`, qui passe d'abord sur l'événement entier le
  masquage des jetons des journaux (`core/redaction.py`), et retire la valeur des quatre clés de
  position : le SDK ne lit son denylist ni dans les arguments d'une ligne de journal, ni dans un
  contexte, ni dans un corps JSON dont la racine est une liste. Un jeton dans un message, un
  paramètre, un `extra`, un fil d'Ariane ou un corps de requête ne part pas. Le SDK l'appelle
  **avant** de sérialiser l'événement (`client.py`, `_prepare_event`) : un paramètre de journal qui
  est un objet y est remplacé par son `repr` assaini s'il porte un jeton. Il vit là et non en
  `before_send`, où `scrub` reste seul : sa table de cas est partagée avec le client
  (`contrats/filtrage-sentry.json`). `tests/test_sentry_jetons.py` l'éprouve sur un vrai client du
  SDK, construit avec les options que `configure_sentry` passe à `init`.
- **`scrub`**, en `before_send`, travaille **par forme** sur le corps entier de l'événement :
  `Bearer …`, coordonnées voisines ou nommées, adresses e-mail. C'est lui qui attrape ce que l'autre
  ne peut pas voir — une coordonnée noyée dans un message, ou le secret qu'une `ValidationError` de
  pydantic recopie en clair dans son texte.

**Une position sans nom se reconnaît à la paire, jamais à un nombre seul** — et la règle vaut pour
les deux natures que prend une coordonnée dans un événement :

| | reconnu | ignoré |
|---|---|---|
| **chaînes** | deux décimales séparées par n'importe quoi de court et non numérique : `48.858370, 2.294481`, `lat=…&lon=…`, `POINT(… …)`, un JSON sérialisé, un saut de ligne ; ou une seule, nommée : `lat=48.8` | un horodatage ISO — il n'a **qu'une** décimale longue, et pas de nom |
| **nombres** | deux flottants de forme géographique dans le **même conteneur** : les paramètres d'un log, un `extra`, un `contexts`, la `data` d'un breadcrumb | un flottant isolé, des entiers, des nombres ronds |

Le faux positif assumé est un conteneur de deux mesures fines (`{"p50": 12.345678, "p99":
98.765432}`), assaini pour rien. L'asymétrie est voulue : perdre un centile se voit et se répare,
laisser fuir une position ne se voit pas et ne se répare pas. `FORMES_DE_POSITION`, dans
`tests/test_sentry.py`, épingle la **population** des formes connues — sept d'entre elles fuyaient
pendant qu'une huitième servait de preuve que « c'était couvert ».

`scrub` est une **fonction pure** : elle rend une structure neuve et ne touche pas l'événement
reçu, ce qui permet de l'éprouver sur un dictionnaire écrit à la main, sans réseau, sans `init`,
sans projet Sentry.

**Sans nom, le motif de coordonnée exige une paire**, jamais un nombre isolé : un horodatage ISO
(`…:35.751365Z`) a exactement la même forme décimale, et un motif à un seul nombre les emporterait
tous — on assainirait la seule chose qui permet de dater une erreur. Un test épingle un horodatage,
un index H3 et un numéro de build comme devant **survivre**.

**Ce que ces deux filets ne couvrent pas** : les lignes de journal. `scrub` est un `before_send`
Sentry, il ne traverse jamais la sortie standard. Les jetons et les coordonnées y sont retirés par
la chaîne des journaux elle-même (« Journaux »), qui partage avec `scrub` la définition d'une
position (`core/redaction.py`).

**L'identifiant de requête est posé en tag Sentry** par `RequestIdMiddleware` — c'est lui qui relie
une erreur remontée dans Sentry aux lignes de journal qu'elle a produites.

Pas de `traces_sample_rate` (pas de performance), pas de `set_user` (ce qu'un identifiant de compte
vaut au RGPD sera tranché par le domaine Compte), pas de table `ignore_errors` vide. Le Data
Scrubbing configuré côté serveur Sentry est un **troisième** filet, indépendant de ce code (#30).

## Sessions

Une route qui a besoin de la base annote son paramètre — l'injection fait le reste :

```python
from arpendo_api.db.session import Session


@router.post("/v1/quelque-chose")
async def creer(session: Session) -> Reponse:
    session.add(objet)
    await session.commit()  # explicite, par l'appelant
    return Reponse(...)
```

**La dépendance ne commet jamais à la sortie.** Committer là persisterait la moitié d'une unité de
travail quand une erreur survient à mi-chemin : l'appelant recevrait une erreur *et* la base
garderait un état partiel. C'est donc la route qui commet, au moment où elle sait son travail
complet ; ce qui n'a pas été commis est annulé à la fermeture de la session. Deux tests le
prouvent — l'un en vérifiant qu'une requête sans `commit` ne laisse rien, l'autre qu'un `commit`
explicite persiste.

**Une session par requête**, tirée du `async_sessionmaker` que le cycle de vie range dans
`app.state` — jamais un second moteur. `expire_on_commit=False` : sinon le premier attribut lu
après un `commit` déclencherait un rechargement, impossible à attendre en async, et une réponse
HTTP est sérialisée *après* le commit.

**La connexion est rendue au pool avant l'envoi de la réponse** : la dépendance a la portée
`function`. À la portée par défaut de FastAPI, `request`, elle ne se fermerait qu'après l'envoi, et
un flux garderait sa connexion jusqu'à sa fin. Le corps d'une réponse envoyée au fil de l'eau n'a
donc plus de session : il en ouvre une à lui, par lecture.

**Un instantané, pour plusieurs lectures d'un même moment** : `open_snapshot(session)` finit la
transaction en cours — l'authentification a déjà lu —, puis en ouvre une en `REPEATABLE READ` et en
lecture seule. Elle commet : à appeler avant toute écriture.

## Journal des parties

Le journal tient en deux tables (ADR `backend-03`, « Les quatre tables »), numérotées par une même
séquence. Les captures sont dans `capture_event` (voir « Territoire »). Tout le reste — arrivées et
départs, tuiles neutralisées, fin et son annonce — est dans `game_event`, modèle `GameEvent` de
`core/journal.py`, décrite ici. En ajout seul, c'est la source de l'audit, du débogage et du flux
d'activité.

| Colonne | Ce que la base y met |
|---|---|
| `seq` | la position dans le journal entier, tirée de la séquence `journal_seq` (`bigint`) que partage `capture_event` : le curseur du flux est une position dans le journal, pas dans une table |
| `game_id` | la partie, clé étrangère vers `game` |
| `type` | l'un des cinq de `GAME_EVENT_TYPES` — `player_joined`, `player_left`, `tiles_neutralized`, `game_ending`, `game_ended` —, contrôlé par la contrainte `ck_game_event_type`, et par elle seule |
| `payload` | le détail propre au type, `{}` par défaut ; pour `player_joined`, `{"player_game_id": "…"}` ; pour `player_left`, `{"player_game_id": "…", "tiles": 137}`, les tuiles du joueur au moment où il part, 0 compris ; ni pseudo ni compte dans l'un ni l'autre ; pour `tiles_neutralized`, `{"player_game_id": "…", "count": 2, "cells": ["8a…", "8a…"]}`, les tuiles d'un lot, en hexadécimal ; pour `game_ending`, `{"minutes": 60}` ou `{"minutes": 10}`, ce qu'il reste avant le terme ; pour `game_ended`, `{"status": "ended_by_timer"}` ou `{"status": "abandoned"}`, le statut de fin de la partie |
| `created_at` | l'instant de l'écriture, `now()` par défaut |

L'application n'envoie ni `seq` ni, quand elle n'a rien à dire, `payload` et `created_at` : la
base les pose, et `GameEvent` les relit à l'insertion. Un seul index, `game_event_game_seq` sur
`(game_id, seq)` : le flux d'une partie, dans l'ordre du journal.

`record_event` est le seul à écrire dans `game_event`, pour l'`api` comme pour le `worker`. Dans la
même transaction, il annonce l'identifiant de la partie sur le canal PostgreSQL `journal`
(`JOURNAL_CHANNEL`) : l'annonce part au commit, et jamais après un retour arrière. L'`api`
l'écoute pour ses flux (voir « État et flux »).

## Authentification

Google seul (ADR `backend-08` à `backend-10`). Le client demande un nonce, le passe à Credential
Manager, puis présente le jeton d'identité que Google a signé ; il vit ensuite avec sa session —
la rafraîchir, la fermer — et présente son jeton d'accès aux routes qui le demandent : ici, son
compte, son pseudo, sa suppression. La page web de suppression présente, elle, un jeton Google :

```
POST /v1/auth/nonce                            →  200  {"nonce": "…", "expires_in": 600}
POST /v1/auth/google   {"id_token": "…"}       →  200  {"access_token": "…", "expires_in": 900,
                                                        "refresh_token": "…",
                                                        "account": {"id": "…", "pseudo": null}}
POST /v1/auth/refresh  {"refresh_token": "…"}  →  200  {"access_token": "…", "expires_in": 900}
POST /v1/auth/logout   {"refresh_token": "…"}  →  204, toujours, même pour un jeton inconnu
GET  /v1/compte        Authorization: Bearer …  →  200  {"id": "…", "pseudo": null}
PUT  /v1/compte/pseudo  Bearer, {"pseudo": "Alex"}  →  200  {"pseudo": "Alex"}
GET  /v1/compte/pseudo/disponibilite?pseudo=Alex  Bearer
                                                →  200  {"disponible": true, "motif": null}
DELETE /v1/compte      Authorization: Bearer …  →  204
POST /v1/compte/suppression-web  {"id_token": "…"}  →  204
```

Les quatre routes `/v1/auth/` et la suppression web sont les seules anonymes ; les quatre premières
sont les seules de connexion — même en développement. Toute autre route `/v1` demande le jeton
d'accès, et toute route de jeu, en plus, un pseudo choisi (voir « Partie »).
`tests/test_porte_derobee.py` parcourt les routes que l'application sert réellement et rougit sur
une route qui s'en passerait — puis, sur chacune de celles qui le demandent, refuse un compte
banni ; un compte sans pseudo aussi, sauf sur la lecture du compte, le choix du pseudo et sa
disponibilité, la suppression et le jeton Mapbox.

Chaque refus a la forme `{"detail": {"code": "…"}}` (ADR `backend-09`, décision 4 ;
`core/errors.py`) :

| Refus | Quand |
|---|---|
| `401 id_token_invalide` | l'un des sept contrôles du jeton échoue (`documents/setup/google-oauth.md` §5) ; la raison va au journal, ligne `auth.id_token_refuse`, jamais le jeton |
| `503 google_injoignable` | les clés de Google ne se lisent pas — réseau, réponse illisible, jeu de clés vide : une panne, pas un jeton refusé ; le nonce n'est pas consommé, le client relance la même connexion ; ligne `auth.google_injoignable` |
| `401 jeton_invalide` | sur une route à jeton d'accès : l'en-tête manque ou n'est pas `Bearer`, la signature, l'algorithme (HS256 seul), l'expiration, une revendication manque ou n'est pas un UUID, le `sub` n'est pas le compte de la session |
| `401 session_inconnue` · `session_remplacee` · `session_fermee` · `session_expiree` | la session n'existe pas, a été remplacée par une connexion plus récente, fermée (déconnexion, script d'administration), ou est inactive depuis plus de `AUTH_REFRESH_IDLE_SECONDS` — au rafraîchissement comme sur une route à jeton d'accès |
| `403 compte_banni` | le compte est `banned` : aucune session ne s'ouvre, aucune ne se rafraîchit, aucune route à jeton ne le sert — la suppression depuis l'app comprise ; la suppression web, seule, l'ignore |
| `403 pseudo_requis` | sur une route de jeu : le compte n'a pas encore choisi son pseudo |
| `404 aucun_compte` | la suppression web : aucun compte n'est lié au `sub` du jeton — vérifié, son nonce consommé |
| `409 pseudo_deja_choisi` | le compte a déjà son pseudo |
| `409 pseudo_indisponible` | la forme en minuscules du pseudo a déjà été attribuée — à un compte vivant ou supprimé : un pseudo n'est jamais libéré |
| `413 corps_trop_volumineux` | un corps de plus de 4 096 octets sous `/v1/auth`, `/v1/compte`, `/v1/partie` ou `/v1/invitation`, de plus de 65 536 sous `/v1/positions` |
| `422 pseudo_format` | le pseudo n'a pas de 3 à 16 caractères `A-Z`, `a-z`, `0-9`, `-` et `_` |
| `422 pseudo_refuse` | le pseudo porte une entrée du filtre de grossièretés — jamais laquelle (spec UX §4.1) |
| `422 requete_invalide` | un corps ou un paramètre malformé — JSON illisible, champ absent ou d'un autre type —, refusé par FastAPI avant la route ; la réponse ne recopie rien de l'entrée, qui peut porter un jeton |
| `429 trop_de_requetes` | 20 requêtes par minute, par adresse et par route, sur `POST /v1/auth/nonce`, `POST /v1/auth/google` et la suppression web ; le débit par adresse de toute l'api (`RATE_LIMIT_IP_REQUESTS`), le seul qui borne la déconnexion ; le magasin de nonces plein ; ou le débit d'un compte dépassé — rafraîchissement, choix du pseudo, disponibilité, jeton Mapbox, codes de partie inconnus, lots de positions |
| `503 mapbox_injoignable` | `GET /v1/map-token` : la Tokens API de Mapbox n'a pas rendu de jeton (voir « Jeton Mapbox ») |

Sur une route à jeton d'accès, chaque 401 porte en outre l'en-tête `WWW-Authenticate: Bearer`
(RFC 6750, §3) ; le rafraîchissement, dont le jeton voyage dans le corps, n'en porte pas.

**Les modules** (`domains/compte/`) : `models.py` les tables `pseudo_claim`, `account`,
`auth_identity` et `auth_session` de l'ADR `backend-10`, dont les règles sont des contraintes de la
base — l'immuabilité du pseudo, un déclencheur de la migration —, `nonces.py` le magasin de
nonces, `google.py` le vérificateur, `sessions.py` les sessions — les ouvrir, les rafraîchir, les
reconnaître, les révoquer —, `tokens.py` les jetons, `dependencies.py` le contrat HTTP des
sessions, la dépendance du jeton d'accès, celle des routes de jeu et le débit par compte,
`pseudo.py` le pseudo — format, filtre, empreinte, choix —, `grossieretes.txt` la liste du filtre,
`avertissement.py` la lecture de l'avertissement (voir « Partie »), `suppression.py` la suppression
du compte, `routes.py` les routes, montées sous `/v1`, `purge.py` la purge horaire,
`revocation.py` le script d'administration.

- **Le nonce** : 32 octets aléatoires, valable 10 minutes, consommé une fois. Le magasin vit en
  mémoire, une instance par application (`app.state.nonces`), 10 000 nonces vivants au plus :
  plein, il **refuse** — 429, `Retry-After` jusqu'à l'expiration du plus ancien — et n'évince
  jamais un nonce vivant, dont l'éviction ferait échouer une connexion en cours.
- **Le vérificateur** : PyJWT, sur les clés de Google lues par un `PyJWKClient` gardé une heure
  (`app.state.google_keys`) ; le décodage tourne dans le pool de fils, la lecture des clés étant
  bloquante, et le nonce se consomme ensuite sur la boucle — le magasin n'a pas de verrou.
- **La session** : le compte est retrouvé par son identité (`google`, `sub`) et verrouillé
  `FOR UPDATE` — deux connexions se suivent ; absent, il est créé sans pseudo, et deux premières
  connexions simultanées n'en créent qu'un (`ON CONFLICT DO NOTHING` sur l'identité). Toute
  session non révoquée passe à `replaced` ; la nouvelle ne garde que l'**empreinte** SHA-256 du
  jeton de rafraîchissement, jamais le jeton.
- **Les jetons** : d'accès, un JWT HS256 (`sub` le compte, `sid` la session, `iat`, `exp`), vérifié
  en HS256 seul, ses quatre revendications requises ; de rafraîchissement, 32 octets aléatoires.
- **L'horloge** (`app.state.clock`, UTC) date la session, son rafraîchissement, l'inactivité qui
  la fait expirer, et l'`iat` du jeton d'accès. L'expiration d'un jeton d'accès se vérifie, elle,
  sur l'horloge murale, celle de PyJWT.
- **Le rafraîchissement** retrouve la session par l'empreinte du jeton, la refuse si elle est
  inconnue, révoquée, inactive depuis plus de `AUTH_REFRESH_IDLE_SECONDS` — l'échéance elle-même
  passe — ou si le compte est banni, puis pose `last_refreshed_at` : l'échéance glisse. La session
  supprimée entre sa lecture et cette écriture, avec son compte, est `inconnue`. Chaque
  refus écrit la ligne `auth.refresh_refuse` : `raison` (`inconnue`, `expiree`,
  `revoquee:logout`, `revoquee:replaced`, `banni`), `session_id` et `account_id` quand ils sont
  connus (`null` sinon), jamais le jeton. Le refus d'un joueur en partie, sauf après une
  déconnexion, émet en outre l'alerte `session-perdue-en-partie` (voir « Sentry »). Son débit est
  par compte : 5 × 3 600 /
  `AUTH_ACCESS_TOKEN_TTL_SECONDS` par heure (20 à 15 min), arrondi au-dessus, compté sur le seul
  chemin qui émet un jeton — un refus ne l'entame pas.
- **La déconnexion** passe la session vivante du jeton à `logout` ; une session déjà remplacée
  garde sa raison.
- **La dépendance du jeton d'accès** (`CurrentAccount`, `dependencies.py`) : le jeton d'abord —
  `HTTPBearer` de FastAPI lit l'en-tête, PyJWT le reste —, puis sa session et son compte, **lus
  ensemble en une requête**. Révocation et bannissement prennent effet dès la requête suivante. Une
  route à jeton d'accès s'écrit `async def route(account: CurrentAccount)` ; une route de jeu,
  `account: PlayerAccount`, qui refuse en plus un compte sans pseudo.
- **La purge** : le worker supprime chaque heure les sessions révoquées, ou expirées, depuis plus
  de 90 jours (voir « Le worker »).
- **Le pseudo** se juge dans cet ordre : son format, le filtre, le compte qui en a déjà un, son
  empreinte. Le format est le motif de la contrainte `CHECK` de `account.pseudo`, en
  correspondance entière — le `$` de Python admet un saut de ligne final ; sa table de cas,
  `contrats/pseudo.json`, est partagée avec le client. Le filtre compare le pseudo en minuscules à
  `grossieretes.txt`, lue une fois par `create_app` (`app.state.profanities`) : une entrée de 4
  lettres ou plus est refusée où qu'elle soit, une plus courte comme segment entier seulement,
  entre le début, la fin, `-` ou `_` — `con` refuse `gros-con`, pas `Constance`. **Le mainteneur
  complète la liste** : une entrée par ligne, en minuscules, sans accent, et aucune qui se loge
  dans un mot courant — `tests/test_pseudo.py` épingle ceux que la graine a écartés. Le choix lit
  le compte sous verrou — deux choix du même compte se suivent —, puis insère l'empreinte
  `sha256(lower(pseudo))` dans `pseudo_claim` (`ON CONFLICT DO NOTHING`) : une empreinte déjà là,
  même posée par un joueur qui valide au même instant sans avoir commis, rend
  `pseudo_indisponible`. L'empreinte et le pseudo se posent dans la même transaction.
- **La disponibilité** juge comme le choix, sans rien réserver ni lire le compte : `motif` vaut
  `null`, `pseudo_format`, `pseudo_refuse` ou `pseudo_indisponible`.
- **La suppression** est un service, `delete_account` — le `supprimer_compte` de l'ADR `backend-10`,
  décision 5 —, en une transaction : le verrou du compte, celui de ses parties actives, le départ
  définitif de sa partie active (voir « Partie »), puis, dans toutes ses participations,
  l'effacement de ses lots de positions, de son pseudo dans l'instantané de fin et de ses
  statistiques de joueur, enfin `DELETE FROM account` ; sa docstring dit pourquoi dans cet ordre.
  Identités et sessions partent en cascade, `pseudo_claim` reste. Ses deux entrées :
  `DELETE /v1/compte`, et la suppression web, qui passe par le même vérificateur que la connexion,
  ignore `banned` (décision 7) et rend `404 aucun_compte` sans compte lié au `sub`. Un téléphone qui
  tournerait encore reçoit `401 session_inconnue` à sa requête suivante — et dès la requête en cours
  si elle attendait un verrou de la suppression : rafraîchissement, choix du pseudo, lecture de
  l'avertissement, création d'une partie, rejoint, départ ; la connexion crée alors un compte neuf,
  la déconnexion et les deux suppressions rendent 204, et un lot de positions
  `409 aucune_partie_active` (`tests/test_suppression.py`, route par route). Les participations du
  compte restent, `player_game.account_id` vidé par la clé étrangère, avec leurs captures ; les
  tuiles de celle qui vient de partir se libèrent ensuite, comme à tout départ (voir « Le worker »).
  Celle d'une partie finie reste `active` et garde les siennes, puisqu'elle ne se quitte plus. Dans
  l'instantané de fin, ses tuiles et ses points restent, et les statistiques de la partie, anonymes,
  ne changent pas.

**Révoquer les sessions d'un compte** — pas de back-office (cadrage §12.6), une commande, dans un
conteneur éphémère de l'`api`, depuis la racine :

```
docker compose -f infra/docker-compose.yml --env-file .env run --rm api python -m arpendo_api.domains.compte.revocation <account_id>
```

En production, sur la VM, la même commande avec `-f infra/compose.prod.yml`. Les sessions
vivantes du compte passent à `logout` — la seule raison de révocation qui ne soit pas un
remplacement — et une ligne `auth.sessions_revoquees` dit combien. Le téléphone l'apprend à son
rafraîchissement suivant, le jeton d'accès à sa requête suivante. Bannir passe par
`account.status`, pas par ce script : `infra/README.md`, « Fermer un compte ».

| Réglage | Rôle |
|---|---|
| `GOOGLE_WEB_CLIENT_ID` | l'`aud` exact du jeton d'identité ; pas un secret, lisible en clair |
| `AUTH_ACCESS_TOKEN_KEY` | la clé HS256 des jetons d'accès — un `Secret`, 32 octets au moins |
| `AUTH_ACCESS_TOKEN_TTL_SECONDS` | la durée de vie d'un jeton d'accès, 900 |
| `AUTH_REFRESH_IDLE_SECONDS` | l'inactivité qui fait expirer une session, 7 776 000 (90 jours) |
| `MAPBOX_USERNAME` | le compte Mapbox, dans le chemin de la Tokens API ; lisible en clair |
| `MAPBOX_TOKENS_SECRET` | le secret `sk.` `arpendo-api-tokens` qui émet les jetons temporaires — un `Secret` (`documents/setup/mapbox.md` §1) |

**La clé se contrôle au démarrage.** `create_app` signe un jeton de contrôle : sous 32 octets,
l'api s'arrête sur une `ConfigurationError` qui nomme `auth_access_token_key`, jamais sa valeur,
sans cause chaînée. Le refus vient de PyJWT, par l'option `enforce_minimum_key_length` posée sur
**son instance** : le `jwt.encode` du module n'en fait qu'un avertissement.

**Les tests se passent de Google** : une clé RSA tirée en mémoire, publiée en JWKS par une
sous-classe de `PyJWKClient` dont seule la lecture réseau (`fetch_data`) est remplacée. Ils
substituent leur horloge, leur magasin, leur source de clés et la liste du filtre dans
`app.state`.

**La borne des corps** est un middleware ASGI pur (`core/body_limit.py`), le plus intérieur : une
426 et un 429 passent avant elle. Chaque racine a la sienne, dans `MAX_BODY_BYTES_BY_ROOT` : 4 Kio,
et 64 Kio pour les lots de positions. Un `Content-Length` trop grand est refusé sans rien lire ;
sinon le corps est lu jusqu'à la borne — un corps `chunked` n'annonce pas sa taille —, puis rejoué
à l'application.

## Jeton Mapbox

L'app n'embarque aucun jeton Mapbox : elle demande à l'api un jeton **temporaire** (`tk.`), que
l'api tire du seul secret Mapbox du projet, `MAPBOX_TOKENS_SECRET` (`documents/setup/mapbox.md`,
§1 et §3). `GET /v1/map-token` le rend à une session valide, avec son expiration :

```
GET /v1/map-token   Authorization: Bearer …  →  200  {"token": "tk.…", "expires_at": "2026-12-20T13:27:53Z"}
```

- **L'émission** (`core/mapbox.py`) : `POST https://api.mapbox.com/tokens/v2/{MAPBOX_USERNAME}`,
  le nom encodé en un seul segment du chemin, le secret en paramètre `access_token`, avec `{"expires": <l'appel + 59 min>, "scopes":
  ["styles:tiles", "styles:read", "fonts:read", "datasets:read"]}` — `expires` au format de la
  doc (`2016-09-15T19:27:53.000Z`), une minute sous la borne d'une heure. Tout 2xx qui porte un
  `token` en `tk.` et un `expires` ISO 8601 est servi ; `expires_at` est l'`expires` **rendu par
  Mapbox**, lu en UTC s'il n'a pas de fuseau. Un client `httpx` par émission, délai de 10 s.
- **Le cache** : un seul `tk.`, partagé par tous les comptes, dans la mémoire de l'api
  (`app.state.map_tokens`) — un processus unique (cadrage §13.8) ; redémarrer l'api le vide. Il
  est servi jusqu'à **cinq minutes** avant son expiration, puis réémis à la demande suivante. Une
  émission à la fois : les demandes qui arrivent pendant une émission en partagent l'issue — un
  seul appel, qu'il réussisse ou qu'il échoue, toutes en `503` dans ce cas ; celle qui arrive
  après une émission en échec réémet. Une demande annulée n'annule pas l'émission des autres.
- **Les refus** : `401` sans jeton d'accès, comme toute route à jeton ; `429 trop_de_requetes`
  au-delà de **10 par heure et par compte** (`MAP_TOKENS_PER_HOUR`, `core/map_token.py`) ;
  `503 mapbox_injoignable` sur **toute** erreur de la Tokens API — un statut hors 2xx (401 d'un
  secret invalide ou supprimé, 422 d'un `expires` ou de portées refusés, 404, 5xx), une erreur de
  transport, un délai dépassé, une URL que les réglages rendent invalide (`InvalidURL`), une
  réponse sans `tk.` ou sans expiration lisibles, ou dont l'expiration est déjà passée ou à cinq
  minutes au plus. Rien n'est alors mis en cache, et la ligne `mapbox.injoignable` (niveau
  `warning`) en donne la cause dans `raison` : `HTTP <statut>`, le nom de l'exception, `jeton`,
  ou `expiration`.
- **Le secret ne s'écrit nulle part** : il voyage dans l'URL que `httpx` journalise au niveau
  INFO, d'où la forme d'un jeton Mapbox dans le masquage des journaux et de Sentry (voir
  « Journaux »). `tests/test_jeton_mapbox.py` relit toutes les lignes, `httpx` compris, sur le
  succès et sur chaque panne.

**Les tests se passent de Mapbox** : la Tokens API est doublée par un `httpx.MockTransport`, posé
sur un cache neuf dans `app.state.map_tokens`. `tests/test_depot_sans_jeton_mapbox.py` cherche la
forme d'un jeton Mapbox — `pk.`, `sk.` ou `tk.` suivi de `eyJ` — dans chaque fichier de `client/`
suivi par git et présent sur le disque, manifestes Android compris, et n'en trouve aucun ; un
dépôt jetable piégé le fait rougir.

## Partie

Lire sa partie active, en créer une, vérifier un code, rejoindre et quitter ; lire le résultat d'une
partie finie et le marquer vu (`domains/partie/routes.py`) ; dater la lecture de l'avertissement
« Joue prudemment » (`domains/compte/routes.py`). Toutes sont des routes de jeu : un jeton d'accès,
et `403 pseudo_requis` sans pseudo.

```
GET  /v1/partie                   →  200  {"partie": {"id": "…", "code": "K7MP2Q",
                                                      "ends_at": "2026-12-27T10:00:00Z",
                                                      "steal_cooldown_seconds": 300,
                                                      "color_id": 1, "pattern_id": "plein"},
                                           "avertissement_lu": false, "resultat_a_voir": null}
POST /v1/partie      {"duration_seconds": 86400, "color_id": 1}  →  201, la partie
GET  /v1/invitation?code=K7MP2Q   →  200  {"couleurs_prises": [1, 3]}
POST /v1/invitation  {"code": "K7MP2Q", "color_id": 2}           →  200, la partie
PUT  /v1/partie/{id}/depart       →  204
GET  /v1/partie/{id}/resultat     →  200  {"lignes": [{"player_game_id": "…", "pseudo": "Zoé",
                                                       "color_id": 1, "pattern_id": "plein",
                                                       "tuiles": 3, "score": 300,
                                                       "rang": 1, "moi": true}]}
PUT  /v1/partie/{id}/resultat/vu  →  204
PUT  /v1/compte/avertissement     →  204
```

« La partie » a la forme de la clé `partie` de `GET /v1/partie`, qui vaut `null` pour un joueur sans
partie active. `duration_seconds` est l'une des huit durées, `color_id` va de 1 à 10 ; toute autre
valeur, un nombre écrit en chaîne compris, rend `422 requete_invalide`.

| Refus d'une entrée, dans l'ordre où ils se testent | Quand |
|---|---|
| `429 trop_de_requetes` | sur `/v1/invitation` : dix codes inconnus déjà essayés dans l'heure (voir « Limitation de débit ») |
| `409 deja_dans_une_partie` | le joueur a une partie active ; le seul refus propre de `POST /v1/partie` |
| `404 code_inconnu` | aucune partie ne porte ce code |
| `409 partie_terminee` | son terme est atteint, elle est close, ou son dernier joueur vient de la quitter |
| `409 partie_complete` | elle a déjà dix joueurs |
| `409 couleur_prise` | au rejoint seulement |

Vérifier un code ne réserve rien : la couleur se joue au rejoint.

**Quitter** est définitif : la participation passe à `left`, datée par `left_at`, sa couleur et sa
place se libèrent, et le joueur qui revient reçoit une participation neuve. Le départ nomme la
partie quittée, pour qu'un rejeu après une réponse perdue ne fasse pas quitter la suivante. Un
identifiant qui n'est pas un UUID rend `422 requete_invalide` ; puis, dans cet ordre :

| Réponse au départ | Quand |
|---|---|
| `403 non_participant` | le joueur n'est jamais entré dans cette partie, ou elle n'existe pas : le même refus |
| `204`, sans second effet | il en est déjà parti, même si elle est close depuis |
| `409 partie_terminee` | son terme est atteint, ou elle est close : la participation ne change plus |
| `204` | il part |

Le départ n'écrit que la sortie du joueur. Le `worker` libère ensuite ses tuiles, puis passe la
partie à `abandoned` s'il n'y reste personne (`domains/territoire/neutralisation.py`, voir « Le
worker ») : aucune route ne clôt une partie (cadrage §4.5).
`tests/test_partie_routes.py` épingle l'ensemble exact des routes `/v1/partie` et `/v1/invitation`.

**Le résultat** d'une partie finie se propose à chacun de ses joueurs jusqu'à ce qu'il le marque vu,
quel que soit le téléphone (`domains/partie/resultat.py`). `resultat_a_voir`, dans `GET /v1/partie`,
est l'identifiant de la dernière partie du joueur au terme atteint, où il était présent et dont il
n'a pas marqué le résultat vu ; `null` sinon. La clé se remplit dès le terme, avant la clôture, que
le `worker` écrit quelques secondes plus tard. Elle ne nomme jamais une partie quittée, donc jamais
une partie `abandoned`, que tous ont quittée.

- `lignes` est l'instantané de fin, `game_result` : les joueurs présents à la fin, par tuiles
  décroissantes, puis par `player_game_id`. `pseudo` vaut `null` si le compte est supprimé depuis.
- `rang` est le même à égalité de tuiles, et le suivant saute : 1, 1, 3.
- `moi` est vrai sur la ligne du joueur qui demande, et sur elle seule.
- Marquer vu garde la date de la première fois ; rejoué, le même `204`.

Un identifiant qui n'est pas un UUID rend `422 requete_invalide` ; puis :

| Refus des deux routes, dans l'ordre où ils se testent | Quand |
|---|---|
| `403 non_participant` | le joueur n'est jamais entré dans cette partie, l'a quittée, ou elle n'existe pas : le même refus |
| `409 partie_en_cours` | elle n'est pas close, même si son terme est atteint : à redemander |

L'avertissement garde la date de sa première lecture, et vaut pour le compte, quel que soit le
téléphone.

## Territoire

Un téléphone envoie ses positions par lots, à une route de jeu (`domains/territoire/routes.py`) :

```
POST /v1/positions   {"id": "<uuid>", "sent_at": "2026-12-27T10:00:00Z",
                      "points": [{"recorded_at": "2026-12-27T09:59:55Z",
                                  "latitude": 48.86745, "longitude": 2.3635,
                                  "accuracy": 10.0, "is_mock": false}]}
  →  200  {"captures": [{"cell": "8a1fb4662b17fff", "captured_at": "2026-12-27T09:59:55Z"}],
           "trop_rapide": false, "tuiles": 1, "score": 100}
```

- `id` est choisi par le téléphone : un réessai le garde et refait son `sent_at`, l'heure de cette
  tentative ; il reçoit la même réponse, à l'octet près.
- De 1 à 300 points. `accuracy` est la marge d'erreur, en mètres. `cell` est l'index H3 en
  hexadécimal ; `tuiles` et `score` sont ceux du joueur après le lot.
- Une date est une chaîne ISO 8601 avec son fuseau, de 1970 à 2099 : une horloge fausse passe, le
  serveur date à la sienne. Un nombre en chaîne, un booléen en nombre ou l'inverse, une latitude
  hors de ±90, une longitude hors de ±180 rendent `422 requete_invalide`, sans rien écrire.
- `409 aucune_partie_active` : le joueur n'a pas de partie, l'a quittée, ou son terme est atteint à
  l'arrivée du lot.
- 30 lots par minute et par compte, et 64 Kio par lot.

`apply_batch` (`domains/territoire/positions.py`) rejoue le lot dans la partie active du joueur, en
une transaction que l'appelant commet. Il verrouille la ligne de la partie (`FOR UPDATE`, ADR
`backend-03`, « Décision », point 3), et relit **ensuite seulement** ce qui décide : la partie et la
participation — close ou quittée pendant l'attente, le lot est refusé sans rien écrire —, le lot —
déjà reçu de ce joueur, sa réponse gardée repart —, puis les tuiles, les verrous de vol et les
positions acceptées des lots précédents, dont `rules.py` a besoin pour le rejouer.

| Table | Ce qu'un lot y écrit |
|---|---|
| `capture_event` | une ligne par capture, dans l'ordre du rejeu : leurs `seq` suivent, dans une partie, l'ordre des validations. En ajout seul : un déclencheur refuse `UPDATE`, `DELETE` et `TRUNCATE`, au rôle de l'`api` aussi |
| `tile` | le propriétaire de la tuile et le `seq` de sa capture |
| `steal_lock` | l'heure du dernier vol, par couple voleur-victime |
| `position_batch` | le lot : ses positions brutes, marquées acceptées ou non, et sa réponse. Purgé à 72 h (voir « Le worker ») |
| `game`, `player_game` | `capture_count`, et `last_batch_at` |

`capture_event` a trois index : `(game_id, cell, seq DESC)` pour le propriétaire d'une tuile,
`(game_id, seq)` pour le flux, et `(player_game_id, seq DESC)` pour la dernière capture d'un joueur.
Le troisième évite de remonter tout le journal pour un joueur qui ne prend plus rien : 7,5 ms sans
lui sur 100 000 captures, 37 ms sur 500 000, moins de 0,1 ms avec (mesuré le 28 décembre 2026). Une
requête écrite sur l'égalité du joueur l'ignore dès que la table a ses statistiques ; `_players`
(`domains/flux/lecture.py`) dit pourquoi.

`position_batch` a deux index : `(received_at)` pour la purge, et `(player_game_id, accepted_until)`
pour les lots d'où repart la mesure de la vitesse. Le second évite de relire les 72 h du joueur à
chaque lot : environ 20 ms sans lui pour un joueur qui en garde 35 520, 0,2 ms avec, sans surcoût
mesurable à l'insertion (mesuré le 31 décembre 2026). `_load_trail`
(`domains/territoire/positions.py`) dit pourquoi sa requête porte une borne haute.

**Le plafond.** À 500 000 captures (`MAX_CAPTURES`), la partie continue mais les captures en trop
sont refusées, et une ligne `captures.plafond_atteint` dit la partie, la participation et leur
nombre. Le lot qui atteint 150 000 fait partir l'alerte Sentry `captures-nombreuses`, une fois
commis.

**Les flux.** Une fois le lot commis, s'il a pris une tuile, la route réveille les flux de la partie
(voir « État et flux »).

| Réglage | Rôle |
|---|---|
| `CAPTURE_MAX_ACCURACY_METERS` | la marge d'erreur, en mètres, au-delà de laquelle une position ne compte ni pour la capture ni pour la vitesse, 30 ; un nombre fini strictement positif |

## État et flux

Un joueur présent lit toute sa partie d'un coup, puis ses nouvelles, et reçoit chaque changement en
direct, par trois routes de jeu (`domains/flux/routes.py`). L'état :

```
GET /v1/partie/{id}/etat
  →  200  {"curseur": "1042", "heure_serveur": "2026-12-28T10:00:00Z",
           "joueurs": [{"player_game_id": "…", "pseudo": "Zoé", "color_id": 1,
                        "pattern_id": "plein", "tuiles": 1, "score": 100,
                        "derniere_capture": {"cell": "8a1fb4662b17fff",
                                             "captured_at": "2026-12-28T09:59:55Z"},
                        "cells": ["8a1fb4662b17fff"]}]}
```

- `curseur` est la position de l'état dans le journal de la partie, en chaîne : le plus grand `seq`,
  captures et événements confondus.
- `joueurs` sont les présents. Les tuiles d'un joueur parti n'y sont plus, libérées ou non.
- `derniere_capture` est la dernière du journal, même volée depuis ; `null` pour qui n'a rien pris.
  C'est la seule heure de capture rendue, et aucune position ne l'est (cadrage §7.5).
- Le corps est compressé en gzip si le client l'accepte, par la route et non par un middleware, qui
  s'appliquerait à toute l'api.
- 30 lectures par minute et par compte.

L'activité, toutes les nouvelles de la partie, la plus récente d'abord, sans pagination et les mêmes
pour chacun :

```
GET /v1/partie/{id}/activite
  →  200  {"heure_serveur": "2026-12-28T10:00:00Z",
           "entrees": [{"id": "1042", "type": "depart", "date": "2026-12-28T09:59:55Z",
                        "joueur": {"player_game_id": "…", "pseudo": "Bob", "color_id": 3},
                        "tuiles": 137, "minutes": null}]}
```

| `type` | L'événement du journal | Ce que l'entrée porte |
|---|---|---|
| `arrivee` | `player_joined`, sauf le premier de la partie, celui de son créateur | `joueur` |
| `depart` | `player_left` | `joueur`, et `tuiles`, le nombre qu'il avait en partant ; 0 si l'événement n'en porte pas |
| `fin_imminente` | `game_ending` | `minutes`, ce qu'il reste avant le terme |
| `fin` | `game_ended` | rien de plus |

- Toute clé est toujours présente, `null` quand elle est sans objet. `id` est la position de
  l'entrée dans le journal, en chaîne ; elle donne l'ordre, pas `date`.
- `pseudo` se lit au compte : `null` s'il est supprimé. Un joueur parti garde sa couleur ; revenu,
  il a une seconde arrivée.
- Aucune entrée ne porte de tuile, de position ni de lieu : `tiles_neutralized` et les captures n'en
  donnent pas.
- 30 lectures par minute et par compte, comptées à part de celles de l'état.

Le flux, en SSE, à partir du curseur de l'état, puis du dernier `id` reçu :

```
GET /v1/partie/{id}/flux      Last-Event-ID: 1042
  →  200  event: changements
          data: {"cells": {"8a1fb4662b17fff": "…", "8a1fb4662b07fff": null},
                 "joueurs": [{"player_game_id": "…", "pseudo": "Zoé", …}], "partis": ["…"],
                 "entrees": [{"id": "1043", "type": "depart", …}]}
          id: 1043
```

- `cells` donne le propriétaire de chaque tuile touchée, `null` si elle est libre ; `joueurs`,
  l'état de chaque joueur présent dont quelque chose a changé, arrivées comprises, aux champs de
  l'état sans ses tuiles ; `partis`, les participations qui ont quitté la partie ; `entrees`, les
  nouvelles écrites depuis le curseur, à la forme et dans l'ordre de l'activité.
- Un message porte des valeurs du moment, et chaque nouvelle son `id` : le recevoir deux fois ne
  change rien. Un seul peut réunir plusieurs changements ; il part aussi pour une nouvelle seule, et
  rien ne part quand rien n'a changé.
- `event: recharger`, `data: {}`, sans `id`, puis la fin : l'état est à relire, puis l'activité,
  dans cet ordre — une nouvelle écrite entre les deux manquerait sinon. Le curseur est absent,
  malformé, étranger au journal de cette partie, ou en retard de plus de 5 000 changements de tuiles
  (`MAX_CATCH_UP`). Un code d'erreur ferait rouvrir le client au même curseur.
- `event: fin`, `data: {}`, sans `id`, puis la fin : la partie est close, et son résultat se lit
  (voir « Partie »). Le flux reste ouvert le terme passé, jusqu'à cette clôture, que le `worker`
  écrit quelques secondes plus tard ; les derniers changements, dont l'entrée `fin`, partent avant
  le message `fin`.
- Un battement, `: ping`, part toutes les 15 s de silence : c'est celui de FastAPI.
- Le flux finit à l'arrêt de l'`api`, à l'échéance du jeton qui l'a ouvert, après `fin`, et après le
  message qui porte le départ de son propre joueur. Dans ces trois derniers cas, le rouvrir rend un
  refus : 401, 409 ou 403. Celui d'un joueur dont le compte est supprimé après le terme finit à la
  clôture : il en reçoit l'entrée `fin`, sans le message `fin`.
- 2 flux à la fois par compte, un troisième finissant le plus ancien, et 20 ouvertures par 10 minutes
  (voir « Limitation de débit »).

Les refus des trois routes, avant le premier octet du flux :

| Refus, dans l'ordre où ils se testent | Quand |
|---|---|
| `403 non_participant` | le joueur n'est pas dans cette partie, l'a quittée, ou elle n'existe pas |
| `409 partie_terminee` | son terme est atteint, ou elle est close |

`domains/flux/lecture.py` porte les deux lectures, `read_state` et `read_changes`, chacune dans un
instantané que l'appelant ouvre (voir « Sessions »). La seconde ne rejoue pas le journal : il lui dit
quelles tuiles et quels joueurs ont été touchés, et elle lit leurs valeurs du moment.
`read_entries` (`domains/flux/activite.py`) tire les nouvelles du journal, pour l'activité comme pour
les changements : la règle des entrées ne s'écrit que là.

`domains/flux/diffusion.py` pousse ces changements (cadrage §13.8). **Rien ne transporte de données
entre l'écriture et la diffusion** : un réveil dit seulement que le journal d'une partie a grandi,
et chaque flux le relit depuis son curseur. Deux choses réveillent : la route des positions, en
mémoire, après son commit ; et l'annonce de `record_event`, de l'`api` comme du `worker`, que
l'`api` écoute par `LISTEN`.

- **Rien ne se perd.** Le flux note le réveil attendu avant de lire : un changement commis pendant
  sa lecture le réveille aussitôt. Si la connexion d'écoute tombe, l'`api` écrit une ligne
  `flux.ecoute_perdue`, la rouvre une seconde après, et réveille tous les flux. Elle démarre aussi
  sans base.
- **Une lecture par réveil**, que partagent les flux d'une partie au même curseur tant qu'elle
  court. Finie, elle ne reste pas en mémoire : elle resservirait le pseudo d'un compte supprimé
  depuis. Une lecture en échec finit les flux qui l'attendaient, en 500 si rien n'était encore
  parti : le client rouvre au même curseur, et la lecture se refait.
- **Un flux ne tient aucune connexion** : chaque lecture prend la sienne et la rend. L'écoute, elle,
  en garde une du pool, tant que l'`api` tourne.

Une partie de 100 000 tuiles pèse 1,8 Mo, 0,3 Mo compressée, et se lit en un à deux dixièmes de
seconde (mesuré le 28 décembre 2026) ; `just test-one tests/test_etat_routes.py`
l'affiche, `just test-api`, en processus parallèles, non.

## Limitation de débit

Chaque requête est comptée en mémoire, par **dimension** et par clé, en fenêtre fixe. Au-delà du
quota, l'api répond **429** `{"detail": {"code": "trop_de_requetes"}}`, avec un `Retry-After`
valant ce qu'il reste de la fenêtre, arrondi à la seconde supérieure — jamais `0`. C'est la forme
d'erreur de l'ADR `backend-09` (décision 4), et la seule forme d'un 429 dans l'api : derrière le
limiteur, un débit par compte ou une ressource pleine — le magasin de nonces — lève `RateLimited`,
que `create_app` rend par la même réponse. Aucune route n'est exemptée : `/health` compte comme les autres,
ses quelques sondes par minute étant négligeables devant le quota — et c'est ce qui en fait
l'endpoint réel des tests.

**Ajouter un axe de limitation, c'est ajouter une entrée à `DIMENSIONS`** (`core/rate_limit.py`),
sur le modèle de `PROBES` : un nom, une fonction qui tire la clé de la requête, et deux fonctions
qui lisent le quota et la fenêtre dans les réglages. Le middleware ne les connaît pas et ne change
pas. Une clé `None` veut dire « cet axe ne s'applique pas à cette requête » : elle passe alors sans
être comptée. Deux axes aujourd'hui :

| Axe | Clé | Quota |
|---|---|---|
| `ip` | `ip:<adresse>` | `RATE_LIMIT_IP_REQUESTS` par `RATE_LIMIT_IP_WINDOW_SECONDS` |
| `sign_in` | `sign_in:<route>:<adresse>`, sur les routes de `SIGN_IN_PATHS` seules | 20 par minute, par adresse **et par route** (ADR `backend-09`, décision 4) |

`SIGN_IN_PATHS` liste les routes anonymes qui présentent un jeton Google, ou en préparent un —
`POST /v1/auth/nonce`, `POST /v1/auth/google` et `POST /v1/compte/suppression-web` ; un test
vérifie que chacune existe dans l'application.

**Les débits « par compte » ne passent pas par ce middleware** (ADR `backend-09`, décision 4, « Où
se comptent les débits ») : le compte n'est connu qu'après l'authentification. Ils se posent par
`limit_per_account(request, action, account_id, quota, window)`, sur le même compteur, sous
`account:<action>:<compte>` — dans une dépendance de route, `rate_limited_account(action, quota,
window)` (`dependencies.py`), qui remplace `CurrentAccount`, ou celle du domaine, derrière
`PlayerAccount`, pour les lots de positions et les flux ; ou dans la route : le rafraîchissement ne
connaît son compte qu'après avoir lu la session, un code de partie n'est compté que s'il est
inconnu, et l'état comme l'activité se comptent à leur entrée. Au-delà du quota, elle lève
`RateLimited` : le même 429, avec son `Retry-After`. Derrière une dépendance, chaque requête
authentifiée compte, que la route la serve ou la refuse : un compte n'essaie pas plus de pseudos que
son débit. Le rafraîchissement, lui, ne compte que ce qui émet un jeton. Un code de partie est
compté **avant** d'être lu, puis rendu, par `refund_per_account(request, action, account_id)`, s'il
n'était pas inconnu : une rafale simultanée ne passe pas la borne. Le quota atteint, tout code est
refusé, même connu : le servir dirait lequel existe. Un passage refusé, lui, ne compte pas. Deux
vérifications simultanées d'un compte à neuf codes inconnus voient donc la seconde refusée, même sur
un code connu ; la suivante passe.

| Action | Quota |
|---|---|
| `refresh` | 5 × 3 600 / `AUTH_ACCESS_TOKEN_TTL_SECONDS` par heure, arrondi au-dessus — 20 à 15 min, 300 pendant l'essai à jetons d'une minute |
| `pseudo` | 20 par heure — `PUT /v1/compte/pseudo` |
| `disponibilite` | 30 par minute — `GET /v1/compte/pseudo/disponibilite` |
| `map_token` | 10 par heure — `GET /v1/map-token` |
| `code_inconnu` | 10 codes inconnus par heure — `GET` et `POST /v1/invitation` ensemble |
| `positions` | 30 par minute — `POST /v1/positions` ; un lot refusé en 409 ou en 422 compte aussi, sauf un JSON illisible, que FastAPI refuse avant l'authentification |
| `etat` | 30 par minute — `GET /v1/partie/{id}/etat` ; une lecture refusée en 403 ou en 409 compte aussi |
| `activite` | 30 par minute — `GET /v1/partie/{id}/activite` ; une lecture refusée en 403 ou en 409 compte aussi |
| `flux` | 20 par 10 minutes — `GET /v1/partie/{id}/flux` ; une ouverture refusée en 403 ou en 409 compte aussi |
| `session_perdue` | 1 alerte par heure (voir « Sentry ») ; au-delà, elle se tait, et le refus du rafraîchissement ne change pas |

| Réglage | Rôle |
|---|---|
| `RATE_LIMIT_IP_REQUESTS` | requêtes autorisées par adresse et par fenêtre |
| `RATE_LIMIT_IP_WINDOW_SECONDS` | durée de la fenêtre, en secondes |
| `FORWARDED_ALLOW_IPS` | lue par **uvicorn**, pas par `Settings` — voir plus bas |

**Les flux ouverts se comptent à part** : 2 à la fois par compte (`MAX_STREAMS_PER_ACCOUNT`,
`domains/flux/diffusion.py`), en mémoire, la place rendue à la fin du flux quelle qu'elle soit. Un
troisième, une fois admis, finit le plus ancien. Le refuser priverait du direct un joueur dont le
téléphone a perdu deux fois le réseau : le serveur ne voit pas ces connexions mourir, et garderait
leurs places jusqu'à l'échéance du jeton.

**Le compteur** est un `FixedWindowCounter` (`core/fixed_window.py`), que partagent les axes du
middleware et les débits par compte. La fenêtre d'une clé s'ouvre à son premier passage et ne glisse
pas ; à sa clôture, la clé est purgée au passage suivant, quelle que soit la clé qui passe — un tas
des échéances évite de balayer toutes les clés à chaque requête. Il est synchrone, donc juste sans
verrou sur la boucle d'événements, et son horloge est injectable : les tests avancent le temps à la
main au lieu de l'attendre.

**Une instance par application**, créée par `create_app` et rangée dans `app.state` — jamais un
singleton de module : deux applications de test ne partagent aucun compteur.

**Un seul processus.** Le compteur n'est juste que si l'`api` tourne sur un processus unique, ce
que l'ADR `backend-01` fixe : sur deux processus, chacun tiendrait le sien et le quota réel serait
multiplié. `tests/test_rate_limit.py` refuse `--workers`, `UVICORN_WORKERS` et
`WEB_CONCURRENCY` dans l'image comme dans les services du paquet des deux composes. Un
redémarrage remet les compteurs à zéro : sans conséquence pour un anti-abus.

### L'adresse comptée, et à qui l'on croit

Le limiteur ne lit **jamais** `X-Forwarded-For`. Il compte `request.client.host`, que le
`ProxyHeadersMiddleware` d'uvicorn — actif par défaut — a déjà remplacé par l'adresse annoncée par
le proxy **si et seulement si** le pair figure dans `FORWARDED_ALLOW_IPS`. Une seule décision, un
seul endroit. Les nuances qui se paient cher :

- **Ne jamais poser `*`.** Il ne se contente pas de faire confiance à tout le monde : il
  **change d'algorithme**. Sous `*`, uvicorn retient le **premier** hôte de la liste — celui de
  gauche, entièrement écrit par le client — et ne le valide même pas comme adresse : un
  `X-Forwarded-For: pas-une-ip` devient tel quel la clé de comptage. Le limiteur est alors à la
  fois contournable (une valeur différente à chaque requête) et une fabrique de clés arbitraires
  qui vivent une fenêtre entière. Le raccourci est tentant quand l'adresse de la passerelle est
  imprévisible ; il désarme la limitation.
- **`*` accompagné n'est pas `*`.** `FORWARDED_ALLOW_IPS=*,10.0.0.1` ne vaut pas « tout le
  monde » : le `*` y devient un nom d'hôte littéral que personne ne porte, et la liste se comporte
  exactement comme `10.0.0.1`. Le raccourci total n'existe que pour `*` **seul**. Une valeur vide,
  elle, ne fait confiance à personne.
- **Hors `*`, l'adresse retenue est le premier hôte non fiable en partant de la droite**, pas le
  premier de la liste. Chaque proxy ajoute à la fin : la droite est le seul bout qu'un client ne
  contrôle pas.
- **La liste accepte les IP, les CIDR et les littéraux.** Une IP mal écrite ne lève rien : elle
  devient un littéral, qui ne correspondra jamais à personne.

**En production**, c'est le sous-réseau du compose où vit Caddy, littéral dans
`infra/compose.prod.yml` et comparé au réseau déclaré par `tests/test_compose_prod.py` — **jamais
le défaut**. Derrière un reverse proxy dont l'adresse n'est pas déclarée, aucun en-tête n'est cru et
le limiteur compte l'adresse interne de Caddy pour *tous* les joueurs : le quota par adresse
devient un plafond global, « et le premier joueur actif bloquerait les autres » (cadrage §13.7).
Sûr du côté de l'usurpation, dégradé du côté de la disponibilité — pas un état où l'on s'installe.

Dans la pile locale, les requêtes venues de l'hôte atteignent le conteneur avec pour pair la
passerelle du bridge Docker : tout le trafic de la machine partage donc un seul compteur tant
qu'aucun reverse proxy n'est devant. Sans conséquence au quota par défaut.

## Contrôle de version du client

**Un seul seuil**, `CLIENT_BUILD_MIN` (cadrage §14.1). Le client porte son numéro de build — le
`versionCode` Android, entier monotone, jamais du semver — dans l'en-tête `X-Client-Build` de
**chaque** requête, et l'api le compare au seuil quelle que soit la route :

| `X-Client-Build` | Réponse |
|---|---|
| absent | la requête passe sans contrôle — sondes, vérification d'un déploiement, routes relayées depuis `arpendo.fr` |
| uniquement des chiffres ASCII, au moins 1, et au moins le seuil | la requête passe ; égal au seuil, elle passe aussi |
| sous le seuil | **426** `{"detail": {"code": "mise_a_jour_requise"}}` — l'app affiche un écran bloquant vers le magasin |
| autre chose — lettres, signe, souligné, blanc intérieur, chiffres non ASCII, `0` | **400** `{"detail": {"code": "build_invalide"}}` |

**Les blancs des bords n'arrivent pas jusqu'à l'api** : le serveur HTTP les retire de la valeur —
mesuré sur h11 0.16.0, le parseur d'uvicorn ici, `X-Client-Build:   5  ` arrive `5`. ` 5` et `5 `
passent donc comme `5` ; un blanc intérieur (`5 5`) donne 400. Seul un appel ASGI direct, celui des
tests, fait arriver un blanc de bord — refusé lui aussi.

La lecture n'emprunte ni `int()` ni `str.isdigit()` : le premier accepte un signe, des soulignés,
des blancs et les chiffres d'autres écritures, le second l'exposant `²` qu'un en-tête décodé en
latin-1 peut porter. Un nombre plus long que le seuil n'est jamais converti — il le dépasse —,
ce qui laisse passer un en-tête de plusieurs milliers de chiffres au lieu d'en faire une 500.

Le contrôle est un **middleware ASGI pur** (`ClientBuildMiddleware`, `core/version.py`), pour ne
pas retenir la SSE, et il se place **à l'intérieur** du limiteur : une rafale de 426 est comptée
comme une autre, et finit en 429.

`GET /version` publie le seuil en vigueur — c'est là qu'on vérifie qu'un geste qui le monte a
pris — et le tag déployé, sur lequel le déploiement vérifie que la version levée est celle qui
répond (#47). Route **publique**, à la racine et non sous `/v1` : elle précède la session, et un
client qui doit apprendre qu'il est trop vieux pour parler à `/v1` ne peut pas être obligé de
connaître `/v1` pour le demander — la même raison qui garde `/health` à la racine.

```
GET /version  →  200  {"min_build": 1, "version": "dev"}
```

| Réglage | Rôle |
|---|---|
| `CLIENT_BUILD_MIN` | le build minimal accepté, ≥ 1 |
| `ARPENDO_VERSION` | le tag déployé (`v0.1.0`), posé par le déploiement — `dev` sur le poste ; lisible en clair, requis comme tout réglage |

## Le worker

**Un seul paquet, deux points d'entrée** (cadrage §13.0) : l'api HTTP et le worker sont deux hôtes
de la même couche de services. Même image, commande différente, **conteneur distinct** — ils ne
fusionnent jamais, parce qu'une tâche planifiée ne doit s'exécuter qu'une fois quel que soit le
nombre d'instances HTTP (§13.9 règle 2).

```
python -m arpendo_api.worker
```

Il ouvre les ressources partagées par le même `open_resources` que l'api, déroule sa table de
tâches, et s'arrête sur SIGTERM en libérant tout.

**Contrairement à l'api, il ne se lance pas sur un poste Windows** : son fichier de battement est
un chemin POSIX absolu (`/tmp/…`). C'est voulu — ce chemin est le seul qui reste inscriptible
en production, où `infra/compose.prod.yml` pose un système de fichiers en lecture seule et un
`tmpfs` sur `/tmp`.

**Un tour de tâche qui échoue ne fait pas tomber le worker** : le tour est perdu, l'erreur part sur
le journal de la stdlib — donc en JSON, comme le reste — en nommant la tâche fautive, et le suivant
repart. Plusieurs joueurs dépendent de ce processus — l'échec d'une purge sur un hoquet de la base
est un incident local, pas une raison de priver tout le monde des autres tâches.

**Le prix de cette règle, à connaître** : une tâche définitivement cassée boucle et journalise sans
fin, et le conteneur **reste `healthy`** — le battement est une entrée distincte de la table, il
continue de battre. Un healthcheck vert dit que le worker tourne, pas que ses tâches réussissent ;
c'est le journal qui le dit.

**Ajouter une tâche planifiée, c'est ajouter une entrée à `TASKS`** — un nom, un intervalle, une
coroutine qui reçoit les ressources :

```python
TASKS: Mapping[str, tuple[float, Task]] = {
    "battement": (HEARTBEAT_INTERVAL, _heartbeat),
    "sauvegardes": (WATCH_INTERVAL, watch_backups),
    "sessions": (PURGE_INTERVAL, purge_dead_sessions),
    "positions": (PURGE_INTERVAL, purge_old_batches),
    "neutralisation": (NEUTRALIZE_INTERVAL, neutralize_departed),
    "cloture": (CLOSE_INTERVAL, close_due_games),
    "fin_imminente": (ENDING_INTERVAL, announce_endings),
}
```

Une tâche reçoit les ressources ouvertes, **réglages compris** (`resources.settings`) : la purge des
sessions y lit leur durée d'inactivité.

Ni la boucle, ni l'ouverture des ressources, ni l'arrêt n'ont à changer. Chaque entrée tourne dans
sa **propre tâche asyncio**, réunies par un `TaskGroup` : une tâche lente n'en retarde aucune
autre, et si l'une venait à lever malgré la garde ci-dessus, les autres sont annulées plutôt que
laissées à tourner sur des ressources déjà fermées. L'attente entre deux tours porte sur
l'**événement d'arrêt** et non sur le temps — sans quoi un `docker compose stop` devrait patienter
jusqu'au prochain réveil, ce qui deviendra insupportable à la première tâche horaire.

Sept tâches aujourd'hui. Le **battement** repose toutes les 10 secondes la date de
`/tmp/arpendo-worker-battement` ; le fichier n'a pas de contenu — c'est sa date que lit la sonde
du conteneur. La **surveillance des sauvegardes** (`worker/backups.py`, ADR `backend-03`,
décision 2) tourne toutes les heures : elle lit `archive_mode` et `pg_stat_archiver`, puis la date
du marqueur que `pg-backup` pose après chaque sauvegarde réussie
(`/var/lib/arpendo-sauvegarde/marqueur`, monté en lecture seule — `infra/README.md`), et émet une
alerte Sentry par cause :

| Cause (empreinte) | Quand |
|---|---|
| `archivage-en-echec` | `last_failed_time` est postérieur à `last_archived_time`, ou un échec sans aucun archivage |
| `sauvegarde-trop-ancienne` | le marqueur a plus de 26 h, ou il manque — y compris au tout premier démarrage, avant la première sauvegarde |

Sur une base où `archive_mode` vaut `off` — le poste, la CI —, elle ne lit pas le marqueur et
n'émet rien. La décision est une fonction pure des relevés et de l'heure (`alerts`), éprouvée à
l'horloge injectée ; la lecture réelle de `pg_stat_archiver` tourne sur le PostgreSQL de la suite.
La **purge des sessions** (`domains/compte/purge.py`, ADR `backend-09`, décision 6) tourne toutes
les heures : elle supprime les sessions révoquées depuis plus de 90 jours, et celles expirées —
`last_refreshed_at` + `AUTH_REFRESH_IDLE_SECONDS` — depuis plus de 90 jours : l'ADR les garde 90
jours, le temps de mesurer le critère 4 de « MVP fini » aux sessions créées par compte.
La **purge des positions** (`domains/territoire/purge.py`, cadrage §12.3) tourne toutes les heures :
elle supprime les lots reçus depuis plus de 72 h. Les captures qu'ils ont faites restent.
La **neutralisation** (`domains/territoire/neutralisation.py`, cadrage §4.4 et §4.5) tourne toutes
les 5 secondes. Elle cherche son travail en base : les joueurs partis qui possèdent encore des
tuiles, par un départ ou par la suppression de leur compte, et les parties `active` sans joueur,
même après leur terme. Elle libère ces tuiles par lots de 500, une transaction par lot sous le
verrou de la partie, chacun écrit au journal en `tiles_neutralized` ; après le dernier, elle passe
la partie sans joueur à `abandoned`, écrit sa ligne de statistiques, dont la durée s'arrête au
dernier départ, et `game_ended`. Arrêtée, elle reprend où elle en était.
La **clôture** (`domains/territoire/cloture.py`, cadrage §4.5 ; ADR `backend-03`, « Le rejeu du
classement ») tourne toutes les 5 secondes. Elle cherche les parties `active` au terme atteint où un
joueur est présent ; sans joueur, une partie est à la neutralisation. Pour chacune, une transaction
sous le verrou de la partie :

- elle la passe à `ended_by_timer` ;
- elle rejoue le journal des captures — une tuile est à l'auteur de sa dernière capture, et à
  personne s'il est parti — et en écrit l'instantané de fin, `game_result` : une ligne par joueur
  présent, sans pseudo si son compte est supprimé ;
- elle écrit les statistiques (`domains/territoire/statistiques.py`) : une ligne anonyme pour la
  partie, une par joueur présent dont le compte existe ;
- elle écrit `game_ended`.

Relancée sur une partie close, elle ne change rien. Une clôture qui échoue est journalisée avec
l'identifiant de la partie, comme un tour de tâche en échec, et n'empêche pas les autres du même
tour. Si les tuiles de `tile` ne donnent pas le même décompte que le journal, celui-ci l'emporte, et
une alerte Sentry part après le commit : cause `classement-divergent`, avec le seul identifiant de
la partie.
L'**annonce de la fin** (`domains/flux/fin_imminente.py`, cadrage §11.3) tourne toutes les 5
secondes. À 60 puis à 10 minutes du terme d'une partie `active` où un joueur est présent, elle écrit
`game_ending`, une transaction par annonce sous le verrou de la partie, une seule fois par seuil.
Une partie n'annonce que les seuils plus courts qu'elle : 10 minutes seulement pour une partie de 30
minutes ou d'une heure. Une annonce en retard de plus d'une minute, après un arrêt du worker, ne
s'écrit pas : elle serait fausse. Celle qui échoue est journalisée avec l'identifiant de la partie,
n'empêche pas les autres du même tour, et se retente aux tours suivants de cette minute.
Les autres tâches du jeu (bilans du flux, envoi des push) arrivent avec leurs domaines.

**L'arrêt passe par `signal.signal`, jamais par `loop.add_signal_handler`** : le second lève
`NotImplementedError` sous Windows, où ce projet se développe. Le gestionnaire s'exécute hors du
contrôle de la boucle, donc il ne touche pas l'événement directement — `call_soon_threadsafe` est
le seul pont sûr.

## Migrations

Le schéma est versionné par Alembic, configuré dans le `[tool.alembic]` de `pyproject.toml` — pas
d'`alembic.ini` : l'URL vient de `Settings`, comme pour l'application. Les scripts vivent sous
`src/arpendo_api/db/migrations/`, donc entrent dans l'image par le `COPY src` du Dockerfile.

| Faire | Commande |
|---|---|
| Écrire une migration | `just migration "ce qu'elle change"` — autogénérée par comparaison des modèles au schéma réel |
| La relire | **obligatoire avant commit** : l'autogénération ne voit ni les renommages ni les données. Écrire la docstring, retirer les balises « auto generated ». |
| L'appliquer sur le poste | `just migrate` |
| L'appliquer dans un conteneur éphémère | `docker compose -f infra/docker-compose.yml --env-file .env run --rm api alembic upgrade head` — c'est ce que la CI de déploiement déclenchera (cadrage §13.9 règle 3) |

**`just migrate` dit ce qu'il fait** : `env.py` appelle `configure_logging()` comme les autres
points d'entrée, donc les messages « Running upgrade … » du logger d'Alembic sortent en JSON, sur la
même sortie et avec les mêmes clés que le reste. C'est la raison pour laquelle cet appel
existe — sans lui, la commande resterait muette et seul son code de retour parlerait. Pour l'état
courant sans rien appliquer : `cd api && uv run alembic current`.

**Jamais au démarrage** : rien dans `main.py` n'appelle Alembic. Une migration se joue une fois,
hors du cycle de vie des conteneurs.

**Chaque migration est prouvée réversible** : `tests/test_migrations.py` joue
`upgrade head → downgrade base → upgrade head` sur le PostgreSQL de l'environnement, dans la suite
ordinaire — en CI comme sur le poste —, puis vérifie, révision par révision, que descendre rend les
colonnes, les contraintes et les index d'avant la montée. La fixture `schema` de `conftest.py` monte
le schéma à `head` avant la suite : `just test` après `just up` ne demande aucune étape manuelle.
Elle est synchrone parce que `env.py` appelle `asyncio.run()`, qui refuse une boucle déjà en cours.
Le même module compare ensuite les modèles au schéma migré, comme le fait l'autogénération : un écart
de table, de colonne, de type, de nullabilité, d'index, d'unicité ou de clé étrangère le fait rougir.
Les `CHECK`, les défauts, la clause `WHERE` d'un index partiel et les colonnes d'une clé primaire lui
échappent : les tests de chaque table les éprouvent sur la base migrée.

**Ajouter un domaine, c'est ajouter son module de modèles aux imports de `env.py`** — et de
`tests/test_migrations.py`, qui compare les modèles au schéma : une table qu'aucun import n'a
enregistrée dans `Base.metadata` passe pour supprimée.

**La base du poste est à recréer une fois** depuis le premier lot du backend : la migration
initiale a été réécrite (`game_event` remplace l'ancienne table du journal), et la révision
`ada3c4690df8` que porte une base plus ancienne n'existe plus — `just migrate` s'y arrête sur
« Can't locate revision identified by 'ada3c4690df8' ». La base ne contient que des données
jetables. Depuis la racine, pile levée :

```
docker compose -f infra/docker-compose.yml --env-file .env exec postgres psql -U arpendo -d postgres -c "DROP DATABASE arpendo WITH (FORCE)" -c "CREATE DATABASE arpendo"
just migrate
```

Les bases de la suite de tests ne sont pas concernées : chacune naît vide, à chaque lancement.

## Structure

- `src/arpendo_api/main.py` — `create_app()`, la fabrique de l'hôte HTTP. Les routeurs des
  domaines s'y ajoutent sous `/v1` ; **deux** restent à la racine, parce que leurs lecteurs ne
  connaissent pas `/v1` : `/health`, qui s'adresse aux sondes, et `/version`, qui s'adresse à un
  client trop vieux pour parler à `/v1`.
- `src/arpendo_api/core/` — le transversal : `settings.py` (la seule lecture de
  l'environnement du paquet), `logs.py` (le rendu JSON, une fois pour tous les loggers),
  `request_id.py` (l'identifiant de requête et son en-tête), `health.py`,
  `rate_limit.py` (le limiteur et sa table de dimensions), `fixed_window.py` (le compteur à
  fenêtre fixe), `version.py` (le seuil de version du client : `/version` et l'en-tête `X-Client-Build`),
  `journal.py` (la table `game_event`, la séquence `journal_seq`, et l'écriture d'un événement avec
  son annonce), `sentry.py` (Sentry,
  l'assainissement, l'échantillonneur et les alertes), `redaction.py` (ce qu'est un jeton, ce
  qu'est une position, et leur masquage, pour les journaux et Sentry),
  `resources.py` (les ressources partagées et leur cycle de vie),
  `body_limit.py` (la borne des corps, par racine), `exit_signals.py` (prévenir du signal d'arrêt
  avant qu'uvicorn n'attende les réponses ouvertes), `errors.py` (la forme d'erreur
  `{"detail": {"code": …}}` et le 422 de FastAPI à cette forme), `mapbox.py` (le client de la
  Tokens API et le cache du jeton Mapbox temporaire), `map_token.py` (sa route, `GET
  /v1/map-token` — le seul module de `core/` qui importe un domaine : elle est authentifiée ;
  `tests/test_frontiere_core.py` le vérifie).
- `src/arpendo_api/db/` — la persistance : `engine.py` (le moteur), `base.py` (la base déclarative
  et les conventions de schéma — sa docstring en est la référence), `ids.py` (les identifiants
  UUIDv7, tirés côté Python), `session.py` (la session par requête et l'instantané), `migrations/`
  (Alembic).
- `src/arpendo_api/worker/` — le **second point d'entrée** : la boucle de tâches périodiques et
  son point d'entrée `python -m arpendo_api.worker` ; `backups.py`, la surveillance des
  sauvegardes.
- `src/arpendo_api/domains/` — un paquet par domaine métier. `compte/` (Compte & identité), ses
  routes montées sous `/v1` : module par module sous « Authentification ». `partie/` (Partie) :
  `models.py` les tables `game` et `player_game`, dont les règles sont des contraintes de la base
  — une couleur, une seule participation active par partie : un index unique partiel —, et celles
  que remplit la fin d'une partie, `game_result` (l'instantané de fin), `game_statistics` et
  `player_statistics` ; `invitation.py` le code de partie — le tirer, normaliser une saisie —,
  `durees.py` les huit durées et leur verrou de vol — les tables `code-partie.json` et
  `durees-partie.json` de `contrats/` les épinglent —, `participation.py` les gestes : lire sa
  partie active, lire les couleurs prises d'un code, créer, rejoindre, quitter, lire sa
  participation présente —, `resultat.py` le résultat d'une partie finie, à voir, lu, puis marqué vu
  —, `routes.py` ses routes, montées sous `/v1` (voir « Partie »). Une partie dont `ends_at` est
  atteint n'est plus active, même au statut `active`. Créer, rejoindre et quitter verrouillent le
  compte, puis la partie, toujours dans cet ordre.
  `territoire/` (Territoire) : `grid.py` la grille H3 — tuile d'une position, cellules parentes,
  distance —, seul module à importer `h3` ; `rules.py` les règles de capture, sans base ni horloge :
  dater une position à l'heure du serveur, rejouer un lot — `contrats/regles-de-capture.json`
  l'épingle —, compter les points ; `models.py` les tables `tile`, `capture_event`, `steal_lock` et
  `position_batch` ; `positions.py` l'application d'un lot sous le verrou de sa partie ; `routes.py`
  sa route, montée sous `/v1` (voir « Territoire ») ; `purge.py` la purge des lots ;
  `neutralisation.py` la libération des tuiles d'un joueur parti et la clôture d'une partie sans
  joueur ; `cloture.py` celle d'une partie à son terme et son instantané de fin ; `statistiques.py`
  les statistiques que les deux écrivent (voir « Le worker »).
  `flux/` (Flux & notifications) : `activite.py` les nouvelles d'une partie, tirées du journal ;
  `lecture.py` l'état d'une partie et ses changements depuis un curseur ; `diffusion.py` les flux
  ouverts, leurs réveils et l'écoute de PostgreSQL ; `fin_imminente.py` l'annonce de la fin d'une
  partie (voir « Le worker ») ; `routes.py` les routes de l'état, de l'activité et du flux, montées
  sous `/v1` (voir « État et flux »).

**Les réglages sensibles sont des `Secret`** — aujourd'hui l'URL de base, qui porte le mot de
passe de PostgreSQL, la clé des jetons d'accès et le secret Mapbox d'émission. Les afficher, les
journaliser ou les sérialiser rend `SecretStr('**********')` et rien d'autre ; la valeur ne sort
que par un `.get_secret_value()` explicite, là où elle se consomme. Un futur secret — jeton FCM —
se déclare avec le même alias. Un réglage requis qui n'est **pas** un secret — le client Web de
Google, le compte Mapbox — se déclare `Text` : non blanc, et lisible en clair.

**Le DSN Sentry est la seule exception, et elle est instructive** : il se déclare `OptionalSecret`,
pas `Secret`. `Secret` refuse le blanc, parce que partout ailleurs une variable posée mais vide est
une configuration trouée qu'il vaut mieux découvrir au démarrage. Pour le DSN, « vide » est au
contraire une **décision de l'exploitant** — Sentry désactivé — et le poste comme la CI tournent
ainsi. `OptionalSecret` ramène donc le blanc à `None` par un validateur `before`, sans jamais
rejeter. Sans lui, `SENTRY_DSN=` donnerait `SecretStr('')` : une valeur présente et fausse, et une
branche « désactivé » qui ne se déclencherait jamais.

**Chaque point d'entrée du paquet lit sa configuration par `load_settings()`**, jamais par
`Settings()` — l'api, le worker, l'environnement des migrations et la révocation des sessions. La
différence n'est visible que le jour où la configuration est fausse : `Settings()` lève une `ValidationError` qui recopie
l'entrée **brute** dans l'`input_value` de chacune de ses erreurs, avant l'emballage `SecretStr`.
Son *message* n'en porte plus rien — `hide_input_in_errors` du `model_config` l'en retire, donc la
trace du démarrage refusé ne la montre pas — mais `errors()` et `json(include_input=True)` la
portent toujours, et rien n'empêche un appelant futur de les lire. `load_settings()` traduit
l'erreur en
`ConfigurationError` qui nomme le champ et la nature du défaut, jamais la valeur — et coupe le
chaînage (`from None`), sans quoi la trace d'origine s'imprimerait juste au-dessus. C'est le seul
chemin du démarrage qu'aucun assainissement d'événement ne couvre : Sentry lit son propre DSN dans
ces réglages, il n'existe donc pas encore. Un test balaie `src/` et échoue sur tout `Settings()`
qui reparaîtrait hors de `settings.py`.

**Les ressources partagées — moteur et fabrique de sessions — sont ouvertes par
`core/resources.py`**, et par personne d'autre. `open_resources(settings)` les empile sur un
`AsyncExitStack` dès leur naissance, donc chacune est libérée même si la suivante échoue à naître
ou si une fermeture lève. **Ajouter une ressource, c'est deux lignes là-bas** — la créer, l'empiler
— au bon rang : l'ordre de création est celui des dépendances, l'ordre de libération s'en déduit.

Le module ignore FastAPI, et c'est ce qui compte : les **deux points d'entrée du paquet** (§13.0)
l'appelleront, l'hôte HTTP depuis son cycle de vie et le worker, quand il naîtra, depuis sa boucle.
Le cycle de vie HTTP ne fait que consommer le résultat et le ranger dans `app.state`, dont la durée
de vie est exactement celle de l'application — deux applications de test n'y partagent jamais une
ressource. C'est là que les sondes de `/health` et la session par requête vont les chercher.

**Ajouter une dépendance à `/health`, c'est ajouter une entrée à `PROBES`** — la table de module
qui associe un nom de réponse à un aller-retour vers la dépendance. La route ne nomme aucune
dépendance : elle parcourt la table. Ni le verdict, ni le code de statut, ni le format de réponse
ne bougent, et un test le vérifie en ajoutant une sonde de son cru.
