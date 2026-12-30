"""Turtle Drift river: GIF of the canopy light beams over the scrolling layers -> preview/light_beams.gif
(mirrors the LightBeam timing in RiverArt.cs)."""
from pathlib import Path
from PIL import Image
import numpy as np, math, random
HERE = Path(__file__).parent
R = HERE / "../../Assets/Games/TurtleDrift/Resources/River"
L = lambda n: Image.open(R / f"{n}.png").convert("RGBA")
random.seed(4)
far, mid, near = L("layer_far"), L("layer_mid"), L("layer_near")
B = [L(f"light_beam_{i}") for i in range(3)]
S = [L(f"surface_line_{i}") for i in range(8)]
FPS, T, scroll = 12, 10, 2.0 * 18
sstep = lambda x: (lambda c: c * c * (3 - 2 * c))(max(0, min(1, x)))
beams, timer, frames = [], 0.5, []
for f in range(FPS * T):
    t, dt = f / FPS, 1 / FPS
    timer -= dt
    if timer <= 0:
        timer = random.uniform(2.5, 6)
        if len(beams) < 3:
            beams.append(dict(img=random.choice(B), x=random.uniform(20, 300), born=t, life=random.uniform(6, 11),
                              p1=random.uniform(0, 10), p2=random.uniform(0, 10)))
    s = Image.new("RGBA", (320, 180))
    def tile(img, speed, y):
        x = -((t * speed) % img.width)
        while x < 320: s.alpha_composite(img, (int(round(x)), y)); x += img.width
    tile(far, scroll * 0.3, -18); tile(mid, scroll * 0.5, 180 - mid.height - 7); tile(near, scroll, 180 - near.height)
    for b in beams[:]:
        a = t - b["born"]
        if a >= b["life"]: beams.remove(b); continue
        b["x"] -= scroll * 0.3 * dt
        k = max(0, min(1, min(sstep(a / 2), sstep((b["life"] - a) / 2.5)) *
                       (0.8 + 0.12 * math.sin(a * 1.7 + b["p1"]) + 0.08 * math.sin(a * 3.3 + b["p2"]))))
        al = np.asarray(b["img"]).copy(); al[..., 3] = (al[..., 3] * k).astype(np.uint8)
        lay = Image.new("RGBA", (320, 180)); lay.paste(Image.fromarray(al, "RGBA"), (int(b["x"]), 31)); s.alpha_composite(lay)
    tile(S[int(t * 6) % 8], scroll, 28)
    frames.append(s.convert("RGB").resize((640, 360), Image.NEAREST))
frames[0].save(HERE / "preview/light_beams.gif", save_all=True, append_images=frames[1:], duration=int(1000 / FPS), loop=0)
