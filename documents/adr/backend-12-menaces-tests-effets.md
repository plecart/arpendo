# ADR backend-12 — Menaces retenues, tests sans Google, effets sur le PRD et les issues

**Statut : Accepté** le 7 décembre 2026 · proposé le 5 décembre 2026 · voie T · authentification, points 8, 9 et 10. Les issues ne
sont pas modifiées ici : le chantier 9 les amende.

**Corrigé le** 25 décembre 2026 : la ligne de la story 31 disait l'adresse Google « jamais envoyée au
serveur » ; le jeton d'identité la porte jusqu'à lui (ADR `backend-11`, « Corrigé le » du même jour).

**Corrigé le** 2 janvier 2027 : la ligne de la story 32 citait le lien web de suppression des Paramètres, retiré (spec UX
§8).

## Contexte

Le mainteneur veut « un petit jeu entre amis, pas de sécurité avancée », sans rogner la sécurité de
base. L'étude 02 écarte toute sécurité avancée contre la triche. Le PRD veut des tests
déterministes, avec l'horloge et l'aléa injectés et les services externes doublés. Ces tests ne
re-prouvent pas une fonction native de la plateforme (PRD #4, « Décisions de test »).

## Décision

### Menaces, à la mesure d'un jeu entre amis

| Menace | Sort | Parade |
|---|---|---|
| Jeton Google d'une autre app présenté au serveur | Retenue | `aud` égal au client Web (ADR 08) |
| Jeton Google rejoué dans l'heure où il vaut | Retenue | Nonce émis par le serveur, à usage unique, valable 10 min |
| Jeton d'accès forgé | Retenue | HS256, clé de 256 bits, algorithme imposé |
| Jeton de rafraîchissement volé hors du téléphone : sauvegarde, journal, Sentry, base, archive WAL | Retenue | Clé du Keystore, `noBackupFilesDir`, jamais journalisé, seule l'empreinte en base |
| Jeton de rafraîchissement volé sur un téléphone rooté ou infecté | **Acceptée** | La rotation n'y changerait rien : le voleur lirait aussi le jeton suivant. Reconnexion du joueur ou script de révocation |
| Jeton de rafraîchissement utilisé en même temps par un voleur | **Acceptée, non détectée** | C'est ce que la rotation aurait vu. Le voleur joue à la place du joueur |
| Jeton d'accès volé (C#, journal) | Réduite | 15 min de vie, jamais journalisé, révoqué avec sa session |
| Force brute ou abus des routes | Retenue | Débits par IP et par compte (ADR 09) |
| Suppression du compte d'un autre | Retenue | Connexion Google exigée, dans l'app comme sur le web |
| Reprise du pseudo d'un compte supprimé | Retenue | Empreinte gardée dans `pseudo_claim` |
| Bannissement contourné par suppression puis reconnexion | **Acceptée** | Si le cas arrive : garder l'empreinte du `sub` banni |
| Interception TLS (proxy, autorité de certification ajoutée) | **Acceptée** | TLS du système, sans épinglage de certificat |
| Position falsifiée, téléphone rooté pour tricher | **Acceptée** | Étude 02 ; `isMock` est lu |
| Fuite de la clé de signature | Réduite | Changer la clé et redémarrer, sans perdre aucune session |

### Ce qui se teste sans Google

**Côté serveur**, sur la CI comme sur le poste :
- **Le vérificateur.** Il reçoit sa source de clés en paramètre. Les tests génèrent une clé RSA
  (`cryptography`), en publient le JWKS et forgent des jetons.
  - Un test paramétré couvre les onze formes refusées : les sept contrôles de l'ADR 08, `alg: none`,
    un jeton signé en HS256 avec la clé publique comme secret, un `kid` inconnu, une signature
    altérée. Toutes rendent `401 id_token_invalide`.
  - La forme acceptée crée le compte une fois. Une seconde connexion retrouve le même compte,
    ouvre une nouvelle session et révoque l'ancienne.
- **Le nonce** : inconnu, déjà consommé, expiré (horloge injectée).
- **Les sessions** :
  - expiration glissante (horloge injectée) ;
  - `replaced` et `logout` ;
  - `banned`, refusé sur chaque route ;
  - cascade de la suppression ;
  - jeton d'accès expiré, signé avec une autre clé, ou d'algorithme changé.
- **Le pseudo** :
  - format et filtre ;
  - unicité sans la casse ;
  - deux validations concurrentes du même pseudo ;
  - un `UPDATE` direct refusé par le déclencheur ;
  - réemploi refusé après une suppression.
- **La suppression** : départ définitif d'une participation active, positions supprimées,
  instantanés anonymes, captures gardées, `sub` et sessions effacés, empreinte du pseudo gardée.
- **Aucune porte dérobée.** Un test parcourt les routes de l'application. Chaque route `/v1` qui
  n'est pas dans la liste des routes anonymes doit dépendre de l'authentification. Sans jeton,
  chacune rend 401 ; le test « non-participant → 403 » de l'étude 04 s'y ajoute. Il n'existe
  aucune route de connexion autre que Google, même en développement.
- **Les débits** : 429 avec `Retry-After` sur les routes limitées.

**Côté client** :
- **Tests Kotlin sur la JVM, avec un faux serveur HTTP.**
  - La classification des réponses (ADR 11, décision 4).
  - Un seul rafraîchissement sous des demandes concurrentes.
  - Le fichier écrit avant la réponse.
  - Le magasin du jeton, avec un chiffrement factice.
- **Tests instrumentés sur l'émulateur.**
  - L'aller-retour par le Keystore.
  - `:capture` tué puis relié de nouveau.
  - Un redémarrage suivi d'un rafraîchissement sans Unity : le protocole de l'essai 2.
- **Tests C# en mode Edit, sur un faux relais** : un 401, puis un jeton forcé, une seule nouvelle
  tentative, puis le bandeau.

**Ce qui ne se vérifie qu'avec Google ou sur un appareil** :
- **La vraie connexion par Credential Manager**, avec un compte de test et l'empreinte de debug.
  Un émulateur doté de Google Play devrait suffire, ce qui n'a pas été essayé. L'empreinte de Play
  App Signing, elle, ne se vérifie qu'avec une build installée depuis la piste interne.
- **Le Keystore et la mort des processus sur le Nothing Phone du mainteneur**, pendant l'essai de
  72 h (étude 04 §5). Le risque propre aux autres constructeurs (Xiaomi, Samsung) est accepté
  (réponse du mainteneur, 7 décembre 2026).
- **L'essai à jetons courts.** L'api tourne sur le poste avec `AUTH_ACCESS_TOKEN_TTL_SECONDS=60` et
  `AUTH_REFRESH_IDLE_SECONDS=600`.
  - La capture doit tenir 24 h avec un jeton d'accès d'une minute. Le seuil de rafraîchissement
    (ADR 11) et le débit du rafraîchissement (ADR 09) suivent la durée du jeton : pas de 429.
  - Après 10 min sans réseau, la session expire. La notification et le bandeau doivent apparaître.
- **La notification détachée sur Android 13 et plus**, sur le Nothing Phone du mainteneur.
- **La page web**, une fois l'origine `https://arpendo.fr` autorisée sur le client Web.

### Effet sur le PRD (#4, stories 23 à 34)

| Story | Effet |
|---|---|
| 23 | Inchangée |
| 24 | Précisée : colonnes `provider` et `provider_user_id`, clé `account_id`, et rien d'autre de Google |
| 25 | Précisée : cache de 1 h, relecture sur `kid` inconnu, nonce, sept contrôles |
| 26 | **Réécrite.** Pas de rotation (étude 04, décision 2), expiration glissante, `:capture` seul détenteur, compensations de l'ADR 09 |
| 27 | Précisée : `banned` vérifié à la connexion, au rafraîchissement et à chaque requête (403) |
| 28 | Précisée : vérification de disponibilité authentifiée, 30/min par compte, codes de l'ADR 09 |
| 29 | Inchangée |
| 30 | Précisée : « jamais libéré » est tenu par une empreinte, sans le texte |
| 31 | Précisée : l'adresse Google est affichée et gardée sur le téléphone ; le serveur la reçoit dans le jeton Google et ne la garde pas |
| 32 | Précisée : la déconnexion révoque la session et appelle `clearCredentialState()` ; la page web de suppression demande la connexion Google |
| 33 | **Réécrite.** Effacement immédiat, pas à 30 jours (étude 04, décision 5) ; positions supprimées, captures gardées anonymes |
| 34 | Inchangée |

Hors de la plage :
- **La story 121** reçoit son mécanisme, laissé ouvert jusqu'ici : la connexion Google sur la page.
- **Les « Décisions d'implémentation »** (« rotation et détection de réutilisation ») et les
  « Décisions de test » (« authentification (rotation, détection de réutilisation, compte
  banni) ») suivent la story 26.
- **Deux comportements n'ont pas de story** : la session perdue (ADR 11) et la session unique par
  compte (ADR 09). Ils entrent dans l'issue d'authentification que le chantier 9 découpera.

### Effet sur les issues ouvertes

Ce tableau ne dit que l'effet de l'authentification. Une issue reçoit aussi les retouches des
autres ADR, chacun dans sa portée.

| Issue | Effet |
|---|---|
| #80 jeton Mapbox | Attend l'issue d'authentification, qui n'existe pas encore. « 401 sans session » tient. Le débit par compte est posé par une dépendance de route (ADR 09) |
| #49 rotation et contrôle d'accès | Reçoit `AUTH_ACCESS_TOKEN_KEY` : on la tourne en redémarrant, et les jetons d'accès se renouvellent seuls. Reçoit aussi le test « chaque route `/v1` non anonyme rend 401 sans jeton » |
| #92 coordonnées dans les journaux | « Aucun secret » couvre les jetons : ni `Authorization`, ni `id_token`, ni `refresh_token` au journal |
| #31 Google Play | Data safety : création de compte, identifiant d'utilisateur (`sub`). URL de suppression : la page connectée à Google (ADR 10) |
| #47 déploiement | Le Caddyfile relaie `/v1/auth/nonce` et `/v1/compte/suppression-web` sur `arpendo.fr` |
| #48 restauration | La procédure dit qu'une restauration perd les sessions créées après l'instant visé |
| #36, #37, #39 | Inchangées |

## Conséquences

- **L'issue d'authentification est à découper depuis le PRD par le chantier 9.** Elle porte les
  ADR 08 à 11. Elle reste une zone sensible : arrêt humain avant commit (PRD #4).
- **Le risque « session perdue sans bruit » devient mesurable** : la ligne de journal, l'événement
  Sentry et le compte des sessions de l'ADR 09.

## Sources

- PRD #4 (`gh issue view 4`), issues #31, #36, #48, #49, #80 et #92 : lus le 5 décembre 2026.
- ADR backend-08 à 11 ; `livrables/04-architecture-mvp.md` §4 et §5 ; `livrables/02-game-design.md`.
