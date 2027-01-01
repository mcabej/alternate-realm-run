"""Plate, and running feet as he charges."""
from studio import *

takes(
    'Heavy armoured knight charging on foot, fast iron boots and rattling plate getting closer',
    charge_a='rhukGgTUL1rB9If86pHd',
)

@sound('charge', 2, -19)         # the lancer runs at you
def _(i, r): x = raw('charge_a'); a = 1.45 if i == 0 else 1.1; x = piece(x, a, a + 1.25); t = np.linspace(0, 1, len(x)); return pitch(x, 2 - i) [:int(1.2 * SR)] * np.resize((0.25 + 0.75 * t ** 1.5), int(1.2 * SR))[:len(pitch(x, 2 - i)[:int(1.2 * SR)])]
