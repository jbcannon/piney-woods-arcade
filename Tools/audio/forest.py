"""
Longleaf forest ambience: wind in the pines + bird calls (synthesized imitations).
  bobwhite()        "bob-WHITE!": short note, then a strong upward whistle
  bachmans()        Bachman's sparrow: long clear whistle, then a sweet trill
  nuthatch()        brown-headed nuthatch: squeaky rubber-duck calls
  pine_warbler()    soft, even musical trill
ambience(seconds) returns a stereo loop of exactly that length (seamless).
"""
import numpy as np
from scipy.signal import fftconvolve

from synth import SR, RNG, bandpass, lowpass, place, reverb_ir


def tone(f_curve, amp):
    """Whistle-like tone following a frequency curve (array, Hz) with an amplitude envelope."""
    ph = 2 * np.pi * np.cumsum(f_curve) / SR
    return (np.sin(ph) + 0.08 * np.sin(2 * ph)) * amp


def sweep(f0, f1, dur, power=1.0):
    t = np.linspace(0, 1, int(dur * SR))
    return f0 + (f1 - f0) * t ** power, t


def bobwhite():
    f, t = sweep(1500, 1600, 0.12)
    bob = tone(f, np.sin(np.pi * t) ** 0.7 * 0.6)
    f, t = sweep(1550, 2900, 0.30, power=2.2)        # rises faster and faster
    white = tone(f, np.clip(t / 0.1, 0, 1) * np.clip((1 - t) / 0.08, 0, 1))
    gap = np.zeros(int(0.14 * SR))
    return np.concatenate([bob, gap, white])


def bachmans():
    f, t = sweep(3300, 3150, 0.7)
    whistle = tone(f, np.clip(t / 0.08, 0, 1) * np.clip((1 - t) / 0.1, 0, 1) * 0.8)
    out = [whistle, np.zeros(int(0.08 * SR))]
    for i in range(9):
        f, t = sweep(4400, 3800, 0.045)
        out.append(tone(f, np.sin(np.pi * t) * (0.7 + 0.03 * i)))
        out.append(np.zeros(int(0.025 * SR)))
    return np.concatenate(out)


def nuthatch():
    out = []
    for i in range(5):
        n = int(0.075 * SR)
        t = np.linspace(0, 1, n)
        f0 = 1900 + 300 * np.sin(np.pi * t)          # up and back down: "kee"
        ph = 2 * np.pi * np.cumsum(f0) / SR
        nasal = sum(np.sin(k * ph) / k for k in range(1, 6))
        squeak = bandpass(nasal, 2200, 6000) * np.sin(np.pi * t) * (1 if i % 2 == 0 else 0.7)
        out += [squeak, np.zeros(int((0.09 if i % 2 == 0 else 0.22) * SR))]
    return np.concatenate(out) * 1.5


def pine_warbler():
    out = []
    for i in range(14):
        f, t = sweep(3800, 3550, 0.04)
        swell = np.sin(np.pi * (i + 0.5) / 14)
        out += [tone(f, np.sin(np.pi * t) * (0.4 + 0.6 * swell)), np.zeros(int(0.025 * SR))]
    return np.concatenate(out) * 0.8


def wind(n, gusts=3):
    """Soft wind in the pines: low rushing noise that swells a few times per loop (loop-safe)."""
    noise = np.tile(RNG.normal(0, 1, n), 2)                # same noise twice, so the filtered end meets the start
    rush = lowpass(noise, 500, order=2)[n:] + 0.3 * bandpass(noise, 900, 2500)[n:]  # settled filter
    t = np.arange(n) / n
    swell = 0.35 + 0.65 * (0.5 - 0.5 * np.cos(2 * np.pi * gusts * t)) ** 1.5
    return rush * swell


def ambience(seconds, calls, wind_gain=0.25, bird_gain=0.35, gusts=3):
    """
    calls: list of (time_s, bird function, pan). Builds an exact-length stereo loop:
    anything that runs past the end wraps to the start.
    """
    n = int(seconds * SR)
    buf = np.zeros((n + 3 * SR, 2))
    for when, bird, pan in calls:
        place(buf, when, bird(), pan, bird_gain)
    ir = reverb_ir(1.6, 3.5)                          # birds are out in the trees, not close
    wet = np.stack([fftconvolve(buf[:, c], ir[:, c])[: len(buf)] for c in (0, 1)], 1)
    buf = buf * 0.6 + wet * 0.7
    out = buf[:n].copy()
    out[: len(buf) - n] += buf[n:]
    w = wind(n, gusts) * wind_gain
    out[:, 0] += w
    out[:, 1] += np.roll(w, SR // 3)                  # a touch of width
    return out
