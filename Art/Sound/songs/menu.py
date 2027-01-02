"""The gate, before a run."""
from score import *

take = Take('menu_2', 'xb6Mg0IlL9zWgm3mXDKl',
    'Main menu theme for a dark fantasy action game, D minor, 70 BPM, 4/4, steady tempo. Starts immediately at full presence on bar one, no fade-in, no silence. A close, expressive solo cello plays a memorable four-note theme, answered by low string ensemble chords that move slowly under it (Dm, Bb, Gm, A). Soft bowed metal shimmer, warm sub bass, a deep frame drum struck gently every two bars. Haunting, noble, lonely, restrained. Clear melody throughout, recorded in a large stone hall. Constant medium-quiet intensity, no build-up, no climax, no drum kit, no choir, no vocals, modern orchestral game score.')

@loop('menu', start=28.35, end=28.35 + 16 * 60 / 70 * 4, lead=2.0, loudness=-21)
def _(): return [high(take.whole(), 30)]
