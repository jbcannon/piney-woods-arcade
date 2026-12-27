"""Diamondback HUD life icons, from the menu snake (draw_signs.py SNAKE).
  db_life.png        live: olive body, cream-edged dark diamonds, tan rattle, eye
  db_life_empty.png  lost: plain grey
Both get a 1 px dark outline. Preview: Tools/art/preview/db_life_icons2.png"""
import os
import numpy as np
from PIL import Image
from draw_signs import SNAKE

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
DARK = (30, 18, 12, 255)
BROWN = (58, 32, 20, 255)
OLIVE = (117, 98, 28, 255)
OLIVE_L = (150, 131, 75, 255)
OLIVE_D = (72, 60, 17, 255)
CREAM = (243, 212, 122, 255)
RATTLE = (201, 170, 120, 255)
GREY = (138, 132, 144, 255)
LIGHT = (186, 166, 104, 255)

rows = SNAKE
H, W = len(rows), len(rows[0])
m = np.array([[c == '#' for c in r] for r in rows])


def outline(a):
    a = np.pad(a, ((1, 1), (1, 1), (0, 0)))
    mm = a[..., 3] > 0
    p = np.pad(mm, 1)
    near = p[:-2, 1:-1] | p[2:, 1:-1] | p[1:-1, :-2] | p[1:-1, 2:]
    a[near & ~mm] = DARK
    return a


live = np.zeros((H, W, 4), 'uint8')
for y in range(H):
    for x in range(W):
        if not m[y, x]:
            continue
        c = OLIVE_L
        if y == 0 or not m[y - 1, x]:
            c = LIGHT                        # lit top edge
        elif y == H - 1 or not m[y + 1, x]:
            c = OLIVE                        # shaded bottom edge
        live[y, x] = c
# rattle (the thin tail sticking up on the left)
for y in range(H):
    for x in range(0, 4):
        if m[y, x] and y <= 7:
            live[y, x] = RATTLE
# diamonds along the coil (rows 8 and 10) and down the neck
for y, off in ((8, 1), (10, 3)):
    for x in range(W):
        if m[y, x] and x % 5 == off and 0 < x < W - 1 and m[y, x - 1] and m[y, x + 1]:
            live[y, x] = BROWN
            live[y, x - 1] = CREAM
            live[y, x + 1] = CREAM
for y in (5,):
    live[y, 10] = BROWN
    live[y, 9] = CREAM
    live[y, 11] = CREAM
# eye: the hole in the head becomes a dark pixel
for y in range(3):
    for x in range(W):
        if not m[y, x] and 0 < x < W - 1 and m[y, x - 1] and m[y, x + 1]:
            live[y, x] = DARK

empty = np.zeros((H, W, 4), 'uint8')
empty[m] = GREY

L, E = outline(live), outline(empty)
Image.fromarray(L).save(os.path.join(ROOT, 'Assets/Games/Diamondback/Sprites/db_life.png'))
Image.fromarray(E).save(os.path.join(ROOT, 'Assets/Games/Diamondback/Sprites/db_life_empty.png'))

pv = Image.new('RGBA', (3 * 26 + 4, 20), (30, 18, 12, 255))
for i, a in enumerate([L, L, E]):
    pv.alpha_composite(Image.fromarray(a), (2 + i * 26, 3))
pv.resize((pv.width * 8, pv.height * 8), Image.NEAREST).save(os.path.join(HERE, 'preview', 'db_life_icons2.png'))
