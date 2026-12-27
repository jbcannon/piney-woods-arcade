"""Gopher frog prey for Diamondback, 12x8 side view facing right (Unity flips it), rat-sized.
  db_frog_0  sitting
  db_frog_1  throat puffed (its little move, like the rat's nibble)
  db_frog_2  leaping (shown during a plop)
  db_frog_3  crawling step (shown during a walk, swapped with frame 0)
Same soft look as the other prey: no black outline, a dark edge shade instead.
Preview: Tools/art/preview/db_frog.png (next to the cotton rat, on sand)."""
import os
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
C = {
    'd': (66, 54, 34, 255),     # dark edge
    'b': (74, 56, 36, 255),     # dark blotch
    'm': (124, 112, 80, 255),   # shade
    'l': (160, 150, 112, 255),  # light gray-tan skin
    'h': (190, 180, 140, 255),  # highlight
    'w': (222, 210, 172, 255),  # cream throat / belly
    'e': (222, 178, 64, 255),   # gold eye
    'k': (14, 12, 22, 255),     # pupil
}
F0 = """
............
......dddd..
....ddlhekd.
..ddlbllllld
.dlbllblbllw
dlllbllmlwwd
dbmmlmdmwwd.
.ddd..dd....
"""
F1 = """
............
......dddd..
....ddlhekd.
..ddlbllllld
.dlbllblbllw
dlllbllmlwww
dbmmlmdmwwwd
.ddd..dddd..
"""
F2 = """
............
.......dddd.
.....ddlhekd
...ddlbllllw
dmmdlbllblw.
mm..dlbmlwd.
......d.d...
............
"""
F3 = """
............
............
......dddd..
....ddlhekd.
..ddlbllbllb
.dlbllblmlww
dmbmmdmwwdd.
.dd...d..dd.
"""


def make(art):
    rows = art.strip('\n').split('\n')
    im = Image.new('RGBA', (12, len(rows)), (0, 0, 0, 0))
    for y, r in enumerate(rows):
        for x, ch in enumerate(r):
            if ch in C:
                im.putpixel((x, y), C[ch])
    return im


frames = [make(F0), make(F1), make(F2), make(F3)]
for i, f in enumerate(frames):
    f.save(os.path.join(HERE, 'out', f'db_frog_{i}.png'))

rat = Image.open(os.path.join(ROOT, 'Assets/Games/Diamondback/Sprites/db_rat_brown_0.png')).convert('RGBA')
pv = Image.new('RGBA', (82, 14), (194, 188, 182, 255))
pv.alpha_composite(rat, (2, 3))
pv.alpha_composite(frames[0], (20, 3))
pv.alpha_composite(frames[1], (36, 3))
pv.alpha_composite(frames[2], (52, 3))
pv.alpha_composite(frames[3], (68, 3))
pv.resize((pv.width * 10, pv.height * 10), Image.NEAREST).save(os.path.join(HERE, 'preview', 'db_frog.png'))
