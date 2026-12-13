# L'image `postgres` de production (ADR `backend-03`, décision 2) : l'officielle, plus le binaire
# WAL-G qui archive les WAL et pousse les sauvegardes de base vers la Storage Box. Construite par
# le job `image` de la CI, publiée par #47 : une image construite une fois est celle qui part en
# production (ADR `backend-04`). Le poste n'en a pas besoin — le compose local tire l'officielle.

# postgres:17 → 17.12 (lu le 13 décembre 2026). Même majeure que le compose local et la CI :
# `api/tests/test_images.py` le vérifie. Dependabot (écosystème `docker` sur `/infra/postgres`)
# rafraîchit l'empreinte et refuse les majeures 18 et suivantes.
FROM postgres:17@sha256:97fb53376be3e4fb1a8a61421daa69dcc3bf2fa39bda3259f5245f9a455af1a9

# WAL-G, monté à la main — Dependabot ne suit pas un binaire téléchargé. La procédure est dans
# `infra/README.md`, « Monter WAL-G ». L'asset `pg-22.04-amd64` : x86-64, l'architecture de la
# CX23 ; il ne lie que la libc et la libm (libsodium y est intégrée), présentes sur la base Debian.
ARG WALG_VERSION=v3.0.10
# La somme que GitHub publie pour l'asset, égale à celle du fichier `.sha256` de la release.
# `--checksum` la vérifie au téléchargement : une somme fausse fait échouer la construction, et le
# job `image` de la CI le rejoue à chaque run.
ARG WALG_SHA256=ef16ca5fc079feab65c79cfdb75d80ce0d84622a3ab25b1fd2c8a3b9f1e0d9e5
ADD --checksum=sha256:${WALG_SHA256} --chmod=755 \
    https://github.com/wal-g/wal-g/releases/download/${WALG_VERSION}/wal-g-pg-22.04-amd64 \
    /usr/local/bin/wal-g

# `gosu` retiré : sa vulnérabilité critique corrigeable (CVE-2025-68121, `crypto/tls` de
# Go 1.24.6) ferait rougir la porte Trivy, et rien ne s'en sert — l'image tourne sous 999:999,
# l'uid de `postgres`, et l'entrypoint n'appelle `gosu` que démarré en root. Un démarrage en root
# échoue donc (`exec: gosu: not found`), au lieu de redescendre en `postgres`.
RUN rm /usr/local/bin/gosu

# Pour `pg-backup` : sa boucle, et le répertoire de son marqueur, à `postgres`. Un volume nommé
# neuf monté là en hérite le propriétaire : `pg-backup` y écrit sans rien préparer.
COPY --chmod=755 pg-backup.sh /usr/local/bin/pg-backup
RUN install -d -o postgres -g postgres /var/lib/arpendo-sauvegarde
