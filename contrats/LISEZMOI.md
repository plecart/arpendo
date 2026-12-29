# Contrats

Les tables que plusieurs codes du dépôt appliquent chacun de leur côté (ADR `client-03`,
« Décision », point 4 ; ADR `client-06`, « Décision », point 4). Chaque code garde ses propres
valeurs et ne lit jamais la table : l'image d'`api` ne contient pas ce dossier, et le client ne lit
aucun fichier du dépôt sur le téléphone. Ce sont leurs suites de tests qui la lisent, et une table
qui contredit un code rougit chez lui.

## Forme d'une table

Un fichier JSON par contrat, en UTF-8, sous l'une de deux formes.

**Une table de cas** :

- `cas` : la liste des cas, chacun avec un `nom` stable et unique, qui nomme le test de chaque côté,
  une `entree` et la `sortie` attendue ;
- d'autres clés de premier niveau pour les valeurs que le contrat fixe hors de ses cas.

Chaque suite épingle le **nombre** de cas, et rougit sur une table absente ou vide : un cas retiré
doit se voir des deux côtés, pas seulement un cas altéré.

**Une table de constantes** : des clés de premier niveau, chacune un groupe de constantes, sans
`cas`. Un groupe est une liste de noms, un objet de paires nom → valeur, ou une seule chaîne. Chaque
lecteur compare, pour chaque groupe qu'il lit, l'**ensemble** de la table à celui de son code —
celui des noms pour une liste, celui des paires pour un objet —, égalité dans les deux sens, et
épingle le **nombre** du groupe : un nom renommé ou retiré d'un seul côté rougit, une valeur
changée d'un seul côté aussi, et un nom retiré de tous les côtés aussi. Une chaîne se compare par
égalité.

Un objet de **signatures** a pour valeurs des listes : nom d'une méthode → types Java de ses
paramètres, dans l'ordre, sous leur nom simple (`String`, `long`, `double`, `boolean`, `Activity`,
`Rappel`, `RappelDeCapture`).
Deux signatures sont égales si leurs listes le sont, ordre compris : un paramètre ajouté, retiré,
retypé ou déplacé d'un seul côté rougit, si les deux paramètres déplacés n'ont pas le même type. Un
constructeur s'y nomme `<init>`, comme dans JNI.

## Les tables

| Table | Ce qu'elle épingle | Qui la lit |
|---|---|---|
| `filtrage-sentry.json` | Les bornes du filtrage des événements Sentry : chaque atome des quatre motifs — jeton porteur, suite de décimales fines, décimale nommée, adresse e-mail — de chaque côté de son seuil (dénombrement dans `test_sentry.py`), degré et règle de la paire ; et `marqueur` | pytest, sur `scrub` (`api/tests/test_sentry.py`) ; `dotnet test`, sur `FiltrageSentry.Assainir` (`client/dotnet/Domaine.Tests/Depot/FiltrageSentryContratTests.cs`) |
| `pont.json` | Les constantes que `Capture`, `Pont` et le C# se passent en chaînes (ADR `client-06`, « Décision », point 4 ; ADR `backend-11`, « Décision », points 3, 6 et 7). Le relais : `messages`, objet des vingt-six natures d'un message, nom → `Message.what` — onze demandes de `Pont`, préfixées `demande_`, de 1 à 11, dont celles de la capture à partir de 6, neuf réponses de `:capture`, de 101 à 109, et six événements qu'elle envoie sans demande à son abonné, de 201 à 206, sous `Message.arg1` nul ; `cles`, les vingt-trois clés de `Bundle` ; `service`, le nom complet de la classe du service, auquel `Pont` se lie par son nom. Ce que les réponses et les événements portent : `issues`, les douze noms d'issue d'un échange avec l'api, que portent `reseau` et `etat_reseau` ; `raisons`, les six raisons d'une session perdue — les cinq codes du serveur et `stockage` —, que porte `session_perdue` ; `etats_reseau`, les trois états du réseau, que porte `etat_reseau` ; `raisons_arret`, les quatre raisons d'une capture qui s'arrête d'elle-même, que porte `capture_arretee` ; `codes`, les quatre codes d'un `echec` que `:capture` rend lui-même ; `codes_pont`, les trois que `Pont` rend lui-même — les codes du serveur passent, eux, tels quels. Ce que le C# appelle : `classes`, objet des noms complets de la façade et de ses deux rappels ; `methodes`, objet des signatures du constructeur de la façade et de ses dix méthodes publiques ; `rappels`, objet des signatures des neuf méthodes de `Rappel` ; `rappels_de_capture`, celles des six méthodes de `RappelDeCapture`, une par événement | le test JVM de `Capture` (`client/Assets/Plugins/Android/Capture.androidlib/src/test/kotlin/com/arpendo/capture/PontContratTest.kt`), sur `Issue`, `Session.RAISONS_DE_PERTE`, `EtatReseau`, `RaisonDArret`, `Nature`, `Cle`, `ServiceCapture` et ses codes : groupes `issues`, `raisons`, `etats_reseau`, `raisons_arret`, `messages`, `cles`, `service`, `codes` ; le test JVM de `Pont` (`client/Assets/Plugins/Android/Pont.androidlib/src/test/kotlin/com/arpendo/pont/PontContratTest.kt`), sur `Nature`, `Cle`, `SERVICE_CAPTURE`, ses codes, et par réflexion sur `Pont`, `Rappel` et `RappelDeCapture` : groupes `messages`, `cles`, `service`, `codes_pont`, `classes`, `methodes`, `rappels`, `rappels_de_capture` ; `dotnet test` (`client/dotnet/Domaine.Tests/Depot/PontContratTests.cs`), sur `IssueDEchange` et, par réflexion, sur les constantes des classes imbriquées de `NomsDuPont` (`client/Assets/Arpendo/Domaine/Compte/NomsDuPont.cs`) et les signatures de leurs `Parametres` : groupes `issues`, `raisons`, `etats_reseau`, `raisons_arret`, `codes`, `codes_pont`, `classes`, `methodes`, `rappels`, `rappels_de_capture` |
| `pseudo.json` | Le format du pseudo (décision 7 de #154 ; contrainte `CHECK` de l'ADR `backend-10`) : 3 à 16 caractères `A-Z`, `a-z`, `0-9`, `-` et `_`, chaque borne de longueur et de plage de chaque côté, et les pièges d'un motif — saut de ligne final, lettre accentuée précomposée ou décomposée, chiffre et lettre non ASCII, lettre pleine chasse, espace, emoji, signe kelvin sous la casse ignorée. Une `entree` est un pseudo, une `sortie` l'un de `valide`, `trop_court`, `trop_long`, `hors_du_jeu` ; un caractère hors du jeu l'emporte sur la longueur, qui ne se compte donc que sur de l'ASCII | pytest, sur `has_valid_format` (`api/tests/test_pseudo.py`, tout verdict autre que `valide` en `422 pseudo_format`) et sur la contrainte `CHECK` de `account.pseudo` (`api/tests/test_compte_schema.py`) ; `dotnet test`, sur `Pseudo.Valider` (`client/dotnet/Domaine.Tests/Depot/PseudoContratTests.cs`) |
| `code-partie.json` | Le code de partie de la spec UX §1.7 : `alphabet`, ses 28 caractères, et `longueur`, 6 ; la normalisation d'une saisie — majuscules, tout caractère hors de l'alphabet ignoré, chacun des huit écartés compris, coupe à 6 après le filtre. `entree`, la saisie ; `sortie`, le code | `dotnet test`, sur `CodeDePartie` (`client/dotnet/Domaine.Tests/Depot/CodeDePartieContratTests.cs`) ; pytest, sur `normalize_code` et `new_code` (`api/tests/test_invitation.py`) |
| `durees-partie.json` | Les huit durées d'une partie et leur verrou de vol (cadrage §4.2) : `verrous`, objet des durées en secondes → verrou en secondes ; « 1 mois » y vaut 30 jours | pytest, sur `STEAL_COOLDOWN_BY_DURATION` (`api/tests/test_durees.py`) et sur `create_game` (`api/tests/test_participation.py`) ; `dotnet test`, sur `DureeDePartie` (`client/dotnet/Domaine.Tests/Depot/DureesDePartieContratTests.cs`) |
| `regles-de-capture.json` | Le rejeu d'un lot de positions (cadrage §4.1 à §4.3) : capture d'une tuile neutre ou d'un joueur parti, vol et verrou de vol, positions écartées, ordre du rejeu, tuile prise par un autre joueur, plafond de vitesse et drapeau « trop rapide » | pytest, sur `replay` et sur `cell_at` pour les tuiles écrites (`api/tests/test_regles_de_capture.py`) ; `dotnet test` la lira avec #231, sans les cas de `vitesse` |

Dans `filtrage-sentry.json`, une entrée et une sortie sont des événements entiers. Un nombre sans
point ni exposant y est un entier, tout autre un flottant, comme pour `json` en Python.

Dans `regles-de-capture.json`, chaque cas porte en plus `vitesse` : vrai, le client le saute,
puisqu'il ne calcule jamais la vitesse ; faux, la sortie est la même pour un code qui l'ignore. Une
heure est en secondes depuis une origine arbitraire, une durée en secondes, une marge d'erreur en
mètres, une tuile l'index H3 en hexadécimal sans préfixe. Un joueur est un nom ; `moi` est celui
dont on rejoue le lot. L'`entree` :

- `verrou`, le verrou de vol de la partie, et `marge_max`, la marge d'erreur au-delà de laquelle une
  position est écartée ;
- `tuiles`, les tuiles possédées avant le lot : `tuile`, `proprietaire`, `parti` s'il a quitté la
  partie, `heure` de la capture ;
- `derniers_vols`, victime → heure du dernier vol que `moi` lui a fait ;
- `precedentes`, les positions déjà acceptées des lots d'avant, et `positions`, celles du lot dans
  l'ordre reçu : `heure`, `tuile`, `latitude`, `longitude`, `marge`, `simulee`. Les coordonnées sont
  celles de lieux publics.

La `sortie` : `captures`, en ordre chronologique — `tuile`, `heure`, `victime`, nulle si la tuile
était neutre ou à un joueur parti —, et `trop_rapide`.

Dans `pseudo.json` et `code-partie.json`, une entrée et une sortie sont des chaînes, dont chaque
caractère hors de l'ASCII s'écrit en échappement JSON : un « é » décomposé ou une lettre pleine
chasse ne s'y confondent pas à l'œil avec leurs voisins.
