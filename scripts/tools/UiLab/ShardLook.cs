#nullable enable
using Godot;

namespace ArpgGame.Tools;

/// <summary>Pieces of a broken mirror: opaque slabs with slanted cuts, tall condensed lettering, and what is
/// chosen turned to pale glass with dark text on it.</summary>
public sealed class ShardLook : LabLook
{
    private static readonly Color Pale = Ink.Hex("ece7dc"), Quiet = Ink.Hex("a4a3ab"), Slab = Ink.Hex("15161d"), Raised = Ink.Hex("23252f"), Dark = Ink.Hex("121319"), Ember = Ink.Hex("f47a32");

    public ShardLook()
    {
        Body = Load("BarlowSemiCondensed-Medium");
        Strong = Load("BarlowSemiCondensed-SemiBold");
        Title = Load("LeagueGothic", 0, false);
        TitleSize = 54;
        BodySize = 17;
        SmallSize = 15;
        ItemSize = 26;
        HeadSize = 17;
        Header = new Rect2(168f, 62f, 944f, 56f);
    }

    public override string Name => "Shards";
    public override Color Text(Part part) => Pale;
    public override Color Dim(Part part) => Quiet;
    public override Color Good => Ink.Hex("86cf7d");
    public override Color Bad => Ink.Hex("f0705c");
    public override Color Accent(Part part) => Ember;
    public override Color RowText(bool selected) => selected ? Dark : Pale;

    private static Vector2[] Lean(Rect2 r, float by) =>
        new[] { new Vector2(r.Position.X + by, r.Position.Y), new Vector2(r.End.X, r.Position.Y), new Vector2(r.End.X - by, r.End.Y), new Vector2(r.Position.X, r.End.Y) };

    public override void Scene(Control root) => Layer(root, c =>
    {
        Ink.Rect(c, new Rect2(-400f, -400f, 2600f, 1800f), Ink.Hex("0a0b10", 0.45f));
        static Vector2 V(float x, float y) => new(x, y);
        // One plate, broken in four; each piece a little apart and at its own angle to the light.
        Vector2[][] shards =
        {
            new[] { V(120f, 52f), V(1092f, 40f), V(1172f, 58f), V(1158f, 122f), V(660f, 133f), V(126f, 128f) },
            new[] { V(126f, 135f), V(660f, 140f), V(674f, 300f), V(660f, 622f), V(112f, 616f) },
            new[] { V(667f, 140f), V(1157f, 129f), V(1150f, 420f), V(1176f, 628f), V(667f, 622f), V(681f, 300f) },
            new[] { V(112f, 623f), V(660f, 629f), V(1177f, 635f), V(1130f, 676f), V(140f, 668f) },
        };
        Color[] tones = { Ink.Hex("1b1d26"), Slab, Ink.Hex("191a22"), Ink.Hex("121319") };
        for (int i = 0; i < shards.Length; i++)
        {
            Ink.Poly(c, tones[i], shards[i]);
            for (int k = 0; k < shards[i].Length; k++)
            {
                Vector2 a = shards[i][k], b = shards[i][(k + 1) % shards[i].Length];
                float light = Mathf.Max(0f, (b - a).Normalized().Rotated(-Mathf.Pi / 2f).Dot(new Vector2(-0.5f, -0.86f)));
                Ink.Line(c, a, b, new Color(Pale, 0.08f + 0.5f * light), 1.5f);
            }
        }

        // The facet of the big break, seen on the slab.
        Ink.Poly(c, new Color(Pale, 0.022f), V(126f, 135f), V(420f, 138f), V(300f, 618f), V(112f, 616f));
        Ink.Poly(c, new Color(Pale, 0.026f), V(980f, 134f), V(1156f, 130f), V(1149f, 420f), V(1176f, 628f), V(1080f, 627f));
    });

    public override StyleBox Button(Kind kind, State state, Part part) => new ShapeBox((c, r) =>
    {
        if (state == State.Focus)
        {
            Ink.Outline(c, Pale, 2f, Lean(r.GrowIndividual(5f, 3f, 5f, 3f), 11f));
            return;
        }

        Color fill = (kind, state) switch
        {
            (_, State.Disabled) => Ink.Hex("1b1c24"),
            (Kind.Primary, State.Hover) => Ink.Hex("ff9a55"),
            (Kind.Primary, State.Pressed) => Ink.Hex("c95c1e"),
            (Kind.Primary, _) => Ember,
            (Kind.Danger, State.Hover) => Ink.Hex("a8392b"),
            (Kind.Danger, _) => Ink.Hex("4a2222"),
            (_, State.Hover) => Pale,
            (_, State.Pressed) => Ink.Hex("bdb8ad"),
            _ => Ink.Hex("30323e"),
        };
        Ink.Poly(c, fill, Lean(r, 10f));
        if (state == State.Normal && kind != Kind.Primary)
        {
            Ink.Line(c, r.Position + new Vector2(10f, 0.5f), new Vector2(r.End.X, r.Position.Y + 0.5f), new Color(Pale, 0.28f));
        }
    });

    public override Color ButtonText(Kind kind, State state, Part part) =>
        state == State.Disabled ? Ink.Hex("63646e") : kind == Kind.Primary || (kind == Kind.Normal && state is State.Hover or State.Pressed && kind != Kind.Danger) ? Dark : Pale;

    public override StyleBox Tab(State state, bool selected) => new ShapeBox((c, r) =>
    {
        if (selected)
        {
            Ink.Poly(c, Pale, Lean(r, 10f));
        }
        else if (state != State.Normal)
        {
            Ink.Poly(c, Ink.Hex("3a3c49"), Lean(r, 10f));
        }
    }, 16f, 4f);

    public override Color TabText(State state, bool selected) => selected ? Dark : state == State.Normal ? Quiet : Pale;

    public override StyleBox Field(bool focus) => new ShapeBox((c, r) =>
    {
        Ink.Poly(c, Ink.Hex("0c0d12"), Lean(r, 10f));
        Ink.Outline(c, focus ? Pale : new Color(Pale, 0.22f), focus ? 2f : 1f, Lean(r, 10f));
    }, 20f);

    public override StyleBox Row(State state, bool selected) => new ShapeBox((c, r) =>
        Ink.Poly(c, selected ? Pale : state == State.Normal ? Raised : Ink.Hex("3a3c49"), Lean(new Rect2(r.Position, r.Size.X, r.Size.Y - 4f), 8f)));

    public override StyleBox Card() => new ShapeBox((c, r) =>
    {
        Vector2[] shape = Ink.Cut(r, 0f, 22f, 0f, 14f);
        Ink.Poly(c, Raised, shape);
        Ink.Poly(c, Rarity(2), r.Position, r.Position + new Vector2(5f, 0f), new Vector2(r.Position.X + 5f, r.End.Y - 14f), new Vector2(r.Position.X, r.End.Y - 14f));
        Ink.Poly(c, new Color(Pale, 0.04f), new Vector2(r.End.X - 150f, r.Position.Y), new Vector2(r.End.X - 22f, r.Position.Y), new Vector2(r.End.X, r.Position.Y + 22f), r.End, new Vector2(r.End.X - 60f, r.End.Y));
    }, 22f, 14f);

    public override StyleBox KeyCap() => new ShapeBox((c, r) => Ink.Poly(c, Ink.Hex("3a3c49"), Lean(r, 4f)), 9f, 1f);
    public override Color KeyText => Pale;
    public override Color BadgeText => Dark;

    public override void Portrait(Rid c, Rect2 r)
    {
        Ink.Poly(c, Pale, Ink.Cut(r.Grow(2f), 0f, 0f, 0f, 0f));
        Ink.Rect(c, r.Grow(-1f), Dark);
    }

    public override void Cells(Rid c, Rect2 r, int columns, int rows, float cell)
    {
        for (int i = 0; i < columns * rows; i++)
        {
            Ink.Rect(c, new Rect2(r.Position + new Vector2(i % columns, i / columns) * cell, cell, cell).Grow(-1f), Ink.Hex("0c0d12"));
        }
    }

    public override void Item(Rid c, Rect2 r, int rarity, bool hover, bool selected)
    {
        Rect2 box = r.Grow(-1f);
        Ink.Rect(c, box, selected ? Pale : Ink.Hex("23252f").Lerp(Rarity(rarity), rarity == 0 ? 0.03f : 0.20f).Lightened(hover ? 0.12f : 0f));
        // The rarity is a corner of coloured glass; its size also grows with it.
        float s = rarity switch { 0 => 7f, 1 => 11f, _ => 15f };
        Ink.Poly(c, Rarity(rarity), box.Position, box.Position + new Vector2(s, 0f), box.Position + new Vector2(0f, s));
    }

    public override void Slider(Rid c, Rect2 r, float value, bool hover, Part part)
    {
        var line = new Rect2(r.Position.X, r.GetCenter().Y - 5f, r.Size.X, 10f);
        Ink.Poly(c, Ink.Hex("0c0d12"), Lean(line, 4f));
        Ink.Poly(c, Pale, Lean(new Rect2(line.Position, Mathf.Max(10f, line.Size.X * value), 10f), 4f));
        Ink.Poly(c, Ember, Lean(new Rect2(line.Position.X + line.Size.X * value - 7f, r.GetCenter().Y - 11f, 14f, 22f), 6f));
    }

    public override void Toggle(Rid c, Rect2 r, bool on, bool hover, Part part)
    {
        Ink.Poly(c, on ? Pale : Ink.Hex("0c0d12"), Lean(r, 8f));
        if (!on)
        {
            Ink.Outline(c, new Color(Pale, hover ? 0.6f : 0.3f), 1f, Lean(r, 8f));
        }

        Ink.Poly(c, on ? Dark : Quiet, Lean(on ? new Rect2(r.End.X - 25f, r.Position.Y + 4f, 19f, r.Size.Y - 8f) : new Rect2(r.Position.X + 6f, r.Position.Y + 4f, 19f, r.Size.Y - 8f), 6f));
    }

    public override void Bar(Rid c, Rect2 r, float value, Part part)
    {
        Ink.Poly(c, Ink.Hex("0c0d12"), Lean(r, 4f));
        Ink.Poly(c, Pale, Lean(new Rect2(r.Position, r.Size.X * value, r.Size.Y), 4f));
    }

    public override void Divider(Rid c, Rect2 r, Part part) => Ink.Line(c, new Vector2(r.Position.X, r.GetCenter().Y), new Vector2(r.End.X, r.GetCenter().Y), new Color(Pale, 0.18f));
}
