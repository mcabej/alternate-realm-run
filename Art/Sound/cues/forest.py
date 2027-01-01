"""The forest at night."""
from studio import *

takes(
    'Deep forest at night, steady low wind through leaves, soft sparse crickets in the distance, even ambience',
    'A few field crickets chirping at night, soft, steady rhythm, distant, nothing else',
    l_forest='F51tGakKvcxSx90guKqt', l_crickets='R6vdav6gvEixkjHuGOZe',
)

def crickets(n, sides): return high(np.resize(whole('l_crickets'), (n, sides)), 4800, 4) * 0.35   # above 4 kHz, which belongs to steel
loop('forest', -30, lambda x: low(high(x, 60), 6000) + crickets(len(x), len(x[0])))
