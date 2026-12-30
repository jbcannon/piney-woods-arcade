"""Sway frames for Turtle Drift obstacles (played by KelpSway, like the old kelp).
Plants and roots bend: each row shifts sideways by an amount that grows toward the loose end
(the roots of hanging pieces, the tips of eelgrass), all rows in step so nothing tears apart.
Floating pieces bob 1 pixel up and down with the water. Wood fixed to the bank stays still.
Writes turtle_drift/unified/<name>_sway_<i>.png and preview/turtle_sway.gif."""
from pathlib import Path
import numpy as np
from PIL import Image

HERE = Path(__file__).parent
UNI = HERE / "turtle_drift" / "unified"
FRAMES = 32


def sway(name, amp, hanging, fixed_rows=0, bob=0, blades=0.0, curve=2.0):
    """blades > 0: strands move on their own. The bend's timing changes across the piece (blades radians per
    pixel), plus a slower second wave, so neighboring blades or strands bend at different moments instead of
    the whole piece sliding as one picture."""
    a = np.asarray(Image.open(UNI / f"{name}.png").convert("RGBA"))
    H, W = a.shape[:2]
    pad = int(np.ceil(amp)) + 1
    # hanging strands: measure the bend along each column's own length, so short strands swing at their tips too
    op = a[..., 3] > 0
    ends = np.where(op.any(0), H - 1 - np.argmax(op[::-1], 0), H - 1)      # lowest pixel in each column
    span = np.maximum(ends - fixed_rows, 4)
    frames = []
    for f in range(FRAMES):
        s = np.sin(2 * np.pi * f / FRAMES)
        dy = int(round(bob * np.sin(2 * np.pi * f / FRAMES + 1.2)))            # whole piece rides the water
        out = np.zeros((H + 2 * bob, W + 2 * pad, 4), np.uint8)
        ph = 2 * np.pi * f / FRAMES
        xs = np.arange(W)
        for y in range(H):
            d = (y - fixed_rows) / max(H - fixed_rows, 1) if hanging else (H - 1 - y) / H   # 0 at the fixed end
            d = max(d, 0) ** curve                    # loose end moves most; curve 1 = movement spread along the strand
            if blades <= 0:
                shift = int(round(amp * d * s))
                out[y + bob + dy, pad + shift:pad + shift + W] = a[y]
                continue
            # per pixel: each column has its own timing (a wave across the clump, plus a slower one)
            if hanging:
                d = np.clip((y - fixed_rows) / span, 0, 1) ** curve
            sh = amp * d * (0.7 * np.sin(ph - xs * blades) + 0.3 * np.sin(2 * ph + xs * blades * 0.6 + 1.0))
            src = a[y]
            row = out[y + bob + dy]
            last = None                                                        # (source x, target x) of the pixel before
            for x in xs[src[:, 3] > 0]:
                tx = pad + x + int(round(sh[x]))
                row[tx] = src[x]
                if last is not None and last[0] == x - 1:                      # neighbors pulled apart: close the gap
                    for gx in range(min(last[1], tx) + 1, max(last[1], tx)):
                        if row[gx, 3] == 0: row[gx] = src[x]
                last = (x, tx)
        im = Image.fromarray(out, "RGBA")
        im.save(UNI / f"{name}_sway_{f}.png")
        frames.append(im)
    return frames


sets = {
    "eelgrass_tall": sway("eelgrass_tall", 3, False, blades=0.35),
    "eelgrass_short": sway("eelgrass_short", 2.2, False, blades=0.35),
    "hang_hyacinth": sway("hang_hyacinth", 1.3, True, 22, bob=1, blades=0.5, curve=1),   # roots move strand by strand
    "hang_moss": sway("hang_moss", 1.4, True, 8, blades=0.45, curve=1),                 # moss swings, branch stays put
}
# wood never moves: the snag, root wad and cypress limb get no frames.

# preview: all side by side on water, 4x, looping
W = sum(fr[0].width + 10 for fr in sets.values()) + 10
H = max(fr[0].height for fr in sets.values()) + 10
gif = []
for f in range(FRAMES):
    s = Image.new("RGBA", (W, H), (92, 178, 164, 255)); x = 10
    for fr in sets.values():
        s.alpha_composite(fr[f], (x, 5)); x += fr[f].width + 10
    gif.append(s.resize((W * 3, H * 3), Image.NEAREST).convert("RGB"))
gif[0].save(HERE / "preview" / "turtle_sway.gif", save_all=True, append_images=gif[1:], duration=125, loop=0)
print("ok")
