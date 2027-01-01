"""The stone hall itself."""
from shared import *

takes('Vast empty stone hall, very low distant wind rumble, faint torches flickering, steady, no melody', l_hall='bLbKa9ddvCvbylBcdOiy')

loop('hall', -30, lambda x: low(high(x, 35), 5000))
