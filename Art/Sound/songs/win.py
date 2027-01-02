"""The king has fallen."""
from score import *

take = Take('win_2', '31fW0Dw39eUuTnPjLtKz',
    'Short dark orchestral victory cue, D minor resolving to an open D fifth. One deep taiko and low brass hit at the very start, then a solo cello plays a slow four-note phrase over warm low strings and fades into silence. Solemn, earned, restrained, not triumphant, no fanfare, no vocals, no drum kit.')

@sting('win', seconds=9.5, loudness=-19)
def _(): return take.whole()
