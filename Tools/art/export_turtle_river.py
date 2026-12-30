"""Turtle Drift river art -> Unity.
Copies the finished river art into Assets/Games/TurtleDrift/Resources/River/ (loaded by RiverArt.cs), with
import settings like every other game: 18 pixels per unit, Point filter, no compression, center pivot.
Critters also get baked depth versions: <name>_far (60% size, heavy haze) and <name>_mid (80%, light haze).
Also swaps the softened turtle sheets into Sprites/Turtle (same slicing, so animations keep working);
the originals are backed up once in turtle_drift/turtle_original/.
Re-running keeps each file's .meta (and guid), so nothing in Unity loses its link."""
import shutil
import uuid
from pathlib import Path

import numpy as np
from PIL import Image

HERE = Path(__file__).parent
UNI = HERE / "turtle_drift" / "unified"
RAW = HERE / "turtle_drift" / "raw"
GAME = HERE.parent.parent / "Assets" / "Games" / "TurtleDrift"
DST = GAME / "Resources" / "River"
DST.mkdir(parents=True, exist_ok=True)
TEMPLATE = (HERE.parent.parent / "Assets/Games/PocketGopher/Sprites/ant_sting.png.meta").read_text()
HAZE = np.array([120, 190, 178])
SWAY, SWIM = 32, 16                              # frame counts from sway_ and swim_turtle_river.py (RiverArt.cs matches)


def meta(png):
    m = png.with_name(png.name + ".meta")
    if m.exists():
        return
    t = TEMPLATE.replace("guid: 6ba9ac41c0254a0981fbbe4c362245c7", f"guid: {uuid.uuid4().hex}")
    t = t.replace("alignment: 9", "alignment: 0").replace("spritePivot: {x: 0.80000, y: 0.53846}", "spritePivot: {x: 0.5, y: 0.5}")
    m.write_text(t)


def put(img, name):
    p = DST / f"{name}.png"
    img.save(p); meta(p)


def depth(img, scale, haze):
    i = img.resize((max(1, round(img.width * scale)), max(1, round(img.height * scale))), Image.NEAREST)
    a = np.asarray(i.convert("RGBA")).astype(float)
    a[..., :3] = a[..., :3] * (1 - haze) + HAZE * haze
    return Image.fromarray(a.astype(np.uint8), "RGBA")


# background layers
def near_no_teal():
    # the near strip's top edge has hazy teal "distant water" baked in; the raised middle sand sits behind it now,
    # so cut those teal pixels out (grass is darker and less blue, it stays)
    a = np.asarray(Image.open(RAW / "3_near_loop.png").convert("RGBA")).astype(int)
    r, g, b, al = a[..., 0], a[..., 1], a[..., 2], a[..., 3]
    m = (al > 0) & (g - r >= 20) & (b - r >= -2) & (r >= 110)
    m[22:] = False
    a[m, 3] = 0
    return Image.fromarray(a.astype(np.uint8), "RGBA")


def wrap_col(img):
    """One extra column on the right that repeats the first one. RiverArt overlaps the copies by exactly 1 px, so no
    gap column can ever show between them, and the overlapped column looks the same whichever copy is on top."""
    a = np.asarray(img.convert("RGBA"))
    return Image.fromarray(np.concatenate([a, a[:, :1]], axis=1), "RGBA")


put(wrap_col(Image.open(RAW / "1_far_try2_loop.png").convert("RGBA")), "layer_far")
put(wrap_col(near_no_teal()), "layer_near")


def mid_with_knees():
    """The middle riverbed layer, made continuous and given a row of far-off cypress knees.
    1. A low bank of sand fills in behind the sparse grass (slightly hazy, wavy top), so the far water no
       longer shows through gaps between the tufts.
    2. Clusters of small, hazy cypress knees stand with their feet buried in that bank."""
    mid = np.asarray(Image.open(RAW / "2_mid_loop.png").convert("RGBA")).astype(float)
    H, W = mid.shape[:2]
    op = mid[..., 3] > 0
    # where the solid sand starts in each column (three opaque rows in a row)
    solid = np.ones((H - 6, W), bool)
    for k in range(6): solid &= op[k:H - 6 + k]                                       # six opaque rows in a row
    top = np.array([np.argmax(solid[:, x]) if solid[:, x].any() else H - 1 for x in range(W)])
    top = np.array([int(np.median(top[max(0, x - 10):x + 11])) for x in range(W)])   # smooth out single tufts
    sand = np.median(mid[H - 12:H - 4][op[H - 12:H - 4]][:, :3], 0)                  # typical sand color
    TEX0, TEXH = H - 16, 12                                                           # sand rows to copy texture from
    # the bank: a wavy band rising 5 to 9 px above the sand, colored like the sand under it, a bit hazy
    xs = np.arange(W)
    rise = 7 + 2 * np.sin(xs * 2 * np.pi / W * 3) + np.sin(xs * 2 * np.pi / W * 7 + 1)   # loops cleanly
    bank = np.zeros_like(mid)
    for x in xs:
        t = int(top[x] - round(rise[x]))
        for y in range(max(t, 0), H):
            # the same sand texture as the strip's bottom (its pebbles and dither), shifted so it doesn't line up
            sx, sy = (x + 37) % W, TEX0 + (y - t) % TEXH
            src = mid[sy, sx, :3] if mid[sy, sx, 3] > 0 else sand
            col = src * 0.62 + HAZE * 0.38                                         # farther back: hazier
            bank[y, x] = [*(col * 1.08 if y == max(t, 0) else col), 255]           # a faint lit edge on top
    EXTRA = 26                                # rows added on top for the knees
    TALL = 1.0                                # knee size (1 = as designed)
    out = Image.new("RGBA", (W, H + EXTRA))
    knees = Image.open(UNI / "stand_knees.png").convert("RGBA")
    for x, sc, mir in ((14, 0.55, 0), (34, 0.7, 1), (52, 0.5, 0), (122, 0.62, 1), (141, 0.5, 0),
                       (206, 0.72, 0), (228, 0.55, 1), (247, 0.45, 0), (286, 0.6, 1)):
        k = depth(knees.transpose(Image.FLIP_LEFT_RIGHT) if mir else knees, sc * TALL, 0.38)
        cx = min(x + k.width // 2, W - 1)
        feet = int(top[cx] - round(rise[cx])) + 4                                    # buried 4 px into the bank
        out.alpha_composite(k, (x, EXTRA + feet - k.height))
    def plant(img, x, extra_haze, sc, mir=False, bury=4):
        k = depth(img.transpose(Image.FLIP_LEFT_RIGHT) if mir else img, sc, extra_haze)
        cx = min(x + k.width // 2, W - 1)
        out.alpha_composite(k, (x, EXTRA + int(top[cx] - round(rise[cx])) + bury - k.height))

    # far-off stumps, mixed: small copies of the obstacle stump (already water-tinted, so light extra haze)...
    stump = Image.open(UNI / "stand_stump.png").convert("RGBA")
    for x, sc, mir in ((68, 0.5, 0), (182, 0.4, 1), (300, 0.34, 0)):
        plant(stump, x, 0.5, sc, mir)
    # ...and big cypress trunks snapped off with a jagged top
    trunk = np.asarray(Image.open(UNI / "cypress_trunk.png").convert("RGBA")).astype(float)
    rng = np.random.default_rng(3)
    for x, keep, sc in ((98, 150, 0.28), (264, 110, 0.22)):
        st = trunk[-keep:].copy()                          # bottom part: roots and flare
        walk = 0
        for c in range(st.shape[1]):                       # jagged break: a random walk with a few spikes
            walk = int(np.clip(walk + rng.integers(-5, 6), 0, 24))
            cut = walk - (14 if rng.random() < 0.08 else 0)
            st[:max(cut, 0), c] = 0
            ys = np.where(st[:, c, 3] > 0)[0]
            if len(ys): st[ys[0], c, :3] = st[ys[0], c, :3] * 0.7 + np.array([200, 190, 165]) * 0.3   # pale broken wood
        plant(Image.fromarray(st.astype(np.uint8), "RGBA"), x, 0.45, sc, bury=5)
    out.alpha_composite(Image.fromarray(np.clip(bank, 0, 255).astype(np.uint8), "RGBA"), (0, EXTRA))
    out.alpha_composite(Image.fromarray(mid.astype(np.uint8), "RGBA"), (0, EXTRA))   # grass and sand on top
    # extend the sand down so a raised layer never shows a gap above the near sand:
    # drop the dark bottom edge and fill with the brightest (plain sand) rows, tiled
    PAD, CUT = 12, 6
    arr = np.asarray(out).copy()
    H0 = arr.shape[0]
    tail = arr[H0 - 20:H0 - CUT]
    lum = tail[..., :3].mean(axis=(1, 2))
    idx = np.argsort(lum)[-4:]                       # the 4 brightest sand rows
    sand = tail[np.sort(idx)]
    fill = np.concatenate([np.roll(sand, 37 * i, axis=1) for i in range((PAD + CUT) // 4 + 1)])[:PAD + CUT]
    return Image.fromarray(np.concatenate([arr[:H0 - CUT], fill]), "RGBA")


def shade_mid(img, overall=0.88, shadow=0.7, top_row=53):
    """Set the middle riverbed back from the front one: a little darker overall, and a dithered shadow that deepens
    toward its bottom (the part right behind the front sand's top edge)."""
    a = np.asarray(img.convert("RGBA")).astype(float)
    h, w = a.shape[:2]
    B = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]) / 16.0
    yy, xx = np.mgrid[0:h, 0:w]
    f = np.clip((yy - top_row) / (h - top_row), 0, 1) * 0.85            # how much of the shadow, by row
    dark = (B[yy % 4, xx % 4] < f)                                       # dithered: more dark pixels lower down
    k = overall * np.where(dark, shadow, 1.0)
    a[..., :3] *= k[..., None]
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA")


put(wrap_col(shade_mid(mid_with_knees())), "layer_mid")

# obstacles: animated (SWAY sway frames or SWIM swim frames) and still
for n in ("eelgrass_tall", "eelgrass_short", "hang_hyacinth", "hang_moss"):
    for f in range(SWAY):
        put(Image.open(UNI / f"{n}_sway_{f}.png"), f"{n}_{f}")
for f in range(SWIM):
    put(Image.open(UNI / f"alligator_swim_{f}.png"), f"alligator_{f}")
for n in ("hang_snag", "hang_rootwad", "hang_limb", "stand_knees", "stand_stump", "stand_logs"):   # wood: still
    put(Image.open(UNI / f"{n}.png"), n)

# critters at two depths (swimmers have SWIM frames; the crayfish is still)
for n in ("shoal_bass", "sunfish", "gar"):
    for f in range(SWIM):
        i = Image.open(UNI / f"{n}_swim_{f}.png")
        put(depth(i, 0.6, 0.6), f"{n}_far_{f}")
        put(depth(i, 0.8, 0.45), f"{n}_mid_{f}")
c = Image.open(UNI / "crayfish.png")
put(depth(c, 0.8, 0.45), "crayfish_mid")
# foreground riverbed critters (on the near sand, full size, barely hazed so they're easy to see)
# Sized against the turtle (about 52 px nose to tail): a crayfish or a mussel is about half a map turtle's length.
def shrink(img, scale):
    """Premultiplied box shrink with a hard alpha edge: small sprites keep their shape instead of breaking up."""
    a = np.asarray(img.convert("RGBA")).astype(np.float32) / 255
    w, h = max(1, round(img.width * scale)), max(1, round(img.height * scale))
    rs = lambda c: np.asarray(Image.fromarray(c, "F").resize((w, h), Image.BOX))
    A = rs(a[..., 3])
    rgb = np.dstack([rs(a[..., c] * a[..., 3]) for c in range(3)]) / np.maximum(A, 1e-6)[..., None]
    out = np.dstack([rgb, (A > 0.45).astype(np.float32)])
    return Image.fromarray((np.clip(out, 0, 1) * 255).astype(np.uint8), "RGBA")


# a single minnow (7x4) cut from the school picture: RiverArt builds schools of any size from it
mn = Image.open(UNI / "minnows.png").convert("RGBA").crop((38, 1, 45, 5))
put(depth(mn, 1.0, 0.08), "minnow_near")
put(depth(mn, 1.0, 0.3), "minnow_mid")

def crayfish_scuttle(frames=4):
    """Scuttle frames: the legs (rows 14+, between tail and claws) swing in alternating groups, bending more toward
    the tips. Frames: rest, group A forward, rest, group B forward."""
    base = np.asarray(Image.open(UNI / "crayfish.png").convert("RGBA"))
    groups = [(8, 18, 1), (18, 25, -1), (25, 32, 1), (32, 38, -1)]
    out = []
    for f in range(frames):
        swing = (0, 1, 0, -1)[f % 4]
        a = base.copy()
        for y in range(14, base.shape[0]):
            for x0, x1, sgn in groups:
                d = int(round(2 * (y - 13) / 5 * swing * sgn))
                if d == 0: continue
                seg = base[y, x0:x1].copy()
                a[y, x0:x1] = 0
                for x in range(x0, x1):
                    if seg[x - x0, 3] and 0 <= x + d < a.shape[1]: a[y, x + d] = seg[x - x0]
        out.append(Image.fromarray(a, "RGBA"))
    return out


for f, im in enumerate(crayfish_scuttle()):
    put(depth(shrink(im, 0.45), 1.0, 0.08), f"crayfish_near_{f}")
for old in ("crayfish_near.png", "crayfish_near.png.meta"):
    for d in (DST, GAME / "Resources" / "RiverBlack"):
        if (d / old).exists(): (d / old).unlink()

for n, sc in (("mussels", 0.5), ("mussel_lure", 0.55)):
    put(depth(shrink(Image.open(UNI / f"{n}.png"), sc), 1.0, 0.08), f"{n}_near")
# rare scenery: steamboat wreck, dugout, mussels, minnows (middle depth), big cypress (far)
for n in ("wreck", "dugout", "mussel_lure", "mussels", "minnows"):
    put(depth(Image.open(UNI / f"{n}.png"), 1.0, 0.2), f"{n}_mid")
# (the big cypress rare sight was dropped: its source picture crops the roots at both sides)

# the water surface seen from the side: a wavy light line (with a darker shade under it) in front of everything at
# the waterline. 8 frames: the waves roll along it. 360 px = 15 waves of 24 px, so it loops without a seam.
W, LF = 360, 8
brk = np.random.default_rng(7).random(W) < 0.06                          # a few breaks so it isn't a ruled line
for f in range(LF):
    ph = f / LF * 2 * np.pi
    line = np.zeros((5, W, 4), np.uint8)
    for x in range(W):
        amp = 0.8 + 0.5 * np.sin(x * 2 * np.pi / 120 - ph * 0.5)          # wave height swells and settles along the line
        y = 2 + int(round(amp * np.sin(x * 2 * np.pi / 24 - ph)))
        line[y, x] = [228, 246, 240, 0 if brk[(x + f * 3) % W] else 255]
        if y + 1 < 5: line[y + 1, x] = [120, 196, 186, 255]
    put(wrap_col(Image.fromarray(line, "RGBA")), f"surface_line_{f}")
for old in ("surface_line.png", "surface_line.png.meta"):
    if (DST / old).exists(): (DST / old).unlink()

# light through gaps in the canopy: pale slanted beams from the surface down, brightest at the top, dithered edges.
# Slant matches the rays painted in the far layer (light from the upper right).
BAYER = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]) / 16.0
def beam(widths, name, H=150, slant=0.5):
    Wd = int(max(c + w for c, w in widths) + H * slant) + 4
    al = np.zeros((H, Wd))
    for y in range(H):
        fall = (1 - y / H) ** 1.3                                          # fades out toward the riverbed
        for c, w in widths:                                                # one or more shafts side by side
            cx = c + (H - y) * slant                                       # top is to the right
            wy = w * (1 + 0.6 * y / H)                                     # spreads a little as it goes down
            xs = np.arange(Wd)
            d = np.abs(xs - cx) / (wy / 2)
            al[y] = np.maximum(al[y], np.clip(1.2 - d, 0, 1) * fall)
    yy, xx = np.mgrid[0:H, 0:Wd]
    q = np.floor(al * 4 + BAYER[yy % 4, xx % 4]) / 4                      # 4 alpha steps, Bayer dithered between them
    img = np.zeros((H, Wd, 4), np.uint8)
    img[..., :3] = [240, 252, 226]
    img[..., 3] = (np.clip(q, 0, 1) * 85).astype(np.uint8)
    put(Image.fromarray(img, "RGBA"), name)
beam([(4, 14)], "light_beam_0")
beam([(4, 26)], "light_beam_1")
beam([(4, 10), (22, 16)], "light_beam_2")

# softened turtle, swapped in place (backup the originals once)
BK = HERE / "turtle_drift" / "turtle_original"; BK.mkdir(exist_ok=True)
for p in (UNI / "turtle").glob("*.png"):
    target = GAME / "Sprites" / "Turtle" / p.name
    if not (BK / p.name).exists():
        shutil.copy2(target, BK / p.name)
    shutil.copy2(p, target)

# ---------------------------------------------------------------------------------------------------------------
# Blackwater: the same river stained by tannins (Resources/RiverBlack, picked by RiverArt's Blackwater box).
# Underwater pixels are recolored by brightness: amber near the surface, dark tea-brown at the bed. Above the water
# is just a little warmer. d = how deep a row sits on the game screen (0 at the waterline, 1 at the riverbed).
BLK = GAME / "Resources" / "RiverBlack"
BLK.mkdir(exist_ok=True)
SCR_WL = 31                                       # waterline row on the game screen (49 - far raise 18)
WARM = np.array([1.0, 0.92, 0.78])


def grade(a, rows, wl=0, amount=1.0):
    """a: RGBA 0-255. rows: screen row of each image row. Rows below wl are graded, rows above only warmed."""
    f = a[..., :3] / 255.0
    d = np.clip((np.asarray(rows, float) - SCR_WL) / (180 - SCR_WL), 0, 1)[:, None, None] ** 0.7
    lum = (f @ [0.3, 0.55, 0.15])[..., None]
    tint = np.array([0.80, 0.52, 0.20]) * (1 - d) + np.array([0.22, 0.11, 0.05]) * d
    keep = 0.25 + 0.35 * d
    full = np.clip(lum * 1.35, 0, 1) * tint * 1.6 * (1 - keep) + f * keep * np.array([0.85, 0.7, 0.5])
    warm = np.clip(f * WARM, 0, 1)
    under = (np.arange(a.shape[0]) >= wl)[:, None, None]
    out = np.where(under, full * amount + warm * (1 - amount), warm)
    a = a.copy(); a[..., :3] = np.clip(out * 255, 0, 255)
    return a


FLOAT_WL = {"hang_snag": 5, "hang_rootwad": 15, "hang_hyacinth": 21, "alligator": 10}   # RiverArt anchors
BANK_WL = {"hang_limb": SCR_WL + 8, "hang_moss": SCR_WL + 4}                            # baked in unify (LIMB_Y, MOSS_Y)
BED = ("crayfish", "wreck", "dugout", "mussel")

for p in sorted(DST.glob("*.png")):
    name = p.stem
    base = name.rsplit("_", 1)[0] if name.rsplit("_", 1)[-1].isdigit() else name
    a = np.asarray(Image.open(p).convert("RGBA")).astype(float)
    h = a.shape[0]; r = np.arange(h)
    if base == "layer_far":
        g = grade(a, r - 18, wl=49)
        band = slice(41, 49)                                         # the flat surface seen at a low angle
        f = a[band, :, :3] / 255.0
        teal = ((f[..., 1] - f[..., 0]) > 0.08)[..., None]
        lum = (f @ [0.3, 0.55, 0.15])[..., None]
        gold = np.clip(lum * np.array([1.12, 0.98, 0.72]), 0, 1) * 0.9 + g[band, :, :3] / 255.0 * 0.1
        g[band, :, :3] = np.where(teal, gold * 255, g[band, :, :3])
    elif base == "layer_mid":
        g = grade(a, r + 180 - 7 - h)
    elif base == "layer_near":
        g = grade(a, r + 180 - h)
    elif base in FLOAT_WL:
        g = grade(a, r + SCR_WL - FLOAT_WL[base], wl=FLOAT_WL[base], amount=0.75)
    elif base in BANK_WL:
        g = grade(a, r + SCR_WL - BANK_WL[base], wl=BANK_WL[base], amount=0.75)
    elif base.startswith(("stand_", "eelgrass_")):
        g = grade(a, r + 180 - h, amount=0.75)                       # riverbed obstacles: lighter, they must stay clear
    elif base == "light_beam":
        g = a.copy(); g[..., :3] = [250, 214, 140]                   # golden light
    elif base == "surface_line":
        g = np.zeros_like(a)
        lt = (a[..., 0] > 200) & (a[..., 3] > 0); dk = (a[..., 0] <= 200) & (a[..., 3] > 0)
        g[lt] = [222, 202, 156, 215]                                 # soft cream line, a little see-through
        g[dk] = [200, 156, 96, 170]                                  # gentle amber shade under it
        up = np.roll(lt, -1, axis=0); up[-1] = False                 # a faint cream row above: softer, creamier edge
        g[up & (a[..., 3] == 0)] = [230, 214, 172, 90]
    elif base.endswith("_near"):
        g = grade(a, np.full(h, 165), amount=0.7)                    # foreground critters: lighter, they must show
    elif base.startswith(BED):
        g = grade(a, np.full(h, 160))
    elif base.startswith("cypress"):
        g = grade(a, np.full(h, 110))
    else:                                                            # fish and minnows: mid-water
        g = grade(a, np.full(h, 95))
    q = BLK / p.name
    Image.fromarray(g.astype(np.uint8), "RGBA").save(q); meta(q)

# blackwater turtle: reimagined as a warm brown Barbour's map turtle (the Flint River's own map turtle) to suit the
# tea water: greens -> warm brown, blue and purple-grey skin -> dark brown, yellow map lines a little paler and
# brighter. Same slicing as the real sheets (meta copied with a new guid), so RiverArt swaps each frame by name.
import colorsys


def brown_turtle(img):
    a = np.asarray(img.convert("RGBA")).astype(float) / 255
    out = a.copy()
    for y, x in zip(*np.nonzero(a[..., 3])):
        h, sat, v = colorsys.rgb_to_hsv(*a[y, x, :3]); hd = h * 360
        if 60 <= hd < 170: h, sat, v = 32 / 360, sat * 0.85, v * 0.95          # shell and skin greens
        elif 170 <= hd < 300: h, sat, v = 25 / 360, min(1, sat * 0.8 + 0.15), v * 0.95   # blues, purple-greys
        elif 30 <= hd < 60: sat, v = sat * 0.85, min(1, v * 1.1)               # yellow map lines
        out[y, x, :3] = colorsys.hsv_to_rgb(h, sat, v)
    return (np.clip(out, 0, 1) * 255).astype(np.uint8)


# Turtle redrawn at his real on-screen size. RiverArt shows him at 0.675 scale, and scaling 72x38 frames by that in
# the game drops and doubles pixel columns. So each frame is redrawn here at 48x26 (box shrink, every pixel snapped
# back to the frame's own colors so it stays crisp), and the sheets get 12.15 pixels per unit (18 x 0.675): with the
# turtle's 0.675 scale each art pixel is exactly one screen pixel, and his size, hit box and bubbles don't change.
# Same frame names as the real sheets, so RiverArt swaps them in by name while the Animator plays as usual.
# River/ gets the green turtle, RiverBlack/ the brown one.
TW, TH, TPPU = 48, 26, 12.15


def redraw_frame(fr):
    src = np.asarray(fr.convert("RGBA"))
    a = src.astype(np.float32) / 255
    if not (src[..., 3] > 0).any():
        return Image.new("RGBA", (TW, TH))
    pal = np.unique(src[src[..., 3] > 0][:, :3], axis=0).astype(np.float32) / 255
    rs = lambda c: np.asarray(Image.fromarray(c, "F").resize((TW, TH), Image.BOX))
    A = rs(a[..., 3])
    rgb = np.dstack([rs(a[..., c] * a[..., 3]) for c in range(3)]) / np.maximum(A, 1e-6)[..., None]
    d = ((rgb[..., None, :] - pal[None, None]) ** 2).sum(-1)
    out = np.dstack([pal[d.argmin(-1)], (A > 0.42).astype(np.float32)])
    return Image.fromarray((out * 255).astype(np.uint8), "RGBA")


def small_meta(src_meta, target):
    """The original sheet's meta with the frame rects shrunk to 48x26 and 12.15 pixels per unit (keeps target's guid)."""
    t = src_meta.read_text()
    t = re.sub(r"(rect:\n\s+serializedVersion: 2\n\s+x: )(\d+)(\n\s+y: )0(\n\s+width: )72(\n\s+height: )38",
               lambda m: f"{m.group(1)}{int(m.group(2)) * TW // 72}{m.group(3)}0{m.group(4)}{TW}{m.group(5)}{TH}", t)
    t = re.sub(r"spritePixelsToUnits: \d+(\.\d+)?", f"spritePixelsToUnits: {TPPU}", t)
    old = t.split("guid: ", 1)[1].split("\n", 1)[0]
    mp = target.with_name(target.name + ".meta")
    keep = mp.read_text().split("guid: ", 1)[1].split("\n", 1)[0] if mp.exists() else uuid.uuid4().hex
    mp.write_text(t.replace(f"guid: {old}", f"guid: {keep}", 1))


import re
for p in sorted((GAME / "Sprites" / "Turtle").glob("turtle_*.png")):
    sheet = Image.open(p).convert("RGBA")
    n = sheet.width // 72
    for folder, img in ((DST, sheet), (BLK, Image.fromarray(brown_turtle(sheet), "RGBA"))):
        out = Image.new("RGBA", (TW * n, TH))
        for i in range(n):
            out.paste(redraw_frame(img.crop((i * 72, 0, i * 72 + 72, 38))), (i * TW, 0))
        q = folder / p.name
        out.save(q)
        small_meta(p.with_name(p.name + ".meta"), q)

# blackwater turtle bubbles: blue-grey outline, see-through blue fill, white shine -> cream, amber, warm white
bub = GAME / "Sprites" / "Turtle" / "bubbles_sheet.png"
a = np.asarray(Image.open(bub).convert("RGBA")).copy()
for old, new in (((142, 151, 189), (210, 190, 146)), ((62, 121, 221), (214, 158, 78)), ((233, 244, 255), (250, 240, 212))):
    m = np.all(a[..., :3] == old, axis=-1); a[m, :3] = new
q = BLK / bub.name
Image.fromarray(a, "RGBA").save(q)
m = q.with_name(q.name + ".meta")
if not m.exists():
    src = bub.with_name(bub.name + ".meta").read_text()
    old = src.split("guid: ", 1)[1].split("\n", 1)[0]
    m.write_text(src.replace(f"guid: {old}", f"guid: {uuid.uuid4().hex}", 1))

print("exported", len(list(DST.glob("*.png"))), "sprites, plus blackwater copies:", len(list(BLK.glob("*.png"))))
