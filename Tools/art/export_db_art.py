"""
Diamondback: everything the game needs from the ChatGPT art, in final form, into out/db_final/.

  db_sand.png              sand tile (the game tiles it from a random offset, maybe mirrored)
  db_decor_NN.png          needle bundles and cones (the game scatters them in drifts)
  db_wiregrass_T_F.png     tuft T (0-7), wind frame F (0 still, 1 leaning, 2 leaning more).
                           Every frame is 2 px wider than the tuft so the base never moves.
  db_burrow.png            gopher tortoise burrow (the hole goes on the burrow cell)
  db_puff_0..2.png         little sand puff when an animal pops in

Preview: preview/db_wind.gif (the board with the grass swaying).
Run:  python Tools/art/export_db_art.py
"""
import math
import random
from pathlib import Path

from PIL import Image

import process_db_burrow as pb
import process_db_ground as pg
import process_db_wiregrass as pw

HERE = Path(__file__).parent
FINAL = HERE / "out" / "db_final"
LEAN = 2        # pixels the tuft tops move in the wind


def lean(t, k):
    """Shift each row right by up to k pixels: nothing at the base, the most at the top."""
    out = Image.new("RGBA", (t.width + LEAN, t.height), (0, 0, 0, 0))
    for y in range(t.height):
        up = (t.height - 1 - y) / max(1, t.height - 1)              # 0 at the base, 1 at the top
        dx = round(k * up ** 1.5)
        out.paste(t.crop((0, y, t.width, y + 1)), (dx, y))
    return out


def puff():
    """3 frames of a small sand puff: a tight cloud, a ring breaking up, a few specks."""
    light, mid = (244, 236, 222, 255), (214, 198, 180, 255)
    frames = []
    rng = random.Random(4)
    for f, (rx, ry, keep) in enumerate(((3, 1.5, 0.95), (5.5, 2.3, 0.6), (7, 2.8, 0.25))):
        im = Image.new("RGBA", (16, 7), (0, 0, 0, 0))
        for y in range(7):
            for x in range(16):
                d = ((x - 7.5) / rx) ** 2 + ((y - 3.5) / ry) ** 2
                inner = 0 if f == 0 else 0.45
                if inner <= d <= 1 and rng.random() < keep:
                    im.putpixel((x, y), light if y < 4 else mid)
        frames.append(im)
    return frames


def wind_gif(sand, decor, tuft_frames, bur, hole):
    """The board with a gust rolling across the grass (same timing idea as the game)."""
    ground = pg.layout(sand, decor, random.Random(5))
    rng = random.Random(3)
    cells = [(rng.randrange(30), rng.randrange(15)) for _ in range(120)]
    burrows = [(6, 3), (22, 11)]
    keep_out = []
    base = Image.new("RGBA", (300, 150))
    base.paste(ground, (0, 0))
    for bx, by in burrows:
        x, y = int(bx * 10 + 5 - hole[0]), int(by * 10 + 5 - hole[1])
        base.alpha_composite(bur, (x, y))
        keep_out.append((x, y, x + bur.width, y + bur.height))
    placed = []
    for gx, gy in sorted(set(cells), key=lambda p: p[1]):
        t = rng.randrange(len(tuft_frames))
        w, h = tuft_frames[t][0].size
        x, y = gx * 10 + 5 - (w - LEAN) // 2, gy * 10 + 10 - h + 1
        if any(x < x1 and x + w > x0 and y < y1 and y + h > y0 for x0, y0, x1, y1 in keep_out):
            continue
        placed.append((t, x, y, gx))
    frames = []
    n = 70                                                              # about 7.7 s: one gust, then calm
    for i in range(n):
        im = base.copy()
        front = i * 1.2 - 4                                             # the gust's front, in cells, rolling right
        for t, x, y, gx in placed:
            d = front - gx                                              # how long since the gust reached this tuft
            f = 2 if 0 <= d < 3 else 1 if -1 <= d < 6 else 0
            im.alpha_composite(tuft_frames[t][f], (x, max(0, y)) if y >= 0 else (x, 0))
        frames.append(im.resize((900, 450), Image.NEAREST).convert("P", palette=Image.ADAPTIVE))
    frames[0].save(HERE / "preview" / "db_wind.gif", save_all=True, append_images=frames[1:], duration=110, loop=0)


if __name__ == "__main__":
    FINAL.mkdir(parents=True, exist_ok=True)
    for f in FINAL.glob("*.png"):
        f.unlink()
    sand, decor = pg.build()
    sand.save(FINAL / "db_sand.png")
    for i, d in enumerate(decor):
        d.save(FINAL / f"db_decor_{i:02d}.png")
    tuft_frames = []
    for i, t in enumerate(pw.tufts(pw.SCALES["half"], pw.TALLER, pw.FINE)):
        fr = [lean(t, k) for k in range(LEAN + 1)]
        for k, im in enumerate(fr):
            im.save(FINAL / f"db_wiregrass_{i}_{k}.png")
        tuft_frames.append(fr)
    bur, hole = pb.burrow()
    bur.save(FINAL / "db_burrow.png")
    for i, im in enumerate(puff()):
        im.save(FINAL / f"db_puff_{i}.png")
    wind_gif(sand, decor, tuft_frames, bur, hole)
    print(f"{len(list(FINAL.glob('*.png')))} files in {FINAL}; burrow {bur.size} hole {hole}")
    print("tufts", [fr[0].size for fr in tuft_frames])
