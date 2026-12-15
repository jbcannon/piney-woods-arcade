# Piney Woods Arcade

A growing collection of retro pixel-art mini-games set in the longleaf pine forests of south Georgia. Swim, hunt, and explore real ecology one bite-sized game at a time. Built in Unity.

**Play in your browser:** https://jbcannon.github.io/piney-woods-arcade/

## Games

| Game | Status | What it's about |
|---|---|---|
| Turtle Drift | Playable | Guide a map turtle through swaying underwater plants. Tap to swim. |
| Dove Hunt | Coming soon | Walk a sunflower field at sunrise and wingshoot doves. |
| Deer Hunt | Coming soon | Wait quietly in a deer stand and make careful, ecological harvest choices. |

More games are planned, inspired by longleaf ecology and the work that keeps these forests healthy: prescribed fire, gopher tortoises, red-cockaded woodpeckers, quail, invasive plants, and more.

## Controls

- **Turtle Drift:** Space to swim.
- **M:** mute / unmute music.

## Project layout

- `Assets/`: the Unity project (one folder per game under `Assets/Games/`).
- `Tools/art/`: Python scripts that draw and convert the pixel art (shared palette in `palette.json`).
- `Tools/audio/`: Python scripts that compose the music and sound effects.
- `docs/`: the web build served by GitHub Pages.

Made with Unity 6 (6000.0.32f1). Art pipeline needs Python 3 with Pillow, NumPy and SciPy.

## Credits

- Music and sound effects: original, synthesized with the scripts in `Tools/audio/`.
- Font: [Press Start 2P](https://fonts.google.com/specimen/Press+Start+2P) by CodeMan38, SIL Open Font License.
