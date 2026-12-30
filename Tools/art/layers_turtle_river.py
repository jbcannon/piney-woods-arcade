"""Turtle Drift river: build the looping background layers from the raw AI pictures.
far  (1_far_try2.png)  -> turtle_drift/raw/1_far_try2_loop.png, 180 px tall, full screen backdrop
mid  (2_mid_try2.png)  -> turtle_drift/raw/2_mid_loop.png, 56 px tall riverbed strip
near (3_near_try1.png) -> turtle_drift/raw/3_near_loop.png, 38 px tall riverbed strip
Each one's ends are crossfaded so it tiles without a seam."""
from pathlib import Path
import numpy as np
from PIL import Image

RAW = Path(__file__).parent / "turtle_drift" / "raw"


def far():
    im = Image.open(RAW / "1_far_try2.png").convert("RGB")
    im = im.crop((0, 0, 1400, im.height))            # drop the right-edge big tree: one big tree per loop
    h = 180; w = round(im.width * h / im.height)
    a = np.asarray(im.resize((w, h), Image.LANCZOS)).astype(float)
    B = 24                                           # crossfade the seam over 24 px
    for i in range(B):
        t = (i + 0.5) / B
        a[:, i] = a[:, i] * t + a[:, w - B + i] * (1 - t)
    a = a[:, : w - B]
    small = Image.fromarray(a.astype(np.uint8)).quantize(28, dither=0).convert("RGB")
    small.save(RAW / "1_far_try2_loop.png"); return small.size


def strip(src, dst, TH, top_rule, x0=0):
    """Riverbed strip on magenta with painted teal water behind it: key both out, shrink, crossfade, quantize."""
    im = np.asarray(Image.open(RAW / src).convert("RGB")).astype(float)[:, x0:]   # x0: drop a left-end feature that would double up at the loop
    r, g, b = im[..., 0], im[..., 1], im[..., 2]
    pink = (np.minimum(r, b) - g > 30)                       # magenta and its blended edges
    teal = (b > r + 30) & (g > r + 30) & (np.abs(g - b) < 45)
    alpha = (~(pink | teal)).astype(float)
    top = top_rule(alpha)
    im, alpha = im[top:], alpha[top:]
    w = round(im.shape[1] * TH / im.shape[0])
    rs = lambda c: np.asarray(Image.fromarray(c.astype(np.float32), "F").resize((w, TH), Image.BOX))
    pm = np.dstack([rs(im[..., c] * alpha) for c in range(3)]); A = rs(alpha)
    small = np.dstack([pm / np.maximum(A, 1e-6)[..., None], (A > 0.5) * 255.0])
    B = 16
    for i in range(B):
        t = (i + .5) / B; small[:, i] = small[:, i] * t + small[:, w - B + i] * (1 - t)
    small = small[:, :w - B]; small[..., 3] = np.where(small[..., 3] > 128, 255, 0)
    o = Image.fromarray(np.clip(small, 0, 255).astype(np.uint8), "RGBA")
    q = o.convert("RGB").quantize(24, dither=0).convert("RGBA"); q.putalpha(o.getchannel("A"))
    q.save(RAW / dst); return q.size


if __name__ == "__main__":
    print("far", far())
    print("mid", strip("2_mid_try2.png", "2_mid_loop.png", 56, lambda a: np.where(a.any(1))[0].min()))
    print("near", strip("3_near_try1.png", "3_near_loop.png", 38, lambda a: np.where(a.mean(1) > 0.02)[0].min(), x0=290))   # one big rock per loop, not two at the seam
