"""The pages: iron, stone and the forge, so they belong to the same hall."""
from studio import *

takes(
    'Small iron latch click, dry, short, close-mic',
    'Sword drawn quickly from a scabbard, short clean metallic slide',
    'Heavy iron chain picked up, short rattle, dry',
    'Heavy wooden and iron war hammer lifted off stone, short thunk',
    'Locked iron gate rattled once, dull heavy clunk',
    'Single blacksmith hammer strike on an anvil, bright ringing hit',
    'Heavy pouch of gold coins poured onto stone, dense rich metallic clatter',
    latch_a='OM5jMXyuCbq1Ohfgse5u', locked_a='YZUGzkX6WGvSzcCQDBzV', draw_a='dgH9oWRbtPuCrHaYKVEj',
    chainup_a='Ztvx7vx6iOShL7L5dTWM', hammerup_a='reZ6zcIcXWOq3aVdhDiV', anvil_a='i651FVoOY9HeuwKMeeGF',
    coins_a='h9Dt124Bwa5rrtjeVsZB',
)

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
