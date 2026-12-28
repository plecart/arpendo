# L'audit visuel de décembre 2026, et le dessin qui en est sorti

Support, non normatif : la spec UX, l'identité et le cadrage l'emportent. Le raisonnement est dans
`documents/archive/decision-dessin-du-28-decembre.md`.

## Le dessin de référence

La direction **« g »**, validée le 28 décembre 2026. Ses écrans, de jour et de nuit, sont dans
`captures/directions/g/`, à la taille du téléphone du mainteneur (461 × 1024 dp, images à l'échelle 3) :
`connexion`, `pseudo`, `pseudo-clavier`, `accueil`, `couleur`, `prudence-b` (« Lève la tête »), `jeu`,
`jeu-nouvelles`, `partie`, `inviter`, `inviter-copie`, `activite`, `parametres` ; et pour le site, `cgu`,
`cgu-bureau`, `suppression`, `suppression-bureau`.

Ses valeurs : `directions/g/style.css`. Quand elles diffèrent de la spec, **la spec a raison** : la feuille de
style a gardé des tailles de texte voisines, que la spec ramène à une seule échelle.

**Pas dessinés**, mais exigés par la spec : « Signaler un joueur » et la version dans les Paramètres, la phrase
d'acceptation à la connexion ; l'erreur, l'attente, le hors-ligne ; le texte à 200 % ; les Paramètres au Menu ;
la boîte de confirmation, le bandeau, le tableau des scores.

## Le regarder, le refaire

    python directions/g/assembler_g.py                    # écrit directions/g/direction.html, à ouvrir
    python directions/g/carte_g.py                        # repeint la carte (numpy, OpenCV, Pillow)
    python directions/g/trames_g.py                       # retire la trame du signe
    python outils/capturer_directions.py g --taille 461x1024 --ecrans jeu,partie   # images (Chrome)

`direction.html#ecran=jeu&mode=sombre` montre un seul écran.

## Le reste du dossier

| Où | Quoi |
|---|---|
| `choix-du-mainteneur.md`, `relecture-finale.md`, `amendements.md` | Les décisions, tour par tour ; la dernière l'emporte |
| `captures/unity`, `captures/telephone`, `captures/site`, `captures/maquettes` | L'application, le site et les anciennes maquettes **avant** la refonte : WebP sans perte, identiques au pixel |
| `rapport.md`, `critiques/`, `refutation/`, `jury/`, `references/`, `etat.md` | L'audit lui-même. Sa recommandation est périmée : elle précède les choix du mainteneur |
| `directions/a` à `f` | Les sources des directions abandonnées ; « g » reprend des pièces de a, d et f |
| `outils/` | Les scripts de l'audit. Certains gardent des chemins de l'ancien poste de travail |

Les textes de l'audit citent les captures en `.png` : elles sont ici en `.webp`, sous le même nom.

**Hors du dépôt**, parce que cela se régénère : les images des directions a à f, les pages assemblées (`index.html`,
`catalogue.html`, `proposition*.html`, `direction.html`) et les simulations de `jury/dehors/`.

Polices : Lato, SIL Open Font License 1.1, `directions/d/polices/Lato-OFL.txt`.
