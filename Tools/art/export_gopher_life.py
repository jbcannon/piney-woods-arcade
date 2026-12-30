"""Pocket Gopher life icons (option A, digging out) -> Assets/Games/PocketGopher/Resources/, plus a HUD preview."""
import re, uuid
import mock_ui as m
from mock_icons import grid, G1, GP
OUT = m.ROOT / "Assets/Games/PocketGopher/Resources"
META = (m.ROOT / "Assets/Games/PocketGopher/Resources/gopher_life_icon.png.meta").read_text()
OUT.mkdir(exist_ok=True)
icon = grid(G1, GP); gone = m.lost(icon)
for name, im in (("gopher_life_icon", icon), ("gopher_life_icon_empty", gone)):
    im.save(OUT / f"{name}.png")
    meta = OUT / f"{name}.png.meta"
    if not meta.exists():                    # same import settings as the turtle icon, own ids
        t = re.sub(r"guid: \w+", "guid: " + uuid.uuid4().hex, META, count=1)
        meta.write_text(re.sub(r"spriteID: \w+", "spriteID: " + uuid.uuid4().hex, t), newline="\n")

im = m.scene("gopher"); m.box(im, 0, 0, 1920, 120, (30, 22, 16, 215))
for i in range(3):
    q = m.up(icon if i < 2 else gone); im.alpha_composite(q, (48 + i * (q.width + 18), 60 - q.height // 2))
for i in range(10):
    x, y = 480 + i % 5 * 36, 15 + i // 5 * 48
    m.box(im, x, y, x + 24, y + 42, (222, 200, 150, 255) if i < 6 else (84, 64, 48, 255))
m.text(im, 960, 40, "SCORE 124,300", 40, m.GOLD); m.text(im, 1872, 40, "LEVEL 3/10", 40, m.GOLD, "r")
o = (30, 25, 40); m.text(im, 1100, 560, "DOUBLE CRUSH!", 40, (255, 217, 51), outline=o); m.text(im, 1100, 612, "+1500", 32, (255, 255, 255), outline=o)
im.convert("RGB").save(m.PRE / "ui_10_gopher_strip.png")
print(icon.size)
