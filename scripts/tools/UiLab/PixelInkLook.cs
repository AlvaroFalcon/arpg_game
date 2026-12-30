#nullable enable
using Godot;

namespace ArpgGame.Tools;

/// <summary><see cref="BrushLook"/>'s ink, paper and red drawn in pixels, two screen pixels to each drawn one, like
/// the sprites. <paramref name="smoothText"/> keeps smooth letters for what is read and pixels for the titles.</summary>
public sealed class PixelInkLook : LabLook
{
    private const float U = 2f;
    private static readonly Color Ink0 = Ink.Hex("141012"), InkDry = Ink.Hex("211a1c"), Paper = Ink.Hex("d6cbba"), PaperLight = Ink.Hex("e8dfd0"), PaperShade = Ink.Hex("b5a792");
    private static readonly Color White = Ink.Hex("f1ebe1"), Quiet = Ink.Hex("a89f98"), OnPaper = Ink.Hex("241b1a"), OnPaperDim = Ink.Hex("5c4f46");
    private static readonly Color[] Red = { Ink.Hex("7e211b"), Ink.Hex("b3382c"), Ink.Hex("d4604c") };
    private static readonly Color[] RedLit = { Ink.Hex("96291f"), Ink.Hex("bf3f31"), Ink.Hex("e87a62") };
    private static readonly Color[] RedDeep = { Ink.Hex("5c1713"), Ink.Hex("8c281f"), Ink.Hex("a83a2e") };
    private static readonly Color[] Ash = { Ink.Hex("2a2223"), Ink.Hex("3d3333"), Ink.Hex("574a48") };
    private static readonly Color[] AshLit = { Ink.Hex("463b3a"), Ink.Hex("645855"), Ink.Hex("85766f") };
    private static readonly Color[] AshDeep = { Ink.Hex("1c1718"), Ink.Hex("2c2425"), Ink.Hex("3d3333") };
    private static readonly Color[] AshOff = { Ink.Hex("1b1618"), Ink.Hex("231d1f"), Ink.Hex("2a2324") };
    private static readonly Color[] Bone = { PaperShade, Paper, PaperLight };
    private static readonly Color[] Black = { Ink.Hex("100b0b"), OnPaper, Ink.Hex("4a3b37") };
    private static readonly Color[] Sand = { Ink.Hex("a89a85"), Ink.Hex("bfb19d"), Ink.Hex("cdc0ad") };

    private readonly bool _smoothText;

    public PixelInkLook(bool smoothText)
    {
        _smoothText = smoothText;
        OneSize = !smoothText;
        // The same letters exist drawn 10 and 15 pixels tall: at 1080p the window is one and a half times the
        // interface, and there the taller ones land on whole pixels.
        float scale = DisplayServer.WindowGetSize().Y / 720f;
        bool tall = scale is > 1.25f and < 1.75f;
        Font letters = LoadPixel(tall ? "Jersey15" : "Jersey10");
        Body = smoothText ? Load("SofiaSansSemiCondensed", 450) : letters;
        Strong = smoothText ? Load("SofiaSansSemiCondensed", 650) : letters;
        Title = LoadPixel("PixelGotisch24");
        Head = LoadPixel("PixelGotisch18");
        TitleSize = 48; // twice their own grids: their pixels are the menu's
        HeadSize = 36;
        BodySize = smoothText || tall ? 18 : 19;
        SmallSize = smoothText ? 16 : BodySize;
        ItemSize = smoothText ? 28 : BodySize * 3 / 2;
        Header = new Rect2(168f, 72f, 944f, 52f);
    }

    public override string Name => _smoothText ? "Pixel ink, smooth text" : "Pixel ink";
    public override Color Text(Part part) => part == Part.Left ? White : OnPaper;
    public override Color Dim(Part part) => part == Part.Left ? Quiet : OnPaperDim;
    public override Color Heading(Part part) => part == Part.Left ? Quiet : OnPaper;
    public override Color Good => Ink.Hex("2f5f24");
    public override Color Bad => Ink.Hex("a32a20");
    public override Color Accent(Part part) => Red[1];
    public override Color RarityText(int r) => Ink.Hex("7a4d08");
    public override Color RowText(bool selected) => selected ? Ink.Hex("fbf3ea") : OnPaper;

    private static float Snap(float v) => Mathf.Round(v / U) * U;

    private static void Px(Rid c, float x, float y, float w, float h, Color color) => Ink.Rect(c, new Rect2(x, y, w, h), color);

    /// <summary>A brush stroke in pixels: rows of hairs that end in steps, lit along the top, darker below, and with
    /// a few loose pixels where the brush ran dry. The ramp goes from dark to light.</summary>
    private static void Stroke(Rid c, Rect2 r, Color[] ramp, int seed, float reach)
    {
        var rng = new RandomNumberGenerator { Seed = (ulong)(seed * 7919 + 13) };
        int rows = Mathf.Max(1, Mathf.RoundToInt(r.Size.Y / U)), row = 0;
        float a = rng.Randf(), b = rng.Randf();
        while (row < rows)
        {
            int run = Mathf.Min(rng.RandiRange(1, rows > 24 ? 3 : 2), rows - row);
            float middle = Mathf.Abs(2f * (row + run / 2f) / rows - 1f), round = middle * middle * middle * 0.55f;
            a = Mathf.Clamp(a + rng.RandfRange(-0.45f, 0.45f), 0f, 1f);
            b = Mathf.Clamp(b + rng.RandfRange(-0.5f, 0.5f), 0f, 1f);
            float left = Snap(r.Position.X + reach * (a * 0.5f + round)), right = Snap(r.End.X - reach * (b * 0.8f + round));
            float y = r.Position.Y + row * U, h = run * U;
            Px(c, left, y, right - left, h, ramp[1]);
            if (rows > 5)
            {
                // Grain at both ends, never under the words.
                for (int k = 0; k < 2; k++)
                {
                    float w = Snap(rng.RandfRange(4f, reach + 2f)), x = k == 0 ? left : right - w;
                    float part = (float)row / rows;
                    if (rng.Randf() < 0.55f)
                    {
                        Px(c, x, y, Mathf.Min(w, right - x), U, part < 0.35f ? ramp[2] : part > 0.7f || k > 0 ? ramp[0] : ramp[1]);
                    }
                }
            }

            if (rows > 5 && rng.Randf() < 0.45f)
            {
                float x = right + U * rng.RandiRange(1, 3);
                Px(c, x, y, U * rng.RandiRange(1, Mathf.Max(1, (int)(reach / 6f))), U, ramp[rng.RandiRange(0, 1)]);
            }

            row += run;
        }

        if (rows > 5)
        {
            Px(c, Snap(r.Position.X + reach), r.Position.Y, Snap(r.Size.X - reach * 2f), U, ramp[2]);
            Px(c, Snap(r.Position.X + reach), r.Position.Y + (rows - 1) * U, Snap(r.Size.X - reach * 2f), U, ramp[0]);
        }
    }

    private static void Bitmap(Rid c, Vector2 at, Color color, params string[] rows)
    {
        for (int y = 0; y < rows.Length; y++)
        {
            for (int x = 0; x < rows[y].Length; x++)
            {
                int from = x;
                while (x < rows[y].Length && rows[y][x] == '#')
                {
                    x++;
                }

                if (x > from)
                {
                    Px(c, at.X + from * U, at.Y + y * U, (x - from) * U, U, color);
                }
            }
        }
    }

    /// <summary>A frame without its corner pixels.</summary>
    private static void Frame(Rid c, Rect2 r, Color color)
    {
        Px(c, r.Position.X + U, r.Position.Y, r.Size.X - 2f * U, U, color);
        Px(c, r.Position.X + U, r.End.Y - U, r.Size.X - 2f * U, U, color);
        Px(c, r.Position.X, r.Position.Y + U, U, r.Size.Y - 2f * U, color);
        Px(c, r.End.X - U, r.Position.Y + U, U, r.Size.Y - 2f * U, color);
    }

    private static void Sheet(Rid c, Rect2 r)
    {
        var rng = new RandomNumberGenerator { Seed = 11 };
        Rect2 body = r.Grow(-8f);
        Ink.Rect(c, body, Paper);
        // Each side torn in steps: light catches the top and the left, the other two turn away from it.
        for (int side = 0; side < 4; side++)
        {
            bool flat = side < 2;
            float length = flat ? body.Size.X : body.Size.Y, at = 0f;
            int out_ = 2;
            while (at < length)
            {
                float run = Mathf.Min(U * rng.RandiRange(3, 16), length - at);
                out_ = Mathf.Clamp(out_ + rng.RandiRange(-1, 1), 1, 4);
                float d = out_ * U;
                Rect2 piece = side switch
                {
                    0 => new Rect2(body.Position.X + at, body.Position.Y - d, run, d),
                    1 => new Rect2(body.Position.X + at, body.End.Y, run, d),
                    2 => new Rect2(body.Position.X - d, body.Position.Y + at, d, run),
                    _ => new Rect2(body.End.X, body.Position.Y + at, d, run),
                };
                Ink.Rect(c, piece, Paper);
                Color edge = side is 0 or 2 ? PaperLight : PaperShade;
                Ink.Rect(c, side switch
                {
                    0 => new Rect2(piece.Position, run, U),
                    1 => new Rect2(piece.Position.X, piece.End.Y - U, run, U),
                    2 => new Rect2(piece.Position, U, run),
                    _ => new Rect2(piece.End.X - U, piece.Position.Y, U, run),
                }, edge);
                at += run;
            }
        }

        // Fibres of the paper, only by its edges: in the middle they would read as minus signs.
        for (int i = 0; i < 70; i++)
        {
            float along = rng.Randf(), in_ = rng.RandfRange(0f, 14f), w = U * rng.RandiRange(1, 4);
            Vector2 at = (i % 4) switch
            {
                0 => new Vector2(body.Position.X + along * (body.Size.X - w), body.Position.Y + in_ * 0.4f),
                1 => new Vector2(body.Position.X + along * (body.Size.X - w), body.End.Y - U - in_),
                2 => new Vector2(body.Position.X + in_, body.Position.Y + along * (body.Size.Y - U)),
                _ => new Vector2(body.End.X - w - in_, body.Position.Y + along * (body.Size.Y - U)),
            };
            Px(c, Snap(at.X), Snap(at.Y), w, U, i % 3 == 0 ? PaperLight : Ink.Hex("c6b9a5"));
        }
    }

    public override void Scene(Control root) => Layer(root, c =>
    {
        Ink.Rect(c, new Rect2(-400f, -400f, 2600f, 1800f), Ink.Hex("0d0a0b", 0.42f));
        Color[] ink = { Ink0, Ink0, Ink0 };
        for (int i = 0; i < 9; i++)
        {
            Stroke(c, new Rect2(88f + i * 22 % 40, 40f + i * 70f, 1100f - i * 30 % 50, 82f), ink, 60 + i, 44f);
        }

        // Where the brush went over twice.
        var rng = new RandomNumberGenerator { Seed = 5 };
        for (int i = 0; i < 120; i++)
        {
            bool right = i % 2 == 0;
            float w = U * rng.RandiRange(4, 26), x = right ? 1150f - Mathf.Abs(rng.Randfn(0f, 60f)) - w : 130f + Mathf.Abs(rng.Randfn(0f, 60f));
            Px(c, Snap(x), Snap(rng.RandfRange(48f, 670f)), w, U, InkDry);
        }

        Sheet(c, new Rect2(660f, 130f, 476f, 496f));
    });

    public override StyleBox Button(Kind kind, State state, Part part) => new ShapeBox((c, r) =>
    {
        if (state == State.Focus)
        {
            Frame(c, r.Grow(2f * U), Text(part));
            return;
        }

        Color[] ramp = (kind, state) switch
        {
            (_, State.Disabled) => AshOff,
            (Kind.Primary, State.Hover) => RedLit,
            (Kind.Primary, State.Pressed) => RedDeep,
            (Kind.Primary, _) => Red,
            (_, State.Hover) => AshLit,
            (_, State.Pressed) => AshDeep,
            _ => Ash,
        };
        Stroke(c, new Rect2(r.Position.X - 4f, r.Position.Y, r.Size.X + 8f, Snap(r.Size.Y)), ramp, (int)r.Size.X + (int)kind, 14f);
    });

    public override Color ButtonText(Kind kind, State state, Part part) => state == State.Disabled ? Ink.Hex("766c69") : kind == Kind.Danger ? Ink.Hex(state == State.Normal ? "f0998c" : "ffc4b8") : Ink.Hex("fbf3ea");

    public override StyleBox Tab(State state, bool selected) => new ShapeBox((c, r) =>
    {
        if (selected || state != State.Normal)
        {
            Stroke(c, new Rect2(r.Position.X - 6f, 2f, r.Size.X + 14f, Snap(r.Size.Y) - 4f), selected ? Red : Ash, 21, 18f);
        }
    }, 14f, 4f);

    public override Color TabText(State state, bool selected) => selected || state != State.Normal ? Ink.Hex("fbf3ea") : Quiet;

    public override StyleBox Field(bool focus) => new ShapeBox((c, r) =>
    {
        float y = Snap(r.End.Y) - 2f * U;
        Color line = focus ? White : Ink.Hex("766c69");
        Px(c, r.Position.X, y, Snap(r.Size.X * 0.62f), U, line);
        Px(c, r.Position.X + 3f * U, y + U, Snap(r.Size.X) - 3f * U, U, line);
        if (focus)
        {
            Px(c, r.Position.X + 8f * U, y + 2f * U, Snap(r.Size.X * 0.7f), U, line);
        }
    }, 4f);

    public override StyleBox Row(State state, bool selected) => new ShapeBox((c, r) =>
    {
        if (selected || state != State.Normal)
        {
            Stroke(c, new Rect2(r.Position.X - 4f, 0f, r.Size.X + 12f, Snap(r.Size.Y) - 2f), selected ? Red : Sand, 33, 12f);
        }
        else
        {
            for (float x = 12f; x < r.Size.X - 12f; x += 6f * U)
            {
                Px(c, r.Position.X + x, Snap(r.End.Y) - U, 4f * U, U, PaperShade);
            }
        }
    });

    public override StyleBox Card() => new ShapeBox((_, _) => { }, 0f, 0f);

    public override StyleBox KeyCap() => new ShapeBox((c, r) =>
    {
        var box = new Rect2(0f, 0f, Snap(r.Size.X), Snap(r.Size.Y));
        Frame(c, box, Ink.Hex("766c69"));
        Px(c, box.Position.X + U, box.End.Y - 2f * U, box.Size.X - 2f * U, U, Ink.Hex("463b3a"));
    }, 8f, _smoothText ? 1f : 3f);

    public override Color KeyText => White;
    public override Color BadgeText => Ink.Hex("fbf3ea");
    public override StyleBox Badge() => new ShapeBox((c, r) => Stroke(c, new Rect2(r.Position.X - 2f, 0f, r.Size.X + 4f, Snap(r.Size.Y)), Red, 4, 5f), 6f, 0f);

    public override void Portrait(Rid c, Rect2 r)
    {
        Stroke(c, r.GrowIndividual(8f, 4f, 8f, 6f), Red, 6, 8f);
        Ink.Rect(c, r, Ink0);
    }

    public override void Cells(Rid c, Rect2 r, int columns, int rows, float cell)
    {
        Color line = Ink.Hex("352c2d"), knot = Ink.Hex("574a48");
        for (int x = 0; x <= columns; x++)
        {
            Px(c, r.Position.X + x * cell - 1f, r.Position.Y, U, r.Size.Y, line);
        }

        for (int y = 0; y <= rows; y++)
        {
            Px(c, r.Position.X, r.Position.Y + y * cell - 1f, r.Size.X, U, line);
        }

        for (int i = 0; i < (columns + 1) * (rows + 1); i++)
        {
            Px(c, r.Position.X + i % (columns + 1) * cell - 1f, r.Position.Y + i / (columns + 1) * cell - 1f, U, U, knot);
        }
    }

    public override void Item(Rid c, Rect2 r, int rarity, bool hover, bool selected)
    {
        Color color = Rarity(rarity);
        Rect2 box = r.Grow(-1f);
        Ink.Rect(c, box, selected ? Ink.Hex("8f8378") : hover ? Ink.Hex("463b3a") : Ink.Hex("241d1f"));
        if (selected)
        {
            Px(c, box.Position.X, box.Position.Y, box.Size.X, U, Paper);
            Px(c, box.Position.X, box.Position.Y, U, box.Size.Y, Paper);
        }

        // The stroke below is longer and thicker the rarer the thing.
        float inset = rarity == 0 ? 8f : 4f, high = rarity == 0 ? U : 2f * U;
        var line = new Rect2(r.Position.X + inset, r.End.Y - 4f - high, r.Size.X - 2f * inset, high);
        Px(c, line.Position.X, line.Position.Y, line.Size.X - 2f * U, U, color);
        if (rarity > 0)
        {
            Px(c, line.Position.X + 2f * U, line.Position.Y + U, line.Size.X - 2f * U, U, color.Darkened(0.22f));
        }
    }

    public override void Slider(Rid c, Rect2 r, float value, bool hover, Part part)
    {
        float y = Snap(r.GetCenter().Y), x = Snap(r.Size.X * value);
        Px(c, r.Position.X, y - 1f, Snap(r.Size.X), U, PaperShade);
        Stroke(c, new Rect2(r.Position.X, y - 5f, x, 10f), Black, 9, 6f);
        string[] knob = { "..####..", ".######.", "########", "########", "########", "########", ".######.", "..####.." };
        Vector2 at = r.Position + new Vector2(x - 8f, y - 8f);
        Bitmap(c, at, hover ? RedLit[1] : Red[1], knob);
        Px(c, at.X + 2f * U, at.Y + U, 2f * U, U, Red[2]);
        Px(c, at.X + U, at.Y + 2f * U, U, 2f * U, Red[2]);
        Px(c, at.X + 2f * U, at.Y + 7f * U, 4f * U, U, Red[0]);
    }

    public override void Toggle(Rid c, Rect2 r, bool on, bool hover, Part part)
    {
        var box = new Rect2(r.End.X - 24f, r.Position.Y, 24f, 24f);
        Frame(c, box, hover ? Red[1] : OnPaper);
        if (on)
        {
            Bitmap(c, box.Position + new Vector2(2f * U, -2f * U), Red[1],
                "..........##", ".........###", "........###.", ".......###..", "##.....###..", "###...###...", ".###..###...", "..######....", "...####.....", "....###.....", "....##......");
        }
    }

    public override void Bar(Rid c, Rect2 r, float value, Part part)
    {
        Px(c, r.Position.X, r.Position.Y + 3f, Snap(r.Size.X), U, Ink.Hex("574a48"));
        Stroke(c, new Rect2(r.Position.X, r.Position.Y - 2f, Snap(r.Size.X * value), 12f), Bone, 14, 6f);
    }

    public override void Divider(Rid c, Rect2 r, Part part)
    {
        float y = Snap(r.GetCenter().Y);
        Px(c, r.Position.X, y, Snap(r.Size.X) - 5f * U, U, OnPaper);
        Px(c, r.Position.X + 6f * U, y + U, Snap(r.Size.X * 0.55f), U, OnPaper);
        Px(c, r.End.X - 3f * U, y, 2f * U, U, OnPaper);
    }
}
