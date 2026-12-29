"""Mesure les états de la direction « g » dans la page : ce que l'œil laisse passer sur une capture.

Usage
    python outils/mesurer_etats.py                    # tous les cas dessinés ; code 1 s'il reste un souci
    python outils/mesurer_etats.py --famille pages    # ou --issue 250, ou --ecrans accueil-200,compte-banni
    python outils/mesurer_etats.py --temoins          # sème un défaut de chaque sorte, et vérifie que chacun rougit

De jour (la nuit ne change que les couleurs), à 461 × 1024 et 411 × 914, et à 360 × 800 pour les cas denses. Une zone qui défile se mesure à ses
deux bouts : ce qu'elle cache d'un côté n'est pas un souci, ce qu'elle ne montre d'aucun côté en est un. Pour chaque écran :
    - texte tronqué, rogné, ou qui sort de son bouton — sauf le pseudo d'une nouvelle (UX §1.2) ;
    - débordement de l'écran ;
    - recouvrement de deux textes, de deux cibles, d'un texte et d'une cible, ou de l'un d'eux par un bandeau ou le clavier ;
    - texte ou cible à moins de 8 dp de l'arc d'un coin, compté à 48 dp ; texte à moins de 30 dp du bas (UX §2.3) ;
    - cible, champs compris, de moins de 48 dp de haut (UX §1.4) ;
    - message invisible, sans son icône de sévérité, ou à moins de 8 dp de son « Réessayer » ; indicateur hors de l'écran ;
    - icône qui n'est pas centrée sur la première ligne du texte de plusieurs lignes qu'elle accompagne (UX §1.9) ;
    - bouton éteint, encore sur le fond de l'action (UX §1.9) ;
    - feuille plus haute que 55 % de l'écran, mention Mapbox comprise (UX §2.5) ; mention couverte ou absente devant la carte (UX §7.0) ;
    - derrière une feuille, personnage ou carte à plus de 2 dp du milieu de ce qui reste visible, écrans validés exceptés (UX §2.5, §7.4) ;
    - boîte sous la barre d'état, le clavier ou la mention (UX §2.3) ;
    - bandeau, feuille ou boîte sous un autre calque ; boîte ou feuille à titre sans un voile entier dessous ;
    - personnage couvert, si peu que ce soit, par un bouton, un bandeau, une plaque ou une nouvelle ;
    - sur le Jeu : nouvelle qui touche un bouton, un bandeau ou la plaque ; quoi que ce soit sur la mention (UX §7.0) ; bandeau d'une
      carte masquée ailleurs qu'en son milieu (UX §12.2) ;
    - moins de 48 dp entre une action destructive et sa voisine (UX §2.6, §8).
Puis, pour la famille Connexion : relief, signe et nom au même pixel dans tous les états, aux trois tailles, à 100 et 200 %,
et, à 100 %, une place assez haute sous le nom pour que le bouton ne bouge pas non plus.
Un souci voulu s'écrit dans ACCEPTES, avec sa raison : il s'imprime à la fin, et l'exemption devenue inutile est un souci à son tour.
Ce que l'outil ne voit pas : un contraste trop faible, un texte posé sur un dessin, la trame du signe comprise, moins de 8 dp entre deux
cibles (UX §1.4).
"""

import json
import sys
from itertools import product
from pathlib import Path

from etats import DENSE, MOYEN, TELEPHONE, choisir, ecrans, lecteur, lire_les_cas, maquette, poser, tailles

MARQUE = ("connexion", "mise-a-jour", "compte-banni")
# La mesure, dans la page.
MESURE = Path(__file__).with_suffix(".js").read_text(encoding="utf-8")

# Et ce qui se compare d'un écran à l'autre.
PLACE_DE_LA_MARQUE = """[".relief > i", ".relief > svg", ".ecran > .nom"].map(s => { const r = document.querySelector(s).getBoundingClientRect(); return [r.left, r.top, r.width, r.height].map(n => Math.round(n * 100) / 100); })"""
TROP_COURT = "(z => z.scrollHeight > z.clientHeight + 1)(document.querySelector('.sous'))"

# Les soucis voulus, au mot près, et pourquoi (UX §2.4, §7.2.1).
BANDEAU_ENTIER = "à 200 %, un bandeau se lit en entier, même sur le personnage"
UNE_NOUVELLE = "à 200 %, une seule nouvelle quand la seconde toucherait le personnage"
ACCEPTES = {
    ("jeu-verrou-200", TELEPHONE, "personnage couvert à 58 % par .bandeau"): BANDEAU_ENTIER,
    ("jeu-verrou-200", DENSE, "personnage couvert à 100 % par .bandeau"): BANDEAU_ENTIER,
    ("jeu-arriere-plan-200", TELEPHONE, "personnage couvert à 100 % par .bandeau"): BANDEAU_ENTIER,
    ("jeu-arriere-plan-200", DENSE, "personnage couvert à 100 % par .bandeau"): BANDEAU_ENTIER,
    ("jeu-arriere-plan-200-bas", TELEPHONE, "personnage couvert à 100 % par .bandeau"): BANDEAU_ENTIER,
    ("jeu-arriere-plan-200-bas", DENSE, "personnage couvert à 100 % par .bandeau"): BANDEAU_ENTIER,
    ("nouvelles-200", DENSE, "message invisible : Sam part, 137 tuiles libres"): UNE_NOUVELLE,
    ("nouvelles-200", MOYEN, "message invisible : Sam part, 137 tuiles libres"): UNE_NOUVELLE,
    ("jeu-verrou-200", MOYEN, "personnage couvert à 100 % par .bandeau"): BANDEAU_ENTIER,
    ("jeu-arriere-plan-200", MOYEN, "personnage couvert à 100 % par .bandeau"): BANDEAU_ENTIER,
    ("jeu-arriere-plan-200-bas", MOYEN, "personnage couvert à 100 % par .bandeau"): BANDEAU_ENTIER,
}

# Un défaut de chaque sorte : l'écran où on le sème, ce qu'on y abîme, et le début du souci attendu.
TEMOINS = [
    ("connexion-echec", ".avis span", "display:block;width:120px;white-space:nowrap;overflow:hidden;text-overflow:ellipsis", "tronqué"),
    ("connexion-echec", ".avis", "height:12px;overflow:hidden", "rogné"),
    ("pseudo-serveur", ".secondaire", "margin-left:200px", "déborde de l'écran"),
    ("pseudo-serveur", ".secondaire", "height:20px;min-height:0;font-size:60px", "sort de son bouton"),
    ("pseudo-serveur", ".sous-champ", "margin-top:-40px", "se recouvrent"),
    ("pseudo-serveur", ".secondaire", "margin-top:370px", "se recouvrent : cible"),
    ("pseudo-serveur", ".secondaire", "margin-top:-10px", "se recouvrent : « Le serveur"),
    ("accueil-localisation-refusee", ".bandeau", "top:60px", "couvert par .bandeau"),
    ("accueil-clavier", ".au-clavier", "bottom:20cqh", "couvert par .clavier"),
    ("accueil-30-min", ".creer", "bottom:-14px", "dans un coin : « fin"),
    ("accueil-30-min", ".rond", "margin:-20px -8px 0 0", "dans un coin : cible"),
    ("accueil-30-min", ".creer", "bottom:0", "à moins de 30 dp du bas"),
    ("connexion", ".google", "min-height:30px;height:30px", "cible « Se connecter avec Google » : 30 dp"),
    ("pseudo-vide", ".tete", "top:8px", "sous la barre d'état"),
    ("prudence-200", ".deux-regles li + li", "align-items:center", "icône à"),
    ("quitter", ".boite h2", "white-space:nowrap;font-size:60px", "coupé sur le côté"),
    ("joueurs-200", ".cadre .temps", "margin-top:60px", "sort de .cadre"),
    ("supprimer", ".boite .action", "background:var(--action)", "éteint, mais l'air allumé"),
    ("joueurs-dix", ".feuille", "max-height:70cqh", "feuille haute de 70 %"),
    ("parametres", ".feuille > .pied", "display:none", "mention Mapbox"),
    ("quitter", ".devant > .pied", "display:none", "mention Mapbox"),
    ("supprimer-clavier", ".boite", "max-height:none", "boîte sous la barre d'état"),
    ("supprimer-clavier", ".boite", "top:60%", "boîte sous le clavier"),
    ("quitter", ".ecart", "min-height:20px", "20 dp avant la voisine"),
    ("parametres-menu", ".rangs .supprimer", "margin-top:8px", "8 dp avant la voisine"),
    ("nouvelles-200", ".nouvelle:nth-child(2)", "max-width:200px", "rogné"),
    ("nouvelles-200", ".journal", "bottom:160px", "une nouvelle touche"),
    ("jeu-200", ".piece.partie", "bottom:40px", "posé sur la mention Mapbox"),
    ("jeu-masquee", ".bandeau", "top:200px", "bandeau à"),
    ("joueurs-dix", ".pion-haut .pion", "top:calc(50% - 150px)", "personnage à"),
    ("joueurs-dix", ".carte", "margin-top:10px", "carte à"),
    ("jeu-coupure", ".bandeau", "top:45%", "personnage couvert"),
    ("jeu-capture-3", ".gain", "bottom:45%", "personnage couvert"),
    ("nouvelles-200", ".journal", "bottom:45%", "personnage couvert"),
    ("supprimer", ".mot", "min-height:40px", "cible « mot » : 40 dp"),
    ("accueil-code-refuse", ".code > div", "height:40px", "cible « K7MQ4P"),
    ("pseudo-pris", ".grand-nom", "min-height:0;height:40px", "cible « Alex"),
    ("accueil-code-refuse", ".avis", "margin-top:-40px", "se recouvrent : « Cette partie a déjà 10 joueurs. » et cible « K7MQ4P"),
    ("connexion-echec", ".avis", "opacity:0", "message invisible"),
    ("connexion-echec", ".avis .ic", "display:none", "sans icône de sévérité"),
    ("joueurs-erreur", ".secondaire", "margin-top:0", "0 dp entre un message et"),
    ("couleur-chargement", ".indicateur", "margin-left:500px", "déborde de l'écran : indicateur"),
    ("supprimer", ".devant .voile", "display:none", ".boite sans son voile"),
    ("scores", ".voile", "left:50%", ".feuille sans son voile"),
    ("joueurs-dix", ".feuille", "z-index:-1", ".feuille sous un autre calque"),
    ("jeu-coupure", ".bandeau", "z-index:-1", ".bandeau sous un autre calque"),
]


def a_la_taille(nom, taille):
    return f"{nom} à {taille[0]} × {taille[1]}"


def mesurer_un(page, nom, taille):
    page.cadrer(*taille, 1)
    poser(page, nom)
    return page.evaluer(MESURE)


def derriere(page, nom):
    """Ce qui se mesure pour un cas : lui-même, ou, d'une planche de vignettes, chaque état qu'elle réduit."""
    poser(page, nom)
    return page.evaluer("[...document.querySelectorAll('.vignettes .ecran')].map(e => e.dataset.ecran)") or [nom]


def trier(mesures, complet):
    """Ce qui reste à corriger, et ce qui est accepté. Une exemption dont le souci a disparu est à corriger aussi ; celle d'un écran qui
    n'est pas mesuré ne se juge que si tous devaient l'être."""
    soucis = [f"{a_la_taille(nom, taille)} : {souci}" for (nom, taille), trouves in mesures.items() for souci in trouves if (nom, taille, souci) not in ACCEPTES]
    acceptes = []
    for (nom, taille, souci), raison in ACCEPTES.items():
        if souci in mesures.get((nom, taille), []):
            acceptes.append(f"{a_la_taille(nom, taille)} : {souci}, {raison}")
        elif complet or (nom, taille) in mesures:
            soucis.append(f"{a_la_taille(nom, taille)} : exemption sans objet, à retirer d'ACCEPTES : {souci}")
    return soucis, acceptes


def mesurer_la_marque(page, noms):
    """La place de la marque dans chaque état de la famille Connexion, comparée à celle de la page Connexion."""
    soucis = []
    for taille in (TELEPHONE, MOYEN, DENSE):
        page.cadrer(*taille, 1)
        places = {}
        for nom in ("connexion", *noms):
            for police in ("", "200"):
                poser(page, nom, police=police)
                places[nom, police or "100"] = page.evaluer(PLACE_DE_LA_MARQUE)
                if not police and not nom.endswith("-200") and page.evaluer(TROP_COURT):
                    soucis.append(f"{a_la_taille(nom, taille)} : la place sous le nom ne suffit pas, le bouton a bougé")
        attendue = places["connexion", "100"]
        soucis += [f"{a_la_taille(nom, taille)}, {police} % : la marque a bougé, {place} au lieu de {attendue}"
                   for (nom, police), place in places.items() if place != attendue]
        print(f"{a_la_taille('Marque', taille)} : {len(places)} relevés, relief, signe et nom en {attendue}")
    return soucis


def verifier_les_temoins(page):
    """Chaque défaut semé doit rougir, et l'écran sain être vert ; la marque aussi, une fois déplacée."""
    rates = []
    for nom, cible, style, attendu in TEMOINS:
        sains = mesurer_un(page, nom, TELEPHONE)
        poser(page, nom)
        page.evaluer(f"document.querySelector('#scene {cible}').style.cssText += {json.dumps(';' + style)}")
        trouves = page.evaluer(MESURE)
        rouge = any(souci.startswith(attendu) for souci in trouves) and not any(souci.startswith(attendu) for souci in sains)
        print("rougit" if rouge else "RESTE VERT", "·", attendu, "·", nom, cible)
        if not rouge:
            rates.append(f"{nom} {cible} : {trouves}")
    page.evaluer("globalThis.semee = document.head.appendChild(document.createElement('style')); semee.textContent = '[data-ecran=connexion-echec]>.nom{margin-bottom:1px}'")
    soucis = mesurer_la_marque(page, ["connexion-echec"])
    page.evaluer("semee.textContent = '[data-ecran=connexion-echec] .dit{height:200px}'")
    soucis += mesurer_la_marque(page, ["connexion-echec"])
    for attendu in ("la marque a bougé", "la place sous le nom ne suffit pas"):
        rouge = any(attendu in souci for souci in soucis)
        print("rougit" if rouge else "RESTE VERT", "·", attendu)
        if not rouge:
            rates.append(attendu)
    (nom, taille, souci), *_ = ACCEPTES
    rouge = trier({(nom, taille): [souci]}, False)[0] == [] and trier({(nom, taille): []}, False)[0] and len(trier({}, True)[0]) == len(ACCEPTES)
    print("rougit" if rouge else "RESTE VERT", "·", "exemption sans objet")
    return rates if rouge else [*rates, "exemption sans objet"]


def main():
    for flux in (sys.stdout, sys.stderr):
        flux.reconfigure(encoding="utf-8")
    analyseur = lecteur(__doc__)
    analyseur.add_argument("--temoins", action="store_true", help="vérifier l'outil lui-même")
    options, cas = analyseur.parse_args(), lire_les_cas()
    with maquette() as page:
        if options.temoins:
            sys.exit("\n".join(verifier_les_temoins(page)) or 0)
        dessines = ecrans(page)
        choisis = choisir(cas, options)
        noms = [nom for nom in choisis if nom in dessines]
        mesures = {(etat, taille): mesurer_un(page, etat, taille) for nom in noms for etat, taille in product(derriere(page, nom), (MOYEN, *tailles(cas["ecrans"][nom])))}
        soucis, acceptes = trier(mesures, complet=len(choisis) == len(cas["ecrans"]))
        if famille := [nom for nom in noms if nom.startswith(MARQUE)]:
            soucis += mesurer_la_marque(page, famille)
    print(*soucis, *(f"accepté : {accepte}" for accepte in acceptes), f"{len(noms)} écrans, {len(mesures)} mesures, {len(soucis)} soucis, {len(acceptes)} acceptés", sep="\n")
    sys.exit(1 if soucis else 0)


if __name__ == "__main__":
    main()
