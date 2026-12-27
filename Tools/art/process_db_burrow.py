"""
Diamondback gopher tortoise burrow from ChatGPT: incoming/db_burrow_raw.png (on magenta)
-> out/db_burrow_new.png, shrunk to about 2 cells wide. Also prints where the hole's center is,
because the game centers the hole (not the whole sprite) on the burrow cell.
Run:  python Tools/art/process_db_burrow.py
"""
from pathlib import Path

import numpy as np
from PIL import Image

import process_db_ground as pg

HERE = Path(__file__).parent
RAW = HERE / "incoming" / "db_burrow_raw.png"
OUT = HERE / "out"
WIDTH = 42          # game pixels across (a cell is 10)
COLORS = 7


def burrow():
    a = np.asarray(Image.open(RAW).convert("RGB")).astype(int)
    mag = (a[..., 0] > 170) & (a[..., 1] < 110) & (a[..., 2] > 170)
    ys, xs = np.where(~mag)
    a, m = a[ys.min():ys.max() + 1, xs.min():xs.max() + 1], ~mag[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
    step = a.shape[1] / WIDTH
    w, h = WIDTH, int(round(a.shape[0] / step))
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    for j in range(h):
        for i in range(w):
            y0, y1, x0, x1 = int(j * step), int((j + 1) * step), int(i * step), int((i + 1) * step)
            bm = m[y0:y1, x0:x1]
            if bm.size and bm.mean() >= 0.5:
                im.putpixel((i, j), tuple(int(v) for v in np.median(a[y0:y1, x0:x1][bm], 0)) + (255,))
    pix = [c[:3] for c in im.get_flattened_data() if c[3]]
    mapping = dict(zip(pix, pg.reduce(pix, COLORS)))
    p = im.load()
    for y in range(h):
        for x in range(w):
            if p[x, y][3]:
                p[x, y] = mapping[p[x, y][:3]] + (255,)
    # the hole: the darkest pixels
    hole = [(x, y) for y in range(h) for x in range(w) if p[x, y][3] and sum(p[x, y][:3]) < 90]
    hx = sum(x for x, _ in hole) / len(hole)
    hy = sum(y for _, y in hole) / len(hole)
    return im, (hx, hy)


if __name__ == "__main__":
    im, (hx, hy) = burrow()
    im.save(OUT / "db_burrow_new.png")
    im.resize((im.width * 10, im.height * 10), Image.NEAREST).save(HERE / "preview" / "db_burrow_big.png")
    print(f"burrow {im.size}, hole center at ({hx:.1f}, {hy:.1f})")
