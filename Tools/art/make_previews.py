"""
Builds Phase 1 preview images into Tools/art/preview/.
Nothing here touches Assets/. Run:  python Tools/art/make_previews.py
"""
import json
import math
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

from pixelize import pixelize, upscale, hex_to_rgb, PALETTE_FILE

ROOT = Path(__file__).resolve().parents[2]
ASSETS = ROOT / "Assets" / "Games"
OUT = Path(__file__).with_name("preview")
OUT.mkdir(exist_ok=True)

W, H = 320, 180          # shared canvas in art pixels
VIEW = 3                 # preview zoom
FONT = ImageFont.load_default(16)
SMALL = ImageFont.load_default(12)

TD = ASSETS / "TurtleDrift" / "Sprites"
DH = ASSETS / "DoveHunt" / "Sprites"
SOURCE = Path(__file__).with_name("source")      # old art, no longer in the game


def label(img, text, sub=None):
    """Add a caption bar above an image."""
    bar = 46 if sub else 28
    out = Image.new("RGB", (img.width, img.height + bar), (20, 18, 26))
    d = ImageDraw.Draw(out)
    d.text((10, 5), text, font=FONT, fill=(244, 240, 228))
    if sub:
        d.text((10, 26), sub, font=SMALL, fill=(170, 165, 175))
    out.paste(img, (0, bar))
    return out


def stack(images, gap=12):
    w = max(i.width for i in images)
    h = sum(i.height for i in images) + gap * (len(images) - 1)
    out = Image.new("RGB", (w, h), (10, 9, 14))
    y = 0
    for i in images:
        out.paste(i, (0, y))
        y += i.height + gap
    return out


def smooth(img, width=None, height=None):
    """'Before' look: plain smooth resize with original colors (like Unity bilinear)."""
    img = img.convert("RGBA")
    img = img.crop(img.getbbox())
    if width and not height:
        height = round(img.height * width / img.width)
    if height and not width:
        width = round(img.width * height / img.height)
    return img.resize((width, height), Image.Resampling.BILINEAR)


def tile_x(layer, y_bottom, canvas):
    """Tile a layer horizontally across the canvas, bottom edge at y_bottom."""
    x = 0
    while x < W:
        canvas.alpha_composite(layer, (x, y_bottom - layer.height))
        x += layer.width


# ---------------------------------------------------------------- palette
def palette_swatch():
    data = json.loads(PALETTE_FILE.read_text())
    cell, pad, name_w = 56, 10, 110
    ramps = data["ramps"]
    rows = len(ramps)
    longest = max(len(v) for v in ramps.values())
    img = Image.new("RGB", (name_w + longest * cell + pad * 2, rows * (cell + 18) + 60), (20, 18, 26))
    d = ImageDraw.Draw(img)
    total = sum(len(v) for v in ramps.values())
    d.text((pad, 12), f"{data['name']}  ({total} colors, ramps dark to light)", font=FONT, fill=(244, 240, 228))
    y = 46
    for name, cols in ramps.items():
        d.text((pad, y + cell // 2 - 8), name, font=FONT, fill=(244, 240, 228))
        for i, c in enumerate(cols):
            x = name_w + i * cell
            d.rectangle([x, y, x + cell - 4, y + cell - 4], fill=hex_to_rgb(c))
            d.text((x, y + cell - 2), c, font=SMALL, fill=(150, 145, 155))
        y += cell + 18
    img.save(OUT / "1_palette_swatch.png")


# ---------------------------------------------------------------- turtle drift
TURTLE_RAMPS = ["ink", "water", "teal", "pine", "sage", "straw", "red"]
KELP_RAMPS = ["pine", "teal", "water"]
UNDERWATER = hex_to_rgb("#185b99")

# Turtle: sampled on its original ~50px grid so the outline stays sharp.
TURTLE_KW = dict(width=50, ramps=TURTLE_RAMPS, max_colors=12, tint=UNDERWATER, tint_amount=0.15, crisp=True)
# Kelp option A: same shape, darker blue-green, 4 colors.
KELP_A_KW = dict(width=45, height=155, ramps=KELP_RAMPS, max_colors=4, tint=hex_to_rgb("#0f4a5a"), tint_amount=0.4)
# Kelp option B: near-silhouette like the background plants, 3 colors.
KELP_B_KW = dict(width=45, height=155, ramps=KELP_RAMPS, max_colors=3, tint=hex_to_rgb("#122c64"), tint_amount=0.55)


def turtle_scene(after, fg_native=False, kelp_kw=None, kelp_img=None, kelp_img2=None):
    far = Image.open(TD / "far.png").convert("RGBA")
    sand = Image.open(TD / "sand.png").convert("RGBA")
    fg = Image.open(TD / "foregound-merged.png").convert("RGBA")
    fg = fg.crop(fg.getbbox())
    if not fg_native:
        # keep current on-screen size (about 349x108 art px)
        fg = pixelize(fg, 349, 108, ["ink", "water", "teal", "purple"]) if after else smooth(fg, 349, 108)

    turtle_src = Image.open(TD / "Turtle (1).png")
    kelp_src = Image.open(SOURCE / "kelp1.png")
    if after:
        turtle = pixelize(turtle_src, **TURTLE_KW)
        kelp = kelp_img or pixelize(kelp_src, **(kelp_kw or KELP_A_KW))
    else:
        turtle = smooth(turtle_src, 65)
        kelp = smooth(kelp_src, 45, 155)

    c = Image.new("RGBA", (W, H))
    # far + sand are drawn 1:1 (native 256x192), bottom aligned, top 12 rows cropped
    tile_x(far, H, c)
    tile_x(fg, H, c)
    tile_x(sand, H + 150, c)  # sand strip only peeks in at the bottom
    # kelp pair: one from the bottom, one flipped from the top, gap in the middle
    gap_mid = 95
    c.alpha_composite(kelp, (215, gap_mid + 22))
    top = kelp_img2 if (after and kelp_img2) else kelp
    c.alpha_composite(top.transpose(Image.Transpose.FLIP_TOP_BOTTOM), (215, gap_mid - 22 - top.height))
    c.alpha_composite(turtle, (55, 70))
    return upscale(c.convert("RGB"), VIEW)


def turtle_previews():
    before = label(turtle_scene(False), "BEFORE  (current sprites, original colors, smooth scaling)")
    after_a = label(turtle_scene(True), "AFTER, kelp option A  (shared palette, 320x180, Point filter)",
                    "turtle: 50px wide (its original grid, a bit smaller than now), 12 colors.  kelp A: darker blue-green, 4 colors.")
    after_b = label(turtle_scene(True, kelp_kw=KELP_B_KW), "AFTER, kelp option B",
                    "kelp B: dark, near-silhouette like the background plants, 3 colors.")
    stack([before, after_a, after_b]).save(OUT / "2_turtle_drift_scene.png")

    alt = label(turtle_scene(True, fg_native=True), "OPTION: foreground rocks at native 1:1 (no downscale)",
                "Bigger than now (88% of screen height vs 60%), but keeps every original pixel.")
    alt.save(OUT / "3_turtle_drift_fg_native_option.png")


# ---------------------------------------------------------------- dove hunt
SUN_RAMPS = ["night", "dawn", "sunsky", "straw", "fire", "bark", "clay", "pine", "sage", "ink"]
DOVE_RAMPS = ["bark", "clay", "dawn", "ink", "night", "sage"]
HUNTER_RAMPS = ["skin", "blaze", "pine", "straw", "bark", "ink"]


def dove_scene(after):
    bg_src = Image.open(SOURCE / "sunflowers_4_golden.png")
    dove_src = Image.open(SOURCE / "dove4.png")
    hunter_src = Image.open(SOURCE / "dove-hunter.png")
    if after:
        bg = pixelize(bg_src, 360, 172, SUN_RAMPS)
        dove_small = pixelize(dove_src, 16, ramps=DOVE_RAMPS)
        dove_big = pixelize(dove_src, 26, ramps=DOVE_RAMPS)
        hunter = pixelize(hunter_src, height=51, ramps=HUNTER_RAMPS)
    else:
        bg = smooth(bg_src, 360, 172)
        dove_small = smooth(dove_src, 16)
        dove_big = smooth(dove_src, 26)
        hunter = smooth(hunter_src, height=51)

    c = Image.new("RGBA", (W, H), bg.getpixel((5, 2)))
    c.alpha_composite(bg, (-20, H - bg.height))
    c.alpha_composite(dove_small, (150, 40))
    c.alpha_composite(dove_small, (172, 50))
    c.alpha_composite(dove_big, (240, 28))
    c.alpha_composite(hunter, (40, 156 - hunter.height))
    return upscale(c.convert("RGB"), VIEW)


def dove_previews():
    before = label(dove_scene(False), "BEFORE  (current sprites at current on-screen size)")
    after = label(dove_scene(True), "AFTER  (auto-converted to shared palette, not final art)",
                  "doves at 16px (current size) and 26px (bigger option). Hunter auto-converted only to check size; will be redrawn.")
    stack([before, after]).save(OUT / "4_dove_hunt_scene.png")


# ---------------------------------------------------------------- close-ups
def closeups():
    zoom = 8
    items = [
        ("turtle", Image.open(TD / "Turtle (1).png"), TURTLE_KW),
        ("kelp A", Image.open(SOURCE / "kelp1.png"), KELP_A_KW),
        ("kelp B", Image.open(SOURCE / "kelp1.png"), KELP_B_KW),
        ("dove 26px", Image.open(SOURCE / "dove4.png"), dict(width=26, ramps=DOVE_RAMPS)),
    ]
    panels = []
    for name, src, kw in items:
        px = pixelize(src, **kw)
        big = upscale(px, zoom)
        ref = smooth(src, height=big.height) if src.height / src.width > 1 else smooth(src, width=big.width)
        bg = UNDERWATER if "dove" not in name else (255, 216, 121)
        row = Image.new("RGB", (max(ref.width + big.width + 30, 720), max(ref.height, big.height)), bg)
        row.paste(ref, (0, 0), ref)
        row.paste(big, (ref.width + 30, 0), big)
        panels.append(label(row, f"{name}: original (left) vs converted {px.width}x{px.height} shown {zoom}x (right)"))
    stack(panels).save(OUT / "5_sprite_closeups.png")


def new_kelp_preview():
    out_dir = Path(__file__).with_name("out")
    ks = [Image.open(p).convert("RGBA") for p in sorted(out_dir.glob("kelp_v*_seateal.png"))]
    scene = label(turtle_scene(True, kelp_img=ks[1], kelp_img2=ks[4]), "NEW KELP: sea teal, in scene",
                  "Bottom: variant 2. Top: variant 5, flipped like in game.")
    sheet = Image.new("RGBA", (len(ks) * (ks[0].width + 4) + 4, ks[0].height + 4), (*UNDERWATER, 255))
    for i, k in enumerate(ks):
        sheet.alpha_composite(k, (4 + i * (k.width + 4), 2))
    sheet = label(upscale(sheet.convert("RGB"), 3), f"All {len(ks)} variants, 3x",
                  "Opposite leaf pairs with petioles, wide blades, random sizes, big irregular sway.")
    stack([scene, sheet]).save(OUT / "6_new_kelp.png")


if __name__ == "__main__":
    new_kelp_preview()
    palette_swatch()
    turtle_previews()
    dove_previews()
    closeups()
    for f in sorted(OUT.glob("*.png")):
        print(f.relative_to(ROOT))


# ---------------------------------------------------------------- kelp GIFs
def kelp_gifs():
    """7_kelp_sway.gif: every variant at every height, swaying.
    8_kelp_scene.gif: Turtle Drift scrolling, bottom kelp anchored to the floor."""
    from draw_kelp import draw_kelp, seed_for, HEIGHTS, CELL_W, CELL_H, VARIANTS, FRAMES
    import random

    # all variants x heights
    frames = []
    for f in range(FRAMES):
        c = Image.new("RGBA", (VARIANTS * (CELL_W + 4) + 4, len(HEIGHTS) * (CELL_H + 6)), (*UNDERWATER, 255))
        for r, h in enumerate(HEIGHTS):
            for v in range(1, VARIANTS + 1):
                c.alpha_composite(draw_kelp(seed_for(v), h, f), (4 + (v - 1) * (CELL_W + 4), r * (CELL_H + 6) + CELL_H - h))
        frames.append(upscale(c.convert("RGB"), 2))
    frames[0].save(OUT / "7_kelp_sway.gif", save_all=True, append_images=frames[1:], duration=180, loop=0)

    # scrolling scene: pre-draw every kelp we need
    cache = {}
    def kelp(v, h, f):
        key = (v, h, f)
        if key not in cache:
            cache[key] = draw_kelp(seed_for(v), h, f)
        return cache[key]

    far = Image.open(TD / "far.png").convert("RGBA")
    sand = Image.open(TD / "sand.png").convert("RGBA")
    fg = Image.open(TD / "foregound-merged.png").convert("RGBA")
    fg = pixelize(fg.crop(fg.getbbox()), 349, 108, ["ink", "water", "teal", "purple"])
    turtle = pixelize(Image.open(TD / "Turtle (1).png"), **TURTLE_KW)

    GAP = 77                     # current gap between kelp, in art pixels
    SPACING = 120                # distance between kelp pairs
    rng = random.Random(3)
    pairs = []                   # (x, variant_bottom, height, variant_top)
    for i in range(6):
        pairs.append((W + 10 + i * SPACING, rng.randint(1, VARIANTS), rng.choice(HEIGHTS[:4]), rng.randint(1, VARIANTS)))

    out = []
    steps = 96
    for s in range(steps):
        c = Image.new("RGBA", (W, H))
        scroll = s * 4
        for layer, speed, bottom in ((far, 0.25, H), (fg, 0.6, H), (sand, 1.0, H + 150)):
            off = int(scroll * speed) % layer.width
            x = -off
            while x < W:
                c.alpha_composite(layer, (x, bottom - layer.height)) if x >= 0 else c.alpha_composite(layer.crop((-x, 0, layer.width, layer.height)), (0, bottom - layer.height))
                x += layer.width
        f = (s // 3) % FRAMES
        for (x0, vb, h, vt) in pairs:
            x = x0 - scroll
            if -CELL_W < x < W:
                bottom = kelp(vb, h, f)
                c.alpha_composite(bottom, (x, H - h)) if x >= 0 else c.alpha_composite(bottom.crop((-x, 0, CELL_W, h)), (0, H - h))
                gap_top = H - h - GAP
                top = kelp(vt, CELL_H, (f + 3) % FRAMES).transpose(Image.Transpose.FLIP_TOP_BOTTOM)
                ty = gap_top - CELL_H
                if gap_top > 0:
                    crop = top.crop((max(0, -x), max(0, -ty), CELL_W, CELL_H))
                    c.alpha_composite(crop, (max(0, x), max(0, ty)))
        bob = round(3 * math.sin(s * 0.25))
        c.alpha_composite(turtle, (60, 80 + bob))
        out.append(upscale(c.convert("RGB"), VIEW))
    out[0].save(OUT / "8_kelp_scene.gif", save_all=True, append_images=out[1:], duration=60, loop=0)


if __name__ == "__main__":
    kelp_gifs()
