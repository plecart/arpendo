# Mise en place des jetons Mapbox

À faire **avant** la première dépendance au SDK Mapbox pour Unity (ADR `client-01`). Référence
produit : cadrage §13.10 (le risque financier n°1 et son dispositif), §13.7 (déclencheur Play
Integrity), chiffrage §4 et §5.

---

## Le piège à connaître avant de commencer

**Aucun jeton Mapbox ne part dans l'APK.** Mapbox ne sait restreindre un jeton que par URL de
navigateur — et cette restriction rend le jeton inutilisable par un SDK mobile. Il n'existe ni
restriction par nom de paquet, ni plafond de dépense. Un jeton `pk.` embarqué serait extractible,
anonyme et irrévocable sans nouvelle release. L'app demande donc à l'api un **jeton temporaire**
(`tk.`, une heure au plus), et c'est l'api qui détient le seul secret.

**Les portées décident du préfixe.** Cocher une seule portée secrète (`tokens:write`,
`downloads:read`, `styles:write`, `styles:list`…) fait émettre un `sk.` au lieu d'un `pk.`. Le
préfixe obtenu est donc un contrôle : un jeton qui n'a pas le préfixe attendu a une portée de
trop ou de moins — le recréer.

**Ne jamais employer « les portées publiques » comme raccourci.** Mapbox n'en publie aucune liste
figée : il les définit par la propriété `public` de `GET /scopes/v1/{username}`, et l'ensemble peut
bouger. Le projet en veut **quatre**, nommées une à une : `styles:tiles`, `styles:read`,
`fonts:read`, `datasets:read`. La console en coche davantage — `vision:read` au 30 août 2026,
constaté en console (issue #30) — et le Vision SDK n'est nulle part dans la stack : la décocher
partout.

Le contrôle du préfixe se fait par **oui ou non** — « commence-t-il bien par `sk.` ? ». Ne jamais
demander d'en citer une partie : la réponse la plus simple à une telle question est de coller le
jeton entier.

---

## 1. Les jetons

Console : <https://console.mapbox.com/account/access-tokens/>. **Un jeton par usage**, nommé par
son usage, jamais réutilisé d'un usage à l'autre.

| Nom | Portées | Préfixe attendu | Où il vit | À quoi il sert |
|---|---|---|---|---|
| `arpendo-api-tokens-<suffixe>`, `-c` depuis le 31 décembre 2026 — un suffixe par rotation, pour que l'ancien et le nouveau ne se confondent pas | `tokens:write` **+** `styles:tiles`, `styles:read`, `fonts:read`, `datasets:read` — **rien d'autre**. La console pré-coche `vision:read` : la décocher avant d'enregistrer | `sk.` | KeePass, `.env` du serveur (`MAPBOX_TOKENS_SECRET`) et `.env` du poste ; **jamais** en secret CI, jamais dans l'image | Émet les jetons temporaires servis à l'app. Ses portées sont le plafond de ce qu'un jeton temporaire peut recevoir : s'il fuit, il n'ouvre que la lecture, mais il peut créer des jetons permanents, qui lui survivent peut-être (§4) |
| `arpendo-editeur` | `styles:tiles`, `styles:read`, `fonts:read`, `datasets:read` ; `vision:read` décochée elle aussi | `pk.` | `client/Assets/Resources/Mapbox/MapboxConfiguration.txt` du seul dossier où le mainteneur regarde la carte, collé par lui dans « Mapbox > Token Configuration » ; ignoré par git et refusé par la build (`client/README.md`). **Jamais** dans une conversation, un commit, un secret de CI ni l'AAB | Affiche les tuiles dans l'éditeur, en Play Mode. Se crée au besoin : aucun n'existe au 27 décembre 2026. Les worktrees des agents n'en ont pas : leur carte reste sans tuiles. Sur le téléphone, l'AAB n'en porte aucun |

Aucun jeton de téléchargement : le SDK pour Unity se résout par son URL git publique (ADR
`client-01`).

Le nom d'utilisateur Mapbox du compte va aussi dans le `.env` (`MAPBOX_USERNAME`) : la Tokens API
l'exige dans son chemin. Les deux variables arrivent dans `.env.example` avec l'issue qui les lit,
jamais avant.

## 2. Les alertes

Mapbox n'a ni alerte en dollars, ni plafond : ses alertes portent sur l'usage de chaque service et
n'arrêtent rien ([Invoices and billing](https://docs.mapbox.com/accounts/guides/invoices/), lu le
31 décembre 2026).

- **Le premier dollar** : un courriel part sans réglage, à l'adresse du compte, la première fois qu'un
  service dépasse son palier gratuit dans la période.
- **Avant le premier dollar** : cinq seuils mensuels, posés le 31 décembre 2026 sur
  <https://console.mapbox.com/account/settings/usage-thresholds>.

| Service | Seuil | Palier gratuit | Ce que dit le courriel |
|---|---|---|---|
| Maps SDK for Unity | 100 MAU | 25 000 | Bien plus que les joueurs réels : abus probable. À relever quand le jeu grandit |
| Maps SDK for Unity | 20 000 MAU | 25 000 | La facture approche |
| Vector Tiles API | 1 000 requêtes | 200 000 | Un jeton sert hors de l'app, dont l'usage se compte en MAU : zéro requête en décembre 2026 |
| Raster Tiles API | 1 000 requêtes | 750 000 | Idem |
| Static Tiles API | 1 000 requêtes | 200 000 | Idem |

Un courriel ne prévient pas l'abus, il le **détecte** : la réponse est en §4.

### Le ratio MAU / joueurs actifs

À lire le dernier jour du mois, et à chaque courriel. Les MAU sont dans les
[statistiques](https://console.mapbox.com/account/statistics/), service « Maps SDK for Unity », jours
en UTC. Les joueurs actifs du mois en cours se comptent dans la base (`infra/README.md`, « Fermer un
compte », étape 1, pour ouvrir `psql`) :

```sql
SELECT count(DISTINCT account_id) FROM auth_session
WHERE last_refreshed_at >= date_trunc('month', now(), 'UTC');
```

La requête ne vaut que pour le mois en cours : `last_refreshed_at` avance à chaque rafraîchissement.
Elle ne voit pas les comptes supprimés, dont les sessions partent avec eux. Les MAU dépassent en
général les joueurs, parce que les essais comptent aussi : 8 en décembre 2026, avant tout joueur. **Au-delà du double des joueurs actifs plus une dizaine, chercher un abus** (§4) — une
règle de départ, à recaler sur les premiers mois de jeu.

## 3. Ce que fait l'api avec `arpendo-api-tokens`

Pour que la procédure et le code disent la même chose :

- `POST https://api.mapbox.com/tokens/v2/{MAPBOX_USERNAME}?access_token={MAPBOX_TOKENS_SECRET}`
  avec `{"expires": <l'appel + 59 min>, "scopes": ["styles:tiles", "styles:read", "fonts:read",
  "datasets:read"]}` rend un `tk.`. Ces quatre-là et pas `vision:read`. `expires` s'écrit au
  format de la doc de la Tokens API, `2016-09-15T19:27:53.000Z` ; la minute de marge sous l'heure
  évite le 422 d'une horloge du serveur en avance sur celle de Mapbox.
- Un **seul** `tk.` est partagé par tous les clients, gardé **dans la mémoire de l'api** — un
  processus unique (cadrage §13.8). Il est servi jusqu'à cinq minutes avant l'expiration que
  Mapbox lui a rendue, pour que l'app reçoive toujours un jeton qui a encore ce temps devant lui,
  puis réémis à la demande suivante — si Mapbox accorde l'expiration demandée, une émission
  toutes les 54 minutes au plus souvent. Une émission à la fois : les demandes qui arrivent
  pendant une émission en partagent l'issue — un seul appel, qu'il réussisse ou qu'il échoue,
  toutes en `503` dans ce cas ; celle qui arrive après une émission en échec réémet.
- La route, `GET /v1/map-token`, est **authentifiée** et sous le rate limiting par compte
  (cadrage §12.4) : **10 par heure et par compte**, au-delà `429 trop_de_requetes`. Elle rend
  `{"token": "tk.…", "expires_at": <l'expiration rendue par Mapbox>}`. Un jeton temporaire ne
  s'obtient qu'avec une session Arpendo valide. Chaque jeton servi, du cache compris, écrit la ligne
  `mapbox.jeton_servi` avec l'`account_id` (§4).
- **Toute** erreur de la Tokens API — un statut hors 2xx (401 d'un secret invalide ou supprimé,
  422, 404, 5xx), le réseau, un délai de 10 s dépassé, une réponse sans `tk.` ou sans expiration
  lisibles, ou dont l'expiration est déjà passée ou à cinq minutes au plus — rend
  `503 mapbox_injoignable`. Rien n'est mis en cache : la demande qui arrive après l'échec
  réessaie. La ligne de journal `mapbox.injoignable` en nomme la cause, jamais le secret.
- Un `tk.` ne se révoque pas : il expire. C'est le secret d'émission qu'on coupe (§4).

Le code : `api/src/arpendo_api/core/mapbox.py` (l'émission et le cache) et `core/map_token.py`
(la route) ; `api/README.md`, « Jeton Mapbox ».

## 4. Coupure et rotation

Jouées sur la production le 31 décembre 2026 (#37). La suppression d'un jeton est définitive chez
Mapbox : vérifier son nom avant de valider.

**Coupure — en cas d'abus probable (§2) ou de divergence du ratio MAU / joueurs actifs réels :**

1. Console Mapbox → supprimer le jeton `arpendo-api-tokens-…` en service. L'émission s'arrête
   aussitôt : `HTTP 401` au premier essai qui a suivi. Un `tk.` déjà distribué reste
   valable et sert encore des tuiles jusqu'à son expiration, une heure au plus. L'api sert encore le
   `tk.` de son cache jusqu'à cinq minutes de son expiration, puis répond `503 mapbox_injoignable` sur
   la route d'émission ; la carte passe dans son état « Erreur » (spec UX §3.2), sans release ni action
   des joueurs. Après un soupçon de fuite, supprimer aussi tout jeton inconnu de la liste :
   `tokens:write` en crée aussi de permanents ([Tokens API](https://docs.mapbox.com/api/accounts/tokens/)).
2. Sur le serveur, compter les jetons servis à chaque compte depuis une semaine :

   ```bash
   sudo journalctl CONTAINER_NAME=arpendo-api-1 --since '7 days ago' -o cat | grep mapbox.jeton_servi | grep -o '"account_id": *"[^"]*"' | sort | uniq -c | sort -rn | head
   ```

   L'app en demande un à chaque lancement, puis toutes les 55 minutes de jeu : quelques dizaines par
   semaine pour un joueur assidu (estimation). Vers 25 par jour, 180 par semaine, le compte tient un
   jeton frais jour et nuit : il est suspect. Régler `--since` sur le début de l'abus, `'28 days ago'` au
   plus. Avant de bannir, lire les heures de ses lignes : un joueur a des heures vides, un script non.
   Le passer `banned` (cadrage §12.6) par `infra/README.md`, « Fermer un compte », avec son identifiant,
   sans refermer le 22 : l'étape 3 s'en sert. Aucun compte ne ressort : passer à l'étape 3 et surveiller
   le ratio.
3. Recréer le secret (§1) sous un nouveau suffixe, le ranger dans KeePass, le poser sur le serveur
   (« Poser le secret », ci-dessous), puis finir par les étapes 3 et 5 de la rotation. Le service
   reprend au premier jeton émis. À l'exercice, la coupure a duré 23 minutes, gestes compris.

**Rotation — au moins tous les 90 jours, ou après tout soupçon de fuite du `.env` :**

1. Créer le nouveau secret (§1) sous un nouveau suffixe, **avant** de toucher à l'ancien, et le ranger
   dans KeePass à côté de lui.
2. Le poser sur le serveur et vérifier qu'un jeton est émis (« Poser le secret »).
3. Le poser dans chaque `.env` du poste — le clone principal et chaque worktree qui en porte un —, puis
   recréer l'api locale par `just up` : elle émettait avec l'ancien.
4. Supprimer l'ancien dans la console, puis relancer `verifier` sur le serveur : un `HTTP 401` dit que
   l'ancienne valeur y était restée. Après un soupçon de fuite, supprimer aussi tout jeton inconnu.
5. Refermer le 22 et retirer l'ancien de KeePass.

Redémarrer l'api vide son cache : la demande suivante émet un `tk.` avec le nouveau secret. Ceux déjà
servis restent valides jusqu'à leur expiration, quel que soit le secret qui les a émis.

### Poser le secret

Sur le serveur, par `infra/README.md`, « Accès d'administration ». Les deux fonctions ne vivent que
dans la connexion en cours : une nouvelle connexion SSH les redemande.

```bash
compose() { sudo docker compose -f /opt/arpendo/depot/infra/compose.prod.yml --env-file /opt/arpendo/.env --env-file /opt/arpendo/deploiement.env "$@"; }
verifier() { compose exec -T api python -c 'import asyncio,os,datetime as d;from arpendo_api.core.mapbox import MapTokenCache as C;t=asyncio.run(C(os.environ["MAPBOX_USERNAME"],os.environ["MAPBOX_TOKENS_SECRET"]).current(d.datetime.now(d.UTC)));print("JETON EMIS, expire a",t.expires_at)' 2>&1 | tail -n 1; }
```

Cette ligne **seule**, puis la valeur collée à l'invite, qui n'affiche rien :

```bash
read -rsp "Nouveau secret : " S; echo
```

Puis l'écriture, qui rend `root 600` et `1`, et la vérification :

```bash
if [ -n "$S" ] && printf 'MAPBOX_TOKENS_SECRET=%s\n' "$S" | sudo sh -c 'f=/opt/arpendo/.env; n=$(cat); if printf "%s\n" "$n" | grep -qxFf - $f; then echo "DEJA EN PLACE"; exit 0; fi; cp -p $f $f.neuf && { grep -v "^MAPBOX_TOKENS_SECRET=" $f; printf "%s\n" "$n"; } > $f.neuf && mv $f.neuf $f && stat -c "%U %a" $f && grep -c "^MAPBOX_TOKENS_SECRET=" $f'; then compose up -d --wait && verifier; else echo "RIEN ECRIT"; fi; unset S
```

`JETON EMIS` : le secret est bon. `HTTP 401` : il est mal copié, ou supprimé. `RIEN ECRIT` : l'invite
était vide, ou l'écriture a échoué ; recommencer. `DEJA EN PLACE` : cette valeur était déjà dans le
`.env`. Au premier essai, c'est l'ancienne qui a été recollée, et `JETON EMIS` ne prouve rien :
**ne rien supprimer**, recommencer avec la nouvelle. Après un essai interrompu, c'est la reprise
normale : se fier à la ligne qui suit. Recréer `api` et
`worker` a pris moins de dix secondes.

---

## Ce qui reste ouvert, et son déclencheur

Un titulaire de compte Arpendo peut demander un jeton frais chaque heure. Ce risque est
limité par compte, et bannissable une fois le compte identifié (§4). Le durcissement suivant est l'**attestation Play
Integrity à la connexion** — seule une session attestée obtient un jeton — dont le déclencheur
est écrit au cadrage §13.7 : divergence du ratio MAU / joueurs, ou publication publique. Il
dépend de Play App Signing (`documents/setup/google-oauth.md`, « Avant la publication »).

Rappel du cadrage §13.10 : **2FA obligatoire** sur le compte Mapbox, codes de récupération hors
ligne.
