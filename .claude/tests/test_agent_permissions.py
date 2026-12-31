"""Tests des règles de permission de l'agent (`.claude/settings.json`).

Porté de Portfolio (`.claude/tests/test_agent_permissions.py`, 2026-12-02) — le Boilerplate cite ce
fichier (`cycle-pr` Étape 7) sans le livrer —, adapté aux réglages d'Arpendo et étendu à ce que la
relecture de la PR #140 a mesuré.

Trois gardes, chacune ne tient que par une règle du harnais, jamais par une consigne :

- **`deny`** — la lecture de `.env` sous les formes que le hook RTK du poste substitue à `cat` et
  `grep` (`rtk read`, `rtk grep`), que la garde native `Read(.env)` ne reconnaît pas ; le
  force-push, que `.claude/rules/contraintes.md` interdit.
- **`ask`** — le merge d'une PR et `update-branch`, réservés au go humain, sous chaque outil qui
  peut les lancer (`Bash`, où RTK réécrit, et `PowerShell`, qu'il ne touche pas).
- **pas d'`allow`** — toute écriture qui sort du travail courant : push, redirection d'un remote,
  merge, fermeture ou suppression sur la forge, désactivation d'un workflow. Une liste `ask` ne
  ferme pas une classe — `gh pr -R <dépôt> merge` passait sous `gh pr *` sans apparier
  `gh pr merge *` — ; des `allow` par sous-commande la ferment : le reste demande.

Ce module émule l'appariement des règles — `*` vaut n'importe quel texte, y compris vide, et un
` *` final, seule étoile du motif, accepte aussi la commande nue (doc « Configure permissions »,
§ Wildcard patterns) — et épingle le dénombrement. Chaque affaiblissement se prouve sur un recueil
de formes fautives construites en mémoire (`FAULTY_SETTINGS`) : le fichier n'est jamais affaibli.
"""

import json
import re
from typing import Any, Literal

import pytest
from conftest import REPOSITORY_ROOT

SETTINGS = REPOSITORY_ROOT / ".claude" / "settings.json"

# Les formes que RTK produit pour `cat`, `head -N`, `tail -N` et `grep` sur `.env` (mesurées dans
# Portfolio le 2026-09-29 avec `rtk hook claude`), plus les variantes de citation et de glob.
LEAKING_COMMANDS = [
    "rtk read .env",
    "rtk read ./.env",
    "rtk read '.env'",
    'rtk read ".env"',
    "rtk read .env*",
    "rtk read .env --max-lines 5",
    "rtk read .env --tail-lines 5",
    "rtk grep SECRET_KEY .env",
    "rtk grep -n SECRET .env",
]

# Le collatéral **accepté** de `rtk read *.env*` et `rtk grep *.env*` : des lectures légitimes que
# le motif attrape aussi, faute d'une forme plus étroite qui ferme guillemets, globs et chemins
# absolus. L'outil Grep et `git grep` (non réécrit par RTK) restent libres pour ces cas. Une entrée
# qui cesserait d'être refusée signalerait un motif rétréci en silence.
ACCEPTED_COLLATERAL = [
    "rtk read .env.example",
    "rtk read infra/dev.env",
    'rtk grep -rn "os.environ" api',
]

# Le force-push sous les positions du drapeau que le `deny` du modèle capte.
FORCE_PUSHES = [
    "git push --force",
    "git push -f",
    "git push origin main --force",
    "git push origin main -f",
    "git push origin +main",
    "git push -uf origin main",
    "git push origin main -uf",
    "git push --force-with-lease origin main",
]

# Chaque outil et chaque forme qui peuvent lancer une commande : celle que Claude écrit, celle que
# RTK lui substitue, le passage brut par `rtk proxy`, et l'outil PowerShell que le hook RTK ne voit
# pas (son matcher ne vise que `Bash`).
CALL_FORMS = [("Bash", ""), ("Bash", "rtk "), ("Bash", "rtk proxy "), ("PowerShell", "")]

# Le merge d'une PR, et `update-branch`, qui réécrit la branche d'une PR ouverte — avec ou sans
# `--rebase`, avec ou sans argument.
GATED_COMMANDS = [
    "gh pr merge 54 --rebase --delete-branch",
    "gh pr update-branch",
    "gh pr update-branch --rebase",
    "gh pr update-branch 56",
    "gh pr update-branch 56 --rebase",
]
GATED_CALLS = [
    (tool, prefix + command) for command in GATED_COMMANDS for tool, prefix in CALL_FORMS
]

# Les écritures qu'aucun `allow` ne doit laisser passer sans invite — la classe relevée par la
# relecture de la PR #140, sous toutes les formes mesurées : push vers `main` ou en miroir,
# drapeaux groupés que le `deny` ne capte pas, remote redirigé, écriture de fichier par
# `git show`, merge et `update-branch` par `-R` avant la sous-commande, fermetures et suppressions
# sur la forge, workflow désactivé ou relancé.
UNPROMPTED_WRITES = [
    "git push",
    "git push origin HEAD:main",
    "git push -vf origin main",
    "git push --mirror",
    "git push --prune origin",
    "git remote set-url origin https://exemple.invalid/depot.git",
    "git show --output=api/src/x.py HEAD:api/src/x.py",
    "gh pr -R plecart/arpendo merge 140 --squash",
    "gh pr -R plecart/arpendo update-branch 140",
    "gh pr merge 140",
    "gh pr close 140",
    "gh pr reopen 140",
    "gh issue delete 12",
    "gh issue -R plecart/arpendo delete 12",
    "gh issue close 12",
    "gh issue transfer 12 plecart/autre",
    "gh label delete bug",
    "gh label edit bug --name autre",
    "gh run delete 1",
    "gh run cancel 1",
    "gh run rerun 1",
    "gh workflow disable ci.yml",
    "gh workflow run ci.yml",
]

# Le témoin de la classe : la lecture et les écritures de la pipeline elle-même partent sans
# invite — ni `ask`, ni `deny` ne les attrape.
ALLOWED_CALLS = [
    "gh pr view 140",
    "gh pr list",
    "gh pr create --draft --title x",
    "gh pr checks 140",
    "gh pr diff 140",
    "gh pr edit 140 --add-label enhancement",
    "gh pr ready 140",
    "gh pr comment 140 --body x",
    "gh pr status",
    "gh issue view 12",
    "gh issue list",
    "gh issue create --title x",
    "gh issue edit 12 --body x",
    "gh label list",
    "gh run view 1",
    "gh run list",
    "gh run watch 1",
    "gh workflow list",
    "gh repo view",
]

# Les scripts autorisés sans invite, chacun sous une forme unique : RTK ne réécrit pas `python …`.
# `merge-lot.py` est la seule voie de merge sans invite — un lot dans sa branche d'intégration, le
# trunk refusé par le script lui-même ; `porte-merge.py` ne fait que lire `gh` et `git`.
MERGE_LOT = "python .claude/skills/cycle-pr/scripts/merge-lot.py"
PORTE_MERGE = "python .claude/skills/cycle-pr/scripts/porte-merge.py"
ALLOWED_SCRIPT_CALLS = {
    "merge-lot": ("Bash", f"{MERGE_LOT} 118 {'a' * 40} feat/sessions-liees"),
    "porte-merge-trunk": ("Bash", f"{PORTE_MERGE} trunk 40963627023 main {'a' * 40}"),
    "porte-merge-conversation": ("Bash", f"{PORTE_MERGE} conversation 200 --releve"),
    "porte-merge-fiche": ("Bash", f"{PORTE_MERGE} fiche 200"),
}

# Ce que les entrées des scripts ne doivent pas autoriser en passant : un autre script du même
# dossier, Python en général, et un script appelé par un autre chemin.
SIBLING_SCRIPT = ("Bash", "python .claude/skills/cycle-pr/scripts/mutation.py . m.json")
NOT_ALLOWED_BY_THE_SCRIPT_RULES = [
    SIBLING_SCRIPT,
    ("Bash", "python -c print(1)"),
    ("Bash", f"python ./.claude/skills/cycle-pr/scripts/merge-lot.py 118 {'a' * 40} main"),
    ("Bash", "python ./.claude/skills/cycle-pr/scripts/porte-merge.py conversation 200"),
]

# Des commandes ordinaires, par outil, qu'aucun `deny` ni `ask` ne doit attraper.
HARMLESS_CALLS = [
    ("Bash", "rtk read README.md"),
    ("Bash", "rtk grep SECRET_KEY README.md"),
    ("Bash", "rtk read infra/docker-compose.yml"),
    ("Bash", "git push -u origin feat/x"),
    ("Bash", "git push origin main --follow-tags"),
    ("Bash", "rtk gh pr view 54"),
    ("Bash", "gh pr ready 54"),
    ("PowerShell", "gh pr view 54"),
]

Section = Literal["allow", "ask", "deny"]
RULE = re.compile(r"^(?P<tool>[A-Za-z]+)\((?P<pattern>.*)\)$")


def rule_patterns(
    section: Section, tool: str, settings: dict[str, Any] | None = None
) -> list[re.Pattern[str]]:
    """Les règles d'un outil dans une section de `permissions`, traduites en expressions régulières.

    Args:
        section: `allow`, `ask` ou `deny` — absente du fichier, elle vaut la liste vide.
        tool: le nom d'outil qui préfixe la règle (`Bash`, `PowerShell`…).
        settings: des réglages construits en mémoire ; à défaut, ceux du dépôt.

    Returns:
        Une expression par règle `<tool>(...)` de la section (`rule_regex`) — l'émulation de
        l'appariement documenté, pas l'appariement lui-même. Elle ne découpe pas les commandes
        composées (`;`, `&&`, `|`) : les listes de ce module ne contiennent que des formes simples.
    """
    loaded: dict[str, Any] = (
        json.loads(SETTINGS.read_text(encoding="utf-8")) if settings is None else settings
    )
    rules: list[str] = loaded["permissions"].get(section, [])
    return [
        rule_regex(match.group("pattern"))
        for rule in rules
        if (match := RULE.match(rule)) and match.group("tool") == tool
    ]


def rule_regex(pattern: str) -> re.Pattern[str]:
    """Le motif d'une règle en expression régulière : chaque `*` vaut n'importe quel texte, le
    reste se prend au pied de la lettre, et un ` *` final qui est la seule étoile du motif accepte
    aussi la commande nue (doc « Configure permissions », § Wildcard patterns)."""
    parts = pattern.split("*")
    if len(parts) == 2 and parts[0].endswith(" ") and not parts[1]:
        return re.compile(f"{re.escape(parts[0][:-1])}(?: .*)?")
    return re.compile(".*".join(re.escape(part) for part in parts))


def matches_a_rule(
    command: str, section: Section, tool: str = "Bash", settings: dict[str, Any] | None = None
) -> bool:
    """Vrai si une règle de la section, pour cet outil, apparie la commande entière."""
    return any(pattern.fullmatch(command) for pattern in rule_patterns(section, tool, settings))


def settings_with(old: str, new: str) -> dict[str, Any]:
    """Les réglages du dépôt, une règle remplacée en mémoire : le fichier n'est jamais affaibli."""
    text = SETTINGS.read_text(encoding="utf-8")
    assert text.count(old) == 1, f"« {old} » n'apparaît pas une seule fois dans les réglages"
    return json.loads(text.replace(old, new))


def update_branch_rule(tool: str, prefix: str) -> str:
    """L'entrée `ask` d'`update-branch` sous une forme d'appel (`CALL_FORMS`)."""
    return f'"{tool}({prefix}gh pr update-branch *)"'


# Le recueil des formes fautives : la règle remplacée, sa remplaçante, puis la section, l'outil et
# l'appel dont le verdict change, et ce verdict fautif.
FAULTY_SETTINGS: dict[str, tuple[str, str, Section, str, str, bool]] = {
    **{
        f"{tool}: {prefix}update-branch ramené à --rebase": (
            update_branch_rule(tool, prefix),
            update_branch_rule(tool, prefix).replace(" *)", " *--rebase*)"),
            "ask",
            tool,
            f"{prefix}gh pr update-branch 56",
            False,
        )
        for tool, prefix in CALL_FORMS
    },
    "porte-merge hors allow": (
        f'"Bash({PORTE_MERGE} *)"',
        '"Bash(retiré)"',
        "allow",
        "Bash",
        ALLOWED_SCRIPT_CALLS["porte-merge-trunk"][1],
        False,
    ),
    "porte-merge élargi au dossier": (
        "scripts/porte-merge.py *)",
        "scripts/*)",
        "allow",
        "Bash",
        SIBLING_SCRIPT[1],
        True,
    ),
    "merge hors ask": (
        '"Bash(gh pr merge *)"',
        '"Bash(retiré)"',
        "ask",
        "Bash",
        "gh pr merge 200",
        False,
    ),
    "gh pr rendu en bloc": (
        '"Bash(gh pr view *)"',
        '"Bash(gh pr *)"',
        "allow",
        "Bash",
        "gh pr -R plecart/arpendo merge 140 --squash",
        True,
    ),
    "gh issue rendu en bloc": (
        '"Bash(gh issue view *)"',
        '"Bash(gh issue *)"',
        "allow",
        "Bash",
        "gh issue delete 12",
        True,
    ),
    "gh run rendu en bloc": (
        '"Bash(gh run view *)"',
        '"Bash(gh run *)"',
        "allow",
        "Bash",
        "gh run delete 1",
        True,
    ),
    "git push autorisé": (
        '"Bash(git status)"',
        '"Bash(git status)", "Bash(git push *)"',
        "allow",
        "Bash",
        "git push origin HEAD:main",
        True,
    ),
}


@pytest.mark.parametrize("command", LEAKING_COMMANDS + ACCEPTED_COLLATERAL + FORCE_PUSHES)
def test_chaque_forme_a_refuser_tombe_sur_un_deny(command: str) -> None:
    """Un `deny` se lit avant tout `allow` : c'est la seule règle qui ferme ces formes."""
    assert matches_a_rule(command, "deny"), (
        f"« {command} » n'est arrêté par aucun `deny` — la garde a rétréci"
    )


@pytest.mark.parametrize(
    ("tool", "command"), GATED_CALLS, ids=[f"{t}: {c}" for t, c in GATED_CALLS]
)
def test_le_merge_ou_le_rebase_d_une_pr_demande_une_permission(tool: str, command: str) -> None:
    """« Jamais d'auto-merge » : le go humain est une invite du harnais, pas une consigne."""
    assert matches_a_rule(command, "ask", tool), (
        f"{tool} « {command} » ne tombe sur aucun `ask` — l'appel passerait sans go humain"
    )


@pytest.mark.parametrize("command", UNPROMPTED_WRITES)
def test_aucune_ecriture_hors_du_travail_courant_ne_part_sans_invite(command: str) -> None:
    """Un `allow` large ouvre toute sa classe, y compris les formes qu'aucun `ask` n'énumère : ces
    écritures ne tombent sur aucun `allow`, et redemandent donc une permission."""
    assert not matches_a_rule(command, "allow"), f"« {command} » part sans invite"


@pytest.mark.parametrize("command", ALLOWED_CALLS)
def test_la_lecture_et_les_ecritures_de_la_pipeline_partent_sans_invite(command: str) -> None:
    """Le témoin de la garde précédente : des `allow` par sous-commande laissent passer ce que la
    pipeline lance à chaque cycle."""
    assert matches_a_rule(command, "allow"), f"« {command} » n'est autorisé par aucun `allow`"
    assert not matches_a_rule(command, "ask"), f"« {command} » déclenche un `ask`"
    assert not matches_a_rule(command, "deny"), f"« {command} » est arrêté par un `deny`"


# Les règles d'appariement de la doc (§ Wildcard patterns), sur ses exemples : le motif, la
# commande, et si la règle l'apparie.
WILDCARD_FORMS = {
    "etoile-finale-et-arguments": ("git log *", "git log --oneline", True),
    "etoile-finale-et-commande-nue": ("ls *", "ls", True),
    "espace-avant-l-etoile-finale": ("ls *", "lsof", False),
    "etoile-finale-sans-espace": ("ls*", "lsof", True),
    "deux-etoiles-sans-commande-nue": ("* --help *", "npm --help", False),
    "deux-etoiles-et-argument": ("* --help *", "npm --help x", True),
    "deux-etoiles-consecutives": ("ls **", "ls", False),
}


@pytest.mark.parametrize(
    ("pattern", "command", "matched"), WILDCARD_FORMS.values(), ids=WILDCARD_FORMS.keys()
)
def test_l_emulation_suit_les_regles_d_appariement_documentees(
    pattern: str, command: str, matched: bool
) -> None:
    """Le témoin de l'émulation, des deux côtés."""
    assert bool(rule_regex(pattern).fullmatch(command)) is matched


@pytest.mark.parametrize(
    ("tool", "command"), HARMLESS_CALLS, ids=[f"{t}: {c}" for t, c in HARMLESS_CALLS]
)
def test_une_commande_ordinaire_ne_tombe_ni_sur_un_deny_ni_sur_un_ask(
    tool: str, command: str
) -> None:
    """Le témoin : une garde qui attrape tout n'attrape rien de particulier."""
    assert not matches_a_rule(command, "deny", tool), f"« {command} » est arrêté par un `deny`"
    assert not matches_a_rule(command, "ask", tool), f"« {command} » déclenche un `ask`"


@pytest.mark.parametrize(
    ("tool", "command"), ALLOWED_SCRIPT_CALLS.values(), ids=ALLOWED_SCRIPT_CALLS.keys()
)
def test_chaque_script_autorise_part_sans_invite(tool: str, command: str) -> None:
    """Le merge d'un lot dans sa branche d'intégration part par `merge-lot.py` seul, et
    `porte-merge.py`, qui lit, ne demande rien."""
    assert matches_a_rule(command, "allow", tool), f"« {command} » n'est autorisé par aucun `allow`"
    assert not matches_a_rule(command, "ask", tool), f"« {command} » déclenche un `ask`"
    assert not matches_a_rule(command, "deny", tool), f"« {command} » est arrêté par un `deny`"


SKILL_DIRECTORY = ("<répertoire de ce skill>", ".claude/skills/cycle-pr")
# Les portes de merge que la prose fait taper, `porte-merge.py` chaîné à `gh … merge` : une par
# fichier, relevées le 2026-12-02 dans les versions du Boilerplate.
PORTES_DE_MERGE = {
    "cycle-pr-etape-7": ".claude/skills/cycle-pr/SKILL.md",
    "hors-scope-etape-6": ".claude/skills/triage/hors-scope.md",
}
PORTE_DE_MERGE = re.compile(r"python \S*porte-merge\.py conversation <n> && gh [^`\n]*")


@pytest.mark.parametrize("fichier", PORTES_DE_MERGE.values(), ids=PORTES_DE_MERGE.keys())
def test_la_porte_de_merge_garde_l_invite_de_gh_pr_merge(fichier: str) -> None:
    """L'`allow` de `porte-merge.py` n'approuve pas le merge chaîné, qui reste en `ask` — « Deny and
    ask rules apply when any subcommand matches them » (doc « Configure permissions », § Compound
    commands). L'émulation ne découpant pas, le test découpe la porte sur `&&`."""
    texte = (REPOSITORY_ROOT / fichier).read_text(encoding="utf-8").replace(*SKILL_DIRECTORY)
    portes = PORTE_DE_MERGE.findall(texte)

    assert len(portes) == 1, f"`{fichier}` porte {len(portes)} portes de merge : {portes}"
    script, merge = portes[0].split(" && ")
    assert matches_a_rule(script, "allow"), f"« {script} » n'est autorisé par aucun `allow`"
    assert matches_a_rule(merge, "ask"), f"« {merge} » ne tombe sur aucun `ask`"


def test_le_script_de_merge_d_un_lot_ne_s_edite_pas_sans_le_mainteneur() -> None:
    """L'`allow` fait confiance au **contenu** du script : un `deny` `Edit` en ferme les outils
    d'édition. Le témoin : un fichier voisin du même dossier reste éditable."""
    assert matches_a_rule(f"/{MERGE_LOT.removeprefix('python ')}", "deny", "Edit")
    assert not matches_a_rule("/.claude/skills/cycle-pr/scripts/mutation.py", "deny", "Edit")


@pytest.mark.parametrize(
    ("tool", "command"),
    NOT_ALLOWED_BY_THE_SCRIPT_RULES,
    ids=[f"{t}: {c}" for t, c in NOT_ALLOWED_BY_THE_SCRIPT_RULES],
)
def test_l_autorisation_des_scripts_ne_couvre_qu_eux(tool: str, command: str) -> None:
    """Une règle élargie à `python *` ou au dossier entier autoriserait sans invite tout ce que
    Python peut lancer, `gh pr merge` compris."""
    assert not matches_a_rule(command, "allow", tool), f"« {command} » est autorisé sans invite"


@pytest.mark.parametrize(
    ("old", "new", "section", "tool", "command", "faulty"),
    FAULTY_SETTINGS.values(),
    ids=FAULTY_SETTINGS.keys(),
)
def test_chaque_forme_fautive_des_reglages_change_le_verdict_de_sa_garde(
    old: str, new: str, section: Section, tool: str, command: str, faulty: bool
) -> None:
    """Le rouge des gardes ci-dessus, vu en mémoire : sous la forme fautive, l'appel change de
    verdict ; sous les réglages du dépôt, le témoin, il garde le bon."""
    assert matches_a_rule(command, section, tool, settings_with(old, new)) is faulty
    assert matches_a_rule(command, section, tool) is not faulty
