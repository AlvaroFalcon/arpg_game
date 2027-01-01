#nullable enable
using Godot;

namespace ArpgGame.Core;

/// <summary>The four-direction rule every figure shares (docs/design/art-pipeline.md -> "Four
/// directions"): which view of its sheet to show for the way it faces.</summary>
public static class Facing
{
    public const string Front = "";
    public const string Side = "_side";
    public const string Back = "_up";

    /// <summary>The animation suffix for facing <paramref name="toward"/>: the profile (mirrored for
    /// left), the front or the back. <paramref name="current"/> holds on past the diagonal by
    /// <paramref name="hold"/> (1.3: about 7 degrees), so diagonals don't flicker between two views.</summary>
    public static string For(string current, Vector2 toward, float hold = 1.3f)
    {
        float ax = Mathf.Abs(toward.X);
        float ay = Mathf.Abs(toward.Y);
        bool side = current == Side ? ax * hold >= ay : ax > ay * hold;
        return side ? Side : toward.Y < 0f ? Back : Front;
    }
}
