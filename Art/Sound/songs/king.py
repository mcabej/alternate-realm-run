"""Against a king, until his last stage."""
from score import *

take = Take('king_1', 'Rz0uvaDwGfV3Yiib7VNa',
    'Menacing boss duel score, D minor, exactly 140 BPM with a heavy half-time feel, 4/4. Starts immediately at full weight with no intro: enormous slow taiko and low tom hits, sub bass pulses, grinding low brass clusters, aggressive low string ostinato in triplets, scraping bowed metal, a bleak four-note cello motif. Oppressive, regal, dangerous, modern AAA boss battle music, dark and weighty with clear space between the hits. Steady constant intensity the whole way through, no breakdown, no ending, no heroic major chords, no vocals, no electric guitar.')

@loop('king_body', 'king_drums', start=4 * BAR, end=36 * BAR, lead=BAR / 2, loudness=-19)
def _(): body, drums = take.without('drums'); return leave_room(body), high(drums, 30)
