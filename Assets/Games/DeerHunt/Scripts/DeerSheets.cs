using System.Collections.Generic;
using UnityEngine;

// Loads a deer sheet from Resources/DeerPH/<class>.png and cuts it into frames.
// Sheet layout (made by Tools/art/draw_deer_placeholder.py):
//   rows = views (Side, Front34, Front, Back34, Back), all facing screen-right
//   cols = poses (Walk0..Walk3, Stand, Feed, Alert)
// When the real art comes, keep the same layout and nothing else changes.
public static class DeerSheets
{
    public enum View { Side, Front34, Front, Back34, Back }
    public enum Pose { Walk0, Walk1, Walk2, Walk3, Stand, Feed, Alert }

    const int Cell = 64;
    const float PPU = 18f;
    const float FootPivotY = 2f / Cell;   // hooves sit 2 px above the cell bottom

    static readonly Dictionary<string, Sprite[]> cache = new Dictionary<string, Sprite[]>();

    public static Sprite Get(string deerClass, View view, Pose pose)
    {
        if (!cache.TryGetValue(deerClass, out Sprite[] frames))
        {
            frames = Load(deerClass);
            cache[deerClass] = frames;
        }
        if (frames == null) return null;
        return frames[(int)view * 7 + (int)pose];
    }

    static Sprite[] Load(string deerClass)
    {
        Texture2D tex = Resources.Load<Texture2D>("DeerPH/" + deerClass);
        if (tex == null)
        {
            Debug.LogWarning("DeerSheets: no sheet for " + deerClass);
            return null;
        }
        tex.filterMode = FilterMode.Point;
        var frames = new Sprite[5 * 7];
        for (int row = 0; row < 5; row++)
        {
            for (int col = 0; col < 7; col++)
            {
                // Unity textures count rows from the bottom
                var rect = new Rect(col * Cell, tex.height - (row + 1) * Cell, Cell, Cell);
                frames[row * 7 + col] = Sprite.Create(tex, rect, new Vector2(0.5f, FootPivotY), PPU);
            }
        }
        return frames;
    }
}
