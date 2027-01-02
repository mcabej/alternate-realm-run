"""Turns people who were recorded while they waited into clips of somebody who stands there, the way capture.py does it for a swordsman.

    blender -b --factory-startup --python Art/waits.py                makes every clip in WAITS and puts it in Art/Moves
    blender -b --factory-startup --python Art/waits.py -- at-ease     makes this one

The takes in Art/Captures are from the Carnegie Mellon motion capture database (mocap.cs.cmu.edu). A wait is a moment in which somebody settled into a stance and hardly
moved. He goes through it there and back, so it goes on and on without a seam, and all of it is his: his weight, his breath and the little he sways.
"""
import bpy, os, sys
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import capture
from capture import FPS, RATE, Rig, feet, retarget, stand, turn, unit, write

MARGIN = RATE // 2  # frames round the moment, for what is smoothed over time

# take, and from when to when he stands like that. lasts: seconds until he is back where he began. mirror: his left is his right
WAITS = {
    'at-ease': dict(take='40_10', start=47.75, end=49.05, lasts=4),
    'shouldered': dict(take='137_35', start=9.0, end=9.35, lasts=3.5),  # he had a mug in his hand
}


def facing(rig, G):
    """How far he has to be turned for his hips and his chest, between them, to face the front."""
    ahead = sum(turn(G[b] @ rig.rest[b].T, np.array([0., -1, 0])).mean(0) for b in ('pelvis', 'spine_03'))
    return -np.degrees(np.arctan2(ahead[0], -ahead[1]))


def wait(rig, take, start, end, lasts, mirror=False):
    first, last = int(start * RATE), int(end * RATE)
    part = slice(first - MARGIN, last + MARGIN + 1)
    yaw = facing(rig, {b: v[first:last] for b, v in retarget(rig, take, mirror=mirror)['G'].items()})
    took = retarget(rig, take, yaw, mirror)
    G, hips = {b: v[part] for b, v in took['G'].items()}, took['hips'][part]
    G, _ = feet(rig, G, hips)
    n = int(round(lasts * FPS))
    when = MARGIN + (last - first) * (.5 - .5 * np.cos(np.arange(n + 1) * 2 * np.pi / n))
    low = np.floor(when).astype(int)
    share = (when - low)[:, None]
    between = lambda v: v[low] * (1 - share) + v[low + 1] * share
    loop = {}
    for b, v in G.items():
        U, _, W = np.linalg.svd(between(v.reshape(len(v), 9)).reshape(-1, 3, 3))  # the nearest turn to what lies between two
        loop[b] = U @ W
    hips = between(hips)
    at = stand(rig, loop, hips)
    middle = ((at['ball_l'] + at['ball_r']) / 2).mean(0) * [1, 1, 0]
    apart = (at['ball_l'] - at['ball_r']).mean(0)
    print('#', take, 'feet %.2f m apart, %.2f of it aside' % (np.hypot(*apart[:2]), abs(apart[0])))
    return dict(G=loop, hips=hips - middle)


if __name__ == '__main__':
    rig = Rig()
    asked = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    for name in asked or WAITS:
        write(rig, name, wait(rig, **WAITS[name]))
