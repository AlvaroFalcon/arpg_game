#nullable enable
using System.Collections.Generic;
using Godot;
using ArpgGame.View3D;

namespace ArpgGame.Combat;

/// <summary>
/// Runtime instance of an <see cref="Skills.OrbitSkillDefinition"/> cast: a set
/// of blades circling an anchor (the caster) that damage whatever they touch.
/// Follows the anchor rather than being its child so it can outlive a dead
/// caster for a frame without crashing, and so it does not inherit the
/// caster's sprite flip. They are drawn on a sheet that lies in the 3D world at the
/// height of the hands (resources/shaders/orbit.gdshader), like a blow
/// (<see cref="SlashEffect"/>); without a 3D view (tests) there is nothing to see.
/// </summary>
[GlobalClass]
public partial class OrbitBlades : Node2D
{
    private const float HandsMetres = 0.45f;

    private static readonly StringName AngleName = "angle";
    private static readonly StringName DrawnName = "drawn";
    private static readonly StringName GoneName = "gone";

    public Node2D? Anchor;
    public int Count = 2;
    public float Radius = 70f;
    public float Duration = 4f;
    public float AngularSpeed = 3.5f;
    public float HitRadius = 14f;
    public float HitCooldown = 0.5f;
    public HitProfile Hit = new();

    /// <summary>How long a blade is drawn: across the circle it hits, or less if there are so many that they would touch.</summary>
    public float Length => Mathf.Min(2f * HitRadius + 2f, 0.9f * Mathf.Tau * Radius / Mathf.Max(1, Count));

    private float _elapsed;
    private float _angle;
    private readonly Dictionary<ulong, float> _lastHit = new();
    private MeshInstance3D? _sheet;
    private ShaderMaterial? _look;

    public override void _Ready()
    {
        if (Count < 1 || VoxelStage.Of(this) is not { } stage)
        {
            return;
        }

        float side = 2f * Mathf.Ceil(Radius + Length);
        _look = new ShaderMaterial { Shader = GD.Load<Shader>("res://resources/shaders/orbit.gdshader") };
        _look.SetShaderParameter("blades", (float)Count);
        _look.SetShaderParameter("reach", Radius);
        _look.SetShaderParameter("turn", AngularSpeed < 0f ? -1f : 1f);
        _look.SetShaderParameter("size", Length);
        _look.SetShaderParameter("side", side);
        _look.SetShaderParameter("seed", GD.Randf() * 50f);
        _look.SetShaderParameter(DrawnName, 0f);
        _sheet = new MeshInstance3D
        {
            Mesh = new PlaneMesh { Size = Vector2.One * side / VoxelStage.PixelsPerMeter },
            MaterialOverride = _look,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Visible = false,
        };
        stage.World.AddChild(_sheet);
    }

    public override void _Process(double delta)
    {
        if (_sheet is null || _look is null || Anchor is null || !IsInstanceValid(Anchor))
        {
            return;
        }

        _sheet.Visible = true;
        _sheet.Position = VoxelStage.Ground(Anchor.GlobalPosition.Round(), HandsMetres);
        _look.SetShaderParameter(AngleName, _angle);
        _look.SetShaderParameter(DrawnName, Mathf.Min(1f, _elapsed / 0.2f));
        _look.SetShaderParameter(GoneName, Mathf.Clamp(1f - (Duration - _elapsed) / 0.3f, 0f, 1f));
    }

    public override void _ExitTree()
    {
        if (IsInstanceValid(_sheet))
        {
            _sheet!.QueueFree();
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _elapsed += dt;
        if (_elapsed >= Duration || Anchor is null || !IsInstanceValid(Anchor))
        {
            QueueFree();
            return;
        }

        GlobalPosition = Anchor.GlobalPosition;
        _angle += AngularSpeed * dt;

        float now = _elapsed;
        // One scan of the hostiles per frame for all the blades (a blade's hits are
        // all within Radius + HitRadius of the centre), and none on a co-op client,
        // which never resolves damage — docs/design/performance.md -> "Co-op".
        List<Health>? near = Net.NetMode.ClientSide ? null : CombatQuery.HostilesInRadius(GetTree(), GlobalPosition, Radius + HitRadius + 12f, Hit.Faction, 0f);
        if (near is null)
        {
            return;
        }

        float reach = HitRadius + 12f;
        for (int i = 0; i < Count; i++)
        {
            Vector2 offset = Vector2.Right.Rotated(_angle + Mathf.Tau * i / Count) * Radius;
            Vector2 at = GlobalPosition + offset;
            foreach (Health health in near)
            {
                // Same test HostilesInRadius(at, HitRadius) makes, on the short list.
                if (health.IsDead || health.GetParent() is not Node2D body || at.DistanceSquaredTo(body.GlobalPosition) > reach * reach)
                {
                    continue;
                }

                ulong id = health.GetInstanceId();
                if (_lastHit.TryGetValue(id, out float last) && now - last < HitCooldown)
                {
                    continue;
                }

                _lastHit[id] = now;
                health.TakeDamage(Hit.BuildPayload(offset.Normalized()));
            }
        }
    }
}
