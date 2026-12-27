"""
Soften hard black outlines on sprites ("selective outline"): each dark edge pixel becomes a darker
shade of the color right inside it, so edges stay crisp but stop looking like black lines.
Lone dark specks on the edge are removed. The burrow's hole stays black (only its rim softens).

Preview only for now: preview/db_soften_compare.png (before on the left, after on the right).
Run:  python Tools/art/soften_outlines.py
"""
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage

HERE = Path(__file__).parent
FINAL = HERE / "out" / "db_final"
OUT = HERE / "out"
DARK = 60           # a pixel this dark (average of r, g, b) or darker counts as outline
LIGHT = 215         # inside colors lighter than this (eyes, highlights) don't set the edge color
SHADE = 0.62        # outline = this fraction of the inside color (lower = darker edge)


def soften(im, keep=None, tile=False):
    """keep: a mask of pixels that must stay as they are (the burrow's hole).
    tile: the sprite joins other tiles at its edges (snake pieces), so the image border counts as inside."""
    a = np.asarray(im.convert("RGBA")).astype(float)
    h, w = a.shape[:2]
    opaque = a[..., 3] > 0
    dark = opaque & (a[..., :3].mean(2) <= DARK)
    if keep is not None:
        dark &= ~keep
    out = a.copy()
    pad = np.pad(opaque, 1, constant_values=tile)
    for y, x in zip(*np.where(dark)):
        near = pad[y:y + 3, x:x + 3]
        edge = not (near[0, 1] and near[2, 1] and near[1, 0] and near[1, 2])   # touches the outside
        if not edge:
            continue
        inside = [a[j, i, :3] for j in range(max(0, y - 1), min(h, y + 2)) for i in range(max(0, x - 1), min(w, x + 2))
                  if opaque[j, i] and not dark[j, i] and a[j, i, :3].mean() < LIGHT]
        if not inside:
            if near.sum() <= 3 and not any(opaque[j, i] and a[j, i, :3].mean() >= LIGHT
                                           for j in range(max(0, y - 1), min(h, y + 2)) for i in range(max(0, x - 1), min(w, x + 2))):
                out[y, x, 3] = 0                      # a lone speck: remove it
            continue
        out[y, x, :3] = np.mean(inside, 0) * SHADE
    return Image.fromarray(out.astype(np.uint8), "RGBA")


def hole_mask(im):
    """The burrow's hole: the biggest dark blob that doesn't touch the outside."""
    a = np.asarray(im.convert("RGBA")).astype(float)
    dark = (a[..., 3] > 0) & (a[..., :3].mean(2) <= DARK)
    lab, n = ndimage.label(dark)
    opaque = a[..., 3] > 0
    edge = ~ndimage.binary_erosion(np.pad(opaque, 1))[1:-1, 1:-1] & opaque
    best, size = None, 0
    for k in range(1, n + 1):
        blob = lab == k
        inner = blob & ~edge
        if inner.sum() > size:
            best, size = blob & ~edge, inner.sum()
    return best


def sheet(pairs, scale=6, bg=(208, 192, 175, 255)):
    pad = 4
    w = max(p[0].width for p in pairs) * 2 + pad * 3
    h = sum(p[0].height + pad for p in pairs) + pad
    s = Image.new("RGBA", (w, h), bg)
    y = pad
    for before, after in pairs:
        s.alpha_composite(before, (pad, y))
        s.alpha_composite(after, (pad * 2 + before.width + (w // 2 - before.width - pad), y))
        y += before.height + pad
    return s.resize((s.width * scale, s.height * scale), Image.NEAREST)


if __name__ == "__main__":
    names = ["db_burrow", "db_wiregrass_0_0", "db_wiregrass_2_0", "db_puff_1"]
    pairs = []
    bur = Image.open(FINAL / "db_burrow.png").convert("RGBA")
    pairs.append((bur, soften(bur, keep=hole_mask(bur))))
    for n in ["db_wiregrass_0_0", "db_wiregrass_2_0"]:
        im = Image.open(FINAL / f"{n}.png").convert("RGBA")
        pairs.append((im, soften(im)))
    for n in ["db_rat_brown_0", "db_rabbit_cottontail_0", "db_squirrel_gray_0", "db_quail_male_0", "db_hawk_0"]:
        im = Image.open(OUT / f"{n}.png").convert("RGBA")
        pairs.append((im, soften(im)))
    sheet(pairs).save(HERE / "preview" / "db_soften_compare.png")

    # the snake: every piece softened, then a whole snake drawn both ways
    import draw_diamondback as snake
    sp = snake.save_all()
    soft = {k: (soften(v, tile=True) if isinstance(v, Image.Image) else v) for k, v in sp.items()}
    path = [(14, 6), (13, 6), (12, 6), (11, 6), (11, 7), (11, 8), (10, 8), (9, 8), (8, 8), (8, 9),
            (7, 9), (6, 9), (5, 9), (4, 9), (4, 8)]
    a = snake.snake_on_board(sp, path, bulges=(6,)).crop((30, 50, 160, 110))
    b = snake.snake_on_board(soft, path, bulges=(6,)).crop((30, 50, 160, 110))
    both = Image.new("RGBA", (a.width, a.height * 2 + 4), (30, 18, 12, 255))
    both.paste(a, (0, 0))
    both.paste(b, (0, a.height + 4))
    both.resize((both.width * 6, both.height * 6), Image.NEAREST).save(HERE / "preview" / "db_soften_snake.png")
    print("saved preview/db_soften_snake.png (top before, bottom after)")
    print("saved preview/db_soften_compare.png")
