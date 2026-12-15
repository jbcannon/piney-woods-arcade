"""
Draws the Dove Hunt hunter as three sprites, Terraria style:
  hunter_body.png     body without arms (pivot: bottom center)
  hunter_shotgun.png  pump shotgun pointing right
  hunter_arms.png     both arms holding the gun
The shotgun and arms share one canvas and one pivot (the shoulder), so in Unity
both sit at local (0,0) under the Gun object and rotate together.

Output: Tools/art/out/hunter_*.png  (palette colors only)
Run:    python Tools/art/draw_hunter.py
"""
import json
import math
import random
from pathlib import Path

from PIL import Image

from pixelize import hex_to_rgb, PALETTE_FILE

OUT = Path(__file__).with_name("out")
OUT.mkdir(exist_ok=True)

# Every color below is from palette.json
COLORS = {
    "O": "#252030",                                    # outline (ink)
    "E": "#0e0c16", "e": "#c2bcb6",                    # eye, eye white
    "C": "#ff6c14", "c": "#d9520c", "h": "#ff9a4a",    # cap (blaze)
    "H": "#3d3846", "k": "#252030",                    # locs (ink)
    "S": "#74452e", "s": "#4d2c1f", "L": "#a0684a",    # skin
    "T": "#44703a", "t": "#2b5230",                    # shirt (pine)
    "V": "#ff6c14", "v": "#d9520c", "w": "#9a3408",    # vest (blaze), pocket shadow
    "N": "#3a2014", "Y": "#c29632",                    # belt, buckle
    "P": "#c29632", "p": "#9f812a",                    # brush pants canvas (straw)
    "F": "#7e4e32", "f": "#5c3522",                    # brush pants facing (bark)
    "R": "#5c3522", "r": "#3a2014", "u": "#7e4e32",    # boots (bark)
    "A": "#8a8490", "a": "#5e5866",                    # receiver (ink)
    "M": "#5e5866", "m": "#3d3846",                    # barrel (ink)
    "W": "#7e4e32", "X": "#a46c48", "x": "#5c3522",    # wood (bark)
}
RGB = {k: hex_to_rgb(v) for k, v in COLORS.items()}

# ------------------------------------------------------------------ body
# 26 x 52, 3/4 view facing right. Pivot: bottom center (x=13).
BODY = """
...........OOOOO
.........OOhCCCCOO
........OhhCCCCCCCO
.......OhCCCCCCCCCCO
.......OCCCCCCCCCCCO
......OkcCCCCCCCCCcO
......OkOOOOOOOOOOOOOO
......OkOCCCCCCChhhhO
......OkkOOOOOOOOOOOO
......OkSsOOssssOOsO
......OkSSeEsSSSeESO
......OkSSSSSSLsSSSO
......OkSSSSSSssSSSO
.......OSSSSssssSSO
........OsSSSSSSSO
.........OOsSSSOO
........OOTTsSSTTOO
......OOTTTTtSSTTTTOO
.....OTTTVVVtTTVVVTTTO
.....OtTTVVVtTTVVVTTtO
......OOvVVVtTTVVVVOO
.......OvVVVtTTVVVVO
.......OvwwVtTTwwwVO
.......OvVVVtTTVVVVO
.......OvVVVtTTVVVVO
.......OvVVVtTTVVVVO
.......OvVVVtTTVVVVO
.......OvvVVtTTVVvVO
.......ONNNNNYYNNNNO
.......OpPPFFPPPFFfO
.......OpPPFfOPPFFfO
.......OpPPFfOPPFFfO
.......OpPPFfOPPFFfO
.......OpPPFfOPPFFfO
.......OpPPFfOPPFFfO
.......OpPPFfOPPFFfO
.......OpPPFfOPPFFfO
.......OpPPffOPPfffO
.......OpPPFfOPPFFfO
.......OpPPFfOPPFFfO
.......OpPPFfOPPFFfO
.......OpPPFfOPPFFfO
.......OpPPFfOPPFFfO
.......OpPPFfOPPFFfO
.......OpPPFfOPPFFfO
.......OfffffOfffffO
.......ORuRRROuRRRRO
.......ORRRRROrRRRRO
.......ORRRRROrRRRRRO
.......OrRRRROrRRRRRRO
.......OrrrrrOrrrrrrrO
.......OOOOOOOOOOOOOOO
"""
BODY_W = 26
SHOULDER = (17, 19)      # where the Gun object goes on the body (facing right)

# ------------------------------------------------------------------ shotgun
# Shared gun/arms canvas, 38 x 20. Pivot (shoulder) is the corner at x=2, y=10.
GUN = """
.
.
.
.
.
.
.
..........OOOOOOOOOOOOOOOOOOOOOOOOO
.........OAAAAAAMMMMMMMMMMMMMMMMMMO
OOOOOOOOOOaaaaaaWWWWWWWWmmmmmmmmmmO
OXXWWWWWWWaaaaaaxxxxxxxxO
OXWWWWWWWxOOaaOOOOOOOOOOO
OXWWWxxxOO.O..O
OxxxOOO....OOOO
OOO
.
.
.
.
.
"""
PIVOT = (2, 10)
MUZZLE = (35, 8.5)    # barrel tip, for the MuzzlePoint


def parse(art, rng=None):
    rows = [r for r in art.strip("\n").split("\n")]
    w = max(len(r) for r in rows)
    if art is BODY:
        w = BODY_W
    img = Image.new("RGBA", (w, len(rows)), (0, 0, 0, 0))
    letters = {}
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            if ch != ".":
                img.putpixel((x, y), (*RGB[ch], 255))
                letters[(x, y)] = ch
    if rng:
        texture(img, letters, rng)
    return img


# ------------------------------------------------------------------ texture
# Like the converted backgrounds: some pixels shift one shade within their ramp.
# Chance per pixel, by color letter. Outline, eyes, belt and metal stay clean.
NOISE = {
    "V": 0.20, "v": 0.20, "w": 0.15,            # vest
    "T": 0.18, "t": 0.18,                       # shirt
    "P": 0.22, "p": 0.22, "F": 0.22, "f": 0.18, # brush pants
    "R": 0.18, "r": 0.12, "u": 0.15,            # boots
    "C": 0.12, "c": 0.12, "h": 0.08,            # cap
    "S": 0.07, "s": 0.04, "L": 0.05,            # skin, light touch
    "W": 0.15, "X": 0.10, "x": 0.10,            # gun wood
}
SEED = 7


def _ramp_steps():
    """hex color -> (darker hex, lighter hex) inside its palette ramp."""
    ramps = json.loads(Path(PALETTE_FILE).read_text())["ramps"]
    steps = {}
    for colors in ramps.values():
        for i, c in enumerate(colors):
            dark = colors[i - 1] if i > 0 else None
            light = colors[i + 1] if i + 1 < len(colors) else None
            steps.setdefault(c.lower(), (dark, light))
    return steps


STEPS = _ramp_steps()


def texture(img, letters, rng):
    """letters: {(x, y): color letter}. Darker shifts are more common than lighter."""
    for (x, y), ch in letters.items():
        if rng.random() >= NOISE.get(ch, 0):
            continue
        dark, light = STEPS.get(COLORS[ch].lower(), (None, None))
        new = dark if (rng.random() < 0.65 or not light) else light
        if new and new.lower() != COLORS["O"].lower():
            img.putpixel((x, y), (*hex_to_rgb(new), 255))


# ------------------------------------------------------------------ arms
def limb(px, a, b, radius, color):
    """Thick line from a to b."""
    n = max(1, int(math.dist(a, b) * 4))
    for i in range(n + 1):
        f = i / n
        cx, cy = a[0] + (b[0] - a[0]) * f, a[1] + (b[1] - a[1]) * f
        r = math.ceil(radius)
        for dx in range(-r, r + 1):
            for dy in range(-r, r + 1):
                if dx * dx + dy * dy <= radius * radius + 0.3:
                    px[(round(cx + dx), round(cy + dy))] = color


def outline(px, color):
    for (x, y) in list(px):
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            if (x + dx, y + dy) not in px:
                px[(x + dx, y + dy)] = color


def arm(shoulder, elbow, hand, sleeve, skin, skin_hi, show_sleeve=True):
    px = {}
    limb(px, elbow, hand, 0.5, skin)              # forearm, 1 px line...
    for (x, y) in list(px):
        px[(x, y + 1)] = skin                     # ...made 2 px thick
    if show_sleeve:
        limb(px, shoulder, elbow, 1.2, sleeve)    # short sleeve, 3 px
    hx, hy = hand
    for dx, dy in ((0, 0), (1, 0), (0, 1), (1, 1)):
        px[(hx + dx, hy + dy)] = skin_hi          # 2x2 hand
    outline(px, RGB["O"])
    return px


def draw_arms(w, h, rng=None):
    sx, sy = PIVOT
    # far (left) arm: mostly hidden behind the body; forearm reaches the pump
    far = arm(None, (sx + 6, sy + 4), (sx + 19, sy + 1),
              None, RGB["s"], RGB["S"], show_sleeve=False)
    # near (right) arm: sleeve at the shoulder, elbow down, hand on the grip
    near = arm((sx, sy), (sx + 2, sy + 5), (sx + 8, sy + 1),
               RGB["T"], RGB["S"], RGB["L"])
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    letters = {}
    by_rgb = {v: k for k, v in RGB.items() if k in "TtSsL"}
    for layer in (far, near):
        for (x, y), c in layer.items():
            if 0 <= x < w and 0 <= y < h:
                img.putpixel((x, y), (*c, 255))
                if c in by_rgb:
                    letters[(x, y)] = by_rgb[c]
    if rng:
        texture(img, letters, rng)
    return img


def build():
    rng = random.Random(SEED)
    body = parse(BODY, rng)
    gun = parse(GUN, rng)
    arms = draw_arms(gun.width, gun.height, rng)
    return body, gun, arms


if __name__ == "__main__":
    for name, img in zip(("body", "shotgun", "arms"), build()):
        path = OUT / f"hunter_{name}.png"
        img.save(path)
        print(f"Saved {path}  {img.size}")
