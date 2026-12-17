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


# ---------------------------------------------------------- Jeff's final look (Dec 2026)
# Original painting colors (no palette snap, no dither), sky split into flat bands,
# predawn brightened so the woods and field read.

SKY_BANDS = 7
PREDAWN_LIFT = (0.7, 1.15)      # gamma, gain on the predawn painting
PREDAWN_TINT_GAIN = 1.25        # and its sprite tint, so sprites match the brighter scene


def band_sky(img, n=SKY_BANDS):
    """Split the sky gradient into n flat bands. Bands are equal color steps (not equal
    heights), so they're thinner where the color changes fast. Only sky pixels change."""
    a = np.asarray(img).astype(float)
    rgb = a[..., :3]
    med = np.median(rgb[:, 150:], axis=1)                     # sky color per row
    std = rgb[:, 150:].std(axis=1).mean(1)
    k = 20 + int(np.argmax(std[20:] > 6))                     # first row that isn't plain sky
    d = np.r_[0, np.cumsum(np.sqrt((np.diff(med[:k], axis=0) ** 2).sum(1)))]
    idx = np.minimum((d / (d[-1] + 1e-6) * n).astype(int), n - 1)
    cols = np.array([med[:k][idx == i].mean(0) if (idx == i).any() else med[0] for i in range(n)])
    near = np.sqrt(((rgb[:k] - med[:k, None]) ** 2).sum(-1)) < 20
    a[:k, ..., :3] = np.where(near[..., None], cols[idx][:, None, :], rgb[:k])
    return Image.fromarray(a.round().astype(np.uint8), "RGBA")


def lift(img, gamma=PREDAWN_LIFT[0], gain=PREDAWN_LIFT[1]):
    a = np.asarray(img).astype(float)
    a[..., :3] = (255 * (a[..., :3] / 255) ** gamma * gain).clip(0, 255)
    return Image.fromarray(a.round().astype(np.uint8), "RGBA")


def build_final():
    """The 5 backgrounds as Jeff picked them, before dove_field adds woods/plowing/power line."""
    out = []
    for i, n in enumerate(NAMES):
        img = Image.open(DH / f"{n}.png").convert("RGB").resize(SIZE, Image.Resampling.BOX).convert("RGBA")
        if i == 0:
            img = lift(img)
        out.append(band_sky(img))
    return out
