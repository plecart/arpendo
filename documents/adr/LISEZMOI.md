# Décisions d'architecture (ADR)

Les décisions techniques d'Arpendo : hébergement, base, backend, authentification, client, CI et
livraison. Ce dossier est une source de vérité, au rang que lui donne `.claude/pipeline.config.md`
(« Sources de vérité »). Les § du cadrage qu'un ADR remplace y renvoient.

Chaque ADR porte son statut en tête, avec sa date.

| Statut | Normatif | Sens |
|---|---|---|
| Accepté | oui | La décision vaut. |
| Proposé | non | Brouillon à arrêter par le mainteneur. |
| Remplacé par … | non | Un ADR plus récent porte la décision. |
| Accepté, points … remplacés par … | oui, hors les points nommés | Un ADR plus récent porte ces points ; le reste vaut. |

**La réserve du contrat Mapbox est levée depuis le 13 décembre 2026.** Neuf ADR la portaient,
`backend-11` et `client-01` à `client-08`, sous le statut « Accepté sous réserve du contrat
Mapbox » : ils supposent le client Unity et le SDK Mapbox pour Unity, qu'un repli sur Flutter +
Mapbox aurait remplacés. Ils sont passés à « Accepté », avec une ligne « Corrigé le ». La réserve
tombait à deux conditions, remplies toutes les deux :

- **Le prix du SDK Mapbox pour Unity écrit.** Le 7 décembre 2026, Mapbox a répondu par écrit au
  mainteneur (`documents/refonte/questions-mapbox.md`, « Réponse reçue le 7 décembre 2026 ») : le
  SDK pour Unity relève du plan standard à l'usage, avec un palier gratuit et sans engagement
  minimum, et le projet devrait rester dans ce palier à son échelle — une dizaine de joueurs en
  test fermé, puis quelques milliers d'utilisateurs mensuels —, sans passer par le service
  commercial. La réponse ne donne pas le seuil exact du palier gratuit : elle renvoie à la page de
  tarification. Le 8 décembre 2026, le mainteneur l'a tenue pour vraie, et suffisante, bien que ce
  seuil ne soit pas chiffré. Elle ne répond pas aux questions sur le jeton temporaire, la
  télémétrie, la lecture des conditions produit et le dépôt public.
- **Un essai qui a tourné sur un vrai téléphone.** L'essai 3, en IL2CPP ARM64 sur le Nothing
  Phone (1) du mainteneur, achevé le 12 décembre 2026
  (`documents/refonte/essais/COMPTE-RENDU-TELEPHONE.md`). Ce que la carte et la capture devaient
  prouver y tient, à une exception près : la respiration du marqueur, retirée (cadrage §13.1).

**Ce qui reste dû ne dépend pas de la réserve** (compte rendu, « Ce que cet essai ne prouve
pas ») : la marge d'erreur d'un joueur en ville, mesurée aux premiers tests de jeu ; les autres
constructeurs, risque accepté (ADR `backend-12`) ; les prototypes qui demandent un serveur ou un
relais — client SSE, saisie de texte et retour de capture par le relais IPC (ADR `client-05`),
notification détachée et déchiffrement juste après `BOOT_COMPLETED` (ADR `backend-11`), Sentry pour
`:capture` (ADR `client-06`) ; le SDK par URL git, avec le réglage URP propre au projet et sans
réflexion (ADR `client-01`).

**Un ADR accepté ne se réécrit pas sur le fond.** Pour changer une décision, un nouvel ADR le
remplace, et son statut devient « Remplacé par » suivi du nom du nouvel ADR. Un nouvel ADR peut ne
remplacer que certains points : le statut de l'ancien les nomme, avec l'ADR qui les porte, et le
reste vaut. Le § du cadrage qui renvoyait à l'ancien renvoie au nouveau. Son statut, ses renvois,
ses citations d'un autre document, et un fait de mise en œuvre que la PR qui l'applique mesure
autrement — version, chemin, liste d'assemblies — sans changer la décision, se corrigent en place,
avec une ligne « **Corrigé le** JJ mois AAAA : … » qui dit ce qui a changé. Les notes « Amendé le … »
sont antérieures à l'acceptation : elles datent de la rédaction.
Les corrections faites au versement des vingt premiers, avant le merge de la PR #146, n'ont pas de
ligne propre : l'inventaire des contradictions et cette PR les tracent.

**Un ADR se cite par le titre de sa section**, faute de § numérotés : « ADR backend-09,
« Décision » ».

Les vingt premiers ont été proposés du 4 au 6 décembre 2026 et acceptés le 7 décembre 2026. Leur
genèse est dans `documents/refonte/` : les synthèses `04-adr-backend.md`,
`04-adr-authentification.md` et `08-adr-client.md`, et l'inventaire des contradictions
`09-inventaire-des-contradictions.md`, qui liste les écarts corrigés au versement.
