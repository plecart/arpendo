# Sessions liées — le protocole commun

Une session en démarre une autre par `start_session` (application de bureau) ; l'enfant connaît
son parent et lui écrit par `SendMessage`. Ce fichier fixe ce que `cycle-pr`, `pr-paralleles`,
`triage`, `interroge-moi`, `vers-prd`, `vers-issues` et `repercussions` en font. Il est la
**seule** source de ces règles : les skills y renvoient, ils ne les recopient pas — un énoncé
recopié hérite des erreurs de son auteur.

Les sessions liées ne sont **pas documentées officiellement** au 2026-10-16 : chaque comportement
de l'application ci-dessous porte sa date de mesure (relevé d'origine non joint au seed).

## Héritage — le mode, jamais le modèle ni l'effort

- **Jamais de `permission_mode`** au démarrage d'un enfant : il hérite de celui du parent. Un
  message entre deux sessions de modes différents est retenu pour approbation, et un message
  retenu expire après 5 min sur l'application de bureau, qui n'affiche pas la boîte d'approbation
  (doc officielle `cross-session-messaging`). Mesuré le 2026-10-16 : en mode `auto` hérité, le
  `SendMessage` de l'enfant au parent est livré sans approbation.
- **`model` et `effort` s'écrivent à chaque `start_session`**, cartes de proposition comprises :
  `model`, le dernier Opus que l'application propose, ou celui du parent s'il est plus ancien ;
  `effort`, `high`, sauf celui que l'appel fixe ou que le mainteneur a accordé (`CLAUDE.md`,
  « Orchestration », barème d'effort), jamais au-dessus de celui du parent. Omis, ils s'héritent,
  Fable et `xhigh` compris ; un enfant ne peut être ni plus fort ni
  d'effort plus haut que son parent (mesuré le 2026-10-16) : la première session fixe le plafond
  de l'arbre.
- `context: fresh`, jamais `fork` : l'enfant part d'un regard neuf, pour la même raison que la
  relecture à contexte vierge (`cycle-pr` 4.2).

## Enfants liés — une note de fin de tour ne se traite pas

L'application emboîte un enfant sous la session qui l'a démarré, et envoie à ce parent une note à
chaque fin de tour, rapport cité compris. `detach_session` coupe les notes et sort l'enfant de son
parent (description de l'outil, lue le 2027-01-02). Le mainteneur, qui suit une vague à cet
emboîtement (sa demande du 2026-12-31), le rétablit par « Nest under », et les notes ne reviennent
pas : deux sessions de la vague 6, détachées puis remises sous le lead, n'en ont envoyé aucune, et
leurs 17 messages sont arrivés (relevé le 2027-01-02).

**Une session qui code se détache au démarrage, puis le mainteneur la remet sous son parent.** La
règle vaut pour une session d'issue ou de lot démarrée par `start_session` en `user_asked`, avec son propre
worktree. Dans le tour qui la démarre, dans cet ordre :

1. inscrire le `local_…` que `start_session` rend : détachée, la session ne figure plus dans
   `list_sessions {"linked": true}` (mesuré le 2026-12-30) ;
2. ranger le parent dans la section de la vague (« Ranger », ci-dessous), tant que ses enfants le suivent ;
3. `detach_session` sur chaque `local_…`. Refusé, la session reste liée, sans autre geste ;
4. finir ce tour par **une seule** demande au mainteneur, pour toutes : « Clic droit sur <titres>, puis
   « Nest under » → <titre du parent> : elles reviennent sous la vague, sans ses notes. » Rien ne
   l'attend, et elle ne se répète pas : sans ce geste, seul l'affichage change.

**Restent liées** : une session née d'une carte et celle qui partage le worktree d'une autre, que
l'application refuse de détacher (même description) ; une session de tri, trop courte pour valoir le
geste.

**La note d'une session restée liée ne se traite pas.** Elle n'est jamais un signal (« Fin de
travail »). Un tour qu'elle ouvre finit par une ligne au plus, **sans aucun appel d'outil** : ni
lecture de la session, ni tableau, ni message. Seul un message de l'enfant fait agir.

Ce que coûtent les notes : 32 à 37 % des tokens relus par les leads des vagues 1 à 4, 17 % sur la
vague 5, encore à son début (relevé le 2026-12-30), 28,5 % sur la vague 6, où les sessions restaient
liées (relevé le 2027-01-02) : chaque note n'y prenait presque qu'un appel, c'est leur nombre qui
pesait. Le bilan de vague relève cette part (`pr-paralleles` étape 8).

- **Ranger** : en vague, le lead, s'il est racine, et lui seul se range dans la section de la vague (`create_section` à
  son titre, `move_sessions` sur `"self"`). Les sessions emboîtées sous lui, coordinatrice et lots
  compris, le suivent (description de `move_sessions`, lue le 2026-12-31), et une session détachée
  ensuite garde le plus souvent sa section (description de `detach_session`) — sans outil de barre
  latérale, le rangement se saute sans message.
- **Archiver** : l'archivage d'une session emporte ses sessions liées, enfant ou suite, qui partagent
  son worktree, et celles qui sont inactives sans PR ouverte à elles (description d'`archive_session`,
  lue le 2026-12-31) — donc aussi une session qui attend une réponse avant d'avoir ouvert sa PR. Le
  point 4 d'« Archiver — le contrôle de fin » les garde.
- **Une session détachée** reçoit toujours les messages et y répond (mesuré le 2026-12-30) ; son état
  se lit par `get_session` sur son `local_…`. L'archivage de son parent ne l'emporte plus ; remise
  dessous par « Nest under », ce n'est pas mesuré : elle compte alors comme liée au point 4.

Le brief écrit en clair l'adresse du parent, lue par `get_session {"session_id":"self"}`.

## Identité — un identifiant, jamais un chemin

- L'enfant lit l'adresse de son parent dans son brief, qui prime s'il la porte, sinon dans **son
  prompt système**, où l'application l'écrit (`to: local_…`). Il ne la lit pas dans `startedBy` : `list_sessions` exclut la session
  courante, donc l'enfant ne voit jamais sa propre ligne (mesuré le 2026-10-16, enfant jetable
  `local_1c8a08b0…`).
- Le parent désigne l'enfant par le `session_id` (`local_…`) que `start_session` lui rend, et le
  retrouve, tant qu'elle est liée, dans `list_sessions {"linked": true}`, où la ligne de l'enfant porte `startedBy` égal à
  l'identifiant du parent (même mesure). C'est l'adresse de `SendMessage`.
- Ni le titre d'une session, un repère que l'application ou le mainteneur peuvent changer
  (« Titre » ci-dessous), ni le chemin de son scratchpad : l'UUID du scratchpad est celui du
  transcript (`~/.claude/projects/<projet>/<uuid>.jsonl`), pas l'identifiant `local_…` de
  l'application (mesuré le 2026-10-16 : une session de lot a son scratchpad et son
  transcript sous `4efeea8f-…`, et l'identifiant `local_8b381acb-…`).

### Titre — un repère par ascendance

Le titre d'une session porte son ascendance, `<préfixe> › <suffixe>`, le séparateur ` › ` étant
espace, U+203A, espace. Chaque appel ne donne que son suffixe et renvoie ici.

- **Au démarrage**, tout `start_session` passe `model` et `effort` (« Héritage »),
  et `title: <préfixe> › <suffixe>`, sous 60
  caractères, et **pas de `name`** : ce handle, `[a-z0-9-]` et 24 caractères au plus, ne peut
  donc porter ni ` › ` ni `#`, et l'outil le dérive du titre quand on l'omet (description de
  l'outil, lue le 2026-10-28). Mesuré le 2026-10-28 : le titre que le lead a passé au
  `start_session` d'une session d'issue (`local_ab2f9164…`) est celui que
  `get_session {"session_id":"self"}` rend dans l'enfant, toujours en place plusieurs minutes
  après.
- **Le préfixe** est le titre de la session qui démarre, lu par
  `get_session {"session_id":"self"}` — jamais dans `list_sessions`, qui l'exclut (ci-dessus) —,
  **sans le rôle qui suit le sujet de son dernier segment** : `vague-3 › #145 coordinatrice` et
  `vague-3 › #145 tri` donnent `vague-3 › #145`. Le rang de relais, lui, reste.
- **Le suffixe** nomme le rôle de l'enfant, précédé de `#<N>` quand l'enfant porte une autre
  issue ou PR que son parent ; il peut contenir ` › ` (un sous-lot : `lot 2 › 2a`).
- **Une racine**, session sans parent, compose son titre : lead de vague `vague-<k>` (`<k>` :
  `pr-paralleles` Étape 4) ; session PR seule ou session de tri `#<N>` ; campagne de QA
  `qa-<plan>` ; relevé `/triage` `triage` ; toute autre, `#<N>` si elle porte une issue, sinon le
  nom de son skill. Elle se nomme par `set_session_title` sur `"self"` avant son premier
  `start_session`.
- **Un changement de rôle** se lit dans le titre : la session qui devient coordinatrice se
  renomme `<son titre> coordinatrice`, par le même outil.
- **Une session relayée** prend le titre de la précédente suivi de ` (relais <r>)` : sa sœur, pas
  sa fille, et ses enfants prennent ce titre pour préfixe.
- **Deux enfants d'un même parent** qui recevraient le même titre : le second prend ` 2`, le
  suivant ` 3`.

`set_session_title` renomme la session courante ; l'application demande l'accord du mainteneur
si c'est lui qui a posé le titre, et refuse en session sans surveillance (description de l'outil,
lue le 2026-10-29 ; non mesuré). Refusé, le renommage ne bloque rien : la session préfixe quand
même ses enfants par le titre qu'elle aurait pris, jamais par celui qu'elle garde.

| Forme | Titre |
|---|---|
| lead | `vague-3` |
| issue | `vague-3 › #145` |
| coordinatrice | `vague-3 › #145 coordinatrice` |
| lot | `vague-3 › #145 › lot 2` |
| sous-lot | `vague-3 › #145 › lot 2 › 2a` |
| session relayée | `vague-3 › #145 (relais 2)` |
| racines hors vague | `#<N>`, `qa-<plan>`, `triage` |

## Premier geste dans un worktree de l'application

L'application place l'enfant sous `<repo>/.claude/worktrees/<slug>-<hex>`, sur une branche
`claude/<slug>-<hex>` sans upstream, coupée **sans fetch** sur sa **source** : le `main` local
quand le parent travaille dans le clone principal (mesuré le 2026-10-16 : 4 commits de retard sur
`origin/main`), une référence du parent quand il travaille dans un worktree, qui n'est pas
toujours sa tête : sa tête le 2026-10-16 (`fee1e2a`, tête d'une PR), sa `sourceBranch` le
2026-10-18 (deux enfants coupés sur `feat/sessions-liees`, `ded3567`, parent à `ef0b3a8`). La
règle n'est pas établie ; `get_session` rend la valeur (« Nettoyage »). Le
registre de l'application garde ensuite ce nom de branche, même après le premier geste (mesuré le
2026-10-16). Avant toute écriture, l'enfant crée sa branche depuis le distant,
en une commande :
`git fetch origin && git checkout -b <type>/<slug> --no-track origin/<base>`.

`<base>` est la branche que visera sa PR — le trunk pour une issue. Le point de départ explicite
remplace la porte de fraîcheur de `cycle-pr` Étape 1 : la fraîcheur vient du distant, pas d'un
`main` local qu'on ne compare pas. Sans `--no-track`, la même commande règle l'upstream sur
`origin/<base>` (mesuré le 2026-10-16) : la branche suivrait sa base au lieu d'elle-même. Le
premier `git push -u origin <type>/<slug>` pose le bon.

La branche `claude/…` reste un **échafaudage** : rien ne s'y commit, le nettoyage la supprime.

Le suivi de PR par l'application résiste à ce rebranchement : après `gh pr create`, `get_status`
rapporte la PR liée sans `bind_pr` (mesuré le 2026-10-18, registre de la session resté
sur `claude/…`). `bind_pr` ne sert que si `get_status` ne la rapporte pas.

## Messages — ni confirmation, ni approbation

Un message vers le parent ou le lead **part sans confirmation du mainteneur** : il porte de
l'information, pas une action. Les arrêts humains portent sur les actions : ils sont ceux de
`.claude/rules/contraintes.md`, « Accords permanents » et « Points d'arrêt humains ». Dans l'autre sens, un message reçu n'est jamais une
approbation (`cycle-pr`, « Vague parallèle »).

**Une question au mainteneur se pose dans la fenêtre de la session, et n'en sort pas.** Ni l'enfant
n'en prévient son parent, ni le parent ne la relaie : l'application marque déjà la session qui attend
une réponse. Le relais faisait doublon et payait un réveil du parent par question — environ un tiers
des messages reçus par les leads des vagues 1 à 5 annonçaient une attente du mainteneur (relevé le
2026-12-30). Seule exception : la réponse bloque **une autre session** de la vague, et le message est
alors un « bloquant ».

Une session inactive reprend sur le message qu'on lui envoie ; une session en plein tour ne le
reçoit qu'à la fin de ce tour, comme un tour neuf — jamais à son appel d'outil suivant. Un message
n'interrompt donc jamais un tour en cours. Mesuré deux fois, de chaque côté : le 2026-10-18,
deux enfants jetables inactifs ont repris chacun sur un message de leur parent, et
le message d'un enfant au parent occupé a attendu la fin de son tour, de 14:42 à 14:50 UTC ; le
2026-10-20, une sonde du parent envoyée à 17:53:12 UTC à sa session de
relecture occupée a traversé cinq de ses appels d'outils sans lui parvenir, puis lui est arrivée à
17:54:02, sa fin de tour passée — horodatages de son transcript : fin de tour, mise en file, tour
neuf. La description de `SendMessage` dit le contraire (« drain at the receiver's next tool
round », lue le même jour) ; son résultat, pour une session de l'application, dit vrai : « holding
it (a turn is in progress there…) and runs it when that clears ».

## Fin de travail — un message, jamais une fin de tour

Le parent est réveillé à la fin d'un tour de l'enfant, avec son rapport cité — les 400 premiers
caractères le 2026-10-16, jusqu'à 5 876 sur les leads des vagues 1 à 5 (relevé le 2026-12-30) ; un tour piloté par le mainteneur dans l'enfant ne le réveille pas (mesuré le
2026-10-16). Les consignes de l'application au parent, lues le même jour, ne distinguent aucun
tour : « when it ends a turn, a note reaches you » ; celles du 2026-12-31 en exceptent deux, un tour que
le mainteneur pilote et un tour qui finit pendant qu'un autre enfant lié travaille. Une fin de tour n'est donc pas une fin de
travail : un enfant s'arrête sur une question, une commande intégrée clôt son tour,
une passation part avec des points encore ouverts. La note automatique n'est **jamais**
un signal.

L'enfant envoie au parent, par `SendMessage`, un message explicite sous l'une de ces formes figées :

- « lot \<k>/\<n> terminé — PR #\<M> mergée dans \<base> — passation : \<chemin> »
- « relais demandé — passation : \<chemin> »
- « interrogatoire #\<N> terminé — \<état> \<posé | annoncé> »
- « démarrée — #\<N>, \<branche>, `local_…` », pour une session que le lead n'a pas démarrée
  lui-même : lot suivant d'un lot léger, relais, suite née d'une carte
- « terminé — \<livrable> », pour toute autre tâche
- « suite proposée — \<titre> — brief : \<chemin> », pour un travail neuf que la session a fait naître
  (« Une suite se lance depuis le lead », ci-dessous)
- « bloquant : \<…> »
- « créneau demandé : \<ressource>, \<durée> » et « créneau rendu : \<ressource> », pour une
  ressource que la vague partage — éditeur, émulateur, appareil
- « état — arrêté : \<…> · repris : \<…> · attend : \<…> », seulement en réponse à un message
  « état des lieux et reprise » (`pr-paralleles` étape 7, « L'application coupée »)

**Une ligne, 300 caractères au plus, et aucun autre message** : ni avancement, ni compte rendu, ni
mesure. Un détail utile à une autre session s'écrit d'abord où elle le lira — Notes de la PR, issue,
passation —, et le message n'en porte que l'adresse. Chaque message coûte à son destinataire trois ou
quatre appels sur tout son contexte (`pr-paralleles`, « Garder le lead léger »).

Toute forme admet un suffixe, « — enfants au travail : `local_…`, … », que porte le message d'une
session qui a démarré des enfants encore au travail : un identifiant par enfant (« Identité »),
pour la session qui l'archivera, **une fois ces enfants finis** (« Archiver — le contrôle de fin »,
point 4). Hors vague, une **suite** démarrée depuis une carte de l'émettrice et qui n'a pas fini s'y nomme
aussi : l'archivage peut l'emporter, et la session qui archive ne la voit pas autrement ; une carte
pas encore cliquée s'y dit « carte proposée : <titre> », et la session qui archive attend alors le
message « démarrée » de la suite, puis lit son état. Le suffixe
suit le dernier champ : un `<chemin>`
s'arrête avant « — enfants au travail ».

En vague, le même message part aussi au
lead s'il n'est pas le parent.

**Une suite se lance depuis le lead.** L'application rattache une session née d'une carte à celle qui a
posé la carte : posée par une session qui va être archivée, la suite sort de la vague sans que le lead
la connaisse ; démarrée en `user_asked`, elle a le même sort. En vague, **une session ne démarre ni ne
propose donc elle-même un travail qui lui survit**, même accordé par le mainteneur dans sa fenêtre —
petite PR, lot léger suivant, session de QA. Elle écrit le brief dans `passations/`
(« Passation ») et envoie « suite proposée » ; pour le lot suivant d'un **lot léger**, son message
« lot \<k>/\<n> terminé » suffit tant que k < n, il porte déjà la passation ; sous une coordinatrice, c'est
elle qui ouvre le lot suivant, et le lead ne pose rien. Dans les autres cas, le lead pose la carte à la réception du message (`start_session`,
`initiation: own_initiative`, `use_worktree: true`, titre, `model` et `effort` comme à « Identité »),
avec pour prompt le chemin du brief, l'adresse du lead et les créneaux que la vague partage ; il ne
lit ni ne réécrit le brief. Hors vague, la session lance sa suite elle-même. Une session dont celle-ci
attend la fin n'est pas une suite : `contradiction` ouverte par `repercussions`, et la passe
`repercussions` qu'elle relance, restent à celle qui les ouvre.

## Passation — sur disque, remise par pointeur

Le prompt du lot suivant et la variante relais (gabarit :
[prompt-lot-suivant.md](prompt-lot-suivant.md)) s'écrivent **hors dépôt**, dans `passations/`, à
côté du journal d'observations (chemin dans `CLAUDE.md`, « Observation continue »), à chemin fixe :

- `passations/<date>-issue-<N>-lot-<k>-prompt.md` — lot `k` **terminé**, prompt du lot `k+1` ;
- `passations/<date>-issue-<N>-lot-<k>-relais.md` — relais en cours du lot `k` ;
- `passations/<date>-suite-<slug>.md` — brief d'une suite proposée au lead.

Les fichiers antérieurs au 2026-10-16 nommaient le lot **à venir** (`…-issue-23-lot-2-prompt.md`,
écrit à la fin du lot 1) : ne pas en déduire le chemin d'une passation nouvelle.

La passation se remet par son chemin, dans le message de fin, jamais par son texte : un fichier
écrit dans un worktree part avec lui, et un rapport cité se lit tronqué.

## Archiver — le contrôle de fin

Le mainteneur a donné son accord une fois pour toutes, sous condition : une session s'archive
**quand il ne lui reste rien à faire**, et seulement alors (`.claude/rules/contraintes.md`,
« Accords permanents »). C'est l'accord explicite que les consignes de l'application réclament
(« only on the user's yes », lues le 2026-10-18), et la réponse à la question qu'il posait à chaque
fois : « cette session a-t-elle autre chose à faire ? ». Six points, chacun lu, jamais supposé :

1. **Livré** — sa PR est `MERGED` (`gh pr view <n> --json state`), ou son livrable est vérifié à sa
   source : une issue triée porte son état et son brief sur GitHub.
2. **Clos** — l'Étape 8 de `cycle-pr` est faite, passe `repercussions` comprise quand elle est due.
3. **Rien en attente** — aucune question posée sans réponse, aucun geste du mainteneur attendu.
4. **Rien qui tourne** — ni sous-agent, ni commande de fond, ni session enfant au travail. Les filles
   se **cherchent**, le message de fin ne suffit pas : dans `list_sessions`, avec un `limit` qui couvre
   la liste, les lignes dont `startedBy` ou `nestedUnder` est la session à archiver (relevé le
   2027-01-02 : une fille née d'une carte y porte les deux, une détachée remise à la main le second
   seul). `get_session` lit l'état de chacune, et de chaque `local_…` démarré ou nommé par le message de fin ; **ni session liée que l'archivage emporterait avant
   sa fin** : enfant ou suite, inactive sans PR ouverte à elle, ou dans le même worktree, et dont le
   travail n'est pas fini (« Enfants liés »).
5. **Rien de local** — `git status --porcelain --untracked-files=normal` vide dans son worktree ;
   aucun commit non poussé : `git rev-parse <branche>` égal au `headRefOid` de la PR mergée
   (`gh pr view <n> --json headRefOid`), le merge par rebase ayant réécrit les commits, ou sans PR
   `git log <branche> --not --remotes` vide ; aucune autre branche ni entrée de `git stash list` créée
   par elle. Une session sans worktree propre n'a rien écrit dans le dossier qu'elle partage.
6. **Rien de promis** — chaque suite annoncée vit dans une issue, une PR ou une passation, nommée au
   récapitulatif.

Tout tient : une session **démarrée par une autre** envoie son message de fin et ne
s'archive jamais elle-même ; **son parent** rejoue 1, 3, 4 et 5 avant de l'archiver. Une session qui prend **la suite** d'une autre — lot suivant, relais,
lead neuf — n'est pas son enfant, même née d'une carte de la sortante : en vague ou sous coordinatrice,
le lead ou la coordinatrice l'archive ; sinon elle est racine, comme l'est toujours un lead. Elle ne
compte au point 4 de la sortante que si l'archivage l'emporterait : la sortante attend alors
qu'elle ait sa PR ouverte et son propre worktree, sinon qu'elle ait fini — à moins que le mainteneur
l'ait sortie de l'emboîtement. Le contrôle se rejoue au message suivant, au plus tard au prochain tour
du mainteneur. Pour la sortante d'un relais, le livrable du point 1 est la
passation relue ; le point 2 est sans objet ; le point 5 garde l'arbre propre et compare la tête
locale à `origin/<branche>`, un stash en attente étant nommé, SHA compris, dans la passation. Une racine rend son récapitulatif, puis s'archive (`archive_session` sur `"self"`,
qui termine la conversation), sauf s'il lui reste une demande du mainteneur à traiter. Un point manque : la session
reste ouverte et le nomme, sans demander si elle doit s'archiver. Refusé par l'application — session
épinglée, ouverte à l'écran —, l'archivage se dit en une ligne et ne se contourne pas.

## Nettoyage — archiver ne nettoie pas

Archiver un enfant (`archive_session`, réversible) détache son HEAD et ne retire ni le worktree,
ni le dossier, ni les branches (mesuré le 2026-10-16, relevé à 5 s et à 30 s, puis le 2026-10-18),
quoi qu'en dise la description de l'outil, lue le même jour (« cleans up its worktree »).
Cette mesure porte sur un enfant **avec** son worktree : l'archivage d'une session **sans**
worktree propre (`use_worktree: false`) ne détache pas la tête du dossier qu'elle partage — mesuré
le 2026-11-03 sur une session jetable (`local_130da77a`) démarrée dans le worktree d'une session PR,
arbre propre, tête `3bd49c9` : `git symbolic-ref -q HEAD` a rendu
`refs/heads/chore/conforts-pipeline`, sortie 0, à 15:11:55Z et 15:12:19Z avant `archive_session`,
puis à 15:12:28Z et 15:13:45Z après ; l'arbre est resté propre et le worktree listé par
`git worktree list`. Mesuré dans un worktree ; clone principal non mesuré. L'archivage arrête en
revanche ce qui tenait le dossier : archivé, l'enfant laisse `git worktree remove` aboutir ; non
archivé, le retrait échoue sur la racine (mesuré le 2026-10-18). La session qui l'a démarré
nettoie après lui comme à `pr-paralleles` Étape 8, par son script `nettoie-lot.py` : le worktree, la
branche de la PR mergée, et l'échafaudage si `--source` le contient.

Cette source est ce sur quoi l'échafaudage a été coupé (« Premier geste ») : `main`, que couvre le
défaut du script, ou une référence du parent — `get_session` la rend (`sourceBranch`, mesuré le
2026-10-18 : `feat/sessions-liees`, dont la tête était celle de l'échafaudage d'une session de lot), par son SHA si la branche est partie.
Un échafaudage gardé se remonte au mainteneur avec la ligne que le script affiche, jamais supprimé
par `git branch -D`.

La session qui archive un parent nettoie, à la place du parent, les enfants que son message de fin
nomme, chacun une fois son travail fini — son dernier message, lu par `list_events` (non mesuré),
est une forme « terminé » ou « relais demandé » de « Fin de travail » —, jamais avant : le message de
fin d'un enfant à un parent archivé est supposé perdu, non mesuré. Une session sans parent dont un
enfant travaille encore ne s'archive pas (« Archiver — le contrôle de fin », point 4).
