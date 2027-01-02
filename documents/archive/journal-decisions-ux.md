# Archive — journal des décisions de la spécification UX

> **Ce document n'est pas normatif.** Il conserve le raisonnement, les options écartées et
> l'historique des révisions retirés de `documents/reference/02-specification-ux.md`, pour que
> rien ne soit perdu. **La spécification ne porte que l'état courant** : un agent ou un
> développeur qui la lit ne doit pas avoir à distinguer une décision en vigueur d'une décision
> abandonnée.
>
> **En cas de contradiction, la spécification l'emporte, toujours.** Ce fichier est une trace,
> pas une source.

---
## 16. L'identité visuelle — ce qui a été intégré, ce qui reste ailleurs

**Statut : close.** Le questionnaire `brief-identite-visuelle.md` a été rempli le 13 août 2026,
trois directions ont été produites dans `03-identite-visuelle.md`, et la direction
**« Relevé »** a été retenue. Le point d'insertion prévu a fonctionné comme prévu : la **couche
sémantique du §1.5** a absorbé le changement sans qu'aucun composant soit retouché.

**Intégré dans ce document :**

| § | Ce qui y est entré |
|---|---|
| §1.2 | Roboto confirmée définitive, graisse par défaut, chiffres tabulaires, interlettrage |
| §1.5 | Les onze jetons de chrome, **en clair et en sombre**, avec leurs contrastes mesurés |
| §1.6 | Deux courbes au lieu d'une, `motion-press`, `motion-stagger`, le principe d'entrée |
| §3.1 | Note de revalidation de la palette sur la nouvelle `surface-dim` |
| §3.3 | Remplissage radial depuis le point de contact du marqueur |
| §3.4.1 | La spécification complète du modèle glTF |
| §4 | Le signe, le logotype et la hiérarchie de la marque à l'écran |
| §7.4 | Transition d'élément partagé sur le tap joueur, cascade de liste |

**Resté dans `03-identite-visuelle.md`**, et qui n'a pas sa place ici : le raisonnement, les
deux directions écartées et leurs coûts, les calculs de séparation ΔE, les sorties du validateur,
les ressources SVG (signe, logotype, icône d'app, vue de face du marqueur), et le ton d'écriture.

**Deux contraintes issues de l'identité, à ne pas rouvrir :**

1. **`accent` ne peut pas être clair.** Les dix couleurs joueur occupent toute la roue chromatique
   entre L 0,470 et 0,761 : **aucune teinte au-dessus de L 0,40 n'est à ΔE ≥ 15 des dix.** Tout
   accent de mode clair est donc sombre, et tout accent de mode sombre est pâle. Ce n'est pas un
   goût, c'est le résultat d'un balayage complet de l'espace OKLCH.
2. **La palette joueur (§3.1) ne fait pas partie de l'identité de marque** et n'a pas été
   retouchée. Elle est contrainte par l'accessibilité et validée. Toute modification future doit
   repasser le validateur en mode `--pairs all` **et** revérifier la séparation de l'accent.

**Ce que l'identité n'a pas tranché** : le réglage fin du style Mapbox (la contrainte de ΔE 15 du
fond de carte, §3.2, se vérifie sur le style réel), le dessin des cinq motifs `pattern_id` du
post-MVP (§15.3), et les accessoires du marqueur — seul le nœud d'ancrage est spécifié (§3.4.1).

---

## 17. Décisions du cadrage à revoir

Trois points, **tous arbitrés et répercutés le 12 août 2026** dans `01-cadrage.md` et son
journal des changements (§18.2). Cette section conserve le raisonnement, pour qu'il ne soit pas
rouvert sans élément nouveau.

### 17.1 — `POST_NOTIFICATIONS` absent du modèle de permissions — **validé le 12 août 2026**

**§ concernés :** 9.1, 9.2, 9.3, 10.3, 14.2. **Cas 3** : rend une autre décision du cadrage
impossible à afficher.

Le §9.3 décrit un modèle à trois niveaux et le §9.3 parle de « **trois autorisations distinctes** à
obtenir dans l'onboarding ». Depuis Android 13, poster une notification exige une permission
d'exécution ; refusée, la notification du service de premier plan **n'est pas affichée** — le
service tourne, son interface disparaît. Or le §10.3 fonde tout son dispositif d'alerte sur elle :
« La notification permanente devient le canal d'alerte », pour le cas que le même § qualifie de
**dominant**. Les trois notifications push du §14.2 tombent avec.

**Décision retenue :** un **quatrième niveau non bloquant** dans le modèle unique de §9.3, spécifié
en §12.1 de ce document. Coût : une ligne de tableau, une entrée de bandeau, un état de pastille —
tous les composants existent déjà. Contrepartie assumée : l'onboarding passe de trois à quatre
autorisations, ce que §9.3 signale déjà comme une charge. La séquence du §12.3 étale les demandes
pour ne pas aggraver le taux de refus.

**Répercussion faite dans `01-cadrage.md`** (§9.1, §9.2, §9.3, §10.3, §14.2 et journal §18).

### 17.2 — §5.2 : « passer à 50 joueurs sans migration ni changement de rendu » — **validé le 12 août 2026**

**Cas 1** : infaisable tel que décrit. *Source : spécification de style Mapbox. Les skills
`mapbox-flutter-patterns` et `mapbox-android-patterns` ne couvrent pas ce point — je le signale
plutôt que de laisser croire à une vérification que je n'ai pas faite.*

Le §5.2 écrit : « Le moteur de rendu lit **déjà les deux champs**. Passer à 50 joueurs = débloquer
des valeurs, **sans migration ni changement de rendu**. »

Un `FillLayer` colore par `fill-color`. Les motifs passent par `fill-pattern`, qui référence une
image du sprite et **ignore `fill-color`**. Conséquences :

- au MVP, avec un seul calque en `fill-color`, **`pattern_id` n'est lu par rien** ;
- atteindre 50 identités demande soit 50 images (la couleur dupliquée dans les ressources, contraire
  à DRY), soit **un second calque de motif** (§15.3) — ce qui est bien un changement de rendu.

**Ce que ça casse à l'écran :** rien aujourd'hui. Le risque est différé : la phrase donne
l'impression qu'aucun travail de rendu ne reste, et le jour où l'on voudra 50 joueurs, la surprise
sera un calque à ajouter et 5 images à dessiner — pas une catastrophe, mais pas « zéro » non plus.

**Remplacement proposé :** reformuler en « sans migration de données ; le rendu ajoute un calque de
motif, dont la recette est écrite d'avance ». Coût aujourd'hui : zéro. La recette est en §15.3.

**Ce que le cadrage perdrait :** rien sur le fond. La décision produit — deux dimensions découplées,
`color_id` et `pattern_id`, 10 × 5 = 50 identités — est bonne et confirmée par les mesures du §3.1,
qui montrent qu'aucune palette de 10 couleurs ne peut être lisible en niveaux de gris. Seule la
promesse « zéro changement de rendu » est trop forte.

**Répercussion faite dans `01-cadrage.md`** (§5.2 et journal §18.2).

### 17.3 — §4.3 : retour visuel du plafond de 50 km/h — **validé le 12 août 2026**

**Cas 4** : crée une situation que le joueur ne peut pas comprendre — exactement le raisonnement qui
a justifié le compte à rebours du verrou de vol au §4.2.

Le §4.3 pose : « Au-delà, la position est **reçue mais ne capture rien**. Le joueur n'est ni bloqué,
ni déconnecté. » Rien n'est prévu pour le lui dire. Le §4.2 justifie pourtant son propre compte à
rebours par : « sans lui, marcher sur une tuile adverse sans rien obtenir passera pour un bug ». La
même phrase s'applique mot pour mot à un joueur qui traverse des hexagones sans en prendre aucun.

**Ajout proposé au §4.3 :** « Le client affiche un retour explicite pendant le dépassement —
« Trop rapide — capture en pause » — via le composant de bandeau unique. Le calcul reste
exclusivement côté serveur ; le client reçoit un drapeau et se contente de l'afficher. »

**Coût :** un booléen dans la réponse serveur aux lots de positions. Aucun calcul déplacé côté
client, donc aucune ouverture anti-triche (§12.5).

**Ce que le cadrage perdrait :** rien. L'intention du §4.3 est explicitement de « ne pas policer les
modes de déplacement » ; un message qui explique sans bloquer sert cette intention plutôt qu'il ne
la contredit. Le seul risque est qu'un cycliste en descente voie brièvement le message — il en
comprendra la raison, ce qui vaut mieux que de ne rien comprendre.

**Répercussion faite dans `01-cadrage.md`** (§4.3 et journal §18.2). Le drapeau serveur
mentionné en §7.3 de ce document est donc acquis, et n'est plus un coût à signaler.

---

## 18. Journal des changements par rapport à l'inventaire

| Ancien inventaire | Cette spécification |
|---|---|
| Liste de composants sans états | Six états spécifiés par composant, y compris « sans objet » explicite |
| 6 boutons flottants + 3 indicateurs sur la carte | 2 contrôles permanents + 1 conditionnel (§7.0) |
| Compte à rebours du verrou flottant en permanence | Message réactif à deux lignes, partagé avec l'indicateur de vitesse (§7.3) |
| Trois panneaux séparés (Participants, Flux, Inviter) | Une feuille à **deux** onglets — le flux en est sorti le 13 août 2026 (§7.4) |
| Menu à deux boutons + deux feuilles (Créer, Rejoindre) | **Un seul écran Accueil** portant les deux blocs. Une page dense plutôt que trois pages minces (§5) — *13 août 2026* |
| Poignée de feuille repliée de 72 dp portant le classement | **Supprimée.** Un bouton d'action rond de 56 dp ouvre la feuille ; la carte gagne ~10 points de pourcentage, le classement passe à une tape (§7.4) — *13 août 2026* |
| Verrou de vol : « Vol impossible — encore 1:42 » | **Deux lignes qui expliquent** : « Cette tuile est à Alice. » / « Tu pourras la reprendre dans 1 min 12 s. » (§7.3) — *13 août 2026* |
| Paramètres sans donnée Google | **L'adresse du compte est affichée**, pour distinguer plusieurs comptes (§8) — *13 août 2026* |
| Deux modales d'entrée en partie, sécurité puis visibilité des zones | **Une seule, « Joue prudemment », une fois par compte.** La mention de visibilité quitte l'interface et devient une obligation portée par les CGU et la politique de confidentialité (§6.1) — *13 août 2026* |
| Modale Paramètres identique partout | **Contextuelle** : « Cette partie » (Quitter) en partie seulement, « Ce compte » (Déconnexion, Supprimer) au Menu seulement. Permissions dans les deux. Contrepartie obligatoire : lien web de suppression dans Informations (§8) — *13 août 2026* |
| Code de partie dans l'en-tête de la feuille **et** dans l'onglet Inviter | **Onglet Inviter seul.** L'en-tête disparaît : +48 dp de contenu, nom porté par `Semantics` (§7.4) — *13 août 2026* |
| « Quitter la partie » au pied de la feuille Partie | **Bloc « Cette partie » de la modale Paramètres**, avec libellés de section délimitant les portées (§7.4, §8) — *13 août 2026* |
| Flux d'activité en troisième onglet de la feuille | **Pile d'activité permanente en bas gauche de la carte** — 4 entrées, dégradé d'opacité, `IgnorePointer` sauf la ligne du bas, modale au tap. La feuille passe à deux onglets. C'est aussi le châssis du futur chat (§7.2.1, §7.2.2) — *13 août 2026* |
| « Curseur de durée à 8 paliers », sans spécification | **Curseur conservé**, mais rendu conforme : zone tactile de 48 dp autour d'une poignée de 22, ligne de 48 dp, aimantation stricte sur les huit valeurs, tap sur le rail, crans dessinés et valeur affichée en clair (§5.1) — *13 août 2026* |
| « Pastilles colorées » pour les autres joueurs sur la carte | Aucun marqueur d'autre joueur ; les pastilles sont des éléments de liste (§3.4) |
| Palette « 10 couleurs » sans valeurs | 10 valeurs hex validées, rapport du validateur reproduit (§3.1) |
| Emplacement réservé pour le QR code | Supprimé — la garantie d'ajout indolore est architecturale, pas graphique (§7.4) |
| Notification permanente : une ligne | Chapitre complet, avec le cas de la permission refusée (§10) |
| Score vivant : citation de l'exigence | Quatre décisions de rendu (§7.1) |
| 10 points « à trancher en phase design » | 10 tranchés + le trou du 50 km/h (§14) |
| Tableau des scores : « écran ou modale ? » | Feuille par-dessus le Menu, cohérent avec §8.3 (§9) |

## 18.1 Passe de cohérence du 23 août 2026

Issue d'un audit du document contre lui-même. **Aucune décision produit n'est rouverte** : ce sont
des contradictions internes, des trous, et trois points de conception que l'audit a fait remonter.

**Corrections — le document se contredisait :**

| Où | Ce qui était faux | Ce qui est écrit maintenant |
|---|---|---|
| §2.4 | La condition de priorité 6 était un **sous-ensemble** de celle de priorité 5 : sous une priorité stricte, **la ligne 6 ne pouvait jamais s'afficher** — avec elle le seul « Réessayer » de coupure longue | Les conditions portent leur borne de durée et sont mutuellement exclusives, plus une vérification opposable pour toute entrée future |
| §5 / §5.1 / §5.2 | Le § parent disait les deux actions **actives** hors ligne, ses deux sous-sections les disaient **désactivées** | Actives, avec échec explicite au tap et saisie conservée. C'est la règle du § parent, celle qui portait l'argument |
| §7.1 | Le budget carte du repli deux lignes était resté à 65-71 % → 61-67 %, chiffres d'avant la suppression de la poignée de 72 dp | 74-80 % → **70-76 %**, la valeur que le §2.2 annonce déjà |
| §7.1 | *« 2 j 04 h »* était rangé dans la tranche « 2 h à 48 h » alors qu'il vaut plus de 48 h — et c'est l'exemple retenu à quatre endroits du document | Une tranche **« 48 h à 7 j » en jours + heures** est ajoutée ; les exemples avaient raison |
| §8 vs §1.4, §7.4 | « Cette partie » était placé **en premier**, alors que §7.4 justifie son déplacement par « en fin de liste défilante » | Le bloc passe **en dernier**, à la même position que « Ce compte » |
| §13.2 | « Aucun indicateur avant 600 ms » contredisait ses trois applications, qui passent un bouton en indicateur au tap | La règle ne vaut que pour l'**attente subie** ; l'attente provoquée n'a aucun délai |
| §1.6 | `motion-base` donnait une durée unique alors que le § impose « la sortie dure 75 % de l'entrée » | **240 ms entrée / 180 ms sortie** |
| §1.2, §1.7 | Le code de partie s'affichait à 40 dp avec le `letterSpacing: 4` d'un jeton défini à 20 dp | Jeton `type-mono-display` distinct, et interlettrage exprimé en **`em`** |

**Ajouts — le document ne disait rien :**

| Où | Ce qui manquait |
|---|---|
| §1.5 | Pas de jeton `success`, et le vert utilisé en dur (`#007559`) **était la couleur joueur n° 5**. Résolu **sans créer de jeton** : état positif porté par le glyphe, `accent` là où une couleur est nécessaire, pastille de delta neutre dans les deux sens |
| §1.5 | Les sévérités `info` et `bloquant` n'avaient aucun rendu, alors que §2.4 fait porter la sévérité par le glyphe | Table de correspondance sévérité → glyphe → couleur, sur les jetons existants |
| §1.8 *(nouveau)* | **Aucune icône n'était définie nulle part.** Jeu retenu, règles d'emploi, inventaire des 16 usages |
| §5 | Le comportement au clavier de l'Accueil, devenu un écran de fond portant un champ de saisie |
| §5.3 | La course la plus fréquente — **ma** couleur prise, les autres libres — seul le cas « partie pleine » était traité |
| §7.2.2 | Les neuf types de journal étaient **tous à la troisième personne** : rien ne permettait de retrouver *qui* avait fait baisser son score. Deux types ajoutés |
| §7.4 | Le texte du message de partage, seul vecteur d'acquisition au MVP |
| §7.2.1 | La pile restait-elle annoncée au lecteur d'écran malgré `IgnorePointer` ? |

**Conception — trois points rouverts, et un quatrième refermé :**

| Point | Décision |
|---|---|
| **Le header** | L'arithmétique de largeur n'avait jamais été faite : ≈ 348 dp pour 360, **12 dp de marge**. La pastille de delta devient une **surimpression** qui ne consomme aucune largeur, et le seuil de repli descend de **1,3 à 1,1** |
| **La pile d'activité** | Le motif « châssis du futur chat » est **retiré** — c'est l'anticipation que le document refuse deux fois ailleurs. La comptabilité de surface est refaite honnêtement : la pile reprend un peu plus que la bande de 72 dp n'avait libéré, et deux limites concrètes font accepter l'échange |
| **Le contraste** | Tous les ratios valaient sur fond opaque, alors que le header (92 %) et les plaques (88 %) étaient translucides au-dessus d'aplats saturés. **Les surfaces portant du texte au-dessus de la carte deviennent opaques, le flou disparaît** — ce qui supprime au passage un coût de rendu permanent au-dessus de Mapbox |
| **La carte en mode sombre** | La carte suivait le mode clair dans les deux thèmes. `lightPreset: night` s'obtient par le canal de configuration déjà utilisé pour les libellés : la carte suit désormais le mode. Le rapport du §3.1 est à rejouer sur le fond sombre |

**Trois points examinés et laissés en l'état, volontairement :**

- **La fraîcheur de capture dans la liste des joueurs.** Une tuile fait ~65 m de côté ; le porteur
  juge que l'imprécision suffit et que la position d'un joueur n'en est pas déduite.
- **Le curseur de durée du §5.1.** Conservé tel quel, sans étape de confirmation supplémentaire.
- **L'opacité de 60 % hors ligne (§3.3).** Elle efface quatre couleurs joueur sur dix ; c'est
  **l'effet recherché** — l'inconfort doit être perçu et pousser à se reconnecter.

---

## 18.2 Amendement du §1.8 du 26 août 2026 — le paquet d'icônes

Découvert en implémentant #34 (thème Dart des jetons), pas par un audit. **Aucune décision de
conception n'est rouverte** : le jeu reste Phosphor, la graisse reste `Regular`, l'inventaire des
15 usages est inchangé. Seul le *véhicule* change.

**Ce qui était faux, et pourquoi personne ne l'avait vu :**

| Ce qui était écrit | Ce qui est vrai |
|---|---|
| Le paquet est `phosphor_flutter` | `phosphor_flutter` 2.1.0 (mai 2024) **ne compile pas** avec Flutter 3.47 : `IconData` est passé `final class` en 3.43+, et le paquet fait `class PhosphorIconData extends IconData`. Le build échoue à `kernel_snapshot` |
| « tree-shaké à la compilation comme n'importe quelle police d'icônes » | La graisse employée l'est bien (488 636 → 1 620 octets). Les **cinq autres graisses** déclarées par le paquet ne le sont pas : **2,58 Mo** dans l'AAB, mesurés |

**Le piège de détection, qui vaut pour la suite.** `just lint`, `just test` et `just build` sont
tous passés au **vert** avec la dépendance cassée. `flutter analyze` n'analyse pas les sources d'un
paquet tiers, et le compilateur ne compile pas une bibliothèque qu'aucun chemin depuis `main()`
n'atteint : `icones.dart` n'était importé de nulle part. La casse serait sortie au premier écran
qui pose une icône (#43, #46). **Une table de constantes qui n'est référencée nulle part n'est pas
compilée** — d'où la garde ajoutée dans #34 : un test rend une icône de la table, ce qui suffit à
la rendre atteignable et à faire rougir la suite.

**Options examinées :**

| Option | Retenue ? |
|---|---|
| `phosphor_icons` ^3.0.1 (16 juillet 2026, MIT, seule dépendance `flutter`) | **Oui.** Successeur maintenu, qui documente et corrige explicitement cette rupture (`typedef PhosphorIconData = IconData`). Mêmes noms de classe et de membres — la migration est une ligne d'import. Les 15 glyphes du §1.8 y sont tous. Vérifié : build vert, tree-shaking effectif |
| `forui_phosphor` 0.26.1 | Non. Couplé au système de design *forui*, et porte encore une sous-classe d'`IconData` pour le duotone |
| Embarquer le sous-ensemble Phosphor tout de suite | Non — **repoussé, pas écarté**. C'est le point 7 du README, dont la motivation devient la mesure de 2,58 Mo au lieu de l'abandon supposé du paquet |
| Revenir aux `Icons.*` de Flutter | Non. Rouvrirait la décision de trait du §1.8, close, sans nécessité |

**§§ répercutés :** `02-specification-ux.md` §1.8 (nom du paquet, phrase de coût) ·
`README.md` « Ce qui reste ouvert » point 7. Le §1.8 n'est mentionné dans aucun document de rang 1,
donc aucune ligne au journal du cadrage. La ligne récapitulative « Jeu d'icônes | Phosphor
`Regular` » ne nommait aucun paquet et reste inchangée.

---

## 18.3 Amendement du §1.2 du 26 août 2026 — la phrase des graisses

Découvert en transcrivant l'échelle typographique dans le thème Dart (#34). **Aucune valeur ne
change** : le tableau du §1.2 fait autorité et n'est pas touché ; c'est la prose qui le décrivait
mal.

**Ce qui était faux :**

| Ce qui était écrit | Ce que dit le tableau du même § |
|---|---|
| « Graisse 400 par défaut, **réservée aux seuls** `type-display` et `type-title` pour monter à 700 et 600 » | **Quatre** jetons dépassent 400, pas deux : `type-headline` 600, `type-label` 500, `type-mono` et `type-mono-display` 500 |

**Pourquoi le tableau l'emporte, et pourquoi ce n'était pas un choix.** Le paragraphe fautif
s'ouvre sur « il ne touche pas à l'échelle ci-dessus, qui reste invariante » : il se subordonne
lui-même au tableau. La contradiction était donc interne et auto-résolue — le code de #34 a suivi
le tableau sans attendre l'amendement. Ce qui restait à corriger n'était pas une décision mais une
**phrase qui décrivait mal sa propre table**, et qu'un lecteur pressé aurait suivie à la place.

**Ce qui a été retenu :** reformuler la phrase pour qu'elle décrive le tableau, en conservant son
intention — le gras franc reste réservé aux deux plus gros jetons, la direction reste sobre.
L'option inverse (garder la phrase et ramener les quatre jetons à 400) aurait rouvert une décision
de conception close pour corriger une erreur de rédaction : disproportionné.

**§§ répercutés :** aucun. La phrase n'est citée nulle part ailleurs, et le tableau — seul objet
que la spec et le code partagent — est inchangé.

---

## 18.4 Amendement du §1.3 de l'identité du 27 août 2026 — la source des graisses

Suite directe du §18.3, découverte en fermant #60. **Aucune valeur ne change**, là non plus : le
tableau du §1.2 fait toujours autorité et n'est pas touché.

**Ce que le §18.3 avait manqué.** Il concluait « §§ répercutés : aucun. La phrase n'est citée nulle
part ailleurs ». C'était faux : la même affirmation vivait dans `03-identite-visuelle.md` §1.3,
sous la forme « graisse 400 partout sauf `type-display` et `type-title` ». Le §18.3 a donc amendé
le **miroir** (spec UX §1.2, rang 2) en laissant la **source** (identité §1.3, rang 3) affirmer
l'inverse pendant une journée.

C'est exactement le cas que `.claude/pipeline.config.md` décrit pour le rang 3 : « le § concerné
**et** son § miroir dans la spec UX — sinon les deux divergent ». La cascade avait été mesurée à
zéro alors qu'elle valait un, faute d'avoir cherché la phrase par son **sens** plutôt que par ses
mots : les deux formulations ne partagent aucune sous-chaîne commune.

**Ce qui a été retenu :** une seule et même formulation dans les deux §§, vérifiable contre le
tableau jeton par jeton — « graisse 400 par défaut, les autres jetons montant selon le tableau du
§1.2 sans dépasser 600 sauf `type-display` ». Elle est vraie des huit jetons (`display` 700 ;
`title` et `headline` 600 ; `label`, `mono` et `mono-display` 500 ; `body` et `caption` 400), là où
la rédaction du §18.3 laissait encore « 600 réservé aux deux plus gros » alors que `type-headline`
vaut 600.

**§§ répercutés :** `02-specification-ux.md` §1.2 et `03-identite-visuelle.md` §1.3, ensemble.
Rang 1 muet sur les graisses (le cadrage ne nomme que la famille Roboto), donc aucune ligne au
journal des changements du cadrage. Aucune issue ouverte ne cite ces phrases — recherche sur
« graisse », « type-headline », « type-label », « gras franc » : zéro. Le code n'est pas touché :
il a toujours suivi le tableau.

---

## 18.5 Passe de ton des 27 et 28 août 2026 — les textes de l'interface

Issue #29, PR #67. Le seul point de conception laissé ouvert par la phase d'identité (cadrage
§18.4, §19 point 4) : les textes de la spécification avaient été rédigés **avant** que le registre
soit arrêté (`03-identite-visuelle.md` §0.3 et §1.7), dans celui qui *annonce* la mauvaise nouvelle.
L'encadré qui portait la dette en tête du §0 est retiré ; un paragraphe **Ton** le remplace et
énonce la règle en vigueur.

**Ce qui a été appliqué, texte par texte.** Le registre du §1.7 de l'identité : phrases courtes,
verbes au présent, aucun point d'exclamation, aucune interjection, aucun superlatif, aucun emoji.
La mauvaise nouvelle dit **ce qui se passe** puis **ce qu'on peut faire** ; la bonne nouvelle reste
plate. Quatre règles de rédaction ont été fixées pour que le corpus soit cohérent — c'est le sens
du « tout ou rien » :

1. **Un cap de +30 % par texte**, mesuré en caractères et reporté dans la colonne Δ. C'est la
   tolérance que tout conteneur doit absorber (§0) ; une réécriture qui la consomme entièrement ne
   laisse rien à la locale allongée. Aucune ne la dépasse.
2. **Un vocabulaire commun.** La cause d'un échec se dit « Pas de réseau. » ou « Le serveur ne
   répond pas. » ; la conséquence d'une pause de capture, « tes pas ne comptent pas » ; un échec
   de chargement, « *X* n'est pas arrivé. » suivi de « Réessayer ». Un joueur qui a lu un message a
   lu les autres.
3. **Aucune forme genrée.** « Tu es seul dans la partie » et « Tu ne seras pas prévenu » supposent
   un joueur masculin ; l'app ne connaît pas le genre et les clés ARB de #38 figeront la forme.
   Les deux sont reformulés sans participe accordé.
4. **Les libellés d'action, les valeurs, les formats et les noms ne bougent pas** — ils n'ont pas
   de registre. Un seul libellé change, pour son interjection : « Oui, c'est mon pseudo » ; le
   message « C'est bon, tu peux la reprendre » perd la sienne pour la même raison.

**Intouchés par consigne** : « Ta progression s'arrêtera si ton téléphone redémarre » (cadrage
§9.2), « aucune capture pour l'instant » (cadrage §7.5), « dernière capture il y a 2 h » (idem) et
l'avertissement de sécurité du §6.

**Quatre écarts relevés en passant, et ce qui en a été fait :**

| Écart | Traitement |
|---|---|
| L'encadré §0 affirmait que l'avertissement du §6 « reprend le cadrage §16 littéralement ». Le §16 du cadrage n'écrit aucun texte — il exige « avertissement de sécurité à l'onboarding + clause CGU » | Le texte reste intouché comme demandé ; la phrase du §6 devient « Le §16 du cadrage exige cet avertissement sans en écrire le texte ; il est arrêté ici » |
| La réécriture fixée par l'identité §1.7 pour la priorité 6 — « **Le réseau** ne répond plus. » — nomme une cause sur un bandeau qui vaut « quelle qu'en soit la cause », et recrée le piège que le cadrage §10.3 interdit : un serveur en panne lu comme une 4G défaillante, donc une app relancée et un service tué | Rang 1 l'emporte : « Coupure de plus de 5 min. Tes pas ne comptent pas pour l'instant. » (+25 %) — sans cause nommée, et juste dans la durée puisque le bandeau persiste tant que la coupure dure ; l'identité §1.7 est alignée |
| Le cadrage (rang 1) porte lui-même huit des textes à réécrire — §4.3, §4.4, §9.3, §10.1, §10.3 — alors que l'encadré n'en identifiait que deux comme « cités du cadrage ». L'encadré et l'identité prescrivent explicitement la réécriture de deux d'entre eux | **Arrêt `decisions-vs-doc`, tranché par le porteur le 28 août 2026 : la décision gagne.** Sept des huit sont réécrits (« Connexion instable » reste) et le cadrage est amendé à la source — §4.3, §4.4, §9.3, §10.1, §10.3, journal §18.5, reprise §19 ; les sept lignes correspondantes sont marquées « cadrage amendé » ci-dessous, et deux autres en découlent (la notification « serveur », le corps 2 de la modale de départ). L'alternative, garder ces textes en registre « annonce », aurait laissé en l'état les mauvaises nouvelles les plus visibles du jeu — celles pour lesquelles la règle de ton existe |
| Le corps 1 de la modale de départ (§7.4), une fois réécrit, dit déjà « redeviennent libres » ; le corps 2 le répétait | Le corps 2 ne garde que la possibilité de revenir |

**Inventaire.** 176 chaînes entre « » relues : 143 inchangées, 33 réécrites, aucune au-delà de +28 %.

| § | Avant | Après | Δ | Motif |
|---|---|---|---|---|
| §2.1 | « prends du terrain » | *inchangé* |  | accroche de l'identité (§1.5), pas un message |
| §2.1 | « Impossible de joindre le serveur. » | « Le serveur ne répond pas. » | -24 % | dit ce qui se passe ; « Réessayer » dit quoi faire |
| §2.1 | « Réessayer » | *inchangé* |  | libellé d'action |
| §2.4 p1 | « La localisation est nécessaire pour jouer. » | « Sans ta position, Arpendo ne sait pas où tu marches. » | +24 % | la règle devient sa conséquence pour le joueur ; même vocabulaire que l'amorce §12.3 |
| §2.4 p1 | « Réglages » | *inchangé* |  | libellé d'action |
| §2.4 p2 | « Android ne redemandera plus. Ouvre les réglages pour autoriser la localisation. » | *inchangé* |  | explique déjà : ce qui se passe, puis quoi faire |
| §2.4 p3 | « Tu es toujours dans la partie. Autorise la localisation pour reprendre la capture. » | *inchangé* |  | explique déjà |
| §2.4 p4 | « Serveur indisponible — capture en pause. Garde l'application ouverte, la reprise est automatique. » | « Le serveur ne répond pas. Garde l'application ouverte, la reprise est automatique. » | -15 % | nomme la cause et garde l'instruction du cadrage §10.3 (ne pas fermer l'app) — cadrage amendé |
| §2.4 p5 | « Pas de connexion — capture en pause » | « Pas de réseau. La reprise est automatique. » | +20 % | cause ; pendant les 5 premières minutes les positions sont gardées (cadrage §10.1) — cadrage amendé |
| §2.4 p6 | « Capture en pause — tes déplacements ne comptent plus » | « Coupure de plus de 5 min. Tes pas ne comptent pas pour l'instant. » | +25 % | réécriture de l'identité §1.7, sans nommer de cause (cadrage §10.3) — cadrage amendé |
| §2.4 p7 | « Trop rapide — capture en pause » | « Trop vite : tes pas ne comptent pas. » | +20 % | cause puis conséquence, même conséquence que la priorité 6 — cadrage amendé |
| §2.4 p8 | « Cette tuile est à Alice. » | *inchangé* |  | explique déjà (cadrage §18.4) |
| §2.4 p8 | « Tu pourras la reprendre dans 1 min 12 s. » | *inchangé* |  | explique déjà ; le futur date un moment à venir (cadrage §18.4) |
| §2.4 p9 | « Connexion instable » | *inchangé* |  | constat court, rien n'est perdu, rien à faire (cadrage §10.1) |
| §2.4 p10 | « Ta progression s'arrêtera si ton téléphone redémarre » | *inchangé* |  | cité du cadrage §9.2 — garde-fou 1 |
| §2.4 p10 | « Masquer pour cette partie » | *inchangé* |  | libellé d'action |
| §2.4 p11 | « Tu ne seras pas prévenu si la capture s'arrête. » | « Arpendo ne peut pas t'avertir si la capture s'arrête. » | +13 % | forme genrée (« prévenu ») neutralisée ; « avertir » comme l'amorce §10.3 — cadrage amendé |
| §2.4 p12 | « Une nouvelle version est disponible. » | *inchangé* |  | information plate |
| §2.4 p12 | « Mettre à jour » | *inchangé* |  | libellé d'action |
| §2.4 p13 | « Hors ligne trop longtemps : 12 captures perdues. » | « La coupure a duré trop longtemps : 12 captures sont perdues. » | +25 % | cause puis conséquence, en phrase |
| §2.6 | « Annuler » | *inchangé* |  | libellé d'action |
| §4 | « Se connecter avec Google » | *inchangé* |  | libellé officiel Google |
| §4 | « Politique de confidentialité » | *inchangé* |  | libellé de lien |
| §4 | « CGU » | *inchangé* |  | libellé de lien |
| §4 | « Ce compte ne peut plus accéder au jeu. » | *inchangé* |  | constat, sans recours par décision (§12.6) |
| §4 | « Fermer » | *inchangé* |  | libellé d'action |
| §4.1 | « Choisis ton pseudo » | *inchangé* |  | titre |
| §4.1 | « Il sera visible par les autres joueurs. » | *inchangé* |  | information plate |
| §4.1 | « 7 / 16 » | *inchangé* |  | compteur |
| §4.1 | « Continuer » | *inchangé* |  | libellé d'action |
| §4.1 | « 3 à 16 caractères, lettres, chiffres, tiret et souligné. » | *inchangé* |  | aide de saisie |
| §4.1 | « Vérification… » | *inchangé* |  | état |
| §4.1 | « Caractère non autorisé : *é* » | « Pas de *é* dans un pseudo. » | -7 % | l'annonce devient une phrase |
| §4.1 | « Trop court : 3 caractères minimum. » | « Il faut au moins 3 caractères. » | -12 % | dit quoi faire |
| §4.1 | « Ce pseudo n'est pas autorisé. » | *inchangé* |  | sans détail par décision (le filtre ne se joue pas) |
| §4.1 | « *Alex* est déjà pris. » | *inchangé* |  | constat ; quoi faire est évident |
| §4.1 | « *Alex* est disponible. » | *inchangé* |  | bonne nouvelle factuelle — garde-fou 2 |
| §4.1 | « Vérification impossible. » | « Le serveur ne répond pas. » | +4 % | nomme la cause ; même phrase qu'au démarrage |
| §4.1 | « Ce pseudo sera définitif » | *inchangé* |  | titre |
| §4.1 | « Tu ne pourras plus jamais changer *Alex*. Vérifie l'orthographe. » | « Tu ne pourras plus changer *Alex*. Vérifie l'orthographe. » | -11 % | « jamais » dramatise ; la perte se constate |
| §4.1 | « Oui, c'est mon pseudo » | « Garder ce pseudo » | -24 % | interjection retirée ; l'action nomme ce qu'elle fait |
| §4.1 | « Modifier » | *inchangé* |  | libellé d'action |
| §5 | « Arpendo » | *inchangé* |  | nom |
| §5 | « ou » | *inchangé* |  | séparateur |
| §5 | « Conditions d'utilisation » | *inchangé* |  | libellé de lien |
| §5.1 | « Créer une partie » | *inchangé* |  | libellé |
| §5.1 | « La partie démarre tout de suite et se termine le 14 août à 18 h 42. Recharge de vol : 2 min. » | « La partie démarre tout de suite et se termine le 14 août à 18 h 42. Tu peux voler une tuile toutes les 2 min. » | +18 % | « Recharge de vol » est du jargon ; la règle du cadrage §4.2 dite au joueur |
| §5.1 | « Durée de la partie » | *inchangé* |  | libellé |
| §5.1 | « 30 min » | *inchangé* |  | étiquette |
| §5.1 | « 1 mois » | *inchangé* |  | étiquette |
| §5.1 | « 48 h » | *inchangé* |  | étiquette |
| §5.1 | « 1 semaine » | *inchangé* |  | étiquette |
| §5.1 | « 24 heures » | *inchangé* |  | valeur annoncée |
| §5.1 | « 24 h » | *inchangé* |  | valeur |
| §5.1 | « Pas de connexion — impossible de créer une partie. » | « Pas de réseau. La partie n'est pas créée. » | -18 % | cause puis conséquence ; le bouton reste actif |
| §5.2 | « Rejoindre une partie » | *inchangé* |  | libellé |
| §5.2 | « Rejoindre » | *inchangé* |  | libellé d'action |
| §5.2 | « Saisis le code à 6 caractères. » | *inchangé* |  | aide de saisie |
| §5.2 | « Ce code n'existe pas. » | *inchangé* |  | constat court, un des quatre échecs distincts |
| §5.2 | « Cette partie est terminée. » | *inchangé* |  | constat |
| §5.2 | « Cette partie est complète. » | « Cette partie a déjà 10 joueurs. » | +19 % | dit pourquoi |
| §5.2 | « Tu es déjà dans une partie. » | *inchangé* |  | constat |
| §5.2 | « Pas de connexion — impossible de rejoindre. » | « Pas de réseau. Le code n'est pas vérifié. » | -5 % | cause puis conséquence ; parallèle à §5.1 |
| §5.3 | « Impossible de charger les couleurs disponibles. » | « Les couleurs disponibles ne sont pas arrivées. » | -2 % | forme commune des échecs de chargement |
| §5.3 | « Choisis ta couleur » | *inchangé* |  | titre |
| §5.3 | « Entrer dans la partie » | *inchangé* |  | libellé d'action |
| §5.3 | « Cette couleur vient d'être prise. Choisis-en une autre. » | *inchangé* |  | explique déjà |
| §6 | « Joue prudemment » | *inchangé* |  | avertissement de sécurité — garde-fou 1 |
| §6 | « Arpendo se joue dans la rue. Regarde autour de toi, pas ton téléphone. Ne joue pas au volant. Certains lieux ne sont pas des terrains de jeu : respecte les propriétés privées, les établissements scolaires et les lieux de soin. » | *inchangé* |  | avertissement de sécurité — garde-fou 1 |
| §6 | « Lire les conditions d'utilisation » | *inchangé* |  | libellé de lien |
| §6 | « J'ai compris » | *inchangé* |  | libellé d'action |
| §6.1 / §7.4 | « Le classement se met à jour à chaque capture. Personne ne voit la position de personne. » | *inchangé* |  | information plate |
| §7.1 | « 124 hex · 12 400 pts » | *inchangé* |  | valeur |
| §7.1 | « ↑ +300 » | *inchangé* |  | valeur |
| §7.1 | « ↓ −200 » | *inchangé* |  | valeur |
| §7.1 | « Pendant ton absence : ↓ −4 hex » | *inchangé* |  | bilan factuel |
| §7.1 | « 27 j » | *inchangé* |  | format de timer |
| §7.1 | « 2 j 04 h » | *inchangé* |  | format de timer |
| §7.1 | « 18 h » | *inchangé* |  | format de timer |
| §7.1 | « 1 h 12 » | *inchangé* |  | format de timer |
| §7.1 | « 09:47 » | *inchangé* |  | format de timer |
| §7.1 | « Terminée » | *inchangé* |  | état |
| §7.1 | « — hex · — pts » | *inchangé* |  | état de chargement |
| §7.0 | « Partie » | *inchangé* |  | bouton d'action de l'écran Jeu |
| §7.2 | « Recentrer » | *inchangé* |  | bouton flottant |
| §7.3 | « C'est bon, tu peux la reprendre. » | « Tu peux la reprendre. » | -34 % | interjection retirée ; bonne nouvelle plate |
| §7.4 | « Joueurs » | *inchangé* |  | onglet |
| §7.4 | « 5 joueurs · fin dans 2 j 04 h » | *inchangé* |  | en-tête |
| §7.4 | « hex · pts » | *inchangé* |  | en-tête de colonne |
| §7.4 | « (toi) » | *inchangé* |  | marque |
| §7.4 | « dernière capture il y a 2 h » | *inchangé* |  | cité du cadrage §7.5 |
| §7.4 | « Tu es seul dans la partie. » | « Personne d'autre pour l'instant. » | +23 % | forme genrée (« seul ») neutralisée ; « Inviter » dit quoi faire |
| §7.4 | « Inviter » | *inchangé* |  | libellé d'action |
| §7.4 | « aucune capture pour l'instant » | *inchangé* |  | cité du cadrage §7.5 |
| §7.4 | « Impossible de charger les joueurs. » | « La liste des joueurs n'est pas arrivée. » | +15 % | forme commune des échecs de chargement |
| §7.4 | « Mis à jour il y a 6 min » | *inchangé* |  | mention de fraîcheur |
| §7.4 | « il y a 12 min » | *inchangé* |  | horodatage |
| §7.4 | « Hier 18 h 42 » | *inchangé* |  | horodatage |
| §7.4 | « près de toi » | *inchangé* |  | bande de distance |
| §7.4 | « dans ta région » | *inchangé* |  | bande de distance |
| §7.4 | « loin » | *inchangé* |  | bande de distance |
| §7.4 | « Chloé rejoint la partie. » | *inchangé* |  | entrée de flux, factuelle |
| §7.4 | « Bob quitte la partie. 137 tuiles sont libérées. » | *inchangé* |  | entrée de flux, factuelle |
| §7.4 | « La partie se termine dans 1 heure. » | *inchangé* |  | entrée de flux, factuelle |
| §7.4 | « La partie est terminée. » | *inchangé* |  | entrée de flux, factuelle |
| §7.4 | « Sur la dernière heure : Alice +23 tuiles, Bob +12, Chloé +4. » | *inchangé* |  | entrée de flux, factuelle |
| §7.4 | « Bob passe en tête. » | *inchangé* |  | bonne nouvelle plate — l'exemple du questionnaire |
| §7.4 | « Alice dépasse 250 tuiles. » | *inchangé* |  | entrée de flux, factuelle |
| §7.4 | « Alice a pris 5 tuiles à Bob dans la dernière heure. » | *inchangé* |  | entrée de flux, factuelle |
| §7.4 | « Chloé a capturé 30 tuiles en 20 minutes. » | *inchangé* |  | entrée de flux, factuelle |
| §7.4 | « Alice t'a pris 2 tuiles. » | *inchangé* |  | la perte se constate : qui, combien |
| §7.4 | « Tu as pris 3 tuiles à Alice. » | *inchangé* |  | bonne nouvelle plate |
| §7.4 | « Rien ne s'est encore passé. Le premier bilan arrive dans 5 minutes. » | « Rien à relever pour l'instant. Le premier bilan tombe dans 5 minutes. » | +3 % | réécriture fixée par l'identité §1.7 |
| §7.4 | « Impossible de charger la suite. » | « La suite n'est pas arrivée. » | -13 % | forme commune des échecs de chargement |
| §7.4 | « Activité » | *inchangé* |  | titre |
| §7.4 | « Copier le code » | *inchangé* |  | libellé d'action |
| §7.4 | « Partager » | *inchangé* |  | libellé d'action |
| §7.4 | « Donne ce code à tes amis pour qu'ils rejoignent la partie. » | *inchangé* |  | explique déjà |
| §7.4 | « Le code reste valide pendant toute la partie. » | *inchangé* |  | information plate |
| §7.4 | « Code copié » | *inchangé* |  | accusé de réception |
| §7.4 | « Rejoins ma partie sur Arpendo, le code est K7MQ4P. / Arpendo, c'est un jeu de territoire : tu colores les hexagones où tu marches. / https://play.google.com/… » | *inchangé* |  | message de partage, cité en abrégé (trois lignes, §7.4) : sans emoji, factuel |
| §7.4 | « Impossible de charger le code. » | « Le code n'est pas arrivé. » | -17 % | forme commune des échecs de chargement |
| §7.4 | « Quitter définitivement ? » | *inchangé* |  | titre |
| §7.4 | « Tu perds tes 1 247 hexagones et tes 124 700 points. Cette action est irréversible. » | « Tu laisses 1 247 hexagones derrière toi. Ils redeviennent libres, et tu ne les récupéreras pas. » | +16 % | réécriture fixée par l'identité §1.7 — cadrage amendé |
| §7.4 | « Tes hexagones redeviennent libres pour tous les joueurs. Tu peux rejoindre à nouveau, mais tu repartiras de zéro. » | « Tu peux rejoindre à nouveau, mais tu repars de zéro. » | -54 % | la conséquence pour les autres est déjà dans le corps 1 ; au présent |
| §7.4 | « Écris **définitivement** pour confirmer » | *inchangé* |  | libellé de champ |
| §7.4 | « Quitter définitivement » | *inchangé* |  | libellé d'action |
| §7.4 | « Tu as quitté la partie. » | *inchangé* |  | constat |
| §8 | « compte Google · theo@gmail.com » | *inchangé* |  | valeur |
| §8 | « Ton pseudo est définitif. » | *inchangé* |  | information plate |
| §8 | « Permissions » | *inchangé* |  | libellé |
| §8 | « Historique des parties » | *inchangé* |  | libellé |
| §8 | « Supprimer mon compte depuis le web » | *inchangé* |  | libellé de lien |
| §8 | « Cette partie » | *inchangé* |  | libellé de section |
| §8 | « Quitter la partie » | *inchangé* |  | libellé d'action |
| §8 | « Ce compte » | *inchangé* |  | libellé de section |
| §8 | « Se déconnecter de Google » | *inchangé* |  | libellé d'action |
| §8 | « Supprimer mon compte » | *inchangé* |  | libellé d'action |
| §8.1 | « Tout est autorisé. » | *inchangé* |  | état |
| §8.1 | « Localisation en arrière-plan non autorisée » | *inchangé* |  | sous-titre d'état d'une ligne de réglage |
| §8.1 | « Notifications non autorisées » | *inchangé* |  | sous-titre d'état |
| §8.1 | « 2 autorisations manquantes » | *inchangé* |  | sous-titre d'état |
| §8.2 | « Joueur supprimé » | *inchangé* |  | libellé |
| §8.2 | « Aucune partie terminée pour l'instant. » | *inchangé* |  | constat daté |
| §8.2 | « Tes parties apparaîtront ici quand elles seront finies. » | « Tes parties apparaissent ici une fois terminées. » | -13 % | au présent |
| §8.2 | « Impossible de charger l'historique. » | « L'historique n'est pas arrivé. » | -14 % | forme commune des échecs de chargement |
| §8.2 | « abandonnée » | *inchangé* |  | mention |
| §8.3 | « Supprimer ton compte ? » | *inchangé* |  | titre |
| §8.3 | « Ton compte est désactivé immédiatement et toutes tes données sont effacées sous 30 jours. » | *inchangé* |  | constat, au présent |
| §8.3 | « Ton pseudo devient "Joueur supprimé" dans les classements. » | *inchangé* |  | conséquence factuelle |
| §8.3 | « Ta couleur est libérée. » | *inchangé* |  | conséquence factuelle |
| §8.3 | « Tes hexagones redeviennent libres. » | *inchangé* |  | conséquence factuelle |
| §8.3 | « Ton pseudo ne sera jamais réattribué. » | *inchangé* |  | conséquence factuelle — « jamais » est ici un fait, pas une emphase |
| §8.3 | « Écris **supprimer** pour confirmer » | *inchangé* |  | libellé de champ |
| §8.3 | « Supprimer définitivement » | *inchangé* |  | libellé d'action |
| §8.3 | « Ton compte a été supprimé. » | *inchangé* |  | constat |
| §9 | « Partie abandonnée » | *inchangé* |  | titre |
| §9 | « Tous les joueurs ont quitté la partie. » | *inchangé* |  | constat |
| §9 | « Les joueurs ayant quitté la partie n'apparaissent pas au classement. » | *inchangé* |  | information plate |
| §9 | « Cette partie s'est terminée sans joueur. » | *inchangé* |  | constat |
| §9 | « Impossible de charger le classement. » | « Le classement n'est pas arrivé. » | -14 % | forme commune des échecs de chargement |
| §10.1 | « Capture en cours » | *inchangé* |  | nom de canal Android |
| §10.2 | « 124 hex · 2 j 04 h restantes » | *inchangé* |  | valeur |
| §10.2 | « Capture en pause — hors ligne » | « Hors ligne : tes pas ne comptent pas. » | +28 % | notification : court, même conséquence que le bandeau — cadrage amendé |
| §10.2 | « Serveur indisponible — la reprise est automatique » | « Le serveur ne répond pas. La reprise est automatique. » | +8 % | même cause que le bandeau 4, sans l'instruction — une notification n'a pas d'action |
| §10.2 | « Localisation désactivée — capture arrêtée » | « Sans localisation, la capture est arrêtée. » | +2 % | cause puis conséquence, en phrase |
| §10.2 | « Partie terminée » | *inchangé* |  | état |
| §10.3 | « Arpendo t'avertit si la capture s'arrête, et quand la partie se termine. » | *inchangé* |  | amorce, explique déjà |
| §11.1 | « La partie se termine bientôt » | *inchangé* |  | titre de notification |
| §11.1 | « Plus qu'une heure. Tu es 3ᵉ avec 124 hex. » | *inchangé* |  | factuel |
| §11.1 | « Alice gagne avec 312 hex. Tu es 3ᵉ. » | *inchangé* |  | factuel |
| §11.2 | « Mise à jour nécessaire » | *inchangé* |  | titre |
| §11.2 | « Cette version d'Arpendo n'est plus compatible avec le serveur. Installe la dernière version pour continuer à jouer. » | *inchangé* |  | explique déjà : ce qui se passe, puis quoi faire |
| §11.2 | « Ta partie et ta progression sont conservées. » | *inchangé* |  | réassurance factuelle |
| §12.3 | « Arpendo a besoin de ta position pour colorer les hexagones où tu marches. » | *inchangé* |  | amorce, explique déjà |
| §12.3 | « Pour que la capture reprenne toute seule après un redémarrage de ton téléphone. » | « Avec cette autorisation, la capture reprend toute seule après un redémarrage de ton téléphone. » | +19 % | un fragment devient une phrase qui dit ce que donne l'autorisation |

---

## 18.6 Amendement du §2.4 du 30 août 2026 — l'icône du bandeau

Découvert au briefing de #43 (PR #74, lot 1/2), en listant les paramètres à donner à
`EntreeBandeau`. **Aucune décision de conception n'est rouverte** : les trois glyphes restent
`Info` · `Warning` · `WarningOctagon`, la règle « la sévérité se porte par la forme, jamais la
couleur seule » est conservée mot pour mot. Ce qui change est le **statut** de l'icône : d'un
paramètre qu'un appelant fournit, elle devient une dérivée de `severite` que le composant calcule.

**Ce qui était faux, et pourquoi personne ne l'avait vu :**

| Ce qui était écrit | Ce qui est vrai |
|---|---|
| §2.4, table « Paramètres du composant » : `icone` \| glyphe 24 dp — **jamais la couleur seule** pour distinguer les sévérités | Aucune des treize lignes de la table de priorité ne nomme un glyphe : toutes portent une **sévérité**, et §1.8 fait déjà correspondre les trois sévérités aux trois glyphes (`severiteInfo`, `severiteAvertissement`, `severiteBloquant`). Le paramètre n'a donc jamais eu d'appelant qui lui donnerait autre chose que le glyphe de sa sévérité |
| (implicite) l'icône est une donnée de l'entrée | La faire porter par l'entrée oblige `lib/domain/bandeau/` à importer `IconData` et la table `Icones` de `lib/ui/core/theme/`, alors que le module doit rester lisible **sans widget** — la notification permanente du §10.2 applique la même règle de priorité sans rien afficher à l'écran |

Le §2.4 était donc seul à traiter l'icône comme un paramètre : §1.5 et §1.8 la traitaient déjà
comme une fonction de la sévérité. L'amendement ne tranche pas entre trois sections, il **aligne
la seule qui divergeait**.

**Le risque que le paramètre créait.** Un paramètre libre autorise un triangle sur une entrée
`info`. La règle du §2.4 — la sévérité se lit à la forme, pour rester lisible en niveaux de gris,
à petite taille et pour un daltonien — n'est alors plus garantie par la structure, seulement par la
discipline de chaque appelant. La dérivation la rend impossible à enfreindre.

**Options examinées :**

| Option | Retenue ? |
|---|---|
| Retirer le paramètre : l'entrée porte `severite`, le widget fait `Severite → Icones.severite*` | **Oui.** Garde `lib/domain/` sans dépendance à la couche d'interface, rend un glyphe incohérent structurellement impossible, et réconcilie §2.4 avec §1.5 et §1.8 qui le traitaient déjà ainsi |
| Garder `icone` en paramètre explicite, comme l'écrivait le § | Non. Suivait la lettre du document et le critère d'acceptation de #43, au prix des deux défauts ci-dessus. Le § lui-même disait « jamais la couleur seule » — c'est-à-dire que la forme *est* la sévérité |
| Garder le paramètre en le rendant optionnel, avec la dérivation par défaut | Non. Deux chemins pour une seule vérité, dont un que rien n'emprunte : le glyphe incohérent redevient possible, et la structure ne dit plus laquelle des deux sources fait foi |
| Abandonner la décision et ne rien amender | Non — mais c'était la sortie à considérer d'abord. Écartée parce que la cascade est nulle : une cellule de tableau, aucun document de rang 1 concerné, une seule issue ouverte à corriger |

**§§ répercutés :** `02-specification-ux.md` §2.4, table des paramètres (une cellule) · corps de
l'issue #43, critère d'acceptation du bandeau paramétré. Le §2.4 n'est mentionné dans aucun
document de rang 1, donc **aucune ligne au journal du cadrage**. §1.5, §1.8, §10.2 et §12.2 sont
inchangés — vérifié : aucun ne présentait l'icône comme un paramètre. `pipeline.config.md` et
`CLAUDE.md` ne sont pas touchés.

**Ce qui n'est pas une contradiction, et n'est donc pas archivé ici.** Le même amendement a fixé le
libellé de l'action de fermeture de la ligne 12 à « **Fermer** ». Le §2.4 écrivait « fermer » sans
guillemets français et le §11.2 dit seulement « fermable » : aucun libellé n'était arrêté. C'est un
**vide comblé**, pas un § rendu faux — `.claude/rules/decisions-vs-doc.md` le range explicitement
hors du champ de l'arrêt, et il n'y a pas de raisonnement à conserver.

---

## 18.7 Amendement du §2.4 du 30 août 2026 — l'anatomie et les hauteurs du bandeau

Découvert en construisant le widget `Bandeau` (#43, lot 2/2, PR #82), pas par un audit. **Aucune
décision de conception n'est rouverte** : un seul bandeau à la fois, la sévérité portée par la
forme, les textes de la table, les jetons employés — tout est inchangé. Ce sont deux affirmations
d'anatomie qui étaient **arithmétiquement impossibles**, et personne ne les avait posées côte à
côte avec le §1.2 et le §1.4.

**Ce qui était faux, et pourquoi personne ne l'avait vu :**

| Ce qui était écrit | Ce qui est vrai |
|---|---|
| « Hauteur 56 dp (**72 dp** si le texte passe sur deux lignes) » | Une ligne de `type-body` vaut **24 dp** (§1.2, `16 / 24`). Passer d'une ligne à deux ajoute donc 24 dp, jamais 16 : la paire (56, 72) exigerait un rembourrage vertical total de 32 dp **et** de 24 dp à la fois. Et une action, à elle seule, porte le contenu à 48 dp (§1.4) — un bandeau à une ligne **avec** un bouton ne pouvait pas faire 56 non plus, alors que **six des treize lignes** de la table portent une action |
| « Icône 24 dp à gauche, texte `type-body`, zéro à deux actions **à droite** » | Sur l'écran de référence de 360 dp, il reste **260 dp** après les marges d'écran, le rembourrage interne, l'icône et son écart. « Réglages » + « Masquer pour cette partie » (priorités 10 et 11) les consomment entièrement, avant même le message. Sur la priorité 12, « Mettre à jour » + « Fermer » laissent ≈ 72 dp au message, qui s'y plierait sur six lignes. Et le garde `fr-XA` allonge **et** les libellés **et** le message de 30 % |

**Le piège de détection, qui vaut pour la suite.** Les deux erreurs sont invisibles à la lecture :
chaque phrase est plausible isolément, et il faut multiplier trois sections — §1.2 pour la ligne de
texte, §1.4 pour la cible tactile, §0 pour la tolérance de longueur — pour voir qu'elles ne peuvent
pas tenir ensemble. Elles ne sont sorties qu'au premier rendu réel, sur un débordement de 12 px.
**Une anatomie qui énonce des hauteurs absolues doit dire de quoi elles se déduisent**, sinon rien
ne rattrape l'écart entre le nombre écrit et le nombre que la mise en page produit.

**Options examinées pour les hauteurs :**

| Option | Retenue ? |
|---|---|
| Rembourrage `space-4` → **56 / 80 / 112**, et les hauteurs deviennent des résultats déduits | **Oui.** Conserve le 56 nominal, que le document cite déjà ailleurs (§11.2, bouton de 56 dp), garde le rembourrage sur l'échelle du §1.1, et laisse la hauteur entièrement dictée par le contenu comme l'exige le §0 |
| Rembourrage `space-3` → 48 / 72 | Non. Sauverait le 72 mais ramènerait le bandeau à une ligne à **48 dp**, soit exactement le plancher de cible tactile du §1.4 : un message aussi haut qu'un bouton, et le 56 disparaîtrait du document |
| Fixer la hauteur à 56 et laisser le texte se tronquer | Non. Interdit par le §0 — les conteneurs grandissent, ils ne tronquent pas — et par le garde `fr-XA`, qui refuse la troncature |

**Options examinées pour l'anatomie :**

| Option | Retenue ? |
|---|---|
| Actions sur une **seconde rangée**, alignées à droite | **Oui.** Convention de `MaterialBanner`. Le message garde toute la largeur, donc la mise en page ne dépend plus de la longueur des libellés ni de la locale ; les hauteurs restent déterministes |
| Une rangée si ça tient, deux sinon (`Wrap` / `LayoutBuilder`) | Non. La hauteur deviendrait imprévisible — 56, 80 ou 112 selon un libellé et une locale — ce qui viderait de sens les hauteurs que ce § énonce, et doublerait la surface à tester |
| Raccourcir les libellés pour tenir sur une rangée | Non. Rouvrirait des **textes arrêtés** après la passe de ton de #29, et « Masquer » seul ne dirait plus que c'est pour cette partie uniquement — ce que le §9.3 exige d'être clair |

**§§ répercutés :** `02-specification-ux.md` §2.4, paragraphe « Anatomie » (réécrit en trois
paragraphes : anatomie, hauteurs déduites, justification de la seconde rangée) · **§2.2, budget
vertical** · corps de l'issue #43, critère « hauteur 56/72 dp ». Le §2.4 n'est mentionné dans aucun
document de rang 1, donc **aucune ligne au journal du cadrage**. §1.2, §1.4 et §0 sont
**inchangés** : ce sont eux qui faisaient autorité, et c'est le §2.4 qui les contredisait.
`pipeline.config.md` et `CLAUDE.md` ne sont pas touchés.

**Correction de cette entrée, le 30 août 2026, après relecture indépendante.** La version initiale
déclarait la cascade close en ayant vérifié les §§ dont le §2.4 **dépend** — §0, §1.2, §1.4 — et
aucun de ceux qui **dépendent de lui**. Or le §2.2 chiffrait « Bandeau, s'il y en a un | 56 » et en
déduisait « ≈ 648 à 696 dp, soit 81 à 87 % » de carte visible : avec 112 dp, soit **sept des treize
lignes** de la table, c'est 592 à 640 dp, soit 74 à 80 %. Le §2.2 est amendé en conséquence, et sa
conclusion — « empiler trois bandeaux ramènerait la carte sous 60 % » — survit *a fortiori*.
Deux autres corrections du même passage : la liste des hauteurs omettait le cas **deux lignes avec
action** (136 dp) et se lisait comme une énumération close alors qu'elle illustre une règle ; et le
décompte « six lignes portent une action » était faux — ce sont **sept** (priorités 1, 2, 3, 6, 10,
11 et 12). Le §2.2 retient donc la **plage** 56 à 136 dp et chiffre les deux bornes : 81 à 87 % de
carte visible avec un bandeau d'une ligne sans action, 71 à 77 % dans le cas le plus chargé.

**Leçon générale, et c'est la raison d'être de cette correction.** Mesurer une cascade, c'est
chercher dans **les deux sens** : les §§ qui fondent celui qu'on amende, et ceux qui le citent. Le
§2.4 nommait lui-même le §2.2 comme sa justification (« le budget vertical du §2.2 ») — le lien
était écrit, dans le § qu'on relisait, et il n'a pas été suivi.

**Deux jetons ajoutés au module de thème**, tous deux transcrits de sections closes et jusqu'ici
absents : `Icones.taille` (24 dp, §1.8) et `CiblesTactiles.min` (48 dp, §1.4). Sans eux, la taille
du glyphe et la hauteur des boutons auraient été des valeurs en dur dans le widget, ce que le
critère d'acceptation de #43 interdit.

**Troisième amendement, le 30 août 2026 — la bande haute du §1.4.** Relevé par la vérification
avant merge, et **antérieur à ce lot** : le §1.4 écrivait « Sur l'écran Jeu, la bande haute est
entièrement inerte », avec une exception unique explicitement réservée à l'Accueil, alors que le
§2.4 place le bandeau sous le header — donc dans cette bande — et donne un bouton à sept de ses
treize lignes. La contradiction existait dès la rédaction du §2.4 ; elle n'était visible qu'en
posant les deux sections côte à côte, ce que la construction du composant a forcé.

| Option | Retenue ? |
|---|---|
| Écrire une **seconde exception** au §1.4, sur le modèle de la première | **Oui.** Les actions du bandeau sont rares et non urgentes, comme l'icône Paramètres de l'Accueil ; la difficulté d'atteinte est ici un effet **voulu** — on lit le message avant d'agir |
| Descendre les actions du bandeau hors de la bande haute | Non. Séparer un bouton de son message le rend illisible, et déplacer le bandeau rouvrirait l'emplacement unique et le budget vertical du §2.2 |
| Retirer les actions des lignes concernées | Non. « Réglages » est le **seul chemin de sortie** d'une permission refusée (cadrage §9.3, §12.2) : sans lui, un joueur sans localisation est enfermé |

**§§ répercutés :** `02-specification-ux.md` §1.4, cellule de la bande haute. §7.1 est **inchangé** —
les puces de header restent inertes, et c'est désormais dit dans la cellule elle-même. §12.2 est
inchangé : son bouton d'action « Partie » est en bande basse.

## 18.8 Amendement du §1.2 du 3 septembre 2026 — la composition du logotype

**La contradiction.** Le brief de #46 (interrogatoire du 27 août 2026, validé) verrouillait
« Logotype `Text('Arpendo')` Roboto w500, interlettrage `+0,02 em` », alors que le §1.2 de la
spec écrivait « Le logotype n'est pas composé en Roboto : c'est un dessin, livré en SVG avec
l'identité » (miroir : identité §1.3). Relevée au briefing du lot 2a, le 3 septembre 2026 — le
`grep` des sources qu'impose `decisions-vs-doc` n'avait pas été fait sur ce point au brief du
27 août, même cause que les deux erreurs du brief de #43.

**Le fait qui tranche.** L'actif livré `documents/assets/logo-arpendo.svg` compose lui-même le mot
par un `<text font-family="Roboto, Arial, sans-serif" font-weight="500" letter-spacing="0.5">`
(≈ `+0,02 em` à corps 27) : le « dessin » que la prose de l'identité §1.5 décrivait — « lettres
dessinées sur une base linéale à contraste faible, hampes raccourcies » — n'a jamais été réalisé.
Aucun actif ne porte de lettrage dessiné.

**Options examinées :**

| Option | Retenue ? |
|---|---|
| **La décision gagne** — le logotype est du texte Roboto w500, les documents s'alignent sur l'actif réel | **Oui.** Le rendu `Text` est fidèle au seul logotype qui existe ; zéro actif à produire ; le mode sombre et le réglage de taille système viennent gratuitement |
| Le document gagne — rendre le logotype depuis le SVG | Non. Il n'existe pas de lettrage dessiné à rendre ; le `<text>` SVG serait rendu par `flutter_svg` avec un support partiel, pour aboutir… à du Roboto |
| Faire dessiner le lettrage décrit | Non. Charge de création hors périmètre, aucune valeur : la direction « Relevé » est close et l'actif Roboto est l'identité publiée |

**§§ répercutés :** `02-specification-ux.md` §1.2 (la ligne inversée : composé en Roboto w500,
taille en hauteur de capitale) et §1.8 (le logotype sort de la liste des « dessins hors
Phosphor ») · `03-identite-visuelle.md` §1.3 et §1.5 (miroirs, même formulation). Le §4 de la spec
est **inchangé** : « hauteur de capitale 24 dp » et « les ressources SVG du signe et du logotype
sont livrées avec `03-identite-visuelle.md` §1.5 » restent vrais — `logo-arpendo.svg` existe et
sert hors app. Aucun document de rang 1 ne mentionne le logotype : **aucune ligne au journal du
cadrage**. `pipeline.config.md`, `CLAUDE.md` et le README racine sont inchangés (leurs mentions
désignent les fichiers SVG, toujours exacts). Corps et brief de #46 déjà conformes — aucune issue
ouverte ne cite la composition du logotype (le domaine Compte, qui portera l'écran Connexion,
n'est pas découpé).

**Seconde édition du §1.5, le 4 septembre 2026 (relecture indépendante du lot 2a).** La phrase
« le signe se place à gauche du mot » est restée telle quelle au premier passage et pouvait se
lire comme contredisant le bloc vertical du §4 de la spec (signe 96 dp **au-dessus** du nom). Le
§1.5 qualifie désormais les deux compositions : logo horizontal (`logo-arpendo.svg`, usage hors
app) et bloc de marque à l'écran (spec UX §4). **Aucune décision nouvelle** — le §4, de rang
supérieur, gouvernait déjà l'écran ; l'édition lève l'ambiguïté, elle n'arbitre pas.

## 18.9 Amendement du §1.6 du 4 septembre 2026 — le « 6 % » du retour d'appui

**La contradiction.** Le §1.6 écrivait « Échelle 0,98 plus assombrissement de la surface de
6 % », alors que le §1.5 définit l'état pressé par un **jeton**, `accent-pressed` — `#052D11` en
clair (qui n'est pas un noir à 6 % sur l'accent : ce calcul donnerait `#11391C`) et `#D2F8C8` en
sombre, qui **éclaircit** (« voile blanc de 16 % », identité §0.1 règle 3, §1.1). Relevée par la
relecture indépendante du lot 2a de #46, le premier code à implémenter le retour d'appui.

**Pourquoi la décision gagne — et pourquoi ne jamais « resimplifier » dans l'autre sens.**
L'inversion clair/sombre n'est pas un goût : c'est la **contrainte ΔE calculée** de l'identité.
Les dix couleurs joueur occupent toute la roue entre L 0,47 et 0,76 ; toute variante d'accent
sombre **assombrie** retombe dans cette bande (mesuré : ΔE 11 à 12, sous le plancher de 15 —
identité §0.1). En mode sombre, l'état pressé ne peut donc qu'éclaircir. Un « assombrissement de
6 % » uniforme est inimplémentable sans violer cette mesure.

**Options examinées :**

| Option | Retenue ? |
|---|---|
| **La décision gagne** — le §1.6 renvoie au jeton : « passage de la surface à son état pressé — `accent-pressed` (§1.5) sur une surface d'accent, qui fonce en clair et éclaircit en sombre ; state layer Material par défaut ailleurs » | **Oui.** Une seule source pour l'état pressé (la table du §1.5), et le §1.6 cesse de porter un chiffre que rien ne calcule |
| Le document gagne — implémenter un voile de 6 % | Non. Contredirait la table de jetons du §1.5 et la mesure ΔE de l'identité ; en sombre, il serait faux par construction |
| Garder « 6 % » comme approximation documentaire | Non. Un chiffre normatif faux est pire qu'une absence : le premier test écrit contre lui rougirait sur du code juste |

**§§ répercutés :** `02-specification-ux.md` §1.6 (la phrase du retour d'appui). §1.5 et identité
§0.1/§1.1 **inchangés** — ce sont eux qui faisaient autorité. Hors documents :
`app/lib/ui/core/theme/mouvement.dart`, docstring du jeton `press` (répétait le « 6 % »), corrigée
dans le même commit. Aucun document de rang 1 ne mentionne le retour d'appui : pas de ligne au
journal du cadrage.

## 18.10 Amendement du §1.6 du 4 septembre 2026 — l'exception de l'indicateur de progression

**La contradiction.** Le §1.6 écrivait « Aucune exception. Le réglage désactive les animations,
il les désactive toutes », et l'écran d'attente du lot 2b de #46 rend un
`CircularProgressIndicator` Material qui pilote son propre `AnimationController` et tourne
indéfiniment, `MediaQuery.disableAnimations` compris — mesuré par la relecture indépendante.

**Options examinées :**

| Option | Retenue ? |
|---|---|
| **Le § gagne une exception explicite et nommée** — l'indicateur de progression indéterminé anime en continu : état, pas transition ; sa présence est l'information | **Oui.** (1) La distinction est déjà dans l'esprit du § (« chaque transition a un état final lisible à l'arrêt » — un indicateur indéterminé n'a pas d'état final) ; (2) un spinner figé est indiscernable d'un gel de l'app — une dégradation, pas une protection ; (3) c'est le comportement natif d'Android, et l'apparition différée de 600 ms (§2.1) borne déjà le mouvement inutile |
| Figer l'indicateur sous le réglage | Non. Fidèle à la lettre, contraire à l'intention : l'utilisateur y lirait un gel |
| Retirer l'indicateur sous le réglage | Non. Retirerait l'information elle-même — le § interdit précisément qu'une animation porte seule une information, pas qu'un état s'affiche |

**Garde-fous, pour que « Aucune exception » ne s'érode pas :** l'exception est **nommée et
unique** — l'indicateur de progression indéterminé, ni « les indicateurs » ni « les états
animés » ; toute nouvelle exception repasse par un amendement de § (`/contradiction`), jamais par
analogie. **L'invariant vérifiable reste intact** : tout ce qui passe par `Mouvement` tombe à
0 ms sous le réglage (test qui parcourt l'énumération), et l'indicateur Material n'y passe pas —
le jour où on voudrait le styler, il resterait hors des jetons de durée.

**§§ répercutés :** `02-specification-ux.md` §1.6 (paragraphe « Aucune exception », complété d'un
paragraphe d'exception nommée). §2.1 inchangé (le différé de 600 ms y était déjà). Aucun document
de rang 1 ni de rang 3 ne mentionne le réglage : cascade nulle, mesurée sur les ancres
`disableAnimations`, « aucune exception », « indicateur » dans `01-cadrage.md` et
`03-identite-visuelle.md`. Hors documents : rien — `mouvement.dart` ne parle que des jetons.

## 18.11 Alignement des actifs du signe du 4 septembre 2026 — un seul dessin, celui de l'icône

**Le constat, au HITL du lot 2b de #46.** Le signe affiché à l'écran (`signe-arpendo.svg` : deux
courbes organiques emboîtées) ne correspondait pas à l'icône de lancement (variante A″2 : œuf
calculé, cercle parfait, hexagone), et le mainteneur a tranché : **un seul dessin, celui de
l'icône**. Ce n'était pas une contradiction à arbitrer : la prose du §1.5 décrivait DÉJÀ l'œuf et
le cercle parfait depuis l'amendement de #50 (PR #70) — les actifs `signe-arpendo.svg`,
`logo-arpendo.svg` et les deux blocs SVG inline du §1.5 n'avaient jamais été rattrapés. Le
document gagne, les actifs s'alignent.

**Appliqué :** `documents/assets/signe-arpendo.svg` réécrit (géométrie A″2 sans fond, cadrée
`viewBox="24.3 22.3 62 62"`, stroke 3, opacités 0,26/0,52 — celles de l'icône) ; copies
recopiées à l'identique (`app/assets/`, `documents/maquettes/claude-design-v2/` — md5 égaux, la
copie app est en outre gardée par test) ; `logo-arpendo.svg` : groupe signe remplacé (échelle
0,897 sur l'emprise de l'ancien) ; blocs inline du §1.5 mis à jour (œuf abrégé, les fichiers
font foi) ; opacités corrigées dans la doc du composant `BlocDeMarque`. Le rendu app est
inchangé dans son mécanisme : `ColorFilter.mode(primary, srcIn)` conserve les nouvelles opacités
comme les anciennes.

**Aucun § de prose amendé** — la prose était la cible. Spec §4 (« courbes de niveau refermées
sur un hexagone ») tient pour la nouvelle géométrie. Cadrage muet sur la géométrie du signe.

## 18.12 Amendement du §2.1 du 4 septembre 2026 — l'écran d'attente perd son indicateur, le bloc de marque se fige

**Le constat, au HITL du lot 2b de #46.** Les trois états de l'écran d'attente **déplacent le
bloc de marque** vers le haut : haut du signe à 415,7 dp en `Pret`, 397,7 dp quand l'indicateur
paraît (−18 dp), 363,7 dp en `Injoignable` (−34 dp de plus) — **52 dp de dérive**, mesurés au
pixel sur les captures, densité 3. Mécanique : le groupe `bloc + zone d'état` était centré **dans
son ensemble** entre deux `Spacer`, donc chaque agrandissement de la zone d'état remontait le bloc
de la moitié de la croissance, et le bouton « Réessayer », posé hors de la paire de `Spacer`,
poussait de 40 dp de plus. Le mainteneur a tranché deux choses : le bloc ne bouge plus, **et**
l'indicateur disparaît.

**Options examinées :**

| Option | Retenue ? |
|---|---|
| **Figer le bloc et retirer l'indicateur**, sans rien mettre à la place | **Oui.** « Pour un MVP c'est très bien […] en attendant on fait sobre » (mainteneur). Le bloc affiché porte déjà l'information « ça démarre », et l'attente est **bornée par le délai du client HTTP** (`ApiConfig.delaiParDefaut`, 10 s par tentative) : l'écran ne peut pas rester statique indéfiniment |
| Figer le bloc, **garder** l'indicateur en réservant sa place dès le premier état | Non. Corrige la dérive mais laisse un creux visible dans l'état initial, et conserve un mouvement que le mainteneur juge non informatif |
| Figer le bloc, retirer l'indicateur, **faire pulser lentement le signe** à la place | Non — **reporté**, pas écarté. C'est le sujet de l'issue ouverte le même jour : deux questions restaient à instruire (voir ci-dessous), et le §1 ne définit aucun jeton de pulsation |
| Ne rien changer | Non. La dérive de 52 dp est un défaut visible, mesuré, et indépendant de la question de l'indicateur |

**La borne qui rend l'absence d'indicateur sûre, et non seulement sobre.** L'écran statique est
acceptable **parce que** le délai du client HTTP majore l'attente. C'est une condition écrite,
donc vérifiable : le jour où un flux allongerait l'attente au-delà de cette borne — téléchargement
d'actifs, migration de base locale —, l'absence d'indicateur redevient un gel apparent et la
question se rouvre. Le §2.1 porte cette clause.

**Ce qui a été reporté, et pourquoi.** L'animation discrète du signe (pulsation, illumination) a
été sortie de cette PR vers une issue dédiée : deux objections méritent d'être instruites avant
d'écrire un jeton de mouvement. **(1) Accessibilité** — le §1.6 exige que l'exception « reste
rendue, jamais retirée » sous `disableAnimations` ; une surface pulsante centrale de la taille du
bloc de marque est une gêne bien plus grande, pour qui a demandé zéro mouvement, qu'un cercle de
48 dp. **(2) Le délai de 600 ms perd son sens** : il existe pour qu'un indicateur n'apparaisse pas
puis ne disparaisse aussitôt ; une pulsation qui démarre sur un élément **déjà affiché** ne
clignote pas de la même façon, et il faudrait trancher si elle démarre à 0 ms ou après un délai.
Motif du report côté mainteneur : « on y ajoutera de l'animation et une transition animée à la
prochaine page » — le lien est donc à faire avec la transition attente → Connexion, que le domaine
Compte livrera.

**La position du bloc — un vide comblé, pas une contradiction.** Le §4 place le bloc « Centré,
tiers haut » sur Connexion et le §5 « Centré, bande haute » sur Accueil ; le §2.1 n'avait **jamais**
dit où le placer sur l'écran d'attente. Le « à l'identique » du §4 porte sur la **composition** —
le §5 le montre en écrivant « même composition qu'au §4 » tout en fixant sa propre position. Le
mainteneur a choisi le **centre vertical**, en connaissance de la conséquence qui lui a été
présentée : le bloc **sautera** au passage attente → Connexion, puisque Connexion le place en
bande haute. Conséquence assumée et documentée ici ; elle sera à reprendre avec la transition
animée ci-dessus, qui est précisément l'endroit où ce saut se traitera.

**§§ répercutés :** `02-specification-ux.md` §2.1 (origine — indicateur retiré, borne du délai
HTTP écrite, stabilité et position du bloc fixées) ; §13.2, table « attente subie / provoquée »
(« démarrage de l'app » retiré des exemples d'attente subie — la règle des 600 ms reste entière
pour les autres) et table « Où / Forme » (ligne « Démarrage de l'app » réécrite) ; §1.6, exception
nommée — son pointeur `(§2.1)` **redirigé vers `(§13.2)`** et la mention du différé de 600 ms
généralisée : l'exception **survit à son premier cas d'usage**, l'indicateur indéterminé restant
en service au §4.1 (vérification du pseudo), dans les boutons (§5.1, §5.2) et en pied de liste
paginée (§13.2). Cascade nulle au-dessus du rang 2, **documents parcourus** et non seulement
grepés : `01-cadrage.md` (seule occurrence d'« indicateur » : le bouton Recentrer du §4.3, sans
rapport), `03-identite-visuelle.md`, `04-chiffrage.md` — aucune occurrence. Hors documents :
`app/README.md` (le piège `pumpAndSettle` perd son objet), `EcranAttente` et ses tests (minuteur
et état d'indicateur devenus morts) ; `.claude/pipeline.config.md` et `CLAUDE.md` muets.
Rang 5 : #46, description et critère d'acceptation, plus le brief d'agent.

## 18.13 Refonte du 8 décembre 2026 — la spec et l'identité suivent les décisions de la refonte

**Le constat.** La refonte ouverte le 1er décembre 2026 a statué, du 4 au 5 décembre, des
décisions que la spec et l'identité contredisaient : l'étude `documents/refonte/etudes/03-da-ux.md`
(M21 à M24), les décisions de jeu M14, M15 et M17, le périmètre du MVP de l'étude 04 (M31, M33,
M34) et l'ADR backend-11. L'inventaire du chantier 9b
(`documents/refonte/09-inventaire-des-contradictions.md`) en a relevé 26 lignes dans ces deux
documents, hors moteur et hors SDK de carte ; c'est son étape 2. Les lignes liées à Unity ou au SDK
Mapbox (`LocationPuck3D`, glTF, `lightPreset`, style Standard, Flutter) restent à l'étape 3.

**Ce qui a été retenu, et pourquoi** — l'état courant est dans les §§ ; ici, le motif.

| Décision | Motif |
|---|---|
| Couche hexagones toujours opaque (§3.3, §7.5) | L'opacité de 60 % hors ligne rapprochait l'ocre et l'émeraude à ΔE 6,1 sur sol clair (étude 03 §2). Le bandeau et le header figé disent déjà la coupure |
| Tuile colorée en entier, sans remplissage radial (§3.3) | Décision du mainteneur, 4 décembre. La durée `motion-map` n'a pas été revue (inventaire 1.4-11) : elle reste |
| Ni `Hero` ni cascade (§1.6, §7.4) | Simplifications de l'étude 03 §3. Le repère de la tuile de destination apparaît en fondu `motion-fast`, le jeton d'apparition d'une pastille |
| Pile d'activité réduite à une ligne, un seul nœud d'accessibilité (§7.2.1) | Étude 03 §3. Dégradé, seuils de `textScaler` et `IgnorePointer` n'ont plus d'objet ; l'emprise passe de ≈ 240 × 120 à ≈ 240 × 30 dp |
| Un seul cran de feuille, à 55 %, **pour toutes les feuilles** (§2.5) | Réponse 1.8-3 du mainteneur (7 décembre), puis, le même jour, l'avertissement de sécurité, la modale Activité et Paramètres à 55 % aussi, contenu défilant. Écarté : une hauteur fixe par feuille, Partie à 55 % et les autres à 92 % |
| Pas de podium, un indicateur unique au lieu des squelettes (§9, §13.2) | Étude 03 §3 |
| Tuiles avant points au tableau des scores (§9) | Réponse 1.8-2 : « tuiles avant points, partout ». Le §9 s'aligne sur la règle du §7.1 |
| « Recentrer » remet la position **et le nord**, et apparaît aussi quand la carte est tournée (§7.0, §7.2) | Réponse 1.8-7 ; puis le mainteneur, le 7 décembre : sans cela, une carte tournée en suivi ne retrouve le nord qu'à la main, puisque la rotation à deux doigts garde le suivi (étude 02 §2). La caméra « verrouillée » devient « en suivi », le nom que lui donne le cadrage §7.3 (§7.2, §12.2) |
| Session perdue : bandeau en priorité 4, avertissement, localisation accordée (§2.4) ; état de notification détachée (§10.2) ; la déconnexion reste retirée en partie (§8) | ADR backend-11 et inventaire 1.4-26. Placée après les trois lignes de localisation et avant le réseau : un 401 suppose un serveur joignable. La condition « localisation accordée » la rend exclusive des lignes 1 à 3. Avertissement et non bloquant : la carte reste visible, figée comme hors ligne — bloquant la masquerait comme pour la localisation refusée, ce que rien ne justifie ici (mainteneur, 8 décembre, après la relecture). Textes de l'ADR retenus par le mainteneur le 7 décembre |
| Corps de la modale de suppression : « Ton compte est effacé immédiatement. » (§8.3) | M33 et ADR backend-10. Texte retenu par le mainteneur le 7 décembre |
| Aucune notification de partie au MVP (§9, §10, §11.1, §12.1) | M31 : le push doit rester ajoutable, il n'est pas livré |
| Partie chargée entière, sans agrégation ni pagination (§3.3, §13.2, §13.4, §14 déc. 7) | M34. Le §13.4 et la décision 7 du §14 restent numérotés, réduits à une ligne |
| Historique des parties hors MVP (§8, §8.2) | M34. Le §8.2 garde son numéro, réduit à une ligne |
| Version recommandée retirée (§2.4, §11.2) | M34. La « troisième forme » du bandeau — le message tapable — n'avait pas d'autre emploi : elle sort avec la ligne 12 |
| Flux réduit aux quatre événements de structure, sans bande de distance (§7.2.1, §7.4, §13.1) | M34. L'inventaire n'en portait aucune ligne pour la spec ; le mainteneur l'a fait entrer dans cette étape le 7 décembre |
| Verrou de vol par couple voleur-victime, plafond de vitesse à 25 km/h sur 30 s (§7.3, §14 déc. 11) | M14, M15 |
| Marqueur ombré en deux tons, coque inversée intégrée, liseré unique (identité §1.6, spec §3.4.1) ; il ne suit plus le cap (§3.4) | Étude 03 §1, M17, M23 |

**L'audit préalable.** `/audit-spec-ui` a relevé 82 constats sur les sections touchées : 14 tombent
avec les lignes de l'étape, 11 sont corrigés au passage dans des phrases déjà réécrites (renvois
§13 → §12.2, §14 → §13.2, §10 et §8.2 → cadrage §12.1 et §12.2, §13 → §12 ; ordre du §10.2 ;
seconde condition de la ligne « Vitesse » ; « trois panneaux » ; mentions d'historique), 57 sont
renvoyés hors de cette étape.

**§§ répercutés :** `02-specification-ux.md` §1.6, §1.8, §2.1, §2.2, §2.4, §2.5, §3.2 (renvoi de
priorité), §3.3, §3.4, §3.4.1, §4 (renvois de priorité), §5.1, §5.2, §5.3, §6, §7.0, §7.2, §7.2.1,
§7.2.2, §7.3, §7.4, §7.5, §8, §8.2, §8.3, §9, §10.1, §10.2, §10.3, §11, §11.1, §11.2, §12.1, §12.2,
§13.1, §13.2, §13.4, §14, §15.2 ; `03-identite-visuelle.md` §1.6, §1.7, §4.4 (entrée datée). La
cascade vers le cadrage, le chiffrage et le glossaire est l'étape 1 de l'inventaire ; vers le PRD
et les issues, ses étapes 4 et 5.

## 18.14 Refonte du 9 décembre 2026 — la spec et l'identité ne nomment plus le moteur ni le SDK de carte

**Le constat.** Le 4 décembre 2026, le client est passé de Flutter et `mapbox_maps_flutter` à
Unity 6.3 LTS et au SDK Mapbox pour Unity v3.2.0 (étude `documents/refonte/etudes/01-moteur.md`).
La spec et l'identité nommaient la pile Flutter et le style Mapbox Standard : portée, typographie,
mode sombre de la carte, fond de carte, couche hexagones, marqueur, icônes, faisabilité. L'inventaire
du chantier 9b en a relevé 17 lignes dans ces deux documents ; c'est son étape 3. La méthode, arrêtée
par le mainteneur le 7 décembre : le document énonce la règle sans nommer le moteur, et renvoie à
l'ADR qui porte le mécanisme.

**Ce qui a été retenu, et pourquoi** — l'état courant est dans les §§ ; ici, le motif.

| Décision | Motif |
|---|---|
| Les règles ne nomment plus d'API Flutter (`MediaQuery`, `Semantics`, `IgnorePointer`, `SafeArea`, `BackdropFilter`, `FittedBox`, `Curves`, `SnackBar`…) : elles disent ce que voit ou garantit l'interface | Une API nommée devient fausse au changement de moteur, la règle non. Le mécanisme sous Unity est dans les ADR `client-02`, `client-06` et `client-07` |
| Fond de carte sans éclairage, en couleurs globales, quatre surfaces ; table des couleurs par mode recopiée de l'étude 03 §2 (§3.2) | Le SDK pour Unity n'a ni style Standard ni libellés réglables (ADR `client-08`). Le fond est dessiné par le client : ses couleurs, que le style Standard fournissait, devaient être écrites quelque part |
| Bâti en relief plafonné vers 15 m, toits à la couleur du territoire (§3.2, hiérarchie) | Variante B, retenue par le mainteneur le 4 décembre (étude 03 §1) |
| Hexagones en maillages par paquet de cellules, contour tracé par le shader (§3.3) | Étude 03 §1 : plus de `FillLayer` ni de `LineLayer` |
| Marqueur : un modèle de la scène, la seule chose vivante (§3.4, §3.4.1) | Plus de `LocationPuck3D` ; la teinture par instance ne dépend plus d'un SDK |
| Roboto embarquée, Phosphor en police d'icônes (§1.2, §1.8 ; identité §1.3, §3) | Étude 03 §3, ADR `client-07` |
| Rejeu du validateur en sombre : fait ; l'écart de contour qu'il révèle reste ouvert (§1.5 ; identité §1.4) | L'étude 03 §2 a mesuré le sol sombre `#191D1A` : les trois couleurs les plus sombres y tombent de 2,3 à 3:1, et elle demande le contour `#EDEAE0` à 30 % ; le §3.3 dit 25 %. Trancher la valeur n'est pas une ligne Unity ou Mapbox : l'écart est écrit ouvert, pas fermé (relecture de la PR #150) |
| Faisabilité (§15) réécrite à partir des deux essais du 4 décembre ; trois replis du §15.2 « à arrêter au vu de l'essai » | Réponse du mainteneur, 9 décembre : l'essai sur son téléphone mesure justement ces trois points, les arrêter avant revenait à les choisir à l'aveugle. Candidat écrit pour les toits : le premier curseur de l'étude 03, bâti neutre plafonné vers 4 m |

**L'audit préalable.** `/audit-spec-ui` a relevé 74 constats sur les sections touchées : 5 tombent
avec les lignes de l'étape, 3 sont corrigés au passage (marge du seuil de repli ; renvoi « §2 du
cadrage » → §7.6 ; repli des unités déjà en `type-caption`), 66 sont renvoyés hors de cette étape.

**§§ répercutés :** `02-specification-ux.md` chapeau, §0, §1.2, §1.5 à §1.8, §2.3, §2.5, §3.2 à
§3.4.1, §4.1, §5, §5.3, §7.1, §7.2, §7.2.1, §7.4, §8.1, §12.2, §14, §15.1, §15.2 ;
`03-identite-visuelle.md` §1.3, §1.4, §3, §4.5 (entrée datée). La cascade vers le cadrage et le
chiffrage est dans la même étape ; vers le PRD et les issues, les étapes 4 et 5 de l'inventaire.

## 18.15 Essai sur vrai téléphone du 12 décembre 2026 — le marqueur immobile au repos, le contour tranché, la faisabilité arrêtée

**Le constat.** L'essai 3 a fait tourner les deux essais du 4 décembre en IL2CPP ARM64 sur le
Nothing Phone (1) du mainteneur ; il s'est achevé le 12 décembre 2026
(`documents/refonte/essais/COMPTE-RENDU-TELEPHONE.md`). C'était la condition qui restait à la
réserve des ADR du client. Ce que la carte et la capture devaient prouver y tient, à une exception
près : la respiration du marqueur. Le 13 décembre 2026, le mainteneur a retenu les
recommandations de la session chargée de porter l'essai dans les documents (« Go,
recommandations »).

**La contradiction.**

- **Citation source** — cadrage §13.1 : « **Aucune animation de squelette** : le marqueur est une
  forme fermée qui **flotte** (±3 % en 2,4 s) au lieu de marcher. » La spec §3.4.1 et l'identité
  §1.6 portaient la même respiration.
- **Citation décision** — compte rendu, « Batterie, écran de jeu, avec et sans respiration » :
  « **Respiration : retirée.** Elle ajoute **+70 %** à l'écran livré (seuil : +10 %). » Le seuil
  avait été fixé avec le mainteneur le 10 décembre 2026, avant la mesure : la respiration était
  gardée si elle ajoutait moins de 10 % à l'écran de jeu sans elle.

**Ce qui a été retenu, et pourquoi** — l'état courant est dans les §§ ; ici, le motif.

| Décision | Motif |
|---|---|
| Le marqueur flotte, **immobile au repos** ; ni animation de squelette ni animation continue (cadrage §13.1, spec §3.4.1, identité §1.6) | L'animation elle-même ne coûte presque rien (+4 % entre les conditions A et B du compte rendu) : c'est le rendu continu à 30 images/s qu'elle impose qui coûte. Au repos, l'écran se redessine une fois par seconde |
| « Ni animation continue », et non « aucune animation » | L'essai n'a mesuré que l'animation continue. Un mouvement déclenché par un événement — le marqueur qui rejoint sa nouvelle position, l'animation de « Recentrer » — n'a été ni mesuré ni décidé : « aucune animation » l'aurait interdit sans raison (relecture de la session lead, 13 décembre) |
| Le flottement à 0,25 fois la hauteur reste | Posé une fois, il ne coûte rien. « Capsule flottante », dans la story 87 du PRD #4, reste exact |
| Contour en mode sombre : `#EDEAE0` à 30 %, 25 % en mode clair (spec §1.5, §3.3 ; identité §1.4) | Le rapport du validateur rejoué sur le sol sombre (étude 03 §2) le demande : les trois couleurs joueur les plus sombres y passent sous 3:1. L'essai n'a pas testé le mode sombre, rien ne contredit ce rapport. Choix du mainteneur |
| Le contour s'estompe avec la distance (spec §3.3) | En dézoom, une cellule de quelques pixels est presque entièrement mangée par son contour de 1 dp (compte rendu, « Constats du rendu en dézoom »). La loi d'estompage se règle à l'arrêt visuel. Choix du mainteneur |
| La couche est ordonnée par file de rendu, jamais par un décalage en hauteur (spec §3.3) | Décalée de 0,4 m, elle se bat en profondeur avec le sol quand la caméra est à 20 km : le plan proche à 10 m ne laisse qu'une précision de profondeur de quelques mètres |
| Le renvoi « mécanisme : ADR `client-02` » de la spec §3.2 et §3.3 est corrigé | L'ADR `client-02` ne porte que les shaders (« Décision », point 7) ; `color_id` par les sommets et la table globale viennent de l'étude 03 §1, l'ordre de rendu de l'essai 3. Écart relevé le 11 décembre, corrigé ici parce que ces lignes changeaient |
| Faisabilité (spec §15) : les replis « à arrêter au vu de l'essai » sont arrêtés | Toits colorés : tenus sans toucher au SDK, le repli du bâti neutre plafonné vers 4 m est abandonné. Temps de trame : la cadence de 30 images/s tient en MSAA 4x, aucun repli. Batterie : la respiration sort, comme le repli le prévoyait. Lecteur d'écran : tenu, aucun repli, le test d'accessibilité reste obligatoire. La mesure de la ligne du header à 200 % reste due : l'écran d'essai n'avait pas ce header |

**Options écartées :**

- *Garder la respiration.* Elle contredit un seuil fixé avant la mesure ; le garder après coup
  aurait rendu la mesure décorative.
- *Une respiration qui ne réveille le rendu que par moments.* Le compte rendu la laisse « à
  essayer, si on y tient ». Non essayée, non inscrite au registre des reports (cadrage §20), sur le
  choix du mainteneur. Elle se rouvre avec une mesure de batterie, au même seuil de +10 %.
- *Le contour à 25 % dans les deux modes.* Il laisse trois couleurs sous 3:1 sur le sol sombre.

**§§ répercutés :** `01-cadrage.md` §13.1, §13.2, §18.13 ; `02-specification-ux.md` §1.5, §3.2,
§3.3, §3.4.1, §15.1, §15.2 ; `03-identite-visuelle.md` §1.4, §1.6, §4.6 (entrée datée) ;
`documents/adr/LISEZMOI.md` et les ADR `backend-11`, `client-01` à `client-08`, passés à
« Accepté » ; `.claude/pipeline.config.md`, « Sources de vérité ». Vers le PRD et les issues : la
passe `repercussions` au merge.

## 18.16 Écarts du 11 décembre 2026 — l'encart de création, la pile d'activité

**Le constat.** Les écarts relevés le 11 décembre 2026 entre documents, tranchés par le mainteneur
le 13 décembre, touchent trois passages de la spec. Raisonnement complet, avec ceux du cadrage, du
glossaire et des guides : `documents/archive/decision-ecarts-du-11-decembre.md`.

| Décision | Motif |
|---|---|
| L'encart du §5.1 dit « Tu peux voler une tuile au même joueur toutes les 3 min. », la valeur suivant la durée | Il citait l'ancienne règle, un verrou de 2 min ; le verrou est par victime, de 3 ou 5 min (cadrage §4.2). Forme choisie par le mainteneur entre deux |
| Le §2.2 dit la pile « sous les contrôles ; sa ligne unique est une cible de tap » | « Non interactive sauf sa ligne du bas » datait d'une pile à plusieurs lignes |
| Le §1.2 nomme une exception à « sans troncature » : la ligne de la pile d'activité | Elle est tronquée à l'ellipse pour ne jamais doubler de hauteur (§7.2.1) ; son texte entier reste annoncé par le lecteur d'écran et affiché dans la modale « Activité » |

**§§ répercutés :** `02-specification-ux.md` §1.2, §2.2, §5.1.

## 18.17 Amendement du §2.4 du 20 décembre 2026 — la session perdue se dit aussi au démarrage, sur Connexion

**Le constat.** Le tri de #188, le 20 décembre 2026, a relevé que la priorité 4 du §2.4 réservait
le bandeau de session perdue au joueur « en cours de partie ». Or, au démarrage, une session
perdue mène à l'écran Connexion (§2.1, étape 2) avant que l'app sache s'il y a une partie : la
condition n'y est jamais vraie. L'ADR `backend-11` (« Décision », point 7) fait pourtant du
bandeau, « à l'ouverture suivante », le seul canal d'un joueur sans `POST_NOTIFICATIONS`. Tranché
par le mainteneur le 20 décembre 2026 : la spec est amendée.

| Décision | Motif |
|---|---|
| La priorité 4 couvre aussi la session perdue constatée au démarrage, affichée sur l'écran Connexion, avec les mêmes textes | Sans elle, le joueur sans notifications arrive sur Connexion sans savoir pourquoi ; l'ADR `backend-11` l'exige déjà |
| Sur l'écran Connexion, le bandeau n'a pas d'action | « Se connecter » mène à l'écran Connexion : le joueur y est déjà |
| La ligne 4 est amendée, aucune entrée n'est ajoutée | La table garde treize entrées (PRD #4, story 93), et ses conditions restent mutuellement exclusives |
| « Localisation accordée » qualifie les deux cas | Les conditions 1 et 2 sont recalculées à chaque reprise du premier plan (§2.4, « Réévaluation ») : sans elle, la 4 pourrait être vraie sur l'écran Connexion en même temps qu'une condition plus prioritaire, ce que la « Vérification opposable » du §2.4 interdit |
| Le compte banni reste hors bandeau | Il reçoit la modale du §4, inchangée |

**Options écartées.** Abandonner l'effet — au démarrage, Connexion sans message : la spec serait
restée en contradiction avec l'ADR `backend-11`. Déplacer le message hors du bandeau, en simple
texte sur l'écran Connexion : le §2.4 fait du bandeau le porteur de tout message d'état
persistant, session perdue comprise.

**§§ répercutés :** `02-specification-ux.md` §2.4, §4.

## 18.18 Amendement des §1.3, §1.8, §1.9, §2.6 et §4.1 du 24 décembre 2026 — les finitions de l'écran du pseudo

**Le constat.** À l'arrêt visuel de #189, sur téléphone, le mainteneur a refusé les finitions de
l'écran : message collé au champ, « Modifier » isolé dans du vide, « Réessayer » réduit à un texte,
angles et contours disparates. Le §2.6 imposait `space-12` entre l'action et l'annulation de toute
boîte, le §4.1 donnait ⚠ sans message hors ligne, et rien ne fixait le bouton secondaire, le bouton
désactivé ni le contour du champ. Tranché par le mainteneur le 24 décembre 2026.

| Décision | Motif |
|---|---|
| `space-12` est réservé aux actions destructives, `space-3` sinon (§2.6) | L'écart protège d'un tap destructeur ; garder un pseudo ne détruit rien, et le vide isolait « Modifier » |
| Un bouton secondaire, à contour (§1.9), pour « Modifier » et « Réessayer » | Un libellé seul ne se lisait pas comme un bouton |
| Tous les boutons en `radius-sm` (§1.3) | Le même angle que le champ qu'ils côtoient ; la boîte et le bandeau gardent `radius-md` |
| Le bouton désactivé prend `outline` et `on-surface-muted` (§1.9) | À 38 % d'opacité, le contraste de son libellé tombait à 1,45:1 en clair ; il est de 3,6:1 |
| Le contour du champ dit le focus et le refus (§1.9) | Sans règle, Unity y mettait son bleu |
| Hors ligne, un message propre ; pas de ⚠ sur un champ vide (§4.1) | Un ⚠ devant la règle de format ne disait pas ce qui se passe |

**Options écartées.** Garder `space-12` partout : c'est l'effet que le mainteneur a refusé à
l'écran. Donner à la confirmation du pseudo une boîte à part : le §2.6 veut un composant unique.

**§§ répercutés :** `02-specification-ux.md` §1.3, §1.8, §1.9 (ajouté), §2.6, §4.1.

## 18.19 Amendement des §1.8 et §4.1 du 25 décembre 2026 — le relief de l'écran du pseudo

**Le constat.** Le mainteneur trouvait l'écran du pseudo de #189 plat : rien n'y évoquait Arpendo.
Parmi trois esquisses, il a retenu les courbes de niveau du signe et leur sommet, en décor au-dessus du
titre. Le §4.1 n'en disait rien ; le §1.8 le contredisait : « Les seuls dessins hors Phosphor sont
ceux de l'identité — le signe, l'icône d'app, la silhouette de notification ». Tranché par le
mainteneur le 25 décembre 2026.

| Décision | Motif |
|---|---|
| Le relief entre dans la table du §4.1 | L'écran prend un élément propre à Arpendo, sans jeton ni couleur de plus |
| Le §1.8 le nomme parmi les dessins hors Phosphor | Il est tiré du signe et n'est pas une icône : l'exception reste limitée à cet écran |

**Options écartées.** Retirer le relief : c'est rendre l'écran plat. Le ranger parmi les dessins de
`03-identite-visuelle.md` : la liste du §1.8 restait à compléter.

**§§ répercutés :** `02-specification-ux.md` §1.8, §4.1.

## 18.20 Amendement des §5.1, §5.2 et §5.3 du 25 décembre 2026 — la panne du serveur sur l'Accueil

**Le constat.** À l'interrogatoire de #190, une contradiction interne : les §5.1 et §5.2 donnaient à
l'erreur réseau le bandeau de priorité 5, dont le texte promet « la reprise est automatique »
(§2.4). C'est vrai de la capture en partie, pas d'un bouton de l'Accueil, que le joueur doit toucher
de nouveau. Le §13.3 range déjà l'échec local à un bouton parmi les messages en ligne. Tranché par le
mainteneur le 25 décembre 2026.

| Décision | Motif |
|---|---|
| « Le serveur ne répond pas. » sous le bouton touché, qui redevient actif (§5.1, §5.2) | Le message dit ce qui a échoué là où le joueur a agi, comme au choix du pseudo (§4.1), et ne promet aucune reprise |
| La durée choisie et le code saisi sont conservés | Réessayer, c'est toucher de nouveau le bouton : rien n'est à ressaisir |
| Le §5.3 dit la même chose de « Entrer dans la partie » | Il était muet sur la panne à la validation |

**Options écartées.** Garder le bandeau : sa promesse serait fausse sur cet écran. Lui donner un autre
texte hors partie : le §2.4 veut un texte par condition.

**§§ répercutés :** `02-specification-ux.md` §5.1, §5.2, §5.3. Le cadrage §10.3, qui parle de la
capture en partie, est inchangé.

## 18.28 Amendement du §6 du 27 décembre 2026 — « Joue prudemment » sans poignée

Rangé ici, à côté de l'Accueil dont elle dépend, et non à la fin du journal.

**Le constat.** À l'arrêt visuel de #190 : le §2.5 donne à toute feuille une « Poignée de 32 × 4 dp centrée
en haut », et le §6 interdit de fermer celle-ci en la glissant. La poignée y promettait un geste sans
effet. Tranché par le mainteneur le 27 décembre 2026.

| Décision | Motif |
|---|---|
| « Joue prudemment » n'a pas de poignée (§6) | Rien ne s'y glisse |
| Sa place reste vide | Le contenu ne bouge pas quand le choix de la couleur la remplace |

**Options écartées.** Garder la poignée : elle invite à un geste ignoré. La griser : un état de plus à
dessiner, pour dire la même chose.

**§ répercuté :** `02-specification-ux.md` §6.

## 18.21 Amendement des §1.4, §2.2, §2.4, §7.0, §7.2, §7.2.1 et §7.4 du 25 décembre 2026 — l'attribution Mapbox

**Le constat.** Au tri de #212 : Mapbox exige sur toute carte de son SDK Unity son logo et trois liens
(docs.mapbox.com, « Attribution », section Unity, lue le 25 décembre 2026), et la spec ne leur donnait
aucune place. Le §1.4 voulait 48 dp, « Aucune exception », le §7.0 plafonnait les contrôles posés sur la
carte, le §7.4 ne voulait « pas de bande » en bas de l'écran. Tranché par le mainteneur le
25 décembre 2026.

| Décision | Motif |
|---|---|
| Tout en bas, dans les 32 dp sous la pile et « Partie » (§7.0) | Rien d'autre ne bouge à l'écran, et ces liens se touchent rarement |
| Une exception au §1.4, pour ces trois liens seulement : 32 dp de haut, sans écart avec ce qui est au-dessus | La place libre ne fait que 32 dp ; ils restent au-dessus des 24 px du critère 2.5.8 des WCAG 2.2 |
| La zone tactile de la pile s'étend vers le haut seulement (§7.2.1) | Centrée sur sa ligne d'environ 30 dp, elle recouvrait les liens d'environ 9 dp |
| À grande police, la pile et les boutons remontent (§7.0, §7.2) | L'attribution passe sur plusieurs lignes, vu à l'essai sur téléphone à 200 % |
| Une plaque opaque (§7.0) | Règle du §1.5 pour tout texte posé sur la carte |

**Options écartées.** Remonter la pile et les boutons d'environ 24 dp, pour garder 48 dp : les
contrôles couvraient la carte plus haut. Poser l'attribution au-dessus de la pile, à gauche : elle
flottait seule au milieu du bord quand il n'y a pas d'activité. Des liens de 24 dp avec 8 dp d'écart :
plus difficiles à toucher.

**§§ répercutés :** `02-specification-ux.md` §1.4, §2.2, §2.4, §7.0, §7.2, §7.2.1, §7.4.

## 18.22 Amendement du §12.3 du 25 décembre 2026 — l'amorce de la localisation d'arrière-plan

**Le constat.** En préparant les déclarations de #31 : Google Play exige que le message affiché dans
l'app avant la demande contienne le mot « localisation » et dise que l'usage a lieu en arrière-plan ou
application fermée (support.google.com/googleplay/android-developer/answer/9799150, lue le
25 décembre 2026). L'amorce du §12.3 ne disait ni l'un ni l'autre : « Avec cette autorisation, la
capture reprend toute seule après un redémarrage de ton téléphone. » Tranché par le mainteneur le
25 décembre 2026.

| Décision | Motif |
|---|---|
| L'amorce nomme la localisation collectée application fermée, puis dit à quoi elle sert | Exigence de Google ; la raison reste la même pour le joueur |
| Le moment de la demande ne change pas | L'exigence porte sur le texte |

**Option écartée.** Garder l'ancienne phrase : la déclaration de localisation en arrière-plan risquait
le refus.

**§ répercuté :** `02-specification-ux.md` §12.3.

## 18.23 Amendement des §3.2 et §7.5 du 26 décembre 2026 — une zone jamais vue, hors ligne

**Le constat.** À l'arrêt visuel de #212, sur le Nothing Phone en mode avion : une zone non mise en
cache s'affiche à la couleur du sol, `#E9E7E1` relevé en clair, et non au fond `surface-dim`
(`#F1EDE2`) que voulait le §3.2. Le SDK Mapbox pose le sol uni d'une tuile avant d'avoir ses données.
La ligne « Chargement initial » du §7.5 disait elle aussi « Carte au fond `surface-dim` ». Tranché par le
mainteneur le 26 décembre 2026.

| Décision | Motif |
|---|---|
| Une zone non mise en cache reste à la couleur du sol | Les deux teintes sont proches, et le sol ne change pas de couleur quand la tuile arrive |
| `surface-dim` reste le fond avant l'ouverture de la carte, et celui de l'état « Erreur » | Aucune tuile n'existe alors |

**Option écartée.** Masquer chaque tuile jusqu'à l'arrivée de ses données : du code de plus autour du
SDK, faisabilité non vérifiée, pour un écart à peine visible.

**§§ répercutés :** `02-specification-ux.md` §3.2, §7.5.

## 18.24 Amendement du §7.4 du 27 décembre 2026 — quitter une partie quand on en est le dernier joueur

**Le constat.** Au tri de #193 : la confirmation de départ promettait à tous « Tu peux rejoindre à
nouveau, mais tu repars de zéro. » Le départ du dernier joueur clôt la partie (cadrage §4.5) : son code
ne sert plus, et la phrase devenait fausse pour lui. La phrase du décompte, elle, ne disait rien des cas
à un et à zéro hexagone. Tranché par le mainteneur le 27 décembre 2026.

| Décision | Motif |
|---|---|
| Le dernier joueur lit « Tu es le dernier joueur : la partie s'arrête avec toi. » à la place du corps 2 | Il ne pourra pas revenir, et son geste arrête la partie |
| Sans hexagone, la phrase du décompte est absente ; le titre, le corps 2, le champ et les boutons restent | Il n'y a rien à compter |
| Au singulier pour un seul hexagone | Accord de la phrase |

Le cadrage §4.4 n'est pas touché : « Il peut ensuite rejoindre à nouveau » reste vrai tant que la partie
vit.

**§ répercuté :** `02-specification-ux.md` §7.4.

## 18.25 Amendement du §3.2 du 27 décembre 2026 — les murs du joueur, et l'eau sous les tuiles

**Le constat.** Au tri de #215, sur des captures simulées de la place de la République — données
OpenStreetMap, couleurs de la spec, grille H3 : des murs neutres découpent un territoire en miettes,
surtout vers l'horizon, et font des trous noirs en mode sombre. Le §3.2 voulait « murs neutres » partout.
Il ne disait rien, par ailleurs, d'une tuile qui recouvre de l'eau. Tranché par le mainteneur le
27 décembre 2026.

| Décision | Motif |
|---|---|
| Sur une tuile possédée, les murs prennent la couleur du joueur, plus foncée ; ils restent neutres sur une tuile libre | Le territoire se lit d'un bloc |
| L'assombrissement se règle sur le téléphone, à l'arrêt visuel de #215 | Il dépend de l'écran réel ; les captures employaient 0,72 à 0,82 selon l'orientation du mur |
| Une tuile possédée couvre l'eau | Une tuile surtout faite d'eau, un pont par exemple, se verrait à peine une fois capturée |

**Le risque accepté** (OKLab × 100, vision normale, couleur multipliée en sRGB, calculé le 27 décembre
2026 ; daltonisme non recalculé) :

| Facteur | Plus petit écart d'un mur à la couleur d'un autre joueur | Plus petit écart d'un mur à son toit |
|---|---|---|
| 0,85 | 10,5 — vert pomme foncé et ocre | 5,3 — prune |
| 0,80 | 9,1 — vert pomme foncé et ocre | 7,1 — prune |
| 0,75 | 8,6 — vert pomme foncé et ocre | 9,0 — prune |
| 0,70 | 9,0 — lilas foncé et prune | 10,8 — prune |

**Option écartée.** Garder les murs neutres partout, comme le disait le §3.2.

**§ répercuté :** `02-specification-ux.md` §3.2.

## 18.26 Amendement des §3.2, §3.4.1 et §7.1 du 27 décembre 2026 — l'écran Jeu : Mapbox en panne, temps restant, marqueur

**Le constat.** Au tri de #214. Le §3.2 voulait le fond `surface-dim` quand Mapbox refuse les tuiles, même
carte ouverte : le joueur aurait perdu une carte déjà affichée. Le §7.1 donnait un seul format de 10 min à
2 h, « 1 h 12 », qui ne dit pas comment écrire 47 minutes. Le §3.4.1 dessine le marqueur de face, alors
qu'à l'inclinaison retenue pour la carte, 30° depuis la verticale, on le voit d'en haut. Tranché par le
mainteneur le 27 décembre 2026.

| Décision | Motif |
|---|---|
| Mapbox refuse les tuiles, carte ouverte : le bandeau s'affiche et la carte reste | Comme hors ligne : ce qui est chargé garde sa valeur |
| De 10 min à 1 h, le temps restant s'écrit en minutes seules, « 47 min » | Un format par palier, sans « 0 h 47 » |
| Le marqueur est penché vers l'arrière, toujours face à la caméra | La silhouette 1 : 1,7 et le bandeau de couleur se voient à l'écran |

`[T]` : `socket_top` est un nœud du prefab du marqueur, et non plus d'un glTF, qu'Unity ne lit pas sans
paquet (ADR `client-02`, « Décision », point 4.5).

**§§ répercutés :** `02-specification-ux.md` §3.2, §3.4.1, §7.1 ; `03-identite-visuelle.md` §1.6.

## 18.27 Amendement des §2.4 et §10.4 du 27 décembre 2026 — les captures perdues, sans nombre

**Le constat.** Au tri de #226. Le §10.4 faisait compter les captures perdues « côté serveur, sur les
positions rejetées ». Or le cadrage §10.1 fait purger la file du téléphone au-delà de 5 minutes : le
serveur ne reçoit jamais ces positions. Tranché par le mainteneur le 27 décembre 2026.

| Décision | Motif |
|---|---|
| Le message ne porte plus de nombre : « tes pas n'ont pas compté » | Personne ne peut plus compter ce qui a été purgé |
| Le téléphone constate la perte, une fois par épisode, si au moins une position a été perdue | Un joueur immobile n'a rien perdu |

**Options écartées.** Le nombre par le téléphone : app fermée, il compterait aussi les tuiles déjà au
joueur. Le nombre par le serveur : il contredit la purge.

Le cadrage ne change pas : son §10.3 demande seulement de l'indiquer « une fois », sobrement.

**§§ répercutés :** `02-specification-ux.md` §2.4, §10.4.

## 18.29 Le dessin du 28 décembre 2026 — la spec suit la direction « g »

**Le constat.** Le mainteneur trouvait l'application plate et générique. Un audit de tout ce qui est affiché,
six directions, puis une septième qui réunit ses choix : elle change la police, les formes, l'écran Jeu, le
parcours d'entrée en partie et la moitié des textes. Validée le 28 décembre 2026.

Les décisions, leurs motifs, les mesures et les options écartées sont dans
`documents/archive/decision-dessin-du-28-decembre.md` : elles touchent aussi le cadrage et l'identité.

**§§ répercutés :** `02-specification-ux.md` §0 à §9, §11 à §15, sauf §1.6 hors `motion-news`, §2.4 hors
anatomie, §3.1 hors renvoi et §7.3 ; `03-identite-visuelle.md` §1 à §1.8, §1.10, §3, §4.7.

## 18.30 Amendement de la spec du 29 décembre 2026 — les états manquants du dessin

**Le constat.** Le dessin du 28 décembre montrait chaque écran quand tout va bien. #248 a dessiné 121
écrans d'état, dont trois écrans validés repris (`connexion`, `parametres`, `partie`), de jour et de nuit : `documents/audit-visuel/captures/directions/g/`. Les quatre premières
décisions sont du mainteneur, le 28 décembre 2026, sur esquisses.

| Décision | Motif |
|---|---|
| À la Connexion, un message prend la place de l'accroche ; le nom remonte une fois pour toutes | Le plus long message tient entre le nom et le bouton, et la marque ne bouge dans aucun état |
| Feuille ouverte en partie, la mention Mapbox reste tout en bas, la feuille au-dessus d'elle | Elle garde sa place de l'écran Jeu, et rien ne la recouvre |
| Les trois amorces de permission sont des pages vertes, comme « Lève la tête » | Une seule forme pour ce qui se lit avant d'agir |
| « Tu as quitté la partie. » s'écrit en grand au milieu de l'Accueil | Le message se voit sans fond ni icône, là où l'œil lit déjà un nom |
| La mention reste par-dessus tout voile, seul le clavier la recouvre | Mapbox l'exige lisible tant que sa carte se voit |
| Les 55 % de hauteur d'une feuille comptent la mention | La carte garde la place que le §2.5 lui promet |

**À la séance du 29 décembre 2026, sur une planche de toutes les images**, le mainteneur a validé les dessins et ces huit
points :

| Décision | Motif |
|---|---|
| « Quitter la partie » peut demander de défiler | Avec la mention et deux lignes de plus, elle passe sous le pli ; le mot à écrire protège, pas la place |
| « Continuer », « Tableau des scores » et « Version 1.0 » entrent dans la spec | Le dessin en avait besoin, elle n'en disait rien |
| Sur l'Accueil, un échec fait monter ce qui est au-dessus de lui ; sur « Lève la tête », il tient dans l'écart | Le signe et les titres restent en place |
| La boîte de confirmation porte le contour du bandeau | La nuit, elle se confondait avec la feuille voilée |
| À 200 %, le signe descend et tout défile sous lui, bouton compris | Rien n'est coupé ni rétréci |
| À 200 %, deux nouvelles au plus, une seule quand la seconde toucherait le personnage, au-dessus des boutons | Cinq couvraient le personnage ; l'onglet « Activité » garde tout |
| À 200 %, l'action d'un bandeau passe sous son message, et le bandeau peut couvrir le personnage | Il se lit en entier |
| Une partie abandonnée n'a qu'un texte et pas de liste | Le cadrage §4.5 n'y laisse ni joueur ni score ; « Cette partie s'est terminée sans joueur. » doublait l'autre |

**Options écartées.** Laisser les Paramètres dépasser 55 % de l'écran : ils monteraient plus haut que les autres
feuilles. Un message sous l'accroche : le nom devait remonter plus haut encore. La mention entre la
carte et la feuille : elle changeait de place à chaque ouverture. Une boîte ou une feuille pour les amorces :
deux formes de plus à apprendre. Une pilule ou un bandeau pour le départ : le bandeau dit un état qui dure.

**§§ répercutés :** `02-specification-ux.md` §0, §1.5, §1.9, §2.1, §2.2, §2.4, §2.5, §2.6, §4, §5, §5.3, §7.0, §7.2,
§7.2.1, §7.4, §8, §8.3, §9, §12.3, §13.1, §15.2 ; `03-identite-visuelle.md` §1.5.

## 18.31 Amendement du §2.6 du 31 décembre 2026 — une confirmation envoyée sans réseau

**Le constat.** Le §2.6 n'avait qu'un message d'échec, « Le serveur ne répond pas. ». Sans réseau, il accuse le
serveur à tort, ce que le cadrage §10 demande d'éviter. Relevé au tri de #191, tranché par le mainteneur.

| Décision | Motif |
|---|---|
| Hors ligne, la boîte de confirmation dit « Pas de réseau. » | Le joueur sait que la panne est chez lui, et réessaie au bon moment |

**Option écartée.** Garder un seul message : le joueur sans réseau croirait le serveur en panne.

**§ répercuté :** `02-specification-ux.md` §2.6. Vaut pour la suppression du compte (#191) et le départ d'une partie (#193).

## 18.32 Amendement du §3.4.1 du 31 décembre 2026 — le shader du personnage

**Le constat.** Le cadrage §13.1, la spec UX §3.4.1 et l'identité visuelle §1.6 disaient les deux tons du personnage
« peints dans sa texture », et l'ADR `client-02` comptait trois shaders. Or le personnage passe devant les immeubles, ce
qui demande un shader à lui. Relevé en codant #214, accordé par le mainteneur.

| Décision | Motif |
|---|---|
| Le shader du personnage peint aussi son flanc sombre et son reflet | Le dessin est le même, les bords restent nets à toute taille, et il n'y a pas d'image à produire |

**Option écartée.** Garder la texture : une image à produire et le personnage à reprendre, pour le même rendu ; le
quatrième shader restait nécessaire.

**§§ répercutés :** `01-cadrage.md` §13.1 et §18.27 ; `02-specification-ux.md` §3.4.1 ; `03-identite-visuelle.md` §1.6 ;
ADR `client-02`, « Décision », point 4.7.

## 18.33 Amendement du §3.4.1 du 1er janvier 2027 — l'ombre et la hauteur du personnage

**Le constat.** La spec voulait le personnage à un quart de sa hauteur au-dessus du sol, sur une ellipse aplatie. Vu sur
le téléphone, le mainteneur a relevé que l'ombre ne suivait pas l'angle de la caméra : à 60° au-dessus de l'horizon, un
disque posé au sol paraît presque rond.

| Décision | Motif |
|---|---|
| Le personnage est à 0,09 fois sa hauteur au-dessus du sol | On voit où il se tient, comme sur la maquette |
| Son ombre est un disque posé au sol, de 36 dp, vu à l'angle de la caméra | Elle suit le sol de la carte ; le corps en cache une partie |

**Options écartées.** La spec à la lettre : l'ellipse aplatie suppose une vue au ras du sol. La maquette : même défaut.
L'essai de #247, à un quart de hauteur sur un disque au bon angle : l'ombre se lit comme une tache à part.

**§§ répercutés :** `02-specification-ux.md` §3.4.1 ; `03-identite-visuelle.md` §1.6.

## 18.34 Amendement des §3.3, §7.1, §7.5 et §12.2 du 1er janvier 2027 — le temps restant pendant une coupure

**Le constat.** Le cadrage §10.1 et la spec disaient le cadre figé pendant une coupure. L'issue #214, décision 4, n'a figé
que le score : le temps restant se calcule de `ends_at` et de l'heure, sans réseau. Relevé à la vérification de #214,
tranché par le mainteneur.

| Décision | Motif |
|---|---|
| Hors ligne, session perdue ou carte masquée, le score se fige et le temps restant continue | La partie ne s'arrête pas : un temps figé serait faux, et le joueur en raterait la fin |

**Option écartée.** Figer aussi le temps : il serait faux jusqu'au retour du réseau.

**§§ répercutés :** `01-cadrage.md` §7.2, §10.1, §10.2 et §18.28 ; `02-specification-ux.md` §3.3, §7.1, §7.5 et §12.2.

## 18.35 Amendement des §1.1, §1.3, §1.5, §1.9, §2.5, §2.6 et §8.3 du 1er janvier 2027 — la feuille au Menu et la boîte de suppression

**Le constat.** À l'arrêt visuel de #191, sur téléphone, le mainteneur a trouvé étranges les coins rentrants des
Paramètres ouverts au Menu, et la boîte de suppression trop haute : le clavier en cachait la moitié, pour des détails
dont le joueur qui part n'a pas besoin. Tranché sur maquettes.

| Décision | Motif |
|---|---|
| Sans carte derrière la feuille, le bord de sa bande est droit (§1.3, §2.5) | Le coin rentrant dit le bord de la carte ; au Menu, il n'y en a pas |
| La boîte de suppression n'a ni corps ni liste (§8.3) | Le joueur sait ce qu'il demande ; la page web et la politique de confidentialité disent le reste |
| L'action d'une confirmation à mot est rouge, du même rouge la nuit (§1.5, §1.9, §2.6) | Un geste sans retour doit alerter ; le `danger` de la nuit, en fond, paraît rose |
| L'écart entre l'action et « Annuler » passe de 48 à 32 dp (§1.1, §2.6) | Le mot à écrire protège déjà d'un appui par erreur ; l'échec s'y écrit encore |

**Options écartées.** « Ton pseudo ne sera jamais réattribué. » gardé en petit. Le rouge pâle de `danger` en fond la nuit.
« Annuler » en bouton secondaire, à contour.

**§§ répercutés :** `02-specification-ux.md` §1.1, §1.3, §1.5, §1.9, §2.5, §2.6, §8.3 ; `03-identite-visuelle.md` §1.9 ;
ADR `backend-10`, « Contexte ».

## 18.36 Amendement des §8, §8.3 et §12.2 du 2 janvier 2027 — le lien web de suppression

**Le constat.** À l'arrêt visuel de #191, le mainteneur a jugé inutile la ligne « Supprimer mon compte depuis le web » des
Paramètres. Le §8 l'imposait dans les deux contextes, comme contrepartie de la suppression retirée en partie.

| Décision | Motif |
|---|---|
| Aucun lien vers la page web de suppression dans les Paramètres, au Menu comme en partie (§8) | Au Menu, l'action rouge fait le même travail ; en partie, « Confidentialité » mène à la page |

**Options écartées.** Garder la ligne. La retirer au Menu seulement, ce que la session recommandait : en partie, aucune ligne
ne supprime le compte, et une partie peut durer un mois.

**§§ répercutés :** `01-cadrage.md` §15 et §18.30 ; `02-specification-ux.md` §8, §8.3, §12.2 ; ADR `backend-10`, « Contexte » ; ADR
`backend-12`, table des stories.
