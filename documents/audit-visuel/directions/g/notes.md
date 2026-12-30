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

## Les états

Dessinés pour #248 à partir du 29 décembre 2026, dans `etats/` : un état dit ce qui change d'un écran, il ne le recopie pas. Ils prennent
l'échelle de texte et les couleurs de la spec, dans une feuille que seuls eux portent (`.nouveau`) ; les écrans validés gardent `style.css`.
Les écrans validés qui changent, et de cela seulement :
- `connexion` : la phrase d'acceptation, et le nom remonté, une fois pour toutes, de la place du plus long message ;
- `partie`, `inviter`, `inviter-copie`, `activite`, `parametres` : la mention Mapbox tout en bas, la feuille au-dessus d'elle ; et dans
  `parametres`, « Signaler un joueur » et la version. Leurs tailles de texte restent celles de `style.css`.

Le mainteneur a validé la planche le 29 décembre 2026 ; ce qui vaut pour l'application est passé dans la spec, qui l'emporte sur ces notes.

**Ce que les pages ont tranché** :
- À 200 %, un titre de page fait deux lignes : le signe vu de près descend de ce qu'il faut pour le porter, du même écart sur le pseudo,
  l'Accueil et la couleur. Tout ce qui est sous lui défile, bouton compris ; de même sous le nom de la Connexion et sous le signe des amorces.
- À 200 % et 360 dp de large, le code prend toute la ligne et sa flèche passe dessous.
- Un message porte la couleur de son ton sur le glyphe, jamais sur le texte. Au pseudo, le glyphe est au bout de la ligne, pas devant le message.
- L'échec de « Jouer » tient dans l'écart entre les règles et le bouton : le titre ne bouge pas.
- Les crans du curseur s'arrêtent à 17 dp des bouts du rail : à « 30 min » et à « 1 mois », la poignée reste dans la marge de 20 dp.
- `pseudo-serveur` est montré clavier fermé : à 360 × 800, clavier ouvert, « Réessayer » recouvrirait
  « Continuer » de 4 dp (mesuré). L'écran devra défiler.

**Ce que les feuilles et les confirmations ont tranché** :
- Les 55 % de hauteur comptent la mention. **« Quitter la partie » ne se voit donc plus sans défiler** : à 461 × 1024, les lignes s'arrêtent
  à « Supprimer mon compte » ; à 360 × 800, à « Conditions d'utilisation ». Le mot à écrire
  protège, pas la place de la ligne (UX §7.4).
- L'attribution reste au-dessus de tous les voiles, celui d'une confirmation compris ; la boîte et son voile s'arrêtent au-dessus d'elle, ou
  du clavier, et la boîte défile. Clavier ouvert, elle est montrée défilée jusqu'en bas : champ, action et « Annuler » ensemble.
- L'action d'une confirmation est en `accent`, comme toute action (UX §1.9) : `danger` est une couleur de texte et d'icône, jamais de fond (§1.5).
- L'échec d'une confirmation s'écrit sous l'action, dans les 48 dp qui la séparent d'« Annuler » : rien ne bouge. En attente, « Annuler »
  s'éteint, parce que la demande est partie.
- Le champ du mot est celui du site (#249) : un rectangle droit de 60 dp. Il ne finit pas en pointe : aucun bouton ne s'y emboîte.
- À 200 %, « définitivement » en `type-headline` est plus large que la boîte : le mot se coupe à une césure invisible (U+00AD).
- À 200 %, les onglets prennent deux lignes. Celui qui est choisi se fond dans la page quand il la touche, sinon ses quatre coins s'arrondissent.
  Le score passe sous le pseudo, le code se range en deux rangs de trois tuiles, et le temps restant descend sous le score, dans le cadre.
- À 200 % sur 360 × 800, la bande et la mention laissent 176 dp à la liste : on y lit un joueur à la fois.
- Le personnage reste au milieu de ce qui est visible (UX §2.5, §7.4), entre la feuille, quelle que soit sa hauteur, et le cadre ou le
  bandeau : la carte remonte avec lui. `mesurer_etats.py` le vérifie, à 2 dp près.
- « Fermer » reste fixe au pied du tableau des scores ; la liste défile au-dessus.
- Une partie abandonnée n'a plus aucun score (cadrage §4.5) : ni liste, ni phrase sur ceux qui sont partis. Le brief demandait un second
  écran, « aucun joueur » : c'est le même cas, avec le même texte (UX §9).
- La carte ne montre que ce que dit la feuille : seul, au dernier départ ou sans activité, mes tuiles seulement (`seul`, dans `carte_g.py`).
- « Inviter », sous un joueur seul, est le bouton d'action : c'est la seule de la page.
- La boîte porte le contour de 1 dp en `outline` du bandeau (UX §2.4) : la nuit, une ombre sur du noir ne se voit pas, et la boîte a la même
  `surface` que la feuille voilée derrière elle.
- Dix joueurs demandent de défiler : `joueurs-dix-bas`, `scores-milieu-bas` et `scores-bas` montrent la suite.

**Ce que le Jeu a tranché** :
- Une capture se montre sur une tuile prise à Alice : la couleur, le bord épaissi à 8 dp sur ses six côtés (UX §3.3 laisse la valeur au
  téléphone), puis « +100 » et le score. Annulée, la tuile revient à Alice. Les cartes de ces états : `SITUATIONS`, dans `carte_g.py`.
- Caméra libre, on regarde ailleurs : chez Alice, le personnage hors de l'écran, « Recentrer » présent. Partout où le personnage est au
  centre, « Recentrer » n'est pas là (UX §7.0).
- Le repère d'arrivée est bordé de crème, comme l'hexagone du score : sur une tuile de sa propre couleur, il se perdrait.
- Carte masquée : des hexagones pleins, en `outline` à 20 %. En simple trait, on ne les verrait pas. Le bandeau est au milieu de ce que
  laissent les deux cadres.
- Score non reçu : le sol nu, le personnage déjà là, « Partie » éteint.
- L'horloge d'une nouvelle suit son texte, 17 dp : à 24 dp, elle toucherait presque les bords de la pilule.
- L'encoche est dessinée à 34 dp, et la zone sûre à 48 dp, le plus haut que prévoie UX §2.2.
- **À 200 %, une nouvelle ne tient plus à côté de « Partie »** : « rejoint la partie » prend à lui seul 234 dp des 272 permis (UX §7.2.1).
  La pile passe au-dessus des deux boutons, sur toute la largeur, et s'arrête à deux nouvelles, à une
  seule quand la seconde toucherait le personnage : ici, sous 966 dp de haut.
- À 200 %, « Partie » grandit avec son mot, à 104 et 118 dp de large ; les icônes et les hexagones de 15 dp gardent leur taille.
- À 200 %, l'action seule d'un bandeau passe sous le message. À 360 × 800, le bandeau à deux actions s'arrête au-dessus de « Partie » et
  défile : `jeu-arriere-plan-200-bas` montre la suite.
- À 200 %, le bandeau à deux actions cache entièrement le personnage, aux trois tailles ; celui du verrou, entièrement à 360 × 800 et à 411 × 914, et un
  peu plus qu'à moitié à 461 × 1024. Ces états sont les seuls : `ACCEPTES`, dans `mesurer_etats.py`, les tient à jour.
- `nouvelles-dix-rue` et `nouvelles-dix-opposee` sont des planches : la rue du mode, puis, pour chacun, la couleur de joueur dont la teinte
  est la plus éloignée de la sienne.

**Vu dans les écrans validés, et laissé tel quel** :
- `jeu`, `jeu-nouvelles` : « Recentrer » se voit alors que le personnage est au centre ; UX §7.0 ne le montre que caméra libre ou carte tournée.
- `accueil` : la flèche « Rejoindre » est allumée sur un champ vide ; UX §5.2 la veut éteinte. Les états la montrent éteinte.
- `pseudo`, `pseudo-clavier` : le pseudo « Théo » porte un accent, que le format refuse (UX §4.1, « Pas de é dans un pseudo. »).
- `accueil` : la cible de 48 dp de l'icône Paramètres entre dans les 8 dp qui bordent l'arc du coin (UX §2.3). Les états la rentrent de 4 dp.
- `pseudo` : la coche fait 36 dp ; UX §1.8 dessine les icônes à 24 dp. De même, à 2 à 5 dp près, le cadenas, « coller », les flèches et les deux règles.
- `couleur` : la coche est en blanc pur ; UX §1.5 la veut en `#FDFBF6`.
- `parametres` : le titre de la bande commence à 16 dp, son contenu à 20 (`space-5`, UX §1.1) ; les états l'alignent à 20.
- `partie`, `inviter`, `inviter-copie`, `activite` : la carte remonte toujours de 150 dp, quelle que soit la feuille, et le personnage n'est
  pas au milieu de ce qui reste visible (UX §2.5). Sur `partie` et `activite`, il est 67 dp trop bas à 461 × 1024, 20 dp à 360 × 800 ;
  sur les deux autres, 5 et 9 dp trop haut. Les états l'y mettent.
- `jeu`, `jeu-nouvelles` : Chloé, puis Bob et Alice, « rejoignent la partie » alors que leur couleur a déjà des tuiles sur la carte. Sur
  `jeu-200` et `nouvelles-200`, qui rejoint porte une couleur absente de la carte.
- `partie`, `activite` : les hexagones n'ont pas le bord de 1 dp de UX §3.4 ; les états l'ont.
- « Théo » et « Chloé », dans les feuilles, portent un accent que le format refuse (UX §4.1). Les états les gardent : « Chloé rejoint la partie »
  est l'exemple de UX §7.4.

## Après l'essai sur le téléphone

Le 30 décembre 2026 (#247) : le sol d'un territoire passe à 20 % le jour et 25 % la nuit, au lieu de 30 et 36, et la rue est un peu plus claire que
lui (UX §3.3). Toutes les images qui montrent la carte sont refaites ; les autres n'ont pas bougé.

## « Lève la tête » change d'image

Le 30 décembre 2026 (#251), le mainteneur trouve que `prudence-b` se confond avec la Connexion, dont elle reprend le relief. Il choisit
**l'horizon** (`leve`, `leve-attente`, `leve-echec`, `leve-200`, dans `etats/leve.js`) parmi quatre propositions. Les images `prudence-*` ne valent plus.
**Écartées** : la rue en perspective, le ciel entre les toits, le lampadaire.

- L'idée : le terrain de la Connexion, vu debout et de côté. L'hexagone du signe est le soleil, la lune la nuit ; un village au premier plan.
- L'image va du haut de l'écran à 3 % de la hauteur au-dessus du titre, à toute taille de texte. Trop haute, elle se rogne : le fond se centre, le
  village tient au bas. Aucun texte ne passe dessus.
- Ciel : `on-frame-muted` le jour, `surface-dim` la nuit. Soleil : `#FDFBF6`, puis `accent`. Village : `page`. Les trois collines : `page` à 56, 74
  et 88 %, mêlé d'`on-frame-muted`. Celle du milieu est à ΔE 5,9 de l'émeraude, en plus gris : jamais sur la carte.
- De jour, la barre d'état passe à l'encre : le ciel est clair.
