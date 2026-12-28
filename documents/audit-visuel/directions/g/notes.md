# Direction g — les choix du mainteneur, réunis

Dessinée le 27 décembre 2026 au soir d'après `choix-du-mainteneur.md`. Elle remplace la recommandation de l'audit.

**L'idée.** L'écran est le logo vu de très près. L'hexagone porte le titre, l'anneau et l'œuf séparent les zones : aucune ligne droite, et
aucune forme qui ne vienne du signe. En jeu, un cadre vert aux coins rentrants : on regarde la ville par une fenêtre.

**Quatre formes, un rôle chacune.** L'hexagone : un joueur, une tuile, ce qu'on touche sur la carte. La pointe à 120° : l'action, et le code. La
courbe du signe : la séparation. Le coin rentrant : le bord de la carte.

**Polices.** Lato, normale et grasse ; Roboto pour le nom seul ; Roboto Mono pour le code. Lettres liées coupées (Unity ne les compose pas).

**Reprend** `outils/carte.py`, `a/carte_a.py` (méthode), `a/ressources/relief-*.svg`, `f/tirer_les_trames.py`, `f/logo-mapbox.png`, `d/polices/`.
`python carte_g.py`, `python trames_g.py`, puis `python assembler_g.py`. Page de relecture : `outils/proposition.py`.

**Ajouté par la session, à valider** : l'icône « coller » dans le champ du code ; « +100 » au-dessus du pion et non sur le score ; l'heure de fin
résumée ; l'avertissement réduit à trois lignes (texte arrêté par la spec §6, exigé par le cadrage §16).

**Pas encore fait** : police du téléphone agrandie (200 %) ; clavier ouvert, erreurs, attente, hors ligne ; titre sur une couleur claire (texte à passer en
encre) ; tuile en délai de reprise ; perte de tuiles (−100) ; les dix couleurs en grand ; contrastes au soleil et daltonisme non remesurés.
Rien n'a tourné dans Unity.

## Deuxième tour

Écrans repris d'après ses remarques : `choix-du-mainteneur.md`, « Second tour ». Nouveaux états : `pseudo-confirme`, `accueil-b` et `accueil-b2`
(un choix à la fois, conseillé), `jeu-nouvelles` (trois nouvelles), `inviter-copie`. La première version de la page est `proposition-1.html`.

À amender si c'est retenu : spec §7.2.1 (« Une seule ligne » pour la pile d'activité), §4.1 (texte de la confirmation du pseudo), §5 (un seul écran, deux blocs).
Dans « un choix à la fois », le bouton « Rejoindre la partie » reste vert sans code : un appui ouvre le clavier.

## Troisième tour

`pseudo` (le nom en grand sur le relief) et `pseudo-clavier` ; `prudence` (l'œil) et `prudence-b` (« Lève la tête », conseillé) ; journal translucide, 62 % de vert
sombre : 4,59 pour 1 sur une rue blanche, le minimum lisible. « accueil-b » est abandonné. À amender si retenu : cadrage §5.1 et spec §4.1 (la confirmation
du pseudo est exigée aujourd'hui), spec §1.5 et §7.2.1 (fond opaque, une ligne), spec §6 et cadrage §16 (texte de l'avertissement).

## Quatrième tour

**Le signe a une seule place**, réglée une fois sur `.pres` : pseudo, accueil, avertissement (`prudence-c`) et couleur. De la connexion au pseudo, on s'en
approche ; ensuite il ne bouge plus. L'accueil a ses deux blocs en bas ; le pseudo s'écrit entre les anneaux, à la même hauteur clavier ouvert ou fermé.

## Clôture

Dessin validé le 28 décembre 2026. L'avertissement retenu est `prudence-b`, après `couleur`. Abandonnés : `prudence`, `prudence-c`, `accueil-b`, `accueil-b2`.
Corrections : `../../relecture-finale.md`.

**Dernières corrections, 28 décembre au soir**, déjà dans `script.js` et `style.css` : « 24 h » sans case sur l'accueil ; « Suivant » sur la couleur et « Jouer » sur
`prudence-b` ; « Jamais dans un lieu privé » ; pion plus grand au contour plus large ; bord clair du cadre la nuit ; « il y a 2 h » sans horloge ; mention Mapbox centrée,
agrandie et remontée hors des coins arrondis. **Abandonné** : `jeu-repos` (l'icône d'historique), remplacé par un onglet « Activité » **pas encore dessiné**.

## Après la validation

Le 28 décembre 2026, en écrivant les amendements : l'onglet **« Activité »** (écran `activite`), et trois onglets partout ; quatre couleurs du
fond de carte corrigées pour rester à ΔE 15 des couleurs de joueur (eau, toit et mur de jour, rue de nuit) ; les dix couleurs à 48 dp au moins.
