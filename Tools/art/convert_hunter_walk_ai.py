"""
Dove Hunt hunter walk cycle from an AI animation sheet (SpriteCook).

Input:  source/hunter_walk_ai.png  (8 frames of 640x640 in one row, transparent,
        made from source/hunter_body_upload_640.png, so the hunter is the same size
        and spot as the standing body)
How it works:
  1. Cut the sheet into 640x640 cells. Positions are kept as they are, so the
     motion (and bob) from the animation is kept.
  2. Erase the stray far hand the animator added by the hip in some frames.
  3. Shrink at the SAME scale as the standing body (hunter_gpt_body.png),
     snap to the palette, add the outline, darken the skin.
  4. One shared crop so every frame is the same size and lines up.
Output: out/hunter_walk_0..7.png  (replaces the rigged walk from dove_hunter_walk.py)
Run:    python Tools/art/convert_hunter_walk_ai.py
"""
from pathlib import Path

import numpy as np
from PIL import Image

import convert_hunter_gpt as cg
from convert_hunter_aim import darken_skin
from pixelize import pixelize, add_outline

HERE = Path(__file__).parent
SRC = HERE / "source" / "hunter_walk_ai.png"
OUT = HERE / "out"
CELL = 640
BODY_SRC_H = 632            # standing body height in the upload image
TOP_Y = 640 - 632 - 4       # where the standing body's top sat in the 640 upload
# stray far hand: in these frames (0-based) the animator drew the far hand by the
# hip, just right of the pants. Everything right of HAND_CUT_X in HAND_ROWS is erased.
HAND_FRAMES = {3, 4, 5, 6}
HAND_CUT_X = 372
HAND_ROWS = (318, 430)


def cells():
    sheet = Image.open(SRC).convert("RGBA")
    n = sheet.width // CELL
    return [sheet.crop((i * CELL, 0, (i + 1) * CELL, CELL)) for i in range(n)]


def erase_hand(img):
    a = np.asarray(img).copy()
    y0, y1 = HAND_ROWS
    a[y0:y1, HAND_CUT_X:, 3] = 0
    return Image.fromarray(a, "RGBA")


def build():
    scale = cg.BODY_H / BODY_SRC_H
    size = round(CELL * scale)
    smalls = []
    for i, c in enumerate(cells()):
        if i in HAND_FRAMES:
            c = erase_hand(c)
        smalls.append(pixelize(cg.prep(c), width=size, height=size, ramps=cg.RAMPS,
                               max_colors=cg.MAX_COLORS, crop=False))
    boxes = [s.getbbox() for s in smalls]
    box = (min(b[0] for b in boxes), min(b[1] for b in boxes),
           max(b[2] for b in boxes), max(b[3] for b in boxes))
    out = []
    for s in smalls:
        s = s.crop(box)
        pad = Image.new("RGBA", (s.width + 2, s.height + 2), (0, 0, 0, 0))
        pad.alpha_composite(s, (1, 1))
        out.append(darken_skin(add_outline(pad, cg.OUTLINE), pad.height))
    # where the standing body's top-left (inner pixel 0,0) sits in each frame
    stand_left = round((CELL - 245) // 2 * scale)
    origin = [(stand_left - box[0] + 1, round(TOP_Y * scale) - box[1] + 1)] * len(out)
    return out, origin


if __name__ == "__main__":
    frames, origin = build()
    for i, im in enumerate(frames):
        im.save(OUT / f"hunter_walk_{i}.png")
    print(f"Saved out/hunter_walk_0..{len(frames) - 1}.png ({frames[0].width}x{frames[0].height}), origin {origin[0]}")
