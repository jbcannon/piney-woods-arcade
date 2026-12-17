"""
Deer Hunt PLACEHOLDER art: plain capsule deer, built once in 3D and turned to
5 views, plus a plain food plot background in 4 lighting phases.

Deer are made of capsules (body, neck, head, legs, ears, tail, antlers) in deer
space (f = forward, u = up, l = left), turned by a heading angle, tilted a bit
for the stand height, and drawn back to front.

Sheets: one per class, 64x64 cells, feet at the bottom center (pivot 0.5, 4/64).
  rows (top to bottom): side, front34, front, back34, back   (all face screen-right;
                        flip X in Unity for left)
  cols (left to right): walk0, walk1, walk2, walk3, stand, feed, alert

Output: out/deer_ph/<class>.png, out/deer_ph/plot_<phase>.png (320x180),
        preview/deer_ph_classes.png, preview/deer_ph_walk.gif, preview/deer_ph_plot.png
Run:  python Tools/art/draw_deer_placeholder.py            (previews only)
      python Tools/art/draw_deer_placeholder.py --export   (also copy into Assets)
"""
import math
import re
import sys
import uuid
from pathlib import Path

from PIL import Image

from pixelize import hex_to_rgb

HERE = Path(__file__).parent
OUT = HERE / "out" / "deer_ph"
PREV = HERE / "preview"

CELL = 64
FOOT_Y = 61            # ground row inside a cell
TILT = math.radians(18)  # looking down from the stand

VIEWS = [("side", 0), ("front34", 45), ("front", 90), ("back34", -45), ("back", -90)]
POSES = ["walk0", "walk1", "walk2", "walk3", "stand", "feed", "alert"]


def c(h):
    return hex_to_rgb(h) + (255,)


OUTLINE = c("#1e120c")
WHITE = c("#f4f0e4")
NOSE = c("#252030")
HOOF = c("#252030")
ANTLER = c("#c2bcb6")

# class: size, coat, shadow, snout length, neck thickness, antler style
CLASSES = {
    "fawn":        dict(size=0.62, coat="#a46c48", shade="#7e4e32", snout=0.75, neck=1.0, ears=1.25, antlers=None),
    "doe":         dict(size=0.86, coat="#7e4e32", shade="#5c3522", snout=1.0, neck=1.0, ears=1.0, antlers=None),
    "bigdoe":      dict(size=1.00, coat="#7e4e32", shade="#5c3522", snout=1.15, neck=1.1, ears=1.0, antlers=None),
    "buttonbuck":  dict(size=0.68, coat="#a46c48", shade="#7e4e32", snout=0.8, neck=1.05, ears=1.15, antlers="button"),
    "spike":       dict(size=0.86, coat="#7e4e32", shade="#5c3522", snout=1.0, neck=1.15, ears=1.0, antlers="spike"),
    "okbuck":      dict(size=0.96, coat="#7e4e32", shade="#5c3522", snout=1.05, neck=1.3, ears=1.0, antlers="eight"),
    "monsterbuck": dict(size=1.10, coat="#5c3522", shade="#3a2014", snout=1.1, neck=1.6, ears=1.0, antlers="ten"),
}

# antler segments from the poll, one side (l is mirrored for the other side)
ANTLERS = {
    "button": [((0, 0, 1.5), (0.3, 0.8, 1.6))],
    "spike": [((0, 0, 1.5), (0.5, 6, 2.2))],
    "eight": [
        ((0, 0, 1.5), (-1.5, 4, 4)), ((-1.5, 4, 4), (2, 7, 5)), ((2, 7, 5), (6, 6.5, 4)),   # beam
        ((0, 1.5, 2.5), (1, 3.5, 2.5)),                                                      # brow
        ((0.5, 5.8, 4.6), (0.5, 9.5, 4.6)), ((3.5, 7, 4.8), (3.8, 10, 4.6)),                 # tines
    ],
    "ten": [
        ((0, 0, 1.5), (-2.5, 5, 5.5)), ((-2.5, 5, 5.5), (2, 9, 7)), ((2, 9, 7), (8, 8.5, 5.5)),
        ((0, 1.5, 2.6), (1.5, 5, 2.6)),
        ((-1, 6.5, 6), (-1, 11, 6)), ((2.5, 9, 6.8), (2.8, 12.5, 6.5)), ((5.5, 8.8, 6.2), (6, 11.5, 5.8)),
        ((7, 8.6, 5.8), (8.5, 10.5, 5.2)),
    ],
}


class Part:
    def __init__(self, a, b, ra, rb, color, depth_bias=0.0):
        self.a, self.b, self.ra, self.rb, self.color, self.bias = a, b, ra, rb, color, depth_bias


def build(cls, pose):
    """Return a list of Parts in deer space (f, u, l), in px at size 1."""
    k = CLASSES[cls]
    coat, shade = c(k["coat"]), c(k["shade"])
    L = 17.0                      # leg length
    bu = L + 5                    # body center height
    bob = 0.0
    parts = []

    # legs: (name, hip f, side l, front?, phase)
    walk = pose.startswith("walk")
    t = int(pose[-1]) / 4 if walk else 0
    legs = [(-9, 3.5, False, 0.0), (9, 3.5, True, 0.25), (-9, -3.5, False, 0.5), (9, -3.5, True, 0.75)]
    for hip_f, l, front, ph in legs:
        swing = lift = 0.0
        if walk:
            a = 2 * math.pi * (t + ph)
            swing = 3.5 * math.sin(a)
            lift = max(0.0, math.cos(a)) * 2.5
            bob = 0.5 * math.cos(4 * math.pi * t)
        top = (hip_f, bu + 1, l)
        if front:
            mid = (hip_f + 0.5 + swing * 0.5, 8 + lift * 0.6, l)
        else:
            mid = (hip_f - 2.5 + swing * 0.5, 7 + lift * 0.6, l)
        hoof = (hip_f + 0.5 + swing, lift, l)
        parts.append(Part(top, mid, 2.6 if not front else 2.0, 1.2, coat))
        parts.append(Part(mid, hoof, 1.2, 1.0, coat))
        parts.append(Part(hoof, (hoof[0] + 0.6, hoof[1], l), 1.0, 1.0, HOOF, 0.1))

    # body: two capsules (rump, chest) plus a pale belly line
    parts.append(Part((-11, bu + 0.5 + bob, 0), (2, bu + bob, 0), 6.2, 6.0, coat))
    parts.append(Part((0, bu + bob, 0), (11, bu + 0.5 + bob, 0), 6.0, 6.3, coat))
    parts.append(Part((-6, bu - 4.8 + bob, 0), (7, bu - 4.8 + bob, 0), 1.6, 1.6, WHITE, -0.5))

    # head pose: neck end (poll) and nose direction
    if pose == "feed":
        poll, nose_dir = (19, 6, 0), (0.3, -1)
    elif pose == "alert":
        poll, nose_dir = (15, bu + 18, 0), (1, -0.15)
    else:
        nod = 1.2 * math.sin(2 * math.pi * t) if walk else 0
        poll, nose_dir = (18, bu + 13 + nod, 0), (1, -0.6)
    poll = (poll[0], poll[1] + bob, poll[2])
    nr = 2.6 * k["neck"]
    parts.append(Part((11, bu + 3 + bob, 0), poll, nr * 1.4, nr, coat))
    parts.append(Part((12, bu + 1 + bob, 0), (poll[0] - 1, poll[1] - 2, 0), 1.2, 1.0, WHITE, 0.2))  # throat
    nd = math.hypot(*nose_dir)
    sn = 7.5 * k["snout"]
    nose = (poll[0] + nose_dir[0] / nd * sn, poll[1] + nose_dir[1] / nd * sn, 0)
    parts.append(Part(poll, nose, 2.7, 1.6, coat, 0.3))
    parts.append(Part(nose, nose, 1.0, 1.0, NOSE, 0.5))

    # ears: up and out, taller when alert
    e = 4.2 * k["ears"]
    up = 1.0 if pose == "alert" else 0.6
    for l in (2.0, -2.0):
        tip = (poll[0] - 1.5, poll[1] + e * up, l + math.copysign(e * (1 - up) + 1, l))
        parts.append(Part((poll[0] - 1, poll[1] + 0.5, l), tip, 1.3, 1.0, shade, 0.2))

    # tail: down, or flagged up (white) when alert
    if pose == "alert":
        parts.append(Part((-14, bu + 4, 0), (-17, bu + 8, 0), 1.8, 1.5, WHITE, 0.1))
    else:
        parts.append(Part((-14, bu + 4, 0), (-15.5, bu - 0.5, 0), 1.6, 1.3, shade, 0.1))

    # antlers
    if k["antlers"]:
        for side in (1, -1):
            for (a, b) in ANTLERS[k["antlers"]]:
                pa = (poll[0] + a[0], poll[1] + a[1], a[2] * side)
                pb = (poll[0] + b[0], poll[1] + b[1], b[2] * side)
                w = 0.9 if k["antlers"] == "ten" else 0.7
                parts.append(Part(pa, pb, w, w * 0.8, ANTLER, 0.4))
    return parts


def project(p, heading, size):
    f, u, l = (v * size for v in p)
    h = math.radians(heading)
    X = f * math.cos(h) - l * math.sin(h)
    Z = f * math.sin(h) + l * math.cos(h)        # + = toward the viewer
    sx = X
    sy = u * math.cos(TILT) - Z * math.sin(TILT)
    depth = Z * math.cos(TILT) + u * math.sin(TILT)
    return sx, sy, depth


def render(cls, heading, pose):
    k = CLASSES[cls]
    size = k["size"]
    shade = c(k["shade"])
    coat = c(k["coat"])
    img = Image.new("RGBA", (CELL, CELL), (0, 0, 0, 0))
    px = img.load()
    items = []
    for part in build(cls, pose):
        a = project(part.a, heading, size)
        b = project(part.b, heading, size)
        d = (a[2] + b[2]) / 2 + part.bias
        col = part.color
        if col == coat and d < -2.5 * size:      # far side legs/ears in shadow
            col = shade
        items.append((d, a, b, part.ra * size, part.rb * size, col))
    items.sort(key=lambda it: it[0])
    cx = CELL / 2
    for _, a, b, ra, rb, col in items:
        ax, ay = cx + a[0], FOOT_Y - a[1]
        bx, by = cx + b[0], FOOT_Y - b[1]
        x0 = int(min(ax - ra, bx - rb)) - 1
        x1 = int(max(ax + ra, bx + rb)) + 2
        y0 = int(min(ay - ra, by - rb)) - 1
        y1 = int(max(ay + ra, by + rb)) + 2
        dx, dy = bx - ax, by - ay
        ll = dx * dx + dy * dy
        for y in range(max(0, y0), min(CELL, y1)):
            for x in range(max(0, x0), min(CELL, x1)):
                qx, qy = x + 0.5, y + 0.5
                s = 0.0 if ll == 0 else max(0.0, min(1.0, ((qx - ax) * dx + (qy - ay) * dy) / ll))
                r = ra + (rb - ra) * s
                if math.hypot(qx - (ax + dx * s), qy - (ay + dy * s)) <= max(r, 0.6):
                    px[x, y] = col
    # 1 px outline
    alpha = img.getchannel("A").load()
    out = img.copy()
    op = out.load()
    for y in range(CELL):
        for x in range(CELL):
            if alpha[x, y] == 0 and any(
                0 <= x + ox < CELL and 0 <= y + oy < CELL and alpha[x + ox, y + oy]
                for ox, oy in ((1, 0), (-1, 0), (0, 1), (0, -1))
            ):
                op[x, y] = OUTLINE
    return out


def sheet(cls):
    s = Image.new("RGBA", (CELL * len(POSES), CELL * len(VIEWS)), (0, 0, 0, 0))
    for r, (_, heading) in enumerate(VIEWS):
        for col, pose in enumerate(POSES):
            s.alpha_composite(render(cls, heading, pose), (col * CELL, r * CELL))
    return s


# ---------- food plot background ----------
W, H = 320, 180
HORIZON = 50          # vanishing point y
PLOT_FAR = 74         # far end of the plot (treeline base)
VP = 160

PHASES = {  # multiply tint
    "night": (0.25, 0.28, 0.45),
    "dawn": (0.85, 0.7, 0.75),
    "midday": (1.0, 1.0, 1.0),
    "dusk": (0.95, 0.65, 0.5),
}


def plot_bg():
    img = Image.new("RGBA", (W, H), c("#c8d0e8"))
    px = img.load()
    sky = [c("#8e97bd"), c("#c8d0e8"), c("#e9f4ff")]
    for y in range(PLOT_FAR):
        col = sky[min(2, y * 3 // PLOT_FAR)]
        for x in range(W):
            px[x, y] = col
    plot_cols = [c("#66904a"), c("#94b45e")]
    woods = c("#1b3822")
    for y in range(PLOT_FAR, H):
        half = 170 * (y - HORIZON) / (H - HORIZON)       # plot edges through the vanishing point
        for x in range(W):
            inside = abs(x - VP) < half
            if inside:
                # rows of clover banding, closer bands wider
                band = int(60 / max(1, y - HORIZON) * 8) % 2
                px[x, y] = plot_cols[band]
            else:
                px[x, y] = woods
    # far treeline and side woods: trunks scale with distance
    for y in range(18, PLOT_FAR):
        for x in range(W):
            px[x, y] = c("#2b5230") if y > 30 or (x * 7 % 11) < 6 else px[x, y]
    trunk = c("#3a2014")
    for i in range(-14, 15):
        if i == 0:
            continue
        # trunks stand along each plot edge at a few distances
        for dist in (1.0, 1.6, 2.6, 4.5):
            base_y = HORIZON + (H - HORIZON) / dist
            if base_y < PLOT_FAR:
                continue
            half = 170 / dist
            x = int(VP + math.copysign(half + abs(i) * 12 / dist, i))
            top = int(base_y - 150 / dist)
            w = max(1, int(4 / dist))
            for yy in range(max(0, top), int(min(H, base_y))):
                for xx in range(x, x + w):
                    if 0 <= xx < W:
                        px[xx, yy] = trunk
    return img


ASSETS = HERE.parent.parent / "Assets" / "Games" / "DeerHunt"
META_TPL = HERE.parent.parent / "Assets" / "Games" / "DoveHunt" / "Sprites" / "Pixel" / "dove_bg_1_predawn.png.meta"


def write_meta(png):
    """Single sprite, PPU 18, Point, no compression, center pivot. Keeps an existing guid."""
    meta = png.with_name(png.name + ".meta")
    guid = re.search(r"^guid: (\w+)", meta.read_text(), re.M).group(1) if meta.exists() else uuid.uuid4().hex
    t = re.sub(r"^guid: \w+", f"guid: {guid}", META_TPL.read_text(), flags=re.M)
    meta.write_text(t, newline="\n")


def export(sheets, bg):
    """Deer sheets -> Resources/DeerPH (sliced in code by DeerSheets.cs),
    plot phases -> Sprites/Placeholder (assign in DayNightManager)."""
    res = ASSETS / "Resources" / "DeerPH"
    spr = ASSETS / "Sprites" / "Placeholder"
    for d in (res, spr):
        d.mkdir(parents=True, exist_ok=True)
        folder_meta = d.with_name(d.name + ".meta")
        if not folder_meta.exists():
            folder_meta.write_text(f"fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\nfolderAsset: yes\n"
                                   "DefaultImporter:\n  externalObjects: {}\n  userData: \n"
                                   "  assetBundleName: \n  assetBundleVariant: \n", newline="\n")
    for cls, s in sheets.items():
        s.save(res / f"{cls}.png")
        write_meta(res / f"{cls}.png")
        m = res / f"{cls}.png.meta"     # readable: the rifle tests real pixels for hits
        m.write_text(m.read_text().replace("  isReadable: 0\n", "  isReadable: 1\n"), newline="\n")
    for name, m in PHASES.items():
        tint(bg, m).save(spr / f"plot_{name}.png")
        write_meta(spr / f"plot_{name}.png")
    print("exported to", ASSETS)


def tint(img, m):
    r, g, b, a = img.split()
    r = r.point(lambda v: int(v * m[0]))
    g = g.point(lambda v: int(v * m[1]))
    b = b.point(lambda v: int(v * m[2]))
    return Image.merge("RGBA", (r, g, b, a))


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    sheets = {}
    for cls in CLASSES:
        sheets[cls] = sheet(cls)
        sheets[cls].save(OUT / f"{cls}.png")

    bg = plot_bg()
    for name, m in PHASES.items():
        tint(bg, m).save(OUT / f"plot_{name}.png")

    # preview 1: every class (rows) x every view (cols), stand pose, 3x on grass
    grass = c("#94b45e")
    pv = Image.new("RGBA", (CELL * len(VIEWS), CELL * len(CLASSES)), grass)
    for r, cls in enumerate(CLASSES):
        for col in range(len(VIEWS)):
            pv.alpha_composite(sheets[cls].crop((4 * CELL, col * CELL, 5 * CELL, (col + 1) * CELL)), (col * CELL, r * CELL))
    pv.resize((pv.width * 3, pv.height * 3), Image.NEAREST).save(PREV / "deer_ph_classes.png")

    # preview 2: walk gif, doe and monster buck in all views, then feed/alert
    frames = []
    seq = [0, 1, 2, 3] * 3 + [5] * 6 + [6] * 6
    for fi in seq:
        f = Image.new("RGBA", (CELL * len(VIEWS), CELL * 2), grass)
        for r, cls in enumerate(["doe", "monsterbuck"]):
            for col in range(len(VIEWS)):
                f.alpha_composite(sheets[cls].crop((fi * CELL, col * CELL, (fi + 1) * CELL, (col + 1) * CELL)), (col * CELL, r * CELL))
        frames.append(f.resize((f.width * 3, f.height * 3), Image.NEAREST).convert("RGB"))
    frames[0].save(PREV / "deer_ph_walk.gif", save_all=True, append_images=frames[1:], duration=160, loop=0)

    # preview 3: plot at midday with a few deer at different distances
    scene = bg.copy()
    for cls, dist, x, view in [("doe", 4.0, 150, 0), ("fawn", 4.2, 165, 1), ("okbuck", 2.2, 200, 3), ("bigdoe", 1.4, 110, 2)]:
        sp = sheets[cls].crop((4 * CELL, view * CELL, 5 * CELL, (view + 1) * CELL))
        s = 1.6 / dist
        sp = sp.resize((max(1, int(CELL * s)), max(1, int(CELL * s))), Image.NEAREST)
        gy = int(HORIZON + (H - HORIZON) / (dist * 1.1))
        scene.alpha_composite(sp, (int(x - sp.width / 2), int(gy - FOOT_Y * s)))
    scene.resize((W * 3, H * 3), Image.NEAREST).save(PREV / "deer_ph_plot.png")

    if "--export" in sys.argv:
        export(sheets, bg)
    print("done")
