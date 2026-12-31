#nullable enable
using Godot;
using ArpgGame.Combat;

namespace ArpgGame.UI;

/// <summary>The small signs of the HUD, drawn pixel by pixel (<see cref="Ink.Bitmap"/>): elements, ailments, ranks and mouse buttons.</summary>
public static class HudGlyphs
{
    public static readonly string[] Flame = { "....#....", "....##...", "...###.#.", ".#.####..", ".#######.", "#########", "####.####", "###...###", "###...###", ".###.###.", "..#####.." };
    public static readonly string[] Flake = { "....#....", ".#..#..#.", "..#.#.#..", "...###...", "#########", "...###...", "..#.#.#..", ".#..#..#.", "....#...." };
    public static readonly string[] Bolt = { "....###", "...###.", "..###..", ".###...", "######.", "...###.", "..###..", ".###...", ".##....", "##.....", "#......" };
    public static readonly string[] Drop = { "....#....", "....#....", "...###...", "...###...", "..#####..", ".#######.", ".#######.", ".##.####.", ".##..###.", "..#####.." };
    public static readonly string[] Oil = { "....#....", "...###...", "..#####..", "..#####..", "...###...", ".........", ".#######.", "#########", ".#######." };
    public static readonly string[] Cross = { "##.....##", "###...###", ".###.###.", "..#####..", "...###...", "..#####..", ".###.###.", "###...###", "##.....##" };
    public static readonly string[] Skull = { "..#####..", ".#######.", "#########", "#..###..#", "#..###..#", "####.####", ".#######.", "..#.#.#..", "..#.#.#.." };
    public static readonly string[] Star = { "....#....", "....#....", "...###...", "#########", ".#######.", "..#####..", "..#####..", ".###.###.", ".#.....#." };
    public static readonly string[] Rise = { "...#...", "..###..", ".##.##.", "##...##", "...#...", "..###..", ".##.##.", "##...##" };

    private static readonly string[] Mouse = { ".##.##.", "###.###", "###.###", ".......", "#######", "#######", ".#####." };
    private static readonly string[] LeftButton = { ".##....", "###....", "###...." }, RightButton = { "....##.", "....###", "....###" };

    /// <summary>A sign with its middle at <paramref name="center"/>.</summary>
    public static void Draw(Rid c, Vector2 center, string[] shape, Color color, float pixel = Ink.U) =>
        Ink.Bitmap(c, Ink.Snap(center - new Vector2(shape[0].Length, shape.Length) * pixel / 2f), color, pixel, shape);

    public static string[] Of(DamageType type) => type switch
    {
        DamageType.Fire => Flame,
        DamageType.Cold => Flake,
        DamageType.Lightning => Bolt,
        DamageType.Shadow => Cross,
        DamageType.Holy => Star,
        _ => Skull,
    };

    /// <summary>A mouse with the left or the right button in red.</summary>
    public static void DrawMouse(Rid c, Vector2 center, bool right)
    {
        Draw(c, center, Mouse, Ink.Quiet);
        Ink.Bitmap(c, Ink.Snap(center - new Vector2(7f, 7f)), Ink.Red.Light, Ink.U, right ? RightButton : LeftButton);
    }

    /// <summary>What to press, <paramref name="center"/> in the middle of it: the letter, or the mouse button.</summary>
    public static void DrawKey(CanvasItem on, Vector2 center, string key)
    {
        if (key is "LMB" or "RMB")
        {
            DrawMouse(on.GetCanvasItem(), center, key == "RMB");
        }
        else if (key.Length > 0)
        {
            UiTheme.Write(on, center + new Vector2(-40f, 6f), key, Ink.Quiet, UiTheme.Letter.Text, HorizontalAlignment.Center, 80f);
        }
    }

    /// <summary>A diamond that fills from its foot: a charge on its way.</summary>
    public static void DrawCharge(Rid c, Vector2 at, float radius, float fill)
    {
        Ink.Diamond(c, at, radius + Ink.U, Ink.Black);
        Ink.Diamond(c, at, radius, fill >= 1f ? Ink.White : Ink.Ash.Light);
        if (fill is > 0f and < 1f)
        {
            int n = Mathf.RoundToInt(radius / Ink.U), full = Mathf.RoundToInt(2 * n * fill);
            for (int y = n - full; y < n; y++)
            {
                float half = n - (y < 0 ? -y - 1 : y);
                Ink.Px(c, at.X - half * Ink.U, at.Y + y * Ink.U, half * 2f * Ink.U, Ink.U, Ink.Quiet);
            }
        }
    }
}
