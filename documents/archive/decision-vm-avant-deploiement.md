# Décision — la VM de production avant le déploiement

*Archive non normative. L'état courant est au cadrage §13.7 et §18.15 ; ce fichier conserve le
raisonnement, pour qu'il ne soit pas rouvert sans élément nouveau.*

**Date :** 15 décembre 2026. **Déclencheur :** le tri de #157 (prototype 1 de l'ADR `client-05`).
Le prototype doit mesurer un flux SSE « servi par le même Caddy que la production, avec la même
configuration TLS », ce qui demande un vrai serveur sous un vrai domaine, avant que #47 ne déploie.

## La contradiction

- **Avant** — cadrage §18.10 : « Aucune ressource de calcul n'est créée avant que le déploiement
  l'exige — serveur, disque, snapshot, IPv4 et base managée. » ; #47 « crée donc la machine qu'elle
  déploie ».
- **Après** — #157 crée la VM Hetzner de production — CX23, pare-feu 443 seul, `api.arpendo.fr` —,
  où tourne son serveur d'essai derrière le Caddyfile de production ; #47 la reprend et la
  reconstruit par son script d'amorçage.

## Les options

- **(1a) Abandonner** : #157 mesure contre un Caddy sur le poste. Écartée : la configuration TLS
  de production, et le certificat public, sont précisément ce que l'ADR `client-05` veut éprouver.
- **(1b) Déplacer** : une VM jetable, détruite après les mesures, reste une ressource de calcul
  créée avant le déploiement, donc la même contradiction ; attendre #47 repousse #157 et le premier
  écran qui dépend du flux.
- **(2) Amender** : retenue par le mainteneur le 15 décembre 2026.

## Ce qui a été retenu

- La VM de production naît avec #157 ; aucune autre ressource avant le déploiement — la Storage Box
  reste à #47.
- Coût : 5,99 € HT, environ 7,2 € TTC par mois jusqu'au déploiement (ADR `backend-05`). Le chiffre
  annoncé au tri, « environ 5 € TTC », était faux ; le mainteneur a reconfirmé à 7,2 € TTC le même
  jour.
- Poser le serveur d'essai compte comme un déploiement au sens du §13.10 : le 22 ne s'ouvre qu'à
  l'IP du porteur le temps de l'installer, puis se referme. Le reste du durcissement de l'hôte
  arrive avec la reconstruction par #47 ; d'ici là, la VM ne porte ni donnée ni joueur.

## Ce qui a été répercuté

- `documents/reference/01-cadrage.md` : §13.7 (l'état courant), §14.1 (le domaine existe dès la
  VM), §18.15 (le journal).
- `.env.example` : le commentaire d'`API_DOMAIN`, qui faisait pointer le domaine par #47.
- Parcourus sans écart : ADR `backend-01`, `backend-05`, `backend-06`, `backend-07`, `client-05` ;
  `04-chiffrage.md` ; `infra/Caddyfile` ; `.claude/pipeline.config.md`, `CLAUDE.md`.
  `infra/README.md` (« personne avant #47 ») devient faux au merge de #157, qui le corrige dans
  son delta.
- Aux issues : passe `repercussions` au merge — #47 et #157, à vérifier #36, #37, #48 et #4.
