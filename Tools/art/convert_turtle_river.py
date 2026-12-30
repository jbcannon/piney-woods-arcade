"""Turtle Drift river art: cut a magenta-background picture out and shrink it to game pixels.
python convert_turtle_river.py raw.png out_name height_px"""
import sys
import numpy as np
from PIL import Image
from scipy import ndimage

def cut(path, name, h_out, colors=20, teal=False, strict=False):
    im = np.asarray(Image.open(path).convert("RGB")).astype(float)
    r, g, b = im[..., 0], im[..., 1], im[..., 2]
    bg = (np.minimum(r, b) - g > 30) | ((r - g > 70) & (b - g > 20))     # magenta or hot pink, and blended edges
    if strict:                                                            # purple subject: only bright magenta is background
        bg = (r > 170) & (b > 170) & (g < 110) & (np.minimum(r, b) - g > 120)
    if teal:                                                              # water painted behind the object
        bg |= b > r + 8                                                     # wood, sand and moss all have red >= blue
    lab, _ = ndimage.label(bg)
    edge = set(np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))) - {0}
    a = (~np.isin(lab, list(edge)) & ~bg)
    lab2, n = ndimage.label(ndimage.binary_opening(a, iterations=2))     # keep the main piece, drop specks
    if n: a = lab2 == (np.argmax(ndimage.sum(a, lab2, range(1, n + 1))) + 1)
    a = a.astype(float)
    ys, xs = np.where(a > 0)
    im, a = im[ys.min():ys.max() + 1, xs.min():xs.max() + 1], a[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
    w = round(im.shape[1] * h_out / im.shape[0])
    rs = lambda c: np.asarray(Image.fromarray(c.astype(np.float32), "F").resize((w, h_out), Image.BOX))
    pm = np.dstack([rs(im[..., c] * a) for c in range(3)]); A = rs(a)
    rgb = pm / np.maximum(A, 1e-6)[..., None]
    o = Image.fromarray(np.dstack([np.clip(rgb, 0, 255), (A > 0.5) * 255]).astype(np.uint8), "RGBA")
    q = o.convert("RGB").quantize(colors, dither=0).convert("RGBA"); q.putalpha(o.getchannel("A"))
    q.save(f"out/{name}.png")
    return q

if __name__ == "__main__":
    q = cut(sys.argv[1], sys.argv[2], int(sys.argv[3])); print(sys.argv[2], q.size)
