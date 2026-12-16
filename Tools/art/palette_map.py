"""Recolor a sprite to the shared game palette (palette.json).
vivid > 1 boosts saturation/contrast first, so drab art lands on the brighter ramps."""
import json, os
import numpy as np
from PIL import Image, ImageEnhance

HERE = os.path.dirname(os.path.abspath(__file__))
PAL = np.array([[int(h[i:i+2], 16) for i in (1, 3, 5)]
                for ramp in json.load(open(os.path.join(HERE, 'palette.json')))['ramps'].values()
                for h in ramp], float)
W = np.array([0.30, 0.59, 0.11]) ** 0.5   # rough perceptual weighting

def to_palette(im, vivid=1.0):
    im = im.convert('RGBA')
    alpha = np.array(im)[..., 3]
    rgb = im.convert('RGB')
    if vivid != 1.0:
        rgb = ImageEnhance.Color(rgb).enhance(vivid)
        rgb = ImageEnhance.Contrast(rgb).enhance(1 + (vivid - 1) * 0.4)
        rgb = ImageEnhance.Brightness(rgb).enhance(1 + (vivid - 1) * 0.25)
    a = np.array(rgb, float)
    d = (((a[..., None, :] - PAL) * W) ** 2).sum(-1)
    out = PAL[d.argmin(-1)].astype('uint8')
    return Image.fromarray(np.dstack([out, alpha]))
