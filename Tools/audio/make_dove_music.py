"""
Dove Hunt music: "Sunflower Field" (original tune), a light, easy 3/4 lilt in C major, 84 bpm.
Whistled tune, fingerpicked pluck, soft pad, bass on the downbeat; the B part turns to A minor
with a soft bell answering. 24 bars, seamless loop. Meant to sit quietly over the field ambience.

  music_dovehunt.wav       "Sunflower Field", 2:30 long and timed to the clock (not a loop): dark
                           intro at predawn, the tune, A-minor part, fuller tune, a bridge that
                           climbs to its apex around 1:57, and a final chord as the clock hits 0:00
  music_quailhunt.wav      "Gone Away" (below): Jeff loved it but it's too energetic for Dove Hunt,
                           so it's saved for the Quail Hunt game

"Gone Away" (original tune): a jaunty English fox-hunt gallop in 6/8,
played Piney Woods style: hunting horn call, banjo rolls, whistled tune. D major, 116 bpm
(dotted quarter), 34 bars. Seamless loop. Meant to sit quietly over the field ambience.

  music_quailhunt.wav      the loop: horn call, A (whistle), A (whistle + banjo lead),
                           B (horn and whistle trade phrases), A
  dh_sting_start.wav       "Tally-ho!": the horn call alone, for the start of a round
  dh_sting_bag.wav         short horn flourish when the bag is full
  dh_demo_music_mix.wav    40 s of the loop mixed low over the ambience, to judge the balance

The horn only plays the notes a valveless hunting horn can (D4 A4 D5 F#5 A5).
Run:  python Tools/audio/make_dove_music.py
"""
from pathlib import Path

import numpy as np

import synth
from synth import SR, env_adsr, lowpass, render_song, save
from make_music import CHORD_TONES

OUT = Path(__file__).parent / "out"
EIGHTHS_PER_BAR = 6
BPM = 116 * 3                      # renderer counts eighth notes: 116 dotted quarters a minute


def horn(f, dur, vel=1.0):
    """Soft hunting horn: brassy harmonics that bloom brighter just after the attack."""
    n = int((dur + 0.3) * SR)
    t = np.arange(n) / SR
    vib = 1 + 0.003 * np.sin(2 * np.pi * 5 * t) * np.clip((t - 0.15) / 0.2, 0, 1)
    ph = 2 * np.pi * np.cumsum(f * vib) / SR
    brass = sum(np.sin(k * ph) / k ** 1.1 for k in range(1, 11))
    bloom = np.clip(t / 0.06, 0, 1)                                  # dark at first, then opens up
    y = lowpass(brass, 700) * (1 - bloom) + lowpass(brass, 2600) * bloom
    y *= env_adsr(n, 0.025, 0.25, 0.8, 0.09, dur)
    return y * vel * 0.22


synth.INSTRUMENTS["horn"] = horn    # registered here; the shared synth file is untouched


def melody(bars, start_bar=0, vel=0.9):
    """bars: list of bars, each a list of (note or None, eighths). Returns note events."""
    events, beat = [], start_bar * EIGHTHS_PER_BAR
    for bar in bars:
        for note, length in bar:
            if note:
                events.append((beat, length * 0.95, note, vel))
            beat += length
    return events


def banjo_roll(chords, start_bar=0, vel=0.55):
    pattern = [0, 2, 3, 1, 2, 3]                                     # one note per eighth
    ev = []
    for b, ch in enumerate(chords, start_bar):
        tones = CHORD_TONES[ch][1]
        for i, idx in enumerate(pattern):
            accent = 1.0 if i in (0, 3) else 0.75                    # the 6/8 gallop: ONE two three FOUR five six
            ev.append((b * 6 + i, 1.5, tones[idx], vel * accent))
    return ev


def gallop_bass(chords, start_bar=0):
    ev = []
    for b, ch in enumerate(chords, start_bar):
        root = CHORD_TONES[ch][0]
        fifth = CHORD_TONES[ch][1][1]
        fifth = fifth[:-1] + str(int(fifth[-1]) - 1)
        ev += [(b * 6, 2.5, root, 0.85), (b * 6 + 3, 2.5, fifth, 0.7)]
    return ev


def pads(chords, start_bar=0, vel=0.45):
    return [(b * 6, 6, CHORD_TONES[ch][1][1:], vel) for b, ch in enumerate(chords, start_bar)]


def shaker(bars):
    return [(b * 6 + i, 0.5, "C4", 0.9 if i in (0, 3) else 0.45) for b in range(bars) for i in range(6)]


# ---------------- the tune ----------------
HORN_CALL = [                                                     # "gone away": repeated notes, leap up
    [("A4", 1), ("D5", 1), ("D5", 1), ("D5", 1), ("F#5", 1), ("D5", 1)],
    [("A5", 4), (None, 2)],
]
CALL_CHORDS = ["D", "D"]

A_TUNE = [
    [("F#5", 2), ("E5", 1), ("D5", 2), ("A4", 1)],
    [("D5", 2), ("F#5", 1), ("A5", 3)],
    [("G5", 2), ("F#5", 1), ("E5", 2), ("D5", 1)],
    [("E5", 3), ("A4", 3)],
    [("F#5", 2), ("E5", 1), ("D5", 2), ("A4", 1)],
    [("B4", 2), ("D5", 1), ("G5", 2), ("F#5", 1)],
    [("E5", 1), ("F#5", 1), ("G5", 1), ("F#5", 2), ("E5", 1)],
    [("D5", 3), (None, 3)],
]
A_CHORDS = ["D", "D", "G", "A", "D", "G", "A", "D"]

B_HORN = [                                                        # horn phrases (bars 1-2 and 5-6 of B)
    [("F#5", 2), ("F#5", 1), ("F#5", 2), ("A5", 1)],
    [("D5", 3), (None, 3)],
    None, None,
    [("A4", 1), ("D5", 1), ("F#5", 1), ("A5", 2), ("F#5", 1)],
    [("D5", 3), (None, 3)],
    None, None,
]
B_WHISTLE = [                                                     # whistle answers (bars 3-4 and 7-8)
    None, None,
    [("G5", 1), ("F#5", 1), ("E5", 1), ("D5", 1), ("E5", 1), ("F#5", 1)],
    [("E5", 3), ("C#5", 3)],
    None, None,
    [("E5", 2), ("G5", 1), ("F#5", 2), ("E5", 1)],
    [("D5", 3), (None, 3)],
]
B_CHORDS = ["Bm", "Bm", "G", "A", "D", "G", "A", "D"]


def phrase(bars_or_none, start_bar):
    ev = []
    for k, bar in enumerate(bars_or_none):
        if bar:
            ev += melody([bar], start_bar + k)
    return ev


def song():
    # form: call (0-1) | A (2-9) | A again, banjo leads (10-17) | B (18-25) | A (26-33)
    chords = CALL_CHORDS + A_CHORDS + A_CHORDS + B_CHORDS + A_CHORDS
    bars = len(chords)
    whistle = melody(A_TUNE, 2) + melody(A_TUNE, 10, vel=0.6) + phrase(B_WHISTLE, 18) + melody(A_TUNE, 26)
    banjo_lead = melody(A_TUNE, 10, vel=0.75)                     # banjo plays the tune the second time
    horn_part = melody(HORN_CALL, 0) + phrase(B_HORN, 18) + melody([[("D5", 3), ("A4", 3)]], 33, vel=0.5)
    roll = banjo_roll(chords[:10]) + banjo_roll(chords[18:], 18)  # rolls step back while banjo leads
    return render_song([
        {"inst": "horn", "pan": 0.25, "gain": 1.0, "notes": horn_part},
        {"inst": "whistle", "pan": -0.1, "gain": 1.0, "notes": whistle},
        {"inst": "banjo", "pan": -0.35, "gain": 0.75, "notes": roll + banjo_lead},
        {"inst": "bass", "pan": 0.0, "gain": 0.8, "notes": gallop_bass(chords)},
        {"inst": "pad", "pan": 0.2, "gain": 0.45, "notes": pads(chords)},
        {"inst": "shaker", "pan": 0.4, "gain": 0.7, "notes": shaker(bars)},
    ], bpm=BPM, bars=bars, beats_per_bar=EIGHTHS_PER_BAR, reverb=0.3)


def sting_start():
    return render_song([
        {"inst": "horn", "pan": 0.0, "gain": 1.0, "notes": melody(HORN_CALL)},
    ], bpm=BPM, bars=3, beats_per_bar=EIGHTHS_PER_BAR, reverb=0.35, loop=False)


def sting_bag():
    flourish = [[("A4", 1), ("D5", 1), ("F#5", 1), ("A5", 1), ("F#5", 1), ("A5", 1)],
                [("D5", 1), ("F#5", 1), ("A5", 4)]]
    return render_song([
        {"inst": "horn", "pan": 0.0, "gain": 1.0, "notes": melody(flourish)},
        {"inst": "banjo", "pan": -0.3, "gain": 0.6, "notes": banjo_roll(["D", "D"])},
        {"inst": "bass", "pan": 0.0, "gain": 0.7, "notes": [(6, 6, "D2", 0.8)]},
    ], bpm=BPM, bars=3, beats_per_bar=EIGHTHS_PER_BAR, reverb=0.35, loop=False)


# ---------------- Sunflower Field (Dove Hunt) ----------------
SF_TONES = dict(CHORD_TONES)
SF_TONES.update({"F": ("F2", ["F3", "C4", "F4", "A4"]), "Dm": ("D2", ["D3", "A3", "D4", "F4"])})

SF_A1 = [
    [("E5", 2), ("D5", 1)], [("C5", 2), ("G4", 1)], [("A4", 1), ("C5", 1), ("E5", 1)], [("D5", 3)],
    [("E5", 2), ("G5", 1)], [("F5", 2), ("E5", 1)], [("D5", 1), ("C5", 1), ("D5", 1)], [("E5", 3)],
]
SF_A1_CHORDS = ["C", "C", "Am", "G", "C", "F", "G", "C"]
SF_A2 = [
    [("E5", 2), ("D5", 1)], [("C5", 2), ("G4", 1)], [("A4", 1), ("C5", 1), ("F5", 1)], [("E5", 2), ("D5", 1)],
    [("C5", 1), ("D5", 1), ("E5", 1)], [("D5", 1.5), ("B4", 0.5), ("G4", 1)], [("C5", 3)], [(None, 3)],
]
SF_A2_CHORDS = ["C", "C", "F", "C", "F", "G", "C", "C"]
SF_B = [
    [("A5", 2), ("G5", 1)], [("E5", 3)], [("F5", 2), ("E5", 1)], [("C5", 3)],
    [("D5", 1), ("E5", 1), ("F5", 1)], [("G5", 2), ("E5", 1)], [("D5", 3)], [(None, 3)],
]
SF_B_CHORDS = ["Am", "Em", "F", "C", "Dm", "C", "G", "G"]


def sf_melody(bars, start_bar, vel=0.85):
    ev, beat = [], start_bar * 3
    for bar in bars:
        for note, length in bar:
            if note:
                ev.append((beat, length * 0.95, note, vel))
            beat += length
    return ev


def sunflower_field():
    chords = SF_A1_CHORDS + SF_A2_CHORDS + SF_B_CHORDS
    pick = []
    for b, ch in enumerate(chords):
        tones = SF_TONES[ch][1]
        for i, idx in enumerate([0, 2, 3, 2, 1, 2]):               # gentle fingerpicking, one note per eighth
            pick.append((b * 3 + i * 0.5, 1.0, tones[idx], 0.5 if i == 0 else 0.35))
    bass = [(b * 3, 2.6, SF_TONES[ch][0], 0.7) for b, ch in enumerate(chords)]
    pad = [(b * 3, 3, SF_TONES[ch][1][1:], 0.4) for b, ch in enumerate(chords)]
    # in the B part a soft bell answers each melody phrase with a chord tone
    bell = [(b * 3 + 2, 1.5, SF_TONES[ch][1][3], 0.35) for b, ch in enumerate(SF_B_CHORDS, 16) if b % 2 == 1]
    tune = sf_melody(SF_A1, 0) + sf_melody(SF_A2, 8) + sf_melody(SF_B, 16, vel=0.75)
    return render_song([
        {"inst": "whistle", "pan": -0.05, "gain": 0.9, "notes": tune},
        {"inst": "pluck", "pan": -0.3, "gain": 0.8, "notes": pick},
        {"inst": "bass", "pan": 0.0, "gain": 0.6, "notes": bass},
        {"inst": "pad", "pan": 0.25, "gain": 0.5, "notes": pad},
        {"inst": "bell", "pan": 0.35, "gain": 0.6, "notes": bell},
    ], bpm=84, bars=len(chords), beats_per_bar=3, reverb=0.35)


# ---------------- Sunflower Field, timed to the 2:30 clock ----------------
# 84 bpm in 3/4: one bar = 60/84*3 s, so 70 bars = 150.0 s exactly. It follows the sunrise:
# dark intro, tune, A-minor part, fuller tune, bridge up to the apex, ending as the clock hits 0:00.
CLOCK_SECONDS = 150          # must match DoveHuntScoreManager.clockSeconds
SF_BPM = 84
SF_INTRO_CHORDS = ["Am", "F", "C", "G", "Am", "F", "G", "G"]
SF_BRIDGE = [
    [("F5", 1), ("A5", 1), ("C6", 1)], [("B5", 2), ("G5", 1)], [("E5", 1), ("G5", 1), ("B5", 1)], [("A5", 3)],
    [("A5", 1), ("G5", 1), ("F5", 1)], [("G5", 1), ("A5", 1), ("B5", 1)], [("C6", 3)],                # apex
    [("C6", 1), ("B5", 1), ("G5", 1)], [("A5", 2), ("E5", 1)], [("F5", 2), ("A5", 1)],
    [("D5", 1), ("F5", 1), ("A5", 1)], [("G5", 3)], [("F5", 1), ("E5", 1), ("D5", 1)], [("D5", 2), (None, 1)],
]
SF_BRIDGE_CHORDS = ["F", "G", "Em", "Am", "F", "G", "C", "C", "Am", "F", "Dm", "G", "G", "G"]
SF_END = [
    [("E5", 2), ("D5", 1)], [("C5", 2), ("G4", 1)], [("A4", 1), ("C5", 1), ("F5", 1)], [("E5", 2), ("D5", 1)],
    [("C5", 1), ("D5", 1), ("E5", 1)], [("D5", 1.5), ("B4", 0.5), ("G4", 1)], [("C5", 6)], [],
]
SF_END_CHORDS = ["C", "C", "F", "C", "F", "G", "C", "C"]


def sunflower_timed():
    A = SF_A1_CHORDS + SF_A2_CHORDS
    sections = [("intro", SF_INTRO_CHORDS), ("A", A), ("B", SF_B_CHORDS), ("A2", A),
                ("bridge", SF_BRIDGE_CHORDS), ("end", SF_END_CHORDS)]
    chords, starts = [], {}
    for name, ch in sections:
        starts[name] = len(chords)
        chords += ch
    assert len(chords) * 3 * 60 / SF_BPM == CLOCK_SECONDS, len(chords)

    tune = (sf_melody(SF_A1 + SF_A2, starts["A"], vel=0.7)
            + sf_melody(SF_B, starts["B"], vel=0.7)
            + sf_melody(SF_A1 + SF_A2, starts["A2"], vel=0.85)
            + sf_melody(SF_BRIDGE, starts["bridge"], vel=0.95)
            + sf_melody(SF_END, starts["end"], vel=0.8))

    pick, bass, pad, banjo, bell = [], [], [], [], []
    for b, ch in enumerate(chords):
        tones = SF_TONES[ch][1]
        if b < starts["A"]:                                        # intro: one soft note per beat, sparse
            pick += [(b * 3 + k, 1.5, tones[k + 1], 0.3) for k in range(3) if (b + k) % 2 == 0]
            if b >= 4:
                bass.append((b * 3, 2.6, SF_TONES[ch][0], 0.5))
            if b % 2 == 1:                                         # last stars: faint high bells
                bell.append((b * 3 + 1, 2, tones[3][:-1] + str(int(tones[3][-1]) + 1), 0.2))
        elif b < len(chords) - 1:
            vel = 0.5 if b >= starts["bridge"] else 0.4
            pick += [(b * 3 + i * 0.5, 1.0, tones[idx], vel if i == 0 else vel * 0.7)
                     for i, idx in enumerate([0, 2, 3, 2, 1, 2])]
            bass.append((b * 3, 2.6, SF_TONES[ch][0], 0.7))
        pad.append((b * 3, 3, tones[1:], 0.35 if b < starts["A"] else 0.45))
        if starts["A2"] <= b < starts["end"]:                      # fuller: banjo counter-line
            banjo += [(b * 3 + 1.5, 1.2, tones[3], 0.35), (b * 3 + 2.5, 0.8, tones[2], 0.3)]
        if starts["B"] <= b < starts["A2"] and b % 2 == 1:         # bell answers in the A-minor part
            bell.append((b * 3 + 2, 1.5, tones[3], 0.35))
        if starts["bridge"] <= b < starts["end"] and b % 2 == 0:   # bells sparkle through the bridge
            bell.append((b * 3, 2, tones[3][:-1] + str(int(tones[3][-1]) + 1), 0.3))
    last = len(chords) - 2                                          # final chord rings as the clock ends
    pick += [(last * 3 + i * 0.25, 5, t, 0.5) for i, t in enumerate(SF_TONES["C"][1])]
    bell.append((last * 3, 6, "C6", 0.35))
    bass.append((last * 3, 6, "C2", 0.7))

    return render_song([
        {"inst": "whistle", "pan": -0.05, "gain": 0.9, "notes": tune},
        {"inst": "pluck", "pan": -0.3, "gain": 0.8, "notes": pick},
        {"inst": "bass", "pan": 0.0, "gain": 0.6, "notes": bass},
        {"inst": "pad", "pan": 0.25, "gain": 0.5, "notes": pad},
        {"inst": "banjo", "pan": 0.35, "gain": 0.6, "notes": banjo},
        {"inst": "bell", "pan": 0.3, "gain": 0.6, "notes": bell},
    ], bpm=SF_BPM, bars=len(chords), beats_per_bar=3, reverb=0.35, loop=False)


if __name__ == "__main__":
    save(OUT / "music_quailhunt.wav", song(), 0.8)
    music = sunflower_timed()
    save(OUT / "music_dovehunt.wav", music, 0.8)
    save(OUT / "dh_sting_start.wav", sting_start(), 0.8)
    save(OUT / "dh_sting_bag.wav", sting_bag(), 0.8)
    print("length", round(len(music) / SR, 1), "s")

    from scipy.io import wavfile
    sr, amb = wavfile.read(OUT / "dh_ambience.wav")
    amb = amb[: len(music)].astype(float) / 32767
    m = music / np.abs(music).max()
    m = m[: len(amb)]
    save(OUT / "dh_demo_music_mix.wav", amb * 1.0 + m * 0.35, 0.85)
    print("Saved Dove Hunt music to", OUT)
