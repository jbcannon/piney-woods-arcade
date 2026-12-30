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

from pixelize import hex_to_rgb, load_palette, to_oklab

ROOT = Path(__file__).resolve().parents[2]
DH = Path(__file__).with_name("source")      # the original backgrounds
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


# Jeff's pick (Dec 29 2026): bolder skies with a few light cloud layers, where the color steps back
# once or twice on the way down. Top of the sky to the horizon, "color:rows" (rows add up to SKY).
SKY = 109
SKY_RAMPS = [
    "#141838:20 #1c2148:14 #2a2d5a:8 #20264e:13 #2f3160:14 #453d6b:9 #38376a:12 #5c4a70:19",       # predawn
    "#232a5c:28 #2f3466:19 #433b6c:15 #6c4a6b:14 #553f69:13 #7d5268:20",                            # first light: calmer, one glow
    "#66769c:18 #8088a0:13 #b0968f:9 #968f9c:11 #cc9f84:13 #f0b47c:13 #d6a383:11 #f6c488:21",       # dawn
    "#f0b850:17 #f6ca5c:13 #ffe27a:9 #f8d062:11 #ffe672:14 #fff6a0:11 #ffe980:13 #fffcc0:21",       # golden
    "#a4c9f0:18 #b7d6f5:14 #d9eafa:8 #c3ddf7:12 #dbeafa:13 #f4f9fe:11 #e4f0fb:12 #feffff:21",       # morning
]
LOW_SKY = (48, 48, 80, 48, 48)     # how close to the old horizon color counts as low sky or far cloud


def recolor_sky(img, ramp, low):
    from sky_dither import row_color
    a = np.asarray(img).copy()
    src = a[..., :3].astype(float)
    cols = [hex_to_rgb(p.split(":")[0]) for p in ramp.split()]
    ends = np.cumsum([int(p.split(":")[1]) for p in ramp.split()])
    assert ends[-1] == SKY, ramp
    for y in range(SKY):
        near = np.sqrt(((src[y] - row_color(a[y, :, :3])[0]) ** 2).sum(-1)) < 14
        a[y, near, :3] = cols[np.searchsorted(ends, y, side="right")]
    # the low sky and far clouds behind the trees move by the same amount as the last band
    last = row_color(np.asarray(img)[SKY - 1, :, :3])[0].astype(float)
    for y in range(SKY - 12, a.shape[0]):
        far = np.sqrt(((src[y] - last) ** 2).sum(-1)) < low
        if y < SKY:
            far &= (a[y, :, :3] == src[y]).all(-1)          # only cloud tops the bands missed
        elif far.mean() < .25:
            break                                            # reached the field
        a[y, far, :3] = (np.array(cols[-1]) + (src[y][far] - last) * .5).clip(0, 255)
    return Image.fromarray(a, "RGBA")


def build_final():
    """The 5 backgrounds as Jeff picked them, before dove_field adds woods/plowing/power line."""
    out = []
    for i, n in enumerate(NAMES):
        img = Image.open(DH / f"{n}.png").convert("RGB").resize(SIZE, Image.Resampling.BOX).convert("RGBA")
        if i == 0:
            img = lift(img)
        out.append(recolor_sky(band_sky(img), SKY_RAMPS[i], LOW_SKY[i]))
    return out
