# Décision — le dessin du 28 décembre 2026

*Archive non normative. L'état courant est dans le cadrage, la spec UX et l'identité, aux § cités ; ce fichier
conserve le raisonnement, pour qu'il ne soit pas rouvert sans élément nouveau.*

**Date :** 28 décembre 2026. **Déclencheur :** l'audit visuel complet demandé par le mainteneur, qui trouvait
l'interface plate et sans personnalité. Tout le dossier — captures d'avant, critiques, six directions, choix
tour par tour — est dans `documents/audit-visuel/`.

## Ce qui a été décidé, et contre quoi

| § | Avant | Après | Motif |
|---|---|---|---|
| Cadrage §1, UX §1.2 | Roboto partout | Lato ; Roboto pour le nom, Roboto Mono pour le code | La direction choisie, dessinée avec elle |
| Cadrage §5.1, UX §4.1 | « Écran de confirmation explicite » du pseudo | « Définitif » pendant la saisie | Une étape de moins ; la fenêtre répétait ce que la page dit déjà |
| Cadrage §7.2, UX §3.2, §3.3 | Rues au-dessus des tuiles, à 100 % d'opacité | Dans un territoire, sol et rue à la même teinte | Les rues blanches découpaient le territoire en morceaux |
| Cadrage §7.5, UX §7.4 | « dernière capture il y a 2 h » | « il y a 2 h » | Le moins de texte possible |
| Cadrage §11.1, UX §7.2.1, §7.4 | Une ligne permanente, une modale au tap, « Deux onglets, pas trois » | Des nouvelles de 8 s, à plusieurs, et un troisième onglet | La carte doit rester visible, et rien ne doit se perdre |
| Cadrage §16, UX §6 | « Joue prudemment », un paragraphe, avant la couleur | « Lève la tête », deux règles, après la couleur | Personne ne lit un paragraphe ; l'avertissement est la dernière chose vue avant la rue |
| UX §3.4.1 | Coque crème, bandeau à la couleur du joueur | Tout à la couleur du joueur, contour crème | « C'est un personnage qui se balade » |
| UX §7.1 | Deux puces flottantes | Un cadre aux coins rentrants | « Comme si on regardait à l'intérieur » |

**La règle générale** : le moins de texte possible. Un joueur qui marche ne lit pas.

## Trouvé en écrivant les amendements

1. **Éclaircir le sol rapproche les couleurs des joueurs.** À 30 %, la pire paire tombe de 17,1 à 11,9 en vision
   normale (ocre et vert pomme) et de 9,1 à 4,2 en deutéranopie ou protanopie (prune et magenta), pour des
   planchers de 15 et 8 (UX §3.1). Mesuré en OKLab ×100, simulation de Machado 2009. **Retenu** : garder le dessin
   comme départ, et choisir la part à l'essai sur téléphone, trois niveaux côte à côte. **Écarté** : revenir aux
   rues blanches, ou fixer tout de suite 10 %, sans l'avoir vu dehors.
2. **Quatre couleurs du fond corrigées** pour tenir le plancher de 15 du cadrage §7.2 ou garder un relief :
   eau `#CBDCE4` → `#CCDCE4`, mur `#C8C1B1` (12,3) → `#D7D2C5`, rue de nuit `#3F473F` (14,0) → `#3C433C`, et toit
   `#DAD4C5` → `#E3E0D7`, pour que le mur corrigé s'en détache encore. **Écarté** : une exception à la règle.
3. **Trois éléments absents du dessin sont gardés**, parce que déjà décidés dans #191 : « Signaler un joueur »,
   exigé par Google Play ; la phrase d'acceptation des conditions à la connexion ; la version de l'application.
4. **« Lève la tête » reste une fois par compte** : aux parties suivantes, le bouton de la page des couleurs dit
   « Jouer » et entre directement.
5. **Les hexagones de couleur passent de 46 à 48 dp** sur un écran de 360 dp : le minimum tactile (UX §1.4).

6. **Une relecture indépendante** a ajouté cinq règles que le dessin ne disait pas :
   - pas de trait entre deux tuiles libres : le dessin en montre un, à 9 %, mais il obligerait à dessiner toute la
     ville ;
   - une forme courte des nouvelles pour la carte : « La partie se termine dans 10 minutes » n'y tient pas ;
   - un contour de 1 dp autour des hexagones de liste : le vert pomme et le cyan n'y font que 2:1 ;
   - la marge des boutons de la carte passe de 16 à 12 dp, celle du dessin ;
   - rien d'utile sous **l'arc** des coins, et non dans leur carré, que le cadre du dessin occupe déjà.

## Ce que ça coûte, et qui est accepté

- Une faute de frappe dans le pseudo ne se corrige que par la suppression du compte.
- « Personne ne voit la position de personne » n'est plus écrit dans la liste des joueurs : l'information ne vit
  plus que dans les documents juridiques.
- « Quitter la partie » est visible sans défiler, dans la zone du pouce : le mot à écrire est la seule protection.
- « Le code reste valide pendant toute la partie » n'est plus écrit dans l'onglet Inviter.
- **Rien n'a tourné dans Unity.** Le dessin est une page web ; un essai court dira ce qui tient, et à quel prix.

## Ce qui a été répercuté

- `documents/reference/01-cadrage.md` : §1, §5.1, §5.2, §7.2, §7.5, §11.1, §13.1, §15, §16, §18.21, §19, §20.
- `documents/reference/02-specification-ux.md` et `03-identite-visuelle.md` : `journal-decisions-ux.md` §18.29.
- `documents/adr/` : `client-07` et `client-10`, corrigés en place ; leurs décisions ne changent pas.
- `UBIQUITOUS_LANGUAGE.md` : « Feuille « Partie » », « Pile d'activité ».
- `CLAUDE.md`, `.claude/pipeline.config.md`, `.claude/agents/unity-ui-specialist.md`.
- Parcouru sans écart : `04-chiffrage.md` ; les autres ADR ; les conditions d'utilisation en ligne, qui nomment
  déjà les propriétés privées, les écoles et les hôpitaux.
