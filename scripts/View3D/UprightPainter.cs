#nullable enable
using System;
using Godot;

namespace ArpgGame.View3D;

/// <summary>Drawn over someone's feet facing the player, not lying on the floor: bars, marks, beams of
/// light (docs/design/art-pipeline.md -> "Diorama view"). A child of whoever it belongs to.</summary>
public interface IUpright
{
}

/// <summary>The part of a node's drawing that stands up, when the rest lies on the floor.</summary>
public partial class UprightPainter : Node2D, IUpright
{
    public Action<CanvasItem>? Paint;

    public override void _Draw() => Paint?.Invoke(this);
}
