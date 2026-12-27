"""All games' field note pictures on one sheet, at the same pixel scale the card uses (4x),
so art can be checked for consistency. Writes Tools/art/preview/all_field_notes.png.
Each picture is labeled with its size; red size = bigger than the 125 x 100 standard."""
import glob
import os
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
GAMES = [
    ('TURTLE DRIFT', 'Assets/Games/TurtleDrift/Sprites/FieldNotes/*.png'),
    ('DOVE HUNT', 'Assets/Games/DoveHunt/Sprites/FieldNotes/*.png'),
    ('DIAMONDBACK', 'Assets/Games/Diamondback/Sprites/Notes/*.png'),
    ('POCKET GOPHER', 'Assets/Games/PocketGopher/Sprites/Notes/*.png'),
]
MAX_W, MAX_H = 125, 100      # standard: fits the card box at 4x
SCALE = 4                    # same as FieldNoteCard.pixelScale
CELL_W, CELL_H = (MAX_W + 10) * SCALE, (MAX_H + 22) * SCALE
LABEL_W = 260
BG = (40, 32, 24, 255)
font = ImageFont.truetype(os.path.join(ROOT, 'Assets/Fonts/PressStart2P-Regular.ttf'), 16)

rows = [(name, sorted(glob.glob(os.path.join(ROOT, pat)))) for name, pat in GAMES]
cols = max(len(f) for _, f in rows)
sheet = Image.new('RGBA', (LABEL_W + cols * CELL_W, len(rows) * CELL_H), (24, 18, 12, 255))
d = ImageDraw.Draw(sheet)
for r, (name, files) in enumerate(rows):
    y0 = r * CELL_H
    d.text((16, y0 + CELL_H // 2 - 8), name, font=font, fill=(243, 212, 122))
    for c, f in enumerate(files):
        im = Image.open(f).convert('RGBA')
        x0 = LABEL_W + c * CELL_W
        d.rectangle([x0 + 4, y0 + 4, x0 + CELL_W - 4, y0 + CELL_H - 4], fill=BG)
        big = im.resize((im.width * SCALE, im.height * SCALE), Image.NEAREST)
        sheet.alpha_composite(big, (x0 + (CELL_W - big.width) // 2, y0 + 12 + (MAX_H * SCALE - big.height) // 2))
        ok = im.width <= MAX_W and im.height <= MAX_H
        label = f"{os.path.splitext(os.path.basename(f))[0]}  {im.width}x{im.height}"
        d.text((x0 + 12, y0 + CELL_H - 40), label, font=font, fill=(255, 248, 230) if ok else (230, 80, 60))
out = os.path.join(HERE, 'preview', 'all_field_notes.png')
sheet.save(out)
print(out, sheet.size)
