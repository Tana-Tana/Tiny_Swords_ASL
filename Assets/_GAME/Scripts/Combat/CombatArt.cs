using UnityEngine;

/// <summary>
/// Sprites drawn in code for the combat overlay (attack zone, praise burst, screen frame), so the effects need no
/// extra art. Made once, on first use.
/// </summary>
public static class CombatArt
{
    private static Sprite circle, ring, glow, burst, white, edge, edgeH, star, coin;

    /// <summary>Filled disc with a soft rim.</summary>
    public static Sprite Circle => circle ? circle : circle = Make(128, (x, y) =>
    {
        float d = Distance(x, y);
        return new Color(1f, 1f, 1f, Mathf.Clamp01((1f - d) * 24f));
    });

    /// <summary>Thin ring at the edge.</summary>
    public static Sprite Ring => ring ? ring : ring = Make(256, (x, y) =>
    {
        float d = Distance(x, y);
        float a = Mathf.Clamp01(1f - Mathf.Abs(d - 0.93f) * 22f);
        return new Color(1f, 1f, 1f, a);
    });

    /// <summary>Radial glow, bright in the middle.</summary>
    public static Sprite Glow => glow ? glow : glow = Make(128, (x, y) =>
    {
        float d = Mathf.Clamp01(Distance(x, y));
        float a = Mathf.Pow(1f - d, 2.2f);
        return new Color(1f, 1f, 1f, a);
    });

    /// <summary>Sun rays (16) fading out from the centre: drawn behind praise text and spun.</summary>
    public static Sprite Burst => burst ? burst : burst = Make(256, (x, y) =>
    {
        float d = Distance(x, y);
        if (d > 1f) return Color.clear;
        float angle = Mathf.Atan2(y - 0.5f, x - 0.5f);
        float ray = Mathf.Pow(Mathf.Abs(Mathf.Cos(angle * 8f)), 6f);
        float a = ray * Mathf.Clamp01(1f - d) * Mathf.Clamp01(d * 6f);
        return new Color(1f, 1f, 1f, a);
    });

    /// <summary>Five-point star, for sparkles around a perfect blow.</summary>
    public static Sprite Star => star ? star : star = Make(64, (x, y) =>
    {
        float dx = x - 0.5f, dy = y - 0.5f;
        float r = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
        float angle = Mathf.Atan2(dy, dx) + Mathf.PI / 2f;
        float k = Mathf.Abs(Mathf.Cos(angle * 2.5f));
        float edgeR = Mathf.Lerp(0.42f, 1f, Mathf.Pow(k, 3f));
        return new Color(1f, 1f, 1f, Mathf.Clamp01((edgeR - r) * 16f));
    });

    /// <summary>Gold coin: a bright face, a darker rim, an inner ring and a shine (drawn in its real colours).</summary>
    public static Sprite Coin => coin ? coin : coin = Make(64, (x, y) =>
    {
        float d = Distance(x, y);
        float a = Mathf.Clamp01((1f - d) * 20f);
        var face = new Color(1f, 0.8f, 0.2f);
        var rim = new Color(0.78f, 0.45f, 0.05f);
        var c = d > 0.8f ? rim : Mathf.Abs(d - 0.6f) < 0.05f ? Color.Lerp(face, rim, 0.6f) : face;
        float shine = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x, y), new Vector2(0.38f, 0.66f)) * 6f);
        c = Color.Lerp(c, Color.white, shine * 0.8f);
        return new Color(c.r, c.g, c.b, a);
    });

    public static Sprite White => white ? white : white = Make(4, (x, y) => Color.white);

    /// <summary>Vertical gradient, opaque at the bottom: one side of the screen frame (rotated for the others).</summary>
    public static Sprite Edge => edge ? edge : edge = Make(64, (x, y) =>
        new Color(1f, 1f, 1f, Mathf.Pow(1f - y, 2.4f)));

    /// <summary>Horizontal gradient, opaque on the left: the left side of the screen frame (flipped for the right).</summary>
    public static Sprite EdgeH => edgeH ? edgeH : edgeH = Make(64, (x, y) =>
        new Color(1f, 1f, 1f, Mathf.Pow(1f - x, 2.4f)));

    private static float Distance(float x, float y)
    {
        float dx = x - 0.5f, dy = y - 0.5f;
        return Mathf.Sqrt(dx * dx + dy * dy) * 2f;
    }

    private delegate Color Pixel(float x, float y);

    private static Sprite Make(int size, Pixel pixel)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.DontSave,
        };
        var pixels = new Color[size * size];
        for (int j = 0; j < size; j++)
        for (int i = 0; i < size; i++)
            pixels[j * size + i] = pixel((i + 0.5f) / size, (j + 0.5f) / size);
        tex.SetPixels(pixels);
        tex.Apply();
        var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        sprite.hideFlags = HideFlags.DontSave;
        return sprite;
    }
}
