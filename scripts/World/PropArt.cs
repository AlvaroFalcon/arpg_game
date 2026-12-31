#nullable enable
using Godot;

namespace ArpgGame.World;

/// <summary>Sprites of things that stand on the floor (assets/sprites/, sculpted by tools/art/sculpt).</summary>
public static class PropArt
{
    /// <summary>A sprite standing on the node's origin (drawn above it in 2D; the voxel view stands
    /// its model on the same point). <paramref name="path"/>: under assets/sprites/, no extension.</summary>
    public static AnimatedSprite2D Standing(string path, string animation = "idle")
    {
        var sprite = GD.Load<PackedScene>($"res://assets/sprites/{path}.tscn").Instantiate<AnimatedSprite2D>();
        float h = sprite.SpriteFrames?.GetFrameTexture(animation, 0)?.GetHeight() ?? 0f;
        sprite.Offset = new Vector2(0f, -h / 2f);
        sprite.Autoplay = animation; // the scene's own would take over once it is in the tree
        sprite.Play(animation);
        return sprite;
    }
}
