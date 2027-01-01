#nullable enable
using Godot;
using ArpgGame.View3D;

namespace ArpgGame.Combat;

/// <summary>
/// The picture of a melee blow: a cut, a stab or a thrust of lightning that crosses the arc it hits, gone in a quarter of
/// a second (docs/design/skill-art.md); also the light from where a Blink leaves to where it arrives. It lies in the 3D world at the height of the hands (resources/shaders/swing.gdshader);
/// without a 3D view (tests) there is nothing to see, only the node.
/// </summary>
public partial class SlashEffect : Node2D
{
    private const float Lifetime = 0.24f;
    private const float HandsMetres = 0.45f;
    private const float WaistMetres = 0.95f;

    private static readonly StringName AgeName = "age";

    // The palette's ramps (tools/art/sculpt/palette.json), dark to light.
    private static readonly Color[] Steel = Ramp("545a70", "848ea2", "b8c2cc", "e6ebea", "ffffff");
    private static readonly Color[] Warm = Ramp("8a2410", "d0451a", "f58a2a", "ffe6a8", "ffffff");
    private static readonly Color[] Frost = Ramp("1f4f9c", "3f8fe0", "83c6ff", "cdeeff", "ffffff");
    private static readonly Color[] Bolt = Ramp("9c5a12", "e09a24", "ffcf4f", "fff0a0", "ffffff");
    private static readonly Color[] Light = Ramp("1f4f9c", "3f8fe0", "7fe9ea", "c8fbf2", "ffffff");

    /// <summary>Every other cut comes back the other way.</summary>
    private static bool _back;

    private float _elapsed;
    private float _range;
    private float _arc;
    private Color _tint;
    private MeshInstance3D? _sheet;
    private ShaderMaterial? _stroke;

    // Read by the co-op host to replay the swing on clients.
    public float Range => _range;
    public float ArcDegrees => Mathf.RadToDeg(_arc);
    public Color Tint => _tint;
    public EffectLook Look { get; private set; }

    public static void Spawn(Node parent, Vector2 origin, Vector2 direction, float range, float arcDegrees, Color tint, EffectLook look = EffectLook.Plain)
    {
        var fx = new SlashEffect { _range = range, _arc = Mathf.DegToRad(arcDegrees), _tint = tint, Look = look };
        parent.AddChild(fx);
        fx.GlobalPosition = origin;
        fx.Rotation = direction.Angle();
        fx.Show(direction.Normalized());
    }

    private void Show(Vector2 way)
    {
        if (VoxelStage.Of(this) is not { } stage)
        {
            return;
        }

        _back = !_back;
        float side = 2f * Mathf.Ceil(_range + 6f);
        _stroke = new ShaderMaterial { Shader = GD.Load<Shader>("res://resources/shaders/swing.gdshader"), RenderPriority = 2 };
        _stroke.SetShaderParameter("look", Look switch { EffectLook.Stab => 1, EffectLook.Lightning => 2, EffectLook.Blink => 3, _ => 0 });
        _stroke.SetShaderParameter("reach", _range);
        _stroke.SetShaderParameter("half_arc", _arc / 2f);
        _stroke.SetShaderParameter("turn", _back ? -1f : 1f);
        _stroke.SetShaderParameter("way", Look == EffectLook.Stab ? way.Rotated(_back ? -0.16f : 0.16f) : way);
        _stroke.SetShaderParameter("side", side);
        _stroke.SetShaderParameter("seed", GD.Randf() * 50f);
        _stroke.SetShaderParameter("ramp", Look switch { EffectLook.Ice => Frost, EffectLook.Lightning => Bolt, EffectLook.Stab => Steel, EffectLook.Blink => Light, _ => Warm });
        _sheet = new MeshInstance3D
        {
            Mesh = new PlaneMesh { Size = Vector2.One * side / VoxelStage.PixelsPerMeter },
            MaterialOverride = _stroke,
            Position = VoxelStage.Ground(GlobalPosition.Round(), Look == EffectLook.Blink ? WaistMetres : HandsMetres),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        stage.World.AddChild(_sheet);
        if (Look == EffectLook.Ice)
        {
            SkillArt.IceAlong(this, GlobalPosition, way, _range, _arc, _back);
        }
        else if (Look == EffectLook.Blink)
        {
            SkillArt.Arrives(this, GlobalPosition, GlobalPosition + way * _range);
        }
    }

    public override void _Process(double delta)
    {
        _elapsed += (float)delta;
        if (_elapsed >= Lifetime)
        {
            QueueFree();
            return;
        }

        _stroke?.SetShaderParameter(AgeName, _elapsed / Lifetime);
    }

    public override void _ExitTree()
    {
        if (IsInstanceValid(_sheet))
        {
            _sheet!.QueueFree();
        }
    }

    private static Color[] Ramp(params string[] colours) => System.Array.ConvertAll(colours, c => new Color(c));
}
