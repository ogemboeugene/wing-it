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
    static Texture2D _gradientTex;
    // Vertical gradient sprite (sky backdrop). RepaintGradient() rewrites the
    // same texture in place so the sky can crossfade between themes live.
    public static Sprite Gradient(Color top, Color bottom)
    {
        if (_gradient == null)
        {
            const int h = 128;
            _gradientTex = new Texture2D(h, h, TextureFormat.RGBA32, false);
            PaintGradient(top, bottom);
            _gradientTex.filterMode = FilterMode.Bilinear;
            _gradient = Sprite.Create(_gradientTex, new Rect(0, 0, h, h), new Vector2(0.5f, 0.5f), h);
        }
        return _gradient;
    }

    public static void RepaintGradient(Color top, Color bottom)
    {
        if (_gradientTex == null) return;
        PaintGradient(top, bottom);
    }

    static void PaintGradient(Color top, Color bottom)
    {
        int h = _gradientTex.height;
        var cols = new Color[h * h];
        for (int y = 0; y < h; y++)
        {
            var c = Color.Lerp(bottom, top, y / (float)(h - 1));
            for (int x = 0; x < h; x++) cols[y * h + x] = c;
        }
        _gradientTex.SetPixels(cols);
        _gradientTex.Apply();
    }

    static Sprite _groundTile;
    // 128x64 scrolling ground strip: grass blades + notches on top, faint soil
    // speckles below, transparent elsewhere so the base rects show through.
    public static Sprite GroundTile
    {
        get
        {
            if (_groundTile == null)
            {
                const int w = 128, h = 64;
                var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
                var grass = new Color(1f, 1f, 1f, 0.55f);
                var blade = new Color(1f, 1f, 1f, 0.9f);
                var speck = new Color(0f, 0f, 0f, 0.10f);
                var clear = new Color(1f, 1f, 1f, 0f);
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        Color c;
                        if (y >= 52)          c = ((x + y) % 7 == 0) ? clear : grass;          // sprig tips
                        else if (y >= 40)     c = (x % 8 < 2) ? clear : grass;                  // blade notches
                        else if (y >= 34)     c = grass;
                        else if (y >= 30)     c = ((x * 3 + y) % 11 == 0) ? blade : grass;      // highlight row
                        else if (y >= 14)     c = speck;                                       // soil speckle
                        else                  c = clear;
                        t.SetPixel(x, y, c);
                    }
                }
                t.Apply();
                t.filterMode = FilterMode.Bilinear;
                _groundTile = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), h);
            }
            return _groundTile;
        }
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
