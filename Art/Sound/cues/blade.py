"""A knight behind a closed visor: sharp breaths."""
from shared import *

takes('Knight inside a steel helmet dying, short choked groan, muffled metallic resonance, no words', begins=0.12, bladedie_a='GhhP6Nf0WinSsYiht8IT')

@sound('blade_effort', 4, -21)   # a knight behind a closed visor
def _(i, r): return fade(helm(pitch(raw(pick(['bladeeffort_b', 'bladeeffort_c', 'bladeeffort_d', 'bladeeffort_e'], i)), -2 + near(r, 0.8)), (420, 980, 1900)), 0.16, 0.06)
@sound('blade_die', 3, -20)
def _(i, r): return mix((fade(helm(pitch(raw(pick(['bladedie_a', 'gruntdie_a', 'bladedie_a'], i)), pick([-1, -2, -3], i)), (420, 980, 1900)), 0.5, 0.15), 0, 0), (fade(raw('bodyfall_a'), 0.5, 0.15), -5, 0.35), (fade(raw('rattle_a'), 0.3, 0.15), -14, 0.36))
