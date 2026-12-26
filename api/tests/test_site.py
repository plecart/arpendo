"""Les pages d'`arpendo.fr`, `infra/site/` (#155) : ce qu'elles disent, ce qu'elles ne chargent pas.

Elles sont servies telles quelles par `caddy`, dont `test_compose_prod.py` garde les en-têtes. Ici,
les fichiers : rien en ligne ni de tiers dans le HTML (décisions 7 et 10) — pas même un style, que
la politique de la page de suppression n'autorise que pour le bouton de Google —, et les textes que
le mainteneur a validés au mot près (décisions 12 et 13). Les états de la page se jouent dans un
navigateur, au plan de test : aucune chaîne JavaScript dans le dépôt (décision 11).
"""

from html.parser import HTMLParser
from pathlib import Path

import pytest
from conftest import COMPOSE_PROD

SITE = COMPOSE_PROD.parent / "site"
"""Le répertoire que `caddy` monte en lecture seule et sert."""

SUPPRESSION = SITE / "suppression-du-compte.html"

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


@pytest.mark.parametrize(
    "source",
    [
        pytest.param("<script>alert(1)</script>", id="script"),
        pytest.param("<style>p{}</style>", id="style"),
        pytest.param('<p style="color:red">', id="attribut-style"),
        pytest.param('<body onload="x()">', id="gestionnaire"),
        pytest.param('<a href="JavaScript:x()">', id="lien-javascript"),
        pytest.param('<script src="https://accounts.google.com/gsi/client"></script>', id="script"),
        pytest.param('<img src="//exemple.fr/a.png">', id="image-sans-schema"),
        pytest.param('<link rel="stylesheet" href="https://fonts.exemple/r.css">', id="police"),
        pytest.param('<img srcset="/a.png 1x, https://exemple.fr/b.png 2x">', id="srcset"),
    ],
)
def test_le_lecteur_de_page_voit_chaque_forme_interdite(source: str) -> None:
    """Témoin : sans lui, une page « sans interdit » serait peut-être une page mal lue."""
    assert _Page(source).interdits


@pytest.mark.parametrize("page", sorted(SITE.glob("*.html")), ids=lambda page: page.name)
def test_une_page_n_a_rien_en_ligne_ni_de_tiers(page: Path) -> None:
    assert _Page(_texte(page)).interdits == []


def test_le_site_porte_la_page_de_suppression() -> None:
    """Témoin du paramétrage sur le dossier : la page y est, et ses fichiers avec elle."""
    noms = {fichier.name for fichier in SITE.iterdir()}
    assert {"suppression-du-compte.html", "suppression.js", "site.css"} <= noms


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
