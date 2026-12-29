#nullable enable
using System.Globalization;
using Godot;

namespace ArpgGame.View3D;

/// <summary>
/// The Octopath-style framing of the HD-2D view (docs/design/art-pipeline.md -> "Diorama view"): a real
/// perspective camera over a floor that is not stretched, taller walls, warm lights in a dimmer world and
/// a miniature blur. <c>-- --classic-view</c> runs the game with the previous framing, and every number can
/// be tried from the command line (<c>--dio-pitch=45</c>).
///
/// The game still simulates in 2D, so this class also answers where a point of the 2D world is on screen
/// and what the mouse points at. With the previous framing, in headless runs and in scenes without a 3D
/// stage, every answer is the plain 2D one.
/// </summary>
public static class Diorama
{
    public static readonly bool On = true;

    /// <summary>Degrees the camera looks down. 90 is straight down; the classic view draws its floor as if from there.</summary>
    public static readonly float Pitch = 53f;

    /// <summary>Vertical field of view: small keeps the miniature look and the edges of the screen close to true size.</summary>
    public static readonly float Fov = 26f;

    /// <summary>How much taller than the classic view the walls are.</summary>
    public static readonly float WallHeight = 1.9f;

    public static readonly float Blur = 0.12f;

    public static readonly float Fog = 0.012f;

    /// <summary>What lies on the floor in 2D (rings, warnings) is drawn round and the camera flattens it;
    /// the classic view has to draw it flat already.</summary>
    public static float RingSquash => On ? 1f : 0.5f;

    static Diorama()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            On &= arg != "--classic-view";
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

    // --- where things are on screen --------------------------------------------------------

    /// <summary>The floor's height in the 3D world, in 2D pixels: what the 2D world is drawn on.</summary>
    public const float FloorPx = VoxelLibrary.FloorThickness * VoxelStage.PixelsPerMeter;

    /// <summary>The camera of one frame, in the 2D world's units.</summary>
    public readonly struct Lens
    {
        /// <summary>The 2D point in the middle of the screen, the zoom and the screen's size (interface units).</summary>
        public readonly Vector2 Center;
        public readonly float Zoom;
        public readonly Vector2 Screen;

        /// <summary>From the camera to <see cref="Center"/>, in world pixels, and the sine and cosine of the pitch.</summary>
        public readonly float Distance;
        public readonly float Sin;
        public readonly float Cos;

        public Lens(Vector2 center, float zoom, Vector2 screen)
        {
            Center = center;
            Zoom = Mathf.Max(0.01f, zoom);
            Screen = screen;
            // As far as makes the middle of the screen the size it is in 2D.
            Distance = screen.Y / Zoom / 2f / Mathf.Tan(Mathf.DegToRad(Fov) / 2f);
            Sin = Mathf.Sin(Mathf.DegToRad(Pitch));
            Cos = Mathf.Cos(Mathf.DegToRad(Pitch));
        }

        /// <summary>How far in front of the camera a floor point is; what is behind it counts as very near.</summary>
        private float Depth(float south) => Mathf.Max(Distance * 0.05f, Distance - FloorPx * Sin - south * Cos);

        /// <summary>The size something standing at <paramref name="world"/> has, next to its size in the middle of the screen.</summary>
        public float ScaleAt(Vector2 world) => Distance / Depth(world.Y - Center.Y);

        public Vector2 ToScreen(Vector2 world)
        {
            Vector2 d = world - Center;
            float k = Distance * Zoom / Depth(d.Y);
            return Screen / 2f + new Vector2(d.X, d.Y * Sin - FloorPx * Cos) * k;
        }

        /// <summary>Where the screen's own flat canvas has to draw something for it to be seen over
        /// <paramref name="world"/>, <paramref name="above"/> its feet.</summary>
        public Vector2 ToFlat(Vector2 world, Vector2 above = default) =>
            Center + (ToScreen(world) - Screen / 2f) / Zoom + above * ScaleAt(world);

        public Vector2 ToWorld(Vector2 screen)
        {
            Vector2 s = (screen - Screen / 2f) / (Distance * Zoom);
            // Never up to the horizon: a mouse there would aim at infinity.
            float slope = Mathf.Max(0.05f, Sin + s.Y * Cos);
            float south = (FloorPx * Cos + s.Y * (Distance - FloorPx * Sin)) / slope;
            return Center + new Vector2(s.X * Depth(south), south);
        }

        /// <summary>The rectangle of the 2D world that holds everything the screen shows.</summary>
        public Rect2 View
        {
            get
            {
                Vector2 far = ToWorld(Vector2.Zero);
                Vector2 near = ToWorld(Screen);
                float half = Mathf.Max(Center.X - far.X, near.X - Center.X);
                return new Rect2(Center.X - half, far.Y, half * 2f, near.Y - far.Y);
            }
        }
    }

    /// <summary>True while <paramref name="viewport"/> shows its scene through the diorama camera.</summary>
    public static bool Shows(Viewport? viewport) =>
        On && viewport is not null && DioramaOverlay.Current is { } overlay && GodotObject.IsInstanceValid(overlay) && overlay.Screen == viewport;

    /// <summary>The camera as it is now: the 3D one and everything 2D over it follow the scene's Camera2D.</summary>
    public static Lens LensOf(Viewport viewport)
    {
        Transform2D canvas = viewport.CanvasTransform;
        Vector2 screen = viewport.GetVisibleRect().Size;
        return new Lens(canvas.AffineInverse() * (screen / 2f), canvas.X.X, screen);
    }

    /// <summary>Where a point of the 2D world is on screen (interface units), or something
    /// <paramref name="above"/> it (world pixels, y up is negative, as in 2D).</summary>
    public static Vector2 ToScreen(Viewport viewport, Vector2 world, Vector2 above = default)
    {
        if (!Shows(viewport))
        {
            return viewport.CanvasTransform * (world + above);
        }

        Lens lens = LensOf(viewport);
        return lens.ToScreen(world) + above * (lens.ScaleAt(world) * lens.Zoom);
    }

    /// <summary>The point of the 2D world under the mouse: use it instead of GetGlobalMousePosition for
    /// anything that aims, walks or picks.</summary>
    public static Vector2 Mouse(CanvasItem from)
    {
        Viewport viewport = from.GetViewport();
        return Shows(viewport) ? LensOf(viewport).ToWorld(viewport.GetMousePosition()) : from.GetGlobalMousePosition();
    }

    /// <summary>The rectangle of the 2D world that <paramref name="viewport"/> shows.</summary>
    public static Rect2 View(Viewport viewport) =>
        Shows(viewport) ? LensOf(viewport).View : viewport.CanvasTransform.AffineInverse() * viewport.GetVisibleRect();

    /// <summary>The size of a rectangle around the player that holds all a screen of
    /// <paramref name="screen"/> shows of the world (co-op: a guest tells it to the host).</summary>
    public static Vector2 ViewSize(Vector2 screen, bool drawn)
    {
        if (!On || !drawn)
        {
            return screen;
        }

        Rect2 view = new Lens(Vector2.Zero, 1f, screen).View;
        return new Vector2(view.Size.X, 2f * Mathf.Max(-view.Position.Y, view.End.Y));
    }
}
