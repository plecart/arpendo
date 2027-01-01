# ADR client-07 — Ce qui se reprend du socle Flutter avant son retrait

**Statut : Accepté** le 7 décembre 2026 · proposé le 6 décembre 2026 · chantier 8 · voie T.

**Corrigé le** 13 décembre 2026 : statut « Accepté sous réserve du contrat Mapbox » devenu
« Accepté ». La réserve est levée par l'essai 3, en IL2CPP ARM64 sur le Nothing Phone (1) du
mainteneur (`documents/refonte/essais/COMPTE-RENDU-TELEPHONE.md`, `documents/adr/LISEZMOI.md`). Rien
de propre à cet ADR ne reste dû.

**Corrigé le** 15 décembre 2026 : la licence de Roboto, « Apache 2.0 » devenue « SIL OFL 1.1 »
(« Conséquences »). C'est celle de la version que publie Google Fonts, seule à porter la graisse
600 de la spec UX §1.2 ; le Roboto sous Apache, la v2, est archivé (#159, lot 1 ; cadrage §18.16).
La décision ne change pas.

**Corrigé le** 23 décembre 2026 : la source des bornes du filtrage (« Conséquences », « Une seule
source par valeur »). Celles d'une position ont quitté `core/sentry.py` pour `core/redaction.py`,
que les journaux partagent (#80, lot 2) ; celles du jeton `Bearer` et de l'adresse e-mail y restent.
La table `contrats/filtrage-sentry.json` est inchangée. La décision ne change pas.

**Corrigé le** 28 décembre 2026 : les polices embarquées (« Conséquences »). Lato s'ajoute à Roboto et à
Phosphor, sous la même licence que Roboto et par le même chemin (spec UX §1.2 ; cadrage §18.21). Le rendu
allongé reste vérifié à 360 × 800, la taille la plus contrainte ; la spec UX §0 y ajoute deux tailles à
regarder. La décision ne change pas.

**Corrigé le** 31 décembre 2026 : la forme du signe (« Décision », table). Il était importé en
`VectorImage` ; `Signe.cs` et `SigneDePres.cs` le dessinent au `Painter2D`, au même tracé (#250), et
l'Accueil a perdu la dernière image importée (#251). Un test compare les points au fichier. Le signe
reste celui de `documents/assets/signe-arpendo.svg` : la décision ne change pas.

## Contexte

- **Le socle Flutter** (`app/`) sera retiré par un autre chantier. La cartographie du 6 décembre
  2026 (fiche `chantier-8-cartographie-flutter.md`) y compte 3 665 lignes de source, 4 338 lignes
  de test et 77 lignes d'outillage, en Dart.
  - **Textes** : 9 clés dans `app_fr.arb`, toutes décrites, sans paramètre ni pluriel. Préfixes :
    `marque`, `attente`, `bandeau`, `miseAJour`.
  - **`fr-XA`** est une pseudo-locale dérivée par `allonger_arb.dart` : chaque texte est encadré
    et allongé de 30 %. Le test `fr_xa_test` exige que tout texte affiché vienne entier de la
    table, sans troncature ni débordement à 360 × 800.
  - **Jetons** : 17 mesures (espacements, cibles tactiles, rayons, élévations), 11 valeurs de
    mouvement, 8 styles de texte, 24 couleurs (12 par mode) et 15 glyphes Phosphor, dont 3
    utilisés. Leurs commentaires citent la spec UX §1. `theme_test` ne compare aucune valeur.
  - **Tests** : 206 appels. 116 portent une règle ou un contrat, dont 47 pour le filtrage Sentry,
    18 pour le client d'API et ses erreurs, 14 pour l'état du démarrage, 10 pour le bandeau et 4
    pour la version. S'y ajoutent 56 tests de rendu, 15 de thème, 11 de câblage et 8
    d'outillage.
  - **Filtrage Sentry** (`assainir`) : il retire les paires de coordonnées à quatre décimales ou
    plus, les jetons `Bearer` et les adresses e-mail, de tous les emplacements d'un événement. Il
    abandonne un événement qu'il ne sait pas filtrer. Ses bornes sont « recopiées du pendant
    serveur », `core/sentry.py`.
  - **Ressources** : aucune police embarquée. Un seul SVG, `signe-arpendo.svg`, identique à
    `documents/assets/signe-arpendo.svg`.
- **Ce qui a changé depuis** :
  - mise à jour forcée à un seul niveau, par la réponse 426 (étude 04 §4), quand le socle
    comparait deux seuils ;
  - classification des réponses de l'ADR backend-11 (401, 403, 426, 429, 5xx) ;
  - Roboto embarquée et Phosphor en police d'icônes (étude 03 §3).
- **Sentry pour Unity** (doc Sentry, lue par context7 le 6 décembre 2026) : `SetBeforeSend`
  « runs in C# only ». Les plantages natifs, dont ceux de Java et de Kotlin, ne le traversent pas ;
  pour eux, la doc renvoie au filtrage côté serveur de Sentry.
- **Unity 6.3** importe le SVG en `VectorImage` pour UI Toolkit par un module intégré, sans paquet
  (doc 6000.3, `SVGImporter`, lue en résumé de recherche).
- **La spec décide, le code transcrit** (`CLAUDE.md`, « Design et UI ») : les jetons se lisent dans
  la spec UX §1, pas dans le Dart.

## Options

1. **Traduire le Dart en C#**, fichier par fichier.
2. **Reprendre les cas et les valeurs, pas le code** : chaque règle se réécrit en C# dans le
   domaine, et ses cas de test en deviennent la table de départ.
3. **Ne rien reprendre** et repartir de la spec.

## Décision

**[T] Option 2.** Le code Dart ne passe pas : il est écrit contre Flutter, et sa forme ne vaut rien en
C#. Ses cas de test, eux, sont des décisions vérifiées.

| Quoi | Forme dans le client Unity | Cas repris |
|---|---|---|
| **Les 9 textes** | Table C# du domaine, `Textes`, aux mêmes clés que l'ARB, chaque description en commentaire. Une langue de plus serait une table de plus. Aucun texte en dur dans l'UXML : un test parcourt les `.uxml` et refuse tout attribut `text` non vide | les 9 valeurs, recopiées |
| **`fr-XA`** | Une transformation de test, sans fichier : la table allongée de 30 % est injectée dans les vues, rendues à 360 × 800 et à police système 200 %, sans troncature (PlayMode, poste) | le critère de `fr_xa_test` |
| **Jetons d'interface** | Variables USS, une feuille par thème, plus une feuille commune. Valeurs **relues dans la spec UX §1**, le Dart ne servant qu'à recouper. Un test exige que les deux thèmes déclarent le même ensemble de variables | — |
| **Mouvement** | Constantes C# du domaine (durées, échelle d'appui, plafond), lues aussi par les transitions USS | — |
| **Filtrage Sentry** | Fonction pure du domaine, branchée sur `SetBeforeSend` et `SetBeforeBreadcrumb` du SDK pour Unity. Les bornes passent dans une table partagée avec `core/sentry.py`, sous `contrats/` (ADR client-03) | les 47 cas, de « retire une paire de coordonnées » à « ne lève jamais » |
| **Erreurs d'API** | Classification du domaine, alignée sur l'ADR backend-11 | les 18 cas, comme liste de bords (délai dépassé, JSON invalide, corps vide) ; les statuts suivent l'ADR |
| **Démarrage et version** | Machine d'état du domaine (attente, injoignable, mise à jour requise) ; un seul seuil, la réponse 426 | les 14 et 4 cas, moins ceux de la mise à jour recommandée, sortie du MVP |
| **Bandeau** | Priorités du domaine (spec UX §2.4) | les 10 cas |
| **Connectivité, lien vers le Store** | Réécrits contre Unity et le plugin, sans reprise de cas | leur intention, en liste de contrôle |
| **Signe** | Le tracé de `documents/assets/signe-arpendo.svg`, dessiné au `Painter2D` | — |
| **Tests de rendu et de thème** (71) | Non repris : remplacés par les tests EditMode de l'UXML et par la validation visuelle | — |

**Le moment.** La reprise est un PR du client, **avant** le retrait d'`app/`. Le chantier de retrait
attend qu'il soit mergé. Après, le Dart reste lisible dans l'historique git.

## Conséquences

- **Plantages natifs** : `SetBeforeSend` ne les voit pas, y compris ceux de `:capture`. Le
  filtrage côté serveur de Sentry (règles de nettoyage du projet) devient obligatoire pour les
  coordonnées et les jetons. C'est une ligne de plus au formulaire Data safety et à la condition
  de l'étude 04, décision 6.
- **Une seule source par valeur** : la spec UX §1 pour les jetons, `core/redaction.py` (position),
  `core/sentry.py` (jeton `Bearer`, adresse e-mail) et leur table pour les bornes du filtrage,
  l'ADR backend-11 pour les statuts.
- **Polices** : Lato et Roboto (SIL OFL 1.1) et Phosphor entrent comme fichiers binaires, sous la garde de
  taille de l'ADR client-01.
- **Contradiction** : aucune nouvelle.
  - La table par clés, une langue par table, tient la « table de chaînes `fr` » du cadrage §3 sans
    l'étendre.
  - La sortie de la mise à jour recommandée est déjà relevée par l'étude 04 (spec UX §11.2).

## Sources (lues le 6 décembre 2026)

- Fiche `chantier-8-cartographie-flutter.md` (notes de la session) : comptes par analyse JSON et
  par analyseur de littéraux, recoupés par `grep -c`. La classification des tests est un jugement
  de lecture.
- Sentry pour Unity, filtrage et données sensibles :
  https://github.com/getsentry/sentry-docs/blob/master/docs/platforms/unity/configuration/filtering.mdx ;
  …/unity/data-management/sensitive-data/index.mdx (par context7).
- Unity 6.3, `SVGImporter` :
  https://docs.unity.com/en-us/engine/6000.3/script-reference/unity/vectorgraphics/editor/svgimporter
  (résumé de recherche, page non lue en entier).
- `livrables/03-da-ux.md` §3 et `04-architecture-mvp.md` §4 (studio) ;
  `backend-11-client-deux-processus.md`.
