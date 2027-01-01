#nullable enable
using System;
using Godot;
using ArpgGame.Enemies;

namespace ArpgGame.UI;

/// <summary>
/// An arrow at the edge of the screen pointing at something the camera does not show —
/// docs/design/bosses.md -> "Off-screen indicator". The HUDs track the boss with it (a
/// reality's guardian during its fight, the Rift's Colossus); it is generic so allies, the
/// exit portal or a quest can use it later.
///
/// A full-rect, click-through control on a HUD layer. Every frame it maps the target's
/// world position to the screen through the viewport's canvas transform (the Camera2D;
/// the voxel view lines up with it pixel for pixel). While that point is inside the
/// screen nothing is drawn; once it leaves, a badge sits where the line from the centre
/// of the screen to the target crosses the <see cref="Insets"/> rectangle, with an arrow
/// on its outer side. The insets keep it clear of the HUD's top bar and bottom vitals.
/// </summary>
public partial class OffscreenIndicator : Control
{
    /// <summary>What to point at; null (or a dead or freed enemy) hides the indicator.</summary>
    public Func<Node2D?> Target = () => null;

    /// <summary>True while something else covers the screen (the Tab map): no indicator.</summary>
    public Func<bool> Suppressed = () => false;

    /// <summary>Distance kept from each screen edge (left, top, right, bottom): the
    /// boss bar is at the top, the life globes and skills at the bottom.</summary>
    public (float Left, float Top, float Right, float Bottom) Insets = (56f, 130f, 56f, 170f);

    /// <summary>The target counts as on screen while it is this far inside the edge.</summary>
    public const float OnScreenMargin = 24f;

    public const float BadgeRadius = 15f;

    /// <summary>Whether the indicator is showing this frame (tests).</summary>
    public bool Showing { get; private set; }

    /// <summary>Where the badge is, in screen pixels, while <see cref="Showing"/> (tests).</summary>
    public Vector2 BadgeAt { get; private set; }

    /// <summary>Direction from the badge towards the target (unit vector).</summary>
    public Vector2 Pointing { get; private set; } = Vector2.Right;

    /// <summary>The target's last screen position, in pixels (tests).</summary>
    public Vector2 ScreenPoint { get; private set; }

    private float _time;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsPreset(LayoutPreset.FullRect);
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        bool was = Showing;
        Showing = false;

        Node2D? target = Target();
        if (target is not null && IsInstanceValid(target) && target.IsInsideTree() && !target.IsQueuedForDeletion()
            && target is not Enemy { Health.IsDead: true } && !Suppressed())
        {
            Vector2 screenSize = GetViewportRect().Size;
            Vector2 at = View3D.Diorama.ToScreen(GetViewport(), target.GlobalPosition);
            ScreenPoint = at;
            var screen = new Rect2(Vector2.Zero, screenSize);
            if (!screen.Grow(-OnScreenMargin).HasPoint(at))
            {
                var area = new Rect2(Insets.Left, Insets.Top, screenSize.X - Insets.Left - Insets.Right, screenSize.Y - Insets.Top - Insets.Bottom);
                if (area.Size.X > 0f && area.Size.Y > 0f)
                {
                    BadgeAt = EdgePoint(area, at);
                    Pointing = (at - BadgeAt).Normalized();
                    Showing = true;
                }
            }
        }

        if (Showing || was)
        {
            QueueRedraw();
        }
    }

    /// <summary>
    /// Where the line from the centre of <paramref name="area"/> to <paramref name="at"/>
    /// leaves the area (<paramref name="at"/> itself when it is inside).
    /// </summary>
    public static Vector2 EdgePoint(Rect2 area, Vector2 at)
    {
        if (area.HasPoint(at))
        {
            return at;
        }

        Vector2 c = area.GetCenter();
        Vector2 d = at - c;
        float t = float.MaxValue;
        if (d.X > 0f)
        {
            t = Mathf.Min(t, (area.End.X - c.X) / d.X);
        }
        else if (d.X < 0f)
        {
            t = Mathf.Min(t, (area.Position.X - c.X) / d.X);
        }

        if (d.Y > 0f)
        {
            t = Mathf.Min(t, (area.End.Y - c.Y) / d.Y);
        }
        else if (d.Y < 0f)
        {
            t = Mathf.Min(t, (area.Position.Y - c.Y) / d.Y);
        }

        return t == float.MaxValue ? c : c + d * Mathf.Clamp(t, 0f, 1f);
    }

    public override void _Draw()
    {
        if (!Showing)
        {
            return;
        }

        // The arrow steps out and back, so it reads as "over there" rather than as part of the HUD.
        Rid c = GetCanvasItem();
        Vector2 at = Ink.Snap(BadgeAt);
        Ink.Arrow(c, at + Pointing * (BadgeRadius + 11f + (_time % 0.8f < 0.4f ? 0f : Ink.U)), Pointing, 12f, Ink.Red.Light, Ink.Black);
        Ink.Disc(c, at, BadgeRadius + 3f, Ink.Black);
        Ink.Disc(c, at, BadgeRadius + 1f, Ink.Red.Base);
        HudGlyphs.Draw(c, at, HudGlyphs.Skull, Ink.OnRed);
    }
}
