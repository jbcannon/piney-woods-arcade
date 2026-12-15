"""
Dove Hunt hunter aim poses from an AI sheet (prompt: dove_gpt_prompts.md, section 3).

Input:  source/hunter_aim_gpt.png  (5 shooting poses left to right on magenta:
        gun at 0, 20, 40, 60, 80 degrees)
How it works:
  1. Remove the magenta background.
  2. Find the 5 poses as separate blobs (they may overlap in columns, so this
     labels connected shapes instead of splitting on empty columns).
  3. Shrink every pose by the SAME amount (set by pose 1's height), so the body
     stays the same size in every frame. Snap to the palette, add the outline.
  4. Put every pose on one shared canvas with the feet at the same spot,
     so frames can be swapped in Unity without the hunter jumping.
Output: out/hunter_aim_<0|20|40|60|80>.png, all the same size.
        The feet center is at (FEET_X, canvas height - 1).

Run:  python Tools/art/convert_hunter_aim.py
"""
from collections import deque
from pathlib import Path

import numpy as np
from PIL import Image

from convert_hunter_gpt import remove_magenta, prep, RAMPS, MAX_COLORS, OUTLINE
from pixelize import pixelize, add_outline

HERE = Path(__file__).parent
SRC = HERE / "source" / "hunter_aim_gpt.png"
OUT = HERE / "out"
ANGLES = [0, 20, 40, 60, 80]
BODY_H = 50                # pose 1 (level gun) height in art px, before the outline
SKIN_SHIFT = 2             # darken skin this many steps on the palette "skin" ramp
SKIN_TOP = 0.5             # only above this fraction of the body (face, hands), not the pants


def blobs(img, step=4, min_px=200):
    """Bounding boxes of connected shapes, found on a 1/step size mask. Left to right."""
    a = np.asarray(img)[..., 3] > 0
    small = a[::step, ::step]
    h, w = small.shape
    seen = np.zeros_like(small)
    boxes = []
    for y0 in range(h):
        for x0 in range(w):
            if not small[y0, x0] or seen[y0, x0]:
                continue
            q = deque([(y0, x0)])
            seen[y0, x0] = True
            pts = []
            while q:
                y, x = q.popleft()
                pts.append((y, x))
                for dy in (-1, 0, 1):
                    for dx in (-1, 0, 1):
                        ny, nx = y + dy, x + dx
                        if 0 <= ny < h and 0 <= nx < w and small[ny, nx] and not seen[ny, nx]:
                            seen[ny, nx] = True
                            q.append((ny, nx))
            if len(pts) * step * step >= min_px:
                ys, xs = zip(*pts)
                boxes.append((min(xs) * step, min(ys) * step,
                              (max(xs) + 1) * step, (max(ys) + 1) * step))
    # rows top to bottom (by vertical center, 1/3 sheet bands), then left to right
    band = a.shape[0] / 3
    return sorted(boxes, key=lambda b: (int(((b[1] + b[3]) / 2) // band), b[0]))


def cut(img, box):
    """Just this blob's pixels (other blobs inside the box are cleared)."""
    piece = img.crop(box)
    a = np.asarray(piece).copy()
    # keep only the biggest connected shape in the crop
    mask = a[..., 3] > 0
    lab = np.zeros(mask.shape, int)
    best, best_n, n = 0, 0, 0
    for y0, x0 in zip(*np.nonzero(mask)):
        if lab[y0, x0]:
            continue
        n += 1
        q = deque([(y0, x0)])
        lab[y0, x0] = n
        cnt = 0
        while q:
            y, x = q.popleft()
            cnt += 1
            for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                ny, nx = y + dy, x + dx
                if 0 <= ny < mask.shape[0] and 0 <= nx < mask.shape[1] and mask[ny, nx] and not lab[ny, nx]:
                    lab[ny, nx] = n
                    q.append((ny, nx))
        if cnt > best_n:
            best, best_n = n, cnt
    a[lab != best, 3] = 0
    out = Image.fromarray(a, "RGBA")
    return out.crop(out.getbbox())


def darken_skin(img, body_h):
    """AI tools keep drifting to light skin, so set it here: every 'skin' ramp color in
    the head/arms area moves SKIN_SHIFT steps darker."""
    import json
    ramp = json.load(open(HERE / "palette.json"))
    ramp = (ramp["ramps"] if "ramps" in ramp else ramp)["skin"]
    rgb = [tuple(int(h[i:i + 2], 16) for i in (1, 3, 5)) for h in ramp]
    to = {c: rgb[max(0, k - SKIN_SHIFT)] for k, c in enumerate(rgb)}
    a = np.asarray(img).copy()
    top = img.height - round(body_h * (1 - SKIN_TOP))      # rows above the belt area
    for y in range(top):
        for x in range(img.width):
            c = tuple(int(v) for v in a[y, x, :3])
            if a[y, x, 3] and c in to:
                a[y, x, :3] = to[c]
    return Image.fromarray(a, "RGBA")


def feet_center(img):
    """x of the middle of the bottom 3% of solid rows (between the boots)."""
    a = np.asarray(img)[..., 3] > 0
    rows = max(1, img.height // 30)
    xs = np.nonzero(a[-rows:].any(axis=0))[0]
    return (xs.min() + xs.max()) / 2


def build(src=SRC, angles=ANGLES):
    sheet = remove_magenta(Image.open(src))
    boxes = blobs(sheet)
    if len(boxes) != len(angles):
        raise SystemExit(f"Found {len(boxes)} poses, expected {len(angles)}.")
    poses = [cut(sheet, b) for b in boxes]
    scale = BODY_H / poses[0].height
    small = []
    for p in poses:
        fx = feet_center(p) * scale
        im = pixelize(prep(p), width=max(1, round(p.width * scale)),
                      height=max(1, round(p.height * scale)), ramps=RAMPS, max_colors=MAX_COLORS)
        pad = Image.new("RGBA", (im.width + 2, im.height + 2), (0, 0, 0, 0))
        pad.alpha_composite(im, (1, 1))
        small.append((darken_skin(add_outline(pad, OUTLINE), BODY_H + 2), fx + 1))
    # shared canvas: feet lined up
    left = max(round(fx) for _, fx in small)
    right = max(im.width - round(fx) for im, fx in small)
    h = max(im.height for im, _ in small)
    frames = []
    for im, fx in small:
        c = Image.new("RGBA", (left + right, h), (0, 0, 0, 0))
        c.alpha_composite(im, (left - round(fx), h - im.height))
        frames.append(c)
    return dict(zip(angles, frames)), left


FEET_X = None


if __name__ == "__main__":
    frames, FEET_X = build()
    for ang, im in frames.items():
        im.save(OUT / f"hunter_aim_{ang}.png")
    print(f"Saved out/hunter_aim_*.png ({im.width}x{im.height}), feet at x={FEET_X}")
