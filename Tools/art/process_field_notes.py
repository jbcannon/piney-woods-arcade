"""Turn ChatGPT field-note art (large, soft 'pixel art') into clean pixel sprites.
Usage: python process_field_notes.py <name> <width> [colors]
  reads  Tools/art/incoming/<name>_raw.png
  writes Tools/art/out/<name>_<width>.png
Steps: crop to subject, area-downscale to <width> px wide, hard alpha,
       quantize to a small palette, redraw a clean 1 px dark outline."""
import sys, os
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
OUTLINE = (24, 18, 14, 255)

# Optional horizontal trim of the raw image (x from, x to, in raw pixels),
# e.g. to cut away sand that runs edge to edge.
CROPS = {
    'note_filter': (300, 870),
}

def process(name, width, colors=24, bg='magenta', out_name=None, loose=False):
    im = Image.open(os.path.join(HERE, 'incoming', name + '_raw.png')).convert('RGBA')
    a = np.array(im)
    # magenta background (some ChatGPT images): make it transparent
    r, g, b = [a[..., i].astype(int) for i in range(3)]
    if bg == 'green':   # for art that is itself pink/purple
        back = (g > r + 60) & (g > b + 60)
    else:
        back = (r > g + 60) & (b > g + 60)   # magenta and its blended fringe
        if loose:   # thin grass and needles: also drop pixels half-mixed with magenta
            back |= (r > g + 25) & (b > g + 20) & (r > 110)
    a[back, 3] = 0
    if name in CROPS:
        x0, x1 = CROPS[name]
        a[:, :x0, 3] = 0
        a[:, x1:, 3] = 0
    im = Image.fromarray(a)
    ys, xs = np.where(a[..., 3] > 128)
    im = im.crop((xs.min(), ys.min(), xs.max() + 1, ys.max() + 1))
    h = round(im.height * width / im.width)
    # premultiply so transparent edges don't bleed black/odd colors
    small = im.resize((width, h), Image.BOX)
    s = np.array(small).astype(float)
    mask = s[..., 3] > 140
    rgb8 = s[..., :3].clip(0, 255).astype('uint8')
    # learn the palette from subject pixels only (transparent areas would drag it toward black)
    sample = Image.fromarray(rgb8[mask].reshape(1, -1, 3))
    pal = sample.quantize(colors, method=Image.Quantize.MAXCOVERAGE, dither=Image.Dither.NONE)
    q = np.array(Image.fromarray(rgb8).quantize(palette=pal, dither=Image.Dither.NONE).convert('RGB'))
    out = np.zeros((h, width, 4), 'uint8')
    out[mask, :3] = q[mask]
    out[mask, 3] = 255
    # clean outline: transparent pixels touching the subject become outline
    m = np.pad(mask, 1)
    near = m[:-2, 1:-1] | m[2:, 1:-1] | m[1:-1, :-2] | m[1:-1, 2:]
    edge = near & ~mask
    # pad canvas by 1 so the outline fits
    out = np.pad(out, ((1, 1), (1, 1), (0, 0)))
    edge = np.pad(edge, 1)
    mp = np.pad(mask, 1)
    m2 = np.pad(mp, 1)
    near2 = m2[:-2, 1:-1] | m2[2:, 1:-1] | m2[1:-1, :-2] | m2[1:-1, 2:]
    out[near2 & ~mp] = OUTLINE
    os.makedirs(os.path.join(HERE, 'out'), exist_ok=True)
    path = os.path.join(HERE, 'out', out_name or f'{name}_{width}.png')
    Image.fromarray(out).save(path)
    return path

if __name__ == '__main__':
    print(process(sys.argv[1], int(sys.argv[2]), int(sys.argv[3]) if len(sys.argv) > 3 else 24))
