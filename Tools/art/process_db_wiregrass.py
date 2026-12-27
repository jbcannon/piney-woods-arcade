"""
Diamondback wiregrass from ChatGPT: incoming/db_wiregrass_raw.png (8 tufts on magenta)
-> out/db_wiregrass_<scale>_N.png, shrunk so each blade stays a solid line.
Preview: preview/db_wiregrass_mock.png (the board at each size, with the snake and animals).
Run:  python Tools/art/process_db_wiregrass.py
"""
import random
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage

import draw_diamondback as snake
import draw_diamondback_ground as dg
import process_db_burrow as pb
import process_db_ground as pg

HERE = Path(__file__).parent
RAW = HERE / "incoming" / "db_wiregrass_raw.png"
OUT = HERE / "out"
NATIVE = 8          # ChatGPT's art pixels are about 8 image pixels across
SCALES = {"half": 2}   # shrink factor from ChatGPT's own pixel size (Jeff picked half over third)
TALLER = 1.5        # stretch the tufts up this much
FINE = 0.5          # higher = thinner blades with more gaps (COVER below for the old look)
COVER = 0.22        # a game pixel becomes grass if this much of it is covered (keeps thin blades)
COLORS = 6
LIGHT = 60          # 0-100: which part of the blade color to keep (higher = lighter)
EDGE_RISE = 2       # the top edge of the sand is rough by up to this many pixels
TUFT_SHARE = {"half": 0.5}   # share of grass cells that get a tuft


def tufts(scale, taller=None, fine=None):
    taller, fine = taller or TALLER, fine or FINE
    a = np.asarray(Image.open(RAW).convert("RGB")).astype(int)
    mag = (a[..., 0] > 170) & (a[..., 1] < 110) & (a[..., 2] > 170)
    lab, _ = ndimage.label(ndimage.binary_dilation(~mag, iterations=12))
    boxes = [s for s in ndimage.find_objects(lab) if s[0].stop - s[0].start > 100]
    boxes.sort(key=lambda s: (s[0].start > 450, s[1].start))       # top row, then bottom row, left to right
    stx = NATIVE * scale
    sty = int(round(stx / taller))
    out = []
    for sy, sx in boxes:
        sub, m = a[sy, sx], ~mag[sy, sx]
        h, w = int(np.ceil(sub.shape[0] / sty)), int(np.ceil(sub.shape[1] / stx))
        im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        for j in range(h):
            for i in range(w):
                bm = m[j * sty:(j + 1) * sty, i * stx:(i + 1) * stx]
                if bm.size and bm.mean() >= fine:
                    px = sub[j * sty:(j + 1) * sty, i * stx:(i + 1) * stx][bm]
                    lum = px.sum(1)                       # favor the green blade over the dark outline
                    bright = px[lum >= np.percentile(lum, LIGHT)]
                    im.putpixel((i, j), tuple(int(v) for v in np.median(bright, 0)) + (255,))
        out.append(im.crop(im.getbbox()))
    # one small shared set of colors for all tufts
    pix = [c[:3] for t in out for c in t.get_flattened_data() if c[3]]
    mapping = dict(zip(pix, pg.reduce(pix, COLORS)))
    for t in out:
        p = t.load()
        for y in range(t.height):
            for x in range(t.width):
                if p[x, y][3]:
                    p[x, y] = mapping[p[x, y][:3]] + (255,)
    return out


def ragged_top(screen, ground, rng, ox=10, oy=25):
    """A slightly rough top edge: the sand rises 0-EDGE_RISE pixels into the border,
    changing by one pixel at most every few pixels, so it stays gentle."""
    rise, run = 1, 0
    for x in range(ground.width):
        run -= 1
        if run <= 0:
            rise = min(EDGE_RISE, max(0, rise + rng.choice((-1, 1))))
            run = rng.randint(3, 9)
        for k in range(rise):
            screen.putpixel((ox + x, oy - 1 - k), ground.getpixel((x, k + 1)))   # mirror the sand upward


def mock(tuft_list, share, rng_seed=3):
    """Board with the new ground, the snake, animals, and a tuft standing on grass cells (no green floor)."""
    sand, decor = pg.build()
    ground = pg.layout(sand, decor, random.Random(1))
    art = dg.save_all()
    art["db_ground"] = ground
    art["db_grass_floor"] = Image.new("RGBA", (1, 1), (0, 0, 0, 0))
    art.update({f"db_grass_{i}": Image.new("RGBA", (1, 1), (0, 0, 0, 0)) for i in range(4)})
    art["db_burrow"] = Image.new("RGBA", (1, 1), (0, 0, 0, 0))     # drawn below with the new burrow
    screen = dg.mock(art, snake.save_all())      # ground, burrows, snake (its own grass switched off)
    ragged_top(screen, ground, random.Random(11))
    # ChatGPT burrows, the hole centered on the burrow cell; remember where they sit
    bur, (hx, hy) = pb.burrow()
    keep_out = []
    for bx, by in ((6, 3), (22, 11)):
        x, y = int(10 + bx * 10 + 5 - hx), int(25 + by * 10 + 5 - hy)
        screen.alpha_composite(bur, (x, y))
        keep_out.append((x, y, x + bur.width, y + bur.height))
    for name, (cx, cy) in {"db_rat_brown_0": (18, 4), "db_rabbit_cottontail_0": (25, 7),
                           "db_squirrel_gray_0": (3, 12), "db_quail_male_0": (16, 12)}.items():
        im = Image.open(OUT / f"{name}.png").convert("RGBA")
        screen.alpha_composite(im, (10 + cx * 10 + 5 - im.width // 2, 25 + cy * 10 + 11 - im.height))
    # the same grass cells dg.mock uses
    rng = random.Random(rng_seed)
    grass = set()
    for _ in range(10):
        x, y = rng.randrange(dg.COLS), rng.randrange(dg.ROWS)
        n = rng.randint(10, 22)
        for _ in range(n * 3):
            if n <= 0:
                break
            if (x, y) not in grass:
                grass.add((x, y))
                n -= 1
            dx, dy = rng.choice(((1, 0), (-1, 0), (0, 1), (0, -1)))
            x, y = min(max(x + dx, 0), dg.COLS - 1), min(max(y + dy, 0), dg.ROWS - 1)
    grass -= {(6, 3), (22, 11)}
    pick = random.Random(7)
    for gx, gy in sorted(grass, key=lambda p: p[1]):                 # lower rows drawn in front
        if pick.random() > share:
            continue
        t = pick.choice(tuft_list)
        if pick.random() < 0.5:
            t = t.transpose(Image.FLIP_LEFT_RIGHT)
        x = 10 + gx * 10 + 5 - t.width // 2 + pick.randint(-1, 1)
        y = 25 + gy * 10 + 10 - t.height + 1                          # base on the cell bottom
        if any(x < x1 and x + t.width > x0 and y < y1 and y + t.height > y0 for x0, y0, x1, y1 in keep_out):
            continue                                                   # never cover a burrow
        screen.alpha_composite(t, (x, y))
    return screen


TRY = [(1.5, 0.5)]   # (taller, fine) versions to compare in the preview


if __name__ == "__main__":
    shots = []
    for taller, fine in TRY:
        tl = tufts(SCALES["half"], taller, fine)
        for i, t in enumerate(tl):
            t.save(OUT / f"db_wiregrass_{taller}_{i}.png")
        print(taller, fine, [t.size for t in tl])
        shots.append(mock(tl, TUFT_SHARE["half"]))
    sheet = Image.new("RGBA", (320, 180 * len(shots) + 6 * (len(shots) - 1)), (255, 255, 255, 255))
    for i, sh in enumerate(shots):
        sheet.paste(sh, (0, i * 186))
    sheet.resize((sheet.width * 3, sheet.height * 3), Image.NEAREST).save(HERE / "preview" / "db_wiregrass_mock.png")
