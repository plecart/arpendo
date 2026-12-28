"""Mesure les écrans de la direction « Maquette » dans Chrome sans fenêtre (direction.html, déjà assemblé).

Usage
    python mesurer_ecrans.py            # 64 cas ; code 1 s'il reste un souci
    python mesurer_ecrans.py jeu        # seulement les cas dont le nom contient « jeu »

Les 64 cas : 8 écrans d'app × clair et sombre × (360 × 800, 461 × 1024, 200 %), et 4 pages × clair et sombre × (100 %, 200 %).
Pour chacun, ce qui est relevé comme un souci :
    - un écran d'app plus haut que sa fenêtre à 100 % (il ne doit pas défiler) ;
    - un texte qui sort de la largeur, ou qu'un parent rogne ;
    - un mot coupé sur deux lignes ;
    - à 100 %, un texte ou une cible sous la barre d'état (24 dp) ou sous la barre de gestes (24 dp) ;
    - une cible tactile de moins de 48 dp (boutons, liens, onglets, jetons, curseur).
Ce que l'outil ne voit pas : deux éléments qui se recouvrent, un texte posé sur un fond trop proche. Cela se regarde sur
les captures. La variable d'environnement CHROME remplace le chemin de chrome.exe.
"""
import html
import json
import os
import re
import subprocess
import sys
import tempfile
from pathlib import Path

ICI = Path(__file__).resolve().parent
CHROME = os.environ.get("CHROME", r"C:\Program Files\Google\Chrome\Application\chrome.exe")
ENROBAGE = r"""<!DOCTYPE html><meta charset="utf-8"><body style="margin:0">
<iframe id="f" style="border:0;display:block"></iframe><pre id="out">en cours</pre>
<script>
const PAGE = "@PAGE@";
const APP = ["connexion","pseudo","accueil","couleur","jeu","partie","inviter","parametres"];
const WEB = [["cgu",390,844],["cgu-bureau",1440,900],["suppression",390,844],["suppression-bureau",1440,900]];
const cas = [];
for (const m of ["clair","sombre"]) {
  for (const e of APP) { cas.push([e,m,360,800,0]); cas.push([e,m,461,1024,0]); cas.push([e,m,360,800,200]); }
  for (const [e,w,h] of WEB) { cas.push([e,m,w,h,0]); cas.push([e,m,w,h,200]); }
}
const attendre = (ms) => new Promise((r) => setTimeout(r, ms));
function mesurer(doc, W, H, police, app) {
  const win = doc.defaultView, ecran = doc.querySelector("#racine > .ecran"), soucis = [];
  const r = { hauteur: ecran.offsetHeight, defile: doc.scrollingElement.scrollHeight };
  if (app && !police && ecran.offsetHeight !== H) soucis.push(`hauteur ${ecran.offsetHeight} au lieu de ${H}`);
  const marche = doc.createTreeWalker(ecran, NodeFilter.SHOW_TEXT);
  for (let n = marche.nextNode(); n; n = marche.nextNode()) {
    if (!n.data.trim()) continue;
    const p = n.parentElement; if (p.closest(".arriere, svg")) continue;
    const style = win.getComputedStyle(p); if (style.visibility === "hidden" || style.display === "none") continue;
    const plage = doc.createRange(); plage.selectNodeContents(n);
    const b = plage.getBoundingClientRect(), y = b.top + win.scrollY, nom = (p.className || p.tagName) + " « " + n.data.trim().slice(0, 28) + " »";
    if (b.left < -0.5 || b.right > W + 0.5) soucis.push(`hors largeur (${b.left.toFixed(0)}–${b.right.toFixed(0)}) : ${nom}`);
    if (app && !police && !p.closest(".etat")) {
      if (y + b.height > H - 24 + 0.5) soucis.push(`sous la barre de gestes (bas ${(y + b.height).toFixed(0)}) : ${nom}`);
      if (y < 24 - 0.5) soucis.push(`sous la barre d'état (haut ${y.toFixed(0)}) : ${nom}`);
    }
    // un mot coupé : un même mot sur deux lignes
    const re = /[^\s\u00A0]+/g; let mot;
    while ((mot = re.exec(n.data))) {
      const pm = doc.createRange(); pm.setStart(n, mot.index); pm.setEnd(n, mot.index + mot[0].length);
      const hauts = new Set([...pm.getClientRects()].map((q) => Math.round(q.top)));
      if (hauts.size > 1) soucis.push(`mot coupé « ${mot[0]} » : ${nom}`);
    }
    // texte rogné par un parent qui cache
    for (let a = p; a && a !== ecran; a = a.parentElement) {
      const s = win.getComputedStyle(a);
      if (s.overflow !== "visible" || s.clipPath !== "none") { const c = a.getBoundingClientRect(); if (b.left < c.left - 0.5 || b.right > c.right + 0.5 || b.top < c.top - 0.5 || b.bottom > c.bottom + 0.5) soucis.push(`rogné par ${a.className} : ${nom}`); }
    }
  }
  ecran.querySelectorAll("button, a.lien, .liens a, [role=tab], .pastilles svg, .curseur-duree").forEach((c) => {
    if (c.closest(".arriere")) return;
    const b = c.getBoundingClientRect(); if (!b.width) return;
    if (b.width < 47.5 || b.height < 47.5) soucis.push(`cible ${b.width.toFixed(0)} × ${b.height.toFixed(0)} : ${c.className.baseVal ?? c.className} ${c.getAttribute("aria-label") || c.textContent.trim().slice(0, 20)}`);
    if (app && !police && b.bottom + win.scrollY > H - 24 + 0.5) soucis.push(`cible sous la barre de gestes (bas ${(b.bottom + win.scrollY).toFixed(0)}) : ${c.className.baseVal ?? c.className} ${c.textContent.trim().slice(0, 20)}`);
  });
  r.soucis = soucis; return r;
}
(async () => {
  const f = document.getElementById("f"), sortie = {};
  f.width = 360; f.height = 800; f.src = PAGE + "#ecran=connexion&mode=clair";
  await new Promise((r) => (f.onload = r)); await f.contentDocument.fonts.ready; await attendre(300);
  for (const [e, m, w, h, police] of cas) {
    f.width = w; f.height = h;
    f.contentWindow.location.hash = `ecran=${e}&mode=${m}` + (police ? "&police=200" : "");
    await attendre(120); f.contentWindow.dispatchEvent(new Event("resize")); await attendre(160);
    try { sortie[`${e}-${m}-${w}x${h}${police ? "-200" : ""}`] = mesurer(f.contentDocument, w, h, police, APP.includes(e)); } catch (x) { sortie[`${e}-${m}`] = String(x); }
  }
  document.getElementById("out").textContent = "FIN" + JSON.stringify(sortie);
})();
</script>
"""

if __name__ == "__main__":
    with tempfile.TemporaryDirectory() as dossier:
        page = Path(dossier) / "mesure.html"
        page.write_text(ENROBAGE.replace("@PAGE@", (ICI / "direction.html").as_uri()), encoding="utf-8")
        fait = subprocess.run([CHROME, "--headless=new", f"--user-data-dir={dossier}/profil", "--no-first-run", "--disable-extensions",
                               "--hide-scrollbars", "--allow-file-access-from-files", "--window-size=1500,1100",
                               "--virtual-time-budget=60000", "--dump-dom", page.as_uri()],
                              capture_output=True, text=True, encoding="utf-8", timeout=110)
    trouve = re.search(r'<pre id="out">FIN(.*?)</pre>', fait.stdout, re.S)
    if not trouve:
        sys.exit("pas de résultat : " + fait.stdout[-400:] + fait.stderr[-400:])
    resultat, filtre, total = json.loads(html.unescape(trouve[1])), (sys.argv[1] if len(sys.argv) > 1 else ""), 0
    for cas, releve in resultat.items():
        if filtre not in cas:
            continue
        if isinstance(releve, str):
            print(cas, "ERREUR", releve)
            total += 1
            continue
        total += len(releve["soucis"])
        if releve["soucis"]:
            print(f"{cas} (hauteur {releve['hauteur']})")
            for souci in dict.fromkeys(releve["soucis"]):
                print("   -", souci)
    print(f"{sum(filtre in cas for cas in resultat)} cas, {total} soucis")
    sys.exit(1 if total else 0)
