"""Hardly anything, and higher."""
from studio import *

@sound('twin_effort', 3, -25)
def _(i, r): return fade(pitch(high(raw(pick(['bladeeffort_e', 'bladeeffort_d', 'bladeeffort_b'], i)), 500), 2.5 + near(r, 1)), 0.08, 0.05)
@sound('twin_die', 2, -21)
def _(i, r): return mix((fade(pitch(raw('herohurt_a'), pick([-1, 1], i)), 0.2, 0.1), 0, 0), (fade(raw('bodyfall_a'), 0.5, 0.15), -5, 0.3), (fade(high(raw('parry_c'), 2500), 0.03, 0.1), -16, 0.62))
