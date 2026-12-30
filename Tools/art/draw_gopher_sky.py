"""
Pocket Gopher Dig: the strip of sky and longleaf woods above the soil, one per time of day.

Reuses Dove Hunt so the games feel like one place:
  - sky colors: the banded skies from the 5 finished Dove Hunt backgrounds (predawn -> morning),
    squeezed into the short strip above the board
  - pines: dove_pines.pine(), the same longleaf trees, in irregular clumps with openings,
    plus patches of midstory, hazed into the sky color like Dove Hunt does
  - no sunflower field: short, fine wiregrass all along the surface instead

Each image is 320x180 = the whole camera view (PPU 18), so it sits at 0,0 behind the board.
Only the top 36 rows show (HUD strip + surface row); the rest is hidden by the soil.

Run:  python Tools/art/draw_gopher_sky.py           -> preview/gopher_sky.png (for review)
      python Tools/art/draw_gopher_sky.py export    -> Assets/Games/PocketGopher/Sprites/
"""
import random
import sys
from pathlib import Path

import numpy as np
from PIL import Image

import dove_pines
from sky_dither import flat, soft_bands

HERE = Path(__file__).parent
ROOT = HERE.parent.parent
DOVE = ROOT / "Assets" / "Games" / "DoveHunt" / "Sprites" / "Pixel"
DEST = ROOT / "Assets" / "Games" / "PocketGopher" / "Sprites"

W, H = 320, 180
GROUND = 36            # rows from the top to the grass line (HUD 20 + surface row 16)
DOVE_SKY_ROWS = 72     # rows of pure sky at the top of the Dove Hunt backgrounds
PHASES = ["1_predawn", "2_nautical", "3_dawn", "4_golden", "5_morning"]

GRASS = [(66, 92, 40), (96, 128, 56), (150, 150, 74), (186, 170, 96)]   # dark blade, blade, tip, dry tip
SAND = (150, 132, 108)


def sky(phase):
    """Dove Hunt's sky bands, squeezed (nearest, so bands stay flat) into the strip."""
    bg = Image.open(DOVE / f"dove_bg_{phase}.png").convert("RGB")
    # flatten first (the finished backgrounds are dithered), squeeze, then dither at this size
    band = soft_bands(flat(bg.crop((0, 0, W, DOVE_SKY_ROWS))).resize((W, GROUND), Image.Resampling.NEAREST))
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    img.paste(band.convert("RGBA"), (0, 0))
    return img


def tint_for(phase):
    """How dark/colored things on the ground look in this light: the background's average
    color relative to morning (same idea as Dove Hunt's phase_tints)."""
    def avg(p):
        return np.asarray(Image.open(DOVE / f"dove_bg_{p}.png").convert("RGB"), float).reshape(-1, 3).mean(0)
    t = 1 - 0.75 * (1 - np.clip(avg(phase) / avg(PHASES[-1]), 0, 1))
    return t


def irregular_line(seed, heights, cluster_gap, open_gap, open_chance):
    """Longleaf trees in loose clumps with open gaps between (not evenly spaced).
    Uses Dove Hunt's pine() so the trees look the same."""
    rng = random.Random(seed)
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    x = rng.randint(0, 10)
    while x < W - 2:
        dove_pines.pine(img, x, rng.randint(*heights), rng)
        if rng.random() < open_chance:
            x += rng.randint(*open_gap)                        # an opening in the woods
        else:
            x += rng.randint(*cluster_gap)                     # next tree in the clump
    return img


def midstory_patches(seed=11):
    """Patches of low scrub (young oaks, gallberry) here and there, not a solid band."""
    rng = random.Random(seed)
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    base = dove_pines.BASE_Y
    x = rng.randint(0, 30)
    while x < W:
        width = rng.randint(10, 34)
        for bx in range(x, min(W, x + width), 3):
            top = base - rng.randint(3, 9)
            dove_pines.blob(img, bx, top + 2, rng.randint(2, 4), rng.randint(2, 3), rng)
            px = img.load()
            for y in range(top + 2, base + 1):                 # solid below the clump tops
                for dx in range(-2, 3):
                    if 0 <= bx + dx < W:
                        px[bx + dx, y] = (*dove_pines.NEEDLE[0], 255)
        x += width + rng.randint(20, 60)
    return img


def hazed(layer, tint, horizon, haze):
    a = np.asarray(layer, float)
    a[..., :3] = a[..., :3] * tint * (1 - haze) + np.array(horizon) * haze
    return Image.fromarray(a.clip(0, 255).astype(np.uint8), "RGBA")


def woods(horizon, tint):
    """Back to front: far pines (most haze), near pines, midstory patches.
    Trees are tall enough that the near crowns reach up behind the HUD text."""
    out = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    shift = (0, GROUND + 1 - dove_pines.BASE_Y)                # trunk bases at the grass line
    layers = [
        (irregular_line(9, (24, 34), (3, 7), (14, 34), 0.25), 0.68),
        (irregular_line(4, (30, 44), (4, 9), (20, 48), 0.3), 0.42),
        (midstory_patches(), 0.35),
    ]
    for layer, haze in layers:
        out.alpha_composite(hazed(layer, tint, horizon, haze), shift)
    return out


def wiregrass(tint, seed=7):
    """Wiregrass: short, fine clumps spaced evenly all along the grass line (no bare gaps),
    with few blades each, so the woods show through between the blades."""
    rng = random.Random(seed)
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    px = img.load()
    col = [tuple(int(c * t) for c, t in zip(g, tint)) for g in GRASS]
    x = rng.randint(0, 2)
    while x < W:
        n = rng.randint(4, 6)
        for _ in range(n):                                     # blades fan out from one base
            bx = x + rng.randint(-1, 1)
            h = rng.randint(3, 6)
            lean = rng.choice((-1, 1)) * rng.uniform(0.3, 1.2)
            for k in range(h):
                xx = round(bx + lean * k * k / h)
                yy = GROUND - 1 - k
                if 0 <= xx < W and yy >= 0:
                    c = col[2 if k >= h - 2 else (0 if k < 1 else 1)]
                    if k >= h - 1 and rng.random() < 0.4:
                        c = col[3]
                    px[xx, yy] = (*c, 255)
        x += rng.randint(4, 6)
    return img


def build(phase):
    img = sky(phase)
    horizon = img.getpixel((W // 2, GROUND - 1))[:3]
    t = tint_for(phase)
    img.alpha_composite(woods(horizon, t))
    img.alpha_composite(wiregrass(t))
    return img.convert("RGB")


def preview():
    """All 5 times of day, top strip only, 3x, stacked, with a slice of soil under each."""
    strip_h = GROUND + 12
    sheet = Image.new("RGB", (W, strip_h * len(PHASES)), (0, 0, 0))
    for i, p in enumerate(PHASES):
        img = build(p).crop((0, 0, W, strip_h))
        soil = Image.new("RGB", (W, 12), SAND)
        soil.paste((96, 128, 56), (0, 0, W, 2))                # the game's grass line
        img.paste(soil, (0, GROUND))
        sheet.paste(img, (0, i * strip_h))
    out = HERE / "preview" / "gopher_sky.png"
    sheet.resize((W * 3, sheet.height * 3), Image.Resampling.NEAREST).save(out)
    print(out)


def export():
    DEST.mkdir(parents=True, exist_ok=True)
    tpl = (DOVE / "dove_bg_1_predawn.png.meta").read_text()
    import re
    import uuid
    for p in PHASES:
        png = DEST / f"gopher_sky_{p}.png"
        build(p).save(png)
        meta = png.with_name(png.name + ".meta")
        guid = re.search(r"^guid: (\w+)", meta.read_text(), re.M).group(1) if meta.exists() else uuid.uuid4().hex
        meta.write_text(re.sub(r"^guid: \w+", f"guid: {guid}", tpl, flags=re.M), newline="\n")
        print(png, guid)


if __name__ == "__main__":
    export() if "export" in sys.argv else preview()
