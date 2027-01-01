"""Builds every sound effect in the game out of the raw takes: several layers each, several versions of each.

    python sounds.py [name ...]      needs numpy, scipy and soundfile

A sound is made the way the big studios describe it: a sharp start you can time a tap by, a body that says what was hit, a low end for
weight, and a tail that puts it in the hall. Versions differ in take, pitch and how the layers line up, so nothing repeats exactly.
Names here are the names of the cues in Core. Where a cue says Peak, that is where the loudest moment must be.
"""
import sys, os, zlib, numpy as np, soundfile as sf
from scipy.signal import butter, sosfilt, sosfiltfilt, resample, fftconvolve, stft, istft

ONLY = set(sys.argv[1:]); HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, '../../Assets/RealmRun/Resources/Sounds'); SR = 44100
os.makedirs(OUT, exist_ok=True)

# ---------- Tools ----------
def db(n): return 10 ** (n / 20)
def high(x, hz, order=2): return sosfilt(butter(order, hz, 'high', fs=SR, output='sos'), x, axis=0)
def low(x, hz, order=2): return sosfilt(butter(order, hz, 'low', fs=SR, output='sos'), x, axis=0)
def band(x, a, b): return high(low(x, b), a)
def level(x, ms=10): n = int(SR * ms / 1000); return np.sqrt(np.convolve(x * x, np.ones(n) / n, 'same'))

cache = {}
def raw(name, start=0.06, pre=0.004):
    """A take, cut to where it starts and brought to full volume."""
    if name not in cache:
        x, sr = sf.read(f'{HERE}/takes/{name}.flac'); assert sr == SR; x = x if x.ndim == 1 else x.mean(1); x = high(x, 25); e = level(x, 5); i = max(0, int(np.argmax(e > e.max() * start)) - int(pre * SR)); x = x[i:]; cache[name] = x / np.abs(x).max()
    return cache[name].copy()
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

made = {}
def write(name, x):   # Ogg at close to its best, a tenth of the size of a WAV. Unity packs it again for each platform
    with sf.SoundFile(f'{OUT}/{name}.ogg', 'w', SR, 1 if x.ndim == 1 else 2, format='OGG', subtype='VORBIS', compression_level=0.1) as f:
        for i in range(0, len(x), SR): f.write(x[i:i + SR])
def sound(name, count, loudness=-16, tail=-50, peak=None):
    def wrap(build):
        if ONLY and name not in ONLY: return build
        for i in range(count):
            x = finish(build(i, np.random.default_rng(zlib.crc32(f'{name}{i}'.encode()))), loudness, tail)
            if peak:   # put its loudest moment exactly where the game expects it
                late = int(np.argmax(level(x if x.ndim == 1 else x.mean(1), 20))) - int(peak * SR); x = x[late:] if late > 0 else np.concatenate([np.zeros((-late,) + x.shape[1:]), x]); n = 64; x[:n] *= np.linspace(0, 1, n) if x.ndim == 1 else np.linspace(0, 1, n)[:, None]
            write(f'{name}_{i + 1}', x)
        made[name] = count; return build
    return wrap

def pick(list, i): return list[i % len(list)]
def near(rng, much): return rng.uniform(-much, much)
SWORDS = 'parry_a parry_b parry_c parry_d clash_a'.split()

# ---------- The hero: quick, light, close to you ----------
@sound('step', 8, -25)
def _(i, r): x = fade(pitch(raw(pick(['step_b', 'step_c', 'step_d', 'step_e'], i)), near(r, 1.2) + (0 if i < 4 else -1.5)), 0.03, 0.045); return mix((x, 0, 0), (fade(high(r.standard_normal(2500) * 0.05, 2500), 0.004, 0.012), -8 + near(r, 3), 0.004))
@sound('jump', 3, -21)
def _(i, r): return mix((fade(pitch(raw('cloth_a', 0.15), pick([1, 2.5, -0.5], i)), 0.06, 0.05), 0, 0), (fade(raw(pick(['step_d', 'step_c', 'step_e'], i)), 0.03, 0.03), -3, 0), (whoosh(r, 0.34, 0.12, 1300), -8, 0.02), (fade(raw('rattle_a'), 0.06, 0.05), -18, 0.01))
@sound('land', 3, -19)
def _(i, r): return mix((fade(pitch(raw('land_a'), pick([0, -1.5, 1], i)), 0.06, 0.06), 0, 0), (fade(raw(pick(['step_c', 'step_e', 'step_b'], i)), 0.04, 0.05), -2, 0.012), (thump(62, 0.06), -6, 0), (fade(raw('rattle_a'), 0.08, 0.08), -17, 0.01))
@sound('slide', 3, -22)
def _(i, r): x = pitch(raw('slide_a'), pick([0, 1.5, -1.5], i)); return fade(mix((x, 0, 0), (high(pitch(raw('slide_a'), 5), 1500), -7, 0.05), (fade(raw('land_a'), 0.04, 0.04), -6, 0)), 0.42, 0.07)
@sound('wall', 2, -21)
def _(i, r): return mix((fade(raw(pick(['step_d', 'step_b'], i)), 0.04, 0.04), 0, 0), (fade(raw(pick(['step_c', 'step_e'], i)), 0.04, 0.04), -2, 0.13), (fade(high(raw('slide_a'), 900), 0.2, 0.08), -8, 0.02))
@sound('kick', 2, -20)
def _(i, r): return mix((fade(raw('land_a'), 0.05, 0.04), 0, 0), (whoosh(r, 0.3, 0.09, 1900), -8, 0.01))

# His weapons through the air. Short, and out of the way of what they hit
@sound('swing_sword', 5, -23)
def _(i, r): return mix((whoosh(r, 0.24, 0.085, 3000 * 2 ** (near(r, 3) / 12)), 0, 0), (fade(high(raw(pick(['swsword_a', 'swish_c'], i)), 350), 0.05, 0.03), -9, 0.03), (fade(raw('swgreat_a'), 0.08, 0.04), -12, 0.0))
@sound('swing_hammer', 3, -21)
def _(i, r): return mix((whoosh(r, 0.36, 0.14, 950 * 2 ** (near(r, 2) / 12)), 0, 0), (fade(pitch(raw('swhammer_a'), near(r, 1.5)), 0.12, 0.06), -3, 0.05))
@sound('swing_hook', 3, -22)
def _(i, r): return mix((whoosh(r, 0.28, 0.1, 2300 * 2 ** (near(r, 2) / 12)), 0, 0), (fade(piece(raw('swchain_a'), pick([0.0, 0.2, 0.33], i), 0.62), 0.16, 0.07), -6, 0))

# ---------- What a blow does ----------
def flesh(i, r, heavy=0.0):
    a = pitch(raw(pick(['cut_d', 'flesh_a', 'cloth_a'], i)), near(r, 1.5) - heavy); b = pitch(raw(pick(['cloth_a', 'cut_c', 'cut_b', 'cut_e'], i)), near(r, 2) - heavy)
    return mix((fade(a, 0.05, 0.05 + heavy * 0.01), 0, 0), (fade(b, 0.06, 0.06), -3, 0.006 + r.random() * 0.008), (thump(78 - heavy * 4, 0.05 + heavy * 0.01), -5, 0), (fade(raw(pick(['land_a', 'bodyfall_a'], i)), 0.05, 0.05), -7, 0.008))
@sound('cut', 7, -19)   # the crowd, several a second, so it is short and never rings
def _(i, r): return fade(low(flesh(i, r), 6500, 1), 0.1, 0.05)
@sound('cut_plate', 3, -18)
def _(i, r): return mix((fade(pitch(raw(pick(['plate_a', 'shield_a', 'hamplate_a'], i)), near(r, 1)), 0.05, 0.07), 0, 0), (flesh(i, r, 1), -3, 0.01))
@sound('guard', 5, -20)   # his guard is up: dull iron that tells you it did little
def _(i, r): return mix((fade(low(pitch(raw(pick(['shield_a', 'hamplate_a', 'plate_a'], i)), -2 + near(r, 1.5)), 3800), 0.03, 0.045), 0, 0), (fade(raw('hammerup_a'), 0.03, 0.03), -5, 0), (thump(95, 0.03), -7, 0))
@sound('open', 5, -17)   # he is open: this one goes in
def _(i, r): return mix((flesh(i, r, 1.5), 0, 0), (fade(pitch(raw(pick(['plate_a', 'hamplate_a'], i)), near(r, 1)), 0.03, 0.05), -5, 0), (thump(60, 0.09), -3, 0))
@sound('slash', 5, -17)
def _(i, r): return mix((whoosh(r, 0.22, 0.05, 2600), -6, 0), (flesh(i, r, 1), 0, 0.03), (fade(high(raw(pick(SWORDS, i)), 1800), 0.02, 0.05), -11, 0.03))
@sound('beat', 3, -23)   # on top of a slash that was on the beat
def _(i, r): return fade(high(pitch(raw('ring_a'), pick([0, 2, 4], i)), 1500), 0.04, 0.16)
@sound('combo', 2, -14)
def _(i, r): return hall(mix((flesh(i, r, 3), 0, 0), (fade(raw('slam_a'), 0.12, 0.16), -4, 0), (fade(raw(pick(['hamplate_a', 'plate_a'], i)), 0.05, 0.08), -5, 0.01), (thump(46, 0.2), 0, 0)), -15, 1.3)
@sound('combo_sharp', 2, -13)
def _(i, r): return hall(mix((flesh(i, r, 3), 0, 0), (fade(raw('slam_a'), 0.15, 0.2), -4, 0), (fade(raw(pick(['parry_a', 'parry_d'], i)), 0.05, 0.16), -5, 0), (fade(pitch(raw('ring_a'), -3), 0.1, 0.3), -12, 0.01), (thump(42, 0.28), 1, 0)), -12, 1.6)
@sound('break', 2, -13)   # his guard shatters
def _(i, r): return hall(mix((raw('break_a')[int((0.0 if i == 0 else 0.02) * SR):], 0, 0), (fade(pitch(raw('hamplate_a'), -4), 0.06, 0.1), -3, 0), (thump(44, 0.3, 2.6), 1, 0), (fade(pitch(raw('ring_a'), -7), 0.1, 0.25), -12, 0.02)), -13, 1.7)

# ---------- Steel on steel. The one sound the game is about, so it has a place in the mix that nothing else uses ----------
@sound('parry', 6, -15)
def _(i, r):
    a, b = raw(pick(SWORDS, i)), raw(pick(SWORDS, i + 2)); return hall(mix((fade(pitch(a, near(r, 1)), 0.03, 0.1), 0, 0), (fade(pitch(b, -3 + near(r, 1)), 0.02, 0.07), -6, 0.004), (fade(raw('scrape_a'), 0.06, 0.05), -14, 0.02), (thump(88, 0.05), -6, 0)), -19, 1.2)
@sound('parry_perfect', 4, -12)
def _(i, r):
    a, b = raw(pick(['parry_b', 'parry_a', 'parry_d', 'parry_c'], i)), raw(pick(['parry_d', 'parry_c', 'parry_b', 'parry_a'], i))
    return hall(mix((fade(a, 0.05, 0.22), 0, 0), (fade(pitch(b, 3 + near(r, 0.6)), 0.03, 0.12), -6, 0.003), (fade(pitch(raw('ring_a'), pick([0, 0.5, -0.5, 1], i)), 0.25, 0.4), -7, 0.004), (fade(raw('taiko_a'), 0.05, 0.1), -5, 0), (thump(52, 0.16, 2.2), -1, 0)), -13, 2.0, 5200)
@sound('clash', 3, -15)   # he knocks your blade away
def _(i, r): return hall(mix((fade(pitch(raw(pick(['hamplate_a', 'shield_a', 'plate_a'], i)), -2), 0.05, 0.1), 0, 0), (fade(pitch(raw(pick(SWORDS, i + 1)), -4), 0.04, 0.12), -3, 0), (fade(raw('scrape_a'), 0.12, 0.08), -7, 0.05), (thump(58, 0.1), -3, 0)), -17, 1.2)
@sound('miss', 3, -27)   # too early, too late or dropped: a dull scuff, not a buzzer
def _(i, r): return mix((fade(low(pitch(raw('hammerup_a'), pick([0, 2, -2], i)), 1800), 0.03, 0.03), 0, 0), (fade(high(raw('cloth_a', 0.15), 400), 0.03, 0.03), -7, 0))
@sound('dodge', 3, -20)
def _(i, r): return mix((whoosh(r, 0.45, 0.12, 1700 * 2 ** (near(r, 2) / 12), hiss=0.3), 0, 0), (fade(high(raw('cloth_a'), 500), 0.08, 0.06), -9, 0.02))

# ---------- A blow on its way. The loudest moment is the moment it lands ----------
@sound('wind_light', 4, -20, peak=0.20)     # the crowd, and anyone quick. Peak at 0.20
def _(i, r): return mix((whoosh(r, 0.32, 0.20, 2700 * 2 ** (near(r, 2) / 12)), 0, 0), (swell(fade(high(raw('scrape_a'), 3500), 0.2, 0.03), 0.16), -15, 0.03))
@sound('wind_blade', 4, -19, peak=0.24)     # the blood knight: a long blade, with steel in it. Peak at 0.24
def _(i, r): return mix((whoosh(r, 0.40, 0.24, 2100 * 2 ** (near(r, 2) / 12)), 0, 0), (swell(fade(high(raw('draw_a'), 2200), 0.24, 0.03), 0.22), -11, 0.0), (fade(raw('swgreat_a'), 0.16, 0.05), -12, 0.06))
@sound('wind_heavy', 4, -17, peak=0.30)     # the brute: a slab of iron. Peak at 0.30
def _(i, r): return mix((whoosh(r, 0.52, 0.30, 720 * 2 ** (near(r, 2) / 12)), 0, 0), (whoosh(r, 0.50, 0.29, 1700), -10, 0), (swell(fade(pitch(raw('swhammer_a'), -2), 0.14, 0.05), 0.08), -8, 0.19))
@sound('wind_king', 4, -16, peak=0.30)      # the king: a greatsword, and something behind it that is not air. Peak at 0.30
def _(i, r):   # under the blade, his own weight drawn in: an impact run backwards, so it ends as the blow lands
    pull = back(fade(pitch(raw('giantland_a'), near(r, 1)), 0.02, 0.12)[:int(0.30 * SR)]); return hall(mix((whoosh(r, 0.54, 0.30, 800 * 2 ** (near(r, 2) / 12)), 0, 0), (whoosh(r, 0.50, 0.30, 2200), -7, 0), (pull, -7, 0), (swell(fade(high(raw('scrape_a'), 2500), 0.28, 0.03), 0.26), -17, 0.02)), -20, 1.0)
@sound('warn', 3, -18, peak=0.50)           # a red blow, one you cannot parry: low, hollow, rising, gone. Nothing else sounds like it. Peak at 0.50
def _(i, r):
    n = int(0.50 * SR); iron = back(fade(pitch(raw('hamplate_a'), pick([-9, -8, -10], i)), 0.02, 0.16)[:n]); stone = back(fade(pitch(raw('slam_a'), pick([-3, -2, -4], i)), 0.03, 0.15)[:n]); edge = back(fade(pitch(raw('scrape_a'), pick([-10, -9, -11], i)), 0.05, 0.14)[:n])
    deep = back(fade(pitch(raw('sub_a'), pick([7, 8, 6], i)), 0.04, 0.16)[:n]); at = lambda x: 0.50 - len(x) / SR; y = mix((band(iron, 220, 1700), 2, at(iron)), (band(stone, 200, 1300), 2, at(stone)), (low(edge, 2600, 1), -12, at(edge)), (deep, -9, at(deep))); y = y[:n]; y[-200:] *= np.linspace(1, 0, 200); return hall(y, -16, 0.9)
@sound('wave', 2, -16, peak=0.55)           # the king's wave down the hall. Peak at 0.55
def _(i, r):
    x = pitch(raw('wave_a'), pick([1, -1], i)); k = int(np.argmax(level(x, 40))); a = max(0, k - int(0.55 * SR)); x = x[a:k + int(0.5 * SR)]; x = swell(x, 0.5); return mix((x, 0, 0.55 - (k - a) / SR), (whoosh(r, 0.85, 0.55, 1300), -4, 0), (whoosh(r, 0.85, 0.55, 260), -5, 0))
@sound('slam', 3, -13)           # iron into stone
def _(i, r): return hall(mix((raw('slam_a')[:int(1.3 * SR)], -1, 0), (fade(pitch(raw('giantland_a'), pick([0, 1.5, -1.5], i)), 0.2, 0.25), 0, 0), (fade(raw(pick(['bones_a', 'break_a'], i)), 0.1, 0.12), -12, 0.05), (thump(40, 0.3, 2.4), 0, 0)), -15, 1.7)
@sound('charge', 2, -19)         # the lancer runs at you
def _(i, r): x = raw('charge_a'); a = 1.45 if i == 0 else 1.1; x = piece(x, a, a + 1.25); t = np.linspace(0, 1, len(x)); return pitch(x, 2 - i) [:int(1.2 * SR)] * np.resize((0.25 + 0.75 * t ** 1.5), int(1.2 * SR))[:len(pitch(x, 2 - i)[:int(1.2 * SR)])]

# ---------- Voices. Breath, effort and weight. Nobody talks and nobody laughs ----------
@sound('grunt_die', 5, -23)      # a hooded cultist: a hoarse breath
def _(i, r): return fade(pitch(raw(pick(['gruntdie_a', 'gruntdie_c', 'gruntdie_e', 'gruntatk_a', 'gruntdie_b'], i), 0.12), near(r, 1.2) - 0.5), 0.3, 0.09)
@sound('grunt_effort', 3, -25)
def _(i, r): return fade(pitch(raw('gruntatk_a', 0.12), pick([0, 1.5, -1.5], i)), 0.16, 0.06)
@sound('bones', 3, -20)          # the shieldman is a skeleton
def _(i, r): return fade(pitch(raw('bones_a'), pick([0, 2, -2], i)), 0.3, 0.12)
def wolf(x, down): x = pitch(x, -down); return mix((drive(x, 2), 0, 0), (low(pitch(x, -7), 400), -6, 0), (high(drive(x, 4), 700), -9, 0))   # a bigger chest under it, and grit a phone can still play
@sound('wolf_snarl', 4, -20)     # it crouches
def _(i, r): return fade(wolf(raw(pick(['snarl_c', 'snarl_a', 'snarl_d', 'snarl_b'], i), 0.2), 1 + near(r, 0.6)), 0.34, 0.1)
@sound('wolf_bark', 4, -17)      # it leaps
def _(i, r): return fade(wolf(raw(pick(['lunge_b', 'lunge_c', 'lunge_d', 'lunge_a'], i), 0.2), 2.5 + near(r, 0.6)), 0.2, 0.06)
@sound('wolf_die', 3, -21)       # the same bark, choked
def _(i, r): return mix((fade(wolf(raw(pick(['lunge_d', 'lunge_a', 'lunge_c'], i), 0.2), 5.5 + near(r, 0.6)), 0.09, 0.05), 0, 0), (fade(low(wolf(raw(pick(['snarl_d', 'snarl_c', 'snarl_a'], i), 0.2), 4), 2200), 0.1, 0.1), -7, 0.07))
@sound('minion_die', 3, -23)
def _(i, r): x = raw('miniondie_a'); v = pitch(piece(x, *pick([(0, 0.42), (0.78, 1.3), (0, 0.42)], i)), pick([-5, -4, -6.5], i)); return fade(mix((low(drive(v, 3), 3200), 0, 0), (pitch(raw('minionhiss_a'), pick([-1, 1, -2], i))[:int(0.4 * SR)], -5, 0)), 0.24, 0.07)
@sound('minion_hiss', 2, -27)
def _(i, r): return fade(pitch(raw('minionhiss_a'), pick([1, 3], i)), 0.35, 0.12)
@sound('blade_effort', 4, -21)   # a knight behind a closed visor
def _(i, r): return fade(helm(pitch(raw(pick(['bladeeffort_b', 'bladeeffort_c', 'bladeeffort_d', 'bladeeffort_e'], i)), -2 + near(r, 0.8)), (420, 980, 1900)), 0.16, 0.06)
@sound('blade_die', 3, -20)
def _(i, r): return mix((fade(helm(pitch(raw(pick(['bladedie_a', 'gruntdie_a', 'bladedie_a'], i), 0.12), pick([-1, -2, -3], i)), (420, 980, 1900)), 0.5, 0.15), 0, 0), (fade(raw('bodyfall_a'), 0.5, 0.15), -5, 0.35), (fade(raw('rattle_a'), 0.3, 0.15), -14, 0.36))
@sound('twin_effort', 3, -25)    # the twin hardly makes a sound
def _(i, r): return fade(pitch(high(raw(pick(['bladeeffort_e', 'bladeeffort_d', 'bladeeffort_b'], i)), 500), 2.5 + near(r, 1)), 0.08, 0.05)
@sound('twin_die', 2, -21)
def _(i, r): return mix((fade(pitch(raw('herohurt_a', 0.1), pick([-1, 1], i)), 0.2, 0.1), 0, 0), (fade(raw('bodyfall_a'), 0.5, 0.15), -5, 0.3), (fade(high(raw('parry_c'), 2500), 0.03, 0.1), -16, 0.62))
def brute(name, i, r, down=3.0): x = pitch(raw(name, 0.1), -down + near(r, 0.7)); return mix((helm(x, (190, 430, 860), 0.5), 0, 0), (low(pitch(raw(name, 0.1), -down - 7), 500), -7, 0))
@sound('brute_effort', 4, -18)   # a very large man
def _(i, r): return hall(fade(brute(pick(['bruteeffort_b', 'bruteeffort_c', 'bruteeffort_d', 'bruteeffort_e'], i), i, r), 0.3, 0.08), -20, 1.0)
@sound('brute_hurt', 3, -18)
def _(i, r): return hall(fade(brute(pick(['brutehurt_a', 'bruteeffort_d', 'brutehurt_a'], i), i, r, pick([2.5, 5, 4], i)), 0.35, 0.1), -19, 1.0)
@sound('brute_die', 1, -16)
def _(i, r): return hall(mix((fade(brute('brutedie_a', i, r, 2.5), 1.6, 0.3), 0, 0), (fade(pitch(raw('giantland_a'), 1), 0.3, 0.3), -2, 1.15), (fade(raw('break_a'), 0.3, 0.2), -10, 1.17)), -16, 1.5)
def king(name, i, r, down=4.0):   # the same kind of layers, but lower, hollow, and with a second voice under the first
    x = pitch(raw(name, 0.1), -down + near(r, 0.6)); under = low(pitch(raw(name, 0.1), -down - 12), 420); iron = band(pitch(raw(name, 0.1), -down + 0.35), 240, 1500); return mix((helm(x, (150, 340, 610, 1100), 0.7), 0, 0), (drive(under, 2.5), -5, 0.012), (iron, -9, 0.021))
@sound('king_effort', 5, -17)
def _(i, r): return hall(fade(king(pick(['kingeffort_c', 'kingeffort_d', 'kingeffort_e', 'kingeffort_b', 'kingeffort_a'], i), i, r, 3.5), 0.45, 0.12), -14, 1.5, 2600)
@sound('king_hurt', 3, -16)
def _(i, r): return hall(fade(king('kinghurt_a', i, r, pick([3, 5, 1.5], i)), 0.55, 0.15), -14, 1.5, 2600)
@sound('king_roar', 3, -12)
def _(i, r): return hall(mix((fade(king('kingroar_a', i, r, pick([3, 4.5, 2], i)), 1.5, 0.35), 0, 0), (fade(raw('giantland_a'), 0.4, 0.4), -5, 0), (thump(36, 0.6), -2, 0)), -12, 2.4, 2800)
@sound('king_breath', 2, -24)
def _(i, r): return hall(fade(king('kingbreath_a', i, r, pick([2, 4], i)), 1.7, 0.35), -13, 1.4, 2400)
@sound('king_die', 1, -13)
def _(i, r): return hall(mix((fade(king('kingdie_a', i, r, 2), 2.6, 0.5), 2, 0), (fade(king('kinghurt_a', i, r, 4), 0.5, 0.2), -2, 0), (fade(pitch(raw('giantland_a'), -2), 0.5, 0.5), 0, 2.15), (fade(raw('break_a'), 0.4, 0.3), -7, 2.17), (raw('embers_a'), -14, 2.3)), -12, 2.6, 2800)
@sound('giant_step', 4, -19)     # the brute and the king on the move
def _(i, r): x = raw('giantstep_a', 0.1); k = pick([(0, 1.1), (1.68, 2.7)], i); return hall(mix((fade(pitch(piece(x, *k), near(r, 1.5) - (i // 2) * 1.5), 0.2, 0.15), 0, 0), (fade(raw('rattle_a'), 0.1, 0.1), -15, 0.02), (thump(44, 0.12), -4, 0)), -17, 1.0)
@sound('king_land', 2, -13)      # out of the air onto the spot you stood on
def _(i, r): return hall(mix((raw('giantland_a'), 0, 0), (raw('slam_a')[:int(1.2 * SR)], -2, 0.005), (fade(raw('break_a'), 0.2, 0.2), -9, 0.01), (thump(35, 0.5, 2.5), 2, 0)), -13, 2.2)
@sound('hero_effort', 3, -27)    # he is nearly silent too
def _(i, r): return fade(pitch(raw('heroeffort_a', 0.12), pick([0, 1, -1], i)), 0.14, 0.05)
@sound('hero_hurt', 4, -19)
def _(i, r): return fade(pitch(raw(pick(['herohurt_a', 'herohurt_c', 'herohurt_e', 'herohurt_a'], i), 0.12), pick([0, 0, 0, -1.5], i)), 0.3, 0.1)
@sound('struck', 3, -14)         # you are hit
def _(i, r): return mix((flesh(i, r, 2), 0, 0), (fade(pitch(raw('bodyfall_a'), -2), 0.08, 0.1), -2, 0), (thump(48, 0.2, 2.4), 2, 0), (fade(low(raw('plate_a'), 2500), 0.03, 0.05), -8, 0))
@sound('fall', 1, -17)           # the last one
def _(i, r): return hall(mix((fade(pitch(raw('herohurt_c', 0.12), -2), 0.4, 0.2), 0, 0), (raw('bodyfall_a'), 0, 0.42), (thump(38, 0.5), 0, 0)), -12, 2.2, 2600)

# ---------- The hall ----------
@sound('portal', 2, -17, peak=0.90)         # through a veil, and into the gate. It pulls, then lets go at 0.9
def _(i, r): x = raw('portal_a', 0.02); k = int(np.argmax(level(x, 20))); x = x[max(0, k - int(0.9 * SR)):]; return hall(mix((swell(pitch(x, pick([0, 2], i)), 0.5), 0, 0), (thump(40, 0.4), 0, 0.9 / 2 ** (pick([0, 2], i) / 12)), (whoosh(r, 1.3, 0.85, 1100), -9, 0)), -12, 2.0, 3000)
@sound('power', 2, -19)
def _(i, r): x = raw('portal_a', 0.02); k = int(np.argmax(level(x, 20))); pull = swell(x[max(0, k - int(0.42 * SR)):k + int(0.1 * SR)], 0.4); return hall(mix((pull, -2, 0), (fade(pitch(raw('taiko_a'), pick([-4, -5], i)), 0.1, 0.15), 0, 0.42), (fade(raw('embers_a', 0.2), 0.7, 0.25), -9, 0.36), (fade(pitch(raw('ring_a'), -9), 0.1, 0.25), -15, 0.42)), -13, 1.8)
@sound('life', 1, -20)
def _(i, r): beat = lambda q: fade(low(pitch(raw('taiko_a'), q), 500), 0.05, 0.1); return hall(mix((beat(-7), 0, 0), (beat(-9), -3, 0.24), (fade(raw('bell_a'), 0.3, 0.45), -9, 0.24), (fade(raw('embers_a', 0.2), 0.6, 0.3), -14, 0.2)), -12, 1.8)
@sound('fight', 2, -14)          # they stop you
def _(i, r): return hall(mix((fade(raw('hit_a'), 0.5, 0.35), 0, 0), (fade(pitch(raw('taiko_a'), pick([-3, -5], i)), 0.2, 0.2), -2, 0), (fade(raw('draw_a'), 0.3, 0.1), -10, 0.05)), -14, 1.8)
@sound('king_comes', 1, -12)
def _(i, r): return hall(mix((raw('hit_a'), 0, 0), (fade(pitch(raw('bell_a'), -12), 1.6, 0.8), -5, 0), (fade(raw('giantland_a'), 0.5, 0.5), -3, 0), (thump(33, 0.9), 0, 0)), -11, 3.0, 2600)
@sound('chain_lost', 1, -28)
def _(i, r): return fade(low(pitch(raw('chainup_a'), -5), 2200), 0.25, 0.1)

# ---------- The pages: iron, stone and the forge, so they belong to the same hall ----------
@sound('tap', 3, -26)
def _(i, r): return mix((fade(low(pitch(raw('latch_a'), pick([-5, -4, -6], i)), 5000), 0.015, 0.015), 0, 0), (thump(150, 0.02), -7, 0))
@sound('choose', 2, -24)
def _(i, r): return mix((fade(pitch(raw('hammerup_a'), pick([2, 3], i)), 0.04, 0.03), 0, 0), (fade(high(raw('latch_a'), 800), 0.02, 0.02), -9, 0.0), (fade(high(raw('ring_a'), 2500), 0.02, 0.07), -20, 0.005))
@sound('locked', 1, -23)
def _(i, r): return fade(raw('locked_a'), 0.25, 0.1)
@sound('take_sword', 1, -21)
def _(i, r): return fade(raw('draw_a'), 0.5, 0.15)
@sound('take_hammer', 1, -20)
def _(i, r): return mix((raw('hammerup_a'), 0, 0), (fade(pitch(raw('hamplate_a'), -5), 0.03, 0.08), -8, 0.02), (thump(70, 0.06), -6, 0))
@sound('take_hook', 1, -22)
def _(i, r): return fade(raw('chainup_a'), 0.5, 0.1)
@sound('buy', 1, -18)
def _(i, r): return hall(mix((fade(raw('anvil_a'), 0.2, 0.25), 0, 0), (fade(piece(raw('coins_a'), 0.25, 1.1), 0.4, 0.15), -9, 0.16)), -15, 1.4)
@sound('raise', 2, -21)
def _(i, r): return hall(mix((fade(pitch(raw('anvil_a'), pick([3, 5], i)), 0.06, 0.16), 0, 0), (fade(pitch(raw('taiko_a'), -2), 0.06, 0.08), -4, 0)), -16, 1.2)
@sound('bank', 1, -20)
def _(i, r): return fade(raw('coins_a'), 1.0, 0.25)
@sound('count', 1, -20)
def _(i, r): return mix((fade(raw('taiko_a'), 0.06, 0.09), 0, 0), (fade(high(raw('latch_a'), 1500), 0.01, 0.02), -14, 0))

# ---------- What never stops. Each is a whole circle already, so the game just loops it ----------
def ring(name, seconds, loudness, shape=lambda x: x, mono=False, lead=0.5):
    """Loops: the last half second fades into the start, so the end runs on into the beginning."""
    if ONLY and name not in ONLY: return
    x, sr = sf.read(f'{HERE}/music/l_{name}.mp3'); x = resample(x, int(len(x) * SR / sr)); x = shape(x); n, k = int(seconds * SR), int(lead * SR); a = int(0.5 * SR); y = x[a:a + n].copy(); t = np.linspace(0, np.pi / 2, k)[:, None]
    y[-k:] = y[-k:] * np.cos(t) + x[a - k:a] * np.sin(t); y = y.mean(1) if mono else y; s = y if mono else y.mean(1); y = y * db(loudness) / np.sqrt((high(s, 60, 1) ** 2).mean()); y = np.clip(y, -0.95, 0.95); write('loop_' + name, y); made['loop_' + name] = 1
def crickets(n, sides): x, _ = sf.read(f'{HERE}/music/l_crickets.mp3'); return high(np.resize(x, (n, sides)), 4800, 4) * 0.35   # above 4 kHz, which belongs to steel
ring('hall', 10.5, -30, lambda x: low(high(x, 35), 5000))
ring('forest', 10.5, -30, lambda x: low(high(x, 60), 6000) + crickets(len(x), len(x[0])))
ring('wind', 10.5, -28, lambda x: high(x, 160))
ring('saw', 10.5, -26, lambda x: high(x, 120), True)
ring('portal', 10.5, -28, lambda x: high(x, 35))
ring('heart', 10.5, -24, lambda x: low(high(x, 30), 400), True)
print(len(made), 'sounds,', sum(made.values()), 'files')
