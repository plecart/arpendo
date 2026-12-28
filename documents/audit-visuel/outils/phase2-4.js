export const meta = {
  name: 'audit-arpendo-critique',
  description: 'Phases 2 à 4 : dix critiques à l\'aveugle, références extérieures, réfutation et causes racines',
  phases: [
    { title: 'Critique à l\'aveugle', detail: 'dix angles, sans se lire' },
    { title: 'Références', detail: 'jeux de territoire, cartes, pages juridiques' },
    { title: 'Réfutation', detail: 'deux démolisseurs, puis la synthèse des causes racines' },
  ],
}

const RACINE = 'E:/Projets/Arpendo/documents/audit-visuel'

const COMMUN = `Tu participes à un audit visuel d'Arpendo, un jeu Android de territoire : on marche, les hexagones traversés prennent sa couleur ; une partie dure de 30 minutes à un mois, entre amis à distance. Trois surfaces : l'app (Unity, UI Toolkit), trois pages web, des maquettes. Dépôt : E:/Projets/Arpendo.

RÈGLES
- Le mainteneur est absent : ne pose aucune question ; note tes hypothèses.
- Dans le dépôt, n'écris QUE le fichier qu'on te demande, dans ${RACINE}/. Aucun commit. Ne touche pas à etat.md. Ne lis aucun .env. N'ouvre pas le navigateur intégré. Fichiers temporaires : C:/Users/pacom/AppData/Local/Temp/claude/s/710248386948/scratchpad/.
- Regarde VRAIMENT les images, avec l'outil Read, une par une. L'index est ${RACINE}/captures/index.md : source, écran, état, mode. Une même vue existe souvent au téléphone et au banc Unity : le téléphone fait foi pour le rendu réel, le banc pour les états rares.
- ARTEFACTS, à ne jamais compter comme défauts : la languette grise au bord gauche vers y = 300 à 550 (poignée du système), le texte « Development Build », la console d'erreurs (accueil-console-developpement-*), les polices de remplacement du navigateur du poste sur les maquettes, et ce que l'index signale en note.
- ÉCHELLES : le téléphone montre environ 2,35 px par dp (l'app s'y dessine sur 460 × 1020 dp, donc 22 % plus petite que prévu : c'est un fait du produit, pas un artefact) ; le banc Unity, 3 px par dp ; site mobile et maquettes, 2. Les relevés des photographes, très mesurés, sont dans captures/phase1.json, clés « observations » : lis-les APRÈS avoir formé ton avis sur les images.
- Une commande tient en une minute environ ; lance ensemble ce qui est indépendant.
- Fixe, donc hors critique : le tracé du logo et du signe, les teintes (palette de marque et dix couleurs des joueurs), les fonctions, les règles du jeu, le sens des textes juridiques, le bouton Google, la présence de l'attribution Mapbox. Leur dosage, leur taille, leur place et les surfaces qu'ils couvrent se critiquent.
- N'invente ni écran, ni page, ni fonction. Le site n'a pas de page d'accueil et n'en aura pas.
- Écris en français simple. Le mainteneur n'a pas le vocabulaire du design : chaque terme de métier s'explique en quelques mots à sa première apparition.`

const CONSTATS = {
  type: 'object', required: ['verdict', 'constats', 'forces'],
  properties: {
    verdict: { type: 'string', description: 'ton jugement d\'ensemble, 5 phrases au plus' },
    forces: { type: 'array', items: { type: 'string' }, description: 'ce qui marche et qu\'il faut garder' },
    constats: { type: 'array', minItems: 4, maxItems: 14, items: { type: 'object',
      required: ['id', 'titre', 'image', 'zone', 'mesure', 'cause', 'effet', 'gravite', 'piste'],
      properties: {
        id: { type: 'string' }, titre: { type: 'string' },
        image: { type: 'string', description: 'chemin relatif à documents/audit-visuel/ ; plusieurs séparés par une virgule' },
        zone: { type: 'string', description: 'où dans l\'image, en mots et en pixels' },
        mesure: { type: 'string', description: 'le fait vérifiable : pixels, dp, rapport de contraste, comptage ; « aucune » si c\'est un jugement' },
        cause: { type: 'string', description: 'fichier:ligne du code, ou document et §' },
        effet: { type: 'string', description: 'ce que ressent quelqu\'un qui regarde' },
        gravite: { type: 'integer', minimum: 1, maximum: 4, description: '4 = l\'écran paraît raté ; 3 = nuit nettement ; 2 = gêne ; 1 = détail' },
        piste: { type: 'string', description: 'la correction, en une phrase' } } } },
  },
}

const DOC = `Sources : l'USS et le C# de client/Assets/Arpendo/Client/ (Interface/*.uss, Interface/Jetons/*.uss, Compte/, Partie/, Demarrage/, Carte/), les shaders de client/Assets/Arpendo/Carte/, infra/site/, documents/maquettes/, documents/reference/02-specification-ux.md et 03-identite-visuelle.md (lis par § : grep des titres, puis la plage). Tu peux contester n'importe quelle règle visuelle de ces documents : une règle peut être la cause du défaut.`

const ANGLES = [
  { id: '01-premiere-impression', titre: 'Première impression',
    texte: `TON ANGLE : la première impression, sans rien savoir. INTERDICTION d'ouvrir le code, la doc, les maquettes HTML ou les skills : seulement les images et leur index. Regarde chaque écran 5 secondes, comme quelqu'un qui vient d'installer l'app ou d'ouvrir la page, et note ce que tu ressens dans l'ordre où ça vient : qu'est-ce que c'est, à qui ça s'adresse, est-ce que ça donne envie, est-ce que ça paraît fini, à quoi ça ressemble, où va l'œil, où il ne trouve rien. Puis seulement, cherche dans l'image ce qui produit chaque sensation, et mesure-le. Compare la première seconde de chaque écran aux autres. Dans « cause », écris ce que l'image montre ; pas de fichier.` },
  { id: '02-composition', titre: 'Composition et point focal',
    texte: `TON ANGLE : la composition — comment les masses se répartissent, où l'œil entre (le point focal), dans quel ordre il lit, ce que fait le vide. Pour chaque écran : fais le test de l'image floutée (réduis-la à 60 px de large, floute-la avec Pillow, regarde ce qui reste), mesure la part de surface occupée et la place du centre de masse, dis si le vide est voulu ou subi. Appui : le skill interface-design (lis .claude/skills/interface-design/SKILL.md, ses contrôles squint, signature et swap) et la fiche ~/.claude/skills/impeccable/reference/layout.md. ${DOC}` },
  { id: '03-grille', titre: 'Grille, alignements, espacements',
    texte: `TON ANGLE : la grille (les lignes invisibles sur lesquelles les éléments s'alignent), les alignements et les espacements. Mesure au pixel : marges gauche et droite de chaque bloc, axes d'alignement différents par écran, écarts verticaux et leur nombre de valeurs distinctes, écart ENTRE groupes comparé à l'écart DANS un groupe, éléments mal centrés ou décalés, éléments de même rôle placés différemment d'un écran à l'autre. Un tableau par écran. Appuis : .claude/skills/better-layout/SKILL.md, ~/.claude/skills/impeccable/reference/layout.md. ${DOC}` },
  { id: '04-bordures', titre: 'Bordures, rayons, conteneurs',
    texte: `TON ANGLE : ce qui délimite — bordures, coins arrondis, fonds, conteneurs, séparateurs, profondeur. Inventorie toutes les bordures : épaisseur en dp et en pixels réels du téléphone, couleur, contraste avec le fond de chaque côté, rôle ; tous les rayons ; tous les conteneurs. Cherche celles qui n'aident à rien, celles qui manquent, celles qui se contredisent (un bouton plein, un champ à contour, une feuille sans ombre), les coins emboîtés dont les rayons ne s'accordent pas, les fonds trop proches pour se distinguer. Appuis : .claude/skills/better-ui/SKILL.md, .claude/skills/better-interface/SKILL.md. ${DOC}` },
  { id: '05-typographie', titre: 'Typographie',
    texte: `TON ANGLE : la typographie — police, tailles, graisses (l'épaisseur des lettres), interlignes, longueur des lignes, rapport entre titres et texte, chiffres, code de partie, logotype. Relève les tailles réellement utilisées par écran et leurs rapports ; la police que le navigateur prend vraiment sur les pages (Roboto n'y est pas livrée) ; ce que la police dit du produit ; les endroits où deux niveaux se ressemblent trop. Appui : ~/.claude/skills/impeccable/reference/typeset.md. ${DOC}` },
  { id: '06-couleur', titre: 'Dosage de la couleur',
    texte: `TON ANGLE : le dosage de la couleur. Les teintes sont fixes ; leur quantité, leur place et les surfaces qu'elles couvrent ne le sont pas. Mesure avec Pillow, pour chaque écran et chaque mode, la part de surface de chaque couleur et la saturation moyenne ; les contrastes réels des textes et des éléments utiles (rapport WCAG : au moins 4,5 pour un texte courant, 3 pour un bouton ou une icône) ; l'écart de clarté entre fonds voisins. Dis où la couleur manque, où elle est au mauvais endroit, si les couleurs des joueurs — ce que le jeu a de plus vif — existent ailleurs que sur la carte, si le mode sombre est un vrai dessin ou une inversion. Appui : ~/.claude/skills/impeccable/reference/colorize.md. ${DOC}` },
  { id: '07-carte-jeu', titre: 'La carte et l\'écran Jeu',
    texte: `TON ANGLE : la carte et l'écran Jeu. Aujourd'hui, le téléphone montre la carte nue : les tuiles, le marqueur et le header ne sont pas codés (issues #213 à #215, #230, #194 : lis-les par « gh issue view »). Juge ce qui existe sur les captures du téléphone (fond, routes, bâti, eau, contraste entre surfaces, bouton Recentrer, attribution, vue de loin, tuiles manquantes), et ce que la spec demande : ${RACINE}/outils/kit/carte-spec-clair.png et carte-spec-sombre.png recomposent cette même carte avec des territoires, selon la spec §3.2 et §3.3 (outil : outils/carte.py, lis sa docstring). Mesure les contrastes entre les cinq surfaces du fond. Les hexagones se lisent-ils comme des hexagones ? Où est le jeu, qu'est-ce qui donne envie de prendre la tuile d'à côté ? Juge aussi les planches de jeu des maquettes. ${DOC} En particulier §3.2, §3.3, §3.4, §7.` },
  { id: '08-site', titre: 'Les pages du site',
    texte: `TON ANGLE : les trois pages du site (captures/site/), sur mobile et sur bureau, clair et sombre, tous les états de la page de suppression. Ce sont des pages juridiques et une page d'action irréversible : juge-les comme telles. Hiérarchie, repérage dans un texte long, largeur utile sur grand écran, lien visuel avec le jeu, confiance que la page inspire, gravité du geste de suppression, tableaux, liens, bas de page. Ne propose ni page d'accueil ni contenu nouveau. Appuis : fiches critique.md et mode-read.md de ~/.claude/skills/impeccable/reference/. ${DOC} Surtout infra/site/.` },
  { id: '09-coherence', titre: 'Cohérence entre app, site et maquettes',
    texte: `TON ANGLE : la cohérence. Pose côte à côte (monte des planches comparatives avec Pillow dans ton dossier temporaire) le même élément sur les trois surfaces et sur chaque écran : bouton principal, bouton secondaire, champ, titre, bloc de marque, feuille, icônes, marges, ton, mode sombre. Liste ce qui diverge, ce qui a été perdu entre la maquette et l'app, ce que la spec promet et que l'écran ne rend pas (cherche en particulier les ombres, élévations et icônes annoncées). Appui : la méthode du skill .claude/skills/audit-spec-ui/SKILL.md (tables avant jugement). ${DOC}` },
  { id: '10-personnalite', titre: 'Mouvement, icônes et personnalité',
    texte: `TON ANGLE : la personnalité — mouvement, icônes, texture, détails qui signent un produit. Qu'est-ce qui, dans ces écrans, n'appartient qu'à Arpendo ? Fais le test de l'échange : remplace le nom et le logo, à quelle autre app l'écran conviendrait-il ? Relève les motifs que produisent les IA par défaut (liste dans ~/.claude/skills/impeccable/reference/critique-rubric.md et critique.md) et dis lesquels sont là. Lis documents/archive/brief-identite-visuelle.md (les réponses du mainteneur sur ses goûts) et confronte-les à ce qui a été construit : quelles réponses ont été suivies, lesquelles ont été perdues ou retournées en chemin ? Mouvement : lis Interface/OuvertureAnimee.cs, Mouvement.cs, les transitions des USS, et la spec §1.6 ; mode audit du skill .claude/skills/design-motion-principles. Appui : ~/.claude/skills/impeccable/reference/bolder.md. ${DOC}` },
]

const CADRE_CRITIQUE = `Le mainteneur trouve l'app, les maquettes et le site décevants, sans savoir dire pourquoi. Tu ne sais pas ce que pensent les neuf autres critiques, et tu n'as pas à le deviner : ne lis aucun fichier de ${RACINE}/critiques/, references/, refutation/ ni directions/. Sois franc : ni complaisance, ni sévérité de façade. Un constat sans image ni zone ne vaut rien ; un goût personnel ne se déguise pas en règle ; quand c'est un jugement, dis-le.`

const REFERENCES = {
  type: 'object', required: ['references'],
  properties: { references: { type: 'array', items: { type: 'object', required: ['nom', 'lien', 'principe', 'pourArpendo', 'provenance'], properties: {
    nom: { type: 'string' }, lien: { type: 'string', description: 'adresse réellement ouverte ou rendue par la recherche' },
    principe: { type: 'string', description: 'le principe précis à reprendre, pas un compliment' },
    pourArpendo: { type: 'string', description: 'sur quel écran d\'Arpendo, et comment' },
    provenance: { type: 'string', enum: ['page lue', 'extrait de recherche', 'connaissance générale'] } } } } },
}

const VERDICTS = {
  type: 'object', required: ['verdicts', 'synthese'],
  properties: {
    verdicts: { type: 'array', items: { type: 'object', required: ['id', 'verdict', 'motif'], properties: {
      id: { type: 'string' }, verdict: { type: 'string', enum: ['confirmé', 'confirmé, corrigé', 'écarté : artefact', 'écarté : goût', 'écarté : faux', 'écarté : déjà prévu par une issue', 'non vérifiable'] },
      motif: { type: 'string' }, preuve: { type: 'string', description: 'mesure refaite, fichier:ligne, ou image' }, doublonDe: { type: 'string' } } } },
    synthese: { type: 'string' },
  },
}

const RACINES = {
  type: 'object', required: ['causes', 'hypotheseReleve', 'partisLibres', 'correctionsRapides', 'aGarder'],
  properties: {
    causes: { type: 'array', minItems: 5, maxItems: 8, items: { type: 'object', required: ['rang', 'nom', 'enClair', 'preuves', 'origine', 'constats', 'remede'], properties: {
      rang: { type: 'integer' }, nom: { type: 'string' }, enClair: { type: 'string', description: 'pour quelqu\'un sans vocabulaire de design, 3 phrases' },
      preuves: { type: 'array', items: { type: 'string' } }, origine: { type: 'string', description: 'fichiers, § et décisions d\'où elle vient' },
      constats: { type: 'array', items: { type: 'string' } }, remede: { type: 'string' } } } },
    'hypotheseReleve': { type: 'object', required: ['verdict', 'raisonnement'], properties: { verdict: { type: 'string', enum: ['confirmée', 'confirmée en partie', 'écartée'] }, raisonnement: { type: 'string' } } },
    partisLibres: { type: 'array', minItems: 4, maxItems: 4, items: { type: 'object', required: ['id', 'nom', 'idee', 'causesVisees', 'ouEstLeCaractere', 'interdits'], properties: {
      id: { type: 'string', enum: ['c', 'd', 'e', 'f'] }, nom: { type: 'string' }, idee: { type: 'string', description: 'le parti pris, assez précis pour qu\'un designer s\'y mette' },
      causesVisees: { type: 'array', items: { type: 'integer' } }, ouEstLeCaractere: { type: 'string', description: 'l\'élément reconnaissable entre mille' },
      interdits: { type: 'string', description: 'ce que cette direction s\'interdit, pour rester différente des autres' } } } },
    correctionsRapides: { type: 'array', items: { type: 'object', required: ['quoi', 'ou', 'gain'], properties: { quoi: { type: 'string' }, ou: { type: 'string' }, gain: { type: 'string' } } } },
    aGarder: { type: 'array', items: { type: 'string' } },
  },
}

// Phases 2 et 3 ensemble : les références ne dépendent pas des critiques, et les critiques ne les voient pas.
const [critiques, references] = await Promise.all([
  parallel(ANGLES.map(angle => () => agent(`${COMMUN}

${CADRE_CRITIQUE}

${angle.texte}

Préfixe tes constats « ${angle.id.slice(0, 2)}- » (ex. ${angle.id.slice(0, 2)}-1). Écris ta critique complète dans ${RACINE}/critiques/${angle.id}.md (verdict, forces, puis un titre par constat avec image, zone, mesure, cause, effet ressenti, gravité, piste, et tes tableaux de mesure), puis rends les mêmes constats par StructuredOutput.`,
    { label: angle.titre, phase: 'Critique à l\'aveugle', model: 'opus', effort: 'xhigh', schema: CONSTATS })
    .then(rendu => rendu && { angle: angle.id, ...rendu }))),
  parallel([
    { id: 'jeux-et-cartes', texte: `TA TÂCHE : les références extérieures, volet jeux de territoire et cartes. Cherche ce que font les meilleurs : jeux de territoire et de marche (INTVL, Paper.io dans la rue, Turf, Ingress, Pokémon GO, Pikmin Bloom, Zombies Run, Run An Empire, StreetComplete, Geocaching…), apps de carte et de randonnée (Komoot, AllTrails, Strava, Gaia GPS, IGN Rando, Citymapper, Mapbox et ses styles, Felt…), et une ou deux références hors écran (cartes de randonnée, cartes d'orientation, jeux de plateau). Le mainteneur cite lui-même Arrow Quest et Exominer (menus), Shine (banque), Waze (lisible), Pokémon GO (belle carte), la pochette de Cult of the Lamb : regarde ce qui les rend beaux.` },
    { id: 'pages-juridiques', texte: `TA TÂCHE : les références extérieures, volet pages juridiques et pages d'action grave. Trouve des conditions d'utilisation, politiques de confidentialité et pages de suppression de compte vraiment bien mises en page (par exemple celles de produits connus pour leur soin éditorial, d'administrations, de presse, de jeux indépendants), en mobile et en bureau. Cherche aussi deux ou trois références de mise en page de texte long (typographie, marges, repérage).` },
  ].map(volet => () => agent(`${COMMUN}

${volet.texte}

Web par WebSearch et la lecture de pages (WebFetch, ou l'agent web-fetch) seulement ; aucun téléchargement. Dix à quatorze références, chacune avec le PRINCIPE PRÉCIS à reprendre (dosage, rapport de tailles, façon de poser un contrôle sur une carte, de tracer une frontière de territoire…), son lien, et sur quel écran existant d'Arpendo il s'appliquerait. Ne recopie pas de texte protégé. Tu ne vois pas ces interfaces, tu lis des pages : dis pour chacune si le principe vient d'une page lue, d'un extrait de recherche ou de ta connaissance générale. Écris ${RACINE}/references/${volet.id}.md, puis rends la liste par StructuredOutput.`,
    { label: volet.id, phase: 'Références', model: 'opus', effort: 'high', schema: REFERENCES }))),
])

const rendues = critiques.filter(Boolean)
const constats = rendues.flatMap(c => c.constats.map(k => ({ angle: c.angle, ...k })))
log(`${rendues.length}/10 critiques, ${constats.length} constats ; ${references.filter(Boolean).flatMap(r => r.references).length} références`)

phase('Réfutation')
const LISTE = `LES ${constats.length} CONSTATS (les critiques complètes sont dans ${RACINE}/critiques/) :\n${JSON.stringify(constats)}`
const refutations = await parallel([
  () => agent(`${COMMUN}

TA TÂCHE : démolir les constats, volet FAITS. Pour CHAQUE constat, ouvre l'image citée, refais la mesure (Pillow), ouvre le fichier et la ligne cités. Par défaut, un constat que tu n'arrives pas à reproduire est écarté. Écarte les artefacts de capture (système, build de développement, police de remplacement, tuiles non chargées, échelle du banc Unity), les mesures fausses, les causes qui ne produisent pas l'effet décrit, et ce qui manque seulement parce qu'une issue ouverte le prévoit (« gh issue view »). Corrige un constat juste dont le chiffre est faux. Signale les doublons (doublonDe).
Un verdict par constat, aucun oublié. Écris ${RACINE}/refutation/1-faits.md.

${LISTE}`, { label: 'Démolition : les faits', phase: 'Réfutation', model: 'opus', effort: 'xhigh', schema: VERDICTS }),
  () => agent(`${COMMUN}

TA TÂCHE : démolir les constats, volet GOÛT ET CAUSES. Pour CHAQUE constat : est-ce un défaut que la plupart des gens ressentiraient, ou le goût du critique déguisé en règle ? La cause citée est-elle la vraie, ou un symptôme d'autre chose ? La correction proposée améliorerait-elle vraiment l'écran ? Lis documents/archive/brief-identite-visuelle.md : un constat qui contredit un goût exprimé du mainteneur doit être bien plus solide que les autres.

Puis fais une EXPÉRIENCE sur l'hypothèse du mainteneur, à tester sans la confirmer d'office : « le §1 de 03-identite-visuelle.md (aucune surface pleine, aucun bloc de couleur, des séparateurs plutôt que des cartes) cause lui-même l'effet vide et fade ». Reproduis l'Accueil en clair en HTML, au plus près de la capture, puis fais des variantes qui ne changent QU'UNE chose à la fois : une surface pleine de couleur ; des blocs posés sur des fonds distincts au lieu de séparateurs ; la typographie seule ; la répartition du vide seule ; les contrastes entre fonds seuls. Capture-les par « python ${RACINE}/outils/capture.py » (lis sa docstring ; 360 × 800, échelle 2), regarde-les côte à côte, et dis quelle variable change le plus l'impression de vide et de fadeur, avec ses limites : une expérience à un seul regard n'est pas une étude. Range les images et le HTML dans ${RACINE}/refutation/experience/.
Un verdict par constat, aucun oublié ; le résultat de l'expérience dans « synthese ». Écris ${RACINE}/refutation/2-gout-et-causes.md.

${LISTE}`, { label: 'Démolition : goût, causes et expérience', phase: 'Réfutation', model: 'opus', effort: 'xhigh', schema: VERDICTS }),
])

const racines = await agent(`${COMMUN}

TA TÂCHE : la synthèse. Dix critiques à l'aveugle ont rendu ${constats.length} constats ; deux démolisseurs les ont contestés. Relis les images toi-même avant de trancher.
1. Tranche chaque désaccord entre les deux démolisseurs. Un constat écarté par l'un sur des FAITS vérifiés est écarté. Fusionne les doublons.
2. Remonte aux 5 à 8 CAUSES RACINES, classées par ce qu'elles pèsent dans l'impression de vide, de fadeur et d'étrangeté. Une cause racine explique plusieurs constats sur plusieurs surfaces, et vient d'une décision ou d'un mécanisme précis (un §, un fichier). Une cause trouvée par plusieurs critiques qui ne se lisaient pas pèse plus : donne le compte.
3. Rends un verdict sur l'hypothèse du mainteneur (§1 de 03-identite-visuelle.md), avec l'expérience de refutation/experience/ — les critiques n'en avaient pas été prévenus. Compare aussi ce § aux réponses du questionnaire (documents/archive/brief-identite-visuelle.md, duels du §3) : a-t-il suivi ou retourné ses goûts ?
4. Écris le parti pris de QUATRE directions libres (c, d, e, f), nées de ce diagnostic et vraiment différentes ENTRE ELLES : chacune part d'une autre idée de ce qu'est Arpendo, d'une autre façon de remplir l'écran, d'un autre rapport entre carte et interface, d'une autre typographie. Deux autres directions existent déjà : (a) l'évolution prudente de « Relevé » ; (b) la version audacieuse, qui pousse la couleur du joueur à couvrir de grandes surfaces. Tiens compte des goûts du mainteneur (ni gros chiffres, ni bulles très arrondies, ni dégradés partout, ni emoji ; aplats, densité, bord à bord, texture visible, organique, icônes en trait fin), en disant quand tu les bouscules. Interdit : l'esthétique de tableau de bord, le sombre à lueurs, le crème à empattements passe-partout, tout ce qui sent l'IA. Chacune doit pouvoir se faire en UI Toolkit (Unity 6.3 : pas de flou d'arrière-plan ni de box-shadow natifs, mais Painter2D, images en neuf tranches, shaders de carte).
5. Les corrections rapides : ce qui se corrige en peu de lignes sans choisir de direction.
Écris ${RACINE}/refutation/causes-racines.md, en français simple.

LES RÉFÉRENCES : ${JSON.stringify(references.filter(Boolean).flatMap(r => r.references))}

LES DÉMOLISSEURS : ${JSON.stringify(refutations)}

LES VERDICTS D'ENSEMBLE ET LES FORCES : ${JSON.stringify(rendues.map(c => ({ angle: c.angle, verdict: c.verdict, forces: c.forces })))}

${LISTE}`, { label: 'Synthèse : causes racines', phase: 'Réfutation', model: 'fable', effort: 'xhigh', schema: RACINES })

return { nbCritiques: rendues.length, nbConstats: constats.length, critiquesPerdues: ANGLES.filter(a => !rendues.some(c => c.angle === a.id)).map(a => a.id), refutations: refutations.map(r => r && { n: r.verdicts.length, ecartes: r.verdicts.filter(v => v.verdict.startsWith('écarté')).length, synthese: r.synthese }), racines }
