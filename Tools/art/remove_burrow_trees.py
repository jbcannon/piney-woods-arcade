"""Erase the pine trees from the burrow field note (Jeff: they look AI-made).
Writes incoming/fieldnote_burrow_notrees_raw.png"""
import numpy as np
from PIL import Image
a = np.array(Image.open("incoming/fieldnote_burrow_raw.png").convert("RGBA"))
r, g, b = (a[..., i].astype(int) for i in range(3))
MAG = (255, 0, 170, 255)
h, w = r.shape
yy, xx = np.mgrid[0:h, 0:w]
green = g > r + 5
# needles and trunk tops: everything above the grass line on the left half
a[(yy < 95) & (xx < 560)] = MAG
# trunk bottoms between the grass clumps: brown, dark, inside the trunk columns
trunk = (r > g + 5) & (r > b + 20) & (r + g + b < 360) & ~green
cols = np.zeros(w, bool)
for x0, x1 in ((190, 302), (322, 392), (466, 512)):
    cols[x0:x1] = True
a[trunk & cols[None, :] & (yy < 215)] = MAG
Image.fromarray(a).save("incoming/fieldnote_burrow_notrees_raw.png")
