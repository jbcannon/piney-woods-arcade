"""
Far tree line of open longleaf pine woodland for the Dove Hunt background.
Tall straight trunks, crowns only near the top (clumpy tufts on short limbs),
lots of sky between trees. Drawn in pine/bark colors; dove_field hazes and tints it.

Run:  python Tools/art/dove_pines.py   (writes preview/dove_pines.png)
"""
import random
from pathlib import Path

import numpy as np
from PIL import Image

from pixelize import hex_to_rgb

W, H = 320, 180
BASE_Y = 121          # trunk bases (hidden behind the field band)
TRUNK = hex_to_rgb("#3a2014")
NEEDLE = [hex_to_rgb(c) for c in ("#0f2116", "#1b3822", "#2b5230")]   # dark, mid, light (lit top)


def blob(img, cx, cy, rx, ry, rng):
    """One needle tuft: a rough oval, lit on top, ragged edge."""
    px = img.load()
    for y in range(cy - ry, cy + ry + 1):
        for x in range(cx - rx, cx + rx + 1):
            if not (0 <= x < W and 0 <= y < H):
                continue
            d = ((x - cx) / (rx + 0.5)) ** 2 + ((y - cy) / (ry + 0.5)) ** 2
            if d > 1 or (d > 0.6 and rng.random() < 0.35):
                continue
            px[x, y] = (*NEEDLE[1 if y < cy else 0], 255)


def pine(img, x, height, rng):
    px = img.load()
    top = BASE_Y - height
    thick = height > 46
    for y in range(top + 2, BASE_Y + 1):
        px[x, y] = (*TRUNK, 255)
        if thick and y > top + height // 3 and x + 1 < W:
            px[x + 1, y] = (*TRUNK, 255)
    # crown: top ~third of the tree, a few tufts on short limbs, sometimes flat-topped (old trees)
    crown = max(8, int(height * rng.uniform(0.25, 0.38)))
    n = rng.randint(4, 6)
    for i in range(n):
        y = top + 2 + int(crown * i / n) + rng.randint(-1, 1)
        side = rng.choice((-1, 1))
        reach = rng.randint(1, 4) if i else 0
        for k in range(1, reach + 1):                     # limb
            if 0 <= x + side * k < W:
                px[x + side * k, y + (k > 2)] = (*TRUNK, 255)
        blob(img, x + side * reach, y, rng.randint(3, 5), rng.randint(1, 3), rng)


def tree_line(seed=4, heights=(28, 46), gaps=(4, 11), base=BASE_Y, start=0):
    rng = random.Random(seed)
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    x = rng.randint(2, 8)
    while x < W - 2:
        if x >= start:                                     # whole trees only, never sliced
            pine(img, x, rng.randint(*heights) - (BASE_Y - base), rng)
        x += rng.randint(*gaps)                            # open woodland: uneven gaps, crowns sometimes touch
    return img


def midstory(seed=11, top=108):
    """Low scrub between the trunks (young oaks, gallberry): a ragged band of small rounded clumps."""
    rng = random.Random(seed)
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    x = 0
    while x < W:
        cy = rng.randint(top, top + 6)
        blob(img, x, cy, rng.randint(2, 5), rng.randint(2, 4), rng)
        x += rng.randint(2, 7)
    px = img.load()
    for y in range(top + 6, BASE_Y + 1):                    # fill below the clumps solid
        for x in range(W):
            px[x, y] = (*NEEDLE[0], 255)
    return img


OPENING = 62          # no woods left of this x: an opening behind the 3 big painted sunflowers


def open_left(img, edge, seed):
    """Clear everything left of a ragged edge near x = edge."""
    rng = random.Random(seed)
    a = np.asarray(img).copy()
    for y in range(H):
        a[y, :max(0, edge + rng.randint(-2, 2)), 3] = 0
    return Image.fromarray(a, "RGBA")


def woods():
    """Layers back to front with how much each fades into the sky: far pines, near pines, midstory."""
    return [(tree_line(seed=9, heights=(24, 36), gaps=(3, 8), start=OPENING - 4), 0.8),
            (tree_line(start=OPENING), 0.62),
            (open_left(midstory(), OPENING + 4, 3), 0.55)]


if __name__ == "__main__":
    img = tree_line()
    bg = Image.new("RGBA", (W, H), (240, 230, 160, 255))
    bg.alpha_composite(img)
    out = Path(__file__).with_name("preview") / "dove_pines.png"
    bg.resize((W * 3, H * 3), Image.Resampling.NEAREST).save(out)
    print(out)
