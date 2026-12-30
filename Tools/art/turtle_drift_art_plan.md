# Turtle Drift art plan: ocean to southern river

Replace the downloaded ocean art (kelp, coral, statues) with our own art of a spring-fed south Georgia creek, like the Ichawaynochaway or the Flint. That fits the game's field notes (map turtle, blue hole, shoal bass, mussels), and it means the public repo holds no downloaded art.

## The scene
- **Water:** clear spring water. Green-teal, a little tea-tinted from the cypress, not ocean blue.
- **Top of the screen:** a thin strip above the waterline. Bald cypress trunks with Spanish moss, longleaf pines on the bluff behind them. Use the same pines as the other games, as the style guide asks.
- **Waterline:** a bright wavy line, with dithered sunbeams fading down into the water (the style guide allows dithering for fading light).
- **Bottom:** pale limestone and sand, with beds of eelgrass. Eelgrass is real in Flint River springs, and it takes over the kelp's job of swaying.

## Pieces (each replaces one we have now)

| Now | New | Notes |
|---|---|---|
| `far.png` (256x192) | Far bank: cypress and pines above the waterline, green haze below | Slowest layer |
| `sand.png` (256x192) | Mid riverbed: limestone ledges, eelgrass, a sunken log | |
| `foregound-merged.png` (512x192) | Near riverbed: limestone, cypress knees, eelgrass, mussel shells | Fastest layer |
| Kelp, 6 sheets (hanging or standing) | **Hanging:** fallen tree crowns and dead branches reaching down from the surface. **Standing:** cypress knees, a sunken log, a snag | Roots look wrong upside down, so these need separate top and bottom pieces instead of flipping the kelp. About 3 of each |
| `bubbles_sheet.png` | Keep | Maybe add drifting cypress needles and leaves |
| Turtle sprites | Keep for now | Later, maybe redraw it as a Barbour's map turtle (the real one here) |
| Field note pictures | Keep | Already about the river |

## Steps
1. **One mock screen** (320x180) with all the layers, the turtle, and a root and a knee obstacle. Jeff approves the look.
2. **Three background layers.** Each has to loop seamlessly (`ParallaxLoop`).
3. **Obstacles:** 3 hanging root pieces, 3 standing pieces, plus eelgrass that sways.
4. **In Unity:** swap the sprites, and change `KelpSpawner` to pick a top piece or a bottom piece instead of flipping. Fit the colliders to the new shapes so the hit areas stay fair.
5. Playtest that the gaps feel the same as before.

## Jeff's direction (Dec 29, 2026)
- **Obstacles:** dead wood and fallen tree crowns (realistic river snags), plus cypress knees.
- **Keep:** the parallax layers and the bubbles, as they work now.
- **New:** harmless background critters that swim or crawl past: fish (shoal bass, gar, sunfish), crayfish, mussels on the bottom, an alligator drifting by now and then. Scenery only, no collisions.
- **Who draws:** Claude writes prompts for ChatGPT or Grok, Jeff makes the pictures, and Claude converts them to game pixel art with the existing pipeline (`pixelize.py`, background removal, palette). Ask for a flat magenta background so the cut-out is clean.
- Jeff will share inspiration photos first.

## Decided
- **Turtle:** keep the current one.
- **Above-water strip:** yes, a thin one, to help the scene read as a river.
- **Water:** clear green spring water.
- **Parallax:** new layers, but the same three speeds and the same feel as now.
- **Extras:** rare riverbed props from river history (a Native American dugout canoe with pottery shards, an old riverboat wreck), and a mussel waving its fish lure, to match the field note.
- **Prompts:** `Tools/art/turtle_drift/prompts.txt` (17 pictures). Save results in the same folder.
- **Inspiration:** split over-under cypress photo, underwater cypress forest with sunbeams, cypress knees in clear water.
