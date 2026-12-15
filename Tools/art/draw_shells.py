"""
Dove Hunt shotgun shells:
  shell_casing.png     ejected casing that spins and falls (world sprite)
  shell_hud.png        HUD chamber shell, loaded
  shell_hud_empty.png  HUD chamber shell, spent (ghost)

Output: Tools/art/out/  (palette colors only)
Run:    python Tools/art/draw_shells.py
"""
from pathlib import Path

from PIL import Image

from pixelize import hex_to_rgb

OUT = Path(__file__).with_name("out")
OUT.mkdir(exist_ok=True)

COLORS = {
    "O": "#252030",                                  # outline (ink)
    "R": "#c8322c", "r": "#8a1a1e", "h": "#ef6a5a",  # red hull
    "B": "#dfb24e", "b": "#c29632", "Y": "#f3d47a",  # brass head (straw)
    "G": "#5e5866", "g": "#3d3846",                  # ghost (ink)
}

# 2 x 4, open end up. Tiny on purpose: about real size next to the hunter.
CASING = """
rR
hR
hR
YB
"""

# 7 x 13, crimp on top, brass head at the bottom, rim sticks out 1 px for one row only (2 rows was too much)
HUD = """
..OOO..
.OrrrO.
.OhRrO.
.OhRrO.
.OhRrO.
.OhRrO.
.OhRrO.
.OhRrO.
.OhRrO.
.OYBbO.
.OYBbO.
OYBBbbO
.OOOOO.
"""


def parse(art, remap=None):
    rows = art.strip("\n").split("\n")
    img = Image.new("RGBA", (max(map(len, rows)), len(rows)), (0, 0, 0, 0))
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            if ch == ".":
                continue
            if remap:
                ch = remap(ch)
            img.putpixel((x, y), (*hex_to_rgb(COLORS[ch]), 255))
    return img


def build():
    casing = parse(CASING)
    hud = parse(HUD)
    # ghost: same shape, flat gray, darker outline
    empty = parse(HUD, remap=lambda c: "g" if c == "O" else "G")
    return casing, hud, empty


if __name__ == "__main__":
    for name, img in zip(("shell_casing", "shell_hud", "shell_hud_empty"), build()):
        path = OUT / f"{name}.png"
        img.save(path)
        print(f"Saved {path}  {img.size}")
