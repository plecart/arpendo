"""Les huit durées d'une partie, chacune avec son verrou de vol (cadrage §4.2)."""

_MINUTE = 60
_HOUR = 60 * _MINUTE
_DAY = 24 * _HOUR

STEAL_COOLDOWN_BY_DURATION = {
    30 * _MINUTE: 180,
    1 * _HOUR: 180,
    2 * _HOUR: 180,
    4 * _HOUR: 180,
    1 * _DAY: 300,
    2 * _DAY: 300,
    7 * _DAY: 300,
    30 * _DAY: 300,
}
"""Durée → verrou, en secondes. « 1 mois » vaut 30 jours (décision 7 de #190)."""
