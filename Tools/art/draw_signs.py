"""
Piney Woods Arcade menu signs: Forest Service style wooden signs
(dark brown plank, cream routed border, corner nails, cream lettering).

One 24x24 sprite per button state, made for 9-slicing (border 8 on every side):
the middle is flat wood so it stretches cleanly to any size.

Output (Tools/art/out/):
  sign_normal.png, sign_hover.png, sign_pressed.png, sign_disabled.png
Preview: preview/14_menu_mock.png (menu background + title sign + 3 buttons)

Run:  python Tools/art/draw_signs.py
"""
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

from pixelize import hex_to_rgb

HERE = Path(__file__).parent
ROOT = HERE.parent.parent
SIZE = 24
BORDER = 8

# colors per state: outline, highlight, body, shade, border line, nail
STATES = {
    "normal":   ["#1e120c", "#7e4e32", "#5c3522", "#3a2014", "#f3d47a", "#c99a6e"],
    "hover":    ["#1e120c", "#a46c48", "#7e4e32", "#5c3522", "#f4f0e4", "#f3d47a"],
    "pressed":  ["#1e120c", "#3a2014", "#3a2014", "#3a2014", "#dfb24e", "#a46c48"],
    "disabled": ["#0e0c16", "#5e5866", "#3d3846", "#252030", "#8a8490", "#8a8490"],
}
# One-color sign symbols (like routed symbols on park signs). Saved white so
# Unity can tint them to match the text (cream, or grey for Coming Soon).
TURTLE=[
".....######.........",
"...##########.......",
"..##.##..##.##...##.",
".##############.####",
"################.##.",
"..##############....",
"...##.......##......",
"..###......###......",
]
DOVE=[
"....##..............",
".....###............",
"......####..........",
".......#####........",
"........######.###..",
"...#############.##.",
"#################...",
"...############.....",
".......#####........",
]
DEER=[
"..........#...#.#.",
"...........#.#.#..",
"............##....",
"...........####...",
"...........######.",
"...........##.....",
"...........##.....",
".#.........##.....",
"..############....",
"..############....",
"...##########.....",
"...##......##.....",
"...##......##.....",
"...#........#.....",
]
SNAKE=[
"..........#####.....",
".........###.###....",
".........########...",
".........###........",
".........###........",
"..#......###........",
"..#......###........",
"..##..#########.....",
"...###############..",
"..#####........####.",
"...################.",
".....############...",
]
GOPHER=[
".....######.........",
"...##########.#.....",
"..##############....",
".################...",
".#################..",
"################.##.",
"..################..",
"...####...####..#...",
"..###.....###.#.#.#.",
"...........#######..",
".........###########",
]
ICONS = {"turtle": TURTLE, "dove": DOVE, "deer": DEER, "snake": SNAKE, "gopher": GOPHER}


def icon(name, color=(255, 255, 255)):
    rows = ICONS[name]
    w = max(len(r) for r in rows)
    im = Image.new("RGBA", (w, len(rows)), (0, 0, 0, 0))
    for y, r in enumerate(rows):
        for x, c in enumerate(r):
            if c == "#":
                im.putpixel((x, y), tuple(color) + (255,))
    return im


TEXT = {"normal": "#f3d47a", "hover": "#f4f0e4", "pressed": "#dfb24e", "disabled": "#8a8490"}


def sign(state):
    outline, hi, body, shade, line, nail = [hex_to_rgb(c) + (255,) for c in STATES[state]]
    im = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    n = SIZE - 1
    d.rectangle((0, 0, n, n), fill=body)
    d.line((1, 1, n - 1, 1), fill=hi)                 # top edge catches the light
    d.line((1, n - 1, n - 1, n - 1), fill=shade)      # bottom edge in shadow
    d.line((n - 1, 2, n - 1, n - 1), fill=shade)      # right edge in shadow
    d.rectangle((3, 3, n - 3, n - 3), outline=line)   # routed border line
    for x, y in [(5, 5), (n - 5, 5), (5, n - 5), (n - 5, n - 5)]:
        im.putpixel((x, y), nail)                     # nail head
        im.putpixel((x, y + 1), shade)                # its little shadow
    # outline with rounded (cut) corners
    d.rectangle((0, 0, n, n), outline=outline)
    for x, y in [(0, 0), (n, 0), (0, n), (n, n)]:
        im.putpixel((x, y), (0, 0, 0, 0))
    return im


def nine_slice(im, w, h, b=BORDER):
    """Stretch a sprite to w x h keeping the corners and edges crisp (like Unity's Sliced image)."""
    out = Image.new("RGBA", (w, h))
    s = im.width
    xs = [(0, b, 0, b), (b, s - b, b, w - b), (s - b, s, w - b, w)]
    ys = [(0, b, 0, b), (b, s - b, b, h - b), (s - b, s, h - b, h)]
    for sx0, sx1, dx0, dx1 in xs:
        for sy0, sy1, dy0, dy1 in ys:
            part = im.crop((sx0, sy0, sx1, sy1)).resize((dx1 - dx0, dy1 - dy0), Image.NEAREST)
            out.paste(part, (dx0, dy0))
    return out


def mock():
    """Menu mock-up at art scale (320x180), then enlarged."""
    bg = Image.open(ROOT / "Assets/Sprites/menu_longleafbackground.png").convert("RGBA")
    bg = bg.resize((320, int(320 * bg.height / bg.width)), Image.BOX).crop((0, 20, 320, 200))
    font_path = next(ROOT.glob("Assets/**/PressStart2P*.ttf"), None)
    big = ImageFont.truetype(str(font_path), 16) if font_path else ImageFont.load_default()
    small = ImageFont.truetype(str(font_path), 8) if font_path else ImageFont.load_default()
    tiny = ImageFont.truetype(str(font_path), 5) if font_path else ImageFont.load_default()

    def put_sign(state, box, lines):
        x0, y0, x1, y1 = box
        bg.alpha_composite(nine_slice(sign(state), x1 - x0, y1 - y0), (x0, y0))
        d = ImageDraw.Draw(bg)
        total = sum(f.size + 3 for _, f in lines) - 3
        y = y0 + (y1 - y0 - total) // 2
        for text, f in lines:
            tw = d.textlength(text, font=f)
            d.text((x0 + (x1 - x0 - tw) // 2, y), text, font=f, fill=hex_to_rgb(TEXT[state]))
            y += f.size + 3

    later = []   # small text drawn after enlarging, so it stays readable in the mock

    def put_sign_icon(state, box, name, lines, soon=False):
        x0, y0, x1, y1 = box
        bg.alpha_composite(nine_slice(sign(state), x1 - x0, y1 - y0), (x0, y0))
        ic = icon(name, hex_to_rgb(TEXT[state]))
        ix = x0 + 8
        bg.alpha_composite(ic, (ix, y0 + (y1 - y0 - ic.height) // 2))
        d = ImageDraw.Draw(bg)
        total = len(lines) * 10 - 2 + (7 if soon else 0)
        y = y0 + (y1 - y0 - total) // 2
        tx0, tx1 = ix + ic.width + 3, x1 - 7
        for text in lines:
            tw = d.textlength(text, font=small)
            d.text((tx0 + (tx1 - tx0 - tw) // 2, y), text, font=small, fill=hex_to_rgb(TEXT[state]))
            y += 10
        if soon:
            later.append(((tx0 + tx1) / 2, y + 1, "COMING SOON", TEXT[state]))

    put_sign("normal", (52, 6, 268, 56), [("PINEY WOODS", big), ("ARCADE", big)])
    put_sign_icon("normal", (6, 64, 106, 104), "turtle", ["TURTLE", "DRIFT"])
    put_sign_icon("normal", (110, 64, 210, 104), "dove", ["DOVE", "HUNT"])
    put_sign_icon("disabled", (214, 64, 314, 104), "snake", ["DIAMOND", "BACK"])
    put_sign_icon("disabled", (6, 112, 106, 152), "gopher", ["POCKET", "GOPHER", "DIG"])
    put_sign_icon("disabled", (110, 112, 210, 152), "deer", ["DEER", "HUNT"])
    for x in (214,):
        blank = nine_slice(sign("disabled"), 100, 40)
        blank.putalpha(blank.getchannel("A").point(lambda a: a * 55 // 100))   # faded
        bg.alpha_composite(blank, (x, 112))
    bg.info["later"] = later
    return bg


if __name__ == "__main__":
    (HERE / "out").mkdir(exist_ok=True)
    row = Image.new("RGBA", (SIZE * 4 + 12, SIZE), (0, 0, 0, 0))
    for i, state in enumerate(STATES):
        im = sign(state)
        im.save(HERE / "out" / f"sign_{state}.png")
    for name in ICONS:
        icon(name).save(HERE / "out" / f"icon_{name}.png")
        row.paste(im, (i * (SIZE + 4), 0))
    row.resize((row.width * 8, row.height * 8), Image.NEAREST).save(HERE / "preview" / "14_sign_states.png")
    m = mock()
    big_m = m.resize((m.width * 4, m.height * 4), Image.NEAREST)
    font_path = next(ROOT.glob("Assets/**/PressStart2P*.ttf"))
    f = ImageFont.truetype(str(font_path), 16)
    d = ImageDraw.Draw(big_m)
    for cx, y, text, col in m.info["later"]:
        d.text((cx * 4 - d.textlength(text, font=f) / 2, y * 4), text, font=f, fill=hex_to_rgb(col))
    big_m.save(HERE / "preview" / "14_menu_mock.png")
    print("Saved sign sprites and previews 14_sign_states.png, 14_menu_mock.png")
