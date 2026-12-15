"""
Piney Woods Arcade pixelize tool.

Shrinks any image to a target size in art pixels and snaps every color
to the shared Piney Woods Arcade palette (Tools/art/palette.json).

Examples:
  python pixelize.py turtle.png out.png --width 64 --ramps ink water teal pine sage straw red
  python pixelize.py kelp.png out.png --height 150 --ramps pine teal water --max-colors 4 --tint #185b99 0.3
  python pixelize.py bg.png out.png --width 360 --height 172 --preview 4

Options:
  --width / --height   target size in art pixels (give one to keep aspect, both to force)
  --ramps              which palette ramps to use (default: all)
  --max-colors N       keep only the N most used palette colors (simpler look)
  --tint HEX AMOUNT    blend toward a color before matching (e.g. underwater blue)
  --crisp              sample instead of averaging. Use when the source is already
                       pixel art drawn at that size (keeps outlines sharp)
  --outline HEX        add a 1px outline around the shape after shrinking
  --preview N          also save a copy scaled up N times (out_preview.png) for viewing
"""
import argparse
import json
from pathlib import Path

import numpy as np
from PIL import Image

PALETTE_FILE = Path(__file__).with_name("palette.json")


def hex_to_rgb(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


def load_palette(ramps=None):
    data = json.loads(PALETTE_FILE.read_text())
    names = ramps or list(data["ramps"].keys())
    colors = []
    for n in names:
        colors += [hex_to_rgb(c) for c in data["ramps"][n]]
    return np.array(colors, dtype=np.float64)


def to_oklab(rgb):
    """Convert 0-255 sRGB array (..., 3) to OKLab, a color space where
    distance matches how different colors look to people."""
    c = rgb / 255.0
    c = np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
    m1 = np.array([[0.4122214708, 0.5363325363, 0.0514459929],
                   [0.2119034982, 0.6806995451, 0.1073969566],
                   [0.0883024619, 0.2817188376, 0.6299787005]])
    m2 = np.array([[0.2104542553, 0.7936177850, -0.0040720468],
                   [1.9779984951, -2.4285922050, 0.4505937099],
                   [0.0259040371, 0.7827717662, -0.8086757660]])
    lms = np.cbrt(c @ m1.T)
    return lms @ m2.T


def nearest(pixels_rgb, palette_rgb):
    """Return index of nearest palette color for each pixel."""
    a = to_oklab(pixels_rgb)
    b = to_oklab(palette_rgb)
    d = ((a[:, None, :] - b[None, :, :]) ** 2).sum(-1)
    return d.argmin(1)


def pixelize(img, width=None, height=None, ramps=None, max_colors=None,
             tint=None, tint_amount=0.0, alpha_cut=128, crisp=False, crop=True):
    img = img.convert("RGBA")
    bbox = img.getbbox()
    if bbox and crop:
        img = img.crop(bbox)

    w, h = img.size
    if width and not height:
        height = max(1, round(h * width / w))
    elif height and not width:
        width = max(1, round(w * height / h))
    elif not width and not height:
        width, height = w, h

    # Premultiply so transparent edges don't bleed dark/white into colors.
    arr = np.asarray(img, dtype=np.float64)
    arr[..., :3] *= arr[..., 3:4] / 255.0
    pre = Image.fromarray(arr.clip(0, 255).astype(np.uint8), "RGBA")
    method = Image.Resampling.NEAREST if crisp else Image.Resampling.BOX
    small = np.asarray(pre.resize((width, height), method), dtype=np.float64)

    alpha = small[..., 3]
    rgb = small[..., :3] / np.maximum(alpha[..., None] / 255.0, 1e-6)
    rgb = rgb.clip(0, 255)

    if tint is not None and tint_amount > 0:
        rgb = rgb * (1 - tint_amount) + np.array(tint) * tint_amount

    pal = load_palette(ramps)
    flat = rgb.reshape(-1, 3)
    idx = nearest(flat, pal)

    opaque = (alpha.reshape(-1) >= alpha_cut)
    if max_colors:
        counts = np.bincount(idx[opaque], minlength=len(pal))
        keep = np.argsort(counts)[::-1][:max_colors]
        keep = keep[counts[keep] > 0]
        sub = pal[keep]
        idx = keep[nearest(flat, sub)]

    out = np.zeros((height * width, 4), dtype=np.uint8)
    out[:, :3] = pal[idx].astype(np.uint8)
    out[:, 3] = np.where(opaque, 255, 0)
    return Image.fromarray(out.reshape(height, width, 4), "RGBA")


def add_outline(img, color):
    """Add a 1px outline (outside the shape) in the given RGB color."""
    a = np.asarray(img).copy()
    solid = a[..., 3] > 0
    grown = solid.copy()
    grown[1:, :] |= solid[:-1, :]
    grown[:-1, :] |= solid[1:, :]
    grown[:, 1:] |= solid[:, :-1]
    grown[:, :-1] |= solid[:, 1:]
    edge = grown & ~solid
    a[edge] = (*color, 255)
    return Image.fromarray(a, "RGBA")


def upscale(img, n):
    return img.resize((img.width * n, img.height * n), Image.Resampling.NEAREST)


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("input")
    p.add_argument("output")
    p.add_argument("--width", type=int)
    p.add_argument("--height", type=int)
    p.add_argument("--ramps", nargs="+")
    p.add_argument("--max-colors", type=int)
    p.add_argument("--tint", nargs=2, metavar=("HEX", "AMOUNT"))
    p.add_argument("--crisp", action="store_true")
    p.add_argument("--outline")
    p.add_argument("--preview", type=int, default=0)
    a = p.parse_args()

    tint, amt = (hex_to_rgb(a.tint[0]), float(a.tint[1])) if a.tint else (None, 0.0)
    out = pixelize(Image.open(a.input), a.width, a.height, a.ramps, a.max_colors, tint, amt, crisp=a.crisp)
    if a.outline:
        out = add_outline(out.crop(out.getbbox()), hex_to_rgb(a.outline))
        pad = Image.new("RGBA", (out.width + 2, out.height + 2), (0, 0, 0, 0))
        pad.alpha_composite(out, (1, 1))
        out = add_outline(pad.crop((0, 0, pad.width, pad.height)), hex_to_rgb(a.outline)) if False else add_outline(pad, hex_to_rgb(a.outline))
    out.save(a.output)
    print(f"Saved {a.output} ({out.width}x{out.height})")
    if a.preview:
        pv = Path(a.output).with_name(Path(a.output).stem + "_preview.png")
        upscale(out, a.preview).save(pv)
        print(f"Saved {pv}")


if __name__ == "__main__":
    main()
