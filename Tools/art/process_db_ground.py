"""
Diamondback ground from ChatGPT (incoming/db_ground_raw.png), broken into parts so the game can
lay it out differently every round:

  out/db_sand.png        plain sand tile (needles and cones painted out), repeats seamlessly
  out/db_decor_N.png     each pine cone / needle bundle cut out on its own (transparent around it)

The game tiles the sand from a random offset and scatters the stamps at random, flipped at random.
Previews:
  preview/db_ground_variants.png   3 random layouts
  preview/db_ground_mock.png       one layout with the snake, grass, burrows and animals
  preview/db_ground_stamps.png     the stamps, big, to check they're crisp
Run:  python Tools/art/process_db_ground.py
"""
import colorsys
import random
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage

import draw_diamondback as snake
import draw_diamondback_ground as dg

HERE = Path(__file__).parent
RAW = HERE / "incoming" / "db_ground_raw.png"
OUT = HERE / "out"
PREVIEW = HERE / "preview"

GRID = 13.2             # ChatGPT's art pixels are about 13.2 image pixels across
SAND_CONTRAST = 1.4     # how far apart the sand shades are (1 = as ChatGPT drew it)
SAND_SATURATION = 1.4   # richer, less washed-out sand (1 = as drawn)
SAND_DARKEN = 8         # pulls the sand a little darker
BROWN_SATURATION = 1.2  # needles and cones
DRIFTS = (6, 9)         # needle drifts per board
LOOSE = (18, 28)         # loose needles scattered between drifts
CONE_SHARE = 0.12       # how many of them are cones


def is_brown(c):
    return int(c[0]) - int(c[2]) > 45


def centers(x0, y0, w, h, px, py):
    for j in range(h):
        for i in range(w):
            yield i, j, int(x0 + px + (i + 0.5) * GRID), int(y0 + py + (j + 0.5) * GRID)


def sample(a, x0, y0, w, h, px=0.0, py=0.0):
    """One color per art pixel: the median of the middle of each ChatGPT block (ignores blurry edges)."""
    out = np.zeros((h, w, 3), np.uint8)
    for i, j, cx, cy in centers(x0, y0, w, h, px, py):
        block = a[max(0, cy - 2):cy + 3, max(0, cx - 2):cx + 3].reshape(-1, 3)
        if len(block):
            out[j, i] = np.median(block, 0)
    return out


def blockiness(a, x0, y0, w, h, px, py):
    """How badly a grid phase lines up with ChatGPT's blocks (low = sampling right in the block centers)."""
    d = 0.0
    for i, j, cx, cy in centers(x0, y0, w, h, px, py):
        b = a[max(0, cy - 4):cy + 5, max(0, cx - 4):cx + 5]
        if b.size:
            d += b.reshape(-1, 3).std(0).sum()
    return d


def reduce(pixels, n):
    strip = Image.new("RGB", (len(pixels), 1))
    strip.putdata([tuple(int(v) for v in p) for p in pixels])
    q = strip.quantize(n, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).convert("RGB")
    return list(q.get_flattened_data())


def richer(c, sat, dark=0):
    h, l, s = colorsys.rgb_to_hls(*(v / 255 for v in c))
    r, g, b = colorsys.hls_to_rgb(h, max(0, l - dark / 255), min(1, s * sat))
    return int(r * 255), int(g * 255), int(b * 255)


def line(im, x0, y0, x1, y1, col, tip):
    """1-pixel line, the last 2 pixels in the lighter tip color."""
    n = max(abs(x1 - x0), abs(y1 - y0))
    pts = [(round(x0 + (x1 - x0) * k / n), round(y0 + (y1 - y0) * k / n)) for k in range(n + 1)]
    for k, xy in enumerate(pts):
        im.putpixel(xy, (tip if k >= n - 1 else col) + (255,))


def needles(rng, browns):
    """Fallen longleaf needles: a bundle of 1-5 needles, from tight and parallel to splayed wide,
    each a different length."""
    import math
    im = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    base = rng.uniform(0, math.tau)
    count = rng.choice((1, 2, 2, 3, 3, 3, 4, 5))
    spread = rng.choice((0.06, 0.15, 0.3, 0.45))           # tight ... splayed
    for k in range(count):
        a = base + (k - (count - 1) / 2) * spread * rng.uniform(0.7, 1.3)
        length = rng.randint(6, 13)
        line(im, 16, 16, 16 + round(math.cos(a) * length), 16 + round(math.sin(a) * length), browns[2], browns[-1])
    im.putpixel((16, 16), browns[0] + (255,))         # the sheath where they join
    return im.crop(im.getbbox())


def build():
    a = np.asarray(Image.open(RAW).convert("RGB")).astype(float)
    W, H = int(a.shape[1] / GRID), int(a.shape[0] / GRID)
    tile = sample(a, 0, 0, W, H)
    brown = np.array([[is_brown(tile[y, x]) for x in range(W)] for y in range(H)])

    # --- stamps: each brown object, re-sampled with its own best grid phase so it's crisp
    labels, n = ndimage.label(ndimage.binary_dilation(brown, iterations=1), np.ones((3, 3)))
    stamps = []
    for k in range(1, n + 1):
        ys, xs = np.where(labels == k)
        if len(ys) < 6:
            continue
        x0, y0 = xs.min() - 1, ys.min() - 1
        w, h = xs.max() - x0 + 2, ys.max() - y0 + 2
        _, px, py = min((blockiness(a, x0 * GRID, y0 * GRID, w, h, px, py), px, py)
                        for px in np.arange(-6, 7, 1.0) for py in np.arange(-6, 7, 1.0))
        stamps.append(sample(a, x0 * GRID, y0 * GRID, w, h, px, py))

    # one shared set of browns for all stamps
    allb = [tuple(int(v) for v in c) for s in stamps for c in s.reshape(-1, 3) if is_brown(c)]
    mapping = dict(zip(allb, reduce(allb, 5)))
    decor = []
    for s in stamps:
        im = Image.new("RGBA", (s.shape[1], s.shape[0]), (0, 0, 0, 0))
        for y in range(s.shape[0]):
            for x in range(s.shape[1]):
                c = tuple(int(v) for v in s[y, x])
                if is_brown(c):
                    im.putpixel((x, y), richer(mapping[c], BROWN_SATURATION) + (255,))
        if im.getbbox():
            im = im.crop(im.getbbox())
            if im.width <= 8:                  # a cone (needle bundles are long and thin)
                decor.append(im)
    browns = sorted(set(richer(c, BROWN_SATURATION) for c in mapping.values()), key=sum)
    decor += [needles(random.Random(i), browns) for i in range(16)]

    # --- sand: paint out the brown by spreading the neighboring sand in, then clean and enrich
    sand = tile.astype(float)
    hole = ndimage.binary_dilation(brown, iterations=1)
    while hole.any():
        known = ~hole
        acc = np.zeros_like(sand)
        cnt = np.zeros(hole.shape)
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
            acc += np.roll(sand * known[..., None], (dy, dx), (0, 1))
            cnt += np.roll(known, (dy, dx), (0, 1))
        fill = hole & (cnt > 0)
        sand[fill] = acc[fill] / cnt[fill][:, None]
        hole &= ~fill
    q = reduce([tuple(c) for c in sand.reshape(-1, 3).astype(int)], 4)
    avg = np.mean(q, 0)
    q = [tuple(int(v) for v in np.clip(avg + (np.array(c) - avg) * SAND_CONTRAST, 0, 255)) for c in q]
    q = [richer(c, SAND_SATURATION, SAND_DARKEN) for c in q]
    sand_im = Image.new("RGBA", (W, H))
    sand_im.putdata([c + (255,) for c in q])
    return sand_im, decor


def layout(sand, decor, rng, w=300, h=150):
    """One board: sand tiled from a random offset, stamps scattered and flipped at random."""
    board = Image.new("RGBA", (w, h))
    ox, oy = rng.randrange(sand.width), rng.randrange(sand.height)
    for y in range(-oy, h, sand.height):
        for x in range(-ox, w, sand.width):
            board.paste(sand, (x, y))
    # needles pile up in drifts (under the pines), with a few loose ones between
    cones = [d for d in decor if d.width <= 8 and d.height <= 8]
    loose = [d for d in decor if d not in cones]
    drifts = [(rng.uniform(0, w), rng.uniform(0, h), rng.uniform(10, 30), rng.randint(10, 22))
              for _ in range(rng.randint(*DRIFTS))]
    spots = []
    for cx, cy, r, n in drifts:
        spots += [(rng.gauss(cx, r / 2), rng.gauss(cy, r / 3), rng.random() < CONE_SHARE) for _ in range(n)]
    spots += [(rng.uniform(0, w), rng.uniform(0, h), False) for _ in range(rng.randint(*LOOSE))]
    for x, y, cone in spots:
        d = rng.choice(cones if cone else loose)
        if rng.random() < 0.5:
            d = d.transpose(Image.FLIP_LEFT_RIGHT)
        if rng.random() < 0.5:
            d = d.transpose(Image.FLIP_TOP_BOTTOM)
        board.paste(d, (int(x) - d.width // 2, int(y) - d.height // 2), d)   # paste clips at the edges
    return board


if __name__ == "__main__":
    sand, decor = build()
    OUT.mkdir(exist_ok=True)
    PREVIEW.mkdir(exist_ok=True)
    art = dg.save_all()                        # grass, burrow (still the placeholders); also writes its own db_ground
    sand.save(OUT / "db_sand.png")
    for i, d in enumerate(decor):
        d.save(OUT / f"db_decor_{i}.png")
    boards = [layout(sand, decor, random.Random(s)) for s in (1, 2, 3)]
    boards[0].save(OUT / "db_ground.png")
    sheet = Image.new("RGBA", (300, 150 * 3 + 8), (30, 18, 12, 255))
    for i, b in enumerate(boards):
        sheet.paste(b, (0, i * 154))
    sheet.resize((sheet.width * 3, sheet.height * 3), Image.NEAREST).save(PREVIEW / "db_ground_variants.png")
    art["db_ground"] = boards[0]
    m = dg.mock(art, snake.save_all())
    for name, (cx, cy) in {"db_rat_brown_0": (18, 4), "db_rabbit_cottontail_0": (25, 7),
                           "db_squirrel_gray_0": (3, 12), "db_quail_male_0": (16, 12)}.items():
        im = Image.open(OUT / f"{name}.png").convert("RGBA")
        m.alpha_composite(im, (10 + cx * 10 + 5 - im.width // 2, 25 + cy * 10 + 11 - im.height))
    m.resize((m.width * 4, m.height * 4), Image.NEAREST).save(PREVIEW / "db_ground_mock.png")
    st = Image.new("RGBA", (sum(d.width + 3 for d in decor) + 3, max(d.height for d in decor) + 6), sand.getpixel((0, 0)))
    x = 3
    for d in decor:
        st.alpha_composite(d, (x, 3))
        x += d.width + 3
    st.resize((st.width * 8, st.height * 8), Image.NEAREST).save(PREVIEW / "db_ground_stamps.png")
    print(f"sand {sand.size}, {len(decor)} stamps:", [d.size for d in decor])
