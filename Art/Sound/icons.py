"""Draws the two little pictures on the sound switches. Needs Pillow."""
import os
from PIL import Image, ImageDraw
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/RealmRun/Resources/Icons'); N, K = 96, 8
def draw(name, shape): i = Image.new('L', (N * K, N * K)); shape(ImageDraw.Draw(i), K); a = i.resize((N, N), Image.LANCZOS); w = Image.new('RGBA', (N, N), (255, 255, 255, 0)); w.putalpha(a); w.save(f'{OUT}/{name}.png')
def p(k, *v): return [(x * k, y * k) for x, y in v]
def note(d, k):   # two notes under one beam, cut with a slant like the lettering
    d.polygon(p(k, (34, 20), (78, 10), (78, 24), (34, 34)), 255); d.rectangle(p(k, (34, 22), (41, 70)), 255); d.rectangle(p(k, (71, 14), (78, 60)), 255)
    for x, y in ((29, 71), (66, 61)): d.polygon(p(k, (x - 13, y), (x - 4, y - 10), (x + 12, y - 9), (x + 12, y), (x + 3, y + 10), (x - 9, y + 9)), 255)
def horn(d, k):   # a speaker with two sound waves
    d.polygon(p(k, (12, 37), (26, 37), (46, 18), (46, 78), (26, 59), (12, 59)), 255)
    for r in (16, 30): d.arc([(50 - r) * k, (48 - r) * k, (50 + r) * k, (48 + r) * k], -48, 48, 255, 7 * k)
draw('Music', note); draw('Sound', horn)
