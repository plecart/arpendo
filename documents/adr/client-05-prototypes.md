# ADR client-05 — Les deux prototypes : le client SSE et la saisie de texte

**Statut : Accepté** le 7 décembre 2026 · proposé le 6 décembre 2026 · chantier 8 · voie T, sauf l'aspect d'un éventuel second
repli de saisie (voie V, différée à son déclenchement).

**Corrigé le** 13 décembre 2026 : statut « Accepté sous réserve du contrat Mapbox » devenu
« Accepté ». La réserve est levée par l'essai 3, en IL2CPP ARM64 sur le Nothing Phone (1) du
mainteneur (`documents/refonte/essais/COMPTE-RENDU-TELEPHONE.md`, `documents/adr/LISEZMOI.md`). Les
deux prototypes restent dus (#157, #158) : ils demandent un serveur, une authentification ou un
relais qui n'existent pas encore.

**Corrigé le** 20 décembre 2026 : le prototype 1 est fait (#157, PR #178). Le candidat (a),
`UnityWebRequest` en HTTP/2, est retenu : aucune mesure ne fait passer au suivant. Sur le Nothing
Phone, la connexion longue a tenu 47 min en Wi-Fi et 40 min en 4G sans coupure imprévue, et une
seule bascule Wi-Fi → 4G réelle a été provoquée — 23 coupures sur l'émulateur, aucun événement
perdu ni appliqué deux fois. Les 60 min et les bascules réelles se confirment pendant l'essai de
72 h (« Conséquences »). Le seuil « Coût » se lit hors du premier événement d'une connexion à
froid : celui-ci coûte 1,7 à 3,1 ms de thread principal (parseur et distribution, quel que soit
le transport, donc sans repli qui le change), les suivants moins de 0,5 ms. Ces trois écarts sont
le choix du mainteneur, le 20 décembre 2026, en retenant (a). Relevés : plan de test de la PR
#178.

## Contexte

- **Étude 04, décision 1** : flux poussé en SSE, curseur `game_event`, reprise par
  `Last-Event-ID`, battement de cœur en commentaire toutes les 15 à 30 s, repli sur
  l'interrogation au même curseur. Sa question 3 : le comportement de `DownloadHandlerScript` sous
  Android et IL2CPP (« morceaux coupés, coupure au passage en arrière-plan ») « n'a pas été
  vérifié. À prototyper ».
- **Étude 03, §3** : « la saisie Android à prototyper d'abord, avec UGUI en repli pour les seuls
  champs ». Les champs sont le pseudo (spec UX §4) et le code de partie (§5).
- **Faits relevés le 6 décembre 2026** (fiche `chantier-8-sources-sse-saisie.md`) :
  - **`DownloadHandlerScript.ReceiveData`** : appelé pendant le téléchargement, sur le thread
    principal, une fois par image, avec les paquets de l'image fusionnés. Son tampon préalloué
    borne les octets par appel. Retourner `false` abandonne la requête.
  - **`UnityWebRequest.timeout`** vaut 0 par défaut, soit aucun délai. La doc ne dit pas s'il
    mesure une durée totale ou une inactivité.
  - **HTTP/2.** Depuis 6000.3, `UnityWebRequest` passe en HTTP/2 par défaut, Android compris. Un
    réglage force HTTP/1.1. Son effet sur un flux `text/event-stream` n'est pas documenté.
  - **TLS 1.3**, forum Unity d'octobre 2026, source secondaire : un employé écrit que 6000.3 ne
    gère pas TLS 1.3, et que `HttpClient` et `UnityWebRequest` partagent la même pile TLS. Un
    serveur en TLS 1.3 seul serait donc un risque.
  - **`HttpClient` sous IL2CPP Android** : la doc ne le nomme pas. Le forum signale des gels selon
    les versions.
  - **Arrière-plan** : le sort d'une requête en cours n'est pas documenté. Le clavier logiciel
    déclenche `OnApplicationFocus(false)`, pas `OnApplicationPause`.
  - **OkHttp** 5.5.1 (22 octobre 2026). Son module `okhttp-sse` est « Experimental … API is not
    considered stable ».
  - **TextField UI Toolkit sous Android.**
    - Le clavier s'ouvre seul.
    - `keyboardType`, `autoCorrection` et `hideMobileInput` existent, sans remarque détaillée.
    - `TouchScreenKeyboard.area` rend un rectangle vide sur Android : l'interface ne connaît pas
      la hauteur du clavier, et rien ne remonte le champ.
  - **Tickets** :
    - UUM-65849, caractères perdus en saisie rapide par script : Won't Fix ;
    - UUM-137164, champs morts avec un clavier Bluetooth, 6.3 comprise : ouvert ;
    - UUM-74675 et UUM-65569 : corrigés avant 6000.3.
  - **Accessibilité** : `AccessibilityRole.TextField` est ajouté en 6.3, et TalkBack l'annonce
    « edit box ». L'activation se reçoit par `AccessibilityNode.invoked`, et il faut alors donner le
    focus au champ. La hiérarchie d'accessibilité se construit à la main.

## Prototype 1 — le client SSE en C#

**Ce qu'il montre.** Une build IL2CPP ARM64 de release, sur un vrai téléphone, contre une route SSE
servie par le même Caddy que la production, avec la même configuration TLS.

**Ordre des candidats** :
- (a) `UnityWebRequest` et `DownloadHandlerScript`, en HTTP/2 puis en HTTP/1.1 forcé ;
- (b) OkHttp dans le plugin Kotlin du processus Unity, qui relaie les octets bruts au C# par
  `AndroidJavaProxy`, sans le module expérimental ;
- `HttpClient` en dernier, faute de prise en charge documentée.

Dans tous les cas, le parseur est celui du domaine (ADR client-03). Il est testé en CI sur des
coupures arbitraires : au milieu d'une ligne, au milieu d'un caractère UTF-8, en LF ou en CRLF.

| Critère | Seuil de réussite |
|---|---|
| Livraison au fil de l'eau | événement écrit par le serveur reçu par le C# en moins de 1 s au p95, rendu à 30 images/s |
| Connexion longue | 60 min sans coupure imprévue, en Wi-Fi et en 4G, battement toutes les 15 à 30 s |
| Connexion morte | détectée en moins de 45 s sans battement, reconnexion lancée |
| Reprise | 50 coupures forcées (mode avion, Wi-Fi vers 4G, redémarrage du serveur) : 0 événement perdu, 0 appliqué deux fois |
| Arrière-plan | à la pause, le flux est fermé ; à la reprise, reconnecté et rattrapé en moins de 3 s |
| TLS | poignée réussie contre la configuration de production ; TLS 1.2 reste accepté côté serveur tant que 6000.3 n'a pas TLS 1.3 |
| `timeout` | à 0, aucune coupure côté client sur 60 min. Le serveur ferme le flux à l'`exp` du jeton qui l'a ouvert (ADR backend-09) : cette fermeture est prévue, suivie d'une reconnexion par `Last-Event-ID` sans perte |
| Coût | moins de 1 ms de thread principal par événement ; mémoire stable à ±5 % sur 60 min |
| 401 | jeton redemandé par le relais (ADR backend-11), reconnexion sans perte |

**Repli.** Si (a) échoue, on passe à (b). Si les deux échouent, il reste l'interrogation au même
curseur, déjà décidée par l'étude 04 : le jeu fonctionne, avec jusqu'à 5 s de retard sur les autres
joueurs. La capture du joueur, elle, s'affiche en local par le relais IPC.

## Prototype 2 — la saisie en UI Toolkit

**Ce qu'il montre.** Les deux champs réels, sur le Nothing Phone du mainteneur avec son clavier
par défaut. Le pseudo en clavier texte. Le code en clavier adapté, sans autocorrection.

| Critère | Seuil de réussite |
|---|---|
| Exactitude | 20 saisies scriptées par téléphone (10 pseudos avec é, è, ç, ô et chiffres ; 10 codes) : 20 sur 20 identiques au texte tapé |
| Visibilité | champ jamais caché par le clavier, avec `hideMobileInput` vrai puis faux |
| Édition | coller, effacer, déplacer le curseur, sélectionner |
| Validation | la touche d'action valide ; le retour ferme le clavier sans perdre le texte |
| TalkBack | champ annoncé avec son libellé et son rôle ; double tap, puis saisie possible |
| Police système à 200 % | libellé et champ lisibles, sans troncature |
| Stabilité | aucun plantage, aucune perte de focus inattendue |

**Replis, dans l'ordre.**
1. **UGUI pour ces deux champs seulement**, `TMP_InputField`, comme l'écrit l'étude 03. Il
   cohabite avec UI Toolkit par un `EventSystem`, et repasse les mêmes critères. Une source
   secondaire signale qu'en 6000.3 la barre de saisie au-dessus du clavier ne s'affiche plus : le
   critère de visibilité le dira.
2. **Une boîte de dialogue Android native**, ouverte par le plugin Kotlin du processus Unity. Elle
   rend la chaîne au C#, avec l'IME et TalkBack natifs. Elle tient tous les critères par
   construction, mais elle ne porte pas l'identité « Relevé ». **[V]** Si on en arrive là, son
   aspect est soumis au mainteneur.

## Décision

1. **[T]** Les deux prototypes passent **avant** tout écran qui en dépend, dans les premiers PR du
   client, avec leurs critères ci-dessus inscrits au plan de test.
2. **[T]** Un critère non tenu déclenche le repli suivant. Aucun seuil ne se relâche sans
   revenir à cet ADR.
3. **[T]** Le parseur SSE et la validation des champs (longueur, alphabet du code) vivent dans le
   domaine, testés en CI. Le prototype ne teste que le transport et la plateforme.

## Conséquences

- **Les téléphones** (réponse du mainteneur, 6 décembre 2026) : un seul, un Nothing Phone. Les deux
  prototypes s'y font : il suffit pour décider du candidat et du repli. Son architecture se
  confirme par `adb shell getprop ro.product.cpu.abi`, qui doit rendre `arm64-v8a`. L'essai de
  72 h et le critère 2 du MVP (étude 04) se font aussi sur lui seul : le risque propre aux autres
  constructeurs (Xiaomi, Samsung) est accepté (réponse du mainteneur, 7 décembre 2026).
- **Côté serveur**, une route SSE minimale derrière Caddy, sans mise en tampon. Elle relève du
  chantier backend, et le prototype peut tourner contre un serveur d'essai qui la reproduit.
- **À noter pour le Caddyfile** : garder TLS 1.2 accepté. Les protocoles qu'accepte la
  configuration de production, défauts de Caddy compris, sont à vérifier.
- Contradiction : aucune.

## Sources (lues le 6 décembre 2026)

- `DownloadHandler.ReceiveData`, `DownloadHandlerScript`, `UnityWebRequest.timeout`, référence
  6000.3 : https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/networking/… ;
  nouveautés 6.3 (HTTP/2, API 25 minimum) :
  https://docs.unity.com/en-us/engine/6000.3/manual/whats-new/unity63.md.
- Forum, TLS 1.3 (secondaire) :
  https://discussions.unity.com/t/unity-tls-1-3-websocket-handshake/1739288.
- `OnApplicationPause` et `OnApplicationFocus`, référence 6000.3.
- OkHttp : https://github.com/square/okhttp/tree/master/okhttp-sse ; Maven Central, 5.5.1.
- `TextField` et `TextInputBaseField` (`hideMobileInput`, `keyboardType`, `autoCorrection`),
  `TouchScreenKeyboard.area`, saisie Android : documentation 6000.3.
- Issue Tracker : UUM-65849, UUM-137164, UUM-74675, UUM-65569 (issuetracker.unity.com, secondaire).
- `AccessibilityRole.TextField` et `AccessibilityNode.invoked`, référence 6000.3.
- `livrables/03-da-ux.md` §3 et `04-architecture-mvp.md`, décision 1 et question 3 (studio) ;
  `backend-11-client-deux-processus.md`.
- Méthode : les pages ont été lues par un outil qui en rend un résumé ; les citations sont
  rapportées, pas relues mot à mot.
