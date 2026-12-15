"""
Converts the ChatGPT turtle (source/turtle_gpt.png, magenta background) into
a palette sprite with a 1px outline.

Output: out/turtle_gpt_<width>.png
Run:    python Tools/art/convert_turtle.py
"""
from pathlib import Path

import numpy as np
from PIL import Image, ImageEnhance

from pixelize import pixelize, add_outline, hex_to_rgb

HERE = Path(__file__).parent
RAMPS = ["ink", "sage", "pine", "bark", "straw"]
OUTLINE = hex_to_rgb("#0e0c16")


def remove_magenta(img):
    a = np.asarray(img.convert("RGBA")).astype(int)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    key = (r > 180) & (b > 180) & (g < 110)            # the magenta background
    fringe = ((r + b) / 2 - g > 110) & ~key            # pink blended edges
    a[..., 3] = np.where(key | fringe, 0, 255)
    out = Image.fromarray(a.astype(np.uint8), "RGBA")
    return out.crop(out.getbbox())


def convert(width):
    src = remove_magenta(Image.open(HERE / "source" / "turtle_gpt.png"))
    rgb = ImageEnhance.Contrast(src.convert("RGB")).enhance(1.15)
    rgb = ImageEnhance.Color(rgb).enhance(0.85)
    src2 = rgb.convert("RGBA")
    src2.putalpha(src.getchannel("A"))
    im = pixelize(src2, width - 2, ramps=RAMPS, max_colors=16)
    pad = Image.new("RGBA", (im.width + 2, im.height + 2), (0, 0, 0, 0))
    pad.alpha_composite(im, (1, 1))
    return add_outline(pad, OUTLINE)


if __name__ == "__main__":
    for w in (64, 72, 80):
        im = convert(w)
        im.save(HERE / "out" / f"turtle_gpt_{w}.png")
        print(f"Saved out/turtle_gpt_{w}.png ({im.width}x{im.height})")
