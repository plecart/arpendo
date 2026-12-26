# ADR backend-11 — La session entre les deux processus du client, et la session perdue

**Statut : Accepté** le 7 décembre 2026 · proposé le 5 décembre 2026 · voie T, sauf la notification de session perdue (V,
tranchée par le mainteneur le 5 décembre 2026) · authentification, points 5 et 6 (côté joueur). Il
relève aussi du chantier 8 (ADR du client).

**Corrigé le** 13 décembre 2026 : statut « Accepté sous réserve du contrat Mapbox » devenu
« Accepté ». La réserve est levée par l'essai 3, en IL2CPP ARM64 sur le Nothing Phone (1) du
mainteneur (`documents/refonte/essais/COMPTE-RENDU-TELEPHONE.md`, `documents/adr/LISEZMOI.md`). La
reprise après `BOOT_COMPLETED`, sans ouvrir l'app, y tient. Les deux points « À vérifier sur
appareil » de « Conséquences » restent dus : ils demandent un serveur et une authentification qui
n'existent pas encore.

**Corrigé le** 25 décembre 2026 : « Décision », point 2, disait que l'adresse Google n'est « jamais
envoyée au serveur ». Le jeton d'identité que `:capture` présente à l'`api` la porte :
`GoogleIdTokenCredential.getEmail()` est « parsed from `idToken` »
(https://developers.google.com/identity/android-credential-manager/android/reference/com/google/android/libraries/identity/googleid/GoogleIdTokenCredential,
lue le même jour). Le serveur n'en garde que le `sub` (ADR `backend-08`, « Décision », point 5). Ce
que le C# a le droit de détenir ne change pas.

## Contexte

- **Étude 04 §1.**
  - Le plugin Kotlin du **processus Unity** fait la connexion Google par Credential Manager. Il tient
    le relais IPC vers `:capture`, qui fait passer le jeton d'accès de 15 min et les réponses de
    lots.
  - Le **processus `:capture`** porte le service de premier plan, la file des lots et le jeton de
    rafraîchissement, chiffré par une clé AES du Keystore.
  - Vérification n360 : « `:capture` démarre après Google ; refresh valide renouvelé, expiré ou
    révoqué → bandeau ».
- **Essai 2** (`Arpendo-essai-unity/COMPTE-RENDU-CAPTURE.md`, lu le 5 décembre 2026). Le service
  repart seul au premier plan après `BOOT_COMPLETED`, sans qu'on ouvre l'app. Tué, il est relancé
  par le système (`START_STICKY`).
- **Android.**
  - `Messenger` sert à parler à un service d'un autre processus, et met tous les appels en file sur
    un seul fil.
  - Une clé du Keystore n'est utilisable que par « that app ». La règle vaut pour l'app, pas pour un
    processus : que `:capture` soit le seul détenteur est une règle du code, tenue par la structure.
    La classe qui garde le jeton n'existe que dans le module de `:capture`.
- **Spec UX §8.** La déconnexion et la suppression sont retirées de l'écran Jeu, pour ne pas
  laisser « un service actif avec une session morte ». Une session peut pourtant mourir de
  l'extérieur : suppression sur le web, connexion sur un autre téléphone, bannissement, expiration,
  restauration de la base. `:capture` doit donc gérer ce cas de toute façon.
- **Cadrage §10.3, spec UX §10, glossaire.** La notification permanente est le « canal d'alerte
  quand l'app est fermée ». Son texte change selon l'état. Sans `POST_NOTIFICATIONS`, seul le
  message au retour au premier plan reste.

## Décision

1. **[T] C'est `:capture` qui obtient le premier jeton.**
   1. Le C# appelle `SeConnecter()`. Le plugin demande un nonce à `:capture`, qui appelle
      `POST /v1/auth/nonce`.
   2. Le plugin lance Credential Manager : `GetSignInWithGoogleOption`, client Web, `setNonce`.
      C'est le bouton explicite de l'écran Connexion (spec UX §4). Il n'y a pas de connexion
      automatique : une session vivante n'a pas besoin de Google.
   3. Le plugin passe le jeton Google à `:capture`, qui appelle `POST /v1/auth/google`.
      `:capture` écrit le jeton de rafraîchissement (fichier temporaire, puis renommage) **avant**
      de répondre.
   4. Le plugin rend au C# le jeton d'accès et le compte.

   Le jeton Google traverse un seul IPC, en Kotlin. Le C# ne le voit jamais. **Toutes les routes
   `/v1/auth/*` sont appelées par `:capture`, et par lui seul.**
2. **[T] Ce que le C# a le droit de détenir** :
   - le jeton d'accès, en mémoire seulement : ni `PlayerPrefs`, ni disque, ni journal, ni fil
     Sentry ;
   - l'identifiant et le pseudo du compte ;
   - l'adresse Google des Paramètres (story 31). Elle est lue dans le résultat de Credential
     Manager et gardée dans le stockage privé du processus Unity. Le C# ne l'envoie jamais au
     serveur ; le jeton Google la porte jusqu'à lui, et il ne la garde pas. Elle est effacée du
     téléphone à la déconnexion et à la suppression.

   Ni le jeton Google, ni le jeton de rafraîchissement.
3. **[T] Le relais**, par `Messenger` :

   | Appel du C# | Ce que fait `:capture` | Réponses |
   |---|---|---|
   | `SeConnecter()` | Décision 1 | `SessionOuverte` · `Annule` · `Echec(code)` |
   | `JetonAcces(forcer)` | Rend le jeton en mémoire s'il lui reste plus de 60 s, ou plus du quart de sa durée de vie si ce quart est plus court, et que `forcer` est faux. Sinon, il rafraîchit | `Jeton(valeur, exp)` · `AucuneSession` · `SessionPerdue(raison)` · `Reseau` |
   | `SeDeconnecter()` | `POST /v1/auth/logout`, arrêt de la capture, effacement du fichier. Le plugin appelle `clearCredentialState()` | `Fait` |
   | `SupprimerCompte()` | `DELETE /v1/compte` (ADR 10), puis la même chose | `Fait` · `Echec(code)` |

   - **Un seul rafraîchissement à la fois**, partagé entre le C# et l'envoi des lots (verrou dans
     `:capture`). Deux processus ne rafraîchissent jamais, comme le veut l'étude 04.
   - **Le C# sur un 401** redemande `JetonAcces(forcer: true)`, puis rejoue la requête une fois. Sur
     `SessionPerdue`, il affiche le bandeau.
4. **[T] Seul un 401 ou un 403 de la route de rafraîchissement met fin à une session.**

   | Réponse | Effet sur la session |
   |---|---|
   | 200 | Nouveau jeton d'accès |
   | 401, ou 403 `compte_banni` | Session perdue : le fichier est effacé, la raison est gardée |
   | 429 | Attente de `Retry-After`, session gardée |
   | 5xx, délai dépassé, pas de réseau | Espacement de 1 s à 30 s (story 73), session gardée |
   | 426 | Pas une perte de session : c'est la voie du contrôle de version |
5. **[T] Le stockage.**
   - **Clé** : AES-256-GCM générée dans `AndroidKeyStore`, sans exigence d'authentification de
     l'utilisateur. La capture doit pouvoir rafraîchir téléphone verrouillé, dans une poche. Pas de
     StrongBox : on ne déchiffre qu'une fois par démarrage du processus.
   - **Fichier** : dans `noBackupFilesDir`, toujours exclu de la sauvegarde. Un nouveau téléphone
     demande une nouvelle connexion.
6. **[T] Quand `:capture` est tué puis relancé** (`START_STICKY`, `BOOT_COMPLETED`) :
   - le magasin lit et déchiffre le fichier au démarrage du processus. Le jeton d'accès, gardé en
     mémoire seulement, est perdu : le premier lot déclenche un rafraîchissement ;
   - si Unity tourne, son lien `Messenger` casse. Le plugin se relie (`BIND_AUTO_CREATE`), et le C#
     garde son jeton : un JWT reste valable jusqu'à son `exp`, sans état serveur ;
   - un déchiffrement qui échoue (fichier abîmé, clé perdue) est une session perdue, de raison
     `stockage`.
7. **[T] Comment le joueur apprend qu'il a perdu sa session.** Sept causes :

   | Cause | Signal reçu par le téléphone | Message |
   |---|---|---|
   | Connexion sur un autre téléphone | 401 `session_remplacee` | « Ton compte est connecté sur un autre téléphone. » |
   | Compte supprimé depuis le web | 401 `session_inconnue` | Générique |
   | Compte banni | 403 `compte_banni` | Modale de la spec UX §4 |
   | 90 jours sans rafraîchissement | 401 `session_expiree` | Générique |
   | Base restaurée avant la session (ADR 09) | 401 `session_inconnue` | Générique |
   | Fichier ou clé perdus | Au démarrage de `:capture` | Générique |
   | Déconnexion volontaire | — | Aucun : c'est l'action du joueur |

   - **App ouverte** : un bandeau, « Capture interrompue : reconnecte-toi. », avec l'action « Se
     connecter ».
   - **App fermée [V, tranché par le mainteneur le 5 décembre 2026]** : la notification permanente
     prend un nouvel état, « Session expirée : ouvre Arpendo pour reprendre. ». Elle **reste
     affichée** après
     l'arrêt de la capture (`stopForeground(STOP_FOREGROUND_DETACH)`) et devient balayable. Un tap
     ouvre l'app.
   - **Sans `POST_NOTIFICATIONS`**, seul le bandeau reste, à l'ouverture suivante (cadrage §10.3).

   Ce nouvel état s'ajoute aux tables de la spec UX §2.4 et §10.2, qui partagent la même table de
   vérité. Le texte est une proposition pour le chantier 9.

## Conséquences

- **Le plugin Kotlin du processus Unity** porte Credential Manager et le relais. Celui de
  `:capture` porte le client HTTP des routes `/v1/auth/*` et le magasin du jeton, en plus de la
  capture.
- **Un téléphone remplacé ou une session morte arrête la capture.** Les positions de la file sont
  abandonnées : sans session, elles ne seront jamais acceptées.
- **À vérifier sur appareil** :
  - la notification détachée reste affichée après la destruction du service. Ce point a été lu dans
    un résumé de la page de référence de `Service`, pas dans son texte ;
  - le déchiffrement juste après `BOOT_COMPLETED`, téléphone verrouillé.

## Sources (lues le 5 décembre 2026)

- Android, services liés et `Messenger` :
  https://developer.android.com/develop/background-work/services/bound-services.
- Android Keystore : https://developer.android.com/privacy-and-security/keystore. Exemple « AES
  key for encryption/decryption in GCM mode » :
  https://developer.android.com/reference/android/security/keystore/KeyGenParameterSpec.
- Auto Backup : https://developer.android.com/identity/data/autobackup.
- `STOP_FOREGROUND_DETACH` : https://developer.android.com/reference/android/app/Service, lu en
  résumé seulement.
- Credential Manager (`GetSignInWithGoogleOption`, `setNonce`, `clearCredentialState`) :
  https://developer.android.com/identity/sign-in/credential-manager-siwg-implementation.
- `livrables/04-architecture-mvp.md` §1 et §4 ; cadrage §10.3 ; spec UX §2.1, §4, §8 et §10 ;
  glossaire, « Notification permanente ».
