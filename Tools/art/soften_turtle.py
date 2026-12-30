"""Turtle Drift: give the turtle the same soft outlines as the new river art (edge = ~60% of the color inside,
instead of near-black). Reads the sheets in Assets (read only), writes turtle_drift/unified/turtle/*.png and
preview/turtle_soft.png (before above, after below, on the river)."""
from pathlib import Path
import numpy as np
from PIL import Image
from scipy import ndimage

HERE = Path(__file__).parent
SRC = HERE.parent.parent / "Assets/Games/TurtleDrift/Sprites/Turtle"
DST = HERE / "turtle_drift" / "unified" / "turtle"; DST.mkdir(parents=True, exist_ok=True)


def soften(a, k=0.62, dark=70):
    """Dark outline pixels (on the outer edge, darker than `dark`) take k x the color of their inner neighbors."""
    op = a[..., 3] > 0
    inner = ndimage.binary_erosion(op)
    lum = a[..., :3] @ [0.3, 0.55, 0.15]
    edge = op & ~inner & (lum < dark)
    src = op & ~edge                                   # colors to borrow from: anything that isn't outline
    s = np.zeros(a.shape[:2] + (3,)); n = np.zeros(op.shape)
    for r in (1, 2):                                   # look 1 then 2 pixels in for a real color
        for dy in range(-r, r + 1):
            for dx in range(-r, r + 1):
                m = np.roll(np.roll(src, dy, 0), dx, 1)
                s += np.roll(np.roll(a[..., :3], dy, 0), dx, 1) * m[..., None]; n += m
        if (n[edge] > 0).all(): break
    out = a.copy()
    fill = edge & (n > 0)
    out[fill, :3] = s[fill] / n[fill][:, None] * k
    return out


before, after = [], []
for f in sorted(SRC.glob("turtle_*.png")):
    a = np.asarray(Image.open(f).convert("RGBA")).astype(float)
    b = soften(a)
    Image.fromarray(b.astype(np.uint8), "RGBA").save(DST / f.name)
    before.append(Image.open(f).convert("RGBA")); after.append(Image.open(DST / f.name))

far = Image.open(HERE / "turtle_drift/raw/1_far_try2_loop.png").convert("RGBA")
bg = far.crop((40, 70, 200, 130))                       # a strip of open water
for img, x in ((before[1].crop((0, 0, 72, 38)), 4), (after[1].crop((0, 0, 72, 38)), 84)):
    bg.alpha_composite(img, (x, 10))
bg.resize((bg.width * 5, bg.height * 5), Image.NEAREST).save(HERE / "preview" / "turtle_soft.png")
print("ok")
