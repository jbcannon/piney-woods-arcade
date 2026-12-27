"""Soften field note pictures so they look less 'AI': the hard dark outline becomes a darker shade
of the color inside it (soften_outlines.soften), and lone speckle pixels take their neighbors' color.
Usage: python Tools/art/soften_notes.py <png> [<png> ...]   (writes <name>_soft.png next to each)
Preview of the Diamondback notes: python Tools/art/soften_notes.py --preview"""
import sys
from collections import Counter
from pathlib import Path

import numpy as np
from PIL import Image

from soften_outlines import soften

HERE = Path(__file__).parent
ROOT = HERE.parent.parent


def despeckle(im, passes=1):
    """A pixel whose 4 neighbors all differ from it, and 3+ of them share a color, takes that color."""
    a = np.asarray(im.convert('RGBA')).copy()
    h, w = a.shape[:2]
    for _ in range(passes):
        src = a.copy()
        for y in range(1, h - 1):
            for x in range(1, w - 1):
                if src[y, x, 3] == 0:
                    continue
                me = tuple(src[y, x])
                nb = [tuple(src[y - 1, x]), tuple(src[y + 1, x]), tuple(src[y, x - 1]), tuple(src[y, x + 1])]
                if me in nb or any(n[3] == 0 for n in nb):
                    continue
                col, cnt = Counter(nb).most_common(1)[0]
                if cnt >= 3:
                    a[y, x] = col
    return Image.fromarray(a)


def fix(im):
    return despeckle(soften(im))


if __name__ == '__main__':
    if sys.argv[1:] == ['--preview']:
        files = sorted((ROOT / 'Assets/Games/Diamondback/Sprites/Notes').glob('*.png'))
        S, pad = 4, 8
        rows = []
        for f in files:
            a = Image.open(f).convert('RGBA')
            b = fix(a)
            rows.append((a, b))
        W = max(a.width for a, _ in rows) * 2 * S + 3 * pad
        H = sum(a.height * S + pad for a, _ in rows) + pad
        sheet = Image.new('RGBA', (W, H), (40, 32, 24, 255))
        y = pad
        for a, b in rows:
            sheet.alpha_composite(a.resize((a.width * S, a.height * S), Image.NEAREST), (pad, y))
            sheet.alpha_composite(b.resize((b.width * S, b.height * S), Image.NEAREST), (W // 2 + pad // 2, y))
            y += a.height * S + pad
        sheet.save(HERE / 'preview' / 'notes_soften_compare.png')
        print('preview/notes_soften_compare.png')
    else:
        for p in sys.argv[1:]:
            p = Path(p)
            fix(Image.open(p)).save(p.with_name(p.stem + '_soft.png'))
