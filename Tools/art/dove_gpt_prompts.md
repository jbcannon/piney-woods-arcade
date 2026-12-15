# Dove Hunt: ChatGPT prompts

Same workflow as the turtle: generate in ChatGPT, save the image into `Tools/art/source/`,
then run the converter. It removes the magenta, shrinks to game size, snaps to `palette.json`
and adds the outline.

## 1. Hunter parts sheet

Save as `Tools/art/source/hunter_parts_gpt.png`, then run `python Tools/art/convert_hunter_gpt.py`.

```
Create a character sprite PARTS SHEET for a 2D side-view pixel art game.

Character: a tough, gender-neutral upland bird hunter, about 5'10", standing in a
relaxed 3/4 side view, facing RIGHT. Short hair. Blaze orange baseball cap with the
bill pointing right. Green long-sleeve work shirt. Blaze orange hunting vest over
the shirt. Two-tone tan brush pants (lighter tan front panels, darker brown canvas
facing on the front of the legs). Brown leather boots. Medium-brown skin. A calm,
capable face.

Draw THREE separate pieces in one row, left to right, with a wide empty gap between
each piece (nothing touching, no overlap):
  1. BODY: the full standing character WITHOUT ARMS. Shoulders end cleanly at the
     sleeve seams. Feet flat on an invisible ground line.
  2. ARMS + SHOTGUN: both arms (green sleeves, bare hands) holding a pump-action
     shotgun level, pointing straight RIGHT, as if shouldered. Wooden stock and pump
     forearm, dark steel receiver, long barrel with the magazine tube under it
     running almost to the muzzle, straight square muzzle end. The near arm's
     shoulder end is at the far LEFT of this piece. No body, no head.
  3. SHOTGUN ALONE: the same shotgun, level, pointing right, same size as in piece 2.

Style: clean 16-bit pixel art, crisp 1-pixel dark outlines, limited muted earthy
palette with natural shading and a little texture (fabric, wood grain). Light comes
from the upper left. No anti-aliasing, no blur, no glow, no drop shadows, no text,
no labels, no ground, no background scenery.
Background: flat solid pure magenta (#FF00FF) everywhere.
```

Tips:
- If a piece touches another, ask: "Same image, but move the three pieces further apart."
- If it adds arms to the body: "Piece 1 must have NO arms. Just the sleeve seams at the shoulders."
- Keep regenerating in the same chat to fix one thing at a time. That worked best for the turtle.

## 2. Optional extra frames (later, Phase 3)

Upload the approved parts sheet back into the same chat, then ask:

```
Using exactly this character and style, make a sheet of 4 WALK CYCLE poses of the
BODY piece only (no arms), facing right, in one row with wide gaps, on flat solid
magenta (#FF00FF). Same size and colors as the original body.
```

```
Using exactly this shotgun and arms, make a sheet with 3 poses in one row, wide gaps,
flat solid magenta (#FF00FF): 1) level, pump forward; 2) level, pump pulled back;
3) gun tipped barrel-down for reloading.
```

## 3. Aim pose sheet (instead of rotating arms)

Upload the hunter image you like into the same chat first, then:

```
Using exactly this hunter (same outfit, colors and pixel art style), make a sprite
sheet of 5 SHOOTING POSES in one row, left to right, with wide empty gaps, on flat
solid pure magenta (#FF00FF). Strict side view facing RIGHT. Right-handed shooter:
shotgun butt in the right shoulder, cheek down on the stock, right hand on the grip,
left hand on the pump. The whole upper body leans into each shot.
Gun angle above level: 1) 0 degrees, 2) 20 degrees, 3) 40 degrees, 4) 60 degrees,
5) 80 degrees (almost straight up, leaning back).
Same height and same feet position in every pose. Crisp 1px dark outlines, no
anti-aliasing, no shadows, no text, no ground.
```

Save as `Tools/art/source/hunter_aim_gpt.png`.

## 4. Smooth aim + walk (top half / bottom half, like Metal Slug)

The game cuts every pose at the belt: the top half comes from the aim sheet (picked by
mouse angle), the bottom half from the walk sheet (picked by walk timing). So the
hunter can walk and aim at the same time. Do both in the SAME chat as the 5-pose
sheet, and upload that sheet first so the style matches.

### 4a. Aim sheet, 10 poses
Save as `Tools/art/source/hunter_aim10_gpt.png`.

```
Using exactly this hunter and these shooting poses (same outfit, colors, size and
pixel art style), make a sprite sheet of 10 SHOOTING POSES in TWO ROWS of 5, with
wide empty gaps between every pose, on flat solid pure magenta (#FF00FF).
Strict side view facing RIGHT, right-handed, cheek on the stock.
Gun angle above level:
row 1: 0, 10, 20, 30, 40 degrees
row 2: 50, 60, 70, 80, 90 degrees (90 = straight up, leaning back).
The LEGS, BELT and FEET must be IDENTICAL in all 10 poses (same stance, same
spot). Only the upper body, arms, head and gun change.
Crisp 1px dark outlines, no anti-aliasing, no shadows, no text, no ground.
```

### 4b. Walk sheet, 8 frames
Save as `Tools/art/source/hunter_walk_gpt.png`.

```
Using exactly this hunter (same outfit, colors, size and pixel art style), make a
WALK CYCLE sprite sheet: 8 frames in ONE ROW, wide empty gaps, flat solid pure
magenta (#FF00FF). Strict side view walking RIGHT, a slow careful hunter's walk
through a field. Upper body upright and still, holding the shotgun level at the
shoulder as in the 0 degree pose; only the legs and feet move.
Belt at the same height in every frame. Frames loop smoothly (frame 8 leads back
into frame 1). Crisp 1px dark outlines, no anti-aliasing, no shadows, no text,
no ground.
```

### 4c. Walk sheet retry (if all frames come out the same)

```
These 8 frames all have the same leg pose, so it won't animate. Redo the walk cycle
with the SAME upper body in every frame, and these leg positions, left to right:
1) right foot forward, heel down, left foot back on its toes (contact)
2) weight on the right foot, left foot lifting
3) left leg passing under the body, knee bent (passing)
4) left foot swinging forward, right heel lifting
5) left foot forward, heel down, right foot back on its toes (contact)
6) weight on the left foot, right foot lifting
7) right leg passing under the body, knee bent (passing)
8) right foot swinging forward, left heel lifting
Dark brown skin, same as the first hunter. One row, wide gaps, flat solid magenta (#FF00FF).
```

### 4d. Walk, one pose per request (image AIs copy the same pose across a sheet)

Upload the walk sheet first, then send these one at a time. Save each as
`Tools/art/source/hunter_walk1_gpt.png` ... `hunter_walk4_gpt.png`.

```
Using exactly this hunter (same upper body, gun, colors, size, style), draw ONE
single frame, side view facing right, on flat solid magenta (#FF00FF):
[POSE]
Crisp 1px dark outlines, no anti-aliasing, no shadows, no text, no ground.
```

Replace [POSE] with:
1. `CONTACT: legs in a wide stride, near (right) leg forward with heel down, far (left) leg back on its toes.`
2. `PASSING: legs together under the body. Near (right) leg straight and planted, far (left) knee bent with the foot lifted, swinging forward.`
3. `CONTACT, other leg: legs in a wide stride, far (left) leg forward with heel down, near (right) leg back on its toes.`
4. `PASSING, other leg: legs together under the body. Far (left) leg straight and planted, near (right) knee bent with the foot lifted, swinging forward.`
