#nullable enable
using System.Globalization;
using Godot;

namespace ArpgGame.View3D;

/// <summary>
/// The Octopath-style variant of the HD-2D view (experiment, docs/design/art-pipeline.md -> "Diorama view"):
/// a real perspective camera over a foreshortened floor, taller walls, warm lights in a
/// dimmer world and a stronger miniature blur. Off unless the game runs with
/// <c>-- --diorama</c>; every number can be tried from the command line (<c>--dio-pitch=38</c>).
/// </summary>
public static class Diorama
{
    public static bool On { get; private set; }

    /// <summary>Degrees the camera looks down. 90 is straight down; the classic view draws its floor as if from there.</summary>
    public static float Pitch = 36f;

    /// <summary>Vertical field of view: small keeps the miniature look and the edges of the screen close to true size.</summary>
    public static float Fov = 26f;

    /// <summary>How much taller than the classic view the walls are.</summary>
    public static float WallHeight = 1.9f;

    public static float Blur = 0.12f;

    public static float Fog = 0.012f;

    static Diorama()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            On |= arg == "--diorama";
            Read(arg, "--dio-pitch=", ref Pitch);
            Read(arg, "--dio-fov=", ref Fov);
            Read(arg, "--dio-wall=", ref WallHeight);
            Read(arg, "--dio-blur=", ref Blur);
            Read(arg, "--dio-fog=", ref Fog);
        }
    }

    private static void Read(string arg, string name, ref float value)
    {
        if (arg.StartsWith(name) && float.TryParse(arg[name.Length..], NumberStyles.Float, CultureInfo.InvariantCulture, out float v))
        {
            value = v;
        }
    }
}
