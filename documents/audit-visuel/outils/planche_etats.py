"""La planche de la séance : tous les états de la direction « g », en une page que le mainteneur lit sur son téléphone.

Usage
    python outils/planche_etats.py          # écrit seance/index.html, et seance/images/, jour et nuit côte à côte

Les captures doivent être à jour (outils/capturer_etats.py). L'ordre est celui du brief de #248 : les formes nouvelles, le reste écran par
écran, les textes à 200 %, puis les 360 × 800. Un écran n'y paraît qu'une fois par taille ; un « -bas » suit son écran, et disparaît quand
il montre la même image que lui.
Les questions posées en tête se lisent dans seance/questions.json : une liste de {"titre", "question", "recommandation", "images"}, où une
image se nomme comme sur la page (« jeu-200 », ou « jeu-200-360x800 »). Sans ce fichier, le script écrit un exemple. Relancer après l'avoir
changé. Sortie non nulle si une capture ou une image nommée manque, ou au-delà de ce que la page publiée accepte.
"""

import json
import re
import sys
from concurrent.futures import ThreadPoolExecutor
from html import escape

from etats import AUDIT, DENSE, MODES, TELEPHONE, fichier, lire_les_cas, tailles
from PIL import Image

SEANCE = AUDIT / "seance"
QUALITE, FICHIERS_AU_PLUS, POIDS_AU_PLUS = 80, 250, 60 * 2**20
EXEMPLE = [{"titre": "Exemple : les nouvelles au plus grand texte", "question": "Les nouvelles passent au-dessus des boutons, et il n’en reste que deux. Cela te va ?",
            "recommandation": "Oui : à côté du bouton « Partie », leur texte ne tient plus.", "images": ["nouvelles-200", "nouvelles-200-360x800"]}]
# Le reste, écran par écran : un titre, et le début des noms qu'il réunit.
ECRANS = [("Connexion", ("connexion", "mise-a-jour", "compte-banni")), ("Demandes d’autorisation", ("amorce",)), ("Pseudo", ("pseudo",)), ("Accueil", ("accueil",)),
          ("Couleur", ("couleur",)), ("« Lève la tête »", ("prudence",)), ("Jeu", ("jeu",)), ("Nouvelles", ("nouvelle",)), ("Joueurs", ("partie", "joueurs")),
          ("Inviter", ("inviter",)), ("Activité", ("activite",)), ("Paramètres", ("parametres",)), ("Supprimer son compte", ("supprimer",)),
          ("Quitter la partie", ("quitter",)), ("Tableau des scores", ("scores",))]
STYLE = """
:root{color-scheme:light dark;--fond:#F1EDE2;--encre:#1A1D18;--filet:#C7C3B5;--accent:#123D1E}
@media(prefers-color-scheme:dark){:root{--fond:#101310;--encre:#EDEAE0;--filet:#3A403A;--accent:#C9F7BE}}
*{box-sizing:border-box}body{margin:0 auto;max-width:1400px;padding:20px 16px 64px;background:var(--fond);color:var(--encre);font:17px/1.45 system-ui,sans-serif}
h1{font-size:26px;line-height:1.2;margin:0 0 8px}h2{font-size:22px;line-height:1.25;margin:48px 0 0;padding-top:16px;border-top:1px solid var(--filet)}h3{font-size:18px;margin:28px 0 0}
p{margin:8px 0;max-width:65ch}a{color:var(--accent)}nav a{display:inline-block;padding:10px 16px 10px 0}
.images{display:grid;grid-template-columns:repeat(auto-fill,minmax(min(100%,420px),1fr));gap:28px 20px;margin-top:16px}
figure{margin:0;scroll-margin-top:16px}.cadre{overflow-x:auto;cursor:zoom-in}.grand{cursor:zoom-out}.grand img{width:200%;max-width:none}img{display:block;width:100%;height:auto}figcaption{margin-top:8px}figcaption b{display:block;overflow-wrap:anywhere}
.valider{display:block;font-weight:700}
"""


def composer_le_texte(texte):
    """Le texte, prêt pour la page : ni balise, ni guillemet ou double ponctuation seuls en bout de ligne."""
    return re.sub(r" (?=[»?:;!])|(?<=«) ", "\u00a0", escape(texte))


def nom_de_l_image(nom, taille):
    return nom if taille == TELEPHONE else f"{nom}-{taille[0]}x{taille[1]}"


def se_repete(nom, taille, ecran_suivi):
    """Le bas d'un écran qui ne défile pas à cette taille : la même image que lui."""
    return nom.endswith("-bas") and all(fichier(nom, mode, taille).read_bytes() == fichier(ecran_suivi, mode, taille).read_bytes() for mode in MODES)


def suites(ecrans):
    """Chaque écran, et les vues « -bas » qui le suivent."""
    ensemble = {nom: [] for nom in ecrans if not nom.endswith("-bas")}
    for nom in ecrans:
        if nom.endswith("-bas"):
            ensemble[max((n for n in ensemble if nom.startswith(f"{n}-")), key=len)].append(nom)
    return ensemble


def ranger(cas):
    """Les sections de la page : un titre, une taille, et des groupes nommés d'écrans."""
    ecrans = cas["ecrans"]
    suivis = suites(ecrans)
    ouverture = [nom for _, noms in cas["formes_nouvelles"] for nom in noms]
    grands = [nom for nom in suivis if nom.endswith("-200")]
    reste = [nom for nom in suivis if nom not in ouverture and nom not in grands]
    par_ecran = [(titre, [nom for nom in reste if nom.startswith(debuts)]) for titre, debuts in ECRANS]
    if oublies := set(reste) - {nom for _, noms in par_ecran for nom in noms}:
        raise SystemExit(f"planche_etats.py, ECRANS : aucun titre pour {', '.join(sorted(oublies))}")
    sections = [("Ce qui a une forme nouvelle", TELEPHONE, cas["formes_nouvelles"]), ("Le reste, écran par écran", TELEPHONE, par_ecran),
                ("Avec le texte au plus grand", TELEPHONE, [("", grands)]), ("Sur un petit téléphone", DENSE, [("", [nom for nom in suivis if DENSE in tailles(ecrans[nom])])])]
    return [(titre, taille, [(groupe, [vue for nom in noms for vue in (nom, *suivis[nom]) if not se_repete(vue, taille, nom)]) for groupe, noms in groupes])
            for titre, taille, groupes in sections]


def reunir(travail):
    """Jour et nuit d'un écran, en une image."""
    nom, taille = travail
    vues = [Image.open(fichier(nom, mode, taille)).convert("RGB") for mode in MODES]
    largeur, hauteur = vues[0].size
    ecart = largeur // 40
    ensemble = Image.new("RGB", (2 * largeur + ecart, hauteur), (119, 121, 111))
    for rang, vue in enumerate(vues):
        ensemble.paste(vue, (rang * (largeur + ecart), 0))
    image = nom_de_l_image(nom, taille)
    ensemble.save(SEANCE / "images" / f"{image}.webp", quality=QUALITE)
    return image, ensemble.size


def figure(image, ecran, dimensions):
    largeur, hauteur = dimensions
    valider = "Texte à valider : « " + ecran["texte_a_valider"] + " »" if "texte_a_valider" in ecran else ""
    return (f'<figure><div class="cadre"><img src="images/{image}.webp" width="{largeur}" height="{hauteur}" loading="lazy" alt="{composer_le_texte(image)}, de jour et de nuit"></div>'
            f'<figcaption><b>{composer_le_texte(image)}</b>{composer_le_texte(ecran["phrase"])}<span class="valider">{composer_le_texte(valider)}</span></figcaption></figure>')


def lire_les_questions():
    chemin = SEANCE / "questions.json"
    if not chemin.is_file():
        chemin.write_text(json.dumps(EXEMPLE, ensure_ascii=False, indent=1), encoding="utf-8")
    questions = json.loads(chemin.read_text(encoding="utf-8"))
    formes = {"titre": str, "question": str, "recommandation": str, "images": list}
    if not isinstance(questions, list) or not all(isinstance(q, dict) and q.keys() == formes.keys() and all(isinstance(q[cle], forme) for cle, forme in formes.items()) for q in questions):
        raise SystemExit(f"questions.json : une liste de questions, chacune avec {', '.join(formes)} — « images », une liste de noms ; le reste, du texte")
    return questions


def ecrire(sections, questions, figures):
    def grille(noms):
        return f'<div class="images">{"".join(figures[nom] for nom in noms)}</div>'

    corps = []
    if questions:
        corps.append('<h2 id="questions">Questions</h2>')
        corps += [f'<h3>{rang}. {composer_le_texte(q["titre"])}</h3><p>{composer_le_texte(q["question"])}</p><p><b>Je recommande.</b> {composer_le_texte(q["recommandation"])}</p>{grille(q["images"])}'
                  for rang, q in enumerate(questions, 1)]
    for rang, (titre, taille, groupes) in enumerate(sections):
        corps.append(f'<h2 id="s{rang}">{titre}</h2>')
        corps += [(f"<h3>{composer_le_texte(groupe)}</h3>" if groupe else "") + grille([nom_de_l_image(nom, taille) for nom in noms]) for groupe, noms in groupes if noms]
    liens = [("questions", "Questions")] * bool(questions) + [(f"s{rang}", titre) for rang, (titre, _, _) in enumerate(sections)]
    (SEANCE / "index.html").write_text(
        f'<!doctype html><html lang="fr"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>Arpendo, les écrans à juger</title><meta name="claude:search" content="Planche de maquettes d’écrans d’Arpendo, de jour et de nuit, à relire : des questions avec une recommandation, puis chaque écran avec son nom."><style>{STYLE}</style></head><body>'
        '<h1>Arpendo, les écrans à juger</h1><p>À gauche le jour, à droite la nuit. Touche une image pour la voir en grand. Pour une remarque, donne le nom écrit dessous.</p>'
        f'<nav>{"".join(f"""<a href="#{ancre}">{titre}</a>""" for ancre, titre in liens)}</nav>{"".join(corps)}<script>document.addEventListener("click",e=>e.target.closest(".cadre")?.classList.toggle("grand"))</script></body></html>', encoding="utf-8")


def verifier_les_captures(ecrans):
    attendues = [fichier(nom, mode, taille) for nom, ecran in ecrans.items() for taille in tailles(ecran) for mode in MODES]
    if manquantes := [f.name for f in attendues if not f.is_file()]:
        raise SystemExit(f"captures absentes, python outils/capturer_etats.py : {', '.join(manquantes)}")


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    cas = lire_les_cas()
    verifier_les_captures(cas["ecrans"])
    sections = ranger(cas)
    vues = [(nom, taille) for _, taille, groupes in sections for _, noms in groupes for nom in noms]
    if doublons := {vue for vue in vues if vues.count(vue) > 1}:
        raise SystemExit(f"cas.json, formes_nouvelles : montré deux fois : {doublons}")
    (SEANCE / "images").mkdir(parents=True, exist_ok=True)
    for perimee in (SEANCE / "images").iterdir():
        perimee.unlink()
    with ThreadPoolExecutor() as equipe:
        dimensions = dict(equipe.map(reunir, vues))
    questions = lire_les_questions()
    if inconnues := {image for q in questions for image in q["images"]} - dimensions.keys():
        raise SystemExit(f"questions.json : images inconnues : {', '.join(sorted(map(str, inconnues)))}")
    ecrire(sections, questions, {(image := nom_de_l_image(nom, taille)): figure(image, cas["ecrans"][nom], dimensions[image]) for nom, taille in vues})
    fichiers = [f for f in SEANCE.rglob("*") if f.is_file()]
    poids = sum(f.stat().st_size for f in fichiers)
    print(f"{len(vues)} images, {len(questions)} questions ; {len(fichiers)} fichiers, {poids / 2**20:.1f} Mio : {SEANCE / 'index.html'}")
    sys.exit(f"trop lourd : {FICHIERS_AU_PLUS} fichiers et {POIDS_AU_PLUS // 2**20} Mio au plus" if len(fichiers) >= FICHIERS_AU_PLUS or poids >= POIDS_AU_PLUS else 0)


if __name__ == "__main__":
    main()
