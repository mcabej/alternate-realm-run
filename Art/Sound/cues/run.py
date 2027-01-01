"""What happens on a run, in any realm."""
from studio import *

takes(
    'Body dissolving into fine ash and embers, soft airy crackle, delicate fading shimmer, no melody',
    'Arcane power absorbed into the body, low glassy surge settling into a warm hum, short',
    'Large low bronze temple bell struck once softly, dark warm tone, long decay',
    'Dark cinematic low brass and string hit with sub boom, one single hit, long tail, large hall',
    'Healing warmth, soft low swell of breath and bowed glass rising gently, short, no melody',
    'Large steel saw blade spinning steadily, low metallic grinding whirr, constant',
    'Deep magical portal humming steadily, slow churning low energy, airy, constant, no melody',
    bell_a='Arg6wBOAPynQGnGqciyw', embers_a='6mCSh6T6CAqeeDRyDzeR', hit_a='AQgpAzLrxG30owefpC3k',
    l_saw='t2ik47Gsl2BxcWDt6kZN', l_portal='pneSlSkzBrNNmx0FE8zM',
)
takes(
    'Pulled through a magical portal, deep reversed swell into a low boom, air sucked away',
    begins=0.02,
    portal_a='zVHqhHW9LQNzmTbWwxrS',
)

@sound('portal', 2, -17, peak=0.90)         # through a veil, and into the gate. It pulls, then lets go at 0.9
def _(i, r): x = raw('portal_a'); k = int(np.argmax(level(x, 20))); x = x[max(0, k - int(0.9 * SR)):]; return hall(mix((swell(pitch(x, pick([0, 2], i)), 0.5), 0, 0), (thump(40, 0.4), 0, 0.9 / 2 ** (pick([0, 2], i) / 12)), (whoosh(r, 1.3, 0.85, 1100), -9, 0)), -12, 2.0, 3000)
@sound('power', 2, -19)
def _(i, r): x = raw('portal_a'); k = int(np.argmax(level(x, 20))); pull = swell(x[max(0, k - int(0.42 * SR)):k + int(0.1 * SR)], 0.4); return hall(mix((pull, -2, 0), (fade(pitch(raw('taiko_a'), pick([-4, -5], i)), 0.1, 0.15), 0, 0.42), (fade(raw('embers_a'), 0.7, 0.25), -9, 0.36), (fade(pitch(raw('ring_a'), -9), 0.1, 0.25), -15, 0.42)), -13, 1.8)
@sound('life', 1, -20)
def _(i, r): beat = lambda q: fade(low(pitch(raw('taiko_a'), q), 500), 0.05, 0.1); return hall(mix((beat(-7), 0, 0), (beat(-9), -3, 0.24), (fade(raw('bell_a'), 0.3, 0.45), -9, 0.24), (fade(raw('embers_a'), 0.6, 0.3), -14, 0.2)), -12, 1.8)
@sound('fight', 2, -14)          # they stop you
def _(i, r): return hall(mix((fade(raw('hit_a'), 0.5, 0.35), 0, 0), (fade(pitch(raw('taiko_a'), pick([-3, -5], i)), 0.2, 0.2), -2, 0), (fade(raw('draw_a'), 0.3, 0.1), -10, 0.05)), -14, 1.8)
@sound('chain_lost', 1, -28)
def _(i, r): return fade(low(pitch(raw('chainup_a'), -5), 2200), 0.25, 0.1)

loop('saw', -26, lambda x: high(x, 120), mono=True)
loop('portal', -28, lambda x: high(x, 35))
