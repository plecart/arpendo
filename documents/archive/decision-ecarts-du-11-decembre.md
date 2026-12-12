# Décision — les écarts entre documents relevés le 11 décembre 2026

*Archive non normative. L'état courant est au cadrage §1, §12.2, §12.6 et §13.10, à la spec UX
§1.2, §2.2 et §5.1, au glossaire (« Bandeau ») et dans `documents/setup/mapbox.md` ; ce fichier
conserve le raisonnement, pour qu'il ne soit pas rouvert sans élément nouveau.*

**Date :** 13 décembre 2026. **Déclencheur :** deux sessions du chantier 9b ont relevé le 11
décembre 2026, en remettant les issues du socle et le PRD #4 en accord avec la refonte, des écarts
entre documents qu'elles n'avaient pas mandat de trancher. La session chargée de porter l'essai sur
vrai téléphone les a présentés au mainteneur comme des arrêts, avec deux citations et leurs
sorties ; il a retenu les recommandations le 13 décembre (« Go, recommandations »). Ce ne sont pas
des décisions de l'essai : elles passent par une PR à part (`taille-pr`, point 1).

## Les écarts, et ce qui a été retenu

| Écart | Citation source | Citation contraire | Retenu |
|---|---|---|---|
| `fail2ban` | cadrage §13.10 : « `fail2ban` actif » | ADR `backend-04`, « Conséquences » : « le port n'est ouvert à aucune IP en dehors d'un déploiement, si bien que `fail2ban` devient inutile » (de même `backend-07`) | **Le cadrage est amendé** : aucun `fail2ban`. Un garde qui ne voit jamais de trafic n'est jamais éprouvé ; la clé seule, la connexion root interdite et le pare-feu couvrent le cas. L'issue #47 suivra |
| Migration rejouée sur la dernière sauvegarde | cadrage §13.11 : « Une migration se répète d'abord sur la dernière sauvegarde » | ADR `backend-04`, « Décision », point 4 : « Une migration qui touche des données se répète d'abord sur la dernière sauvegarde » | **Pas de contradiction.** L'ADR pose un minimum, que la règle du cadrage couvre : rejouer toute migration satisfait les deux. Rien n'est écrit |
| Textes et langues | cadrage §12.6 : « tout en fichier de ressources […] Ajout de langues = un fichier à traduire, zéro ligne de code » | ADR `client-07` : « Table C# du domaine, `Textes` […] Une langue de plus serait une table de plus » | **Le cadrage est amendé** : une table de textes par langue, une langue de plus est une table de plus à traduire, sans toucher au code qui les lit. L'intention du §12.6 reste ; le mot « fichier de ressources » suit l'ADR. L'accroche du §1 suit |
| Colonnes parentes | cadrage §13.6 : « deux colonnes parentes dénormalisées » | ADR `backend-03` : « `tile` (`game_id`, `cell`, `owner_player_game_id`, `seq`) », parmi des « tables voisines, que le chantier 9 détaillera » | **Pas de contradiction.** La liste de l'ADR est partielle par déclaration ; le cadrage vaut. Rien n'est écrit |
| Suppression de compte | cadrage §12.2 : « Effacement immédiat, en une transaction […] Hexagones neutralisés » | cadrage §4.4 : « Neutralisation asynchrone par lots […] Jamais dans la requête HTTP » | **Lecture qui les concilie, écrite au §12.2** : le départ définitif est écrit dans la transaction, et la neutralisation suit le §4.4. C'est la lecture de l'ADR `backend-10`, point 5, où l'événement de départ écrit au journal rend les hexagones libres |
| L'encart de création de partie | spec §5.1 : « Tu peux voler une tuile toutes les 2 min. » | cadrage §4.2 : un verrou par victime, de 3 min jusqu'à 4 h de partie, 5 min au-delà | **« Tu peux voler une tuile au même joueur toutes les 3 min. »**, la valeur suivant la durée. Texte d'interface choisi par le mainteneur entre deux formes ; « voler » est le verbe du glossaire (« Vol ») |
| La pile d'activité | spec §2.2 : « non interactive sauf sa ligne du bas » ; spec §7.2.1 : « tronquée à l'ellipse » | spec §7.2.1 : la pile n'a plus qu'une ligne ; spec §1.2 : « jusqu'à 200 % sans troncature » | **§2.2 corrigé** (sa ligne unique est une cible de tap) ; **§1.2 nomme l'exception** de la ligne de la pile, dont le texte entier reste annoncé par le lecteur d'écran et affiché dans la modale « Activité » |
| Mécanisme de la couche hexagones | spec §3.2, §3.3 : « mécanisme : ADR `client-02` » | ADR `client-02` ne porte que les shaders (« Décision », point 7) | Corrigé dans la PR de l'essai (#163), parce que ces lignes y changeaient |
| Glossaire, « Bandeau » | glossaire : « permissions, réseau, action sans effet, mise à jour » | spec §2.4 : « permissions (§9.3), session perdue (§12.1), réseau (§10), explication d'action sans effet » ; §11.2 : « pas de bandeau de mise à jour » | **Correctif évident.** Au passage, la même entrée nommait le `SnackBar` de la spec §7.4, que la spec appelle « message bref » depuis le 9 décembre |
| `documents/setup/mapbox.md` | le guide : « `mapbox_maps_flutter` », jeton de téléchargement du SDK Android, « 25 000 MAU/mois », « spec UX §7 » | ADR `client-01` (SDK par URL git publique), chiffrage §4 (seuil non écrit), spec §3.2 (état « Erreur » de la carte) | **Correctif évident**, hors des lignes sur Valkey des §3 et §4, que possède l'issue #80 |
| `documents/setup/google-oauth.md` | le guide : quatre contrôles du jeton | ADR `backend-08` : « Sept contrôles, tous bloquants » | **Rien ici** : l'issue #154 le possède déjà (« décrit les sept contrôles de l'ADR `backend-08` ») |

**Options écartées :**

- *Garder `fail2ban` comme défense en profondeur.* Il ne verrait de connexion que du runner, le
  temps d'un déploiement : une surveillance sans objet, qu'aucun test n'éprouverait.
- *Remplacer l'ADR `client-07` par un ADR qui rétablit un fichier de ressources.* Le coût d'un ADR
  pour un mot : l'intention du §12.6 — une langue de plus sans toucher au code — tient avec la table.
- *Rendre la neutralisation synchrone pour la seule suppression.* Elle casserait le DRY que le §12.2
  revendique (une fonction, deux appelants) et ferait attendre une requête HTTP sur des dizaines de
  milliers de lignes.
- *Faire passer la ligne de la pile à la ligne au-delà d'une taille de texte.* La pile doublerait de
  hauteur sans prévenir, ce que le §7.2.1 exclut ; le texte entier reste accessible ailleurs.

**Restés hors de ce passage**, relevés le même jour sans mandat de cette session : l'ADR
`backend-10`, « Conséquences » (modale « effacées sous 30 jours ») ; le cadrage §11.1 (lecture
ancienne du §7.5) ; la spec §10.2 (table de vérité partagée entre deux processus) ; le cadrage §5.2
contre le §12.6 (`pattern_id`) ; `.claude/pipeline.config.md`, « Stack » et « Périmètre », encore
écrits pour Flutter.
