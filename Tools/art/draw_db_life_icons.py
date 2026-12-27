"""Life icon options for Diamondback's HUD. Writes Tools/art/preview/db_life_icons.png
and each option to Tools/art/out/db_life_<x>.png.
  A  menu coil silhouette in cream with a dark outline
  B  menu coil, scaled 2x and painted like the game snake (olive, dark diamonds, cream edges)
  C  rattle: three stacked buttons, like the game's tail
  D  game head (db_head_0) turned to face up"""
import os
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
OUT = os.path.join(HERE, 'out')
os.makedirs(OUT, exist_ok=True)

DARK = (30, 18, 12, 255)
BROWN = (58, 32, 20, 255)
OLIVE = (117, 98, 28, 255)
OLIVE_D = (72, 60, 17, 255)
OLIVE_L = (150, 131, 75, 255)
CREAM = (243, 212, 122, 255)
RATTLE = (190, 160, 120, 255)
RATTLE_D = (120, 96, 70, 255)
RATTLE_L = (226, 204, 160, 255)


def outline(a):
    """Add a 1 px dark outline around the opaque pixels (canvas grows by 1 on each side)."""
    a = np.pad(a, ((1, 1), (1, 1), (0, 0)))
    m = a[..., 3] > 0
    p = np.pad(m, 1)
    near = p[:-2, 1:-1] | p[2:, 1:-1] | p[1:-1, :-2] | p[1:-1, 2:]
    a[near & ~m] = DARK
    return a


menu = np.array(Image.open(os.path.join(ROOT, 'Assets/Sprites/Menu/icon_snake.png')).convert('RGBA'))
mask = menu[..., 3] > 0

# A: cream silhouette
a = np.zeros_like(menu)
a[mask] = CREAM
A = outline(a)

# B: hand-drawn coiled diamondback, head raised on the left, rattle up on the right
#   o body  b dark diamond  c cream rim  e eye  r rattle  . empty (shading and outline are added)
COIL = """
..ooo.............
.ooooo.........r..
.oeooo.........r..
..oooo........rr..
....oo.........o..
....ooo........o..
...oooooooooooooo.
..oocbcoocbcoocbo.
.ooooooooooooooooo
oocbcoocbcoocbcooo
oooooooooooooooooo
.oooooooooooooooo.
"""
rows = [r for r in COIL.strip().split("\n")]
b = np.zeros((len(rows), len(rows[0]), 4), 'uint8')
body = np.array([[ch in 'obce' for ch in r] for r in rows])
for y, r in enumerate(rows):
    for x, ch in enumerate(r):
        if ch == '.':
            continue
        col = {'o': OLIVE, 'b': BROWN, 'c': CREAM, 'e': DARK, 'r': RATTLE}[ch]
        if ch == 'o':
            if y == 0 or not body[y - 1, x]:
                col = OLIVE_L
            elif y == len(rows) - 1 or not body[y + 1, x]:
                col = OLIVE_D
        b[y, x] = col
B = outline(b)

# C: rattle, three buttons getting smaller toward the tip (tip at top)
seg_w = [9, 8, 6]
c = np.zeros((16, 11, 4), 'uint8')
y = 15
for i, sw in enumerate(seg_w):
    x0 = (11 - sw) // 2
    for yy in range(y - 4, y + 1):
        for xx in range(x0, x0 + sw):
            edge = xx in (x0, x0 + sw - 1)
            if edge and yy in (y - 4, y):      # round the corners
                continue
            c[yy, xx] = RATTLE
            if yy == y - 4 or xx == x0:
                c[yy, xx] = RATTLE_L
            if yy == y or xx == x0 + sw - 1:
                c[yy, xx] = RATTLE_D
    y -= 5
c = c[c[..., 3].any(1)]
C = outline(c)

# D: game head, turned to face up
head = Image.open(os.path.join(ROOT, 'Assets/Games/Diamondback/Sprites/db_head_0.png')).convert('RGBA')
D = np.array(head.rotate(90, expand=True))


# E: top-down spiral coil (the game is seen from above), head in the middle, rattle at the end
import math
N = 21
e = np.zeros((N, N, 4), 'uint8')
cx = cy = N / 2 - 0.5
dist = np.full((N, N), 99.0)
arc = np.zeros((N, N))
s = 0.0
prev = None
t = 0.0
while t < 3.6 * math.pi:
    r = 2.2 + 3.9 * t / (2 * math.pi)
    px, py = cx + r * math.cos(-t + 0.6), cy + r * math.sin(-t + 0.6)
    if prev:
        s += math.hypot(px - prev[0], py - prev[1])
    prev = (px, py)
    for y in range(N):
        for x in range(N):
            d = math.hypot(x - px, y - py)
            if d < dist[y, x]:
                dist[y, x] = d
                arc[y, x] = s
    t += 0.02
total = s
body = dist < 1.45
for y in range(N):
    for x in range(N):
        if not body[y, x]:
            continue
        a = arc[y, x]
        col = OLIVE
        ph = a % 6.0
        if total - a < 3.0:
            col = RATTLE if int(total - a) % 2 == 0 else RATTLE_D
        elif ph < 1.0 and dist[y, x] < 0.8:
            col = BROWN
        elif ph < 1.8 and dist[y, x] < 1.2:
            col = CREAM
        e[y, x] = col
# head: a wider blob at the inner end with an eye
hx, hy = cx + 2.2 * math.cos(0.6), cy + 2.2 * math.sin(0.6)
for y in range(N):
    for x in range(N):
        if math.hypot(x - hx, y - hy) < 2.1:
            e[y, x] = OLIVE_L
e[int(round(hy)) - 1, int(round(hx))] = DARK
e[int(round(hy)) + 1, int(round(hx))] = DARK
E = outline(e)

opts = {'A': A, 'B': B, 'C': C, 'D': D, 'E': E}
for k, v in opts.items():
    Image.fromarray(v.astype('uint8')).save(os.path.join(OUT, f'db_life_{k}.png'))

# preview: each option x3 (as 3 lives), shown at the HUD scale (4x), with a label row
S = 4
pad = 12
rows = []
for k, v in opts.items():
    im = Image.fromarray(v.astype('uint8'))
    row = Image.new('RGBA', ((im.width * 3 + 8) * S + 2 * pad + 40, im.height * S + 2 * pad), DARK)
    for i in range(3):
        big = im.resize((im.width * S, im.height * S), Image.NEAREST)
        row.alpha_composite(big, (pad + 40 + i * (im.width + 4) * S, pad))
    # option letter as simple blocks
    rows.append((k, row))
W = max(r.width for _, r in rows)
H = sum(r.height for _, r in rows) + 10 * len(rows)
sheet = Image.new('RGBA', (W, H), (20, 12, 8, 255))
yy = 0
for k, r in rows:
    sheet.alpha_composite(r, (0, yy))
    yy += r.height + 10
sheet.save(os.path.join(HERE, 'preview', 'db_life_icons.png'))
print({k: v.shape[:2] for k, v in opts.items()})
