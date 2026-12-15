"""
Mourning dove for Dove Hunt, facing right (DoveController flips it with flipX).
Frames share one canvas so the body never jumps between them:
  dove_up.png, dove_mid.png, dove_down.png   wing-flap cycle
  dove_limp.png                              hit: belly up, wings loose, eye shut
Shape and colors follow the original dove4.png (wings spread, mauve and slate).

Output: Tools/art/out/dove_*.png  (palette colors only)
Run:    python Tools/art/draw_dove.py
"""
from pathlib import Path

from PIL import Image

from pixelize import hex_to_rgb

OUT = Path(__file__).with_name("out")
OUT.mkdir(exist_ok=True)

# Every color is from palette.json (bark, dawn, ink, night ramps).
# Look follows the source dove4.png: warm mauve/rose, slate-blue trailing feathers.
COLORS = {
    "M": "#a56a6a", "m": "#6a4a5e",    # mauve body and wings (dawn)
    "L": "#d08e72", "l": "#f0be8c",    # rose, highlight (dawn)
    "T": "#c99a6e",                    # tan back (bark)
    "B": "#7e4e32", "b": "#5c3522",    # brown coverts (bark)
    "G": "#8a8490", "g": "#5e5866",    # gray (ink)
    "S": "#3d3846", "K": "#252030",    # slate trailing feathers, beak (ink)
    "N": "#5e6596",                    # blue-gray wing tips (night)
    "E": "#0e0c16",                    # eye
}
RGB = {k: hex_to_rgb(v) for k, v in COLORS.items()}

# Color variants (real mourning dove differences). Only changed letters listed.
VARIANTS = {
    "male": {},                                            # rosy, as above
    "female": {"M": "#a46c48", "L": "#c99a6e", "m": "#5c3522",
               "T": "#a46c48"},                           # browner, plainer
    "juvenile": {"M": "#7e4e32", "L": "#a46c48", "m": "#5c3522",
                 "T": "#c99a6e", "G": "#c2bcb6", "B": "#a46c48"},  # dull, pale scaly flecks
}

W, H = 22, 12

# Body (head upper right, facing right). Same in every flight frame.
BODY = """
......................
......................
..............mM......
.............MlEK.....
...........MMLMm......
........TMMGMMBm......
.......BGMMMMbbbm.....
........MMMbbbmm......
.........mmmmm........
......................
......................
......................
"""

# Wings spread in a shallow arch, like the source art
WING_MID = """
......................
......................
......................
......................
......................
......LM..............
....lMMB.........M....
...MBgBM.......mMMm...
..mSSSMMggg.SSgBmMMm..
.gKSSSSg.......gSSmMm.
gNS...............SNmN
......................
"""

# Wings raised in a V
WING_UP = """
.N...................N
.gS.................SN
.gSM...............SMm
..gMM.............SMMm
...gMMLM.........SMMm.
....SMMLMM.....mMMMm..
.....SMMBM....mMMm....
......................
......................
......................
......................
......................
"""

# Wings swept down
WING_DOWN = """
......................
......................
......................
......................
......................
......................
......................
.......BM......mM.....
......SMMM....SMMm....
.....SMMg......SMMm...
....SMg.........SMMm..
...KS............SSN..
"""


def parse(art, variant="male"):
    rows = art.strip("\n").split("\n")
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            if ch != ".":
                c = VARIANTS[variant].get(ch)
                img.putpixel((x, y), (*(hex_to_rgb(c) if c else RGB[ch]), 255))
    return img


def frame(wing, eye="E", variant="male"):
    img = parse(BODY.replace("E", eye), variant)
    img.alpha_composite(parse(wing, variant))
    return img


def limp(variant="male"):
    """Hit: rolled belly-up with wings loose, eye shut."""
    img = frame(WING_MID, eye="m", variant=variant)
    return img.transpose(Image.Transpose.FLIP_TOP_BOTTOM)


def build(variant="male"):
    return {
        "up": frame(WING_UP, variant=variant),
        "mid": frame(WING_MID, variant=variant),
        "down": frame(WING_DOWN, variant=variant),
        "limp": limp(variant),
    }


if __name__ == "__main__":
    for v in VARIANTS:
      for name, img in build(v).items():
        path = OUT / f"dove_{v}_{name}.png"
        img.save(path)
        print(f"Saved {path}  {img.size}")
