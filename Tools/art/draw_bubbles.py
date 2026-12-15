"""
Turtle Drift bubble puff sprites: 3 sizes in one sheet (7x7 cells, left to right
small, medium, big). Light rim, bright highlight top-left (light from above),
see-through middle.

Output: out/bubbles_sheet.png (21x7) and preview/13_bubbles.png
Run:  python Tools/art/draw_bubbles.py
"""
from pathlib import Path

from PIL import Image

from pixelize import hex_to_rgb

HERE = Path(__file__).parent
CELL = 7

RIM = hex_to_rgb("#8e97bd") + (255,)
HI = hex_to_rgb("#e9f4ff") + (255,)
MID = hex_to_rgb("#3e79dd") + (90,)    # faint, see-through inside
# r = rim, h = highlight, m = inside, . = empty
SHAPES = [
    ["hr",
     "rr"],
    [".rrr.",
     "rhmmr",
     "rmmmr",
     "rmmmr",
     ".rrr."],
    ["..rrr..",
     ".rhhmr.",
     "rhmmmmr",
     "rmmmmmr",
     "rmmmmmr",
     ".rmmmr.",
     "..rrr.."],
]
COLORS = {"r": RIM, "h": HI, "m": MID}


def draw():
    sheet = Image.new("RGBA", (CELL * len(SHAPES), CELL), (0, 0, 0, 0))
    for i, rows in enumerate(SHAPES):
        size = len(rows)
        ox = i * CELL + (CELL - size) // 2
        oy = (CELL - size) // 2
        for y, row in enumerate(rows):
            for x, ch in enumerate(row):
                if ch in COLORS:
                    sheet.putpixel((ox + x, oy + y), COLORS[ch])
    return sheet


if __name__ == "__main__":
    sheet = draw()
    (HERE / "out").mkdir(exist_ok=True)
    sheet.save(HERE / "out" / "bubbles_sheet.png")
    bg = Image.new("RGBA", sheet.size, hex_to_rgb("#185b99") + (255,))
    bg.alpha_composite(sheet)
    bg.resize((sheet.width * 16, sheet.height * 16), Image.NEAREST).save(HERE / "preview" / "13_bubbles.png")
    print("Saved out/bubbles_sheet.png and preview/13_bubbles.png")
