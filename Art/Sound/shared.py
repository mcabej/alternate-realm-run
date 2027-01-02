"""What more than one subject is made of: the recordings any file in cues may use, and the layers built from them."""
from studio import *

# ---------- Steel ----------
takes('Single katana parry, two heavy steel blades clash once, sharp bright transient, long pure ringing metal resonance, dry, close-mic',
    parry_a='TgMIdnQghYl6OsynaFgH', parry_b='lIkyQ6KjtqIrt7nYhiSQ', parry_c='6GALUYFlh19COjVWWqhN', parry_d='f3uhd9OPVgRPI8vB59pF')
takes('Two heavy steel swords clash once, hard sharp impact, dry, close-mic', clash_a='lAguNQNULDu89q1mZlX6')
takes('Sword blade ringing after being struck, pure singing steel resonance, long smooth decay', ring_a='Kw5MEMhVaTaMe9QOfO47')
takes('Sword blade sliding fast along another blade, short gritty metallic scrape, dry', scrape_a='lZ0UVo4N2Xl6nrJOZpmV')
takes('Sword drawn quickly from a scabbard, short clean metallic slide', draw_a='dgH9oWRbtPuCrHaYKVEj')
SWORDS = 'parry_a parry_b parry_c parry_d clash_a'.split()

# ---------- Iron, stone and bone ----------
takes('Sword blade biting into thick plate armour, blunt metal crunch, dry, close-mic', plate_a='KqKlrDsX3a7q7D2pqdG0')
takes('War hammer smashing plate armour, massive blunt metal impact, short, dry', hamplate_a='2bmCL8vdTgLmqL4VWtYD')
takes('Thick plate armour cracking apart, one huge metallic crack, deep impact, fragments falling', break_a='KLTGl7beyfHMHNAzWx97')
takes("Heavy knight's plate armour moving suddenly, short iron rattle and clink", rattle_a='tsSFQXXFgvJaXO9V7q0S')
takes('Heavy wooden and iron war hammer lifted off stone, short thunk', hammerup_a='reZ6zcIcXWOq3aVdhDiV')
takes('Heavy iron chain picked up, short rattle, dry', chainup_a='Ztvx7vx6iOShL7L5dTWM')
takes('Massive greatsword smashed into a stone floor, deep boom, cracking rubble, large hall', slam_a='QQvvrzjMOtoD6X4ycJDW')
takes('Giant in full plate armour landing from a great height on stone, deep boom, iron crash, dust', giantland_a='ukPhXNF9HQvWO34rJzJ4')
takes('Undead skeleton collapsing, dry bones shattering and scattering on stone, short hollow rasp', bones_a='dknNBFdFGFfkQwY4e2nb')

# ---------- Drums, bells and embers ----------
takes('Single low hit on a large taiko drum, tight, dry', taiko_a='Q4pmrrIwXDHdvOijYwGz')
takes('Tight deep sub bass impact thump, short, dry, no metal', sub_a='656843o8JacdrfhgIn8P')
takes('Dark cinematic low brass and string hit with sub boom, one single hit, long tail, large hall', hit_a='AQgpAzLrxG30owefpC3k')
takes('Large low bronze temple bell struck once softly, dark warm tone, long decay', bell_a='Arg6wBOAPynQGnGqciyw')
takes('Body dissolving into fine ash and embers, soft airy crackle, delicate fading shimmer, no melody', embers_a='6mCSh6T6CAqeeDRyDzeR')

# ---------- Voices ----------
takes("Swordsman's voice, one sharp forceful breath out as he strikes, muffled behind a closed steel visor, realistic, dry, no words",
    bladeeffort_b='ojkszTZAn48FU8PG2muD', bladeeffort_c='y9Ib043r2ygtmyN0kI02', bladeeffort_d='MjDsNGZwsDVDu9JkKwPn', bladeeffort_e='uRoLoo6V6KIenADtV8Ku')
takes('Low hoarse man dying, short breathy groan cut off, realistic, dry, close-mic, no words', begins=0.12, gruntdie_a='noWqmQIeqGXoNgCe5cV2')
takes('Young man hit hard, short pained gasp through clenched teeth, realistic, dry, no words', begins=0.1, herohurt_a='Hfo3pENBGHlhgFG8btK9')

# ---------- Wolves ----------
takes('Large wolf, one short deep guttural snarl through bared teeth, close-mic, dry, no echo',
    begins=0.2, snarl_a='opMWA1npTqjvP15PT2Nh', snarl_b='4sBnKFmMvoNPYPYvRV0Z', snarl_c='NYvctrWWxJBZRaUyJKjF', snarl_d='2OqJlCMwPHHszNFZA7rx')
takes('Large wolf lunging, one savage short bark-growl ending in a jaw snap, close-mic, dry, no echo',
    begins=0.2, lunge_a='Shtg1quwsJxTHGL7oxY2', lunge_b='tfKu1OYU1Z9GxHdDvCzv', lunge_c='CE1OlZHrjb2GAinySA0q', lunge_d='0FXwKQGLrVdHJWSCt3sh')

# ---------- Air ----------
takes('Wide blade of energy rushing toward and past the listener, airy tearing roar, doppler pass-by', wave_a='XQpQIu2AvhAozk31s48v')
takes('Heavy war hammer swung through air, thick low whoosh, no impact', swhammer_a='wJDrSqerTZDyktkZSzrW')
takes('Huge greatsword swung slowly and hard through air, deep heavy whoosh, no impact', swgreat_a='Rp4ldCG6sYXB2u7fb6lv')

def whoosh(rng, seconds, peak, top, width=1.7, hiss=0.0):
    """Air torn by a blade, made from recorded air. It is wide, as air is: a narrow band that slides about is a toy laser, not a sword."""
    n = int(seconds * SR); air = raw('wave_a'); k = int(np.argmax(level(air, 60))); air = pitch(air[max(0, k - int(0.5 * SR)):k + int(0.45 * SR)], 12 * np.log2(top / 2100) * 0.6)   # mostly the same air, a little lower for a bigger blade
    air = air / (level(air, 40) + 0.02); a = int(rng.integers(0, max(1, len(air) - n))); x = np.resize(air[a:], n); z = rng.standard_normal(n); x = x / np.sqrt((x ** 2).mean()) + 0.6 * z
    x = low(high(x, top * 2 ** (-width * 0.75), 1), top * 2 ** (width * 0.5), 1); bright = high(x, top, 1); t = np.arange(n) / SR; p = np.where(t < peak, t / peak, np.maximum(0, 1 - (t - peak) / (seconds - peak)))
    rough = low(rng.standard_normal(n + SR), 28, 1)[SR:]; rough = 1 + 0.22 * rough / rough.std(); x = low(x, 4200, 1); bright = low(bright, 5200, 1); y = (x + (0.5 + hiss) * bright * p ** 2) * np.where(t < peak, p ** 2.8, p ** 2.6) * np.maximum(0.3, rough); return y / np.abs(y).max()

# ---------- Bodies ----------
takes('Fast sword slash ripping through heavy cloth and leather, crisp, dry', begins=0.15, cloth_a='X6QIrm5WHpCXdOMd5h8d')
takes('Sword slicing deep into a body, crisp slice and short meaty thud, dry', flesh_a='lpQpOnvmTFuQMigZa7O1')
takes('Sword slicing deep through leather and body, one single wet heavy cut, tight, dry, cinematic, no voice',
    cut_b='iVGS0BhMEVfvyJhhkMBC', cut_c='af8K1N3OfYT8t4mSVZg9', cut_d='1OoDhLlsM1b6CRwLqSJx', cut_e='Z3fOXQyIbaDfAkZiGopt')
takes('Person landing on stone in leather boots, firm thud with grit, leather creak', land_a='okjJzsaXY3YDMtipN4R9')
takes('Heavy body falling onto stone, cloth and leather, a sword clattering beside it', bodyfall_a='GLXOvIp9ibCUBUyzFaq6')

def flesh(i, r, heavy=0.0):
    a = pitch(raw(pick(['cut_d', 'flesh_a', 'cloth_a'], i)), near(r, 1.5) - heavy); b = pitch(raw(pick(['cloth_a', 'cut_c', 'cut_b', 'cut_e'], i)), near(r, 2) - heavy)
    return mix((fade(a, 0.05, 0.05 + heavy * 0.01), 0, 0), (fade(b, 0.06, 0.06), -3, 0.006 + r.random() * 0.008), (thump(78 - heavy * 4, 0.05 + heavy * 0.01), -5, 0), (fade(raw(pick(['land_a', 'bodyfall_a'], i)), 0.05, 0.05), -7, 0.008))
