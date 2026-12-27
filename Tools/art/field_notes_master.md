# Field Notes: Master List (all games)

One place to check field notes for consistency across games.
Picture check: run `python Tools/art/notes_contact_sheet.py` and open `Tools/art/preview/all_field_notes.png`
(every game's pictures at the same 4x scale the card uses; sizes over the standard show in red).

---

## The standard

**Card**
- Every game uses the shared card `Assets/Scripts/FieldNoteCard.cs`:
  - **Ready card:** shown at the start of each run.
  - **Pause card:** Esc or P, with Left/Right to flip through all of the game's notes.
- 5 or 6 notes per game. The ready card shows the next one each run.

**Text**
- Title in CAPS, 1 to 4 words.
- Body in normal sentence case, **30 words or fewer** (about 180 characters), so it fits the card without crowding.
- Real, checkable facts. For a protected species, say its status (federal or state) and why it declined.
- Never use "Ichauway" (public build).

**Picture**
- Made in Gemini (or ChatGPT / Grok) with the field note prompt block:
  - 16-bit pixel art on a flat magenta background
  - dark 1 px outline
  - field-guide accurate
- Converted to game pixels: magenta removed, palette reduced, clean outline.
- **Size: about 110 to 125 px wide, at most 125 x 100 px.** The card shows every picture at 4x, so pixels match across games. A bigger picture gets shrunk to 3x, and its pixels then look smaller than the rest.
- Roughly square or a little wide. Very wide pictures show up as a thin strip.

---

## Status by game

| Game | Notes | Text length | Picture size | Uses shared card |
|---|---|---|---|---|
| Turtle Drift | 5 | 21 to 27 words | 98 px wide (a bit small) | Not yet (TurtleReadyCard) |
| Dove Hunt | 6 | 20 to 28 words | 98 px wide (a bit small) | Not yet (DoveHuntReadyCard) |
| Diamondback | 6 | 24 to 30 words | 116 to 122 px | **Yes** |
| Pocket Gopher | 5 | 26 to 30 words | 92 to 122 px | **Yes** (new note every 2 levels via ShowReady(int)) |

**Things to even out**
1. **Pocket Gopher**: fixed 2026-12-27 (shared card, titles, sentence case, pictures 122 px or less).
2. **Turtle Drift and Dove Hunt** pictures are 98 px wide, so they show smaller than the newer games' pictures. That's fine for now. They could be re-converted to about 120 px from the original images in `Tools/art/incoming/` if we want them to match.
3. **Palette:** Turtle and Dove art has fewer colors and heavier outlines; Diamondback and Gopher art has softer shading. It isn't a big difference, but worth a look on the sheet.

---

## All notes

### Turtle Drift (Flint River)
1. **BARBOUR'S MAP TURTLE:** Females grow more than twice as long as males. Their huge heads and jaws crush snails and mussels, shells and all.
2. **SHOAL BASS:** Found only in the Apalachicola, Chattahoochee and Flint rivers. It lives in fast, rocky shoals, and the Flint is its stronghold.
3. **RARE MUSSELS:** Flint River mussels include the endangered Gulf moccasinshell, oval pigtoe and shinyrayed pocketbook, and the threatened purple bankclimber.
4. **BLUE HOLES:** Springs where cool, clear water from the Floridan aquifer wells up into the river. On hot summer days, striped bass crowd into them to stay cool.
5. **GONE FISHING:** A mother mussel waves a minnow-shaped lure. When a bass bites, it gets a mouthful of baby mussels that ride its gills, then drop off somewhere new.

### Dove Hunt
1. **DOVE OR PIGEON?:** Doves and pigeons belong to the same bird family. Male mourning doves have a blue-gray cap and a rosy chest. Females are browner.
2. **SIX FAMILIES PER YEAR:** In warm places a dove pair can raise up to six broods per year, more than any other native bird.
3. **HUNTERS HELP SCIENCE:** Biologists band tens of thousands of doves every summer. Bands that hunters report at reportband.gov show how many doves survive, which helps set safe hunting limits.
4. **THREE SHELLS:** When duck numbers crashed in 1935, the federal government limited bird hunters to three shells in the gun. Dove and duck hunters still follow that rule.
5. **DOVE SEASON:** Georgia's dove season opens in early September. Hunters may take 15 doves per day, and most must pass hunter education first.
6. **LIFE ON THE EDGE:** Weedy field edges are full of seeds and bugs. Doves and quail feed there, and rabbits, songbirds and pollinators live there too.

### Diamondback (herps of the longleaf forest)
1. **EASTERN DIAMONDBACK:** North America's largest venomous snake. It rattles a warning and would rather hide than bite. Habitat loss and killing left it endangered in North Carolina and nearly gone from Louisiana.
2. **GOPHER TORTOISE:** Its burrows run up to 40 feet long and shelter over 350 other species. Habitat loss has made it federally threatened in the west of its range and state-protected elsewhere.
3. **EASTERN INDIGO SNAKE:** The longest native snake in the US, up to 8 feet. It's harmless to people but eats rattlesnakes. Federally threatened since 1978 from habitat loss, roads and the pet trade.
4. **GOPHER FROG:** It lives in tortoise burrows and breeds in ponds that dry up, so no fish eat its eggs. Lost ponds have made it rare. A cousin is federally endangered.
5. **STRIPED NEWT:** Found only in Georgia and Florida, this tiny salamander needs sandy pine woods and fish-free ponds. Without fire, both grow over. Both states list it as threatened.
6. **EASTERN HOGNOSE SNAKE:** When threatened it puffs up like a cobra and hisses. If that fails, it rolls over, tongue out, and plays dead. Harmless, yet often killed by people it fools.

Listing statuses checked 2026-12-27 (USFWS, NC Wildlife, Georgia DNR).

### Pocket Gopher (a new note every 2 levels)
1. **SOUTHEASTERN POCKET GOPHER:** A loner that lives underground. It digs with claws and teeth, closing its lips behind its teeth to keep dirt out. Habitat loss has made it threatened in Georgia.
2. **HISPID COTTON RAT:** Cotton rats are a base of the longleaf food chain. Hawks, owls, snakes, foxes, bobcats and coyotes eat them. Fire burns away their cover, making them easier to catch.
3. **FOSSIL LIMESTONE:** Southwest Georgia's limestone formed on a shallow seafloor about 35 million years ago. It holds fossil shells, sand dollars and sea urchins. Shark teeth turn up in the sand above.
4. **WILD HOGS:** Wild hogs are not native. People spread them by moving them for hunting, which is illegal in Georgia. Hogs root up the ground and eat native plants and small animals.
5. **GOPHERS THAT GLOW:** Under a UV light, southeastern pocket gophers glow soft pink, brightest on the chin and belly. Scientists first reported it in 2021. Nobody knows why they glow.
