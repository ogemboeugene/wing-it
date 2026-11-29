using UnityEngine;

// Runtime-generated sprites — the game needs zero art assets.
public static class Sprites
{
    static Sprite _pixel, _circle, _soft;

    static Material _mat;
    public static Material DefaultMaterial
    {
        get
        {
            if (_mat == null)
            {
                var sh = Shader.Find("Sprites/Default");
                _mat = sh != null ? new Material(sh) : null;
            }
            return _mat;
        }
    }

    // 1x1 white — tint + stretch for rects, pipes, ground, panel fills
    public static Sprite Pixel
    {
        get
        {
            if (_pixel == null)
            {
                var t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                t.SetPixel(0, 0, Color.white);
                t.Apply();
                t.filterMode = FilterMode.Bilinear;
                _pixel = Sprite.Create(t, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            }
            return _pixel;
        }
    }

    // Hard-edged circle (bird body, eyes)
    public static Sprite Circle
    {
        get
        {
            if (_circle == null) _circle = MakeCircle(64, 1f, 0f);
            return _circle;
        }
    }

    // Radial-fade blob (clouds, soft shadows)
    public static Sprite SoftCircle
    {
        get
        {
            if (_soft == null) _soft = MakeCircle(64, 1f, 40f);
            return _soft;
        }
    }

    static Sprite _gradient;
    // Vertical gradient sprite (sky backdrop)
    public static Sprite Gradient(Color top, Color bottom)
    {
        if (_gradient == null)
        {
            const int h = 128;
            var t = new Texture2D(h, h, TextureFormat.RGBA32, false);
            var cols = new Color[h * h];
            for (int y = 0; y < h; y++)
            {
                var c = Color.Lerp(bottom, top, y / (float)(h - 1));
                for (int x = 0; x < h; x++) cols[y * h + x] = c;
            }
            t.SetPixels(cols);
            t.Apply();
            t.filterMode = FilterMode.Bilinear;
            _gradient = Sprite.Create(t, new Rect(0, 0, h, h), new Vector2(0.5f, 0.5f), h);
        }
        return _gradient;
    }

    static Sprite MakeCircle(int size, float innerAlpha, float feather)
    {
        var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float half = size / 2f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half));
                float a;
                if (feather <= 0f)
                    a = d <= half - 0.5f ? innerAlpha : 0f;
                else
                    a = innerAlpha * Mathf.Clamp01(1f - d / half);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(a)));
            }
        }
        t.Apply();
        t.filterMode = FilterMode.Bilinear;
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }
}
