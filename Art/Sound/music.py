"""Turns the raw music takes into the music of the game. Run sounds.py for everything else.

    python music.py <stems folder> [name ...]      needs numpy, scipy, soundfile and pyloudnorm, and the stems Demucs made (see README.md)

Every file in songs hands in one piece, so a new piece is a new file there.
"""
import importlib, pkgutil, sys, score, songs

if len(sys.argv) < 2: raise SystemExit(__doc__)
for piece in pkgutil.iter_modules(songs.__path__): importlib.import_module('songs.' + piece.name)
score.build(sys.argv[1], sys.argv[2:])
