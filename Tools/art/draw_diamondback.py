"""
Diamondback (Snake game) sprites: eastern diamondback rattlesnake, seen from above.
Each tile is one 10x10 grid cell. Unity rotates them in 90 degree steps (exact for pixel art).

Body tiles come from one pattern formula (diamond chain along the back), so the
pattern lines up the same on straight pieces and corners:
  straight   connects left and right edges            (rotate 90 for up/down)
  corner     connects left and bottom edges           (rotate for the other 3)
  bulge_*    same, fatter, for a meal moving down the body
Head and tail are drawn by hand, facing right:
  head_0..2  tongue flick: no tongue, short, forked
  tail_0..1  rattle shake (rattle shifts 1 px side to side); body joins on the left

Output: Tools/art/out/db_*.png
Preview: preview/db_snake_tiles.png, preview/db_snake_board.png, preview/db_snake_anim.gif
Run:  python Tools/art/draw_diamondback.py
"""
import math
from pathlib import Path

from PIL import Image

from pixelize import hex_to_rgb

HERE = Path(__file__).parent
OUT = HERE / "out"
PREVIEW = HERE / "preview"
CELL = 10

# colors (from palette.json ramps)
COL = {
    "O": "#1e120c",   # outline (bark 0)
    "B": "#75621c",   # base olive brown (straw 1)
    "D": "#3a2014",   # dark diamond (bark 1)
    "L": "#7e4e32",   # diamond center, brown (bark 3)
    "C": "#f3d47a",   # cream diamond border (straw 5)
    "E": "#0e0c16",   # eye (ink 0)
    "T": "#c8322c",   # tongue (red 2)
    "R": "#c99a6e",   # rattle, buff (bark 5)
    "r": "#7e4e32",   # rattle groove (bark 3)
    "G": "#1e120c",   # tail band dark (bark 0)
    "g": "#8a8490",   # tail band ash gray (ink 4)
}
RGB = {k: hex_to_rgb(v) + (255,) for k, v in COL.items()}


# Straight body piece, hand drawn, running left to right. One diamond per cell,
# tip to tip with the next cell's diamond, like the real chain down the back.
STRAIGHT = [
    "..........",
    "OOOOOOOOOO",
    "BBBCDDCBBB",
    "BBCDDDDCBB",
    "CDDDLLDDDC",
    "CDDDLLDDDC",
    "BBCDDDDCBB",
    "BBBCDDCBBB",
    "OOOOOOOOOO",
    "..........",
]
# Fat piece for a meal moving down the body: same pattern, one extra row each side.
BULGE = [
    "OOOOOOOOOO",
    "BBBBCCBBBB",
    "BBBCDDCBBB",
    "BBCDDDDCBB",
    "CDDDLLDDDC",
    "CDDDLLDDDC",
    "BBCDDDDCBB",
    "BBBCDDCBBB",
    "BBBBCCBBBB",
    "OOOOOOOOOO",
]


def corner_from(straight):
    """Bend a straight piece around the bottom-left corner (joins the left and bottom edges).
    Each pixel looks up the straight piece at the same distance along / across the body."""
    im = Image.new("RGBA", (CELL, CELL), (0, 0, 0, 0))
    for y in range(CELL):
        for x in range(CELL):
            dx, dy = x + 0.5, CELL - (y + 0.5)
            r = math.hypot(dx, dy)
            sy = int(math.floor(CELL / 2 - (r - CELL / 2)))       # across: outer edge = top row
            sx = int(math.atan2(dx, dy) / (math.pi / 2) * CELL)    # along: left edge -> bottom edge
            if 0 <= sy < CELL and 0 <= sx < CELL:
                px = straight.getpixel((min(sx, CELL - 1), sy))
                if px[3]:
                    im.putpixel((x, y), px)
    return im


# Head is 14 px wide: the 10 px cell plus 4 px in front (snout tip and tongue).
# In Unity its pivot is the middle of the cell part (x 5 of 14).
# Broad triangle, pale stripe behind each eye, dark crown mark. Top half, mirrored below.
HEAD_TOP = [
    "..OOOO........",
    "OOOCCCOO......",
    "BBDBBBCCOO....",
    "BBDDBBBBECO...",
    "BBBDLBBBBBBO..",
]
HEAD = HEAD_TOP + HEAD_TOP[::-1]

# Baby (newborn) set: slimmer body (6 px), narrower head, a single "button" instead of a rattle.
YOUNG_STRAIGHT = [
    "..........",
    "..........",
    "OOOOOOOOOO",
    "BBBCDDCBBB",
    "CDDDLLDDDC",
    "CDDDLLDDDC",
    "BBBCDDCBBB",
    "OOOOOOOOOO",
    "..........",
    "..........",
]
YOUNG_HEAD_TOP = [               # no wide jaws: same width as the body, rounded snout
    "..............",
    "..............",
    "OOOOOOOO......",
    "BBDBBBCEO.....",
    "BBBDLBBBBO....",
]
YOUNG_HEAD = YOUNG_HEAD_TOP + YOUNG_HEAD_TOP[::-1]


def from_rows(rows):
    im = Image.new("RGBA", (len(rows[0]), len(rows)), (0, 0, 0, 0))
    for y, row in enumerate(rows):
        for x, c in enumerate(row):
            if c != ".":
                im.putpixel((x, y), RGB[c])
    return im


TONGUE = [
    [],                                   # 0: tongue in
    [(12, 4), (12, 5)],                   # 1: tip out
    [(12, 4), (12, 5), (13, 3), (13, 6)], # 2: all the way out, forked
]


def head(frame, young=False):
    im = from_rows(YOUNG_HEAD if young else HEAD)
    shift = -2 if young else 0           # the baby's snout ends 2 px sooner
    for x, y in TONGUE[frame]:
        im.putpixel((x + shift, y), RGB["T"])
    return im


def young_tail(frame):
    """Baby tail: tapers to a single buff button (newborns have no full rattle yet)."""
    shift = (0, 1)[frame]
    rows = [["."] * CELL for _ in range(CELL)]
    for x in range(7):
        hw = (3, 3, 2.5, 2.5, 2, 2, 1.5)[x]
        band = "G" if x in (0, 1, 4) else ("g" if x < 6 else "G")
        for y in range(CELL):
            t = y + 0.5 - CELL / 2
            if abs(t) <= hw:
                rows[y][x] = "O" if abs(t) > hw - 1 else band
    for x, hw in ((7, 1.5), (8, 1.5)):
        for y in range(CELL):
            t = y + 0.5 - CELL / 2 - shift
            if abs(t) <= hw:
                rows[y][x] = "O" if abs(t) > hw - 1 or x == 8 else "R"
    return from_rows(["".join(r) for r in rows])


def tail(frame):
    """Body joins on the left; tapers through dark and light bands to a rattle on the right."""
    shift = (0, 1)[frame]  # rattle shakes up and down one pixel
    rows = [["."] * CELL for _ in range(CELL)]
    # taper: x 0..4, dark and ash-gray rings like a real diamondback's tail
    for x in range(5):
        hw = (4, 4, 3.5, 3.5, 3)[x]
        band = "G" if x in (0, 1, 3) else "g"
        for y in range(CELL):
            t = y + 0.5 - CELL / 2
            if abs(t) <= hw:
                rows[y][x] = "O" if abs(t) > hw - 1 else band
    # rattle: x 5..9, buff buttons with dark grooves, getting smaller toward the tip
    for x, hw in ((5, 2.5), (6, 2.5), (7, 2), (8, 2), (9, 1.5)):
        for y in range(CELL):
            t = y + 0.5 - CELL / 2 - (shift if x >= 6 else 0)
            if abs(t) <= hw:
                edge = abs(t) > hw - 1 or x == 9
                rows[y][x] = "O" if edge else ("r" if x in (6, 8) else "R")
    return from_rows(["".join(r) for r in rows])


def save_all():
    OUT.mkdir(exist_ok=True)
    sprites = {
        "db_straight": from_rows(STRAIGHT),
        "db_corner": corner_from(from_rows(STRAIGHT)),
        "db_bulge_straight": from_rows(BULGE),
        "db_bulge_corner": corner_from(from_rows(BULGE)),
    }
    for f in range(3):
        sprites[f"db_head_{f}"] = head(f)
    for f in range(2):
        sprites[f"db_tail_{f}"] = tail(f)
    sprites["db_young_straight"] = from_rows(YOUNG_STRAIGHT)
    sprites["db_young_corner"] = corner_from(from_rows(YOUNG_STRAIGHT))
    for f in range(3):
        sprites[f"db_young_head_{f}"] = head(f, young=True)
    for f in range(2):
        sprites[f"db_young_tail_{f}"] = young_tail(f)
    for name, im in sprites.items():
        im.save(OUT / f"{name}.png")
    # a baby's meal bulge is just the adult-width piece (not saved twice)
    sprites["db_young_bulge_straight"] = sprites["db_straight"]
    sprites["db_young_bulge_corner"] = sprites["db_corner"]
    return sprites


# ---------- previews ----------

GROUND = hex_to_rgb("#c2bcb6") + (255,)   # ink 5, placeholder pale sand


def place(board, im, cell, rot):
    """rot = degrees counter-clockwise, like Unity's Z rotation. Wide sprites (the head)
    rotate around the middle of their first 10 px, the cell."""
    if im.width == CELL:
        board.alpha_composite(im.rotate(rot), (cell[0] * CELL, cell[1] * CELL))
        return
    pad = Image.new("RGBA", (2 * im.width, 2 * im.width), (0, 0, 0, 0))
    c = im.width                                   # pivot lands at (c, c) in the pad
    pad.alpha_composite(im, (c - CELL // 2, c - CELL // 2))
    pad = pad.rotate(rot, center=(c, c))
    board.alpha_composite(pad, (cell[0] * CELL + CELL // 2 - c, cell[1] * CELL + CELL // 2 - c))


def snake_on_board(sprites, path, bulges=(), head_frame=2, tail_frame=0, pre="db_"):
    """path: list of (x, y) cells, head first, y down."""
    w = max(x for x, _ in path) + 3
    h = max(y for _, y in path) + 2
    board = Image.new("RGBA", (w * CELL, h * CELL), GROUND)
    dirs = {(1, 0): 0, (0, -1): 90, (-1, 0): 180, (0, 1): 270}   # facing -> rotation
    for i, c in enumerate(path):
        if i == 0:
            f = (c[0] - path[1][0], c[1] - path[1][1])
            place(board, sprites[f"{pre}head_{head_frame}"], c, dirs[f])
        elif i == len(path) - 1:
            f = (c[0] - path[i - 1][0], c[1] - path[i - 1][1])   # tail points away from the body
            place(board, sprites[f"{pre}tail_{tail_frame}"], c, dirs[f])
        else:
            a = (path[i - 1][0] - c[0], path[i - 1][1] - c[1])
            b = (path[i + 1][0] - c[0], path[i + 1][1] - c[1])
            fat = "bulge_" if i in bulges else ""
            if a[0] == -b[0] and a[1] == -b[1]:
                place(board, sprites[f"{pre}{fat}straight"], c, 0 if a[1] == 0 else 90)
            else:
                # base corner joins left (-1,0) and bottom (0,1); rotate to match
                pair = {a, b}
                rot = {frozenset({(-1, 0), (0, 1)}): 0, frozenset({(0, 1), (1, 0)}): 90,
                       frozenset({(1, 0), (0, -1)}): 180, frozenset({(0, -1), (-1, 0)}): 270}[frozenset(pair)]
                place(board, sprites[f"{pre}{fat}corner"], c, rot)
    return board


def demo_path():
    # a wiggly snake, head at top right
    p = [(9, 1), (8, 1), (7, 1), (6, 1), (6, 2), (6, 3), (5, 3), (4, 3), (3, 3), (3, 2), (2, 2),
         (1, 2), (1, 3), (1, 4), (1, 5), (2, 5), (3, 5), (4, 5), (5, 5), (6, 5), (7, 5), (7, 4), (8, 4), (9, 4)]
    return p


def previews(sprites):
    PREVIEW.mkdir(exist_ok=True)
    # tile sheet
    names = [n for n in sprites if "young_bulge" not in n]
    sheet = Image.new("RGBA", (len(names) * 16, 14), (60, 60, 60, 255))
    for i, n in enumerate(names):
        sheet.alpha_composite(sprites[n], (i * 16 + 2, 2))
    sheet.resize((sheet.width * 10, sheet.height * 10), Image.NEAREST).save(PREVIEW / "db_snake_tiles.png")

    path = demo_path()
    board = snake_on_board(sprites, path, bulges=(9, 10))
    board.resize((board.width * 6, board.height * 6), Image.NEAREST).save(PREVIEW / "db_snake_board.png")

    # animation: tongue flicks, rattle shakes
    frames = []
    seq = [(0, 0)] * 6 + [(1, 0), (2, 0), (1, 0), (2, 0), (0, 0)] + [(0, 0), (0, 1)] * 4
    for hf, tf in seq:
        b = snake_on_board(sprites, path, bulges=(9, 10), head_frame=hf, tail_frame=tf)
        frames.append(b.resize((b.width * 6, b.height * 6), Image.NEAREST).convert("P"))
    frames[0].save(PREVIEW / "db_snake_anim.gif", save_all=True, append_images=frames[1:], duration=90, loop=0)

    # baby at the start (with a bend), a bigger baby that just ate, and the adult it grows into
    baby = [(4, 2), (3, 2), (2, 2), (2, 3), (1, 3)]
    baby2 = [(7, 1), (6, 1), (5, 1), (5, 2), (5, 3), (4, 3), (3, 3), (2, 3), (2, 2), (1, 2)]
    adult = [(7, 1), (6, 1), (5, 1), (5, 2), (5, 3), (4, 3), (3, 3), (2, 3), (2, 2), (1, 2), (1, 1)]
    imgs = [snake_on_board(sprites, baby, pre="db_young_"),
            snake_on_board(sprites, baby2, bulges=(3,), pre="db_young_"),
            snake_on_board(sprites, adult)]
    W = sum(i.width for i in imgs) + 10 * (len(imgs) - 1)
    Hh = max(i.height for i in imgs)
    comp = Image.new("RGBA", (W, Hh), (60, 60, 60, 255))
    x = 0
    for i in imgs:
        comp.alpha_composite(i, (x, 0))
        x += i.width + 10
    comp.resize((comp.width * 6, comp.height * 6), Image.NEAREST).save(PREVIEW / "db_snake_baby.png")


if __name__ == "__main__":
    s = save_all()
    previews(s)
    print("Saved", len(s), "sprites and previews db_snake_tiles.png, db_snake_board.png, db_snake_anim.gif")
