#!/bin/sh
# Le déploiement côté serveur (#47 ; ADR `backend-04`, « Décision », 2) : l'amorçage l'installe à
# `/usr/local/sbin/arpendo-deployer`, le workflow `deploy` le lance par SSH. La clé de déploiement
# ne peut rien faire d'autre : la commande forcée de sa ligne `authorized_keys` (`COMMANDE_FORCEE`
# d'`amorcage.sh`) le lance par `sudo`, la commande du client pour seul argument. Le script tourne
# donc en root, avec UN argument que le client choisit : une frontière de confiance.
#
#   arpendo-deployer vX.Y.Z
#
# - L'argument est un tag `^v[0-9]+\.[0-9]+\.[0-9]+$`, sur la chaîne entière, vérifié avant tout
#   effet de bord ; sinon sortie 2. Il n'est jamais évalué ni passé à un shell.
# - `$RACINE/.env` porte les secrets, `root 600`, écrit par le porteur : absent ou autrement
#   protégé, sortie 1 avant `git`.
# - `$RACINE/depot`, un clone du dépôt public, est extrait sur le tag en tête détachée.
# - `$RACINE/deploiement.env`, non secret, écrit ici, désigne les deux images du tag et
#   `ARPENDO_VERSION`. Compose le lit après le `.env` : à clé égale, il l'emporte.
# - `$RACINE/migration.env`, non secret, écrit ici après chaque migration réussie, porte le plus
#   haut tag migré, `ARPENDO_MIGRE` — le schéma de la base, que le dernier tag déployé ne dit plus
#   après un retour arrière. Absent, c'est le premier déploiement ; présent, il est lu ligne à
#   ligne, jamais sourcé : une ligne `ARPENDO_MIGRE=` absente, en double ou autre chose qu'un tag,
#   sortie 1 avant `git`.
# - Avec un candidat de `deploiement.env` : pull, un refus si une base neuve naîtrait sur l'archive
#   d'une autre, la base démarrée si elle manque, puis la migration éphémère — sans recréer aucun
#   conteneur existant —, et le tag devient le plus haut tag migré. Un tag plus ancien que le plus haut tag migré, nombre par nombre, est un retour
#   arrière : ni base ni migration, sans migration descendante (ADR `backend-04`, « Décision »,
#   3). Jusque-là, un échec ou une interruption remet le clone sur son commit, supprime les
#   candidats et laisse `deploiement.env` et `migration.env` intacts, sans `up` de la pile. Sinon
#   le candidat remplace `deploiement.env`.
# - Alors, si le `Caddyfile` que voit le conteneur de `caddy` n'est pas celui du tag, ou ne se lit
#   pas, `caddy` seul est recréé, sans attendre sa santé : monté en fichier seul, le fichier que
#   `git checkout` remplace reste l'ancien dans le conteneur, et `up` n'y voit aucun changement.
#   Avant `up`, et non après : un `caddy` que son `Caddyfile` rend malsain ferait échouer `up`, et
#   le tag précédent ne le rattraperait pas. Recréé, et non retiré : il sert même si `up` échoue sur
#   un autre service. Une recréation en échec sort en 1, sans `up`.
# - Puis `up` recrée ce qui manque ou a changé et attend la santé des services. Un `up` en échec
#   sort en 1 ; le rattraper, c'est redéployer le tag précédent — un retour arrière.
# - Après un `up` réussi, et jamais après un échec, le script se réinstalle depuis le clone du
#   tag, pour le déploiement suivant — le processus en cours garde le texte qu'il a lu : `install`
#   pose un nouveau fichier, et le descripteur ouvert lit toujours l'ancien (mesuré le 22 décembre
#   2026, GNU coreutils 9.4, WSL Ubuntu : l'inode change). Même confiance que le compose et le
#   `Caddyfile` du tag, déjà exécutés en root. Un tag dont la pile ne démarre pas ne remplace donc
#   pas le déployeur.
# - En dernier, les images de plus de 14 jours qu'aucun conteneur n'emploie sont retirées : chaque tag
#   en tire deux, sur un disque de 20 Go. Un retour arrière retélécharge celles qui manquent.
#   Un échec se dit, et le déploiement reste réussi.
#
# `api/tests/test_deployer.py` le joue avec de faux `git`, `docker`, `stat` et `install`.
set -eu

REGISTRE=ghcr.io/plecart

# Le plus long chemin vers la santé de tous les services, au pire de leurs sondes : `postgres`,
# 80 s (`start_period` 30 s, puis 10 essais à 5 s), puis `pg-backup`, qui l'attend, 100 s
# (`start_period` 10 s, puis 3 essais à 30 s) — `infra/compose.prod.yml`. 300 s, pour chaque
# attente, laissent de la marge sans faire attendre indéfiniment un déploiement cassé.
DELAI_DE_SANTE=300

# Surchargée par les tests seulement : `sudo` remet l'environnement à zéro (`env_reset`, actif par
# défaut — `man sudoers`, sudo 1.9.15p5 d'Ubuntu 24.04), la surcharge est sans effet en production.
RACINE=${ARPENDO_RACINE:-/opt/arpendo}
DEPOT=$RACINE/depot
SECRETS=$RACINE/.env
DEPLOIEMENT=$RACINE/deploiement.env
CANDIDAT=$DEPLOIEMENT.candidat
MIGRE=$RACINE/migration.env
MIGRE_CANDIDAT=$MIGRE.candidat
# Là où l'amorçage pose le déployeur, et où la ligne `authorized_keys` le lance.
DEPLOYEUR=/usr/local/sbin/arpendo-deployer
# 14 jours, qu'une durée de Docker compte en heures.
AGE_DES_IMAGES=336h
RATTRAPAGE="redéployer le tag précédent, sans migration descendante"

dire() {
    echo "arpendo-deployer : $*"
}

echouer() {
    dire "$*" >&2
    exit 1
}

# Vrai si `$1` est `v` suivi de trois nombres non vides séparés par des points, et rien d'autre —
# ni espace ni saut de ligne : un `grep` lirait l'argument ligne par ligne.
tag_valide() {
    nombres=${1#v}
    [ "$nombres" != "$1" ] || return 1
    case $nombres in
        *[!0-9.]* | .* | *. | *..* | *.*.*.*) return 1 ;;
        *.*.*) return 0 ;;
    esac
    return 1
}

# Vrai si le tag `$1` est plus ancien que le tag `$2`, nombre par nombre et non caractère par
# caractère : `v1.9.0` précède `v1.10.0`. Les deux ont passé `tag_valide` : trois nombres chacun,
# que le point ajouté en queue permet de détacher tous de la même façon.
plus_ancien() {
    set -- "${1#v}." "${2#v}."
    while [ -n "$1" ]; do
        [ "${1%%.*}" -eq "${2%%.*}" ] || {
            [ "${1%%.*}" -lt "${2%%.*}" ]
            return
        }
        set -- "${1#*.}" "${2#*.}"
    done
    return 1
}

if [ $# -ne 1 ] || ! tag_valide "$1"; then
    dire "usage : arpendo-deployer vX.Y.Z" >&2
    exit 2
fi
TAG=$1

[ -f "$SECRETS" ] ||
    echouer "$SECRETS manque : les secrets du serveur, à poser avant tout déploiement"
[ "$(stat -c %U:%a "$SECRETS")" = root:600 ] || echouer "$SECRETS doit appartenir à root, en 600"

# Le plus haut tag migré, que ce script a écrit : aucun au premier déploiement. Lu ligne à ligne,
# jamais sourcé — `sed` rend la valeur, `grep -c` compte les lignes, qu'une ligne vide en double
# laisserait sinon passer.
PLUS_HAUT_MIGRE=
if [ -e "$MIGRE" ]; then
    PLUS_HAUT_MIGRE=$(sed -n 's/^ARPENDO_MIGRE=//p' "$MIGRE")
    [ "$(grep -c '^ARPENDO_MIGRE=' "$MIGRE")" = 1 ] && tag_valide "$PLUS_HAUT_MIGRE" ||
        echouer "$MIGRE ne porte pas une ligne ARPENDO_MIGRE=vX.Y.Z et une seule : à vérifier"
fi

RETENU=$(git -C "$DEPOT" rev-parse HEAD)

# Jusqu'à la migration comprise, toute sortie remet le clone et `deploiement.env` en l'état. Le
# piège des signaux convertit une interruption (HUP, INT, TERM) en sortie : `dash`, le `sh`
# d'Ubuntu, n'exécute pas le piège `EXIT` à la mort par un signal, `bash` si (mesuré le
# 22 décembre 2026, WSL Ubuntu).
annuler() {
    rm -f "$CANDIDAT" "$MIGRE_CANDIDAT"
    git -C "$DEPOT" checkout --quiet --detach "$RETENU" || true
    dire "$TAG non déployé : clone remis sur $RETENU, up non lancé" >&2
}
trap annuler EXIT
trap 'exit 1' HUP INT TERM

compose() {
    environnement=$1
    shift
    docker compose -f "$DEPOT/infra/compose.prod.yml" \
        --env-file "$SECRETS" --env-file "$environnement" "$@"
}

dire "$TAG : extraction du tag"
git -C "$DEPOT" fetch --force --tags origin
git -C "$DEPOT" rev-parse --verify --quiet "refs/tags/$TAG^{commit}" >/dev/null ||
    echouer "le tag $TAG n'existe pas dans le dépôt"
git -C "$DEPOT" checkout --quiet --detach "refs/tags/$TAG"
printf '%s\n' \
    "ARPENDO_IMAGE=$REGISTRE/arpendo-api:$TAG" \
    "POSTGRES_IMAGE=$REGISTRE/arpendo-postgres:$TAG" \
    "ARPENDO_VERSION=$TAG" >"$CANDIDAT"

dire "$TAG : téléchargement des images"
compose "$CANDIDAT" pull
# Une base neuve repart à la timeline 1 : archivant dans le répertoire d'une autre, elle y écraserait
# sans erreur les sauvegardes de même nom (joué le 31 décembre 2026, WAL-G v3.0.10). Sans base en
# place, l'archive ne doit donc porter aucune sauvegarde ; illisible, elle vaut un refus. L'image `postgres` lit
# les deux : le volume de données et la Storage Box.
compose "$CANDIDAT" run --rm --no-deps --entrypoint sh postgres -ec \
    '[ -s "$PGDATA/PG_VERSION" ] || { echo "aucune base en place, archive :" >&2; archives=$(wal-g backup-list); case $archives in *base_*) echo "$archives" >&2; exit 1 ;; esac; }' ||
    echouer "la garde des archives a refusé ou échoué, son message est ci-dessus. Sans base en place, avec des sauvegardes : restaurer d'abord (infra/README.md, « Restaurer la base » et « Reconstruire la VM ») — ou un répertoire neuf à WALG_SSH_PREFIX s'il n'y a rien à garder"
# La migration ne redémarre rien : `--no-recreate` ne démarre la base que si son conteneur
# n'existe pas (premier déploiement) et laisse tel quel celui qui tourne, même si `POSTGRES_IMAGE`
# a changé ; `--no-deps` empêche `run` de démarrer — donc de recréer — les dépendances de l'`api`.
# `--wait` implique `--detach` (`docker compose up --help` et `run --help`, Compose v5.0.2).
# Un tag plus ancien que le plus haut tag migré est un retour arrière : ses scripts ne connaissent
# pas la révision de la base, et `upgrade head` sortirait en erreur (mesuré le 22 décembre 2026,
# Alembic 1.20.1 : « Can't locate revision »). Il tourne sur le schéma en place, sans migration
# descendante (ADR `backend-04`, « Décision », 3). Sinon le tag est au moins le plus haut migré :
# migré, il le devient — écrit aussitôt, pour qu'un `up` en échec ne le perde pas.
if [ -n "$PLUS_HAUT_MIGRE" ] && plus_ancien "$TAG" "$PLUS_HAUT_MIGRE"; then
    dire "$TAG : plus ancien que $PLUS_HAUT_MIGRE, déjà migré — retour arrière, sans migration"
else
    dire "$TAG : migration"
    compose "$CANDIDAT" up --wait --wait-timeout "$DELAI_DE_SANTE" --no-recreate postgres
    compose "$CANDIDAT" run --rm --no-deps api alembic upgrade head
    printf 'ARPENDO_MIGRE=%s\n' "$TAG" >"$MIGRE_CANDIDAT"
    mv "$MIGRE_CANDIDAT" "$MIGRE"
fi

trap - EXIT HUP INT TERM
mv "$CANDIDAT" "$DEPLOIEMENT"
# Comparé à ce que voit le conteneur, et non au commit précédent : un essai interrompu après
# l'extraction se rattrape au suivant. Le point ajouté garde les sauts de ligne de fin, que `$(…)`
# retire ; `&&`, et non un tube, rend l'échec d'`exec` — attendu quand `caddy` manque (premier
# déploiement) ou redémarre en boucle, d'où son erreur tue. `--detach` : le `up` général attend la
# santé de `caddy` avec les autres.
if ! CADDYFILE_VU=$(compose "$DEPLOIEMENT" exec -T caddy cat /etc/caddy/Caddyfile 2>/dev/null &&
    echo .) || [ "$CADDYFILE_VU" != "$(cat "$DEPOT/infra/Caddyfile" && echo .)" ]; then
    dire "$TAG : aucun caddy en marche avec le Caddyfile du tag, il est créé ou recréé"
    compose "$DEPLOIEMENT" up --detach --no-deps --force-recreate caddy ||
        echouer "$TAG : caddy ne se recrée pas, redémarrage non lancé — $RATTRAPAGE"
fi
dire "$TAG : redémarrage"
compose "$DEPLOIEMENT" up --wait --wait-timeout "$DELAI_DE_SANTE" ||
    echouer "$TAG : redémarrage en échec — $RATTRAPAGE"
install -m 755 "$DEPOT/infra/deployer.sh" "$DEPLOYEUR" ||
    echouer "$TAG déployé, mais la réinstallation de $DEPLOYEUR a échoué : à vérifier"
# `until` compare la date d'arrivée de l'image sur la machine, pas celle de sa construction (source de
# Docker 29.10.2, magasin containerd) ; l'image d'un conteneur, même arrêté, est gardée.
docker image prune --all --force --filter "until=$AGE_DES_IMAGES" ||
    dire "$TAG : les vieilles images n'ont pas pu être retirées, le disque est à surveiller" >&2
dire "$TAG déployé"
