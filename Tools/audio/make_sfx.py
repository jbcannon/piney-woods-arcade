"""
Turtle Drift sound effects. Output: Tools/audio/out/*.wav
  td_bubble_1..3   little "bloop" when the turtle puffs bubbles
  td_swish         soft water swish of the flippers (original, not liked)
  td_swish_a_whoomp   low muffled water push
  td_swish_b_bubbly   quick cluster of tiny low bubbles
  td_swish_c_plip     soft pitched watery blip that bends down
  td_fart          a quick little "pft" (double tap)
  td_bonk          soft rubbery bonk when hitting kelp
  td_death         short "aww" jingle on game over
Run:  python Tools/audio/make_sfx.py
"""
from pathlib import Path

import numpy as np

from synth import SR, RNG, bell, flute, freq, lowpass, bandpass, render_sfx, save

OUT = Path(__file__).parent / "out"
OUT.mkdir(exist_ok=True)


def bloop(f0, length=0.09, rise=2.2):
    """Bubble: a sine whose pitch sweeps up quickly while it fades."""
    n = int(length * SR)
    t = np.arange(n) / SR
    f = f0 * rise ** (t / length)
    y = np.sin(2 * np.pi * np.cumsum(f) / SR)
    return y * np.clip(t / 0.004, 0, 1) * np.exp(-t / (length * 0.45))


def bubbles(seed):
    rng = np.random.default_rng(seed)
    out = np.zeros(int(0.35 * SR))
    for i in range(rng.integers(2, 4)):
        b = bloop(rng.uniform(350, 650), rng.uniform(0.06, 0.1)) * rng.uniform(0.5, 1)
        s = int(rng.uniform(0, 0.18) * SR)
        out[s:s + len(b)] += b
    return lowpass(out, 3500)


def swish():
    n = int(0.25 * SR)
    t = np.arange(n) / SR
    noise = RNG.normal(0, 1, n)
    # sweep a band of noise upward, like water pushed by a flipper
    y = np.zeros(n)
    for k in range(5):
        seg = slice(k * n // 5, (k + 1) * n // 5)
        lo = 300 + 250 * k
        y[seg] = bandpass(noise, lo, lo * 2.2)[seg]
    env = np.sin(np.pi * np.clip(t / 0.25, 0, 1)) ** 2
    return lowpass(y * env, 2500)


def swish_whoomp():
    """Low, muffled push of water: felt more than heard."""
    n = int(0.35 * SR)
    t = np.arange(n) / SR
    env = np.clip(t / 0.06, 0, 1) * np.exp(-np.clip(t - 0.06, 0, None) / 0.09)
    noise = lowpass(RNG.normal(0, 1, n), 380, order=4)
    f = 110 * np.exp(-t * 6) + 55
    thump = np.sin(2 * np.pi * np.cumsum(f) / SR) * 0.6
    return (noise * 1.2 + thump) * env


def swish_bubbly():
    """A quick spray of tiny, low bubbles off the flipper."""
    rng = np.random.default_rng(3)
    out = np.zeros(int(0.3 * SR))
    for _ in range(7):
        b = bloop(rng.uniform(180, 380), rng.uniform(0.03, 0.05), rise=1.8) * rng.uniform(0.4, 1)
        s = int(rng.uniform(0, 0.15) * SR)
        out[s:s + len(b)] += b
    return lowpass(out, 1800)


def swish_plip():
    """Soft watery blip that bends downward."""
    n = int(0.18 * SR)
    t = np.arange(n) / SR
    f = 380 + 420 * np.exp(-t * 28)
    f *= 1 + 0.03 * np.sin(2 * np.pi * 35 * t)       # tiny watery ripple
    y = np.sin(2 * np.pi * np.cumsum(f) / SR)
    return lowpass(y * np.clip(t / 0.004, 0, 1) * np.exp(-t / 0.05), 2500)


def fart():
    """Quick little 'pft'."""
    dur = 0.22
    n = int(dur * SR)
    t = np.arange(n) / SR
    f = 110 + 50 * np.sin(2 * np.pi * 9 * t) - 30 * t / dur      # quick wobble, sags a bit
    ph = np.cumsum(f) / SR
    pulse = np.where((ph % 1.0) < 0.2, 1.0, -0.25)                # buzzy pulse
    y = lowpass(pulse, 650) + lowpass(RNG.normal(0, 1, n), 900) * 0.25   # plus a little air
    env = np.clip(t / 0.01, 0, 1) * np.exp(-t / 0.09)
    return y * env


def bonk():
    n = int(0.25 * SR)
    t = np.arange(n) / SR
    f = 320 * np.exp(-t * 9) + 130                           # pitch drops fast: "bonk"
    y = np.sin(2 * np.pi * np.cumsum(f) / SR) + 0.3 * np.sin(4 * np.pi * np.cumsum(f) / SR)
    click = lowpass(RNG.normal(0, 1, n), 1500) * np.exp(-t * 120) * 0.6
    return (y * np.exp(-t * 14) + click) * np.clip(t / 0.002, 0, 1)


def death():
    """Gentle 'wah wah wah wahhh' going down, on the soft flute with a bell under it."""
    notes = [("A4", 0.0, 0.28), ("G#4", 0.32, 0.28), ("G4", 0.64, 0.28), ("F#4", 0.96, 1.1)]
    out = np.zeros(int(2.6 * SR))
    for name, start, length in notes:
        s = int(start * SR)
        f = flute(freq(name), length, 1.0)
        if name == "F#4":   # last note wobbles sadly
            tt = np.arange(len(f)) / SR
            f *= 1 + 0.25 * np.sin(2 * np.pi * 6 * tt) * np.clip((tt - 0.2) / 0.3, 0, 1)
        out[s:s + len(f)] += f
        b = bell(freq(name) / 2, length, 0.5)
        out[s:s + len(b)] += b[: len(out) - s]
    return out


if __name__ == "__main__":
    for i in range(3):
        save(OUT / f"td_bubble_{i + 1}.wav", render_sfx(bubbles(10 + i), 0.15), 0.6)
    save(OUT / "td_swish.wav", render_sfx(swish(), 0.2), 0.5)
    save(OUT / "td_swish_a_whoomp.wav", render_sfx(swish_whoomp(), 0.15), 0.6)
    save(OUT / "td_swish_b_bubbly.wav", render_sfx(swish_bubbly(), 0.15), 0.5)
    save(OUT / "td_swish_c_plip.wav", render_sfx(swish_plip(), 0.2), 0.5)
    save(OUT / "td_fart.wav", render_sfx(fart(), 0.15), 0.8)
    save(OUT / "td_bonk.wav", render_sfx(bonk(), 0.1), 0.8)
    save(OUT / "td_death.wav", render_sfx(death(), 0.35), 0.8)
    print("Saved sfx to", OUT)
