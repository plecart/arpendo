# Décision — l'anneau du signe est clair la nuit

*Archive non normative. L'état courant est à la spec UX §1.5 et à l'identité §1.4 et §1.10 ; ce fichier
conserve le raisonnement, pour qu'il ne soit pas rouvert sans élément nouveau.*

**Date :** 29 décembre 2026. **Déclencheur :** l'interrogatoire de #249, les pages d'`arpendo.fr`, sur
planches : le dessin validé la veille et la spec ne donnaient pas la même couleur à l'anneau.

## La contradiction

- **Avant** — spec UX §1.5 : « `image` — Hexagone et anneau du signe vu de près, tuiles du code », `#25512F`
  la nuit.
- **Après** — l'anneau est à `#5E8E69` la nuit, comme dans le dessin.

## Ce qui a été retenu

Un jeton `trame` pour l'anneau : `#123D1E` le jour, `#5E8E69` la nuit, décoratif et jamais sur la carte.
`image` garde l'hexagone et les tuiles du code. **Écarté par le mainteneur, les deux dessins côte à côte** :
l'anneau sombre de la spec. Vaut aussi pour l'application (#247, #250).

Dans la même PR, l'identité §1.10 dit ce qu'elle taisait — tailles des titres, seuil de 1100 px, ce qui peut
passer sur le signe — et ne donne plus au champ des pages la forme du champ du code : la pointe y emboîte un
bouton, que la page n'a pas.

## Ce qui a été répercuté

- `documents/reference/02-specification-ux.md` : §1.5, les deux modes.
- `documents/reference/03-identite-visuelle.md` : §1.4, §1.10.
- Parcouru sans écart : UX §1.9, §2.6 et §4 ; identité §1.5 (« L'anneau est une trame de points ») ; le §4.7
  de l'identité, qui date les jetons du 28 décembre.
