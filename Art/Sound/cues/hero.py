"""Quick, light and close to you. Nearly silent: a breath now and then, a gasp when he is hit."""
from studio import *
from cues.blows import flesh

takes(
    'Single leather boot footstep on stone floor, firm, dry, close-mic',
    'One single fast running footstep, soft leather boot on worn stone floor, tight, dry, close, low thump with a little grit',
    'Person jumping off, boots scuff on stone, quick cloth and leather flap',
    'Person landing on stone in leather boots, firm thud with grit, leather creak',
    'Body sliding across a gritty stone floor, leather and cloth, short fast slide',
    "Heavy knight's plate armour moving suddenly, short iron rattle and clink",
    'Fast thin sword swing through air, sharp whoosh, no impact',
    'Heavy war hammer swung through air, thick low whoosh, no impact',
    'Iron chain whipping through air, fast whoosh with short chain rattle',
    'Huge greatsword swung slowly and hard through air, deep heavy whoosh, no impact',
    'One fast sword swing through the air, thin sharp airy whoosh with a faint steel edge, dry, no impact',
    'Fast steady air rushing past the ears while sprinting, smooth wind, constant',
    'Slow heavy human heartbeat, close, muffled, deep, steady, constant',
    step_b='l8gFfYBXYSuykz3N2Bv8', step_c='XrcbNzA86jIsQ4sPsqLu', step_d='vWbVvIPf5baT0QND6JUO',
    step_e='spRXKnFtkwMc3UKKEdkb', land_a='okjJzsaXY3YDMtipN4R9', slide_a='KHvWi25jOgzbSe7cv6Rv',
    rattle_a='tsSFQXXFgvJaXO9V7q0S', swsword_a='5GuyaWCklKVQ23WcDPQ3', swhammer_a='wJDrSqerTZDyktkZSzrW',
    swchain_a='x3Rtd1EDjJzibr8Vl3Zi', swgreat_a='Rp4ldCG6sYXB2u7fb6lv', swish_c='TwTMRFk2ulzcXgrCFHiM',
    l_wind='dGSLaG6Ipk9oS1cYbgT1', l_heart='5I2dn9GXROkbREGJnY18',
)
takes(
    begins=0.15,
    cloth_a='X6QIrm5WHpCXdOMd5h8d',
)
takes(
    begins=0.1,
    herohurt_a='Hfo3pENBGHlhgFG8btK9',
)
takes(
    'Young man fighting, one short quiet effort breath as he strikes, realistic, dry, no words',
    'Young man hit hard, short pained gasp through clenched teeth, realistic, dry, no words',
    'Young man takes a hard hit, one short winded gasp through clenched teeth, realistic, restrained, dry, no words',
    begins=0.12,
    heroeffort_a='jsXjvMOu6lXZoxyE1ri7', herohurt_c='1gezLu2bsCdRkAEBURJN', herohurt_e='tPrgSoSD0pTKVBPAClzT',
)

@sound('step', 8, -25)
def _(i, r): x = fade(pitch(raw(pick(['step_b', 'step_c', 'step_d', 'step_e'], i)), near(r, 1.2) + (0 if i < 4 else -1.5)), 0.03, 0.045); return mix((x, 0, 0), (fade(high(r.standard_normal(2500) * 0.05, 2500), 0.004, 0.012), -8 + near(r, 3), 0.004))
@sound('jump', 3, -21)
def _(i, r): return mix((fade(pitch(raw('cloth_a'), pick([1, 2.5, -0.5], i)), 0.06, 0.05), 0, 0), (fade(raw(pick(['step_d', 'step_c', 'step_e'], i)), 0.03, 0.03), -3, 0), (whoosh(r, 0.34, 0.12, 1300), -8, 0.02), (fade(raw('rattle_a'), 0.06, 0.05), -18, 0.01))
@sound('land', 3, -19)
def _(i, r): return mix((fade(pitch(raw('land_a'), pick([0, -1.5, 1], i)), 0.06, 0.06), 0, 0), (fade(raw(pick(['step_c', 'step_e', 'step_b'], i)), 0.04, 0.05), -2, 0.012), (thump(62, 0.06), -6, 0), (fade(raw('rattle_a'), 0.08, 0.08), -17, 0.01))
@sound('slide', 3, -22)
def _(i, r): x = pitch(raw('slide_a'), pick([0, 1.5, -1.5], i)); return fade(mix((x, 0, 0), (high(pitch(raw('slide_a'), 5), 1500), -7, 0.05), (fade(raw('land_a'), 0.04, 0.04), -6, 0)), 0.42, 0.07)
@sound('wall', 2, -21)
def _(i, r): return mix((fade(raw(pick(['step_d', 'step_b'], i)), 0.04, 0.04), 0, 0), (fade(raw(pick(['step_c', 'step_e'], i)), 0.04, 0.04), -2, 0.13), (fade(high(raw('slide_a'), 900), 0.2, 0.08), -8, 0.02))
@sound('kick', 2, -20)
def _(i, r): return mix((fade(raw('land_a'), 0.05, 0.04), 0, 0), (whoosh(r, 0.3, 0.09, 1900), -8, 0.01))
@sound('dodge', 3, -20)
def _(i, r): return mix((whoosh(r, 0.45, 0.12, 1700 * 2 ** (near(r, 2) / 12), hiss=0.3), 0, 0), (fade(high(raw('cloth_a'), 500), 0.08, 0.06), -9, 0.02))

# His weapons through the air. Short, and out of the way of what they hit
@sound('swing_sword', 5, -23)
def _(i, r): return mix((whoosh(r, 0.24, 0.085, 3000 * 2 ** (near(r, 3) / 12)), 0, 0), (fade(high(raw(pick(['swsword_a', 'swish_c'], i)), 350), 0.05, 0.03), -9, 0.03), (fade(raw('swgreat_a'), 0.08, 0.04), -12, 0.0))
@sound('swing_hammer', 3, -21)
def _(i, r): return mix((whoosh(r, 0.36, 0.14, 950 * 2 ** (near(r, 2) / 12)), 0, 0), (fade(pitch(raw('swhammer_a'), near(r, 1.5)), 0.12, 0.06), -3, 0.05))
@sound('swing_hook', 3, -22)
def _(i, r): return mix((whoosh(r, 0.28, 0.1, 2300 * 2 ** (near(r, 2) / 12)), 0, 0), (fade(piece(raw('swchain_a'), pick([0.0, 0.2, 0.33], i), 0.62), 0.16, 0.07), -6, 0))

@sound('hero_effort', 3, -27)
def _(i, r): return fade(pitch(raw('heroeffort_a'), pick([0, 1, -1], i)), 0.14, 0.05)
@sound('hero_hurt', 4, -19)
def _(i, r): return fade(pitch(raw(pick(['herohurt_a', 'herohurt_c', 'herohurt_e', 'herohurt_a'], i)), pick([0, 0, 0, -1.5], i)), 0.3, 0.1)
@sound('struck', 3, -14)         # you are hit
def _(i, r): return mix((flesh(i, r, 2), 0, 0), (fade(pitch(raw('bodyfall_a'), -2), 0.08, 0.1), -2, 0), (thump(48, 0.2, 2.4), 2, 0), (fade(low(raw('plate_a'), 2500), 0.03, 0.05), -8, 0))
@sound('fall', 1, -17)           # the last one
def _(i, r): return hall(mix((fade(pitch(raw('herohurt_c'), -2), 0.4, 0.2), 0, 0), (raw('bodyfall_a'), 0, 0.42), (thump(38, 0.5), 0, 0)), -12, 2.2, 2600)

loop('wind', -28, lambda x: high(x, 160))
loop('heart', -24, lambda x: low(high(x, 30), 400), mono=True)
