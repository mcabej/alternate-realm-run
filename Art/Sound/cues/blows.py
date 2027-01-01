"""What a blow does."""
from studio import *

takes(
    'Tight deep sub bass impact thump, short, dry, no metal',
    'Sword hitting a heavy iron shield, dull blunt metallic clank, dry',
    'Sword blade biting into thick plate armour, blunt metal crunch, dry, close-mic',
    'Fast sword slash ripping through heavy cloth and leather, crisp, dry',
    'Sword slicing deep into a body, crisp slice and short meaty thud, dry',
    'Sword slicing deep through leather and body, one single wet heavy cut, tight, dry, cinematic, no voice',
    'War hammer smashing plate armour, massive blunt metal impact, short, dry',
    'Single low hit on a large taiko drum, tight, dry',
    'Thick plate armour cracking apart, one huge metallic crack, deep impact, fragments falling',
    'Massive greatsword smashed into a stone floor, deep boom, cracking rubble, large hall',
    'Low ominous metallic drone swelling quickly in volume and pitch, then stopping dead, tense warning',
    'Heavy body falling onto stone, cloth and leather, a sword clattering beside it',
    cut_b='iVGS0BhMEVfvyJhhkMBC', cut_c='af8K1N3OfYT8t4mSVZg9', cut_d='1OoDhLlsM1b6CRwLqSJx',
    cut_e='Z3fOXQyIbaDfAkZiGopt', flesh_a='lpQpOnvmTFuQMigZa7O1', bodyfall_a='GLXOvIp9ibCUBUyzFaq6',
    plate_a='KqKlrDsX3a7q7D2pqdG0', shield_a='WdencfsldksLLZ5HbZBt', hamplate_a='2bmCL8vdTgLmqL4VWtYD',
    break_a='KLTGl7beyfHMHNAzWx97', slam_a='QQvvrzjMOtoD6X4ycJDW', taiko_a='Q4pmrrIwXDHdvOijYwGz',
    sub_a='656843o8JacdrfhgIn8P',
)
takes(
    'Single katana parry, two heavy steel blades clash once, sharp bright transient, long pure ringing metal resonance, dry, close-mic',
    'Two heavy steel swords clash once, hard sharp impact, dry, close-mic',
    'Sword blade sliding fast along another blade, short gritty metallic scrape, dry',
    'Sword blade ringing after being struck, pure singing steel resonance, long smooth decay',
    parry_a='TgMIdnQghYl6OsynaFgH', parry_b='lIkyQ6KjtqIrt7nYhiSQ', parry_c='6GALUYFlh19COjVWWqhN',
    parry_d='f3uhd9OPVgRPI8vB59pF', clash_a='lAguNQNULDu89q1mZlX6', ring_a='Kw5MEMhVaTaMe9QOfO47',
    scrape_a='lZ0UVo4N2Xl6nrJOZpmV',
)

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

# Steel on steel. The one sound the game is about, so it has a place in the mix that nothing else uses
SWORDS = 'parry_a parry_b parry_c parry_d clash_a'.split()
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
def _(i, r): return mix((fade(low(pitch(raw('hammerup_a'), pick([0, 2, -2], i)), 1800), 0.03, 0.03), 0, 0), (fade(high(raw('cloth_a'), 400), 0.03, 0.03), -7, 0))
