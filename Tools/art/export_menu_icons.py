"""Menu sign icons, matching each game's life icon (deer unchanged). White in Assets/Sprites/Menu (Unity tints them),
gold and grey copies for the web page. Also draws preview/ui_11_menu_real.png with the real sign sizes."""
from PIL import Image
import mock_ui as m, draw_signs as signs
from mock_icons import binary, tint, snake_bin, dove_bin, TURTLE
from mock_gopher_sign import OPT, pic
MENU, WEB = m.ROOT / "Assets/Sprites/Menu", m.ROOT / "Assets/WebGLTemplates/PineyWoods/TemplateData"
icons = {"turtle": binary(TURTLE, "odg"), "dove": dove_bin(), "snake": snake_bin(), "gopher": tint(pic(next(iter(OPT.values()))), (255, 255, 255))}
for n, im in icons.items():
    tint(im, (255, 255, 255)).save(MENU / f"icon_{n}.png")
    tint(im, (243, 212, 122)).save(WEB / f"icon_{n}.png")
    tint(im, (138, 132, 144)).save(WEB / f"icon_{n}_grey.png")
    print(n, im.size)

bg = Image.open(m.ROOT / "Assets/Sprites/menu_longleafbackground.png").convert("RGBA")
im = m.up(bg.resize((320, int(320 * bg.height / bg.width)), Image.BOX).crop((0, 20, 320, 200)))
def sign(cx, cy, w, h, st="normal"):
    s = m.up(signs.nine_slice(signs.sign(st), w // 6, h // 6)); im.alpha_composite(s, (cx - w // 2, cy - h // 2))
sign(960, 186, 1296, 300); m.text(im, 960, 84, "PINEY WOODS", 96, m.GOLD); m.text(im, 960, 204, "ARCADE", 96, m.GOLD)
deer = Image.open(MENU / "icon_deer.png").convert("RGBA")
for cx, cy, ic, lines, best in ((336, 504, icons["turtle"], ["TURTLE", "DRIFT"], "9,400"), (960, 504, icons["dove"], ["DOVE", "HUNT"], "21,350"),
        (1584, 504, icons["snake"], ["DIAMOND", "BACK"], "12,750"), (336, 792, icons["gopher"], ["POCKET", "GOPHER", "DIG"], None), (960, 792, deer, ["DEER", "HUNT"], None)):
    sign(cx, cy, 600, 240, "normal" if best else "disabled"); col = m.GOLD if best else (138, 132, 144)
    y = cy - (24 if best else 0); q = m.up(tint(ic, col)); im.alpha_composite(q, (cx - 252, y - q.height // 2))
    for k, t in enumerate(lines): m.text(im, cx + 72, y - len(lines) * 26 + k * 52 + 2, t, 48, col)
    if best: m.text(im, cx, cy + 58, "BEST " + best, 24, m.CREAM)
im.convert("RGB").save(m.PRE / "ui_11_menu_real.png")
