"""
Dove Hunt sunflowers, lifted from the original background art (sunflowers_5_morning.png),
so the new field keeps the look Jeff likes.

Step 1 (this file): cut the 3 existing sunflowers out at game scale (360x172 version).
  A pixel is "flower" if its color doesn't appear in the same row of the flower-free part
  of the picture (sky, clouds, field band and soil all repeat along a row). Masks from four
  phases are combined, small gaps are closed, and holes inside a plant become leaf shadow.

Step 2: late-season versions of each: "faded" (dull petals, some dropped) and
  "seed" (bloom replaced by a heavy seed head drooping east, petals mostly gone).
  Both get drying leaves, more toward the bottom.

Output: Tools/art/out/flower_<A|B|C>_<bloom|faded|seed>.png
Run:    python Tools/art/dove_flowers.py
"""
from pathlib import Path

import numpy as np
from PIL import Image

from pixelize import load_palette, to_oklab, hex_to_rgb

ROOT = Path(__file__).resolve().parents[2]
DH = Path(__file__).with_name("source")      # the original backgrounds
OUT = Path(__file__).with_name("out")
OUT.mkdir(exist_ok=True)

W, H = 360, 172
S = 1                                       # lift scale: 1 = background size, 2 = foreground
PHASES = ["sunflowers_2_nautical", "sunflowers_3_dawn", "sunflowers_4_golden", "sunflowers_5_morning"]
SOURCE = "sunflowers_5_morning"            # neutral light; phase tint does the rest
RAMPS = ["pine", "sage", "straw", "fire", "bark", "clay", "ink"]
SHADOW = hex_to_rgb("#1b3822")             # leaf shadow fill (pine)
LEAF = hex_to_rgb("#44703a")               # replaces cloud specks inside leaves (pine)
OUTLINE = hex_to_rgb("#1e120c")            # dark outline, like the original art (bark)
HEAD_ROWS = 12                              # top rows are the flower head (orange allowed)
THRESH = 0.045                              # OKLab distance that counts as "not background"

# Column band and row range of each original flower (360x172 scale)
FLOWERS = {"A": (4, 18, 108, 164), "B": (18, 32, 112, 164), "C": (33, 49, 100, 164)}


def small(name):
    img = Image.open(DH / f"{name}.png").convert("RGB")
    return np.asarray(img.resize((W * S, H * S), Image.Resampling.BOX), dtype=float)


def row_mask(rgb, x0=1, x1=60, y0=80):
    x1, y0 = x1 * S, y0 * S
    H, W = rgb.shape[:2]
    """True where a pixel's color isn't found in the same rows of the flower-free area."""
    lab = to_oklab(rgb)
    m = np.zeros((H, W), bool)
    for y in range(y0, H):
        ref = lab[max(0, y - 1):y + 2, 80 * S:W].reshape(-1, 3)
        d = np.sqrt(((lab[y, x0:x1][:, None, :] - ref[None]) ** 2).sum(-1)).min(1)
        m[y, x0:x1] = d > THRESH
    return m


def close_gaps(m, gap=3):
    """Fill runs of up to `gap` empty pixels between filled ones, across and down."""
    m = m.copy()
    for axis in (0, 1):
        a = m if axis == 1 else m.T
        for row in a:
            idx = np.flatnonzero(row)
            for p, q in zip(idx[:-1], idx[1:]):
                if 1 < q - p <= gap + 1:
                    row[p + 1:q] = True
    return m


def fill_holes(m, max_size=5):
    """Small enclosed empty areas (up to max_size px) become leaf shadow; bigger
    openings between leaves stay see-through."""
    holes = _enclosed(m)
    keep = np.zeros_like(holes)
    seen = np.zeros_like(holes)
    h, w = m.shape
    for y in range(h):
        for x in range(w):
            if holes[y, x] and not seen[y, x]:
                comp, stack = [], [(y, x)]
                seen[y, x] = True
                while stack:
                    cy, cx = stack.pop()
                    comp.append((cy, cx))
                    for ny, nx in ((cy + 1, cx), (cy - 1, cx), (cy, cx + 1), (cy, cx - 1)):
                        if 0 <= ny < h and 0 <= nx < w and holes[ny, nx] and not seen[ny, nx]:
                            seen[ny, nx] = True
                            stack.append((ny, nx))
                if len(comp) <= max_size:
                    for cy, cx in comp:
                        keep[cy, cx] = True
    return keep


def _enclosed(m):
    """Empty pixels not reachable from the edge of the box."""
    h, w = m.shape
    outside = np.zeros_like(m)
    stack = [(y, x) for y in range(h) for x in (0, w - 1)] + [(y, x) for x in range(w) for y in (0, h - 1)]
    while stack:
        y, x = stack.pop()
        if 0 <= y < h and 0 <= x < w and not m[y, x] and not outside[y, x]:
            outside[y, x] = True
            stack += [(y + 1, x), (y - 1, x), (y, x + 1), (y, x - 1)]
    return ~outside & ~m


def snap(rgb_flat, ramps):
    pal = load_palette(ramps)
    a, b = to_oklab(rgb_flat), to_oklab(pal)
    return pal[((a[:, None, :] - b[None]) ** 2).sum(-1).argmin(1)]


def is_fringe(rgb, y):
    """Colors that come from the background, not the plant."""
    lab = to_oklab(np.array([rgb], dtype=float))[0]
    light_gray = lab[0] > 0.78 and abs(lab[1]) < 0.03 and abs(lab[2]) < 0.05
    r, g, b = rgb
    field_orange = y >= HEAD_ROWS * S and r > 200 and g > 120 and b < 90
    return light_gray or field_orange


def peel(img, passes=2):
    """Remove background-colored pixels from the plant's edge, a layer at a time."""
    a = np.asarray(img).copy()
    h, w, _ = a.shape
    for _ in range(passes):
        drop = []
        for y in range(h):
            for x in range(w):
                if a[y, x, 3] == 0:
                    continue
                edge = any(not (0 <= y + dy < h and 0 <= x + dx < w) or a[y + dy, x + dx, 3] == 0
                           for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)))
                if edge and is_fringe(tuple(a[y, x, :3]), y):
                    drop.append((y, x))
        for y, x in drop:
            a[y, x, 3] = 0
    return Image.fromarray(a, "RGBA")


def outline(img):
    """1 px dark outline around the plant."""
    a = np.asarray(img)
    h, w, _ = a.shape
    out = Image.new("RGBA", (w + 2, h + 2), (0, 0, 0, 0))
    out.alpha_composite(img, (1, 1))
    o = np.asarray(out).copy()
    solid = o[..., 3] > 0
    for y in range(h + 2):
        for x in range(w + 2):
            if not solid[y, x] and any(0 <= y + dy < h + 2 and 0 <= x + dx < w + 2 and solid[y + dy, x + dx]
                                       for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                o[y, x] = (*OUTLINE, 255)
    return Image.fromarray(o, "RGBA")


def extract():
    mask = np.zeros((H * S, W * S), bool)
    for p in PHASES:
        mask |= row_mask(small(p))
    src = small(SOURCE)
    out = {}
    painted = np.zeros((H * S, W * S), bool)
    for name, box in FLOWERS.items():
        x0, x1, y0, y1 = (v * S for v in box)
        m = mask[y0:y1, x0:x1].copy()
        m = close_gaps(m, gap=S)
        holes = fill_holes(m, max_size=5 * S * S)
        rgb = src[y0:y1, x0:x1].copy()
        rgb[holes] = SHADOW
        keep = m | holes
        painted[y0:y1, x0:x1] |= keep
        flat = snap(rgb.reshape(-1, 3), RAMPS).reshape(rgb.shape)
        img = np.zeros((y1 - y0, x1 - x0, 4), np.uint8)
        img[..., :3] = flat
        img[..., 3] = np.where(keep, 255, 0)
        # cloud specks left inside the leaves -> leaf green
        for y in range(HEAD_ROWS * S, img.shape[0]):
            for x in range(img.shape[1]):
                if img[y, x, 3] and is_fringe(tuple(img[y, x, :3]), 0):
                    img[y, x, :3] = LEAF
        im = peel(Image.fromarray(img, "RGBA"), passes=2 * S)
        im = outline(im.crop(im.getbbox()))
        out[name] = im
    global PAINTED
    PAINTED = painted                       # where the 3 painted flowers are, background coords
    return out


# ------------------------------------------------------------------ late season
import math
import random

FIRE = {hex_to_rgb(c) for c in ("#6a1a0c", "#a8300e", "#e0561a", "#f98a26", "#fbb732", "#ffe066")}
STRAW = {hex_to_rgb(c) for c in ("#4e4010", "#75621c", "#9f812a", "#c29632", "#dfb24e", "#f3d47a")}
GREENS = {hex_to_rgb(c) for c in ("#1b3822", "#2b5230", "#44703a", "#66904a", "#94b45e",
                                    "#3c4a2e", "#5c6a3e", "#85905a", "#b2b47e")}
# petals fade: bright orange/yellow -> dull straw and brown
FADE = {"#ffe066": "#c29632", "#fbb732": "#9f812a", "#f98a26": "#a46c48",
        "#e0561a": "#7e4e32", "#a8300e": "#5c3522", "#6a1a0c": "#3a2014",
        "#f3d47a": "#c29632", "#dfb24e": "#9f812a"}
FADE = {hex_to_rgb(k): hex_to_rgb(v) for k, v in FADE.items()}
# drying leaves: green -> tan/brown
DRY = [hex_to_rgb(c) for c in ("#9f812a", "#75621c", "#85905a", "#7e4e32")]
C = {k: hex_to_rgb(v) for k, v in {
    "O": "#1e120c", "s": "#5c3522",                                   # outline, dried neck
    "G": "#4e4010", "g": "#3a2014",                                   # dried head back
    "B": "#3a2014", "b": "#1e120c", "R": "#5c3522",                   # seed face: very dark browns
    "Y": "#9f812a", "y": "#75621c"}.items()}                          # dull dry petals
# faded blooms: the brown center darkens a step too
DARKEN = {hex_to_rgb(k): hex_to_rgb(v) for k, v in {
    "#5c3522": "#3a2014", "#7e4e32": "#5c3522", "#7a3412": "#4a1e0e", "#a75c1c": "#7a3412",
    "#3a2014": "#1e120c", "#4a1e0e": "#1e120c"}.items()}


# Seed stage: the whole plant dried. Light/dark is kept, colors move to these browns.
DRIED = [hex_to_rgb(c) for c in ("#3a2014", "#4e4010", "#5c3522", "#75621c", "#7e4e32")]


def dry_whole(a):
    """Map every plant pixel (not the outline) onto the dried ramp by brightness rank."""
    solid = (a[..., 3] > 0) & ~np.all(a[..., :3] == C["O"], axis=-1)
    lum = a[..., :3].astype(float) @ np.array([0.3, 0.59, 0.11])
    vals = np.sort(lum[solid])
    for y, x in zip(*np.nonzero(solid)):
        rank = np.searchsorted(vals, lum[y, x]) / max(1, len(vals))
        a[y, x, :3] = DRIED[min(len(DRIED) - 1, int(rank * len(DRIED)))]


def head_rows(img):
    """Last row (from the top) that still has petal colors: the bottom of the bloom."""
    a = np.asarray(img)
    last = 0
    for y in range(min(18 * S, a.shape[0])):
        if any(a[y, x, 3] and tuple(a[y, x, :3]) in FIRE | STRAW for x in range(a.shape[1])):
            last = y
    return last + 1


def dry_leaves(a, rng, top=0.15, bottom=0.55):
    """Some leaf pixels turn tan/brown; more near the bottom of the plant."""
    h = a.shape[0]
    for y in range(h):
        chance = top + (bottom - top) * (y / h)
        for x in range(a.shape[1]):
            if a[y, x, 3] and tuple(a[y, x, :3]) in GREENS and rng.random() < chance:
                a[y, x, :3] = rng.choice(DRY)


def faded(img, rng):
    a = np.asarray(img).copy()
    hr = head_rows(img)
    for y in range(hr):
        for x in range(a.shape[1]):
            c = tuple(a[y, x, :3])
            if a[y, x, 3] and c in FADE:
                a[y, x, :3] = FADE[c]
            elif a[y, x, 3] and c in DARKEN:
                a[y, x, :3] = DARKEN[c]
    # a few petals dropped from the rim of the head
    for y in range(hr):
        for x in range(a.shape[1]):
            if a[y, x, 3] and tuple(a[y, x, :3]) != C["O"] and rng.random() < 0.12:
                edge = any(not (0 <= y + dy < a.shape[0] and 0 <= x + dx < a.shape[1])
                           or tuple(a[y + dy, x + dx, :3]) == C["O"]
                           for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)))
                if edge:
                    a[y, x] = (*C["O"], 255)
    dry_leaves(a, rng)
    return Image.fromarray(a, "RGBA")


def seed_head(img, rng):
    """Remove the bloom; draw a heavy head drooping east on a bent neck."""
    a = np.asarray(img).copy()
    hr = head_rows(img)
    a[:hr, :, 3] = 0
    dry_whole(a)
    w = a.shape[1]
    # where the stem leaves the leaves: middle of the top remaining row
    xs = [x for x in range(w) if a[hr, x, 3]]
    sx = (xs[0] + xs[-1]) // 2 if xs else w // 2
    # taper the leaves into the stem so there's no flat cut under the head
    TAPER = 6 * S
    for i in range(TAPER):
        reach = S + i                                  # pixels allowed each side of the stem
        for x in range(w):
            if abs(x - sx) > reach:
                a[hr + i, x, 3] = 0
    # re-outline the new edges
    solid = (a[..., 3] > 0) & ~np.all(a[..., :3] == C["O"], axis=-1)
    a[(a[..., 3] > 0) & ~solid] = 0                    # drop old outline, redraw it below
    for y in range(a.shape[0]):
        for x in range(w):
            if not solid[y, x] and any(0 <= y + dy < a.shape[0] and 0 <= x + dx < w and solid[y + dy, x + dx]
                                       for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                a[y, x] = (*C["O"], 255)

    px = {}
    # neck: up 6, then arcing over to the right
    for i in range(6 * S):
        px[(sx, hr - 1 - i)] = C["s"]
        px[(sx + 1, hr - 1 - i)] = C["s"]
    for t in range(8 * S):
        ang = math.pi * 0.7 * t / (8 * S - 1)
        px[(round(sx + S * (3 - 3 * math.cos(ang))), round(hr - S * (7 + 2 * math.sin(ang))))] = C["s"]
    # head: big tilted disk hanging off the neck, seed face turned down-right (east)
    cx, cy = sx + 6 * S, hr - 5 * S
    tilt = math.radians(40)
    RU, RV = 5.6 * S, 3.6 * S
    for yy in range(-8 * S, 8 * S + 1):
        for xx in range(-8 * S, 8 * S + 1):
            u = xx * math.cos(tilt) + yy * math.sin(tilt)
            v = -xx * math.sin(tilt) + yy * math.cos(tilt)
            r = (u / RU) ** 2 + (v / RV) ** 2
            if r <= 1:
                face = v > -0.6                              # most of the disk shows its seed face
                if face:
                    k = rng.random()
                    col = C["b"] if k < 0.5 else C["B"] if k < 0.88 else C["R"]   # dark seeds
                    if r > 0.55 and rng.random() < 0.5:
                        col = rng.choice((C["y"], C["y"], C["Y"]))   # dry petal remnants
                else:
                    col = C["G"] if rng.random() < 0.6 else C["g"]       # dried back of the head
                px[(cx + xx, cy + yy)] = col
    # grow the canvas if the head hangs past the edges, then paint + outline
    xs_ = [x for x, _ in px]
    ys_ = [y for _, y in px]
    left, top = min(0, min(xs_) - 1), min(0, min(ys_) - 1)
    right = max(w, max(xs_) + 2)
    big = np.zeros((a.shape[0] - top, right - left, 4), np.uint8)
    big[-top:, -left:-left + w] = a
    for (x, y), col in px.items():
        big[y - top, x - left] = (*col, 255)
    im = Image.fromarray(big, "RGBA")
    # outline only the new parts' empty neighbors
    o = np.asarray(im).copy()
    solid = o[..., 3] > 0
    H2, W2 = solid.shape
    for (x, y) in px:
        X, Y = x - left, y - top
        for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            ny, nx = Y + dy, X + dx
            if 0 <= ny < H2 and 0 <= nx < W2 and not solid[ny, nx]:
                o[ny, nx] = (*C["O"], 255)
    im = Image.fromarray(o, "RGBA")
    return im.crop(im.getbbox())


def build(seed=11, scale=1):
    global S
    S = scale
    rng = random.Random(seed)
    out = {}
    for name, img in extract().items():
        out[(name, "bloom")] = img
        out[(name, "faded")] = faded(img, rng)
        out[(name, "seed")] = seed_head(img, rng)
    return out


if __name__ == "__main__":
    for (name, kind), img in build().items():
        path = OUT / f"flower_{name}_{kind}.png"
        img.save(path)
        print(f"Saved {path}  {img.size}")
