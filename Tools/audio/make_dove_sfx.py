"""
Dove Hunt sounds: sound effects + morning field ambience.

  dh_blast.wav        shotgun shot: crack, boom, echo off the tree line
  dh_pump.wav         pump between shots: "chk-chk" (slide back, slide forward)
  dh_shell_in.wav     one shell pushed into the magazine (played once per shell on reload)
  dh_empty.wav        dry click when out of shells
  dh_thud.wav         dove hitting the ground: soft thump + feather rustle
  dh_pickup.wav       picking up an empty shell: plastic tick + a small bright chime (+25)
  dh_powerup.wav      20 gauge score bonus: rising retro arpeggio
  dh_step_1..3.wav    footsteps on dry plowed dirt (3 variants, played as each foot lands)
  dh_ambience.wav     3 min seamless loop: bobwhite covey calls and "bob-WHITE", random
                      field crickets, a light breeze
                      and real mourning doves (CC0 recordings in source/, see LICENSES.md)

Run:  python Tools/audio/make_dove_sfx.py      (writes Tools/audio/out/dh_*.wav)
"""
from pathlib import Path

import numpy as np
from scipy.signal import fftconvolve

from scipy.signal import resample_poly
import soundfile as sf

from synth import SR, bandpass, lowpass, reverb_ir, save
import forest

OUT = Path(__file__).parent / "out"
SRC = Path(__file__).parent / "source"
OUT.mkdir(exist_ok=True)
rng = np.random.default_rng(11)


def secs(s):
    return int(s * SR)


def decay(n, tau):
    return np.exp(-np.arange(n) / SR / tau)


def stereo(mono, width=0.0):
    return np.stack([mono, np.roll(mono, secs(width))], 1) if width else np.stack([mono, mono], 1)


# ---------------------------------------------------------------- effects

def blast():
    n = secs(1.6)
    t = np.arange(n) / SR
    noise = rng.normal(0, 1, n)
    crack = bandpass(noise, 2000, 9000) * decay(n, 0.006) * 1.2           # sharp front edge
    body = lowpass(noise, 1800) * decay(n, 0.05) * 1.4                     # the blast itself
    f = 55 + 70 * np.exp(-t / 0.04)                                         # boom that drops in pitch
    boom = np.sin(2 * np.pi * np.cumsum(f) / SR) * decay(n, 0.12) * 0.9
    dry = crack + body + boom
    # outdoors: a soft slap off the far tree line, then a long low rumble
    echo = np.zeros(n)
    d = secs(0.28)
    echo[d:] += lowpass(dry, 900)[: n - d] * 0.28
    rumble = lowpass(rng.normal(0, 1, n), 250) * (1 - np.exp(-t / 0.02)) * decay(n, 0.45) * 0.5
    x = dry + echo + rumble
    return stereo(np.tanh(x * 1.3), 0.004)


def metal_click(dur=0.035, lo=1500, hi=6000, ring=(2300, 3500), gain=1.0):
    n = secs(dur + 0.08)
    t = np.arange(n) / SR
    click = bandpass(rng.normal(0, 1, n), lo, hi) * decay(n, dur / 3)
    tone = sum(np.sin(2 * np.pi * f * t) for f in ring) * decay(n, 0.02) * 0.25
    return (click + tone) * gain


def slide(dur=0.07, lo=600, hi=3000):
    n = secs(dur)
    env = np.sin(np.linspace(0, np.pi, n)) ** 0.5
    return bandpass(rng.normal(0, 1, n), lo, hi) * env * 0.35


def pump():
    n = secs(0.45)
    x = np.zeros(n)

    def put(at, s):
        i = secs(at)
        x[i:i + len(s)] += s[: n - i]

    put(0.00, slide(0.06))
    put(0.05, metal_click(gain=1.0))                        # "chk" back (empty hull kicks out)
    put(0.16, slide(0.05, 800, 3500))
    put(0.20, metal_click(ring=(2600, 3900), gain=1.15))   # "chk" forward, a bit brighter
    wet = fftconvolve(x, reverb_ir(0.4, 6)[:, 0])[:n] * 0.15
    return stereo(x + wet)


def shell_in():
    n = secs(0.22)
    x = np.zeros(n)
    s = slide(0.08, 500, 2500) * 0.8                      # plastic hull sliding in
    x[: len(s)] += s
    c = metal_click(0.02, 1200, 5000, ring=(1900, 2800), gain=0.7)
    i = secs(0.08)
    x[i:i + len(c)] += c[: n - i]
    return stereo(x)


def empty():
    return stereo(metal_click(0.02, 2000, 7000, ring=(3100, 4700), gain=0.8))


def thud():
    n = secs(0.4)
    t = np.arange(n) / SR
    thump = lowpass(rng.normal(0, 1, n), 300) * decay(n, 0.03) * 1.6
    f = 90 + 40 * np.exp(-t / 0.02)
    body = np.sin(2 * np.pi * np.cumsum(f) / SR) * decay(n, 0.05) * 0.5
    rustle = bandpass(rng.normal(0, 1, n), 2500, 7000) * np.exp(-((t - 0.06) / 0.05) ** 2) * 0.18
    return stereo(thump + body + rustle)


def pickup():
    n = secs(0.35)
    t = np.arange(n) / SR
    tick = bandpass(rng.normal(0, 1, n), 1500, 6000) * decay(n, 0.006) * 0.6
    chime = np.zeros(n)
    for at, f in ((0.03, 1568.0), (0.09, 2093.0)):           # G6 then C7: a little "ding-ding"
        i = secs(at)
        tt = t[: n - i]
        chime[i:] += (np.sin(2 * np.pi * f * tt) + 0.3 * np.sin(4 * np.pi * f * tt)) * np.exp(-tt / 0.08) * 0.35
    return stereo(tick + chime)


def powerup():
    """20 gauge bonus: quick rising retro arpeggio (C-E-G-C-E) with a bright shimmer tail."""
    notes = [523.25, 659.25, 783.99, 1046.5, 1318.5]
    step = 0.065
    n = secs(step * len(notes) + 0.5)
    t = np.arange(n) / SR
    out = np.zeros(n)
    for k, f in enumerate(notes):
        i = secs(k * step)
        tt = t[: n - i]
        last = k == len(notes) - 1
        tau = 0.35 if last else 0.09
        sq = np.sign(np.sin(2 * np.pi * f * tt)) * 0.25 + np.sin(2 * np.pi * f * tt) * 0.6   # soft square, chip-tune feel
        vib = 1 + (0.004 * np.sin(2 * np.pi * 6 * tt) if last else 0)
        sh = np.sin(2 * np.pi * 2 * f * vib * tt) * 0.25                                   # octave shimmer
        out[i:] += lowpass(sq + sh, 7000) * np.exp(-tt / tau) * (1.0 if last else 0.8)
    return stereo(out, 0.2)


def step(seed):
    """Boot on dry plowed dirt: a quick swarm of tiny grains (soil crumbling, little clods
    cracking), no hollow thump. Each grain is a 1-3 ms click at a random brightness."""
    r = np.random.default_rng(seed)
    n = secs(0.2)
    x = np.zeros(n)
    count = r.integers(70, 110)
    times = np.sort(r.gamma(2.0, 0.018, count))                  # dense at the heel strike, thinning out
    for tm in times:
        i = secs(tm)
        g = secs(r.uniform(0.001, 0.003))
        if i + g >= n:
            continue
        grain = r.normal(0, 1, g) * np.hanning(g) * r.uniform(0.2, 1.0)
        x[i:i + g] += grain
    x = bandpass(x, 700, 7000) + 0.25 * bandpass(x, 250, 700)     # crunchy, a little body, no boom
    x *= np.clip(np.arange(n) / secs(0.004), 0, 1)
    return stereo(x) * 0.6


# ---------------------------------------------------------------- ambience calls

def covey_call():
    """Bobwhite fall covey call at dawn: "koi-LEE"."""
    f, t = forest.sweep(1150, 1750, 0.13, power=0.7)
    koi = forest.tone(f, np.sin(np.pi * t) ** 0.6 * 0.7)
    f, t = forest.sweep(2700, 2350, 0.2)
    lee = forest.tone(f, np.clip(t / 0.05, 0, 1) * np.clip((1 - t) / 0.15, 0, 1))
    return np.concatenate([koi, np.zeros(secs(0.03)), lee])


def dove_coo():
    """Mourning dove: "hoo-OOO ... hoo, hoo, hoo" - low, soft, breathy."""
    def hoo(f0, f1, dur, amp):
        f, t = forest.sweep(f0, f1, dur, power=0.8)
        ph = 2 * np.pi * np.cumsum(f) / SR
        env = np.clip(t / 0.12, 0, 1) * np.clip((1 - t) / 0.3, 0, 1) * amp
        voice = np.sin(ph) + 0.25 * np.sin(2 * ph)
        breath = lowpass(rng.normal(0, 1, len(t)), 1200) * 0.15
        return lowpass(voice + breath, 1500) * env

    parts = [hoo(470, 520, 0.28, 0.6), hoo(560, 450, 0.55, 1.0), np.zeros(secs(0.35))]
    for _ in range(3):
        parts += [hoo(455, 430, 0.42, 0.8), np.zeros(secs(0.18))]
    return np.concatenate(parts) * 0.9


def treefrog():
    """Green treefrog: a short bout of nasal "quonk" calls."""
    out = []
    for i in range(rng.integers(4, 8)):
        n = secs(0.11)
        t = np.linspace(0, 1, n)
        ph = 2 * np.pi * np.cumsum(np.full(n, 620.0)) / SR
        buzz = sum(np.sin(k * ph) / k for k in range(1, 9))
        am = 0.5 + 0.5 * np.sin(2 * np.pi * 70 * np.arange(n) / SR)     # raspy pulsing
        q = bandpass(buzz * am, 500, 3500) * np.sin(np.pi * t) ** 0.7
        out += [q, np.zeros(secs(rng.uniform(0.45, 0.8)))]
    return np.concatenate(out) * 0.6


def field_cricket(r):
    """One field cricket, a bit random: its own pitch, uneven pulses and gaps, a short bout."""
    f0 = r.uniform(3900, 5200)
    out = []
    for _ in range(r.integers(2, 12)):
        amp = r.uniform(0.5, 1.0)
        for _ in range(r.integers(2, 6)):
            n = secs(r.uniform(0.012, 0.022))
            t = np.arange(n) / SR
            f = f0 * (1 + 0.01 * np.sin(2 * np.pi * 30 * t))           # tiny warble
            pulse = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.sin(np.pi * np.arange(n) / n) ** 2
            out += [pulse * amp * r.uniform(0.7, 1.0), np.zeros(secs(r.uniform(0.010, 0.02)))]
        out.append(np.zeros(secs(r.uniform(0.2, 0.9))))
    return np.concatenate(out)


def cricket_bed(n, seed=3):
    """Distant ground crickets: a faint, steady high trill (loop-safe: whole number of pulses)."""
    t = np.arange(n) / SR
    rate = round(38 * n / SR) / (n / SR)                       # pulses per second, fits the loop exactly
    bed = np.zeros(n)
    for f, pan_rate, ph in ((6900, 0.031, 0.0), (7350, 0.023, 1.7)):
        gate = np.clip(np.sin(2 * np.pi * rate * t + ph), 0, 1) ** 3
        swell = 0.6 + 0.4 * np.sin(2 * np.pi * round(pan_rate * n / SR) / (n / SR) * t + ph)
        bed += np.sin(2 * np.pi * f * t) * gate * swell
    return bed


# Real mourning dove recordings (CC0, see source/LICENSES.md): (file, [(start s, end s), ...])
DOVE_CUTS = [
    ("dove_456930_nathankwright_cc0.wav", [(3.6, 7.9), (16.6, 20.9), (28.1, 32.4), (38.9, 43.2), (54.6, 58.9)]),
    ("dove_852084_thekingofgeeks360_cc0.wav", [(0.9, 4.4)]),
]


def dove_phrases():
    """Cut each coo phrase out, filter to the dove's range (drops hiss and rumble),
    fade the ends, and level them all the same."""
    out = []
    for name, cuts in DOVE_CUTS:
        x, sr = sf.read(SRC / name)
        x = x.mean(1) if x.ndim > 1 else x
        if sr != SR:
            x = resample_poly(x, SR, sr)
        for a, b in cuts:
            seg = bandpass(x[secs(a):secs(b)], 280, 2400)
            fade = np.ones(len(seg))
            f = secs(0.15)
            fade[:f] = np.linspace(0, 1, f)
            fade[-f:] = np.linspace(1, 0, f)
            seg = seg * fade
            out.append(seg / (np.sqrt((seg ** 2).mean()) * 8 + 1e-9))   # same loudness for each
    return out


def make_ambience(seconds=180):
    """Long, sparse loop: lots of quiet in between, nothing on a regular beat."""
    r = np.random.default_rng(5)
    calls = []
    t = 2.0
    while t < seconds:                                   # quail across the field, both kinds of call
        calls.append((t, covey_call if r.random() < 0.6 else forest.bobwhite, r.uniform(-0.8, 0.8)))
        if r.random() < 0.35:                            # sometimes a second bird answers
            calls.append((t + r.uniform(1.5, 3.5), covey_call, r.uniform(-0.8, 0.8)))
        t += r.uniform(12, 32)
    t = 0.5
    while t < seconds:                                   # crickets: random bouts, sometimes overlapping, sometimes none
        calls.append((t, lambda rr=np.random.default_rng(int(t * 1000)): field_cricket(rr) * 0.18,
                      r.uniform(-0.9, 0.9)))
        t += r.exponential(7)
    phrases = dove_phrases()
    t, k = 8.0, 0
    while t < seconds:                                   # mourning doves cooing from the tree line
        seg = phrases[k % len(phrases)]
        calls.append((t, lambda seg=seg: seg * r.uniform(0.45, 0.75), r.uniform(-0.7, 0.7)))
        t += r.uniform(18, 40)
        k += 1
    return forest.ambience(seconds, calls, wind_gain=0.12, bird_gain=0.4, gusts=5)


# ---------------------------------------------------------------- separate clips for Unity
# Unity plays these one at a time at random moments (DoveHuntAmbience.cs), so each round is different.

def with_room(mono, tail=1.2):
    """Same outdoor reverb as the baked ambience, with a tail so calls ring off naturally."""
    x = np.concatenate([mono, np.zeros(secs(tail))])
    ir = reverb_ir(1.6, 3.5)[:, 0]
    wet = fftconvolve(x, ir)[: len(x)]
    return stereo(x * 0.6 + wet * 0.7)


def export_ambience_clips():
    clips = {}
    for k in range(3):                                            # covey calls: one bird, or two answering
        r = np.random.default_rng(100 + k)
        a = covey_call()
        if k > 0:
            gap = np.zeros(secs(r.uniform(1.2, 2.8)))
            a = np.concatenate([a, gap, covey_call() * r.uniform(0.6, 0.9)])
        clips[f"amb_covey_{k + 1}"] = a
    clips["amb_bobwhite_1"] = forest.bobwhite()
    clips["amb_bobwhite_2"] = np.concatenate([forest.bobwhite(), np.zeros(secs(2.2)), forest.bobwhite() * 0.8])
    for k in range(6):
        clips[f"amb_cricket_{k + 1}"] = field_cricket(np.random.default_rng(200 + k)) * 0.5
    for k, seg in enumerate(dove_phrases()):
        clips[f"amb_dove_{k + 1}"] = seg
    for name, mono in clips.items():
        save(OUT / f"{name}.wav", with_room(mono), 0.8)
    n = secs(60)
    breeze = forest.wind(n, gusts=3)                              # seamless 60 s breeze bed
    save(OUT / "amb_breeze.wav", np.stack([breeze, np.roll(breeze, SR // 3)], 1), 0.6)
    return list(clips) + ["amb_breeze"]


if __name__ == "__main__":
    for name, fn in [("blast", blast), ("pump", pump), ("shell_in", shell_in), ("empty", empty),
                     ("thud", thud), ("pickup", pickup), ("powerup", powerup)]:
        save(OUT / f"dh_{name}.wav", fn())
    for k in range(3):
        save(OUT / f"dh_step_{k + 1}.wav", step(40 + k), 0.5)
    save(OUT / "dh_ambience.wav", make_ambience(), 0.7)       # baked preview only; the game uses the clips
    print("ambience clips:", ", ".join(export_ambience_clips()))
    # one file to listen to everything in order
    gap = np.zeros((secs(0.6), 2))
    demo = [blast(), gap, pump(), gap, blast(), gap, pump(), gap, shell_in(), shell_in(), shell_in(), gap,
            empty(), gap, thud(), gap, pickup(), gap]
    walk = []
    for k in range(8):
        walk += [step(40 + k % 3), np.zeros((secs(0.45) - secs(0.16), 2))]
    demo += walk
    save(OUT / "dh_demo_sfx.wav", np.concatenate(demo))
    print("Saved Dove Hunt sounds to", OUT)
