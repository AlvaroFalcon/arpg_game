#nullable enable
using System.Collections.Generic;
using Godot;
using ArpgGame.Items;
using ArpgGame.Run;

namespace ArpgGame.View3D;

/// <summary>
/// Puts what the game draws in 2D over the diorama view's 3D world (docs/design/art-pipeline.md ->
/// "Diorama view"). Gameplay code keeps drawing in the flat 2D world; here it is split in two:
///
/// - <b>On the floor</b> (warnings, rings, auras, slashes: everything, unless said otherwise): the 2D world
///   is drawn from straight above into a picture (<see cref="_ground"/>, a second viewport on the same
///   world), and that picture lies on the 3D floor as a sheet (<see cref="_sheet"/>): whoever stands on it is in front.
/// - <b>Standing</b> (names, bars, icons, beams: <see cref="Stand"/>): drawn by the screen itself, sharp,
///   over its owner's feet and at the size the figure has there.
///
/// It also finds the item on the floor under the mouse, which the engine would look for in the flat world.
/// </summary>
public partial class DioramaOverlay : Node
{
    /// <summary>The overlay on screen now, if any.</summary>
    public static DioramaOverlay? Current { get; private set; }

    /// <summary>The viewport this overlay draws over.</summary>
    public Viewport? Screen { get; private set; }

    // Visibility layers: the 2D scene is only seen by the picture of the floor, what stands only by the screen.
    private const uint FloorLayer = 1u << 19;
    private const uint StandingLayer = 1u << 18;

    private VoxelStage _stage = null!;
    private Node2D _scene = null!;
    private SubViewport _ground = null!;
    private MeshInstance3D _sheet = null!;
    private Rect2 _region;
    private Vector2 _regionFor;

    /// <summary>Something standing: its frame on the screen's canvas, and whose feet it is over (null: its own).</summary>
    private sealed class Standing
    {
        public CanvasItem Item = null!;
        public CanvasItem Parent = null!;
        public Node2D? Owner;
        public Rid Frame;
        public bool Seen = true;
    }

    private readonly Dictionary<ulong, Standing> _standing = new();
    private readonly List<ulong> _gone = new();

    public static DioramaOverlay? Attach(VoxelStage stage, Node scene)
    {
        if (!Diorama.On || scene is not Node2D world)
        {
            return null;
        }

        var overlay = new DioramaOverlay { Name = "DioramaOverlay", _stage = stage, _scene = world, ProcessPriority = 1000 };
        stage.AddChild(overlay);
        return overlay;
    }

    public override void _EnterTree()
    {
        Screen = GetViewport();
        Current = this;
        _scene.VisibilityLayer = FloorLayer;
        Screen.CanvasCullMask = uint.MaxValue & ~FloorLayer;

        _ground = new SubViewport
        {
            Name = "Ground",
            World2D = Screen.World2D,
            TransparentBg = true,
            Disable3D = true,
            HandleInputLocally = false,
            GuiDisableInput = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
            CanvasCullMask = FloorLayer | 1u,
            CanvasItemDefaultTextureFilter = Screen.CanvasItemDefaultTextureFilter,
        };
        AddChild(_ground);

        var lies = new ShaderMaterial { Shader = GD.Load<Shader>("res://resources/shaders/floor_picture.gdshader"), RenderPriority = 1 };
        lies.SetShaderParameter("ground", _ground.GetTexture());
        _sheet = new MeshInstance3D
        {
            Name = "FloorSheet",
            Mesh = new PlaneMesh { Size = Vector2.One },
            MaterialOverride = lies,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        _stage.World.AddChild(_sheet);
        AddSheet("Frame", -2, new ShaderMaterial { Shader = GD.Load<Shader>("res://resources/shaders/diorama_frame.gdshader") });
    }

    public override void _ExitTree()
    {
        foreach (Standing s in _standing.Values)
        {
            RenderingServer.FreeRid(s.Frame);
        }

        _standing.Clear();
        if (Screen is not null && IsInstanceValid(Screen))
        {
            Screen.CanvasCullMask = uint.MaxValue;
        }

        if (Current == this)
        {
            Current = null;
        }
    }

    /// <summary>A full-screen sheet over the 3D world and under everything the screen draws itself.</summary>
    private void AddSheet(string name, int layer, Material material)
    {
        var rect = new ColorRect { MouseFilter = Control.MouseFilterEnum.Ignore, Material = material };
        rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        var canvas = new CanvasLayer { Name = name, Layer = layer };
        canvas.AddChild(rect);
        AddChild(canvas);
    }

    public override void _Process(double delta)
    {
        if (Screen is null || !IsInstanceValid(_scene))
        {
            return;
        }

        // After everybody has moved: the 3D camera, the picture of the floor and what stands on it agree.
        Diorama.Lens lens = Diorama.LensOf(Screen);
        _stage.SyncCamera();
        SyncGround(lens);
        SyncStanding(lens);
        SyncHover();
    }

    private void SyncGround(in Diorama.Lens lens)
    {
        var key = new Vector2(lens.Distance, lens.Screen.X / lens.Screen.Y);
        float pixels = Mathf.Max(0.1f, Screen!.GetFinalTransform().X.X) * lens.Zoom;
        Rect2 view = lens.View.Grow(8f);
        var size = new Vector2I(Mathf.CeilToInt(view.Size.X * pixels), Mathf.CeilToInt(view.Size.Y * pixels));
        if (key != _regionFor || (size - _ground.Size).Abs() is { } off && Mathf.Max(off.X, off.Y) > 2)
        {
            _regionFor = key;
            _region = new Rect2(view.Position - lens.Center, view.Size);
            _ground.Size = size;
        }

        Vector2 scale = _ground.Size / _region.Size;
        _ground.CanvasTransform = new Transform2D(0f, scale, 0f, -(lens.Center + _region.Position) * scale);
        Vector2 metres = _region.Size / VoxelStage.PixelsPerMeter;
        _sheet.Transform = new Transform3D(Basis.FromScale(new Vector3(metres.X, 1f, metres.Y)), VoxelStage.Ground(lens.Center + _region.GetCenter(), VoxelLibrary.FloorThickness));
    }

    // --- what stands ---------------------------------------------------------------------------

    /// <summary>Decides, for a node of the 2D scene, whether its drawing stands.</summary>
    public void Consider(Node node)
    {
        switch (node)
        {
            case UI.DamageNumberLayer numbers:
                numbers.VisibilityLayer = StandingLayer; // places its own lines (Diorama.ToFlat)
                break;
            case Line2D { TopLevel: true } trail:
                trail.VisibilityLayer = FloorLayer;
                break;
            case Combat.SparkArc arc:
                arc.VisibilityLayer = FloorLayer; // on its own (TopLevel), so it takes nobody's layer
                break;
            case Label label when label.GetParent() is Node2D parent:
                Stand(label, parent == _scene ? null : parent);
                break;
            case IUpright when node is Node2D upright && node.GetParent() is Node2D parent:
                Stand(upright, parent);
                break;
            case EquipmentItem or CurrencyDrop or Portal or Combat.Totem:
            case Pickup { Kind: not (PickupKind.Experience or PickupKind.Gold or PickupKind.Life) }:
            case Sprite2D when node.GetParent() == _scene:
                Stand((CanvasItem)node, null);
                break;
        }
    }

    /// <summary>Takes an item's drawing off the floor. Only the rendering server knows: the node stays where
    /// it is, with its own position over <paramref name="owner"/>'s feet.</summary>
    private void Stand(CanvasItem item, Node2D? owner)
    {
        if (item.GetParent() is not CanvasItem parent || item.TopLevel || item.GetCanvas() != _scene.GetCanvas()) // or it is the interface's
        {
            return;
        }

        ulong id = item.GetInstanceId();
        Rid frame;
        if (_standing.TryGetValue(id, out Standing? known))
        {
            frame = known.Frame;
        }
        else
        {
            frame = RenderingServer.CanvasItemCreate();
            RenderingServer.CanvasItemSetVisibilityLayer(frame, StandingLayer);
            RenderingServer.CanvasItemSetParent(frame, item.GetCanvas());
        }

        _standing[id] = new Standing { Item = item, Parent = parent, Owner = owner, Frame = frame };
        RenderingServer.CanvasItemSetParent(item.GetCanvasItem(), frame);
    }

    private void SyncStanding(in Diorama.Lens lens)
    {
        foreach ((ulong id, Standing s) in _standing)
        {
            if (!IsInstanceValid(s.Item) || !s.Item.IsInsideTree() || !IsInstanceValid(s.Parent) || s.Owner is not null && !IsInstanceValid(s.Owner))
            {
                _gone.Add(id);
                continue;
            }

            bool seen = s.Parent.IsVisibleInTree();
            if (seen != s.Seen)
            {
                s.Seen = seen;
                RenderingServer.CanvasItemSetVisible(s.Frame, seen);
            }

            if (!seen)
            {
                continue;
            }

            Transform2D parent = s.Parent.GetGlobalTransform();
            Vector2 local = s.Owner is null ? s.Item.GetTransform().Origin : Vector2.Zero;
            Vector2 feet = s.Owner?.GlobalPosition ?? parent * local;
            Vector2 scale = parent.Scale * lens.ScaleAt(feet);
            RenderingServer.CanvasItemSetTransform(s.Frame, new Transform2D(0f, scale, 0f, lens.ToFlat(feet) - local * scale));
            if (s.Owner is not null)
            {
                RenderingServer.CanvasItemSetModulate(s.Frame, s.Parent.Modulate);
            }
        }

        foreach (ulong id in _gone)
        {
            RenderingServer.FreeRid(_standing[id].Frame);
            _standing.Remove(id);
        }

        _gone.Clear();
    }

    // --- the item under the mouse --------------------------------------------------------------

    private EquipmentItem? _hovered;
    private bool _mouseFree;
    private PhysicsShapeQueryParameters2D? _pick;

    public override void _Input(InputEvent e)
    {
        if (e is InputEventMouseMotion)
        {
            _mouseFree = false; // until the interface lets it through (_UnhandledInput)
        }
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventMouseMotion)
        {
            _mouseFree = true;
        }
        else if (e is InputEventMouseButton { Pressed: true } && ItemUnderMouse() is { } item)
        {
            item.EmitSignal(CollisionObject2D.SignalName.InputEvent, Screen!, e, 0);
        }
    }

    private void SyncHover()
    {
        Screen!.PhysicsObjectPicking = false; // the engine's own would pick through the flat world
        EquipmentItem? under = _mouseFree ? ItemUnderMouse() : null;
        if (under == _hovered)
        {
            return;
        }

        if (_hovered is not null && IsInstanceValid(_hovered) && _hovered.IsInsideTree())
        {
            _hovered.EmitSignal(CollisionObject2D.SignalName.MouseExited);
        }

        _hovered = under;
        under?.EmitSignal(CollisionObject2D.SignalName.MouseEntered);
    }

    private EquipmentItem? ItemUnderMouse()
    {
        if (GetTree().GetFirstNodeInGroup(EquipmentItem.GroundGroup) is null)
        {
            return null;
        }

        // The drop stands while its area lies on the floor, seen flatter: a small box makes up for it.
        _pick ??= new PhysicsShapeQueryParameters2D { Shape = new RectangleShape2D { Size = new Vector2(2f, 6f) }, CollideWithAreas = true, CollideWithBodies = false };
        _pick.Transform = new Transform2D(0f, Diorama.Mouse(_scene));
        foreach (Godot.Collections.Dictionary hit in _scene.GetWorld2D().DirectSpaceState.IntersectShape(_pick, 8))
        {
            if (hit["collider"].AsGodotObject() is EquipmentItem { InputPickable: true } item)
            {
                return item;
            }
        }

        return null;
    }
}
