"""The leader of the pack: the same throats as the wolves, slowed down until the chest behind them is the size of a horse's. He growls between attacks, so you hear him circle."""
from shared import *

# The words these four were made with were not kept, so these only say what they are
takes('Very large wolf growling, one long deep rumbling threatening growl, close-mic, dry, no echo',
    begins=0.1, growl_a='TqtTFkmpbgS5NGNhMl1T', growl_b='v96Pn1dlhPxj9bD36fiR', growl_c='4iiFAX5aM757ORQqUfFR', growl_d='Nqohdp2nEMaYNNwpN0L1')

def alpha(name, r, down): x = pitch(raw(name), -down + near(r, 0.5)); return mix((drive(x, 2.2), 0, 0), (drive(low(pitch(x, -12), 380), 2.5), -4, 0.008), (band(drive(x, 5), 600, 3200), -10, 0))   # an octave under it for the chest, and grit a phone can still play
def jaws(r, i): return mix((high(raw(pick(['bones_a'], i))[:int(0.09 * SR)], 900), -6, 0), (thump(70, 0.05), -4, 0), (fade(raw('cloth_a'), 0.03, 0.04), -8, 0))
@sound('alpha_effort', 4, -17)     # he bites, rears or leaps
def _(i, r): return hall(fade(alpha(pick(['lunge_b', 'lunge_c', 'lunge_d', 'lunge_a'], i), r, 5.5), 0.42, 0.12), -17, 1.3, 2600)
@sound('alpha_hurt', 3, -17)
def _(i, r): return hall(fade(alpha(pick(['snarl_c', 'snarl_a', 'snarl_d'], i), r, 4.5), 0.5, 0.14), -17, 1.3, 2600)
@sound('alpha_roar', 2, -12)       # he comes for you, and again at each third of his health
def _(i, r): a, b = pick([('growl_a', 'lunge_b'), ('growl_c', 'lunge_d')], i); return hall(mix((swell(fade(alpha(a, r, 5), 1.5, 0.4), 0.45), 0, 0), (fade(alpha(b, r, 8), 0.9, 0.3), 1, 0.42), (fade(alpha('snarl_a', r, 9), 0.9, 0.35), -3, 0.5), (thump(38, 0.5), -5, 0.42)), -11, 2.4, 3000)
@sound('alpha_growl', 3, -24)
def _(i, r): return hall(fade(alpha(pick(['growl_b', 'growl_d', 'growl_a'], i), r, 5), 1.5, 0.35), -18, 1.2, 2400)
@sound('alpha_die', 1, -13)
def _(i, r): return hall(mix((fade(alpha('lunge_a', r, 6), 0.5, 0.2), 0, 0), (fade(low(alpha('growl_c', r, 8), 1800), 1.3, 0.6), -2, 0.45), (fade(raw('bodyfall_a'), 0.3, 0.3), 0, 1.05), (thump(40, 0.4), -1, 1.05), (raw('embers_a'), -14, 1.5)), -12, 2.4, 2800)
@sound('alpha_land', 2, -13)       # out of the air onto the spot you stood on: a body, not armour
def _(i, r): return hall(mix((pitch(raw('bodyfall_a'), -7), 0, 0), (fade(pitch(raw('slam_a'), near(r, 1)), 0.25, 0.3), -3, 0), (thump(37, 0.45, 2.4), 2, 0), (fade(alpha(pick(['snarl_d', 'snarl_b'], i), r, 7), 0.25, 0.1), -8, 0.02)), -14, 2.0)
@sound('alpha_step', 4, -24)       # a paw as broad as your chest, and the claws on it
def _(i, r): return mix((fade(low(pitch(raw('land_a'), -6 + near(r, 1)), 900), 0.07, 0.06), 0, 0), (thump(58 + near(r, 4), 0.06), -3, 0), (high(fade(raw('land_a'), 0.03, 0.02), 2500), -12, 0))
@sound('wind_alpha', 4, -16, peak=0.30)      # his jaws: air drawn past a big head, and they snap shut as the bite lands
def _(i, r): return hall(mix((whoosh(r, 0.52, 0.30, 620 * 2 ** (near(r, 2) / 12)), 0, 0), (whoosh(r, 0.44, 0.30, 1700), -9, 0), (swell(fade(alpha(pick(['snarl_b', 'snarl_c', 'snarl_a', 'snarl_d'], i), r, 6), 0.26, 0.04), 0.24), -11, 0.02), (jaws(r, i), -5, 0.29)), -20, 1.0)
