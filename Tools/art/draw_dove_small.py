"""
Smaller mourning dove for Dove Hunt (about 75% of draw_dove.py: 17x9 instead of 22x12),
redrawn by hand so it stays crisp at scale 1 (no uneven pixels from scaling in Unity).
Same colors and variants as draw_dove.py.

Output: Tools/art/out/dove_small_<variant>_<frame>.png  and  preview/dove_small_compare.png
Run:    python Tools/art/draw_dove_small.py
"""
from pathlib import Path

from PIL import Image

import draw_dove as big

OUT = Path(__file__).with_name("out")
PREVIEW = Path(__file__).with_name("preview")
W, H = 17, 9

BODY = """
.................
...........mM....
..........MlEK...
........MMLMm....
......TMMGMBm....
.....BGMMMbbm....
......MMbbmm.....
.......mmmm......
.................
"""

WING_MID = """
.................
.................
.................
.................
....LM...........
..lMMB......mM...
.mBgBMgg...gBmMm.
gSSSS..........Mm
NS............SNm
"""

WING_UP = """
N...............N
gS.............SN
.gSM..........SMm
..gMMLM......SMMm
...SMMLMM...mMMm.
....SMMBM..mMMm..
.................
.................
.................
"""

WING_DOWN = """
.................
.................
.................
.................
.................
.....BM.....mM...
....SMMM...SMMm..
...SMMg.....SMMm.
..KS.........SSN.
"""


def parse(art, variant):
    rows = art.strip("\n").split("\n")
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            if ch != ".":
                c = big.VARIANTS[variant].get(ch)
                img.putpixel((x, y), (*(big.hex_to_rgb(c) if c else big.RGB[ch]), 255))
    return img


def frame(wing, variant, eye="E"):
    img = parse(BODY.replace("E", eye), variant)
    img.alpha_composite(parse(wing, variant))
    return img


def build(variant="male"):
    return {
        "up": frame(WING_UP, variant),
        "mid": frame(WING_MID, variant),
        "down": frame(WING_DOWN, variant),
        "limp": frame(WING_MID, variant, eye="m").transpose(Image.Transpose.FLIP_TOP_BOTTOM),
    }

# ---- limp fall frames: wings folded, and a loose wing flopping up or down in the wind ----
FOLDED = """
.................
.................
..........mM.....
.........MlEK....
...TMMMMMLMm.....
.STMMMMMBbm......
SNSgMMbbmm.......
.................
.................
"""

FLOP_UP = """
.................
...gS............
....gMM.....mM...
.....SMM...MlEK..
...TMMMMMMLMm....
.STMMMMMBbm......
SNSgMMbbmm.......
.................
.................
"""

FLOP_DOWN = """
.................
.................
..........mM.....
.........MlEK....
...TMMMMMLMm.....
.STMMMBMBbm......
SNSgMMMbmm.......
.....SMMg........
......gS.........
"""


def fall_frames(variant="male"):
    shut = lambda art: parse(art.replace("E", "m"), variant)     # eye closed
    return {"fold": shut(FOLDED), "flopup": shut(FLOP_UP), "flopdown": shut(FLOP_DOWN)}


def unity_scaled(img, s=0.75):
    """What Unity's Pixel Perfect Camera does to a sprite at scale s: point-sample onto the art grid."""
    w, h = round(img.width * s), round(img.height * s)
    out = Image.new("RGBA", (w, h))
    for y in range(h):
        for x in range(w):
            out.putpixel((x, y), img.getpixel((min(img.width - 1, int((x + 0.5) / s)),
                                               min(img.height - 1, int((y + 0.5) / s)))))
    return out


if __name__ == "__main__":
    for v in big.VARIANTS:
        for name, img in build(v).items():
            img.save(OUT / f"dove_small_{v}_{name}.png")
        for name, img in fall_frames(v).items():
            img.save(OUT / f"dove_small_{v}_{name}.png")
    # compare sheet: rows = now (22x12 at 1x), Unity at 0.75, new 17x9; columns = male up/mid/down/limp
    Z, gap = 10, 14
    frames = ["up", "mid", "down", "limp"]
    rows = [("22x12 (before)", big.build("male")),
            ("22x12 at 0.75 in Unity (now)", {k: unity_scaled(v) for k, v in big.build("male").items()}),
            ("new 17x9 at 1x", build("male"))]
    sheet = Image.new("RGBA", (len(frames) * (22 * Z + gap) + gap, len(rows) * (12 * Z + gap) + gap), (140, 160, 190, 255))
    for r, (_, imgs) in enumerate(rows):
        for c, f in enumerate(frames):
            im = imgs[f].resize((imgs[f].width * Z, imgs[f].height * Z), Image.NEAREST)
            sheet.alpha_composite(im, (gap + c * (22 * Z + gap), gap + r * (12 * Z + gap)))
    sheet.save(PREVIEW / "dove_small_compare.png")
    # all three variants, new size
    v_sheet = Image.new("RGBA", (4 * (17 * Z + gap) + gap, 3 * (9 * Z + gap) + gap), (140, 160, 190, 255))
    for r, v in enumerate(big.VARIANTS):
        for c, f in enumerate(frames):
            im = build(v)[f]
            v_sheet.alpha_composite(im.resize((17 * Z, 9 * Z), Image.NEAREST), (gap + c * (17 * Z + gap), gap + r * (9 * Z + gap)))
    v_sheet.save(PREVIEW / "dove_small_variants.png")
    print("saved")
