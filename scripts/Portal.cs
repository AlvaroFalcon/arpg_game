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
            UI.UiTheme.Write(this, new Vector2(-240f, -70f), Caption, UI.Ink.White, UI.UiTheme.Letter.Text, HorizontalAlignment.Center, 480f, outlined: true);
        }
    }
}
