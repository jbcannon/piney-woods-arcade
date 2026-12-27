"""
Preview: the green patch under the grass (SnakeGame.BuildGrassFloor), at three strengths.
Same recipe as the game: grass patches as random walks of cells, the green layer with wavy,
speckled edges, then wiregrass tufts on 70% of the grass cells, and the two burrows.
Preview: preview/db_grass_patch.png
Run:  python Tools/art/preview_db_grass_patch.py
"""
import random
from pathlib import Path

import numpy as np
from PIL import Image

import process_db_ground as pg

HERE = Path(__file__).parent
SPR = HERE.parent.parent / "Assets" / "Games" / "Diamondback" / "Sprites"
COLS, ROWS, C = 30, 15, 10
COLOR = (110, 128, 60)
ALPHAS = (70, 110, 150)
BLADES = ((3, 2.0), (3, 3.0), (3, 4.5))   # (texture() mode, density) for each panel
PATCHES, PMIN, PMAX, TUFTS = 14, 10, 22, 0.7


def smooth(rng, w, h, scale):
    """Smooth noise 0..1 (stands in for Unity's PerlinNoise)."""
    g = np.array([[rng.random() for _ in range(w // scale + 2)] for _ in range(h // scale + 2)])
    im = Image.fromarray((g * 255).astype(np.uint8)).resize(((w // scale + 2) * scale, (h // scale + 2) * scale), Image.BICUBIC)
    return np.asarray(im)[:h, :w] / 255.0


GREENS = [(92, 112, 46), (78, 96, 40), (120, 138, 62), (150, 160, 84)]
DRY = [(176, 158, 98), (150, 128, 76)]                 # straw-colored dead blades
DARK = [(70, 64, 40), (84, 78, 50)]                    # bits of litter / soil showing
FLOWERS = [(236, 224, 120), (240, 236, 220), (190, 140, 200)]   # tiny wildflowers


def put(layer, lit, x, y, col):
    H, W = layer.shape[:2]
    if 0 <= y < H and 0 <= x < W and lit[y, x]:
        layer[y, x] = (*col, 255)


def blade(layer, lit, x, y, col, rng, tall=(2, 3)):
    lean = rng.choice((0, 0, -1, 1))
    n = rng.randint(*tall)
    for k in range(n):
        put(layer, lit, x + (lean if k >= n - 1 and k > 0 else 0), y - k, col)


def texture(layer, mode, rng, big, dens=1.0):
    """mode 1: varied blades; 2: + little clumps and dry blades; 3: + mottling, litter and wildflowers.
    dens: how many of each (1 = the first try)."""
    H, W = layer.shape[:2]
    lit = layer[..., 3] > 0
    if mode >= 3:                                       # bigger light and dark areas in the green
        for y in range(H):
            for x in range(W):
                if lit[y, x]:
                    k = 0.78 if big[y, x] < 0.38 else 1.12 if big[y, x] > 0.64 else 1.0
                    layer[y, x, :3] = np.clip(layer[y, x, :3] * k, 0, 255)
    for y in range(H):
        for x in range(W):
            if not lit[y, x]:
                continue
            r = rng.random() / dens
            if r < 0.035:
                blade(layer, lit, x, y, rng.choice(GREENS), rng, (2, 4))
            elif mode >= 2 and r < 0.042:               # a little fan of 3-5 blades
                col = rng.choice(GREENS[:3])
                for dx in range(-1, 2):
                    for k in range(rng.randint(2, 4) - abs(dx)):
                        put(layer, lit, x + dx * (1 if k > 0 else 0), y - k, col)
                put(layer, lit, x, y - 4, GREENS[3])
            elif mode >= 2 and r < 0.050:
                blade(layer, lit, x, y, rng.choice(DRY), rng, (2, 3))
            elif mode >= 3 and r < 0.056:
                put(layer, lit, x, y, rng.choice(DARK))
                put(layer, lit, x + 1, y, rng.choice(DARK))
            elif mode >= 3 and r < 0.0575:              # a tiny flower on a stem
                put(layer, lit, x, y, GREENS[1])
                put(layer, lit, x, y - 1, rng.choice(FLOWERS))


def board(seed, alpha, sand, decor, tufts, bur, blades=0.0):
    rng = random.Random(seed)
    W, H = COLS * C, ROWS * C
    g = pg.layout(sand, decor, rng, W, H)
    burrows = [(rng.randrange(2, 13), rng.randrange(2, 13)), (rng.randrange(16, 28), rng.randrange(2, 13))]
    grass = set()
    for _ in range(PATCHES):
        c = [rng.randrange(COLS), rng.randrange(ROWS)]
        size = rng.randint(PMIN, PMAX)
        for _ in range(size * 3):
            if size <= 0:
                break
            if tuple(c) not in burrows and tuple(c) not in grass:
                grass.add(tuple(c)); size -= 1
            d = rng.choice([(0, 1), (0, -1), (1, 0), (-1, 0)])
            c = [min(max(c[0] + d[0], 0), COLS - 1), min(max(c[1] + d[1], 0), ROWS - 1)]
    # the green layer (y up, like the game)
    nx, ny, shade = smooth(rng, W, H, 5), smooth(rng, W, H, 5), smooth(rng, W, H, 3)
    layer = np.zeros((H, W, 4), np.uint8)
    for y in range(H):
        for x in range(W):
            jx = x + round((nx[y, x] - 0.5) * 6) + rng.randint(-1, 1)
            jy = y + round((ny[y, x] - 0.5) * 6) + rng.randint(-1, 1)
            if (min(max(jx, 0), W - 1) // C, min(max(jy, 0), H - 1) // C) in grass:
                k = 0.8 if shade[y, x] > 0.55 else 1.0
                layer[H - 1 - y, x] = (*[int(v * k) for v in COLOR], alpha)
    if blades:
        texture(layer, blades[0], random.Random(seed + 1), smooth(rng, W, H, 12), blades[1])
    g.alpha_composite(Image.fromarray(layer))
    for bx, by in burrows:                                    # hole center on the cell center
        cx, cy = bx * C + 5, H - (by * C + 5)
        g.alpha_composite(bur, (cx - 20, cy - (bur.height - 19)))
    for (cx, cy) in sorted(grass, key=lambda c: -c[1]):        # lower rows in front
        if rng.random() > TUFTS:
            continue
        t = rng.choice(tufts)
        if rng.random() < 0.5:
            t = t.transpose(Image.FLIP_LEFT_RIGHT)
        x = cx * C + 5 - (t.width - 2) // 2 + rng.randint(-1, 1)
        y = H - cy * C - t.height
        tb = (x, y, x + t.width, y + t.height)
        hit = False
        for bx, by in burrows:
            bb = (bx * C + 5 - 20, H - (by * C + 5) - 7, bx * C + 5 + 22, H - (by * C + 5) + 19)
            if tb[0] < bb[2] and tb[2] > bb[0] and tb[1] < bb[3] and tb[3] > bb[1]:
                hit = True
        if not hit:
            g.alpha_composite(t, (x, max(y, 0)) if y >= 0 else (x, 0))
    return g


if __name__ == "__main__":
    sand, decor = pg.build()
    tufts = [Image.open(SPR / "Ground" / f"db_wiregrass_{k}_0.png").convert("RGBA") for k in range(8)]
    bur = Image.open(SPR / "Ground" / "db_burrow_tortoise.png").convert("RGBA")
    rows = [board(7, 110, sand, decor, tufts, bur, b) for b in BLADES]
    s = Image.new("RGBA", (COLS * C + 8, len(rows) * (ROWS * C + 4) + 4), (40, 26, 18, 255))
    for i, im in enumerate(rows):
        s.paste(im, (4, 4 + i * (ROWS * C + 4)))
    s.resize((s.width * 3, s.height * 3), Image.NEAREST).save(HERE / "preview" / "db_grass_patch.png")
    # close-ups of the open patch right of the middle, where few tufts sit
    box = (150, 40, 250, 110)
    crops = [im.crop(box) for im in rows]
    z = Image.new("RGBA", (len(crops) * (box[2] - box[0] + 3) + 3, box[3] - box[1] + 6), (40, 26, 18, 255))
    for i, c in enumerate(crops):
        z.paste(c, (3 + i * (box[2] - box[0] + 3), 3))
    z.resize((z.width * 6, z.height * 6), Image.NEAREST).save(HERE / "preview" / "db_grass_patch_zoom.png")
    print("saved preview/db_grass_patch.png, blades", BLADES)
