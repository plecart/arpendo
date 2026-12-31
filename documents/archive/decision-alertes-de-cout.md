# Décision — les alertes de coût, telles que les consoles les permettent

*Archive non normative. L'état courant est au cadrage §13.10, §13.11 et §18.26, et au chiffrage §4 et §5 ;
ce fichier conserve le raisonnement, pour qu'il ne soit pas rouvert sans élément nouveau.*

**Date :** 31 décembre 2026. **Déclencheur :** #37, les alertes posées avec le mainteneur.

## Hetzner

- **Avant** — cadrage §13.11 : « Alerte de coût à 50 € puis 100 € HT ».
- **Après** — 30 € TTC sur le projet Arpendo.

La console n'accepte qu'un montant par projet. Tenir les deux seuils l'un après l'autre — 60 € TTC, puis
120 € à la réception du courriel — gardait le cadrage vrai. Le mainteneur l'a écarté : il n'y a pas de
joueur, donc aucune raison de dépenser, et mieux vaut tout arrêter et reprendre ensemble.

Il voulait un blocage automatique à 30 €. Hetzner n'en offre pas. Un script qui supprimerait les
ressources a été écarté : il lui faudrait un jeton d'écriture permanent, le risque même que l'alerte
surveille, et une erreur effacerait la base. La demande de baisse des limites du compte en tient lieu.

## Mapbox

- **Avant** — cadrage §13.10 : « un palier gratuit dont le seuil n'est pas écrit ».
- **Après** — 25 000 utilisateurs mensuels, puis 4 $ le millier entamé.

Le formulaire des seuils d'usage affiche le coût mensuel de la valeur saisie : 25 000 « FREE », 25 250 et
26 000 « $4.00 ». Mapbox n'a pas d'alerte en dollars : « le premier dollar » est le courriel automatique
du premier dépassement d'un palier gratuit.
