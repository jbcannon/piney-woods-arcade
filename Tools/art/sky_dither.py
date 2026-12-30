"""Soft edges between flat sky bands (Jeff's pick, Dec 29 2026): each band blends into the next with the
4x4 Bayer pattern, over half the band; the rest stays flat. Trees, poles and clouds are left alone.
Used by dove_export.py, draw_gopher_sky.py and draw_db_sky.py. Export all three: python Tools/art/sky_dither.py"""
import numpy as np
from PIL import Image

BAYER = (np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]) + .5) / 16
ZONE = 0.5           # share of each band that is patterned (1 = the whole sky, too busy)


def row_color(row):
    c, k = np.unique(row, axis=0, return_counts=True)
    return c[k.argmax()], k.max() / len(row)


def flat(img):
    """Every row in its own main color: takes the dithering (and anything in front) back out."""
    a = np.asarray(img.convert("RGB")).copy()
    for y in range(len(a)): a[y] = row_color(a[y])[0]
    return Image.fromarray(a)


def soft_bands(img, zone=ZONE):
    a = np.asarray(img.convert("RGB")).copy()
    h, w, _ = a.shape
    rows = []
    for y in range(h):
        c, share = row_color(a[y])
        if share < .3: break                 # below the open sky
        rows.append(tuple(c))
    runs, s = [], 0
    for y in range(1, len(rows) + 1):
        if y == len(rows) or rows[y] != rows[s]: runs.append((s, y, rows[s])); s = y
    runs = [r for r in runs if r[1] - r[0] >= 2]
    out = a.copy(); ys, xs = np.mgrid[0:h, 0:w]; pat = BAYER[ys % 4, xs % 4]
    for (a0, a1, ca), (b0, b1, cb) in zip(runs, runs[1:]):
        top, bot = a1 - (a1 - a0) * zone / 2, b0 + (b1 - b0) * zone / 2
        t = (ys + .5 - top) / max(1, bot - top)
        for c in (ca, cb):
            mask = (a == c).all(-1) & (ys >= a0) & (ys < b1) & (t > 0) & (t < 1)
            out[mask & (t > pat)] = cb; out[mask & (t <= pat)] = ca
    return Image.fromarray(out)


if __name__ == "__main__":
    import dove_export, draw_gopher_sky as gs
    for n, im in dove_export.backgrounds().items(): im.save(gs.DOVE / f"{n}.png")
    for p in gs.PHASES: gs.build(p).save(gs.DEST / f"gopher_sky_{p}.png")      # .meta files stay as they are
    print("saved. Diamondback: python Tools/art/draw_db_sky.py export")
