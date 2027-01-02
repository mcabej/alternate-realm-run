"""You have fallen."""
from score import *

take = Take('lose_1', 'ZzlpLmzp5sDW7gyhE1ja',
    'Short bleak orchestral defeat cue, D minor. One muffled low drum hit at the very start, then low strings and a solo cello sink slowly downward and fade into silence with a long cold reverb. Quiet, empty, restrained, no melody hook, no vocals, no drum kit.')

@sting('lose', seconds=7.2, loudness=-20)
def _(): return take.whole()
