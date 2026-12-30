"""
Diamondback: a strip of morning sky and longleaf woods above the board (replaces the dark band).
Borrows Pocket Gopher's sky / pine functions (draw_gopher_sky.py, not edited) so the woods match
Dove Hunt and Pocket Gopher.

Run:  python Tools/art/draw_db_sky.py           -> preview/db_sky_options.png (for review)
      python Tools/art/draw_db_sky.py export    -> Assets/Games/Diamondback/Sprites/db_sky.png
"""
import sys
from pathlib import Path

from PIL import Image

import draw_gopher_sky as gs

HERE = Path(__file__).parent
ROOT = HERE.parent.parent
DEST = ROOT / "Assets" / "Games" / "Diamondback" / "Sprites"
W, H = 320, 180
PHASE = "5_morning"
FONT = ROOT / "Assets" / "Fonts" / "PressStart2P-Regular.ttf"


def strip(top, trees=True, heights=((18, 26), (22, 32)), phase=PHASE):
    """Sky (and woods) for the top `top` rows, trunks resting on the board's top edge."""
    gs.GROUND = top
    img = gs.sky(phase)
    if trees:
        horizon = img.getpixel((W // 2, top - 1))[:3]
        t = gs.tint_for(phase)
        shift = (0, top + 1 - gs.dove_pines.BASE_Y)
        for layer, haze in [
            (gs.irregular_line(9, heights[0], (3, 7), (14, 34), 0.25), 0.68),
            (gs.irregular_line(4, heights[1], (4, 9), (20, 48), 0.3), 0.42),
            (gs.midstory_patches(), 0.35),
        ]:
            img.alpha_composite(gs.hazed(layer, t, horizon, haze), shift)
    return img.crop((0, 0, W, top))


SPR = ROOT / "Assets" / "Games" / "Diamondback" / "Sprites"
FRAME = (30, 18, 12, 255)


def spr(name):
    return Image.open(SPR / f"{name}.png").convert("RGBA")


def board(rows, offset_y, seed=3, cols=30):
    """The board as the game builds it (sand tiles, needle drifts, green grass floor,
    wiregrass tufts, tortoise burrows, a snake and some prey), in a 320x180 frame."""
    import random
    import numpy as np
    rng = random.Random(seed)
    cell = 10
    bw, bh = cols * cell, rows * cell
    x0 = 160 - bw // 2
    top = 90 - bh // 2 - offset_y                    # image row of the board's top edge
    rise = []
    r, run = 1, 0
    for x in range(320):
        run -= 1
        if run <= 0:
            r = max(0, min(2, r + rng.choice((-1, 1)))); run = rng.randint(3, 9)
        rise.append(r)
    g = Image.new("RGBA", (bw, bh + 2), (0, 0, 0, 0))   # board pixels, row 0 = top (+2 for the rough edge)
    sand = spr("Ground/db_sand")
    for y in range(-rng.randrange(sand.height), bh + 2, sand.height):
        for x in range(-rng.randrange(sand.width), bw, sand.width):
            g.alpha_composite(sand, (x, y)) if x >= 0 and y >= 0 else g.paste(sand, (x, y), sand)
    decor = [spr(f"Ground/db_decor_{i:02d}") for i in range(19)]
    cones = [d for d in decor if d.width <= 8 and d.height <= 8]
    needles = [d for d in decor if d not in cones]
    def put(im, x, y):
        if rng.random() < 0.5: im = im.transpose(Image.FLIP_LEFT_RIGHT)
        g.alpha_composite(im, (int(x), int(y))) if 0 <= x and 0 <= y and x + im.width <= bw and y + im.height <= g.height else g.paste(im, (int(x), int(y)), im)
    for _ in range(rng.randint(6, 9)):
        cx, cy, rad = rng.uniform(0, bw), rng.uniform(0, bh), rng.uniform(10, 30)
        for _ in range(rng.randint(10, 22)):
            d = rng.choice(cones if rng.random() < 0.12 else needles)
            put(d, cx + rng.gauss(0, rad / 2) - d.width / 2, cy + rng.gauss(0, rad / 3) - d.height / 2 + 2)
    for _ in range(rng.randint(18, 28)):
        d = rng.choice(needles); put(d, rng.uniform(0, bw), rng.uniform(0, bh))
    grass = set()
    for _ in range(14):
        c = [rng.randrange(cols), rng.randrange(rows)]; size = rng.randint(10, 22)
        for _ in range(size * 3):
            if size <= 0: break
            if tuple(c) not in grass: grass.add(tuple(c)); size -= 1
            d = rng.choice(((0, 1), (0, -1), (1, 0), (-1, 0)))
            c = [min(cols - 1, max(0, c[0] + d[0])), min(rows - 1, max(0, c[1] + d[1]))]
    a = np.array(g).astype(float)
    m = np.zeros((g.height, bw), bool)
    for (cx, cy) in grass:
        m[2 + cy * cell: 2 + cy * cell + cell, cx * cell: cx * cell + cell] = True
    a[m, :3] = a[m, :3] * 0.57 + np.array((110, 128, 60)) * 0.43
    g = Image.fromarray(a.astype("uint8"))
    out = Image.new("RGBA", (320, 180), (0, 0, 0, 0))
    out.alpha_composite(g, (x0, top - 2))
    # frame (rough top edge)
    fa = np.array(out)
    for x in range(320):
        for y in range(180):
            inside = x0 <= x < x0 + bw and top - rise[x] <= y < top + bh
            if not inside:
                fa[y, x] = FRAME if y >= top or fa[y, x, 3] == 0 or y < top - rise[x] else fa[y, x]
    out = Image.fromarray(fa)
    for y in range(top):                                   # clear the band above (sky goes there)
        for x in range(320):
            if not (x0 <= x < x0 + bw and y >= top - rise[x]):
                out.putpixel((x, y), (0, 0, 0, 0))
    def cellpos(cx, cy):                                   # top-left of a cell in the image
        return x0 + cx * cell, top + cy * cell
    burrow = spr("Ground/db_burrow_tortoise")
    for cx, cy in ((7, 5), (22, 10)):
        px, py = cellpos(cx, cy)
        out.alpha_composite(burrow, (px + 5 - burrow.width // 2, py + 5 - burrow.height // 2))
    sn = [(9, 9), (10, 9), (11, 9), (12, 9), (13, 9), (14, 9), (15, 9)]
    tail, st, head = spr("db_tail_0"), spr("db_straight"), spr("db_head_0")
    for i, (cx, cy) in enumerate(sn):
        px, py = cellpos(cx, cy)
        im = tail if i == 0 else head if i == len(sn) - 1 else st
        out.alpha_composite(im, (px + 5 - im.width // 2, py + 5 - im.height // 2))
    for name, (cx, cy) in (("db_rat_brown_0", (19, 4)), ("db_rabbit_cottontail_0", (25, 2)), ("db_frog_0", (4, 11)), ("db_squirrel_gray_0", (12, 1))):
        im = spr(name); px, py = cellpos(cx, cy)
        out.alpha_composite(im, (px + 5 - im.width // 2, py + 5 - im.height // 2))
    tufts = [spr(f"Ground/db_wiregrass_{k}_0") for k in range(8)]
    for (cx, cy) in sorted(grass, key=lambda c: c[1]):    # lower rows in front
        if rng.random() > 0.4 or (cx, cy) in sn: continue
        t = rng.choice(tufts)
        if rng.random() < 0.5: t = t.transpose(Image.FLIP_LEFT_RIGHT)
        px, py = cellpos(cx, cy)
        out.alpha_composite(t, (px + 5 - t.width // 2 + rng.randint(-1, 1), py + cell - t.height)) if py + cell - t.height >= 0 else out.paste(t, (px + 5 - t.width // 2, py + cell - t.height), t)
    return out, top


def mock(rows, offset_y, sky_fn, cols=30, seed=3):
    b, top = board(rows, offset_y, seed, cols)
    out = Image.new("RGBA", (W, H), FRAME)
    if sky_fn is not None:
        out.alpha_composite(sky_fn(top), (0, 0))
    out.alpha_composite(b)
    return out


def hud(im, scale=4):
    """Big copy with the score line drawn like the game's HUD (white, 6 canvas units = 1 art px)."""
    from PIL import ImageDraw, ImageFont
    big = im.convert("RGB").resize((W * scale, H * scale), Image.NEAREST)
    d = ImageDraw.Draw(big)
    f = ImageFont.truetype(str(FONT), 6 * scale)
    d.text((10 * scale, 2 * scale), "SCORE 140", font=f, fill=(243, 212, 122), stroke_width=scale // 2, stroke_fill=(30, 18, 12))
    d.text((W * scale - 10 * scale, 2 * scale), "BEST 610", font=f, fill="white", anchor="ra", stroke_width=scale // 2, stroke_fill=(30, 18, 12))
    return big


def preview():
    tall = ((24, 34), (30, 44))
    taller = ((28, 38), (34, 48))
    opts = [
        mock(14, -15, lambda t: strip(t, heights=tall)),
        mock(14, -20, lambda t: strip(t, heights=taller), cols=32),
        mock(14, -20, lambda t: strip(t, heights=taller), cols=32, seed=8),
        mock(14, -20, lambda t: strip(t, heights=taller), cols=32, seed=21),
    ]
    s = 3
    sheet = Image.new("RGB", ((W * s) * 2 + 12, (H * s) * 2 + 12), (0, 0, 0))
    for i, im in enumerate(opts):
        sheet.paste(hud(im, s), ((i % 2) * (W * s + 12), (i // 2) * (H * s + 12)))
    out = HERE / "preview" / "db_sky_options.png"
    sheet.save(out)
    print(out)


TOP = 40                                   # rows of sky above the board (board: 32 x 14 cells, on the bottom edge)
TALL = ((28, 38), (34, 48))


def export():
    import re
    import uuid
    png = DEST / "db_sky.png"
    strip(TOP, heights=TALL).save(png)
    meta = png.with_name(png.name + ".meta")
    if meta.exists(): return print(png)          # keep its settings: the game needs Read/Write on for this one
    tpl = (DEST / "db_life.png.meta").read_text()
    guid = re.search(r"^guid: (\w+)", meta.read_text(), re.M).group(1) if meta.exists() else uuid.uuid4().hex
    meta.write_text(re.sub(r"^guid: \w+", f"guid: {guid}", tpl, flags=re.M), newline="\n")
    print(png, guid)


if __name__ == "__main__":
    export() if "export" in sys.argv else preview()
