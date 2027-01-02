#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using ArpgGame.Combat;

namespace ArpgGame.View3D;

/// <summary>
/// Draws what fights draw once, behind the first loading screen (docs/design/performance.md -> "The first cast"). The graphics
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

    /// <summary>Once in the life of the game; nothing without a 3D view (tests). Whoever calls it has the screen covered.</summary>
    public static async Task Run(SceneTree tree)
    {
        if (Off || _drawn || tree.CurrentScene is not { } scene || VoxelStage.Of(scene) is not { } stage)
        {
            return;
        }

        _drawn = true;
        ulong started = Time.GetTicksMsec();
        Keep();
        Vector2 middle = Diorama.LensOf(scene.GetViewport()).Center;
        Node3D things = Things(middle);
        stage.World.AddChild(things);
        FloorMark mark = FloorMark.Spawn(scene, FloorMark.Look.Frost, middle, 40f, 10f);
        for (int i = 0; i < 2; i++) // the one they come in on is drawn; the second is for what waits a frame
        {
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }

        foreach (Node made in new Node[] { things, mark })
        {
            if (GodotObject.IsInstanceValid(made))
            {
                made.QueueFree();
            }
        }

        if (OS.IsDebugBuild())
        {
            GD.Print($"[WARMUP] {Time.GetTicksMsec() - started} ms");
        }
    }

    /// <summary>One thing drawn with each shader, on the same kind of body and with the same shadow as in a fight.</summary>
    private static Node3D Things(Vector2 middle)
    {
        Vector3 at = VoxelStage.Ground(middle, 0.5f);
        var all = new Node3D { Name = "Warmup" };

        var pieces = new FxPieces();
        pieces.Add(FxPieces.Stone, middle, life: 10f); // casts a shadow
        pieces.Add(FxPieces.Fire, middle, life: 10f); // shines, and casts none
        all.AddChild(pieces);

        foreach (string stroke in new[] { "swing", "orbit" })
        {
            all.AddChild(new MeshInstance3D
            {
                Mesh = new PlaneMesh { Size = Vector2.One },
                MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>(PathOf(stroke)) },
                Position = at,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
        }

        all.AddChild(new Sprite3D
        {
            Texture = GD.Load<Texture2D>(FxPieces.Sheets.First()),
            MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>(PathOf("ghost")) },
            Position = at,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });

        // A knife in the air (the shape a roll leaves behind has the same kind of sheet and its own shader, above).
        Sprite3D paper = VoxelActor.NewPaper();
        paper.Texture = GD.Load<Texture2D>(FxPieces.Sheets.First());
        paper.Position = at;
        all.AddChild(paper);

        // What a monster leaves when it dies.
        var pixel = new[] { (Vector3.Up, Colors.Gray) };
        VoxelDebris.BurstShapes(all, new() { (pixel, Vector3.Zero, at, 1f, 4) }, 0.1f, 10f, 0.1f);

        // What flies, and a totem that has been hit.
        foreach ((string model, Material? over) in new (string, Material?)[]
        {
            ("projectiles/fireball", null),
            ("props/totem", new ShaderMaterial { Shader = GD.Load<Shader>(PathOf("prop_tint")) }),
        })
        {
            if (VoxelLibrary.Load($"res://assets/voxels/{model}.glb")?.Values.FirstOrDefault() is { } mesh)
            {
                all.AddChild(new MeshInstance3D { Mesh = mesh, MaterialOverlay = over, Position = at });
            }
        }

        return all;
    }
}
