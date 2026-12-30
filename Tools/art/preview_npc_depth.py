"""Mock: critters pushed back at two depths (behind the mid or near layer, hazier and smaller when far)."""
from pathlib import Path
import numpy as np
from PIL import Image
HERE = Path(__file__).parent; UNI = HERE / "turtle_drift" / "unified"; RAW = HERE / "turtle_drift" / "raw"
WATER = np.array([92, 178, 164]); HAZE = np.array([120, 190, 178])
img = lambda n: Image.open(UNI / f"{n}.png").convert("RGBA")
far = Image.open(RAW / "1_far_try2_loop.png").convert("RGBA")
mid = Image.open(RAW / "2_mid_loop.png").convert("RGBA")
near = Image.open(RAW / "3_near_loop.png").convert("RGBA")
turtle = Image.open(HERE.parent.parent / "Assets/Games/TurtleDrift/Sprites/Turtle/turtle_idle_sheet.png").convert("RGBA").crop((0, 0, 72, 38))

def depth(name, d, flip=False):
    """d=1 far: 60% size, heavy haze, flat. d=2 middle: 80% size, medium haze."""
    i = img(name)
    if flip: i = i.transpose(Image.FLIP_LEFT_RIGHT)
    s, amt = {1: (0.6, 0.5), 2: (0.8, 0.3)}[d]
    i = i.resize((max(1, round(i.width * s)), max(1, round(i.height * s))), Image.NEAREST)
    a = np.asarray(i).astype(float); a[..., :3] = a[..., :3] * (1 - amt) + HAZE * amt
    return Image.fromarray(a.astype(np.uint8), "RGBA")

def screen(off, behind_mid, behind_near, front):
    s = Image.new("RGBA", (320, 180))
    for x in range(-int(off * .3) % far.width - far.width, 320, far.width): s.alpha_composite(far, (x, 0))
    for x, y, i in behind_mid: s.alpha_composite(i, (x, y))
    for x in range(-int(off * .6) % mid.width - mid.width, 320, mid.width): s.alpha_composite(mid, (x, 180 - mid.height))
    for x, y, i in behind_near: s.alpha_composite(i, (x, y))
    for x in range(-off % near.width - near.width, 320, near.width): s.alpha_composite(near, (x, 180 - near.height))
    for x, y, i in front: s.alpha_composite(i, (x, y))
    return s

WL = 49
a = screen(0, [(120, 92, depth("shoal_bass", 1, True)), (180, 116, depth("gar", 1))],
              [(196, 136, depth("crayfish", 2))],
           [(168, -8, img("hang_limb")), (76, 180 - img("stand_stump").height, img("stand_stump")), (14, 70, turtle)])
b = screen(160, [(150, 104, depth("sunfish", 1))],
                [(190, 112, depth("shoal_bass", 2))],
           [(10, WL - 8, img("hang_snag")), (200, 180 - img("stand_knees").height, img("stand_knees")), (110, 60, turtle)])
m = Image.new("RGBA", (644, 180), (20, 20, 24, 255)); m.alpha_composite(a, (0, 0)); m.alpha_composite(b, (324, 0))
m.resize((644 * 3, 540), Image.NEAREST).save(HERE / "preview" / "turtle_npc_depth.png"); print("ok")
