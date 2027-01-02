"""The traps of the stone hall. Each is heard as it strikes, and the boulder for as long as it rolls."""
from shared import *

takes('Huge stone boulder rolling steadily over a stone floor, deep heavy grinding rumble, constant, no impacts, dry', l_boulder='bUT9r3JRVba93eqFoqLN')
takes('Massive stone block shooting out of a wall and slamming to a stop, one short heavy stone impact with grit, dry, close-mic', ram_a='Ojv3gH9cWbzr5wgUEuQw')
takes('Row of iron spikes shooting up out of a stone floor trap all at once, one fast sharp metallic shing and clank, dry, close-mic', spikes_a='nMIDt4wJl70Lhbr8DIjr')
takes('Giant iron wrecking ball on a heavy chain swinging past once, deep slow whoosh of air with a chain creak, no impact, dry', ball_a='WSTfA5TInYKjdJRYuno4')

@sound('boulder_land', 2, -14)   # it drops in at the far end
def _(i, r): return hall(mix((fade(pitch(raw('slam_a'), pick([-3, -5], i)), 0.25, 0.25), 0, 0), (fade(pitch(raw('ram_a'), -4), 0.12, 0.12), -3, 0), (thump(38, 0.3, 2.4), 0, 0)), -10, 2.0, 3000)
@sound('ram_strike', 3, -15)
def _(i, r): return hall(mix((fade(pitch(raw('ram_a'), near(r, 1.5)), 0.12, 0.1), 0, 0), (fade(pitch(raw('hamplate_a'), -5 + near(r, 1)), 0.03, 0.06), -7, 0), (thump(50, 0.14), -2, 0)), -15, 1.4)
@sound('spikes_up', 3, -18)
def _(i, r): return hall(mix((fade(pitch(raw('spikes_a'), near(r, 1.5)), 0.14, 0.08), 0, 0), (thump(80, 0.05), -8, 0)), -18, 1.2)
@sound('ball_swing', 3, -18, peak=0.25)   # loudest as it goes through the middle
def _(i, r): x = raw('ball_a'); k = int(np.argmax(level(x, 20))); x = swell(x[max(0, k - int(0.35 * SR)):], 0.2); return hall(mix((fade(pitch(x, near(r, 1)), 0.5, 0.15), 0, 0), (fade(pitch(raw('chainup_a'), -6 + near(r, 1)), 0.2, 0.1), -14, 0.15)), -16, 1.4)

loop('boulder', -22, lambda x: high(x[int(3.5 * SR):], 45), mono=True, seconds=7)
