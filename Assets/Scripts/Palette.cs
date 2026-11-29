using UnityEngine;

// Art bible — "Sky Arcade": flat-shaded morning sky, soft rounded shapes,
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

    static Color Hex(string h)
    {
        ColorUtility.TryParseHtmlString("#" + h, out var c);
        return c;
    }
}
