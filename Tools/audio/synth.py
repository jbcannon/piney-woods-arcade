"""
Tiny synth for Piney Woods Arcade music and sound effects.
Soft 16-bit style instruments (pluck, flute, bell, pad, bass), a sequencer,
a reverb, and seamless-loop rendering. Writes 16-bit WAV files.

Used by make_music.py and make_sfx.py.
"""
import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, fftconvolve, lfilter, sosfilt

SR = 44100
RNG = np.random.default_rng(7)

NOTE = {"C": 0, "C#": 1, "Db": 1, "D": 2, "D#": 3, "Eb": 3, "E": 4, "F": 5, "F#": 6,
        "Gb": 6, "G": 7, "G#": 8, "Ab": 8, "A": 9, "A#": 10, "Bb": 10, "B": 11}


def freq(name):
    """'A4' -> 440.0"""
    pitch, octave = name[:-1], int(name[-1])
    midi = 12 * (octave + 1) + NOTE[pitch]
    return 440.0 * 2 ** ((midi - 69) / 12)


def t_axis(dur):
    return np.arange(int(dur * SR)) / SR


def env_adsr(n, a, d, s, r, dur):
    """Attack/decay/sustain/release envelope; note held for dur seconds, then released."""
    t = np.arange(n) / SR
    e = np.where(t < a, t / max(a, 1e-4), s + (1 - s) * np.exp(-(t - a) / max(d, 1e-4)))
    rel = t > dur
    e[rel] *= np.exp(-(t[rel] - dur) / max(r, 1e-4))
    return e


def lowpass(x, cutoff, order=2):
    sos = butter(order, min(cutoff, SR / 2 - 100), "low", fs=SR, output="sos")
    return sosfilt(sos, x)


def bandpass(x, lo, hi, order=2):
    sos = butter(order, [lo, hi], "band", fs=SR, output="sos")
    return sosfilt(sos, x)


# ---- instruments: each returns a mono array (note length + release tail) ----

def pluck(f, dur, vel=1.0, bright=0.5):
    """Karplus-Strong plucked string (harp / guitar-ish)."""
    n = int((dur + 1.2) * SR)
    p = int(SR / f)
    burst = lowpass(RNG.uniform(-1, 1, p), 2000 + 6000 * bright)
    x = np.zeros(n)
    x[:p] = burst
    decay = 0.996
    a = np.zeros(p + 2)
    a[0] = 1
    a[p] = a[p + 1] = -0.5 * decay
    y = lfilter([1.0], a, x)
    y *= env_adsr(n, 0.002, 10, 1, 0.15, dur + 0.6)
    return y * vel * 0.6


def flute(f, dur, vel=1.0):
    """Soft breathy lead with delayed vibrato."""
    n = int((dur + 0.4) * SR)
    t = np.arange(n) / SR
    vib = 1 + 0.004 * np.sin(2 * np.pi * 5.2 * t) * np.clip((t - 0.25) / 0.3, 0, 1)
    ph = 2 * np.pi * np.cumsum(f * vib) / SR
    y = np.sin(ph) + 0.25 * np.sin(2 * ph) + 0.08 * np.sin(3 * ph)
    breath = lowpass(RNG.normal(0, 1, n), 3000) * 0.04
    y = (y + breath) * env_adsr(n, 0.06, 0.3, 0.8, 0.15, dur)
    return y * vel * 0.35


def bell(f, dur, vel=1.0):
    """Marimba / glassy bell: a few sine partials that ring and fade."""
    n = int((dur + 1.5) * SR)
    t = np.arange(n) / SR
    y = (np.sin(2 * np.pi * f * t) * np.exp(-t * 2.5)
         + 0.35 * np.sin(2 * np.pi * f * 3.98 * t) * np.exp(-t * 9)
         + 0.12 * np.sin(2 * np.pi * f * 9.1 * t) * np.exp(-t * 20))
    y *= np.clip(t / 0.003, 0, 1)
    return y * vel * 0.45


def pad(f, dur, vel=1.0):
    """Warm, slow pad: detuned soft saws through a lowpass."""
    n = int((dur + 1.0) * SR)
    t = np.arange(n) / SR
    y = np.zeros(n)
    for det in (-0.004, 0.0, 0.005):
        ph = (f * (1 + det) * t) % 1.0
        y += 2 * ph - 1
    y = lowpass(y, 1400)
    y *= env_adsr(n, 0.5, 1.0, 0.9, 0.8, dur)
    return y * vel * 0.12


def bass(f, dur, vel=1.0):
    """Round triangle bass."""
    n = int((dur + 0.2) * SR)
    t = np.arange(n) / SR
    y = 2 * np.abs(2 * ((f * t) % 1.0) - 1) - 1
    y = lowpass(y, 900)
    y *= env_adsr(n, 0.01, 0.4, 0.6, 0.08, dur)
    return y * vel * 0.45


def shaker(dur=0.06, vel=1.0):
    n = int(dur * SR)
    y = bandpass(RNG.normal(0, 1, n), 5000, 12000)
    return y * np.exp(-np.arange(n) / SR * 60) * vel * 0.08


def banjo(f, dur, vel=1.0):
    """Bright, twangy pluck that dies away quickly (Karplus-Strong with a bright burst)."""
    n = int((dur + 0.6) * SR)
    p = int(SR / f)
    x = np.zeros(n)
    x[:p] = RNG.uniform(-1, 1, p)
    a = np.zeros(p + 2)
    a[0] = 1
    a[p] = a[p + 1] = -0.5 * 0.990
    y = lfilter([1.0], a, x)
    twang = y - lowpass(y, 1200)                     # extra bite in the highs
    y = y + 0.6 * twang
    y *= np.exp(-np.arange(n) / SR / 0.35)
    return y * vel * 0.5


def whistle(f, dur, vel=1.0):
    """Someone whistling: pure tone, little scoop up into each note, gentle vibrato, breath."""
    n = int((dur + 0.25) * SR)
    t = np.arange(n) / SR
    scoop = 1 - 0.05 * np.exp(-t / 0.03)
    vib = 1 + 0.006 * np.sin(2 * np.pi * 5.5 * t) * np.clip((t - 0.2) / 0.3, 0, 1)
    ph = 2 * np.pi * np.cumsum(f * scoop * vib) / SR
    y = np.sin(ph) + 0.04 * np.sin(2 * ph)
    breath = bandpass(RNG.normal(0, 1, n), f * 0.8, min(f * 1.6, SR / 2 - 200)) * 0.05
    y = (y + breath) * env_adsr(n, 0.03, 0.4, 0.85, 0.08, dur)
    return y * vel * 0.3


INSTRUMENTS = {"pluck": pluck, "flute": flute, "bell": bell, "pad": pad, "bass": bass,
               "banjo": banjo, "whistle": whistle}


# ---- mixing ----

def reverb_ir(seconds=2.2, damp=3.0):
    n = int(seconds * SR)
    t = np.arange(n) / SR
    left = lowpass(RNG.normal(0, 1, n), 5000) * np.exp(-t * damp)
    right = lowpass(RNG.normal(0, 1, n), 5000) * np.exp(-t * damp)
    ir = np.stack([left, right], 1)
    return ir / np.sqrt((ir ** 2).sum()) * 0.9


def place(buf, start_s, mono, pan=0.0, gain=1.0):
    """Add a mono sound into a stereo buffer at start_s seconds (pan -1 left .. 1 right)."""
    i = int(start_s * SR)
    end = min(len(buf), i + len(mono))
    if end <= i:
        return
    l, r = np.cos((pan + 1) * np.pi / 4), np.sin((pan + 1) * np.pi / 4)
    buf[i:end, 0] += mono[: end - i] * l * gain
    buf[i:end, 1] += mono[: end - i] * r * gain


def render_song(parts, bpm, bars, beats_per_bar=4, reverb=0.25, loop=True):
    """
    parts: list of dicts {inst, pan, gain, notes: [(beat, length_beats, 'A4' or [chord], vel)]}
    Returns stereo float array. With loop=True the tail past the end is folded back
    onto the start so the file loops with no gap or click.
    """
    spb = 60.0 / bpm
    length = bars * beats_per_bar * spb
    tail = 4.0
    buf = np.zeros((int((length + tail) * SR), 2))
    for part in parts:
        fn = INSTRUMENTS.get(part["inst"])
        for beat, blen, note, vel in part["notes"]:
            names = note if isinstance(note, (list, tuple)) else [note]
            for nm in names:
                if part["inst"] == "shaker":
                    snd = shaker(vel=vel)
                else:
                    snd = fn(freq(nm), blen * spb, vel)
                place(buf, beat * spb, snd, part.get("pan", 0), part.get("gain", 1))
    wet = np.stack([fftconvolve(buf[:, 0], reverb_ir()[:, 0])[: len(buf)],
                    fftconvolve(buf[:, 1], reverb_ir()[:, 1])[: len(buf)]], 1)
    mix = buf + wet * reverb
    if loop:
        n = int(length * SR)
        out = mix[:n].copy()
        out[: len(mix) - n] += mix[n:]
        return out
    return mix


def underwater(loop, cutoff=1800, warble_cycles=18, depth_ms=4.0):
    """
    Make a finished loop sound underwater: muffled highs plus a slow pitch warble
    (a gently wobbling delay, like sound bending through water).
    Works around the loop point so the loop stays seamless:
    warble_cycles whole wobbles fit exactly in one loop.
    """
    n = len(loop)
    twice = np.vstack([loop, loop])
    sos = butter(2, cutoff, "low", fs=SR, output="sos")
    muffled = np.stack([sosfilt(sos, twice[:, c])[n:] for c in (0, 1)], 1)  # second pass = settled filter
    t = np.arange(n)
    out = np.zeros_like(muffled)
    for c, phase in ((0, 0.0), (1, 1.3)):        # left and right wobble a little differently
        delay = (depth_ms + depth_ms * np.sin(2 * np.pi * warble_cycles * t / n + phase)) * SR / 1000
        src = (t - delay) % n                    # read around the loop
        out[:, c] = np.interp(src, np.arange(n + 1), np.append(muffled[:, c], muffled[0, c]))
    return out


def render_sfx(mono, reverb=0.0):
    buf = np.stack([mono, mono], 1)
    if reverb:
        pad_len = int(0.8 * SR)
        buf = np.vstack([buf, np.zeros((pad_len, 2))])
        ir = reverb_ir(0.8, 6)
        wet = np.stack([fftconvolve(buf[:, 0], ir[:, 0])[: len(buf)],
                        fftconvolve(buf[:, 1], ir[:, 1])[: len(buf)]], 1)
        buf = buf + wet * reverb
    return buf


def save(path, stereo, peak=0.85):
    stereo = stereo / max(1e-9, np.abs(stereo).max()) * peak
    wavfile.write(str(path), SR, (stereo * 32767).astype(np.int16))
