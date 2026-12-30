#nullable enable
using Godot;

namespace ArpgGame.Tools;

/// <summary>Ink and paper: the brush stroke of the title screen taken to every menu. What you own is painted on
/// black ink; what you read is written on a sheet. One red.</summary>
public sealed class BrushLook : LabLook
{
    private static readonly Color Ink0 = Ink.Hex("141012"), Paper = Ink.Hex("d6cbba"), Quiet = Ink.Hex("a89f98"), Red = Ink.Hex("b3382c"), OnPaper = Ink.Hex("241b1a"), OnPaperDim = Ink.Hex("5c4f46");

    public BrushLook()
    {
        Body = Load("SofiaSansSemiCondensed", 450);
        Strong = Load("SofiaSansSemiCondensed", 650);
        Title = Head = Load("GrenzeGotisch", 500, false);
        TitleSize = 56;
        BodySize = 18;
        SmallSize = 16;
        ItemSize = 28;
        HeadSize = 26;
        Header = new Rect2(168f, 66f, 944f, 56f);
    }

    public override string Name => "Ink";
    public override Color Text(Part part) => part == Part.Left ? Ink.Hex("f1ebe1") : OnPaper;
    public override Color Dim(Part part) => part == Part.Left ? Quiet : OnPaperDim;
    public override Color Heading(Part part) => part == Part.Left ? Quiet : OnPaper;
    public override Color Good => Ink.Hex("2f5f24");
    public override Color Bad => Ink.Hex("a32a20");
    public override Color Accent(Part part) => Red;
    public override Color RarityText(int r) => Ink.Hex("7a4d08");
    public override Color RowText(bool selected) => selected ? Ink.Hex("fbf3ea") : OnPaper;

    public override void Scene(Control root) => Layer(root, c =>
    {
        Ink.Rect(c, new Rect2(-400f, -400f, 2600f, 1800f), Ink.Hex("0d0a0b", 0.42f));
        // The ink: wide strokes laid over each other.
        for (int i = 0; i < 9; i++)
        {
            Ink.Brush(c, new Rect2(84f + i * 23 % 40, 40f + i * 70f, 1104f - i * 31 % 50, 84f), Ink0, 40 + i, 0.55f);
        }

        // The sheet, its edges cut by hand.
        var rng = new RandomNumberGenerator { Seed = 7 };
        var edge = new System.Collections.Generic.List<Vector2>();
        var sheet = new Rect2(664f, 132f, 472f, 492f);
        for (float x = sheet.Position.X; x < sheet.End.X; x += 26f) { edge.Add(new Vector2(x, sheet.Position.Y + rng.RandfRange(-2f, 2f))); }
        for (float y = sheet.Position.Y; y < sheet.End.Y; y += 26f) { edge.Add(new Vector2(sheet.End.X + rng.RandfRange(-2f, 2f), y)); }
        for (float x = sheet.End.X; x > sheet.Position.X; x -= 26f) { edge.Add(new Vector2(x, sheet.End.Y + rng.RandfRange(-2f, 2f))); }
        for (float y = sheet.End.Y; y > sheet.Position.Y; y -= 26f) { edge.Add(new Vector2(sheet.Position.X + rng.RandfRange(-2f, 2f), y)); }
        Ink.Poly(c, Paper, edge.ToArray());
    });

    public override StyleBox Button(Kind kind, State state, Part part) => new ShapeBox((c, r) =>
    {
        if (state == State.Focus)
        {
            Ink.Line(c, new Vector2(r.Position.X + 8f, r.End.Y + 3f), new Vector2(r.End.X - 8f, r.End.Y + 2f), Text(part), 2f);
            return;
        }

        Color fill = (kind, state) switch
        {
            (_, State.Disabled) => Ink.Hex("231d1f"),
            (Kind.Primary, State.Hover) => Ink.Hex("bf3f31"),
            (Kind.Primary, State.Pressed) => Ink.Hex("8c281f"),
            (Kind.Primary, _) => Red,
            (_, State.Hover) => Ink.Hex("645855"),
            (_, State.Pressed) => Ink.Hex("2c2425"),
            _ => Ink.Hex("3a3131"),
        };
        Ink.Brush(c, r.GrowIndividual(4f, 0f, 4f, 0f), fill, (int)(r.Size.X * 7f) + (int)kind, 0.3f);
    });

    public override Color ButtonText(Kind kind, State state, Part part) => state == State.Disabled ? Ink.Hex("6e6563") : kind == Kind.Danger ? Ink.Hex(state == State.Normal ? "f0998c" : "ffc4b8") : Ink.Hex("fbf3ea");

    public override StyleBox Tab(State state, bool selected) => new ShapeBox((c, r) =>
    {
        if (selected || state != State.Normal)
        {
            Ink.Brush(c, r.GrowIndividual(6f, -2f, 10f, -2f), selected ? Red : Ink.Hex("3a3131"), 12, 0.6f);
        }
    }, 14f, 4f);

    public override Color TabText(State state, bool selected) => selected || state != State.Normal ? Ink.Hex("fbf3ea") : Quiet;

    public override StyleBox Field(bool focus) => new ShapeBox((c, r) =>
    {
        Color line = focus ? Ink.Hex("f1ebe1") : Ink.Hex("6e6563");
        Ink.Line(c, new Vector2(r.Position.X, r.End.Y - 3f), new Vector2(r.GetCenter().X, r.End.Y - 1.5f), line, focus ? 2.5f : 1.5f);
        Ink.Line(c, new Vector2(r.GetCenter().X, r.End.Y - 1.5f), new Vector2(r.End.X, r.End.Y - 3f), line, focus ? 2f : 1f);
    }, 4f);

    public override StyleBox Row(State state, bool selected) => new ShapeBox((c, r) =>
    {
        if (selected || state != State.Normal)
        {
            Ink.Brush(c, r.GrowIndividual(2f, -1f, 2f, -1f), selected ? Red : Ink.Hex("bfb19d"), 31, 0.35f);
        }
        else
        {
            Ink.Line(c, new Vector2(r.Position.X + 12f, r.End.Y), new Vector2(r.End.X - 12f, r.End.Y), new Color(OnPaper, 0.25f));
        }
    });

    public override StyleBox Card() => new ShapeBox((_, _) => { }, 0f, 0f);
    public override StyleBox KeyCap() => new ShapeBox((c, r) => Ink.Outline(c, Quiet, 1.2f, Ink.Cut(r.Grow(-0.5f), 3f, 3f, 3f, 3f)), 8f, 0f);
    public override Color KeyText => Ink.Hex("f1ebe1");
    public override Color BadgeText => Ink.Hex("fbf3ea");
    public override StyleBox Badge() => new ShapeBox((c, r) => Ink.Brush(c, r.GrowIndividual(1f, 0f, 1f, 0f), Red, 5, 0.2f), 6f, 0f);

    public override void Portrait(Rid c, Rect2 r)
    {
        Ink.Brush(c, r.GrowIndividual(10f, 3f, 10f, 5f), Red, 3, 0.18f);
        Ink.Rect(c, r, Ink0);
    }

    public override void Cells(Rid c, Rect2 r, int columns, int rows, float cell)
    {
        var rng = new RandomNumberGenerator { Seed = 3 };
        for (int x = 0; x <= columns; x++)
        {
            Ink.Line(c, new Vector2(r.Position.X + x * cell + rng.RandfRange(-1f, 1f), r.Position.Y - 1f), new Vector2(r.Position.X + x * cell + rng.RandfRange(-1f, 1f), r.End.Y + 1f), new Color(Paper, 0.13f), 1.2f);
        }

        for (int y = 0; y <= rows; y++)
        {
            Ink.Line(c, new Vector2(r.Position.X - 1f, r.Position.Y + y * cell + rng.RandfRange(-1f, 1f)), new Vector2(r.End.X + 1f, r.Position.Y + y * cell + rng.RandfRange(-1f, 1f)), new Color(Paper, 0.13f), 1.2f);
        }
    }

    public override void Item(Rid c, Rect2 r, int rarity, bool hover, bool selected)
    {
        if (selected || hover)
        {
            Ink.Rect(c, r.Grow(-2f), selected ? Ink.Hex("8f8378") : Ink.Hex("4a403f"));
        }
        else
        {
            Ink.Rect(c, r.Grow(-2f), Ink.Hex("272021"));
        }

        Ink.Brush(c, new Rect2(r.Position.X + 3f, r.End.Y - 8f, r.Size.X - 6f, rarity == 0 ? 3f : 5f), new Color(Rarity(rarity), 1f), rarity + 2, 0.8f);
    }

    public override void Slider(Rid c, Rect2 r, float value, bool hover, Part part)
    {
        float y = r.GetCenter().Y;
        Ink.Line(c, new Vector2(r.Position.X, y), new Vector2(r.End.X, y), new Color(OnPaper, 0.4f), 1.5f);
        Ink.Brush(c, new Rect2(r.Position.X, y - 4f, r.Size.X * value, 8f), OnPaper, 9, 0.6f);
        RenderingServer.CanvasItemAddCircle(c, new Vector2(r.Position.X + r.Size.X * value, y), hover ? 9f : 8f, Red);
    }

    public override void Toggle(Rid c, Rect2 r, bool on, bool hover, Part part)
    {
        var box = new Rect2(r.End.X - 24f, r.Position.Y, 23f, 23f);
        Ink.Outline(c, new Color(OnPaper, hover ? 1f : 0.7f), 1.5f, Ink.Cut(box, 2f, 1f, 2f, 1f));
        if (on)
        {
            RenderingServer.CanvasItemAddPolyline(c, new[] { box.Position + new Vector2(4f, 11f), box.Position + new Vector2(10f, 18f), box.Position + new Vector2(26f, -5f) }, new[] { Red }, 4f, true);
        }
    }

    public override void Bar(Rid c, Rect2 r, float value, Part part)
    {
        Ink.Line(c, new Vector2(r.Position.X, r.GetCenter().Y), new Vector2(r.End.X, r.GetCenter().Y), new Color(Paper, 0.35f), 1.2f);
        Ink.Brush(c, new Rect2(r.Position.X, r.Position.Y, r.Size.X * value, r.Size.Y), Paper, 14, 0.9f);
    }

    public override void Divider(Rid c, Rect2 r, Part part) => Ink.Brush(c, new Rect2(r.Position.X, r.GetCenter().Y - 1f, r.Size.X, 2.5f), new Color(OnPaper, 0.75f), 21, 6f);
}
