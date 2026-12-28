"""Assemble rapport.md : le texte de la session, puis les tableaux que chaque direction tient dans ses notes.

Usage
    python rapport.py      # lit rapport-1.md, rapport-2.md, rapport-3.md et directions/*/notes.md
"""

import re
import sys
from pathlib import Path

ICI = Path(__file__).resolve().parent
AUDIT = ICI.parent
NOMS = {"a": "Relevé, la carte dépliée", "b": "Emprise", "c": "Plateau", "d": "Maquette", "e": "Balisage", "f": "Tirage"}
SECTIONS = [("transgress", "Règles transgressées"), ("amender", "Paragraphes à amender"), ("issues", "Issues touchées")]


def sections(notes):
    return re.findall(r"^## (.+?)\n(.*?)(?=^## |\Z)", notes, flags=re.S | re.M)


def annexe(direction):
    notes = (AUDIT / "directions" / direction / "notes.md").read_text(encoding="utf-8")
    parties = [f"### Direction {direction} : {NOMS[direction]}\n\nNotes complètes : [directions/{direction}/notes.md](directions/{direction}/notes.md)."]
    for mot, titre in SECTIONS:
        corps = next((c for t, c in sections(notes) if mot in t.lower()), None)
        if corps is None and mot == "issues" and "**issues ouvertes touchées" in notes.lower():
            continue  # données à la fin de la section des amendements
        if corps is None:
            sys.exit(f"{direction} : section « {mot} » introuvable")
        parties.append(f"**{titre}**\n\n" + re.sub(r"^#{1,4} (.+)$", r"*\1*", corps.strip(), flags=re.M))
    return "\n\n".join(parties)


un, deux, trois = ((ICI / f"rapport-{n}.md").read_text(encoding="utf-8").strip() for n in (1, 2, 3))
recommandation, directions = deux.split("\n@@COUPE@@\n")
texte = un.replace("@@RECOMMANDATION@@", recommandation.strip())
texte += "\n\n" + directions.strip() + "\n\n" + trois + "\n\n## Le détail par direction\n\nCes tableaux viennent des notes de chaque auteur.\n\n"
texte += "\n\n".join(annexe(d) for d in NOMS) + "\n"
(AUDIT / "rapport.md").write_text(texte, encoding="utf-8", newline="\n")
print(f"rapport.md : {len(texte.splitlines())} lignes, {len(texte) // 1000} k signes")
