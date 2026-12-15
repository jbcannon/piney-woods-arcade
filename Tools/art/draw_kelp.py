"""
Draws Turtle Drift kelp in the same style as the background plants:
wavy stems with leaves in opposite pairs.

- Each leaf has a short petiole (stalk) and a wide blade that tapers at both ends.
- Several variants so the kelp doesn't repeat.
- Each variant is drawn at several heights, so the bottom kelp can always sit on
  the sea floor and the spawner picks the height that reaches the gap.
- Each one has a few sway frames (tips move ~2px, the base never moves).

Output (Tools/art/out/):
  kelp_v<N>_seateal_sheet.png  one sheet per variant for Unity.
                               Rows = heights (shortest on top), columns = sway frames.
                               Every cell is CELL_W x CELL_H, kelp sits on the bottom edge.
  kelp_v<N>_seateal.png        still of the tallest height, frame 0 (for previews)

Run:  python Tools/art/draw_kelp.py
"""
import math
import random
from pathlib import Path

from PIL import Image

from pixelize import hex_to_rgb

OUT = Path(__file__).with_name("out")
OUT.mkdir(exist_ok=True)

HEIGHTS = [25, 50, 75, 100, 125]   # art pixels; screen is 180 tall
CELL_W, CELL_H = 65, max(HEIGHTS)
VARIANTS = 6
FRAMES = 6          # sway animation frames
SWAY_PX = 4.0       # how far the tips of the tallest kelp move (art pixels)


def scheme(outline, back, front, mid=None):
    k = ("stem", "leaf", "light", "hi")
    tier = lambda cols: dict(zip(k, map(hex_to_rgb, cols)))
    return dict(outline=hex_to_rgb(outline), back=tier(back),
                mid=tier(mid or front), front=tier(front))


# Color schemes, all from palette.json: outline, then back / front / mid stalk colors
# (stem, leaf, light side, tip highlight)
SCHEMES = {
    "seateal": scheme("#0b1a40",
                      back=["#0b1a40", "#0f4a5a", "#122c64", "#17427e"],
                      front=["#0f4a5a", "#2b5230", "#2381a1", "#7fd6cc"],
                      mid=["#0b1a40", "#1b3822", "#0f4a5a", "#2381a1"]),
}


def draw_leaf(px, x0, y0, side, length, rise, max_w, colors, rng):
    """Petiole, then a blade that is widest in the middle.
    side = -1 left, 1 right. rise = how steeply it points up."""
    dx, dy = side * 1.0, -rise
    n = math.hypot(dx, dy)
    dx, dy = dx / n, dy / n
    nx, ny = -dy, dx                     # perpendicular to the leaf
    if side < 0:                          # keep "upper" side consistent
        nx, ny = -nx, -ny

    petiole = rng.choice((1, 2))
    for i in range(petiole):
        px[(round(x0 + dx * i), round(y0 + dy * i))] = colors["stem"]

    bx, by = x0 + dx * petiole, y0 + dy * petiole
    steps = length * 2                    # half-pixel steps so the blade has no gaps
    for s in range(steps + 1):
        f = s / steps
        cx, cy = bx + dx * f * length, by + dy * f * length
        half = max_w * math.sin(math.pi * min(1.0, f * 1.1)) / 2
        k = -half
        while k <= half + 0.01:
            x, y = round(cx + nx * k), round(cy + ny * k)
            if abs(k) < 0.5:
                c = colors["leaf"] if f < 0.75 else colors["hi"]     # midrib
            elif k > 0:
                c = colors["light"]                                  # upper half
            else:
                c = colors["leaf"]                                   # lower half
            px[(x, y)] = c
            k += 0.5


def draw_stalk(px, h, base_x, top_y, amp, colors, rng, leaf_max, leaf_w, sway=0.0):
    """One wavy stalk with opposite leaf pairs, on a canvas h pixels tall."""
    f1 = rng.uniform(0.035, 0.07)
    f2 = f1 * rng.uniform(1.8, 2.8)
    p1, p2 = rng.random() * 6, rng.random() * 6
    lean = rng.uniform(-0.06, 0.06)       # whole stalk leans a little
    sway_px = SWAY_PX * (0.5 + 0.5 * h / CELL_H)

    def stem_x(y):
        up = h - y
        # sway: 0 at the base, grows toward the top, a slight wave travels up the stem
        bend = sway_px * (up / h) ** 1.5 * math.sin(sway + y * 0.03)
        return base_x + lean * up + amp * math.sin(y * f1 + p1) + amp * 0.4 * math.sin(y * f2 + p2) + bend

    for y in range(top_y, h):
        x = round(stem_x(y))
        px[(x, y)] = colors["stem"]
        px[(x + 1, y)] = colors["stem"]

    y = h - rng.randint(6, 12)
    while y > top_y + 3:
        t = (y - top_y) / (h - top_y)     # 1 at bottom, 0 at top
        base_len = leaf_max * (0.5 + 0.5 * t)
        for side in (-1, 1):
            if rng.random() < 0.12:       # now and then a leaf is missing
                continue
            length = max(3, round(base_len * rng.uniform(0.55, 1.35)))
            rise = rng.uniform(0.5, 1.1)
            w = leaf_w * rng.uniform(0.8, 1.2) * (0.7 + 0.3 * t)
            sx = round(stem_x(y)) + (2 if side > 0 else -1)
            draw_leaf(px, sx, y, side, length, rise, w, colors, rng)
        y -= rng.randint(7, 12)

    tx = round(stem_x(top_y))
    draw_leaf(px, tx, top_y, rng.choice((-1, 1)), 3, 1.6, 2, colors, rng)


def add_outline(px, outline):
    """Dark outline on every empty pixel touching a filled one."""
    filled = set(px)
    for (x, y) in list(filled):
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            n = (x + dx, y + dy)
            if n not in filled:
                px[n] = outline


def draw_kelp(seed, h=CELL_H, frame=0, scheme_name="seateal"):
    """One kelp, h pixels tall, CELL_W wide."""
    sc = SCHEMES[scheme_name]
    rng = random.Random(seed)
    size = min(1.0, h / 100)              # short kelp get smaller leaves and less wiggle

    count = rng.choice((2, 3, 3))
    xs = sorted(rng.sample(range(20, 46), count))
    depths = ["back", "front"] if count == 2 else ["back", "mid", "front"]
    stalks = []
    for i, x in enumerate(xs):
        px = {}
        draw_stalk(px, h, x,
                   top_y=rng.randint(2, max(3, round(h * 0.26))),
                   amp=rng.uniform(5, 9) * (0.4 + 0.6 * size),
                   colors=sc[depths[i]],
                   rng=rng,
                   leaf_max=rng.uniform(8, 11) * (0.6 + 0.4 * size),
                   leaf_w=rng.uniform(3.5, 4.5) * (0.8 + 0.2 * size),
                   # each stalk has its own timing so they don't move in lockstep
                   sway=2 * math.pi * frame / FRAMES + i * 1.7)
        add_outline(px, sc["outline"])    # own outline, so crossings stay readable
        stalks.append(px)

    img = Image.new("RGBA", (CELL_W, h), (0, 0, 0, 0))
    for px in stalks:                     # drawn back to front
        for (x, y), c in px.items():
            if 0 <= x < CELL_W and 0 <= y < h:
                img.putpixel((x, y), (*c, 255))
    # holdfast: small dark clump at the base
    for x in range(xs[0] - 3, xs[-1] + 5):
        for y in range(h - 3, h):
            if rng.random() < 0.7 and 0 <= x < CELL_W:
                img.putpixel((x, y), (*sc["outline"], 255))
    return img


def seed_for(v):
    return 100 + v * 17


def save_variant(v, scheme_name="seateal"):
    """Sheet for Unity: rows = HEIGHTS (shortest on top), columns = sway frames."""
    sheet = Image.new("RGBA", (CELL_W * FRAMES, CELL_H * len(HEIGHTS)), (0, 0, 0, 0))
    for r, h in enumerate(HEIGHTS):
        for f in range(FRAMES):
            k = draw_kelp(seed_for(v), h, f, scheme_name)
            sheet.paste(k, (f * CELL_W, r * CELL_H + CELL_H - h))   # sit on the cell's bottom edge
    sheet.save(OUT / f"kelp_v{v}_{scheme_name}_sheet.png")
    draw_kelp(seed_for(v), CELL_H, 0, scheme_name).save(OUT / f"kelp_v{v}_{scheme_name}.png")


if __name__ == "__main__":
    for old in OUT.glob("kelp*.png"):
        old.unlink()
    for v in range(1, VARIANTS + 1):
        save_variant(v)
        print(f"Saved kelp_v{v}: {len(HEIGHTS)} heights x {FRAMES} frames")
