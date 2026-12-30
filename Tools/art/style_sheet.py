"""One-page picture of STYLE_GUIDE.md: colors, cards, strip and toasts. Writes preview/style_sheet.png."""
import json
import numpy as np
from PIL import Image
import mock_ui as m
import draw_signs as signs
from mock_icons import grid, G1, GP

hx = lambda s: tuple(int(s[i:i + 2], 16) for i in (1, 3, 5))
CREAM, SAGE, OUT = hx("#FFF8E6"), hx("#A8C48C"), hx("#1E1928")
im = Image.new("RGBA", (1920, 1640), hx("#2B2018") + (255,))
head = lambda x, y, s: m.text(im, x, y, s, 28, m.GOLD, "l")
small = lambda x, y, s, c=CREAM: m.text(im, x, y, s, 16, c, "l")

m.text(im, 960, 36, "PIney WOODS ARCADE STYLE".upper(), 44, m.GOLD)
head(60, 120, "UI COLORS")
for i, (n, c) in enumerate([("GOLD", "#F3D47A"), ("CREAM", "#FFF8E6"), ("SAGE", "#A8C48C"), ("BRIGHT GOLD", "#FFD933"), ("WHITE", "#FFFFFF"),
                            ("WARNING", "#FF594D"), ("OUTLINE", "#1E1928"), ("STRIP", "#1E1610"), ("LOCKED", "#8A8490")]):
    x = 60 + i * 201
    m.box(im, x - 3, 167, x + 183, 253, hx("#6b5642") + (255,)); m.box(im, x, 170, x + 180, 250, hx(c) + (255,))
    small(x, 264, n); small(x, 290, c, SAGE)

head(60, 345, "ART PALETTE")
ramps = json.loads((m.ROOT / "Tools/art/palette.json").read_text())["ramps"]
for i, (n, cols) in enumerate(ramps.items()):
    x, y = 60 + i % 4 * 455, 395 + i // 4 * 48
    small(x, y + 10, n.upper())
    for j, c in enumerate(cols): m.box(im, x + 120 + j * 44, y, x + 164 + j * 44, y + 36, hx(c) + (255,))

head(60, 615, "CARD COLORS")
for i, (n, c, b) in enumerate([("TURTLE DRIFT", "#0E2240", "#78C4C8"), ("DOVE HUNT", "#3A1F33", "#F0BE8C"),
                               ("DIAMONDBACK", "#1F2E1C", "#B2B47E"), ("POCKET GOPHER", "#241812", "#C4703C")]):
    x = 60 + i * 455
    m.box(im, x, 665, x + 420, 805, hx(b) + (255,)); m.box(im, x + 8, 673, x + 412, 797, hx(c) + (255,))
    m.text(im, x + 210, 700, n, 24, m.GOLD); m.text(im, x + 210, 745, c, 20, CREAM)

head(60, 850, "SCORE STRIP AND TOASTS")
sc = m.scene("gopher").crop((0, 120, 1800, 600)); m.box(sc, 0, 0, 1800, 120, (30, 22, 16, 215))
icon = grid(G1, GP)
for i in range(3):
    q = m.up(icon if i < 2 else m.lost(icon)); sc.alpha_composite(q, (48 + i * 138, 60 - q.height // 2))
m.text(sc, 900, 40, "SCORE 12,400", 40, m.GOLD); m.text(sc, 1752, 40, "LEVEL 3/10", 40, m.GOLD, "r")
m.text(sc, 420, 300, "+200", 32, (255, 255, 255), outline=OUT)
m.text(sc, 1250, 250, "DOUBLE CRUSH!", 40, hx("#FFD933"), outline=OUT); m.text(sc, 1250, 302, "+1,500", 32, (255, 255, 255), outline=OUT)
im.alpha_composite(sc, (60, 900))
small(330, 1400, "POINTS: WHITE, SIZE 32"); small(1080, 1400, "SPECIAL: BRIGHT GOLD, SIZE 40, ONE ROW HIGHER")

B = (np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]) + .5) / 16
def fade(dither, zone=1):
    w, h, n = 90, 20, 5
    a, b = np.array(hx("#1e120c")), np.array(hx("#f0be8c"))
    v = np.tile(np.linspace(0, 1, w), (h, 1)) * n; f = np.floor(v)
    if zone < 1: v = f + np.clip((v - f - .5) / zone + .5, 0, .999)
    if dither: ys, xs = np.mgrid[0:h, 0:w]; f = f + (v - f > B[ys % 4, xs % 4])
    return m.up(Image.fromarray((a + (b - a) * np.clip(f / n, 0, 1)[..., None]).astype("uint8")).convert("RGBA"))
head(60, 1450, "FADES")
im.alpha_composite(fade(True, .5), (60, 1492)); im.alpha_composite(fade(True), (680, 1492))
small(60, 1618, "SKIES: BANDS WITH SOFT EDGES"); small(680, 1618, "FADING LIGHT: FULL BAYER DITHER")
m.sign_button(im, 1580, 1500, 440, 96, "SPACE: PLAY AGAIN", 20)
im.convert("RGB").save(m.PRE / "style_sheet.png")
