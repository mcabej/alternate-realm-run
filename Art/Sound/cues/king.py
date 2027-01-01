"""Not a man any more: low, hollow, with a second voice an octave under the first. He roars at the start and at each third of his health, and you hear him breathe between attacks."""
from studio import *

takes(
    'Demonic warlord, one very deep controlled growling exhale while striking, resonant iron helmet, no words',
    'Demonic warlord hurt, very deep guttural snarl through clenched teeth, resonant iron helmet, no words',
    'Demonic warlord roaring in rage, enormous deep guttural roar inside an iron helmet, large stone hall, no words',
    'Giant demonic warlord dying, long deep failing breath and rattling growl inside an iron helmet, no words',
    'Demonic warlord breathing slowly inside an iron helmet, one deep menacing breath, close',
    "Inhuman warlord's voice, one very low guttural growl on a hard exhale as he strikes, hollow iron helmet resonance, controlled, no words",
    begins=0.1,
    kingbreath_a='Xu2qv6ZxHZVKTHbd4ZkC', kingdie_a='METMJvtKevwpiZyQHqPT', kingeffort_a='cNyev6GBBcFymCMHFvsn',
    kingeffort_b='jT9fGhtYno1NYjKVl7Ig', kingeffort_c='D6UCQu2e45JZ4u2NxwnM', kingeffort_d='leAaLqqUCwjqXs805Pv7',
    kingeffort_e='D0tZVdFU6yYrlLvNhZci', kinghurt_a='TUJsnEun0NCBh7ulrfav', kingroar_a='G5AoQgTbV86rYfJSfidc',
)
takes(
    'Giant in full plate armour landing from a great height on stone, deep boom, iron crash, dust',
    giantland_a='ukPhXNF9HQvWO34rJzJ4',
)

def king(name, i, r, down=4.0):   # the same kind of layers, but lower, hollow, and with a second voice under the first
    x = pitch(raw(name), -down + near(r, 0.6)); under = low(pitch(raw(name), -down - 12), 420); iron = band(pitch(raw(name), -down + 0.35), 240, 1500); return mix((helm(x, (150, 340, 610, 1100), 0.7), 0, 0), (drive(under, 2.5), -5, 0.012), (iron, -9, 0.021))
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
@sound('king_land', 2, -13)      # out of the air onto the spot you stood on
def _(i, r): return hall(mix((raw('giantland_a'), 0, 0), (raw('slam_a')[:int(1.2 * SR)], -2, 0.005), (fade(raw('break_a'), 0.2, 0.2), -9, 0.01), (thump(35, 0.5, 2.5), 2, 0)), -13, 2.2)
@sound('king_comes', 1, -12)
def _(i, r): return hall(mix((raw('hit_a'), 0, 0), (fade(pitch(raw('bell_a'), -12), 1.6, 0.8), -5, 0), (fade(raw('giantland_a'), 0.5, 0.5), -3, 0), (thump(33, 0.9), 0, 0)), -11, 3.0, 2600)
@sound('wind_king', 4, -16, peak=0.30)      # the king: a greatsword, and something behind it that is not air
def _(i, r):   # under the blade, his own weight drawn in: an impact run backwards, so it ends as the blow lands
    pull = back(fade(pitch(raw('giantland_a'), near(r, 1)), 0.02, 0.12)[:int(0.30 * SR)]); return hall(mix((whoosh(r, 0.54, 0.30, 800 * 2 ** (near(r, 2) / 12)), 0, 0), (whoosh(r, 0.50, 0.30, 2200), -7, 0), (pull, -7, 0), (swell(fade(high(raw('scrape_a'), 2500), 0.28, 0.03), 0.26), -17, 0.02)), -20, 1.0)
@sound('wave', 2, -16, peak=0.55)           # the king's wave down the hall
def _(i, r):
    x = pitch(raw('wave_a'), pick([1, -1], i)); k = int(np.argmax(level(x, 40))); a = max(0, k - int(0.55 * SR)); x = x[a:k + int(0.5 * SR)]; x = swell(x, 0.5); return mix((x, 0, 0.55 - (k - a) / SR), (whoosh(r, 0.85, 0.55, 1300), -4, 0), (whoosh(r, 0.85, 0.55, 260), -5, 0))
