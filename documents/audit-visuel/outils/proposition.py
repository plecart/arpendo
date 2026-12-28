"""Écrit proposition.html : la direction « g », quatrième tour, avec de quoi répondre (un seul fichier).

Usage
    python proposition.py
"""

import base64
import html
import io
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

from PIL import Image

AUDIT = Path(__file__).resolve().parents[1]
G = AUDIT / "captures" / "directions" / "g"
T = "-461x1024"
# Clé, titre, sa remarque, les images (jour, autre état, nuit), ce qui a changé.
CHANGEMENTS = [
    ("« 24 h » n'est plus dans une case", ["accueil-clair", "accueil-sombre"], "On ne croit plus qu'il faut écrire dedans."),
    ("« Suivant », puis « Jouer »", ["couleur-clair", "prudence-b-clair"], "On ne joue qu'après « Lève la tête ». « Jamais dans un lieu privé » est en place."),
    ("Le personnage ressort, et la mention Mapbox est à l'abri", ["jeu-clair", "jeu-sombre"], "Un quart plus grand, avec un contour clair bien plus large. La mention est centrée, plus grande et plus haute : les coins arrondis ne la coupent plus. La nuit, un fin bord clair redessine la fenêtre."),
    ("Les nouvelles s'effacent", ["jeu-nouvelles-clair"], "Après 8 secondes, la carte redevient libre. La liste entière aura son onglet « Activité » dans la feuille « Partie » : il reste à dessiner."),
    ("« il y a 2 h » au lieu de l'horloge", ["partie-clair", "partie-sombre"], "Trois petits mots, mais plus aucun doute."),
]
ECRANS = []
OPTIONS = []
AVIS = ""
SUITE = [("connexion", "Connexion"), ("pseudo", "Pseudo"), ("accueil", "Accueil"), ("couleur", "Couleur"), ("prudence-b", "Avertissement"),
         ("jeu", "Carte"), ("partie", "Joueurs"), ("inviter", "Code à partager"), ("parametres", "Paramètres")]


def integrer(nom, largeur):
    image = Image.open(G / nom).convert("RGB")
    image = image.resize((largeur, round(image.height * largeur / image.width)), Image.LANCZOS)
    tampon = io.BytesIO()
    image.save(tampon, "WEBP", quality=84, method=4)
    return f'<img src="data:image/webp;base64,{base64.b64encode(tampon.getvalue()).decode()}" width="{image.width}" height="{image.height}" alt="" loading="lazy">'


def espace(texte):
    return html.escape(texte).replace("« ", "«&nbsp;").replace(" »", "&nbsp;»").replace(" :", "&nbsp;:").replace(" ?", "&nbsp;?")


def page():
    noms = [n for *_, vues, _ in ECRANS for n in vues] + [n for _, _, vues, _ in OPTIONS for n in vues]
    noms += [n for _, vues, _ in CHANGEMENTS for n in vues]
    noms = list(dict.fromkeys(noms + [f"{e}-{m}" for e, _ in SUITE for m in ("clair", "sombre")]))
    with ThreadPoolExecutor(8) as equipe:
        images = dict(zip(noms, equipe.map(lambda n: integrer(n + T + ".png", 520), noms)))

    def vues(liste, titre):
        return f'<div class="vues n{len(liste)}">' + "".join(f'<button class="loupe" aria-label="Agrandir : {html.escape(titre)}">{images[n]}</button>' for n in liste) + "</div>"

    choix = "".join(f'<div class="option">{vues(liste, nom)}<h3>{espace(nom)}{" <em>conseillé</em>" if cle == "b" else ""}</h3><p>{espace(texte)}</p>'
                    f'<button class="prendre" data-v="{html.escape(nom)}" aria-pressed="false">Je prends celui-ci</button></div>' for cle, nom, liste, texte in OPTIONS)
    avertissement = (f'<section class="question" id="prudence" data-titre="L\'avertissement"><h2>L\'avertissement</h2><p style="max-width:66ch">{espace(AVIS)}</p>{choix}'
                     '<textarea aria-label="Commentaire : l\'avertissement" placeholder="Ce que tu changerais"></textarea></section>')
    ecrans = "".join(
        f'<section id="{cle}" data-titre="{html.escape(titre)}">{vues(liste, titre)}<div class="dire"><h2>{espace(titre)}</h2><p class="mot">Ta remarque&nbsp;: {espace(mot[0].lower() + mot[1:])}</p><ul>{"".join(f"<li>{espace(p)}</li>" for p in points)}</ul>'
        f'<div class="avis"><button data-v="ça me va" aria-pressed="false">Ça me va</button><button data-v="à changer" aria-pressed="false">À changer</button></div>'
        f'<textarea aria-label="Commentaire : {html.escape(titre)}" placeholder="Ce que tu changerais"></textarea></div></section>' for cle, titre, mot, liste, points in ECRANS)
    return MODELE.replace("%AVERTISSEMENT%", avertissement).replace("%CHANGEMENTS%", "".join(f'<section>{vues(liste, titre)}<div class="dire"><h2>{espace(titre)}</h2><p style="margin:0">{espace(texte)}</p></div></section>' for titre, liste, texte in CHANGEMENTS)).replace("%ECRANS%", ecrans).replace("%SUITE%", "".join(
        f'<figure data-nom="{html.escape(nom)}"{" class=ici" if i == 0 else ""}><div class="jour">{images[e + "-clair"]}</div><div class="nuit">{images[e + "-sombre"]}</div></figure>' for i, (e, nom) in enumerate(SUITE)))


MODELE = """<!doctype html>
<html lang="fr"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>Arpendo : la proposition</title>
<style>
:root{color-scheme:light;--vert:#123d1e} *{box-sizing:border-box} body{margin:0;background:#e4e6e1;color:#1a1d18;font:18px/1.5 system-ui,sans-serif} button,textarea{font:inherit;color:inherit} button{cursor:pointer} :focus-visible{outline:3px solid #3b6df4;outline-offset:2px}
header,main{max-width:1280px;margin:0 auto;padding:0 24px} header{padding-top:36px} h1{font-size:38px;line-height:1.1;margin:0 0 10px} header p{max-width:60ch;margin:0}
section{display:grid;grid-template-columns:minmax(0,740px) minmax(280px,1fr);gap:20px 44px;align-items:center;padding:44px 0;border-bottom:1px solid #b9bdb4} section.large{grid-template-columns:1fr} .vues{display:grid;grid-template-columns:1fr 1fr;gap:16px} .n3{grid-template-columns:repeat(3,1fr);gap:12px} .option{margin-top:30px} .option .vues{max-width:960px} .option .n2{max-width:636px} .option p{max-width:62ch;margin:0} h3{font-size:22px;margin:16px 0 2px} h3 em{font-size:16px;color:var(--vert);font-weight:600;margin-left:8px} .option .prendre{margin-top:12px;min-width:260px} .mot{margin:0 0 10px;color:#5c6157} .question textarea{margin-top:28px}
.loupe{border:0;padding:0;background:none;cursor:zoom-in;display:block;width:100%} .loupe img{display:block;width:100%;height:auto} .loupe img,.ecran-seul img{border-radius:10.4%/4.7%}
h2{font-size:27px;line-height:1.2;margin:0 0 10px} .dire ul{margin:0;padding-left:20px} .dire li{margin-top:6px}
.avis{display:flex;margin:18px 0 10px;max-width:420px} .avis button,.prendre{flex:1;min-height:50px;border:1.5px solid #1a1d18;background:#fdfbf6;font-weight:600;padding:6px 12px} .avis button+button{border-left:0}
[aria-pressed=true]{background:var(--vert)!important;color:#fff} [data-v="à changer"][aria-pressed=true]{background:#7a4f00!important} textarea{display:block;width:100%;max-width:560px;min-height:76px;padding:10px 12px;border:1.5px solid #5c6157;background:#fdfbf6}
.question{display:block} .rang{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,330px),1fr));gap:20px} .choix{display:grid;grid-template-columns:1fr 1fr;gap:8px;align-content:start} .prendre{grid-column:1/-1}
table{border-collapse:collapse;width:100%} td{padding:12px 20px 12px 0;border-bottom:1px solid #b9bdb4;vertical-align:top;width:50%} s{color:#5c6157;text-decoration-thickness:1px} em{color:#5c6157;font-style:normal} small{display:block;font-size:16px;color:#5c6157}
.lecteur{display:flex;gap:32px;align-items:center;flex-wrap:wrap} .ecran-seul{display:grid;width:min(360px,100%)} .ecran-seul figure{grid-area:1/1;margin:0;opacity:0;transition:opacity .28s} .ecran-seul .ici{opacity:1} .ecran-seul img{display:block;width:100%;height:auto} .nuit,.obscur .jour{display:none} .obscur .nuit{display:block} .cote{display:grid;gap:10px;min-width:220px} .cote strong{font-size:26px;line-height:1.2} .cote button{min-height:52px;border:1.5px solid #1a1d18;background:#fdfbf6;font-weight:600} .cote #suivant{background:var(--vert);color:#fff} @media(prefers-reduced-motion:reduce){.ecran-seul figure{transition:none}}
#fin{padding:44px 0 80px} #copier{min-height:56px;padding:0 26px;border:0;background:var(--vert);color:#fff;font-weight:600;margin:6px 0 12px} #texte{max-width:none;min-height:240px}
dialog{width:100vw;height:100vh;max-width:none;max-height:none;border:0;background:rgba(16,19,16,.96);padding:20px;cursor:zoom-out} dialog img{width:100%;height:100%;object-fit:contain}
@media(max-width:860px){header,main{padding:0 14px} header{padding-top:24px} h1{font-size:30px} section{grid-template-columns:1fr;padding:32px 0} .vues{gap:10px} td{display:block;width:auto;padding:10px 0 4px;border:0} td+td{padding:0 0 12px;border-bottom:1px solid #b9bdb4}}
</style></head><body>
<header><h1>Le dessin validé</h1><p>Tous les écrans que tu as choisis, dans l'ordre du jeu.</p></header>
<main><section class="question" id="suite"><h2>Tout le parcours, dans l'ordre</h2><p style="max-width:62ch;margin:0 0 14px">« Lève la tête » arrive après la couleur, juste avant la carte.</p><div class="lecteur"><div class="ecran-seul">%SUITE%</div><div class="cote"><strong id="nom">Connexion</strong><span id="rang">1 sur 9</span><button id="suivant">Suivant</button><button id="precedent">Précédent</button><button id="nuit" aria-pressed="false">Voir de nuit</button></div></div></section>
<h1 style="margin-top:44px">Ce que je viens de corriger</h1>
%CHANGEMENTS%

</main>
<dialog><img alt=""></dialog>
<script>
const cle="arpendo-proposition-g4",$=s=>document.querySelector(s),$$=s=>[...document.querySelectorAll(s)];let r={};try{r=JSON.parse(localStorage.getItem(cle))||{}}catch{}
const de=x=>x.closest("section").id;
function peindre(){const l=[];$$("section[data-titre]").forEach(s=>{const a=r[s.id]||{};s.querySelectorAll("[data-v]").forEach(b=>b.setAttribute("aria-pressed",b.dataset.v===a.avis));const t=s.querySelector("textarea");if(t&&t.value!==(a.mot||""))t.value=a.mot||"";
 l.push("- "+s.dataset.titre+" : "+(a.avis||"pas d'avis")+(a.mot?" ; "+a.mot.trim():""))});$("#texte").value="Mes retours, quatrième tour\\n"+l.join("\\n");try{localStorage.setItem(cle,JSON.stringify(r))}catch{}}
document.addEventListener("click",e=>{const b=e.target.closest("[data-v]");if(b){const a=r[de(b)]||={};a.avis=a.avis===b.dataset.v?"":b.dataset.v;peindre()}const i=e.target.closest(".loupe");if(i){$("dialog img").src=i.querySelector("img").src;$("dialog").showModal()}});
document.addEventListener("input",e=>{if(e.target.matches("section textarea")){(r[de(e.target)]||={}).mot=e.target.value;peindre()}});
$("dialog").onclick=()=>$("dialog").close();
let rang=0;const vues=$$(".ecran-seul figure"),aller=p=>{vues[rang].classList.remove("ici");rang=(rang+p+vues.length)%vues.length;vues[rang].classList.add("ici");$("#nom").textContent=vues[rang].dataset.nom;$("#rang").textContent=(rang+1)+" sur "+vues.length};
$("#suivant").onclick=()=>aller(1);$("#precedent").onclick=()=>aller(-1);$("#nuit").onclick=e=>{const n=$(".lecteur").classList.toggle("obscur");e.target.textContent=n?"Voir de jour":"Voir de nuit";e.target.setAttribute("aria-pressed",n)};
</script></body></html>"""

if __name__ == "__main__":
    (AUDIT / "proposition.html").write_text(page(), encoding="utf-8", newline="\n")
    print(f"proposition.html : {(AUDIT / 'proposition.html').stat().st_size / 1e6:.1f} Mo")
