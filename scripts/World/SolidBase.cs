#nullable enable
using Godot;
using ArpgGame.Combat;

namespace ArpgGame.World;

/// <summary>
/// The patch of floor something standing in the town takes up: bodies stop at it, and clicked walks go around
/// it (docs/design/hideout.md -> "What stands is solid"). Its corners are cut, so whoever brushes past slides
/// along instead of catching.
/// </summary>
public sealed partial class SolidBase : StaticBody2D
{
    public const string Group = "town_solids";

    /// <summary>In pixels around this node.</summary>
    public Rect2 Area { get; private set; }

    public Rect2 WorldArea => new(GlobalPosition + Area.Position, Area.Size);

    /// <param name="low">Stops steps but not projectiles, like water does.</param>
    public static SolidBase Of(Rect2 area, bool low = false)
    {
        Vector2 a = area.Position, b = area.End;
        float cut = Mathf.Min(area.Size.X, area.Size.Y) * 0.3f;
        var body = new SolidBase
        {
            Name = "Base", Area = area, CollisionMask = 0,
            CollisionLayer = low ? CollisionLayers.Hazard : CollisionLayers.World,
        };
        body.AddChild(new CollisionShape2D
        {
            Shape = new ConvexPolygonShape2D
            {
                Points = new Vector2[]
                {
                    new(a.X + cut, a.Y), new(b.X - cut, a.Y), new(b.X, a.Y + cut), new(b.X, b.Y - cut),
                    new(b.X - cut, b.Y), new(a.X + cut, b.Y), new(a.X, b.Y - cut), new(a.X, a.Y + cut),
                },
            },
        });
        body.AddToGroup(Group);
        return body;
    }
}
