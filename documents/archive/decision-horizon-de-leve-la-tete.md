# Décision — l'image de « Lève la tête »

*Archive non normative. L'état courant est dans la spec UX §6 et dans l'identité §1.5 ; ce fichier conserve le raisonnement,
pour qu'il ne soit pas rouvert sans élément nouveau.*

**Date :** 30 décembre 2026. **Déclencheur :** l'interrogatoire de #251. Le mainteneur trouve qu'on confond « Lève la tête »
avec la page d'ouverture, dont elle a le fond.

## La contradiction

- **Avant** — spec UX §6 : « Une page verte, sur le relief de la Connexion (§4) : la même image ouvre l'application et ouvre
  la partie. »
- **Après** — la page garde son vert, son titre, ses deux règles et son bouton, et prend une image à elle.

## Les options

Quatre images dessinées dans la maquette, de jour et de nuit, à côté de la Connexion.

| Option | Effet |
|---|---|
| Garder le relief | La confusion reste |
| La rue en perspective, conseillée par la session | Dit le message sans qu'on lise ; la plus détaillée |
| Le ciel entre les toits | On a vraiment la tête levée ; la nuit, un grand vide noir |
| Le lampadaire | La plus simple ; allumé même en plein jour |
| **L'horizon, retenue** | Le terrain de la Connexion, vu de côté : le lien avec le signe reste, la page se reconnaît |

## Ce qui a été retenu

Le mainteneur choisit l'horizon. Après son choix, le village a été attaché au bas de l'image : avec le texte à 200 %, il
disparaissait.

- La colline du milieu, de jour, est à ΔE 5,9 (OKLab) de l'émeraude d'un joueur, en plus gris. Le plancher de 15 vise la
  carte ; aucun joueur ne se montre sur cette page.
- Rien n'a tourné dans Unity : la construction et la couleur de la barre d'état sont à #251.

## Ce qui a été répercuté

- `documents/reference/02-specification-ux.md` : §6, §1.8 (dessins hors Phosphor), §12.3 (les amorces gardent le relief).
- `documents/reference/03-identite-visuelle.md` : §1, §1.5, §4.8.
- `documents/audit-visuel/` : écrans `leve`, `leve-attente`, `leve-echec`, `leve-200` ; les images `prudence-*` ne valent plus.
- À suivre : l'issue #251, captures, critère de l'image et brief.
- Inchangés : la Connexion, l'attente, la mise à jour et les amorces ; l'identité §4.7, journal du 28 décembre ; l'ordre et
  les textes de la spec UX §6.
