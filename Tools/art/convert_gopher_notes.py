"""Pocket Gopher field note pictures -> game-size pixel art.
Each fits a 120 x 90 box (shared card standard: at most 125 x 100, shown at 4x). Writes out/gopher_note_*.png and preview/gopher_notes_small.png"""
import os
from PIL import Image
from process_field_notes import process, HERE

BOX_W, BOX_H = 120, 90
NOTES = [  # (raw name in incoming/ without _raw, out name, background)
    ("fieldnote_burrow_notrees", "note_gopher_burrow",    "magenta"),
    ("note_cotton_rat",      "note_cotton_rat",       "magenta"),
    ("fieldnote_limestone",  "note_limestone",        "magenta"),
    ("note_wild_hogs",       "note_wild_hogs",        "magenta"),
    ("note_gopher_glow",     "note_gopher_glow",      "green"),
]

def fit_width(raw):
    im = Image.open(os.path.join(HERE, "incoming", raw + "_raw.png"))
    # rough subject aspect = whole image; refine with a trial run
    p = process(raw, BOX_W, bg=bg_of[raw], out_name="_trial.png", loose=True)
    t = Image.open(p)
    w = BOX_W if t.height <= BOX_H else int(BOX_W * BOX_H / t.height)
    return w

bg_of = {r: b for r, _, b in NOTES}
outs = []
for raw, name, bg in NOTES:
    w = fit_width(raw)
    outs.append(process(raw, w, bg=bg, out_name=name + ".png", loose=True))
    print(name, Image.open(outs[-1]).size)
os.remove(os.path.join(HERE, "out", "_trial.png"))

# preview: each at 1x and 4x on the note card brown
ims = [Image.open(p) for p in outs]
W = sum(i.width * 4 + 20 for i in ims) + 20
sheet = Image.new("RGBA", (W, 4 * 92 + 40), (59, 45, 34, 255))
x = 20
for i in ims:
    sheet.alpha_composite(i.resize((i.width * 4, i.height * 4), Image.NEAREST), (x, 20))
    x += i.width * 4 + 20
sheet.save(os.path.join(HERE, "preview", "gopher_notes_small.png"))

# Hand fix: pocket gophers have a short tail. Paint the long curl of the glow gopher's tail
# over with the tunnel floor around it, keeping a 2 px stub by the body.
import numpy as np
from collections import Counter
p = os.path.join(HERE, "out", "note_gopher_glow.png")
a = np.array(Image.open(p))
X0, X1, Y0, Y1 = 81, 93, 67, 77          # tail area (game pixels), stub left of X0 stays
tail = np.zeros(a.shape[:2], bool)
lt = a[..., 0].astype(int) + a[..., 1]
tail[Y0:Y1, X0:X1] = lt[Y0:Y1, X0:X1] >= 195
tail[67:69, 81] = False                  # stub
for _ in range(3):                        # fill from the edges inward
    for y, x in zip(*np.where(tail)):
        near = [tuple(a[yy, xx]) for yy, xx in ((y-1,x),(y+1,x),(y,x-1),(y,x+1),(y-1,x-1),(y+1,x+1))
                if not tail[yy, xx]]
        if near:
            a[y, x] = Counter(near).most_common(1)[0][0]; tail[y, x] = False
Image.fromarray(a).save(p)
