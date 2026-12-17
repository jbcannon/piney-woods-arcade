"""
Dove Hunt hunter from a ChatGPT parts sheet (prompt in dove_gpt_prompts.md).

Input:  source/hunter_parts_gpt.png  (3 pieces left to right on magenta:
        body without arms, arms + shotgun, shotgun alone)
How it works:
  1. Remove the magenta background.
  2. Find the pieces by splitting on empty columns (left to right).
  3. Shrink each piece to game size, snap to the palette, add a 1px outline.
     The body is sized by height, the gun pieces by gun length, so they match the
     game no matter what size ChatGPT drew them.
Output (Tools/art/out/): hunter_gpt_body.png, hunter_gpt_arms_gun.png, hunter_gpt_shotgun.png
Preview: preview/dove_hunter_gpt.png (4x, next to the hand-drawn hunter)

Run:  python Tools/art/convert_hunter_gpt.py
"""
from pathlib import Path

import numpy as np
from PIL import Image, ImageEnhance

from pixelize import pixelize, add_outline, hex_to_rgb

HERE = Path(__file__).parent
SRC = HERE / "source" / "hunter_parts_gpt.png"
OUT = HERE / "out"
PREVIEW = HERE / "preview"

# Game sizes in art pixels (inner size, the outline adds 1 px on each side)
BODY_H = 50          # hand-drawn body is 52 tall with outline
GUN_LEN = 33         # hand-drawn gun is 35 long with outline (about 48 in)
RAMPS = ["ink", "skin", "bark", "straw", "pine", "sage", "fire", "blaze"]
MAX_COLORS = 18
OUTLINE = hex_to_rgb("#252030")
NAMES = ["body", "arms_gun", "shotgun"]


def remove_magenta(img):
    a = np.asarray(img.convert("RGBA")).astype(int)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    key = (r > 180) & (b > 180) & (g < 110)            # the magenta background
    fringe = ((r + b) / 2 - g > 110) & ~key            # pink blended edges
    a[..., 3] = np.where(key | fringe, 0, 255)
    return Image.fromarray(a.astype(np.uint8), "RGBA")


def split_pieces(img, min_gap=12, min_width=20):
    """Cut the sheet into pieces wherever there is a run of empty columns."""
    solid = np.asarray(img)[..., 3] > 0
    cols = solid.sum(axis=0) > 2                      # ignore stray specks
    pieces, start, gap = [], None, 0
    for x, filled in enumerate(list(cols) + [False] * min_gap):
        if filled:
            if start is None:
                start = x
            gap = 0
        elif start is not None:
            gap += 1
            if gap >= min_gap:
                end = x - gap + 1
                if end - start >= min_width:
                    piece = img.crop((start, 0, end, img.height))
                    pieces.append(piece.crop(piece.getbbox()))
                start, gap = None, 0
    return pieces


def gun_width(shotgun_w, arms_gun_w):
    """Arms+gun piece: scale so its gun matches the lone shotgun at GUN_LEN."""
    return max(1, round(arms_gun_w * GUN_LEN / shotgun_w))


def prep(img):
    """Same small contrast lift / saturation cut as the turtle conversion."""
    rgb = ImageEnhance.Color(ImageEnhance.Contrast(img.convert("RGB")).enhance(1.15)).enhance(0.9)
    out = rgb.convert("RGBA")
    out.putalpha(img.getchannel("A"))
    return out


# Outline added around each piece after shrinking:
#   "ink"  = 1px of OUTLINE (#252030) all around. The AI art already has its own dark
#            edge, so this doubled it: too thick and darker than the rest of the scene.
#   "sel"  = selective outline: each edge pixel is a darker shade of the color it touches.
#   "none" = no extra outline, only the AI's own edge.
OUTLINE_MODE = "none"   # Jeff picked "none" (option C)
SEL_DARK = 0.5          # "sel": edge color = touching color x this, snapped to the palette


def finish(pad):
    """Add the outline (per OUTLINE_MODE) to a piece that has 1px of empty padding."""
    if OUTLINE_MODE == "ink":
        return add_outline(pad, OUTLINE)
    if OUTLINE_MODE == "none":
        return pad
    from pixelize import load_palette, nearest
    a = np.asarray(pad).astype(float)
    solid = a[..., 3] > 0
    h, w = solid.shape
    out = a.copy()
    pal = load_palette(RAMPS)
    edge, cols = [], []
    for y in range(h):
        for x in range(w):
            if solid[y, x]:
                continue
            nb = [a[y + dy, x + dx, :3] for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1))
                  if 0 <= y + dy < h and 0 <= x + dx < w and solid[y + dy, x + dx]]
            if nb:
                edge.append((y, x))
                cols.append(np.mean(nb, axis=0) * SEL_DARK)
    if edge:
        idx = nearest(np.array(cols), pal)
        for (y, x), k in zip(edge, idx):
            out[y, x, :3] = pal[k]
            out[y, x, 3] = 255
    return Image.fromarray(out.astype(np.uint8), "RGBA")


def shrink(img, width=None, height=None):
    im = pixelize(prep(img), width=width, height=height, ramps=RAMPS, max_colors=MAX_COLORS)
    pad = Image.new("RGBA", (im.width + 2, im.height + 2), (0, 0, 0, 0))
    pad.alpha_composite(im, (1, 1))
    return finish(pad)


def build():
    sheet = remove_magenta(Image.open(SRC))
    pieces = split_pieces(sheet)
    if len(pieces) != 3:
        raise SystemExit(f"Found {len(pieces)} pieces, expected 3. Ask ChatGPT to spread them apart.")
    body, arms_gun, gun = pieces
    return {
        "body": shrink(body, height=BODY_H),
        "arms_gun": shrink(arms_gun, width=gun_width(gun.width, arms_gun.width)),
        "shotgun": shrink(gun, width=GUN_LEN),
    }


ARMS_PIVOT = (3, 4)        # shoulder blob of the arms+gun piece (its own coords)
BODY_SHOULDER = (4, 15)    # sleeve stub on the body where the arms attach (facing right)


# The AI drew the back (left) arm as a sleeve floating under the gun. It is erased
# from the gun piece and redrawn as its own sprite from the shoulder to the pump,
# placed BEHIND the body so it looks attached at the shoulder.
FAR_ARM_COLS = (12, 22)        # columns of the floating sleeve + hand (arms_gun coords)
FAR_ARM_TOP = 6                # erase from this row down in those columns
FAR_ARM_ROW5_GREEN = {(0x1b, 0x38, 0x22), (0x3c, 0x4a, 0x2e)}   # sleeve peeking at row 5
PUMP_HAND = (20, 6)            # where the back hand grips the pump


def remove_far_arm(img):
    a = np.asarray(img).copy()
    x0, x1 = FAR_ARM_COLS
    a[FAR_ARM_TOP:, x0:x1, 3] = 0
    for x in range(x0, x1):
        if tuple(a[5, x, :3]) in FAR_ARM_ROW5_GREEN:
            a[5, x, 3] = 0
    # close the gun's bottom edge where the sleeve was (only when using the ink outline)
    for x in (range(x0, x1) if OUTLINE_MODE == "ink" else ()):
        for y in range(a.shape[0] - 1, -1, -1):
            if a[y, x, 3]:
                if tuple(a[y, x, :3]) != OUTLINE and y + 1 < a.shape[0]:
                    a[y + 1, x] = (*OUTLINE, 255)
                break
    return Image.fromarray(a, "RGBA")


def far_arm(size):
    """Back arm on the same canvas (and pivot) as the gun piece: sleeve from the
    shoulder, forearm up to the pump. Drawn behind the body in the game."""
    import draw_hunter as dh
    sleeve, shade = hex_to_rgb("#5c6a3e"), hex_to_rgb("#3c4a2e")
    skin, skin_hi = hex_to_rgb("#7e4e32"), hex_to_rgb("#a46c48")
    w, h = size
    sx, sy = ARMS_PIVOT
    hx, hy = PUMP_HAND
    elbow = (sx + 9, sy + 5)
    px = {}
    dh.limb(px, (sx, sy + 1), elbow, 1.2, sleeve)          # upper arm (sleeve)
    dh.limb(px, elbow, (hx - 2, hy + 1), 0.7, shade)       # forearm, sleeve to the wrist
    for dx, dy in ((0, 0), (1, 0), (-1, 1), (0, 1), (1, 1)):
        px[(hx + dx - 1, hy + dy)] = skin_hi if dy == 0 else skin   # hand under the pump
    dh.outline(px, OUTLINE)
    img = Image.new("RGBA", (w, h + 3), (0, 0, 0, 0))     # 3 spare rows for the elbow
    for (x, y), c in px.items():
        if 0 <= x < w and 0 <= y < h + 3:
            img.putpixel((x, y), (*c, 255))
    return img


def build_all():
    from convert_hunter_aim import darken_skin
    parts = build()
    parts["body"] = darken_skin(parts["body"], parts["body"].height)   # face only (top half)
    parts["arms_gun"] = remove_far_arm(darken_skin(parts["arms_gun"], 0))
    parts["far_arm"] = far_arm(parts["arms_gun"].size)
    parts["held"] = held_piece(parts["shotgun"])
    return parts


# ---- held piece: Grok's shotgun + thin hand-drawn arms ---------------------
# Grok's arms came out as a 6 px blob that looks pasted on, so the arms are drawn
# here (same method as draw_hunter.py) in the body's own sleeve and skin colors.
PAD_TOP, PAD_BOT = 2, 4            # room around the gun for the shoulder and elbow
HELD_PIVOT = (3, 3 + PAD_TOP)      # shoulder, in held-piece coords (top of the stock)
GRIP = (11, 6)                     # near hand, on the Grok shotgun (gun coords)
PUMP = (25, 5)                     # far hand, on the pump


def held_piece(gun):
    import draw_hunter as dh
    w, h = gun.width, gun.height + PAD_TOP + PAD_BOT
    sx, sy = HELD_PIVOT
    gx, gy = GRIP[0], GRIP[1] + PAD_TOP
    fx, fy = PUMP[0], PUMP[1] + PAD_TOP
    # far arm: hidden behind the gun; only the hand shows, wrapped under the pump
    far = {}
    for dx in range(-1, 2):
        far[(fx + dx, fy + 1)] = dh.RGB["S"]
        far[(fx + dx, fy + 2)] = dh.RGB["s"]
    dh.outline(far, dh.RGB["O"])
    # near arm: sleeve angles down from the shoulder, forearm comes up to the grip
    near = dh.arm((sx + 1, sy + 1), (sx + 4, sy + 7), (gx - 1, gy), dh.RGB["T"], dh.RGB["S"], dh.RGB["L"])
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))

    def paint(px):
        for (x, y), c in px.items():
            if 0 <= x < w and 0 <= y < h:
                img.putpixel((x, y), (*c, 255))
    paint(far)                                              # far arm behind the gun
    img.alpha_composite(gun, (0, PAD_TOP))
    paint(near)                                             # near arm in front
    return img


def preview(parts, scale=4):
    """GPT pieces next to the hand-drawn hunter, on a light gray card."""
    items = list(parts.values())
    hand = OUT / "hunter_body.png"
    if hand.exists():
        items.append(Image.open(hand).convert("RGBA"))
    w = sum(i.width for i in items) + 6 * (len(items) + 1)
    h = max(i.height for i in items) + 12
    card = Image.new("RGBA", (w, h), (200, 200, 205, 255))
    x = 6
    for i in items:
        card.alpha_composite(i, (x, h - 6 - i.height))
        x += i.width + 6
    return card.resize((w * scale, h * scale), Image.Resampling.NEAREST)


if __name__ == "__main__":
    OUT.mkdir(exist_ok=True)
    parts = build_all()
    for name, im in parts.items():
        im.save(OUT / f"hunter_gpt_{name}.png")
        print(f"Saved out/hunter_gpt_{name}.png ({im.width}x{im.height})")
    preview(parts).save(PREVIEW / "dove_hunter_gpt.png")
    print("Saved preview/dove_hunter_gpt.png")
