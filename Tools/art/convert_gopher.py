"""
Pocket Gopher Dig: gopher sprites from the Grok pose sheet (prompt in gopher_gpt_prompts.txt).

Input:  incoming/gopher_poses_raw.png  (3 poses left to right on magenta: walk, dig, kick)
How it works:
  1. Remove the magenta background.
  2. Cut the sheet into poses at the empty columns.
  3. Smooth the fur (Grok's fine fur texture turns to noise when shrunk), then shrink all
     poses by the SAME amount (set by the walking pose's width), so the gopher stays the
     same size in every pose.
  4. Let the gopher pick its own few browns (snapping to palette.json sprinkled orange and
     olive speckles through the fur).
  5. Hand touch-ups (TOUCHUPS): eye, orange teeth, lighter edge on the back.
Output: out/gopher_walk.png, out/gopher_dig.png, out/gopher_kick.png
Preview: preview/gopher_sprites.png (game size at 6x, plus how they sit in a tunnel)

Run:  python Tools/art/convert_gopher.py [width]     (width of the walking pose in art pixels)
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageEnhance, ImageFilter

HERE = Path(__file__).parent
SRC = HERE / "incoming" / "gopher_poses_raw.png"
OUT = HERE / "out"
PREVIEW = HERE / "preview"
NAMES = ["walk", "dig", "kick"]

WALK_W = int(sys.argv[1]) if len(sys.argv) > 1 else 22   # art pixels; Jeff: 22, poking past the 16 px cell is fine
COLORS = 8           # browns per pose
BLUR = 9             # median filter size on the big image, smooths the fur

# Hand touch-ups at 22 wide, (x, y) from the top-left of each pose.
EYE = (24, 16, 12)
TOOTH = (240, 168, 48)
TOOTH_SHADE = (196, 120, 36)
RIM = (156, 110, 70)      # lighter edge along the top of the back, so it doesn't sink into the dark tunnel
TOUCHUPS = {
    "walk": {EYE: [(18, 2)], TOOTH: [(19, 6), (20, 6)], TOOTH_SHADE: [(19, 7)]},
    "dig":  {EYE: [(15, 5)], TOOTH: [(17, 9)], TOOTH_SHADE: [(17, 10)]},
    "kick": {EYE: [(10, 2)], TOOTH: [(12, 5)], TOOTH_SHADE: [(12, 6)]},
}

TUNNEL = (46, 30, 22)
SAND = (150, 132, 108)


def remove_magenta(img):
    a = np.asarray(img.convert("RGBA")).astype(int)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    key = (r > 180) & (b > 120) & (g < 120)              # the magenta / hot pink background
    fringe = ((r + b) / 2 - g > 100) & ~key               # pink blended edges
    a[..., 3] = np.where(key | fringe, 0, 255)
    return Image.fromarray(a.astype(np.uint8), "RGBA")


def split_pieces(img, min_gap=12, min_width=20):
    """Cut the sheet into pieces wherever there is a run of empty columns."""
    solid = np.asarray(img)[..., 3] > 0
    cols = solid.sum(axis=0) > 2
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


def prep(img):
    rgb = ImageEnhance.Color(ImageEnhance.Contrast(img.convert("RGB")).enhance(1.15)).enhance(0.95)
    out = rgb.convert("RGBA")
    out.putalpha(img.getchannel("A"))
    return out


def shrink(p, w, h):
    """Smooth, premultiplied box shrink, then the pose's own small set of colors."""
    a = p.getchannel("A")
    rgb = p.convert("RGB").filter(ImageFilter.MedianFilter(BLUR))
    arr = np.asarray(rgb, float) * (np.asarray(a, float)[..., None] / 255)
    small = np.asarray(Image.fromarray(arr.astype(np.uint8)).resize((w, h), Image.Resampling.BOX), float)
    sa = np.asarray(a.resize((w, h), Image.Resampling.BOX), float)
    small = small / np.maximum(sa[..., None] / 255, 1e-6)
    img = Image.fromarray(small.clip(0, 255).astype(np.uint8))
    q = img.quantize(colors=COLORS, method=Image.Quantize.MEDIANCUT).convert("RGBA")
    q.putalpha(Image.fromarray(np.where(sa >= 128, 255, 0).astype(np.uint8)))
    return q


def touch_up(img, name):
    """Lighten the dark top edge, then put back the eye and teeth that blur away when shrunk."""
    a = np.asarray(img).copy()
    solid = a[..., 3] > 0
    for y in range(a.shape[0]):
        for x in range(a.shape[1]):
            open_above = y == 0 or not solid[y - 1, x]
            if solid[y, x] and open_above and a[y, x, :3].mean() < 90:
                a[y, x, :3] = RIM
    for color, spots in TOUCHUPS.get(name, {}).items():
        for x, y in spots:
            a[y, x] = (*color, 255)
    return Image.fromarray(a, "RGBA")


def convert():
    sheet = remove_magenta(Image.open(SRC))
    pieces = split_pieces(sheet)
    assert len(pieces) == 3, f"expected 3 poses, found {len(pieces)}"
    scale = WALK_W / pieces[0].width                          # same scale for every pose
    OUT.mkdir(exist_ok=True)
    sprites = {}
    for name, piece in zip(NAMES, pieces):
        w = max(1, round(piece.width * scale))
        h = max(1, round(piece.height * scale))
        small = touch_up(shrink(prep(piece), w, h), name)
        small.save(OUT / f"gopher_{name}.png")
        sprites[name] = small
        print(name, small.size)
    return sprites


def preview(sprites):
    """Top: the 3 poses at game size, 6x. Bottom: each in a tunnel strip, like in the game."""
    pad = 4
    w = sum(s.width for s in sprites.values()) + pad * 4
    h = max(s.height for s in sprites.values())
    row = Image.new("RGBA", (w, h + pad * 2), (255, 0, 255, 255))
    x = pad
    for s in sprites.values():
        row.alpha_composite(s, (x, pad + h - s.height))
        x += s.width + pad

    soil = Image.new("RGBA", (w, 30), (*SAND, 255))
    soil.paste((*TUNNEL, 255), (0, 8, w, 22))                 # a 14-pixel tunnel, like the game
    x = pad
    for s in sprites.values():
        soil.alpha_composite(s, (x, 8 + 14 - s.height))
        x += s.width + pad

    sheet = Image.new("RGBA", (w, row.height + soil.height), (0, 0, 0, 255))
    sheet.alpha_composite(row, (0, 0))
    sheet.alpha_composite(soil, (0, row.height))
    out = PREVIEW / "gopher_sprites.png"
    sheet.resize((sheet.width * 6, sheet.height * 6), Image.Resampling.NEAREST).save(out)
    print(out)


if __name__ == "__main__":
    preview(convert())
