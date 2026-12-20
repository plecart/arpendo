# Mise en place du SSO Google

À faire **avant** de coder le domaine *Compte & identité*. Sans les identifiants ci-dessous,
l'écran Connexion (spec UX §4) ne peut ni être développé ni testé.

Référence produit : cadrage §12.1 (authentification), §12.2 (suppression de compte).

---

## Le piège à connaître avant de commencer

**Il faut DEUX identifiants clients, pas un.** C'est l'erreur qui coûte le plus de temps sur
Android :

| Client | Rôle | Qui s'en sert |
|---|---|---|
| **Android** | Autorise l'app signée à lancer le flux de connexion | Le SDK Google sur le téléphone |
| **Web** | Détermine le `aud` du jeton d'identité, donc ce que le backend vérifie | `serverClientId` côté app **et** l'api FastAPI |

L'app est Android, mais **c'est le client Web que le backend valide**. Créer uniquement le client
Android donne un jeton que le serveur refusera, avec un message qui ne dit pas pourquoi.

---

## 1. Projet Google Cloud

1. Ouvrir <https://console.cloud.google.com/> → **Nouveau projet** → nom `Arpendo`.
2. Menu **API et services** → **Écran de consentement OAuth**.
3. Type **Externe**. Renseigner : nom de l'app `Arpendo`, e-mail d'assistance, e-mail du
   développeur.
4. **Champs d'application** : ajouter `openid`, `.../auth/userinfo.email`,
   `.../auth/userinfo.profile`. **Rien d'autre.** Chaque champ supplémentaire est une donnée
   personnelle de plus à justifier au RGPD (cadrage §12.3) et rallonge la validation Google.
5. **Utilisateurs test** : ajouter ton compte. Tant que l'app n'est pas publiée, seuls ces
   comptes peuvent se connecter.

## 2. Empreinte SHA-1 de la clé de debug

Nécessaire pour créer le client Android. Depuis la racine du projet :

```
keytool -list -v -keystore ~/.android/debug.keystore -alias androiddebugkey -storepass android -keypass android
```

Relever la ligne `SHA1:`. Cette clé est générée par Android Studio et **n'est pas un secret** —
elle est identique sur toutes les machines de dev, ce qui est justement le problème qu'elle
n'a pas à résoudre.

## 3. Les deux clients

**API et services → Identifiants → Créer des identifiants → ID client OAuth.**

**a. Client Android**
- Type : *Android*
- Nom du package : `com.arpendo.game`
- Empreinte SHA-1 : celle de l'étape 2

**b. Client Web**
- Type : *Application Web*
- Nom : `Arpendo — backend`
- Aucune URI de redirection n'est nécessaire : le backend ne fait que **vérifier** un jeton,
  il n'exécute pas de flux de redirection.

## 4. Reporter dans `.env`

```
GOOGLE_WEB_CLIENT_ID=<client Web>.apps.googleusercontent.com
```

Seul l'identifiant du client **Web** entre dans `.env`. L'api le lit comme l'`aud` attendu, et la
build du client l'inscrit dans l'app comme `serverClientId` de Credential Manager
(`client/README.md`, « Build »). Le client **Android** ne se reporte nulle part : Google le
reconnaît au nom du package et à l'empreinte de la clé qui signe l'app.

## 5. Ce que le backend vérifie

L'api valide le jeton d'identité Google par **sept** contrôles, tous bloquants (ADR `backend-08`,
décision 3 ; `api/src/arpendo_api/domains/compte/google.py`). En omettre un transforme
l'authentification en décoration :

| # | Contrôle | Règle |
|---|---|---|
| 1 | Signature | Clé du `kid`, parmi les clés publiques de Google ; `RS256` seul, donc `none` et `HS256` sont refusés |
| 2 | `aud` | Égal à `GOOGLE_WEB_CLIENT_ID`, chaîne exacte — sans lui, un jeton émis pour **n'importe quelle autre application Google** passerait |
| 3 | `iss` | `https://accounts.google.com` ou `accounts.google.com` |
| 4 | `exp` | Non dépassé, avec 30 s de tolérance d'horloge |
| 5 | `iat` | Présent |
| 6 | `sub` | De 1 à 255 caractères ASCII |
| 7 | `nonce` | Émis par l'api il y a moins de 10 min, jamais consommé ; il est consommé ici |

Un refus, quel qu'il soit, rend la même réponse, `401 {"detail": {"code": "id_token_invalide"}}` ;
sa raison va au journal du serveur, jamais le jeton.

**Le nonce est émis par le serveur.** Le client le demande à `POST /v1/auth/nonce` juste avant la
connexion, et le passe à Credential Manager (`setNonce`), qui le recopie dans le jeton : un jeton
volé ne se rejoue pas. Il vit en mémoire, 10 000 au plus ; un redémarrage de l'api entre le nonce et
la connexion fait échouer celle-ci, et le client la relance.

**Les clés sont gardées une heure**, sous le `max-age` que Google annonce ; un `kid` inconnu les
fait relire, au plus une fois toutes les 30 s. Leur lecture est bloquante : **la vérification
tourne dans le pool de fils**, jamais dans la boucle de l'api, qui sert aussi les flux SSE. Une
panne de Google empêche une nouvelle connexion, jamais un rafraîchissement.

---

## Avant la publication

⚠️ **Play App Signing re-signe l'application** (cadrage §13.11). L'APK livré aux joueurs n'est
donc **pas** signé avec ta clé, et l'empreinte SHA-1 de l'étape 2 ne correspondra plus.

Il faut, avant la première publication : récupérer l'empreinte SHA-1 du certificat de signature
d'application dans **Play Console → Configuration → Intégrité de l'application**, et l'ajouter
comme **seconde empreinte** au client Android. Oublier cette étape donne une app où la connexion
marche en debug et échoue chez tous les testeurs.

Rappel du cadrage §13.10 : **2FA obligatoire** sur le compte Google Cloud comme sur la Play
Console, et codes de récupération stockés hors ligne.
