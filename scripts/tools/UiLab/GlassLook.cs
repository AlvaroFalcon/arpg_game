#nullable enable
using Godot;

namespace ArpgGame.Tools;

/// <summary>A plate of bevelled mirror over the game, which goes out of focus behind it. Hairlines instead of
/// boxes; the only filled things are the main action and what is chosen.</summary>
public sealed class GlassLook : LabLook
{
    private const float Bevel = 12f;
    private static readonly Rect2 Plate = new(132f, 48f, 1016f, 632f);
    private static readonly Color White = Ink.Hex("eef3f3"), Quiet = Ink.Hex("a9b6bb"), Mirror = Ink.Hex("a6e2de"), Dark = Ink.Hex("10171b");

    public GlassLook()
    {
        Body = Load("AlegreyaSans-Regular");
        Strong = Load("AlegreyaSans-Medium");
        Title = Load("AlegreyaSans-Medium", 0, false);
        TitleSize = 38;
        BodySize = 18;
        SmallSize = 16;
        ItemSize = 25;
        HeadSize = 18;
    }

    public override string Name => "Mirror";
    public override Color Text(Part part) => White;
    public override Color Dim(Part part) => Quiet;
    public override Color Good => Ink.Hex("93d69c");
    public override Color Bad => Ink.Hex("ef8d7f");
    public override Color Accent(Part part) => Mirror;

    public override void Scene(Control root)
    {
        Layer(root, c => Ink.Rect(c, new Rect2(-400f, -400f, 2600f, 1800f), Ink.Hex("0b1013", 0.35f)));
        Blur(root, 3f, Ink.Hex("10181c", 0.74f), Plate);
        Layer(root, c =>
        {
            Rect2 o = Plate, i = Plate.Grow(-Bevel);
            Vector2 a = o.Position, b = new(o.End.X, o.Position.Y), d = o.End, e = new(o.Position.X, o.End.Y);
            Vector2 ia = i.Position, ib = new(i.End.X, i.Position.Y), id = i.End, ie = new(i.Position.X, i.End.Y);
            Ink.Poly(c, Ink.Hex("dff3f2", 0.17f), a, b, ib, ia);
            Ink.Poly(c, Ink.Hex("dff3f2", 0.09f), a, ia, ie, e);
            Ink.Poly(c, Ink.Hex("05080a", 0.22f), b, d, id, ib);
            Ink.Poly(c, Ink.Hex("05080a", 0.40f), e, ie, id, d);
            Ink.Frame(c, o, Ink.Hex("dff3f2", 0.30f));
            Ink.Frame(c, i, Ink.Hex("dff3f2", 0.10f));
            // The light a mirror gives back: two slanted bands, across the plate.
            foreach ((float x, float w) in new[] { (660f, 150f), (836f, 36f) })
            {
                Ink.Poly(c, new Color(1f, 1f, 1f, 0.022f), new Vector2(x + 250f, i.Position.Y), new Vector2(x + 250f + w, i.Position.Y), new Vector2(x + w - 100f, i.End.Y), new Vector2(x - 100f, i.End.Y));
            }

            Ink.Across(c, new Rect2(168f, 134f, 944f, 1f), Ink.Hex("dff3f2", 0.30f), Ink.Hex("dff3f2", 0.10f), Ink.Hex("dff3f2", 0.10f));
        });
    }

    public override StyleBox Button(Kind kind, State state, Part part) => new ShapeBox((c, r) =>
    {
        if (state == State.Focus)
        {
            Ink.Frame(c, r.Grow(3f), Mirror, 2f);
            return;
        }

        if (kind == Kind.Primary)
        {
            Ink.Rect(c, r, state switch { State.Hover => White, State.Pressed => Ink.Hex("86c4c1"), _ => Mirror });
            Ink.Rect(c, new Rect2(r.Position, r.Size.X, 1f), White);
            return;
        }

        Color line = kind == Kind.Danger ? Bad : White;
        Ink.Rect(c, r, new Color(line, state switch { State.Hover => 0.16f, State.Pressed => 0.24f, State.Disabled => 0f, _ => 0.05f }));
        Ink.Frame(c, r, new Color(line, state switch { State.Hover => 0.75f, State.Disabled => 0.10f, _ => 0.26f }));
    });

    public override Color ButtonText(Kind kind, State state, Part part) =>
        state == State.Disabled ? new Color(Quiet, 0.5f) : kind == Kind.Primary ? Dark : kind == Kind.Danger ? Ink.Hex("f6b3a8") : White;

    public override StyleBox Tab(State state, bool selected) => new ShapeBox((c, r) =>
    {
        float rule = 34f + r.Size.Y / 2f; // where the header's rule passes, from the top of the tab
        if (selected)
        {
            Ink.Rect(c, new Rect2(r.Position.X, rule - 1f, r.Size.X, 2f), Mirror);
            Ink.Down(c, new Rect2(r.Position.X, rule - 53f, r.Size.X, 52f), new Color(Mirror, 0f), new Color(Mirror, 0.15f));
        }
        else if (state != State.Normal)
        {
            Ink.Rect(c, new Rect2(r.Position.X, rule, r.Size.X, 1f), new Color(White, 0.8f));
        }
    }, 14f, 4f);

    public override Color TabText(State state, bool selected) => selected || state != State.Normal ? White : Quiet;

    public override StyleBox Field(bool focus) => new ShapeBox((c, r) =>
    {
        Ink.Rect(c, r, Ink.Hex("05080a", 0.35f));
        Ink.Rect(c, new Rect2(r.Position.X, r.End.Y - (focus ? 2f : 1f), r.Size.X, focus ? 2f : 1f), focus ? Mirror : new Color(White, 0.35f));
    }, 12f);

    public override StyleBox Row(State state, bool selected) => new ShapeBox((c, r) =>
    {
        Ink.Rect(c, new Rect2(r.Position.X, r.End.Y - 1f, r.Size.X, 1f), new Color(White, 0.10f));
        if (selected)
        {
            Ink.Across(c, r, new Color(Mirror, 0.24f), new Color(Mirror, 0.05f));
            Ink.Rect(c, new Rect2(r.Position, 2f, r.Size.Y), Mirror);
        }
        else if (state != State.Normal)
        {
            Ink.Rect(c, r, new Color(White, 0.07f));
        }
    });

    public override StyleBox Card() => new ShapeBox((c, r) =>
    {
        Ink.Rect(c, r, Ink.Hex("070b0e", 0.58f));
        Ink.Rect(c, new Rect2(r.Position, r.Size.X, 2f), Rarity(2));
        Ink.Frame(c, r, new Color(White, 0.12f));
    }, 20f, 16f);

    public override StyleBox KeyCap() => new ShapeBox((c, r) => Ink.Frame(c, r, new Color(White, 0.4f)), 7f, 0f);
    public override Color KeyText => White;
    public override Color BadgeText => Dark;

    public override void Portrait(Rid c, Rect2 r)
    {
        Ink.Rect(c, r, Dark);
        Ink.Frame(c, r, new Color(White, 0.45f));
    }

    public override void Cells(Rid c, Rect2 r, int columns, int rows, float cell)
    {
        Ink.Rect(c, r, Ink.Hex("05080a", 0.42f));
        for (int x = 0; x <= columns; x++)
        {
            Ink.Rect(c, new Rect2(r.Position.X + x * cell, r.Position.Y, 1f, r.Size.Y), new Color(White, x % columns == 0 ? 0.22f : 0.07f));
        }

        for (int y = 0; y <= rows; y++)
        {
            Ink.Rect(c, new Rect2(r.Position.X, r.Position.Y + y * cell, r.Size.X, 1f), new Color(White, y % rows == 0 ? 0.22f : 0.07f));
        }
    }

    public override void Item(Rid c, Rect2 r, int rarity, bool hover, bool selected)
    {
        Rect2 box = r.Grow(-2f);
        Ink.Down(c, box, new Color(Rarity(rarity), rarity == 0 ? 0.05f : 0.08f), new Color(Rarity(rarity), rarity == 0 ? 0.08f : 0.30f));
        Ink.Rect(c, new Rect2(box.Position.X, box.End.Y - 2f, box.Size.X, 2f), new Color(Rarity(rarity), rarity == 0 ? 0.45f : 1f));
        if (selected || hover)
        {
            Ink.Frame(c, r, selected ? White : new Color(White, 0.6f), selected ? 2f : 1f);
        }
    }

    public override void Slider(Rid c, Rect2 r, float value, bool hover, Part part)
    {
        float y = Mathf.Round(r.GetCenter().Y), x = r.Position.X + r.Size.X * value;
        Ink.Rect(c, new Rect2(r.Position.X, y, r.Size.X, 1f), new Color(White, 0.35f));
        Ink.Rect(c, new Rect2(r.Position.X, y - 1f, r.Size.X * value, 3f), Mirror);
        Ink.Diamond(c, new Vector2(x, y + 0.5f), hover ? 8f : 7f, White);
    }

    public override void Toggle(Rid c, Rect2 r, bool on, bool hover, Part part)
    {
        Rect2 box = r.Grow(-2f);
        Ink.Rect(c, box, on ? new Color(Mirror, 0.35f) : Ink.Hex("05080a", 0.4f));
        Ink.Frame(c, box, on ? Mirror : new Color(White, hover ? 0.7f : 0.4f));
        Ink.Diamond(c, new Vector2(on ? box.End.X - 11f : box.Position.X + 11f, box.GetCenter().Y), 6f, on ? White : Quiet);
    }

    public override void Bar(Rid c, Rect2 r, float value, Part part)
    {
        var line = new Rect2(r.Position.X, r.GetCenter().Y - 2f, r.Size.X, 4f);
        Ink.Rect(c, line, new Color(White, 0.14f));
        Ink.Rect(c, new Rect2(line.Position, line.Size.X * value, 4f), Mirror);
    }

    public override void Divider(Rid c, Rect2 r, Part part) => Ink.Rect(c, new Rect2(r.Position.X, r.GetCenter().Y, r.Size.X, 1f), new Color(White, 0.16f));
}
