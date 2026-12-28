/* Les deux pages du site : le texte est celui de infra/site, repris tel quel ; seule la mise en place change. */
const FRAGMENTS = Object.fromEntries([...document.querySelectorAll("template[data-page]")].map((t) => [t.dataset.page, t.innerHTML]));

function page(nom, etatDeLaPage) {
  const doc = document.createElement("div");
  doc.innerHTML = FRAGMENTS[nom];
  const prendre = (choix) => { const e = doc.querySelector(choix); e.remove(); return e.innerHTML; };
  prendre(".logotype");
  const titre = prendre("h1"), seconde = prendre("p");
  const barres = etatDeLaPage === "supprime" ? ["Ton compte Arpendo a été supprimé.", ""] : [titre, seconde];
  const entete = document.createElement("header");
  entete.className = `verte entete ${barres[1] ? "" : "fini"}`;
  entete.innerHTML = `<div class="logo">${SIGNE}<span>Arpendo</span></div>
    <div class="barre titre-page ${barres[1] ? "" : "resultat"}">${peint}<h1 class="dit">${barres[0]}</h1></div>${barres[1] ? `<div class="barre sous-titre ${nom === "suppression" ? "grave" : ""}">${peint2}<p class="dit">${barres[1]}</p></div>` : `<div class="barre acquise">${peint2}</div>`}${bord()}`;
  const corps = document.createElement("main");
  if (nom === "cgu") {
    const chapeau = doc.querySelector("p");
    chapeau.className = "chapeau";
    corps.append(chapeau);
    let section;
    for (const e of [...doc.children]) {
      if (e.tagName === "H2") {
        section = document.createElement("section");
        const texte = document.createElement("div");
        e.innerHTML = `${signe("bon")}<span>${e.innerHTML}</span>`;
        section.append(e, texte);
        corps.append(section);
        section = texte;
      } else section.append(e);
      if (/^\s*(Arpendo se joue dans la rue|Ne partage le code)/.test(e.textContent)) e.className = "securite";
    }
  } else {
    const c = doc.querySelector("section"), autre = document.createElement("div"), agir = document.createElement("div");
    autre.className = "consequences"; agir.className = "agir";
    c.remove();
    doc.querySelector("noscript").remove();
    if (etatDeLaPage === "supprime") doc.querySelector("ul").remove();
    autre.append(...[...doc.children].filter((e) => e.id !== "message"));
    const [mot, puis] = [c.querySelector("label").innerHTML, [...c.querySelectorAll("p")].pop().innerHTML];
    agir.innerHTML = `<label>${mot}</label><div class="panneau champ-mot"><input aria-label="supprimer" autocomplete="off"></div><p>${puis}</p>`;
    corps.append(autre, ...(etatDeLaPage === "supprime" ? [] : [agir]));
    corps.className = "deux";
  }
  return `<div class="pile page ${nom === "suppression" ? "courte" : ""}">${entete.outerHTML}${corps.outerHTML}</div>`;
}
Object.assign(ECRANS, { cgu: () => page("cgu"), "cgu-bureau": () => page("cgu"), suppression: (e) => page("suppression", e), "suppression-bureau": (e) => page("suppression", e) });
