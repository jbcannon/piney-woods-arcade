"""
Pocket Gopher Dig sounds (all synthesized), 3 versions of each to choose from.
Kept sparse: only sounds that tell the player something. Jingles are in D minor (the music's key).

Writes Tools/audio/out/pg_<sound>_v1..v3.wav (plus pg_<sound>_v<n>_demo.wav for sounds that
repeat, like digging, so you can hear them in rhythm), and a listening page
Tools/audio/preview/gopher_sounds.html.
Run:  python Tools/audio/make_gopher_sfx.py
"""
from pathlib import Path

import numpy as np
from scipy.signal import fftconvolve, resample

import synth
from synth import SR, bandpass, lowpass, reverb_ir, save, freq

HERE = Path(__file__).parent
OUT = HERE / "out"
PAGE = HERE / "preview" / "gopher_sounds.html"
OUT.mkdir(exist_ok=True)
PAGE.parent.mkdir(exist_ok=True)


# Jeff's picks. "step" is on trial: may end up silent (GopherAudio > Step Volume = 0).
# After changing a pick: re-run, then copy out/pg_<name>_v<n>.wav over Assets/Games/PocketGopher/Audio/pg_<name>.wav
CHOSEN = {"dig": 2, "step": 1, "dump": 1, "kick": 1, "bury": 3, "breakfree": 1, "ghost": 3,
          "antwarn": 1, "antsting": 1, "rockwobble": 1, "rockfall": 1, "rockcrash": 1,
          "fossil": 3, "tuber": 3, "caught": 3, "levelclear": 1, "gameover": 2}


def secs(s):
    return int(s * SR)


def tax(n):
    return np.arange(n) / SR


def noise(n, seed):
    return np.random.default_rng(seed).normal(0, 1, n)


def decay(n, tau):
    return np.exp(-tax(n) / tau)


def stereo(mono):
    return np.stack([mono, mono], 1)


def room(mono, amount=0.2, length=0.6):
    """Small dirt-tunnel room: short, dull echo."""
    ir = lowpass(reverb_ir(length, 8)[:, 0], 2500)
    dry = np.concatenate([mono, np.zeros(secs(length))])
    return dry + fftconvolve(dry, ir)[: len(dry)] * amount


def tone(f, n, harmonics=1):
    ph = 2 * np.pi * np.cumsum(np.broadcast_to(f, (n,))) / SR
    return sum(np.sin(h * ph) / h for h in range(1, harmonics + 1))


def chip(f, n, square=0.3):
    ph = 2 * np.pi * np.cumsum(np.broadcast_to(f, (n,))) / SR
    return np.sign(np.sin(ph)) * square + np.sin(ph) * 0.6


def env(n, attack, release):
    t = tax(n)
    dur = n / SR
    return np.clip(t / max(attack, 1e-4), 0, 1) * np.clip((dur - t) / max(release, 1e-4), 0, 1)


def grains(n, rate, seed, lo=2000, hi=8000, size=0.004):
    """Sparse little clicks (sand grains, crackle)."""
    rng = np.random.default_rng(seed)
    x = np.zeros(n)
    g = secs(size)
    for _ in range(int(rate * n / SR)):
        i = rng.integers(0, max(1, n - g))
        x[i:i + g] += rng.normal(0, 1, g) * np.hanning(g) * rng.uniform(0.3, 1)
    return bandpass(x, lo, hi)


def pitch(x, factor):
    """Higher by factor (shorter)."""
    return resample(x, max(1, int(len(x) / factor)))


def seq(sound, gap, count, pitches=None):
    """A few repeats in a row (for the demo files)."""
    n = secs(gap * count) + len(sound)
    out = np.zeros(n)
    for k in range(count):
        s = sound if pitches is None else pitch(sound, pitches[k])
        i = secs(gap * k)
        out[i:i + len(s)] += s
    return out


def notes(seq_notes, inst, gap_scale=1.0):
    """[(start_s, dur_s, 'D5', vel)] -> mono"""
    end = max(s + d for s, d, _, _ in seq_notes) + 0.6
    out = np.zeros(secs(end))
    for s, d, nm, vel in seq_notes:
        for one in (nm if isinstance(nm, (list, tuple)) else [nm]):     # a list = chord
            x = inst(freq(one), d, vel)
            i = secs(s * gap_scale)
            out[i:i + len(x)] += x[: len(out) - i]
    return out


# ---------------------------------------------------------------- sounds
# each returns mono; v = 1, 2, 3

def dig(v):
    """One scrape of fresh sand. Plays on every other step while digging."""
    if v == 1:      # sandy scrape
        n = secs(0.11)
        x = bandpass(noise(n, 1), 1200, 5000) * env(n, 0.01, 0.08) + grains(n, 300, 2) * 0.6
    elif v == 2:    # deeper shove of damp sand
        n = secs(0.14)
        x = bandpass(noise(n, 3), 300, 1800) * env(n, 0.02, 0.1) * 1.2 + grains(n, 150, 4, 1000, 4000) * 0.4
    else:           # quick double paw scratch
        n1 = secs(0.06)
        a = bandpass(noise(n1, 5), 1800, 6000) * env(n1, 0.005, 0.05)
        x = np.concatenate([a, np.zeros(secs(0.03)), a * 0.7])
    return room(x, 0.15)


def step(v):
    """Tiny footfall walking an open tunnel (very quiet in game, or left out)."""
    n = secs(0.04)
    if v == 1:
        x = lowpass(noise(n, 10), 500) * decay(n, 0.01)
    elif v == 2:
        x = bandpass(noise(n, 11), 1500, 4000) * decay(n, 0.006) * 0.6
    else:
        x = tone(120, n) * decay(n, 0.012) + lowpass(noise(n, 12), 800) * decay(n, 0.008) * 0.5
    return x


def dump(v):
    """Dumping the load onto a mound at the surface."""
    if v == 1:      # whoomph + pour
        n = secs(0.7)
        t = tax(n)
        whoomph = lowpass(noise(n, 20), 700) * decay(n, 0.08) * 1.5
        pour = grains(n, 900, 21, 1500, 7000) * np.clip((t - 0.05) / 0.1, 0, 1) * np.clip((0.7 - t) / 0.4, 0, 1)
        x = whoomph + pour * 0.8
    elif v == 2:    # short soft plop
        n = secs(0.35)
        x = lowpass(noise(n, 22), 900) * decay(n, 0.07) + grains(n, 500, 23) * decay(n, 0.15) * 0.5
    else:           # pour, then a happy two-note "done"
        n = secs(0.5)
        t = tax(n)
        x = grains(n, 1000, 24, 1500, 7000) * np.clip((0.5 - t) / 0.3, 0, 1) * 0.8
        x = np.concatenate([x, np.zeros(secs(0.3))])
        ding = notes([(0.25, 0.15, "A5", 0.25), (0.37, 0.25, "D6", 0.25)], synth.bell)
        x[: len(ding)] += ding[: len(x)]
    return room(x, 0.2)


KICK_PITCH = [1.0, 1.12, 1.26, 1.41]   # each kick on the same enemy is a step higher


def kick(v):
    """Kick of sand at an enemy. The game raises the pitch with each kick (4 kicks to bury)."""
    if v == 1:      # puff
        n = secs(0.12)
        x = bandpass(noise(n, 30), 800, 4000) * env(n, 0.004, 0.1) + tone(220, n) * decay(n, 0.03) * 0.3
    elif v == 2:    # thwip: puff with a little rising tone
        n = secs(0.13)
        t = tax(n)
        x = bandpass(noise(n, 31), 1000, 5000) * env(n, 0.003, 0.1) * 0.8 + tone(330 + 900 * t, n) * decay(n, 0.05) * 0.35
    else:           # gritty spray
        n = secs(0.16)
        x = grains(n, 1500, 32, 1500, 8000) * env(n, 0.002, 0.13) * 1.3 + lowpass(noise(n, 33), 500) * decay(n, 0.02)
    return x


def bury(v):
    """An enemy is buried (worth points)."""
    if v == 1:      # thump + rising "got it"
        n = secs(0.2)
        t = tax(n)
        thump = tone(90 - 40 * t / 0.2, n) * decay(n, 0.06)
        x = np.concatenate([thump, np.zeros(secs(0.3))])
        x += notes([(0.05, 0.1, "D5", 0.3), (0.13, 0.2, "A5", 0.3)], lambda f, d, vel: chip(f, secs(d)) * env(secs(d), 0.005, 0.06) * vel)[: len(x)]
    elif v == 2:    # thump + sand settling
        n = secs(0.45)
        x = tone(80, n) * decay(n, 0.07) + grains(n, 600, 40) * decay(n, 0.2) * 0.6
    else:           # pluck arpeggio
        x = notes([(0, 0.12, "D5", 0.5), (0.07, 0.12, "F5", 0.5), (0.14, 0.3, "A5", 0.6)], synth.pluck)
        n = secs(0.15)
        x[:n] += tone(70, n) * decay(n, 0.05) * 0.8
    return x


def breakfree(v):
    """An enemy shakes the sand off before you finish burying it."""
    n = secs(0.35)
    t = tax(n)
    rate = {1: 22, 2: 14, 3: 30}[v]
    shake = 0.5 + 0.5 * np.sign(np.sin(2 * np.pi * rate * t))
    x = bandpass(noise(n, 50 + v), 1500, 6000) * shake * env(n, 0.01, 0.1)
    if v == 2:
        x += tone(140 - 60 * t / 0.35, n) * env(n, 0.01, 0.1) * 0.3
    return x


def ghost(v):
    """A snake starts burrowing through the sand straight at you."""
    n = secs(0.9)
    t = tax(n)
    swell = np.sin(np.pi * t / 0.9) ** 1.5
    if v == 1:      # low sandy hiss
        x = bandpass(noise(n, 60), 250, 1200) * swell
    elif v == 2:    # hiss with a rumble under it
        x = bandpass(noise(n, 61), 400, 2000) * swell * 0.6 + tone(55, n, 3) * swell * 0.5
    else:           # snake hiss, higher
        x = bandpass(noise(n, 62), 2500, 8000) * swell * 0.8
    return room(x, 0.25)


def antwarn(v):
    """Fire ants flash: they're about to sting."""
    n = secs(0.6)
    t = tax(n)
    f = {1: 180 + 200 * t / 0.6, 2: 260 + 120 * t / 0.6, 3: 140 + 340 * (t / 0.6) ** 2}[v]
    buzz = np.sign(np.sin(2 * np.pi * np.cumsum(f) / SR)) * (0.6 + 0.4 * np.sin(2 * np.pi * 45 * t))
    return lowpass(buzz, 2500) * env(n, 0.05, 0.05) * 0.5


def antsting(v):
    """The sting cloud comes out (2 tiles in front of the ants)."""
    n = secs(0.7)
    t = tax(n)
    if v == 1:      # biting: fast dry jaw clicks, many tiny "tsk"s
        x = np.zeros(n)
        rng = np.random.default_rng(70)
        k = secs(0.006)
        for st in np.arange(0, 0.65, 1 / 28):
            i = secs(st + rng.uniform(0, 0.01))
            x[i:i + k] += bandpass(rng.normal(0, 1, k), 2500, 6000) * np.hanning(k) * rng.uniform(0.5, 1)
        x *= env(n, 0.01, 0.2)
    elif v == 2:    # prickly zap: a sharp falling chirp with fizz on it
        f = 1800 * 2 ** (-t * 4)
        x = chip(f, n, 0.4) * decay(n, 0.15) * 0.5 + grains(n, 1500, 71, 3000, 9000) * decay(n, 0.2) * 0.6
    else:           # swarm: a cluster of detuned insect buzzes
        x = sum(np.sign(np.sin(2 * np.pi * np.cumsum(np.full(n, f0) + 15 * np.sin(2 * np.pi * (5 + j) * t)) / SR))
                for j, f0 in enumerate((230, 262, 295, 340)))
        x = bandpass(x, 300, 3000) * env(n, 0.05, 0.3) * 0.25
    return x


def rockwobble(v):
    """Limestone starts to wobble after you dig out from under it."""
    n = secs(0.8)
    if v == 1:      # rocking: stone clacks back and forth, tock-tick-tock
        x = np.zeros(n)
        for k, st in enumerate(np.arange(0, 0.75, 0.13)):
            m = secs(0.05)
            f = 900 if k % 2 == 0 else 650
            clack = (tone(f, m, 3) * 0.5 + bandpass(noise(m, 80 + k), 1500, 5000)) * decay(m, 0.012)
            i = secs(st)
            x[i:i + m] += clack
        x += lowpass(noise(n, 86), 300) * 0.15 * env(n, 0.05, 0.1)
    elif v == 2:    # deep creak: a slow groaning pitch bending up and down
        t = tax(n)
        f = 70 + 25 * np.sin(2 * np.pi * 2.5 * t)
        x = lowpass(chip(f, n, 0.5), 600) * env(n, 0.08, 0.15) * (0.7 + 0.3 * np.sin(2 * np.pi * 9 * t))
    else:           # rattling pebbles: little stones tumbling off it
        x = grains(n, 60, 87, 1200, 5000, size=0.012) * 2.5 * env(n, 0.03, 0.2)
        x += grains(n, 400, 88, 2000, 7000) * 0.4 * env(n, 0.03, 0.2)
    return x


def rockfall(v):
    """The rock drops."""
    n = secs(0.35)
    t = tax(n)
    if v == 1:      # short falling whistle
        x = tone(900 - 500 * t / 0.35, n) * env(n, 0.02, 0.05) * 0.3 + bandpass(noise(n, 90), 500, 2000) * 0.3 * env(n, 0.02, 0.05)
    elif v == 2:    # whoosh only
        x = bandpass(noise(n, 91), 300, 1500) * (t / 0.35) * env(n, 0.01, 0.03)
    else:           # trickle of grit falling with it
        x = grains(n, 700, 92, 1200, 6000) * env(n, 0.02, 0.1)
    return x


def rockcrash(v):
    """The rock lands and crumbles (the game plays it louder when it crushes snakes)."""
    n = secs(0.6)
    t = tax(n)
    boom = tone(60 - 25 * t / 0.6, n, 2) * decay(n, 0.12)
    crumble = bandpass(noise(n, 100 + v), 300, 3000) * decay(n, 0.15) + grains(n, 800, 104, 1000, 6000) * decay(n, 0.3) * 0.6
    mix = {1: (1.0, 0.8), 2: (1.3, 0.5), 3: (0.6, 1.2)}[v]
    return room(boom * mix[0] + crumble * mix[1], 0.3)


def fossil(v):
    """Picking up a fossil."""
    if v == 1:
        return notes([(0, 0.2, "A5", 0.5), (0.1, 0.4, "D6", 0.5)], synth.bell)
    if v == 2:
        return notes([(0, 0.12, "D6", 0.4), (0.08, 0.12, "F6", 0.4), (0.16, 0.4, "A6", 0.4)], synth.bell)
    x = notes([(0, 0.3, "A5", 0.5), (0.12, 0.5, "E6", 0.4)], synth.pluck)
    return x + np.concatenate([grains(secs(0.2), 500, 110), np.zeros(len(x) - secs(0.2))]) * 0.3


def tuber(v):
    """Eating the bonus tuber."""
    one = lambda seed: bandpass(noise(secs(0.07), seed), 800, 5000) * env(secs(0.07), 0.003, 0.05) + grains(secs(0.07), 900, seed + 1) * 0.6
    gap = np.zeros(secs(0.06))
    if v == 1:      # chomp chomp
        return np.concatenate([one(120), gap, one(122)])
    if v == 2:      # chomp chomp chomp, higher
        return pitch(np.concatenate([one(124), gap, one(126), gap, one(128)]), 1.25)
    x = np.concatenate([one(130), gap, one(132), np.zeros(secs(0.5))])   # chomps + little tune
    tune = notes([(0.25, 0.1, "D5", 0.4), (0.33, 0.1, "F5", 0.4), (0.41, 0.25, "A5", 0.4)], synth.pluck)
    x[: len(tune)] += tune[: len(x)]
    return x


def caught(v):
    """You get caught (lose a life). Ducks the music."""
    if v == 1:
        return notes([(0, 0.15, "A4", 0.6), (0.15, 0.15, "G4", 0.6), (0.3, 0.15, "F4", 0.6), (0.45, 0.5, "D4", 0.6)], synth.pluck)
    if v == 2:
        n = secs(0.8)
        t = tax(n)
        return chip(440 * 2 ** (-t * 1.5), n) * env(n, 0.01, 0.3) * 0.5
    return notes([(0, 0.25, "D5", 0.5), (0.25, 0.25, "C#5", 0.5), (0.5, 0.7, "C5", 0.5)], synth.flute)


def levelclear(v):
    """All enemies gone: level clear jingle."""
    if v == 1:
        return notes([(0, 0.12, "D5", 0.5), (0.12, 0.12, "F5", 0.5), (0.24, 0.12, "A5", 0.5), (0.36, 0.5, "D6", 0.6)], synth.pluck)
    if v == 2:
        return notes([(0, 0.15, "A4", 0.5), (0.15, 0.15, "D5", 0.5), (0.3, 0.15, "E5", 0.5), (0.45, 0.15, "F5", 0.5),
                      (0.6, 0.6, "A5", 0.6)], synth.banjo)
    return notes([(0, 0.2, "D5", 0.5), (0.2, 0.2, "A5", 0.5), (0.4, 0.2, "F5", 0.5), (0.6, 0.7, "D6", 0.5)], synth.flute)


def gameover(v):
    """Game over (out of lives)."""
    if v == 1:
        return notes([(0, 0.35, "A4", 0.5), (0.35, 0.35, "F4", 0.5), (0.7, 0.35, "E4", 0.5), (1.05, 1.0, "D4", 0.5)], synth.flute)
    if v == 2:
        return notes([(0, 0.3, "D5", 0.5), (0.3, 0.3, "A4", 0.5), (0.6, 0.3, "F4", 0.5), (0.9, 1.0, "D4", 0.6)], synth.pluck)
    return notes([(0, 0.4, ["D4", "F4", "A4"], 0.35), (0.5, 0.4, ["C#4", "E4", "A4"], 0.35), (1.0, 1.2, ["D4", "F4", "A4"], 0.35)], synth.pad)


# name: (function, what it's for, [label v1, v2, v3], demo (gap s, count, pitches) or None)
SOUNDS = {
    "dig": (dig, "Digging fresh sand: one scrape on every other step while tunneling (the hardworking sound).",
            ["sandy scrape", "deeper shove", "double paw scratch"], (0.25, 8, None)),
    "step": (step, "Walking through an open tunnel: very quiet footfalls (or we leave it silent).",
             ["soft thud", "tiny tick", "padded thump"], (0.125, 12, None)),
    "dump": (dump, "Popping out at the surface with sand: the load dumps onto a mound.",
             ["whoomph + pour", "short plop", "pour + 'done' ding"], None),
    "kick": (kick, "Kicking sand at a snake or ants (Space). Each kick on the same enemy is pitched up; the demo plays all 4.",
             ["puff", "thwip", "gritty spray"], (0.22, 4, KICK_PITCH)),
    "bury": (bury, "The 4th kick: enemy buried, points.",
             ["thump + 'got it'", "thump + sand settling", "pluck arpeggio"], None),
    "breakfree": (breakfree, "An enemy shakes off the sand before you bury it.",
                  ["fast rattle", "slow rattle + groan", "buzzy rattle"], None),
    "ghost": (ghost, "A snake starts burrowing through solid sand toward you (it turns see-through).",
              ["low sandy hiss", "hiss + rumble", "snake hiss"], None),
    "antwarn": (antwarn, "Fire ants flash red: a sting is coming in 0.6 s.",
                ["rising buzz", "high buzz", "fast-rising buzz"], None),
    "antsting": (antsting, "The ants' sting cloud shoots 2 tiles ahead.",
                 ["biting jaw clicks", "prickly zap", "swarm buzz"], None),
    "rockwobble": (rockwobble, "Limestone wobbles after you dig out from under it.",
                   ["rocking clacks", "deep creak", "rattling pebbles"], None),
    "rockfall": (rockfall, "The limestone drops.",
                 ["falling whistle", "whoosh", "trickle of grit"], None),
    "rockcrash": (rockcrash, "The limestone lands and crumbles (louder if it crushes snakes).",
                  ["boom + crumble", "big boom", "mostly crumble"], None),
    "fossil": (fossil, "Picking up a fossil from the limestone.",
               ["two-note chime", "three-note chime", "pluck + grit"], None),
    "tuber": (tuber, "Eating the bonus tuber that pops up on the surface.",
              ["chomp chomp", "nibble nibble nibble", "chomps + little tune"], None),
    "caught": (caught, "A snake or ants get you: lose a life.",
               ["falling pluck", "falling chirp", "sad flute slide"], None),
    "levelclear": (levelclear, "Last enemy gone: LEVEL CLEAR.",
                   ["pluck arpeggio", "banjo run", "flute"], None),
    "gameover": (gameover, "Out of lives: GAME OVER.",
                 ["slow flute", "falling pluck", "soft chords"], None),
}


def page():
    rows = []
    for name, (_, what, labels, demo) in SOUNDS.items():
        cells = []
        for v, label in enumerate(labels, 1):
            extra = (f'<br><small>in rhythm:</small><br><audio controls preload="none" '
                     f'src="../out/pg_{name}_v{v}_demo.wav"></audio>') if demo else ""
            mark = ' <span class="pick">PICKED</span>' if CHOSEN.get(name) == v else ""
            cells.append(f'<td><b>v{v}</b>{mark} <small>{label}</small><br>'
                         f'<audio controls preload="none" src="../out/pg_{name}_v{v}.wav"></audio>{extra}</td>')
        rows.append(f'<tr><th>{name}<div class="what">{what}</div></th>{"".join(cells)}</tr>')
    html = f"""<!DOCTYPE html><html><head><meta charset="utf-8"><title>Pocket Gopher Dig sounds</title>
<style>body{{font-family:sans-serif;background:#1e120c;color:#f3d47a;padding:16px}}
table{{border-collapse:collapse}}td,th{{border:1px solid #5c3522;padding:8px;vertical-align:top}}
th{{text-align:left;text-transform:uppercase;width:260px}}.what{{text-transform:none;font-weight:normal;color:#e8c9a0;font-size:13px;margin-top:4px}}
small{{color:#c99a6e}}.pick{{background:#6a9a3a;color:#fff;padding:1px 5px;font-size:11px}}audio{{width:220px;margin-top:4px}}</style></head>
<body><h2>Pocket Gopher Dig sounds</h2>
<p>Tell Claude which version you like for each (e.g. "dig v2"), or what to change. "None" is fine too.</p>
<table>{''.join(rows)}</table></body></html>"""
    PAGE.write_text(html, encoding="utf-8")


if __name__ == "__main__":
    for name, (fn, _, _, demo) in SOUNDS.items():
        for v in (1, 2, 3):
            x = fn(v)
            save(OUT / f"pg_{name}_v{v}.wav", stereo(x))
            if demo:
                gap, count, pitches = demo
                save(OUT / f"pg_{name}_v{v}_demo.wav", stereo(seq(x, gap, count, pitches)))
        print(name)
    page()
    print(PAGE)
