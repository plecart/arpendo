# L'audit visuel de décembre 2026, et le dessin qui en est sorti

Support, non normatif : la spec UX, l'identité et le cadrage l'emportent. Le raisonnement est dans
`documents/archive/decision-dessin-du-28-decembre.md`.

## Le dessin de référence

La direction **« g »**, validée le 28 décembre 2026. Ses écrans, de jour et de nuit, sont dans
`captures/directions/g/`, à la taille du téléphone du mainteneur (461 × 1024 dp, images à l'échelle 3 ; à l'échelle 2 pour les six
que #248 a repris) :
`connexion`, `pseudo`, `pseudo-clavier`, `accueil`, `couleur`, `leve` (« Lève la tête », à l'échelle 2), `jeu`,
`jeu-nouvelles`, `partie`, `inviter`, `inviter-copie`, `activite`, `parametres` ; et pour le site, `cgu`,
`cgu-bureau`, `suppression`, `suppression-bureau`.

**Ses états** — erreur, attente, hors ligne, clavier, dix couleurs, texte à 200 % — sont dessinés dans la même maquette (#248), et
leurs images vont dans le même dossier, à l'échelle 2. `directions/g/cas.json` en est la liste, issue par issue, et la seule source
des comptes. Comment en déclarer un : l'en-tête de `directions/g/etats/commun.js`. Ce que ces dessins ont tranché ou relevé :
`directions/g/notes.md`, « Les états ».

Ses valeurs : `directions/g/style.css`. Quand elles diffèrent de la spec, **la spec a raison** : la feuille de
style a gardé des tailles de texte voisines, que la spec ramène à une seule échelle.

## Le regarder, le refaire

Depuis un clone neuf, dans ce dossier, avec Python (numpy, OpenCV, Pillow) et Chrome :

    python directions/g/assembler_g.py                    # écrit directions/g/direction.html, à ouvrir ; peint d'abord les
                                                          # cartes des états, si elles manquent (≈ 1 min)
    python outils/capturer_etats.py                       # tous les états, jour et nuit, puis le compte par issue ; les six écrans
                                                          # validés qui ont changé, `inviter`, `inviter-copie` et `activite` compris
    python outils/mesurer_etats.py                        # textes tronqués, recouvrements, débordements, coins, feuilles, boîtes ;
                                                          # code 1 s'il en reste ; ceux qu'on accepte s'impriment, avec leur raison

`capturer_etats.py` et `mesurer_etats.py` se limitent par `--issue 250`, `--famille pages` ou `--ecrans accueil-parti,compte-banni`.
Quand la carte change, la repeindre (`carte_g.py`), assembler, tout recapturer, puis lire `git status` : sur un même poste, le rendu
est stable à l'octet, et une carte se voit aussi sous un voile. `jeu`, `jeu-nouvelles` et `couleur` se refont à part, par
`capturer_directions.py`.
Un nom en `-bas` montre le bas de ce qui défile : il sert à juger, et ne se versionne pas.
`capturer_etats.py --compte` ne capture rien ; `mesurer_etats.py --temoins` sème un défaut de chaque sorte et vérifie que l'outil le voit.

**La planche de la séance** : `python outils/planche_etats.py` réunit toutes ces images en une page, `seance/index.html`, à lire sur un
téléphone. Les phrases viennent de `cas.json`, et les questions posées en tête de `seance/questions.json` ; un exemple s'écrit s'il manque.

Au besoin :

    python directions/g/carte_g.py                        # repeint la carte versionnée ; --etats, celles des états
    python directions/g/trames_g.py                       # retire la trame du signe
    python outils/capturer_directions.py g --taille 461x1024 --ecrans jeu,couleur  # images des écrans validés, en PNG
    python outils/planche_g.py clair planche.png accueil,accueil-parti [360x800]   # des images côte à côte

`direction.html#ecran=jeu&mode=sombre` montre un seul écran ; `&police=200`, le texte à 200 %.

## Le reste du dossier

| Où | Quoi |
|---|---|
| `choix-du-mainteneur.md`, `relecture-finale.md`, `amendements.md` | Les décisions, tour par tour ; la dernière l'emporte |
| `captures/unity`, `captures/telephone`, `captures/site`, `captures/maquettes` | L'application, le site et les anciennes maquettes **avant** la refonte : WebP sans perte, identiques au pixel |
| `rapport.md`, `critiques/`, `refutation/`, `jury/`, `references/`, `etat.md` | L'audit lui-même. Sa recommandation est périmée : elle précède les choix du mainteneur |
| `directions/a` à `f` | Les sources des directions abandonnées ; « g » reprend des pièces de a, d et f |
| `outils/` | Les scripts de l'audit. Certains gardent des chemins de l'ancien poste de travail |

Les textes de l'audit citent les captures en `.png` : elles sont ici en `.webp`, sous le même nom.

**Hors du dépôt**, parce que cela se régénère : les images des directions a à f, celles de 360 × 800, les vues `-bas`, les cartes des
états, `seance/`, les pages assemblées (`index.html`,
`catalogue.html`, `proposition*.html`, `direction.html`) et les simulations de `jury/dehors/`.

Polices : Lato, SIL Open Font License 1.1, `directions/d/polices/Lato-OFL.txt`.
