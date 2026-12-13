"""Les deux gardes du dépôt, que le job `client` de la CI lance par `just` (ADR client-04, déc. 1).

Usage, depuis la racine du dépôt :

    python .github/scripts/gardes.py meta
    python .github/scripts/gardes.py taille <base>

- `meta` : tout fichier et tout dossier suivis sous `client/Assets/` ont leur `.meta`, et tout
  `.meta` a son fichier ou son dossier (ADR client-02, décision 4.10). Deux exemptions :
  - ce qu'Unity n'importe pas, d'après « Hidden assets » de
    https://docs.unity.com/en-us/engine/6000.3/manual/get-started/project-configuration/special-folders.md
    (lu le 14 décembre 2026) : un fichier ou un dossier dont le nom commence par `.` — sauf sous
    `StreamingAssets/`, que la page n'admet qu'à la racine d'`Assets/` —, finit par `~` ou vaut
    `cvs` (la page dit « named `cvs` » : la casse ignorée ici est non vérifiée), un fichier en
    `.tmp` (comparé avec casse), et tout ce que contient un dossier ignoré. Un `.meta` d'un
    élément ignoré est un orphelin. Un dossier qu'Unity importe garde son `.meta`
    même si tout son contenu est ignoré : il existe dans chaque clone. L'attribut « caché » du
    système de fichiers, que la page cite aussi, n'est pas dans git ;
  - le contenu d'un dossier `.androidlib` : Unity n'y pose aucun `.meta`, seul le dossier a le sien
    (ADR client-06) ; un `.meta` suivi à l'intérieur est donc un refus.
- `taille` : aucun fichier ajouté ou modifié depuis `<base>` ne dépasse 2 Mio (ADR client-01,
  décision 5). La comparaison part de l'ancêtre commun de `<base>` et de `HEAD`.

La population vient de git — l'index, les arbres des commits —, jamais de l'arbre de travail : un
fichier que git ne suit pas, dont le jeton Mapbox du poste, n'y entre pas. Une garde qui ne voit
rien refuse : un vert sur une population vide ne prouverait rien.
"""

import io
import subprocess
import sys
from pathlib import PurePosixPath

ASSETS = PurePosixPath("client/Assets")
STREAMING_ASSETS = ASSETS / "StreamingAssets"
META = ".meta"
ANDROIDLIB = ".androidlib"
SEUIL_MIO = 2
SEUIL = SEUIL_MIO * 1024 * 1024


class Refus(Exception):
    """Une garde qui échoue, avec un motif par ligne."""


def git(*args: str) -> str:
    """La sortie de git ; son échec, motif de git compris, est un refus d'une ligne."""
    fini = subprocess.run(["git", *args], capture_output=True, text=True, encoding="utf-8")
    if fini.returncode:
        raise Refus(f"git {args[0]} : {' '.join(fini.stderr.split())}")
    return fini.stdout


def entrees(sortie: str) -> list[str]:
    """Les entrées d'une sortie `-z` de git, séparées par des NUL."""
    return [entree for entree in sortie.split("\0") if entree]


def dans_androidlib(chemin: PurePosixPath) -> bool:
    """Vrai pour ce qui vit dans un dossier `.androidlib`, à n'importe quelle profondeur."""
    return any(parent.name.endswith(ANDROIDLIB) for parent in chemin.parents)


def nom_ignore(nom: str, point_permis: bool) -> bool:
    """Vrai pour un nom de fichier ou de dossier qu'Unity n'importe pas (docstring du module)."""
    return (nom.startswith(".") and not point_permis) or nom.endswith("~") or nom.lower() == "cvs"


def importe(chemin: PurePosixPath, *, dossier: bool) -> bool:
    """Faux pour ce qu'Unity n'importe pas : un nom ignoré sur le chemin, ou un fichier `.tmp`."""
    point_permis = STREAMING_ASSETS in chemin.parents
    noms = [chemin.name, *(p.name for p in chemin.parents if ASSETS in p.parents)]
    if any(nom_ignore(nom, point_permis) for nom in noms):
        return False
    return dossier or chemin.suffix != ".tmp"


def meta() -> str:
    suivis = [PurePosixPath(c) for c in entrees(git("ls-files", "-z", "--", str(ASSETS)))]
    dossiers = {p for chemin in suivis for p in chemin.parents if ASSETS in p.parents}
    gardes = [c for c in suivis if not dans_androidlib(c)]
    metas = {str(c) for c in gardes if c.name.endswith(META)}
    fichiers = [c for c in gardes if not c.name.endswith(META)]
    dossiers_gardes = [d for d in dossiers if not dans_androidlib(d)]
    fichiers_importes = {str(c) for c in fichiers if importe(c, dossier=False)}
    dossiers_importes = {str(d) for d in dossiers_gardes if importe(d, dossier=True)}
    elements = fichiers_importes | dossiers_importes

    motifs = [
        f"{c} : .meta dans un dossier {ANDROIDLIB}, où Unity n'en pose pas"
        for c in sorted(suivis)
        if dans_androidlib(c) and c.name.endswith(META)
    ]
    motifs += [f"{e} : sans .meta" for e in sorted(elements) if e + META not in metas]
    motifs += [
        f"{m} : orphelin, ni fichier ni dossier suivi qu'Unity importe"
        for m in sorted(metas)
        if m.removesuffix(META) not in elements
    ]
    if motifs:
        raise Refus("\n".join(motifs))
    if not elements:
        raise Refus(f"aucun fichier suivi sous {ASSETS}/ qu'Unity importe : la garde ne voit rien")
    return (
        f"meta : {len(fichiers_importes)} fichiers et {len(dossiers_importes)} dossiers suivis "
        f"sous {ASSETS}/ ont leur .meta ; {len(fichiers) - len(fichiers_importes)} fichiers et "
        f"{len(dossiers_gardes) - len(dossiers_importes)} dossiers exemptés qu'Unity n'importe "
        f"pas ; {len(suivis) - len(gardes)} fichiers exemptés dans un dossier {ANDROIDLIB}"
    )


def taille(base: str) -> str:
    depart = git("merge-base", base, "HEAD").strip()
    if depart == git("rev-parse", "HEAD").strip():
        raise Refus(f"HEAD est déjà dans {base} : rien à comparer, la garde ne verrait rien")
    ajoutes = set(entrees(git("diff", "--name-only", "-z", "--diff-filter=d", depart, "HEAD")))
    tailles = {}
    for ligne in entrees(git("ls-tree", "-r", "-l", "-z", "HEAD")):
        description, chemin = ligne.split("\t", 1)
        _, sorte, _, octets = description.split()
        if chemin in ajoutes and sorte == "blob":
            tailles[chemin] = int(octets)
    motifs = [
        f"{chemin} : {octets} octets, au-delà de {SEUIL_MIO} Mio "
        f"({SEUIL_MIO} * 1024 * 1024 = {SEUIL} octets)"
        for chemin, octets in sorted(tailles.items())
        if octets > SEUIL
    ]
    if motifs:
        raise Refus("\n".join(motifs))
    return (
        f"taille : {len(tailles)} fichiers ajoutés ou modifiés depuis {base}, "
        f"aucun au-delà de {SEUIL_MIO} Mio"
    )


GARDES = {"meta": meta, "taille": taille}


def main(args: list[str]) -> int:
    if not args or args[0] not in GARDES:
        print(__doc__, file=sys.stderr)
        return 2
    try:
        print(GARDES[args[0]](*args[1:]))
    except Refus as refus:
        print(refus, file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    # Sur un poste en cp1252, Python écrit un tube dans cet encodage : les motifs accentués
    # arriveraient illisibles. Même geste que les scripts de `.claude/skills/cycle-pr/scripts/`.
    for flux in (sys.stdout, sys.stderr):
        if isinstance(flux, io.TextIOWrapper):
            flux.reconfigure(encoding="utf-8")
    sys.exit(main(sys.argv[1:]))
