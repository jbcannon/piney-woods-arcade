"""
Dove Hunt hunter walk cycle, rigged from the ChatGPT body (source/hunter_parts_gpt.png, piece 1).

How it works (same idea as turtle_rig.py):
  1. Cut the high-res body into: upper body (with hips), and each leg split into
     thigh and shin (shin includes the boot).
  2. For each frame, swing the thighs from the hips and bend the knees, at high res.
  3. Shrink to game size at the SAME scale as the standing body, snap to the palette,
     add the outline. The upper body is pasted from one frame into all frames, so it
     never shimmers while the legs move.
  4. Drop each frame so its lowest foot touches the bottom row (gives a natural bob).

Output: out/hunter_walk_0..7.png (all the same size)
        BOB[i] = how many px the upper body sits lower than in the standing frame.
Run:    python Tools/art/dove_hunter_walk.py
"""
import math
from pathlib import Path

import numpy as np
from PIL import Image

import convert_hunter_gpt as cg
from convert_hunter_aim import darken_skin
from pixelize import pixelize, add_outline

HERE = Path(__file__).parent
OUT = HERE / "out"
FRAMES = 8

# Rig points on the high-res source body (245 x 632), read off the image
HIP_Y = 370                 # thighs hang from this row (hidden under the hips)
CUT_Y = 395                 # upper body keeps everything above this row
KNEE_Y = 500                # thigh / shin split
SPLIT_X = 126               # between the two legs
HIPS = {"back": (85, HIP_Y), "front": (165, HIP_Y)}   # back leg = left in the image
SWING = 6                   # thigh swing, degrees each way (18, then 11 were too wide)
BEND = 18                   # max knee bend while the leg swings forward
OVERLAP = 14                # thigh and shin overlap at the knee (no gap when bent)
PAD = 316                   # room around the body (316 src px = exactly 25 art px, keeps the grid aligned)


def source_body():
    sheet = cg.remove_magenta(Image.open(cg.SRC))
    return cg.split_pieces(sheet)[0]


def cut(img, x0, y0, x1, y1):
    """Region of img on a transparent canvas the same size as img."""
    out = Image.new("RGBA", img.size, (0, 0, 0, 0))
    out.paste(img.crop((x0, y0, x1, y1)), (x0, y0))
    return out


def rotate_about(layer, pivot, angle, move_to=None):
    """Rotate a full-size layer around pivot (CCW degrees). Optionally move pivot to move_to."""
    dx, dy = (0, 0) if move_to is None else (move_to[0] - pivot[0], move_to[1] - pivot[1])
    r = layer.rotate(angle, resample=Image.Resampling.BICUBIC, center=pivot)
    out = Image.new("RGBA", layer.size, (0, 0, 0, 0))
    out.alpha_composite(r, (0, 0)) if (dx, dy) == (0, 0) else out.paste(r, (round(dx), round(dy)), r)
    return out


def rig_parts(body):
    big = Image.new("RGBA", (body.width + 2 * PAD, body.height + 2 * PAD), (0, 0, 0, 0))
    big.paste(body, (PAD, PAD))
    ox, oy = PAD, PAD
    W, H = big.size
    parts = {"upper": cut(big, 0, 0, W, oy + CUT_Y)}
    for leg, (x0, x1) in {"back": (0, ox + SPLIT_X), "front": (ox + SPLIT_X, W)}.items():
        parts[leg + "_thigh"] = cut(big, x0, oy + HIP_Y - 30, x1, oy + KNEE_Y + OVERLAP)
        parts[leg + "_shin"] = cut(big, x0, oy + KNEE_Y - OVERLAP, x1, H)
    pivots = {leg: (ox + hx, oy + hy) for leg, (hx, hy) in HIPS.items()}
    return big.size, parts, pivots, (ox, oy)


def frame(parts, pivots, size, t):
    """t in [0, 1): one full stride cycle."""
    c = Image.new("RGBA", size, (0, 0, 0, 0))
    oy = PAD
    for leg, phase in (("back", math.pi), ("front", 0.0)):     # back leg drawn first
        a = 2 * math.pi * t + phase
        thigh = SWING * math.sin(a)                              # + = foot forward (right)
        bend = BEND * max(0.0, math.cos(a))                      # bends while swinging forward
        hx, hy = pivots[leg]
        knee = (hx, oy + KNEE_Y)
        r = math.radians(thigh)
        kx = hx + (knee[0] - hx) * math.cos(r) + (knee[1] - hy) * math.sin(r)
        ky = hy - (knee[0] - hx) * math.sin(r) + (knee[1] - hy) * math.cos(r)
        shin = rotate_about(parts[leg + "_shin"], knee, thigh - bend, (kx, ky))
        c.alpha_composite(shin)
        c.alpha_composite(rotate_about(parts[leg + "_thigh"], (hx, hy), thigh))
    return c                                         # legs only; the upper body is added after shrinking


def build():
    body = source_body()
    scale = cg.BODY_H / body.height                 # same scale as hunter_gpt_body.png
    size, parts, pivots, (ox, oy) = rig_parts(body)
    w, h = round(size[0] * scale), round(size[1] * scale)
    # the standing upper body, shrunk exactly like hunter_gpt_body.png
    stand = pixelize(cg.prep(body), height=cg.BODY_H, ramps=cg.RAMPS, max_colors=cg.MAX_COLORS)
    cut_row = round(CUT_Y * scale)
    upper = stand.crop((0, 0, stand.width, cut_row))
    ux, uy = round(ox * scale), round(oy * scale)
    frames, bob = [], []
    for i in range(FRAMES):
        legs = pixelize(cg.prep(frame(parts, pivots, size, i / FRAMES)), width=w, height=h,
                        ramps=cg.RAMPS, max_colors=cg.MAX_COLORS, crop=False)
        legs.alpha_composite(upper, (ux, uy))
        a = np.asarray(legs)
        bob.append(h - 1 - np.nonzero(a[..., 3].any(axis=1))[0].max())   # gap under the feet
        frames.append(legs)
    base = min(bob)
    dropped = []
    for f, b in zip(frames, bob):
        c = Image.new("RGBA", f.size, (0, 0, 0, 0))
        c.alpha_composite(f, (0, b - base))
        dropped.append(c)
    # one shared crop so every frame is the same size and lines up
    boxes = [f.getbbox() for f in dropped]
    box = (min(b[0] for b in boxes), min(b[1] for b in boxes), max(b[2] for b in boxes), max(b[3] for b in boxes))
    out = []
    for c in dropped:
        c = c.crop(box)
        pad = Image.new("RGBA", (c.width + 2, c.height + 2), (0, 0, 0, 0))
        pad.alpha_composite(c, (1, 1))
        out.append(darken_skin(add_outline(pad, cg.OUTLINE), pad.height))
    # where the standing body's top-left (inner pixel 0,0) sits in each frame
    origin = [(ux - box[0] + 1, uy + (b - base) - box[1] + 1) for b in bob]
    return out, origin


if __name__ == "__main__":
    frames, origin = build()
    for i, im in enumerate(frames):
        im.save(OUT / f"hunter_walk_{i}.png")
    print(f"Saved out/hunter_walk_0..{len(frames) - 1}.png ({frames[0].width}x{frames[0].height})")
    print("standing-body origin per frame:", origin)
