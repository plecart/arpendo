# Références extérieures — jeux de territoire et cartes

Relevé du 27 décembre 2026. Quatorze références, chacune avec un principe à reprendre, l'écran d'Arpendo visé et l'origine de l'information.

**Limite à garder en tête.** Je n'ai pas vu ces interfaces : j'ai lu des pages. Trois niveaux de confiance :

- **page lue** : la page a été ouverte et dit ce que je rapporte ;
- **extrait de recherche** : la page refusait la lecture, je n'ai que ce qu'en montre le moteur ;
- **connaissance générale** : je le sais sans source ouverte ici ; à vérifier d'un coup d'œil sur une capture.

Dans chaque fiche, « Principe » vient de la source. « Pour Arpendo » est ma déduction, avec mes propres mesures sur les captures.

**Un mot de métier utile partout.** Le *contraste* compare la clarté de deux couleurs : 1 pour deux clartés identiques, 21 pour du noir sur du blanc. Il ne dit rien de la teinte : un bleu et un rose peuvent avoir un contraste de 1.

## Ce qu'elles disent ensemble

1. **Le fond se tait pour que le jeu parle** (StreetComplete, cartes d'orientation, Apple). Arpendo l'a fait : sa carte est presque sans couleur. Mais elle a gardé le *détail* : files de circulation séparées, cours, édicules sur les toits. Et tant qu'aucun hexagone n'est posé, rien ne parle à la place du fond.
2. **Une frontière se dessine, elle ne se déduit pas de deux aplats** (Red Blob Games, Felt, Dorfromantik). C'est le point le plus rentable. Bleu contre magenta : contraste 1,18. Pomme contre cyan : 1,01. Brique contre émeraude : 1,02. Seule la teinte sépare ces voisins ; en plein soleil ou pour un daltonien, c'est mince.
3. **« C'est à moi » doit se voir avant « c'est à qui »** (Turf). Avec dix couleurs à égalité, le joueur doit se souvenir de la sienne.
4. **Peu de couleurs, mais posées en grand** (Cult of the Lamb, Shine). Arpendo a une palette sobre *et* de petites surfaces : signe de 96 dp au centre d'un écran vide. La sobriété vient du nombre de couleurs, pas de leur taille.

## Tracer le territoire

### 1. Red Blob Games — la frontière reste à l'intérieur

- Lien : https://www.redblobgames.com/x/1744-territory-outline/
- Provenance : **page lue**.
- **Principe.** Chaque empire reçoit un trait flou, coupé à sa propre limite : la partie floue ne déborde jamais chez le voisin. Deux empires qui se touchent montrent donc chacun leur bord, côte à côte.
- **Pour Arpendo — écran Jeu.** Aujourd'hui, la spec (`02-specification-ux.md` §3.3) demande un seul trait de 1 dp, sombre à 25 %, commun à tous. Essayer une bande vers l'intérieur : couleur du joueur renforcée au bord, qui revient à la teinte exacte en 4 à 6 dp (mon hypothèse). La masse garde sa couleur franche et le bord dit où elle s'arrête. À estomper en vue lointaine, comme le trait actuel. La frontière doit rester lisible là où une route blanche la recouvre : la bande dépasse alors de part et d'autre, ce qu'un trait de 1 dp ne peut pas faire.

### 2. Felt — la couleur du contour se calcule à partir du remplissage

- Lien : https://felt.com/blog/cartography-tips-for-designing-web-maps
- Provenance : **page lue** (la page ne donne pas les seuils).
- **Principe.** Le contour n'est pas une couleur unique pour tous : il est choisi selon la vivacité et la clarté du remplissage. Même famille de teinte, mais assez d'écart pour séparer deux zones voisines.
- **Pour Arpendo — écran Jeu, et pastilles de « Choisis ta couleur » et de la liste Joueurs.** Mesuré : l'encre à 25 % ne donne que 1,27 de contraste sur le violet et 1,35 sur l'émeraude, contre 1,59 sur le pomme et le cyan. Le même trait est visible chez l'un et presque absent chez l'autre. Règle à essayer : bord **foncé** pour les couleurs claires (corail, pomme, cyan, mauve), bord **éclairci** vers le crème pour les foncées (brique, émeraude, violet, bleu). À 50 % de mélange, on obtient 2,5 à 2,7 pour les quatre claires et 2,0 à 2,7 pour les quatre foncées. Ocre et magenta, entre les deux, gagnent à être foncés (2,2 et 2,3, contre 1,8 et 1,7 vers le crème). Les dix teintes ne bougent pas. Change la couleur unique du §3.3.

### 3. Dorfromantik — vérifier l'image en gris, et peu de couleurs par objet

- Lien : https://80.lv/articles/how-dorfromantik-expands-its-cozy-world-through-minimalist-design
- Provenance : **page lue** (entretien avec le studio ; jeu de pose d'hexagones, en vidéo et en boîte).
- **Principe.** Trois règles : au plus cinq couleurs par objet, sinon l'image « grésille » ; chaque palette se contrôle d'abord **en niveaux de gris**, la teinte vient ensuite ; la nuit n'est pas un éclairage, c'est un second jeu de couleurs.
- **Pour Arpendo — écran Jeu.** La troisième règle est déjà appliquée. La deuxième révèle le défaut : passé en gris, le rendu demandé par la spec (`outils/kit/carte-spec-clair.png`) confond presque bleu et magenta. À faire pour toute proposition de carte : la regarder en gris, et si deux voisins fusionnent, c'est le bord (fiches 1 et 2) qui doit les séparer.

### 4. Turf — d'abord « à moi ou pas », puis le reste

- Lien : https://wiki.turfgame.com/en/wiki/Rules
- Provenance : **page lue**.
- **Principe.** Sur la carte, la couleur dit une relation : vert pour mes zones, rouge pour celles des autres, jaune pour les libres. Toucher une zone récemment prise donne le temps d'attente avant de pouvoir la prendre. La lecture utile est immédiate, le détail vient au toucher.
- **Pour Arpendo — écran Jeu.** Ne pas copier les couleurs : les dix sont fixes et disent *qui*. Reprendre l'ordre de lecture : donner **au seul territoire du joueur** un signe de plus, par exemple une bande de bord deux fois plus large, ou un fin liseré crème. Un joueur bleu reconnaît alors son terrain sans se rappeler qu'il est bleu. C'est une marque supplémentaire sur le mien, jamais un affadissement des autres : le §3.3 refuse toute baisse d'opacité, avec raison.

## Dessiner le fond de carte

### 5. StreetComplete — tout ce qui ne sert ni à s'orienter ni à jouer disparaît

- Lien : https://github.com/streetcomplete/streetcomplete-mapstyle
- Provenance : **page lue** (dépôt archivé, l'intention y est écrite).
- **Principe.** Carte pour piétons, conçue pour ne pas distraire des quêtes. Le test n'est pas « est-ce joli ? » mais « est-ce que cela aide à se repérer à pied, ou à jouer ? ». Sinon, l'élément n'est pas affiché du tout : il n'est pas seulement pâli.
- **Pour Arpendo — écran Jeu.** Arpendo pâlit plus qu'il ne retire. Sur `jeu-repos-clair`, le carrefour est une pelote de rubans blancs, une voie à la fois, et les toits sont semés de petites formes grises qui n'aident personne. Sous des couleurs vives, ces formes deviennent des taches foncées, très visibles sur le rendu de la spec. Candidats au retrait : reliefs de toit, cours intérieures, files parallèles d'une même rue. Si le SDK ne permet pas de les filtrer, réduire l'écart entre mur et toit pour ces petits volumes.

### 6. Pokémon GO — des routes très larges, et peu de routes

- Lien : https://blog.mapbox.com/design-a-location-based-game-map-with-mapbox-studio-8cf47528fa80
- Provenance : **extrait de recherche** (tutoriel de Mapbox qui recompose ce style ; page refusée à la lecture). La description du sol, elle, est de **connaissance générale**.
- **Principe.** La signature de cette carte est la **largeur** des rues à l'échelle du piéton, avec juste assez de rues pour se situer. Le sol est une vraie couleur, assez claire et unie : on croit voir un terrain de jeu, pas un plan.
- **Pour Arpendo — écran Jeu, surtout au départ, sans aucun territoire.** Deux gestes : (a) fondre les voies d'un même boulevard en une seule bande à bords propres ; (b) donner plus d'écart entre les surfaces du fond. Mesuré en clair : rue contre immeuble 1,32, sol contre immeuble 1,07. La carte vide ressemble à du papier gaufré. Foncer un peu bâti et sol **dans la même famille beige** suffit ; ne pas y mettre le vert de Pokémon GO, qui heurterait pomme et émeraude (§3.2 l'écarte déjà).

### 7. Strava, cartes de chaleur — sur fond sombre, l'intensité s'inverse

- Lien : https://support.strava.com/en-us/articles/16046277-a-guide-to-strava-heatmaps
- Provenance : **page lue**.
- **Principe.** Une *carte de chaleur* montre où l'on passe le plus. Sur fond clair, plus foncé veut dire plus fort. Sur fond sombre, la règle se retourne : plus clair veut dire plus fort. Une même donnée ne ressort pas de la même façon sur les deux fonds.
- **Pour Arpendo — écran Jeu en sombre.** Les dix couleurs restent identiques dans les deux modes, c'est fixe. Mais sur le sol sombre, trois territoires s'enfoncent : violet 2,3, brique 2,95, émeraude 3,0, contre 8,3 pour le pomme. Certains joueurs ont donc un terrain qui brille et d'autres un trou. C'est le **bord** qui doit s'inverser : éclairci de 30 % vers le crème, il monte à 4,3 (violet), 4,6 (brique) et 4,9 (émeraude) contre le sol. Le remplissage n'a pas changé.

### 8. Carte de course d'orientation — hors écran

- Lien : https://en.wikipedia.org/wiki/Orienteering_map
- Provenance : **page lue**.
- **Principe.** Une carte lue en courant. Trois idées : le terrain normal, la forêt où l'on court bien, reste **blanc** ; chaque famille de couleur a un seul sens (bleu pour l'eau, brun pour le relief, noir pour le construit) ; une nuance s'exprime par des **hachures** de la même couleur, et non par une couleur nouvelle. Le parcours de l'épreuve est imprimé par-dessus, dans un violet qui ne sert à rien d'autre.
- **Pour Arpendo — écran Jeu, tuile adverse en délai de reprise.** La maquette pâlit la tuile et l'entoure de tirets noirs : elle semble moins possédée, alors qu'elle est mieux protégée. Garder la couleur pleine d'Alice et y poser des hachures : même propriétaire, état différent. Cela marche sans distinguer les couleurs, et dans un shader (le petit programme qui colore la carte). Second usage : réserver l'encre sombre et le crème plein au joueur et à la tuile courante, jamais au décor.

## Poser les commandes sur la carte

### 9. Apple, règles pour les cartes — détacher les contrôles, laisser respirer les mentions

- Lien : https://developer.apple.com/design/human-interface-guidelines/maps.md
- Provenance : **page lue** (version texte ; sans `.md`, la même page illustrée).
- **Principe.** Un contrôle posé sur une carte s'en détache par un trait fin ou une ombre légère. Les mentions légales gardent environ 7 points sur les côtés et 10 au-dessus et au-dessous, et paraissent **fixées à la carte**, pas à l'interface. Une zone colorée se place au-dessus des routes si elle doit laisser deviner le terrain, au-dessus des noms si elle doit le cacher.
- **Pour Arpendo — écran Jeu.** L'attribution fait l'inverse : 38 px de marge à gauche, **zéro** en bas, et une plaque de 326 dp avec fond et contour, plus lourde que « Recentrer ». Elle semble être la barre principale du jeu. Lui rendre une marge basse, réduire ou supprimer la plaque si le texte reste lisible sur tous les territoires, et garder le contour franc pour les vraies commandes. Vérifier avant les conditions de Mapbox : la mention doit rester visible.

### 10. Ingress Prime — le geste principal en bas au centre, l'actualité près du pouce

- Lien : https://fevgames.net/ingress-prime-whats-changed/
- Provenance : **page lue** (article de joueurs, à la sortie de la refonte de 2018).
- **Principe.** L'accès principal a quitté le coin haut droit pour un anneau **en bas au centre**, atteint au pouce. Le reste s'organise autour. La dernière alerte se tient en bas, et la toucher ouvre le journal complet.
- **Pour Arpendo — écran Jeu.** Sur la maquette, « Partie » et « Recentrer » sont deux ronds de même taille, empilés à droite, et quatre bulles occupent la gauche : aucun point fort. Donner à « Partie » la place et la taille du geste principal, laisser « Recentrer » nettement plus petit, et ne montrer qu'**une** nouvelle, la dernière, qui ouvre le Journal. Le jeu se joue en marchant : une main, un pouce, un coup d'œil. Une place au centre de l'écran est à essayer, car le joueur y est aussi, plus haut.

### 11. Waze — des objets dessinés d'un trait épais, sur une même grille

- Lien : https://9to5google.com/?p=363648
- Provenance : **page lue** ; complétée par la fiche du studio Pentagram, **lue** aussi : https://www.pentagram.com/work/waze/story
- **Principe.** Les icônes ont gagné un contour noir plus épais qui les fait ressortir sur la carte. Logo, personnages, bulles et icônes sont construits sur **la même grille géométrique** : ils ont l'air de la même famille. Run An Empire a fait pareil en ajoutant un contour blanc aux ressources, pour les rendre plus nettes sur sa carte (**page lue** : https://apps.apple.com/us/app/run-an-empire/id1073986257).
- **Pour Arpendo — marqueur du joueur et icônes de l'écran Jeu.** Le bas de la capsule est du bleu du territoire sur lequel elle se tient : contraste 1,0, seul le trait la sauve. Lui donner un double contour, encre puis crème, visible sur les dix couleurs et sur les deux fonds. Et dessiner pastilles, icônes et marqueur à partir de l'hexagone et du trait du signe : aujourd'hui, viseur fin, barres et roue dentée viennent d'une bibliothèque et n'ont rien d'Arpendo.

## Donner du caractère aux écrans sans carte

### 12. Cult of the Lamb, la pochette — trois couleurs, une seule qui crie

- Lien : https://kotaku.com/best-game-box-art-2022-final-fantasy-cult-of-the-lamb-1849871501/5
- Provenance : **page lue** ; la lecture de la composition est de **connaissance générale**.
- **Principe.** Blanc, noir, rouge, rien d'autre. L'article y voit la force de l'image : la palette porte à elle seule le mélange de mignon et de sinistre. Le musée ACMI dit la même chose (**page lue** : https://www.acmi.net.au/works/122399--cult-of-the-lamb/). De mémoire, le sujet est grand, centré, reconnaissable à sa seule silhouette, et le rouge est réservé à ce qui compte.
- **Pour Arpendo — Connexion, Attente, icône de l'app.** Arpendo a déjà la palette : crème, encre, vert sombre. Il manque la **taille** et l'audace. Essayer la Connexion avec le vert sombre en grand aplat, ou l'hexagone du signe agrandi jusqu'à sortir du cadre, logo intact par ailleurs. Une seule couleur de joueur en éclat, pas les dix. Aujourd'hui, la Connexion est à 91 % du même beige et sa seule couleur vive est le logo Google.

### 13. Shine — deux couleurs de base, un objet trop grand, le reste petit et plus vif

- Lien : https://www.shine.fr/blog/l-illustration-et-la-couleur-2-piliers-du-design-chez-shine/
- Provenance : **page lue**.
- **Principe.** Bleu ciel et blanc dominent ; des jaunes et quelques touches vives réchauffent. Une image se construit ainsi : un objet simple **démesurément grand**, puis de petits éléments **un peu plus saturés**, c'est-à-dire plus vifs, pour l'équilibre. Les formes sont rondes, comme le logo.
- **Pour Arpendo — Accueil, Pseudo, onglet Inviter.** Remplacer « petit signe centré dans du vide » par un seul élément hors d'échelle : les courbes de niveau du signe en très grand derrière le titre, ou le code K7MQ4P aussi grand que l'écran le permet, car il est la raison d'être de l'onglet. Beige et vert font la base ; une ou deux couleurs de joueurs, en petit, donnent la vie. Ne pas importer ses personnages ni ses illustrations : ce serait un autre jeu.

### 14. ExoMiner — les choix rapides se touchent, ils ne se règlent pas

- Lien : https://apps.apple.com/us/app/id1572797969
- Provenance : **page lue** pour les boutons ; la description de l'allure est de **connaissance générale**.
- **Principe.** L'historique des versions mentionne une bascule directe entre x1, x10 et Max : quelques valeurs utiles, visibles, un toucher chacune. Un joueur y salue la direction artistique, sans la décrire. De mémoire, les menus tiennent à des formes plates, franches, et à un bouton d'action très lisible.
- **Pour Arpendo — Accueil, « Durée de la partie ».** Le curseur a huit crans, mais seuls « 30 min » et « 1 mois » sont écrits : il faut glisser pour découvrir les six autres, et l'espacement égal laisse croire à une échelle régulière. Garder les huit valeurs et les **nommer toutes**, soit sous les crans, soit en huit cases à toucher sur deux rangées. La valeur choisie s'affiche en gros : c'est la vraie décision de l'écran.

## Cherché, et non retenu

| Référence | Pourquoi |
|---|---|
| **Arrow Quest** (cité par le mainteneur) | Fiche ouverte : https://apps.apple.com/app/id6473530104. J'ai supposé qu'il s'agit d'« Arrow Quest: Idle defense RPG ». Des joueurs disent l'interface simple et soignée, personne ne dit pourquoi. En tirer un principe serait l'inventer : il faudrait une capture de son menu. |
| INTVL | Territoire formé par des boucles de course, pas par des cases. Rien sur son dessin. Un avis relevé par la recherche regrette une carte peu claire quand plusieurs coureurs passent au même endroit : le problème des fiches 1 à 3. |
| Splatoon | Entretien lu : https://www.engadget.com/2015/05/29/splatoon-producer-on-making-a-nintendo-original/. L'équipe est partie de deux encres pour prendre du terrain, puis a appuyé ce contraste partout. Argument de plus pour montrer les couleurs des joueurs avant la partie ; trop général pour une fiche. |
| Relief suisse | Lu : https://blog.nationalmuseum.ch/en/2024/01/casting-light-on-relief-map-shading/. La lumière vient du haut gauche par convention ; l'inverser fait lire un creux pour une bosse. À retenir si les murs de la carte reçoivent deux tons : la lumière doit suivre l'écran, puisque la caméra tourne. |
| Mapbox Standard | Lu : https://docs.mapbox.com/map-styles/reference/standard/. Style absent du SDK Unity. Confirme l'ordre déjà choisi : zones sous les rues, immeubles au-dessus. |
| Komoot, AllTrails, Citymapper, Pikmin Bloom, Civilization VI | Pages ou extraits vus, sans règle de dessin assez précise pour être reprise. |
| Paper.io dans la rue, Zombies Run, Geocaching, Gaia GPS, IGN Rando | Non approfondis. |

## Ce que cela toucherait dans la spec

Rien n'est décidé ici. À savoir avant de choisir : les fiches 1, 2, 4 et 7 changent la couleur ou la largeur du contour (`02-specification-ux.md` §3.3) ; la fiche 6 change des valeurs du fond (§3.2), à recalculer contre les dix couleurs ; la fiche 8 change le dessin du délai de reprise ; la fiche 10, la place des commandes de l'écran Jeu. Les pourcentages et largeurs proposés sont des points de départ, à juger sur le téléphone, dehors.
