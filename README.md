# Piney Woods Arcade

A growing collection of retro pixel-art mini-games set in the longleaf pine forests of south Georgia. Swim, hunt, slither and dig through real ecology, one bite-sized game at a time.

**Play in your browser:** https://jbcannon.github.io/piney-woods-arcade/

Best on a computer with a keyboard.

## Games

| Game | Status | What it's about |
|---|---|---|
| Turtle Drift | Playable | Guide a Barbour's map turtle down a tea-dark blackwater creek, past snags, cypress knees and gators. |
| Dove Hunt | Playable | Sunrise over a sunflower field. Bag your limit before the clock or your shells run out. |
| Diamondback | Playable | Hunt the wiregrass as an eastern diamondback. Watch for hawks and hide in tortoise burrows. |
| Pocket Gopher Dig | Playable | Tunnel through the sandhills, dodge pine snakes and fire ants, and dig up fossils. |
| Deer Hunt | Coming soon | Wait quietly in a deer stand and make careful harvest choices. |

The games include short Field Notes: real facts about the plants, animals and people of the longleaf forest.

More games are planned, inspired by prescribed fire, red-cockaded woodpeckers, quail, invasive plants, and the work that keeps these forests healthy.

## Controls

| Game | Keys |
|---|---|
| Turtle Drift | Space, click or tap to swim |
| Dove Hunt | A/D or arrows to move, Shift to run, mouse to aim, click or Space to shoot, R to reload, E to pick up shells |
| Diamondback | Arrows or WASD to steer (hold your current direction to go faster), Esc or P to pause |
| Pocket Gopher Dig | Arrows or WASD to dig, Space to kick sand and bury snakes, Esc or P to pause |

In every game, **M** turns music on or off and **N** turns sound effects on or off. Volume is under Options on the main menu.

## Open the project

1. Install Unity **6000.0.32f1** (add Web Build Support if you want to build for the browser).
2. Clone this repository and open the folder from Unity Hub.
3. Open `Assets/Scenes/MainMenu.unity` and press Play.

## Project layout

- `Assets/Games/`: one folder per game (scenes, scripts, sprites, audio).
- `Assets/Scripts/`: code shared by the games (menu, music, sound settings, keys, Field Note card).
- `Assets/WebGLTemplates/PineyWoods/`: the web page around the game.
- `Tools/art/`: Python scripts that draw and convert the pixel art. See [Tools/art/README.md](Tools/art/README.md).
- `Tools/audio/`: Python scripts that make the music and sound effects.
- `docs/`: the web build served by GitHub Pages. Unity generates it, so don't edit it by hand.

The Python scripts need Python 3 with Pillow, NumPy and SciPy (one audio script also uses soundfile).

## Credits

- Created by Jeffery B. Cannon, [landscapeecology.org](https://landscapeecology.org).
- Built with help from Claude (Opus 5.6), Anthropic's AI model, for coding and for the art and audio scripts.
- Music and most sound effects: original, made with the scripts in `Tools/audio/`.
- Animal recordings (mourning doves, crickets, rattlesnake, red-tailed hawk, fox squirrel): CC0 sounds from [Freesound](https://freesound.org) by nathankwright, thekingofgeeks360, logee72, craigsmith, loganzsound, mzimny and TRP.
- Font: [Press Start 2P](https://fonts.google.com/specimen/Press+Start+2P) by CodeMan38, SIL Open Font License.
