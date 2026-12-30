#nullable enable
using Godot;

namespace ArpgGame.Tools;

/// <summary>Made of the same stuff as the town: timber, plaster and iron in the art's own palette, two screen pixels
/// to each drawn one, and lettering drawn in pixels.</summary>
public sealed class PixelLook : LabLook
{
    private const float U = 2f;
    private static readonly Color Line = Ink.Hex("130b0d"), Night = Ink.Hex("1a1b28"), Well = Ink.Hex("0f0e16"), Bone = Ink.Hex("ead9b6"), Quiet = Ink.Hex("b8a78c");
    private static readonly Color[] Wood = { Ink.Hex("251411"), Ink.Hex("45281b"), Ink.Hex("6f4c33"), Ink.Hex("96683f"), Ink.Hex("bb894e") };
    private static readonly Color[] Iron = { Ink.Hex("1d1d28"), Ink.Hex("2f3648"), Ink.Hex("525d72"), Ink.Hex("8792a0"), Ink.Hex("c9d2d3") };
    private static readonly Color[] Gold = { Ink.Hex("45281b"), Ink.Hex("8d683e"), Ink.Hex("c49459"), Ink.Hex("efd08a"), Ink.Hex("fff0c0") };
    private static readonly Color[] Blood = { Ink.Hex("2c0a10"), Ink.Hex("5a1218"), Ink.Hex("8e2422"), Ink.Hex("bc4a3c"), Ink.Hex("e08e74") };

    public PixelLook()
    {
        Body = LoadPixel("Jersey10");
        Strong = LoadPixel("Jersey10");
        Title = LoadPixel("Jersey15");
        TitleSize = 54;
        OneSize = true;
        BodySize = 19;
        SmallSize = 19;
        ItemSize = 28;
        HeadSize = 19;
    }

    public override string Name => "Workshop";
    public override Color Text(Part part) => Bone;
    public override Color Dim(Part part) => Quiet;
    public override Color Heading(Part part) => Gold[3];
    public override Color Good => Ink.Hex("8fcf6a");
    public override Color Bad => Ink.Hex("e8705a");
    public override Color Accent(Part part) => Gold[3];

    private static void Px(Rid c, float x, float y, float w, float h, Color color) => Ink.Rect(c, new Rect2(x, y, w, h), color);

    /// <summary>A plank with its grain, lit from above; always the same for a seed.</summary>
    private static void Plank(Rid c, Rect2 r, bool upright, int seed)
    {
        Ink.Rect(c, r, Wood[2]);
        var rng = new RandomNumberGenerator { Seed = (ulong)seed };
        float length = upright ? r.Size.Y : r.Size.X, width = upright ? r.Size.X : r.Size.Y;
        for (float across = U; across < width - U; across += U)
        {
            float at = 0f;
            while (at < length)
            {
                float run = Mathf.Min(U * rng.RandiRange(6, 40), length - at);
                int tone = rng.RandiRange(0, 9);
                if (tone < 5)
                {
                    Color color = tone < 3 ? Wood[1] : Wood[3];
                    Px(c, r.Position.X + (upright ? across : at), r.Position.Y + (upright ? at : across), upright ? U : run, upright ? run : U, color);
                }

                at += run;
            }
        }

        Px(c, r.Position.X, r.Position.Y, upright ? U : r.Size.X, upright ? r.Size.Y : U, Wood[4]);
        Px(c, upright ? r.End.X - U : r.Position.X, upright ? r.Position.Y : r.End.Y - U, upright ? U : r.Size.X, upright ? r.Size.Y : U, Wood[0]);
    }

    private static void Bracket(Rid c, Vector2 at, float size)
    {
        var r = new Rect2(at, size, size);
        Ink.Rect(c, r.Grow(U), Line);
        Ink.Rect(c, r, Iron[2]);
        Px(c, r.Position.X, r.Position.Y, size, U, Iron[4]);
        Px(c, r.Position.X, r.Position.Y, U, size, Iron[3]);
        Px(c, r.Position.X, r.End.Y - U, size, U, Iron[1]);
        Px(c, r.End.X - U, r.Position.Y, U, size, Iron[1]);
        Vector2 m = r.GetCenter() - new Vector2(4f, 4f);
        Ink.Rect(c, new Rect2(m - new Vector2(U, U), 12f, 12f), Iron[0]);
        Ink.Rect(c, new Rect2(m, 8f, 8f), Gold[2]);
        Ink.Rect(c, new Rect2(m, 4f, 4f), Gold[4]);
    }

    /// <summary>A raised block: dark outline with its corners missing, light on top, shade below.</summary>
    private static void Block(Rid c, Rect2 r, Color fill, Color light, Color shade, Color outline)
    {
        Px(c, r.Position.X + U, r.Position.Y, r.Size.X - 2f * U, r.Size.Y, outline);
        Px(c, r.Position.X, r.Position.Y + U, r.Size.X, r.Size.Y - 2f * U, outline);
        Rect2 i = r.Grow(-U);
        Ink.Rect(c, i, fill);
        Px(c, i.Position.X, i.Position.Y, i.Size.X, U, light);
        Px(c, i.Position.X, i.End.Y - 2f * U, i.Size.X, 2f * U, shade);
    }

    private static void Hollow(Rid c, Rect2 r, Color fill)
    {
        Ink.Rect(c, r, fill);
        Px(c, r.Position.X, r.Position.Y, r.Size.X, U, Line);
        Px(c, r.Position.X, r.Position.Y, U, r.Size.Y, Line);
        Px(c, r.Position.X, r.End.Y - U, r.Size.X, U, Ink.Hex("3f4556"));
        Px(c, r.End.X - U, r.Position.Y, U, r.Size.Y, Ink.Hex("2a2d3c"));
    }

    public override void Scene(Control root) => Layer(root, c =>
    {
        Ink.Rect(c, new Rect2(-400f, -400f, 2600f, 1800f), Ink.Hex("0f0e16", 0.45f));
        var r = new Rect2(132f, 48f, 1016f, 632f);
        const float W = 16f;
        Ink.Rect(c, r.Grow(U), Line);
        Ink.Rect(c, r, Night);
        Plank(c, new Rect2(r.Position.X, r.Position.Y, r.Size.X, W), false, 1);
        Plank(c, new Rect2(r.Position.X, r.End.Y - W, r.Size.X, W), false, 2);
        Plank(c, new Rect2(r.Position.X, r.Position.Y + W, W, r.Size.Y - 2f * W), true, 3);
        Plank(c, new Rect2(r.End.X - W, r.Position.Y + W, W, r.Size.Y - 2f * W), true, 4);
        Rect2 inside = r.Grow(-W);
        Ink.Frame(c, inside, Line, U);
        Plank(c, new Rect2(inside.Position.X, 134f, inside.Size.X, 8f), false, 5);
        Px(c, inside.Position.X, 132f, inside.Size.X, U, Line);
        Px(c, inside.Position.X, 142f, inside.Size.X, U, Line);
        foreach (Vector2 at in new[] { r.Position, new Vector2(r.End.X - 28f, r.Position.Y), new Vector2(r.Position.X, r.End.Y - 28f), r.End - new Vector2(28f, 28f) })
        {
            Bracket(c, at + new Vector2(at.X > 600f ? 4f : -4f, at.Y > 300f ? 4f : -4f), 28f);
        }
    });

    public override StyleBox Button(Kind kind, State state, Part part) => new ShapeBox((c, r) =>
    {
        if (state == State.Focus)
        {
            Ink.Frame(c, r.Grow(U), Bone, U);
            return;
        }

        if (state == State.Disabled)
        {
            Block(c, r, Ink.Hex("222330"), Ink.Hex("2a2d3c"), Ink.Hex("1a1b28"), Line);
            return;
        }

        Color[] ramp = kind switch { Kind.Primary => Gold, Kind.Danger => Blood, _ => Wood };
        int up = state == State.Hover ? 1 : 0;
        Block(c, state == State.Pressed ? new Rect2(r.Position + new Vector2(0f, U), r.Size - new Vector2(0f, U)) : r,
            kind == Kind.Primary ? ramp[2].Lightened(up * 0.15f) : ramp[1 + up], kind == Kind.Primary ? ramp[3 + up] : ramp[3 + up], kind == Kind.Primary ? ramp[1] : ramp[0], Line);
    });

    public override Color ButtonText(Kind kind, State state, Part part) => state == State.Disabled ? Ink.Hex("646c7c") : kind == Kind.Primary ? Ink.Hex("251411") : Bone;

    public override StyleBox Tab(State state, bool selected) => new ShapeBox((c, r) =>
    {
        if (selected)
        {
            // A tab of timber, joined to the beam below.
            var t = new Rect2(r.Position.X, Mathf.Round(r.Size.Y / 2f) - 32f, r.Size.X, 66f);
            Ink.Rect(c, t.GrowIndividual(U, U, U, 0f), Line);
            Ink.Rect(c, t, Wood[2]);
            Px(c, t.Position.X, t.Position.Y, t.Size.X, U, Gold[3]);
        }
        else if (state != State.Normal)
        {
            Ink.Rect(c, r, Ink.Hex("2a2d3c"));
        }
    }, 14f, 4f);

    public override Color TabText(State state, bool selected) => selected ? Ink.Hex("fff0c0") : state == State.Normal ? Quiet : Bone;

    public override StyleBox Field(bool focus) => new ShapeBox((c, r) =>
    {
        Hollow(c, r, Well);
        if (focus)
        {
            Ink.Frame(c, r, Gold[3], U);
        }
    }, 12f);

    public override StyleBox Row(State state, bool selected) => new ShapeBox((c, r) =>
    {
        var b = new Rect2(r.Position, r.Size.X, r.Size.Y - 4f);
        if (selected)
        {
            Block(c, b, Wood[1], Wood[3], Wood[0], Line);
            Px(c, b.Position.X + U, b.Position.Y + U, 2f * U, b.Size.Y - 2f * U, Gold[3]);
        }
        else
        {
            Hollow(c, b, state == State.Normal ? Well : Ink.Hex("2a2d3c"));
        }
    });

    public override StyleBox Card() => new ShapeBox((c, r) =>
    {
        Px(c, r.Position.X + U, r.Position.Y, r.Size.X - 2f * U, r.Size.Y, Line);
        Px(c, r.Position.X, r.Position.Y + U, r.Size.X, r.Size.Y - 2f * U, Line);
        Ink.Frame(c, r.Grow(-U), Gold[1], U);
        Ink.Rect(c, r.Grow(-2f * U), Well);
        foreach (Vector2 at in new[] { r.Position, new Vector2(r.End.X - 10f, r.Position.Y), new Vector2(r.Position.X, r.End.Y - 10f), r.End - new Vector2(10f, 10f) })
        {
            Ink.Rect(c, new Rect2(at, 10f, 10f), Line);
            Ink.Rect(c, new Rect2(at, 10f, 10f).Grow(-U), Gold[3]);
        }
    }, 20f, 14f);

    public override StyleBox KeyCap() => new ShapeBox((c, r) => Block(c, r.GrowIndividual(0f, 2f, 0f, 4f), Iron[2], Iron[3], Iron[1], Line), 8f, 0f);
    public override Color KeyText => Ink.Hex("f2ead8");
    public override StyleBox Badge() => new ShapeBox((c, r) => Block(c, r, Blood[2], Blood[3], Blood[1], Line), 6f, 0f);
    public override Color BadgeText => Ink.Hex("fbe8dc");

    public override void Portrait(Rid c, Rect2 r)
    {
        Ink.Rect(c, r.Grow(U), Line);
        Ink.Rect(c, r, Gold[2]);
        Px(c, r.Position.X, r.Position.Y, r.Size.X, U, Gold[4]);
    }

    public override void Cells(Rid c, Rect2 r, int columns, int rows, float cell)
    {
        Ink.Rect(c, r.Grow(U), Line);
        for (int i = 0; i < columns * rows; i++)
        {
            Hollow(c, new Rect2(r.Position + new Vector2(i % columns, i / columns) * cell, cell, cell), Well);
        }
    }

    public override void Item(Rid c, Rect2 r, int rarity, bool hover, bool selected)
    {
        Color color = Rarity(rarity);
        Ink.Rect(c, r, Line);
        Ink.Rect(c, r.Grow(-U), Well.Lerp(color, rarity == 0 ? 0.10f : 0.26f).Lightened(hover ? 0.12f : 0f));
        Ink.Frame(c, r.Grow(-U), rarity == 0 ? Iron[1] : color.Darkened(0.35f), U);
        // Rivets at the corners, one more pair for each step of rarity above common.
        if (rarity > 0)
        {
            Rect2 i = r.Grow(-U);
            foreach (Vector2 at in new[] { i.Position, new Vector2(i.End.X - 6f, i.Position.Y), new Vector2(i.Position.X, i.End.Y - 6f), i.End - new Vector2(6f, 6f) })
            {
                Ink.Rect(c, new Rect2(at, 6f, 6f), color);
            }
        }

        if (selected)
        {
            Ink.Frame(c, r.Grow(U), Bone, U);
        }
    }

    public override void Slider(Rid c, Rect2 r, float value, bool hover, Part part)
    {
        float y = r.GetCenter().Y;
        var line = new Rect2(r.Position.X, y - 6f, r.Size.X, 12f);
        Hollow(c, line, Well);
        float x = Mathf.Round(r.Size.X * value / U) * U;
        Ink.Rect(c, new Rect2(line.Position.X + U, y - 4f, x, 8f), Gold[1]);
        Px(c, line.Position.X + U, y - 4f, x, U, Gold[2]);
        Block(c, new Rect2(r.Position.X + x - 8f, y - 12f, 16f, 24f), hover ? Gold[3] : Gold[2], Gold[4], Gold[1], Line);
    }

    public override void Toggle(Rid c, Rect2 r, bool on, bool hover, Part part)
    {
        Hollow(c, r, on ? Ink.Hex("3d6630") : Well);
        Block(c, new Rect2(on ? r.End.X - 24f : r.Position.X, r.Position.Y - 2f, 24f, 28f), Iron[hover ? 3 : 2], Iron[4], Iron[1], Line);
    }

    public override void Bar(Rid c, Rect2 r, float value, Part part)
    {
        var line = new Rect2(r.Position.X, r.Position.Y - 2f, r.Size.X, 12f);
        Hollow(c, line, Well);
        float x = Mathf.Round((line.Size.X - 2f * U) * value / U) * U;
        Px(c, line.Position.X + U, line.Position.Y + U, x, line.Size.Y - 2f * U, Gold[1]);
        Px(c, line.Position.X + U, line.Position.Y + U, x, U, Gold[3]);
    }

    public override void Divider(Rid c, Rect2 r, Part part)
    {
        for (float x = 0f; x < r.Size.X; x += 8f)
        {
            Px(c, r.Position.X + x, Mathf.Round(r.GetCenter().Y / U) * U, 4f, U, Gold[1]);
        }
    }
}
