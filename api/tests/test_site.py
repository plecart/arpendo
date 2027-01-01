"""Les pages d'`arpendo.fr`, `infra/site/` (#155, #223) : ce qu'elles disent et ne chargent pas.

Elles sont servies telles quelles par `caddy`, dont `test_compose_prod.py` garde les en-têtes. Ici,
les fichiers : rien en ligne ni de tiers dans le HTML (#155, décisions 7 et 10) — pas même un style,
que la politique de la page de suppression n'autorise que pour le bouton de Google —, les textes de
cette page que le mainteneur a validés au mot près (#155, décisions 12 et 13), ce que la politique
de confidentialité et les conditions d'utilisation doivent dire, source par source, et ce que la
feuille de style charge et peint (#249) : ses adresses, ses polices, ses jetons de couleur. Les
états de la page de suppression se jouent dans un navigateur, au plan de test : aucune chaîne
JavaScript dans le dépôt (#155, décision 11).
"""

import json
import re
from datetime import date
from html.parser import HTMLParser
from pathlib import Path
from urllib.parse import urljoin

import pytest
from conftest import COMPOSE_PROD, RACINE

from arpendo_api.domains.compte.purge import RETENTION

SITE = COMPOSE_PROD.parent / "site"
"""Le répertoire que `caddy` monte en lecture seule et sert."""

SUPPRESSION = SITE / "suppression-du-compte.html"
CONFIDENTIALITE = SITE / "confidentialite.html"
CGU = SITE / "cgu.html"

pour_chaque_page = pytest.mark.parametrize(
    "page", sorted(SITE.glob("*.html")), ids=lambda page: page.name
)

OUTILS_DES_FORMES = RACINE / "client/Assets/Arpendo/Client/Interface/Formes/Outils~"

MOIS = (
    "janvier février mars avril mai juin juillet août septembre octobre novembre décembre".split()
)

SPEC_UX = RACINE / "documents" / "reference" / "02-specification-ux.md"

ATTRIBUTS_DE_RESSOURCE = {"src", "srcset", "poster", "data", "action", "formaction", "background"}
"""Les attributs dont l'adresse se charge ou reçoit un envoi. `href` en est un partout, sauf sur un
lien `<a>`, qui ne charge rien avant qu'on le suive."""


class _Page(HTMLParser):
    """Une page lue une fois : son texte, ses liens, ses scripts, et ce qu'elle porte d'interdit."""

    def __init__(self, source: str) -> None:
        super().__init__()
        self.textes: list[str] = []
        self.liens: list[str] = []
        self.scripts: list[str] = []
        self.interdits: list[str] = []
        self.titres_de_colonne: list[str] = []
        self.feed(source)
        self.close()

    @property
    def texte(self) -> str:
        """Le texte de la page, blancs réduits — l'espace insécable compte pour un blanc."""
        return " ".join("".join(self.textes).split())

    def handle_starttag(self, tag: str, attrs: list[tuple[str, str | None]]) -> None:
        attributs = {nom: (valeur or "").strip() for nom, valeur in attrs}
        if tag == "style" or (tag == "script" and "src" not in attributs):
            self.interdits.append(f"<{tag}> en ligne")
        if tag == "script":
            self.scripts.append(attributs.get("src", ""))
        if tag == "a":
            self.liens.append(attributs.get("href", ""))
        if "data-titre" in attributs:
            self.titres_de_colonne.append(attributs["data-titre"])
        for nom, valeur in attributs.items():
            if nom == "style" or nom.startswith("on"):
                self.interdits.append(f"attribut {nom} sur <{tag}>")
            if valeur.lower().startswith("javascript:"):
                self.interdits.append(f"javascript: sur <{tag}>")
            charge = nom in ATTRIBUTS_DE_RESSOURCE or (nom == "href" and tag != "a")
            if charge and ("//" in valeur or valeur.startswith("data:")):
                self.interdits.append(f"ressource tierce {valeur} sur <{tag}>")

    def handle_data(self, data: str) -> None:
        self.textes.append(data)


def _texte(fichier: Path) -> str:
    return fichier.read_text(encoding="utf-8")


def _elements(page: Path, balise: str) -> list[str]:
    """Le texte de chaque élément d'une balise, dans l'ordre de la page."""
    blocs = re.findall(rf"<{balise}\b.*?</{balise}>", _texte(page), re.DOTALL)
    return [_Page(bloc).texte for bloc in blocs]


@pytest.mark.parametrize(
    "source",
    [
        pytest.param("<script>alert(1)</script>", id="script"),
        pytest.param("<style>p{}</style>", id="style"),
        pytest.param('<p style="color:red">', id="attribut-style"),
        pytest.param('<body onload="x()">', id="gestionnaire"),
        pytest.param('<a href="JavaScript:x()">', id="lien-javascript"),
        pytest.param('<script src="https://accounts.google.com/gsi/client"></script>', id="tiers"),
        pytest.param('<img src="//exemple.fr/a.png">', id="image-sans-schema"),
        pytest.param('<link rel="stylesheet" href="https://fonts.exemple/r.css">', id="police"),
        pytest.param('<img srcset="/a.png 1x, https://exemple.fr/b.png 2x">', id="srcset"),
    ],
)
def test_le_lecteur_de_page_voit_chaque_forme_interdite(source: str) -> None:
    """Témoin : sans lui, une page « sans interdit » serait peut-être une page mal lue."""
    assert _Page(source).interdits


@pour_chaque_page
def test_une_page_n_a_rien_en_ligne_ni_de_tiers(page: Path) -> None:
    assert _Page(_texte(page)).interdits == []


def test_le_site_porte_ses_pages() -> None:
    """Témoin du paramétrage sur le dossier : les pages y sont, et leurs fichiers avec elles."""
    noms = {fichier.name for fichier in SITE.iterdir()}
    pages = {SUPPRESSION.name, CONFIDENTIALITE.name, CGU.name}
    assert pages | {"suppression.js", "site.css"} <= noms


def test_seule_la_page_de_suppression_charge_un_script_le_sien() -> None:
    """Sans lui, la page ne supprime rien : elle garde son champ masqué, sans rien dire."""
    scripts = {page.name: _Page(_texte(page)).scripts for page in SITE.glob("*.html")}
    assert {nom: sources for nom, sources in scripts.items() if sources} == {
        SUPPRESSION.name: ["/suppression.js"]
    }


def _recopient_le_client_web(dossier: Path) -> list[str]:
    """Les fichiers d'un dossier qui portent un identifiant de client Google."""
    fichiers = (fichier for fichier in dossier.rglob("*") if fichier.is_file())
    return [f.name for f in fichiers if b"googleusercontent.com" in f.read_bytes()]


def test_aucun_fichier_du_site_ne_recopie_l_identifiant_du_client_web(tmp_path: Path) -> None:
    """Il vient de l'environnement de `caddy`, par `/configuration.json` (#155, décision 9)."""
    (tmp_path / "temoin.js").write_text('"1-a.apps.googleusercontent.com"', encoding="utf-8")
    assert _recopient_le_client_web(tmp_path) == ["temoin.js"], "le garde ne voit pas une recopie"
    assert _recopient_le_client_web(SITE) == []


def test_la_page_de_suppression_dit_les_textes_valides() -> None:
    """L'esquisse de la décision 12, dans l'ordre et au mot près."""
    page = _Page(_texte(SUPPRESSION))
    attendus = [
        "Arpendo Supprimer ton compte Arpendo",
        "Ton compte est effacé immédiatement.",
        "Ton pseudo devient « Joueur supprimé » dans les classements.",
        "Ta couleur est libérée.",
        "Tes hexagones redeviennent libres.",
        "Ton pseudo ne sera jamais réattribué.",
        "Ce qui reste un temps : voir la Politique de confidentialité",
        "Écris supprimer pour confirmer",
        "Puis connecte-toi avec le compte Google que tu utilises dans Arpendo. "
        "Ton compte est supprimé aussitôt.",
    ]
    places = [page.texte.find(texte) for texte in attendus]
    assert -1 not in places, (
        f"absents : {[t for t, p in zip(attendus, places, strict=True) if p < 0]}"
    )
    assert places == sorted(places)
    assert page.liens == ["/confidentialite"]


@pytest.mark.parametrize(
    ("cas", "message"),
    [
        ("204", "Ton compte Arpendo a été supprimé."),
        ("404", "Aucun compte Arpendo n'est lié à ce compte Google."),
        ("503", "Google ne répond pas. Ton compte n'a pas été supprimé. Réessaie dans un instant."),
        ("429", "Trop d'essais. Ton compte n'a pas été supprimé. Réessaie dans une minute."),
        ("401", "La connexion a expiré. Ton compte n'a pas été supprimé. Reconnecte-toi."),
        (
            "autre",
            "Nous n'avons pas pu confirmer la suppression. Vérifie ta connexion et réessaie.",
        ),
    ],
)
def test_chaque_reponse_a_son_message(cas: str, message: str) -> None:
    """Les six messages de la décision 13, chacun écrit en regard de sa réponse."""
    assert f'{cas}: "{message}"' in " ".join(_texte(SITE / "suppression.js").split())


def test_le_message_de_la_suppression_se_lit_sous_le_champ_avant_la_consigne() -> None:
    """#249, décision 10. La région est là, et vide, dès le chargement : un lecteur d'écran
    n'annonce que ce qui y change. L'aspect du message suit `aria-invalid` du champ, son voisin
    immédiat."""
    page = " ".join(_texte(SUPPRESSION).split())
    champ, suite = page.split('<input id="mot" ', 1)[1].split("> ", 1)
    assert 'aria-describedby="message"' in champ
    assert suite.startswith(
        '<p id="message" class="message" role="status"></p> <p>Puis connecte-toi'
    )


def test_ce_qui_disparait_avec_le_compte_est_nomme_dans_la_page() -> None:
    """#249, décision 1 : le compte supprimé, le script retire l'avertissement et la confirmation ;
    ce qui reste un temps reste."""
    page = _texte(SUPPRESSION)
    avertissement = page.split('<div id="avertissement">', 1)[1].split("</div>", 1)[0]
    assert _Page(avertissement).texte.startswith("Ton compte est effacé immédiatement.")
    assert "jamais réattribué" in avertissement and "Ce qui reste" not in avertissement
    confirmation = page.split('<section id="confirmation" hidden>', 1)[1].split("</section>", 1)[0]
    assert "Ce qui reste" not in confirmation


def test_la_politique_et_la_page_de_suppression_se_renvoient_l_une_a_l_autre() -> None:
    assert "/confidentialite" in _Page(_texte(SUPPRESSION)).liens
    assert "/suppression-du-compte" in _Page(_texte(CONFIDENTIALITE)).liens


@pytest.mark.parametrize(
    ("page", "nom"),
    [
        pytest.param(CONFIDENTIALITE, "Politique de confidentialité", id="politique"),
        pytest.param(CGU, "Conditions d'utilisation", id="cgu"),
    ],
)
def test_un_texte_juridique_se_nomme_et_nomme_arpendo(page: Path, nom: str) -> None:
    """Google Play l'exige de la politique : elle s'annonce comme telle et nomme l'app
    (https://support.google.com/googleplay/android-developer/answer/10144311)."""
    assert _elements(page, "title") == [f"{nom} — Arpendo"]
    assert _elements(page, "h1") == [nom]
    assert "Arpendo est un jeu" in _Page(_texte(page)).texte


def test_la_politique_dit_la_localisation_en_arriere_plan_comme_l_app() -> None:
    """Google Play veut le même message dans l'app et sur le site (#155, décision 17) : celui de la
    spec UX §12.3, au mot près."""
    section = _texte(SPEC_UX).split("### 12.3 ", 1)[1].split("\n## ", 1)[0]
    message = re.search(r"« (Arpendo collecte ta localisation[^»]+) »", " ".join(section.split()))
    assert message, "la spec UX §12.3 ne porte plus le message"
    assert message[1] in _Page(_texte(CONFIDENTIALITE)).texte


@pytest.mark.parametrize(
    "ancre",
    [
        # Cadrage §12.1 et #155, décision 16 : le sort de l'adresse Google.
        pytest.param("vérifie ce jeton et n'en garde que l'identifiant", id="adresse-au-serveur"),
        pytest.param("adresse e-mail est aussi gardée sur ton téléphone", id="adresse-a-l-ecran"),
        # RGPD, article 13 : les transferts hors de l'Union, et leurs garanties.
        pytest.param("Google, Mapbox et Sentry peuvent traiter des données aux", id="hors-ue"),
        pytest.param("clauses contractuelles types", id="garanties"),
    ],
)
def test_la_politique_dit_ce_que_le_cadrage_exige(ancre: str) -> None:
    assert ancre in _Page(_texte(CONFIDENTIALITE)).texte


@pytest.mark.parametrize("page", [CONFIDENTIALITE, CGU], ids=lambda page: page.stem)
@pytest.mark.parametrize(
    "point",
    [
        pytest.param(
            "Les joueurs de ta partie voient les zones que tu as capturées", id="zones-visibles"
        ),
        pytest.param(
            "(capturées, et|Ils voient aussi) le moment de (tes captures|chaque capture)",
            id="moment-des-captures",
        ),
        pytest.param("environ 130 mètres, jamais ta position GPS", id="granularite"),
        pytest.param(
            "quittes définitivement une partie, tes zones redeviennent libres et ton historique "
            "disparaît",
            id="depart-definitif",
        ),
    ],
)
def test_un_texte_juridique_dit_ce_que_les_autres_voient(page: Path, point: str) -> None:
    """Cadrage §13.12 : les quatre points de la visibilité des zones, dans les deux documents."""
    assert re.search(point, _Page(_texte(page)).texte)


def test_les_conditions_fixent_l_age_minimum() -> None:
    """Cadrage §13.12 : 16 ans."""
    assert "Tu as 16 ans ou plus." in _elements(CGU, "li")


def test_les_conditions_portent_leurs_sections_dans_l_ordre() -> None:
    """Le texte validé de #223."""
    assert _elements(CGU, "h2") == [
        "Qui édite Arpendo",
        "Qui peut jouer",
        "Joue prudemment",
        "Ce que les autres joueurs voient",
        "Les règles du jeu",
        "Signaler un joueur",
        "Fermeture d'un compte",
        "Ce que nous garantissons, et ce que nous ne garantissons pas",
        "Changement de ces conditions",
        "Droit applicable",
    ]


def test_les_conditions_portent_leurs_liens_et_eux_seuls() -> None:
    """Dans l'ordre de la page : l'éditeur, les autres joueurs, le signalement, la fermeture."""
    contact = "mailto:arpendo.game@gmail.com"
    assert _Page(_texte(CGU)).liens == [
        contact,
        "/confidentialite",
        "/confidentialite",
        contact,
        "/suppression-du-compte",
    ]


def test_les_conditions_citent_la_source_de_la_carte_des_couleurs() -> None:
    """La Licence Ouverte 2.0 exige la source et la date des données (#251, décision 14) : celle de
    l'extrait versionné. Hors des sections : ce n'est pas une condition."""
    extrait = json.loads(_texte(OUTILS_DES_FORMES / "bd-topo" / "extrait.json"))
    donnees = date.fromisoformat(extrait["donnees_du"])
    assert _elements(CGU, "footer") == [
        "La carte de la page des couleurs est dessinée d'après la BD TOPO® de l'IGN, données de "
        f"{MOIS[donnees.month - 1]} {donnees.year}, sous Licence Ouverte 2.0."
    ]


def test_les_conditions_disent_la_fermeture_d_un_compte() -> None:
    """Le texte validé de #258, décision 4, au mot près."""
    assert (
        "Si tu ne respectes pas ces règles, nous pouvons fermer ton compte. Ton accès au jeu "
        "s'arrête aussitôt. Tu peux toujours effacer tes données sur la page de suppression."
    ) in _elements(CGU, "p")


@pytest.mark.parametrize("page", [CONFIDENTIALITE, CGU], ids=lambda page: page.name)
def test_un_texte_juridique_ne_parle_pas_de_bannissement(page: Path) -> None:
    """#258, décisions 4 et 5 : un compte est « fermé »."""
    assert re.findall(r"\bbann\w*", _Page(_texte(page)).texte, re.IGNORECASE) == []


def test_la_politique_nomme_les_quatre_destinataires() -> None:
    """ADR `backend-06`, « Conséquences » : eux, et personne d'autre."""
    noms = [terme.split()[0] for terme in _elements(CONFIDENTIALITE, "dt")]
    assert noms == ["Hetzner", "Google", "Mapbox", "Sentry"]


@pytest.mark.parametrize(
    ("donnee", "duree"),
    [
        # Cadrage §12.3.
        pytest.param("Positions précises", "72 heures", id="positions"),
        pytest.param("Compte :", "effacés aussitôt", id="compte"),
        pytest.param("Journaux du serveur", "30 jours", id="journaux"),
        pytest.param("Empreinte du pseudo", "Sans limite", id="empreinte"),
        # #155, décision 6.
        pytest.param("Sauvegardes de la base", "14 jours au plus", id="sauvegardes"),
        # ADR `backend-09`, décision 6 : la durée que la purge applique.
        pytest.param("Sessions de connexion", f"{RETENTION.days} jours", id="sessions"),
        # Sentry, erreurs du plan Developer (cadrage §13.0 ; docs.sentry.io, « Data Retention »).
        pytest.param("Rapports d'erreur", "30 jours", id="rapports-d-erreur"),
        # Engagement du mainteneur, 26 décembre 2026.
        pytest.param("E-mails que tu nous écris", "Un an au plus", id="e-mails"),
    ],
)
def test_la_politique_donne_chaque_duree_sur_sa_ligne(donnee: str, duree: str) -> None:
    lignes = _elements(CONFIDENTIALITE, "tr")
    assert any(ligne.startswith(donnee) and duree in ligne for ligne in lignes)


EFFACEES_AVEC_LE_COMPTE = {"Positions précises", "Compte", "Sessions de connexion"}

RESTENT_APRES_LE_COMPTE = {
    "Parties rejointes, captures et résultats": "participations, captures et résultats, sans lien",
    "Journaux du serveur, adresse IP comprise": "les journaux",
    "Rapports d'erreur": "les rapports d'erreur",
    "Sauvegardes de la base": "les sauvegardes",
    "Empreinte du pseudo": "l'empreinte de ton pseudo",
    "E-mails que tu nous écris": "les e-mails que tu nous as écrits",
    "Statistiques anonymes": "les statistiques anonymes",
}
"""Chaque donnée qui survit au compte (cadrage §12.2, §12.3), et ses mots dans « Seuls restent »."""


def test_ce_qui_reste_apres_le_compte_est_dit_en_entier() -> None:
    """« Seuls restent » est une liste fermée : une ligne de plus au tableau des durées, le dernier
    de la page, se range d'un côté ou de l'autre."""
    durees = re.findall(r"<table\b.*?</table>", _texte(CONFIDENTIALITE), re.DOTALL)[-1]
    donnees = {_Page(th).texte for th in re.findall(r'<th scope="row">.*?</th>', durees, re.DOTALL)}
    assert {d.split(" :")[0] for d in donnees} == EFFACEES_AVEC_LE_COMPTE | set(
        RESTENT_APRES_LE_COMPTE
    )
    phrases = [p for p in _elements(CONFIDENTIALITE, "p") if "Seuls restent" in p]
    assert len(phrases) == 1
    restent = phrases[0].split("Seuls restent", 1)[1]
    assert [mots for mots in RESTENT_APRES_LE_COMPTE.values() if mots not in restent] == []


def test_la_politique_donne_le_contact_et_la_cnil() -> None:
    """#155, décision 3 ; RGPD, article 13 : à qui écrire, et à qui se plaindre."""
    liens = _Page(_texte(CONFIDENTIALITE)).liens
    assert {"mailto:arpendo.game@gmail.com", "https://www.cnil.fr/fr/plaintes"} <= set(liens)


@pytest.mark.parametrize(
    ("page", "mention"),
    [
        # #155, décision 3 ; RGPD, article 13.
        pytest.param(
            CONFIDENTIALITE,
            "Le responsable d'Arpendo, et de cette page, est Pacôme Bernier",
            id="politique",
        ),
        # #223, décision 10.
        pytest.param(
            CGU, "Arpendo est édité par Pacôme Bernier, un particulier, en France", id="cgu"
        ),
    ],
)
def test_un_texte_juridique_nomme_qui_en_repond(page: Path, mention: str) -> None:
    assert mention in _Page(_texte(page)).texte


FEUILLE = SITE / "site.css"

ORIGINE = "https://arpendo.fr/"


def _sans_commentaires(css: str) -> str:
    return re.sub(r"/\*.*?\*/", "", css, flags=re.DOTALL)


def _adresses(css: str) -> list[str]:
    """Chaque adresse d'une feuille de style : `url()`, `@import "…"`, et toute chaîne qui en a la
    forme, comme `image-set()` les accepte."""
    formes = r"""url\(\s*["']?([^"')\s]+)|@import\s+["']([^"']+)|["']([^"']*//[^"']*)["']"""
    trouvees = re.findall(formes, _sans_commentaires(css), re.IGNORECASE)
    return [next(filter(None, groupes)) for groupes in trouvees]


def _adresses_fautives(css: str) -> list[str]:
    """Celles qui sortent du site, et celles dont le fichier n'y est pas."""
    completes = {adresse: urljoin(f"{ORIGINE}site.css", adresse) for adresse in _adresses(css)}
    return [
        adresse
        for adresse, complete in completes.items()
        if not complete.startswith(ORIGINE) or not (SITE / complete.removeprefix(ORIGINE)).is_file()
    ]


@pytest.mark.parametrize(
    "regle",
    [
        pytest.param("src: url(https://fonts.gstatic.com/l.woff2)", id="police"),
        pytest.param('src: URL( "//exemple.fr/l.woff2" )', id="sans-schema"),
        pytest.param("background: url('data:image/svg+xml,x')", id="data"),
        pytest.param('@import "https://exemple.fr/a.css";', id="import"),
        pytest.param("@import url(https://exemple.fr/a.css);", id="import-url"),
        pytest.param('background: image-set("https://exemple.fr/a.png" 1x)', id="image-set"),
        pytest.param("mask: url(/images/absente.svg)", id="fichier-absent"),
    ],
)
def test_le_garde_voit_chaque_adresse_fautive(regle: str) -> None:
    """Témoin : une feuille « sans tiers » serait peut-être une feuille mal lue."""
    assert _adresses_fautives(regle)
    assert _adresses_fautives(f"/* {regle} */") == []


def test_la_feuille_de_style_ne_charge_que_des_fichiers_du_site() -> None:
    css = _texte(FEUILLE)
    assert _adresses_fautives(css) == []
    chargees = {adresse.rsplit("/", 1)[-1] for adresse in _adresses(css)}
    fournies = {f.name for f in SITE.rglob("*") if f.suffix in {".woff2", ".svg"}}
    assert chargees == fournies, "un fichier du site que la feuille ne charge pas, ou l'inverse"


def _plages(css: str) -> dict[str, list[set[int]]]:
    """Par famille de police, les caractères que chacun de ses fichiers déclare."""
    plages: dict[str, list[set[int]]] = {}
    for bloc in re.findall(r"@font-face\s*\{(.*?)\}", _sans_commentaires(css), re.DOTALL):
        famille = re.search(r'font-family:\s*"([^"]+)"', bloc)
        declaree = re.search(r"unicode-range:([^;]+);", bloc)
        assert famille and declaree, f"une police sans nom ou sans plage : {bloc}"
        bornes = re.findall(r"U\+([0-9A-F]+)(?:-([0-9A-F]+))?", declaree[1])
        caracteres = {
            c for debut, fin in bornes for c in range(int(debut, 16), int(fin or debut, 16) + 1)
        }
        plages.setdefault(famille[1], []).append(caracteres)
    return plages


def _hors_de_la_police(texte: str, famille: str, css: str) -> set[str]:
    """Les caractères d'un texte qu'un fichier au moins de la police n'a pas, retours à la ligne et
    tabulations exceptés : le navigateur les rend en espaces."""
    communs = set.intersection(*_plages(css)[famille])
    return {c for c in texte if ord(c) not in communs} - set("\n\t")


def test_le_garde_voit_un_caractere_hors_de_la_police() -> None:
    """Témoin : la seconde graisse, plus courte, compte autant que la première."""
    css = "".join(
        f'@font-face {{ font-family: "T"; unicode-range: {plage}; }}'
        for plage in ("U+20-7E, U+E9", "U+20-7E")
    )
    assert _hors_de_la_police("été\n€", "T", css) == {"é", "€"}


@pour_chaque_page
def test_la_police_du_site_a_chaque_caractere_d_une_page(page: Path) -> None:
    """Un caractère absent se dessinerait dans la police du système, au milieu d'un mot."""
    lue = _Page(_texte(page))
    texte = "".join([*lue.textes, *lue.titres_de_colonne])
    assert _hors_de_la_police(texte, "Arpendo Texte", _texte(FEUILLE)) == set()


def test_la_police_du_site_a_chaque_caractere_des_messages() -> None:
    messages = re.findall(r'^  \w+: "([^"]+)",$', _texte(SITE / "suppression.js"), re.MULTILINE)
    assert len(messages) == 6, f"messages lus du script : {messages}"
    assert _hors_de_la_police("".join(messages), "Arpendo Texte", _texte(FEUILLE)) == set()


@pour_chaque_page
def test_la_police_du_nom_a_chaque_lettre_du_nom(page: Path) -> None:
    noms = re.findall(r'<p class="logotype">(.*?)</p>', _texte(page))
    assert noms == ["Arpendo"]
    assert _hors_de_la_police(noms[0], "Arpendo Nom", _texte(FEUILLE)) == set()


Jetons = dict[str, str]
"""Des jetons de couleur, par nom."""


def _jetons_de_la_spec(mode: str) -> Jetons:
    """Ceux de la spec UX §1.5, dans la table du mode « clair » ou « sombre »."""
    table = _texte(SPEC_UX).split(f"**Mode {mode}** — ", 1)[1].split("\n\n", 2)[1]
    return dict(re.findall(r"^\| `([\w-]+)` \| \**`(#\w{6})`", table, re.MULTILINE))


def _jetons_de_la_feuille(css: str) -> dict[str, Jetons]:
    """Ceux que la feuille pose sur `:root`, par mode : le premier bloc, puis celui de la nuit."""
    blocs = re.findall(r":root\s*\{(.*?)\}", _sans_commentaires(css), re.DOTALL)
    assert len(blocs) == 2, f"{len(blocs)} blocs `:root`, deux attendus : le jour, la nuit"
    return {
        mode: dict(re.findall(r"--([\w-]+):\s*(#\w+);", bloc))
        for mode, bloc in zip(("clair", "sombre"), blocs, strict=True)
    }


def _couleurs_hors_de_la_spec(css: str) -> list[str]:
    """Chaque jeton que la spec n'a pas à cette valeur, et chaque couleur hexadécimale écrite hors
    d'un jeton. Une couleur nommée ou en `rgb()` n'est pas vue."""
    faux = [
        f"{nom} ({mode}) : {valeur}"
        for mode, jetons in _jetons_de_la_feuille(css).items()
        for nom, valeur in sorted(jetons.items() - _jetons_de_la_spec(mode).items())
    ]
    sans_jetons = re.sub(r"--[\w-]+:\s*#\w+;", "", _sans_commentaires(css))
    return faux + re.findall(r"#[0-9a-fA-F]{3,8}\b(?=[^{}]*\})", sans_jetons)


@pytest.mark.parametrize(
    "faute",
    [
        pytest.param(("#FDFBF6;", "#FDFBF7;"), id="valeur-du-jour"),
        pytest.param(("#1A1E1A;", "#1A1E1B;"), id="valeur-de-la-nuit"),
        pytest.param(("--surface:", "--fond:"), id="nom-inconnu"),
        pytest.param(("var(--surface)", "#FFF"), id="couleur-sans-jeton"),
    ],
)
def test_le_garde_voit_une_couleur_hors_de_la_spec(faute: tuple[str, str]) -> None:
    juste = """:root { --surface: #FDFBF6; }
    @media (prefers-color-scheme: dark) { :root { --surface: #1A1E1A; } }
    body { background: var(--surface); }"""
    assert _couleurs_hors_de_la_spec(juste) == []
    assert _couleurs_hors_de_la_spec(juste.replace(*faute))


def test_chaque_couleur_de_la_feuille_est_un_jeton_de_la_spec() -> None:
    """Spec UX §1.5, dans les deux modes, et chaque jeton du jour a sa valeur de nuit."""
    css = _texte(FEUILLE)
    assert _couleurs_hors_de_la_spec(css) == []
    jetons = _jetons_de_la_feuille(css)
    assert jetons["clair"].keys() == jetons["sombre"].keys() != set()
    inutiles = {nom for nom in jetons["clair"] if f"var(--{nom})" not in css}
    assert inutiles == set(), "un jeton qui ne sert plus sort de la feuille"


@pytest.mark.parametrize("taille", ["petit", "grand"])
@pytest.mark.parametrize(("fichier", "mode"), [("jour", "clair"), ("nuit", "sombre")])
def test_le_signe_prend_ses_quatre_couleurs_dans_la_spec(
    taille: str, fichier: str, mode: str
) -> None:
    """Le fond de l'œuf, sa bande, l'anneau et l'hexagone (UX §1.5) ; le blanc est celui du masque,
    qui ne se peint pas."""
    svg = _texte(SITE / "images" / f"signe-{taille}-{fichier}.svg")
    spec = _jetons_de_la_spec(mode)
    attendues = [spec[jeton] for jeton in ("surface-dim", "band", "trame", "image")]
    assert re.findall(r"#[0-9A-F]{6}", svg) == attendues


@pytest.mark.parametrize(
    ("servie", "source"),
    [
        ("polices/Lato-OFL.txt", "documents/audit-visuel/directions/d/polices"),
        ("polices/Roboto-OFL.txt", "client/Assets/Arpendo/Client/Interface/Polices"),
        ("images/Phosphor-LICENSE.txt", "client/Assets/Arpendo/Client/Interface/Polices"),
    ],
)
def test_chaque_licence_est_servie_a_cote_de_ce_qu_elle_couvre(servie: str, source: str) -> None:
    """L'OFL (clause 2) et la licence MIT de Phosphor l'exigent de toute copie."""
    licence = SITE / servie
    assert _texte(licence) == _texte(RACINE / source / licence.name)
