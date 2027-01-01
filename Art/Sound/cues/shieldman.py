"""Bones and his shield. He is a skeleton."""
from studio import *

takes(
    'Undead skeleton collapsing, dry bones shattering and scattering on stone, short hollow rasp',
    bones_a='dknNBFdFGFfkQwY4e2nb',
)

@sound('bones', 3, -20)          # the shieldman is a skeleton
def _(i, r): return fade(pitch(raw('bones_a'), pick([0, 2, -2], i)), 0.3, 0.12)
