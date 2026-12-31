#nullable enable
using System.Collections.Generic;
using Godot;
using ArpgGame.View3D;

namespace ArpgGame.Combat;

/// <summary>What a skill draws on the floor for a moment: only a picture (resources/shaders/floor_mark.gdshader), under
/// everybody's feet. Its size is the skill's own, so what is drawn is what it hits.</summary>
public partial class FloorMark : Node2D
{
    /// <summary>The order is the shader's.</summary>
    public enum Look
    {
        SplitGround,
        BrokenGround,
        Frost,
        Falling,
        Burnt,
        Oil,
        FireWave,
        Scorch,
        Blood,
        Bolts,
    }

    private static readonly StringName AgeName = "age";
    private static readonly List<FloorMark> Alive = new();

    /// <summary>Radius of the mark, or length of the crack, in pixels.</summary>
    public float Reach { get; private init; }

    public Look Shape { get; private init; }

    private ShaderMaterial _material = null!;
    private float _age;
    private float _life;
    private float _side;

    /// <param name="reach">Radius of the mark; for a crack, its length from <paramref name="at"/> along <paramref name="way"/>.</param>
    /// <param name="width">Of the crack's lane.</param>
    public static FloorMark Spawn(Node parent, Look look, Vector2 at, float reach, float life, Vector2 way = default, float width = 0f)
    {
        float side = 2f * Mathf.Ceil(reach + (look == Look.SplitGround ? width / 2f : 0f) + 2f);
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://resources/shaders/floor_mark.gdshader") };
        material.SetShaderParameter("look", (int)look);
        material.SetShaderParameter("life", life);
        material.SetShaderParameter("reach", reach);
        material.SetShaderParameter("width", width);
        material.SetShaderParameter("way", way == default ? Vector2.Right : way.Normalized());
        material.SetShaderParameter("side", side);
        material.SetShaderParameter("seed", GD.Randf() * 90f);
        var mark = new FloorMark { Material = material, _material = material, _life = life, _side = side, Reach = reach, Shape = look, ZIndex = -1 };
        parent.AddChild(mark);
        mark.GlobalPosition = at.Round();
        return mark;
    }

    /// <summary>Whether one like it has just been drawn on almost the same spot. A pack that bursts at once would
    /// otherwise lay thirty of them on top of each other (docs/design/performance.md -> "Mass deaths").</summary>
    public static bool Covered(Look look, Vector2 at, float reach)
    {
        foreach (FloorMark m in Alive)
        {
            if (m.Shape == look && m._age < 0.2f && m.Reach >= reach && m.GlobalPosition.DistanceSquaredTo(at) < reach * reach * 0.16f)
            {
                return true;
            }
        }

        return false;
    }

    public override void _EnterTree() => Alive.Add(this);

    public override void _ExitTree() => Alive.Remove(this);

    public override void _Process(double delta)
    {
        _age += (float)delta;
        if (_age >= _life)
        {
            QueueFree();
            return;
        }

        _material.SetShaderParameter(AgeName, _age);
    }

    /// <summary>Drawn tile by tile, so that none of it hangs over the void outside the level.</summary>
    public override void _Draw()
    {
        const float tile = VoxelStage.PixelsPerMeter;
        VoxelStage? stage = VoxelStage.Of(this);
        var all = new Rect2(GlobalPosition - Vector2.One * _side / 2f, Vector2.One * _side);
        for (float y = Mathf.Floor(all.Position.Y / tile) * tile; y < all.End.Y; y += tile)
        {
            float from = float.NaN;
            for (float x = Mathf.Floor(all.Position.X / tile) * tile; x < all.End.X + tile; x += tile)
            {
                bool there = x < all.End.X && (stage is null || stage.IsBuilt(new Vector2(x + tile / 2f, y + tile / 2f)));
                if (there && float.IsNaN(from))
                {
                    from = x;
                }
                else if (!there && !float.IsNaN(from))
                {
                    Strip(new Rect2(from, y, x - from, tile).Intersection(all), all.Position);
                    from = float.NaN;
                }
            }
        }
    }

    private void Strip(Rect2 part, Vector2 corner)
    {
        Vector2[] points = { part.Position, new(part.End.X, part.Position.Y), part.End, new(part.Position.X, part.End.Y) };
        DrawPolygon(System.Array.ConvertAll(points, p => p - GlobalPosition), new[] { Colors.White }, System.Array.ConvertAll(points, p => (p - corner) / _side));
    }
}
