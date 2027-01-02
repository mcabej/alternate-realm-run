"""As you run. The drums come in with your chain."""
from score import *

take = Take('run_1', '2RTt5NJbgoyd5gb9BV0Q',
    'Dark propulsive hybrid action score for relentless forward motion, D minor, exactly 140 BPM, 4/4. Starts immediately at full groove with no intro: tight punchy taiko and industrial drum groove with driving sixteenth-note percussion, a growling distorted synth bass ostinato on D, a short aggressive staccato cello figure of four notes, dark low brass swells. Lean, tense and focused, modern AAA action game combat music, dry and hard-hitting. Steady constant energy the whole way through, no breakdown, no drop, no ending, no heroic melody, no choir, no vocals, no guitar solo.')

@loop('run_body', 'run_drums', start=16 * BAR, end=48 * BAR, lead=BAR / 2, loudness=-20)
def _(): body, drums = take.without('drums'); return leave_room(body), high(drums, 30)
