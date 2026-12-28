# Index des captures

Source, écran, état et mode de chaque image de l'état actuel. Relevés complets des trois agents : `phase1.json`.

**Échelles.** Téléphone : 1080 × 2400, environ **2,35 px par dp** (l'app y dessine 460 × 1020 dp : tout est environ 22 % plus petit que sur l'écran de référence de 360 × 800). Banc Unity : 1080 × 2400, 3 px par dp, sans barres du système ; le clavier y est une plaque unie. Maquettes et site mobile : 2 px par px CSS.

**Artefacts à ne pas juger.** Languette au bord gauche du téléphone, de y = 290 à 556 (système) ; « Development Build » et la console d'erreurs (build de développement) ; clavier du système ; sur le site, la police est Segoe UI parce que Roboto n'est pas sur le poste (le site ne la livre pas : sur Android, ce serait Roboto).

## Téléphone

| Fichier | Source | Écran | État | Mode | Note |
|---|---|---|---|---|---|
| `captures/telephone/jeu-repos-clair.png` | téléphone | Jeu | au repos, carte recentrée | clair | Bouton « Recentrer » absent, normal : il n'apparaît que carte déplacée. Artefacts : poignée au bord gauche (système), « Development Build » (build). |
| `captures/telephone/jeu-repos-sombre.png` | téléphone | Jeu | au repos, carte recentrée | sombre | Mêmes artefacts. |
| `captures/telephone/jeu-decentre-clair.png` | téléphone | Jeu | carte légèrement déplacée, bouton « Recentrer » visible | clair | Mêmes artefacts. |
| `captures/telephone/jeu-decentre-sombre.png` | téléphone | Jeu | carte légèrement déplacée, bouton « Recentrer » visible | sombre | Mêmes artefacts. |
| `captures/telephone/jeu-carte-deplacee-clair.png` | téléphone | Jeu | après un glissement d'un doigt | clair | Mêmes artefacts. |
| `captures/telephone/jeu-carte-deplacee-sombre.png` | téléphone | Jeu | après un glissement d'un doigt | sombre | Mêmes artefacts. |
| `captures/telephone/jeu-carte-loin-clair.png` | téléphone | Jeu | après plusieurs glissements rapides, tuiles chargées | clair | Mêmes artefacts. |
| `captures/telephone/jeu-carte-loin-sombre.png` | téléphone | Jeu | après plusieurs glissements rapides, tuiles chargées | sombre | Mêmes artefacts. Autre endroit que la version claire. |
| `captures/telephone/jeu-tuiles-manquantes-clair.png` | téléphone | Jeu | juste après des glissements rapides, tuiles du haut pas encore chargées | clair | Transitoire : comblé à la capture suivante, 5 s plus tard. |
| `captures/telephone/jeu-carte-vide-clair.png` | téléphone | Jeu | juste après l'ouverture : plaque d'attribution posée, fond sans carte | clair | Transitoire, le temps entre deux captures. |
| `captures/telephone/demarrage-unity-clair.png` | téléphone | Démarrage | écran de lancement « Made with Unity » | clair | Gris sombre alors que le téléphone est en clair. |
| `captures/telephone/demarrage-attente-clair.png` | téléphone | Démarrage | attente du démarrage, bloc de marque centré | clair |  |
| `captures/telephone/demarrage-attente-sombre.png` | téléphone | Démarrage | attente du démarrage, bloc de marque centré | sombre | Encore affiché environ 12 s après le lancement, cette fois-là. |
| `captures/telephone/accueil-repos-clair.png` | téléphone | Accueil | au repos, champ vide, durée 24 h | clair |  |
| `captures/telephone/accueil-repos-sombre.png` | téléphone | Accueil | au repos, champ vide, durée 24 h | sombre |  |
| `captures/telephone/accueil-duree-30min-clair.png` | téléphone | Accueil | curseur au premier cran, 30 min | clair |  |
| `captures/telephone/accueil-duree-30min-sombre.png` | téléphone | Accueil | curseur au premier cran, 30 min | sombre | Le champ porte déjà le code XY2XY3. |
| `captures/telephone/accueil-duree-cran3-clair.png` | téléphone | Accueil | curseur au troisième cran, 2 h | clair |  |
| `captures/telephone/accueil-duree-cran3-sombre.png` | téléphone | Accueil | curseur au troisième cran, 2 h | sombre |  |
| `captures/telephone/accueil-duree-1mois-clair.png` | téléphone | Accueil | curseur au dernier cran, 1 mois | clair |  |
| `captures/telephone/accueil-duree-1mois-sombre.png` | téléphone | Accueil | curseur au dernier cran, 1 mois | sombre |  |
| `captures/telephone/accueil-clavier-clair.png` | téléphone | Accueil | clavier ouvert, champ vide au focus | clair | Bande rose pâle en haut, de 0 à 135 px : voir observations. Le clavier et ses couleurs sont au système. |
| `captures/telephone/accueil-clavier-sombre.png` | téléphone | Accueil | clavier ouvert, champ vide au focus | sombre | Même bande claire, en mode sombre. |
| `captures/telephone/accueil-code-partiel-clair.png` | téléphone | Accueil | clavier ouvert, 3 caractères sur 6, « Rejoindre » inactif | clair |  |
| `captures/telephone/accueil-code-partiel-sombre.png` | téléphone | Accueil | clavier ouvert, 3 caractères sur 6, « Rejoindre » inactif | sombre |  |
| `captures/telephone/accueil-code-complet-clair.png` | téléphone | Accueil | clavier ouvert, code complet, « Rejoindre » actif | clair |  |
| `captures/telephone/accueil-code-complet-sombre.png` | téléphone | Accueil | clavier ouvert, code complet, « Rejoindre » actif | sombre |  |
| `captures/telephone/accueil-code-faux-clavier-clair.png` | téléphone | Accueil | code inconnu, clavier ouvert | clair |  |
| `captures/telephone/accueil-code-faux-clavier-sombre.png` | téléphone | Accueil | code inconnu, clavier ouvert | sombre |  |
| `captures/telephone/accueil-code-faux-clair.png` | téléphone | Accueil | code inconnu, clavier fermé | clair |  |
| `captures/telephone/accueil-code-faux-sombre.png` | téléphone | Accueil | code inconnu, clavier fermé | sombre |  |
| `captures/telephone/accueil-code-saisi-clair.png` | téléphone | Accueil | code complet, clavier fermé, aucun message | clair |  |
| `captures/telephone/accueil-code-saisi-sombre.png` | téléphone | Accueil | code complet, clavier fermé, aucun message | sombre |  |
| `captures/telephone/accueil-console-developpement-clair.png` | téléphone | Accueil | code inconnu, à la fermeture du clavier : console de développement d'Unity par-dessus l'écran | clair | La console n'existe que dans une build de développement : à ne pas montrer aux critiques comme du design. L'erreur qu'elle rapporte est un fait. |
| `captures/telephone/accueil-console-developpement-sombre.png` | téléphone | Accueil | code inconnu, à la fermeture du clavier : console de développement d'Unity par-dessus l'écran | sombre | Idem. |
| `captures/telephone/feuille-couleur-aucune-clair.png` | téléphone | Feuille du parcours | choix de la couleur, aucune choisie, « Entrer dans la partie » inactif | clair |  |
| `captures/telephone/feuille-couleur-aucune-sombre.png` | téléphone | Feuille du parcours | choix de la couleur, aucune choisie, « Entrer dans la partie » inactif | sombre |  |
| `captures/telephone/feuille-couleur-3-clair.png` | téléphone | Feuille du parcours | choix de la couleur, troisième pastille choisie (ocre) | clair |  |
| `captures/telephone/feuille-couleur-3-sombre.png` | téléphone | Feuille du parcours | choix de la couleur, troisième pastille choisie (ocre) | sombre |  |
| `captures/telephone/feuille-couleur-8-clair.png` | téléphone | Feuille du parcours | choix de la couleur, huitième pastille choisie (mauve) | clair |  |
| `captures/telephone/feuille-couleur-8-sombre.png` | téléphone | Feuille du parcours | choix de la couleur, huitième pastille choisie (mauve) | sombre |  |

## Banc Unity

| Fichier | Source | Écran | État | Mode | Note |
|---|---|---|---|---|---|
| `captures/unity/attente-normal-clair.png` | banc Unity | Attente | normal | clair |  |
| `captures/unity/attente-normal-sombre.png` | banc Unity | Attente | normal | sombre |  |
| `captures/unity/attente-normal-clair-200.png` | banc Unity | Attente | normal | clair | 200 % |
| `captures/unity/attente-normal-sombre-200.png` | banc Unity | Attente | normal | sombre | 200 % |
| `captures/unity/attente-echec-clair.png` | banc Unity | Attente | échec | clair |  |
| `captures/unity/attente-echec-sombre.png` | banc Unity | Attente | échec | sombre |  |
| `captures/unity/attente-echec-clair-200.png` | banc Unity | Attente | échec | clair | 200 % |
| `captures/unity/attente-echec-sombre-200.png` | banc Unity | Attente | échec | sombre | 200 % |
| `captures/unity/mise-a-jour-normal-clair.png` | banc Unity | Mise à jour | normal | clair |  |
| `captures/unity/mise-a-jour-normal-sombre.png` | banc Unity | Mise à jour | normal | sombre |  |
| `captures/unity/mise-a-jour-normal-clair-200.png` | banc Unity | Mise à jour | normal | clair | 200 % |
| `captures/unity/mise-a-jour-normal-sombre-200.png` | banc Unity | Mise à jour | normal | sombre | 200 % |
| `captures/unity/mise-a-jour-normal-defile-clair-200.png` | banc Unity | Mise à jour | normal, défilé en bas | clair | 200 % |
| `captures/unity/mise-a-jour-normal-defile-sombre-200.png` | banc Unity | Mise à jour | normal, défilé en bas | sombre | 200 % |
| `captures/unity/connexion-normal-clair.png` | banc Unity | Connexion | normal | clair |  |
| `captures/unity/connexion-normal-sombre.png` | banc Unity | Connexion | normal | sombre |  |
| `captures/unity/connexion-normal-clair-200.png` | banc Unity | Connexion | normal | clair | 200 % |
| `captures/unity/connexion-normal-sombre-200.png` | banc Unity | Connexion | normal | sombre | 200 % |
| `captures/unity/connexion-en-cours-clair.png` | banc Unity | Connexion | en cours | clair |  |
| `captures/unity/connexion-en-cours-sombre.png` | banc Unity | Connexion | en cours | sombre |  |
| `captures/unity/connexion-erreur-clair.png` | banc Unity | Connexion | message d'erreur | clair |  |
| `captures/unity/connexion-erreur-sombre.png` | banc Unity | Connexion | message d'erreur | sombre |  |
| `captures/unity/connexion-erreur-clair-200.png` | banc Unity | Connexion | message d'erreur | clair | 200 % |
| `captures/unity/connexion-erreur-sombre-200.png` | banc Unity | Connexion | message d'erreur | sombre | 200 % |
| `captures/unity/connexion-hors-ligne-clair.png` | banc Unity | Connexion | hors ligne, bouton désactivé, bandeau | clair |  |
| `captures/unity/connexion-hors-ligne-sombre.png` | banc Unity | Connexion | hors ligne, bouton désactivé, bandeau | sombre |  |
| `captures/unity/connexion-bandeau-clair.png` | banc Unity | Connexion | bandeau, session remplacée | clair |  |
| `captures/unity/connexion-bandeau-sombre.png` | banc Unity | Connexion | bandeau, session remplacée | sombre |  |
| `captures/unity/connexion-bandeau-clair-200.png` | banc Unity | Connexion | bandeau, session remplacée | clair | 200 % |
| `captures/unity/connexion-bandeau-sombre-200.png` | banc Unity | Connexion | bandeau, session remplacée | sombre | 200 % |
| `captures/unity/pseudo-vide-clair.png` | banc Unity | Pseudo | vide, sans focus | clair | dans l'app le champ prend le focus à l'arrivée : l'état courant est pseudo-clavier |
| `captures/unity/pseudo-vide-sombre.png` | banc Unity | Pseudo | vide, sans focus | sombre | dans l'app le champ prend le focus à l'arrivée : l'état courant est pseudo-clavier |
| `captures/unity/pseudo-vide-clair-200.png` | banc Unity | Pseudo | vide, sans focus | clair | 200 % |
| `captures/unity/pseudo-vide-sombre-200.png` | banc Unity | Pseudo | vide, sans focus | sombre | 200 % |
| `captures/unity/pseudo-verification-clair.png` | banc Unity | Pseudo | vérification | clair |  |
| `captures/unity/pseudo-verification-sombre.png` | banc Unity | Pseudo | vérification | sombre |  |
| `captures/unity/pseudo-disponible-clair.png` | banc Unity | Pseudo | disponible | clair |  |
| `captures/unity/pseudo-disponible-sombre.png` | banc Unity | Pseudo | disponible | sombre |  |
| `captures/unity/pseudo-disponible-clair-200.png` | banc Unity | Pseudo | disponible | clair | 200 % |
| `captures/unity/pseudo-disponible-sombre-200.png` | banc Unity | Pseudo | disponible | sombre | 200 % |
| `captures/unity/pseudo-hors-du-jeu-clair.png` | banc Unity | Pseudo | caractère hors du jeu | clair |  |
| `captures/unity/pseudo-hors-du-jeu-sombre.png` | banc Unity | Pseudo | caractère hors du jeu | sombre |  |
| `captures/unity/pseudo-pris-clair.png` | banc Unity | Pseudo | déjà pris | clair |  |
| `captures/unity/pseudo-pris-sombre.png` | banc Unity | Pseudo | déjà pris | sombre |  |
| `captures/unity/pseudo-serveur-injoignable-clair.png` | banc Unity | Pseudo | serveur injoignable, Réessayer | clair |  |
| `captures/unity/pseudo-serveur-injoignable-sombre.png` | banc Unity | Pseudo | serveur injoignable, Réessayer | sombre |  |
| `captures/unity/pseudo-serveur-injoignable-clair-200.png` | banc Unity | Pseudo | serveur injoignable, Réessayer | clair | 200 % |
| `captures/unity/pseudo-serveur-injoignable-sombre-200.png` | banc Unity | Pseudo | serveur injoignable, Réessayer | sombre | 200 % |
| `captures/unity/pseudo-hors-ligne-clair.png` | banc Unity | Pseudo | hors ligne, bandeau | clair |  |
| `captures/unity/pseudo-hors-ligne-sombre.png` | banc Unity | Pseudo | hors ligne, bandeau | sombre |  |
| `captures/unity/pseudo-hors-ligne-clair-200.png` | banc Unity | Pseudo | hors ligne, bandeau | clair | 200 % |
| `captures/unity/pseudo-hors-ligne-sombre-200.png` | banc Unity | Pseudo | hors ligne, bandeau | sombre | 200 % |
| `captures/unity/pseudo-clavier-clair.png` | banc Unity | Pseudo | vide, clavier ouvert | clair | plaque grise du banc à la place du clavier |
| `captures/unity/pseudo-clavier-sombre.png` | banc Unity | Pseudo | vide, clavier ouvert | sombre | plaque grise du banc à la place du clavier |
| `captures/unity/pseudo-clavier-clair-200.png` | banc Unity | Pseudo | vide, clavier ouvert | clair | 200 % ; plaque du banc pour le clavier |
| `captures/unity/pseudo-clavier-sombre-200.png` | banc Unity | Pseudo | vide, clavier ouvert | sombre | 200 % ; plaque du banc pour le clavier |
| `captures/unity/pseudo-disponible-clavier-clair.png` | banc Unity | Pseudo | disponible, clavier ouvert | clair | plaque du banc pour le clavier |
| `captures/unity/pseudo-disponible-clavier-sombre.png` | banc Unity | Pseudo | disponible, clavier ouvert | sombre | plaque du banc pour le clavier |
| `captures/unity/pseudo-disponible-clavier-clair-200.png` | banc Unity | Pseudo | disponible, clavier ouvert | clair | 200 % ; plaque du banc pour le clavier |
| `captures/unity/pseudo-disponible-clavier-sombre-200.png` | banc Unity | Pseudo | disponible, clavier ouvert | sombre | 200 % ; plaque du banc pour le clavier |
| `captures/unity/accueil-repos-clair.png` | banc Unity | Accueil | repos | clair |  |
| `captures/unity/accueil-repos-sombre.png` | banc Unity | Accueil | repos | sombre |  |
| `captures/unity/accueil-repos-clair-200.png` | banc Unity | Accueil | repos | clair | 200 % |
| `captures/unity/accueil-repos-sombre-200.png` | banc Unity | Accueil | repos | sombre | 200 % |
| `captures/unity/accueil-repos-defile-clair-200.png` | banc Unity | Accueil | repos, défilé en bas | clair | 200 % |
| `captures/unity/accueil-repos-defile-sombre-200.png` | banc Unity | Accueil | repos, défilé en bas | sombre | 200 % |
| `captures/unity/accueil-clavier-clair.png` | banc Unity | Accueil | clavier ouvert | clair | plaque du banc pour le clavier |
| `captures/unity/accueil-clavier-sombre.png` | banc Unity | Accueil | clavier ouvert | sombre | plaque du banc pour le clavier |
| `captures/unity/accueil-clavier-clair-200.png` | banc Unity | Accueil | clavier ouvert | clair | 200 % ; plaque du banc pour le clavier |
| `captures/unity/accueil-clavier-sombre-200.png` | banc Unity | Accueil | clavier ouvert | sombre | 200 % ; plaque du banc pour le clavier |
| `captures/unity/accueil-code-refuse-clair.png` | banc Unity | Accueil | code refusé | clair |  |
| `captures/unity/accueil-code-refuse-sombre.png` | banc Unity | Accueil | code refusé | sombre |  |
| `captures/unity/accueil-code-refuse-clair-200.png` | banc Unity | Accueil | code refusé | clair | 200 % |
| `captures/unity/accueil-code-refuse-sombre-200.png` | banc Unity | Accueil | code refusé | sombre | 200 % |
| `captures/unity/accueil-code-refuse-clavier-clair.png` | banc Unity | Accueil | code refusé, clavier ouvert | clair | plaque du banc pour le clavier |
| `captures/unity/accueil-code-refuse-clavier-sombre.png` | banc Unity | Accueil | code refusé, clavier ouvert | sombre | plaque du banc pour le clavier |
| `captures/unity/accueil-code-refuse-clavier-clair-200.png` | banc Unity | Accueil | code refusé, clavier ouvert | clair | 200 % ; plaque du banc pour le clavier |
| `captures/unity/accueil-code-refuse-clavier-sombre-200.png` | banc Unity | Accueil | code refusé, clavier ouvert | sombre | 200 % ; plaque du banc pour le clavier |
| `captures/unity/accueil-code-hors-ligne-clair.png` | banc Unity | Accueil | code non vérifié, hors ligne | clair |  |
| `captures/unity/accueil-code-hors-ligne-sombre.png` | banc Unity | Accueil | code non vérifié, hors ligne | sombre |  |
| `captures/unity/accueil-code-valide-clair.png` | banc Unity | Accueil | code complet, Rejoindre actif | clair |  |
| `captures/unity/accueil-code-valide-sombre.png` | banc Unity | Accueil | code complet, Rejoindre actif | sombre |  |
| `captures/unity/accueil-chargement-clair.png` | banc Unity | Accueil | chargement, vérification du code | clair |  |
| `captures/unity/accueil-chargement-sombre.png` | banc Unity | Accueil | chargement, vérification du code | sombre |  |
| `captures/unity/accueil-chargement-creer-clair.png` | banc Unity | Accueil | chargement, création | clair |  |
| `captures/unity/accueil-chargement-creer-sombre.png` | banc Unity | Accueil | chargement, création | sombre |  |
| `captures/unity/accueil-serveur-injoignable-clair.png` | banc Unity | Accueil | serveur injoignable sous Rejoindre | clair |  |
| `captures/unity/accueil-serveur-injoignable-sombre.png` | banc Unity | Accueil | serveur injoignable sous Rejoindre | sombre |  |
| `captures/unity/accueil-serveur-injoignable-clair-200.png` | banc Unity | Accueil | serveur injoignable sous Rejoindre | clair | 200 % |
| `captures/unity/accueil-serveur-injoignable-sombre-200.png` | banc Unity | Accueil | serveur injoignable sous Rejoindre | sombre | 200 % |
| `captures/unity/accueil-creer-injoignable-clair.png` | banc Unity | Accueil | serveur injoignable sous Créer | clair |  |
| `captures/unity/accueil-creer-injoignable-sombre.png` | banc Unity | Accueil | serveur injoignable sous Créer | sombre |  |
| `captures/unity/feuille-avertissement-clair.png` | banc Unity | Feuille du parcours | avertissement | clair |  |
| `captures/unity/feuille-avertissement-sombre.png` | banc Unity | Feuille du parcours | avertissement | sombre |  |
| `captures/unity/feuille-avertissement-clair-200.png` | banc Unity | Feuille du parcours | avertissement | clair | 200 % |
| `captures/unity/feuille-avertissement-sombre-200.png` | banc Unity | Feuille du parcours | avertissement | sombre | 200 % |
| `captures/unity/feuille-avertissement-defile-clair-200.png` | banc Unity | Feuille du parcours | avertissement, défilé en bas | clair | 200 % |
| `captures/unity/feuille-avertissement-defile-sombre-200.png` | banc Unity | Feuille du parcours | avertissement, défilé en bas | sombre | 200 % |
| `captures/unity/feuille-couleur-chargement-clair.png` | banc Unity | Feuille du parcours | couleur, chargement | clair |  |
| `captures/unity/feuille-couleur-chargement-sombre.png` | banc Unity | Feuille du parcours | couleur, chargement | sombre |  |
| `captures/unity/feuille-couleur-sans-choix-clair.png` | banc Unity | Feuille du parcours | couleur, prête sans choix | clair |  |
| `captures/unity/feuille-couleur-sans-choix-sombre.png` | banc Unity | Feuille du parcours | couleur, prête sans choix | sombre |  |
| `captures/unity/feuille-couleur-sans-choix-clair-200.png` | banc Unity | Feuille du parcours | couleur, prête sans choix | clair | 200 % |
| `captures/unity/feuille-couleur-sans-choix-sombre-200.png` | banc Unity | Feuille du parcours | couleur, prête sans choix | sombre | 200 % |
| `captures/unity/feuille-couleur-choisie-clair.png` | banc Unity | Feuille du parcours | couleur, prête avec choix | clair |  |
| `captures/unity/feuille-couleur-choisie-sombre.png` | banc Unity | Feuille du parcours | couleur, prête avec choix | sombre |  |
| `captures/unity/feuille-couleur-choisie-clair-200.png` | banc Unity | Feuille du parcours | couleur, prête avec choix | clair | 200 % |
| `captures/unity/feuille-couleur-choisie-sombre-200.png` | banc Unity | Feuille du parcours | couleur, prête avec choix | sombre | 200 % |
| `captures/unity/feuille-couleur-choisie-defile-clair-200.png` | banc Unity | Feuille du parcours | couleur, prête avec choix, défilé en bas | clair | 200 % |
| `captures/unity/feuille-couleur-choisie-defile-sombre-200.png` | banc Unity | Feuille du parcours | couleur, prête avec choix, défilé en bas | sombre | 200 % |
| `captures/unity/feuille-couleur-entree-en-cours-clair.png` | banc Unity | Feuille du parcours | couleur, entrée en cours | clair |  |
| `captures/unity/feuille-couleur-entree-en-cours-sombre.png` | banc Unity | Feuille du parcours | couleur, entrée en cours | sombre |  |
| `captures/unity/feuille-couleur-prise-clair.png` | banc Unity | Feuille du parcours | couleur prise | clair | titre hors de vue : l'app défile jusqu'au message |
| `captures/unity/feuille-couleur-prise-sombre.png` | banc Unity | Feuille du parcours | couleur prise | sombre | titre hors de vue : l'app défile jusqu'au message |
| `captures/unity/feuille-couleur-prise-clair-200.png` | banc Unity | Feuille du parcours | couleur prise | clair | 200 % |
| `captures/unity/feuille-couleur-prise-sombre-200.png` | banc Unity | Feuille du parcours | couleur prise | sombre | 200 % |
| `captures/unity/feuille-couleur-echec-clair.png` | banc Unity | Feuille du parcours | couleurs en échec | clair |  |
| `captures/unity/feuille-couleur-echec-sombre.png` | banc Unity | Feuille du parcours | couleurs en échec | sombre |  |
| `captures/unity/feuille-couleur-echec-clair-200.png` | banc Unity | Feuille du parcours | couleurs en échec | clair | 200 % |
| `captures/unity/feuille-couleur-echec-sombre-200.png` | banc Unity | Feuille du parcours | couleurs en échec | sombre | 200 % |
| `captures/unity/feuille-couleur-echec-defile-clair-200.png` | banc Unity | Feuille du parcours | couleurs en échec, défilé en bas | clair | 200 % |
| `captures/unity/feuille-couleur-echec-defile-sombre-200.png` | banc Unity | Feuille du parcours | couleurs en échec, défilé en bas | sombre | 200 % |
| `captures/unity/feuille-couleur-entree-injoignable-clair.png` | banc Unity | Feuille du parcours | entrée injoignable | clair | corps défilé de 6 dp par l'app |
| `captures/unity/feuille-couleur-entree-injoignable-sombre.png` | banc Unity | Feuille du parcours | entrée injoignable | sombre | corps défilé de 6 dp par l'app |
| `captures/unity/modale-pseudo-clair.png` | banc Unity | Modale | confirmation du pseudo | clair |  |
| `captures/unity/modale-pseudo-sombre.png` | banc Unity | Modale | confirmation du pseudo | sombre |  |
| `captures/unity/modale-pseudo-clair-200.png` | banc Unity | Modale | confirmation du pseudo | clair | 200 % |
| `captures/unity/modale-pseudo-sombre-200.png` | banc Unity | Modale | confirmation du pseudo | sombre | 200 % |
| `captures/unity/modale-pseudo-en-cours-clair.png` | banc Unity | Modale | confirmation du pseudo, envoi en cours | clair |  |
| `captures/unity/modale-pseudo-en-cours-sombre.png` | banc Unity | Modale | confirmation du pseudo, envoi en cours | sombre |  |
| `captures/unity/modale-compte-banni-clair.png` | banc Unity | Modale | compte banni | clair |  |
| `captures/unity/modale-compte-banni-sombre.png` | banc Unity | Modale | compte banni | sombre |  |
| `captures/unity/modale-compte-banni-clair-200.png` | banc Unity | Modale | compte banni | clair | 200 % |
| `captures/unity/modale-compte-banni-sombre-200.png` | banc Unity | Modale | compte banni | sombre | 200 % |
| `captures/unity/bandeau-une-ligne-clair.png` | banc Unity | Bandeau | une ligne | clair | fond uni couleur du sol ; texte que l'app n'affiche pas encore |
| `captures/unity/bandeau-une-ligne-sombre.png` | banc Unity | Bandeau | une ligne | sombre | fond uni couleur du sol ; texte que l'app n'affiche pas encore |
| `captures/unity/bandeau-session-perdue-clair.png` | banc Unity | Bandeau | session perdue, deux lignes | clair | fond uni couleur du sol ; dans l'app, sur Connexion |
| `captures/unity/bandeau-session-perdue-sombre.png` | banc Unity | Bandeau | session perdue, deux lignes | sombre | fond uni couleur du sol ; dans l'app, sur Connexion |
| `captures/unity/bandeau-session-perdue-clair-200.png` | banc Unity | Bandeau | session perdue | clair | 200 % ; fond uni couleur du sol |
| `captures/unity/bandeau-session-perdue-sombre-200.png` | banc Unity | Bandeau | session perdue | sombre | 200 % ; fond uni couleur du sol |
| `captures/unity/bandeau-deux-lignes-clair.png` | banc Unity | Bandeau | pas de réseau, deux lignes | clair | fond uni couleur du sol |
| `captures/unity/bandeau-deux-lignes-sombre.png` | banc Unity | Bandeau | pas de réseau, deux lignes | sombre | fond uni couleur du sol |
| `captures/unity/bandeau-trois-lignes-clair.png` | banc Unity | Bandeau | serveur injoignable, trois lignes | clair | fond uni couleur du sol |
| `captures/unity/bandeau-trois-lignes-sombre.png` | banc Unity | Bandeau | serveur injoignable, trois lignes | sombre | fond uni couleur du sol |
| `captures/unity/bandeau-trois-lignes-clair-200.png` | banc Unity | Bandeau | serveur injoignable | clair | 200 % ; six lignes ; fond uni couleur du sol |
| `captures/unity/bandeau-trois-lignes-sombre-200.png` | banc Unity | Bandeau | serveur injoignable | sombre | 200 % ; six lignes ; fond uni couleur du sol |
| `captures/unity/bandeau-action-clair.png` | banc Unity | Bandeau | avec action Réessayer | clair | fond uni couleur du sol ; état que l'app ne lève pas encore |
| `captures/unity/bandeau-action-sombre.png` | banc Unity | Bandeau | avec action Réessayer | sombre | fond uni couleur du sol ; état que l'app ne lève pas encore |
| `captures/unity/bandeau-action-clair-200.png` | banc Unity | Bandeau | avec action Réessayer | clair | 200 % ; état que l'app ne lève pas encore |
| `captures/unity/bandeau-action-sombre-200.png` | banc Unity | Bandeau | avec action Réessayer | sombre | 200 % ; état que l'app ne lève pas encore |
| `captures/unity/attribution-clair.png` | banc Unity | Attribution Mapbox | normal | clair | fond uni couleur du sol ; sans barre de gestes, la plaque touche le bas |
| `captures/unity/attribution-sombre.png` | banc Unity | Attribution Mapbox | normal | sombre | fond uni couleur du sol ; sans barre de gestes, la plaque touche le bas |
| `captures/unity/attribution-clair-200.png` | banc Unity | Attribution Mapbox | normal | clair | 200 % ; trois lignes |
| `captures/unity/attribution-sombre-200.png` | banc Unity | Attribution Mapbox | normal | sombre | 200 % ; trois lignes |

## Site et maquettes

| Fichier | Source | Écran | État | Mode | Note |
|---|---|---|---|---|---|
| `captures/site/cgu-mobile-clair.png` | navigateur | cgu | mobile 390x844, première vue | clair | échelle 2 ; police Segoe UI (Roboto absente du poste) |
| `captures/site/cgu-mobile-sombre.png` | navigateur | cgu | mobile 390x844, première vue | sombre | échelle 2 ; Segoe UI |
| `captures/site/cgu-mobile-pleine-clair.png` | navigateur | cgu | mobile, pleine page (3162 px CSS) | clair | échelle 2 ; Segoe UI |
| `captures/site/cgu-mobile-pleine-sombre.png` | navigateur | cgu | mobile, pleine page (3162 px CSS) | sombre | échelle 2 ; Segoe UI |
| `captures/site/cgu-bureau-clair.png` | navigateur | cgu | bureau 1440x900, première vue | clair | échelle 1 ; Segoe UI |
| `captures/site/cgu-bureau-sombre.png` | navigateur | cgu | bureau 1440x900, première vue | sombre | échelle 1 ; Segoe UI |
| `captures/site/cgu-bureau-pleine-clair.png` | navigateur | cgu | bureau, pleine page (2344 px) | clair | échelle 1 ; Segoe UI |
| `captures/site/cgu-bureau-pleine-sombre.png` | navigateur | cgu | bureau, pleine page (2344 px) | sombre | échelle 1 ; Segoe UI |
| `captures/site/confidentialite-mobile-clair.png` | navigateur | confidentialite | mobile 390x844, première vue | clair | échelle 2 ; Segoe UI |
| `captures/site/confidentialite-mobile-sombre.png` | navigateur | confidentialite | mobile 390x844, première vue | sombre | échelle 2 ; Segoe UI |
| `captures/site/confidentialite-mobile-pleine-clair.png` | navigateur | confidentialite | mobile, pleine page (7438 px CSS) | clair | échelle 2, 780x14876, recollée de trois tranches ; Segoe UI |
| `captures/site/confidentialite-mobile-pleine-sombre.png` | navigateur | confidentialite | mobile, pleine page (7438 px CSS) | sombre | échelle 2, 780x14876, recollée de trois tranches ; Segoe UI |
| `captures/site/confidentialite-bureau-clair.png` | navigateur | confidentialite | bureau 1440x900, première vue | clair | échelle 1 ; Segoe UI |
| `captures/site/confidentialite-bureau-sombre.png` | navigateur | confidentialite | bureau 1440x900, première vue | sombre | échelle 1 ; Segoe UI |
| `captures/site/confidentialite-bureau-pleine-clair.png` | navigateur | confidentialite | bureau, pleine page (5455 px) | clair | échelle 1 ; Segoe UI |
| `captures/site/confidentialite-bureau-pleine-sombre.png` | navigateur | confidentialite | bureau, pleine page (5455 px) | sombre | échelle 1 ; Segoe UI |
| `captures/site/suppression-du-compte-mobile-clair.png` | navigateur | suppression-du-compte | mobile, première vue (champ vide) | clair | échelle 2 ; Segoe UI |
| `captures/site/suppression-du-compte-mobile-sombre.png` | navigateur | suppression-du-compte | mobile, première vue (champ vide) | sombre | échelle 2 ; Segoe UI |
| `captures/site/suppression-du-compte-mobile-pleine-clair.png` | navigateur | suppression-du-compte | mobile, pleine page | clair | identique à la première vue : la page tient dans la fenêtre |
| `captures/site/suppression-du-compte-mobile-pleine-sombre.png` | navigateur | suppression-du-compte | mobile, pleine page | sombre | identique à la première vue |
| `captures/site/suppression-du-compte-bureau-clair.png` | navigateur | suppression-du-compte | bureau 1440x900, première vue | clair | échelle 1 ; Segoe UI |
| `captures/site/suppression-du-compte-bureau-sombre.png` | navigateur | suppression-du-compte | bureau 1440x900, première vue | sombre | échelle 1 ; Segoe UI |
| `captures/site/suppression-du-compte-bureau-pleine-clair.png` | navigateur | suppression-du-compte | bureau, pleine page | clair | identique à la première vue |
| `captures/site/suppression-du-compte-bureau-pleine-sombre.png` | navigateur | suppression-du-compte | bureau, pleine page | sombre | identique à la première vue |
| `captures/site/suppression-du-compte-mot-ecrit-clair.png` | reconstitution | suppression-du-compte | mot écrit, bouton Google | clair | copie avec bouchon local, bouton Google factice |
| `captures/site/suppression-du-compte-mot-ecrit-sombre.png` | reconstitution | suppression-du-compte | mot écrit, bouton Google | sombre | bouchon local, bouton factice |
| `captures/site/suppression-du-compte-preparation-en-echec-clair.png` | reconstitution | suppression-du-compte | préparation en échec, Réessayer | clair | bouchon local |
| `captures/site/suppression-du-compte-preparation-en-echec-sombre.png` | reconstitution | suppression-du-compte | préparation en échec, Réessayer | sombre | bouchon local |
| `captures/site/suppression-du-compte-preparation-trop-d-essais-clair.png` | reconstitution | suppression-du-compte | préparation refusée (429), Réessayer | clair | bouchon local |
| `captures/site/suppression-du-compte-preparation-trop-d-essais-sombre.png` | reconstitution | suppression-du-compte | préparation refusée (429), Réessayer | sombre | bouchon local |
| `captures/site/suppression-du-compte-supprime-clair.png` | reconstitution | suppression-du-compte | compte supprimé (204) | clair | bouchon local |
| `captures/site/suppression-du-compte-supprime-sombre.png` | reconstitution | suppression-du-compte | compte supprimé (204) | sombre | bouchon local |
| `captures/site/suppression-du-compte-compte-introuvable-clair.png` | reconstitution | suppression-du-compte | aucun compte lié (404) | clair | bouchon local, bouton factice |
| `captures/site/suppression-du-compte-compte-introuvable-sombre.png` | reconstitution | suppression-du-compte | aucun compte lié (404) | sombre | bouchon local, bouton factice |
| `captures/site/suppression-du-compte-google-indisponible-clair.png` | reconstitution | suppression-du-compte | Google ne répond pas (503) | clair | bouchon local, bouton factice |
| `captures/site/suppression-du-compte-google-indisponible-sombre.png` | reconstitution | suppression-du-compte | Google ne répond pas (503) | sombre | bouchon local, bouton factice |
| `captures/site/suppression-du-compte-trop-d-essais-clair.png` | reconstitution | suppression-du-compte | trop d'essais (429) | clair | bouchon local, bouton factice |
| `captures/site/suppression-du-compte-trop-d-essais-sombre.png` | reconstitution | suppression-du-compte | trop d'essais (429) | sombre | bouchon local, bouton factice |
| `captures/site/suppression-du-compte-connexion-expiree-clair.png` | reconstitution | suppression-du-compte | connexion expirée (401) | clair | bouchon local, bouton factice |
| `captures/site/suppression-du-compte-connexion-expiree-sombre.png` | reconstitution | suppression-du-compte | connexion expirée (401) | sombre | bouchon local, bouton factice |
| `captures/site/suppression-du-compte-sort-inconnu-clair.png` | reconstitution | suppression-du-compte | réseau coupé à l'envoi, sort inconnu | clair | bouchon local, bouton factice |
| `captures/site/suppression-du-compte-sort-inconnu-sombre.png` | reconstitution | suppression-du-compte | réseau coupé à l'envoi, sort inconnu | sombre | bouchon local, bouton factice |
| `captures/site/suppression-du-compte-sans-javascript-clair.png` | reconstitution | suppression-du-compte | sans JavaScript | clair | copie sans script, noscript rendu en bloc ordinaire |
| `captures/site/suppression-du-compte-sans-javascript-sombre.png` | reconstitution | suppression-du-compte | sans JavaScript | sombre | copie sans script |
| `captures/maquettes/jeu-etat-nominal-clair.png` | navigateur | jeu | état nominal (delta et recentrer) | clair | planche isolée 360x800 échelle 2, animations figées |
| `captures/maquettes/jeu-etat-nominal-sans-delta-clair.png` | navigateur | jeu | nominal, showDelta=false | clair |  |
| `captures/maquettes/jeu-etat-nominal-sans-recentrer-clair.png` | navigateur | jeu | nominal, showRecentrer=false | clair |  |
| `captures/maquettes/jeu-etat-nominal-sans-delta-ni-recentrer-clair.png` | navigateur | jeu | nominal, au repos (ni delta ni recentrer) | clair |  |
| `captures/maquettes/jeu-mode-sombre-sombre.png` | navigateur | jeu | planche « mode sombre » (delta et recentrer) | sombre |  |
| `captures/maquettes/jeu-mode-sombre-sans-delta-sombre.png` | navigateur | jeu | mode sombre, showDelta=false | sombre |  |
| `captures/maquettes/jeu-mode-sombre-sans-recentrer-sombre.png` | navigateur | jeu | mode sombre, showRecentrer=false | sombre |  |
| `captures/maquettes/jeu-mode-sombre-sans-delta-ni-recentrer-sombre.png` | navigateur | jeu | mode sombre, au repos | sombre |  |
| `captures/maquettes/jeu-tuile-adverse-en-delai-de-reprise-clair.png` | navigateur | jeu | tuile adverse en délai de reprise | clair |  |
| `captures/maquettes/partie-joueurs-ouvert-par-le-bouton-d-action-clair.png` | navigateur | partie | joueurs | clair |  |
| `captures/maquettes/partie-inviter-clair.png` | navigateur | partie | inviter | clair |  |
| `captures/maquettes/accueil-rejoindre-ou-creer-apres-connexion-clair.png` | navigateur | accueil | rejoindre ou créer | clair |  |
| `captures/maquettes/connexion-nominal-clair.png` | navigateur | connexion | nominal | clair |  |
| `captures/maquettes/journal-modale-depuis-la-pile-d-activite-clair.png` | navigateur | journal | modale depuis la pile d'activité | clair |  |
| `captures/maquettes/parametres-modale-depuis-la-partie-clair.png` | navigateur | parametres | depuis la partie | clair |  |
| `captures/maquettes/parametres-modale-au-menu-hors-partie-clair.png` | navigateur | parametres | au menu, hors partie | clair |  |
| `captures/maquettes/entree-en-partie-non-annulable-clair.png` | navigateur | entree-en-partie | avertissement de sécurité, non annulable | clair |  |
| `captures/maquettes/vue-d-ensemble-planches-clair.png` | navigateur | toutes les planches | vue d'ensemble | clair | échelle 1, fenêtre 1612 px |
| `captures/maquettes/logo-arpendo-sur-fond-clair.png` | navigateur | logo-arpendo | sur #F1EDE2 | clair | SVG rendu en image, sans Roboto : texte en police de repli (Arial) |
| `captures/maquettes/logo-arpendo-roboto-sur-fond-clair.png` | reconstitution | logo-arpendo | sur #F1EDE2, avec Roboto | clair | SVG incorporé dans une page qui charge la police qu'il demande |
| `captures/maquettes/signe-arpendo-sur-fond-clair.png` | navigateur | signe-arpendo | sur #F1EDE2 | clair | les deux signe-arpendo.svg (assets et maquettes) sont identiques |
| `captures/maquettes/signe-arpendo-sur-fond-sombre.png` | navigateur | signe-arpendo | sur #101310 | sombre |  |
| `captures/maquettes/icone-app-sur-fond-clair.png` | navigateur | icone-app | sur #F1EDE2 | clair |  |
| `captures/maquettes/marqueur-face-sur-fond-clair.png` | navigateur | marqueur-face | sur #F1EDE2 | clair |  |
| `captures/maquettes/marqueur-carte-sur-fond-clair.png` | navigateur | marqueur-carte | sur #F1EDE2 | clair |  |
| `captures/maquettes/svg-carte-jeu-clair.png` | navigateur | carte-jeu (SVG) | carte seule | clair |  |
| `captures/maquettes/svg-carte-jeu-sombre.png` | navigateur | carte-jeu-sombre (SVG) | carte seule | sombre |  |
| `captures/maquettes/svg-carte-jeu-cooldown-clair.png` | navigateur | carte-jeu-cooldown (SVG) | carte seule | clair |  |
