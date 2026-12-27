"""
Pocket Gopher Dig music: "Dig Line" (original tune), a steady, hardworking work-song groove in D minor.
Chugging bass, a shovel scrape on the off-beats, a soft thump on the beat, the odd shovel "clink"
on a rock, and a folky tune with gaps so the sound effects have room.

Made as two layers that loop together (same length, start together):
  work  bass + digging percussion          (always plays; alone at predawn)
  tune  melody, answers, soft chords       (fades in as the day gets lighter)
In the game the last enemy fleeing speeds the whole thing up a little.

  intro (4 bars)  work layer only, slow bass, light beat
  A     (8)       the tune over the chugging dig groove
  A'    (8)       call and response: the answer instrument takes the second half, soft chords
  C     (8)       lift to F major: new tune, walking bass ("the sun's coming up")
  B     (8)       half-time backbeat, off-beat bass, long notes; stops dead on the last bar, then loops
  Every section ends with a little fill.

Three versions to compare (VERSIONS below). For each:
  out/music_gopher_v<n>.wav         full mix (work + tune)
  out/music_gopher_v<n>_work.wav    work layer alone (what predawn sounds like)
  out/music_gopher_v<n>_tune.wav    tune layer alone (for the game)
  out/music_gopher_v<n>_flee.wav    full mix sped up (how the flee bit sounds)
Listening page: preview/gopher_music.html
Run:  python Tools/audio/make_gopher_music.py
"""
from pathlib import Path

import numpy as np
from scipy.signal import resample

import synth
from scipy.io import wavfile
from synth import RNG, SR, bandpass, lowpass, render_song, save

HERE = Path(__file__).parent
OUT = HERE / "out"
PAGE = HERE / "preview" / "gopher_music.html"
CHOSEN = 1          # Jeff picked v1
FLEE_SPEED = 1.08   # how much faster while the last enemy flees

VERSIONS = {
    1: dict(bpm=104, lead="banjo", answer="pluck", thump=1.0, label="steady work song: banjo tune, chugging bass"),
    2: dict(bpm=96, lead="whistle", answer="banjo", thump=0.7, label="laid back: someone whistling while they dig, banjo answers"),
    3: dict(bpm=112, lead="pluck", answer="flute", thump=1.2, label="driving: guitar tune, flute answers, pushier beat"),
}

NAMES = ["C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B"]
ROOT = 62          # D4 for the tune
BASS_ROOT = 38     # D2


def name(midi):
    return NAMES[midi % 12] + str(midi // 12 - 1)


# ---------- digging percussion (registered here; the shared synth file is untouched) ----------

def thump(f, dur, vel=1.0):
    """Soft low thump on the beat, like a foot on a shovel."""
    n = int(0.25 * SR)
    t = np.arange(n) / SR
    y = np.sin(2 * np.pi * np.cumsum(90 - 40 * t / 0.25) / SR) * np.exp(-t / 0.06)
    y += lowpass(RNG.normal(0, 1, n), 400) * np.exp(-t / 0.015) * 0.4
    return y * vel * 0.5


def scrape(f, dur, vel=1.0):
    """Shovel scraping into sand: short gritty noise."""
    n = int(0.11 * SR)
    t = np.arange(n) / SR
    env = np.clip(t / 0.01, 0, 1) * np.exp(-t / 0.04)
    y = bandpass(RNG.normal(0, 1, n), 1500, 6000) * env
    return y * vel * 0.12


def clink(f, dur, vel=1.0):
    """Shovel hitting a rock now and then: a small metallic ring."""
    n = int(0.6 * SR)
    t = np.arange(n) / SR
    y = sum(np.sin(2 * np.pi * 1850 * r * t) * np.exp(-t * d) for r, d in ((1, 9), (2.7, 14), (4.1, 22)))
    return y * np.clip(t / 0.001, 0, 1) * vel * 0.08


for k, fn in (("thump", thump), ("scrape", scrape), ("clink", clink)):
    synth.INSTRUMENTS[k] = fn

TYPES = {"m": [0, 3, 7], "M": [0, 4, 7], "7": [0, 4, 7, 10]}

# chords per bar as (offset from D, type)
A_CHORDS = [(0, "m"), (0, "m"), (5, "m"), (0, "m"), (8, "M"), (7, "7"), (0, "m"), (7, "7")]
B_CHORDS = [(5, "m"), (5, "m"), (0, "m"), (0, "m"), (8, "M"), (10, "M"), (7, "7"), (7, "7")]
INTRO_CHORDS = [(0, "m")] * 4

# the tune: per bar, [(beat, offset from D4, length in beats)], None = rest (room for answers / sounds)
TUNE_A = [
    [(0, 7, 0.5), (0.5, 10, 0.5), (1, 12, 1.0), (2.5, 10, 0.5), (3, 7, 1.0)],
    [(0.5, 5, 0.5), (1, 3, 0.5), (1.5, 5, 0.5), (2, 0, 1.5)],
    [(0, 7, 0.5), (0.5, 10, 0.5), (1, 12, 0.5), (1.5, 15, 0.5), (2, 14, 1.0), (3, 12, 1.0)],
    None,
    [(0, 10, 0.5), (0.5, 8, 0.5), (1, 7, 1.0), (2, 5, 0.5), (2.5, 3, 0.5), (3, 5, 1.0)],
    [(0, 4, 0.5), (0.5, 5, 0.5), (1, 7, 1.5), (3, -1, 1.0)],
    [(0, 0, 0.5), (0.5, 3, 0.5), (1, 7, 0.5), (1.5, 5, 0.5), (2, 3, 0.5), (2.5, 2, 0.5), (3, 0, 1.0)],
    None,
]
TUNE_B = [
    [(0, 10, 2), (2, 12, 2)], [(0, 15, 3)], [(0, 14, 2), (2, 12, 2)], [(0, 7, 4)],
    [(0, 10, 2), (2, 8, 2)], [(0, 12, 2), (2, 10, 2)], [(0, 11, 2), (2, 7, 2)], [(0, 4, 2), (2, -1, 2)],
]
ANSWER = [(0, 12, 0.25), (0.5, 10, 0.25), (1, 7, 0.25), (1.5, 5, 0.25), (2, 7, 0.5), (3, 0, 0.5)]


C_CHORDS = [(3, "M"), (10, "M"), (8, "M"), (10, "M"), (3, "M"), (0, "m"), (5, "m"), (7, "7")]   # F major lift
TUNE_C = [
    [(0, 15, 1), (1, 14, 0.5), (1.5, 12, 0.5), (2, 10, 1), (3, 7, 1)],
    [(0, 10, 0.5), (0.5, 12, 0.5), (1, 14, 1.5), (3, 10, 1)],
    [(0, 8, 0.5), (0.5, 10, 0.5), (1, 12, 1), (2, 8, 1), (3, 5, 1)],
    [(0, 7, 3)],
    [(0, 3, 0.5), (0.5, 7, 0.5), (1, 10, 0.5), (1.5, 15, 0.5), (2, 14, 1), (3, 12, 1)],
    [(0, 12, 1), (1, 10, 1), (2, 7, 2)],
    [(0, 5, 0.5), (0.5, 7, 0.5), (1, 8, 1), (2, 10, 1), (3, 8, 1)],
    [(0, 7, 1), (1, 4, 1), (2, -1, 2)],
]

# bass patterns: (beat, interval from the chord root; "3" = the chord's third, "6" = sixth-ish, length)
BASS = {
    "intro": [(0, 0, 1.9), (2, 7, 1.9)],                                            # slow, settling in
    "chug": [(k * 0.5, iv, 0.45) for k, iv in enumerate([0, 0, 7, 0, 12, 0, 7, "3"])],   # the dig
    "walk": [(0, 0, 0.9), (1, "3", 0.9), (2, 7, 0.9), (3, 9, 0.9)],                   # walking, brighter
    "push": [(0, 0, 1.2), (1.5, 7, 0.4), (2, 0, 0.9), (3, 12, 0.4), (3.5, 7, 0.4)],   # off-beat push
}


def song(v):
    p = VERSIONS[v]
    # (name, chords, bass pattern, beat style)
    sections = [("intro", INTRO_CHORDS, "intro", "light"), ("A", A_CHORDS, "chug", "dig"),
                ("A2", A_CHORDS, "chug", "dig"), ("C", C_CHORDS, "walk", "dig"),
                ("B", B_CHORDS, "push", "half")]
    work = {"bass": [], "thump": [], "scrape": [], "clink": []}
    tune = {"lead": [], "answer": [], "pad": []}
    bar = 0
    for si, (sec, chords, bass_style, beat_style) in enumerate(sections):
        last_section = si == len(sections) - 1
        for i, (off, typ) in enumerate(chords):
            b0 = bar * 4
            root = BASS_ROOT + off
            last_bar = i == len(chords) - 1
            stop = last_section and last_bar            # stop-time before the loop starts again
            for beat, iv, ln in BASS[bass_style]:
                if stop and beat > 0:
                    break
                iv = TYPES[typ][1] if iv == "3" else iv
                work["bass"].append((b0 + beat, ln, name(root + iv), 1.0 if beat == int(beat) else 0.65))
            # digging percussion
            if stop:
                work["thump"].append((b0, 0.2, "C4", p["thump"]))
                work["clink"].append((b0 + 3, 0.3, "C4", 1.2))
            elif last_bar and sec != "intro":            # fill: scrape on every eighth, thumps pick up
                for k in range(8):
                    work["scrape"].append((b0 + k * 0.5, 0.1, "C4", 0.6 + 0.08 * k))
                for beat in (0, 2, 3, 3.5):
                    work["thump"].append((b0 + beat, 0.2, "C4", p["thump"] * (0.8 if beat == 3.5 else 1)))
            elif beat_style == "light":
                work["thump"].append((b0, 0.2, "C4", p["thump"] * 0.7))
                work["scrape"].append((b0 + 2.5, 0.1, "C4", 0.7))
            elif beat_style == "half":                   # half time: thump on 1, scrape on 2 and 4
                work["thump"].append((b0, 0.2, "C4", p["thump"]))
                for beat in (1, 3):
                    work["scrape"].append((b0 + beat, 0.1, "C4", 1.1))
            else:                                        # dig: thump on 1 and 3, scrape on the off-beats
                for beat in (0, 2):
                    work["thump"].append((b0 + beat, 0.2, "C4", p["thump"]))
                for k in range(4):
                    work["scrape"].append((b0 + k + 0.5, 0.1, "C4", 0.8 + 0.4 * RNG.random()))
            if i % 4 == 3 and not stop:
                work["clink"].append((b0 + 3.5, 0.3, "C4", 1.0))

            # the tune layer
            if sec == "A":
                for beat, o, ln in (TUNE_A[i] or []):
                    tune["lead"].append((b0 + beat, ln, name(ROOT + o), 0.9))
            if sec == "A2":                              # call and response: the answer instrument takes bars 5-7
                who = "answer" if 4 <= i <= 6 else "lead"
                for beat, o, ln in (TUNE_A[i] or []):
                    tune[who].append((b0 + beat, ln, name(ROOT + o), 0.85))
                if TUNE_A[i] is None:
                    for beat, o, ln in ANSWER:
                        tune["answer" if i == 3 else "lead"].append((b0 + beat, ln, name(ROOT + o), 0.7))
            if sec == "C":
                for beat, o, ln in TUNE_C[i]:
                    tune["lead"].append((b0 + beat, ln, name(ROOT + o), 0.85))
            if sec == "B":
                for beat, o, ln in TUNE_B[i]:
                    if stop and beat > 0:
                        break
                    tune["lead"].append((b0 + beat, ln, name(ROOT + o), 0.85))
            if sec in ("A2", "C", "B") and not stop:
                tune["pad"].append((b0, 4, [name(ROOT - 12 + off + iv) for iv in TYPES[typ]], 0.6))
            bar += 1
    work_parts = [
        dict(inst="bass", pan=0, gain=1.0, notes=work["bass"]),
        dict(inst="thump", pan=0, gain=1.0, notes=work["thump"]),
        dict(inst="scrape", pan=0.25, gain=1.0, notes=work["scrape"]),
        dict(inst="clink", pan=-0.3, gain=1.0, notes=work["clink"]),
    ]
    tune_parts = [
        dict(inst=p["lead"], pan=0.1, gain=1.0, notes=tune["lead"]),
        dict(inst=p["answer"], pan=-0.35, gain=0.85, notes=tune["answer"]),
        dict(inst="pad", pan=0, gain=0.8, notes=tune["pad"]),
    ]
    w = render_song(work_parts, p["bpm"], bar, reverb=0.15)
    t = render_song(tune_parts, p["bpm"], bar, reverb=0.25)
    return w, t


def page():
    rows = []
    for v, p in VERSIONS.items():
        mark = " (picked)" if CHOSEN == v else ""
        cell = lambda suffix, label: (f'<td><small>{label}</small><br><audio controls loop preload="none" '
                                      f'src="../out/music_gopher_v{v}{suffix}.wav"></audio></td>')
        rows.append(f'<tr><th>v{v}{mark}<div class="what">{p["label"]}, {p["bpm"]} BPM</div></th>'
                    + cell("", "full (morning)") + cell("_work", "work layer only (predawn)")
                    + cell("_flee", "last enemy fleeing (faster)") + "</tr>")
    html = f"""<!DOCTYPE html><html><head><meta charset="utf-8"><title>Pocket Gopher Dig music</title>
<style>body{{font-family:sans-serif;background:#1e120c;color:#f3d47a;padding:16px}}
table{{border-collapse:collapse}}td,th{{border:1px solid #5c3522;padding:8px;vertical-align:top}}
th{{text-align:left;width:260px}}.what{{font-weight:normal;color:#e8c9a0;font-size:13px;margin-top:4px}}
small{{color:#c99a6e}}audio{{width:240px;margin-top:4px}}</style></head>
<body><h2>Pocket Gopher Dig music: "Dig Line"</h2>
<p>D minor work song, about a minute, loops seamlessly. In the game the work layer plays alone at predawn,
the tune fades in as it gets light (first light, dawn, sunrise, morning), and the whole loop speeds up while
the last enemy flees. Tell Claude which version you like, or what to change (tempo, lead instrument, busier or calmer).</p>
<table>{''.join(rows)}</table></body></html>"""
    PAGE.write_text(html, encoding="utf-8")


if __name__ == "__main__":
    OUT.mkdir(exist_ok=True)
    for v in VERSIONS:
        w, t = song(v)
        full = w + t
        peak = np.abs(full).max()
        # same scale for all three files so the layers add back up to the full mix in the game
        save(OUT / f"music_gopher_v{v}.wav", full / peak * 0.8, 1.0)
        wavfile.write(str(OUT / f"music_gopher_v{v}_work.wav"), SR, (w / peak * 0.8 * 32767).astype(np.int16))
        wavfile.write(str(OUT / f"music_gopher_v{v}_tune.wav"), SR, (t / peak * 0.8 * 32767).astype(np.int16))
        fast = np.stack([resample(full[:, c], int(len(full) / FLEE_SPEED)) for c in (0, 1)], 1)
        save(OUT / f"music_gopher_v{v}_flee.wav", fast, 0.8)
        print(f"v{v}", round(len(full) / SR, 1), "s")
    page()
    print(PAGE)
