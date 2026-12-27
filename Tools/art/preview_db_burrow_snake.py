"""
Preview: the snake going into (and coming out of) a gopher tortoise burrow, with the softened art.
On the burrow's cell a half body piece runs from the cell's edge to the hole's center, and the
part over the black hole is hidden, so the body seems to slide down into it.

Also writes out/db_burrow_hole.png (the hole's shape, the game's mask) and out/db_half_*.png.
Preview: preview/db_burrow_snake.png
Run:  python Tools/art/preview_db_burrow_snake.py
"""
import random
from pathlib import Path

import numpy as np
from PIL import Image

import draw_diamondback as snake
import process_db_ground as pg
import soften_outlines as so

HERE = Path(__file__).parent
FINAL = HERE / "out" / "db_final"
OUT = HERE / "out"
C = 10                      # cell size
FOLD = (0.4, 0.62, 1.15, 1.1)   # shade by pixels before the fold: tipping into shadow, then lit on the arch
FOLD_GAP = 1               # dark pixels always left between the tip and the far rim
FOLD_INTO = 7              # how far past the hole's edge the body folds down
BULGE = ()          # which of those widen by a pixel on each side
BUR_PIVOT = (20, 19)        # hole center, pixels from the burrow's left and bottom (42x26 burrow)


def rot(im, deg):
    """Rotate counter-clockwise by a multiple of 90 (sprites face right = 0)."""
    return im.rotate(deg, expand=True) if deg % 360 else im


def half(piece, toward):
    """The half of a cell-sized piece on the side the body comes from. toward: (dx, dy) y down."""
    w, h = piece.size
    out = Image.new("RGBA", piece.size, (0, 0, 0, 0))
    box = {(-1, 0): (0, 0, w // 2, h), (1, 0): (w // 2, 0, w, h),
           (0, -1): (0, 0, w, h // 2), (0, 1): (0, h // 2, w, h)}[toward]
    out.paste(piece.crop(box), box[:2])
    return out


def panel(sand, decor, bur, hole, sprites, body, side, head_out=False, seed=0, masked=True, bake=False):
    """5x5 cells, burrow in the middle. body: cells from the burrow outward (y down)."""
    g = Image.new("RGBA", (70, 70))                                    # plain sand, so the snake reads
    if bake:
        sand = Image.new("RGBA", (70, 70))                              # bake: just the snake, no ground
    for yy in range(0, 70, sand.height):
        for xx in range(0, 70, sand.width):
            g.paste(sand, (xx - seed * 7, yy))
            g.paste(sand, (xx - seed * 7 + sand.width, yy))
    bx, by = 3, 3
    ox, oy = bx * C + C // 2 - BUR_PIVOT[0], by * C + C // 2 - (bur.height - BUR_PIVOT[1])
    if not bake:
        g.alpha_composite(bur, (ox, oy))
    angle = {(1, 0): 0, (0, -1): 90, (-1, 0): 180, (0, 1): 270}        # facing -> rotation (y down)
    pre = "db_"
    layer = Image.new("RGBA", g.size, (0, 0, 0, 0)) if masked else g  # the snake, masked as one layer
    # body outside: straight pieces along the line, head at the far end when coming out
    for i, c in enumerate(body):
        d = (int(np.sign(c[0] - bx)), int(np.sign(c[1] - by)))       # which side of the burrow
        if head_out and i == 0:
            sp = rot(sprites[pre + "head_2"], angle[d])                 # coming out, facing away
        else:
            sp = rot(sprites[pre + "straight"], angle[d] % 180)
        x = c[0] * C + (C - sp.width) // 2 if sp.width > C else c[0] * C
        y = c[1] * C + (C - sp.height) // 2 if sp.height > C else c[1] * C
        if sp.width > C and angle[d] == 180:
            x = c[0] * C - (sp.width - C)
        if sp.height > C and angle[d] == 90:
            y = c[1] * C - (sp.height - C)
        if sp.width > C and angle[d] == 0:
            x = c[0] * C
        if sp.height > C and angle[d] == 270:
            y = c[1] * C
        layer.alpha_composite(sp, (x, y))
    if not masked:
        return g                                                        # how the game looks now
    # the piece on the burrow's cell, from the side the body is on
    d = (body[0][0] - bx, body[0][1] - by)
    layer.alpha_composite(rot(sprites[pre + "straight"], angle[d] % 180), (bx * C, by * C))
    tip = rot(sprites[pre + "straight"], angle[d] % 180)                # one more past it, the fold trims it
    layer.alpha_composite(tip, ((bx - d[0]) * C, (by - d[1]) * C))
    a = np.asarray(layer).astype(float)
    H, W = a.shape[:2]
    def in_hole(x, y):
        hx, hy = x - ox, y - oy
        return 0 <= hy < hole.shape[0] and 0 <= hx < hole.shape[1] and hole[hy, hx]
    t = (-d[0], -d[1])                                                  # toward the hole
    # one straight fold line: where the body's center line first meets the hole
    cx, cy = bx * C + C // 2, by * C + C // 2
    fx, fy = cx + d[0] * C, cy + d[1] * C                               # start out at the next cell
    while not in_hole(fx, fy):
        fx, fy = fx + t[0], fy + t[1]
    hy, hx = np.where(hole)
    far = ((hx + ox) * t[0] + (hy + oy) * t[1]).max() - FOLD_GAP          # just short of the far rim
    F = int(min(fx * t[0] + fy * t[1] + FOLD_INTO, far))                # deep into the hole
    out = a.copy()
    for y in range(H):
        for x in range(W):
            if a[y, x, 3] == 0:
                continue
            k = F - (x * t[0] + y * t[1])                               # pixels before the fold
            if k <= 0:
                out[y, x, 3] = 0                                        # gone down the hole
            elif k <= len(FOLD):
                out[y, x, :3] *= FOLD[k - 1]
    # the arch over the lip swells a pixel on each side
    snap = out.copy()
    for y in range(H):
        for x in range(W):
            k = F - (x * t[0] + y * t[1])
            if k in BULGE and snap[y, x, 3] > 0:
                for sgn in (-1, 1):
                    nx, ny = (x + sgn, y) if t[0] == 0 else (x, y + sgn)
                    if 0 <= nx < W and 0 <= ny < H and snap[ny, nx, 3] == 0 and a[ny, nx, 3] == 0:
                        out[ny, nx] = snap[y, x] * [0.6, 0.6, 0.6, 1]      # new outline pixel
    g.alpha_composite(Image.fromarray(np.clip(out, 0, 255).astype(np.uint8)))
    return g

if __name__ == "__main__":
    sand, decor = pg.build()
    bur = so.soften(Image.open(FINAL / "db_burrow.png").convert("RGBA"),
                    keep=so.hole_mask(Image.open(FINAL / "db_burrow.png").convert("RGBA")))
    hole = so.hole_mask(Image.open(FINAL / "db_burrow.png").convert("RGBA"))
    sp = {k: (so.soften(v, tile=True) if isinstance(v, Image.Image) else v) for k, v in snake.save_all().items()}
    cases = [
        ("in from below", [(3, 4), (3, 5), (3, 6)], False),
        ("in from the left", [(2, 3), (1, 3), (0, 3)], False),
        ("in from the right", [(4, 3), (5, 3), (6, 3)], False),
        ("in from above", [(3, 2), (3, 1), (3, 0)], False),
        ("coming out, down", [(3, 4), (3, 5), (3, 6)], True),
    ]
    rows = [[panel(sand, decor, bur, hole, sp, body, n, head_out=h, seed=i, masked=m) for i, (n, body, h) in enumerate(cases)]
            for m in (False, True)]
    s = Image.new("RGBA", (len(cases) * 74 + 4, 2 * 74 + 4), (30, 18, 12, 255))
    for r, row in enumerate(rows):
        for i, im in enumerate(row):
            s.paste(im, (4 + i * 74, 4 + r * 74))
    s.resize((s.width * 5, s.height * 5), Image.NEAREST).save(HERE / "preview" / "db_burrow_snake.png")
    panels = cases
    # the mask for the game
    m = Image.new("RGBA", bur.size, (0, 0, 0, 0))
    for y, x in zip(*np.where(hole)):
        m.putpixel((int(x), int(y)), (255, 255, 255, 255))
    m.save(OUT / "db_burrow_hole.png")
    print("saved preview/db_burrow_snake.png:", ", ".join(c[0] for c in panels))
