"""Builds every sound effect in the game out of the raw takes, several versions of each.

    python sounds.py [name ...]      needs numpy, scipy and soundfile

Every file in cues hands in the sounds of one subject, so a new creature or realm is a new file there.
"""
import importlib, pkgutil, sys, cues, studio

for subject in pkgutil.iter_modules(cues.__path__): importlib.import_module('cues.' + subject.name)
studio.build(sys.argv[1:])
