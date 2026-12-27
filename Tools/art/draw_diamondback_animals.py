"""
Diamondback animals, side view facing right (Unity flips them for the other way).

  Prey, 10x10 (one grid cell):
    db_rat_0..1        cotton rat, nibble (head bobs)
    db_rabbit_0..1     cottontail, ear twitch
    db_squirrel_0..1   fox squirrel (dark with a white nose, like longleaf fox squirrels), tail flick
    db_quail_0..1      bobwhite, head bob
    db_quail_fly_0..1  bobwhite flushing, wings out
  Hawk, 22x12, facing up:
    db_hawk_shadow_0..1   soaring shadow, wingbeat (white: Unity tints it dark and see-through)
    db_hawk_0..1          red-tailed hawk for the carry-away, wingbeat

Prey are hand drawn in side view (they read much better than from above at this size).
The hawk is top-down, since it is overhead.
Preview: preview/db_animals.png, preview/db_animals_anim.gif
Run:  python Tools/art/draw_diamondback_animals.py
"""
import random
from pathlib import Path

from PIL import Image

from pixelize import hex_to_rgb

HERE = Path(__file__).parent
OUT = HERE / "out"
PREVIEW = HERE / "preview"

COL = {
    "O": "#1e120c",   # outline (bark 0)
    "e": "#0e0c16",   # eye (ink 0)
    # cotton rat: grizzled gray-brown
    "R": "#74452e", "r": "#a0684a", "t": "#3a2014",
    # cottontail: warm buff-brown, white tail
    "A": "#a46c48", "a": "#c99a6e", "W": "#f4f0e4", "k": "#7e4e32",
    # fox squirrel: black-gray with white nose and ears
    "F": "#252030", "f": "#5e5866", "g": "#8a8490", "s": "#8a8490",
    # bobwhite: chestnut and buff, white face stripe
    "Q": "#7e4e32", "q": "#c99a6e", "c": "#f3d47a",
    # red-tailed hawk: dark brown back, paler wing panels, rufous tail
    "H": "#3a2014", "h": "#7e4e32", "T": "#a75c1c", "b": "#5c3522",
    "n": "#3d3846",   # beak (ink 2)
    "w": "#f4f0e4",   # hawk's pale scapular spots (ink 6)
    "d": "#3a2014",   # dark band near the tip of the red tail (bark 1)
    # shadow (tinted in Unity)
    "S": "#ffffff",
}
RGB = {k: hex_to_rgb(v) + (255,) for k, v in COL.items()}


class Canvas:
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.px = [["."] * w for _ in range(h)]

    def ellipse(self, key, cx, cy, rx, ry):
        for y in range(self.h):
            for x in range(self.w):
                if ((x + 0.5 - cx) / rx) ** 2 + ((y + 0.5 - cy) / ry) ** 2 <= 1:
                    self.px[y][x] = key

    def dot(self, key, x, y):
        if 0 <= x < self.w and 0 <= y < self.h:
            self.px[y][x] = key

    def outline(self, skip=()):
        """Edge pixels of the shape become outline (keeps the size the same)."""
        new = [row[:] for row in self.px]
        for y in range(self.h):
            for x in range(self.w):
                k = self.px[y][x]
                if k == "." or k in skip:
                    continue
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    nx, ny = x + dx, y + dy
                    if not (0 <= nx < self.w and 0 <= ny < self.h) or self.px[ny][nx] == ".":
                        new[y][x] = "O"
                        break
        self.px = new

    def image(self, recolor=None):
        """recolor: {key: hex} swaps colors for a variant (e.g. a darker rat)."""
        pal = dict(RGB)
        for k, v in (recolor or {}).items():
            pal[k] = hex_to_rgb(v) + (255,)
        im = Image.new("RGBA", (self.w, self.h), (0, 0, 0, 0))
        for y in range(self.h):
            for x in range(self.w):
                k = self.px[y][x]
                if k != ".":
                    im.putpixel((x, y), pal[k])
        return im


def speckle(cv, keys, light, chance, seed):
    """Grizzled fur / mottled feathers: sprinkle a lighter color over the body."""
    rng = random.Random(seed)
    for y in range(cv.h):
        for x in range(cv.w):
            if cv.px[y][x] in keys and rng.random() < chance:
                cv.px[y][x] = light


def grid(rows):
    cv = Canvas(len(rows[0]), len(rows))
    cv.px = [list(r) for r in rows]
    return cv


# ---- prey: side view, facing right, 10x10, feet on the bottom rows ----

RAT = [[
    "............",
    "........OO..",
    ".....OOOOrO.",
    "....ORrRRROO",
    "...ORRRRReOO",
    "ttORRRrRRRRO",
    "...ORRRRRRO.",
    "....OO..OO..",
]]
RAT.append(None)          # frame 1 (nibble) is made from frame 0: head dips a pixel

RABBIT = [[
    "........OO....",
    ".......OkO.OO.",
    ".......OkOOkO.",
    "........OkkO..",
    "......OOAAAOO.",
    "...OOOAAAAAeO.",
    "..OAAaAAAAAAAO",
    ".OAAAAAaAAAAO.",
    "OWOAaAAAAAAO..",
    "OWOAAAAaAAAO..",
    ".OAAAAAAAAO...",
    "..OOOOOOOOO...",
], [
    "..............",
    ".......OO.....",
    "......OkOOOO..",
    ".......OkkkkO.",
    "......OOAAAOO.",
    "...OOOAAAAAeO.",
    "..OAAaAAAAAAAO",
    ".OAAAAAaAAAAO.",
    "OWOAaAAAAAAO..",
    "OWOAAAAaAAAO..",
    ".OAAAAAAAAO...",
    "..OOOOOOOOO...",
]]                       # frame 1: one ear swings back

SQUIRREL = [[             # sitting up, tail standing up behind in an S, tip curled out
    "..OOOO..........",
    ".OggggO.........",
    "OgffffgO........",
    "OffOOfffO.......",
    "OfO..OffO...OO..",
    ".O...OffO..OWO..",
    ".....OffO.OFFFO.",
    "....OfffOOFFFFFO",
    "...OfffOsOFFFFWO",
    "...OffOssOFFFOO.",
    "..OfffOsssOOO...",
    "..OffOsssssO....",
    "..OfffOssssO....",
    "...OffOsssOsO...",
    "....OOOOOOOOO...",
]]
SQUIRREL.append(None)    # frame 1 (tail flick) is made from frame 0: tail drops a pixel

QUAIL = [[
    "..............",
    "..............",
    "......OOO.....",
    ".....OQQQO....",
    "....OOcceOn...",
    "..OOQQQccO....",
    ".OQqQQqQOO....",
    "OQQQqQQQO.....",
    ".OOQQqQO......",
    "...OOOO.......",
], [
    "..............",
    "..............",
    "..............",
    "........OOO...",
    "....OOOOQQQO..",
    "..OOQQQOcceOn.",
    ".OQqQQqQQccO..",
    "OQQQqQQQQOO...",
    ".OOQQqQO......",
    "...OOOO.......",
]]                       # frame 1: head dips forward to peck

QUAIL_FLY = [[
    "..O.........",
    ".OqO........",
    ".OqqO.......",
    "..OqqO.OOO..",
    "...OqqOQQeOn",
    "..OOQQQQcO..",
    ".OQqQQqQO...",
    "OQQQqQQO....",
    ".OOOOOO.....",
    "............",
], [
    "............",
    "............",
    "......OOO...",
    "....OOOQQeOn",
    "..OOQQQQcO..",
    ".OQqQQqQO...",
    "OQqqqqqqO...",
    ".OqqqqqO....",
    "..OqqqO.....",
    "...OOO......",
]]                       # frame 0 wings up, frame 1 wings down


def prey(rows):
    return grid(rows).image()


def head_dip(rows, from_x):
    """Copy of a frame with everything at x >= from_x moved down 1 px (not the feet row)."""
    out = [list(r) for r in rows]
    h = len(rows)
    for x in range(from_x, len(rows[0])):
        col = [rows[y][x] for y in range(h - 1)]
        for y in range(h - 1):
            out[y][x] = col[y - 1] if y > 0 else "."
    return ["".join(r) for r in out]


RAT[1] = head_dip(RAT[0], 8)


def tail_flick(rows, to_x, rows_down):
    """Copy with the tail (x < to_x, top rows_down rows) moved down 1 px."""
    out = [list(r) for r in rows]
    for x in range(to_x):
        for y in range(rows_down - 1, -1, -1):
            out[y + 1][x] = rows[y][x] if rows[y][x] != "." or y + 1 >= rows_down else out[y + 1][x]
        out[0][x] = "."
    return ["".join(r) for r in out]


SQUIRREL[1] = tail_flick(SQUIRREL[0], 9, 6)
for frames in (RAT, RABBIT, SQUIRREL, QUAIL):
    for f in frames:
        assert len(set(len(r) for r in f)) == 1, f


# ---- hawk: top-down, facing up, 24x16. '#' = wing, 'B' = body/head, 'T' = tail ----

HAWK = [[                # smooth leading edge; the spread "finger" feathers trail back at the tips
    "..........BB..........",
    ".........BBBB.........",
    "..........BB..........",
    "....#####.BB.#####....",
    "..########BB########..",
    ".####################.",
    "######################",
    "#.#.#####BBBB#####.#.#",
    "#.#...###BBBB###...#.#",
    ".........TBBT.........",
    "........TTTTTT........",
    "........TTTTTT........",
    "........TTTTTT........",
    ".........TTTT.........",
], [
    "..........BB..........",
    ".........BBBB.........",
    "..........BB..........",
    "......###.BB.###......",
    "....######BB######....",
    "...################...",
    "..##################..",
    "..#.#.###BBBB###.#.#..",
    "..#.#..##BBBB##..#.#..",
    ".........TBBT.........",
    "........TTTTTT........",
    "........TTTTTT........",
    "........TTTTTT........",
    ".........TTTT.........",
]]                       # frame 1: wings raised, shorter from above


def hawk(frame, shadow):
    rows = HAWK[frame]
    cv = grid(rows)
    if shadow:
        cv.px = [["S" if k != "." else "." for k in row] for row in cv.px]
        return cv.image()
    w = len(rows[0])
    for y, row in enumerate(cv.px):
        for x, k in enumerate(row):
            if k == "#":
                # paler band along the front of the inner wing, dark tips
                cv.px[y][x] = "h" if (y == 4 and 4 < x < w - 5) else "H"
            elif k == "B":
                cv.px[y][x] = "b"
    cv.outline()
    cv.px[0][10] = cv.px[0][11] = "n"   # dark hooked beak at the front
    # brick-red tail with a dark band near the tip
    last = max(y for y in range(len(rows)) if "T" in rows[y])
    for x in range(len(rows[0])):
        if cv.px[last - 1][x] == "T":
            cv.px[last - 1][x] = "d"
    return cv.image()


# ---- variants: (name, recolor, frames) ----

def blank_top(frames, row1):
    """Marsh rabbit: shorter ears (drop the top row of the ears)."""
    out = []
    for f in frames:
        f = list(f)
        f[0] = "." * len(f[0])
        if row1 is not None and f is not None:
            f[1] = row1
        out.append(f)
    return out


RABBIT.append(head_dip(RABBIT[0], 9))          # frame 2: head down to graze
MARSH = blank_top(RABBIT[:1], "........OO.OO.") + blank_top(RABBIT[1:2], None) + [None]
MARSH[2] = head_dip(MARSH[0], 9)

VARIANTS = {
    "rat": [("brown", {}, RAT),
            ("dark", {"R": "#4d2c1f", "r": "#8a8490"}, RAT)],
    "rabbit": [("cottontail", {}, RABBIT),
               ("marsh", {"A": "#5c3522", "a": "#7e4e32", "W": "#8a8490", "k": "#3a2014"}, MARSH)],
    "squirrel": [("gray", {}, SQUIRREL),
                 ("black", {"s": "#252030", "f": "#3d3846", "g": "#5e5866"}, SQUIRREL),
                 ("buff", {"s": "#c99a6e", "f": "#a46c48", "g": "#c99a6e"}, SQUIRREL)],
    "quail": [("male", {"c": "#f4f0e4"}, QUAIL),
              ("female", {"c": "#dfb24e"}, QUAIL)],
}


def save_all():
    OUT.mkdir(exist_ok=True)
    s = {}
    for animal, vs in VARIANTS.items():
        for vname, recolor, frames in vs:
            for f, rows in enumerate(frames):
                s[f"db_{animal}_{vname}_{f}"] = grid(rows).image(recolor)
    for f in range(2):
        s[f"db_quail_fly_{f}"] = prey(QUAIL_FLY[f])
        s[f"db_hawk_shadow_{f}"] = hawk(f, True)
        s[f"db_hawk_{f}"] = hawk(f, False)
    for k, im in s.items():
        im.save(OUT / f"{k}.png")
    return s


SAND = hex_to_rgb("#c2bcb6") + (255,)


def board(s, frame):
    """Every variant on a strip of sand at game size: one row per animal, then the hawk."""
    im = Image.new("RGBA", (70, 92), SAND)
    for row, (animal, vs) in enumerate(VARIANTS.items()):
        for i, (vname, _, frames) in enumerate(vs):
            sp = s[f"db_{animal}_{vname}_{min(frame, len(frames) - 1)}"]
            cx = 10 + i * 20
            im.alpha_composite(sp, (cx - sp.width // 2, 18 + row * 17 - sp.height))
    sh = s[f"db_hawk_shadow_{frame % 2}"].copy()
    dark = Image.new("RGBA", sh.size, (0, 0, 0, 255))
    dark.putalpha(sh.getchannel("A").point(lambda v: v * 40 // 100))
    im.alpha_composite(dark, (4, 76))
    im.alpha_composite(s[f"db_hawk_{frame % 2}"], (40, 76))
    im.alpha_composite(s[f"db_quail_fly_{frame % 2}"], (58, 54))
    return im


if __name__ == "__main__":
    s = save_all()
    PREVIEW.mkdir(exist_ok=True)
    b = board(s, 0)
    b.resize((b.width * 8, b.height * 8), Image.NEAREST).save(PREVIEW / "db_animals.png")
    frames = [board(s, f).resize((70 * 8, 92 * 8), Image.NEAREST).convert("P") for f in (0, 1, 0, 2)]
    frames[0].save(PREVIEW / "db_animals_anim.gif", save_all=True, append_images=frames[1:], duration=400, loop=0)
    print("Saved", len(s), "animal sprites and previews db_animals.png, db_animals_anim.gif")
