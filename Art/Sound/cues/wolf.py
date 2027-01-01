"""A snarl as it crouches and a bark as it leaps, so you hear when to slide."""
from studio import *

takes(
    'Large wolf, one short deep guttural snarl through bared teeth, close-mic, dry, no echo',
    'Large wolf lunging, one savage short bark-growl ending in a jaw snap, close-mic, dry, no echo',
    begins=0.2,
    snarl_a='opMWA1npTqjvP15PT2Nh', snarl_b='4sBnKFmMvoNPYPYvRV0Z', snarl_c='NYvctrWWxJBZRaUyJKjF',
    snarl_d='2OqJlCMwPHHszNFZA7rx', lunge_a='Shtg1quwsJxTHGL7oxY2', lunge_b='tfKu1OYU1Z9GxHdDvCzv',
    lunge_c='CE1OlZHrjb2GAinySA0q', lunge_d='0FXwKQGLrVdHJWSCt3sh',
)

def wolf(x, down): x = pitch(x, -down); return mix((drive(x, 2), 0, 0), (low(pitch(x, -7), 400), -6, 0), (high(drive(x, 4), 700), -9, 0))   # a bigger chest under it, and grit a phone can still play
@sound('wolf_snarl', 4, -20)     # it crouches
def _(i, r): return fade(wolf(raw(pick(['snarl_c', 'snarl_a', 'snarl_d', 'snarl_b'], i)), 1 + near(r, 0.6)), 0.34, 0.1)
@sound('wolf_bark', 4, -17)      # it leaps
def _(i, r): return fade(wolf(raw(pick(['lunge_b', 'lunge_c', 'lunge_d', 'lunge_a'], i)), 2.5 + near(r, 0.6)), 0.2, 0.06)
@sound('wolf_die', 3, -21)       # the same bark, choked
def _(i, r): return mix((fade(wolf(raw(pick(['lunge_d', 'lunge_a', 'lunge_c'], i)), 5.5 + near(r, 0.6)), 0.09, 0.05), 0, 0), (fade(low(wolf(raw(pick(['snarl_d', 'snarl_c', 'snarl_a'], i)), 4), 2200), 0.1, 0.1), -7, 0.07))
