# ADR client-11 — L'index des voisines libres d'une tuile

**Statut : Accepté** le 30 décembre 2026 · proposé le 30 décembre 2026 · tri de #215, décision 13 · voie T,
acceptée par le mainteneur au merge de sa PR. Remplace le point 1 de la « Décision » de l'ADR client-10, dont le
reste vaut.

## Contexte

- **La couche dessine les tuiles à prendre** : libres, et voisines de mon territoire (spec UX §3.3). Elle ne reçoit
  que les tuiles possédées (brief de #215) : l'index d'une tuile libre, elle doit le trouver elle-même.
- **L'ADR client-10 ne le couvre pas**, et le dit (sa ligne « Corrigé le »). Il réserve `pocketken.H3` au contour
  (« Décision », point 1), et déduit les voisines des arêtes communes (point 2), ce qui ne vaut qu'entre deux tuiles
  déjà connues.

## Options

1. **La même bibliothèque**, `GridDisk` au rang 1. Ni dépendance ni calcul de plus ; le contour de la voisine se
   calcule ensuite comme celui de toute tuile.
2. **Dessiner la voisine sans son index**, par symétrie du contour. Une tuile à prendre n'aurait pas de nom : deux de
   mes tuiles la dessineraient chacune, et une capture ne saurait pas laquelle retirer.
3. **Le serveur envoie les voisines libres.** Hors ligne, une tuile capturée n'en aurait pas.
4. **Écrire le parcours de la grille.** Du code de bibliothèque à tenir, au niveau de test strict.

## Décision

**[T] Option 1.**

1. **La bibliothèque donne deux choses, et rien d'autre** : le contour d'une tuile, en degrés, et l'index de ses
   voisines. Un seul fichier du domaine la référence : la remplacer ne touche que lui.
2. **Seule l'assembly `Arpendo.Domaine` peut la référencer.** Les deux DLL ne se référencent pas d'elles-mêmes, et
   seul son asmdef les nomme.
3. **Les bords gardent les arêtes communes** (ADR client-10, « Décision », point 2).
4. **Le repli reste celui de l'ADR client-10**, point 6 : l'API C de `libh3-java.so` exporte aussi `gridDisk`.

## Conséquences

- **Un test compare les voisines** des six positions publiques à celles de `grid_ring(1)`, dans une table écrite par
  h3-py 4.5.1.
- **Contradiction** : l'ADR client-10, « Décision », point 1, « Pour le contour seulement », que cet ADR remplace.

## Sources

- `pocketken.H3` 4.5.0.1, documentation XML du paquet NuGet, `Rings.GridDisk` (lue le 30 décembre 2026).
- Corps de #215, décision 13.
