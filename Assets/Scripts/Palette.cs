using UnityEngine;

// Art bible - "Sky Arcade": flat-shaded sky, soft rounded shapes,
// saturated green pipes, amber bird. Every color in the game reads from here.
public static class Palette
{
    public static readonly Color SkyTop = Hex("4FB3D9");
    public static readonly Color SkyBottom = Hex("BFE9F5");
    public static readonly Color Cloud = new Color(1f, 1f, 1f, 0.5f);
    public static readonly Color Pipe = Hex("3FA34D");
    public static readonly Color PipeCap = Hex("2C7A3F");
    public static readonly Color Bird = Hex("FFC93C");
    public static readonly Color BirdAccent = Hex("FF7A3D");
    public static readonly Color Dark = Hex("1F3040");
    public static readonly Color Grass = Hex("7BC96F");
    public static readonly Color Soil = Hex("B08954");
    public static readonly Color Panel = new Color(0.09f, 0.14f, 0.19f, 0.82f);
    public static readonly Color White = Color.white;

    // Environment theme - every 10 points the world crossfades to the next one.
    public struct Theme
    {
        public Color SkyTop, SkyBottom, Cloud, Pipe, PipeCap, Grass, Soil;

        public static Theme Lerp(Theme a, Theme b, float t)
        {
            return new Theme
            {
                SkyTop = Color.Lerp(a.SkyTop, b.SkyTop, t),
                SkyBottom = Color.Lerp(a.SkyBottom, b.SkyBottom, t),
                Cloud = Color.Lerp(a.Cloud, b.Cloud, t),
                Pipe = Color.Lerp(a.Pipe, b.Pipe, t),
                PipeCap = Color.Lerp(a.PipeCap, b.PipeCap, t),
                Grass = Color.Lerp(a.Grass, b.Grass, t),
                Soil = Color.Lerp(a.Soil, b.Soil, t),
            };
        }
    }

    public static readonly Theme[] Themes =
    {
        // Morning - the default look
        new Theme
        {
            SkyTop = Hex("4FB3D9"), SkyBottom = Hex("BFE9F5"),
            Cloud = new Color(1f, 1f, 1f, 0.5f),
            Pipe = Hex("3FA34D"), PipeCap = Hex("2C7A3F"),
            Grass = Hex("7BC96F"), Soil = Hex("B08954"),
        },
        // Sunset - warm amber sky, cooler foliage
        new Theme
        {
            SkyTop = Hex("E2704A"), SkyBottom = Hex("FFC98B"),
            Cloud = new Color(1f, 0.85f, 0.7f, 0.45f),
            Pipe = Hex("3E8E4A"), PipeCap = Hex("2A6B38"),
            Grass = Hex("8FB45A"), Soil = Hex("9C7246"),
        },
        // Night - deep blue sky, moonlit shapes
        new Theme
        {
            SkyTop = Hex("16324F"), SkyBottom = Hex("3D6B8F"),
            Cloud = new Color(0.75f, 0.82f, 0.95f, 0.3f),
            Pipe = Hex("2F7D5B"), PipeCap = Hex("1F5C42"),
            Grass = Hex("4E9A62"), Soil = Hex("6E5B44"),
        },
        // Dawn - soft violet morning back into day
        new Theme
        {
            SkyTop = Hex("7E6FB0"), SkyBottom = Hex("F0C9D4"),
            Cloud = new Color(1f, 0.92f, 0.95f, 0.45f),
            Pipe = Hex("5B8E4A"), PipeCap = Hex("436B38"),
            Grass = Hex("86BC6E"), Soil = Hex("9E7A52"),
        },
    };

    public static readonly Theme Day = Themes[0];

    static Color Hex(string h)
    {
        ColorUtility.TryParseHtmlString("#" + h, out var c);
        return c;
    }
}
