#nullable enable
using Godot;

namespace ArpgGame.View3D;

/// <summary>
/// The voxel body of one 2D sprite — docs/design/art-pipeline.md -> "Voxels".
/// Follows the sprite's owner every frame: position (feet on the ground, or
/// floating for projectiles), facing (FlipH mirrors the model), rotation
/// (projectiles yaw with their flight), scale, visibility, and the animation
/// frame (it shows the voxel mesh of whichever frame the 2D sprite is on).
/// The 2D sprite itself is made transparent but keeps running, so every
/// gameplay script that drives sprites keeps working untouched. Hit flashes
/// and tints on the sprite's Modulate become a colour overlay.
/// </summary>
public partial class VoxelActor : Node3D
{
    /// <summary>How far upright models lean back from the camera (the camera pitch would be a full billboard facing it).
    /// Only in the picture: their shader keeps their depth upright (resources/shaders/upright.gdshaderinc).</summary>
    public const float LeanDegrees = 30f;

    /// <summary>Tools (look comparison): every figure flat, even those that still have a voxel model.</summary>
    public static bool ForceFlat;

    /// <summary>Meta set on a sprite shown as a flat figure (overhead bars, death bursts read it).</summary>
    public const string FlatMeta = "flat_figure";

    public AnimatedSprite2D Sprite = null!;

    /// <summary>Shown as its 2D frame on a camera-facing plane (docs/design/art-pipeline.md ->
    /// "HD-2D with flat figures") instead of a voxel model. Set by <see cref="VoxelStage.Track"/>.</summary>
    public bool Flat;

    private Sprite3D? _paper;

    /// <summary>Upright figures: they face the camera but count as standing where their feet are
    /// (resources/shaders/figure.gdshader). One material per sprite sheet, shared by all who wear it.</summary>
    private static readonly System.Collections.Generic.Dictionary<Texture2D, ShaderMaterial> Sheets = new();
    private ShaderMaterial? _standing;
    public VoxelStage Stage = null!;

    private MeshInstance3D _mesh = null!;
    private Material? _overlay;
    private float _height;
    private bool _flat;
    private Node2D _anchor = null!;
    private Player? _player;

    // The mesh is resolved only when the sprite's frames, animation or frame change
    // (its signals), never polled: reading Sprite.Animation allocates a StringName, and
    // the old per-frame lookup built strings (docs/design/performance.md -> "Frame budget pass", I3).
    // A frame change only re-indexes the current animation's meshes; the animation (a
    // new StringName on every read) is read again only when it or the frames change.
    private bool _meshDirty = true;
    private bool _animDirty = true;
    private SpriteFrames? _frames;
    private StringName? _anim;
    private Mesh?[]? _animMeshes;
    private int _frame;

    // The overlay state last written, so a plain or unchanged tint costs no engine call.
    private bool _plain;
    private bool _overlayOn;
    private float _transparency = -1f;
    private Color _overlayColor = new(-1f, -1f, -1f, -1f);

    /// <summary>Voxel models that stand (prop.gdshader): their tint has to stand in the same place (prop_tint.gdshader).</summary>
    private bool _stands;
    private static readonly StringName TintName = "tint";

    public override void _Ready()
    {
        _mesh = new MeshInstance3D { CastShadow = GeometryInstance3D.ShadowCastingSetting.On };
        AddChild(_mesh);
        if (Flat || ForceFlat)
        {
            _paper = NewPaper();
            AddChild(_paper);
            _mesh.Visible = false;
            Sprite.SetMeta(FlatMeta, true);
        }
        Sprite.SelfModulate = new Color(1f, 1f, 1f, 0f);

        // Projectiles and orbs fly at chest height and turn with their heading.
        // Feet: a physics body's origin (players, monsters, projectiles, dummies);
        // a free-standing sprite (props placed in a scene) is its own anchor.
        Node? owner = Sprite.GetParent();
        _stands = Sprite.SpriteFrames?.ResourcePath.StartsWith("res://assets/sprites/props/") == true;
        _flat = owner is Combat.Projectile or Combat.BossBullet;
        _height = _flat ? 0.45f : 0f;
        _anchor = owner is CollisionObject2D or Combat.BossBullet ? (Node2D)owner : Sprite;
        _player = owner as Player;
        Sprite.SpriteFramesChanged += MarkAnimDirty;
        Sprite.AnimationChanged += MarkAnimDirty;
        Sprite.FrameChanged += MarkMeshDirty;
    }

    /// <summary>The sheet a flat figure is drawn on. What flies, and who lies on the floor, wears the engine's own material
    /// for it (<see cref="FxWarmup"/> draws one first).</summary>
    public static Sprite3D NewPaper() => new()
    {
        TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest,
        Shaded = true,
        AlphaCut = SpriteBase3D.AlphaCutMode.Discard,
        CastShadow = GeometryInstance3D.ShadowCastingSetting.On,
        PixelSize = 1f / 16f,
        DoubleSided = true,
        Layers = VoxelStage.FigureLayer,
    };

    public override void _ExitTree()
    {
        if (IsInstanceValid(Sprite))
        {
            Sprite.SpriteFramesChanged -= MarkAnimDirty;
            Sprite.AnimationChanged -= MarkAnimDirty;
            Sprite.FrameChanged -= MarkMeshDirty;
        }
    }

    private void MarkMeshDirty() => _meshDirty = true;

    private void MarkAnimDirty() => _animDirty = _meshDirty = true;

    /// <summary>The 2D frame shown now on a flat figure (death bursts).</summary>
    public Texture2D? CurrentFrame => _paper?.Texture;

    /// <summary>The mesh shown now (tests).</summary>
    public Mesh? CurrentMesh => _mesh.Mesh;

    public override void _Process(double delta)
    {
        long t0 = Tools.Perf.BeginAlloc(out long b0);
        Follow();
        Tools.Perf.EndAlloc(Tools.Perf.K.VoxActor, t0, b0);
    }

    private void Follow()
    {
        if (!IsInstanceValid(Sprite) || !Sprite.IsInsideTree() || !IsInstanceValid(_anchor))
        {
            QueueFree();
            return;
        }

        Visible = Sprite.IsVisibleInTree();
        if (!Visible)
        {
            return;
        }

        if (_meshDirty)
        {
            long tm = Tools.Perf.Begin();
            _meshDirty = false;
            if (_animDirty)
            {
                _animDirty = false;
                _frames = Sprite.SpriteFrames;
                _anim = Sprite.Animation;
                _animMeshes = VoxelLibrary.MeshesFor(_frames, _anim);
            }

            _frame = Sprite.Frame;
            if (_paper is not null && _frames is not null && _anim is not null && _frames.GetFrameTexture(_anim, _frame) is { } tex)
            {
                _paper.Texture = tex;
                _standing = SheetOf(tex);
                // Feet on the origin like the voxel models (bottom-centre).
                _paper.Offset = new Vector2(0f, _flat ? 0f : tex.GetHeight() / 2f);
            }

            _mesh.Mesh = _animMeshes is { Length: > 0 } meshes ? meshes[Mathf.Clamp(_frame, 0, meshes.Length - 1)] : null;
            Tools.Perf.End(Tools.Perf.K.VoxMeshFor, tm);
        }

        float s = Mathf.Abs(Sprite.GlobalScale.X) / 2f;
        var scale = new Vector3(Sprite.FlipH ? -s : s, s, s);
        // Projectiles lie flat like their 2D sprite (sprite-up = screen-up = far)
        // and yaw with the heading: a 2D clockwise rotation θ is a yaw of -θ.
        // Upright figures cancel the stage's depth stretch and lean back, away from
        // the camera (most of the way to an HD-2D billboard), so faces read
        // instead of the tops of heads.
        // A downed co-op player lies on the ground on its side (docs/design/multiplayer.md -> "Deaths").
        bool lying = _player is { ShowsDowned: true };
        Basis basis = _flat || lying
            ? new Basis(Vector3.Up, -Sprite.GlobalRotation) * new Basis(Vector3.Right, -Mathf.Pi / 2f)
            : Basis.FromScale(new Vector3(1f, 1f, VoxelStage.SinPitch)) * new Basis(Vector3.Right, -Mathf.DegToRad(LeanDegrees));
        Vector2 feet = _anchor.GlobalPosition;
        if (lying && _anim is not null && _frames?.GetFrameTexture(_anim, _frame) is { } frame)
        {
            // The model stands on its feet (bottom-centre origin): lying, the body would
            // stretch out beside the revive ring. Centre it on the player instead.
            feet -= Vector2.Up.Rotated(Sprite.GlobalRotation) * frame.GetHeight() * Mathf.Abs(Sprite.GlobalScale.Y) * 0.4f;
        }

        Transform = new Transform3D(basis * Basis.FromScale(scale), VoxelStage.Ground(feet, lying ? VoxelLibrary.FloorThickness + 0.03f : _height));
        if (_paper is not null)
        {
            _paper.Modulate = Sprite.Modulate * _anchor.Modulate;
            if (_flat || lying)
            {
                // Projectiles and downed players lie on the ground, like their voxel models did.
                _paper.FlipH = false; // the actor's own scale already mirrors it
                _paper.Billboard = BaseMaterial3D.BillboardModeEnum.Disabled;
                Wear(null);
                _paper.TopLevel = false;
                _paper.Transform = Transform3D.Identity;
                _paper.Scale = new Vector3(1f, 1f, 1f);
            }
            else
            {
                // Upright: faces the camera exactly, at the 2D sprite's size, feet just above
                // the floor slabs. The shader does it; the billboard mode is for culling.
                _paper.FlipH = Sprite.FlipH;
                _paper.Billboard = BaseMaterial3D.BillboardModeEnum.Enabled;
                Wear(_standing);
                _paper.TopLevel = true;
                _paper.GlobalTransform = new Transform3D(Basis.FromScale(new Vector3(s, s, s)), GlobalPosition + new Vector3(0f, 0.15f, 0f));
            }

            return;
        }

        ApplyModulate(Sprite.Modulate * _anchor.Modulate);
    }

    private void Wear(ShaderMaterial? material)
    {
        if (_worn != material)
        {
            _paper!.MaterialOverride = _worn = material;
        }
    }

    private ShaderMaterial? _worn;

    private static ShaderMaterial SheetOf(Texture2D frame)
    {
        Texture2D sheet = frame is AtlasTexture { Atlas: { } atlas } ? atlas : frame;
        if (!Sheets.TryGetValue(sheet, out ShaderMaterial? material))
        {
            Sheets[sheet] = material = new ShaderMaterial { Shader = GD.Load<Shader>("res://resources/shaders/figure.gdshader") };
            material.SetShaderParameter("art", sheet);
        }

        return material;
    }

    /// <summary>Hit flashes (bright modulate), tints (rarity, ailments) and fades.</summary>
    private void ApplyModulate(Color m)
    {
        bool plain = Mathf.IsEqualApprox(m.R, 1f) && Mathf.IsEqualApprox(m.G, 1f) && Mathf.IsEqualApprox(m.B, 1f) && Mathf.IsEqualApprox(m.A, 1f);
        if (plain)
        {
            if (!_plain)
            {
                _plain = true;
                _overlayOn = false;
                _transparency = 0f;
                _mesh.MaterialOverlay = null;
                _mesh.Transparency = 0f;
            }

            return;
        }

        _plain = false;
        float brightness = (m.R + m.G + m.B) / 3f;
        // Hit flash: white over the model; otherwise the tint.
        Color albedo = brightness > 1.05f
            ? new Color(1f, 1f, 1f, Mathf.Clamp((brightness - 1f) * 0.9f, 0f, 0.85f))
            : new Color(m.R, m.G, m.B, 0.28f);
        _overlay ??= _stands
            ? new ShaderMaterial { Shader = GD.Load<Shader>("res://resources/shaders/prop_tint.gdshader") }
            : new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                BlendMode = BaseMaterial3D.BlendModeEnum.Mix,
            };
        if (albedo != _overlayColor)
        {
            _overlayColor = albedo;
            if (_overlay is ShaderMaterial standing)
            {
                standing.SetShaderParameter(TintName, albedo);
            }
            else
            {
                ((StandardMaterial3D)_overlay).AlbedoColor = albedo;
            }
        }

        if (!_overlayOn)
        {
            _overlayOn = true;
            _mesh.MaterialOverlay = _overlay;
        }

        float transparency = 1f - Mathf.Clamp(m.A, 0f, 1f);
        if (transparency != _transparency)
        {
            _transparency = transparency;
            _mesh.Transparency = transparency;
        }
    }
}
