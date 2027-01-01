#!/bin/sh
# L'amorçage d'une VM neuve (#47 ; cadrage §13.10, « Durcissement de l'hôte » et « Secrets ») : le
# porteur le lance une fois, en root, sur une VM Hetzner Ubuntu 24.04 fraîchement reconstruite. Il
# prépare l'hôte ; la pile naît au premier déploiement, et la base si son volume est vide, par le
# workflow `deploy` et `arpendo-deployer`, le même chemin que tout redéploiement.
#
#   amorcage.sh <utilisateur d'administration> <fichier de la clé publique de déploiement>
#
# - Toutes les préconditions se vérifient avant le moindre changement : sortie 2 sur un appel mal
#   formé (nom hors de `^[a-z][a-z0-9-]{0,31}$`, ou `root`, ou `deploiement`), 1 sur une
#   précondition — root ; Ubuntu 24.04 ; `/bin/sh` est `dash` (le piège `HUP INT TERM` du
#   déployeur n'est éprouvé que sous `dash`) ; une seule ligne `ssh-ed25519` dans le fichier de la
#   clé ; `/root/.ssh/authorized_keys` non vide, que l'administrateur hérite ;
#   `/opt/arpendo/.env` en root 600, et la clé de la Storage Box au chemin absolu que nomme sa
#   ligne `SSH_PRIVATE_KEY_HOST_PATH=`, lue comme une ligne, jamais en sourçant le `.env`.
# - Puis : paquets à jour, `git`, `unattended-upgrades` activé ; les journaux, dans le journal du
#   système, effacés avant 30 jours ; Docker Engine par le dépôt officiel ; l'administrateur, dans
#   `sudo`, sans mot de passe ; le compte `deploiement`, dont la clé ne peut que lancer
#   `arpendo-deployer` par `sudo` ; le clone du dépôt sous `/opt/arpendo` et le déployeur qu'il
#   porte ; la clé de la Storage Box lisible par l'uid 999 ; et SSH, en dernier, par clé seule et
#   sans root — quand l'administrateur peut déjà se connecter.
# - Rejouable : une reconstruction ratée se relance telle quelle. Les comptes et le clone
#   existants sont gardés ; tout le reste est réécrit à l'identique, et Docker redémarre.
#
# `api/tests/test_amorcage.py` le joue avec de faux binaires sur le `PATH`.
set -eu

COMPTE_DEPLOIEMENT=deploiement
DEPLOYEUR=/usr/local/sbin/arpendo-deployer
DEPOT_DISTANT=https://github.com/plecart/arpendo.git
DOCKER_APT=https://download.docker.com/linux/ubuntu
DOCKER_ASC=/etc/apt/keyrings/docker.asc

# Préfixe de tous les chemins système, pour les tests seulement : vide en production.
PREFIXE=${AMORCAGE_PREFIXE:-}
RACINE=$PREFIXE/opt/arpendo
SECRETS=$RACINE/.env
CLES_ROOT=$PREFIXE/root/.ssh/authorized_keys
OS_RELEASE=$PREFIXE/etc/os-release
SUDOERS=$PREFIXE/etc/sudoers.d
JOURNALD=$PREFIXE/etc/systemd/journald.conf.d
DOCKER=$PREFIXE/etc/docker
DURCISSEMENT_SSH=$PREFIXE/etc/ssh/sshd_config.d/00-arpendo.conf

dire() {
    echo "amorcage : $*"
}

echouer() {
    dire "$*" >&2
    exit 1
}

usage() {
    dire "usage : amorcage.sh <utilisateur d'administration> <clé publique de déploiement>" >&2
    exit 2
}

# Vrai si `$1` est un nom `^[a-z][a-z0-9-]{0,31}$` que le script peut créer : ni `root` ni le
# compte de déploiement. Sans `grep`, qui lirait le nom ligne par ligne.
nom_valide() {
    case $1 in
        root | "$COMPTE_DEPLOIEMENT" | *[!a-z0-9-]* | [!a-z]*) return 1 ;;
    esac
    [ -n "$1" ] && [ ${#1} -le 32 ]
}

# Vrai si `$1 $2` est une clé ed25519 : le type, puis 68 caractères base64 dont l'en-tête encode
# `ssh-ed25519` (le corps que rend `ssh-keygen -t ed25519`).
cle_ed25519() {
    [ "$1" = ssh-ed25519 ] && [ ${#2} -eq 68 ] || return 1
    case $2 in
        *[!A-Za-z0-9+/]*) return 1 ;;
        AAAAC3NzaC1lZDI1NTE5AAAAI*) return 0 ;;
    esac
    return 1
}

[ $# -eq 2 ] && nom_valide "$1" || usage
ADMIN=$1
PUBLIQUE=$2

[ "$(id -u)" = 0 ] || echouer "à lancer en root"
# `os-release` se lit en le sourçant, dans un sous-shell, comme le fait la doc d'installation de
# Docker.
[ "$(. "$OS_RELEASE" && echo "${ID-} ${VERSION_ID-}")" = "ubuntu 24.04" ] ||
    echouer "Ubuntu 24.04 attendu, lu dans $OS_RELEASE"
case $(readlink -f "$PREFIXE/bin/sh") in
    */dash) ;;
    *) echouer "/bin/sh doit être dash : le déployeur n'est éprouvé que sous dash" ;;
esac

[ -f "$PUBLIQUE" ] || echouer "$PUBLIQUE manque : la clé publique de déploiement"
# `grep -c ''` compte aussi une dernière ligne sans saut de ligne final.
[ "$(grep -c '' "$PUBLIQUE")" = 1 ] || echouer "$PUBLIQUE doit tenir en une ligne"
read -r TYPE_CLE CLE _ <"$PUBLIQUE" || true
cle_ed25519 "$TYPE_CLE" "$CLE" || echouer "$PUBLIQUE : une clé ssh-ed25519 seule attendue"

[ -s "$CLES_ROOT" ] ||
    echouer "$CLES_ROOT manque ou est vide : l'administrateur n'aurait aucune clé"

[ -f "$SECRETS" ] || echouer "$SECRETS manque : les secrets du serveur, à poser avant l'amorçage"
[ "$(stat -c %U:%a "$SECRETS")" = root:600 ] || echouer "$SECRETS doit appartenir à root, en 600"
[ "$(grep -c '^SSH_PRIVATE_KEY_HOST_PATH=' "$SECRETS")" = 1 ] ||
    echouer "$SECRETS doit porter une et une seule ligne SSH_PRIVATE_KEY_HOST_PATH="
CLE_WALG=$(sed -n 's/^SSH_PRIVATE_KEY_HOST_PATH=//p' "$SECRETS")
case $CLE_WALG in
    /*) ;;
    *) echouer "SSH_PRIVATE_KEY_HOST_PATH doit nommer un chemin absolu, sans guillemets" ;;
esac
[ -f "$PREFIXE$CLE_WALG" ] || echouer "la clé de la Storage Box manque : $PREFIXE$CLE_WALG"

# Un `umask` restrictif du porteur rendrait le clone illisible à `caddy`, qui en monte le Caddyfile.
umask 022
export DEBIAN_FRONTEND=noninteractive

# Écrit l'entrée standard dans le `~/.ssh/authorized_keys` du compte `$1`, en 700 et 600 à son nom.
poser_cles() {
    ssh=$PREFIXE/home/$1/.ssh
    mkdir -p "$ssh"
    cat >"$ssh/authorized_keys"
    chown "$1:$1" "$ssh" "$ssh/authorized_keys"
    chmod 700 "$ssh"
    chmod 600 "$ssh/authorized_keys"
}

# Met en place `/etc/sudoers.d/$1`, la ligne `$2`, en 0440 et validé par `visudo` avant : un
# sudoers cassé bloquerait `sudo` entier. Le candidat porte un point : `@includedir` l'ignore
# (`man sudoers`, sudo 1.9.15p5 : « skipping file names that end in ~ or contain a . »).
poser_sudoers() {
    candidat=$SUDOERS/.$1
    printf '%s\n' "$2" >"$candidat"
    chmod 0440 "$candidat"
    visudo -cf "$candidat" || {
        rm -f "$candidat"
        echouer "visudo refuse $SUDOERS/$1 : rien n'est mis en place"
    }
    mv "$candidat" "$SUDOERS/$1"
}

# Crée le compte `$1` avec le shell `$2`, s'il n'existe pas.
creer_compte() {
    id "$1" >/dev/null 2>&1 || useradd --create-home --shell "$2" "$1"
}

dire "paquets"
# Un fichier de configuration que l'image a modifié se tranche sans question : l'action par défaut,
# sinon le fichier en place (`man dpkg`, `--force-confdef` et `--force-confold`).
apt-get update
apt-get -y -o Dpkg::Options::=--force-confdef -o Dpkg::Options::=--force-confold upgrade
apt-get -y install ca-certificates curl git unattended-upgrades

# Les journaux (ADR `backend-14`, « Décision ») : un fichier par jour, effacé entier à la rotation
# qui suit les 28 jours de sa plus vieille ligne — 29 au plus, pour 30 promis (cadrage §12.2).
# `zz-` : le dernier fichier par ordre de nom l'emporte (`man journald.conf`, systemd 255), et le
# `syslog.conf` d'Ubuntu renvoie tout à `rsyslog`, qui en garderait une copie.
dire "journaux"
mkdir -p "$JOURNALD" "$DOCKER"
printf '%s\n' \
    '[Journal]' \
    'Storage=persistent' \
    'MaxFileSec=1day' \
    'MaxRetentionSec=28day' \
    'ForwardToSyslog=no' >"$JOURNALD/zz-arpendo.conf"
systemctl restart systemd-journald
# Un réglage de l'hôte et non du compose : il couvre tous les conteneurs, migrations éphémères
# comprises. Posé avant Docker, qui démarre dès son installation.
printf '%s\n' '{"log-driver": "journald"}' >"$DOCKER/daemon.json"

# https://docs.docker.com/engine/install/ubuntu/, « Install using the apt repository », à la lettre
# (relu le 22 décembre 2026) ; `Suites` est le nom de code de la 24.04 vérifiée plus haut.
dire "Docker"
install -m 0755 -d "$PREFIXE/etc/apt/keyrings"
curl -fsSL "$DOCKER_APT/gpg" -o "$PREFIXE$DOCKER_ASC"
chmod a+r "$PREFIXE$DOCKER_ASC"
ARCHITECTURE=$(dpkg --print-architecture)
printf '%s\n' \
    "Types: deb" \
    "URIs: $DOCKER_APT" \
    "Suites: noble" \
    "Components: stable" \
    "Architectures: $ARCHITECTURE" \
    "Signed-By: $DOCKER_ASC" >"$PREFIXE/etc/apt/sources.list.d/docker.sources"
apt-get update
apt-get -y install docker-ce docker-ce-cli containerd.io docker-buildx-plugin docker-compose-plugin
systemctl enable docker
# Un rejeu trouve Docker déjà démarré : seul un redémarrage lui fait relire `daemon.json`.
systemctl restart docker

# Doc d'Ubuntu Server, « Automatic updates » (lue le 22 décembre 2026).
printf '%s\n' \
    'APT::Periodic::Update-Package-Lists "1";' \
    'APT::Periodic::Unattended-Upgrade "1";' >"$PREFIXE/etc/apt/apt.conf.d/20auto-upgrades"

# Un choix : `sudo` sans mot de passe, comme l'utilisateur par défaut des images cloud d'Ubuntu.
# Le compte naît verrouillé, sans mot de passe (`man useradd`, `-p`) : sa clé est sa seule porte.
dire "administrateur $ADMIN"
creer_compte "$ADMIN" /bin/bash
usermod -aG sudo "$ADMIN"
poser_cles "$ADMIN" <"$CLES_ROOT"
poser_sudoers arpendo-admin "$ADMIN ALL=(ALL) NOPASSWD:ALL"

# La clé de déploiement ne lance que le déployeur, par `sudo`, avec la commande du client pour
# seul argument (`man sshd`, « AUTHORIZED_KEYS FILE FORMAT » : `restrict` coupe redirections,
# agent, X11 et PTY ; `SSH_ORIGINAL_COMMAND` porte la commande du client). Le compte n'entre dans
# aucun groupe, `docker` compris : il ne touche au démon qu'à travers le déployeur.
dire "compte $COMPTE_DEPLOIEMENT"
creer_compte "$COMPTE_DEPLOIEMENT" /bin/sh
# `$SSH_ORIGINAL_COMMAND` s'écrit tel quel : le shell du compte le développe à chaque connexion.
COMMANDE_FORCEE="sudo -n $DEPLOYEUR "'\"$SSH_ORIGINAL_COMMAND\"'
printf 'restrict,command="%s" %s %s\n' "$COMMANDE_FORCEE" "$TYPE_CLE" "$CLE" |
    poser_cles "$COMPTE_DEPLOIEMENT"
poser_sudoers arpendo-deployer "$COMPTE_DEPLOIEMENT ALL=(root) NOPASSWD: $DEPLOYEUR"

dire "dépôt et déployeur"
[ -d "$RACINE/depot" ] || git clone "$DEPOT_DISTANT" "$RACINE/depot"
install -m 755 "$RACINE/depot/infra/deployer.sh" "$PREFIXE$DEPLOYEUR"
# `postgres` et `pg-backup` tournent sous l'uid 999 et montent la clé en lecture seule.
chown 999:999 "$PREFIXE$CLE_WALG"
chmod 0400 "$PREFIXE$CLE_WALG"

# sshd garde la première valeur lue (`man sshd_config`), et lit les fichiers inclus en ordre
# lexical : le préfixe `00` passe devant ceux qu'une image y dépose.
dire "SSH par clé seule, root interdit"
printf '%s\n' \
    'PasswordAuthentication no' \
    'KbdInteractiveAuthentication no' \
    'PermitRootLogin no' >"$DURCISSEMENT_SSH"
sshd -t || {
    rm -f "$DURCISSEMENT_SSH"
    echouer "sshd -t refuse la configuration : $DURCISSEMENT_SSH retiré, SSH inchangé"
}
# Sans effet si le service ne tourne pas (`man systemctl`, systemd 255 d'Ubuntu 24.04) : un sshd
# démarré ensuite lit la nouvelle configuration.
systemctl try-reload-or-restart ssh

dire "hôte prêt. La suite :"
echo "  1. dans un second terminal : ssh $ADMIN@<hôte>, puis sudo true — root ne se connecte plus ;"
echo "  2. si /var/run/reboot-required existe : sudo reboot ;"
echo "  3. si des archives existent, restaurer la base avant tout déploiement (infra/README.md,"
echo "     « Reconstruire la VM ») : une base neuve les écraserait ;"
echo "  4. retirer du Cloud Firewall la règle qui ouvre le 22 ;"
echo "  5. poser le tag vX.Y.Z, ou relancer le workflow deploy sur le dernier tag : la pile naît au"
echo "     premier déploiement, et la base si son volume est vide."
