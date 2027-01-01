# ADR backend-10 — Compte, identité, pseudo et suppression

**Statut : Accepté** le 7 décembre 2026 · proposé le 5 décembre 2026 · voie T · authentification, points 3 et 7. La suppression
immédiate a été décidée par le mainteneur (étude 04, décision 5) ; ce qui suit l'exécute.

**Corrigé le** 29 décembre 2026 (#227) : la neutralisation des tuiles suit la transaction de
suppression, par lots, au `worker`, et non dans cette transaction (cadrage §12.2, étape 3, et §4.4).
« La suppression, de bout en bout », point 5, étapes 1 et 4, suit. La décision ne change pas.

**Corrigé le** 31 décembre 2026 : le renvoi sur les journaux vise l'ADR backend-14, qui remplace le
point 3 de la « Décision » de l'ADR backend-06.

**Corrigé le** 1er janvier 2027 : la promesse sur le pseudo est celle de la page web de suppression, la modale de la spec
UX §8.3 ne la porte plus.

**Corrigé le** 2 janvier 2027 : les Paramètres n'ont plus de lien vers la page web de suppression (spec UX §8).

## Contexte

- **Cadrage §12.1.** Une table d'identités abstraite, `auth_identity`, plutôt qu'un identifiant
  Google collé sur le compte, pour qu'Apple s'ajoute « en une ligne de configuration ».
- **Cadrage §5.1, spec UX §4.1.** Le pseudo fait de 3 à 16 caractères : lettres, chiffres,
  tiret et souligné. Il est unique, insensible à la casse et immuable. « Un pseudo n'est jamais
  libéré, même après suppression de compte. » La page web de suppression le promet au joueur : « Ton
  pseudo ne sera jamais réattribué. »
- **Étude 04, décision 5.** À la suppression, « pseudo, `sub` Google et jetons de session effacés
  aussitôt ». Les captures restent au journal, anonymes, pour que les scores des autres restent
  justes. La purge à 30 jours ne traite plus que le reste.
- **ADR 03.** `player_game.account_id` est effacé à la suppression, sans que la ligne disparaisse.
  Toute écriture au journal d'une partie s'ouvre par le verrou de sa ligne `game`.
- **Glossaire, « Partie ».** Un joueur n'a qu'une partie active à la fois. Le départ définitif
  neutralise ses tuiles (cadrage §4.4) ; la suppression en est le second appelant (§12.2).
- **Google Play exige deux voies de suppression** (page d'aide lue le 5 décembre 2026) :
  - un chemin dans l'app ;
  - une page web où l'utilisateur doit pouvoir **demander** la suppression, sans « requiring them
    to re-download » l'app : « The user must be able to request deletion of their account through
    the pathway ». Décrire le chemin dans l'app ne suffit pas.

  La page admet « a customer service email or a form ». Elle autorise à garder certaines données
  pour des raisons légitimes, comme la prévention de la fraude, si on l'annonce.
- **Spec UX §8.** Un compte peut se supprimer par la page web pendant une partie. Une
  suppression peut donc arriver pendant que le service de capture tourne.

## Décision

### Tables

```sql
-- Toute forme de pseudo jamais attribuée, sans texte ni compte. Jamais supprimée (§5.1).
CREATE TABLE pseudo_claim (
    digest bytea PRIMARY KEY CHECK (octet_length(digest) = 32)   -- SHA-256 de lower(pseudo)
);

CREATE TABLE account (
    id            uuid        PRIMARY KEY,                            -- UUIDv7 (§12.4)
    pseudo        text        CHECK (pseudo ~ '^[A-Za-z0-9_-]{3,16}$'),  -- NULL avant le choix
    pseudo_digest bytea       UNIQUE REFERENCES pseudo_claim (digest),
    status        text        NOT NULL DEFAULT 'active' CHECK (status IN ('active', 'banned')),
    created_at    timestamptz NOT NULL DEFAULT now(),
    CHECK ((pseudo IS NULL) = (pseudo_digest IS NULL))
);

-- Le pseudo passe de NULL à une valeur, une fois, quel que soit l'écrivain (route, script).
CREATE FUNCTION account_pseudo_immuable() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    IF OLD.pseudo IS NOT NULL AND (NEW.pseudo IS DISTINCT FROM OLD.pseudo
                                   OR NEW.pseudo_digest IS DISTINCT FROM OLD.pseudo_digest) THEN
        RAISE EXCEPTION 'pseudo immuable';
    END IF;
    RETURN NEW;
END $$;
CREATE TRIGGER account_pseudo_immuable BEFORE UPDATE OF pseudo, pseudo_digest ON account
    FOR EACH ROW EXECUTE FUNCTION account_pseudo_immuable();

CREATE TABLE auth_identity (
    provider         text        NOT NULL CHECK (provider IN ('google')),
    provider_user_id text        NOT NULL CHECK (length(provider_user_id) BETWEEN 1 AND 255), -- `sub`
    account_id       uuid        NOT NULL REFERENCES account (id) ON DELETE CASCADE,
    created_at       timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (provider, provider_user_id),
    UNIQUE (account_id, provider)
);

CREATE TABLE auth_session (
    id                uuid        PRIMARY KEY,                    -- UUIDv7, revendication `sid`
    account_id        uuid        NOT NULL REFERENCES account (id) ON DELETE CASCADE,
    refresh_digest    bytea       NOT NULL UNIQUE CHECK (octet_length(refresh_digest) = 32),
    created_at        timestamptz NOT NULL DEFAULT now(),
    last_refreshed_at timestamptz NOT NULL DEFAULT now(),         -- expire à + 90 jours (ADR 09)
    revoked_at        timestamptz,
    revoked_reason    text        CHECK (revoked_reason IN ('logout', 'replaced')),
    CHECK ((revoked_at IS NULL) = (revoked_reason IS NULL))
);
-- Une session non révoquée par compte (ADR 09, V tranchée le 5/12) ; la connexion révoque les autres.
CREATE UNIQUE INDEX auth_session_vivante ON auth_session (account_id) WHERE revoked_at IS NULL;
```

1. **[T] Le compte naît à la première connexion Google, sans pseudo.**
   - La connexion verrouille le compte (`FOR UPDATE`) : deux connexions simultanées se suivent.
   - Elle révoque toute session non révoquée (`replaced`), puis insère la nouvelle.
   - Un compte sans pseudo ne crée ni ne rejoint de partie (`403 pseudo_requis`).
2. **[T] L'unicité du pseudo ne passe que par `pseudo_claim`.**
   - Choisir un pseudo, c'est insérer `sha256(lower(pseudo))` dans `pseudo_claim` et le poser sur
     le compte, dans une même transaction. Un conflit de clé donne `pseudo_indisponible`, y compris
     entre deux joueurs qui valident en même temps.
   - La casse est ignorée par `lower()` : le jeu de caractères est ASCII, il n'y a donc pas de
     normalisation Unicode à choisir.
   - Le filtre de grossièretés se joue avant, dans la couche de services.
3. **[T] L'immuabilité est tenue par la base**, par le déclencheur ci-dessus. Une route, un script
   d'administration et une migration y sont soumis de la même façon.
4. **[T] Les noms.** La table est `account` et sa clé étrangère `account_id`, comme dans l'ADR 03.
   `user` est un mot réservé de PostgreSQL. Les autres colonnes d'`auth_identity` sont celles du
   cadrage. Le cadrage §12.1 disait `user_id` : le mainteneur a choisi, le 5 décembre 2026, de
   l'amender (`documents/refonte/04-adr-authentification.md`, contradiction 3 ; chantier 9).

### La suppression, de bout en bout

5. **[T] Un seul service, `supprimer_compte(account_id)`, en une transaction**, appelé par les deux
   entrées :
   1. Verrou du compte. S'il a une participation active, verrou de la partie (ADR 03), puis
      **départ définitif** par la fonction du §4.4 : couleur libérée, sortie du classement. Ses
      tuiles se libèrent ensuite, par lots, hors de cette transaction (cadrage §12.2).
   2. Les lots de positions de ses participations (`position_batch`) sont supprimés tout de suite.
      Des trajets bruts détachés du compte restent des trajets : un domicile s'y lit.
   3. Dans ses lignes d'instantané (`game_result`), le pseudo passe à NULL, affiché « Joueur
      supprimé » (§12.2, story 56).
   4. `player_game.account_id` passe à NULL. Les `capture_event` restent, rattachés à une
      participation sans compte : ils sont anonymes, et les scores des autres tiennent. Ils ne
      font plus posséder aucune tuile : les événements de neutralisation qui suivent l'étape 1,
      écrits au même journal, rendent ses hexagones libres, comme à tout départ définitif.
   5. `DELETE FROM account`. `auth_identity` (le `sub`) et `auth_session` partent en cascade.

   **Ce qui survit** :
   - `pseudo_claim` : une empreinte, sans texte ni compte, qui empêche de reprendre le pseudo. La
     politique de confidentialité l'annonce, comme raison légitime de conservation.
   - Les journaux du serveur, effacés par la purge à 30 jours (étude 04, ADR 14), et les archives
     WAL-G, gardées 7 jours et prolongées par les instantanés de la Storage Box (ADR 03 ; cadrage
     §12.3). L'UUID du compte n'y renvoie plus à rien : ni `sub`, ni pseudo.
6. **[T] Dans l'app** (Menu, Paramètres, « Ce compte », saisie de « supprimer », spec UX §8.3) :
   - le C# demande au relais `SupprimerCompte` ; `:capture` envoie `DELETE /v1/compte` avec son
     jeton d'accès (ADR 11) ;
   - sur 204, `:capture` arrête la capture et efface le fichier du jeton. Le plugin appelle
     `clearCredentialState()` et efface l'adresse Google gardée sur le téléphone. Le C# revient à
     l'écran Connexion, avec « Ton compte a été supprimé. » ;
   - un 401 (compte déjà supprimé, session morte) mène au même nettoyage local ;
   - une erreur réseau ne change rien : l'erreur s'affiche et le joueur réessaie.
7. **[T] Sur le web, la page se connecte à Google**, sur `https://arpendo.fr/suppression-du-compte`
   (ADR 06) :
   - la page reste statique, servie par `caddy`. Le joueur tape d'abord « supprimer », comme dans
     l'app, puis le bouton Google Identity Services apparaît. Il est initialisé avec le client Web
     et un nonce obtenu par `POST /v1/auth/nonce` ;
   - le jeton reçu part à `POST /v1/compte/suppression-web`, qui passe par le même vérificateur
     (ADR 08), puis par le même service ;
   - **le site `arpendo.fr` de `caddy` relaie ces deux chemins vers l'`api`** : la page et l'api
     sont de même origine, sans CORS (PRD #4 : « Pas de CORS ») ;
   - réponses affichées : 204, « Ton compte Arpendo a été supprimé. » ; 404, « Aucun compte
     Arpendo n'est lié à ce compte Google. » ;
   - la suppression web ignore `banned` : le droit à l'effacement vaut aussi pour un compte banni,
     qui ne peut plus ouvrir l'app (spec UX §4) ;
   - le téléphone du joueur, s'il tourne encore, reçoit un 401 à son rafraîchissement suivant :
     c'est la session perdue de l'ADR 11.

   **Pourquoi pas une adresse e-mail.** Le serveur ne garde aucune adresse. Le mainteneur ne
   pourrait donc pas savoir si l'auteur d'une demande possède le compte visé, et un joueur pourrait
   faire supprimer celui d'un autre. La connexion Google prouve la possession sans rien conserver.
   Il ne faut pas simplifier une vérification à une frontière de confiance.

## Conséquences

- **L'ADR backend-06 (décision 4) a été corrigé le 5 décembre 2026.** Sa page « décrivait le
  chemin », ce que Google Play ne tient pas pour une voie de demande. Les fichiers de la page
  restent servis tels quels, mais elle porte le bouton Google et deux chemins relayés. L'ADR 07
  (ligne du Caddyfile) suit.
- **Le mainteneur a deux gestes à faire.** Ajouter `https://arpendo.fr` aux « Authorized JavaScript
  origins » du client Web. Autoriser, dans la politique de sécurité du contenu de la page, le
  script et le cadre de Google Identity Services ; la liste exacte se relève à l'implémentation.
  Le guide `documents/setup/google-oauth.md` les gagne.
- **Le texte de la modale de suppression** (spec UX §8.3 : « effacées sous 30 jours ») et la
  story 33 sont à réécrire au chantier 9 : l'effacement est immédiat.
- **Un banni peut contourner son bannissement** en supprimant son compte puis en se reconnectant.
  Le risque est accepté (ADR 12).

## Sources (lues le 5 décembre 2026)

- Google Play, « Understanding Google Play's app account deletion requirements » :
  https://support.google.com/googleplay/android-developer/answer/13327111.
- Google Identity Services, champ `nonce` de `google.accounts.id.initialize` :
  https://developers.google.com/identity/gsi/web/reference/js-reference. Origines JavaScript
  autorisées : https://developers.google.com/identity/gsi/web/guides/get-google-api-clientid.
- Cadrage §4.4, §5.1, §12.1, §12.2, §12.4 ; spec UX §4.1, §8 et §8.3 ; PRD #4, stories 30, 33, 56
  et 121 ; ADR backend-03 et backend-06.
