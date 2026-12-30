"""
Dove Hunt crickets from real recordings (CC0, see source/LICENSES.md): short bouts of a few chirps,
set back in the field with a little echo.

  A  one field cricket, slow clear chirps       (freesound 568820, TRP)
  B  one field cricket, quicker and softer      (freesound 573827, TRP)
  C  a whole field of them, a soft swell        (freesound 571206, TRP)

Run:  python Tools/audio/make_dove_crickets.py    writes out/crickets/<version>_1..6.wav, 1.5 to 3 s each
"""
from pathlib import Path

import numpy as np
import soundfile as sf
from scipy.signal import fftconvolve, resample_poly

from synth import SR, bandpass, lowpass, reverb_ir, save

HERE = Path(__file__).parent
OUT = HERE / "out" / "crickets"
FILES = {"A": "cricket_568820_trp_cc0.flac", "B": "cricket_573827_trp_cc0.flac", "C": "cricket_571206_trp_cc0.flac"}
BAND = {"A": (3800, 9500), "B": (3800, 9500), "C": (3500, 9500)}


def load(v):
    x, sr = sf.read(HERE / "source" / FILES[v])
    return bandpass(resample_poly(x, SR, sr) if sr != SR else x, *BAND[v])


def chirps(x):
    """[(start, end), ...] in samples: pulses less than 90 ms apart belong to one chirp."""
    k = SR // 200
    e = np.sqrt((x[:len(x) // k * k].reshape(-1, k) ** 2).mean(1))
    on = np.flatnonzero(np.diff(np.r_[0, (e > np.percentile(e, 99) * .25).astype(int), 0]))
    out = []
    for a, z in zip(on[::2], on[1::2]):
        if out and a - out[-1][1] < 18:
            out[-1][1] = z
        else:
            out.append([a, z])
    return [(a * k, z * k) for a, z in out]


def bouts(v, count=6):
    x = load(v)
    r = np.random.default_rng(7)
    if v == "C":
        for i in range(count):
            n = int(r.uniform(2.2, 3.0) * SR)
            a = int((len(x) - n) * (i + .5) / count)
            yield x[a:a + n] * np.sin(np.linspace(0, np.pi, n)) ** 1.2      # swells up and dies away
        return
    c = [p for p in chirps(x) if p[1] - p[0] > .05 * SR]                    # whole chirps only
    pad, runs, i = int(.03 * SR), [], 0
    while i < len(c):                                                       # 3 to 5 chirps, no long hole inside
        want = int(r.integers(3, 6))
        j = i
        while j + 1 < len(c) and j - i + 1 < want and c[j + 1][0] - c[j][1] < 1.0 * SR and c[j + 1][1] - c[i][0] < 2.6 * SR:
            j += 1
        if j - i >= 2:
            runs.append((c[i][0], c[j][1]))
        i = j + 1
    for a, b in [runs[int(k)] for k in np.linspace(0, len(runs) - 1, count)]:
        seg = x[max(0, a - pad):b + pad].copy()
        f = int(.02 * SR)
        seg[:f] *= np.linspace(0, 1, f)
        seg[-f:] *= np.linspace(1, 0, f)
        yield seg


def far(x):
    """Off across the field: less bite on top, a bit of echo."""
    x = np.concatenate([lowpass(x, 6000), np.zeros(int(.7 * SR))])
    wet = fftconvolve(x, reverb_ir(1.0, 4)[:, 0])[:len(x)]
    y = x * .6 + wet * .5
    f = int(.25 * SR)
    y[-f:] *= np.linspace(1, 0, f)
    return np.stack([y, y], 1)


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    for v in FILES:
        for i, b in enumerate(bouts(v)):
            save(OUT / f"{v}_{i + 1}.wav", far(b), .8)
