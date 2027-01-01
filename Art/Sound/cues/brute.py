"""A very large man in an iron helmet, with footsteps you feel."""
from studio import *

takes(
    'Giant armoured brute, one deep chesty roar-grunt while striking, muffled inside an iron helmet, no words',
    'Giant man hurt, deep pained grunt, chesty, inside an iron helmet, no words',
    'Giant armoured brute dying, long deep groan, then heavy iron armour crashing onto stone',
    "Huge armoured man's voice, one short deep chest grunt as he swings a heavy weapon, muffled inside an iron helmet, realistic, no words",
    'Giant in full plate armour taking two slow heavy steps on stone, deep thuds, iron creak, large hall',
    begins=0.1,
    brutedie_a='bMSmU7RqI4037TVUbfEE', bruteeffort_b='MK1VroXqa2lybnky5Q1p', bruteeffort_c='0B5oyVZXASkTqXoS2x1J',
    bruteeffort_d='K6v9ZUMI7VJ3H5cV5wks', bruteeffort_e='fgr6SqTZzdzGGOjBStKT', brutehurt_a='Kf0Cm5kWPA6uycq6G6hw',
    giantstep_a='dZZrXL0Kwnw5lsqO99yN',
)

def brute(name, i, r, down=3.0): x = pitch(raw(name), -down + near(r, 0.7)); return mix((helm(x, (190, 430, 860), 0.5), 0, 0), (low(pitch(raw(name), -down - 7), 500), -7, 0))
@sound('brute_effort', 4, -18)   # a very large man
def _(i, r): return hall(fade(brute(pick(['bruteeffort_b', 'bruteeffort_c', 'bruteeffort_d', 'bruteeffort_e'], i), i, r), 0.3, 0.08), -20, 1.0)
@sound('brute_hurt', 3, -18)
def _(i, r): return hall(fade(brute(pick(['brutehurt_a', 'bruteeffort_d', 'brutehurt_a'], i), i, r, pick([2.5, 5, 4], i)), 0.35, 0.1), -19, 1.0)
@sound('brute_die', 1, -16)
def _(i, r): return hall(mix((fade(brute('brutedie_a', i, r, 2.5), 1.6, 0.3), 0, 0), (fade(pitch(raw('giantland_a'), 1), 0.3, 0.3), -2, 1.15), (fade(raw('break_a'), 0.3, 0.2), -10, 1.17)), -16, 1.5)
@sound('giant_step', 4, -19)     # the brute and the king on the move
def _(i, r): x = raw('giantstep_a'); k = pick([(0, 1.1), (1.68, 2.7)], i); return hall(mix((fade(pitch(piece(x, *k), near(r, 1.5) - (i // 2) * 1.5), 0.2, 0.15), 0, 0), (fade(raw('rattle_a'), 0.1, 0.1), -15, 0.02), (thump(44, 0.12), -4, 0)), -17, 1.0)
