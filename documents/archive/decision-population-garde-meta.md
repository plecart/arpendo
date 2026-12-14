# Décision — la population de la garde des `.meta`

*Archive non normative. L'état courant est aux ADR client-04 et client-02 (« Décision ») et dans
`.github/scripts/gardes.py` ; ce fichier conserve le raisonnement, pour qu'il ne soit pas rouvert
sans élément nouveau.*

**Date :** 14 décembre 2026. **Déclencheur :** la garde `garde-meta` de la PR #172 (issue #160),
précisée à la relecture de #165 pour suivre ce qu'Unity importe réellement, ne décrivait plus la
même population que l'ADR client-04. La session PR de #160 a levé l'arrêt.

## La contradiction

- **Avant** — ADR client-04, « Décision », point 1 : « le contrôle des `.meta` : tout fichier sous
  `client/Assets/` a son `.meta`, et tout `.meta` a son fichier (ADR client-02). Le contenu d'un
  dossier `.androidlib` en est exempté : Unity ne pose qu'un `.meta`, celui du dossier (ADR
  client-06) ».
- **Après** — `.github/scripts/gardes.py` (`ae450be`) exempte aussi ce qu'Unity n'importe pas —
  nom commençant par `.` (hors du `StreamingAssets/` racine d'`Assets/`), finissant par `~`, nommé
  `cvs`, fichier `.tmp` (« Hidden assets », manuel d'Unity 6000.3) —, contrôle aussi les dossiers,
  et refuse un `.meta` suivi à l'intérieur d'un dossier `.androidlib`.

## Les options

- **(1a) Abandonner** : retirer les exemptions de la garde. Écartée : la garde redemanderait un
  `.meta` qu'Unity ne pose jamais.
- **(1b) Déplacer** : sans objet, la garde est le seul support de l'effet.
- **(2) Amender** : retenue par le mainteneur le 14 décembre 2026, en correction en place. La
  décision — une garde des `.meta` en CI — ne change pas ; seule sa population, un fait de mise en
  œuvre mesuré autrement, se corrige (`documents/adr/LISEZMOI.md`).

## Ce qui a été retenu

- L'ADR client-04 décrit la population par ce qu'Unity importe et renvoie, pour la liste, à la
  page d'Unity et au script : une seule liste, celle qu'exécute la CI.
- La cascade a trouvé l'ADR client-02, « Décision », point 10, qui portait la même population
  (« Tout fichier ajouté sous `Assets/` se committe avec son `.meta` ») ; il est corrigé de même,
  au go du mainteneur du même jour (« go les deux »).

## Ce qui a été répercuté

- `documents/adr/client-04-ci.md` et `documents/adr/client-02-agents-et-editeur.md` : le point, et
  une ligne « Corrigé le ».
- Parcourus sans écart : ADR client-01 et client-06, `documents/reference/`,
  `.claude/pipeline.config.md`, `.claude/rules/`, `CLAUDE.md`, `justfile`.
- Aux issues : passe `repercussions` de #160 au merge.
