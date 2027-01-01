"""Turns a run written down by Tests/Sound into a WAV, the way the game would play it, and measures it.

    dotnet run -c Release write run.txt 1      (in Tests/Sound)
    python mix.py run.txt run.wav              needs numpy, scipy, soundfile and pyloudnorm
"""
import sys, os, collections, numpy as np, soundfile as sf, pyloudnorm as pyln
from scipy.signal import resample_poly

SR = 48000; HERE = os.path.dirname(os.path.abspath(__file__)); RES = os.path.join(HERE, '../../Assets/RealmRun/Resources')
PARTS = ['menu', 'run_body', 'run_drums', 'king_body', 'king_drums', 'king_last', 'win', 'lose']; LOOPS = ['around', 'wind', 'saw', 'portal', 'heart']; BUSES = 6
cache = {}
def load(folder, name):
    if name not in cache: x, sr = sf.read(f'{RES}/{folder}/{name}.ogg', dtype='float32'); x = x if x.ndim == 2 else np.stack([x, x], 1); cache[name] = x if sr == SR else resample_poly(x, 160, 147, axis=0).astype('f4')
    return cache[name]

plays, songs, hushes, arounds, rows = [], [], [], [], []
for line in open(sys.argv[1]):
    kind, *v = line.split()
    if kind == 'play': plays.append((float(v[0]), v[1], *map(float, v[2:])))
    elif kind == 'song': songs.append((float(v[0]), v[1], float(v[2])))
    elif kind == 'around': arounds.append((int(float(v[0]) * SR), v[1]))
    elif kind == 'hush': hushes.append(float(v[0]))
    else: rows.append([float(x) for x in v])
rows = np.array(rows); T = rows[:, 0]; n = int((T[-1] + 1) * SR)
def level(column, a, length): return np.interp((a + np.arange(length)) / SR, T, rows[:, 1 + column]).astype('f4')[:, None]

stems = {k: np.zeros((n, 2), 'f4') for k in ('music', 'loops', 'blows', 'threats', 'voices', 'moves', 'world', 'screens')}; busses = ['blows', 'threats', 'voices', 'moves', 'world', 'screens']
def add(stem, a, x): x = x[:max(0, n - a)]; stems[stem][a:a + len(x)] += x
for at, name, vol, pitch, pan, skip, bus in plays:
    x = load('Sounds', name); i = np.arange(int(skip * SR), len(x) - 1, pitch); k = i.astype(int); f = (i - k)[:, None].astype('f4'); x = x[k] * (1 - f) + x[k + 1] * f; a = int(at * SR); x = x * vol * level(int(bus), a, len(x)) * np.array([min(1, 1 - pan), min(1, 1 + pan)], 'f4')
    if int(bus) == 1:
        for h in hushes:
            if at < h < at + len(x) / SR: j = int((h - at) * SR); x[j:] *= np.maximum(0, 1 - np.arange(len(x) - j) / (0.06 * SR))[:, None]; break
    add(busses[int(bus)], a, x)
for at, name, skip in songs:
    x = load('Music', name)[int(skip * SR):]; a = int(at * SR); x = x[:n - a]; add('music', a, x * level(BUSES + len(LOOPS) + PARTS.index(name), a, len(x)))
def loop(file, l, a, b): x = load('Sounds', file); add('loops', a, np.tile(x, ((b - a) // len(x) + 1, 1))[:b - a] * level(BUSES + l, a, b - a))
for (a, file), b in zip(arounds, [a for a, _ in arounds[1:]] + [n]): loop(file, LOOPS.index('around'), a, b)
for l, name in enumerate(LOOPS):
    if name != 'around': loop('loop_' + name, l, 0, n)

y = sum(stems.values()); meter = pyln.Meter(SR); peak = np.abs(y).max()
def lufs(x): return meter.integrated_loudness(x.astype('f8')) if np.abs(x).max() > 0 else -99
print(f'whole: {lufs(y):.1f} LUFS, peak {20 * np.log10(peak):.1f} dB, {(np.abs(y) > 1).any(1).sum()} samples over full scale')
for k, x in stems.items(): print(f'  {k:8s} {lufs(x):6.1f} LUFS  peak {20 * np.log10(np.abs(x).max() + 1e-9):6.1f} dB')
over = np.flatnonzero((np.abs(y) > 0.98).any(1)); seen = -9
for i in over:
    if i / SR - seen > 1: seen = i / SR; print(f'  loud at {seen:.2f}:', [p[1] for p in plays if -0.3 < seen - p[0] < 1][-8:][:8])
c = collections.Counter(p[1].rsplit('_', 1)[0] for p in plays); print(len(plays), 'sounds:', dict(c.most_common(40)))
sf.write(sys.argv[2], np.clip(y, -1, 1), SR, subtype='PCM_16')
if len(sys.argv) > 3: np.savez(sys.argv[3], T=T, **{k: x[::1] for k, x in stems.items()})
