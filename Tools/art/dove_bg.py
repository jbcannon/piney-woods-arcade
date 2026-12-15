"""
Converts the 5 Dove Hunt sunflower backgrounds to the shared palette, with
ordered dithering in smooth areas (sky gradients) so they don't turn into flat bands.

Same size and ramps as the approved conversion: 360x172, sunflower ramps.
Busy areas (sunflowers, ground) are left un-dithered so they don't get noisy.

Output: Tools/art/out/dove_bg_<name>.png
Run:    python Tools/art/dove_bg.py
"""
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter

from pixelize import load_palette, to_oklab

ROOT = Path(__file__).resolve().parents[2]
DH = ROOT / "Assets" / "Games" / "DoveHunt" / "Sprites"
OUT = Path(__file__).with_name("out")
OUT.mkdir(exist_ok=True)

NAMES = ["sunflowers_1_predawn", "sunflowers_2_nautical", "sunflowers_3_dawn",
         "sunflowers_4_golden", "sunflowers_5_morning"]
RAMPS = ["night", "dawn", "sunsky", "straw", "fire", "bark", "clay", "pine", "sage", "ink"]
SIZE = (360, 172)

# 4x4 Bayer matrix: thresholds spread evenly so mixes look like fine, even patterns
BAYER = (np.array([[0, 8, 2, 10],
                   [12, 4, 14, 6],
                   [3, 11, 1, 9],
                   [15, 7, 13, 5]]) + 0.5) / 16

SMOOTH = 0.012     # max local brightness variation (OKLab L) that counts as "smooth"
SPREAD = 6         # how far (0-255 RGB) the Bayer pattern nudges colors (28 = checkerboard over the whole sky, too noisy full screen)
SKY_ROWS = 100     # dither the open sky above the cloud tops (of 172 rows)...
FADE_ROWS = 16     # ...fading the pattern out over this many rows so there's no seam


def nearest_idx(rgb_flat, pal):
    a = to_oklab(rgb_flat)
    b = to_oklab(pal)
    return ((a[:, None, :] - b[None, :, :]) ** 2).sum(-1).argmin(1)


def convert(src, dither=True):
    img = src.convert("RGB").resize(SIZE, Image.Resampling.BOX)
    rgb = np.asarray(img, dtype=np.float64)
    h, w, _ = rgb.shape
    pal = load_palette(RAMPS)
    flat = rgb.reshape(-1, 3)
    idx = nearest_idx(flat, pal)

    if dither:
        # Smooth areas only: low local variation in brightness
        L = img.convert("L")
        hi = np.asarray(L.filter(ImageFilter.MaxFilter(5)), dtype=float) / 255
        lo = np.asarray(L.filter(ImageFilter.MinFilter(5)), dtype=float) / 255
        smooth = (hi - lo) < SMOOTH * 6
        smooth = smooth.reshape(-1)

        # Ordered dither: nudge each pixel by the Bayer pattern, then snap to the palette
        ys, xs = np.mgrid[0:h, 0:w]
        fade = np.clip((SKY_ROWS + FADE_ROWS / 2 - ys) / FADE_ROWS, 0, 1)
        nudge = ((BAYER[ys % 4, xs % 4] - 0.5) * SPREAD * fade).reshape(-1, 1)
        dith = nearest_idx((flat + nudge).clip(0, 255), pal)
        idx = np.where(smooth, dith, idx)

    out = pal[idx].reshape(h, w, 3).astype(np.uint8)
    return Image.fromarray(out, "RGB").convert("RGBA")


def build(dither=True):
    # Golden and morning convert cleanly; dithering only adds stray dots there
    return {n: convert(Image.open(DH / f"{n}.png"), dither and i < 3) for i, n in enumerate(NAMES)}


if __name__ == "__main__":
    for n, img in build().items():
        path = OUT / f"dove_bg_{n}.png"
        img.save(path)
        print(f"Saved {path}  {img.size}")
