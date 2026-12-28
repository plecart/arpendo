const SIGNE = `<svg class="signe" shape-rendering="geometricPrecision" viewBox="24.3 22.3 62 62" role="img" aria-label="Arpendo"><g fill="none" stroke="currentColor" stroke-width="3" stroke-linejoin="round"><path d="M75.21 73.21 L73.74 74.59 L72.19 75.87 L70.57 77.04 L68.88 78.10 L67.14 79.04 L65.35 79.85 L63.52 80.53 L61.67 81.07 L59.80 81.48 L57.92 81.74 L56.04 81.86 L54.16 81.84 L52.31 81.67 L50.48 81.35 L48.68 80.89 L46.92 80.30 L45.20 79.57 L43.53 78.70 L41.93 77.71 L40.38 76.60 L38.90 75.37 L37.49 74.04 L36.16 72.61 L34.91 71.09 L33.74 69.49 L32.65 67.81 L31.65 66.08 L30.74 64.28 L29.92 62.45 L29.19 60.58 L28.55 58.68 L28.02 56.77 L27.57 54.85 L27.23 52.94 L26.98 51.04 L26.84 49.16 L26.79 47.31 L26.84 45.50 L26.99 43.73 L27.24 42.02 L27.59 40.36 L28.04 38.76 L28.59 37.24 L29.24 35.78 L29.98 34.41 L30.82 33.11 L31.76 31.91 L32.79 30.79 L33.91 29.76 L35.11 28.82 L36.41 27.98 L37.78 27.24 L39.24 26.59 L40.76 26.04 L42.36 25.59 L44.02 25.24 L45.73 24.99 L47.50 24.84 L49.31 24.79 L51.16 24.84 L53.04 24.98 L54.94 25.23 L56.85 25.57 L58.77 26.02 L60.68 26.55 L62.58 27.19 L64.45 27.92 L66.28 28.74 L68.08 29.65 L69.81 30.65 L71.49 31.74 L73.09 32.91 L74.61 34.16 L76.04 35.49 L77.37 36.90 L78.60 38.38 L79.71 39.93 L80.70 41.53 L81.57 43.20 L82.30 44.92 L82.89 46.68 L83.35 48.48 L83.67 50.31 L83.84 52.16 L83.86 54.04 L83.74 55.92 L83.48 57.80 L83.07 59.67 L82.53 61.52 L81.85 63.35 L81.04 65.14 L80.10 66.88 L79.04 68.57 L77.87 70.19 L76.59 71.74 Z" opacity="0.26"/><circle cx="54" cy="51" r="19" opacity="0.52"/></g><path d="M54.0 36.0 L67.0 43.5 L67.0 58.5 L54.0 66.0 L41.0 58.5 L41.0 43.5 Z" fill="currentColor"/></svg>`;

/* Les signes du sentier : deux barres (réussi, à moi), une croix (refusé), la double barre en angle (ça tourne). */
const SIGNES = {
  bon: `<path d="M.6 2.8L23.2 2.2L21.8 10.1L.8 10.8Z"/><path d="M.8 13.7L20.4 13.1L21.8 21.1L.5 21.8Z"/>`,
  croix: `<path d="M4.6 1.8L22.4 17.6L18.6 22L1.4 6Z"/><path d="M18.4 1.6L22.6 5.4L6 22.4L1.8 18.6Z"/>`,
  tourne: `<path d="M.8 6.7L8.4 6.4L14.8 .8L18.8 5L11.2 12.6L1 13Z"/><path d="M.9 15.3L12.4 15L19.8 7.8L23.6 12L15 21.1L1.2 21.6Z"/>`,
};
const signe = (nom, c, c2) => `<svg class="signe-m" viewBox="0 0 24 24" preserveAspectRatio="none" aria-hidden="true"${c ? ` style="--c:${c};--c2:${c2 || c}"` : ""}>${SIGNES[nom]}</svg>`;
const ph = (code) => `<span class="ph" aria-hidden="true">${String.fromCodePoint(code)}</span>`;
const n = (t) => `<span class="n">${t}</span>`;
const peint = `<span class="peint"></span>`, peint2 = `<span class="peint deux"></span>`, peintMince = `<span class="peint mince"></span>`;

/* Une couleur de joueur trop proche du papier (sous 3 pour 1) reçoit un trait autour : vert sombre le jour, crème la nuit.
   Le jour, ce sont les quatre couleurs qui ont déjà des traits sombres sur la carte. */
const COULEURS = ["#E9878A", "#BD3216", "#A6841D", "#97C425", "#007559", "#56C4CA", "#3B6DF4", "#BE85F9", "#773B95", "#EB31A5"];
const TOUR = { 1: "jour", 4: "jour", 6: "jour", 8: "jour", 2: "nuit", 5: "nuit", 9: "nuit" };
const touche = (id, trace = (id * 2) % 3) => `<svg class="${TOUR[id] || ""}" viewBox="0 0 100 100" preserveAspectRatio="none" aria-hidden="true"><path class="touche" style="--c:${COULEURS[id - 1]}" d="${TOUCHES[trace]}"/></svg>`;

const etat = (genre = "") => `<div class="etat ${genre}"><span>11:42</span><span style="display:flex;gap:7px"><svg viewBox="0 0 17 12"><path d="M0 8h3v4H0zM4.6 5.6h3V12h-3zM9.2 3h3v9h-3zM13.8 0h3v12h-3z"/></svg><svg viewBox="0 0 25 12"><path d="M2 0h18a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2H2a2 2 0 0 1-2-2V2a2 2 0 0 1 2-2zm0 1.6a.4.4 0 0 0-.4.4v8c0 .2.2.4.4.4h18a.4.4 0 0 0 .4-.4V2a.4.4 0 0 0-.4-.4zM3 3h11.5v6H3zM23 4h1.6v4H23z"/></svg></span></div>`;
const gestes = (genre = "") => `<div class="gestes ${genre}"></div>`;
const action = (texte, icone = "", genre = "") => `<button class="panneau action ${genre}">${icone}<span>${texte}</span></button>`;
const actions = (...boutons) => `<div class="actions">${boutons.join("")}</div>`;
const bord = (c) => `<span class="bord"${c ? ` style="--c:${c}"` : ""}></span>`;

const tete = (contenu = "", genre = "") => `<header class="tete verte">${etat()}${contenu}
  <div class="cadre"><div class="lockup ${genre}">${SIGNE}<div class="barre lieu">${peint}<div class="dit nom">Arpendo</div></div><div class="barre duree">${peint2}<div class="dit accroche">prends du terrain</div></div></div></div></header>`;

const HEXA = `<svg class="hexa" viewBox="0 0 22 25" aria-hidden="true"><path d="M11 .6 21.4 6.6V18.4L11 24.4.6 18.4V6.6z" fill="var(--j7)"/><path d="M11 4.4 18.1 8.5v8L11 20.6 3.9 16.5v-8z" fill="none" stroke="#FDFBF6" stroke-width="1.6"/></svg>`;
/* Le pion : un petit poteau balisé. Coque claire, double contour, la marque à deux barres dans la couleur du joueur. */
const PION = `<svg class="pion" viewBox="0 0 38 68" role="img" aria-label="Toi"><ellipse cx="19" cy="60" rx="13" ry="5" fill="#1A1D18" opacity=".34"/><rect x="4.5" y="1.5" width="29" height="56" rx="14.5" fill="#1A1D18"/><rect x="7" y="4" width="24" height="51" rx="12" fill="#FDFBF6"/><path d="M7 20.5q12 4 24 0v8.6q-12 4-24 0zM7 34.2q12 4 24 0v8.6q-12 4-24 0z" fill="var(--j7)"/><path d="M27.4 7.4A12 12 0 0 1 31 16v27a12 12 0 0 1-3.6 8.6z" fill="#1A1D18" opacity=".16"/></svg>`;

const ECRANS = {
  connexion: () => `<div class="pile verte">${tete("", "plein")}
    <button class="google"><img src="{{data:client/Assets/Arpendo/Client/Interface/Images/logo-google.png}}" alt="">Se connecter avec Google</button>
    <nav class="liens"><a>Politique de confidentialité</a><a>CGU</a></nav>${gestes()}</div>`,

  accueil: () => `<div class="pile">
    ${tete(`<button class="reglage" aria-label="Paramètres">${ph(0xe270)}</button>`)}
    <section class="bande papier">
      <h2 class="grand">Rejoindre une partie</h2>
      <div class="code"><div class="panneau champ"><div class="cases">${"<i></i>".repeat(6)}</div></div><button class="panneau rejoindre">Rejoindre</button></div>
      <p class="petit doux aide">Saisis le code à ${n(6)} caractères.</p></section>
    <section class="bande terre">
      <h2 class="grand"><span class="doux" style="font-weight:400">ou</span> Créer une partie</h2>
      <div class="ligne"><span style="padding-top:10px">Durée de la partie</span><div class="panneau gauche plante duree-choisie">${n("24 h")}</div></div>
      <div class="piste"><span class="fond"></span>${[0, 1, 2, 3, 5, 6, 7].map((i) => `<span class="cran" style="left:${(i * 100) / 7}%"></span>`).join("")}
        <span class="fait" style="width:calc(${(4 * 100) / 7}% + 26px)"></span>
        <svg class="curseur" style="left:${(4 * 100) / 7}%" viewBox="0 0 26 38"><path d="M1 1.5 25 1 25 29.5 13 36.6 1 29.8z"/></svg></div>
      <div class="bouts petit doux">${n("30 min")}${n("1 mois")}</div>
      <p class="encart">La partie démarre tout de suite et se termine le <b>28&nbsp;décembre à ${n("11 h 42")}</b>. Tu peux voler une tuile au même joueur toutes les <b>${n("5 min")}</b>.</p></section>
    <div class="bas-terre">${actions(action("Créer une partie"))}${gestes()}</div></div>`,

  pseudo: (e) => `<div class="pile verte claire" style="overflow:hidden">${etat()}
    <div class="grand-signe">${SIGNE}</div>
    <div class="dire"><h1 class="tres-grand">Choisis ton pseudo</h1><p style="color:var(--sur-vert-2);margin-top:8px">Il sera visible par les autres joueurs.</p></div>
    <div class="barre champ-pseudo">${peint}<div class="dit">Théo</div></div>
    ${e === "refuse" ? `<div class="refus">${signe("croix", "var(--refus)")}<span>Théo est déjà pris.</span></div>` : `<div class="barre verdict">${peint2}<div class="dit">Théo est disponible.</div></div>`}
    <p class="compteur petit">${n("4 / 16")}</p>
    ${actions(action("Continuer", "", e === "refuse" ? "eteinte" : ""))}${gestes()}</div>`,

  couleur: () => {
    const dit = { 7: "choisie", 2: "prise", 3: "prise" };
    return `<div class="dessous">${ouvrir("accueil")}<div class="voile"></div></div>
    <div class="pile sur-feuille"><section class="feuille"><div class="titre-feuille sur-accueil"><h1 class="grand">Choisis ta couleur</h1></div>
      <div class="apercu"></div>
      <div class="nuancier">${COULEURS.map((c, i) => `<button class="nuance ${dit[i + 1] || ""}">${touche(i + 1)}${dit[i + 1] === "choisie" ? signe("bon", "#FDFBF6") : dit[i + 1] ? signe("croix", "var(--encre)") : ""}</button>`).join("")}</div>
      ${actions(action("Entrer dans la partie"))}${gestes()}</section></div>`;
  },

  jeu: () => `<div class="jeu"></div>${PION}
    <div class="pile">${etat("peinte")}
      <div class="haut-jeu"><div class="scores"><div class="panneau plante score">${HEXA}<span>${n(`<b>124</b> hex<span class="sep"> ·</span>`)} ${n("<b>12 400</b> pts")}</span></div>
        <div class="gain"><svg class="fleche" viewBox="0 0 14 16" role="img" aria-label="en hausse"><path d="M7 .6 13.6 8.4 9.4 8.2 9.6 15.4 4.6 15.4 4.8 8.2 .4 8.4Z"/></svg>+100</div></div>
        <div class="etiquette reste"><span><b>2</b> j <b>04</b> h</span></div></div>
      <div class="bas-jeu"><button class="etiquette nouvelle"><span class="pastille" style="--c:var(--j10)"></span>Chloé rejoint la partie.</button>
        <div class="commandes"><button class="etiquette recentrer" aria-label="Recentrer">${ph(0xe1d8)}</button><button class="panneau partie">${ph(0xe68e)}Partie</button></div></div>
      <div class="mentions"><img src="{{data:ressources/logo-mapbox.png}}" alt="mapbox"><span>© Mapbox</span><span>© OpenStreetMap</span><span>Improve this map</span></div>${gestes("peinte")}</div>`,

  partie: () => {
    const joueurs = [["Alice", 312, "31 200", "il y a 2 h", 5], ["Bob", 268, "26 800", "il y a 40 min", 3], ["Théo (toi)", 124, "12 400", "il y a 6 min", 7], ["Chloé", 96, "9 600", "il y a 3 h", 10], ["Nour", 41, "4 100", "hier", 6]];
    return `${sousLaFeuille()}<div class="pile sur-feuille"><section class="feuille">${onglets(0)}
      <div class="contexte petit doux"><span>${n(5)} joueurs · fin dans ${n("2 j 04 h")}</span><span>hex · pts</span></div>
      ${joueurs.map(([nom, hex, pts, quand, c]) => {
        const moi = nom.includes("toi"), barre = `<i>${touche(c, 1)}</i>`;
        return `<button class="joueur ${moi ? "moi" : ""}"><span class="marque" style="width:calc(var(--long) * ${(hex / 312).toFixed(3)} + 5px)">${barre}${moi ? barre : ""}</span><span class="ligne"><span class="qui ${moi ? "fort" : ""}">${nom}</span><span class="combien">${n(hex)} · ${n(pts)}</span></span><span class="petit doux">dernière capture ${quand.replace(/\d+ \w+/, n)}</span></button>`;
      }).join("")}
      <p class="pied petit doux">Le classement se met à jour à chaque capture. Personne ne voit la position de personne.</p>${gestes()}</section></div>`;
  },

  inviter: () => `${sousLaFeuille()}<div class="pile sur-feuille"><section class="feuille">${onglets(1)}
      <div class="invite"><p class="dire">Donne ce code à tes amis pour qu'ils rejoignent la partie.</p>
        <div class="barre cle">${peint}<div class="dit">K7MQ4P</div></div>
        <div class="barre valide">${peint2}<div class="dit">Le code reste valide pendant toute la partie.</div></div></div>
      ${actions(action("Copier le code", ph(0xe1ca)), action("Partager", ph(0xe408), "seconde"))}${gestes()}</section></div>`,

  parametres: () => `${sousLaFeuille()}<div class="pile sur-feuille"><section class="feuille">
      <div class="titre-feuille"><h1 class="grand">Paramètres</h1></div>
      <div class="barre moi-meme">${peint}<div class="dit">Théo</div></div><div class="barre moi-meme-2">${peintMince}</div>
      <p class="dire" style="padding-top:12px">compte Google · theo@gmail.com</p><p class="dire petit doux" style="padding-bottom:16px">Ton pseudo est définitif.</p>
      <div class="bande terre serree"><button class="rang"><span><b>Permissions</b><br><span class="petit doux">Tout est autorisé.</span></span>${signe("bon")}</button></div>
      <div class="bande papier serree"><div class="rang" style="min-height:36px"><b>Cette partie</b></div><button class="rang danger">Quitter la partie${signe("croix", "var(--danger)")}</button></div>
      <div class="bande terre serree"><div class="rang" style="min-height:40px"><b>Informations</b><span class="petit doux">Version 1.0.0</span></div>
        ${["Politique de confidentialité", "Conditions d'utilisation", "Supprimer mon compte depuis le web"].map((t) => `<a class="rang">${t}${ph(0xe5de)}</a>`).join("")}${gestes()}</div></section></div>`,
};

const sousLaFeuille = () => `<div class="dessous"><div class="ecran" style="container-type:size">${ECRANS.jeu()}</div><div class="voile"></div></div>`;
const ouvrir = (nom) => `<div class="ecran">${ECRANS[nom]()}</div>`;
const onglets = (la) => `<div class="onglets">${["Joueurs", "Inviter"].map((t, i) => `<button class="onglet ${i === la ? "la" : ""}">${t}</button>`).join("")}<button class="roue" aria-label="Paramètres">${ph(0xe270)}</button></div>`;
