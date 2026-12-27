"""
Piney Woods Arcade: make every game's music equally loud.

Measures each music track in Assets (loudness of its busy parts, not just its peak) and scales the
file so all tracks hit the same TARGET. Pocket Gopher's two layers are measured together (work + tune,
the morning mix) and scaled by the same amount so they still add up right.
Sound effects are left alone: inside a game they're balanced on purpose (quiet steps, loud jingles),
and every game's sound FX knob is the same (0.8). Every game's music knob is 0.5.

Re-run after regenerating any music:  python Tools/audio/match_loudness.py
Add new games' music to TRACKS.
"""
from pathlib import Path

import numpy as np
from scipy.io import wavfile

ROOT = Path(__file__).resolve().parents[2]
TARGET_DB = -15.0       # loudness of the busy parts
MAX_PEAK_DB = -1.0      # never louder than this at the peak

# name: list of files that play together (scaled by one shared amount)
TRACKS = {
    "menu": ["Assets/Audio/Music/music_menu.wav"],
    "turtle drift": ["Assets/Audio/Music/music_turtledrift.wav"],
    "diamondback": ["Assets/Audio/Music/music_diamondback.wav"],
    "dove hunt": ["Assets/Games/DoveHunt/Audio/music_dovehunt.wav"],
    "pocket gopher": ["Assets/Games/PocketGopher/Audio/music_gopher_work.wav",
                      "Assets/Games/PocketGopher/Audio/music_gopher_tune.wav"],
    "pocket gopher bonus": ["Assets/Games/PocketGopher/Audio/music_gopher_bonus.wav"],
}


def read(path):
    sr, d = wavfile.read(path)
    return sr, d.astype(float) / 32768.0


def loudness_db(x, sr):
    """Average level of the loudest 30% of 50 ms windows (ignores quiet intros and gaps)."""
    m = x.mean(1) if x.ndim > 1 else x
    w = int(sr * 0.05)
    n = len(m) // w
    r = np.sqrt((m[: n * w].reshape(n, w) ** 2).mean(1))
    r = np.sort(r[r > 0.01])[::-1]
    top = r[: max(1, int(len(r) * 0.3))]
    return 20 * np.log10(top.mean() + 1e-9)


if __name__ == "__main__":
    for name, files in TRACKS.items():
        loaded = [read(ROOT / f) for f in files]
        sr = loaded[0][0]
        mix = sum(x for _, x in loaded)
        now = loudness_db(mix, sr)
        gain_db = TARGET_DB - now
        peak_db = 20 * np.log10(np.abs(mix).max() + 1e-9)
        gain_db = min(gain_db, MAX_PEAK_DB - peak_db)        # don't clip
        g = 10 ** (gain_db / 20)
        for f, (srf, x) in zip(files, loaded):
            wavfile.write(str(ROOT / f), srf, np.clip(x * g * 32767, -32768, 32767).astype(np.int16))
        print(f"{name:14s} was {now:6.1f} dB  ->  {now + gain_db:6.1f} dB  (gain {gain_db:+.1f} dB)")
