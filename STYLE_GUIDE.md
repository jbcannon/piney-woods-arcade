# Piney Woods Arcade Style Guide

The look, wording and scoring rules shared by every game. Taken from the finished games (Dec 29, 2026).
Picture version: `Tools/art/preview/style_sheet.png` (redraw with `python Tools/art/style_sheet.py`).

**If a game and this guide disagree, fix the game or change the guide. Don't leave both.**
Known mismatches are listed at the bottom.

## 1. Screen and pixels

| Thing | Rule |
|---|---|
| Screen | 320x180 art pixels, stretched to fill the window |
| Camera | Pixel Perfect Camera, 18 pixels per unit, Upscale Render Texture, Stretch Fill |
| Sprites | Point filter, no compression, 18 pixels per unit |
| UI | Canvas 1920x1080, Match 0.5. **6 canvas units = 1 art pixel** |
| Scaling | Draw at final size. Don't scale sprites in Unity; it makes uneven pixels |

## 2. Art

- **Feel:** real longleaf pine country. Real species, natural colors, warm light. Not cartoony.
- **Light:** from above. Highlights on top, shade underneath.
- **Outlines in the game world:** soft. The edge is a darker shade of the color inside it (about 60% as bright), not black. Tool: `soften_outlines.py`.
- **Outlines on icons:** 1 pixel, dark brown `#201610`, so they read on the strip.
- **Edges:** hard. Pixels are fully solid or fully clear, except light, glows, haze and bubbles.
- **Stray pixels:** remove lone specks. They look like noise at this size.
- **Backgrounds:** paler and lower contrast than anything you play with.
- **Shared places:** reuse the same pines and skies, so the games feel like one place.
- **Field note pictures:** 125x100 pixels at most, shown at 4x.
- **Menu sign icons:** one solid color, no outline, with small gaps for detail.

### Dithering
Dithering mixes two colors in a checker-like pattern to fake a color in between.

- **Default: none.** Sprites, icons, UI and ground use flat colors.
- **Skies: flat bands with soft edges.** Each band blends into the next over half its height; the middle stays flat. Tool: `sky_dither.py`. Don't dither the whole sky, it gets busy behind the birds.
- **Skies feel a little cloudy.** Going down, the color steps back once or twice instead of fading evenly, and the bands are uneven heights. Two steps back at most (one at first light), or it looks like stripes. Colors: `SKY_RAMPS` in `dove_bg.py`. Pocket Gopher and Diamondback skies are built from these.
- **Light that fades out**, like Pocket Gopher's light shafts: dither all of it, about 12 brightness steps, with a little grain.
- Use the even 4x4 Bayer pattern only, never random or "error diffusion" dithering.

## 3. Colors

Full art palette: `Tools/art/palette.json` (16 ramps, dark to light). Start new art there. Finished art made from paintings may keep its own colors.

### UI colors (same in every game)

| Name | Hex | Used for |
|---|---|---|
| Gold | `#F3D47A` | Score strip, headings, sign lettering |
| Cream | `#FFF8E6` | Body text, card titles |
| Sage | `#A8C48C` | Small notes, hints |
| Bright gold | `#FFD933` | Gold toasts only |
| White | `#FFFFFF` | Points and name toasts only |
| Warning red | `#FF594D` | A clock in its last 10 seconds, points lost |
| Toast outline | `#1E1928` | Dark edge around toasts |
| Strip | `#1E1610`, 84% solid | Score strip background |
| Coming Soon grey | `#8A8490` | Locked menu signs |

### Card colors (each game has its own)

| Game | Card | Border |
|---|---|---|
| Turtle Drift | `#0E2240` river blue | `#78C4C8` pale teal |
| Dove Hunt | `#3A1F33` sunrise plum | `#F0BE8C` peach |
| Diamondback | `#1F2E1C` wiregrass green | `#B2B47E` pale grass |
| Pocket Gopher | `#241812` dark soil | `#C4703C` red clay |

### Wooden signs
Body `#5C3522`, highlight `#7E4E32`, shade `#3A2014`, outline `#1E120C`, border line `#F3D47A`, nails `#C99A6E`.

## 4. Text

- **Font:** Press Start 2P everywhere, ALL CAPS.
- **Sizes (canvas units):** card title 52 to 56, score on card 48, strip 40, body 30, small 24.
- **Counts:** `3/10`. Never `3 OF 10` or `3 / 10`.
- **Big numbers:** commas, `12,400`. Use `HighScores.Format()`.
- **Keys:** key first, then what it does: `SPACE: PLAY AGAIN`.
- **Messages:** short, one idea: `HAWK! HIDE!`
- No em dashes.

## 5. Screen layout

- **Score strip** (`ScoreStrip`): lives or clock on the left, score in the middle, level on the right if the game has levels. No best score. It flashes NEW BEST! once when you pass it.
- **Lives:** color icon = have it, grey icon = lost it.
- **Event messages:** centered just under the strip, for news that isn't tied to a spot (`HAWK! HIDE!`). What you picked up is named in its toast, not here.
- **Start and pause card** (`FieldNoteCard`): the only start and pause screen.
- **Game over** (`GameOverCard`): bonuses count up, then name, then the top 10 lists.

## 6. Score toasts

A toast is the "+200" that floats up where something happened.

| | Points toast | Gold toast |
|---|---|---|
| Says | `+200` | `DOUBLE CRUSH!` |
| When | Every time you score | Something special |
| Color | White | Bright gold |
| Size | 32 | 40 |
| Place | 40 units above the spot | One row higher |

Both use outline 0.25 in `#1E1928`. They pop in, drift up 90 units and fade over 1.2 seconds, and stay clear of the strip, the screen edges and each other.

**Always use the shared script, `Assets/Scripts/ScoreToast.cs`:**
- `ScoreToast.Points(200, position)` for the white points. A loss is negative and shows in warning red: `-500`.
- `ScoreToast.Special("CRUSH!", position)` for the gold words, one row above.
- `ScoreToast.Label("ROOT TUBER", position)` for the white name of an ordinary pickup, one row above, size 32.

- **Every score change gets one toast**, where it happened.
- **Gold toasts are for skill or rare finds.** If everything is gold, nothing is.
- **Points are always white.** Words above them are gold for skill or rare finds (`DOUBLE!`, `SHARK TOOTH!`) and white for an ordinary pickup's name (`ROOT TUBER`).
- **Say points once.** The message under the strip gives the name or the news, not the points again.

## 7. Scoring

- Same scale everywhere: a basic action is worth about 100, a great one 1,000 or more.
- Points in steps of 50 at least, so scores end in 0.
- Harder or riskier is worth more: deeper, faster, more at once.
- End bonuses are added on the game over card, one at a time.

### What things are worth now

| Game | Basic | Better | Best |
|---|---|---|---|
| Turtle Drift | Gap 100 | Faster 200 | Fastest 300 |
| Diamondback | Rat 100, frog 150 | Rabbit 250, squirrel 750 | Quail 1,500 |
| Dove Hunt | Shell picked up 50 | Double +250, quick pair +500, triple +750 | Dove 1,000 |
| Pocket Gopher | Kick 200 to 500, glow 200, fossil 300 | Tuber 400, +200 each level | Crush 1,000, each extra 1,500 |

End bonuses:
- **Dove Hunt:** bag limit 2,000, each second left 20, each shell left 100, then the 20 gauge multiplies the total by 1.3.
- **Pocket Gopher:** each life left 2,000. Finding every glowing critter 3,000, plus 1,000 each bonus round.

Penalty: Diamondback's hawk takes 300 per lost segment, 500 at least.

## 8. Keys and sound

- Keys come from `GameKeys`: Esc or P pause, Space start and play again, Q menu, M music, N sound.
- Arrows and WASD always both work.
- Sound levels: music 0.5, sound effects 0.8. Run `Tools/audio/match_loudness.py` after making new music.

## Known mismatches (Dec 29, 2026)

Scoring:
- [x] **Turtle Drift** shows no "+100" toast at all.
- [x] **Pocket Gopher** says pickup points twice: in the toast and in the message under the strip. (Fixed: the message gives just the name.)
- [x] **Dove Hunt** puts points inside its gold toast (`DOUBLE! +250`); Pocket Gopher puts them in a white one under it.
- [x] **Diamondback** shows the hawk's lost points only in the message under the strip, not where it hit.
- [x] **Toasts have no commas** (`+1000`), but the strip and cards do (`1,000`). (Pocket Gopher fixed.)
- [x] **Dove Hunt** shells are worth 25, which breaks the steps of 50 rule.
- [x] **Diamondback** toasts can run off the edge of the screen.
- [x] The toast code was copied in three games. All four now use `ScoreToast`.

Look:
- [x] **Diamondback and Pocket Gopher** had the same card colors. (Fixed: Pocket Gopher is dark soil with a red clay border.)
- [x] Event messages: gold size 32 in Diamondback, sage size 36 in Pocket Gopher. (Pocket Gopher no longer uses them: pickup names are in the toast.)
