"""
Puts the softened Diamondback art into the Unity project (run once).

  - snake pieces, animals, hawk, wiregrass: soft outlines (soften_outlines.py)
  - burrow: the bigger 42x26 one, softened, pivot on the hole's center
  - db_hole_{adult,young}_{right,up,left,down}.png: the body piece on the burrow's cell while
    the snake is half in, folding down into the hole (preview_db_burrow_snake.py).
    The direction is the side of the burrow the body is on.

Files already done are listed in out/db_softened.txt and skipped, so nothing is softened twice.
Run:  python Tools/art/export_db_soft.py
"""
import re
import uuid
from pathlib import Path

import numpy as np
from PIL import Image

import draw_diamondback as snake
import preview_db_burrow_snake as pv
import process_db_burrow as pb
import soften_outlines as so

HERE = Path(__file__).parent
SPR = HERE.parent.parent / "Assets" / "Games" / "Diamondback" / "Sprites"
DONE = HERE / "out" / "db_softened.txt"
SNAKE = ["db_straight", "db_corner", "db_bulge_straight", "db_bulge_corner", "db_head_0", "db_head_1", "db_head_2",
         "db_tail_0", "db_tail_1", "db_young_straight", "db_young_corner", "db_young_head_0", "db_young_head_1",
         "db_young_head_2", "db_young_tail_0", "db_young_tail_1"]
ANIMALS = ["rat_", "rabbit_", "squirrel_", "quail_", "hawk_0", "hawk_1"]
META = SPR / "db_straight.png.meta"


def new_meta(png, pivot=(0.5, 0.5)):
    m = META.read_text()
    m = re.sub(r"guid: \w+", "guid: " + uuid.uuid4().hex, m, count=1)
    m = re.sub(r"spritePivot: \{x: [\d.]+, y: [\d.]+\}", f"spritePivot: {{x: {pivot[0]:.5f}, y: {pivot[1]:.5f}}}", m)
    Path(str(png) + ".meta").write_text(m)


def set_pivot(png, pivot):
    meta = Path(str(png) + ".meta")
    m = meta.read_text()
    m = re.sub(r"spritePivot: \{x: [\d.]+, y: [\d.]+\}", f"spritePivot: {{x: {pivot[0]:.5f}, y: {pivot[1]:.5f}}}", m)
    meta.write_text(m)


if __name__ == "__main__":
    done = set(DONE.read_text().split()) if DONE.exists() else set()
    soft = {}

    # snake: from the drawing script, so these are always the clean originals
    art = snake.save_all()
    for k in SNAKE:
        soft[k] = so.soften(art[k], tile=True)
        if k not in done:
            soft[k].save(SPR / (k + ".png"))
            done.add(k)

    # animals, hawk and grass: what's in the project now
    files = [f for f in SPR.glob("db_*.png") if any(f.stem.startswith("db_" + a) for a in ANIMALS)]
    files += list((SPR / "Ground").glob("db_wiregrass_*.png"))
    for f in sorted(files):
        if f.stem not in done:
            so.soften(Image.open(f).convert("RGBA")).save(f)
            done.add(f.stem)

    # the bigger burrow, pivot on the hole's center
    bur, _ = pb.burrow()
    hole = so.hole_mask(bur)
    bur = so.soften(bur, keep=hole)
    hy, hx = np.where(hole)
    px, py = int(round(hx.mean())), bur.height - int(round(hy.mean()))
    bur.save(SPR / "Ground" / "db_burrow_tortoise.png")
    set_pivot(SPR / "Ground" / "db_burrow_tortoise.png", (px / bur.width, py / bur.height))
    pv.BUR_PIVOT = (px, py)
    print("burrow", bur.size, "pivot", (px, py))

    # the fold pieces
    C, b = pv.C, 3
    sides = {"right": (4, 3), "up": (3, 2), "left": (2, 3), "down": (3, 4)}   # preview y runs down
    for age, key in (("adult", "db_straight"), ("young", "db_young_straight")):
        sp = dict(soft)
        sp["db_straight"] = soft[key]
        for name, cell in sides.items():
            g = pv.panel(None, [], bur, hole, sp, [cell], name, bake=True)
            a = np.asarray(g)
            piece = g.crop((b * C, b * C, b * C + C, b * C + C))
            # nothing may change outside the burrow's cell (the game draws the next piece itself)
            plain = np.asarray(pv.rot(soft[key], 0 if cell[1] == 3 else 90))
            nb = a[cell[1] * C:cell[1] * C + C, cell[0] * C:cell[0] * C + C]
            spill = int((nb != plain).any(2).sum())
            out = SPR / f"db_hole_{age}_{name}.png"
            fresh = not out.exists()
            piece.save(out)
            if fresh:
                new_meta(out)
            print(out.name, "spill outside the cell:", spill)

    DONE.write_text("\n".join(sorted(done)) + "\n")
    print(len(done), "files softened")
