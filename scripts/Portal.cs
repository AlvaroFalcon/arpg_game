#nullable enable
using Godot;

namespace ArpgGame;

/// <summary>A tear between realities: the way into a run, and home from one.</summary>
public partial class Portal : Node2D
{
    /// <summary>A line floating over the portal ("Portal home: walk in to leave with your reward").</summary>
    public string Caption { get; set; } = "";

    public override void _Ready()
    {
        AnimatedSprite2D sprite = World.PropArt.Standing("props/portal");
        sprite.Position = new Vector2(0f, 18f);
        AddChild(sprite);
    }

    public override void _Draw()
    {
        if (Caption.Length > 0)
        {
            Font font = ThemeDB.FallbackFont;
            DrawString(font, new Vector2(-219f, -69f), Caption, HorizontalAlignment.Center, 440f, 15, new Color(0f, 0f, 0f, 0.85f));
            DrawString(font, new Vector2(-220f, -70f), Caption, HorizontalAlignment.Center, 440f, 15, new Color(1f, 0.92f, 0.7f));
        }
    }
}
