# Décision — les rues dans un territoire

*Archive non normative. L'état courant est au cadrage §7.2 et dans la spec UX §3.2 et §3.3 ; ce fichier conserve le
raisonnement, pour qu'il ne soit pas rouvert sans élément nouveau.*

**Date :** 29 décembre 2026. **Déclencheur :** l'arrêt `decisions-vs-doc` levé par l'essai du dessin sur la vraie carte
(issue #247, PR #253, reprise par la PR #259).

## La contradiction

- **Avant** — cadrage §7.2 : « Dans un territoire, le sol et la rue prennent la même teinte, tirée de la couleur du
  joueur », et : « Les rues restent visibles : leur teinte tranche avec celle des toits. »
- **Constat** — sans immeubles, pas de toits : la rue disparaît. Par endroits au Vésinet, partout à Giverny. Le dessin
  n'avait été jugé que place de la République, où les façades montrent la rue.
- **Après** — la rue est un peu plus claire que le sol.

## Les options

Montrées au mainteneur sur la vraie carte, aux trois lieux, de jour et de nuit, puis en vue daltonienne simulée. Sol à
20 % le jour et 25 % la nuit. La dernière colonne est la plus petite distance entre les rues de deux joueurs, pire
daltonisme rouge-vert, OKLab × 100, simulation de Machado.

| Option | Rue mêlée de, jour / nuit | Au village | Place de la République | Jour / nuit |
|---|---|---|---|---|
| 1. À la teinte du sol | 0 / 0 % | Disparaît | D'un bloc | 5,8 / 7,2 |
| **2. Douce, retenue** | 18 / 10 % | Visible | Chaque voie se devine | 3,7 / 5,4 |
| 3. Nette | 36 / 20 % | Très visible | La place se hache | 2,3 / 3,9 |

## Ce qui a été retenu

Le mainteneur retient l'option 2 : un joueur doit retrouver son chemin, dans son territoire aussi. **Écarté** : la rue
nette, qui ramène le défaut des rues blanches (`decision-dessin-du-28-decembre.md`).

**Le prix accepté** : les rues de deux joueurs se ressemblent plus que leurs sols pour un daltonien ;
et la rue de l'un approche le sol de l'autre : 2,7 le jour et 1,6 la nuit au pire (prune et magenta), contre 5,8 et 7,2 avec
l'option 1. Ce second chiffre n'a été dit au mainteneur qu'après son choix ; il l'a confirmé en le connaissant. Les toits, à la
couleur exacte, les sols et les bords ne changent pas : ce sont eux qui disent à qui est la tuile.

**Confirmé sur le téléphone** le 30 décembre 2026, dehors sous un ciel gris et dans le noir, avec un sol à 20 % le jour et
25 % la nuit.

## Ce qui a été répercuté

- `documents/reference/01-cadrage.md` : §7.2, schéma du §13.0, §18.22.
- `documents/reference/02-specification-ux.md` : §3.2, §3.3, §5.3, §14, §15.1, §15.2.
- À suivre : l'issue #215 — son introduction, son critère « exactement la même teinte », ses décisions 1 et 3. Les images de carte
  de la maquette « g » sont refaites.
- Parcouru sans écart : `03-identite-visuelle.md`, `UBIQUITOUS_LANGUAGE.md`, les ADR du client, `CLAUDE.md` et
  `.claude/pipeline.config.md`. Aucun ne dit la teinte d'une rue dans un territoire.
