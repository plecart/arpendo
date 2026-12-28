"""Assemble une direction en un seul fichier HTML autonome (audit visuel d'Arpendo).

Usage
    python assembler.py directions/a/source.html directions/a/direction.html

Dans la source, chaque {{data:chemin}} devient une adresse data: en base64, et chaque {{texte:chemin}} le
contenu du fichier. Les chemins partent du dossier de la source ; sinon, de la racine du dépôt.
Sort en erreur si un fichier manque, ou si le résultat appelle encore une ressource externe.
"""

import base64
import mimetypes
import re
import sys
from pathlib import Path

DEPOT = Path(__file__).resolve().parents[3]
TYPES = {".woff2": "font/woff2", ".ttf": "font/ttf", ".otf": "font/otf", ".svg": "image/svg+xml", ".webp": "image/webp"}
# Ce qui charge quelque chose ; un simple lien <a href="https://…"> ne charge rien.
EXTERNE = re.compile(r"""(?:<(?:script|img|iframe|source|image|use)\b[^>]*?(?:src|href)=["'](?!data:|#)|<link\b[^>]*?href=["'](?!data:)|url\(\s*["']?(?!data:|#|["']?data:)|@import)""", re.I)


def assembler(source: Path, sortie: Path) -> None:
    def trouver(chemin):
        for base in (source.parent, DEPOT):
            if (base / chemin).is_file():
                return base / chemin
        sys.exit(f"introuvable : {chemin}")

    def data(trouve):
        fichier = trouver(trouve[1].strip())
        genre = TYPES.get(fichier.suffix.lower()) or mimetypes.guess_type(fichier.name)[0] or "application/octet-stream"
        return f"data:{genre};base64,{base64.b64encode(fichier.read_bytes()).decode()}"

    page = source.read_text(encoding="utf-8")
    page = re.sub(r"\{\{texte:([^}]+)\}\}", lambda t: trouver(t[1].strip()).read_text(encoding="utf-8"), page)
    page = re.sub(r"\{\{data:([^}]+)\}\}", data, page)
    if externe := EXTERNE.search(page):
        sys.exit(f"ressource externe : {page[externe.start():externe.start() + 120]!r}")
    sortie.write_text(page, encoding="utf-8")
    print(f"{sortie} : {sortie.stat().st_size / 1e6:.1f} Mo")


if __name__ == "__main__":
    assembler(Path(sys.argv[1]).resolve(), Path(sys.argv[2]).resolve())
