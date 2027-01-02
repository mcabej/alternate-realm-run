"""A blow on its way. The loudest moment is the moment it lands."""
from shared import *

@sound('wind_light', 4, -20, peak=0.20)     # the crowd, and anyone quick
def _(i, r): return mix((whoosh(r, 0.32, 0.20, 2700 * 2 ** (near(r, 2) / 12)), 0, 0), (swell(fade(high(raw('scrape_a'), 3500), 0.2, 0.03), 0.16), -15, 0.03))
@sound('wind_blade', 4, -19, peak=0.24)     # the blood knight: a long blade, with steel in it
def _(i, r): return mix((whoosh(r, 0.40, 0.24, 2100 * 2 ** (near(r, 2) / 12)), 0, 0), (swell(fade(high(raw('draw_a'), 2200), 0.24, 0.03), 0.22), -11, 0.0), (fade(raw('swgreat_a'), 0.16, 0.05), -12, 0.06))
@sound('wind_heavy', 4, -17, peak=0.30)     # the brute: a slab of iron
def _(i, r): return mix((whoosh(r, 0.52, 0.30, 720 * 2 ** (near(r, 2) / 12)), 0, 0), (whoosh(r, 0.50, 0.29, 1700), -10, 0), (swell(fade(pitch(raw('swhammer_a'), -2), 0.14, 0.05), 0.08), -8, 0.19))
@sound('warn', 3, -18, peak=0.50)           # a black blow, one you cannot parry: low, hollow, rising, gone. Nothing else sounds like it
def _(i, r):
    n = int(0.50 * SR); iron = back(fade(pitch(raw('hamplate_a'), pick([-9, -8, -10], i)), 0.02, 0.16)[:n]); stone = back(fade(pitch(raw('slam_a'), pick([-3, -2, -4], i)), 0.03, 0.15)[:n]); edge = back(fade(pitch(raw('scrape_a'), pick([-10, -9, -11], i)), 0.05, 0.14)[:n])
    deep = back(fade(pitch(raw('sub_a'), pick([7, 8, 6], i)), 0.04, 0.16)[:n]); at = lambda x: 0.50 - len(x) / SR; y = mix((band(iron, 220, 1700), 2, at(iron)), (band(stone, 200, 1300), 2, at(stone)), (low(edge, 2600, 1), -12, at(edge)), (deep, -9, at(deep))); y = y[:n]; y[-200:] *= np.linspace(1, 0, 200); return hall(y, -16, 0.9)
@sound('slam', 3, -13)           # iron into stone
def _(i, r): return hall(mix((raw('slam_a')[:int(1.3 * SR)], -1, 0), (fade(pitch(raw('giantland_a'), pick([0, 1.5, -1.5], i)), 0.2, 0.25), 0, 0), (fade(raw(pick(['bones_a', 'break_a'], i)), 0.1, 0.12), -12, 0.05), (thump(40, 0.3, 2.4), 0, 0)), -15, 1.7)
