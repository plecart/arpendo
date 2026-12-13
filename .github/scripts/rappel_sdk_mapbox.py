"""Le rappel mensuel du remplacement du SDK Mapbox pour Unity, que lance le workflow
`rappel-sdk-mapbox` (issue #156, décision 4 ; ADR client-01, décision 8).

Usage, depuis la racine du dépôt, `GH_TOKEN` posé (la CLI `gh` fait les appels à GitHub) :

    python .github/scripts/rappel_sdk_mapbox.py [--aujourdhui AAAA-MM-JJ] [--a-blanc]

Les conditions de Mapbox (§2.9.2) veulent un SDK publié dans les 12 derniers mois. Le script lit
l'étiquette du SDK dans `client/Packages/manifest.json`, la date de publication de cette étiquette
sur GitHub, et ouvre l'issue de montée de version à 90 jours de l'échéance — publication plus douze
mois. Une montée de version déplace l'échéance sans retouche du script ni du workflow. Une issue au
même titre, ouverte ou fermée, empêche toute réouverture : le rappel ne se double ni ne revient.

`--a-blanc` calcule et imprime l'état, sans rien écrire. Sortie 0 sur « rien » ou après une
ouverture relue ; 1 sur toute erreur, avec son motif sur une ligne.
"""

import argparse
import io
import json
import subprocess
import sys
from datetime import UTC, date, datetime
from pathlib import Path

DEPOT_SDK = "mapbox/mapbox-unity-sdk"
PAQUET = "com.mapbox.sdk"
MANIFESTE = Path(__file__).resolve().parents[2] / "client" / "Packages" / "manifest.json"
JOURS_AVANT_ECHEANCE = 90
LABELS = ("needs-triage", "enhancement")


class Echec(Exception):
    """Une erreur du rappel, avec son motif sur une ligne."""


def etiquette(manifeste: dict) -> str:
    url = manifeste.get("dependencies", {}).get(PAQUET)
    nom = url.partition("#")[2] if isinstance(url, str) else ""
    if not nom:
        raise ValueError(f"{PAQUET} : ni entrée ni étiquette (`url#étiquette`) dans le manifeste")
    return nom


def echeance(publication: date) -> date:
    try:
        return publication.replace(year=publication.year + 1)
    except ValueError:  # un 29 février : l'année suivante n'en a pas
        return publication.replace(year=publication.year + 1, day=28)


def decision(aujourdhui: date, echeance: date, titres_existants: set[str], titre: str) -> str:
    if titre in titres_existants:
        return "rien"
    if (echeance - aujourdhui).days <= JOURS_AVANT_ECHEANCE:
        return "ouvrir"
    return "rien"


def titre_de(etiquette: str, echeance: date) -> str:
    return f"Remplacer le SDK Mapbox pour Unity {etiquette} avant le {echeance.isoformat()}"


def corps_de(etiquette: str, publication: date, echeance: date) -> str:
    return f"""\
Le SDK Mapbox pour Unity `{etiquette}` a été publié le {publication.isoformat()}. Il doit être \
remplacé avant le {echeance.isoformat()}, douze mois après sa publication.

**Source.** Conditions Mapbox §2.9.2 : « le SDK doit avoir été publié dans les 12 derniers mois ». \
ADR `client-01`, décision 8.

**Ce qu'une montée change, ensemble** (ADR `client-01`, décision 7) :

- l'étiquette de `{PAQUET}` dans `client/Packages/manifest.json` ;
- le commit attendu dans `client/Packages/packages-lock.json` ;
- l'expression des `versionDefines` des asmdefs `Arpendo.Editeur` et `Arpendo.Carte`.

Elle rejoue l'essai 1 sur téléphone avant de passer.

*Ouverte par le workflow `rappel-sdk-mapbox`.*"""


def relecture(titre: str, corps: str, issue: dict) -> None:
    """Refuse l'issue relue qui n'est pas celle qu'on a écrite : titre, labels, longueur du corps.

    La forge peut rendre les fins de ligne en CRLF et ajouter ou retirer un saut de ligne final : la
    longueur se compare sur le texte normalisé.
    """
    lu = issue["body"].replace("\r\n", "\n").strip()
    labels = {label["name"] for label in issue["labels"]}
    if issue["title"] != titre:
        raise Echec(f"relecture : titre « {issue['title']} » au lieu de « {titre} »")
    if labels != set(LABELS):
        raise Echec(f"relecture : labels {sorted(labels)} au lieu de {sorted(LABELS)}")
    if len(lu) != len(corps.strip()):
        raise Echec(f"relecture : corps de {len(lu)} caractères au lieu de {len(corps.strip())}")


def gh(*args: str, entree: str | None = None) -> subprocess.CompletedProcess[str]:
    return subprocess.run(
        ["gh", *args], input=entree, capture_output=True, text=True, encoding="utf-8"
    )


def motif(fini: subprocess.CompletedProcess[str]) -> str:
    """L'échec d'un appel de `gh`, sur une ligne."""
    return f"{' '.join(fini.args[1:3])} : {' '.join(fini.stderr.split())}"


def gh_ok(*args: str, entree: str | None = None) -> str:
    fini = gh(*args, entree=entree)
    if fini.returncode:
        raise Echec(motif(fini))
    return fini.stdout


def publication(etiquette: str) -> date:
    """La date de la release de l'étiquette ; à défaut (404), celle du commit étiqueté."""
    release = gh("api", f"repos/{DEPOT_SDK}/releases/tags/{etiquette}")
    if release.returncode == 0:
        horodatage = json.loads(release.stdout)["published_at"]
    elif "HTTP 404" in release.stderr:
        commit = json.loads(gh_ok("api", f"repos/{DEPOT_SDK}/commits/{etiquette}"))
        horodatage = commit["commit"]["committer"]["date"]
    else:
        raise Echec(motif(release))
    return date.fromisoformat(horodatage[:10])


def titres_des_issues(titre: str) -> set[str]:
    """Les titres des issues ouvertes et fermées que la recherche approche ; l'égalité tranche."""
    sortie = gh_ok(
        *("issue", "list", "--state", "all", "--search", f"{titre} in:title"),
        *("--json", "title", "--limit", "100"),
    )
    return {issue["title"] for issue in json.loads(sortie)}


def ouvrir(titre: str, corps: str) -> str:
    """Ouvre l'issue, la relit, et rend son adresse."""
    labels = [argument for label in LABELS for argument in ("--label", label)]
    sortie = gh_ok("issue", "create", "--title", titre, "--body-file", "-", *labels, entree=corps)
    adresse = sortie.strip().splitlines()[-1]
    numero = adresse.rsplit("/", 1)[-1]
    relue = json.loads(gh_ok("issue", "view", numero, "--json", "title,body,labels"))
    relecture(titre, corps, relue)
    return adresse


def main(args: list[str]) -> int:
    analyseur = argparse.ArgumentParser(description="Rappel du remplacement du SDK Mapbox.")
    analyseur.add_argument("--aujourdhui", help="AAAA-MM-JJ ; par défaut, la date UTC du jour")
    analyseur.add_argument("--a-blanc", action="store_true", help="n'écrit rien")
    options = analyseur.parse_args(args)
    try:
        aujourdhui = (
            date.fromisoformat(options.aujourdhui)
            if options.aujourdhui
            else datetime.now(UTC).date()
        )
        nom = etiquette(json.loads(MANIFESTE.read_text(encoding="utf-8")))
        publiee = publication(nom)
        limite = echeance(publiee)
        titre = titre_de(nom, limite)
        verdict = decision(aujourdhui, limite, titres_des_issues(titre), titre)
        if options.a_blanc:
            print(f"etiquette : {nom}")
            print(f"publication : {publiee.isoformat()}")
            print(f"echeance : {limite.isoformat()}")
            print(f"jours restants : {(limite - aujourdhui).days}")
            print(f"decision : {verdict}")
        elif verdict == "ouvrir":
            print(f"ouverte : {ouvrir(titre, corps_de(nom, publiee, limite))}")
        else:
            print(f"rien : {nom}, échéance du {limite.isoformat()}")
    except (Echec, ValueError, OSError, KeyError, TypeError) as erreur:
        print(f"rappel-sdk-mapbox : {erreur}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    # Sur un poste en cp1252, Python écrit un tube dans cet encodage : les motifs accentués
    # arriveraient illisibles. Même geste que `gardes.py`.
    for flux in (sys.stdout, sys.stderr):
        if isinstance(flux, io.TextIOWrapper):
            flux.reconfigure(encoding="utf-8")
    sys.exit(main(sys.argv[1:]))
