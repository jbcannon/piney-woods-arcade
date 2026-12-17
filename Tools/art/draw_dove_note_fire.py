"""Dove Hunt field note 7 (FIRE AND SEED): a prescribed burn, drawn directly at game size.
Burned ground on the left, a grass-stage longleaf pine at the fire line, low flames creeping
into golden wiregrass on the right, a few smoke puffs. Transparent background, 1 px dark outline.
Writes out/note_fire_96.png and preview/dove_note_fire.png (6x on card bark)."""
import math, os, random
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
W, H = 98, 60
GROUND = 50                      # top of the ground strip
OUTLINE = (24, 18, 14, 255)

px = {}                          # (x, y) -> (r, g, b)

def put(x, y, c):
    x, y = int(round(x)), int(round(y))
    if 0 <= x < W and 0 <= y < H:
        px[(x, y)] = c

# palette
ASH_D, ASH, ASH_L = (38, 34, 32), (72, 67, 63), (110, 104, 98)
SOIL_B, SOIL_BD = (150, 118, 82), (118, 90, 60)
SEED = (222, 200, 140)
DIRT, DIRT_D = (112, 82, 54), (84, 60, 40)
GRASS_D, GRASS, GRASS_L = (138, 108, 52), (186, 152, 76), (224, 196, 112)
NEED_D, NEED, NEED_L = (36, 84, 40), (62, 126, 52), (110, 170, 70)
BUD, BUD_S = (238, 234, 222), (190, 184, 170)
FL_R, FL_O, FL_Y, FL_W = (178, 52, 26), (232, 112, 32), (250, 186, 58), (255, 236, 150)
SM_D, SM, SM_L = (110, 106, 104), (150, 146, 142), (196, 192, 186)

rnd = random.Random(7)

# --- smoke: semi-transparent billows on their own layer (no outline), drifting up and left ---
smoke = {}
def puff(cx, cy, r, alpha):
    for y in range(int(cy - r - 1), int(cy + r + 2)):
        for x in range(int(cx - r - 1), int(cx + r + 2)):
            d = math.hypot(x - cx, (y - cy) * 1.2)
            if d <= r and 0 <= x < W and 0 <= y < H:
                lit = (x - cx) + (y - cy) < -r * 0.4
                c = SM_L if lit else SM
                a = int(alpha * (1.0 if d < r * 0.7 else 0.6))
                old = smoke.get((x, y))
                if old is None or old[3] < a:
                    smoke[(x, y)] = c + (a,)

for i in range(7):
    t = i / 6
    puff(66 - t * 14 + math.sin(t * 5) * 2, 33 - t * 28, 3.0 + t * 3.0, int(200 - t * 90))

# --- wiregrass on the right (unburned fuel) ---
def blade(x0, length, lean, col):
    for i in range(int(length)):
        t = i / length
        put(x0 + lean * t * t * length * 0.5, GROUND - 1 - i, col)

for x0 in range(58, 98, 3):
    for k in range(9):
        length = rnd.uniform(9, 17)
        lean = rnd.uniform(-0.9, 0.9)
        col = rnd.choice([GRASS_D, GRASS, GRASS, GRASS_L])
        blade(x0 + rnd.uniform(-1.5, 1.5), length, lean, col)

# --- flames along the fire line (front edge of the grass) ---
def flame(cx, height, width, sway):
    for i in range(int(height)):
        t = i / height                       # 0 at the base, 1 at the tip
        half = width * (1 - t) ** 0.7 * (0.7 + 0.3 * math.sin(t * 3.0))
        mid = cx + sway * t * t
        for x in range(int(mid - half - 1), int(mid + half + 2)):
            d = abs(x - mid) / max(half, 0.01)
            if d > 1:
                continue
            core = d < 0.35 and t < 0.55
            inner = d < 0.7 and t < 0.8
            c = FL_W if (core and t < 0.25) else FL_Y if core else FL_O if inner else FL_R
            put(x, GROUND - 1 - i, c)

for cx, h, w, s in [(52, 9, 2.6, -2), (56, 14, 3.4, -3), (60, 11, 3.0, -2), (64, 16, 3.6, -4),
                    (68, 10, 2.8, -2), (72, 13, 3.2, -3), (76, 8, 2.4, -1)]:
    flame(cx, h, w, s)

# --- grass-stage longleaf pine: separate arching clumps of needles, like a fountain ---
bx, by = 34, GROUND - 2
clumps = [-165, -148, -132, -118, -104, -92, -80, -66, -52, -36, -18]
for k, deg in enumerate(sorted(clumps, key=lambda d: -abs(math.cos(math.radians(d))))):
    a = math.radians(deg + rnd.uniform(-3, 3))
    side = abs(math.cos(a))
    L = 30 - 8 * side + rnd.uniform(-2, 2)
    steps = int(L * 2.5)
    for st in range(steps + 1):
        t = st / steps
        x = bx + math.cos(a) * L * t * (0.5 + 0.7 * t)
        y = by + math.sin(a) * L * t + (0.3 + 0.9 * side) * t ** 2 * L * 0.8
        if y > GROUND:
            break
        width = 2 if t < 0.75 else 1                       # clumps taper to a fine tip
        put(x, y - 1, NEED_L)                              # lit top edge
        put(x, y, NEED if width == 2 else NEED_L)
        if width == 2:
            put(x, y + 1, NEED_D)                          # shaded underside
# white terminal bud ("candle") in the middle, standing up out of the needles
for (x, y, c) in [(34, by - 1, BUD), (35, by - 1, BUD_S), (34, by - 2, BUD), (35, by - 2, BUD_S),
                  (34, by - 3, BUD), (35, by - 3, BUD), (34, by - 4, BUD), (34, by, BUD_S), (35, by, BUD_S)]:
    put(x, y, c)

# --- ground strip ---
for x in range(W):
    top = GROUND + (1 if (x * 7) % 5 == 0 else 0)
    for y in range(top, H - 1):
        burned = x < 48 + (y - GROUND) * 0.5
        if burned:
            r = rnd.random()
            c = ASH_D if r < 0.45 else ASH if r < 0.8 else ASH_L
            if (x // 6 + y // 3) % 4 == 0 and rnd.random() < 0.6:
                c = SOIL_B if rnd.random() < 0.6 else SOIL_BD
            if y == top and rnd.random() < 0.18:
                c = SEED
        else:
            c = DIRT_D if rnd.random() < 0.35 else DIRT
            if x < 80 and y < GROUND + 3:              # orange glow near the flames
                c = (min(255, c[0] + 40), c[1] + 14, c[2])
        put(x, y, c)
# a few seeds sitting on top of the ash
for x in [6, 11, 15, 22, 27, 33]:
    put(x, GROUND - 1, SEED)

# --- assemble, then outline the silhouette ---
img = Image.new('RGBA', (W, H), (0, 0, 0, 0))
for (x, y), c in px.items():
    img.putpixel((x, y), c + (255,))
out = img.copy()
for y in range(H):
    for x in range(W):
        if img.getpixel((x, y))[3] == 0:
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < W and 0 <= ny < H and img.getpixel((nx, ny))[3]:
                    out.putpixel((x, y), OUTLINE)
                    break
# bottom row is the ground's outline
for x in range(W):
    out.putpixel((x, H - 1), OUTLINE)

sm = Image.new('RGBA', (W, H), (0, 0, 0, 0))
for (x, y), c in smoke.items():
    sm.putpixel((x, y), c)
out = Image.alpha_composite(sm, out)         # smoke sits behind the flames and grass

os.makedirs(os.path.join(HERE, 'out'), exist_ok=True)
out.save(os.path.join(HERE, 'out', 'note_fire_96.png'))
bg = Image.new('RGBA', out.size, (58, 42, 30, 255))
bg.alpha_composite(out)
bg.resize((W * 6, H * 6), Image.NEAREST).save(os.path.join(HERE, 'preview', 'dove_note_fire.png'))
print('saved', out.size)
