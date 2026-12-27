"""
Diamondback ground art: sandhill ground, wiregrass, gopher tortoise burrow.

  db_ground.png        300x150, the whole board: pale sand with pine needle bundles
  db_grass_floor.png   10x10, darker litter under every grass cell (shows where cover is)
  db_grass_0..3.png    10x13 wiregrass tufts (3 px stick up into the cell above), gaps between blades
  db_burrow.png        16x16, centered on its cell: dark dome-shaped hole + fan of bright sand

Preview: preview/db_ground_mock.png (whole screen with the snake)
Run:  python Tools/art/draw_diamondback_ground.py
"""
import math
import random
from pathlib import Path

from PIL import Image

import draw_diamondback as snake
from pixelize import hex_to_rgb

HERE = Path(__file__).parent
OUT = HERE / "out"
PREVIEW = HERE / "preview"
CELL = 10
COLS, ROWS = 30, 15


def c(h):
    return hex_to_rgb(h) + (255,)


SAND = c("#c2bcb6")        # ink 5
SAND_DARK = c("#8a8490")   # ink 4
SAND_LIGHT = c("#f4f0e4")  # ink 6
NEEDLES = [c("#a46c48"), c("#7e4e32"), c("#c99a6e")]   # bark 4, 3, 5
CONE = c("#5c3522")        # bark 2
LITTER = [c("#8a8490"), c("#85905a"), c("#5e5866")]    # ink 4, sage 2, ink 3
BLADES = [c("#5c6a3e"), c("#85905a"), c("#44703a")]    # sage 1, sage 2, pine 3
TIPS = [c("#b2b47e"), c("#dfb24e")]                     # sage 3, straw 4
HOLE = c("#0e0c16")        # ink 0
HOLE_RIM = c("#3d3846")    # ink 2


def line(im, x0, y0, x1, y1, col):
    n = max(abs(x1 - x0), abs(y1 - y0), 1)
    for i in range(n + 1):
        x = round(x0 + (x1 - x0) * i / n)
        y = round(y0 + (y1 - y0) * i / n)
        if 0 <= x < im.width and 0 <= y < im.height:
            im.putpixel((x, y), col)


def ground(rng):
    w, h = COLS * CELL, ROWS * CELL
    im = Image.new("RGBA", (w, h), SAND)
    for y in range(h):
        for x in range(w):
            r = rng.random()
            if r < 0.035:
                im.putpixel((x, y), SAND_DARK)
            elif r < 0.05:
                im.putpixel((x, y), SAND_LIGHT)
    # longleaf needles fall in bundles of 3: three short lines fanning from one point
    # (longleaf needles are long: thin lines, the 3 nearly parallel, starting a pixel apart)
    for _ in range(55):
        x, y = rng.randrange(w), rng.randrange(h)
        a = rng.uniform(0, math.pi)
        col = rng.choice(NEEDLES)
        for spread in (-0.16, 0, 0.16):
            L = rng.randint(9, 13)
            line(im, x, y, x + round(math.cos(a + spread) * L), y + round(math.sin(a + spread) * L), col)
    for _ in range(6):                       # a few fallen cones
        x, y = rng.randrange(1, w - 2), rng.randrange(1, h - 2)
        for dx, dy in ((0, 0), (1, 0), (0, 1), (1, 1), (2, 1), (1, 2)):
            im.putpixel((x + dx, y + dy), CONE)
    return im


def grass_floor(rng):
    """14x14, centered on the cell: spills 2 px over each side with a ragged edge,
    so neighbouring cells blend into one soft patch instead of squares."""
    s = CELL + 4
    im = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    for y in range(s):
        for x in range(s):
            edge = min(x, y, s - 1 - x, s - 1 - y)       # 0 or 1 = the spill-over ring
            if edge < 2 and rng.random() < (0.35 if edge == 0 else 0.7):
                continue
            r = rng.random()
            im.putpixel((x, y), LITTER[1] if r < 0.3 else LITTER[2] if r < 0.42 else LITTER[0])
    return im


def tuft(rng):
    """Wiregrass: a fountain of thin wiry blades from a small base, gaps between them."""
    w, h = CELL, CELL + 3
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    base_y = h - 1
    for _ in range(rng.randint(7, 9)):
        bx = rng.randint(2, 7)
        top_x = bx + rng.choice((-3, -2, -1, 1, 2, 3))
        top_y = base_y - rng.randint(7, 12)
        col = rng.choice(BLADES)
        line(im, bx, base_y, top_x, top_y, col)
        if rng.random() < 0.35:                       # a few pale seed heads, not every blade
            im.putpixel((max(0, min(w - 1, top_x)), max(0, top_y)), TIPS[0])
    return im


def burrow():
    """16x16, centered on the burrow's cell. The hole is in the upper middle of the cell;
    the fan of sand the tortoise kicked out spreads down below it."""
    s = 16
    im = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    cx = 7.5
    rng = random.Random(7)
    for y in range(s):
        for x in range(s):
            # apron: a wide fan, widest below the hole
            dx, dy = (x - cx) / 7.5, (y - 9) / 6.5
            if dx * dx + dy * dy <= 1 and y >= 4:
                im.putpixel((x, y), SAND_LIGHT if rng.random() > 0.45 else SAND)
    for y in range(s):
        for x in range(s):
            # hole: a dome (flat at the bottom), like a tortoise's shell outline
            dx, dy = (x - cx) / 4.6, (y - 8.5) / 4.2
            if dx * dx + dy * dy <= 1 and y <= 8:
                im.putpixel((x, y), HOLE)
            elif dx * dx + dy * dy <= 1.45 and y <= 9 and y >= 3:
                im.putpixel((x, y), HOLE_RIM)
    return im


def save_all():
    rng = random.Random(42)
    OUT.mkdir(exist_ok=True)
    out = {"db_ground": ground(rng), "db_grass_floor": grass_floor(rng), "db_burrow": burrow()}
    for i in range(4):
        out[f"db_grass_{i}"] = tuft(rng)
    for k, im in out.items():
        im.save(OUT / f"{k}.png")
    return out


def mock(art, snake_sprites):
    """Whole 320x180 screen: dark frame, ground, grass patches, 2 burrows, a snake on top, grass over it."""
    rng = random.Random(3)
    screen = Image.new("RGBA", (320, 180), c("#1e120c"))
    ox, oy = 10, 25                                   # board corner on screen (y down)
    screen.alpha_composite(art["db_ground"], (ox, oy))
    # grass patches (random walks), same idea as the game
    grass = set()
    for _ in range(10):
        x, y = rng.randrange(COLS), rng.randrange(ROWS)
        n = rng.randint(10, 22)
        for _ in range(n * 3):
            if n <= 0:
                break
            if (x, y) not in grass:
                grass.add((x, y))
                n -= 1
            dx, dy = rng.choice(((1, 0), (-1, 0), (0, 1), (0, -1)))
            x, y = min(max(x + dx, 0), COLS - 1), min(max(y + dy, 0), ROWS - 1)
    burrows = [(6, 3), (22, 11)]
    grass -= set(burrows)
    for gx, gy in grass:
        screen.alpha_composite(art["db_grass_floor"], (ox + gx * CELL - 2, oy + gy * CELL - 2))
    for bx, by in burrows:
        screen.alpha_composite(art["db_burrow"], (ox + bx * CELL - 3, oy + by * CELL - 3))
    # snake
    path = [(14, 6), (13, 6), (12, 6), (11, 6), (11, 7), (11, 8), (10, 8), (9, 8), (8, 8), (8, 9),
            (7, 9), (6, 9), (5, 9), (4, 9), (4, 8)]
    sboard = snake.snake_on_board(snake_sprites, path, bulges=(6,))
    sboard = sboard.copy()
    # make the snake board's ground see-through so it can sit on our ground
    px = sboard.load()
    for y in range(sboard.height):
        for x in range(sboard.width):
            if px[x, y] == snake.GROUND:
                px[x, y] = (0, 0, 0, 0)
    screen.alpha_composite(sboard, (ox, oy))
    # tufts over everything, lower rows in front
    tufts = [art[f"db_grass_{i}"] for i in range(4)]
    for gx, gy in sorted(grass, key=lambda p: p[1]):
        t = tufts[(gx * 7 + gy * 3) % 4]
        if (gx + gy) % 2:
            t = t.transpose(Image.FLIP_LEFT_RIGHT)
        screen.alpha_composite(t, (ox + gx * CELL, oy + gy * CELL - 3))
    return screen


if __name__ == "__main__":
    art = save_all()
    s = snake.save_all()
    m = mock(art, s)
    PREVIEW.mkdir(exist_ok=True)
    m.resize((m.width * 4, m.height * 4), Image.NEAREST).save(PREVIEW / "db_ground_mock.png")
    print("Saved ground art and preview db_ground_mock.png")
