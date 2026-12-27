"""
Diamondback music: "Wiregrass Creep" (original tune), a sneaky, laid-back swung groove in a minor key.
Creeping bass, finger snaps on 2 and 4, a soft shaker (a nod to the rattle), muted guitar chops,
a slinky whistled tune with banjo answers. Seamless loop, the sections move through keys:

  intro (4 bars)  bass, snaps, shaker: sneaking in
  A     (8)       the tune (whistle) over the groove                      home key
  A'    (8)       the tune again, banjo answering                         home key
  B     (8)       up a 4th, banjo takes the tune                          new key, brighter
  C     (8)       tension: soft pad and bells, sparse bass                another key
  A''   (8)       everyone, then a turnaround back into the loop          home key

Three versions to compare (VERSIONS below):
  out/music_diamondback_v1.wav   medium, E minor
  out/music_diamondback_v2.wav   slower and darker, D minor, bells instead of whistle
  out/music_diamondback_v3.wav   quicker and brighter, G minor, more banjo

"Wiregrass Creep, long" (v4-v6): a longer loop (64 bars, about 3 minutes) that's sneakier and creepier:
  (no intro, so the loop never sounds like a restart) A 8, A' 8 (the tune with chromatic slips, banjo answers),
  CREEP 8 (half time: sliding bass, theremin, vibes, tritone chords),
  B 8 (up a 4th, banjo), C 8 (tension, another key, vibes and a soft kick), breakdown 4 (bass, rattle shaker, theremin),
  A'' 8 UP A HALF STEP (key change), CREEP' 8 (in the new key, theremin takes the tune),
  turnaround 4 (chords slide down chromatically back home into the loop).
  out/music_diamondback_v4.wav   92 bpm, E minor, whistle + theremin
  out/music_diamondback_v5.wav   84 bpm, darker: more theremin and vibes, less banjo
  out/music_diamondback_v6.wav   96 bpm, slinkier: more sliding bass and banjo twang
  out/music_diamondback.wav      the chosen one (CHOSEN)
Listening page: preview/diamondback_music.html
Run:  python Tools/audio/make_diamondback_music.py
"""
from pathlib import Path

import numpy as np

import synth
from synth import RNG, SR, bandpass, render_song, save

HERE = Path(__file__).parent
OUT = HERE / "out"
CHOSEN = 5

VERSIONS = {
    1: dict(bpm=92, root=40, lead="whistle", banjo=0.5, label="medium, E minor, whistle lead"),
    2: dict(bpm=80, root=38, lead="bell", banjo=0.35, label="slower and darker, D minor, bells"),
    3: dict(bpm=104, root=43, lead="whistle", banjo=0.8, label="quicker and brighter, G minor, more banjo"),
    4: dict(bpm=92, root=40, lead="whistle", banjo=0.5, creep=0.8, slide=0.9, long=True,
            label="LONG: 92 bpm, E minor, whistle + theremin, key change up a half step"),
    5: dict(bpm=84, root=40, lead="whistle", banjo=0.3, creep=1.0, slide=0.8, long=True,
            label="LONG: 84 bpm, darker, more theremin and vibes, less banjo"),
    6: dict(bpm=96, root=40, lead="whistle", banjo=0.7, creep=0.7, slide=1.1, long=True,
            label="LONG: 96 bpm, slinkier, more sliding bass and banjo twang"),
}

NAMES = ["C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B"]
SW = 0.66          # swung eighth: the "and" lands two thirds into the beat


def name(midi):
    return NAMES[midi % 12] + str(midi // 12 - 1)


def snap(f, dur, vel=1.0):
    """Finger snap: a short, bright crack with a little body."""
    n = int(0.12 * SR)
    t = np.arange(n) / SR
    crack = bandpass(RNG.normal(0, 1, n), 1800, 7000) * np.exp(-t / 0.012)
    body = np.sin(2 * np.pi * 1400 * t) * np.exp(-t / 0.008) * 0.3
    return (crack + body) * vel * 0.25


def theremin(f, dur, vel=1.0):
    """Wobbly, eerie sine lead: slides up into each note from a half step below, wide slow vibrato."""
    n = int((dur + 0.4) * SR)
    t = np.arange(n) / SR
    glide = 2 ** (-np.exp(-t / 0.09) / 12)
    vib = 1 + 0.012 * np.sin(2 * np.pi * 5.8 * t) * np.clip((t - 0.12) / 0.3, 0, 1)
    ph = 2 * np.pi * np.cumsum(f * glide * vib) / SR
    y = np.sin(ph) + 0.15 * np.sin(2 * ph) + 0.05 * np.sin(3 * ph)
    return y * synth.env_adsr(n, 0.08, 0.5, 0.9, 0.25, dur) * vel * 0.28


def vibes(f, dur, vel=1.0):
    """Vibraphone: a bell with a slow shimmering tremolo."""
    y = synth.bell(f, dur, vel)
    t = np.arange(len(y)) / SR
    return y * (1 - 0.35 * (0.5 + 0.5 * np.sin(2 * np.pi * 5.5 * t)))


def kick(f, dur, vel=1.0):
    """Soft low thump (the pitch given is ignored)."""
    n = int(0.35 * SR)
    t = np.arange(n) / SR
    ph = 2 * np.pi * np.cumsum(45 + 70 * np.exp(-t / 0.03)) / SR
    return np.sin(ph) * np.exp(-t / 0.13) * vel * 0.55


def slidebass(f, dur, vel=1.0):
    """Round bass that slides up into each note from a whole step below (slinky)."""
    n = int((dur + 0.2) * SR)
    t = np.arange(n) / SR
    glide = 2 ** (-2 * np.exp(-t / 0.05) / 12)
    ph = np.cumsum(f * glide) / SR
    y = 2 * np.abs(2 * (ph % 1.0) - 1) - 1
    y = synth.lowpass(y, 900)
    return y * synth.env_adsr(n, 0.01, 0.4, 0.65, 0.08, dur) * vel * 0.45


synth.INSTRUMENTS["snap"] = snap            # registered here; the shared synth file is untouched
synth.INSTRUMENTS["theremin"] = theremin
synth.INSTRUMENTS["vibes"] = vibes
synth.INSTRUMENTS["kick"] = kick
synth.INSTRUMENTS["slidebass"] = slidebass

TYPES = {"m": [0, 3, 7], "M": [0, 4, 7], "7": [0, 4, 7, 10], "m7": [0, 3, 7, 10]}

# chords per bar as (offset from the key's root, type)
A_CHORDS = [(0, "m"), (0, "m"), (5, "m"), (0, "m"), (8, "M"), (7, "7"), (0, "m"), (7, "7")]
B_CHORDS = [(0, "m7"), (0, "m7"), (5, "m"), (0, "m7"), (3, "M"), (5, "m"), (7, "7"), (7, "7")]
C_CHORDS = [(0, "m"), (1, "M"), (0, "m"), (1, "M"), (8, "M"), (8, "M"), (7, "7"), (7, "7")]

# the tune: per bar, (beat, offset from root, length); None = rest bar. Minor pentatonic + the blue note.
TUNE = [
    [(1.0, 12, 0.4), (1 + SW, 15, 0.3), (2.0, 17, 0.4), (2 + SW, 18, 0.3), (3.0, 19, 0.9)],
    [(0 + SW, 17, 0.3), (1.0, 15, 0.5), (2.0, 12, 1.4)],
    [(1.0, 17, 0.4), (1 + SW, 20, 0.3), (2.0, 22, 0.4), (2 + SW, 23, 0.3), (3.0, 24, 0.9)],
    None,
    [(1.0, 20, 0.6), (2.0, 19, 0.4), (2 + SW, 17, 0.3), (3.0, 15, 0.9)],
    [(1.0, 19, 0.4), (1 + SW, 18, 0.3), (2.0, 17, 0.4), (3.0, 14, 0.9)],
    [(1.0, 22, 0.4), (1 + SW, 19, 0.3), (2.0, 17, 0.4), (2 + SW, 15, 0.3), (3.0, 12, 0.9)],
    None,
]
# the tune again with chromatic slips and a different ending (for A' in the long version)
TUNE2 = [
    [(1.0, 12, 0.4), (1 + SW, 15, 0.3), (2.0, 17, 0.4), (2 + SW, 18, 0.3), (3.0, 19, 0.6), (3 + SW, 18, 0.3)],
    [(0.0, 17, 0.3), (0 + SW, 16, 0.3), (1.0, 15, 0.5), (2.0, 12, 1.4)],
    [(1.0, 17, 0.4), (1 + SW, 20, 0.3), (2.0, 22, 0.4), (2 + SW, 23, 0.3), (3.0, 24, 0.5), (3 + SW, 25, 0.3)],
    [(0.0, 24, 1.5)],
    [(1.0, 20, 0.6), (2.0, 19, 0.4), (2 + SW, 18, 0.3), (3.0, 17, 0.9)],
    [(1.0, 19, 0.4), (1 + SW, 18, 0.3), (2.0, 17, 0.4), (3.0, 13, 0.9)],
    [(1.0, 22, 0.4), (1 + SW, 19, 0.3), (2.0, 18, 0.3), (2 + SW, 17, 0.3), (3.0, 15, 0.4), (3 + SW, 12, 0.3)],
    None,
]
# CREEP: a slow, chromatic, creepy line (half step rubs, the tritone, a chromatic slide down)
CREEP = [
    [(0.0, 12, 1.5), (2.0, 13, 1.5)],
    [(0.0, 12, 1.0), (1.5, 11, 0.5), (2.0, 10, 1.8)],
    [(0.0, 18, 1.8), (2.0, 17, 1.5)],
    [(0.0, 15, 3.5)],
    [(0.0, 19, 0.9), (1.0, 18, 0.9), (2.0, 17, 0.9), (3.0, 16, 0.9)],
    [(0.0, 15, 3.0)],
    [(0.0, 12, 1.0), (1 + SW, 13, 0.4), (2.0, 12, 1.5)],
    [(0.0, 11, 3.5)],
]
CREEP_CHORDS = [(0, "m"), (1, "m"), (0, "m"), (6, "7"), (8, "M"), (7, "7"), (0, "m"), (7, "7")]
# turnaround from the raised key back home: Fm, Db7, C7, B7 (in E minor terms: up a half step, then sliding down)
TURN_CHORDS = [(0, "m"), (8, "7"), (7, "7"), (6, "7")]

# banjo answers in the gaps (bars 4 and 8 of a section)
ANSWER = [(0.0, 19, 0.3), (0 + SW, 17, 0.3), (1.0, 15, 0.3), (1 + SW, 12, 0.3), (2.0, 10, 0.5), (3.0, 12, 0.8)]


def sec_notes(start_bar, key, bars, inst_events):
    """Shift a section's events into place: (beat in bar, offset, length, vel) per bar list."""
    out = []
    for b, evs in enumerate(bars):
        for beat, off, length, vel in evs:
            out.append(((start_bar + b) * 4 + beat, length, name(key + off), vel))
    return out


def bass_bar(ch, sparse=False):
    r, kind = ch
    third = 3 if kind in ("m", "m7") else 4
    if sparse:
        return [(0, r, 1.6, 0.8), (2 + SW, r + 7 - 12, 0.4, 0.55)]
    # creeping line: root, fifth, a step down, a chromatic step up into the next bar
    return [(0, r, 0.5, 0.9), (1.0, r + 7 - 12, 0.4, 0.6), (1 + SW, r + third, 0.3, 0.55),
            (2.0, r + 7 - 12, 0.5, 0.75), (3.0, r + 10 - 12, 0.4, 0.6), (3 + SW, r + 11 - 12, 0.3, 0.55)]


def chops_bar(ch):
    r, kind = ch
    tones = [r + 12 + i for i in TYPES[kind]]
    return [(1 + SW, t, 0.12, 0.5) for t in tones] + [(3 + SW, t, 0.12, 0.45) for t in tones]


def pad_bar(ch):
    r, kind = ch
    return [(0, r + 12 + i, 4.0, 0.35) for i in TYPES[kind]]


def song(v):
    p = VERSIONS[v]
    key = p["root"]
    bass, snaps, shake, chops, lead, banjo, pad, bell = [], [], [], [], [], [], [], []

    def groove(start, chords, sparse=False, with_chops=True):
        for b, ch in enumerate(chords):
            bar = start + b
            bass.extend(sec_notes(bar, key, [bass_bar(ch, sparse)], None))
            snaps.extend([(bar * 4 + 1, 0.1, "C4", 0.9), (bar * 4 + 3, 0.1, "C4", 0.9)])
            shake.extend([(bar * 4 + i + s, 0.05, "C4", 0.8 if s == 0 else 0.45)
                          for i in range(4) for s in (0, SW)])
            if with_chops:
                chops.extend(sec_notes(bar, key, [chops_bar(ch)], None))

    def tune(start, k, to, answer=None, vel=0.85):
        for b, bar in enumerate(TUNE):
            if bar:
                to.extend(sec_notes(start + b, k, [[(bt, o, ln, vel) for bt, o, ln in bar]], None))
            elif answer is not None:
                answer.extend(sec_notes(start + b, k - 12, [[(bt, o, ln, p["banjo"]) for bt, o, ln in ANSWER]], None))

    bar = 0
    groove(bar, A_CHORDS[:4], with_chops=False)                       # intro: just the groove
    bar += 4
    groove(bar, A_CHORDS)                                             # A
    tune(bar, key + 24, lead)
    bar += 8
    groove(bar, A_CHORDS)                                             # A' with banjo answers
    tune(bar, key + 24, lead, answer=banjo)
    bar += 8
    key_b = key + 5                                                   # B: up a 4th, banjo leads
    saved = key
    key = key_b
    groove(bar, B_CHORDS)
    tune(bar, key + 12, banjo, vel=p["banjo"] + 0.15)
    for b, ch in enumerate(B_CHORDS):
        pad.extend(sec_notes(bar + b, key, [pad_bar(ch)], None))
    bar += 8
    key = saved + 2                                                   # C: tension, another key, sparse
    groove(bar, C_CHORDS, sparse=True, with_chops=False)
    for b, ch in enumerate(C_CHORDS):
        pad.extend(sec_notes(bar + b, key, [pad_bar(ch)], None))
    tune(bar, key + 24, bell, vel=0.55)
    bar += 8
    key = saved                                                       # A'': everyone, home again
    groove(bar, A_CHORDS)
    tune(bar, key + 24, lead, answer=banjo)
    for b, ch in enumerate(A_CHORDS):
        pad.extend(sec_notes(bar + b, key, [pad_bar(ch)], None))
    bar += 8

    lead_inst = p["lead"]
    parts = [
        {"inst": "bass", "pan": 0.0, "gain": 1.0, "notes": bass},
        {"inst": "snap", "pan": 0.25, "gain": 0.9, "notes": snaps},
        {"inst": "shaker", "pan": -0.3, "gain": 0.7, "notes": shake},
        {"inst": "pluck", "pan": -0.2, "gain": 0.5, "notes": chops},
        {"inst": lead_inst, "pan": 0.1, "gain": 0.9 if lead_inst == "whistle" else 0.8, "notes": lead},
        {"inst": "banjo", "pan": 0.35, "gain": 0.8, "notes": banjo},
        {"inst": "pad", "pan": 0.0, "gain": 0.5, "notes": pad},
        {"inst": "bell", "pan": -0.15, "gain": 0.6, "notes": bell},
    ]
    return render_song(parts, p["bpm"], bar, reverb=0.22), bar


def song_long(v):
    """The longer, creepier arrangement (v4-v6)."""
    p = VERSIONS[v]
    home = p["root"]
    P = {k: [] for k in ("bass", "slide", "snaps", "shake", "chops", "lead", "banjo", "pad", "bell",
                         "ther", "vibes", "kick")}

    def add(part, start, key, bars):
        P[part].extend(sec_notes(start, key, bars, None))

    def groove(start, key, chords, sparse=False, with_chops=True, snaps=True):
        for b, ch in enumerate(chords):
            bar = start + b
            add("bass", bar, key, [bass_bar(ch, sparse)])
            if snaps:
                P["snaps"].extend([(bar * 4 + 1, 0.1, "C4", 0.9), (bar * 4 + 3, 0.1, "C4", 0.9)])
            P["shake"].extend([(bar * 4 + i + s, 0.05, "C4", 0.8 if s == 0 else 0.45) for i in range(4) for s in (0, SW)])
            if with_chops:
                add("chops", bar, key, [chops_bar(ch)])

    def creep(start, key, lead_to, lead_key):
        """Half time: kick on 1 and the 'and' of 2, one snap on 3, sliding bass, vibes, a creepy line."""
        for b, (r, kind) in enumerate(CREEP_CHORDS):
            bar = start + b
            sl = p["slide"]
            add("slide", bar, key, [[(0, r, 1.2, 0.9 * sl), (1 + SW, r + 7 - 12, 0.35, 0.6 * sl),
                                     (2.0, r, 0.8, 0.8 * sl), (3 + SW, r - 1, 0.3, 0.6 * sl)]])
            P["kick"].extend([(bar * 4, 0.2, "C2", 0.9), (bar * 4 + 1 + SW, 0.2, "C2", 0.5)])
            P["snaps"].append((bar * 4 + 2, 0.1, "C4", 1.0))
            P["shake"].extend([(bar * 4 + i * 0.5, 0.05, "C4", 0.5) for i in range(8)])
            tones = [r + 12 + i for i in TYPES[kind]]
            add("vibes", bar, key, [[(0.0, tones[0], 1.0, 0.45 * p["creep"]), (1.0, tones[2], 1.0, 0.35 * p["creep"]),
                                     (2 + SW, tones[1], 1.0, 0.35 * p["creep"])]])
            add("pad", bar, key, [pad_bar((r, kind))])
        for b, bar in enumerate(CREEP):
            add(lead_to, start + b, lead_key, [[(bt, o, ln, 0.85 * p["creep"]) for bt, o, ln in bar]])

    def tune(start, key, to, notes=TUNE, answer=False, vel=0.85, banjo_key=None):
        for b, bar in enumerate(notes):
            if bar:
                add(to, start + b, key, [[(bt, o, ln, vel) for bt, o, ln in bar]])
            elif answer:
                add("banjo", start + b, (banjo_key if banjo_key is not None else key - 12),
                    [[(bt, o, ln, p["banjo"]) for bt, o, ln in ANSWER]])

    bar = 0          # no intro: the turnaround at the end slides straight back into A, so the loop never restarts
    groove(bar, home, A_CHORDS); tune(bar, home + 24, "lead"); bar += 8                       # A
    groove(bar, home, A_CHORDS); tune(bar, home + 24, "lead", TUNE2, answer=True); bar += 8    # A'
    creep(bar, home, "ther", home + 12); bar += 8                                             # CREEP
    kb = home + 5                                                                             # B: up a 4th
    groove(bar, kb, B_CHORDS); tune(bar, kb + 12, "banjo", vel=p["banjo"] + 0.15)
    for b, ch in enumerate(B_CHORDS):
        add("pad", bar + b, kb, [pad_bar(ch)])
    bar += 8
    kc = home + 2                                                                             # C: tension
    groove(bar, kc, C_CHORDS, sparse=True, with_chops=True)                                  # fuller, so it never feels like a gap
    for b, (r, kind) in enumerate(C_CHORDS):
        add("pad", bar + b, kc, [pad_bar((r, kind))])
        tones = [r + 12 + i for i in TYPES[kind]]
        add("vibes", bar + b, kc, [[(0.0, tones[0], 0.9, 0.35), (1 + SW, tones[2], 0.9, 0.3), (3.0, tones[1], 0.9, 0.3)]])
        P["kick"].extend([((bar + b) * 4, 0.2, "C2", 0.6)])
    tune(bar, kc + 24, "bell", vel=0.65); bar += 8
    for b in range(4):                                                                        # breakdown
        add("bass", bar + b, home, [bass_bar(A_CHORDS[b], sparse=True)])
        P["shake"].extend([(bar * 4 + b * 4 + i * 0.25, 0.05, "C4", 0.25 + 0.5 * i / 16) for i in range(16)])
    add("ther", bar, home, [[(0.0, 19, 3.5, 0.6)], [(0.0, 18, 3.5, 0.6)], [(0.0, 17, 3.5, 0.6)], [(0.0, 11, 3.5, 0.65)]])
    bar += 4
    ku = home + 1                                                                             # A'': key change up a half step
    groove(bar, ku, A_CHORDS); tune(bar, ku + 24, "lead", answer=True)
    for b, ch in enumerate(A_CHORDS):
        add("pad", bar + b, ku, [pad_bar(ch)])
    bar += 8
    creep(bar, ku, "ther", ku + 12)                                                           # CREEP' in the new key
    tune(bar, ku + 12, "banjo", TUNE2, vel=p["banjo"] * 0.6)                                  # banjo shadows the tune, quietly
    bar += 8
    groove(bar, ku, TURN_CHORDS)                                                              # turnaround, sliding home
    add("ther", bar, ku, [[(0.0, 12, 1.8, 0.5), (2.0, 11, 1.8, 0.5)], [(0.0, 20, 3.5, 0.5)],
                          [(0.0, 19, 3.5, 0.5)], [(0.0, 18, 1.5, 0.55), (2.0, 17, 1.5, 0.55)]])
    bar += 4

    lead_inst = p["lead"]
    parts = [
        {"inst": "bass", "pan": 0.0, "gain": 1.0, "notes": P["bass"]},
        {"inst": "slidebass", "pan": 0.0, "gain": 1.0, "notes": P["slide"]},
        {"inst": "kick", "pan": 0.0, "gain": 0.8, "notes": P["kick"]},
        {"inst": "snap", "pan": 0.25, "gain": 0.9, "notes": P["snaps"]},
        {"inst": "shaker", "pan": -0.3, "gain": 0.7, "notes": P["shake"]},
        {"inst": "pluck", "pan": -0.2, "gain": 0.5, "notes": P["chops"]},
        {"inst": lead_inst, "pan": 0.1, "gain": 0.9, "notes": P["lead"]},
        {"inst": "banjo", "pan": 0.35, "gain": 0.8, "notes": P["banjo"]},
        {"inst": "pad", "pan": 0.0, "gain": 0.5, "notes": P["pad"]},
        {"inst": "bell", "pan": -0.15, "gain": 0.6, "notes": P["bell"]},
        {"inst": "theremin", "pan": -0.1, "gain": 0.85, "notes": P["ther"]},
        {"inst": "vibes", "pan": 0.3, "gain": 0.5, "notes": P["vibes"]},
    ]
    return render_song(parts, p["bpm"], bar, reverb=0.25), bar


def page():
    rows = "".join(
        f'<tr><th>v{v}</th><td>{"(in game) " if v == CHOSEN else ""}{p["label"]}<br>'
        f'<audio controls loop preload="none" src="../out/music_diamondback_v{v}.wav"></audio></td></tr>'
        for v, p in VERSIONS.items())
    (HERE / "preview" / "diamondback_music.html").write_text(f"""<!DOCTYPE html><html><head><meta charset="utf-8">
<title>Diamondback music</title><style>body{{font-family:sans-serif;background:#1e120c;color:#f3d47a;padding:16px}}
td,th{{border:1px solid #5c3522;padding:10px}}table{{border-collapse:collapse}}audio{{width:420px;margin-top:6px}}</style></head>
<body><h2>Diamondback music: "Wiregrass Creep"</h2>
<p>Each loops. v1-v3: intro, A, A (banjo answers), B (new key, banjo lead), C (tension, another key), A (everyone).<br>
v4-v6 (LONG, about 3 minutes, no intro so it never restarts): A, A (with chromatic slips), CREEP (half time, sliding bass, theremin), B, C,
breakdown, A up a half step (key change), CREEP in the new key, turnaround sliding home.</p>
<table>{rows}</table></body></html>""", encoding="utf-8")


if __name__ == "__main__":
    for v in VERSIONS:
        mix, bars = song_long(v) if VERSIONS[v].get("long") else song(v)
        save(OUT / f"music_diamondback_v{v}.wav", mix, 0.8)
        if v == CHOSEN:
            save(OUT / "music_diamondback.wav", mix, 0.8)
        print(f"v{v}: {bars} bars, {len(mix) / SR:.0f} s")
    page()
