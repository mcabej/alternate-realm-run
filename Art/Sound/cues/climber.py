"""A hiss as it leaps, a rasp when it is cut."""
from studio import *

takes(
    'Small feral goblin-like creature, one short raspy hiss, dry, close-mic',
    'Small feral creature killed, short raspy choked squeal, dry',
    miniondie_a='eh8JyXg4nVs79mpUE4ne', minionhiss_a='NUknKPbarVI6KMjQHegT',
)

@sound('minion_die', 3, -23)
def _(i, r): x = raw('miniondie_a'); v = pitch(piece(x, *pick([(0, 0.42), (0.78, 1.3), (0, 0.42)], i)), pick([-5, -4, -6.5], i)); return fade(mix((low(drive(v, 3), 3200), 0, 0), (pitch(raw('minionhiss_a'), pick([-1, 1, -2], i))[:int(0.4 * SR)], -5, 0)), 0.24, 0.07)
@sound('minion_hiss', 2, -27)
def _(i, r): return fade(pitch(raw('minionhiss_a'), pick([1, 3], i)), 0.35, 0.12)
