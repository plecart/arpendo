export const meta = {
  name: 'audit-arpendo-directions',
  description: 'Phases 5 et 6 : six directions redessinées en HTML, jury de trois agents, une correction par direction',
  phases: [
    { title: 'Directions', detail: 'six partis pris, douze écrans chacun, clair et sombre' },
    { title: 'Jury', detail: 'élégance, usage dehors, faisabilité Unity' },
    { title: 'Correction', detail: 'une seule, par le même modèle que l\'auteur' },
  ],
}

const PARTIS_LIBRES = [{"id": "c", "nom": "Plateau", "idee": "Arpendo est un jeu de société posé sur la ville : tout ce qui est à l'écran est une pièce (tuile, pion, bord du plateau). Remplir : un pavage d'hexagones bord à bord couvre le haut des écrans sans carte, coupé par les bords ; tuiles crème à joint fin, un groupe de 7 à 12 tuiles en vert sombre fait la masse, l'hexagone du signe est l'une des tuiles ; sur un écran plus grand, plus de tuiles, jamais plus de vide. Couleur : dix tuiles en nid d'abeille à la place des disques, et le groupe du haut prend la couleur touchée. Formes : plus aucun coin rond ; coin coupé à 120°, bouton en tuile allongée pointue aux deux bouts, bouton éteint en contour seul, trait foncé de 2 dp sur ce qui se touche. Carte et interface : la carte est dans un cadre ; une bande opaque en haut (ma tuile, score, temps) et une en bas (dernière nouvelle, Recentrer, attribution Mapbox enfin assise) ; le bouton Partie est une tuile à moitié sortie du bord bas, sous le pouce. Sur la carte : joint des tuiles libres sur deux couronnes autour du joueur ; dans un territoire la rue prend la couleur du joueur éclaircie ; limite entre joueurs de 2 à 3 dp par-dessus les rues ; pion à section d'hexagone, couleur sur un socle. Typographie : Chakra Petch demi-grasse (angles coupés) pour titres, libellés et chiffres, Roboto pour les phrases ; si elle fait « science-fiction » sur planche, garder Roboto. Texture : grain de toile de plateau de jeu. Mouvement : une tuile se pose, 120 à 200 ms. Site : bande de pavage en tête, petite tuile devant chaque intertitre, résultat dans un panneau à coins coupés. Suit : coins nets, aplats, dense, bord à bord, géométrique. Bouscule : police système (duel 1), organique (duel 16), sérieux ; risque de froideur, comme « Cadastre ». Faisable : Painter2D pour pavage et coins coupés, joints de tuiles dans le shader de la couche hexagones.", "causesVisees": [1, 2, 3, 6, 7], "ouEstLeCaractere": "Le coin coupé à 120° et le pavage : même sans logo, on reconnaît l'écran à ses tuiles. Le geste signé est la tuile Partie à moitié sortie du bord du plateau.", "interdits": "Aucune courbe (ni courbes de niveau, ni couches organiques). Aucun coin rond. Aucune boîte flottante sur la carte : tout est dans les deux bords. Aucune masse plus grande qu'un groupe de tuiles. Aucun sujet géant. Aucune écriture à la main."}, {"id": "d", "nom": "Maquette", "idee": "Arpendo est ton quartier en modèle réduit, posé sur une table, que tu peins en marchant ; la carte du téléphone a déjà cet air de maquette d'architecte en carton, il lui manque sa matière. Remplir : des couches de carton empilées, comme le terrain d'une maquette ; chaque couche est un aplat, du crème au vert sombre, cinq tons au plus (mélanges des deux), au bord découpé à la main et souligné d'une « tranche » (trait de 2 dp plus foncé d'un seul côté, qui dit l'épaisseur sans ombre) ; grain de papier partout ; chaque couche est une courbe du signe agrandie, jamais une tache libre. Connexion : les couches montent d'un coin sur plus de la moitié de l'écran, le signe au sommet. Accueil : bande de couches en haut, chaque groupe du formulaire sur sa propre couche. Couleur : l'aperçu est une mini-maquette de sept tuiles en volume dont les toits prennent la couleur. Formes : petits contrôles à angles nets, grandes couches découpées ; le haut d'une feuille est une découpe, pas deux coins de 28 dp. Carte et interface : le même objet ; une feuille est une couche de carton de plus qui glisse sur la maquette, score et temps sont des étiquettes de papier au bord. Sur la carte : eau en couche plus basse, parcs en couche vert-gris, rues en papier un peu plus clair que le sol (plus de blanc pur) ; territoire = peinture, toits à la couleur exacte, sol un cran plus pâle, bande plus foncée de 4 à 6 dp à l'intérieur de la limite ; le pion garde sa forme de « tic-tac », couleur sur un socle. Typographie : Lato, plus ronde et plus chaude que Roboto, en trois graisses. Mouvement : les couches glissent l'une après l'autre, le signe ne saute plus. Site : bande de couches en tête, logo clair sur vert, résultat dans une étiquette. Suit : texture, organique, aplats, bord à bord, à plat, nature, apaisé. Bouscule : « dense », le refus du relief et des dégradés (cinq tons francs d'au moins 24 dp de large, jamais un fondu). Faisable : Painter2D pour les couches, grain en image répétée, tranche en trait.", "causesVisees": [1, 2, 3, 5, 6], "ouEstLeCaractere": "La tranche de carton : ce trait plus foncé d'un seul côté de chaque couche, et les anneaux du signe devenus un terrain en couches empilées.", "interdits": "Aucun pavage d'hexagones hors des tuiles du jeu. Aucune courbe au trait seul : toujours une couche pleine. Aucune couleur de joueur en grande surface hors carte et aperçu. Aucune ombre floue, aucun fondu. Pas plus de cinq tons. Aucune tache décorative qui ne vienne pas du signe. Aucune bande droite pleine largeur."}, {"id": "e", "nom": "Balisage", "idee": "Arpendo est une marche balisée ; pour le mainteneur, arpenter, c'est marcher en montagne. Ses signes sont ceux du sentier : la marque de peinture à deux barres, la croix, le panneau de poteau (un lieu, une durée). Remplir : l'écran est une pile de bandes peintes de bord à bord, sans marge de côté (le texte garde 16 dp) ; une bande de marque en vert sombre en haut, qui prend toute la hauteur en plus ; des bandes crème pour le formulaire ; l'action est une bande pleine largeur collée au bas, sans coin rond ; bords peints au pinceau, irréguliers de 2 dp au plus. Signes : réussi = deux barres, refusé = croix, changement = double barre en angle ; ils s'ajoutent aux trois signes des bandeaux, ils ne les remplacent pas. Carte et interface : carte pleine ; des panneaux fixés aux bords de l'écran, pointe à 120° vers l'intérieur : score en haut à gauche, « 2 j 04 h » en haut à droite comme une durée de marche, dernière nouvelle en bas à gauche, Recentrer (petit) et Partie (grand) au bord droit ; attribution Mapbox en bande fine tout en bas. Sur la carte : ne montrer que ce qui sert à un marcheur (un boulevard = une bande, voies de service retirées, parcs en hachures vert-gris) ; mon territoire porte un double liseré à l'intérieur de sa limite, ceux des autres un seul ; tuile adverse en délai de reprise hachurée dans sa couleur ; tuiles libres voisines devinées par de petites marques à leurs coins. Typographie : Roboto gardée (duel 1), en deux graisses seulement, et tous les nombres en Roboto Mono, comme les temps d'un panneau. Mouvement : une bande se peint de gauche à droite en 200 à 300 ms. Site : bande verte en tête, marque à deux barres devant chaque intertitre, filet vert sur les phrases de sécurité, résultat en bande pleine largeur à la place du titre. Suit : bord à bord, aplats, coins nets, texture, organique, police système, chiffres discrets, « une trace, un chemin ». Bouscule : contraste doux et « discret 1 ». Faisable : images en neuf tranches pour les bords peints, Painter2D pour les pointes, hachures et liserés dans le shader.", "causesVisees": [1, 2, 3, 4, 5], "ouEstLeCaractere": "La marque à deux barres peinte au pinceau, qui sert de signe de réussite, de puce et de liseré de « mon » territoire, et les panneaux à pointe plantés aux bords de la carte.", "interdits": "Aucun hexagone comme boîte ou motif (seulement le signe et les tuiles du jeu). Aucune courbe de niveau ni couche. Aucun bloc centré qui flotte, aucune marge de côté pour une bande. Aucun coin coupé ni rond. Aucune police nouvelle. Aucun objet au milieu de la carte."}, {"id": "f", "nom": "Tirage", "idee": "Arpendo est une image imprimée qu'on montre : une sérigraphie en trois encres (crème, noir, vert sombre) plus l'encre du joueur ; chaque écran doit tenir comme une affiche (références du mainteneur : Shine, la pochette de Cult of the Lamb). Remplir : un seul sujet par écran, hors d'échelle et coupé par les bords. Connexion : le signe agrandi trois fois, ses anneaux sortent du cadre, nom et accroche petits dans un coin comme la légende d'une estampe. Accueil : l'hexagone seul, coupé par le coin haut. Couleur : les trois hexagones de l'aperçu sur toute la largeur, dans l'encre choisie. Inviter : le code est le sujet. Texture : la trame (points ou hachures qui font une demi-teinte) remplace toute transparence et tout dégradé et sert à dire un état ; léger décalage d'un demi-dp à un dp entre deux encres sur les grands sujets. Carte et interface : la carte est l'image, l'interface est imprimée dessus, aucune boîte sur la carte ; score, temps et dernière nouvelle composés à même la carte en encre noire avec une réserve crème (contour clair de 2 dp autour des lettres) ; deux tampons en hexagone, Recentrer en contour, Partie plein. Sur la carte : le territoire est une encre posée par-dessus, la rue y devient une teinte plus claire de la même couleur ; trait d'encre épais entre deux joueurs ; un point au centre de chaque tuile libre voisine ; eau en lignes horizontales, parcs en trame vert-gris, délai de reprise en hachures. Typographie : Manrope très grasse en petit pour ce qui est posé sur la carte, moyenne pour le texte ; c'est la forme qui est grande, pas la lettre. Mouvement : les points de trame grossissent jusqu'à l'aplat en 200 ms ; entre attente et accueil on s'approche du signe au lieu de sauter. Site : signe coupé par le coin haut droit, résultat en bloc d'encre noire à la place du titre, rouge sur un seul filet. Suit : aplats, trame (duel 11), bord à bord, une seule couleur vive, « beau plutôt que lisible ». Bouscule : « dense », contraste doux, « discret 1 », et un code plus grand que le reste. Variante si un texte sans boîte échoue au soleil : une plaque crème sans contour. Faisable : contour de texte d'UI Toolkit pour la réserve, trames en images répétées et dans le shader.", "causesVisees": [1, 2, 3, 4, 7], "ouEstLeCaractere": "Le sujet géant coupé par le bord de l'écran, et le texte posé à même la carte avec sa réserve crème, sans aucune boîte.", "interdits": "Aucune boîte sur la carte (ni puce, ni plaque, ni bord opaque). Jamais plus d'un sujet par écran. Aucun motif répété en papier peint (ni pavage, ni courbes). Aucune teinte par transparence : la trame seulement. Aucune couche organique. Aucun cadre autour de la carte. Aucun texte en grande taille, hors le code."}]
const LIBRE_FABLE = 'd'

const RACINE = 'E:/Projets/Arpendo/documents/audit-visuel'

const COMMUN = `Tu participes à un audit visuel d'Arpendo, un jeu Android de territoire : on marche, les hexagones traversés prennent sa couleur ; une partie dure de 30 minutes à un mois, entre amis à distance. Le mainteneur trouve l'app, les maquettes et le site vides et fades, avec des bordures étranges ; il veut un résultat nettement plus élégant, avec du caractère, sans effet « généré par IA ». Dépôt : E:/Projets/Arpendo.

RÈGLES
- Le mainteneur est absent : ne pose aucune question ; prends l'hypothèse la plus réversible et note-la.
- Dans le dépôt, n'écris QUE dans le dossier qu'on t'indique, sous ${RACINE}/. Aucun commit. Ne touche ni à etat.md ni aux outils communs. Ne lis aucun .env. N'ouvre pas le navigateur intégré. Aucun téléchargement. Fichiers temporaires : C:/Users/pacom/AppData/Local/Temp/claude/s/710248386948/scratchpad/<ton-nom>/.
- Une commande tient en une minute environ ; lance ensemble ce qui est indépendant.
- L'arrêt de decisions-vs-doc, la table des skills de design et les règles visuelles du projet sont levés pour cet audit. L'audit améliore l'existant : aucun écran, bouton, onglet, texte ou chiffre nouveau.
- Écris en français simple ; explique chaque terme de design à sa première apparition.`

const CORRECTION_DE_SESSION = `UN FAIT RECTIFIÉ PAR LA SESSION, qui prime sur les critiques et sur la réfutation : l'app n'est PAS « 22 % trop petite ». Elle suit exactement l'échelle d'Android ; le téléphone du mainteneur affiche 461 × 1024 dp (son réglage de taille d'affichage), un téléphone courant 411 × 914, alors que tout a été dessiné pour 360 × 800. La vraie cause : la composition n'existe qu'à 360 × 800, et la place en plus tombe dans un seul trou.`

const IA = `CE QUI SENT L'IA, à proscrire : fond crème + police à empattements + accent terre cuite par réflexe ; sombre à lueurs néon ; dégradés violets ; cartes arrondies identiques empilées ; petite étiquette en capitales espacées au-dessus de chaque titre ; bandeau de couleur à gauche d'une carte ; icône dans une pastille ronde devant chaque ligne ; tout centré ; ombres molles partout ; texte décoratif inventé ; détails « techniques » factices (coordonnées, numéros de série, graduations sans fonction). Un motif d'habillage n'est permis que s'il porte du sens dans CE jeu.`

const RENDU = {
  type: 'object', required: ['id', 'nom', 'partiPris', 'ecrans', 'transgressions', 'risques', 'nonVerifie'],
  properties: {
    id: { type: 'string' }, nom: { type: 'string' }, partiPris: { type: 'string', description: '3 phrases en français simple' },
    ecrans: { type: 'array', items: { type: 'object', required: ['ecran', 'changement'], properties: { ecran: { type: 'string' }, changement: { type: 'string' } } } },
    transgressions: { type: 'array', items: { type: 'object', required: ['regle', 'ou', 'gain', 'perte'], properties: { regle: { type: 'string' }, ou: { type: 'string', description: 'document et §' }, gain: { type: 'string' }, perte: { type: 'string' }, variante: { type: 'string', description: 'si la lisibilité ou l\'accessibilité y perd' } } } },
    risques: { type: 'array', items: { type: 'string' } }, nonVerifie: { type: 'array', items: { type: 'string' } },
  },
}

const lettres = [
  { id: 'a', model: 'opus', nom: 'Relevé, mûri', idee: `L'ÉVOLUTION PRUDENTE. Garde le principe de « Relevé » (carte de randonnée, papier, trait, calme) et la police Roboto, et va aussi loin que ce principe le permet : corrige les causes racines par la composition, l'échelle, le dosage et le détail, sans changer d'idée. Le mainteneur doit reconnaître son app, et la trouver enfin finie. Transgresse le moins de règles possible, mais transgresse celles qui causent le vide.` },
  { id: 'b', model: 'fable', nom: 'à toi de la nommer', idee: `LA VERSION AUDACIEUSE. Pousse le jeu au premier plan : la couleur du joueur et les hexagones pleins sortent de la carte et couvrent de grandes surfaces de l'interface ; l'écran se remplit bord à bord ; la typographie prend position. On doit se souvenir de cette app après un seul coup d'œil dans la rue. Audacieux ne veut pas dire criard : chaque écran garde un seul geste fort, et le mainteneur ne veut ni gros chiffres, ni bulles très arrondies, ni dégradés partout.` },
  ...PARTIS_LIBRES.map(p => ({ id: p.id, model: p.id === LIBRE_FABLE ? 'fable' : 'opus', nom: p.nom,
    idee: `UN PARTI LIBRE, né du diagnostic. Nom : « ${p.nom} ». L'idée : ${p.idee}\nLe caractère est ici : ${p.ouEstLeCaractere}\nCette direction s'interdit : ${p.interdits}\nCauses racines visées en premier : ${p.causesVisees.join(', ')}.` })),
]

const LECTURES = `${CORRECTION_DE_SESSION}

LIS D'ABORD, dans l'ordre :
1. ${RACINE}/directions/CONTRAT.md — écrans, textes, données, format du fichier, outils, polices. Il s'impose à toi.
2. ${RACINE}/refutation/causes-racines.md — ce qui ne va pas aujourd'hui, et pourquoi ; puis l'image ${RACINE}/refutation/experience/planche.png : l'Accueil actuel, une seule chose changée à la fois.
3. ${RACINE}/references/ — les principes relevés ailleurs.
4. Les captures de l'état actuel (${RACINE}/captures/index.md), avec Read : chaque écran que tu redessines.
5. documents/archive/brief-identite-visuelle.md — les goûts du mainteneur. Tu peux les bousculer, en le disant.`

const REPRISE = d => `

REPRISE : la session s'est arrêtée pendant ton travail, vers 15 h 27. Ton dossier ${RACINE}/directions/${d.id}/ et tes images dans ${RACINE}/captures/directions/${d.id}/ sont déjà très avancés : c'est TON travail, continue-le, ne recommence pas. Commence par lister et relire ces fichiers, réassembler, tout recapturer et regarder chaque image ; puis finis ce qui manque (écrans, mode sombre, 461 × 1024, police à 200 %, notes.md), corrige les défauts que tu vois, et rends le résumé.`

phase('Directions')
const auteurs = (await parallel(lettres.map(d => () => agent(`${COMMUN}

TA TÂCHE : dessiner la direction « ${d.id} », seule. Cinq autres designers en dessinent chacun une autre ; ne regarde pas leurs dossiers.
TON PARTI PRIS — ${d.idee}

${LECTURES}

COMMENT TRAVAILLER
- Avant de coder, écris pour toi : l'idée en une phrase ; le geste reconnaissable ; l'échelle de tailles ; la grille ; comment le vide est employé ; quelle surface porte la couleur sur chaque écran ; ce que devient la carte. Si cette description conviendrait à une autre app, recommence.
- Dessine d'abord « jeu » et « accueil », regarde-les, puis étends. Les douze écrans forment une famille, et les pages juridiques en font partie.
- La carte se compose par outils/carte.py : c'est l'image la plus vue du jeu, dessine-la vraiment (fond, contrastes entre surfaces, façon de poser la couleur, frontières). Les hexagones doivent se lire, et on doit avoir envie de prendre la tuile d'à côté.
- Le mode sombre se dessine, il ne s'inverse pas.
- Lisibilité : texte courant à 4,5 de contraste au moins, élément utile à 3 (rapport WCAG) ; mesure-le. Cible tactile de 48 px. Police à 200 % sans coupure.
- Reste faisable : l'app est en UI Toolkit sous Unity 6.3 (USS). Pas de flou d'arrière-plan ; une ombre, une texture, une découpe passent par une image en neuf tranches, un dessin Painter2D ou un shader ; la police est un FontAsset. Un effet infaisable se remplace.
- Mouvement : décris-le dans les notes, montre-en l'essentiel sur la planche ; avec « #ecran= », l'état final s'affiche tout de suite.
- ${IA}
- REGARDE ton travail : « python ${RACINE}/outils/capturer_directions.py ${d.id} » (options --ecrans pour quelques-uns, --police 200, --taille 461x1024 pour le téléphone réel) écrit dans ${RACINE}/captures/directions/${d.id}/. Lis chaque image, critique-la sans indulgence, corrige, recommence : au moins trois tours sur « jeu », « accueil » et « connexion », deux sur les autres. Cherche les débordements, les textes coupés, les éléments mal alignés, les écrans restés vides.
Appuis si utiles : ~/.claude/skills/impeccable/reference/ (bolder.md, layout.md, typeset.md, android.md ; n'exécute pas son lanceur), les skills interface-design et better-ui en lecture.

Écris source.html, direction.html, notes.md et tes ressources dans ${RACINE}/directions/${d.id}/. Termine par un passage complet du script de capture : 24 images sur 24. Rends ensuite le résumé par StructuredOutput.${d.id === 'a' ? '' : REPRISE(d)}`,
  { label: `Direction ${d.id}`, phase: 'Directions', model: d.model, effort: 'xhigh', schema: RENDU })
  .then(r => r && { ...r, id: d.id }))))
  .filter(Boolean)
log(`${auteurs.length}/6 directions dessinées : ${auteurs.map(a => `${a.id} « ${a.nom} »`).join(', ')}`)

const presentes = auteurs.map(a => a.id)
const JURY = {
  type: 'object', required: ['notes', 'classement', 'aMelanger', 'aCoteDeLActuel'],
  properties: {
    notes: { type: 'array', items: { type: 'object', required: ['id', 'note', 'detail', 'forces', 'defauts', 'corrections'], properties: {
      id: { type: 'string' }, note: { type: 'number', minimum: 0, maximum: 10 },
      detail: { type: 'array', items: { type: 'object', required: ['critere', 'note'], properties: { critere: { type: 'string' }, note: { type: 'number' }, pourquoi: { type: 'string' } } } },
      forces: { type: 'array', items: { type: 'string' } }, defauts: { type: 'array', items: { type: 'string' } },
      corrections: { type: 'array', maxItems: 6, items: { type: 'string' }, description: 'de la plus utile à la moins utile, chacune avec l\'écran et la zone' } } } },
    classement: { type: 'array', items: { type: 'string' } },
    aMelanger: { type: 'array', items: { type: 'string' }, description: 'éléments d\'une direction qui amélioreraient une autre' },
    aCoteDeLActuel: { type: 'string', description: 'en quoi, honnêtement, chaque direction est mieux ou moins bien que l\'état actuel' },
  },
}

const JURES = [
  { id: 'elegance', model: 'fable', texte: `TON REGARD : élégance et caractère. Critères, chacun sur 10 : composition et emploi du vide ; typographie ; couleur et dosage ; détail et finition (alignements, bords, coins, icônes) ; caractère — se souvient-on de l'écran, n'appartient-il qu'à Arpendo ; absence d'effet IA ; famille entre app et pages ; respect du tempérament voulu (calme, sobre, dehors, chaleureux) sans fadeur. ${IA} Regarde d'abord les images à taille de vignette, puis en grand. Compare chaque direction à l'état actuel, écran par écran : une direction peut être moins bonne sur un écran.` },
  { id: 'dehors', model: 'opus', texte: `TON REGARD : l'usage en marchant et au soleil. Critères, chacun sur 10 : lisibilité à bout de bras, coup d'œil d'une seconde (où suis-je, à qui est ce territoire, combien) ; lisibilité au soleil ; cibles tactiles et pouce, d'une main ; distinction des dix couleurs et daltonisme ; police à 200 % ; accessibilité ; pages lisibles sur mobile. MESURE : rapports de contraste (Pillow) de chaque texte et élément utile, tailles des cibles, simulation du plein soleil (ajoute un voile de lumière réfléchie, contraste (L1 + v)/(L2 + v) avec v = 0,3, et produis l'image), simulation du daltonisme (deutéranopie, protanopie), police à 200 % par « python ${RACINE}/outils/capturer_directions.py <id> --police 200 --ecrans accueil,jeu,partie,parametres,cgu », lecture floutée d'un téléphone en mouvement. Range tes images dans ${RACINE}/jury/dehors/.` },
  { id: 'faisabilite', model: 'opus', texte: `TON REGARD : la faisabilité en UI Toolkit sous Unity 6.3 et le coût de réalisation. Pour chaque direction et chaque effet (texture, ombre, découpe, dégradé, police, trame de carte, mouvement) : faisable en USS seul, par image en neuf tranches, par Painter2D (generateVisualContent), par filtre ou shader d'UI, par shader URP de la carte, ou pas du tout. Vérifie à la source — la doc 6000.3 d'Unity, https://docs.unity.com/en-us/engine/6000.3/ (lecture web ; context7 ne la couvre pas) — et dans le code existant : client/Assets/Arpendo/Client/Interface/, client/Assets/Arpendo/Carte/*.shader, ADR client-02, client-07 et client-08, coût de batterie du rendu continu. Critères, chacun sur 10 : faisabilité ; coût en blocs de travail (≈ 650 lignes) pour l'app, puis pour le site ; risque de performance sur un téléphone moyen ; part réutilisable de l'existant ; issues ouvertes simplifiées ou compliquées (« gh issue view », lecture seule : #191 à #194, #213 à #215, #229 à #231). Dis quels effets de la maquette HTML mentent sur ce qu'Unity rendra.` },
]

phase('Jury')
const jury = (await parallel(JURES.map(j => () => agent(`${COMMUN}

TA TÂCHE : juger les ${presentes.length} directions (${presentes.join(', ')}). ${j.texte}

${CORRECTION_DE_SESSION}

Le contrat commun : ${RACINE}/directions/CONTRAT.md. Le diagnostic : ${RACINE}/refutation/causes-racines.md. L'état actuel : ${RACINE}/captures/index.md. Capture chaque direction toi-même : « python ${RACINE}/outils/capturer_directions.py ${presentes.join(' ')} » (deux directions par commande pour rester sous la minute ; il ne refait que ce qui n'est pas à jour), images dans ${RACINE}/captures/directions/<id>/. Regarde CHAQUE image avec Read, clair et sombre, avant de noter, puis « --taille 461x1024 --ecrans connexion,accueil,jeu », le téléphone réel ; un écran manquant, un texte inventé ou coupé, une règle du contrat violée se dit. Ne lis pas l'avis des deux autres jurés. N'arrondis pas les angles : des notes toutes proches ne servent à rien.
N'écris que dans ${RACINE}/jury/. Écris ${RACINE}/jury/${j.id}.md, puis rends les notes par StructuredOutput.

Ce que les auteurs disent de leur travail (à ne pas croire sur parole) : ${JSON.stringify(auteurs)}`,
  { label: `Jury : ${j.id}`, phase: 'Jury', model: j.model, effort: 'xhigh', schema: JURY })
  .then(r => r && { jure: j.id, ...r }))))
  .filter(Boolean)
log(jury.map(j => `${j.jure} : ${j.notes.map(n => `${n.id} ${n.note}`).join(', ')}`).join(' | '))

phase('Correction')
const CORRECTION = { type: 'object', required: ['id', 'faites', 'refusees', 'reste'], properties: {
  id: { type: 'string' }, faites: { type: 'array', items: { type: 'string' } },
  refusees: { type: 'array', items: { type: 'object', required: ['quoi', 'pourquoi'], properties: { quoi: { type: 'string' }, pourquoi: { type: 'string' } } } },
  reste: { type: 'array', items: { type: 'string' }, description: 'défauts qui restent, dits franchement' } } }
const corrections = await parallel(auteurs.map(a => () => {
  const d = lettres.find(l => l.id === a.id)
  const avis = jury.map(j => ({ jure: j.jure, avis: j.notes.find(n => n.id === a.id), aMelanger: j.aMelanger }))
  return agent(`${COMMUN}

TA TÂCHE : tu es l'auteur de la direction « ${a.id} » (« ${a.nom} »). Le jury l'a notée ; tu la corriges UNE SEULE FOIS. Relis ton dossier ${RACINE}/directions/${a.id}/ (notes.md, source.html), le contrat ${RACINE}/directions/CONTRAT.md, et regarde tes images (${RACINE}/captures/directions/${a.id}/).
Ton parti pris, à tenir : ${d.idee}

L'AVIS DU JURY : ${JSON.stringify(avis)}

Corrige ce qui améliore l'écran, en commençant par les défauts de lisibilité, de texte coupé et de contrat, puis la finition, puis le caractère. Refuse une demande qui trahirait le parti pris, en disant pourquoi. N'aplatis pas la direction pour plaire à tout le monde, et n'emprunte pas l'idée d'une autre. Réassemble par outils/assembler.py, recapture tout (« python ${RACINE}/outils/capturer_directions.py ${a.id} », 24 sur 24), relis chaque image, et corrige ce que ta correction a cassé. Mets notes.md à jour : tableau des transgressions exact, et une section « Après le jury » (fait, refusé, ce qui reste). N'écris que dans ${RACINE}/directions/${a.id}/ (et les captures, par le script).

Une première tentative de cette correction a été coupée vers 19 h 12 : regarde d'abord si source.html ou notes.md en portent déjà une partie (heure du fichier après 19 h 03), et continue de là. Garde pour la fin un dossier toujours cohérent : réassemble après chaque série de corrections, pour qu'un arrêt ne laisse jamais une page cassée.`,
    { label: `Correction ${a.id}`, phase: 'Correction', model: d.model, effort: 'xhigh', schema: CORRECTION })
}))

return { auteurs, jury, corrections: corrections.filter(Boolean) }
