"""The tools every sound is made with. A file in cues says which takes it brings and how its sounds are built from them.

A sound is made the way the big studios describe it: a sharp start you can time a tap by, a body that says what was hit, a low end for
weight, and a tail that puts it in the hall. Versions differ in take, pitch and how the layers line up, so nothing repeats exactly.
"""
import os, zlib, numpy as np, soundfile as sf
from scipy.signal import butter, sosfilt, resample, fftconvolve

HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, '../../Assets/RealmRun/Resources/Sounds'); SR = 44100

# ---------- Tools ----------
def db(n): return 10 ** (n / 20)
def high(x, hz, order=2): return sosfilt(butter(order, hz, 'high', fs=SR, output='sos'), x, axis=0)
def low(x, hz, order=2): return sosfilt(butter(order, hz, 'low', fs=SR, output='sos'), x, axis=0)
def band(x, a, b): return high(low(x, b), a)
def level(x, ms=10): n = int(SR * ms / 1000); return np.sqrt(np.convolve(x * x, np.ones(n) / n, 'same'))

# ---------- Takes ----------
known = {}
def takes(*asked, begins=0.06, **numbers):
    """Recordings made with ElevenLabs: what was asked for, and the number that finds each of them again there. One begins where it first reaches that part of its loudest."""
    for name in numbers:
        if name in known: raise ValueError(f'{name} is listed twice')
        known[name] = begins

def find(path, name):
    if name not in known: raise KeyError(f'{name} is used, and no file in cues says where it came from')
    return sf.read(f'{HERE}/{path}')

cache = {}
def raw(name):
    """A take, cut to where it starts and brought to full volume."""
    if name not in cache:
        x, sr = find(f'takes/{name}.flac', name); assert sr == SR; x = x if x.ndim == 1 else x.mean(1); x = high(x, 25); e = level(x, 5); i = max(0, int(np.argmax(e > e.max() * known[name])) - int(0.004 * SR)); x = x[i:]; cache[name] = x / np.abs(x).max()
    return cache[name].copy()
def whole(name):
    """A long take, for what never stops."""
    x, sr = find(f'music/{name}.mp3', name); return x if sr == SR else resample(x, int(len(x) * SR / sr))

# ---------- Shaping ----------
def piece(x, a, b): y = x[int(a * SR):int(b * SR)].copy(); n = min(len(y) // 4, 200); y[:n] *= np.linspace(0, 1, n); y[-n:] *= np.linspace(1, 0, n); return y
def pitch(x, semis): return resample(x, max(8, int(len(x) / 2 ** (semis / 12))))
def fade(x, hold, tail): t = np.arange(len(x)) / SR; return x * np.where(t < hold, 1, np.exp(-(t - hold) / tail))
def swell(x, rise): n = min(len(x), int(rise * SR)); y = x.copy(); y[:n] *= np.linspace(0, 1, n) ** 2; return y
def drive(x, much): return np.tanh(x * much) / np.tanh(much)
def mix(*parts):
    """(sound, decibels, seconds later) laid over each other."""
    n = max(int(d * SR) + len(x) for x, _, d in parts); y = np.zeros(n)
    for x, g, d in parts: i = int(d * SR); y[i:i + len(x)] += x * db(g)
    return y
def thump(hz, seconds, drop=1.8):
    """The weight under a blow: a low tone that falls as it fades."""
    t = np.arange(int(seconds * 3 * SR)) / SR; f = hz * (1 + (drop - 1) * np.exp(-t / 0.025)); return np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / seconds) * np.minimum(1, t / 0.002)

takes('Wide blade of energy rushing toward and past the listener, airy tearing roar, doppler pass-by', wave_a='XQpQIu2AvhAozk31s48v')
def whoosh(rng, seconds, peak, top, width=1.7, hiss=0.0):
    """Air torn by a blade, made from recorded air. It is wide, as air is: a narrow band that slides about is a toy laser, not a sword."""
    n = int(seconds * SR); air = raw('wave_a'); k = int(np.argmax(level(air, 60))); air = pitch(air[max(0, k - int(0.5 * SR)):k + int(0.45 * SR)], 12 * np.log2(top / 2100) * 0.6)   # mostly the same air, a little lower for a bigger blade
    air = air / (level(air, 40) + 0.02); a = int(rng.integers(0, max(1, len(air) - n))); x = np.resize(air[a:], n); z = rng.standard_normal(n); x = x / np.sqrt((x ** 2).mean()) + 0.6 * z
    x = low(high(x, top * 2 ** (-width * 0.75), 1), top * 2 ** (width * 0.5), 1); bright = high(x, top, 1); t = np.arange(n) / SR; p = np.where(t < peak, t / peak, np.maximum(0, 1 - (t - peak) / (seconds - peak)))
    rough = low(rng.standard_normal(n + SR), 28, 1)[SR:]; rough = 1 + 0.22 * rough / rough.std(); x = low(x, 4200, 1); bright = low(bright, 5200, 1); y = (x + (0.5 + hiss) * bright * p ** 2) * np.where(t < peak, p ** 2.8, p ** 2.6) * np.maximum(0.3, rough); return y / np.abs(y).max()
def back(x): return x[::-1].copy()

halls = {}
def hall(x, wet, seconds=1.6, dark=3800, seed=1, width=1.0):
    """Puts a sound in the stone hall. Comes back in stereo."""
    k = (seconds, dark, seed)
    if k not in halls:
        r = np.random.default_rng(seed); n = int(seconds * 1.3 * SR); t = np.arange(n) / SR; g = []
        for _ in range(2):
            v = r.standard_normal(n) * np.exp(-6.9 * t / seconds); bright = low(v, dark) ; dull = low(v, dark * 0.3); m = np.exp(-t / (seconds * 0.25)); v = bright * m + dull * (1 - m) * 1.5
            for _ in range(7): i = int(r.uniform(0.008, 0.07) * SR); v[i] += r.choice([-1, 1]) * r.uniform(4, 9)   # the nearest walls
            v = high(v, 140); g.append(v / np.sqrt((v ** 2).sum()))
        halls[k] = g
    a, b = (fftconvolve(x, h) for h in halls[k]); d = np.concatenate([x, np.zeros(len(a) - len(x))]); mid = (a + b) / 2; side = (a - b) / 2 * width; w = db(wet); return np.stack([d + w * (mid + side), d + w * (mid - side)], 1)

def helm(x, hz=(310, 720, 1350), much=0.55):
    """A voice shut inside iron."""
    y = low(x, 3200)
    for f in hz: y = y + much * band(x, f * 0.93, f * 1.07) * 2.2
    return y

def finish(x, loudness, tail=-54, fast=0.0):
    """Cut the silence off the end, set how loud it sounds, and catch the peaks."""
    m = np.abs(x) if x.ndim == 1 else np.abs(x).max(1); n = int(0.02 * SR); e = np.convolve(m, np.ones(n) / n, 'same'); last = len(e) - int(np.argmax(e[::-1] > e.max() * db(tail))); x = x[:last].copy(); k = min(len(x) // 3, int(0.03 * SR)); w = np.linspace(1, 0, k); x[-k:] *= w if x.ndim == 1 else w[:, None]
    s = x if x.ndim == 1 else x.mean(1); heard = high(s, 90, 1) + 0.6 * high(s, 1500, 1); r = level(heard, 60).max(); x = x * db(loudness) / r
    over = np.abs(x).max() / 0.84
    if over > 1:   # soft knee above half volume
        knee = 0.5; a = np.abs(x); top = a.max(); x = np.where(a > knee, np.sign(x) * (knee + (0.84 - knee) * np.tanh((a - knee) / (0.84 - knee))), x)
    return x

def write(name, x):   # Ogg at close to its best, a tenth of the size of a WAV. Unity packs it again for each platform
    with sf.SoundFile(f'{OUT}/{name}.ogg', 'w', SR, 1 if x.ndim == 1 else 2, format='OGG', subtype='VORBIS', compression_level=0.1) as f:
        for i in range(0, len(x), SR): f.write(x[i:i + SR])

# ---------- What the files in cues hand in ----------
recipes = {}
def recipe(name, make):
    if name in recipes: raise ValueError(f'{name} is made twice')
    recipes[name] = make

def sound(name, count, loudness=-16, tail=-50, peak=None):
    """Makes `count` versions of a sound. The name is that of the cue in Core, and so is the peak: the second at which its loudest moment must be."""
    def wrap(build):
        def make():
            for i in range(count):
                x = finish(build(i, np.random.default_rng(zlib.crc32(f'{name}{i}'.encode()))), loudness, tail)
                if peak:
                    late = int(np.argmax(level(x if x.ndim == 1 else x.mean(1), 20))) - int(peak * SR); x = x[late:] if late > 0 else np.concatenate([np.zeros((-late,) + x.shape[1:]), x]); n = 64; x[:n] *= np.linspace(0, 1, n) if x.ndim == 1 else np.linspace(0, 1, n)[:, None]
                write(f'{name}_{i + 1}', x)
        recipe(name, make); return build
    return wrap

def loop(name, loudness, shape, mono=False, seconds=10.5, lead=0.5):
    """What never stops, made from the take l_<name>. It is a whole circle already, so the game just repeats it: the last half second fades into the start."""
    def make():
        x = shape(whole('l_' + name)); n, k = int(seconds * SR), int(lead * SR); a = int(0.5 * SR); y = x[a:a + n].copy(); t = np.linspace(0, np.pi / 2, k)[:, None]
        y[-k:] = y[-k:] * np.cos(t) + x[a - k:a] * np.sin(t); y = y.mean(1) if mono else y; s = y if mono else y.mean(1); y = y * db(loudness) / np.sqrt((high(s, 60, 1) ** 2).mean()); write('loop_' + name, np.clip(y, -0.95, 0.95))
    recipe('loop_' + name, make)

def pick(list, i): return list[i % len(list)]
def near(rng, much): return rng.uniform(-much, much)

def build(names):
    """Makes the named sounds, or all of them."""
    for name in names:
        if name not in recipes: raise SystemExit(f'There is no sound called {name}. There are: {" ".join(sorted(recipes))}')
    os.makedirs(OUT, exist_ok=True)
    for name in names or recipes: recipes[name]()
    print(len(names or recipes), 'sounds')
