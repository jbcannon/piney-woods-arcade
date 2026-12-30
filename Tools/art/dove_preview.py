"""
Preview images for the Dove Hunt art (Phase 2). Writes Tools/art/preview/dove_*.png.
Run:  python Tools/art/dove_preview.py
"""
from PIL import Image

from pixelize import pixelize, upscale
from make_previews import label, stack, SOURCE, SUN_RAMPS, W, H, OUT
import draw_hunter as hunter

GROUND = 156          # y of the hunter's feet on the 320x180 canvas


def background():
    bg = pixelize(Image.open(SOURCE / "sunflowers_4_golden.png"), 360, 172, SUN_RAMPS)
    c = Image.new("RGBA", (W, H), bg.getpixel((5, 2)))
    c.alpha_composite(bg, (-20, H - bg.height))
    return c


# Which hunter to draw: "gpt" = AI parts sheet (convert_hunter_gpt.py), "hand" = draw_hunter.py
HUNTER = "gpt"   # "aim" = AI pose frames (convert_hunter_aim.py)
HEAD_ON_TOP = False       # True = head layer in front of the arms
HEAD_TURN = True          # head is its own piece that tilts with the aim (rotates at the neck)
HEAD_CUT = 12             # body rows above this are the head
NECK = (10, 11)           # neck pivot in standing-body pixels (rotation center)
HEAD_FOLLOW = 0.4         # head tilt = this x aim angle...
HEAD_MAX = 30             # ...capped at this many degrees
HEAD_ROWS = 13            # top rows of the body = head layer
GPT_SHOULDER = (3, 14)    # the back (right) shoulder: Grok drew it as the green stub on the left


def hunter_parts():
    """(body, held gun+arms, pivot in held, shoulder on body)"""
    if HUNTER == "gpt":
        body = Image.open(hunter.OUT / "hunter_gpt_body.png").convert("RGBA")
        held = Image.open(hunter.OUT / "hunter_gpt_arms_gun.png").convert("RGBA")
        import convert_hunter_gpt as cg
        return body, held, cg.ARMS_PIVOT, cg.BODY_SHOULDER
    body, gun, arms = hunter.build()
    held = gun.copy()
    held.alpha_composite(arms)
    return body, held, hunter.PIVOT, hunter.SHOULDER


_AIM = {}


def place_aim(canvas, feet_x, angle, facing_right=True):
    """Pose frames: show the frame closest to the aim angle (0-90 above level)."""
    import convert_hunter_aim as ca
    if not _AIM:
        _AIM["feet"] = ca.build()[1]
        for a in ca.ANGLES:
            _AIM[a] = Image.open(hunter.OUT / f"hunter_aim_{a}.png").convert("RGBA")
    best = min(ca.ANGLES, key=lambda a: abs(a - angle))
    im, fx = _AIM[best], _AIM["feet"]
    if not facing_right:
        im = im.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
        fx = im.width - 1 - fx
    canvas.alpha_composite(im, (feet_x - fx, GROUND - im.height))


_WALK = {}
STRIDE_PX = 2.5        # art px walked per walk frame (8 frames = 20 px per full stride)


def walk_frames():
    if not _WALK:
        import convert_hunter_walk_ai as hw          # AI walk (SpriteCook); dove_hunter_walk = rigged
        _WALK["frames"], _WALK["origin"] = hw.build()
    return _WALK["frames"], _WALK["origin"]


def place_hunter(canvas, feet_x, angle, facing_right=True, walking=False):
    """Draw body + rotated gun/arms, the way Unity will (rotate around the shoulder).
    walking=True: GPT hunter uses the walk frame picked by feet_x."""
    if HUNTER == "aim":
        return place_aim(canvas, feet_x, angle, facing_right)
    body, held, (px, py), (sx, sy) = hunter_parts()
    sw = body.width                           # standing body width (shoulder is measured on it)
    if not facing_right:
        held = held.transpose(Image.Transpose.FLIP_TOP_BOTTOM)    # Gun flipY
        angle = 180 - angle
        py = held.height - 1 - py
        sx = sw - 1 - sx                      # Gun local x mirrors with the body
    R = 48
    pad = Image.new("RGBA", (2 * R, 2 * R), (0, 0, 0, 0))
    pad.alpha_composite(held, (R - px, R - py))
    pad = pad.rotate(angle, resample=Image.Resampling.NEAREST, center=(R, R))

    far = None
    if HUNTER == "gpt" and (hunter.OUT / "hunter_gpt_far_arm.png").exists():
        far = Image.open(hunter.OUT / "hunter_gpt_far_arm.png").convert("RGBA")
        fpx, fpy = hunter_parts()[2]                 # same pivot as the gun piece
        if not facing_right:
            far = far.transpose(Image.Transpose.FLIP_TOP_BOTTOM)
            fpy = far.height - 1 - fpy                # far arm canvas is taller than the gun's
        fpad = Image.new("RGBA", (2 * R, 2 * R), (0, 0, 0, 0))
        fpad.alpha_composite(far, (R - fpx, R - fpy))
        far = fpad.rotate(angle, resample=Image.Resampling.NEAREST, center=(R, R))

    bx = feet_x - sw // 2                     # where the standing body's left edge goes
    if walking and HUNTER == "gpt":
        frames, origin = walk_frames()
        k = int(feet_x / STRIDE_PX) % len(frames)
        fr = frames[k]
        sl, st = origin[k][0] - 1, origin[k][1] - 1          # standing body's top-left in the frame
        if not facing_right:
            fr = fr.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
            sl = fr.width - sl - sw
        fy = GROUND - fr.height
        by = fy + st
        if far:
            canvas.alpha_composite(far, (bx + sx - R, by + sy - R))   # back arm behind the body
        if HUNTER == "gpt" and HEAD_TURN:
            fr = fr.copy()
            fr.paste((0, 0, 0, 0), (0, 0, fr.width, st + HEAD_CUT))  # body without its head
        canvas.alpha_composite(fr, (bx - sl, fy))
    else:
        if not facing_right:
            body = body.transpose(Image.Transpose.FLIP_LEFT_RIGHT)    # Player flipX
        by = GROUND - body.height
        if far:
            canvas.alpha_composite(far, (bx + sx - R, by + sy - R))   # back arm behind the body
        if HUNTER == "gpt" and HEAD_TURN:
            body = body.copy()
            body.paste((0, 0, 0, 0), (0, 0, body.width, HEAD_CUT))
        canvas.alpha_composite(body, (bx, by))
    if HUNTER == "gpt" and HEAD_TURN:
        stand, *_ = hunter_parts()
        head = stand.crop((0, 0, stand.width, HEAD_CUT + 1))
        nx, ny = NECK
        tilt = min(HEAD_MAX, HEAD_FOLLOW * (angle if facing_right else 180 - angle))
        if not facing_right:
            head = head.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
            nx = stand.width - 1 - nx
            tilt = -tilt
        hp = Image.new("RGBA", (2 * R, 2 * R), (0, 0, 0, 0))
        hp.alpha_composite(head, (R - nx, R - ny))
        hp = hp.rotate(tilt, resample=Image.Resampling.NEAREST, center=(R, R))
        canvas.alpha_composite(hp, (bx + nx - R, by + ny - R))
    canvas.alpha_composite(pad, (bx + sx - R, by + sy - R))
    if HUNTER == "gpt" and HEAD_ON_TOP:       # head drawn over the arms (off: gun may cover the face)
        head = body.crop((0, 0, body.width, HEAD_ROWS))
        canvas.alpha_composite(head, (bx, by))


def gpt_hunter_preview():
    """Close-up of the GPT hunter at several aim angles, both directions (4x)."""
    import dove_bg
    bg = list(dove_bg.build().values())[3]
    scene = Image.new("RGBA", (W, H))
    scene.alpha_composite(bg, (-20, H - bg.height))
    for i, (ang, right) in enumerate([(0, True), (25, True), (50, True), (75, True),
                                      (25, False), (50, False)]):
        place_hunter(scene, 30 + i * 52, ang, right)
    crop = scene.crop((0, 80, 320, 165))
    out = OUT / "dove_hunter_gpt_aim.png"
    upscale(crop.convert("RGB"), 4).save(out)
    print(f"Saved {out}")


def hunter_preview():
    scene = background()
    for i, (ang, right) in enumerate([(10, True), (45, True), (80, True), (30, False), (65, False)]):
        place_hunter(scene, 30 + i * 62, ang, right)
    scene = label(upscale(scene.convert("RGB"), 3), "HUNTER v3 in scene, 3x",
                  "Aim 10, 45, 80 degrees facing right, then 30 and 65 facing left. Gun + arms rotate around the shoulder.")

    body, gun, arms = hunter.build()
    held = gun.copy()
    held.alpha_composite(arms)
    parts = [body, gun, arms, held]
    gap = 6
    sheet = Image.new("RGBA", (sum(p.width for p in parts) + gap * 5, body.height + 2 * gap), (255, 216, 121, 255))
    x = gap
    for p in parts:
        sheet.alpha_composite(p, (x, gap))
        x += p.width + gap
    sheet = label(upscale(sheet.convert("RGB"), 6), "Separate sprites, 6x: body, shotgun, arms, shotgun+arms",
                  f"Body {body.width}x{body.height}. Gun/arms canvas {gun.width}x{gun.height}, pivot at the shoulder.")
    out = OUT / "dove_hunter.png"
    stack([scene, sheet]).save(out)
    print(f"Saved {out}")




def shotgun_compare():
    """Old vs slim shotgun, alone (8x) and in hand (3x in scene)."""
    old = Image.open(hunter.OUT / "hunter_shotgun_old.png").convert("RGBA")
    body, gun, arms = hunter.build()
    bg = (255, 216, 121, 255)
    row = Image.new("RGBA", (old.width * 2 + 12, old.height), bg)
    row.alpha_composite(old, (0, 0))
    row.alpha_composite(gun, (old.width + 12, 0))
    top = label(upscale(row.convert("RGB"), 8), "Shotgun, 8x: old (left) vs slim (right)",
                "Slim: barrel with a bead, magazine tube full length, wood pump in front of receiver, smaller stock.")
    scene = background()
    for i, (ang, right) in enumerate([(10, True), (45, True), (75, True), (30, False)]):
        place_hunter(scene, 40 + i * 75, ang, right)
    scene = label(upscale(scene.convert("RGB"), 3), "Slim shotgun in hand, 3x")
    out = OUT / "dove_shotgun.png"
    stack([top, scene]).save(out)
    print(f"Saved {out}")


def shells_preview():
    """Old vs new shells: casing beside the hunter (3x), HUD icons (8x)."""
    import draw_shells as shells
    casing, hud, empty = shells.build()
    old_full = Image.open(SOURCE / "shotgunshell.png").convert("RGBA")
    old_full = old_full.crop(old_full.getbbox())
    old_casing = old_full.resize((4, 8), Image.Resampling.BILINEAR)      # as it shows now
    old_hud = old_full.resize((8, 15), Image.Resampling.BILINEAR)

    scene = Image.new("RGBA", (120, 60), (0, 0, 0, 0))
    bg = background()
    scene.alpha_composite(bg.crop((0, 120, 120, 180)))
    place = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    place_hunter(place, 30, 20, True)
    place_hunter(place, 85, 20, True)
    scene.alpha_composite(place.crop((0, 120, 120, 180)))
    for x, y, rot in ((14, 52, 0), (22, 54, 90), (8, 50, 40)):
        scene.alpha_composite(old_casing.rotate(rot, expand=True), (x, y))
    for x, y, rot in ((70, 54, 0), (77, 55, 90), (64, 53, 45)):
        c = casing.rotate(rot, expand=True, resample=Image.Resampling.NEAREST)
        scene.alpha_composite(c, (x, y))
    scene = label(upscale(scene.convert("RGB"), 6), "Ejected casings, 6x: old (left, ~4x8) vs new (right, 2x4)")

    bar = Image.new("RGBA", (90, 21), (20, 18, 26, 255))
    for i in range(3):
        bar.alpha_composite(old_hud if i < 2 else old_hud.point(lambda v: v // 3), (3 + i * 10, 3))
    for i in range(3):
        bar.alpha_composite(hud if i < 2 else empty, (50 + i * 10, 4))
    bar = label(upscale(bar.convert("RGB"), 8), "HUD chamber, 8x: old (left) vs new 7x13 (right)",
                "Two loaded, one spent. Old 'spent' shown dimmed here only to compare.")
    out = OUT / "dove_shells.png"
    stack([scene, bar]).save(out)
    print(f"Saved {out}")


def dove_frames_preview():
    """Dove frames 10x, doves in the scene at 3x, plus an animated flap GIF."""
    import draw_dove as dove
    f = dove.build()
    sky = (255, 239, 122, 255)
    old = Image.open(SOURCE / "dove4.png").convert("RGBA")
    old = old.crop(old.getbbox())
    old = old.resize((15, round(old.height * 15 / old.width)), Image.Resampling.BILINEAR)

    names = ["up", "mid", "down", "limp"]
    sheet = Image.new("RGBA", (len(names) * (dove.W + 4) + 4 + old.width + 8, dove.H + 4), sky)
    for i, n in enumerate(names):
        sheet.alpha_composite(f[n], (4 + i * (dove.W + 4), 2))
    sheet.alpha_composite(old, (sheet.width - old.width - 4, 4))
    sheet = label(upscale(sheet.convert("RGB"), 10), "Dove frames, 10x: up, level, down, limp  |  old dove (far right)",
                  f"{dove.W}x{dove.H} canvas, body stays put between frames. Faces right; Unity flips it for left.")

    scene = background()
    spots = [(60, 30, "up", False), (90, 44, "mid", False), (150, 22, "down", True),
             (200, 50, "mid", True), (250, 34, "up", False), (215, 90, "limp", False)]
    for x, y, n, left in spots:
        img = f[n].transpose(Image.Transpose.FLIP_LEFT_RIGHT) if left else f[n]
        scene.alpha_composite(img, (x, y))
    place_hunter(scene, 40, 40, True)
    scene = label(upscale(scene.convert("RGB"), 3), "Doves in scene, 3x (one limp, falling)")

    out = OUT / "dove_dove.png"
    stack([sheet, scene]).save(out)
    print(f"Saved {out}")

    cycle = [f[n] for n in ("up", "mid", "down", "mid")]
    gif = []
    for fr in cycle:
        g = Image.new("RGBA", (dove.W + 8, dove.H + 8), sky)
        g.alpha_composite(fr, (4, 4))
        gif.append(upscale(g.convert("RGB"), 10))
    gif[0].save(OUT / "dove_flap.gif", save_all=True, append_images=gif[1:], duration=90, loop=0)
    print(f"Saved {OUT / 'dove_flap.gif'}")




def dove_scene_gif():
    """Animated scene: doves flap across on sine waves; one is shot and falls limp."""
    import math
    import draw_dove as dove
    kinds = list(dove.VARIANTS)
    fs = [dove.build(k) for k in kinds]
    flap = ["up", "mid", "down", "mid"]
    bg = background()
    feet_x = 60
    shoulder = (feet_x - 13 + hunter.SHOULDER[0], GROUND - 52 + hunter.SHOULDER[1])
    # x0, y0, speed (px/frame, - = flying left), wave amplitude, wave speed, flap phase
    birds = [(-20, 40, 1.6, 6, 0.15, 0), (330, 60, -1.3, 4, 0.11, 1),
             (-60, 25, 1.9, 5, 0.18, 2), (360, 35, -1.7, 7, 0.13, 3)]
    target, shot_at = 0, 70
    frames = []
    fall = None
    for t in range(150):
        c = bg.copy()
        aim = 45
        for i, (x0, y0, v, amp, ws, ph) in enumerate(birds):
            x = x0 + v * t
            y = y0 + amp * math.sin(t * ws + ph)
            if i == target and t >= shot_at:
                if fall is None:
                    fall = [x, y, v * 0.5, -0.5]            # keep some forward drift
                fall[0] += fall[2]
                fall[3] += 0.12                               # gravity
                fall[1] += fall[3]
                if fall[1] > GROUND - 10:
                    continue
                x, y, img = fall[0], fall[1], fs[i % 3]["limp"]
            else:
                img = fs[i % 3][flap[(t // 2 + ph) % 4]]
            if v < 0:
                img = img.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
            c.alpha_composite(img, (round(x), round(y)))
            if i == target and t < shot_at:
                dx, dy = x + 9 - shoulder[0], shoulder[1] - (y + 7)
                aim = max(5, min(88, math.degrees(math.atan2(dy, abs(dx)))))
        if t >= shot_at and fall:
            dx, dy = fall[0] + 9 - shoulder[0], shoulder[1] - (fall[1] + 7)
            aim = max(5, min(88, math.degrees(math.atan2(dy, abs(dx)))))
        place_hunter(c, feet_x, aim, True)
        frames.append(upscale(c.convert("RGB"), 3))
    out = OUT / "dove_scene.gif"
    frames[0].save(out, save_all=True, append_images=frames[1:], duration=50, loop=0)
    print(f"Saved {out}")



def dove_variants_preview():
    """All color variants, all frames, 8x; plus a mixed flock in the scene GIF."""
    import draw_dove as dove
    sky = (255, 239, 122, 255)
    names = ["up", "mid", "down", "limp"]
    rows = []
    for v in dove.VARIANTS:
        f = dove.build(v)
        r = Image.new("RGBA", (len(names) * (dove.W + 4) + 4, dove.H + 4), sky)
        for i, n in enumerate(names):
            r.alpha_composite(f[n], (4 + i * (dove.W + 4), 2))
        rows.append(label(upscale(r.convert("RGB"), 8), v))
    out = OUT / "dove_variants.png"
    stack(rows).save(out)
    print(f"Saved {out}")


BG_NAMES = ["sunflowers_1_predawn", "sunflowers_2_nautical", "sunflowers_3_dawn",
            "sunflowers_4_golden", "sunflowers_5_morning"]


def phase_backgrounds():
    """All 5 sunflower phases, converted with sky dithering (see dove_bg.py)."""
    import dove_bg
    return list(dove_bg.build().values())


def phase_tints(bgs, strength=0.75):
    """Tint per phase: each background's average color relative to full morning.
    Morning = white (no change). Earlier phases get darker and bluer/warmer."""
    import numpy as np
    avgs = [np.asarray(b.convert("RGB"), dtype=float).reshape(-1, 3).mean(0) for b in bgs]
    ref = avgs[-1]
    tints = []
    for a in avgs:
        ratio = np.clip(a / ref, 0, 1)
        t = 1 - strength * (1 - ratio)
        tints.append(tuple(float(round(v, 2)) for v in t))
    return tints


def tint(img, t):
    import numpy as np
    a = np.asarray(img.convert("RGBA"), dtype=float)
    a[..., :3] *= t
    return Image.fromarray(a.clip(0, 255).astype("uint8"), "RGBA")


def phases_preview():
    import draw_dove as dove
    import math
    bgs = phase_backgrounds()
    tints = phase_tints(bgs)
    kinds = list(dove.VARIANTS)
    panels = []
    for n, bg, t in zip(BG_NAMES, bgs, tints):
        halves = []
        for use_tint in (False, True):
            c = Image.new("RGBA", (W, H), bg.getpixel((5, 2)))
            c.alpha_composite(bg, (-20, H - bg.height))
            actors = Image.new("RGBA", (W, H), (0, 0, 0, 0))
            for i, (x, y, fr) in enumerate([(120, 40, "mid"), (170, 26, "up"), (230, 52, "down"),
                                             (270, 30, "mid"), (150, 70, "limp")]):
                actors.alpha_composite(dove.build(kinds[i % 3])[fr], (x, y))
            place_hunter(actors, 50, 40, True)
            c.alpha_composite(tint(actors, t) if use_tint else actors)
            halves.append(c.crop((0, 0, W, H)))
        row = Image.new("RGB", (W * 2 + 4, H), (10, 9, 14))
        row.paste(halves[0].convert("RGB"), (0, 0))
        row.paste(halves[1].convert("RGB"), (W + 4, 0))
        panels.append(label(upscale(row, 2), f"{n}:  plain (left)  vs  tinted {t} (right)"))
    out = OUT / "dove_phases.png"
    stack(panels).save(out)
    print(f"Saved {out}")
    print("tints", tints)


def flowers_preview():
    """Original sunflowers (in the background) vs lifted-out sprites, 8x."""
    import dove_flowers
    fl = dove_flowers.extract()
    for n, img in fl.items():
        img.save(dove_flowers.OUT / f"flower_src_{n}.png")
    orig = Image.open(dove_flowers.OUT / "dove_bg_sunflowers_5_morning.png").crop((0, 95, 52, 168))
    sheet = Image.new("RGBA", (orig.width + sum(f.width + 4 for f in fl.values()) + 12, orig.height), (200, 208, 232, 255))
    sheet.alpha_composite(orig, (0, 0))
    x = orig.width + 8
    for f in fl.values():
        sheet.alpha_composite(f, (x, sheet.height - f.height))
        x += f.width + 4
    out = OUT / "dove_flowers.png"
    label(upscale(sheet.convert("RGB"), 8), "Sunflowers: in the original background (left) vs lifted out as sprites (right), 8x",
          "Background fringe peeled off, holes filled with leaf shadow, dark outline added. Base for all field layers.").save(out)
    print(f"Saved {out}")


def late_flowers_preview():
    import dove_flowers
    fl = dove_flowers.build()
    for (n, k), img in fl.items():
        img.save(dove_flowers.OUT / f"flower_{n}_{k}.png")
    kinds = ["bloom", "faded", "seed"]
    order = sorted(fl, key=lambda t: (kinds.index(t[1]), t[0]))
    cw = max(i.width for i in fl.values()) + 4
    ch = max(i.height for i in fl.values()) + 4
    sheet = Image.new("RGBA", (cw * len(order) + 4, ch), (200, 208, 232, 255))
    for i, key in enumerate(order):
        img = fl[key]
        sheet.alpha_composite(img, (4 + i * cw, ch - img.height - 2))
    out = OUT / "dove_late_flowers.png"
    label(upscale(sheet.convert("RGB"), 6), "Sunflowers x3 plants, 6x: bloom | faded | seed head (drooping east)",
          "Faded: dull petals, a few dropped. Seed: heavy head on a bent neck. Late versions have drying leaves, more toward the bottom.").save(out)
    print(f"Saved {out}")


def field_preview():
    """Original background + raised horizon + far power line + foreground flowers:
    still of all 5 phases (tinted), plus an animated golden-phase GIF."""
    import math
    import dove_field as fld
    import dove_bg
    import draw_dove as dove
    bgs = list(dove_bg.build().values())
    tints = phase_tints(bgs)
    line = fld.power_line()
    fg = fld.foreground()
    extras = (fld.far_live(), fld.bg_dead())
    # tiny far doves: (id, span, x on the wire). Some sit the whole time, others come and go.
    perched = [(0, 0, 40), (1, 0, 48), (2, 3, 120), (3, 4, 200), (4, 7, 300)]
    # (kind, start frame, dove id or new perch, direction it flies off / in from)
    events = [("leave", 30, 2, -1), ("arrive", 60, (5, 6, 268), 1),
              ("leave", 150, 1, 1), ("arrive", 170, (6, 5, 214), -1)]
    FLY = 120                     # frames per flight: slow, they're far away

    def wire_state(i, spans):
        """Which doves sit on the wire at frame i, and where the flying ones are."""
        sitting = {d: (si, x) for d, si, x in perched}
        flying = []
        for kind, start, who, side in events:
            if kind == "leave":
                si, x = sitting[who]
                if i >= start:
                    del sitting[who]
                    k = i - start
                    if k < FLY:
                        f = k / FLY
                        y0 = fld.span_y(spans[si], x)
                        flying.append((x + side * 45 * f, y0 - 2 - 26 * f * (2 - f), k))
            else:
                d, si, x = who
                k = i - start
                if k >= FLY:
                    sitting[d] = (si, x)
                elif k >= 0:
                    f = 1 - k / FLY                                # 1 far away -> 0 landed
                    y0 = fld.span_y(spans[si], x)
                    flying.append((x + side * 45 * f, y0 - 2 - 26 * f * (2 - f), k))
        on_wire = []
        for d, (si, x) in sitting.items():
            bob = (i // 40 + d) % 3 == 0                           # now and then a head bob
            on_wire.append(("sit2" if bob else "sit1", si, x))
        flyers = [("fly1" if (k // 3) % 2 else "fly2", x - 1, y) for x, y, k in flying]
        return on_wire, flyers

    wire = wire_state(0, line[1])[0]

    stills = []
    for name, bg, t in zip(BG_NAMES, bgs, tints):
        img = fld.compose_simple(bg, hunter_fn=lambda c: place_hunter(c, 150, 50, True),
                                 tint=t, wire_doves=wire, line=line, fg=fg, extras=extras)
        stills.append(label(upscale(img.convert("RGB"), 2), name))
    stack(stills).save(OUT / "dove_field_phases.png")
    print(f"Saved {OUT / 'dove_field_phases.png'}")

    kinds = list(dove.VARIANTS)
    fs = [dove.build(k) for k in kinds]
    flap = ["up", "mid", "down", "mid"]
    bg, t = bgs[3], tints[3]
    frames = []
    N = 300
    for i in range(N):
        phase = i / N
        hx = round(40 + 250 * (1 - abs(1 - 2 * phase)))       # walks right, then back
        facing = phase < 0.5
        aim = 35 + 30 * math.sin(i * 0.05)
        on_wire, flyers = wire_state(i, line[1])
        img = fld.compose_simple(bg, hunter_fn=lambda c: place_hunter(c, hx, aim, facing, walking=True),
                                 tint=t, wire_doves=on_wire, flyers=flyers, line=line, fg=fg,
                                 extras=extras)
        for j in range(3):                                     # a flock of big doves
            x = -30 + ((i % 200) - 20 * j) * 1.8
            y = 40 + 12 * j + 5 * math.sin(i * 0.15 + j)
            if -25 < x < 330:
                img.alpha_composite(fs[j % 3][flap[(i // 2 + j) % 4]], (round(x), round(y)))
        frames.append(upscale(img.convert("RGB"), 3))
    out = OUT / "dove_field.gif"
    frames[0].save(out, save_all=True, append_images=frames[1:], duration=50, loop=0)
    print(f"Saved {out}")


if __name__ == "__main__":
    hunter_preview()
    shotgun_compare()
    shells_preview()
    dove_frames_preview()
    dove_scene_gif()
    dove_variants_preview()
    phases_preview()
    flowers_preview()
    late_flowers_preview()
    field_preview()
