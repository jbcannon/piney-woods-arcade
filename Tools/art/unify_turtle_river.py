"""Turtle Drift river art, unify pass: one look for pieces that came from three image tools.
Reads out/td_*.png (cut-outs from convert_turtle_river.py), writes turtle_drift/unified/*.png
and preview/turtle_unified_mock.png (two game screens, 3x) and preview/turtle_unified_sheet.png.

1. Wood: every wooden piece is recolored from its brightness onto ONE wood ramp (gray-brown, silver tops);
   moss stays green but on one moss ramp. Fixes tan vs. gray vs. teal-edged wood.
2. Edges: every outer edge pixel becomes ~60% as bright as the color inside it (style guide soft outlines).
3. Critters (scenery) get a light water tint so they sit back; obstacles stay crisp.
4. Small fixes: join the snag's log to its limbs, a sand base under the stump, trim the sunfish's ear flap,
   the big cypress gets a taller trunk so its top runs off the screen. Minnows are drawn here.
"""
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage

HERE = Path(__file__).parent
OUT = HERE / "out"
RAW = HERE / "turtle_drift" / "raw"
UNI = HERE / "turtle_drift" / "unified"
UNI.mkdir(exist_ok=True)

FAR_RAISE = 18                                   # the game shows the far layer this much higher (RiverArt.farRaisePx)
WL0 = 49 - FAR_RAISE                             # waterline row on the game screen
UNDER = 0.4                                      # water tint on everything below the surface (was 0.28)
BOTTOM = 0.1                                     # lighter tint on the riverbed obstacles so they stay easy to see
WATER = np.array([92, 178, 164])                 # mid-water color of the far layer
WOOD = np.array([[40, 34, 30], [62, 54, 46], [86, 77, 67], [110, 101, 90], [134, 126, 114], [158, 151, 138]], float)
SANDR = np.array([[150, 136, 100], [180, 166, 126], [206, 192, 150], [226, 214, 176]], float)
MOSS = np.array([[44, 62, 30], [70, 92, 40], [102, 124, 52], [136, 152, 72]], float)
SAND = (206, 192, 150)


def load(name):
    return np.asarray(Image.open(OUT / f"{name}.png").convert("RGBA")).astype(float)


def save(a, name):
    Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA").save(UNI / f"{name}.png")


def ramp(lum, colors):
    """brightness 0..1 -> color from a ramp, in flat steps (no blending, stays pixel art)."""
    i = np.clip((lum * len(colors)).astype(int), 0, len(colors) - 1)
    return colors[i]


def rewood(a, sand_ok=True):
    rgb, op = a[..., :3], a[..., 3] > 0
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    lum = rgb @ [0.3, 0.55, 0.15]
    moss = op & (g > r + 8) & (g > b + 12)                       # yellow-green algae and moss
    H = a.shape[0]
    low = np.zeros(op.shape, bool); low[int(H * 0.7):] = True
    sand = sand_ok & op & low & (lum > 120) & (r >= g) & (g >= b - 5) & (r - b > 25) & ~moss   # sand base of a piece
    wood = op & ~moss & ~sand
    lo, hi = np.percentile(lum[wood], [3, 97])
    t = np.clip((lum - lo) / max(hi - lo, 1), 0, 1)
    ts = np.clip((lum - 120) / 110, 0, 1)
    out = a.copy()
    out[..., :3] = np.where(moss[..., None], ramp(t, MOSS), np.where(sand[..., None], ramp(ts, SANDR), ramp(t, WOOD)))
    out[~op] = 0
    return out


def soft_edges(a, k=0.62):
    op = a[..., 3] > 0
    inner = ndimage.binary_erosion(op)
    edge = op & ~inner
    out = a.copy()
    rgb = a[..., :3]
    # color just inside each edge pixel: average of inner neighbors (or itself)
    s = np.zeros_like(rgb); n = np.zeros(op.shape)
    for dy in (-1, 0, 1):
        for dx in (-1, 0, 1):
            m = np.roll(np.roll(inner, dy, 0), dx, 1)
            s += np.roll(np.roll(rgb, dy, 0), dx, 1) * m[..., None]; n += m
    base = np.where((n > 0)[..., None], s / np.maximum(n, 1)[..., None], rgb)
    out[..., :3] = np.where(edge[..., None], base * k, rgb)
    return out


def tint(a, amount=0.22):
    out = a.copy()
    out[..., :3] = a[..., :3] * (1 - amount) + WATER * amount
    return out


def trim(a):
    ys, xs = np.where(a[..., 3] > 0)
    return a[ys.min():ys.max() + 1, xs.min():xs.max() + 1]


# ---------- small fixes ----------

def join_snag(a):
    """The snag's floating log sits a few pixels above its limbs: drop it down onto them."""
    rows = (a[..., 3] > 0).any(1)
    top_end = np.argmin(rows[np.argmax(rows):]) + np.argmax(rows)      # first empty row under the log
    below = np.argmax(rows[top_end:]) + top_end                        # first row of limbs
    gap = below - top_end
    if gap <= 0:
        return a
    out = np.zeros_like(a)
    out[gap:top_end + gap] = a[:top_end]
    out[below:] = a[below:]
    return trim(out)


def sand_base(a, h=5):
    """A low sand mound under a piece standing on the riverbed."""
    H, W = a.shape[:2]
    out = np.zeros((H + 2, W + 6, 4)); out[:H, 3:3 + W] = a
    cx = (W + 6) / 2
    for y in range(h):
        half = (W + 6) / 2 * np.sqrt(1 - (y / h) ** 2)
        for x in range(W + 6):
            if abs(x + .5 - cx) <= half and out[H + 1 - y, x, 3] == 0:
                shade = 0.9 if (x * 7 + y * 3) % 5 == 0 else 1.0
                out[H + 1 - y, x] = [*(np.array(SAND) * shade), 255]
    return out


def trim_flap(a):
    """Shorten the sunfish's black ear flap: dark pixels in the back half of it become body color."""
    rgb, op = a[..., :3], a[..., 3] > 0
    dark = op & (rgb.mean(2) < 55) & ndimage.binary_erosion(op, iterations=2)
    if not dark.any():
        return a
    ys, xs = np.where(dark)
    cut = xs.min() + (xs.max() - xs.min()) * 0.45                      # keep the front 55%
    out = a.copy()
    body = np.median(rgb[op & ~dark & (rgb.mean(2) > 80)], 0)
    for y, x in zip(ys, xs):
        if x < cut:
            out[y, x, :3] = body
    return out


def cut_island(a):
    """The knees came on a round sand island: cut the piece off flat where the sand starts, so it stands
    on the riverbed like the other pieces. The bottom row gets the soft-edge darkening again."""
    rgb, op = a[..., :3], a[..., 3] > 0
    sand = op & (np.abs(rgb[..., None, :] - SANDR[None, None]).sum(-1).min(-1) < 6)
    rows = sand.sum(1) > op.sum(1) * 0.3
    cut = int(np.argmax(rows)) if rows.any() else a.shape[0]
    out = trim(a[:cut].copy())
    o = out[..., :3]; teal = (out[..., 3] > 0) & (o[..., 2] > o[..., 0] + 20) & (o[..., 1] > o[..., 0] + 20)
    out[teal, :3] = MOSS[0]                                   # leftover water specks in the moss
    last = out[-1]; last[last[:, 3] > 0, :3] *= 0.62
    return out


def tall_trunk(a, extra=40):
    """Stretch the top of the trunk upward (repeat its top rows) so it runs off the top of the screen."""
    top = a[:extra // 2]
    return np.concatenate([top, top, a], 0)


def float_log(a):
    """Set the top log half into the water: the waterline crosses its middle, the part under it gets the
    water tint, and a few bright ripple pixels sit where it breaks the surface. Returns (sprite, waterline row)."""
    op = a[..., 3] > 0
    widths = op.sum(1)
    first = np.argmax(widths > widths.max() * 0.3)    # drop leftover specks above the log
    a = a.copy(); a[:first] = 0; op = a[..., 3] > 0; widths = op.sum(1)
    top = first
    logrows = [y for y in range(top, top + 14) if widths[y] > widths[top:top + 14].max() * 0.5]
    wl = (logrows[0] + logrows[-1]) // 2 + 1          # waterline row: middle of the log
    return set_waterline(a, wl), wl


def set_waterline(a, wl):
    """Water tint on everything below row wl, and a few bright ripple pixels where the piece breaks the surface."""
    op = a[..., 3] > 0
    out = a.copy()
    out[wl:, :, :3] = np.where(op[wl:, :, None], a[wl:, :, :3] * (1 - UNDER) + WATER * UNDER, a[wl:, :, :3])
    pad = np.zeros((a.shape[0], 8, 4))
    out = np.concatenate([pad, out, pad], 1)
    xs = np.where(out[wl, :, 3] > 0)[0]
    for x in (xs.min() - 1, xs.min() - 3, xs.min() - 6, xs.max() + 1, xs.max() + 3, xs.max() + 6):
        if 0 <= x < out.shape[1]:
            out[wl, x] = [236, 246, 240, 255]          # ripples
    return out


ROOTS = np.array([[40, 28, 40], [58, 40, 56], [78, 54, 72], [100, 70, 92]], float)
SPMOSS = np.array([[92, 100, 88], [122, 130, 114], [152, 160, 140], [182, 188, 168]], float)


def hyacinth(a):
    """Water hyacinth: roots pulled down to dark purple-black, the waterline at the leaf bulbs."""
    rgb, op = a[..., :3], a[..., 3] > 0
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    lum = rgb @ [0.3, 0.55, 0.15]
    purple = op & (r > g + 10) & (b > g + 10)
    rootfrac = purple.sum(1) / np.maximum(op.sum(1), 1)
    green = (op & (g > r + 10)).sum(1)
    leaf = int(np.argmax(green))                            # the leafiest row (flowers above are purple too)
    start = leaf + int(np.argmax((rootfrac[leaf:] > 0.6) & (op.sum(1)[leaf:] > 4)))   # first row of roots below it
    roots = purple.copy(); roots[:start] = False
    out = a.copy()
    t = np.clip((lum - 30) / 90, 0, 1)
    out[..., :3] = np.where(roots[..., None], ramp(t, ROOTS), rgb)
    return set_waterline(out, start), start


def limb(a):
    """Cypress limb from the bank: wood on the wood ramp, Spanish moss gray-green (it came out pinkish)."""
    rgb, op = a[..., :3], a[..., 3] > 0
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    lum = rgb @ [0.3, 0.55, 0.15]
    spm = op & (b >= g - 2) & (lum > 85)                    # pink-gray strands (wood is brown: blue below green)
    w = a.copy(); w[spm, 3] = 0                              # scale the wood without the bright moss
    out = rewood(w, sand_ok=False); out[spm, 3] = 255
    t = np.clip((lum - 85) / 120, 0, 1)
    out[..., :3] = np.where(spm[..., None], ramp(t, SPMOSS), out[..., :3])
    out = np.where(spm[..., None], out, soft_edges(out))     # thin strands are all edge: keep them bright
    return out


def tape_grass(name, mirror=False):
    """Copilot's tape grass: drop the tan root clump so the ribbons stand in the sand (like the knees).
    The ribbons are only ~3 px wide, so no soft-edge pass (it would darken them all)."""
    a = load(name)
    rgb, op = a[..., :3], a[..., 3] > 0
    H = a.shape[0]
    low = np.zeros(op.shape, bool); low[int(H * 0.85):] = True
    root = op & low & (rgb[..., 0] > rgb[..., 1] - 5) & (rgb[..., 0] - rgb[..., 2] > 25)
    a[root] = 0
    a = trim(a)
    return a[:, ::-1] if mirror else a


def minnows():
    """A loose school of 7 shiners, 7 px long, drawn by hand."""
    fish = ["..oo...",
            "oswwwh.",
            "ksssssd",
            "oddddo."]
    col = {"o": (96, 110, 80), "s": (196, 204, 196), "w": (226, 232, 226), "h": (120, 130, 110),
           "k": (150, 160, 150), "d": (124, 134, 126)}
    one = np.zeros((4, 7, 4))
    for y, row in enumerate(fish):
        for x, c in enumerate(row):
            if c != ".":
                one[y, x] = [*col[c], 255]
    spots = [(0, 6), (10, 2), (12, 11), (22, 5), (25, 14), (34, 8), (38, 1)]
    out = np.zeros((20, 46, 4))
    for x, y in spots:
        out[y:y + 4, x:x + 7] = np.where(one[..., 3:] > 0, one, out[y:y + 4, x:x + 7])
    return out


# ---------- run ----------
WOODEN = ["td_hang_snag", "td_hang_rootwad", "td_stand_knees", "td_stand_stump", "td_stand_logs", "td_cypress_trunk"]
CRITTERS = ["td_shoal_bass", "td_gar", "td_sunfish", "td_crayfish", "td_mussel_lure", "td_mussels"]
PROPS = ["td_wreck", "td_dugout"]

done = {}
WLROW = {}
for n in WOODEN:
    a = load(n)
    if n == "td_hang_snag": a = join_snag(a)
    if n == "td_cypress_trunk": a = tall_trunk(a)
    a = soft_edges(rewood(a))
    if n == "td_stand_knees": a = cut_island(a)
    if n in ("td_hang_snag", "td_hang_rootwad"):
        a, WLROW[n] = float_log(a)
    if n.startswith("td_stand_"): a = tint(a, BOTTOM)          # standing pieces are all underwater
    done[n] = a
done["td_hang_hyacinth"], WLROW["td_hang_hyacinth"] = hyacinth(soft_edges(load("td_hang_hyacinth")))
LIMB_Y = -8                                      # the limb's top runs off the top of the screen
done["td_hang_limb"] = set_waterline(limb(load("td_hang_limb")), WL0 - LIMB_Y)
MOSS_Y = -4                                      # Spanish moss: the oak branch runs along the top edge
def spanish_moss(a, branch=8):
    """Strands onto the gray-green moss ramp (the cut-out leans pink), the oak branch on the wood ramp."""
    out = a.copy(); op = a[..., 3] > 0
    lum = a[..., :3] @ [0.3, 0.55, 0.15]
    out[branch:, :, :3] = np.where(op[branch:, :, None], ramp(np.clip((lum[branch:] - 60) / 130, 0, 1), SPMOSS), 0)
    out[:branch] = rewood(a[:branch].copy(), sand_ok=False)
    return out


done["td_hang_moss"] = set_waterline(spanish_moss(load("td_hang_moss")), WL0 - MOSS_Y)   # thin strands: no soft edges
GATOR_WL = 9                                     # alligator obstacle: eyes and back ride above the waterline
done["td_alligator"] = set_waterline(soft_edges(load("td_alligator")), GATOR_WL)
done["td_eelgrass_tall"] = tint(tape_grass("td_tape_tall"), BOTTOM)
done["td_eelgrass_short"] = tint(tape_grass("td_tape_short", mirror=True), BOTTOM)
for n in CRITTERS:
    a = load(n)
    if n == "td_sunfish": a = trim_flap(a)
    done[n] = tint(soft_edges(a))
for n in PROPS:
    done[n] = tint(soft_edges(load(n)), 0.15)
done["td_minnows"] = tint(minnows(), 0.15)
for n, a in done.items():
    save(a, n.replace("td_", ""))

# ---------- previews ----------
img = lambda n: Image.open(UNI / f"{n}.png")
far = Image.open(RAW / "1_far_try2_loop.png").convert("RGBA")
mid = Image.open(RAW / "2_mid_loop.png").convert("RGBA")
near = Image.open(RAW / "3_near_loop.png").convert("RGBA")
turtle = Image.open(HERE.parent.parent / "Assets/Games/TurtleDrift/Sprites/Turtle/turtle_idle_sheet.png").convert("RGBA").crop((0, 0, 72, 38))


def screen(offset, back, midp, front):
    s = Image.new("RGBA", (320, 180))
    for x in range(-int(offset * .3) % far.width - far.width, 320, far.width): s.alpha_composite(far, (x, -FAR_RAISE))
    for x, y, n in back: s.alpha_composite(img(n), (x, y))
    for x in range(-int(offset * .6) % mid.width - mid.width, 320, mid.width): s.alpha_composite(mid, (x, 180 - mid.height))
    for x, y, n in midp: s.alpha_composite(img(n), (x, y))
    for x in range(-offset % near.width - near.width, 320, near.width): s.alpha_composite(near, (x, 180 - near.height))
    for x, y, n in front:
        i = img(n) if isinstance(n, str) else n
        s.alpha_composite(i, (x, 180 - i.height + int(y[1:]) if isinstance(y, str) else y))
    return s


WL = WL0                                         # waterline on the game screen
a = screen(0, [(236, -30, "cypress_trunk"), (40, 116, "minnows")],
           [(118, 64, "shoal_bass"), (150, 128, "gar"), (12, 150, "mussel_lure")],
           [(168, LIMB_Y, "hang_limb"), (98, MOSS_Y, "hang_moss"), (76, "b0", "stand_stump"), (14, 56, turtle), (196, "b-1", "crayfish"), (28, WL - WLROW["td_hang_rootwad"], "hang_rootwad"),
            (226, "b0", "eelgrass_tall")])
b = screen(160, [],
           [(96, 180 - 52, "wreck"), (236, 76, "sunfish"), (262, 118, "minnows")],
           [(10, WL - WLROW["td_hang_snag"], "hang_snag"), (200, "b0", "stand_knees"), (110, 84, turtle), (276, "b0", "stand_logs"),
            (160, "b0", "eelgrass_short"), (236, WL - WLROW["td_hang_hyacinth"], "hang_hyacinth"), (96, WL - GATOR_WL, "alligator")])
mock = Image.new("RGBA", (644, 180), (20, 20, 24, 255))
mock.alpha_composite(a, (0, 0)); mock.alpha_composite(b, (324, 0))
mock.resize((644 * 3, 540), Image.NEAREST).save(HERE / "preview" / "turtle_unified_mock.png")

names = list(done)
W = sum(img(n.replace("td_", "")).width + 8 for n in names) + 8
H = max(img(n.replace("td_", "")).height for n in names) + 16
sh = Image.new("RGBA", (W, H), (92, 178, 164, 255)); x = 8
for n in names:
    i = img(n.replace("td_", "")); sh.alpha_composite(i, (x, H - 8 - i.height)); x += i.width + 8
sh.resize((W * 3, H * 3), Image.NEAREST).save(HERE / "preview" / "turtle_unified_sheet.png")
print("ok", len(done))
