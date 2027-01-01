# /// script
# requires-python = ">=3.12"
# dependencies = ["numpy==2.4.2", "shapely==2.2.0"]
# ///
"""Produit le morceau de carte que dessine Arpendo.Client.Partie.MorceauDeCarte (spec UX §5.3) : un quartier de
Paris, au bord du canal Saint-Martin, sous la caméra de la maquette, entre l'anneau et l'œuf du signe vu de près.

Depuis la racine du dépôt :

    uv run "client/Assets/Arpendo/Client/Interface/Formes/Outils~/preparer_quartier.py"
    uv run "client/Assets/Arpendo/Client/Interface/Formes/Outils~/preparer_quartier.py" --telecharger

Source : l'extrait versionné de la BD TOPO® de l'IGN, bd-topo/extrait.json, dont bd-topo/LICENCE.md dit la licence.
Sans option, le script ne lit que lui, et un second passage rend les mêmes octets. Avec --telecharger, il le refait
d'abord depuis le service de l'IGN et affiche sa date : elle se recopie dans LICENCE.md et dans infra/site/cgu.html.

Le fichier écrit : int32 couches, puis pour chacune int32 surface, le rang de son nom dans SURFACES, et int32
sommets ; puis une forme, au format que dit formes.py. Les sommets se suivent dans l'ordre des couches, et les
triangles aussi : dessinés dans l'ordre, chacun couvre ce qui est derrière lui.
"""

import json
import sys
import urllib.parse
import urllib.request
from datetime import date
from pathlib import Path

import numpy as np
import shapely
from formes import CENTRE, DEPOT, RAYON_DE_L_ANNEAU, TRAIT, ecrire, trianguler
from shapely import affinity
from shapely.geometry import MultiPoint, Point, Polygon, box

EXTRAIT = Path(__file__).resolve().parent / "bd-topo/extrait.json"
SERVICE = "https://data.geopf.fr/wfs/ows"

# Les couches de la BD TOPO : ce qui s'y garde, parmi ce qui est en service, et les attributs qui servent au dessin.
AU_SOL_OU_SUR_UN_PONT = ("0", "1", "Gué ou radier")
COUCHES = {
    "surface_hydrographique": (lambda fiche: fiche["position_par_rapport_au_sol"] == "0", []),
    "troncon_de_route": (
        lambda fiche: not fiche["fictif"]
        and fiche["nature"] != "Escalier"
        and fiche["position_par_rapport_au_sol"] in AU_SOL_OU_SUR_UN_PONT,
        ["importance", "largeur_de_chaussee"],
    ),
    "batiment": (lambda fiche: not fiche["construction_legere"], ["hauteur"]),
}

# Les noms et l'ordre de MorceauDeCarte.Surface. « Possede » : ce qui est dans les trois tuiles.
SURFACES = [
    *("Sol", "Eau", "Route", "Mur", "Toit"),
    *("SolPossede", "RuePossedee", "TraitAuSol", "TraitDansLaRue", "Bord", "Cheveu", "MurPossede", "ToitPossede"),
]

# Le quartier : un point, en mètres Lambert 93 (48,8712° N, 2,3683° E), et l'angle dont il tourne sous la caméra.
ORIGINE, ANGLE = (653663, 6863649), -35

# La caméra et les tuiles de la maquette (documents/audit-visuel/outils/carte.py) : une image de 1080 × 2400 pixels,
# trois par dp, l'origine en son milieu ; et les trois tuiles de l'aperçu (directions/g/carte_g.py).
FOCALE, DISTANCE, INCLINAISON = 1200 / np.tan(np.radians(30)), 40075016.686 / 2**16, np.radians(60)
COS, SIN = np.cos(INCLINAISON), np.sin(INCLINAISON)
RECUL, ALTITUDE = DISTANCE * COS, DISTANCE * SIN  # la caméra, au sud de l'origine et au-dessus du sol
ARETE, ROTATION, TUILES = 75.0, np.radians(11), [(-1, 2), (-1, 3), (0, 2)]

# La place de l'aperçu sur la page (directions/g/style.css, .vue) : ses lignes 100 à 1000, de 22 à 61 % d'un écran
# de 360 × 800, centrées. Le signe y a son centre à 42 % de la largeur et −12 % de la hauteur, et une unité de son
# tracé vaut 2,2 % de la hauteur (spec UX §4).
UNITE = 0.022
ECHELLE = 0.39 / 900 / UNITE  # unités du tracé par pixel de l'image
HAUT_DE_L_APERCU = CENTRE + [(0.5 - 0.42) * 360 / 800 / UNITE, (0.22 + 0.12) / UNITE]
MILIEU_DE_L_IMAGE = HAUT_DE_L_APERCU + [0, (1200 - 100) * ECHELLE]
DP = 3 * ECHELLE

# Ce qu'un écran peut montrer entre l'anneau et l'œuf, du plus étroit (9:24) à une tablette (3:4), dans le tracé.
VISIBLE = box(39, 50, 75, 90)
# Le morceau passe d'un cheveu sous le trait de l'œuf : aucun jour entre les deux.
SOUS_L_OEUF = 0.05

# Les traits d'un territoire, en dp (spec UX §3.3).
BORD, CHEVEU, TRAIT_INTERNE = 3.6, 0.7, 0.8

# Le bâti se range à trois hauteurs, plafonné vers 15 m (spec UX §3.2) ; sans hauteur connue, à la première.
HAUTEURS = [6.0, 10.0, 15.0]
# La largeur d'une voie que la BD TOPO ne dit pas, ou dit plus étroite, d'après son importance, en mètres ; et de
# quoi élargir chaque voie pour qu'elle se lise.
LARGEURS, ELARGISSEMENT = {"1": 14, "2": 13, "3": 11, "4": 9, "5": 7, "6": 3}, 1.15
# Un bâtiment ou une cour plus petits, en m², ne se liraient pas.
AIRE_LISIBLE = 25


# ─── Du sol au signe ────────────────────────────────────────────────────────────────────────────────


def au_signe(places, hauteur=0.0):
    """Les places du tracé du signe où la caméra voit des points à cette hauteur, en mètres depuis l'origine."""
    est, nord, haut = places[:, 0], places[:, 1] + RECUL, ALTITUDE - hauteur
    x, y = est, haut * COS - nord * SIN
    return MILIEU_DE_L_IMAGE + ECHELLE * FOCALE * np.column_stack([x, y]) / (nord * COS + haut * SIN)[:, None]


def du_signe(places, hauteur=0.0):
    """L'inverse d'au_signe."""
    x, y = ((places - MILIEU_DE_L_IMAGE) / (ECHELLE * FOCALE)).T
    haut = ALTITUDE - hauteur
    nord = haut * (COS - y * SIN) / (SIN + y * COS)
    return np.column_stack([x * (nord * COS + haut * SIN), nord - RECUL])


def projeter(surface, hauteur=0.0):
    return shapely.transform(surface, lambda places: au_signe(places, hauteur))


def fenetre():
    """L'intérieur de l'œuf moins le disque de l'anneau, dans le tracé."""
    svg = (DEPOT / "documents/assets/signe-arpendo.svg").read_text(encoding="utf-8")
    trace = svg.split('<path d="')[1].split('"')[0]
    oeuf = Polygon([tuple(map(float, point.split())) for point in trace.strip("MZz ").replace("L", ",").split(",")])
    anneau = Point(CENTRE).buffer(RAYON_DE_L_ANNEAU + TRAIT / 2, 256)
    return oeuf.buffer(SOUS_L_OEUF - TRAIT / 2).difference(anneau) & VISIBLE


def tuile(q, r):
    """L'hexagone d'une tuile de la maquette, la pointe en haut, tourné comme sa grille."""
    centre = Point(np.sqrt(3) * (q + r / 2) * ARETE, 1.5 * r * ARETE)
    angles = np.radians(30 + 60 * np.arange(6))
    hexagone = Polygon(np.column_stack([centre.x + ARETE * np.cos(angles), centre.y + ARETE * np.sin(angles)]))
    return affinity.rotate(hexagone, ROTATION, origin=(0, 0), use_radians=True)


# ─── L'extrait ──────────────────────────────────────────────────────────────────────────────────────


def demander(couche, zone):
    """Les objets d'une couche de la BD TOPO dans le rectangle de la zone, en Lambert 93."""
    requete = {
        "SERVICE": "WFS",
        "VERSION": "2.0.0",
        "REQUEST": "GetFeature",
        "TYPENAMES": f"BDTOPO_V3:{couche}",
        "OUTPUTFORMAT": "application/json",
        "SRSNAME": "EPSG:2154",
        "BBOX": ",".join([*(f"{borne:.0f}" for borne in zone.bounds), "EPSG:2154"]),
        "COUNT": 5000,
    }
    with urllib.request.urlopen(f"{SERVICE}?{urllib.parse.urlencode(requete)}", timeout=60) as reponse:
        page = json.load(reponse)
    # Le service coupe sa réponse à COUNT objets, sans erreur.
    if page["numberReturned"] != page["numberMatched"]:
        raise ValueError(f"{couche} : {page['numberReturned']} objets sur {page['numberMatched']}")
    return page["features"]


def telecharger(zone):
    """Écrit l'extrait : ce qui touche la zone, au décimètre, en mètres depuis l'origine, avec les seuls attributs qui
    servent au dessin."""
    extrait, dates = {}, []
    for couche, (garder, attributs) in COUCHES.items():
        extrait[couche] = []
        for objet in demander(couche, zone):
            fiche, trace = objet["properties"], shapely.force_2d(shapely.from_geojson(json.dumps(objet["geometry"])))
            if fiche["etat_de_l_objet"] == "En service" and garder(fiche) and trace.intersects(zone):
                dates.append(fiche["date_modification"] or fiche["date_creation"])
                trace = affinity.translate(trace, *(-borne for borne in ORIGINE))
                extrait[couche].append([*(fiche[nom] for nom in attributs), shapely.to_wkt(trace, rounding_precision=1)])
        # Dans un ordre qui ne dépend pas du service.
        extrait[couche].sort(key=lambda objet: objet[-1])
        print(f"{couche} : {len(extrait[couche])} objets")
    donnees, extraction = max(dates)[:10], date.today().isoformat()
    # Un objet par ligne.
    couches = [f'"{couche}": [\n' + ",\n".join(map(json.dumps, objets)) + "\n]" for couche, objets in extrait.items()]
    texte = ",\n".join([f'"donnees_du": "{donnees}"', f'"extrait_le": "{extraction}"', *couches])
    EXTRAIT.write_text(f"{{\n{texte}\n}}\n", encoding="utf-8", newline="\n")
    print(f"données du {donnees}, extraites le {extraction}")


def lire_l_extrait(centre):
    """Les objets de l'extrait par couche, tournés, l'origine amenée au centre des tuiles."""
    extrait = json.loads(EXTRAIT.read_text(encoding="utf-8"))

    def placer(trace):
        tourne = affinity.rotate(shapely.from_wkt(trace), ANGLE, origin=(0, 0))
        return affinity.translate(tourne, centre.x, centre.y)

    return {couche: [(*attributs, placer(trace)) for *attributs, trace in extrait[couche]] for couche in COUCHES}


# ─── Les surfaces au sol ────────────────────────────────────────────────────────────────────────────


def ranger_le_bati(batiments):
    """Le sol que couvre le bâti, par hauteur ; là où deux hauteurs se couvrent, la plus grande l'emporte."""
    par_hauteur = {hauteur: [] for hauteur in HAUTEURS}
    for hauteur, trace in batiments:
        if trace.area >= AIRE_LISIBLE:
            proche = min(HAUTEURS, key=lambda rangee: abs(rangee - (hauteur or 0)))
            par_hauteur[proche].append(shapely.make_valid(trace))
    blocs, plus_hauts = {}, Polygon()
    for hauteur in reversed(HAUTEURS):
        # Une fente de moins de 0,8 m se ferme.
        masse = shapely.union_all(par_hauteur[hauteur]).buffer(0.4, join_style="mitre").buffer(-0.4, join_style="mitre")
        pleins = [
            Polygon(bloc.exterior, [cour for cour in bloc.interiors if Polygon(cour).area > AIRE_LISIBLE])
            for bloc in shapely.get_parts(masse.simplify(0.5))
            if bloc.area > AIRE_LISIBLE
        ]
        blocs[hauteur] = shapely.union_all(pleins) - plus_hauts
        plus_hauts = plus_hauts | blocs[hauteur]
    return blocs


def pieds_des_murs(bati):
    """Un segment par mur que la caméra voit de face : les autres sont derrière leur bâtiment."""
    contours = [
        np.array(anneau.coords)
        for bloc in shapely.get_parts(shapely.orient_polygons(bati))
        if bloc.geom_type == "Polygon"
        for anneau in (bloc.exterior, *bloc.interiors)
    ]
    debuts, fins = (np.concatenate([contour[tranche] for contour in contours]) for tranche in (slice(-1), slice(1, None)))
    # Le bâtiment est à gauche du segment : la caméra voit le mur si elle est à sa droite.
    (est, nord), (vers_l_est, vers_le_nord) = (fins - debuts).T, ([0, -RECUL] - debuts).T
    de_face = est * vers_le_nord < nord * vers_l_est
    return shapely.linestrings(np.stack([debuts, fins], axis=1)[de_face])


def dresser(pieds, bas, haut):
    """L'aplat, dans le tracé, des murs montés sur ces pieds, d'une hauteur à l'autre."""
    pieds = shapely.get_parts(pieds)
    pieds = pieds[shapely.get_type_id(pieds) == shapely.GeometryType.LINESTRING]
    debuts, fins = (shapely.get_coordinates(shapely.get_point(pieds, rang)) for rang in (0, -1))
    coins = [au_signe(debuts, bas), au_signe(fins, bas), au_signe(fins, haut), au_signe(debuts, haut)]
    return shapely.union_all(shapely.make_valid(shapely.polygons(np.stack(coins, axis=1))))


# ─── Les couches ────────────────────────────────────────────────────────────────────────────────────


def couches_au_sol(objets, sol, tuiles, territoire):
    """Le sol, l'eau et les rues, puis ce que le territoire peint par-dessus : ses traits passent sous le bâti."""
    routes = shapely.union_all([
        trace.buffer(max(largeur or 0, LARGEURS.get(importance, 5)) / 2 * ELARGISSEMENT)
        for importance, largeur, trace in objets["troncon_de_route"]
    ]).simplify(0.4) & sol
    eau = shapely.union_all([trace.buffer(0) for (trace,) in objets["surface_hydrographique"]]).simplify(0.4) & sol
    yield "Sol", projeter(sol)
    yield "Eau", projeter(eau)
    yield "Route", projeter(routes)

    aplat, rue = projeter(territoire), projeter(routes & territoire)
    entre_deux = shapely.union_all([hexagone.boundary for hexagone in tuiles]) - territoire.boundary.buffer(1)
    trait = projeter(entre_deux).buffer(TRAIT_INTERNE / 2 * DP, cap_style="flat")
    yield "SolPossede", aplat
    yield "RuePossedee", rue
    yield "TraitAuSol", trait
    yield "TraitDansLaRue", trait & rue
    yield "Bord", aplat - aplat.buffer(-BORD * DP, join_style="mitre")
    yield "Cheveu", aplat - aplat.buffer(-CHEVEU * DP, join_style="mitre")


def couches_du_bati(objets, sol, territoire):
    """Le bâti, tranche de hauteur après tranche : ce qui est plus haut cache toujours ce qui est plus bas, puisque la
    caméra est au-dessus de tout. Dans une tranche, les murs, puis les toits qui les couvrent."""
    blocs, bas = ranger_le_bati(objets["batiment"]), 0.0
    for rang, haut in enumerate(HAUTEURS):
        pieds = pieds_des_murs(shapely.union_all([blocs[hauteur] for hauteur in HAUTEURS[rang:]]) & sol)
        yield "Mur", dresser(shapely.difference(pieds, territoire), bas, haut)
        yield "MurPossede", dresser(shapely.intersection(pieds, territoire), bas, haut)
        yield "Toit", projeter((blocs[haut] & sol) - territoire, haut)
        yield "ToitPossede", projeter(blocs[haut] & territoire, haut)
        bas = haut


def produire():
    tuiles = [tuile(*place) for place in TUILES]
    territoire = shapely.union_all(tuiles, grid_size=0.001)
    visible = fenetre()
    # Le sol dont la fenêtre montre quelque chose, du pied au toit le plus haut.
    coins = shapely.get_coordinates(visible.segmentize(1))
    sol = MultiPoint(np.concatenate([du_signe(coins, hauteur) for hauteur in (0, HAUTEURS[-1])])).convex_hull.buffer(10)
    if "--telecharger" in sys.argv:
        zone = affinity.translate(sol, -territoire.centroid.x, -territoire.centroid.y)
        telecharger(affinity.translate(affinity.rotate(zone, -ANGLE, origin=(0, 0)), *ORIGINE))
    objets = lire_l_extrait(territoire.centroid)

    en_tete, places, indices = [], [], []
    for surface, aplat in (*couches_au_sol(objets, sol, tuiles, territoire), *couches_du_bati(objets, sol, territoire)):
        aplats = [partie for partie in shapely.get_parts(aplat & visible) if partie.geom_type == "Polygon"]
        siennes, rangs = trianguler(aplats)
        if siennes:
            en_tete += [SURFACES.index(surface), len(siennes)]
            indices += [rang + len(places) for rang in rangs]
            places += siennes
    ecrire("quartier", places, indices, [len(en_tete) // 2, *en_tete])


produire()
