# Décision — le cadrage ne compte plus les pages d'`arpendo.fr`

*Archive non normative. L'état courant est au cadrage §13.7 et §18.19 ; ce fichier conserve le
raisonnement, pour qu'il ne soit pas rouvert sans élément nouveau.*

**Date :** 27 décembre 2026. **Déclencheur :** l'arrêt `decisions-vs-doc` levé par l'interrogatoire de
#223 : les conditions d'utilisation, sur `arpendo.fr/cgu`, sont une troisième page du site.

## La contradiction

- **Avant** — cadrage §13.7 : « une surface web réduite à deux pages servies par `caddy` : la page de
  suppression du compte y appelle l'`api` par deux chemins relayés, de même origine, sans CORS ».
- **Après** — `caddy` sert une troisième page statique, `/cgu`, sans script.

## Ce qui a été retenu

Le mainteneur amende le §13.7 : la surface web est faite des pages statiques d'`arpendo.fr`, et seule
la page de suppression appelle l'`api`. Le § décrit ce qui couvre l'absence de WAF de bordure pendant
la bêta fermée. Une page statique de plus n'ajoute aucun chemin vers l'`api` : c'est ce qui compte
là, pas le nombre de pages.

## Ce qui a été répercuté

- `documents/reference/01-cadrage.md` : §13.7 (l'état courant), §18.19 (le journal).
- Parcouru sans écart : ADR `backend-06`, « Décision », point 4. Il parle des deux pages dues à Google
  Play, et reste vrai.
