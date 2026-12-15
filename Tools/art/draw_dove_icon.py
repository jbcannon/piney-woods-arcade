"""
Dove Hunt HUD kill-counter icon, made from the flying dove sprite (draw_dove.py),
so it matches the birds in the game.

Output: out/dove_icon.png  (24x14: the wings-down "mid" frame at native size + 1px outline, picked by Jeff)
Run:    python Tools/art/draw_dove_icon.py
"""
from pathlib import Path

from PIL import Image

import draw_dove as dv
from pixelize import add_outline, hex_to_rgb

OUT = Path(__file__).with_name("out")
OUTLINE = hex_to_rgb("#252030")      # same ink outline as the HUD shells


def build(frame="mid"):
    img = dv.build("male")[frame]
    pad = Image.new("RGBA", (img.width + 2, img.height + 2), (0, 0, 0, 0))
    pad.alpha_composite(img, (1, 1))
    return add_outline(pad, OUTLINE)


if __name__ == "__main__":
    im = build()
    im.save(OUT / "dove_icon.png")
    print(f"Saved out/dove_icon.png {im.size}")
