#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using ArpgGame.Combat;

namespace ArpgGame.View3D;

/// <summary>
/// "Compiling shaders" on the title screen: draws once what fights draw (docs/design/performance.md -> "The first cast"). The graphics
/// card needs a shader translated and a pipeline made before it can draw with it for the first time, and that stops the game:
/// without this it happened in the middle of the first Meteor, and again with the first monster that died. What is prepared
/// stays prepared only while its shader is in memory, so they are kept for as long as the game runs.
/// </summary>
public static class FxWarmup
{
    /// <summary>The shaders of resources/shaders that only appear once somebody fights. A new one goes here
    /// (EFFECT-SHADERS-PREPARED in SkillKitTest) and, if it is drawn on something else than a sheet, in <see cref="Things"/>.</summary>
    public static readonly string[] Shaders = { "floor_mark", "piece", "swing", "orbit", "ghost", "prop_tint" };

    private static readonly List<Resource> Kept = new();
    private static bool _drawn;

    /// <summary>Tools only: leaves it out, to measure what it saves (RunCapture --only=firstcast --cold).</summary>
    public static bool Off;

    public static string PathOf(string shader) => $"res://resources/shaders/{shader}.gdshader";

    /// <summary>Whether this file is held in memory (tests).</summary>
    public static bool Keeps(string path) => Kept.Exists(r => r.ResourcePath == path);

    /// <summary>Loads the shaders and every sheet of pieces, for good.</summary>
    public static void Keep()
    {
        if (Kept.Count == 0)
        {
            Kept.AddRange(Shaders.Select(s => GD.Load<Shader>(PathOf(s))));
            Kept.AddRange(FxPieces.Sheets.Concat(CurseSigns.Sheets).Select(path => GD.Load<Texture2D>(path)));
        }
    }

    /// <summary>Still to be done. Never without a 3D view (tests).</summary>
    public static bool Needed(Node context) => !Off && !_drawn && HdView.Enabled(context);

    /// <summary>Once in the life of the game. Whoever calls it has the screen covered and nobody playing, and keeps it so until this
    /// ends: the title screen, or the first loading screen when the game was started past the title. One thing a frame, so that
    /// <paramref name="progress"/> (0 to 1) can be seen going up.</summary>
    public static async Task Run(SceneTree tree, Action<float>? progress = null)
    {
        for (int i = 0; i < 60 && Needed(tree.Root) && (tree.CurrentScene is null || VoxelStage.Of(tree.Root) is null); i++)
        {
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame); // HdView gives the scene its stage a moment later
        }

        if (!Needed(tree.Root) || tree.CurrentScene is not { } scene || VoxelStage.Of(scene) is not { } stage)
        {
            return;
        }

        _drawn = true;
        ulong started = Time.GetTicksMsec();
        Vector2 middle = Diorama.LensOf(scene.GetViewport()).Center;
        await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        var things = new List<Node>();
        for (int i = 0; i < Things.Length && GodotObject.IsInstanceValid(stage); i++)
        {
            if (Things[i](scene, middle) is { } thing)
            {
                things.Add(thing);
                if (thing.GetParent() is null)
                {
                    stage.World.AddChild(thing);
                }
            }

            progress?.Invoke((i + 1f) / Things.Length); // seen in the picture that this one is first drawn in
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }

        await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame); // for what waits a frame before it is drawn
        Keep();
        _drawn = GodotObject.IsInstanceValid(stage); // the scene was left half way: again in the next one
        foreach (Node thing in things.Where(GodotObject.IsInstanceValid))
        {
            thing.QueueFree();
        }

        if (OS.IsDebugBuild())
        {
            GD.Print($"[WARMUP] {Time.GetTicksMsec() - started} ms");
        }
    }

    /// <summary>One thing drawn with each shader, on the same kind of body and with the same shadow as in a fight.</summary>
    private static readonly Func<Node, Vector2, Node?>[] Things =
    {
        (scene, middle) => FloorMark.Spawn(scene, FloorMark.Look.Frost, middle, 40f, 10f),
        (_, middle) => Piece(FxPieces.Stone, middle), // casts a shadow
        (_, middle) => Piece(FxPieces.Fire, middle), // shines, and casts none
        (_, middle) => Stroke("swing", middle),
        (_, middle) => Stroke("orbit", middle),
        (_, middle) => new Sprite3D
        {
            Texture = GD.Load<Texture2D>(FxPieces.Sheets.First()),
            MaterialOverride = With("ghost"),
            Position = Above(middle),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        },
        (_, middle) =>
        {
            Sprite3D paper = VoxelActor.NewPaper(); // a knife in the air
            paper.Texture = GD.Load<Texture2D>(FxPieces.Sheets.First());
            paper.Position = Above(middle);
            return paper;
        },
        (_, middle) =>
        {
            var crumbs = new Node3D(); // what a monster leaves when it dies
            VoxelDebris.BurstShapes(crumbs, new() { (new[] { (Vector3.Up, Colors.Gray) }, Vector3.Zero, Above(middle), 1f, 4) }, 0.1f, 10f, 0.1f);
            return crumbs;
        },
        (_, middle) => Model("projectiles/fireball", null, middle),
        (_, middle) => Model("props/totem", With("prop_tint"), middle), // a totem that has been hit
    };

    private static Vector3 Above(Vector2 middle) => VoxelStage.Ground(middle, 0.5f);

    private static ShaderMaterial With(string shader) => new() { Shader = GD.Load<Shader>(PathOf(shader)) };

    private static Node Piece(FxPieces.Kind kind, Vector2 middle)
    {
        var pieces = new FxPieces();
        pieces.Add(kind, middle, life: 10f);
        return pieces;
    }

    private static Node Stroke(string shader, Vector2 middle) => new MeshInstance3D
    {
        Mesh = new PlaneMesh { Size = Vector2.One },
        MaterialOverride = With(shader),
        Position = Above(middle),
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
    };

    private static Node? Model(string model, Material? over, Vector2 middle) =>
        VoxelLibrary.Load($"res://assets/voxels/{model}.glb")?.Values.FirstOrDefault() is { } mesh
            ? new MeshInstance3D { Mesh = mesh, MaterialOverlay = over, Position = Above(middle) }
            : null;
}
