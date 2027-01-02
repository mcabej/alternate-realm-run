"""The tools every piece of music is made with.

Every loop file starts `lead` seconds before its first bar, fading in, and ends fading out over the same time. The game starts the
next copy `lead` seconds before this one ends, so the join is a crossfade on a bar line, and a few lost samples at either end of a
compressed file cannot click. All layers of one piece share the same cuts and the same volume, so together they are the piece again.
"""
import os, numpy as np, soundfile as sf, pyloudnorm as pl
from scipy.signal import butter, sosfilt, sosfiltfilt, resample_poly

HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, '../../Assets/RealmRun/Resources/Music'); SR = 44100
BAR = 60 / 140 * 4

# ---------- Takes ----------
def read(path):
    x, sr = sf.read(path, dtype='float64'); return resample_poly(x, 147, 160, axis=0) if sr == 48000 else x

class Take:
    """Music made with ElevenLabs: the name of its file, the number that finds it again there, and what was asked for."""
    stems = None   # the folder with what Demucs made of them
    def __init__(self, name, number, asked): self.name, self.number, self.asked = name, number, asked
    def whole(self): return read(f'{HERE}/music/{self.name}.mp3')
    def without(self, part):
        """The take with one of its stems taken out, and that stem."""
        x = self.whole(); s = read(f'{Take.stems}/{self.name}_{part}.wav'); n = min(len(x), len(s)); return x[:n] - s[:n], s[:n]

# ---------- Shaping ----------
def high(x, hz, order=2): return sosfiltfilt(butter(order, hz, 'high', fs=SR, output='sos'), x, axis=0)
def dip(x, hz, db, q=1.0):
    """A gentle dip, to leave room for steel on steel."""
    a = 10 ** (db / 40); w = 2 * np.pi * hz / SR; s = np.sin(w) / (2 * q); c = np.cos(w); b0 = [1 + s * a, -2 * c, 1 - s * a]; a0 = [1 + s / a, -2 * c, 1 - s / a]
    return sosfilt(np.array([[*(v / a0[0] for v in b0), 1, a0[1] / a0[0], a0[2] / a0[0]]]), x, axis=0)
def leave_room(x):
    """Without the very bottom, and with room left for the parries and for what the blows weigh."""
    return dip(dip(high(x, 32), 4200, -3.5, 0.8), 290, -3, 0.7)
def loud(x): return pl.Meter(SR).integrated_loudness(x)

def cut(x, a, b, lead):
    i, j, n = int(round((a - lead) * SR)), int(round(b * SR)), int(round(lead * SR)); y = x[i:j].copy(); t = np.linspace(0, np.pi / 2, n)[:, None]
    y[:n] *= np.sin(t); y[-n:] *= np.cos(t); return y

def write(name, x):
    path = f'{OUT}/{name}.ogg'
    with sf.SoundFile(path, 'w', SR, 2, format='OGG', subtype='VORBIS', compression_level=0.25) as f:  # written in pieces: libsndfile overflows its stack on a long one
        for i in range(0, len(x), SR): f.write(x[i:i + SR])
    print('%-12s %6.2f s  peak %5.1f dB  %5.1f LUFS  %4d KB' % (name, len(x) / SR, 20 * np.log10(np.abs(x).max()), loud(x), os.path.getsize(path) // 1024))

# ---------- What the files in songs hand in ----------
recipes = {}   # by the names of the files each of them makes
def recipe(names, make):
    for name in names:
        if any(name in others for others in recipes): raise ValueError(f'{name} is made twice')
    recipes[names] = make

def loop(*names, start, end, lead, loudness):
    """A piece that goes round, from second `start` of its take to second `end`. What is under it gives back one layer for each name."""
    def wrap(build):
        def make():
            made = [cut(x, start, end, lead) for x in build()]; assert len(made) == len(names); gain = 10 ** ((loudness - loud(sum(made))) / 20)
            for name, x in zip(names, made): write(name, x * gain)
        recipe(names, make); return build
    return wrap

def sting(name, seconds, loudness):
    """A piece that is heard once, and fades out after so many seconds."""
    def wrap(build):
        def make():
            x = build()[:int(seconds * SR)].copy(); n = int(0.8 * SR); x[-n:] *= np.cos(np.linspace(0, np.pi / 2, n))[:, None] ** 2; x[:200] *= np.linspace(0, 1, 200)[:, None]; write(name, x * 10 ** ((loudness - loud(x)) / 20))
        recipe((name,), make); return build
    return wrap

def build(stems, wanted):
    """Makes every piece that has one of these files in it, or all of them."""
    known = [name for names in recipes for name in names]
    for name in wanted:
        if name not in known: raise SystemExit(f'There is no music called {name}. There is: {" ".join(sorted(known))}')
    Take.stems = stems; os.makedirs(OUT, exist_ok=True)
    for names, make in recipes.items():
        if not wanted or set(names) & set(wanted): make()
