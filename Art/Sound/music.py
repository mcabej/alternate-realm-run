"""Turns the raw music takes into loops the game can layer. Run sounds.py for everything else.

    python music.py <stems folder>      needs numpy, scipy, soundfile and pyloudnorm, and the stems Demucs made (see README.md)

Every loop file starts `lead` seconds before its first bar, fading in, and ends fading out over the same time. The game starts the
next copy `lead` seconds before this one ends, so the join is a crossfade on a bar line, and a few lost samples at either end of a
compressed file cannot click. All layers of one piece share the same cuts and the same volume, so together they are the piece again.
"""
import sys, os, numpy as np, soundfile as sf, pyloudnorm as pl
from scipy.signal import butter, sosfilt, sosfiltfilt, resample_poly

STEMS = sys.argv[1]; HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, '../../Assets/RealmRun/Resources/Music'); SR = 44100
BAR = 60 / 140 * 4
os.makedirs(OUT, exist_ok=True)

def read(path):
    x, sr = sf.read(path, dtype='float64'); return resample_poly(x, 147, 160, axis=0) if sr == 48000 else x
def take(name): return read(f'{HERE}/music/{name}.mp3')
def stem(name, part): return read(f'{STEMS}/{name}_{part}.wav')
def high(x, hz, order=2): return sosfiltfilt(butter(order, hz, 'high', fs=SR, output='sos'), x, axis=0)
def dip(x, hz, db, q=1.0):
    """A gentle dip, to leave room for steel on steel."""
    a = 10 ** (db / 40); w = 2 * np.pi * hz / SR; s = np.sin(w) / (2 * q); c = np.cos(w); b0 = [1 + s * a, -2 * c, 1 - s * a]; a0 = [1 + s / a, -2 * c, 1 - s / a]
    return sosfilt(np.array([[*(v / a0[0] for v in b0), 1, a0[1] / a0[0], a0[2] / a0[0]]]), x, axis=0)
def loud(x): return pl.Meter(SR).integrated_loudness(x)

def cut(x, a, b, lead):
    i, j, n = int(round((a - lead) * SR)), int(round(b * SR)), int(round(lead * SR)); y = x[i:j].copy(); t = np.linspace(0, np.pi / 2, n)[:, None]
    y[:n] *= np.sin(t); y[-n:] *= np.cos(t); return y

def save(name, x):
    path = f'{OUT}/{name}.ogg'
    with sf.SoundFile(path, 'w', SR, 2, format='OGG', subtype='VORBIS', compression_level=0.25) as f:  # written in pieces: libsndfile overflows its stack on a long one
        for i in range(0, len(x), SR): f.write(x[i:i + SR])
    print('%-12s %6.2f s  peak %5.1f dB  %5.1f LUFS  %4d KB' % (name, len(x) / SR, 20 * np.log10(np.abs(x).max()), loud(x), os.path.getsize(path) // 1024))

def piece(layers, a, b, lead, target):
    """Cuts all layers the same way and gives them one volume, so that together they reach the target."""
    made = {n: cut(x, a, b, lead) for n, x in layers.items()}; gain = 10 ** ((target - loud(sum(made.values()))) / 20)
    for n, x in made.items(): save(n, x * gain)

def body(name):
    """Everything but the drums, without the very bottom, and with room left for the parries and for what the blows weigh."""
    x = take(name); d = stem(name, 'drums'); n = min(len(x), len(d)); return dip(dip(high(x[:n] - d[:n], 32), 4200, -3.5, 0.8), 290, -3, 0.7), high(d[:n], 30)

b, d = body('run_1'); piece({'run_body': b, 'run_drums': d}, 16 * BAR, 48 * BAR, BAR / 2, -20)
b, d = body('king_1'); piece({'king_body': b, 'king_drums': d}, 4 * BAR, 36 * BAR, BAR / 2, -19)
v = stem('king_2', 'vocals'); x = take('king_2'); n = min(len(x), len(v)); last = dip(dip(high(x[:n] - v[:n], 32), 4200, -3.5, 0.8), 290, -3, 0.7)   # the last third of the king. What sounds like a choir comes out
piece({'king_last': last}, 38 * BAR, 54 * BAR, BAR / 2, -19.5)
piece({'menu': high(take('menu_2'), 30)}, 28.35, 28.35 + 16 * 60 / 70 * 4, 2.0, -21)

def sting(name, x, seconds, target):
    x = x[:int(seconds * SR)].copy(); n = int(0.8 * SR); x[-n:] *= np.cos(np.linspace(0, np.pi / 2, n))[:, None] ** 2; x[:200] *= np.linspace(0, 1, 200)[:, None]; save(name, x * 10 ** ((target - loud(x)) / 20) )
sting('win', take('win_2'), 9.5, -19); sting('lose', take('lose_1'), 7.2, -20)
