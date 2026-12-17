"""
Dove Hunt field: distant telephone pole + wires + tiny wire doves, and the layer layout
(sky, pole, four depth rows of flowers with haze between, hunter, front flowers).

Sprites (Tools/art/out/):
  pole.png                      old crooked wooden pole, deep in the background
  wiredove_sit1/2.png           tiny perched dove, two poses
  wiredove_fly1/2.png           tiny flying dove, wings up / down

compose() builds one 320x180 frame for previews; the layer order, depths and haze bands
here are the plan for the Unity scene (one sorting layer per depth).
Run:  python Tools/art/dove_field.py
"""
import math
import random
from pathlib import Path

import numpy as np
from PIL import Image

from pixelize import hex_to_rgb, pixelize

OUT = Path(__file__).with_name("out")
OUT.mkdir(exist_ok=True)

W, H = 320, 180

# ------------------------------------------------------------------ pole
POLE_H = 40
POLE_COLORS = {"d": "#3a2014", "m": "#5c3522", "g": "#5e5866", "i": "#c2bcb6"}
PC = {k: hex_to_rgb(v) for k, v in POLE_COLORS.items()}
ARM_Y = 3                      # crossarm row from the top
ARM_HALF = 4                   # crossarm reaches this far each side of the pole


def draw_pole(seed=3, POLE_H=POLE_H, ARM_HALF=ARM_HALF, ARM_Y=ARM_Y):
    rng = random.Random(seed)
    w = ARM_HALF * 2 + 5
    img = Image.new("RGBA", (w, POLE_H), (0, 0, 0, 0))
    base_x = w // 2
    rng_lean = rng.uniform(-0.06, 0.07)

    def px(x, y, c):
        if 0 <= x < w and 0 <= y < POLE_H:
            img.putpixel((x, y), (*PC[c], 255))

    def pole_x(y):
        up = POLE_H - y
        lean = rng_lean * up + 0.6 * math.sin(up / 9 + seed)   # each pole leans its own way
        return base_x + round(lean) - 2

    for y in range(POLE_H):
        x = pole_x(y)
        px(x, y, "d")                                  # shaded side
        px(x + 1, y, "g" if rng.random() < 0.25 else "m")   # weathered gray streaks
    top_x = pole_x(0)
    # crossarm, a hair crooked
    for dx in range(-ARM_HALF, ARM_HALF + 1):
        y = ARM_Y + (1 if dx > 2 else 0)
        px(top_x + dx, y, "m")
        px(top_x + dx, y + 1, "d")
    # diagonal braces
    for i in range(1, 3):
        px(top_x - i, ARM_Y + 1 + i, "d")
        px(top_x + 1 + i, ARM_Y + 1 + i, "d")
    # insulators on top of the arm
    for dx in (-ARM_HALF + 1, ARM_HALF - 1):
        y = ARM_Y - 1 + (1 if dx > 2 else 0)
        px(top_x + dx, y, "i")
    ends = [(top_x - ARM_HALF + 1, ARM_Y), (top_x + ARM_HALF - 1, ARM_Y + 1)]
    return img, ends


# ------------------------------------------------------------------ wire doves
WD = {k: hex_to_rgb(v) for k, v in {"M": "#6a4a5e", "m": "#3d3846", "h": "#a56a6a"}.items()}
WIRE_DOVES = {
    "sit1": ["...h.",
             "mMMMM",
             ".MMM."],
    "sit2": ["....h",              # head up, looking around
             "mMMM.",
             ".MMM."],
    "fly1": ["M...M",
             ".MhM.",
             "....."],
    "fly2": [".....",
             ".MhM.",
             "M...M"],
}


def wire_dove(name):
    rows = WIRE_DOVES[name]
    img = Image.new("RGBA", (5, 3), (0, 0, 0, 0))
    for y, r in enumerate(rows):
        for x, ch in enumerate(r):
            if ch != ".":
                img.putpixel((x, y), (*WD[ch], 255))
    return img


# ------------------------------------------------------------------ layout
WIRE = hex_to_rgb("#252030")
POLE_POS = (236, 136)          # deep background; base hidden behind the far flowers
SAG = 5

# Depth rows, far to near: (name, height range px, baseline y, haze over this row and behind)
DEPTHS = [
    ("far",     (6, 9),   134, 0.45),
    ("back",    (10, 15), 140, 0.30),
    ("midback", (16, 23), 147, 0.18),
    ("mid",     (25, 36), 154, 0.08),
]
POLE_HAZE = 0.35
FRONT_GROUPS = [3, 2, 1]       # 6 front flowers in 3 clumps


def wire_y(x, anchor, side):
    """Wire height at screen x: sags from the anchor toward a pole off-screen."""
    ax, ay = anchor
    span = 260
    t = (x - ax) / (span * side)                       # 0 at the pole, 1 at the next pole
    return ay + 4 * SAG * t * (1 - t)


def flower_set():
    import dove_flowers
    return dove_flowers.build()


def scaled(img, height):
    """Shrink a flower to `height` px and snap to the palette."""
    from dove_flowers import RAMPS
    return pixelize(img, height=height, ramps=RAMPS)


def clusters(rng, x0, x1, n_clumps, per_clump, spread):
    """x positions in clumps with open gaps between, plus a few loners."""
    xs = []
    centers = sorted(rng.uniform(x0, x1) for _ in range(n_clumps))
    for c in centers:
        for _ in range(rng.randint(*per_clump)):
            xs.append(round(rng.gauss(c, spread)))
    for _ in range(max(1, n_clumps // 3)):
        xs.append(round(rng.uniform(x0, x1)))       # loners
    return sorted(xs)


def layout(seed=5):
    """Flowers per depth row, clustered. Seed heads never flip (they face east)."""
    rng = random.Random(seed)
    fl = flower_set()
    keys = list(fl)
    late = [k for k in keys if k[1] != "bloom"]

    def pick():
        k = rng.choice(late if rng.random() < 0.7 else keys)     # mostly late season
        img = fl[k]
        if k[1] != "seed" and rng.random() < 0.5:
            img = img.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
        return img

    rows = []
    for i, (name, (h0, h1), base, haze) in enumerate(DEPTHS):
        far = len(DEPTHS) - i                            # farther rows: more, tighter clumps
        xs = clusters(rng, -10, W + 10, n_clumps=3 + far * 2,
                      per_clump=(2, 3 + far * 2), spread=3 + i * 3)
        items = [(scaled(pick(), rng.randint(h0, h1)), x, base + rng.randint(-1, 2)) for x in xs]
        rows.append((name, haze, items))
    front = []
    centers = [rng.uniform(10, 70), rng.uniform(150, 200), rng.uniform(270, 310)]
    for g, c in zip(FRONT_GROUPS, centers):
        for _ in range(g):
            front.append((pick(), round(rng.gauss(c, 9)), 184 + rng.randint(0, 8)))
    return rows, front


def sky_without_flowers(bg):
    """The phase backgrounds have the 3 original flowers painted in at the left.
    Rows repeat across the picture, so copy each row's pixels from further right."""
    a = np.asarray(bg).copy()
    a[90:, 0:60] = a[90:, 120:180]
    return Image.fromarray(a, "RGBA")


def tinted(layer, tint):
    a = np.asarray(layer, dtype=float)
    a[..., :3] *= tint
    return Image.fromarray(a.clip(0, 255).astype(np.uint8), "RGBA")


def haze_sheet(color, alpha, bottom):
    """See-through band in the horizon color, from the top of the screen down to `bottom`
    (a row's baseline): atmospheric perspective. Ground nearer than the row stays clear.
    In Unity: a sprite between depth layers, its color crossfaded per phase."""
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    img.paste((*color, round(255 * alpha)), (0, 0, W, bottom))
    return img


def compose(bg, lay, hunter_fn=None, tint=(1, 1, 1), doves_on_wire=(), flyers=(), pole=None):
    """One 320x180 frame: sky, pole + wires, depth rows with haze between, hunter, front."""
    rows, front = lay
    c = Image.new("RGBA", (W, H), bg.getpixel((5, 2)))
    c.alpha_composite(sky_without_flowers(bg), (-20, H - bg.height))
    horizon = c.getpixel((W // 2, 112))[:3]              # sky color just above the clouds

    # deep background: pole, wires, wire doves
    deep = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    pole_img, ends = pole or draw_pole()
    px0 = POLE_POS[0] - pole_img.width // 2
    py0 = POLE_POS[1] - pole_img.height
    anchors = [(px0 + ex, py0 + ey) for ex, ey in ends]
    for anchor, side in zip(anchors, (-1, 1)):
        xs = range(0, anchor[0] + 1) if side < 0 else range(anchor[0], W)
        for x in xs:
            deep.putpixel((x, round(wire_y(x, anchor, side))), (*WIRE, 255))
    deep.alpha_composite(pole_img, (px0, py0))
    for name, x, side in doves_on_wire:
        anchor = anchors[0 if side < 0 else 1]
        deep.alpha_composite(wire_dove(name), (x - 2, round(wire_y(x, anchor, side)) - 3))
    for name, x, y in flyers:
        deep.alpha_composite(wire_dove(name), (round(x), round(y)))
    c.alpha_composite(tinted(deep, tint))
    c.alpha_composite(haze_sheet(horizon, POLE_HAZE, POLE_POS[1] + 2))

    # flower rows, far to near, each followed by its haze band
    for (name, haze, items), depth in zip(rows, DEPTHS):
        layer = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        for img, x, yb in items:
            layer.alpha_composite(img, (x - img.width // 2, yb - img.height))
        c.alpha_composite(tinted(layer, tint))
        c.alpha_composite(haze_sheet(horizon, haze * 0.5, depth[2] + 3))

    near = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    if hunter_fn:
        hunter_fn(near)
    for img, x, yb in front:
        near.alpha_composite(img, (x - img.width // 2, yb - img.height))
    c.alpha_composite(tinted(near, tint))
    return c


RAISE = 24          # move the horizon up this many px; the gap below is filled with soil


def raise_horizon(bg, n=RAISE, seed=2):
    """Shift the whole background up n px and extend the soil at the bottom by
    re-using the original soil rows (with random sideways offsets so it doesn't repeat)."""
    rng = random.Random(seed)
    a = np.asarray(bg)
    h, w, _ = a.shape
    soil = a[h - 16:h]                                  # bottom rows are plain soil
    out = np.zeros_like(a)
    out[:h - n] = a[n:]
    for i in range(n):
        row = soil[rng.randrange(len(soil))]
        out[h - n + i] = np.roll(row, rng.randrange(w), axis=0)
    return Image.fromarray(out, "RGBA")


# ---------------------------------------------------------- far power line + foreground
LINE_POLES = [(18, 117), (92, 118), (166, 116), (240, 118), (314, 117)]   # base x, y on screen
LINE_POLE_H = 18
LINE_HAZE = 0.2   # was 0.5; lower so the wire reads over the far woods
LINE_SAG = 3
TINY = {k: hex_to_rgb(v) for k, v in {"M": "#6a4a5e", "h": "#a56a6a"}.items()}
TINY_DOVES = {                       # at this distance a dove is 3x2 px
    "sit1": ["..h", "MMM"],
    "sit2": ["...", "MMh"],
    "fly1": ["M.M", ".h."],
    "fly2": [".h.", "M.M"],
}
# (plant, stage, x, ground y, flip, height scale, lean degrees: + = top leans left)
FOREGROUND = [("B", "seed", 236, 191, False, 1.0, 5), ("A", "seed", 270, 194, True, 0.85, -4),
              ("C", "seed", 302, 190, False, 1.0, 0)]      # dead only, varied so they aren't clones


# Dead plants standing with the 3 painted sunflowers (1x lifts, same ground line)
# (plant, stage, x, ground y, height px). Dried plants only, sized to match the painted ones.
BG_DEAD = [("C", "seed", 8, 146, 33), ("B", "seed", 39, 145, 39), ("A", "seed", 46, 144, 28),
           ("C", "bloom", 70, 146, 35), ("B", "seed", 97, 145, 30), ("A", "seed", 106, 146, 41)]  # uneven, clumped
BG_DEAD_HAZE = 0.15
# Small live blooms poking up out of the far field band, clumped under the poles
FIELD_TOP = 124                 # rows below this are hidden "in" the field band
FAR_LIVE_CLUMPS = [(92, 5), (128, 3), (166, 5), (204, 4)]   # (x center, count)
FAR_LIVE_HAZE = 0.15

_cache = {}


def flowers(scale):
    if scale not in _cache:
        import dove_flowers
        _cache[scale] = dove_flowers.build(scale=scale)
    return _cache[scale]


def bg_dead():
    fl = flowers(1)
    from dove_flowers import RAMPS
    return [(pixelize(fl[(p, k)], height=h, ramps=RAMPS), x, yb) for p, k, x, yb, h in BG_DEAD]


def far_live(seed=8):
    """Blooms 10-15 px tall; only the part above FIELD_TOP shows."""
    rng = random.Random(seed)
    fl = flowers(1)
    blooms = [fl[(p, "bloom")] for p in "ABC"]
    out = []
    for cx, n in FAR_LIVE_CLUMPS:
        for _ in range(n):
            img = scaled(rng.choice(blooms), rng.randint(13, 18))
            if rng.random() < 0.5:
                img = img.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
            x = round(rng.gauss(cx, 4))
            yb = FIELD_TOP + rng.randint(1, 5)               # bottom sunk into the field
            top = yb - img.height
            keep = FIELD_TOP - top                           # rows that stick out above the field
            if keep > 0:
                out.append((img.crop((0, 0, img.width, keep)), x, top))
    return out


def behind_painted(layer):
    import dove_flowers
    flowers(1)                                         # makes sure PAINTED is computed
    m = dove_flowers.PAINTED                           # background coords (360x172)
    a = np.asarray(layer).copy()
    dy = (H - m.shape[0]) - RAISE                      # background drawn at y = H-172, raised
    ys, xs = np.nonzero(m)
    ys, xs = ys + dy, xs - 1                           # and x = -1
    ok = (ys >= 0) & (ys < H) & (xs >= 0) & (xs < W)
    a[ys[ok], xs[ok], 3] = 0
    return Image.fromarray(a, "RGBA")


def tiny_dove(name):
    rows = TINY_DOVES[name]
    img = Image.new("RGBA", (3, 2), (0, 0, 0, 0))
    for y, r in enumerate(rows):
        for x, ch in enumerate(r):
            if ch != ".":
                img.putpixel((x, y), (*TINY[ch], 255))
    return img


def power_line():
    """Poles + list of wire spans: each span is ((x0, y0), (x1, y1)) between crossarm ends."""
    poles, spans = [], []
    prev = None
    for i, (bx, by) in enumerate(LINE_POLES):
        img, ends = draw_pole(seed=10 + i, POLE_H=LINE_POLE_H, ARM_HALF=3, ARM_Y=2)
        x0, y0 = bx - img.width // 2, by - img.height
        poles.append((img, x0, y0))
        world = [(x0 + ex, y0 + ey) for ex, ey in ends]
        if prev:
            for k in range(2):
                spans.append((prev[k], world[k]))
        prev = world
    return poles, spans


def span_y(span, x):
    (x0, y0), (x1, y1) = span
    t = (x - x0) / max(1, x1 - x0)
    return y0 + (y1 - y0) * t + 4 * LINE_SAG * t * (1 - t)


def foreground():
    fl = flowers(2)                                    # lifted again at 2x from the full-size art
    out = []
    for plant, kind, x, yb, flip, size, lean in FOREGROUND:
        img = fl[(plant, kind)]
        if flip:
            img = img.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
        if size != 1.0:
            img = scaled(img, round(img.height * size))
        if lean:                                       # rotate around the stem base
            w, h = img.size
            pad = Image.new("RGBA", (w + 2 * h, 2 * h), (0, 0, 0, 0))
            pad.alpha_composite(img, (h, 0))
            pad = pad.rotate(lean, resample=Image.Resampling.NEAREST, center=(h + w // 2, h))
            img = pad.crop((0, 0, pad.width, h)).crop(pad.crop((0, 0, pad.width, h)).getbbox())
            x += 0                                     # stem base stays roughly at x
        out.append((img, x, yb))
    return out


def painted_mask(c, thresh=38):
    """True where the background is painted flower (not sky): above the field, any pixel that
    differs a lot from its row's sky color (median of the right side, which has no tall flowers)."""
    a = np.asarray(c, dtype=float)[..., :3]
    sky = np.median(a[:, 140:], axis=1, keepdims=True)
    lum = lambda v: v @ np.array([0.3, 0.59, 0.11])
    m = (np.sqrt(((a - sky) ** 2).sum(-1)) > thresh) & (lum(a) < lum(sky) * 0.8 - 4)   # clearly darker than sky: not the pale cloud bumps
    m[FIELD_TOP - 4:] = False
    m[:, 120:] = False                                  # tall painted flowers are only at the far left
    return m


def field_top(c):
    """Per column: the first row (below the sky) where the yellow/orange field starts."""
    a = np.asarray(c, dtype=int)
    top = np.full(W, FIELD_TOP - 4)
    for x in range(W):
        rows = np.nonzero(a[100:FIELD_TOP + 4, x, 2] < 70)[0]   # field is low in blue
        if len(rows):
            top[x] = 100 + rows[0]
    return top


SOIL_TOP = 135        # plain soil starts here, just under the painted flower band


PLOW_TOP = 118       # furrows start right at the tree line (the painted flower band is replaced)
PLOW_HAZE = 0.35     # the farthest furrows fade this much toward the horizon color


def plow(c, seed=6, top=SOIL_TOP, horizon=None):
    """Repaint the soil as a plowed field: furrows running across, spaced wider toward the
    bottom (perspective), lit ridge on top, shadow below, a few clods. Uses each phase's own
    soil color so the sunrise still lights it. Skips the painted flower stalks at the left."""
    rng = np.random.default_rng(seed)
    a = np.asarray(c).copy()
    soil = np.median(a[165:, 150:, :3].reshape(-1, 3), axis=0)
    region = a[top:, :, :3].astype(float)
    keep = np.zeros(region.shape[:2], bool)
    row = np.median(region[:, 150:], axis=1, keepdims=True)                 # band color of each row
    keep[:, :75] = ((np.sqrt(((region[:, :75] - soil) ** 2).sum(-1)) > 55)  # painted flower stalks/leaves:
                    & (np.sqrt(((region[:, :75] - row) ** 2).sum(-1)) > 55)) # not soil, not the row's band
    shade = np.ones((H - top, W))
    y, gap = 0.0, 1.0 if top < SOIL_TOP else 2.0
    while y < H - top:
        r = int(y)
        wave = (np.sin(np.arange(W) / rng.uniform(20, 40) + rng.uniform(0, 6)) * gap * 0.15).round().astype(int)
        for x in range(W):
            rr = r + wave[x]
            if 0 <= rr < shade.shape[0]:
                shade[rr, x] = 1.18                              # lit ridge
            if 0 <= rr + 1 < shade.shape[0] and gap > 3:
                shade[rr + 1, x] = 1.08
            if 0 <= rr - 1 < shade.shape[0]:
                shade[rr - 1, x] = 0.72                          # furrow shadow just above the ridge
        y += gap
        gap *= 1.16
    shade *= 1 + rng.normal(0, 0.03, shade.shape)               # slight grain
    clods = rng.random(shade.shape) < 0.012
    shade[clods] *= 0.8
    new = soil * shade[..., None]
    if horizon is not None:                                     # far furrows fade into the distance
        f = np.clip(1 - np.arange(H - top) / 22, 0, 1)[:, None, None] * PLOW_HAZE
        new = new * (1 - f) + np.array(horizon, float) * f
    new = new.clip(0, 255)
    region[~keep] = new[~keep]
    a[top:, :, :3] = region.round().astype(np.uint8)
    return Image.fromarray(a, "RGBA")


def hide(layer, mask):
    a = np.asarray(layer).copy()
    a[mask, 3] = 0
    return Image.fromarray(a, "RGBA")


def compose_simple(bg, hunter_fn=None, tint=(1, 1, 1), wire_doves=(), flyers=(), line=None, fg=None,
                   extras=None, pines=None):
    """Jeff's pick: the original background (3 painted sunflowers), raised horizon,
    a far power line with tiny doves, the hunter, and a foreground sunflower cluster.
    wire_doves: (name, span index, x). flyers: (name, x, y)."""
    bg = raise_horizon(bg)
    c = Image.new("RGBA", (W, H), bg.getpixel((5, 2)))
    c.alpha_composite(bg, (-1, H - bg.height))          # skip the original's light first column
    horizon = c.getpixel((W // 2, 90))[:3]
    c = plow(c, top=PLOW_TOP, horizon=horizon)
    flower = painted_mask(c)
    ftop = field_top(c)
    below = np.arange(H)[:, None] >= ftop[None, :]       # True on and below the field edge

    for layer, haze in (pines or []):                   # far longleaf woods (dove_pines.woods()), back to front
        cut = np.asarray(layer).copy()
        cut[below, 3] = 0                               # bases hidden in the field band
        p = np.asarray(tinted(hide(Image.fromarray(cut, "RGBA"), flower), tint), dtype=float)
        p[..., :3] = p[..., :3] * (1 - haze) + np.array(horizon) * haze
        c.alpha_composite(Image.fromarray(p.clip(0, 255).astype(np.uint8), "RGBA"))

    poles, spans = line or power_line()
    deep = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    for span in spans:
        for x in range(max(0, span[0][0]), min(W, span[1][0] + 1)):
            deep.putpixel((x, round(span_y(span, x))), (*WIRE, 255))
    for img, x0, y0 in poles:
        deep.alpha_composite(img, (x0, y0))
        a = np.asarray(deep).copy()                     # extend the bottom row down to the field
        base = y0 + img.height - 1
        cols = [x0 + i for i in range(img.width) if img.getpixel((i, img.height - 1))[3]]
        for x in cols:
            if 0 <= x < W:
                a[base:ftop[x] + 1, x] = a[base, x]
        deep = Image.fromarray(a, "RGBA")
    for name, si, x in wire_doves:
        deep.alpha_composite(tiny_dove(name), (x - 1, round(span_y(spans[si], x)) - 2))
    for name, x, y in flyers:
        deep.alpha_composite(tiny_dove(name), (round(x), round(y)))
    # fade the whole power line toward the sky color (far away), then light it
    d = np.asarray(tinted(hide(deep, flower), tint), dtype=float)   # behind the painted sunflowers
    d[..., :3] = d[..., :3] * (1 - LINE_HAZE) + np.array(horizon) * LINE_HAZE
    c.alpha_composite(Image.fromarray(d.clip(0, 255).astype(np.uint8), "RGBA"))

    live, dead = extras if extras is not None else (far_live(), bg_dead())
    far = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    for img, x, top in live:
        far.alpha_composite(img, (x - img.width // 2, top))
    f = np.asarray(tinted(far, tint), dtype=float)
    f[..., :3] = f[..., :3] * (1 - FAR_LIVE_HAZE) + np.array(horizon) * FAR_LIVE_HAZE
    c.alpha_composite(Image.fromarray(f.clip(0, 255).astype(np.uint8), "RGBA"))
    mid = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    for img, x, yb in dead:
        mid.alpha_composite(img, (x - img.width // 2, yb - img.height))
    # these stand behind the 3 painted sunflowers: hide them wherever a painted flower is
    mid = hide(mid, flower)
    m = np.asarray(tinted(mid, tint), dtype=float)
    m[..., :3] = m[..., :3] * (1 - BG_DEAD_HAZE) + np.array(horizon) * BG_DEAD_HAZE
    c.alpha_composite(Image.fromarray(m.clip(0, 255).astype(np.uint8), "RGBA"))

    near = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    if hunter_fn:
        hunter_fn(near)
    for img, x, yb in (fg if fg is not None else foreground()):
        near.alpha_composite(img, (x - img.width // 2, yb - img.height))
    c.alpha_composite(tinted(near, tint))
    return c


if __name__ == "__main__":
    pole, _ = draw_pole()
    pole.save(OUT / "pole.png")
    for n in WIRE_DOVES:
        wire_dove(n).save(OUT / f"wiredove_{n}.png")
    print("Saved pole.png and wiredove_*.png")
