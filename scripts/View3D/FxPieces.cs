#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Godot;

namespace ArpgGame.View3D;

/// <summary>
/// The loose pieces skills throw up (docs/design/skill-art.md): ice, slabs of floor, stones, dust, fire. Sprites sculpted
/// like everything else (tools/art/sculpt/figures/impacts.py, auras.py, moves.py) that stand in the 3D world, so figures and walls hide them and
/// they hide what is behind. All the pieces of a sheet are one MultiMesh: a Frost Nova has some thirty, and a build can
/// have several out.
/// </summary>
public partial class FxPieces : Node3D
{
    /// <summary>One kind of piece: its sheets (variants), and how its frames go by. The first <see cref="In"/> play once, the next
    /// <see cref="Hold"/> repeat until its last <see cref="Out"/>, which play as it goes.</summary>
    public sealed record Kind(string Sheet, int Variants, Vector2I Size, int Foot, int In, int Hold, int Out, float Beat, float Shines = 0f)
    {
        public int Frames => In + Hold + Out;

        /// <summary>How long it lasts at the least: what comes in and goes out, without holding.</summary>
        public float Least => (In + Out) * Beat;

        public string PathOf(int variant) => $"res://assets/sprites/effects/{Sheet}{(Variants > 1 ? $"_{variant}" : "")}.png";
    }

    public static readonly Kind Ice = new("ice", 3, new(28, 40), 7, 3, 1, 4, 0.045f, 0.35f);
    public static readonly Kind Slab = new("slab", 3, new(34, 28), 7, 3, 1, 2, 0.05f);
    public static readonly Kind Stone = new("stone", 2, new(12, 12), 6, 0, 4, 0, 0.07f);
    public static readonly Kind Dust = new("dust", 2, new(28, 24), 4, 6, 0, 0, 0.075f);
    public static readonly Kind Fire = new("fire", 2, new(20, 26), 4, 2, 4, 2, 0.08f, 1f);
    public static readonly Kind Blast = new("blast", 1, new(80, 72), 6, 8, 0, 0, 0.055f, 1f);
    public static readonly Kind Pop = new("pop", 1, new(52, 46), 6, 8, 0, 0, 0.05f, 1f);
    public static readonly Kind Spark = new("spark", 1, new(6, 6), 3, 5, 0, 0, 0.085f, 1f);
    public static readonly Kind Oil = new("oil", 2, new(68, 44), 13, 6, 0, 0, 0.06f, 0.3f);
    public static readonly Kind OilDrop = new("oil_drop", 2, new(10, 10), 5, 0, 4, 0, 0.07f, 0.3f);
    public static readonly Kind Blood = new("blood", 2, new(68, 44), 13, 6, 0, 0, 0.055f);
    public static readonly Kind BloodDrop = new("blood_drop", 2, new(10, 10), 5, 0, 4, 0, 0.07f);
    public static readonly Kind Meteor = new("meteor", 1, new(64, 84), 4, 0, 4, 0, 0.07f, 1f);

    // The auras' and curses' (tools/art/sculpt/figures/auras.py).
    public static readonly Kind Ward = new("ward", 3, new(22, 30), 4, 3, 1, 3, 0.065f, 0.35f);
    public static readonly Kind Fang = new("fang", 2, new(22, 28), 4, 7, 0, 0, 0.065f, 0.15f);
    public static readonly Kind Sprout = new("sprout", 2, new(24, 28), 4, 4, 2, 3, 0.075f, 0.2f);
    public static readonly Kind Petal = new("petal", 1, new(10, 10), 5, 0, 4, 0, 0.12f, 0.3f);
    public static readonly Kind Glint = new("glint", 1, new(20, 20), 10, 6, 0, 0, 0.055f, 1f);
    public static readonly Kind Zap = new("zap", 2, new(20, 48), 4, 4, 0, 0, 0.055f, 1f);
    public static readonly Kind Wisp = new("wisp", 2, new(20, 34), 4, 6, 0, 0, 0.09f, 0.8f);

    // Blink's, the Paladin's and the totem's (tools/art/sculpt/figures/moves.py).
    public static readonly Kind Flash = new("flash", 1, new(36, 32), 16, 6, 0, 0, 0.045f, 1f);
    public static readonly Kind Mote = new("mote", 1, new(10, 10), 5, 5, 0, 0, 0.075f, 1f);
    public static readonly Kind Beam = new("beam", 1, new(24, 52), 4, 5, 0, 0, 0.055f, 1f);
    public static readonly Kind Splinter = new("splinter", 4, new(18, 18), 9, 0, 4, 0, 0.06f);

    /// <summary>The pictures of all of them.</summary>
    public static IEnumerable<string> Sheets => typeof(FxPieces).GetFields(BindingFlags.Public | BindingFlags.Static).Select(f => f.GetValue(null)).OfType<Kind>()
        .SelectMany(k => Enumerable.Range(0, k.Variants).Select(k.PathOf));

    /// <summary>Pieces of one sheet at a time: past it the new ones are left out.</summary>
    private const int Most = 256;

    private const float Metre = VoxelStage.PixelsPerMeter;

    private struct Piece
    {
        public Vector2 At, Velocity;
        public float Height, Rise, Fall, Age, Life;
        public bool Flip;
    }

    private sealed class Sheet
    {
        public Kind Kind = null!;
        public MultiMesh Mesh = null!;
        public readonly List<Piece> Pieces = new();
        public float[] Buffer = System.Array.Empty<float>();
    }

    private readonly Dictionary<(Kind, int), Sheet> _sheets = new();
    private readonly RandomNumberGenerator _rng = new();

    /// <summary>The pieces of the scene <paramref name="context"/> is in; null without a 3D view (tests).</summary>
    public static FxPieces? Of(Node context) => VoxelStage.Of(context)?.Pieces;

    /// <summary>
    /// Puts a piece on the floor at <paramref name="at"/> (2D world), <paramref name="wait"/> seconds from now, for
    /// <paramref name="life"/> seconds. With <paramref name="velocity"/> (pixels a second), <paramref name="rise"/> (upwards)
    /// and <paramref name="fall"/> (gravity) it flies. <paramref name="variant"/>: which of its sheets, any if left out.
    /// </summary>
    public void Add(Kind kind, Vector2 at, float wait = 0f, float life = 0f, float height = 0f, Vector2 velocity = default, float rise = 0f, float fall = 0f, bool? flip = null, int? variant = null)
    {
        Sheet sheet = SheetOf(kind, variant ?? _rng.RandiRange(0, kind.Variants - 1));
        if (sheet.Pieces.Count < Most)
        {
            sheet.Pieces.Add(new Piece
            {
                At = at, Velocity = velocity, Height = height, Rise = rise, Fall = fall,
                Age = -wait, Life = Mathf.Max(life, kind.Least), Flip = flip ?? _rng.Randf() < 0.5f,
            });
        }
    }

    /// <summary>Whether one of these has just come up within <paramref name="near"/> pixels: another there would only hide who stands behind.</summary>
    public bool Crowded(Kind kind, Vector2 at, float near)
    {
        for (int v = 0; v < kind.Variants; v++)
        {
            if (_sheets.TryGetValue((kind, v), out Sheet? sheet))
            {
                foreach (Piece p in sheet.Pieces)
                {
                    if (p.Age < 0.15f && p.At.DistanceSquaredTo(at) < near * near)
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    private Sheet SheetOf(Kind kind, int variant)
    {
        if (_sheets.TryGetValue((kind, variant), out Sheet? known))
        {
            return known;
        }

        var art = GD.Load<Texture2D>(kind.PathOf(variant));
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://resources/shaders/piece.gdshader") };
        material.SetShaderParameter("art", art);
        material.SetShaderParameter("frames", (float)kind.Frames);
        material.SetShaderParameter("shines", kind.Shines);
        var size = new Vector2(kind.Size.X, kind.Size.Y) / Metre;
        var sheet = new Sheet
        {
            Kind = kind,
            Mesh = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                UseCustomData = true,
                Mesh = new QuadMesh { Size = size, CenterOffset = new Vector3(0f, size.Y / 2f - kind.Foot / Metre, 0f), Material = material },
            },
        };
        AddChild(new MultiMeshInstance3D
        {
            Name = $"{kind.Sheet}{variant}",
            Multimesh = sheet.Mesh,
            ExtraCullMargin = 16384f, // they are anywhere in the level
            Layers = VoxelStage.FigureLayer,
            CastShadow = kind.Shines >= 1f || kind == Dust ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On,
        });
        return _sheets[(kind, variant)] = sheet;
    }

    public override void _Process(double delta)
    {
        foreach (Sheet sheet in _sheets.Values)
        {
            if (sheet.Pieces.Count > 0 || sheet.Mesh.VisibleInstanceCount != 0)
            {
                Advance(sheet, (float)delta);
            }
        }
    }

    private static void Advance(Sheet sheet, float delta)
    {
        const int stride = 16; // a 3x4 transform and the custom data
        List<Piece> pieces = sheet.Pieces;
        if (sheet.Mesh.InstanceCount < pieces.Count)
        {
            sheet.Mesh.InstanceCount = Mathf.Min(Most, Mathf.Max(32, pieces.Count * 2));
            sheet.Buffer = new float[sheet.Mesh.InstanceCount * stride];
        }

        int seen = 0, kept = 0;
        for (int i = 0; i < pieces.Count; i++)
        {
            Piece p = pieces[i];
            p.Age += delta;
            if (p.Age >= p.Life || p.Height < -4f)
            {
                continue;
            }

            if (p.Age > 0f)
            {
                p.At += p.Velocity * delta;
                p.Height += p.Rise * delta;
                p.Rise -= p.Fall * delta;
                int o = seen++ * stride;
                float[] b = sheet.Buffer;
                b[o] = b[o + 5] = b[o + 10] = 1f;
                b[o + 3] = p.At.X / Metre;
                b[o + 7] = 0.15f + p.Height / Metre; // on the floor's slabs, like the figures
                b[o + 11] = p.At.Y / Metre;
                b[o + 12] = FrameAt(sheet.Kind, p.Age, p.Life);
                b[o + 13] = p.Flip ? 1f : 0f;
            }

            pieces[kept++] = p;
        }

        pieces.RemoveRange(kept, pieces.Count - kept);
        sheet.Mesh.VisibleInstanceCount = seen;
        if (seen > 0)
        {
            RenderingServer.MultimeshSetBuffer(sheet.Mesh.GetRid(), sheet.Buffer);
        }
    }

    /// <summary>The frame of a piece <paramref name="age"/> seconds old that lasts <paramref name="life"/>.</summary>
    public static int FrameAt(Kind kind, float age, float life)
    {
        float goes = life - kind.Out * kind.Beat;
        if (kind.Out > 0 && age >= goes)
        {
            return kind.In + kind.Hold + Mathf.Clamp((int)((age - goes) / kind.Beat), 0, kind.Out - 1);
        }

        int beat = (int)(age / kind.Beat);
        return beat < kind.In ? beat : kind.Hold == 0 ? kind.In - 1 : kind.In + (beat - kind.In) % kind.Hold;
    }
}
