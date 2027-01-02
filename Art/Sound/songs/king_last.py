"""The last stage of a king."""
from score import *

take = Take('king_2', 'VigR7iWHyJ4P8T5vmhEH',
    'Menacing boss duel score, D minor, exactly 140 BPM with a heavy half-time feel, 4/4. Starts immediately at full weight with no intro: enormous slow taiko and low tom hits, sub bass pulses, grinding low brass clusters, aggressive low string ostinato in triplets, scraping bowed metal, a bleak four-note cello motif. Oppressive, regal, dangerous, modern AAA boss battle music, dark and weighty with clear space between the hits. Steady constant intensity the whole way through, no breakdown, no ending, no heroic major chords, no vocals, no electric guitar.')

@loop('king_last', start=38 * BAR, end=54 * BAR, lead=BAR / 2, loudness=-19.5)
def _(): music, choir = take.without('vocals'); return [leave_room(music)]   # what sounds like a choir comes out
