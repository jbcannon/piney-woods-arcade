"""
Turtle Drift turtle (Barbour's map turtle) built from the ChatGPT parts sheet
(source/turtle_parts_gpt.png: shell, head+neck, front leg, back leg on magenta).

How it works:
  1. Cut the parts out of the sheet (high resolution).
  2. For each animation frame, place and rotate the parts at high resolution
     (legs swing from the shoulder, head bobs).
  3. Shrink each layer to game size, snap to the palette, add a 1px outline.
Doing the rotation before shrinking keeps every frame clean pixel art.

Output (Tools/art/out/):
  turtle_idle_sheet.png, turtle_flap_sheet.png, turtle_blink.png, turtle_tuck_sheet.png
  All frames share one canvas size so they line up in Unity.

Run:  python Tools/art/turtle_rig.py
"""
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageEnhance

from pixelize import pixelize, add_outline, hex_to_rgb

HERE = Path(__file__).parent
OUT = HERE / "out"
OUT.mkdir(exist_ok=True)

SCALE = 72 / 1446          # same size as the approved 72px turtle
CANVAS = (1700, 1000)      # high-res working canvas
RAMPS = ["ink", "sage", "pine", "bark", "straw", "water", "teal"]

# Underwater look: blend toward the water color, plus a darker blue shade
# that grows toward the belly (light comes from above).
WATER = hex_to_rgb("#185b99")
DEEP = hex_to_rgb("#122c64")
UNDERWATER = (0.22, 0.30)        # (overall blend, extra shade at the bottom)
OUTLINE = hex_to_rgb("#0e0c16")

# where each part sits on the sheet (from the parts image)
BOXES = {
    "shell": (40, 125, 1060, 605),
    "head": (1050, 270, 1515, 540),
    "front": (975, 620, 1300, 920),
    "back": (160, 630, 495, 920),
}


# ---- load parts ----------------------------------------------------------
def load_parts():
    sheet = Image.open(HERE / "source" / "turtle_parts_gpt.png").convert("RGBA")
    a = np.asarray(sheet).astype(int)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    bg = ((r > 180) & (b > 180) & (g < 110)) | ((r + b) / 2 - g > 110)
    a[..., 3] = np.where(bg, 0, 255)
    clean = Image.fromarray(a.astype(np.uint8), "RGBA")
    # a little more contrast, a little less saturation (same as convert_turtle.py)
    rgb = ImageEnhance.Color(ImageEnhance.Contrast(clean.convert("RGB")).enhance(1.15)).enhance(0.85)
    rgb = rgb.convert("RGBA")
    rgb.putalpha(clean.getchannel("A"))
    return {k: rgb.crop(box) for k, box in BOXES.items()}


def centroid(img, region):
    """Center of the solid pixels inside region (x0, y0, x1, y1) of img."""
    a = np.asarray(img)[..., 3][region[1]:region[3], region[0]:region[2]]
    ys, xs = np.nonzero(a)
    return (region[0] + xs.mean(), region[1] + ys.mean())


PARTS = load_parts()


# ---- keel: swap ChatGPT's 5 tall spikes for 3 low, dull knobs ---------------
# Barbour's map turtle: a row of about 3 blunt black knobs along the midline,
# each leaning slightly backward (toward the tail = left, turtle faces right).
KEEL_VALLEYS = [(20, 301), (260, 169), (400, 132), (580, 104), (740, 125), (900, 185), (1000, 254)]
KNOBS = [  # (center x, base width, height) in shell pixels; middle one biggest
    (380, 150, 58),
    (560, 170, 72),
    (735, 150, 58),
]
KNOB_FILL = (40, 36, 16)
KNOB_RIM = (12, 12, 6)


def soften_keel(shell):
    xs, ys = zip(*KEEL_VALLEYS)
    top = np.polyval(np.polyfit(xs, ys, 3), np.arange(shell.width))  # smooth dome line
    a = np.asarray(shell).copy()
    rows = np.arange(shell.height)[:, None]
    a[..., 3] = np.where(rows < top[None, :], 0, a[..., 3])         # cut everything above it
    out = Image.fromarray(a, "RGBA")

    d = ImageDraw.Draw(out)
    for cx, w, h in KNOBS:
        x0 = cx - w / 2
        pts = []
        for i in range(41):
            t = i / 40
            lift = h * np.sin(np.pi * t ** 0.7) ** 0.8  # t**0.7 puts the peak toward the back
            x = x0 + t * w
            pts.append((x, top[int(np.clip(x, 0, shell.width - 1))] - lift + 6))
        d.polygon(pts, fill=KNOB_RIM + (255,))
        inner = [(x, y + 12) for x, y in pts[4:-4]]  # body color, leaving a dark rim on top
        d.polygon(inner, fill=KNOB_FILL + (255,))
    return out


PARTS["shell"] = soften_keel(PARTS["shell"])
# pivot points, in each part's own coordinates
PIVOT = {
    "front": centroid(PARTS["front"], (0, 0, 120, 70)),          # shoulder: top-left end
    "back": centroid(PARTS["back"], (PARTS["back"].width - 120, 0, PARTS["back"].width, 70)),  # top-right end
    "head": centroid(PARTS["head"], (0, 0, 60, PARTS["head"].height)),  # neck base: left end
    "shell": (0, 0),
}
# where each pivot goes on the canvas (shell placed with its top-left here)
SHELL_AT = (120, 220)
SW, SH = PARTS["shell"].size
ATTACH = {
    "front": (SHELL_AT[0] + SW - 200, SHELL_AT[1] + SH - 60),
    "back": (SHELL_AT[0] + 330, SHELL_AT[1] + SH - 60),
    "head": (SHELL_AT[0] + SW - 60, SHELL_AT[1] + SH - 160),
}
FAR_OFFSET = (60, -35)     # far-side legs sit a bit forward and higher, behind the shell


def darken(img, amount=0.5):
    """Far-side legs: darker and a little bluer."""
    rgb = ImageEnhance.Brightness(img.convert("RGB")).enhance(amount)
    tint = Image.new("RGB", img.size, hex_to_rgb("#0f4a5a"))
    rgb = Image.blend(rgb, tint, 0.2).convert("RGBA")
    rgb.putalpha(img.getchannel("A"))
    return rgb


def blink_head(img):
    """Same head with the eye closed (painted over with skin and a lid line)."""
    out = img.copy()
    d = ImageDraw.Draw(out)
    ex, ey = 1390 - BOXES["head"][0], 345 - BOXES["head"][1]   # eye center on the sheet
    d.ellipse((ex - 40, ey - 40, ex + 40, ey + 40), fill=(60, 72, 44, 255))
    d.line((ex - 38, ey + 4, ex + 38, ey + 4), fill=(14, 12, 22, 255), width=12)
    return out


def place(canvas, part_img, pivot, target, angle=0.0):
    """Rotate part around its pivot (degrees, counterclockwise) and put the pivot at target."""
    px, py = pivot
    r = int(max(np.hypot(px, py), np.hypot(part_img.width - px, py),
                np.hypot(px, part_img.height - py), np.hypot(part_img.width - px, part_img.height - py))) + 2
    pad = Image.new("RGBA", (2 * r, 2 * r), (0, 0, 0, 0))
    pad.alpha_composite(part_img, (int(r - px), int(r - py)))
    if angle:
        pad = pad.rotate(angle, resample=Image.Resampling.BICUBIC)
    canvas.alpha_composite(pad, (int(target[0] - r), int(target[1] - r)))


def underwater(layer):
    """Tint a high-res layer so the turtle looks like it's in the water."""
    blend, shade = UNDERWATER
    if blend == 0 and shade == 0:
        return layer
    a = np.asarray(layer).astype(np.float64)
    top, bottom = SHELL_AT[1], SHELL_AT[1] + SH + 280
    rows = np.clip((np.arange(a.shape[0]) - top) / (bottom - top), 0, 1)[:, None, None]
    rgb = a[..., :3]
    rgb = rgb * (1 - blend) + np.array(WATER) * blend
    rgb = rgb * (1 - shade * rows) + np.array(DEEP) * shade * rows
    a[..., :3] = rgb
    return Image.fromarray(a.clip(0, 255).astype(np.uint8), "RGBA")


def shrink(layer):
    size = (round(CANVAS[0] * SCALE), round(CANVAS[1] * SCALE))
    if layer.getbbox() is None:                      # empty layer
        return Image.new("RGBA", size, (0, 0, 0, 0))
    layer = underwater(layer)
    small = pixelize(layer, round(CANVAS[0] * SCALE), round(CANVAS[1] * SCALE),
                     ramps=RAMPS, max_colors=16, crop=False)
    return add_outline(small, OUTLINE)


# ---- one frame -------------------------------------------------------------
def render(pose):
    """pose keys (all optional):
       front, back, front_far, back_far: leg angle change in degrees (+ = swing forward/up)
       head_dx, head_dy: head offset in high-res pixels (20 = 1 game pixel)
       head_angle: head tilt in degrees
       eye_open: False for the blink frame
       tuck: 0..1, pulls head and legs into the shell (game over)"""
    tuck = pose.get("tuck", 0.0)
    layers = {k: Image.new("RGBA", CANVAS, (0, 0, 0, 0)) for k in ("far", "head", "shell", "near")}

    def tucked(target, toward, amount):
        return (target[0] + (toward[0] - target[0]) * amount, target[1] + (toward[1] - target[1]) * amount)

    shell_mid = (SHELL_AT[0] + SW / 2, SHELL_AT[1] + SH * 0.55)
    leg_tuck = min(1.0, tuck * 1.2)
    far_front = darken(PARTS["front"])
    far_back = darken(PARTS["back"])
    for name, img, extra in (("front", far_front, "front_far"), ("back", far_back, "back_far")):
        t = (ATTACH[name][0] + FAR_OFFSET[0], ATTACH[name][1] + FAR_OFFSET[1])
        place(layers["far"], img, PIVOT[name], tucked(t, shell_mid, leg_tuck * 0.6), pose.get(extra, 0))

    head_img = PARTS["head"] if pose.get("eye_open", True) else blink_head(PARTS["head"])
    ht = (ATTACH["head"][0] + pose.get("head_dx", 0) - 330 * tuck, ATTACH["head"][1] + pose.get("head_dy", 0))
    place(layers["head"], head_img, PIVOT["head"], ht, pose.get("head_angle", 0))

    layers["shell"].alpha_composite(PARTS["shell"], SHELL_AT)

    # when tucking, the near legs go behind the shell so they disappear into it
    near_layer = layers["far"] if tuck > 0.4 else layers["near"]
    for name in ("back", "front"):
        place(near_layer, PARTS[name], PIVOT[name], tucked(ATTACH[name], shell_mid, leg_tuck * 0.6), pose.get(name, 0))

    frame = Image.new("RGBA", shrink(layers["shell"]).size, (0, 0, 0, 0))
    for k in ("far", "head", "shell", "near"):
        frame.alpha_composite(shrink(layers[k]))
    return frame


# ---- animations --------------------------------------------------------------
IDLE = [
    dict(front=0,  back=0,   front_far=6,  back_far=-6, head_dx=0,  head_dy=0),
    dict(front=6,  back=-6,  front_far=0,  back_far=0,  head_dx=20, head_dy=0),
    dict(front=12, back=-12, front_far=-6, back_far=6,  head_dx=20, head_dy=20),
    dict(front=6,  back=-6,  front_far=0,  back_far=0,  head_dx=0,  head_dy=20),
]
FLAP = [
    dict(front=45,  back=-5,  front_far=35,  back_far=5,  head_dx=20,  head_dy=0),   # reach forward
    dict(front=0,   back=-10, front_far=15,  back_far=0,  head_dx=20,  head_dy=0),   # pull down
    dict(front=-55, back=-15, front_far=-35, back_far=-5, head_dx=0,   head_dy=20),  # sweep back
    dict(front=-85, back=-20, front_far=-70, back_far=-10, head_dx=-20, head_dy=20), # flat along body
    dict(front=-30, back=-8,  front_far=-20, back_far=0,  head_dx=0,   head_dy=0),   # recover
]
BLINK = dict(IDLE[0], eye_open=False)
TUCK = [dict(IDLE[0], tuck=t) for t in (0.35, 0.7, 1.0)]


def all_frames():
    return {"idle": [render(p) for p in IDLE], "flap": [render(p) for p in FLAP],
            "blink": [render(BLINK)], "tuck": [render(p) for p in TUCK]}


def common_box(frames):
    """One crop box that fits every frame, so all frames line up."""
    boxes = [f.getbbox() for group in frames.values() for f in group]
    x0, y0 = min(b[0] for b in boxes), min(b[1] for b in boxes)
    x1, y1 = max(b[2] for b in boxes), max(b[3] for b in boxes)
    # grow to the fixed frame size Unity is sliced for (72x38), keeping the turtle centered
    w, h = max(FRAME[0], x1 - x0), max(FRAME[1], y1 - y0)
    x0 -= (w - (x1 - x0)) // 2
    y0 -= (h - (y1 - y0)) // 2
    return (x0, y0, x0 + w, y0 + h)


FRAME = (72, 38)  # frame size in Unity (sprite slicing); don't change without re-slicing


if __name__ == "__main__":
    frames = all_frames()
    box = common_box(frames)
    for name, group in frames.items():
        group = [f.crop(box) for f in group]
        sheet = Image.new("RGBA", (group[0].width * len(group), group[0].height), (0, 0, 0, 0))
        for i, f in enumerate(group):
            sheet.paste(f, (i * f.width, 0))
        path = OUT / (f"turtle_{name}_sheet.png" if len(group) > 1 else f"turtle_{name}.png")
        sheet.save(path)
        print(f"Saved {path.name}: {len(group)} frame(s), {group[0].width}x{group[0].height} each")
