"""
Pocket Gopher Dig: copy approved character sprites from Tools/art/out into the Unity project.

Writes Assets/Games/PocketGopher/Sprites/<name>.png with import settings like the other games
(Single sprite, PPU 18, Point filter, no compression). Keeps an existing .meta's guid so links
in the scene don't break when a sprite is redrawn.

Pivot: middle of the width, and 7 pixels up from the bottom edge. The board's tunnels are 14 tall,
so every character's feet (or belly) sit on the tunnel floor no matter how tall the pose is.

Run:  python Tools/art/export_gopher_art.py
"""
import re
import uuid
from pathlib import Path

from PIL import Image

HERE = Path(__file__).parent
DEST = HERE.parent.parent / "Assets" / "Games" / "PocketGopher" / "Sprites"
TEMPLATE = DEST / "gopher_sky_1_predawn.png.meta"
FLOOR = 7            # pixels from the sprite's bottom edge to the tunnel center

SPRITES = ["gopher_walk", "gopher_walk_0", "gopher_walk_1", "gopher_walk_2", "gopher_walk_3", "gopher_dig", "gopher_kick",
           "snake_slither_a", "snake_slither_b", "snake_strike",
           "ant_walk_a", "ant_walk_b", "ant_sting",
           "prop_rock_a", "prop_rock_b", "prop_rock_c", "prop_tuber",
           "prop_sand_dollar", "prop_scallop", "prop_shark_tooth", "prop_sea_urchin", "gopher_life"]
# rocks, fossils and the life icon: pivot in the middle; tuber: bottom middle (it sits on the surface)
CENTERED = {"prop_rock_a", "prop_rock_b", "prop_rock_c", "prop_sand_dollar", "prop_scallop",
            "prop_shark_tooth", "prop_sea_urchin", "gopher_life"}
# ant pairs: pivot on the front ant (it's where the enemy really is; the back ant trails behind)
PIVOT_X = {"ant_walk_a": 26, "ant_walk_b": 26, "ant_sting": 24}


def write_meta(png, pivot):
    tpl = TEMPLATE.read_text()
    meta = png.with_name(png.name + ".meta")
    guid = re.search(r"^guid: (\w+)", meta.read_text(), re.M).group(1) if meta.exists() else uuid.uuid4().hex
    t = re.sub(r"^guid: \w+", f"guid: {guid}", tpl, flags=re.M)
    t = t.replace("  alignment: 0\n  spritePivot: {x: 0.5, y: 0.5}",
                  f"  alignment: 9\n  spritePivot: {{x: {pivot[0]:.5f}, y: {pivot[1]:.5f}}}")
    meta.write_text(t, newline="\n")
    return guid


if __name__ == "__main__":
    DEST.mkdir(parents=True, exist_ok=True)
    for name in SPRITES:
        img = Image.open(HERE / "out" / f"{name}.png")
        img.save(DEST / f"{name}.png")
        w, h = img.size
        py = h // 2 if name in CENTERED else 0 if name == "prop_tuber" else FLOOR
        pivot = (PIVOT_X.get(name, w // 2) / w, py / h)            # whole-pixel pivot keeps it crisp
        print(name, img.size, write_meta(DEST / f"{name}.png", pivot))
