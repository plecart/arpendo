# Relecture finale du dessin validé (direction « g »)

28 décembre 2026. Le dessin : `directions/g/direction.html`. Le parcours : `proposition.html`. Les choix : `choix-du-mainteneur.md`.
**Suite, le 28 décembre au soir.** Appliqués : 1, 2, 3, 4, 6, 7 (« il y a 2 h », confirmé), 8 et 10. Laissés tels quels, à sa demande : 5 (« Définitif ») et 9 (les points :
leur calcul changera plus tard). Le texte ci-dessous garde le constat d'origine.

## À corriger avant de coder

1. **Accueil : « 24 h » ressemble à un champ à remplir.** Il a le même cadre que la case du code. Retirer le cadre, ou poser « 24 h » au-dessus du curseur.
2. **Couleur puis avertissement : « Jouer » ment.** On ne joue pas encore, une page suit. Mettre « Suivant » sur la couleur et « Jouer » sur « Lève la tête ».
3. **Le personnage se perd sur son propre terrain.** Bleu sur bleu : contraste de 1,6, 1,3 au soleil. Seul son contour le détache. Élargir le contour crème et l'agrandir d'un
   quart ; sinon revenir au pion blanc à hexagone.
4. **La nuit, le cadre vert et la carte ont la même clarté** (contraste de 1,0). L'effet de fenêtre disparaît là où le sol est libre. Ajouter un fin bord clair, ou éclaircir le cadre.
5. **Pseudo : « Définitif » est petit et gris** alors que rien d'autre ne prévient. Le passer en encre, à côté du nom. Un pseudo de 16 lettres n'a pas été dessiné.

## À corriger ensuite

6. **« Jamais chez les gens » oublie les écoles et les lieux de soin**, que le texte d'origine citait. « Jamais dans un lieu privé » couvre mieux.
7. **Joueurs : une horloge et « 2 h »** peut se lire comme une durée de jeu. « il y a 2 h » lève le doute.
8. **Les nouvelles doivent s'effacer** au bout de quelques secondes ; à 360 dp de large, la plus longue frôle « Partie ».
9. **« 12 400 pts » répète « 124 »** (toujours cent fois plus). On peut le retirer du haut de l'écran.
10. **L'attribution Mapbox est à 11,5** : un peu sous le minimum lisible de 12.

## Pas encore dessiné ni vérifié

Les neuf autres couleurs de joueur (les claires demandent un texte foncé), les erreurs, l'attente, le hors-ligne, les textes agrandis, la tuile pas encore
reprenable, la perte de tuiles, la fin de partie. Rien n'a tourné dans Unity ni été vu dehors. La carte n'est jugée que sur un lieu.

## Ce que ces choix changent dans les documents

- Cadrage §5.1 (confirmation du pseudo), §7.2 (rues par-dessus les tuiles), §16 (avertissement).
- Spec UX §1.2, §1.3, §1.5, §1.8, §1.9, §2.5, §3.2, §3.3, §3.4.1, §4.1, §5 à §5.3, §6 (texte, et ordre : l'avertissement passe après la couleur), §7.1, §7.2, §7.2.1, §7.4, §8.
- Identité §1, §1.3, §1.6. Police ajoutée : Lato (libre).
- Issues : #191, #193, #194, #213, #214, #215, #230, #231, et une issue neuve pour les écrans déjà livrés (connexion, pseudo, accueil, couleur) et le site.

## Règles ajoutées après la relecture

- **Coins arrondis.** Rien d'utile dans le carré du rayon de chaque coin. Le texte du bas reste à 30 dp au moins du bord, même quand la barre du système est masquée,
  ce qui est le cas sur l'écran Jeu. Dessiné et contrôlé avec 48 dp. Le vrai rayon se lit sur Android 12 et plus (`WindowInsets.getRoundedCorner`) : à brancher sur la zone
  sûre, `client/Assets/Arpendo/Client/Interface/ZoneSure.cs`. Celui du Nothing Phone n'a pas été lu, il n'était pas branché.
- **Mention Mapbox.** Lu le 28 décembre sur https://docs.mapbox.com/help/dive-deeper/attribution/ : la position, la taille, la couleur du texte et le fond se règlent ; elle doit
  rester visible sur la carte et lisible ; le logo ne se retouche pas. Rien ne doit la recouvrir, choix du projet. Prendre le logo du SDK, pas celui de la maquette.
  La replier derrière une icône demanderait l'accord de Mapbox.
- **Nouvelles.** Chacune s'efface après 8 secondes, sans rien laisser sur la carte. À amender : spec §7.2.1. La liste entière : voir la correction plus bas.
- **Boutons.** « Suivant » sur la couleur, « Jouer » sur « Lève la tête » : c'est ce dernier qui fait entrer dans la partie, donc qui peut échouer (couleur prise entre-temps).
- **Correction : pas d'icône d'historique.** La liste des nouvelles devient un troisième onglet de la feuille « Partie ». Les documents disent aujourd'hui l'inverse, à amender : spec §7.4
  (« Deux onglets, pas trois »), §7.2.1 (l'appui sur la pile), §7.2.2 (la modale « Activité ») ; cadrage, là où la feuille passe « de trois onglets à deux » ; glossaire, « Feuille Partie ».
  Le contenu de la liste est déjà écrit : spec §7.4, « Contenu de la modale « Activité » ». L'onglet n'est pas encore dessiné : trois onglets et l'icône Paramètres doivent tenir à 360 dp.
