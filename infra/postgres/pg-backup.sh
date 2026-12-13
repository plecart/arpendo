#!/bin/sh
# La boucle du service `pg-backup` (ADR `backend-03`, décision 2) : une sauvegarde de base par
# jour, le marqueur que lit le `worker`, et la rétention de l'ADR, `delete retain FULL 7`. WAL-G se
# règle par l'environnement du service (`infra/compose.prod.yml`) ; `PGDATA` vient de l'image,
# `BACKUP_MARKER` du compose. `api/tests/test_compose_prod.py` déroule un tour de cette boucle
# avec un faux `wal-g` et une horloge arrêtée.
set -u
: "${PGDATA:?}" "${BACKUP_MARKER:?}"

JOUR=86400

# `docker compose stop` envoie SIGTERM au processus 1, qui n'a aucun gestionnaire par défaut :
# sans ce piège, Docker attendrait son délai puis tuerait.
trap 'exit 0' TERM INT

# Attend `$1` secondes en arrière-plan, pour que le signal l'interrompe aussitôt — un `sleep` au
# premier plan le différerait jusqu'à son terme.
attendre() {
    sleep "$1" &
    wait $!
}

# Vrai si `$1` est un entier positif écrit en chiffres, et rien d'autre.
entier() {
    case "$1" in '' | *[!0-9]*) return 1 ;; esac
}

# Ce qui reste du jour ouvert par la dernière sauvegarde réussie, en secondes, dans [0, 24 h].
# 0 — sauvegarder tout de suite — si le marqueur manque, si sa date ou l'heure ne se lisent pas :
# dans le doute, une sauvegarde de trop plutôt qu'une de moins. Un marqueur daté du futur (horloge
# reculée, fichier touché à la main) n'impose jamais plus de 24 h d'attente.
reste_du_jour() {
    fait=$(stat -c %Y "$BACKUP_MARKER" 2>/dev/null) && entier "$fait" &&
        maintenant=$(date +%s) && entier "$maintenant" || { echo 0; return; }
    reste=$((fait + JOUR - maintenant))
    if [ "$reste" -gt "$JOUR" ]; then
        echo "$JOUR"
    elif [ "$reste" -gt 0 ]; then
        echo "$reste"
    else
        echo 0
    fi
}

# Au démarrage, finir le jour entamé : `retain FULL 7` compte des sauvegardes, et une sauvegarde
# par redémarrage raccourcirait d'autant la fenêtre de restauration, sans alerte — le marqueur
# resterait frais. Ainsi, au plus une sauvegarde par jour, quel que soit le nombre de redémarrages.
premiere=$(reste_du_jour)
if [ "$premiere" -gt 0 ]; then
    attendre "$premiere"
fi

while :; do
    # Le marqueur date la dernière sauvegarde **réussie** : la rétention qui échoue n'y change
    # rien, elle sera rejouée au tour suivant. Elle ne suit qu'une sauvegarde réussie — jamais
    # de suppression sur la foi d'une sauvegarde manquée.
    if wal-g backup-push "$PGDATA"; then
        touch "$BACKUP_MARKER"
        wal-g delete retain FULL 7 --confirm || echo "pg-backup : la rétention a échoué" >&2
    else
        echo "pg-backup : la sauvegarde de base a échoué, prochain essai dans 24 h" >&2
    fi
    attendre "$JOUR"
done
