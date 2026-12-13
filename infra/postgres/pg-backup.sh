#!/bin/sh
# La boucle du service `pg-backup` (ADR `backend-03`, décision 2) : une sauvegarde de base au
# démarrage puis toutes les 24 h, la rétention de 7 sauvegardes complètes, et le marqueur que lit le
# `worker`. WAL-G se règle par l'environnement du service (`infra/compose.prod.yml`) ; `PGDATA`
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
    if wal-g backup-push "$PGDATA"; then
        touch "$BACKUP_MARKER"
        wal-g delete retain FULL 7 --confirm || echo "pg-backup : la rétention a échoué" >&2
    else
        echo "pg-backup : la sauvegarde de base a échoué, prochain essai dans 24 h" >&2
    fi
    sleep 86400 &
    wait $!
done
