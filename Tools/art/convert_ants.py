"""
Pocket Gopher Dig: fire ant sprites from the Grok sheet.

Input:  incoming/fire_ants_raw.png  (4 ants left to right on magenta: walk A, walk B, rearing up, top view)
Like convert_gopher.py, but ants are mostly thin legs, so: light smoothing, and a low alpha cut
so legs survive the shrink. Each enemy is a pair of ants (one a bit behind and lower), so it reads
as "a few ants" at game size.
Output: out/ant_walk_a.png, out/ant_walk_b.png, out/ant_sting.png   (pairs, ready for the game)
        out/ant_single_*.png                                          (one ant, for reference)
Preview: preview/ant_sprites.png

Run:  python Tools/art/convert_ants.py [width]     (one walking ant's width in art pixels)
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter

import convert_gopher as cg

HERE = Path(__file__).parent
SRC = HERE / "incoming" / "fire_ants_raw.png"
OUT = HERE / "out"
PREVIEW = HERE / "preview"
NAMES = ["walk_a", "walk_b", "sting", "top"]
ANT_W = int(sys.argv[1]) if len(sys.argv) > 1 else 16
COLORS = 6
BLUR = 3
ALPHA_CUT = 70            # keep pixels at least this covered (legs are thin)
GAP = 2                   # empty pixels between the back ant's head and the front ant's tail
BACK_SHADE = 0.8          # back ant a little darker, for depth
EYE = (24, 14, 10)


BRIGHT = 1.45            # fire ants are bright orange-red; the AI ones sink into the dark tunnel
FLOOR = 70               # lift the darkest browns to at least this


def brighten(rgb):
    """Scale up toward bright red-orange, and lift the near-black abdomen."""
    out = rgb * BRIGHT
    out[..., 1] *= 0.85                     # a little less green = redder
    lum = out.mean(axis=-1, keepdims=True)
    out = np.where(lum < FLOOR, out + (FLOOR - lum) * np.array([1.3, 0.7, 0.5]), out)
    return out


def shrink(p, w, h):
    a = p.getchannel("A")
    rgb = p.convert("RGB").filter(ImageFilter.MedianFilter(BLUR))
    arr = np.asarray(rgb, float) * (np.asarray(a, float)[..., None] / 255)
    small = np.asarray(Image.fromarray(arr.astype(np.uint8)).resize((w, h), Image.Resampling.BOX), float)
    sa = np.asarray(a.resize((w, h), Image.Resampling.BOX), float)
    small = small / np.maximum(sa[..., None] / 255, 1e-6)
    small = brighten(small)
    img = Image.fromarray(small.clip(0, 255).astype(np.uint8))
    q = img.quantize(colors=COLORS, method=Image.Quantize.MEDIANCUT).convert("RGBA")
    q.putalpha(Image.fromarray(np.where(sa >= ALPHA_CUT, 255, 0).astype(np.uint8)))
    return q


LEG = (196, 86, 52)
LEG_TIP = (150, 60, 38)
FAR_SHIFT = 1            # far-side legs drawn a pixel forward, so they don't hide behind the near ones
FAR_SHADE = 0.62
# hand-drawn legs (the AI legs blur to mush): hip -> knee -> foot, x/y in the 16 px ant.
# Two steps of a tripod gait: legs swing forward and back, the lifted foot is one row higher.
LEGS = {
    "walk_a": [[(11, 4), (13, 5), (15, 7)],      # front leg reaching far forward
               [(9, 4), (10, 5), (10, 6)],       # middle leg lifted
               [(8, 4), (6, 5), (4, 7)]],        # back leg trailing behind
    "walk_b": [[(11, 4), (12, 5), (13, 6)],      # front leg lifted, swinging forward
               [(9, 4), (8, 5), (7, 7)],         # middle leg planted behind
               [(8, 4), (7, 5), (6, 7)]],        # back leg stepping in
}


def line(a, b):
    (x0, y0), (x1, y1) = a, b
    n = max(abs(x1 - x0), abs(y1 - y0), 1)
    return [(round(x0 + (x1 - x0) * i / n), round(y0 + (y1 - y0) * i / n)) for i in range(n + 1)]


def redraw_legs(ant, name):
    """Keep the body (rows 0-4, plus the abdomen's lower edge), then draw clean legs."""
    a = np.asarray(ant).copy()
    h = 8
    out = np.zeros((h, a.shape[1], 4), np.uint8)
    out[:5] = a[:5]
    out[5, :5] = a[5, :5]
    # far-side legs first (darker, shifted a pixel, in the other step), then near legs on top
    other = "walk_b" if name == "walk_a" else "walk_a"
    for legs, shift, shade in ((LEGS[other], FAR_SHIFT, FAR_SHADE), (LEGS[name], 0, 1.0)):
        for leg in legs:
            pts = line(leg[0], leg[1])[1:] + line(leg[1], leg[2])[1:]
            for i, (x, y) in enumerate(pts):
                x += shift
                if 0 <= x < out.shape[1]:
                    c = LEG_TIP if i == len(pts) - 1 else LEG
                    out[y, x] = (*(int(v * shade) for v in c), 255)
    return Image.fromarray(out, "RGBA")


def pair(front, back):
    """Two ants nose to tail with a small gap; the back one is a step out of phase and darker."""
    b = np.asarray(back).astype(float)
    b[..., :3] *= BACK_SHADE
    back = Image.fromarray(b.astype(np.uint8), "RGBA")
    h = max(front.height, back.height)
    img = Image.new("RGBA", (back.width + GAP + front.width, h))
    img.alpha_composite(back, (0, h - back.height))
    img.alpha_composite(front, (back.width + GAP, h - front.height))
    return img


def convert():
    sheet = cg.remove_magenta(Image.open(SRC))
    pieces = cg.split_pieces(sheet, min_gap=8)
    assert len(pieces) == 4, f"expected 4 ants, found {len(pieces)}"
    scale = ANT_W / pieces[0].width
    OUT.mkdir(exist_ok=True)
    singles, pairs = {}, {}
    for name, piece in zip(NAMES, pieces):
        w, h = max(1, round(piece.width * scale)), max(1, round(piece.height * scale))
        small = shrink(cg.prep(piece), w, h)
        if name == "walk_a":
            body = small                      # both walk frames share this body, only legs change
        if name in LEGS:
            small = redraw_legs(body, name)
        small.save(OUT / f"ant_single_{name}.png")
        singles[name] = small
        print(name, small.size)
    # back ant walks out of step; while stinging, only the front ant rears up
    combos = {"walk_a": ("walk_a", "walk_b"), "walk_b": ("walk_b", "walk_a"), "sting": ("sting", "walk_a")}
    for name, (f, b) in combos.items():
        pairs[name] = pair(singles[f], singles[b])
        pairs[name].save(OUT / f"ant_{name}.png")
        print("pair", name, pairs[name].size)
    return singles, pairs


def preview(singles, pairs):
    pad = 4
    row1 = list(singles.values())
    row2 = list(pairs.values())
    w = max(sum(s.width for s in row1), sum(s.width for s in row2)) + pad * 6
    h1 = max(s.height for s in row1)
    h2 = max(s.height for s in row2)
    sheet = Image.new("RGBA", (w, h1 + pad * 2 + 22), (*cg.SAND, 255))
    sheet.paste((255, 0, 255, 255), (0, 0, w, h1 + pad * 2))
    sheet.paste((*cg.TUNNEL, 255), (0, h1 + pad * 2 + 4, w, h1 + pad * 2 + 18))
    x = pad
    for s in row1:
        sheet.alpha_composite(s, (x, pad + h1 - s.height))
        x += s.width + pad
    x = pad
    for s in row2:
        sheet.alpha_composite(s, (x, h1 + pad * 2 + 18 - 3 - s.height))   # feet near tunnel floor
        x += s.width + pad
    out = PREVIEW / "ant_sprites.png"
    sheet.resize((sheet.width * 8, sheet.height * 8), Image.Resampling.NEAREST).save(out)
    print(out)


if __name__ == "__main__":
    preview(*convert())
