"""Les pages d'`arpendo.fr`, `infra/site/` (#155, #223) : ce qu'elles disent et ne chargent pas.

Elles sont servies telles quelles par `caddy`, dont `test_compose_prod.py` garde les en-têtes. Ici,
les fichiers : rien en ligne ni de tiers dans le HTML (#155, décisions 7 et 10) — pas même un style,
que la politique de la page de suppression n'autorise que pour le bouton de Google —, les textes de
cette page que le mainteneur a validés au mot près (#155, décisions 12 et 13), et ce que la
politique de confidentialité et les conditions d'utilisation doivent dire, source par source. Les
états de la page de suppression se jouent dans un navigateur, au plan de test : aucune chaîne
JavaScript dans le dépôt (#155, décision 11).
"""

import re
from html.parser import HTMLParser
from pathlib import Path

import pytest
from conftest import COMPOSE_PROD, RACINE

from arpendo_api.domains.compte.purge import RETENTION

SITE = COMPOSE_PROD.parent / "site"
"""Le répertoire que `caddy` monte en lecture seule et sert."""

SUPPRESSION = SITE / "suppression-du-compte.html"
CONFIDENTIALITE = SITE / "confidentialite.html"
CGU = SITE / "cgu.html"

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


@pytest.mark.parametrize("page", sorted(SITE.glob("*.html")), ids=lambda page: page.name)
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
        "Bannissement",
        "Ce que nous garantissons, et ce que nous ne garantissons pas",
        "Changement de ces conditions",
        "Droit applicable",
    ]


def test_les_conditions_portent_leurs_liens_et_eux_seuls() -> None:
    """Dans l'ordre de la page : l'éditeur, les autres joueurs, le signalement, le bannissement."""
    contact = "mailto:arpendo.game@gmail.com"
    assert _Page(_texte(CGU)).liens == [
        contact,
        "/confidentialite",
        "/confidentialite",
        contact,
        contact,
        "/suppression-du-compte",
    ]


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
