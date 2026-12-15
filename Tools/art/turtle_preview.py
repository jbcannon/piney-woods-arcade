"""
Animated mock of Turtle Drift with the new turtle and kelp.
Output: Tools/art/preview/9_turtle_game.gif
Run:    python Tools/art/turtle_preview.py
"""
import math
import random
from pathlib import Path

from PIL import Image

from draw_kelp import draw_kelp, seed_for, HEIGHTS, CELL_W, CELL_H, VARIANTS, FRAMES as KELP_FRAMES
from turtle_rig import all_frames, common_box
from pixelize import pixelize, upscale, hex_to_rgb

ROOT = Path(__file__).resolve().parents[2]
TD = ROOT / "Assets" / "Games" / "TurtleDrift" / "Sprites"
OUT = Path(__file__).with_name("preview")
W, H = 320, 180
ZOOM = 3

BUBBLE_LIGHT, BUBBLE_EDGE = hex_to_rgb("#c8d0e8"), hex_to_rgb("#7fd6cc")


def bubble(size):
    b = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    if size == 2:
        b.putpixel((0, 0), (*BUBBLE_LIGHT, 255))
        b.putpixel((1, 1), (*BUBBLE_EDGE, 255))
    else:
        for (x, y) in ((1, 0), (0, 1), (2, 1), (1, 2)):
            b.putpixel((x, y), (*BUBBLE_EDGE, 255))
        b.putpixel((1, 0), (*BUBBLE_LIGHT, 255))
    return b


def paste_clipped(canvas, img, x, y):
    """alpha_composite that allows negative positions."""
    x0, y0 = max(0, -x), max(0, -y)
    if x0 >= img.width or y0 >= img.height:
        return
    canvas.alpha_composite(img.crop((x0, y0, img.width, img.height)), (max(0, x), max(0, y)))


def main():
    far = Image.open(TD / "far.png").convert("RGBA")
    sand = Image.open(TD / "sand.png").convert("RGBA")
    fg = Image.open(TD / "foregound-merged.png").convert("RGBA")
    fg = pixelize(fg.crop(fg.getbbox()), 349, 108, ["ink", "water", "teal", "purple"])

    frames = all_frames()
    box = common_box(frames)
    idle = [f.crop(box) for f in frames["idle"]]
    flap = [f.crop(box) for f in frames["flap"]]
    blink = frames["blink"][0].crop(box)
    tuck = [f.crop(box) for f in frames["tuck"]]
    bubbles = [bubble(2), bubble(3)]

    kelp_cache = {}
    def kelp(v, h, f):
        if (v, h, f) not in kelp_cache:
            kelp_cache[(v, h, f)] = draw_kelp(seed_for(v), h, f)
        return kelp_cache[(v, h, f)]

    rng = random.Random(5)
    GAP = 77
    pairs = [(W + 40 + i * 130, rng.randint(1, VARIANTS), rng.choice((50, 75)), rng.randint(1, VARIANTS)) for i in range(4)]

    # simple flappy physics in art pixels per frame
    y, vy = 80.0, 0.0
    GRAV, FLAP_V = 0.32, -4.2
    flap_frames = {8, 32, 56, 78, 102, 124}
    blink_frame = 40
    dead_at = 130
    total = 175

    live_bubbles = []           # [x, y, vy, sprite]
    flap_t = -1                 # frames since last flap, -1 = not flapping
    tuck_t = 0
    spin = 0.0
    out = []

    for s in range(total):
        scroll = s * 2 if s < dead_at else dead_at * 2   # the world stops at game over
        c = Image.new("RGBA", (W, H))
        for layer, speed, bottom in ((far, 0.25, H), (fg, 0.6, H), (sand, 1.0, H + 150)):
            off = int(scroll * speed) % layer.width
            x = -off
            while x < W:
                paste_clipped(c, layer, x, bottom - layer.height)
                x += layer.width

        kf = (s // 4) % KELP_FRAMES
        for (x0, vb, h, vt) in pairs:
            x = x0 - scroll
            if -CELL_W < x < W:
                paste_clipped(c, kelp(vb, h, kf), x, H - h)
                top = kelp(vt, CELL_H, (kf + 3) % KELP_FRAMES).transpose(Image.Transpose.FLIP_TOP_BOTTOM)
                paste_clipped(c, top, x, H - h - GAP - CELL_H)

        # ---- turtle
        if s < dead_at:
            if s in flap_frames:
                vy = FLAP_V
                flap_t = 0
                for _ in range(4):
                    live_bubbles.append([100 + rng.randint(-2, 4), y + rng.randint(6, 16), -rng.uniform(0.4, 0.9), rng.choice(bubbles)])
            vy = min(vy + GRAV, 4.0)
            y += vy
            if 0 <= flap_t < len(flap) * 2:
                sprite = flap[flap_t // 2]
                flap_t += 1
            else:
                flap_t = -1
                sprite = blink if blink_frame <= s < blink_frame + 3 else idle[(s // 5) % len(idle)]
            angle = max(-12, min(12, -vy * 3.5))            # nose up when rising, down when falling
        else:
            # game over: tuck in, then sink and slowly spin
            t = s - dead_at
            sprite = tuck[min(len(tuck) - 1, t // 3)]
            if t > 8:
                y += 0.7
                spin += 3
            angle = -spin
        rotated = sprite.rotate(angle, resample=Image.Resampling.NEAREST, expand=True)
        paste_clipped(c, rotated, 70 - rotated.width // 2, round(y) - rotated.height // 2 + 18)

        # ---- bubbles drift up and back
        for b in live_bubbles:
            b[0] -= 1.2
            b[1] += b[2]
            paste_clipped(c, b[3], round(b[0]), round(b[1]))
        live_bubbles = [b for b in live_bubbles if b[1] > -4 and b[0] > -4]

        out.append(upscale(c.convert("RGB"), ZOOM))

    out[0].save(OUT / "9_turtle_game.gif", save_all=True, append_images=out[1:], duration=55, loop=0)
    print("Saved", OUT / "9_turtle_game.gif")


if __name__ == "__main__":
    main()
