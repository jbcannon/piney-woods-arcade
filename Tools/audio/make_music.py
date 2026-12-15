"""
Piney Woods Arcade music (original tunes, warm 16-bit style). Seamless loops.
  music_menu.wav         "Longleaf Morning": light folksy tune, G major, 96 bpm
  music_menu_forest.wav  same tune on banjo + whistling, with wind in the pines and longleaf birds
  music_turtledrift.wav  "Blackwater Drift": dreamy underwater tune, D major, 80 bpm,
                         A + B + bridge (24 bars, 72 s), muffled + warbly like it is heard underwater
Run:  python Tools/audio/make_music.py
"""
from pathlib import Path

import forest
from synth import render_song, save, underwater

OUT = Path(__file__).parent / "out"
OUT.mkdir(exist_ok=True)

CHORD_TONES = {
    # name: (bass root, arpeggio notes low->high)
    "G": ("G2", ["G3", "D4", "G4", "B4"]),
    "D": ("D2", ["D3", "A3", "D4", "F#4"]),
    "Em": ("E2", ["E3", "B3", "E4", "G4"]),
    "C": ("C3", ["C3", "G3", "C4", "E4"]),
    "Bm": ("B1", ["B2", "F#3", "B3", "D4"]),
    "Am": ("A1", ["A2", "E3", "A3", "C4"]),
    "Dmaj7": ("D2", ["D3", "A3", "C#4", "F#4"]),
    "Gmaj7": ("G2", ["G3", "D4", "F#4", "B4"]),
    "Bm7": ("B1", ["B2", "F#3", "A3", "D4"]),
    "A": ("A1", ["A2", "E3", "A3", "C#4"]),
    "A7": ("A1", ["A2", "E3", "G3", "C#4"]),
    "Em7": ("E2", ["E3", "B3", "D4", "G4"]),
    "F#m7": ("F#2", ["F#3", "C#4", "E4", "A4"]),
    "Cmaj7": ("C2", ["C3", "G3", "B3", "E4"]),
}


def melody(bars, octave=0):
    """bars: list of bars, each a list of (note or None for rest, beats). Returns note events."""
    events, beat = [], 0.0
    for bar in bars:
        for note, length in bar:
            if note:
                events.append((beat, length, note[:-1] + str(int(note[-1]) + octave), 0.9))
            beat += length
    return events


def arpeggio(chords, pattern, step=0.5, vel=0.55, first_bar=0):
    """Plays chord tones by index pattern, one note per step."""
    events = []
    for b, ch in enumerate(chords, first_bar):
        tones = CHORD_TONES[ch][1]
        for i, idx in enumerate(pattern):
            events.append((b * 4 + i * step, step * 1.6, tones[idx], vel * (1.0 if i % 2 == 0 else 0.8)))
    return events


def bassline(chords, rhythm=((0, 2), (2, 2)), first_bar=0):
    events = []
    for b, ch in enumerate(chords, first_bar):
        root = CHORD_TONES[ch][0]
        for start, length in rhythm:
            events.append((b * 4 + start, length * 0.9, root, 0.8))
    return events


def pads(chords, vel=0.6):
    return [(b * 4, 4, CHORD_TONES[ch][1][1:], vel) for b, ch in enumerate(chords)]


# ---------------- Longleaf Morning (menu) ----------------
MENU_CHORDS = ["G", "D", "Em", "C", "G", "D", "C", "D",
               "Em", "C", "G", "D", "Em", "C", "Am", "D"]
MENU_MELODY = [
    [("G4", 1), ("B4", 1), ("D5", 1.5), ("B4", 0.5)],
    [("A4", 2), ("F#4", 1), ("A4", 1)],
    [("B4", 1.5), ("A4", 0.5), ("G4", 1), ("E4", 1)],
    [("G4", 3), (None, 1)],
    [("G4", 1), ("B4", 1), ("D5", 1), ("G5", 1)],
    [("F#5", 1.5), ("E5", 0.5), ("D5", 2)],
    [("E5", 1), ("D5", 1), ("C5", 1), ("B4", 1)],
    [("A4", 3), (None, 1)],
    [("B4", 1), ("E5", 1), ("G5", 1.5), ("F#5", 0.5)],
    [("E5", 2), ("C5", 1), ("E5", 1)],
    [("D5", 1.5), ("B4", 0.5), ("G4", 1), ("B4", 1)],
    [("A4", 1), ("D5", 1), ("F#5", 2)],
    [("G5", 1.5), ("F#5", 0.5), ("E5", 1), ("B4", 1)],
    [("C5", 1), ("E5", 1), ("G5", 2)],
    [("E5", 1), ("C5", 1), ("A4", 1), ("C5", 1)],
    [("D5", 2), ("F#4", 1), ("A4", 1)],
]


def menu_song():
    return render_song([
        {"inst": "pluck", "pan": -0.3, "gain": 0.9, "notes": arpeggio(MENU_CHORDS, [0, 1, 2, 3, 2, 1, 2, 1])},
        {"inst": "bass", "pan": 0.0, "gain": 0.8, "notes": bassline(MENU_CHORDS)},
        {"inst": "pad", "pan": 0.2, "gain": 0.8, "notes": pads(MENU_CHORDS)},
        {"inst": "flute", "pan": 0.15, "gain": 1.0, "notes": melody(MENU_MELODY)},
        {"inst": "shaker", "pan": 0.4, "gain": 1.0,
         "notes": [(b * 0.5, 0.1, "C4", 0.6 if b % 2 else 1.0) for b in range(16 * 8)]},
    ], bpm=96, bars=16, reverb=0.28)


def menu_forest_song():
    """Same tune, more 'piney woods': banjo rolls, whistled melody, wind and birds underneath."""
    song = render_song([
        {"inst": "banjo", "pan": -0.3, "gain": 0.8, "notes": arpeggio(MENU_CHORDS, [0, 2, 3, 1, 2, 3, 0, 3], vel=0.6)},
        {"inst": "bass", "pan": 0.0, "gain": 0.75, "notes": bassline(MENU_CHORDS)},
        {"inst": "pad", "pan": 0.2, "gain": 0.5, "notes": pads(MENU_CHORDS)},
        {"inst": "whistle", "pan": 0.15, "gain": 1.0, "notes": melody(MENU_MELODY, octave=1)},
        {"inst": "shaker", "pan": 0.4, "gain": 0.6,
         "notes": [(b * 0.5, 0.1, "C4", 0.6 if b % 2 else 1.0) for b in range(16 * 8)]},
    ], bpm=96, bars=16, reverb=0.25)
    seconds = len(song) / 44100
    calls = [
        (2.6, forest.bobwhite, -0.6),
        (7.1, forest.pine_warbler, 0.7),
        (11.8, forest.bachmans, -0.3),
        (17.4, forest.nuthatch, 0.5),
        (23.0, forest.bobwhite, 0.6),
        (28.9, forest.bachmans, 0.2),
        (33.5, forest.nuthatch, -0.6),
        (37.2, forest.pine_warbler, -0.2),
    ]
    amb = forest.ambience(seconds, calls)
    n = min(len(song), len(amb))
    return song[:n] / abs(song).max() + amb[:n] * 0.5


# ---------------- Blackwater Drift (Turtle Drift) ----------------
TD_CHORDS = ["Dmaj7", "Gmaj7", "Bm7", "A", "Dmaj7", "Gmaj7", "Em7", "A7",
             "Gmaj7", "F#m7", "Em7", "A", "Bm7", "Gmaj7", "Em7", "A7"]
TD_MELODY = [
    [("F#5", 2), ("E5", 1), ("C#5", 1)],
    [("D5", 2), ("B4", 2)],
    [("A4", 1), ("B4", 1), ("D5", 1), ("F#5", 1)],
    [("E5", 3), (None, 1)],
    [("F#5", 1), ("A5", 1), ("F#5", 1), ("E5", 1)],
    [("D5", 1.5), ("E5", 0.5), ("F#5", 2)],
    [("G5", 1), ("F#5", 1), ("E5", 1), ("D5", 1)],
    [("C#5", 3), (None, 1)],
    [("B4", 1), ("D5", 1), ("F#5", 2)],
    [("E5", 1), ("C#5", 1), ("A4", 2)],
    [("B4", 1), ("D5", 1), ("G5", 1.5), ("F#5", 0.5)],
    [("E5", 3), (None, 1)],
    [("D5", 1), ("F#5", 1), ("A5", 1.5), ("F#5", 0.5)],
    [("G5", 1), ("F#5", 1), ("D5", 2)],
    [("E5", 1), ("G5", 1), ("F#5", 1), ("E5", 1)],
    [("E5", 2), ("C#5", 1), ("A4", 1)],
]
# bridge: floats off to C major 7 (a dreamy borrowed chord), slower and sparser, then home to D
TD_BRIDGE_CHORDS = ["Cmaj7", "Gmaj7", "Cmaj7", "Gmaj7", "Bm7", "Em7", "Gmaj7", "A"]
TD_BRIDGE_MELODY = [
    [("E5", 2), ("G5", 2)],
    [("F#5", 3), ("D5", 1)],
    [("E5", 1), ("D5", 1), ("B4", 2)],
    [("D5", 4)],
    [("F#5", 2), ("D5", 1), ("B4", 1)],
    [("G5", 2), ("E5", 2)],
    [("D5", 1), ("E5", 1), ("F#5", 1), ("B4", 1)],
    [("C#5", 2), ("E5", 1), ("A4", 1)],
]


def turtle_song():
    all_chords = TD_CHORDS + TD_BRIDGE_CHORDS
    song = render_song([
        {"inst": "bell", "pan": -0.35, "gain": 0.8,
         "notes": arpeggio(TD_CHORDS, [0, 1, 2, 3, 1, 2, 3, 2], vel=0.5)
                  + arpeggio(TD_BRIDGE_CHORDS, [0, 2, 3, 1], step=1.0, vel=0.45, first_bar=16)},
        {"inst": "bass", "pan": 0.0, "gain": 0.7,
         "notes": bassline(TD_CHORDS, ((0, 3), (3, 1)))
                  + bassline(TD_BRIDGE_CHORDS, ((0, 4),), first_bar=16)},
        {"inst": "pad", "pan": 0.3, "gain": 1.1, "notes": pads(all_chords, 0.7)},
        {"inst": "flute", "pan": 0.1, "gain": 0.9, "notes": melody(TD_MELODY + TD_BRIDGE_MELODY)},
    ], bpm=80, bars=24, reverb=0.5)
    return underwater(song, cutoff=1800, warble_cycles=24, depth_ms=4.0)


if __name__ == "__main__":
    save(OUT / "music_menu.wav", menu_song(), 0.8)
    save(OUT / "music_menu_forest.wav", menu_forest_song(), 0.8)
    save(OUT / "music_turtledrift.wav", turtle_song(), 0.8)
    print("Saved music to", OUT)
