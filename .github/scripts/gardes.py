"""Les deux gardes du dépôt, que le job `client` de la CI lance par `just` (ADR client-04, déc. 1).

Usage, depuis la racine du dépôt :

    python .github/scripts/gardes.py meta
    python .github/scripts/gardes.py taille <base>

- `meta` : tout fichier et tout dossier suivis sous `client/Assets/` ont leur `.meta`, et tout
  `.meta` a son fichier ou son dossier (ADR client-02, décision 4.10). Le contenu d'un dossier
  `.androidlib` est exempté : Unity n'y pose aucun `.meta`, seul le dossier a le sien (ADR
  client-06).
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


def exempte(chemin: PurePosixPath) -> bool:
    """Vrai pour ce qui vit dans un dossier `.androidlib`, à n'importe quelle profondeur."""
    return any(parent.name.endswith(ANDROIDLIB) for parent in chemin.parents)


def meta() -> str:
    suivis = [PurePosixPath(c) for c in entrees(git("ls-files", "-z", "--", str(ASSETS)))]
    if not suivis:
        raise Refus(f"aucun fichier suivi sous {ASSETS}/ : la garde ne voit rien")
    dossiers = {p for chemin in suivis for p in chemin.parents if ASSETS in p.parents}
    gardes = [c for c in suivis if not exempte(c)]
    metas = {str(c) for c in gardes if c.name.endswith(META)}
    fichiers = {str(c) for c in gardes if not c.name.endswith(META)}
    dossiers_gardes = {str(d) for d in dossiers if not exempte(d)}
    elements = fichiers | dossiers_gardes

    motifs = [f"{e} : sans .meta" for e in sorted(elements) if e + META not in metas]
    motifs += [
        f"{m} : orphelin, ni fichier ni dossier suivi"
        for m in sorted(metas)
        if m.removesuffix(META) not in elements
    ]
    if motifs:
        raise Refus("\n".join(motifs))
    return (
        f"meta : {len(fichiers)} fichiers et {len(dossiers_gardes)} dossiers suivis sous "
        f"{ASSETS}/ ont leur .meta ; {len(suivis) - len(gardes)} fichiers exemptés dans un "
        f"dossier {ANDROIDLIB}"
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
