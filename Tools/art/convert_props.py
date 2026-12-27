"""
Pocket Gopher Dig: limestone rocks, tuber and fossils from the Grok props sheet.

Input:  incoming/gopher_props_raw.png  (2 rows of 4 on magenta:
        limestone 1, limestone 2, limestone 3, tuber / sand dollar, scallop, shark tooth, sea urchin)
Same method as convert_gopher.py: remove magenta, cut into items (rows, then columns), smooth,
shrink each to its game width, the item's own few colors.
Output: out/prop_<name>.png
Preview: preview/prop_sprites.png  (game size at 8x, on sand and on the dark tunnel)

Run:  python Tools/art/convert_props.py
"""
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter

import convert_gopher as cg

HERE = Path(__file__).parent
SRC = HERE / "incoming" / "gopher_props_raw.png"
OUT = HERE / "out"
PREVIEW = HERE / "preview"

# name, width in art pixels (rocks fill a 16 px cell; pickups stay small like the placeholders)
ITEMS = [("rock_a", 16), ("rock_b", 16), ("rock_c", 16), ("tuber", 13),
         ("sand_dollar", 10), ("scallop", 10), ("shark_tooth", 8), ("sea_urchin", 10)]
COLORS = 7
BLUR = 5
MAX_H = 14                 # rocks must fit the cell (14 tall like the old ones)


OUTLINE = (74, 56, 40)
ITEM_COLORS = {"tuber": 10}           # more colors so the green leaves survive


def unpink(img):
    """This sheet's background is hot pink, and it bleeds into the edges: drop pinkish pixels."""
    a = np.asarray(img).copy()
    r, g, b = (a[..., i].astype(int) for i in range(3))
    pink = (r > 140) & (b > g + 15) & (r - g > 60)
    a[pink, 3] = 0
    return Image.fromarray(a, "RGBA")


def outline(img):
    """1 px dark outline on the outside, so items stand out on sand."""
    a = np.asarray(img).copy()
    solid = a[..., 3] > 0
    h, w = solid.shape
    big = np.zeros((h + 2, w + 2, 4), np.uint8)
    big[1:-1, 1:-1] = a
    s2 = np.zeros((h + 2, w + 2), bool)
    s2[1:-1, 1:-1] = solid
    near = np.zeros_like(s2)
    for dy, dx in ((-1, 0), (1, 0), (0, -1), (0, 1)):
        near |= np.roll(np.roll(s2, dy, 0), dx, 1)
    big[near & ~s2] = (*OUTLINE, 255)
    return Image.fromarray(big, "RGBA")


def shrink(p, w, h, colors=7):
    a = p.getchannel("A")
    rgb = p.convert("RGB").filter(ImageFilter.MedianFilter(BLUR))
    arr = np.asarray(rgb, float) * (np.asarray(a, float)[..., None] / 255)
    small = np.asarray(Image.fromarray(arr.astype(np.uint8)).resize((w, h), Image.Resampling.BOX), float)
    sa = np.asarray(a.resize((w, h), Image.Resampling.BOX), float)
    small = small / np.maximum(sa[..., None] / 255, 1e-6)
    img = Image.fromarray(small.clip(0, 255).astype(np.uint8))
    q = img.quantize(colors=colors, method=Image.Quantize.MEDIANCUT).convert("RGBA")
    q.putalpha(Image.fromarray(np.where(sa >= 128, 255, 0).astype(np.uint8)))
    return q


GROOVE = (138, 110, 82)       # fossil markings: petal / rib / bump shade
LEAF, LEAF_LIT = (82, 138, 52), (128, 178, 70)
# fossil markings that are 1 px wide and blur away, put back by hand (x, y in the final sprite)
MARKS = {
    # five-petal flower from the center
    "sand_dollar": [(4, 2), (4, 3), (6, 3), (2, 3), (5, 5), (6, 6), (3, 5), (2, 6), (4, 4)],
    # ribs fanning out from the hinge at the bottom
    "scallop": [(2, 3), (2, 4), (3, 5), (3, 6), (4, 2), (4, 3), (4, 4), (4, 5), (4, 6),
                (6, 2), (6, 3), (6, 4), (5, 5), (5, 6), (8, 3), (7, 4), (7, 5), (6, 6)],
    # rows of little bumps on the dome
    "sea_urchin": [(3, 2), (5, 2), (2, 4), (4, 4), (6, 4), (8, 4), (3, 6), (5, 6), (7, 6)],
}


def touch_up(img, name):
    a = np.asarray(img).copy()
    for x, y in MARKS.get(name, []):
        if a[y, x, 3]:
            a[y, x, :3] = GROOVE
    if name == "tuber":                  # olive leaves back to green
        r, g, b = (a[..., i].astype(int) for i in range(3))
        leaf = (a[..., 3] > 0) & (g >= r * 0.85) & (g > b * 1.4)
        lit = leaf & (g > 140)
        a[leaf] = (*LEAF, 255)
        a[lit] = (*LEAF_LIT, 255)
    return Image.fromarray(a, "RGBA")


def split_rows(img, min_gap=12):
    solid = np.asarray(img)[..., 3] > 0
    rows = solid.sum(axis=1) > 2
    out, start, gap = [], None, 0
    for y, filled in enumerate(list(rows) + [False] * min_gap):
        if filled:
            start = y if start is None else start
            gap = 0
        elif start is not None:
            gap += 1
            if gap >= min_gap:
                out.append(img.crop((0, start, img.width, y - gap + 1)))
                start, gap = None, 0
    return out


def convert():
    sheet = cg.remove_magenta(Image.open(SRC))
    pieces = [p for row in split_rows(sheet) for p in cg.split_pieces(row, min_gap=12)]
    assert len(pieces) == len(ITEMS), f"expected {len(ITEMS)} items, found {len(pieces)}"
    OUT.mkdir(exist_ok=True)
    sprites = {}
    for (name, w), piece in zip(ITEMS, pieces):
        h = max(1, round(piece.height * w / piece.width))
        if h > MAX_H:
            w, h = max(1, round(w * MAX_H / h)), MAX_H
        w, h = w - 2, h - 2                       # room for the outline
        small = outline(shrink(cg.prep(unpink(piece)), w, h, ITEM_COLORS.get(name, COLORS)))
        small = touch_up(small, name)
        small.save(OUT / f"prop_{name}.png")
        sprites[name] = small
        print(name, small.size)
    return sprites


def preview(sprites):
    pad = 4
    w = sum(s.width for s in sprites.values()) + pad * (len(sprites) + 1)
    h = max(s.height for s in sprites.values())
    sheet = Image.new("RGBA", (w, (h + pad * 2) * 2), (*cg.SAND, 255))
    sheet.paste((*cg.TUNNEL, 255), (0, h + pad * 2, w, (h + pad * 2) * 2))
    x = pad
    for s in sprites.values():
        sheet.alpha_composite(s, (x, pad + h - s.height))
        sheet.alpha_composite(s, (x, h + pad * 3 + h - s.height))
        x += s.width + pad
    out = PREVIEW / "prop_sprites.png"
    sheet.resize((sheet.width * 8, sheet.height * 8), Image.Resampling.NEAREST).save(out)
    print(out)


if __name__ == "__main__":
    preview(convert())


# ---------- life icon (separate Grok image: gopher face from the front) ----------
LIFE_SRC = HERE / "incoming" / "gopher_life_raw.png"
LIFE_W = 10
EYE = (24, 16, 12)
TOOTH = (240, 168, 48)


def convert_life():
    img = cg.remove_magenta(Image.open(LIFE_SRC))
    img = img.crop(img.getbbox())
    w = LIFE_W - 2
    h = max(1, round(img.height * w / img.width))
    small = shrink(cg.prep(img), w, h, 8)
    a = np.asarray(small).copy()
    # eyes and the two orange teeth blur away at this size: put them back
    cx = w // 2
    ey, ty = round(h * 0.4), round(h * 0.72)
    for x in (cx - 2, cx + 1):
        a[ey, x] = (*EYE, 255)
    for x in (cx - 1, cx):
        a[ty, x] = (*TOOTH, 255)
        if ty + 1 < h: a[ty + 1, x] = (*TOOTH, 255)
    life = outline(Image.fromarray(a, "RGBA"))
    life.save(OUT / "gopher_life.png")
    print("life", life.size)
    life.resize((life.width * 12, life.height * 12), Image.Resampling.NEAREST).save(PREVIEW / "gopher_life.png")


if __name__ == "__main__":
    convert_life()
