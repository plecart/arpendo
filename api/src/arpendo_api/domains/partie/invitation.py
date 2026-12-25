"""Le code de partie (cadrage §6 ; spec UX §1.7) : le tirer, et normaliser celui qu'on saisit."""

import secrets

ALPHABET = "ACDEFHJKLMNPQRTUVWXY23456789"
"""Les 28 caractères d'un code : aucun ne se confond avec un autre, lu ou dicté."""

CODE_LENGTH = 6

_LETTERS = frozenset(ALPHABET)


def new_code() -> str:
    return "".join(secrets.choice(ALPHABET) for _ in range(CODE_LENGTH))


def normalize_code(entered: str) -> str:
    """Le code que donne une saisie, comme ``CodeDePartie.Normaliser`` côté client.

    Une majuscule de plusieurs lettres — « ﬁ » rend « FI » — n'est aucun caractère de l'alphabet :
    elle part entière.
    """
    kept = [upper for upper in map(str.upper, entered) if upper in _LETTERS]
    return "".join(kept[:CODE_LENGTH])
