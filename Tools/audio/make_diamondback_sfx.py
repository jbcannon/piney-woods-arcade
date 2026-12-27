"""
Diamondback sounds (all synthesized, nothing recorded), 3 versions of each to choose from.

  rattle    real rattlesnake (CC0, freesound 559759 by logee72), seamless loop (plays while a hawk circles)
  hawk      red-tailed hawk scream (when the hawk shows up)
  dive      the hawk diving
  strike    the hawk grabbing you
  wings     heavy wingbeats as the hawk flies off (or carries you away)
  gulp      eating (the game plays it lower for a rabbit, higher for a quail)
  blip      eating an ordinary meal (rat, rabbit, frog): a small coin blip, quieter than bonus
  frog      a squeaky frog chirp when you eat a gopher frog (plays with the blip)
  bonus     catching a squirrel or quail
  flush     quail flushing
  call      bobwhite "bob-WHITE!" when a quail shows up (same whistle as the menu music)
  scamper   squirrel running off
  pop       an animal popping into view (soft sand puff)
  squirrel  a fox squirrel's little chatter as it arrives
  burrow    sliding into / out of a burrow
  gameover  game over
  caught    the hawk gets you: a harsh 'bad news' hit (plays with a loud real hawk scream)
  lifelost  short jingle when the hawk takes a life (in the music's key, E minor)

Writes Tools/audio/out/db_<sound>_v1..v3.wav, plus db_<sound>.wav = the version the game uses
(CHOSEN below), and a listening page Tools/audio/preview/diamondback_sounds.html.
Run:  python Tools/audio/make_diamondback_sfx.py
"""
from pathlib import Path

import numpy as np
from scipy.signal import fftconvolve

import forest
import synth
from synth import SR, bandpass, lowpass, reverb_ir, save

HERE = Path(__file__).parent
OUT = HERE / "out"
PAGE = HERE / "preview" / "diamondback_sounds.html"
OUT.mkdir(exist_ok=True)
PAGE.parent.mkdir(exist_ok=True)

# which version the game uses for each sound (change after listening, then re-run)
CHOSEN = {"rattle": 1, "hawk": 3, "dive": 2, "strike": 1, "wings": 1, "gulp": 1,
          "bonus": 1, "flush": 3, "call": 1, "pop": 1, "squirrel": 1, "scamper": 1, "burrow": 1, "gameover": 1,
          "lifelost": 1, "caught": 2, "blip": 4, "frog": 3}


def secs(s):
    return int(s * SR)


def decay(n, tau):
    return np.exp(-np.arange(n) / SR / tau)


def tax(n):
    return np.arange(n) / SR


def stereo(mono):
    return np.stack([mono, mono], 1)


def noise(n, seed):
    return np.random.default_rng(seed).normal(0, 1, n)


def room(mono, amount=0.25, length=0.9):
    ir = reverb_ir(length, 5)[:, 0]
    dry = np.concatenate([mono, np.zeros(secs(length))])
    wet = fftconvolve(dry, ir)[: len(dry)]
    return dry + wet * amount


def tone(f, n, harmonics=1):
    ph = 2 * np.pi * np.cumsum(np.broadcast_to(f, (n,))) / SR
    return sum(np.sin(h * ph) / h for h in range(1, harmonics + 1))


def chip(f, n, square=0.25):
    ph = 2 * np.pi * np.cumsum(np.broadcast_to(f, (n,))) / SR
    return np.sign(np.sin(ph)) * square + np.sin(ph) * 0.6


# ---------------------------------------------------------------- sounds

RATTLE_FILE = HERE / "incoming" / "559759__logee72__edited-3-rattlesnake.wav"   # CC0, freesound.org/s/559759


def rattle(v):
    """Real rattlesnake (CC0 recording), a stretch cut into a seamless loop with a crossfade."""
    from scipy.io import wavfile
    sr, d = wavfile.read(RATTLE_FILE)
    x = d.astype(float).mean(1) / 32768
    start, length = {1: (3.1, 1.0), 2: (0.1, 2.0), 3: (4.5, 2.5)}[v]
    a, n, xf = int(start * sr), int(length * sr), int(0.12 * sr)
    seg = x[a:a + n + xf].copy()
    out = seg[:n].copy()
    k = np.linspace(0, np.pi / 2, xf)
    out[:xf] = seg[n:n + xf] * np.cos(k) + seg[:xf] * np.sin(k)   # the end blends into the start
    out = bandpass(out, 1500, 16000)
    out /= np.sqrt((out ** 2).mean())
    return stereo(out)


def hawk(v):
    """Hoarse falling scream: a harmonic tone gliding down, roughened with noise."""
    dur, f0, f1, rasp_amt, verb = {1: (1.5, 2900, 2000, 0.5, 0.45),
                                    2: (1.9, 2500, 1500, 0.9, 0.4),
                                    3: (1.0, 3300, 2500, 0.35, 0.7)}[v]
    n = secs(dur)
    t = tax(n)
    f = f0 - (f0 - f1) * (t / dur) ** 0.7
    tn = tone(f, n, 5)
    rasp = bandpass(noise(n, 20 + v), 1500, 5000) * (0.6 + 0.4 * np.sin(2 * np.pi * 70 * t))
    env = np.clip(t / 0.06, 0, 1) * np.clip((dur - t) / (dur / 3), 0, 1) ** 1.5
    x = bandpass(tn * 0.6 + rasp * rasp_amt, 900, 7000) * env
    return stereo(room(x, verb, 1.4))


def dive(v):
    if v == 1:      # whoosh rising in steps
        n = secs(0.5)
        t = tax(n)
        nz = noise(n, 30)
        x = np.zeros(n)
        for a in (0, 0.1, 0.2, 0.3, 0.4):
            i, j = secs(a), secs(a + 0.1)
            lo = 400 + 3000 * a
            x[i:j] = bandpass(nz, lo, lo * 2.5)[i:j]
        env = (t / 0.5) ** 2 * np.clip((0.5 - t) / 0.04, 0, 1)
        return stereo(lowpass(x * env, 6000))
    if v == 2:      # long smooth rush of air
        n = secs(0.8)
        t = tax(n)
        x = bandpass(noise(n, 31), 300, 3000) * (t / 0.8) ** 1.5 * np.clip((0.8 - t) / 0.06, 0, 1)
        return stereo(x)
    n = secs(0.6)  # v3: falling whistle over the air
    t = tax(n)
    whistle = np.sin(2 * np.pi * np.cumsum(2400 - 1400 * t / 0.6) / SR) * 0.3
    air = bandpass(noise(n, 32), 800, 5000) * 0.6
    return stereo((whistle + air) * (t / 0.6) * np.clip((0.6 - t) / 0.05, 0, 1))


def strike(v):
    n = secs(0.45)
    t = tax(n)
    low, tau, feath = {1: (250, 0.04, 0.35), 2: (600, 0.015, 0.55), 3: (160, 0.07, 0.25)}[v]
    thump = lowpass(noise(n, 40 + v), low) * decay(n, tau) * 1.8
    f = 80 + 50 * np.exp(-t / 0.02)
    body = np.sin(2 * np.pi * np.cumsum(f) / SR) * decay(n, tau * 1.5) * 0.6
    feathers = bandpass(noise(n, 45 + v), 1500, 6000) * np.exp(-((t - 0.08) / 0.07) ** 2) * feath
    return stereo(thump + body + feathers)


def wingbeat(seed, size=1.0):
    n = secs(0.22 * size)
    t = tax(n)
    whoomp = bandpass(noise(n, seed), 150 / size, 900 / size) * np.exp(-((t - 0.07 * size) / (0.045 * size)) ** 2)
    rustle = bandpass(noise(n, seed + 1), 1500, 4500) * np.exp(-((t - 0.09 * size) / (0.04 * size)) ** 2) * 0.25
    return whoomp + rustle


def wings(v):
    beats, gap, size = {1: (5, 0.27, 1.0), 2: (3, 0.42, 1.5), 3: (7, 0.17, 0.75)}[v]
    n = secs(gap * beats + 0.4)
    x = np.zeros(n)
    for k in range(beats):
        i = secs(k * gap)
        b = wingbeat(50 + k, size) * (1 - k / (beats + 1))
        x[i:i + len(b)] += b[: n - i]
    return stereo(x)


def throat(f0, n, lo, hi):
    """A low, throaty buzz: a pitch (Hz, array) with its harmonics, filtered like a throat."""
    return bandpass(tone(f0, n, 14), lo, hi)


def gulp(v):
    """Eating: kept small and soft, since it plays every time you catch something."""
    if v == 1:      # soft low "bup"
        n = secs(0.12)
        t = tax(n)
        f = 230 - 80 * t / 0.12
        x = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.clip(t / 0.006, 0, 1) * decay(n, 0.035)
        return stereo(x * 0.8)
    if v == 2:      # tiny 2-note retro blip
        n = secs(0.1)
        x = np.zeros(n)
        for k, f in enumerate((660, 880)):
            i = secs(k * 0.04)
            m = n - i
            x[i:] += lowpass(chip(f, m, 0.1), 5000) * decay(m, 0.025) * 0.5
        return stereo(x)
    # v3: soft "tk" tick with a little body
    n = secs(0.08)
    t = tax(n)
    x = bandpass(noise(n, 62), 1200, 5000) * decay(n, 0.006) * 0.6
    x += np.sin(2 * np.pi * 420 * t) * decay(n, 0.02) * 0.5
    return stereo(x)


def bonus(v):
    notes, step, sq = {1: ([784.0, 1046.5, 1568.0], 0.06, 0.2),
                       2: ([987.8, 1318.5], 0.08, 0.3),
                       3: ([523.3, 659.3, 784.0, 1046.5, 1318.5], 0.045, 0.15)}[v]
    n = secs(step * len(notes) + 0.35)
    t = tax(n)
    out = np.zeros(n)
    for k, f in enumerate(notes):
        i = secs(k * step)
        m = n - i
        tau = 0.25 if k == len(notes) - 1 else 0.07
        out[i:] += lowpass(chip(f, m, sq), 7000) * decay(m, tau)
    return stereo(out)


def blip(v):
    # a small muted coin: the squirrel/quail "bonus" chime is the excited one
    notes, step, sq, tail, lp = {1: ([987.8, 1318.5], 0.05, 0.10, 0.08, 2200),   # muted 2-note coin
                                 2: ([1174.7], 0.0, 0.08, 0.10, 2000),          # muted single 'bink'
                                 3: ([783.99, 1046.5], 0.06, 0.0, 0.10, 1800),  # soft, low, sine only
                                 4: ([987.8, 1318.5], 0.045, 0.15, 0.07, 6000)}[v]   # brighter tiny coin
    n = secs(step * len(notes) + tail * 4)
    out = np.zeros(n)
    for k, f in enumerate(notes):
        i = secs(k * step)
        m = n - i
        out[i:] += lowpass(chip(f, m, sq), lp) * decay(m, tail if k == len(notes) - 1 else 0.04)
    return stereo(out * 0.55)


def frog(v):
    def eep(f0, f1, dur, trill=0.0, sq=0.1):
        n = secs(dur)
        f = np.linspace(f0, f1, n)
        x = lowpass(chip(f, n, sq), 5000)
        if trill:
            x *= 0.6 + 0.4 * np.sin(2 * np.pi * trill * np.arange(n) / SR)
        env = np.minimum(1, np.arange(n) / secs(0.008)) * decay(n, dur * 0.5)
        return x * env
    if v == 1:      # one squeaky rising 'eep!'
        out = eep(1700, 2600, 0.09)
    elif v == 2:    # 'ri-bbit': two short trilled chirps
        a, b = eep(1300, 1700, 0.05, 70), eep(1500, 2000, 0.07, 70)
        out = np.concatenate([a, np.zeros(secs(0.03)), b])
    else:           # startled squeak, falling
        out = eep(2700, 1500, 0.11, 0, 0.05)
    out = np.concatenate([out, np.zeros(secs(0.12))])
    return stereo(out * 0.6)


def flush(v):
    rate, dur, tau = {1: (22, 0.7, 0.3), 2: (28, 1.0, 0.45), 3: (20, 0.7, 0.3)}[v]
    n = secs(dur)
    t = tax(n)
    beats = (0.5 + 0.5 * np.sin(2 * np.pi * rate * t)) ** 3
    x = bandpass(noise(n, 70 + v), 300, 3500) * beats * np.clip(t / 0.02, 0, 1) * np.exp(-t / tau)
    if v == 3:      # plus the covey's alarm "toi-ick" chirps
        for at in (0.15, 0.4):
            i = secs(at)
            m = secs(0.12)
            tt = tax(m)
            ch = np.sin(2 * np.pi * np.cumsum(1800 + 1500 * tt / 0.12) / SR) * np.hanning(m) * 0.35
            x[i:i + m] += ch
    return stereo(x)


def call(v):
    """Bobwhite "bob-WHITE!" from forest.py, the one in the menu music."""
    b = forest.bobwhite()
    if v == 1:
        x = b
    elif v == 2:    # twice, the second a little softer
        x = np.concatenate([b, np.zeros(secs(0.35)), b * 0.7])
    else:           # far off, in the woods
        x = room(lowpass(b, 3000) * 0.6, 0.6, 1.2)
    return stereo(x)


def pop(v):
    if v == 1:      # soft "puff" of sand with a tiny low blip
        n = secs(0.18)
        t = tax(n)
        x = bandpass(noise(n, 110), 300, 2500) * np.clip(t / 0.004, 0, 1) * decay(n, 0.035) * 0.8
        x += np.sin(2 * np.pi * np.cumsum(260 + 300 * np.exp(-t / 0.02)) / SR) * decay(n, 0.04) * 0.5
        return stereo(x)
    if v == 2:      # retro "bwip" up
        n = secs(0.12)
        t = tax(n)
        return stereo(lowpass(chip(400 + 1200 * t / 0.12, n, 0.15) * decay(n, 0.05), 5000) * 0.7)
    n = secs(0.25)  # v3: little hop: two soft taps
    x = np.zeros(n)
    for at, f in ((0.0, 500), (0.09, 380)):
        i = secs(at)
        m = n - i
        tt = tax(m)
        x[i:] += np.sin(2 * np.pi * f * tt) * decay(m, 0.025) * 0.6 + bandpass(noise(m, 111), 800, 3000) * decay(m, 0.01) * 0.3
    return stereo(x)


def chuk(f, dur, seed):
    """One squirrel 'chuk': a short, nasal, falling chirp."""
    n = secs(dur)
    t = tax(n)
    ff = f * (1 - 0.35 * t / dur)
    x = tone(ff, n, 5) + bandpass(noise(n, seed), 1500, 5000) * 0.25
    return bandpass(x, 700, 6000) * np.sin(np.pi * t / dur) ** 0.6


def squirrel(v):
    if v == 1:      # "chuk-chuk-chuk": quick little chatter
        parts, gap, f = 4, 0.075, 1300
    elif v == 2:    # two softer, lower "chuks"
        parts, gap, f = 2, 0.11, 1000
    else:           # fast, high squeaky chatter
        parts, gap, f = 6, 0.05, 1700
    n = secs(parts * gap + 0.1)
    x = np.zeros(n)
    for k in range(parts):
        c = chuk(f * (1 - 0.04 * k), 0.035 if v != 2 else 0.05, 120 + k) * (1 - 0.1 * k)
        i = secs(k * gap)
        x[i:i + len(c)] += c
    return stereo(x)


def scamper(v):
    rng = np.random.default_rng(80 + v)
    n = secs(0.7)
    x = np.zeros(n)
    tm, (lo_gap, hi_gap, lo, hi) = 0.0, {1: (0.045, 0.07, 2000, 8000), 2: (0.025, 0.04, 3000, 9000),
                                       3: (0.045, 0.07, 2000, 8000)}[v]
    while tm < 0.5:
        i = secs(tm)
        g = secs(0.02)
        x[i:i + g] += bandpass(rng.normal(0, 1, g), lo, hi) * np.hanning(g) * rng.uniform(0.5, 1.0)
        tm += rng.uniform(lo_gap, hi_gap)
    x *= np.linspace(1, 0.4, n)
    if v == 3:      # with a squirrel's scolding "kuk-kuk"
        for at in (0.05, 0.2):
            i = secs(at)
            m = secs(0.05)
            x[i:i + m] += tone(900, m, 4) * np.hanning(m) * 0.5
    return stereo(x)


def burrow(v):
    if v == 3:      # retro "bloop" going down
        n = secs(0.3)
        t = tax(n)
        return stereo(lowpass(chip(700 * 2 ** (-t / 0.12), n, 0.2) * decay(n, 0.12), 5000))
    n = secs(0.5)
    t = tax(n)
    nz = noise(n, 90 + v)
    k = t / 0.5
    if v == 1:      # sand hiss that dulls as it goes in
        x = bandpass(nz, 1500, 6000) * (1 - k) + lowpass(nz, 900) * k
    else:           # lower, scratchier scrape
        x = bandpass(nz, 400, 2500) * (0.6 + 0.4 * np.sin(2 * np.pi * 30 * t))
    return stereo(x * np.sin(np.pi * k) ** 0.8 * 0.7)


def gameover(v):
    n = secs(1.4)
    t = tax(n)
    thud = lowpass(noise(n, 99), 200) * decay(n, 0.05) * 1.4
    if v == 1:      # thud + falling tone, then the rattle buzzing out
        n = secs(2.6)
        t = tax(n)
        thud = lowpass(noise(n, 99), 200) * decay(n, 0.05) * 1.4
        f = 440 * 2 ** (-t / 0.45)
        tn = chip(f, n) * np.clip(t / 0.01, 0, 1) * np.clip((1.1 - t) / 0.4, 0, 1)
        r = np.tile(rattle(1)[:, 0], 3)[:n]
        rt = np.clip(t - 0.9, 0, None)                      # starts as the tone fades
        r *= np.clip((t - 0.9) / 0.05, 0, 1) * np.exp(-rt / 0.45) * 0.6
        return stereo(thud + lowpass(tn, 5000) * 0.6 + r)
    if v == 2:      # three sad falling notes
        out = thud.copy()
        for k, f in enumerate((392.0, 349.2, 293.7)):
            i = secs(0.1 + k * 0.3)
            m = n - i
            out[i:] += lowpass(chip(f, m, 0.2), 4000) * decay(m, 0.25 if k < 2 else 0.5) * 0.5
        return stereo(out)
    # v3: thud and the rattle buzz dying away
    r = rattle(1)[:, 0]
    r = np.concatenate([r, r])[:n] * np.exp(-t / 0.35) * 0.7
    return stereo(thud + r)


def caught(v):
    """The hawk got you: harsh and a bit scary, clearly bad news."""
    if v == 1:      # dissonant low stab (a tritone) that sags in pitch, with a gritty noise hit
        n = secs(0.9)
        t = tax(n)
        sag = 2 ** (-t / 1.2)
        stab = chip(82.4 * sag, n, 0.35) + chip(116.5 * sag, n, 0.35) + chip(164.8 * 1.03 * sag, n, 0.25)
        stab = lowpass(stab, 2500) * np.clip(t / 0.005, 0, 1) * decay(n, 0.3) * 0.5
        grit = bandpass(noise(n, 71), 300, 3000) * decay(n, 0.06) * 0.8
        return stereo(room(stab + grit, 0.25, 0.6))
    if v == 2:      # retro "wrong!" buzzer: two falling square-ish blats
        n = secs(0.8)
        t = tax(n)
        out = np.zeros(n)
        for at, f0 in ((0.0, 220), (0.28, 165)):
            i, m = secs(at), secs(0.45)
            tt = tax(m)
            f = f0 * 2 ** (-tt / 0.6)
            blat = np.sign(np.sin(2 * np.pi * np.cumsum(f) / SR)) * np.clip(tt / 0.005, 0, 1) * np.clip((0.4 - tt) / 0.05, 0, 1)
            out[i:i + m] += lowpass(blat, 1800)[: n - i] * 0.45
        return stereo(out)
    # v3: a tearing screech (noise sweeping down) over a heavy low boom
    n = secs(1.0)
    t = tax(n)
    boom = np.sin(2 * np.pi * np.cumsum(70 * 2 ** (-t / 0.4)) / SR) * decay(n, 0.25) * 0.8
    tear = bandpass(noise(n, 72), 1200, 5000) * np.exp(-((t - 0.1) / 0.12) ** 2) * 0.6
    tear *= 1 + 0.6 * np.sin(2 * np.pi * 38 * t)            # rough, flapping texture
    return stereo(room(boom + tear, 0.3, 0.7))


def lifelost(v):
    """A little falling phrase on the music's instruments: you lost a rattle segment."""
    notes = {1: [("whistle", "B4", 0.0, 0.22), ("whistle", "G4", 0.24, 0.22), ("whistle", "E4", 0.48, 0.7)],
             2: [("banjo", "B4", 0.0, 0.2), ("banjo", "A4", 0.16, 0.2), ("banjo", "G4", 0.32, 0.2),
                 ("banjo", "E4", 0.48, 0.6), ("bass", "E2", 0.48, 0.7)],
             3: [("bell", "E5", 0.0, 0.5), ("bell", "B4", 0.3, 0.5), ("bell", "G4", 0.6, 1.0)]}[v]
    n = secs(1.6)
    out = np.zeros(n)
    for inst, name, at, dur in notes:
        m = getattr(synth, inst)(synth.freq(name), dur, 0.8)
        i = secs(at)
        m = m[:n - i]
        out[i:i + len(m)] += m
    return stereo(room(out, 0.3))


SOUNDS = {
    "rattle": (rattle, ["real: the loud, intense part (1 s loop)", "real: steady, quieter buzz (2 s loop)", "real: uneven, more alive (2.5 s loop)"]),
    "hawk": (hawk, ["classic falling 'kee-eeeer'", "longer, lower, hoarser", "short and high with more echo"]),
    "dive": (dive, ["whoosh rising in steps", "long smooth rush of air", "falling whistle"]),
    "strike": (strike, ["thump + feathers", "sharper slap", "heavier, deeper thump"]),
    "wings": (wings, ["5 wingbeats", "3 big slow wingbeats", "7 quick lighter wingbeats"]),
    "gulp": (gulp, ["soft low bup", "tiny 2-note retro blip", "soft tk tick"]),
    "blip": (blip, ["muted 2-note coin", "muted single bink", "soft low 2-note (sine)", "brighter tiny coin"]),
    "frog": (frog, ["squeaky rising 'eep!'", "'ri-bbit' two trilled chirps", "startled squeak, falling"]),
    "bonus": (bonus, ["3-note chime up", "2-note coin", "5-note sparkle"]),
    "flush": (flush, ["whir of wings", "bigger, longer covey rise", "whir + alarm chirps"]),
    "call": (call, ["one 'bob-WHITE!'", "two calls", "far off with echo"]),
    "pop": (pop, ["soft sand puff", "retro 'bwip' up", "two soft hop taps"]),
    "squirrel": (squirrel, ["chuk-chuk-chuk chatter", "two soft low chuks", "fast squeaky chatter"]),
    "scamper": (scamper, ["scratchy footfalls in leaves", "quicker, lighter", "footfalls + 'kuk-kuk' scold"]),
    "burrow": (burrow, ["sand hiss that dulls", "low scratchy scrape", "retro 'bloop' going down"]),
    "caught": (caught, ["dissonant low stab + grit", "retro 'wrong!' buzzer", "tearing screech + low boom"]),
    "lifelost": (lifelost, ["whistle: 3 falling notes", "banjo: 4 quick notes down + bass", "bells: 3 slow notes down"]),
    "gameover": (gameover, ["thud + falling tone + rattle dying away", "thud + 3 sad notes", "thud + rattle dying away"]),
}


# Real red-tailed hawk cries (both CC0). The game plays a random one from HAWK_PICKS.
HAWK_CUTS = [   # (file, start s, end s, label)
    ("479610__craigsmith__r30-34-red-tailed-hawk.wav", 0.20, 1.40, "Hollywood library: long scream 1"),
    ("479610__craigsmith__r30-34-red-tailed-hawk.wav", 2.68, 4.30, "Hollywood library: long scream 2"),
    ("479610__craigsmith__r30-34-red-tailed-hawk.wav", 7.54, 9.10, "Hollywood library: long scream 3"),
    ("479610__craigsmith__r30-34-red-tailed-hawk.wav", 11.88, 13.62, "Hollywood library: long scream 4"),
    ("875513__loganzsound__red-tailed-hawk-cries.wav", 0.00, 0.72, "Virginia field: short cry 1"),
    ("875513__loganzsound__red-tailed-hawk-cries.wav", 4.74, 5.46, "Virginia field: short cry 2"),
    ("875513__loganzsound__red-tailed-hawk-cries.wav", 6.14, 6.92, "Virginia field: short cry 3"),
    ("875513__loganzsound__red-tailed-hawk-cries.wav", 8.78, 9.54, "Virginia field: short cry 4"),
    ("875513__loganzsound__red-tailed-hawk-cries.wav", 10.20, 10.94, "Virginia field: short cry 5"),
    ("875513__loganzsound__red-tailed-hawk-cries.wav", 11.62, 12.40, "Virginia field: short cry 6"),
]
HAWK_PICKS = [2, 3, 4, 5, 6, 7, 8, 9, 10]   # which cuts go in the game (1-based), saved as db_hawk_1.wav, db_hawk_2.wav ...


# Real fox squirrel (CC0, freesound.org/s/494745 by mzimny). The game plays a random one from SQUIRREL_PICKS.
SQ_FILE = "494745__mzimny__squirrel-chirping.wav"
SQUIRREL_CUTS = [   # (file, start s, end s, label)
    (SQ_FILE, 1.25, 1.65, "single kuk"),
    (SQ_FILE, 19.09, 19.49, "single kuk, louder"),
    (SQ_FILE, 32.0, 32.4, "single kuk"),
    (SQ_FILE, 22.45, 23.4, "kuk ... kuk"),
    (SQ_FILE, 23.13, 23.85, "kuk-kuk"),
    (SQ_FILE, 6.92, 7.7, "short chatter"),
    (SQ_FILE, 7.7, 8.5, "chatter, loud"),
    (SQ_FILE, 8.9, 9.8, "chatter, trailing off"),
    (SQ_FILE, 10.52, 11.4, "chatter"),
]
SQUIRREL_PICKS = [2, 3, 5]


def cut(f, a, b, lo=600, hi=12000, verb=0.2):
    """A piece of a real recording: cleaned up, faded in and out, a touch of echo, game sample rate."""
    from scipy.io import wavfile
    from scipy.signal import resample_poly
    sr, d = wavfile.read(HERE / "incoming" / f)
    x = d.astype(float)
    x = x.mean(1) if x.ndim > 1 else x
    x = x[int(a * sr):int(b * sr)]
    x = resample_poly(x, SR, sr) if sr != SR else x
    x = bandpass(x / np.abs(x).max(), lo, hi)
    f_in, f_out = secs(0.01), min(secs(0.12), len(x) // 3)
    x[:f_in] *= np.linspace(0, 1, f_in)
    x[-f_out:] *= np.linspace(1, 0, f_out)
    return stereo(room(x, verb, 1.0))


def hawk_cut(i):
    from scipy.io import wavfile
    from scipy.signal import resample_poly
    f, a, b, _ = HAWK_CUTS[i]
    sr, d = wavfile.read(HERE / "incoming" / f)
    x = d.astype(float)
    x = x.mean(1) if x.ndim > 1 else x
    x = x[int(a * sr):int(b * sr)]
    x = resample_poly(x, SR, sr)
    x = bandpass(x / np.abs(x).max(), 600, 12000)
    f_in, f_out = secs(0.02), secs(0.12)
    x[:f_in] *= np.linspace(0, 1, f_in)
    x[-f_out:] *= np.linspace(1, 0, f_out)
    return stereo(room(x, 0.2, 1.0))     # a little open-sky echo


def page():
    rows = []
    for name, (_, labels) in SOUNDS.items():
        cells = []
        for v, label in enumerate(labels, 1):
            mark = " (in game)" if CHOSEN[name] == v else ""
            loop = " loop" if name == "rattle" else ""
            cells.append(f'<td><b>v{v}</b>{mark}<br><small>{label}</small><br>'
                         f'<audio controls{loop} preload="none" src="../out/db_{name}_v{v}.wav"></audio></td>')
        rows.append(f"<tr><th>{name}</th>{''.join(cells)}</tr>")
    def cut_cells(cuts, picks, prefix):
        return "".join(
            f'<td><b>{prefix} {i + 1}</b>{" (in game)" if i + 1 in picks else ""}<br><small>{c[3]}</small><br>'
            f'<audio controls preload="none" src="../out/db_{prefix}_{i + 1}.wav"></audio></td>'
            + ("</tr><tr>" if i % 4 == 3 else "") for i, c in enumerate(cuts))
    hawk_cells = cut_cells(HAWK_CUTS, HAWK_PICKS, "hawkcry")
    sq_cells = cut_cells(SQUIRREL_CUTS, SQUIRREL_PICKS, "sqcall")
    html = f"""<!DOCTYPE html><html><head><meta charset="utf-8"><title>Diamondback sounds</title>
<style>body{{font-family:sans-serif;background:#1e120c;color:#f3d47a;padding:16px}}
table{{border-collapse:collapse}}td,th{{border:1px solid #5c3522;padding:8px;vertical-align:top}}
th{{text-align:left;text-transform:uppercase}}small{{color:#c99a6e}}audio{{width:230px;margin-top:4px}}</style></head>
<body><h2>Diamondback sounds</h2><p>Tell Claude which version you like for each (e.g. "hawk v2"), or what to change.</p>
<table>{''.join(rows)}</table>
<h3>Real hawk cries (the game picks one at random)</h3><table><tr>{hawk_cells}</tr></table>
<h3>Real fox squirrel (the game picks one at random when a squirrel arrives)</h3><table><tr>{sq_cells}</tr></table></body></html>"""
    PAGE.write_text(html, encoding="utf-8")


if __name__ == "__main__":
    for name, (fn, labels) in SOUNDS.items():
        for v in range(1, len(labels) + 1):
            clip = fn(v)
            save(OUT / f"db_{name}_v{v}.wav", clip, 0.5 if name == "rattle" else 0.85)
            if CHOSEN[name] == v:
                save(OUT / f"db_{name}.wav", clip, 0.5 if name == "rattle" else 0.85)
    for i in range(len(HAWK_CUTS)):
        clip = hawk_cut(i)
        save(OUT / f"db_hawkcry_{i + 1}.wav", clip, 0.85)
    for k, i in enumerate(HAWK_PICKS, 1):
        save(OUT / f"db_hawk_{k}.wav", hawk_cut(i - 1), 0.85)
    for i, (f, a, b, _) in enumerate(SQUIRREL_CUTS):
        save(OUT / f"db_sqcall_{i + 1}.wav", cut(f, a, b), 0.85)
    for k, i in enumerate(SQUIRREL_PICKS, 1):
        f, a, b, _ = SQUIRREL_CUTS[i - 1]
        save(OUT / f"db_squirrel_{k}.wav", cut(f, a, b), 0.85)
    page()
    print("Saved Diamondback sounds to", OUT, "and the listening page", PAGE)
