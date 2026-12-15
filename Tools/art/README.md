# Art tools

Lives outside `Assets/` so Unity never imports it.

## Style rules
- Canvas: **320x180** art pixels for every game (scales cleanly to 720p 4x, 1080p 6x, 1440p 8x).
- One art pixel = one texture pixel. Never scale sprites in Unity to resize them; resize the image instead.
- Import settings for every sprite: Filter Mode = Point (no filter), Compression = None.
- Colors come only from `palette.json`. Each game uses a subset of ramps.

## Files
- `palette.json`: the master palette, as named ramps (dark to light).
- `pixelize.py`: shrink an image to art-pixel size and snap it to the palette.
- `make_previews.py`: builds the comparison images in `preview/`.

## pixelize.py quick use
```
python Tools/art/pixelize.py input.png output.png --width 50 --ramps ink water teal pine --crisp --preview 8
```
- `--width` / `--height`: target size in art pixels.
- `--ramps`: palette ramps to use (default all).
- `--max-colors N`: keep only the N most used colors (simpler look).
- `--tint HEX AMOUNT`: blend toward a color first (e.g. underwater blue `#185b99 0.2`).
- `--crisp`: sample instead of average; use when the source is already pixel art at that size.
- `--preview N`: also save an N-times-bigger copy for viewing.
