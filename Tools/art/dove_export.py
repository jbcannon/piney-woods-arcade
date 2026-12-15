"""
Dove Hunt: export finished art into the Unity project.

Writes to Assets/Games/DoveHunt/Sprites/Pixel/. New file names, so the old art stays
in place until it is swapped in the Inspector.

Step 1 (now): the 5 backgrounds, 320x180 = exactly the camera view at PPU 18.
  Baked in (they never move): raised horizon, far power line (no doves), far live
  blooms, dead plants with the 3 painted sunflowers. Each phase gets its own tint.
Run:  python Tools/art/dove_export.py
"""
from pathlib import Path

HERE = Path(__file__).parent
DEST = HERE.parent.parent / "Assets" / "Games" / "DoveHunt" / "Sprites" / "Pixel"


def backgrounds():
    import dove_bg
    import dove_field as fld
    from dove_preview import phase_tints, BG_NAMES
    bgs = list(dove_bg.build().values())
    tints = phase_tints(bgs)
    line = fld.power_line()
    extras = (fld.far_live(), fld.bg_dead())
    out = {}
    for name, bg, t in zip(BG_NAMES, bgs, tints):
        img = fld.compose_simple(bg, tint=t, line=line, fg=[], extras=extras)
        out[f"dove_bg_{name.split('_', 1)[1]}"] = img.convert("RGB")
    return out


def foreground_plants():
    """The dead sunflowers in front of the hunter, on a transparent 320x180 layer
    (place at 0,0 like the backgrounds, sorted in front of the Player)."""
    from PIL import Image
    import dove_field as fld
    layer = Image.new("RGBA", (fld.W, fld.H), (0, 0, 0, 0))
    for img, x, yb in fld.foreground():
        layer.alpha_composite(img, (x - img.width // 2, yb - img.height))
    return {"dove_fg_plants": layer}


# Hunter sprites and their pivots (0-1, from bottom-left), set in the .meta files:
#   body: feet (bottom center). walk frames: same feet spot as the standing body.
#   arms_gun: the shoulder, so the Gun object rotates around it.
HUNTER = {
    "hunter_body": ("hunter_gpt_body.png", (0.5, 0.0)),
    "hunter_arms_gun": ("hunter_gpt_arms_gun.png", (3.5 / 34, 6.5 / 11)),
    **{f"hunter_walk_{i}": (f"hunter_walk_{i}.png", (12.5 / 23, 1 / 53)) for i in range(8)},
}


def hunter():
    from PIL import Image
    return {name: Image.open(HERE / "out" / src) for name, (src, _) in HUNTER.items()}


def write_meta(png, pivot):
    """Sprite import settings: Single, PPU 18, Point, no compression, custom pivot.
    Keeps the guid if the meta already exists (so scene links don't break)."""
    import re
    import uuid
    tpl = (DEST / "dove_bg_1_predawn.png.meta").read_text()
    meta = png.with_name(png.name + ".meta")
    guid = re.search(r"^guid: (\w+)", meta.read_text(), re.M).group(1) if meta.exists() else uuid.uuid4().hex
    t = re.sub(r"^guid: \w+", f"guid: {guid}", tpl, flags=re.M)
    t = t.replace("  alignment: 0\n  spritePivot: {x: 0.5, y: 0.5}",
                  f"  alignment: 9\n  spritePivot: {{x: {pivot[0]:.5f}, y: {pivot[1]:.5f}}}")
    meta.write_text(t, newline="\n")
    return guid


if __name__ == "__main__":
    DEST.mkdir(parents=True, exist_ok=True)
    for name, img in {**backgrounds(), **foreground_plants(), **hunter()}.items():
        img.save(DEST / f"{name}.png")
        print(f"Saved {DEST / name}.png {img.size}")
    for name, (_, pivot) in HUNTER.items():
        print(name, write_meta(DEST / f"{name}.png", pivot))
