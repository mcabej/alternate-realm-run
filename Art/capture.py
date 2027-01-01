"""Turns a recorded swordsman into clips for the game, the way a studio does: capture, retarget, clean up round the weapon, cut into moves.

    blender -b --factory-startup --python Art/capture.py                  makes every clip in CLIPS and puts it in Art/Moves
    blender -b --factory-startup --python Art/capture.py -- -cuts 02_07   lists the cuts in a take: when, how fast and which way

The takes in Art/Captures are from the Carnegie Mellon motion capture database (mocap.cs.cmu.edu), a person with a sword at 120 frames a second.
He held it with his left hand under the guard, so everything is read in a mirror and comes out right-handed.

What happens to a take:
1. Every bone of the clips' skeleton turns as far from its T-pose as the performer's does. Hips, back, shoulders, legs: all of it is his.
2. The sword is worked out as a thing of its own. Its hilt runs from the one palm to the other, which is steadier than either hand.
3. Both hands go on that hilt by the arms, elbows on the side where his were. How the hilt is rolled is what bends both wrists least and lets the
   edge lead the cut.
4. Feet that are down stand flat on the floor, and he stays on his spot: where somebody goes is up to the game.
"""
import bpy, os, sys, math
import numpy as np
from mathutils import Matrix, Quaternion, Vector

here = os.path.dirname(os.path.abspath(__file__))
args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
UNIT, RATE, FPS = .056, 120, 24
APART, SLANT = .14, math.radians(16)   # between his hands on the hilt, and how the hilt crosses a palm: see Art/Cast/hand.py
FLIP = np.diag([-1., 1, 1])
SIDES = ('_l', '_r')
FROM = dict(pelvis='Hips', spine_01='LowerBack', spine_02='Spine', spine_03='Spine1', neck_01='Neck', head='Head', clavicle='Shoulder', upperarm='Arm', lowerarm='ForeArm', hand='Hand', thigh='UpLeg', calf='Leg', foot='Foot', ball='ToeBase')
NEXT = dict(upperarm='lowerarm', lowerarm='hand', thigh='calf', calf='foot', foot='ball')


def unit(v): return v / np.maximum(1e-9, np.linalg.norm(v, axis=-1, keepdims=True))
def dot(a, b): return (a * b).sum(-1, keepdims=True)
def turn(R, v): return np.einsum('...ij,...j->...i', R, v)
def about(axis, angle):  # Rodrigues, for many at a time
    axis = unit(np.asarray(axis, float)); angle = np.asarray(angle, float)[..., None, None]; x, y, z = axis[..., 0], axis[..., 1], axis[..., 2]; o = np.zeros_like(x)
    K = np.stack([np.stack([o, -z, y], -1), np.stack([z, o, -x], -1), np.stack([-y, x, o], -1)], -2); return np.eye(3) + np.sin(angle) * K + (1 - np.cos(angle)) * (K @ K)
def swing(a, b):  # the shortest turn from a to b
    a, b = np.broadcast_arrays(unit(a), unit(b)); c = np.cross(a, b); n = np.linalg.norm(c, axis=-1); axis = np.where(n[..., None] > 1e-7, c, np.broadcast_to([1., 0, 0], c.shape)); return about(axis, np.arctan2(n, (a * b).sum(-1)))
def frame(z, y):  # a turn whose z is exactly z
    z = unit(z); x = unit(np.cross(y, z)); return np.stack([x, np.cross(z, x), z], -1)
def smooth(v, seconds, rate=RATE):
    s = seconds * rate
    if s < .3: return v
    r = int(3 * s) + 1; k = np.exp(-.5 * (np.arange(-r, r + 1) / s) ** 2); k /= k.sum(); p = np.pad(v, [(r, r)] + [(0, 0)] * (v.ndim - 1), 'edge'); return np.apply_along_axis(lambda c: np.convolve(c, k, 'valid'), 0, p)


# ---------- The take ----------
def read(take):
    """Where every joint is and how it is turned, for each frame. Frame 0 is a T-pose. Z is up, he faces -Y, metres, in a mirror."""
    joints, stack, chans = [], [], 0; lines = iter(open(os.path.join(here, 'Captures', take + '.bvh')))
    for line in lines:
        w = line.split()
        if not w: continue
        if w[0] in ('ROOT', 'JOINT'): joints.append(dict(name=w[1], parent=stack[-1] if stack else -1)); stack.append(len(joints) - 1)
        elif w[0] == 'End': stack.append(None)
        elif w[0] == 'OFFSET' and stack[-1] is not None: joints[stack[-1]]['at'] = np.array(w[1:4], float)
        elif w[0] == 'CHANNELS': joints[stack[-1]].update(chans=w[2:], first=chans); chans += int(w[1])
        elif w[0] == '}': stack.pop()
        elif w[0] == 'MOTION': break
    next(lines); next(lines); data = np.array([l.split() for l in lines if l.strip()], float); n = len(data); P, R = {}, {}; order = []
    for j in joints:
        r = np.broadcast_to(np.eye(3), (n, 3, 3)); p = np.broadcast_to(j['at'], (n, 3)).copy()
        for k, c in enumerate(j['chans']):
            v = data[:, j['first'] + k]
            if 'position' in c: p[:, 'XYZ'.index(c[0])] = v if j['parent'] < 0 else v + j['at']['XYZ'.index(c[0])] * (0 if abs(v).max() > 0 else 1)
            else: r = r @ about(np.eye(3)['XYZ'.index(c[0])], np.radians(v))
        up = joints[j['parent']]['name'] if j['parent'] >= 0 else None
        if up: P[j['name']] = P[up] + turn(R[up], p); R[j['name']] = R[up] @ r
        else: P[j['name']] = p; R[j['name']] = r
    C = np.array([[1., 0, 0], [0, 0, -1], [0, 1, 0]]); other = lambda x: x.replace('Left', '~').replace('Right', 'Left').replace('~', 'Right')  # Y up to Z up, and then the mirror
    return {other(k): turn(FLIP @ C, v) * UNIT for k, v in P.items()}, {other(k): FLIP @ C @ v @ C.T @ FLIP for k, v in R.items()}


class Rig:
    """The clips' own skeleton, out of one of them."""
    def __init__(self):
        bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=os.path.join(here, 'Moves', 'sprint.glb')); self.o = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
        for o in list(bpy.data.objects):
            if o is not self.o: bpy.data.objects.remove(o)
        self.o.animation_data_clear(); W = self.o.matrix_world; self.at = {b.name: np.array(W @ b.head_local) for b in self.o.data.bones}; self.rest = {b.name: np.array((W @ b.matrix_local).to_3x3().normalized()) for b in self.o.data.bones}
    def far(self, a, b): return float(np.linalg.norm(self.at[a] - self.at[b]))


def reach(a, pole, c, up, low):
    """Where an elbow or knee goes, for the end of the limb to be at c. Also gives how far it could get."""
    way = c - a; n = np.linalg.norm(way, axis=-1, keepdims=True); d = way / n; n = np.clip(n, abs(up - low) + .01, (up + low) * .995); pole = unit(pole - d * dot(pole, d)); along = (n * n + up * up - low * low) / (2 * n); return a + d * along + pole * np.sqrt(np.maximum(0, up * up - along * along)), a + d * n


def retarget(rig, take, yaw=0.):
    """The whole take on the clips' skeleton: for every bone its turn in the world, and where the pelvis and the sword are."""
    P, R = read(take); Y = about([0., 0, 1], np.radians(yaw)); P = {k: turn(Y, v) if 1 else v for k, v in P.items()}; n = len(P['Hips'])
    # the T-pose itself is not turned
    T = {k: R[k][0] for k in R}; TP = {k: turn(Y.T, P[k][0]) for k in P}; R = {k: Y @ v for k, v in R.items()}; rest, at = rig.rest, rig.at; G = {}
    for b in rest:
        side = b[-2:] if b[-2:] in SIDES else ''; base = b[:-2] if side else b
        if base not in FROM: continue
        s = {'_l': 'Left', '_r': 'Right', '': ''}[side] + FROM[base]; fix = np.eye(3)
        if base in NEXT: a, c = s, {'_l': 'Left', '_r': 'Right'}[side] + FROM[NEXT[base]]; fix = swing(at[NEXT[base] + side] - at[b], TP[c] - TP[a]) if base != 'foot' else fix
        G[b] = R[s] @ T[s].T @ fix @ rest[b]
    leg = (rig.far('thigh_l', 'calf_l') + rig.far('calf_l', 'foot_l')) / (np.linalg.norm(TP['LeftUpLeg'] - TP['LeftLeg']) + np.linalg.norm(TP['LeftLeg'] - TP['LeftFoot'])); hips = P['Hips'] * leg; hips[:, 2] += at['pelvis'][2] - TP['Hips'][2] * leg - .0
    return dict(P=P, T=TP, G=G, hips=hips, n=n, leg=leg)


def stand(rig, G, hips):
    """Where every bone is, going down the skeleton."""
    at = {'pelvis': hips}; parent = {b.name: b.parent.name for b in rig.o.data.bones if b.parent}
    for b in G:
        if b != 'pelvis': up = parent[b]; at[b] = at[up] + turn(G[up] @ rig.rest[up].T, rig.at[b] - rig.at[up])
    return at


def bends(rig, hand, fore, s):
    """How far a wrist is bent, in degrees: to the thumb's side and to the palm. s is 1 for his left hand, -1 for his right."""
    rel = np.swapaxes(fore, -1, -2) @ hand; out = turn(rel, np.broadcast_to([s, 0., 0], rel.shape[:-1])); return np.degrees(np.arctan2(-out[..., 1], np.abs(out[..., 0]).clip(.05))) , np.degrees(np.arctan2(-out[..., 2], np.hypot(out[..., 0], out[..., 1])))


def prop(rig, m, a, b):
    """Where his sword goes in frames a to b of a take: the middle of the hilt and which way the blade points, for somebody as big as the clips' skeleton."""
    sl = slice(a, b); P = {k: v[sl] for k, v in m['P'].items()}; G = {k: v[sl].copy() for k, v in m['G'].items()}; hips = m['hips'][sl].copy(); T = m['T']; at = stand(rig, G, hips); palm = {}
    # Where the hilt is in each hand. The joints are in the middle of the wrist, markers and all, and the hilt is under the palm. Measured with his straight
    # practice cuts at the start of 02_07: with these the blade goes up and down right in front of him and his fists stay as far apart
    for s, side in (('Left', '_l'), ('Right', '_r')): w = P[s + 'Hand']; palm[s] = w + unit(P[s + 'HandIndex1'] - w) * .1 + turn(G['hand' + side] @ rig.rest['hand' + side].T, np.broadcast_to([0, .03 if s == 'Left' else -.03, -.09], w.shape))
    way = unit(smooth(unit(palm['Right'] - palm['Left']), .012)); mid = smooth((palm['Right'] + palm['Left']) / 2, .008)
    arm = (rig.far('upperarm_r', 'lowerarm_r') + rig.far('lowerarm_r', 'hand_r') + .08) / (np.linalg.norm(T['RightArm'] - T['RightForeArm']) + np.linalg.norm(T['RightForeArm'] - T['RightHand']) + .075)
    elbows = {side: P[name + 'ForeArm'] - (P[name + 'Arm'] + P[name + 'Hand']) / 2 for side, name in (('_l', 'Left'), ('_r', 'Right'))}
    return G, hips, (at['upperarm_l'] + at['upperarm_r']) / 2 + (mid - (P['LeftArm'] + P['RightArm']) / 2) * arm, way, elbows


def hold(rig, G, hips, hilt, way, elbows, rate=RATE, round=False):
    """Both hands on a hilt, by the arms. round: it is a loop, and the end has to meet the start."""
    n = len(hips); D = {k: G[k] @ rig.rest[k].T for k in G}; at = stand(rig, G, hips); v = np.gradient(hilt + way * .95, 1 / rate, axis=0); v -= way * dot(v, way); speed = np.linalg.norm(v, axis=-1); up, low = rig.far('upperarm_r', 'lowerarm_r'), rig.far('lowerarm_r', 'hand_r'); flat = np.broadcast_to
    def hands(edge):
        out = {}
        for s, side in ((1., '_l'), (-1., '_r')):
            H = frame(way, edge) @ frame(np.array([s * math.sin(SLANT), -math.cos(SLANT), 0]), np.array([s, 0., 0])).T; wrist = hilt + way * (APART / 2 if s < 0 else -APART / 2) - turn(H, flat([s * .085, 0, -.03], way.shape))
            sh = at['upperarm' + side]; elbow, got = reach(sh, elbows[side], wrist, up, low); F = D['lowerarm' + side]; F = swing(turn(F, flat([s, 0., 0], way.shape)), got - elbow) @ F; ax = unit(got - elbow); rel = H @ np.swapaxes(F, -1, -2)
            off = np.stack([rel[..., 2, 1] - rel[..., 1, 2], rel[..., 0, 2] - rel[..., 2, 0], rel[..., 1, 0] - rel[..., 0, 1]], -1); out[side] = (H, F, sh, elbow, got, 2 * np.arctan2((off * ax).sum(-1), 1 + np.trace(rel, axis1=-2, axis2=-1)), np.linalg.norm(wrist - got, axis=-1))
        return out
    # The hilt's roll is one number for both hands. Every one is tried, all the way round, and the cheapest way through the whole move is taken
    K = 72; phi = np.arange(K) * 2 * np.pi / K; ref = np.cross(way, flat([1., 0, 0], way.shape)); ref = unit(np.where(np.linalg.norm(ref, axis=-1, keepdims=True) > .2, ref, np.cross(way, flat([0., 0, 1], way.shape)))); cost = np.zeros((n, K))
    for k in range(K):
        edge = turn(about(way, np.full(n, phi[k])), ref); h = hands(edge)
        for s, side in ((1., '_l'), (-1., '_r')): H, F, _, e, g, ang, _ = h[side]; ang = (ang + np.pi) % (2 * np.pi) - np.pi; th, pa = bends(rig, H, about(unit(g - e), ang) @ F, s); cost[:, k] += np.where(th > 0, th / 18, th / 32) ** 2 + (pa / 50) ** 2 + .6 * (np.degrees(ang) / 75) ** 2
        cost[:, k] += 2.5 * np.clip(speed / 12, 0, 1) * (1 - (edge * unit(v)).sum(-1))
    far = np.abs((np.arange(K)[:, None] - np.arange(K)[None] + K // 2) % K - K // 2) ** 2 * .5 * rate / RATE; best = cost.copy(); came = np.zeros((n, K), int)
    for i in range(1, n): q = best[i - 1][None] + far; came[i] = q.argmin(1); best[i] = cost[i] + q.min(1)
    pick = np.zeros(n, int); pick[-1] = best[-1].argmin()
    for i in range(n - 1, 0, -1): pick[i - 1] = came[i, pick[i]]
    if round: pick[:] = cost.sum(0).argmin()
    edge = unit(smooth(turn(about(way, phi[pick]), ref), .03, rate)); edge = unit(edge - way * dot(edge, way)); h = hands(edge); G = dict(G); info = {}
    for s, side in ((1., '_l'), (-1., '_r')):
        H, F, sh, elbow, got, ang, miss = h[side]; ang = np.unwrap(ang); ang -= 2 * np.pi * np.round(np.median(ang) / (2 * np.pi)); ax = unit(got - elbow); U = D['upperarm' + side]; U = swing(turn(U, flat([s, 0., 0], way.shape)), elbow - sh) @ U
        G['upperarm' + side] = U @ rig.rest['upperarm' + side]; G['lowerarm' + side] = about(ax, ang * .5) @ F @ rig.rest['lowerarm' + side]; G['hand' + side] = H @ rig.rest['hand' + side]; info[side] = (*bends(rig, H, about(ax, ang) @ F, s), np.degrees(ang), miss)  # half of what the wrist turns, the forearm does
    return dict(G=G, hips=hips, hilt=hilt, way=way, edge=edge, tip=hilt + way * .95, speed=speed, info=info, at=stand(rig, G, hips), v=v)


def easy(rig, G, hips, hilt, way, elbows):
    """Where the blade runs on so far that a wrist would have to open past what a wrist can do, the blade comes back a little. A swordsman's does not go there either: the joints in the take
    are a few degrees off, and at the end of a wide cut that adds up."""
    for _ in range(4):
        c = hold(rig, G, hips, hilt, way, elbows); push = np.zeros_like(way)
        for side in SIDES: arm = unit(c['at']['hand' + side] - c['at']['lowerarm' + side]); over = np.maximum(0, -40 - c['info'][side][0]) * .8 - np.maximum(0, c['info'][side][0] - 20) * .8; push += unit(np.cross(arm, way)) * over[:, None]
        if np.abs(push).max() < 2: break
        push = smooth(push, .05); way = turn(about(push + 1e-9, np.radians(np.linalg.norm(push, axis=-1))), way)
    return hold(rig, G, hips, hilt, way, elbows)


def swordplay(rig, m, a, b): return hold(rig, *prop(rig, m, a, b))


def feet(rig, G, hips, rate=RATE, step=1.):
    """Feet that are down stand flat on the floor. Where a shoe of his was a little over it or in it is the difference between his legs and these.
    step: how much longer than his own the step between his feet is. They stay on the line he put them on."""
    G = dict(G); at = stand(rig, G, hips); mid = (at['ball_l'] + at['ball_r']) / 2; D = {k: G[k] @ rig.rest[k].T for k in G}; up, low = rig.far('thigh_r', 'calf_r'), rig.far('calf_r', 'foot_r'); ease = {}
    for side in SIDES:
        ball = at['ball' + side]; quick = np.linalg.norm(np.gradient(smooth(ball, .02, rate), 1 / rate, axis=0), axis=-1); down = smooth(((quick < .35) & (ball[:, 2] < ball[:, 2].min() + .05)).astype(float)[:, None], .05, rate); F = D['foot' + side]; ahead = turn(F, np.broadcast_to([0., -1, 0], ball.shape)); tilt = np.degrees(np.arcsin(ahead[:, 2:3].clip(-1, 1))); flat = ahead * [1, 1, 0]; home = np.zeros_like(F); flat = unit(flat); home[:, :, 1] = -flat; home[:, 2, 2] = 1; home[:, :, 0] = np.cross(home[:, :, 1], home[:, :, 2])
        sole = down * np.clip((32 + tilt) / 14, 0, 1); part = swing(np.broadcast_to([0., 0, 1], ahead.shape), F[:, :, 2]); lean = home @ np.swapaxes(F, -1, -2); ax = np.stack([lean[:, 2, 1] - lean[:, 1, 2], lean[:, 0, 2] - lean[:, 2, 0], lean[:, 1, 0] - lean[:, 0, 1]], -1); ang = np.arctan2(np.linalg.norm(ax, axis=-1), np.trace(lean, axis1=1, axis2=2) - 1)
        F2 = about(ax + 1e-9, ang * sole[:, 0]) @ F; off = rig.at['ball' + side] - rig.at['foot' + side]; to = mid + (ball - mid) * [step, step, 1]; rest = rig.at['ball' + side][2]; to[:, 2] = ball[:, 2] * (1 - down[:, 0]) + rest * down[:, 0]; to[:, 2] = np.maximum(to[:, 2], rest); ankle = to - turn(F2, np.broadcast_to(off, to.shape))
        knee, got = reach(at['thigh' + side], at['calf' + side] - (at['thigh' + side] + at['foot' + side]) / 2 + flat * (step - 1), ankle, up, low)
        for b, a, c in (('thigh', at['thigh' + side], knee), ('calf', knee, got)): d = rig.at[('calf' if b == 'thigh' else 'foot') + side] - rig.at[b + side]; G[b + side] = swing(turn(D[b + side], np.broadcast_to(d, a.shape)), c - a) @ D[b + side] @ rig.rest[b + side]
        G['foot' + side] = F2 @ rig.rest['foot' + side]; toes = D['ball' + side]; G['ball' + side] = (F2 if 1 else toes) @ rig.rest['ball' + side]; ease[side] = (down.mean(), np.linalg.norm(ankle - got, axis=-1).max())
    return G, ease


# ---------- Clips ----------
def take_out(c, pick):
    out = {k: v[pick] for k, v in c.items() if isinstance(v, np.ndarray)}; out['G'] = {k: v[pick] for k, v in c['G'].items()}; out['at'] = {k: v[pick] for k, v in c['at'].items()}; out['info'] = {k: tuple(x[pick] for x in v) for k, v in c['info'].items()}; return out


def cut(rig, take, yaw, start, end, lower=0., sink=0., step=1., **_):
    """A stretch of a take, in seconds, 24 frames a second, with his feet round the middle. sink and step push a stance further the way he stood in it:
    so much lower in the hips, and so many times as long a step."""
    m = retarget(rig, take, yaw); i0 = max(1, int(start * RATE) - 60); i1 = min(m['n'], int(end * RATE) + 61); G, hips, hilt, way, elbows = prop(rig, m, i0, i1)
    hips, hilt = hips - [0, 0, sink], hilt - [0, 0, sink]
    if lower: way = turn(about([1., 0, 0], np.radians(lower)), way)
    c = easy(rig, G, hips, hilt, way, elbows); c['G'], ease = feet(rig, c['G'], c['hips'], step=step); c['at'] = stand(rig, c['G'], c['hips']); a, b = int(round(start * RATE)) - i0, int(round(end * RATE)) - i0; f = (c['at']['ball_l'] + c['at']['ball_r']) / 2; w = np.linspace(0, 1, b - a + 1)[:, None]; w = np.concatenate([np.zeros((a, 1)), w, np.ones((len(f) - b - 1, 1))]); k = 12; move = (f[max(0, a - k):a + k].mean(0) * (1 - w) + f[b - k:b + k].mean(0) * w) * [1, 1, 0]
    for key in ('hips', 'hilt', 'tip'): c[key] = c[key] - move
    c['at'] = {k: v - move for k, v in c['at'].items()}; c['ease'] = ease; return c, a, b


def sway(rig, take, yaw, mid, amp, period, **o):
    """A stance that goes on and on: a moment he stood in, and the little he moved about it, there and back."""
    c, a, b = cut(rig, take, yaw, mid - amp, mid + amp, **o); n = int(round(period * FPS)); u = (a + b) / 2 + (b - a) / 2 * np.sin(np.arange(n + 1) * 2 * np.pi / n); lo = np.floor(u).astype(int).clip(0, len(c['hips']) - 2); k = (u - lo)[:, None]; mix = lambda v: v[lo] * (1 - k) + v[lo + 1] * k
    G = {}
    for b2, v in c['G'].items(): x = mix(v.reshape(len(v), -1)).reshape(-1, 3, 3); U, _, W = np.linalg.svd(x); G[b2] = U @ W
    out = take_out(c, lo); out['G'] = G; out['hips'] = mix(c['hips']); out['hilt'] = mix(c['hilt']); out['tip'] = mix(c['tip']); out['way'] = unit(mix(c['way'])); out['edge'] = unit(mix(c['edge'])); out['at'] = stand(rig, G, out['hips']); return out


def poses(rig, clip):
    """One of the clips that are there already, as turns in the world."""
    had = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=os.path.join(here, 'Moves', clip + '.glb')); new = [o for o in bpy.data.objects if o not in had]; o = next(x for x in new if x.type == 'ARMATURE'); s, e = o.animation_data.action.frame_range; G, hips = {b: [] for b in rig.rest}, []; bpy.context.scene.render.fps = FPS
    for f in range(int(round(s)), int(round(e)) + 1):
        bpy.context.scene.frame_set(f)
        for b in G: G[b].append(np.array((o.matrix_world @ o.pose.bones[b].matrix).to_3x3().normalized()))
        hips.append(np.array(o.matrix_world @ o.pose.bones['pelvis'].head))
    for x in new: bpy.data.objects.remove(x)
    return {k: np.array(v) for k, v in G.items() if k != 'root'}, np.array(hips)


def carried(rig, run, take, yaw, mid, drop=(0, 0, 0), tip=0., lean=0., still=.5, late=.05, **_):
    """Somebody who runs with the sword in both hands. The run is its own clip, hips to head. His arms are those of a moment in a take, and the sword hangs
    on his chest the way a weight does: it comes a little late and turns less than he does."""
    G, hips = poses(rig, run); n = len(hips); c, a, b = cut(rig, take, yaw, mid - .05, mid + .05); i = (a + b) // 2; rest = rig.rest['spine_03']; S = c['G']['spine_03'][i] @ rest.T; loose = lambda v: S.T @ v
    last = np.linalg.norm(hips[0] - hips[-1]) < .05; loop = n - 1 if last else n; mean = lambda v: v[:loop].mean(0)
    chest = G['spine_03'] @ rest.T; U, _, W = np.linalg.svd(mean(chest)); calm = U @ W; eased = []; x = np.arange(n) - late * FPS
    at = stand(rig, G, hips); mids = (at['upperarm_l'] + at['upperarm_r']) / 2; pick = lambda v: np.stack([np.interp(x, np.arange(-loop, 2 * loop), np.concatenate([v[:loop].reshape(loop, -1)[:, j]] * 3)) for j in range(v.reshape(len(v), -1).shape[1])], 1).reshape(n, *v.shape[1:])
    for k in range(n): r = Quaternion(Matrix(calm).to_quaternion()).slerp(Matrix(pick(chest)[k]).to_quaternion(), 1 - still); eased.append(np.array(r.to_matrix()))
    eased = np.array(eased); q = (c['at']['upperarm_l'][i] + c['at']['upperarm_r'][i]) / 2; hilt = pick(mids) * .5 + mids * .5 + turn(eased, np.broadcast_to(loose(c['hilt'][i] - q) + np.array(drop), mids.shape)); way = turn(eased, np.broadcast_to(loose(turn(about([0., 1, 0], np.radians(lean)) @ about([1., 0, 0], np.radians(tip)), c['way'][i])), mids.shape)); elbows = {}
    for side in SIDES:
        e = c['at']['lowerarm' + side][i] - (c['at']['upperarm' + side][i] + c['at']['hand' + side][i]) / 2; elbows[side] = turn(eased, np.broadcast_to(loose(e), mids.shape))
        G['clavicle' + side] = chest @ (S.T @ c['G']['clavicle' + side][i] @ rig.rest['clavicle' + side].T) @ rig.rest['clavicle' + side]
        for b2 in ('upperarm', 'lowerarm', 'hand'): G[b2 + side] = chest @ (S.T @ c['G'][b2 + side][i])
    return hold(rig, G, hips, hilt, way, elbows, FPS, True)


CLIPS = dict([
    ('katana-chudan', dict(make=sway, take='02_07', yaw=-16, mid=18.35, amp=.3, period=2.5, lower=3, sink=.11, step=1.5)),
    ('katana-hasso', dict(make=sway, take='02_07', yaw=-16, mid=8.82, amp=.1, period=2.5)),
    ('katana-run', dict(make=carried, run='sprint', take='02_07', yaw=-16, mid=8.75, drop=(-.06, .04, -.04), tip=-30, lean=22, still=.55)),
    ('katana-kesa-left', dict(make=cut, take='02_07', yaw=-16, start=8.75, end=9.95, swing=(8.95, 9.50))),
    ('katana-kesa-right', dict(make=cut, take='02_07', yaw=-16, start=7.075, end=8.10, swing=(7.10, 7.52))),
    ('katana-low-left', dict(make=cut, take='02_07', yaw=-34, start=15.95, end=17.3, swing=(16.25, 16.75))),
    ('katana-level-right', dict(make=cut, take='02_07', yaw=-16, start=12.90, end=14.1, swing=(13.05, 13.52))),
    ('katana-down', dict(make=cut, take='02_07', yaw=-20, start=2.85, end=4.2, swing=(3.1, 3.65))),
    ('katana-rising', dict(make=cut, take='02_07', yaw=-8, start=7.50, end=8.7, swing=(7.68, 8.42))),
])


def make(rig, name):
    o = CLIPS[name]; c = o['make'](rig, **{k: v for k, v in o.items() if k not in ('make', 'swing')})
    if o['make'] is cut:
        c, a, b = c; start = o['start']; w0, w1 = (int((x - start) * RATE) + a for x in o['swing']); t = c['tip']; s = c['speed']; lands = w0 + int(np.argmax(s[w0:w1])); right, ahead = -t[:, 0], -t[:, 1]; stamp = lambda i: round((i - a) / RATE, 2); g = lambda i: '(%.2f, %.2f, %.2f)' % (right[i], t[i, 2], ahead[i])
        print('#', name, 'length', round((b - a) / RATE, 3), 'wound', stamp(w0), g(w0), 'fastest', stamp(lands), g(lands), '%.1f m/s' % s[lands], 'ends', stamp(w1), g(w1), 'in front', stamp(w0 + int(np.argmin(np.abs(right[w0:w1]) + (ahead[w0:w1] < .5) * 9)))); c = take_out(c, np.round(np.arange(int(round((b - a) / RATE * FPS)) + 1) * RATE / FPS).astype(int) + a)
    for side in SIDES: i = c['info'][side]; print('#', name, side, 'thumb %d..%d' % (i[0].min(), i[0].max()), 'palm %d..%d' % (i[1].min(), i[1].max()), 'forearm %d..%d' % (i[2].min(), i[2].max()), 'short %.3f' % i[3].max())
    return c


def write(rig, name, c):
    """Out as a file like those that came from elsewhere. What a bone is keyed with is how it differs from its rest, seen from the bone above it."""
    o = rig.o; W = np.array(o.matrix_world); bones = o.data.bones; sc = bpy.context.scene; sc.render.fps = FPS; o.animation_data_create(); act = bpy.data.actions.new(name); o.animation_data.action = act; was = {}; n = len(c['hips']); full = {}
    for k in range(n):
        for b in bones:
            up = b.parent; mine = c['G'][b.name][k] if b.name in c['G'] else None; M = np.eye(4)
            if b.name == 'root' or mine is None: M = full[up.name] @ np.array(up.matrix_local.inverted() @ b.matrix_local) if up else np.array(b.matrix_local)
            else:
                M[:3, :3] = np.linalg.inv(W[:3, :3] / np.cbrt(np.linalg.det(W[:3, :3]))) @ mine; M[:3, 3] = (full[up.name] @ np.append(np.array(up.matrix_local.inverted() @ b.head_local.to_4d())[:3], 1))[:3]
                if b.name == 'pelvis': M[:3, 3] = (np.linalg.inv(W) @ np.append(c['hips'][k], 1))[:3]
            full[b.name] = M; base = (full[up.name] @ np.array(up.matrix_local.inverted() @ b.matrix_local)) if up else np.array(b.matrix_local); basis = Matrix(np.linalg.inv(base) @ M); pb = o.pose.bones[b.name]; pb.rotation_mode = 'QUATERNION'; q = basis.to_quaternion()
            if b.name in was and was[b.name].dot(q) < 0: q.negate()
            was[b.name] = q; pb.rotation_quaternion = q; pb.keyframe_insert('rotation_quaternion', frame=k)
            if b.name == 'pelvis': pb.location = basis.to_translation(); pb.keyframe_insert('location', frame=k)
    sc.frame_start, sc.frame_end = 0, n - 1; bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.export_scene.gltf(filepath=os.path.join(here, 'Moves', name + '.glb'), export_format='GLB', use_selection=True, export_animations=True, export_animation_mode='ACTIVE_ACTIONS', export_force_sampling=True, export_optimize_animation_size=False); o.animation_data.action = None; bpy.data.actions.remove(act)
    for pb in o.pose.bones: pb.matrix_basis = Matrix()


def listing(rig, take):
    m = retarget(rig, take); c = swordplay(rig, m, 12, m['n']); s = c['speed']; fw = -m['G']['spine_03'][12:] @ rig.rest['spine_03'].T; face = turn(fw, np.array([0., 1, 0])); ph = turn(-m['G']['pelvis'][12:] @ rig.rest['pelvis'].T, np.array([0., 1, 0])); q = np.linalg.norm(m['P']['RightHand'] - m['P']['LeftHand'], axis=-1)[12:]
    print('# wrists apart', np.percentile(q, [1, 50, 99]).round(3)); deg = lambda d: np.degrees(np.arctan2(d[..., 0], -d[..., 1]))
    for i in range(6, len(s) - 6):
        if s[i] == s[max(0, i - 20):i + 21].max() and s[i] > 5:
            lo = i; hi = i
            while lo > 0 and s[lo] > 1.5: lo -= 1
            while hi < len(s) - 1 and s[hi] > 1.5: hi += 1
            f = math.radians(deg(ph[max(0, i - 60):i + 60].mean(0))); rt = np.array([-math.cos(f), -math.sin(f), 0]); ah = np.array([math.sin(f), -math.cos(f), 0]); loc = lambda p: [round(float(x), 2) for x in (p @ rt, p[2], p @ ah)]; u = c['hips'][i]
            print('# %6.2fs  from %6.2f to %6.2f  %4.1f m/s  goes' % (i / RATE, lo / RATE, hi / RATE, s[i]), loc(unit(c['v'][i])), 'from', loc(unit(c['way'][lo])), 'to', loc(unit(c['way'][hi])), 'faces %4d hips %4d' % (deg(face[i]), deg(ph[i])), 'wrists r %d/%d l %d/%d' % tuple(x for sd in ('_r', '_l') for x in (c['info'][sd][0][i], c['info'][sd][1][i])), 'hands %.2f' % q[i])
    for sd in SIDES: print('#', sd, 'thumb', np.percentile(c['info'][sd][0], [2, 50, 98]).round(), 'palm', np.percentile(c['info'][sd][1], [2, 50, 98]).round(), 'turn', np.percentile(c['info'][sd][2], [2, 50, 98]).round(), 'short %.3f' % c['info'][sd][3].max())


if __name__ == '__main__':
    rig = Rig()
    if '-cuts' in args:
        for take in args[args.index('-cuts') + 1:]: print('#', take); listing(rig, take)
    else:
        for name in args or CLIPS: write(rig, name, make(rig, name))
