#!/bin/sh
# La boucle du service `pg-backup` (ADR `backend-03`, décision 2) : une sauvegarde de base au
# démarrage puis toutes les 24 h, le marqueur que lit le `worker`, et la rétention — 7 sauvegardes
# complètes au moins, et toutes celles des 8 derniers jours. WAL-G se règle par l'environnement du service (`infra/compose.prod.yml`) ; `PGDATA`
# vient de l'image, `BACKUP_MARKER` du compose. `api/tests/test_compose_prod.py` déroule un tour
# de cette boucle avec un faux `wal-g`.
set -u
: "${PGDATA:?}" "${BACKUP_MARKER:?}"

# `docker compose stop` envoie SIGTERM au processus 1, qui n'a aucun gestionnaire par défaut :
# sans ce piège, Docker attendrait son délai puis tuerait. L'attente se fait en arrière-plan pour
# que le signal l'interrompe aussitôt — un `sleep` au premier plan le différerait de 24 h.
trap 'exit 0' TERM INT

while :; do
    # Le marqueur date la dernière sauvegarde **réussie** : la rétention qui échoue n'y change
    # rien, elle sera rejouée au tour suivant. Elle ne suit qu'une sauvegarde réussie — jamais
    # de suppression sur la foi d'une sauvegarde manquée.
    #
    # `--after` garde, en plus des 7 dernières, toute sauvegarde postérieure à maintenant − 8 jours :
    # le compte seul fondrait à chaque redémarrage, qui pousse une sauvegarde de plus, et ne couvre
    # qu'environ 6 jours même sans. Restaurer à toute minute des 7 derniers jours exige une
    # sauvegarde antérieure à maintenant − 7 jours : avec une par jour, celle de ]−8 j, −7 j].
    # La borne s'écrit en RFC 3339 avec `Z` : WAL-G v3.0.10 ne lit aucune autre forme comme une
    # date, et retombe alors en silence sur le seul compte (mesuré le 13 décembre 2026). Une borne
    # qui ne se calcule pas n'efface rien.
    if wal-g backup-push "$PGDATA"; then
        touch "$BACKUP_MARKER"
        apres=$(date -u -d '8 days ago' +%Y-%m-%dT%H:%M:%SZ) &&
            wal-g delete retain FULL 7 --after "$apres" --confirm ||
            echo "pg-backup : la rétention a échoué" >&2
    else
        echo "pg-backup : la sauvegarde de base a échoué, prochain essai dans 24 h" >&2
    fi
    sleep 86400 &
    wait $!
done
