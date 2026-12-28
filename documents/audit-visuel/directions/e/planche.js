/* Un écran seul (#ecran=…&mode=…&police=200&etat=…) ou la planche entière. */
function seul() {
  const lu = new URLSearchParams(location.hash.slice(1)), nom = lu.get("ecran");
  if (!ECRANS[nom]) return false;
  document.body.className = "seul " + (lu.get("mode") === "sombre" ? "sombre" : "clair");
  document.body.innerHTML = `<div class="ecran ${lu.get("police") === "200" ? "p200" : ""}">${ECRANS[nom](lu.get("etat"))}</div>`;
  return true;
}

const cadre = (nom, mode, l, h, k, etatDuCadre) => `<div class="cadre-p" style="width:${l * k}px;height:${h * k}px"><div class="${mode}" style="width:${l}px;height:${h}px;transform:scale(${k});transform-origin:0 0"><div class="ecran" tabindex="0">${ECRANS[nom](etatDuCadre)}</div></div></div>`;
const paire = (titre, nom, l, h, k, e) => `<figure><figcaption>${titre}</figcaption><div class="paire">${cadre(nom, "clair", l, h, k, e)}${cadre(nom, "sombre", l, h, k, e)}</div></figure>`;

function planche() {
  document.body.className = "planche clair";
  // Trois écrans de front quand la fenêtre le permet, chacun en clair et en sombre.
  const place = document.documentElement.clientWidth - 96, col = place > 1150 ? 3 : place > 760 ? 2 : 1;
  const tient = (l, n) => Math.min(1, Math.floor(((place - (n - 1) * 48 - n * 12) / (2 * n * l)) * 1000) / 1000);
  const t = tient(360, col), m = tient(390, Math.min(col, 2)), b = tient(1440, 1), g = tient(461, Math.min(col, 2));
  document.body.innerHTML = `<header class="verte entete-p">
      <div class="barre lieu-p">${peint}<h1 class="dit">e — Balisage</h1></div>
      <div class="barre duree-p">${peint2}<p class="dit">Arpendo est une marche balisée.</p></div>
      <p class="intro">La marque de peinture à deux barres porte tout ce qui a un nom : le jeu, ton pseudo, le code de la partie, le titre d'une page. Sur la carte, elle devient le double trait de ton territoire. Autour, des panneaux de sentier : ce qui informe est planté au bord, ce qui se touche en est écarté.</p>${bord()}</header>
    <div class="plan">
      <div class="rangee">${paire("Jeu", "jeu", 360, 800, t)}${paire("Accueil", "accueil", 360, 800, t)}${paire("Connexion", "connexion", 360, 800, t)}${paire("Choix du pseudo", "pseudo", 360, 800, t)}${paire("Choix de la couleur", "couleur", 360, 800, t)}${paire("Partie, onglet Joueurs", "partie", 360, 800, t)}${paire("Partie, onglet Inviter", "inviter", 360, 800, t)}${paire("Paramètres", "parametres", 360, 800, t)}</div>
      <h2>${signe("bon")}Les pages du site</h2>
      <div class="rangee">${paire("Conditions d'utilisation, téléphone", "cgu", 390, 844, m)}${paire("Suppression du compte, téléphone", "suppression", 390, 844, m)}${paire("Conditions d'utilisation, ordinateur", "cgu-bureau", 1440, 900, b)}${paire("Suppression du compte, ordinateur", "suppression-bureau", 1440, 900, b)}</div>
      <h2>${signe("bon")}Les mêmes écrans, sur le téléphone du mainteneur (461 × 1024)</h2>
      <div class="rangee">${paire("Accueil", "accueil", 461, 1024, g)}${paire("Jeu", "jeu", 461, 1024, g)}</div>
      <h2>${signe("tourne")}Quand ça change</h2>
      <div class="rangee">
        <div class="colonne"><figure style="width:${720 * t + 12}px"><figcaption>Une tuile se prend : elle se peint en 280 ms, et ma limite se referme autour d'elle</figcaption><div class="tuile-prise"><div class="apres"></div>${PION}</div></figure>
        <figure style="width:${720 * t + 12}px"><figcaption>Mon territoire dans les dix couleurs : deux traits clairs, ou vert sombre quand la couleur est claire</figcaption><div class="dix"></div></figure>
        <figure style="width:${720 * t + 12}px"><figcaption>Une tuile en délai de reprise : des hachures sur la couleur de son joueur</figcaption><div class="en-reprise"></div></figure></div>
        ${paire("Pseudo refusé : pas de seconde barre, une croix", "pseudo", 360, 800, t, "refuse")}
        ${paire("Compte supprimé : le résultat remplace le titre", "suppression", 390, 844, t * 0.923, "supprime")}
      </div>
    </div>`;
  // Chaque cadre rejoue son geste quand il entre à l'écran, et quand on le touche.
  const joue = (c) => { c.classList.remove("joue"); void c.offsetWidth; c.classList.add("joue"); };
  const vu = new IntersectionObserver((e) => e.forEach((x) => { if (x.isIntersecting) { joue(x.target); vu.unobserve(x.target); } }), { threshold: 0.25 });
  document.querySelectorAll(".cadre-p, .tuile-prise, .entete-p").forEach((c) => { vu.observe(c); c.addEventListener("click", () => joue(c)); });
}

if (!seul()) planche();
addEventListener("hashchange", () => { if (!seul()) planche(); });
