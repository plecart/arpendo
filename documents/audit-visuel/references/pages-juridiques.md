# Références extérieures : pages juridiques et pages d'action grave

Volet de l'audit visuel, 27 décembre 2026. Quatorze références pour les trois pages web d'Arpendo
(`cgu`, `confidentialite`, `suppression-du-compte`), avec un rappel dans l'app quand le même
principe y vaut.

**D'où viennent les principes.** Les quatorze sont tirés de pages lues, mais par un outil qui
résume leur texte : je connais leur structure, leur ordre et leurs chiffres, **pas leur aspect**.
Aucun principe ci-dessous ne s'appuie donc sur « c'est beau ». Les effets visuels annoncés pour
Arpendo sont mes déductions, à vérifier sur esquisse.

## Le point de départ, regardé sur les captures

- Les trois pages se lisent bien et n'ont pas de faute de lecture. Elles sont **plates** : tout a
  presque la même force.
- Le nom « Arpendo » fait 20 px, comme les titres de section ; le titre de la page, 24. Rien ne
  domine. (`cgu-mobile-clair.png`, `cgu-bureau-clair.png`)
- La politique de confidentialité mesure 7 438 px sur mobile, environ neuf écrans, sans aucun moyen
  de sauter à une partie.
- Après une suppression réussie, le titre reste « Supprimer ton compte Arpendo ». La nouvelle, « a
  été supprimé », arrive tout en bas, en texte ordinaire. (`suppression-du-compte-supprime-clair.png`)
- Un échec s'affiche dans le même texte ordinaire. (`suppression-du-compte-connexion-expiree-sombre.png`)
- **À garder tel quel** : les tableaux qui s'empilent sur mobile avec le nom de colonne répété, la
  fiche « Qui reçoit tes données », les phrases courtes, et le blanc entre deux sections.

## A. Donner un ordre de lecture

### 1. GOV.UK, échelle des tailles de texte
https://design-system.service.gov.uk/styles/type-scale/ (page lue)

**Principe : le titre de page se détache des titres de section, et l'écart se resserre sur petit
écran.** Sur ordinateur, 48 px pour le plus grand titre, 24 pour un titre de section moyen, 19 pour
le texte. Sur mobile, 32, 21 et 19. Le titre vaut donc 1,7 fois le texte sur mobile et 2,5 fois sur
ordinateur, et 1,5 à 2 fois un titre de section.

**Pour Arpendo, les trois pages.** Aujourd'hui, le titre vaut 1,5 fois le texte et seulement 1,2
fois un titre de section, sur mobile comme sur ordinateur. Viser 32 px (la taille existe déjà dans
la spécification, `type-display`) contre 20 pour les sections : le rapport monte à 1,6.
« Supprimer ton compte Arpendo » passera alors sur deux lignes sur mobile, ce qui convient à une
page grave. *Attention : la spécification UX, §1.2, réserve `type-display` au score. L'employer ici
demande d'amender ce paragraphe.*

### 2. Matthew Butterick, « Practical Typography », page sur les titres
https://practicaltypography.com/headings.html (page lue)

**Principe : dans le corps d'un texte, c'est l'espace qui fait le titre, plus que la taille.** Deux
niveaux de titres suffisent, trois au plus ; le gras est permis, pas les capitales ni le soulignement.

**Pour Arpendo, `cgu` et `confidentialite`.** Il complète le point 1 : on grandit le titre de la
page, **on ne grandit pas** les titres de section. Ils ont 32 px au-dessus et 12 au-dessous, soit
2,7 pour 1. Passer à 48 au-dessus (un espacement déjà dans la spécification) donne 4 pour 1 : les
parties se voient en faisant défiler vite. Coût : 16 px par section, soit environ 200 px sur une
page qui en fait 7 438.

### 3. GOV.UK, mise en page
https://design-system.service.gov.uk/styles/layout/ (page lue)

**Principe : 75 signes par ligne au plus, et le texte n'occupe que les deux tiers de la page, même
quand l'autre tiers reste vide.** Butterick accepte de 45 à 90 signes
(https://practicaltypography.com/line-length.html, page lue).

**Pour Arpendo, les trois pages sur ordinateur.** Les lignes pleines font 79 à 80 signes en moyenne,
89 au plus : acceptable, mais au bord haut. Ramener la colonne de 576 à environ 544 px rend les 75
signes. Le principe utile est surtout le second : sur 1 440 px, la colonne flotte au milieu de deux
vides de 432 px. Le tiers libre peut recevoir le sommaire (point 4). *La mesure a été faite avec la
police de remplacement du poste : à refaire avec Roboto.*

## B. Se repérer dans un texte long

### 4. GOV.UK, avis de confidentialité de son application
https://www.gov.uk/government/publications/govuk-app-privacy-notice-how-we-use-your-data (page lue)

**Principe : un bloc de tête complet avant le texte.** Dans l'ordre : le titre, une phrase qui dit ce
que la page répond, la date, puis un sommaire (la liste cliquable des parties) de dix liens, qui
reprend les titres à l'identique.

**Pour Arpendo, `confidentialite` d'abord.** Elle compte treize parties : une liste de treize
liens simples, sur la largeur de la colonne sur mobile, dans le tiers libre sur ordinateur. Chaque
ligne doit rester facile à toucher : 48 px de haut, soit environ 620 px, les trois quarts d'un écran. On peut donc la
présenter repliée sur mobile. `cgu` (dix parties, 3 162 px) peut s'en passer ;
`suppression-du-compte` n'en a pas besoin.

### 5. 37signals, politique de confidentialité
https://37signals.com/policies/privacy (page lue)

**Principe : la promesse avant le plan.** Date, puis une introduction qui contient l'engagement le
plus attendu (les données ne sont jamais vendues), puis seulement le sommaire et le détail.

**Pour Arpendo, `confidentialite`.** L'engagement équivalent existe, mais il est enterré sous le
premier tableau : « Aucune publicité, aucune mesure d'audience, aucune vente de données. » Le
remonter dans l'introduction, sans en changer un mot. C'est un déplacement, pas une réécriture.

### 6. DuckDuckGo, politique de confidentialité
https://duckduckgo.com/privacy (page lue)

**Principe : une seule phrase porte la page, et tout le reste la justifie.** La page s'ouvre par une
affirmation de quatre mots, présentée comme le résumé du document.

**Pour Arpendo, l'introduction de `cgu` et de `confidentialite`.** Composer le premier paragraphe en
« chapeau » (le paragraphe d'introduction d'un article de presse, un peu plus grand que le texte) :
20 px au lieu de 16, graisse normale. GOV.UK a la même marche : 21 px contre 19 sur mobile, 24
contre 19 sur ordinateur. La date passe au contraire en 14 px atténués, juste sous le titre :
aujourd'hui elle a la même force que l'introduction et la repousse.

### 7. Firefox, avis de confidentialité
https://www.mozilla.org/en-US/privacy/firefox/ (page lue)

**Principe : le tableau est réservé à ce qui se compare, le reste reste en texte.** La date est
collée au titre, les destinataires tiennent en deux colonnes, les bases légales en quatre, et aucune
partie du texte n'est repliée.

**Pour Arpendo, les deux tableaux de `confidentialite`.** Le choix est déjà le bon ; c'est le dosage
qui se règle. Sur ordinateur, trois colonnes dans 576 px donnent des cellules de deux à quatre
lignes. Laisser le tableau seul dépasser la colonne de texte, jusqu'à environ 720 px, en raccourcit
la plupart. Sur mobile, rien à changer.

### 8. Pinterest, conditions d'utilisation
https://policy.pinterest.com/en/terms-of-service (page lue)

**Principe : une seconde voix, toujours au même endroit et toujours sous la même forme.** Presque
chaque partie finit par un bloc étiqueté qui la redit en langage simple.

**Pour Arpendo : prendre la forme, pas le résumé.** Les textes sont déjà simples ; les résumer
allongerait la page. En revanche, quelques phrases existantes sont des consignes de sécurité et se
perdent dans le flot : la phrase en gras de « Ta position », « Ne partage le code d'une partie
qu'avec des personnes de confiance », « Regarde autour de toi, pas ton téléphone ». Leur donner un
même habit : un filet vertical vert de marque à gauche. Un
fond `surface` seul ne suffirait pas : son contraste avec le fond de page n'est que de 1,13 pour 1,
presque invisible. Une
par section au plus, trois ou quatre par page, sinon plus rien ne ressort.

### 9. Panic, politique de confidentialité (éditeur du jeu *Firewatch* et de la console Playdate)
https://panic.com/privacy/ (page lue)

**Principe : un petit éditeur peut parler avec sa voix et classer par situation vécue** (acheter,
écrire au support, un plantage), pas par catégorie de droit. La durée de conservation est donnée
avec chaque situation.

**Pour Arpendo, `confidentialite`.** La voix y est déjà, avec le tutoiement ; c'est l'habillage qui
est anonyme. Rien ne dit qu'on est chez un jeu de territoire : pas de signe, « Arpendo » en noir au
même corps qu'un titre de section. Le signe, à côté du nom, en vert de marque, suffit à signer la
page. Pour les durées, les mettre en valeur dans le second tableau (« 72 heures », « 30 jours ») :
c'est elles que l'on cherche, or c'est le nom de la donnée qui est en gras.

### 10. CNIL, informer les personnes
https://www.cnil.fr/fr/conformite-rgpd-information-des-personnes-et-transparence (page lue, sauf la fin)

**Principe : deux niveaux d'information.** D'abord l'essentiel (qui est responsable, pourquoi, quels
droits), puis le détail à un geste, sans rien retirer. La CNIL déconseille la notice d'un seul bloc.

**Pour Arpendo, le haut de `confidentialite`.** « Tes droits » arrive en dixième position sur treize, à plus de
quatre cinquièmes de la page. Pas besoin de déplacer la partie : un lien « Tes droits » visible dès
le premier écran, dans le sommaire, suffit. Règle à tenir si l'on replie quelque chose : replier le
sommaire, jamais le texte sur la position.

## C. Les pages d'action grave

### 11. Cloudscape (Amazon Web Services), suppression avec confirmation renforcée
https://cloudscape.design/patterns/resource-management/delete/delete-with-additional-confirmation/ (page lue)

**Principe : cinq étages, toujours dans cet ordre, et l'alerte juste avant le geste.** Titre qui nomme
l'action, rappel que c'est sans retour, conséquences dans un encadré d'alerte, mot à taper, bouton.

**Pour Arpendo, `suppression-du-compte`.** L'ordre est déjà le bon. Il manque les étages : les
conséquences, le lien, le champ et la consigne ont tous la même force. Regrouper la phrase « Ton
compte est effacé immédiatement » et ses quatre conséquences dans un encadré, puis laisser un grand
blanc (48 px) avant la zone d'action. On voit ainsi deux temps : lire, puis agir.

*Contrainte à connaître : Google Play demande que la page dise ce qui est effacé, et informe
clairement de ce qui est gardé (https://support.google.com/googleplay/android-developer/answer/13327111?hl=en,
page lue). Le renvoi « Ce qui reste un temps » est donc une information de premier rang : le garder
dans l'encadré, et le faire pointer sur la partie « Combien de temps nous les gardons » plutôt que
sur le haut d'une page de neuf écrans.*

### 12. Geist (Vercel), fenêtre d'action destructive
https://vercel.com/geist/destructive-action-modal (page lue)

**Principe : le rouge ne sert qu'une fois, sur la phrase sans retour.** Une bande rouge dit ce qui ne
peut pas être défait ; elle disparaît si l'action est réversible. Le bouton reprend le verbe du
titre, et l'erreur s'affiche sous le champ sans rien fermer.

**Pour Arpendo, deux écrans.**
- `suppression-du-compte` : aucune trace du rouge `danger`, alors que l'app l'emploie pour la même
  action. Le poser sur un seul élément : le filet gauche de l'encadré du point 11. Ni le titre, ni le
  champ, ni le tour du bouton Google. Le rouge existant y est lisible : 5,6 pour 1 en clair, 11 pour 1
  en sombre.
- Paramètres dans l'app (maquette `parametres-modale-au-menu-hors-partie-clair.png`) : « Supprimer
  mon compte » est rouge et vient juste sous « Se déconnecter de Google », séparé par un simple
  filet. La spécification (§ des Paramètres) demande 48 dp entre les deux ; c'est elle qui a raison.

### 13. GOV.UK, page et panneau de confirmation
https://design-system.service.gov.uk/patterns/confirmation-pages/ et
https://design-system.service.gov.uk/components/panel/ (pages lues)

**Principe : quand c'est fini, le résultat devient le titre.** Un grand panneau porte le résultat en
quelques mots, comme titre principal ; dessous, ce qui se passe ensuite et un contact. Ce panneau ne
sert à rien d'autre.

**Pour Arpendo, l'état « compte supprimé ».** C'est le plus gros gain des trois pages. « Ton compte
Arpendo a été supprimé. » prend la place du titre. La liste des conséquences, écrite au présent,
s'efface ; il reste la ligne sur ce qui est gardé un temps et l'adresse de contact. Pas de vert de
fête : on accuse réception d'un départ.

### 14. GOV.UK, message d'erreur
https://design-system.service.gov.uk/components/error-message/ (page lue)

**Principe : l'erreur est rouge, collée à ce qu'elle concerne, reliée par un trait, et dit quoi
faire.** Ce que la personne a tapé reste en place.

**Pour Arpendo, les états d'échec de `suppression-du-compte`** (connexion expirée, trop d'essais,
Google indisponible, compte introuvable, sort inconnu, préparation en échec). Les mots sont bons,
souvent rassurants (« Ton compte n'a pas été supprimé »). Il manque la forme : filet gauche `danger`,
texte en 500, juste **au-dessus** du bouton à toucher de nouveau. Aujourd'hui le message est dessous,
là où le clavier du téléphone peut le cacher. L'état « sort inconnu » n'est pas un échec certain :
lui donner la couleur d'avertissement, pas le rouge.

## Si l'on ne garde que quatre gestes

1. Compte supprimé : le résultat devient le titre (13).
2. Titre de page à 32 px, date en petit, introduction en chapeau (1, 6).
3. Suppression : un encadré, un seul filet rouge, un grand blanc avant l'action (11, 12).
4. Confidentialité : un sommaire et la promesse remontée en tête (4, 5).

## Ce que je n'emprunte pas

- **Les parties repliées partout** (recommandées par l'étude du Nielsen Norman Group,
  https://www.nngroup.com/articles/privacy-policies-terms-use-pages/, page lue) : on ne trouve plus
  rien en cherchant du regard, et cacher le texte sur la position serait mal venu.
- **Les emojis dans les titres**, vus chez Monzo (https://monzo.com/legal/privacy-notice/, page lue) :
  hors du ton sobre d'Arpendo. Son numéro de version avec la date, lui, est une bonne idée simple.
- **Le bouton de suppression désactivé** en attendant le mot : ici, le bouton Google n'apparaît
  qu'une fois le mot écrit, ce qui est plus clair.

## Limites et hypothèses

- Pages refusées à la lecture, donc écartées : The Guardian, Lichess, le système de design de l'État
  français, l'aide de Signal. Je n'ai pas cherché à contourner.
- Aucune page de suppression d'un jeu indépendant n'a été trouvée : la partie C repose sur des règles
  de conception, pas sur des pages de produits en service.
- Hypothèse : déplacer une phrase ou la mettre en valeur ne touche pas au « sens des textes
  juridiques ». L'encadré, le chapeau et le sommaire sont des propositions, à dessiner avant décision.
