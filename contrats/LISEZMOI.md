# Contrats

Les tables de cas que deux codes du dépôt appliquent chacun de leur côté (ADR `client-03`,
« Décision », point 4). Chaque code garde ses propres valeurs et ne lit jamais la table : l'image
d'`api` ne contient pas ce dossier, et le client ne lit aucun fichier du dépôt sur le téléphone. Ce
sont leurs suites de tests qui la lisent, et une table qui contredit un code rougit chez lui.

## Forme d'une table

Un fichier JSON par contrat, en UTF-8 :

- `cas` : la liste des cas, chacun avec un `nom` stable et unique, qui nomme le test de chaque côté,
  une `entree` et la `sortie` attendue ;
- d'autres clés de premier niveau pour les valeurs que le contrat fixe hors de ses cas.

Chaque suite épingle le **nombre** de cas, et rougit sur une table absente ou vide : un cas retiré
doit se voir des deux côtés, pas seulement un cas altéré.

## Les tables

| Table | Ce qu'elle épingle | Qui la lit |
|---|---|---|
| `filtrage-sentry.json` | Les bornes du filtrage des événements Sentry : chaque atome des trois motifs — position, jeton porteur, adresse e-mail — de chaque côté de son seuil (dénombrement dans `test_sentry.py`), degré et règle de la paire ; et `marqueur` | pytest, sur `scrub` (`api/tests/test_sentry.py`) ; `dotnet test`, sur `FiltrageSentry.Assainir` (`client/dotnet/Domaine.Tests/Depot/FiltrageSentryContratTests.cs`) |
| `pseudo.json` | Le format du pseudo (décision 7 de #154) : 3 à 16 caractères `A-Z`, `a-z`, `0-9`, `-` et `_`, chaque borne de longueur et de plage de chaque côté, et les pièges d'un motif — saut de ligne final, chiffre et lettre non ASCII, signe kelvin sous la casse ignorée. Une `entree` est un pseudo, une `sortie` l'un de `valide`, `trop_court`, `trop_long`, `hors_du_jeu` ; un caractère hors du jeu l'emporte sur la longueur, qui ne se compte donc que sur de l'ASCII | pytest, sur `has_valid_format` (`api/tests/test_pseudo.py`, tout verdict autre que `valide` en `422 pseudo_format`) et sur la contrainte `CHECK` de `account.pseudo` (`api/tests/test_compte_schema.py`) ; `dotnet test` dans #158 |

Dans `filtrage-sentry.json`, une entrée et une sortie sont des événements entiers. Un nombre sans
point ni exposant y est un entier, tout autre un flottant, comme pour `json` en Python.
