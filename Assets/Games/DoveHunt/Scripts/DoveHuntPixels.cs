using System.Collections.Generic;
using UnityEngine;

// Tiny pixel-art sprites drawn from text patterns (muzzle flash, feathers).
// Each character is one art pixel; '.' is clear. 18 px per unit, Point filter, like the rest of the art.
public static class DoveHuntPixels
{
    private static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    public static Sprite Make(string key, string[] rows, Dictionary<char, Color32> colors, Vector2 pivot)
    {
        if (cache.TryGetValue(key, out Sprite s) && s != null) return s;

        int h = rows.Length, w = rows[0].Length;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                char c = rows[h - 1 - y][x];           // text rows go top-down, textures bottom-up
                tex.SetPixel(x, y, colors.TryGetValue(c, out Color32 col) ? col : new Color32(0, 0, 0, 0));
            }
        tex.Apply();
        s = Sprite.Create(tex, new Rect(0, 0, w, h), pivot, 18f);
        cache[key] = s;
        return s;
    }
}
