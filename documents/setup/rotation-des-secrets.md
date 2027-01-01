# Rotation des secrets

Une section par secret **que le dépôt lit** — un réglage `Secret` ou `OptionalSecret` de
`Settings` (`api/src/arpendo_api/core/settings.py`), une variable que `infra/compose.prod.yml`
exige, un `secrets.` d'un workflow, ou un accès que la procédure d'exploitation exige —, qui dit
où il vit, comment le tourner, et quel impact. Référence produit : cadrage §13.10, « Secrets »
(« Rotation documentée »). Seul le workflow `deploy` lit des `secrets.` — les trois de la CI
(ADR `backend-04`, « Décision », 5) : `DEPLOY_SSH_KEY`, `HCLOUD_TOKEN` et `DEPLOY_KNOWN_HOSTS`.

Un commit qui fait lire un secret de plus au dépôt ajoute ici sa section, dans le même commit
(`.claude/rules/contraintes.md`, « Maintenance continue »).

---

## Avant de commencer

**Une valeur ne passe jamais par une conversation, un commit ou un journal.** Elle vit dans KeePass
et là où sa section la range ; le `.env` du serveur appartient à root, en `600` (cadrage §13.10,
« Secrets »).

**En dehors d'un déploiement et d'une intervention du porteur, le 22 n'est ouvert à personne**
(cadrage §13.10, « Durcissement de l'hôte ») : pour ces gestes, le mainteneur se l'ouvre à sa seule
IP, le temps de l'intervention, par la voie qu'`infra/README.md`, « Accès d'administration »,
décrit.

**Les commandes se tapent sur l'hôte de l'api**, par l'utilisateur d'administration. `compose` y
abrège la forme qu'emploie `arpendo-deployer` (`infra/README.md`, « Le déploiement, côté
serveur ») : `sudo docker compose -f /opt/arpendo/depot/infra/compose.prod.yml --env-file
/opt/arpendo/.env --env-file /opt/arpendo/deploiement.env`.
Après un changement du `.env`, `compose up -d` recrée les services dont la configuration a changé,
et eux seuls (doc de Docker Compose, `docker compose up`) ; `compose ps` les montre ensuite
`healthy`. Recréer `api` coupe les requêtes et les flux SSE en cours, après l'arrêt gracieux
d'`infra/README.md` ; recréer `postgres` redémarre la base. Recréer `api` et
`worker` a pris moins de dix secondes le 31 décembre 2026 ; la durée n'est pas mesurée pour `postgres`.

---

## `AUTH_ACCESS_TOKEN_KEY` — la clé des jetons d'accès

**Où il vit.** Le `.env` du serveur et KeePass (ADR `backend-09`, « Décision », point 1). Lue par
`api` et `worker`, qui partagent leur environnement (`x-env` de `compose.prod.yml`).

**Comment la tourner.**

1. Générer la nouvelle : `openssl rand -base64 32` — sous 32 octets, l'api refuse de démarrer. La
   ranger dans KeePass.
2. La poser dans le `.env` du serveur, à la place de l'ancienne.
3. `compose up -d` : recrée `api` et `worker`.
4. Retirer l'ancienne de KeePass : aucun jeton qu'elle a signé ne sert plus.

**Impact.** Tous les jetons d'accès en cours tombent en 401 ; le client en redemande un par son
jeton de rafraîchissement, puis rejoue sa requête (ADR `backend-11`, « Décision », point 3), sans
perdre sa session (ADR `backend-09`, « Décision », point 1). Le jeton de rafraîchissement ne dépend
pas de la clé : il est opaque, et la base n'en garde que l'empreinte SHA-256
(`api/src/arpendo_api/domains/compte/tokens.py`). Ni période à deux clés, ni `kid`. S'y ajoute la
recréation de l'api.

## `POSTGRES_PASSWORD` — le mot de passe de la base

**Où il vit.** Le `.env` du serveur et KeePass. `compose.prod.yml` le donne à quatre services :
`postgres`, qui ne le lit qu'à l'initialisation de son volume — un répertoire de données existant
est laissé intact au démarrage (doc de l'image `postgres`, « Environment Variables ») ; `api` et
`worker`, dans leur `DATABASE_URL` ; `pg-backup`, en `PGPASSWORD`. Sans caractère réservé d'URL
(`@`, `:`, `/`) : il entre dans une URL.

**Comment le tourner.** Dans la base d'abord, puis dans le `.env` — **jamais le `.env` seul** :
`postgres` ne relirait pas la variable, et la base refuserait l'api, le worker et `pg-backup`.

1. Générer le nouveau : `openssl rand -hex 32`. Le ranger dans KeePass.
2. `compose exec postgres psql -U arpendo -d arpendo`, puis `\password arpendo`, et saisir le
   nouveau deux fois. `psql` passe par le socket local, sans mot de passe (doc de l'image,
   `POSTGRES_PASSWORD`, « Note 1 » : `trust` en local), et `\password` envoie un
   `ALTER ROLE … PASSWORD` déjà chiffré : le mot de passe n'apparaît ni dans l'historique ni dans
   le journal du serveur (doc PostgreSQL 17, `ALTER ROLE`, « Notes », et `psql`, `\password`).
3. Le poser dans le `.env` du serveur.
4. `compose up -d` : recrée `postgres`, `api`, `worker` et `pg-backup`.
5. `compose exec pg-backup psql -c 'SELECT 1'` : `pg-backup` s'authentifie, ce que sa sonde ne
   vérifie pas (`compose.prod.yml`, sonde de `pg-backup`).

**Impact.** Entre les étapes 2 et 4, toute nouvelle connexion de l'api, du worker ou de
`pg-backup` est refusée : hors du socket local, l'image exige le mot de passe (même « Note 1 »).
Puis la base et l'api redémarrent. L'archivage WAL-G n'en dépend pas. Une restauration à un instant
antérieur à la rotation (`infra/README.md`, « Restaurer la base ») ramène l'ancien mot de passe, qui vit dans la base sauvegardée : y
rejouer l'étape 2 avant de relancer l'api.

## `WALG_LIBSODIUM_KEY` — la clé de chiffrement des archives

**Où il vit.** Le `.env` du serveur et KeePass (ADR `backend-03`, « Décision », point 2) ; 32
octets en hexadécimal. Lue par `postgres`, qui archive chaque WAL, et par `pg-backup`.

**Le piège : WAL-G ne lit qu'une clé à la fois** — `WALG_LIBSODIUM_KEY`, ou à défaut
`WALG_LIBSODIUM_KEY_PATH`, rien d'autre (dépôt `wal-g/wal-g`, `docs/README.md` et
`internal/configure_crypter_libsodium.go`, lus le 20 décembre 2026 sur `9f47793`). Une archive ne
se déchiffre qu'avec la clé qui l'a chiffrée : **perdre l'ancienne clé, c'est perdre toutes les
archives qu'elle chiffre.**

**Comment la tourner.**

1. Générer la nouvelle : `openssl rand -hex 32`. La ranger dans KeePass **à côté** de l'ancienne,
   chacune avec sa date : l'ancienne n'est pas retirée.
2. La poser dans le `.env` du serveur.
3. `compose up -d` : recrée `postgres` et `pg-backup`.
4. Aussitôt, une sauvegarde complète sous la nouvelle clé :
   `compose exec pg-backup sh -c 'wal-g backup-push "$PGDATA"'`, puis
   `compose exec pg-backup wal-g backup-list`, qui la liste.
5. `last_archived_time` postérieur à la rotation, et `last_failed_time` nul ou antérieur à elle
   — les compteurs de `pg_stat_archiver` survivent à un arrêt propre (doc PostgreSQL 17, §27.2) :

   ```
   compose exec postgres psql -U arpendo -d arpendo \
     -c 'SELECT last_archived_time, last_failed_time FROM pg_stat_archiver'
   ```
6. L'ancienne clé quitte KeePass quand plus rien de ce qu'elle chiffre n'est gardé : quand
   `wal-g backup-list` ne liste plus aucune sauvegarde antérieure à la rotation — sept sauvegardes
   complètes plus tard, par `delete retain FULL 7` (`infra/README.md`, « La rétention ») — **et**
   qu'aucun instantané de la Storage Box (ADR `backend-03`, « Décision », point 2) ne date d'avant.
   Ils sont quotidiens, et sept sont gardés (cadrage §12.3).

**Impact.** La base redémarre à l'étape 3. Tant que les deux clés coexistent :

- restaurer à un instant **antérieur** à la rotation se fait avec l'ancienne clé ;
- restaurer à un instant **postérieur** à la sauvegarde de l'étape 4, avec la nouvelle ;
- restaurer **entre les deux** demande une sauvegarde chiffrée par l'ancienne et des WAL chiffrés
  par la nouvelle : une seule clé n'y suffit pas, et changer de clé en cours de restauration n'est
  pas vérifié. L'étape 4 réduit cet intervalle à la durée d'une sauvegarde.

Non vérifié non plus : que `backup-list` et `delete retain`, sous la nouvelle clé, lisent les
sauvegardes de l'ancienne — c'est le premier point à constater à la première rotation.

La sauvegarde de l'étape 4 compte dans les sept de la rétention : la fenêtre de restauration perd
un jour pendant la semaine qui suit. Une rotation après une fuite ne protège pas ce qui est déjà
sur la Storage Box : ces archives restent lisibles par l'ancienne clé jusqu'à leur effacement par
la rétention.

## La clé SSH de la Storage Box

**Où il vit.** La clé privée sur l'hôte, au chemin `SSH_PRIVATE_KEY_HOST_PATH` du `.env`, lisible
par l'uid 999 et montée en lecture seule dans `postgres` et `pg-backup` (`infra/README.md`, « La
base ») ; une copie dans KeePass. La clé publique, dans le `.ssh/authorized_keys` de la Storage
Box.

**Comment la tourner.** La nouvelle est autorisée **avant** le retrait de l'ancienne : WAL-G n'est
jamais sans clé valide.

1. Sur l'hôte, une nouvelle paire à un **nouveau** chemin, sans phrase de passe — aucune variable
   du compose n'en fournit une à WAL-G : `ssh-keygen -t ed25519 -N '' -f <nouveau chemin>`, puis
   les droits de l'ancienne : `chown --reference=<ancien chemin> <nouveau chemin>` et
   `chmod --reference=<ancien chemin> <nouveau chemin>`. La ranger dans KeePass.
2. Ajouter la clé publique à la Storage Box, sans retirer l'ancienne :

   ```
   ssh -p 23 -i <ancien chemin> <utilisateur de la Storage Box>@<hôte de la Storage Box> \
     install-ssh-key < <nouveau chemin>.pub
   ```

   `install-ssh-key` l'ajoute sous les deux formats, OpenSSH et RFC4716, sans toucher aux clés en
   place ; un `scp` vers `.ssh/authorized_keys` **écraserait** le fichier (doc Hetzner, « Add SSH
   Keys », option 1, page modifiée le 18 septembre 2026).
3. Tester : `sftp -P 23 -i <nouveau chemin> <utilisateur>@<hôte>`, de la Storage Box, se connecte
   sans mot de passe (même page, « Testing the SSH key »).
4. Poser le nouveau chemin dans `SSH_PRIVATE_KEY_HOST_PATH`, puis `compose up -d` : la source du
   montage a changé, `postgres` et `pg-backup` sont recréés.
5. `compose exec pg-backup wal-g backup-list` répond, et `pg_stat_archiver` (section
   `WALG_LIBSODIUM_KEY`, étape 5) n'a aucun échec postérieur à la rotation.
6. Retirer l'ancienne de la Storage Box : rapatrier `.ssh/authorized_keys` par
   `scp -P 23 -i <nouveau chemin>`, en ôter la ligne OpenSSH et le bloc RFC4716 de l'ancienne, le
   renvoyer de même. La page Hetzner ne décrit que l'ajout : ce retrait n'est pas vérifié. Puis
   supprimer l'ancien fichier de l'hôte, et l'ancienne clé de KeePass.

**Impact.** Aucun pour les joueurs si l'ordre est tenu ; la base redémarre à l'étape 4. Une clé
refusée fait échouer l'archivage : les WAL s'accumulent dans `pg_wal` jusqu'à ce qu'il reprenne —
disque plein, la base s'arrête, sans perdre de transaction validée (doc PostgreSQL 17, « Setting Up
WAL Archiving ») —, et le `worker` alerte « archivage en échec » à son tour horaire
(`infra/README.md`, « La base »).

## `SENTRY_DSN` — la clé client de Sentry

**Où il vit.** Le `.env` du serveur, KeePass, et la page « Client Keys (DSN) » des réglages du projet, dans
la console Sentry. Lu par `api` et `worker`. Vide, Sentry est désactivé : c'est un
`OptionalSecret` (`settings.py`, `.env.example`).

**Comment le tourner.**

1. Console Sentry, « Client Keys (DSN) » du projet : créer une nouvelle clé. Ranger son DSN
   dans KeePass, à la place de l'ancien.
2. Poser ce DSN dans le `.env` du serveur ; `compose up -d` recrée `api` et `worker`.
3. Révoquer l'ancienne clé dans la même page — après l'étape 2, sans quoi les événements émis
   entre-temps se perdent.

**Impact.** Un DSN ne permet que d'envoyer des événements, jamais d'en lire, et se tourne ou se
révoque depuis « Client Keys (DSN) » (doc Sentry, « Data Source Name (DSN) ») : sa fuite coûte du
bruit et du quota, pas de données. S'y ajoute la recréation de l'api. Coupure d'urgence, sans
console : vider `SENTRY_DSN`, puis `compose up -d`.

## La clé SSH d'administration de la VM

**Où il vit.** La clé privée sur le poste du mainteneur, et dans KeePass. La publique dans les clés
autorisées (`~/.ssh/authorized_keys`) de l'utilisateur d'administration de la VM, que
`infra/amorcage.sh` crée à chaque reconstruction en lui recopiant les clés de root
(`infra/README.md`, « Accès d'administration »). SSH par clé seule (cadrage §13.10,
« Durcissement de l'hôte »).

**Comment la tourner.** La nouvelle est autorisée **avant** le retrait de l'ancienne.

1. Sur le poste : `ssh-keygen -t ed25519 -f <nouveau chemin>`, avec une phrase de passe. La ranger
   dans KeePass.
2. L'autoriser, connecté par l'ancienne :
   `ssh <utilisateur>@<hôte de l'api> 'cat >> ~/.ssh/authorized_keys' < <nouveau chemin>.pub`.
3. Dans un **second** terminal, la première session restant ouverte :
   `ssh -i <nouveau chemin> <utilisateur>@<hôte de l'api>`. Si elle échoue, la première répare.
4. Ôter la ligne de l'ancienne de `~/.ssh/authorized_keys` sur la VM ; retirer l'ancienne de
   KeePass.
5. Si une clé est enregistrée dans le projet Hetzner Cloud pour être posée à la création d'un
   serveur, l'y remplacer aussi : elle ne sert qu'au prochain serveur créé. Non vérifié : aucune
   source du dépôt ne dit si #157 en a enregistré une. Une reconstruction de la VM, elle, repose les
   clés choisies à sa création, donc l'ancienne (`infra/README.md`, « Après une reconstruction »).

**Impact.** Aucun pour les joueurs. Le seul risque est de s'enfermer dehors : l'étape 3 le ferme.

## Les secrets du workflow `deploy`

Trois secrets d'Actions du dépôt (réglages du dépôt, « Secrets and variables », « Actions »), lus
par `.github/workflows/deploy.yml` et par lui seul ; leur forme est dans `infra/README.md`, « Le
déploiement par la CI ». Chacun se pose par `gh secret set <nom> --repo plecart/arpendo`, qui lit
la valeur sur l'entrée standard — d'un fichier redirigé, ou collée à l'invite —, jamais en argument
de la ligne de commande.

**Une rotation se vérifie en redéployant le tag en place** — celui que rend
`https://api.arpendo.fr/version` — par `gh workflow run deploy.yml --ref <ce tag>` : le run passe
par les trois secrets, et ne change rien à la pile (`arpendo-deployer` ne recrée que ce qui a
changé). Aucune rotation pendant un déploiement en cours.

### `DEPLOY_SSH_KEY` — la clé SSH de déploiement

**Où il vit.** La clé privée dans le secret `DEPLOY_SSH_KEY`, et nulle part ailleurs : seule la CI
s'en sert, une clé perdue se remplace. La publique dans `/home/deploiement/.ssh/authorized_keys`
sur l'hôte, sous la forme que pose `infra/amorcage.sh` : `restrict,command="…"` suivi de la clé,
qui ne lance que `arpendo-deployer` avec la commande du client pour seul argument.

**Comment la tourner.**

1. Sur le poste, une paire sans phrase de passe — la CI ne pourrait pas la saisir :
   `ssh-keygen -t ed25519 -N '' -C deploiement-arpendo -f <nouveau chemin>`.
2. Sur l'hôte, remplacer dans la ligne l'ancienne clé par la nouvelle, sans toucher au préfixe
   `restrict,command="…"`. L'ancienne est le dernier champ de la ligne, la nouvelle le second champ
   du `.pub` ; du base64, qui ne contient jamais de `|` :

   ```
   sudo sed -i 's|<ancienne clé>|<nouvelle clé>|' /home/deploiement/.ssh/authorized_keys
   ```

   Puis `sudo cat` du fichier : une seule ligne, le préfixe intact ; et
   `sudo stat -c '%U %a' /home/deploiement/.ssh/authorized_keys` rend `deploiement 600`.
3. `gh secret set DEPLOY_SSH_KEY --repo plecart/arpendo < <nouveau chemin>`.
4. Vérifier par un redéploiement du tag en place — jamais sur une VM reconstruite dont la base n'est pas
   restaurée (`infra/README.md`, « Reconstruire la VM ») —, puis effacer la clé privée du poste.

**Impact.** Aucun pour les joueurs. Entre les étapes 2 et 3, un déploiement échoue à la connexion,
avant tout effet sur l'hôte. Une clé qui fuit ne permet que de redéployer un tag déjà promu — un
tag dont `deploy` n'a pas réétiqueté les images échoue au `pull` —, et seulement depuis l'IP qu'une
règle du pare-feu laisse passer : celle du runner, le temps d'un déploiement.

### `HCLOUD_TOKEN` — le jeton d'API Hetzner de la CI

**Où il vit.** Le secret `HCLOUD_TOKEN`, et nulle part ailleurs : la console ne le montre qu'une
fois, un jeton perdu se remplace. Créé dans la console Hetzner, projet Arpendo, « Security », « API
tokens », avec la permission « Read & Write » : le workflow ajoute puis retire une règle du pare-feu
(doc Hetzner, « Generating an API token »). Un jeton vaut pour son seul projet, mais pour tout le
projet — serveurs compris.

**Comment le tourner.**

1. Console Hetzner, projet Arpendo, « Security », « API tokens », « Generate API token » : « Read &
   Write », une description datée (`ci-deploy-<date>`).
2. `gh secret set HCLOUD_TOKEN --repo plecart/arpendo`, la valeur collée à l'invite.
3. Vérifier par un redéploiement du tag en place.
4. Supprimer l'ancien jeton dans la même page.

**Impact.** Aucun pour les joueurs ; entre les étapes 1 et 2, rien ne change. Un jeton qui fuit
donne la main sur tout le projet : le supprimer d'abord dans la console — le workflow ne déploie
plus jusqu'à l'étape 2 —, puis tourner.

### `DEPLOY_KNOWN_HOSTS` — l'hôte, et la clé qui l'épingle

**Où il vit.** Le secret `DEPLOY_KNOWN_HOSTS` : une ligne `known_hosts` — `api.arpendo.fr`, puis
le type et la clé publique d'hôte de la VM. Rien de confidentiel : c'est l'hôte que l'ADR range
parmi les trois secrets de la CI (ADR `backend-04`, « Décision », 5), sous une forme qui en épingle
aussi la clé (`StrictHostKeyChecking=yes`).

**Comment la tourner.** À chaque reconstruction de la VM — une image neuve génère de nouvelles
clés d'hôte — et à toute régénération des clés d'hôte.

1. Lire la clé publique d'hôte **sur l'hôte**, jamais par le réseau (`ssh-keyscan` ferait
   confiance à ce qui répond) : `cat /etc/ssh/ssh_host_ed25519_key.pub`, par l'accès
   d'administration — la console du serveur n'ouvre pas de session, l'administrateur n'ayant pas
   de mot de passe (`infra/README.md`, « Accès d'administration »).
2. Écrire la ligne : `api.arpendo.fr`, une espace, puis le contenu du fichier — le nom en clair,
   jamais haché —, et la poser : `gh secret set DEPLOY_KNOWN_HOSTS --repo plecart/arpendo`.
3. Vérifier par un redéploiement du tag en place — pendant une reconstruction, seulement une fois la base
   restaurée (`infra/README.md`, « Reconstruire la VM »).

**Impact.** Aucun pour les joueurs. Une ligne périmée fait échouer le déploiement à la connexion
(« Host key verification failed »), avant tout effet sur l'hôte ; la règle du pare-feu est retirée
quand même.

## Mapbox — `MAPBOX_TOKENS_SECRET`

Le secret d'émission des jetons temporaires, réglage `Secret` de `Settings` exigé par
`infra/compose.prod.yml` : où il vit, comment le tourner et quel impact sont dans
`documents/setup/mapbox.md`, section « Coupure et rotation ».

## N'entrent pas

- **Valkey** : sorti de la pile (ADR `backend-07`).
- **`GOOGLE_WEB_CLIENT_ID`** : pas un secret, l'APK le porte (`.env.example`).
- **`ESSAI_SSE_CLE`** : essai hors produit, régénéré par `essais/sse/README.md`.
- **Le secret GitHub `MAPBOX_DOWNLOADS_TOKEN`** : aucun workflow ne le lisait, le SDK pour Unity
  se résout par son URL git (ADR `client-01`, « Décision », point 6) ; supprimé par le mainteneur,
  et son jeton révoqué dans la console Mapbox.
