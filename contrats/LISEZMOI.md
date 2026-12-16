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
`cas`. Chaque lecteur compare, pour chaque groupe qu'il lit, l'**ensemble** de la table à celui de
son code, égalité dans les deux sens, et épingle le **nombre** du groupe : un nom renommé ou retiré
d'un seul côté rougit, et un nom retiré de tous les côtés aussi.

## Les tables

| Table | Ce qu'elle épingle | Qui la lit |
|---|---|---|
| `filtrage-sentry.json` | Les bornes du filtrage des événements Sentry : chaque atome des trois motifs — position, jeton porteur, adresse e-mail — de chaque côté de son seuil (dénombrement dans `test_sentry.py`), degré et règle de la paire ; et `marqueur` | pytest, sur `scrub` (`api/tests/test_sentry.py`) ; `dotnet test`, sur `FiltrageSentry.Assainir` (`client/dotnet/Domaine.Tests/Depot/FiltrageSentryContratTests.cs`) |
| `pont.json` | Les constantes que `Capture`, `Pont` et le C# se passent en chaînes (ADR `client-06`, « Décision », point 4). Deux groupes pour l'heure : `issues`, les douze noms d'issue d'un échange avec l'api, que la réponse `Reseau` du relais portera de `:capture` au C# ; `raisons`, les six raisons d'une session perdue — les cinq codes du serveur et `stockage` (ADR `backend-11`, « Décision », points 6 et 7) —, que la réponse `SessionPerdue` portera | le test JVM de `Capture`, sur `Issue` et `Session.RAISONS_DE_PERTE` (`client/Assets/Plugins/Android/Capture.androidlib/src/test/kotlin/com/arpendo/capture/PontContratTest.kt`) ; `dotnet test`, sur `IssueDEchange`, le groupe `issues` seul (`client/dotnet/Domaine.Tests/Depot/PontContratTests.cs`) |
| `pseudo.json` | Le format du pseudo (décision 7 de #154 ; contrainte `CHECK` de l'ADR `backend-10`) : 3 à 16 caractères `A-Z`, `a-z`, `0-9`, `-` et `_`, chaque borne de longueur et de plage de chaque côté, et les pièges d'un motif — saut de ligne final, lettre accentuée précomposée ou décomposée, chiffre et lettre non ASCII, lettre pleine chasse, espace, emoji, signe kelvin sous la casse ignorée. Une `entree` est un pseudo, une `sortie` l'un de `valide`, `trop_court`, `trop_long`, `hors_du_jeu` ; un caractère hors du jeu l'emporte sur la longueur, qui ne se compte donc que sur de l'ASCII | pytest, sur `has_valid_format` (`api/tests/test_pseudo.py`, tout verdict autre que `valide` en `422 pseudo_format`) et sur la contrainte `CHECK` de `account.pseudo` (`api/tests/test_compte_schema.py`) ; `dotnet test`, sur `Pseudo.Valider` (`client/dotnet/Domaine.Tests/Depot/PseudoContratTests.cs`) |
| `code-partie.json` | Le code de partie de la spec UX §1.7 : `alphabet`, ses 28 caractères, et `longueur`, 6 ; la normalisation d'une saisie — majuscules, tout caractère hors de l'alphabet ignoré, chacun des huit écartés compris, coupe à 6 après le filtre. `entree`, la saisie ; `sortie`, le code | `dotnet test`, sur `CodeDePartie` (`client/dotnet/Domaine.Tests/Depot/CodeDePartieContratTests.cs`) ; la génération du code par le serveur, qui en lira l'alphabet (PRD #4, story 42, à venir) |

Dans `filtrage-sentry.json`, une entrée et une sortie sont des événements entiers. Un nombre sans
point ni exposant y est un entier, tout autre un flottant, comme pour `json` en Python.

Dans `pseudo.json` et `code-partie.json`, une entrée et une sortie sont des chaînes, dont chaque
caractère hors de l'ASCII s'écrit en échappement JSON : un « é » décomposé ou une lettre pleine
chasse ne s'y confondent pas à l'œil avec leurs voisins.
