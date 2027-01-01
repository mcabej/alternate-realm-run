"""Bones and his shield. He is a skeleton."""
from shared import *

@sound('bones', 3, -20)          # the shieldman is a skeleton
def _(i, r): return fade(pitch(raw('bones_a'), pick([0, 2, -2], i)), 0.3, 0.12)
