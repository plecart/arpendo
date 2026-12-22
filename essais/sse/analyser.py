"""Imprime, seuil par seuil, ce qu'un fichier de mesures du prototype 1 (ADR `client-05`) établit.

    python essais/sse/analyser.py <fichier de mesures>

Le format est celui de `README.md`, « Le fichier de mesures ». L'outil mesure, il ne juge pas :
chaque ligne porte la valeur, son unité et son seuil éventuel, le verdict va au plan de test de la
PR. Le TLS se relève à part (`openssl s_client`, `README.md`) ; les fins de flux et les 401 se
comptent ici, mais se lisent avec le journal du serveur, seul à savoir quelles fermetures il a
commandées (`exp`, révocation, redémarrage).
"""

import math
import sys
from collections import Counter

ARITE = {
    "evenement": 3,
    "battement": 0,
    "ouverture": 0,
    "connecte": 0,
    "fin": 1,
    "morte": 1,
    "pause": 0,
    "reprise": 0,
    "rattrape": 1,
    "jeton": 1,
    "refus401": 0,
    "memoire": 1,
    "images": 1,
    "envoi": 1,
}
"""Le nombre de champs qui suivent `t_ms;<type>`, par type."""

PREMIERE_MINUTE_MS = 60_000
"""La mémoire se compare après la première minute : le démarrage n'est pas un régime stable."""

Mesures = dict[str, list[tuple[float, list[float | None]]]]
"""Par type, chaque enregistrement : son `t_ms`, puis ses champs — None pour un champ vide."""


def lire(chemin: str) -> tuple[Mesures, int]:
    """Les enregistrements du fichier, par type, et le nombre de lignes illisibles écartées."""
    mesures: Mesures = {genre: [] for genre in ARITE}
    illisibles = 0
    with open(chemin, encoding="utf-8-sig") as fichier:
        for brute in fichier:
            if not brute.strip():
                continue
            champs = brute.strip().split(";")
            if len(champs) < 2 or ARITE.get(champs[1]) != len(champs) - 2:
                illisibles += 1
                continue
            try:
                valeurs = [nombre(champ) if champ else None for champ in champs[2:]]
                mesures[champs[1]].append((nombre(champs[0]), valeurs))
            except ValueError:
                illisibles += 1
    return mesures, illisibles


def nombre(champ: str) -> float:
    """Le champ en flottant fini ; `ValueError` sinon — `float` accepterait `nan` et `inf`."""
    valeur = float(champ)
    if not math.isfinite(valeur):
        raise ValueError(champ)
    return valeur


def colonne(mesures: Mesures, genre: str, rang: int = 0) -> list[float]:
    """Les valeurs non vides du champ `rang` des enregistrements de type `genre`."""
    return [v for _, valeurs in mesures[genre] if (v := valeurs[rang]) is not None]


def latences_de_livraison(mesures: Mesures) -> tuple[list[float], list[float]]:
    """Les latences des événements livrés en direct, puis celles des rattrapés.

    Rattrapé : émis (`t_ms - latence_ms`) avant la dernière `ouverture` qui précède sa réception.
    Sans ouverture connue, un événement compte en direct, donc face au seuil.
    """
    ouvertures = [t for t, _ in mesures["ouverture"]]
    direct: list[float] = []
    rattrapes: list[float] = []
    for t, (_, latence, _) in mesures["evenement"]:
        if latence is None:
            continue
        ouverture = max((o for o in ouvertures if o <= t), default=-math.inf)
        (direct if t - latence >= ouverture else rattrapes).append(latence)
    return direct, rattrapes


def centile(valeurs: list[float], q: float) -> float | None:
    """Le centile `q` au rang le plus proche — une valeur mesurée, jamais interpolée —, ou None."""
    return sorted(valeurs)[math.ceil(q * len(valeurs)) - 1] if valeurs else None


def ligne(critere: str, valeur: float | int | str | None, unite: str, seuil: str) -> str:
    """Une ligne du rapport ; « — » quand le fichier ne porte aucune mesure."""
    if valeur is None:
        texte = "—"
    elif isinstance(valeur, float):
        texte = f"{valeur:.2f}"
    else:
        texte = str(valeur)
    return f"{critere:<38} {texte:>10} {unite:<7} seuil : {seuil}"


def rapport(mesures: Mesures) -> list[str]:
    """Une ligne par seuil calculable, puis les comptes que seul le journal du serveur départage."""
    direct, rattrapes = latences_de_livraison(mesures)
    couts = colonne(mesures, "evenement", 2)
    images = colonne(mesures, "images")
    mortes = colonne(mesures, "morte")
    rattrapages = colonne(mesures, "rattrape")
    recus = Counter(int(i) for i in colonne(mesures, "evenement"))
    # Perdu : un id manquant entre le premier et le dernier reçus, ou envoyé et jamais reçu.
    attendus = set(range(min(recus), max(recus) + 1)) if recus else set()
    attendus |= {int(i) for i in colonne(mesures, "envoi")}
    perdus = len(attendus - recus.keys())
    doublons = sum(1 for n in recus.values() if n > 1)
    debut = min((t for enregistrements in mesures.values() for t, _ in enregistrements), default=0)
    memoire = [v[0] for t, v in mesures["memoire"] if t >= debut + PREMIERE_MINUTE_MS and v[0]]
    ecart = 100 * (memoire[-1] - memoire[0]) / memoire[0] if memoire else None
    fins = Counter(int(code) for code in colonne(mesures, "fin"))
    forces = sum(1 for force in colonne(mesures, "jeton") if force)
    return [
        ligne("Livraison, latence p95", centile(direct, 0.95), "ms", "< 1000"),
        ligne(
            "Livraison, latence des rattrapés (max)",
            max(rattrapes, default=None),
            "ms",
            f"aucun ; {len(rattrapes)} rattrapé(s), {len(direct)} en direct",
        ),
        ligne("Livraison, images par seconde (min)", min(images, default=None), "img/s", ">= 30"),
        ligne(
            "Connexion longue, fins de flux",
            sum(fins.values()),
            "",
            "0 imprévue sur 60 min (codes : "
            + (", ".join(f"{code} × {n}" for code, n in sorted(fins.items())) or "aucun")
            + ") ; à trier avec le journal du serveur",
        ),
        ligne("Connexion morte, détection (max)", max(mortes, default=None), "ms", "< 45000"),
        ligne("Reprise, événements perdus", perdus if recus else None, "", "0"),
        ligne("Reprise, appliqués deux fois", doublons if recus else None, "", "0"),
        ligne("Arrière-plan, rattrapage (max)", max(rattrapages, default=None), "ms", "< 3000"),
        ligne("Coût par événement, p95", centile(couts, 0.95), "ms", "< 1"),
        ligne("Coût par événement, max", max(couts, default=None), "ms", "< 1"),
        ligne("Coût, mémoire (dernière vs première)", ecart, "%", "± 5, après la 1re minute"),
        ligne(
            "401, refus puis jetons forcés",
            f"{len(mesures['refus401'])} / {forces}",
            "",
            f"chaque refus suivi d'un jeton forcé ; {len(mesures['jeton'])} jetons en tout",
        ),
        ligne("TLS", "relevé à part", "", "poignée TLS 1.2 acceptée — README, openssl s_client"),
    ]


def main() -> None:
    """Lit le fichier nommé en argument et imprime le rapport en UTF-8."""
    if len(sys.argv) != 2:
        sys.exit(f"usage : python {sys.argv[0]} <fichier de mesures>")
    sys.stdout.reconfigure(encoding="utf-8")
    mesures, illisibles = lire(sys.argv[1])
    for texte in rapport(mesures):
        print(texte)
    print(f"{illisibles} ligne(s) illisible(s) écartée(s)")


if __name__ == "__main__":
    main()
