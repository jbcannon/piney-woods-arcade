"""Swim frames for Turtle Drift critters: the tail sweeps side to side (seen from the side it shortens and
lengthens) while the head stays steady. All pieces face right (tail on the left).
Writes turtle_drift/unified/<name>_swim_<i>.png and preview/turtle_swim.gif."""
from pathlib import Path
import numpy as np
from PIL import Image

HERE = Path(__file__).parent
UNI = HERE / "turtle_drift" / "unified"
FRAMES = 16


def swim(name, squeeze, tail=0.45, bob=0, head=0.25, recoil=0):
    """Tails sweep side to side, so from the side the tail looks shorter as it swings toward or away from us
    and long again as it passes straight back. tail: the share of the body (from the left) that turns.
    squeeze: how much shorter the tail gets at the end of a sweep. The far-side sweep is shaded a little darker.
    bob: whole-body rise and fall (floating gator). head, recoil: the front share of the body swings a little the
    other way with each beat (recoil x squeeze), so the snout shortens slightly too."""
    a = np.asarray(Image.open(UNI / f"{name}.png").convert("RGBA")).astype(float)
    H, W = a.shape[:2]
    T = int(W * tail)                                        # column where the bend starts
    frames = []
    for f in range(FRAMES):
        ph = 2 * np.pi * f / FRAMES
        k = 1 - squeeze * abs(np.sin(ph))                    # 1 = full length, smaller = turned
        out = np.zeros((H + 2 * bob, W, 4))
        dy = bob + int(round(bob * np.sin(ph / 2)))
        Hs = int(W * (1 - head))                             # column where the head starts
        out[dy:dy + H, T:Hs] = a[:, T:Hs]
        kh = 1 - squeeze * recoil * abs(np.sin(ph))
        for x in range(Hs, W):
            src = Hs + (x - Hs) / kh                         # squeeze the head toward the body
            if src < W:
                out[dy:dy + H, x] = a[:, int(src)]
        for x in range(T):
            src = T - (T - x) / k                            # squeeze the tail toward the body
            if src >= 0:
                c = a[:, int(src)].copy()
                if np.sin(ph) < 0: c[:, :3] *= 1 - 0.18 * (T - x) / T   # far-side sweep: a touch darker
                out[dy:dy + H, x] = c
        im = Image.fromarray(out.astype(np.uint8), "RGBA")
        im.save(UNI / f"{name}_swim_{f}.png")
        frames.append(im)
    return frames


sets = {
    "shoal_bass": swim("shoal_bass", 0.18, 0.3),
    "sunfish": swim("sunfish", 0.18, 0.28),
    "gar": swim("gar", 0.15, 0.25),
    "alligator": swim("alligator", 0.12, 0.4, bob=1, recoil=0.35),
}
# preview: all side by side on water, 4x, looping
W = sum(fr[0].width + 10 for fr in sets.values()) + 10
H = max(fr[0].height for fr in sets.values()) + 10
gif = []
for f in range(FRAMES * 2):
    s = Image.new("RGBA", (W, H), (92, 178, 164, 255)); x = 10
    for fr in sets.values():
        s.alpha_composite(fr[f % FRAMES], (x, 5)); x += fr[0].width + 10
    gif.append(s.resize((W * 4, H * 4), Image.NEAREST).convert("RGB"))
gif[0].save(HERE / "preview" / "turtle_swim.gif", save_all=True, append_images=gif[1:], duration=120, loop=0)
print("ok")

# preview only: fish also drift 1 px up and down, slowly (one rise and fall every 4 tail beats, each fish
# at its own timing). In the game the critter's movement script does this, not extra frames.
fish = ["shoal_bass", "sunfish", "gar"]
gif = []
for f in range(FRAMES * 4):
    s = Image.new("RGBA", (W, H), (92, 178, 164, 255)); x = 10
    for i, n in enumerate(fish):
        dy = int(round(np.sin(2 * np.pi * f / (FRAMES * 4) + i * 2.1)))
        s.alpha_composite(sets[n][f % FRAMES], (x, 5 + dy)); x += sets[n][0].width + 10
    gif.append(s.resize((W * 4, H * 4), Image.NEAREST).convert("RGB"))
gif[0].save(HERE / "preview" / "turtle_swim_drift.gif", save_all=True, append_images=gif[1:], duration=120, loop=0)
