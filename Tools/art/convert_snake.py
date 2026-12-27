"""
Pocket Gopher Dig: pine snake sprites from the Grok sheet (prompt G4 in gopher_gpt_prompts.txt).

Input:  incoming/pine_snake_raw.png  (3 poses left to right on magenta: slither A, slither B, strike)
Same method as convert_gopher.py: remove magenta, cut into poses, smooth, shrink all poses by the
same amount (set by slither A's length), the snake's own few colors, then small hand touch-ups.
Output: out/snake_slither_a.png, out/snake_slither_b.png, out/snake_strike.png
Preview: preview/snake_sprites.png (game size at 6x, plus how they sit in a tunnel)

Run:  python Tools/art/convert_snake.py [length]     (length of slither A in art pixels)
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image

import convert_gopher as cg

HERE = Path(__file__).parent
SRC = HERE / "incoming" / "pine_snake_raw.png"
OUT = HERE / "out"
PREVIEW = HERE / "preview"
NAMES = ["slither_a", "slither_b", "strike"]
LENGTH = int(sys.argv[1]) if len(sys.argv) > 1 else 30     # art pixels; the gopher is 22

TONGUE = (200, 40, 40)
EYE = (20, 14, 12)
# put back what blurs away at game size: slither A's eye, and the flicking tongue on A and B
TOUCHUPS = {
    "slither_a": {EYE: [(25, 1)], TONGUE: [(29, 3)]},
    "slither_b": {TONGUE: [(27, 2)]},
}


def convert():
    sheet = cg.remove_magenta(Image.open(SRC))
    pieces = cg.split_pieces(sheet, min_gap=4)              # tongue A nearly touches tail B
    assert len(pieces) == 3, f"expected 3 poses, found {len(pieces)}"
    scale = LENGTH / pieces[0].width
    OUT.mkdir(exist_ok=True)
    sprites = {}
    for name, piece in zip(NAMES, pieces):
        w, h = max(1, round(piece.width * scale)), max(1, round(piece.height * scale))
        small = cg.shrink(cg.prep(piece), w, h)
        a = np.asarray(small).copy()
        for color, spots in TOUCHUPS.get(name, {}).items():
            for x, y in spots:
                a[y, x] = (*color, 255)
        small = Image.fromarray(a, "RGBA")
        small.save(OUT / f"snake_{name}.png")
        sprites[name] = small
        print(name, small.size)
    return sprites


def preview(sprites):
    pad = 4
    w = sum(s.width for s in sprites.values()) + pad * 4
    h = max(s.height for s in sprites.values())
    sheet = Image.new("RGBA", (w, h + pad * 2 + 30), (*cg.SAND, 255))
    sheet.paste((255, 0, 255, 255), (0, 0, w, h + pad * 2))
    sheet.paste((*cg.TUNNEL, 255), (0, h + pad * 2 + 8, w, h + pad * 2 + 22))
    x = pad
    for s in sprites.values():
        sheet.alpha_composite(s, (x, pad + h - s.height))
        sheet.alpha_composite(s, (x, h + pad * 2 + 22 - s.height))
        x += s.width + pad
    out = PREVIEW / "snake_sprites.png"
    sheet.resize((sheet.width * 6, sheet.height * 6), Image.Resampling.NEAREST).save(out)
    print(out)


if __name__ == "__main__":
    preview(convert())
