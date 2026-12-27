"""New main-menu snake icon options (solid white silhouettes like the other menu icons).
Writes Tools/art/out/icon_snake_<k>.png and Tools/art/preview/menu_snake_icons.png
(each option shown in the row of menu icons)."""
import os, glob
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))

OPTS = {
# 1: side view, stacked coil, head raised facing right, rattle up on the left
'1': """
...........XXXX.....
..........XXX.XX....
..........XXXXXXX...
...........XXX......
.X..........XX......
.X.........XX.......
XX........XX........
.XX....XXXXXXXX.....
..XXXXXXXXXXXXXXX...
.XXXXXX.....XXXXXX..
XXXXXXXXXXXXXXXXXXX.
.XXXXXXXXXXXXXXXXX..
...XXXXXXXXXXXXX....
""",
# 2: like 1, rattle tip shown as buttons, thicker neck
'2': """
..........XXXXX.....
.........XXX.XXX....
.........XXXXXXXX...
..X.......XXXXX.....
.XX........XXX......
..X........XXX......
.XX.......XXX.......
..XX...XXXXXXXXX....
..XXXXXXXXXXXXXXXX..
.XXXXXXX....XXXXXX..
XXXXXXXXXXXXXXXXXXX.
.XXXXXXXXXXXXXXXXXX.
...XXXXXXXXXXXXXX...
""",
# 3: top-down spiral (matches the life icon)
'3': """
....XXXXXXX....
..XXXXXXXXXXX..
.XXXX.....XXXX.
.XX..XXXXX..XX.
XXX.XXXXXXX.XXX
XX.XXX...XXX.XX
XX.XX.XXX.XX.XX
XX.XX.X.X.XX.XX
XX.XX.XX..XX.XX
XX.XXX...XXX.XX
XXX.XXXXXXX.XXX
.XX..XXXXX..XX.
.XXXX.....XXX..
..XXXXXXXXX.X..
....XXXXX...X..
""",
}

ims = {}
for k, art in OPTS.items():
    rows = art.strip().split('\n')
    w = max(len(r) for r in rows)
    im = Image.new('RGBA', (w, len(rows)), (0, 0, 0, 0))
    for y, r in enumerate(rows):
        for x, ch in enumerate(r):
            if ch == 'X':
                im.putpixel((x, y), (255, 255, 255, 255))
    im.save(os.path.join(HERE, 'out', f'icon_snake_{k}.png'))
    ims[k] = im

others = [Image.open(f).convert('RGBA') for f in sorted(glob.glob(os.path.join(ROOT, 'Assets/Sprites/Menu/icon_*.png')))
          if 'snake' not in f]
old = Image.open(os.path.join(ROOT, 'Assets/Sprites/Menu/icon_snake.png')).convert('RGBA')
lines = [('old', old)] + list(ims.items())
S = 6
W = (sum(o.width + 6 for o in others) + 26) * S
H = len(lines) * 22 * S
sheet = Image.new('RGBA', (W // S, H // S), (90, 60, 35, 255))
for i, (k, ic) in enumerate(lines):
    x = 6
    y = i * 22 + 4
    for o in others[:2] + [ic] + others[2:]:
        sheet.alpha_composite(o, (x, y + (16 - o.height)))
        x += o.width + 6
sheet.resize((sheet.width * S, sheet.height * S), Image.NEAREST).save(os.path.join(HERE, 'preview', 'menu_snake_icons.png'))
