"""
Pocket Gopher glow bonus round music: "Glow Rush" (original tune), A minor.
A race against the clock at night under the UV light: fast, bouncy and a little tense.
Octave-jumping bass, four-on-the-floor thump, a ticking clock, a fast arpeggio riff,
and a tune on top in the second half. 16 bars, loops seamlessly.

  A (8 bars)  riff + bass + beat, building
  B (8 bars)  the tune comes in over the riff; the last bar is a drum fill back to the top

In the game the music speeds up for the last seconds of the round (same trick as the flee).

Three versions (VERSIONS below):
  out/music_gopher_bonus_v<n>.wav       the loop
  out/music_gopher_bonus_v<n>_hurry.wav the loop sped up (how the last seconds sound)
Listening page: preview/gopher_bonus_music.html
Run:  python Tools/audio/make_gopher_bonus_music.py
"""
from pathlib import Path

import numpy as np
from scipy.signal import resample

import synth
from synth import RNG, SR, bandpass, lowpass, render_song, save

HERE = Path(__file__).parent
OUT = HERE / "out"
PAGE = HERE / "preview" / "gopher_bonus_music.html"
CHOSEN = 2          # Jeff picked v2
HURRY_SPEED = 1.12

VERSIONS = {
    1: dict(bpm=150, riff="banjo", tune="pluck", tick=0.0, label="chase: banjo riff, guitar tune, no clock"),
    2: dict(bpm=156, riff="bell", tune="flute", tick=1.0, label="glowing: sparkly bell riff, flute tune, clock ticking every beat"),
    3: dict(bpm=166, riff="pluck", tune="banjo", tick=1.0, label="frantic: fastest, guitar riff, banjo tune, clock ticking every half beat"),
}

NAMES = ["C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B"]
A3 = 57           # riff root area
A4 = 69           # tune
A1 = 33           # bass


def name(midi):
    return NAMES[midi % 12] + str(midi // 12 - 1)


# ---------- percussion (registered here; the shared synth file is untouched) ----------

def thump(f, dur, vel=1.0):
    """Punchy low kick."""
    n = int(0.22 * SR)
    t = np.arange(n) / SR
    y = np.sin(2 * np.pi * np.cumsum(110 - 60 * t / 0.22) / SR) * np.exp(-t / 0.05)
    y += lowpass(RNG.normal(0, 1, n), 500) * np.exp(-t / 0.01) * 0.4
    return y * vel * 0.55


def tick(f, dur, vel=1.0):
    """Clock tick: tiny wooden click."""
    n = int(0.04 * SR)
    t = np.arange(n) / SR
    y = bandpass(RNG.normal(0, 1, n), 2500, 7000) * np.exp(-t / 0.004)
    y += np.sin(2 * np.pi * 1900 * t) * np.exp(-t / 0.006) * 0.5
    return y * vel * 0.16


def snare(f, dur, vel=1.0):
    """Light snare for the backbeat and fills."""
    n = int(0.16 * SR)
    t = np.arange(n) / SR
    y = bandpass(RNG.normal(0, 1, n), 1200, 8000) * np.exp(-t / 0.04)
    y += np.sin(2 * np.pi * 190 * t) * np.exp(-t / 0.03) * 0.5
    return y * vel * 0.2


for k, fn in (("thump", thump), ("tick", tick), ("snare", snare)):
    synth.INSTRUMENTS[k] = fn

TRIADS = {"m": [0, 3, 7], "M": [0, 4, 7], "7": [0, 4, 7, 10]}
# (offset from A, type) per bar
A_CHORDS = [(0, "m"), (0, "m"), (-4, "M"), (-2, "M"), (0, "m"), (0, "m"), (-4, "M"), (-5, "7")]
B_CHORDS = [(-4, "M"), (-2, "M"), (0, "m"), (0, "m"), (-4, "M"), (-2, "M"), (-5, "7"), (-5, "7")]

# riff: eighth notes up and down the chord (index into triad + octave)
RIFF = [0, 1, 2, 3, 2, 1, 0, 1]          # 3 = root an octave up

# tune for the B section: per bar [(beat, semitones from A4, beats)]
TUNE_B = [
    [(0, 0, 1), (1, 3, 1), (2, 7, 1.5), (3.5, 5, 0.5)],
    [(0, 2, 1), (1, 5, 1), (2, 10, 2)],
    [(0, 12, 0.5), (0.5, 10, 0.5), (1, 7, 1), (2, 3, 0.5), (2.5, 5, 0.5), (3, 7, 1)],
    [(0, 0, 3)],
    [(0, 0, 0.5), (0.5, 3, 0.5), (1, 7, 0.5), (1.5, 12, 0.5), (2, 10, 1), (3, 7, 1)],
    [(0, 5, 0.5), (0.5, 7, 0.5), (1, 10, 1), (2, 14, 2)],
    [(0, 11, 1), (1, 8, 1), (2, 7, 1), (3, 4, 1)],
    [(0, 2, 0.5), (0.5, 4, 0.5), (1, 7, 0.5), (1.5, 11, 0.5)],
]


def song(v):
    p = VERSIONS[v]
    parts = {"bass": [], "thump": [], "snare": [], "tick": [], "riff": [], "tune": [], "pad": [], "shaker": []}
    bar = 0
    for sec, chords in (("A", A_CHORDS), ("B", B_CHORDS)):
        for i, (off, typ) in enumerate(chords):
            b0 = bar * 4
            tri = TRIADS[typ]
            last = sec == "B" and i == len(chords) - 1
            # bass: octave-jumping eighths
            for k in range(8):
                parts["bass"].append((b0 + k * 0.5, 0.42, name(A1 + off + (12 if k % 2 else 0)), 1.0 if k % 2 == 0 else 0.75))
            # drums: thump on every beat, snare on 2 and 4, shaker sixteenths in B
            for beat in range(4):
                parts["thump"].append((b0 + beat, 0.2, "C4", 1.0))
                if beat in (1, 3):
                    parts["snare"].append((b0 + beat, 0.15, "C4", 0.9))
            if sec == "B":
                for k in range(16):
                    parts["shaker"].append((b0 + k * 0.25, 0.05, "C4", 0.5 + 0.3 * (k % 2 == 0)))
            if last:                                      # fill back to the top
                for k in range(4):
                    parts["snare"].append((b0 + 2 + k * 0.5, 0.1, "C4", 0.6 + 0.15 * k))
            # the clock
            if p["tick"]:
                step = 0.5 if v == 3 else 1.0
                for k in range(int(4 / step)):
                    parts["tick"].append((b0 + k * step, 0.04, "C4", p["tick"] * (1.0 if k % 2 == 0 else 0.7)))
            # riff: in A it builds (half the bars quieter); in B it backs the tune
            vel = (0.55 if bar < 4 else 0.8) if sec == "A" else 0.55
            for k, idx in enumerate(RIFF):
                semi = tri[idx] if idx < len(tri) else 12
                if typ == "7" and idx == 3:
                    semi = 10                              # the seventh on top for the turnaround
                parts["riff"].append((b0 + k * 0.5, 0.4, name(A3 + 12 + off + semi), vel))
            # tune on top in B
            if sec == "B":
                for beat, o, ln in TUNE_B[i]:
                    parts["tune"].append((b0 + beat, ln, name(A4 + 12 + o), 0.9))
                parts["pad"].append((b0, 4, [name(A3 + off + iv) for iv in tri], 0.45))
            bar += 1
    song_parts = [
        dict(inst="bass", pan=0, gain=1.0, notes=parts["bass"]),
        dict(inst="thump", pan=0, gain=1.0, notes=parts["thump"]),
        dict(inst="snare", pan=0.1, gain=1.0, notes=parts["snare"]),
        dict(inst="tick", pan=0.35, gain=1.0, notes=parts["tick"]),
        dict(inst="shaker", pan=-0.3, gain=0.8, notes=parts["shaker"]),
        dict(inst=p["riff"], pan=-0.2, gain=0.8, notes=parts["riff"]),
        dict(inst=p["tune"], pan=0.2, gain=1.0, notes=parts["tune"]),
        dict(inst="pad", pan=0, gain=0.6, notes=parts["pad"]),
    ]
    return render_song(song_parts, p["bpm"], bar, reverb=0.18)


def page():
    rows = []
    for v, p in VERSIONS.items():
        mark = " (picked)" if CHOSEN == v else ""
        cell = lambda suffix, label: (f'<td><small>{label}</small><br><audio controls loop preload="none" '
                                      f'src="../out/music_gopher_bonus_v{v}{suffix}.wav"></audio></td>')
        rows.append(f'<tr><th>v{v}{mark}<div class="what">{p["label"]}, {p["bpm"]} BPM</div></th>'
                    + cell("", "the loop") + cell("_hurry", "last seconds (faster)") + "</tr>")
    html = f"""<!DOCTYPE html><html><head><meta charset="utf-8"><title>Pocket Gopher bonus music</title>
<style>body{{font-family:sans-serif;background:#1a0f2e;color:#ffb0c8;padding:16px}}
table{{border-collapse:collapse}}td,th{{border:1px solid #4a2c6e;padding:8px;vertical-align:top}}
th{{text-align:left;width:300px}}.what{{font-weight:normal;color:#d8c8f0;font-size:13px;margin-top:4px}}
small{{color:#a89cc8}}audio{{width:240px;margin-top:4px}}</style></head>
<body><h2>Pocket Gopher glow bonus round music: "Glow Rush"</h2>
<p>A minor race against the clock, about 25 seconds, loops seamlessly. First half: riff and beat building.
Second half: the tune comes in. In the game it would speed up for the last seconds of the round.
Tell Claude which version you like, or what to change.</p>
<table>{''.join(rows)}</table></body></html>"""
    PAGE.write_text(html, encoding="utf-8")


if __name__ == "__main__":
    OUT.mkdir(exist_ok=True)
    for v in VERSIONS:
        loop = song(v)
        save(OUT / f"music_gopher_bonus_v{v}.wav", loop, 0.8)
        fast = np.stack([resample(loop[:, c], int(len(loop) / HURRY_SPEED)) for c in (0, 1)], 1)
        save(OUT / f"music_gopher_bonus_v{v}_hurry.wav", fast, 0.8)
        print(f"v{v}", round(len(loop) / SR, 1), "s")
    page()
    print(PAGE)
