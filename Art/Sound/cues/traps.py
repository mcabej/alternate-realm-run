"""The traps of the stone hall. Each is heard as it strikes, and the boulder for as long as it rolls."""
from shared import *

takes('Huge stone boulder rolling steadily over a stone floor, deep heavy grinding rumble, constant, no impacts, dry', l_boulder='bUT9r3JRVba93eqFoqLN')
takes('Massive stone block shooting out of a wall and slamming to a stop, one short heavy stone impact with grit, dry, close-mic', ram_a='Ojv3gH9cWbzr5wgUEuQw')
takes('Row of iron spikes shooting up out of a stone floor trap all at once, one fast sharp metallic shing and clank, dry, close-mic', spikes_a='nMIDt4wJl70Lhbr8DIjr')
takes('Giant iron wrecking ball on a heavy chain swinging past once, deep slow whoosh of air with a chain creak, no impact, dry', ball_a='WSTfA5TInYKjdJRYuno4')
takes('Volley of iron darts shooting out of holes in a stone wall one after another in quick succession, sharp mechanical snaps and fast thin whistling swishes, dry, close-mic', darts_a='0NoblGFvCgeNbPc6xj2j')
takes('Jet of fire bursting up out of an iron floor grate, hard sudden whoosh, then a fierce deep roar for a second that dies down, dry, close-mic', begins=0.2, fire_a='S1XFKELf71MiY8RPUdak')
takes('Heavy iron portcullis dropping fast on rattling chains and jolting to a halt on its ratchet, harsh iron rattle and one hard clank, no echo, dry', gatedrop_a='IDHuaDtl70zzl7xzHPjO')
takes('Massive iron portcullis slamming shut onto a stone floor, one single huge iron and stone impact, short ring, dry, close-mic', gateshut_a='m1A9YctLEjSsLGNLrher')
takes('Stone floor cracking and breaking away, one sharp deep crack, then big slabs of stone tumbling down into a deep pit, gritty, dry', crumble_a='wwp8GTkVjxSVE8VqnoMU')

@sound('boulder_land', 2, -14)   # it drops in at the far end
def _(i, r): return hall(mix((fade(pitch(raw('slam_a'), pick([-3, -5], i)), 0.25, 0.25), 0, 0), (fade(pitch(raw('ram_a'), -4), 0.12, 0.12), -3, 0), (thump(38, 0.3, 2.4), 0, 0)), -10, 2.0, 3000)
@sound('ram_strike', 3, -15)
def _(i, r): return hall(mix((fade(pitch(raw('ram_a'), near(r, 1.5)), 0.12, 0.1), 0, 0), (fade(pitch(raw('hamplate_a'), -5 + near(r, 1)), 0.03, 0.06), -7, 0), (thump(50, 0.14), -2, 0)), -15, 1.4)
@sound('spikes_up', 3, -18)
def _(i, r): return hall(mix((fade(pitch(raw('spikes_a'), near(r, 1.5)), 0.14, 0.08), 0, 0), (thump(80, 0.05), -8, 0)), -18, 1.2)
@sound('ball_swing', 3, -18, peak=0.25)   # loudest as it goes through the middle
def _(i, r): x = raw('ball_a'); k = int(np.argmax(level(x, 20))); x = swell(x[max(0, k - int(0.35 * SR)):], 0.2); return hall(mix((fade(pitch(x, near(r, 1)), 0.5, 0.15), 0, 0), (fade(pitch(raw('chainup_a'), -6 + near(r, 1)), 0.2, 0.1), -14, 0.15)), -16, 1.4)
@sound('darts_fly', 3, -19)   # one snap after another, for as long as they shoot
def _(i, r): return hall(mix(*((fade(pitch(raw('darts_a'), near(r, 3) + 1), 0.05, 0.05), -r.uniform(0, 7) - (0 if n else -2), n * 0.085 + r.uniform(0, 0.03)) for n in range(13)), (whoosh(r, 1.2, 0.3, 2600), -16, 0)), -18, 1.2)
@sound('fire_blows', 3, -15)
def _(i, r): return hall(mix((fade(pitch(raw('fire_a'), near(r, 1.5)), 0.55, 0.22), 0, 0), (swell(fade(pitch(raw('fire_a'), -4 + near(r, 1)), 0.6, 0.25), 0.2), -3, 0.22), (thump(46, 0.2), -4, 0.03)), -18, 1.4)
@sound('gate_drop', 2, -18)   # two jerks, and the ratchet catches it after each: at 0.22 and 0.62 seconds, like the Portcullis
def _(i, r):
    x = pitch(raw('gatedrop_a'), near(r, 1)); k = int(np.argmax(level(x, 20))) / SR; run = swell(piece(x, k - 0.22, k + 0.03), 0.06); catch = lambda: fade(pitch(raw('hamplate_a'), -4 + near(r, 1.5)), 0.04, 0.08)
    return hall(mix((run, -3, 0), (catch(), -4, 0.22), (run, -1, 0.40), (catch(), 0, 0.62), (fade(piece(x, k, k + 0.6), 0.1, 0.12), -5, 0.62)), -14, 1.6)
@sound('gate_shut', 2, -13)
def _(i, r): return hall(mix((fade(pitch(raw('gateshut_a'), near(r, 1) - i), 0.35, 0.2), 0, 0), (thump(44, 0.22), 0, 0)), -12, 2.0, 3400)
@sound('floor_falls', 3, -14)
def _(i, r): return hall(mix((fade(pitch(raw('crumble_a'), near(r, 1.5) - 1), 1.1, 0.4), 0, 0), (fade(pitch(raw('slam_a'), -4 + near(r, 1)), 0.2, 0.3), -6, 0.04), (thump(40, 0.25), -2, 0)), -12, 2.0, 3000)

loop('boulder', -22, lambda x: high(x[int(3.5 * SR):], 45), mono=True, seconds=7)
