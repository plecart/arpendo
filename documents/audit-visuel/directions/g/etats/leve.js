/* « Lève la tête » (UX §6), son image : l'horizon. Le terrain de la Connexion, vu debout et de côté, l'hexagone du signe en soleil.
   Des aplats seulement : un maillage dans Unity. L'image va du haut de l'écran au titre et se rogne ; le fond se centre, le village tient au bas. */
const points = liste => liste.map(p => p.map(v => v.toFixed(1)).join(" ")).join("L");
const aplat = (classe, ...formes) => `<path class="${classe}" d="${formes.map(f => `M${points(f)}Z`).join("")}"/>`;
const plan = (cadrage, corps) => `<svg viewBox="0 0 460 480" preserveAspectRatio="xMid${cadrage} slice">${corps}</svg>`;
const colline = (classe, y, ampleur, longueur, phase) => {
  const crete = Array.from({ length: 81 }, (_, i) => i * 6 - 10).map(x => [x, y - ampleur * (Math.sin(x / longueur + phase) + .45 * Math.sin(x / longueur * 2.3 + phase * 1.7))]);
  return aplat(classe, [...crete, [470, 700], [-10, 700]]);
};
const soleil = (x, y, rayon) => [0, 1, 2, 3, 4, 5].map(i => [x + rayon * Math.sin(i * Math.PI / 3), y - rayon * Math.cos(i * Math.PI / 3)]);
/* Chaque maison : gauche, bas du toit, largeur, hauteur du toit. Deux sur trois ont une fenêtre, allumée la nuit. */
const VILLAGE = [[18, 404, 26, 12], [44, 396, 22, 12], [66, 402, 30, 14], [96, 392, 22, 11], [118, 400, 28, 13], [146, 408, 24, 11], [282, 412, 26, 12], [308, 402, 22, 12], [330, 394, 28, 14], [358, 402, 24, 11], [382, 396, 26, 13], [408, 406, 24, 11]];
const maison = ([x, y, l, toit]) => [[x, y + 90], [x, y], [x + l / 2, y - toit], [x + l, y], [x + l, y + 90]];
const fenetre = ([x, y, l]) => [[x + l / 2 - 3, y + 5], [x + l / 2 + 3, y + 5], [x + l / 2 + 3, y + 13], [x + l / 2 - 3, y + 13]];
const HORIZON = `<div class="horizon" aria-hidden="true">${plan("YMid", aplat("soleil", soleil(312, 186, 62)) + colline("loin", 236, 26, 74, 1.1) + colline("milieu", 292, 30, 92, 3.4) + colline("pres-de", 350, 28, 80, 5.6))
  }${plan("YMax", aplat("village", ...VILLAGE.map(maison)) + aplat("fenetres", ...VILLAGE.filter((_, i) => i % 3 !== 1).map(fenetre)) + colline("village", 424, 9, 104, 2.2))}</div>`;

const poserHorizon = ($, ecran) => { ecran.classList.add("leve-la-tete"); $(".relief").remove(); $(".gestes").insertAdjacentHTML("beforebegin", HORIZON); };
declarer("leve", "prudence-b", poserHorizon);
declarer("leve-attente", "prudence-attente", poserHorizon);
declarer("leve-echec", "prudence-echec", poserHorizon);
agrandir("leve-200", "prudence-echec", poserHorizon);
