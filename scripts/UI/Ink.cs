#nullable enable
using System;
using Godot;

namespace ArpgGame.UI;

/// <summary>
/// How the interface is drawn — docs/design/menus.md -> "Look": black ink laid with a brush, torn paper for what is
/// read, and one red for what is chosen, all in pixels two units wide, like the sprites'. Everything draws on a canvas
/// item by its id, so style boxes and controls share it, and the same seed always gives the same stroke.
/// </summary>
public static class Ink
{
    /// <summary>One drawn pixel, in units of the interface.</summary>
    public const float U = 2f;

    // The ink and its steps up, from the ground to the lines on it.
    public static readonly Color Black = Hex("141012"), Dry = Hex("211a1c"), Raised = Hex("241d1f"), Line = Hex("352c2d"), Knot = Hex("574a48"), Faint = Hex("766c69");

    // What is written on ink, and on paper.
    public static readonly Color White = Hex("f1ebe1"), Quiet = Hex("a89f98"), OnRed = Hex("fbf3ea");
    public static readonly Color Paper = Hex("d6cbba"), PaperLight = Hex("e8dfd0"), PaperShade = Hex("b5a792"), PaperFibre = Hex("c6b9a5"), OnPaper = Hex("241b1a"), OnPaperDim = Hex("5c4f46");

    /// <summary>A colour with the tones the brush needs: its shade, itself and its light.</summary>
    public readonly record struct Ramp(Color Dark, Color Base, Color Light)
    {
        public Ramp(string dark, string mid, string light) : this(Hex(dark), Hex(mid), Hex(light))
        {
        }

        /// <summary>The tones of any colour.</summary>
        public static Ramp Of(Color c) => new(c.Darkened(0.32f), c, c.Lightened(0.24f));

        public static Ramp Flat(Color c) => new(c, c, c);

        public Ramp Fade(float a) => new(Dark with { A = Dark.A * a }, Base with { A = Base.A * a }, Light with { A = Light.A * a });
    }

    public static readonly Ramp Red = new("7e211b", "b3382c", "d4604c"), RedLit = new("96291f", "bf3f31", "e87a62"), RedDeep = new("5c1713", "8c281f", "a83a2e");
    public static readonly Ramp Ash = new("2a2223", "3d3333", "574a48"), AshLit = new("463b3a", "645855", "85766f"), AshDeep = new("1c1718", "2c2425", "3d3333"), AshOff = new("1b1618", "231d1f", "2a2324");
    public static readonly Ramp Bone = new("b5a792", "d6cbba", "e8dfd0"), Sand = new("a89a85", "bfb19d", "cdc0ad"), Soot = new("100b0b", "241b1a", "4a3b37");
    public static readonly Ramp Blue = new("233f66", "3a6597", "6b93bd"), Green = new("2f5128", "4d7a3c", "7ea462"), Ochre = new("7a5418", "b98a31", "dcb765");

    public static Color Hex(string hex, float a = 1f) => new(Color.FromHtml(hex), a);

    /// <summary>To the drawn pixels.</summary>
    public static float Snap(float v) => Mathf.Round(v / U) * U;

    public static Vector2 Snap(Vector2 v) => new(Snap(v.X), Snap(v.Y));

    public static void Rect(Rid c, Rect2 r, Color color) => RenderingServer.CanvasItemAddRect(c, r, color);

    public static void Px(Rid c, float x, float y, float w, float h, Color color)
    {
        if (w > 0f && h > 0f)
        {
            RenderingServer.CanvasItemAddRect(c, new Rect2(x, y, w, h), color);
        }
    }

    /// <summary>Chance with a seed, without an engine object behind it: strokes are drawn many times a second.</summary>
    public struct Grain
    {
        private uint _s;

        public Grain(int seed) => _s = (uint)(seed * 7919 + 13) * 2654435761u | 1u;

        public float Next()
        {
            _s ^= _s << 13;
            _s ^= _s >> 17;
            _s ^= _s << 5;
            return (_s >> 8) / 16777216f;
        }

        public float Range(float a, float b) => a + (b - a) * Next();

        /// <summary>A whole number, both ends included.</summary>
        public int Int(int a, int b) => a + Mathf.Min((int)(Next() * (b - a + 1)), b - a);
    }

    /// <summary>
    /// A brush stroke: rows of hairs that end in steps, lit along the top and darker below, with a few loose pixels
    /// where the brush ran dry. <paramref name="reach"/> is how uneven its ends are; the words go between them.
    /// </summary>
    public static void Stroke(Rid c, Rect2 r, Ramp ramp, int seed, float reach)
    {
        if (r.Size.X < U || r.Size.Y < U)
        {
            return;
        }

        reach = Mathf.Min(reach, r.Size.X * 0.4f);
        var rng = new Grain(seed);
        float top = Snap(r.Position.Y);
        int rows = Mathf.Max(1, Mathf.RoundToInt(r.Size.Y / U)), row = 0;
        bool toned = rows > 5 && ramp.Dark != ramp.Light;
        float a = rng.Next(), b = rng.Next();
        while (row < rows)
        {
            int run = Mathf.Min(rng.Int(1, rows > 24 ? 3 : 2), rows - row);
            float middle = Mathf.Abs(2f * (row + run / 2f) / rows - 1f), round = middle * middle * middle * 0.55f;
            a = Mathf.Clamp(a + rng.Range(-0.45f, 0.45f), 0f, 1f);
            b = Mathf.Clamp(b + rng.Range(-0.5f, 0.5f), 0f, 1f);
            float left = Snap(r.Position.X + reach * (a * 0.5f + round)), right = Snap(r.End.X - reach * (b * 0.8f + round));
            float y = top + row * U, h = run * U;
            Px(c, left, y, right - left, h, ramp.Base);
            if (toned)
            {
                // Grain at both ends, never under the words.
                for (int k = 0; k < 2; k++)
                {
                    float w = Snap(rng.Range(4f, reach + 2f)), x = k == 0 ? left : right - w, part = (float)row / rows;
                    if (rng.Next() < 0.55f)
                    {
                        Color tone = part < 0.35f ? ramp.Light : part > 0.7f || k > 0 ? ramp.Dark : ramp.Base;
                        Px(c, Mathf.Max(x, left), y, Mathf.Min(w, right - Mathf.Max(x, left)), U, tone);
                    }
                }
            }

            if (rows > 5 && rng.Next() < 0.45f)
            {
                Px(c, right + U * rng.Int(1, 3), y, U * rng.Int(1, Mathf.Max(1, (int)(reach / 6f))), U, rng.Next() < 0.5f ? ramp.Dark : ramp.Base);
            }

            row += run;
        }

        if (toned)
        {
            float x = Snap(r.Position.X + reach), w = Snap(r.Size.X - reach * 2f);
            Px(c, x, top, w, U, ramp.Light);
            Px(c, x, top + (rows - 1) * U, w, U, ramp.Dark);
        }
    }

    /// <summary>The ground of a whole panel: ink laid with a wide brush, whose sides run past <paramref name="r"/> by
    /// about <paramref name="reach"/> and whose drier passes show near them.</summary>
    public static void Blot(Rid c, Rect2 r, int seed, float reach = 40f)
    {
        r = new Rect2(Snap(r.Position), Snap(r.Size));
        Rect(c, r, Black);
        var rng = new Grain(seed);
        Ramp ink = Ramp.Flat(Black);
        float step = Mathf.Clamp(r.Size.Y / 6f, 24f, 72f), wide = step + 12f;
        int n = Mathf.Max(1, Mathf.CeilToInt(r.Size.Y / step));
        for (int i = 0; i < n; i++)
        {
            float y = Mathf.Min(r.Position.Y - 6f + i * step, r.End.Y + 6f - wide), left = reach * rng.Range(0.55f, 1f), right = reach * rng.Range(0.6f, 1.1f);
            Stroke(c, new Rect2(r.Position.X - left, y, r.Size.X + left + right, wide), ink, seed + 60 + i, reach);
        }

        // Where the brush went over twice.
        int marks = (int)(r.Size.Y / 9f);
        for (int i = 0; i < marks; i++)
        {
            float w = U * rng.Int(3, 20), in_ = rng.Next() * rng.Next() * reach * 2.2f - reach * 0.4f;
            Px(c, Snap(i % 2 == 0 ? r.Position.X + in_ : r.End.X - in_ - w), Snap(rng.Range(r.Position.Y, r.End.Y - U)), w, U, Dry);
        }
    }

    /// <summary>A torn sheet of paper inside <paramref name="r"/>: lit along the top and the left, shaded on the other two sides.</summary>
    public static void Sheet(Rid c, Rect2 r, int seed)
    {
        var rng = new Grain(seed);
        r = new Rect2(Snap(r.Position), Snap(r.Size));
        Rect2 body = r.Grow(-8f);
        Rect(c, body, Paper);
        for (int side = 0; side < 4; side++)
        {
            bool flat = side < 2;
            float length = flat ? body.Size.X : body.Size.Y, at = 0f;
            int out_ = 2;
            while (at < length)
            {
                float run = Mathf.Min(U * rng.Int(3, 16), length - at);
                out_ = Mathf.Clamp(out_ + rng.Int(-1, 1), 1, 4);
                float d = out_ * U;
                Rect2 piece = side switch
                {
                    0 => new Rect2(body.Position.X + at, body.Position.Y - d, run, d),
                    1 => new Rect2(body.Position.X + at, body.End.Y, run, d),
                    2 => new Rect2(body.Position.X - d, body.Position.Y + at, d, run),
                    _ => new Rect2(body.End.X, body.Position.Y + at, d, run),
                };
                Rect(c, piece, Paper);
                Rect(c, side switch
                {
                    0 => new Rect2(piece.Position, run, U),
                    1 => new Rect2(piece.Position.X, piece.End.Y - U, run, U),
                    2 => new Rect2(piece.Position, U, run),
                    _ => new Rect2(piece.End.X - U, piece.Position.Y, U, run),
                }, side is 0 or 2 ? PaperLight : PaperShade);
                at += run;
            }
        }

        // Its fibres, only by the edges: in the middle they would read as minus signs.
        int fibres = Mathf.Clamp((int)((body.Size.X + body.Size.Y) / 14f), 6, 80);
        for (int i = 0; i < fibres; i++)
        {
            float along = rng.Next(), in_ = rng.Range(0f, 10f), w = U * rng.Int(1, 4);
            Vector2 at = (i % 4) switch
            {
                0 => new Vector2(body.Position.X + along * (body.Size.X - w), body.Position.Y + in_ * 0.4f),
                1 => new Vector2(body.Position.X + along * (body.Size.X - w), body.End.Y - U - in_ * 0.5f),
                2 => new Vector2(body.Position.X + in_ * 0.5f, body.Position.Y + along * (body.Size.Y - U)),
                _ => new Vector2(body.End.X - w - in_ * 0.5f, body.Position.Y + along * (body.Size.Y - U)),
            };
            Px(c, Snap(at.X), Snap(at.Y), w, U, i % 3 == 0 ? PaperLight : PaperFibre);
        }
    }

    /// <summary>A line frame without its corner pixels.</summary>
    public static void Frame(Rid c, Rect2 r, Color color)
    {
        r = new Rect2(Snap(r.Position), Snap(r.Size));
        Px(c, r.Position.X + U, r.Position.Y, r.Size.X - 2f * U, U, color);
        Px(c, r.Position.X + U, r.End.Y - U, r.Size.X - 2f * U, U, color);
        Px(c, r.Position.X, r.Position.Y + U, U, r.Size.Y - 2f * U, color);
        Px(c, r.End.X - U, r.Position.Y + U, U, r.Size.Y - 2f * U, color);
    }

    /// <summary>A rule drawn with a pen that was pressed harder along its first half.</summary>
    public static void Rule(Rid c, float x, float y, float width, Color color)
    {
        x = Snap(x);
        y = Snap(y);
        width = Snap(width);
        Px(c, x, y, width - 5f * U, U, color);
        Px(c, x + 6f * U, y + U, Snap(width * 0.55f), U, color);
        Px(c, x + width - 3f * U, y, 2f * U, U, color);
    }

    /// <summary>A line of pixels between any two points, <paramref name="thick"/> pixels wide.</summary>
    public static void Line2(Rid c, Vector2 a, Vector2 b, Color color, int thick = 1)
    {
        Vector2I p = (Vector2I)(a / U).Round(), q = (Vector2I)(b / U).Round();
        bool steep = Mathf.Abs(q.Y - p.Y) > Mathf.Abs(q.X - p.X);
        if (steep)
        {
            (p, q) = (new Vector2I(p.Y, p.X), new Vector2I(q.Y, q.X));
        }

        if (p.X > q.X)
        {
            (p, q) = (q, p);
        }

        // Runs of pixels on the same row (or column) are one rectangle.
        float slope = q.X == p.X ? 0f : (float)(q.Y - p.Y) / (q.X - p.X);
        int start = p.X, row = p.Y;
        for (int x = p.X; x <= q.X + 1; x++)
        {
            int y = Mathf.RoundToInt(p.Y + (x - p.X) * slope);
            if (x <= q.X && y == row)
            {
                continue;
            }

            float along = start * U, across = (row - (thick - 1) / 2) * U, run = (x - start) * U, w = thick * U;
            Px(c, steep ? across : along, steep ? along : across, steep ? w : run, steep ? run : w, color);
            start = x;
            row = y;
        }
    }

    /// <summary>A dashed line, between things of a list.</summary>
    public static void Dashes(Rid c, float x, float y, float width, Color color)
    {
        for (float at = 0f; at < width - U; at += 6f * U)
        {
            Px(c, Snap(x + at), Snap(y), Mathf.Min(4f * U, width - at), U, color);
        }
    }

    /// <summary>Pixels written as rows of text: # is a pixel.</summary>
    public static void Bitmap(Rid c, Vector2 at, Color color, float size, params string[] rows)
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

                Px(c, at.X + from * size, at.Y + y * size, (x - from) * size, size, color);
            }
        }
    }

    public static readonly string[] Tick = { "..........##", ".........###", "........###.", ".......###..", "##.....###..", "###...###...", ".###..###...", "..######....", "...####.....", "....###.....", "....##......" };
    public static readonly string[] Dot = { "..####..", ".######.", "########", "########", "########", "########", ".######.", "..####.." };

    /// <summary>A disc of pixels, <paramref name="radius"/> units wide from the middle.</summary>
    public static void Disc(Rid c, Vector2 at, float radius, Color color, float pixel = U)
    {
        int n = Mathf.Max(1, Mathf.RoundToInt(radius / pixel));
        for (int y = -n; y < n; y++)
        {
            float half = Mathf.Round(Mathf.Sqrt(Mathf.Max(0f, n * n - (y + 0.5f) * (y + 0.5f))));
            Px(c, at.X - half * pixel, at.Y + y * pixel, half * 2f * pixel, pixel, color);
        }
    }

    /// <summary>A ring of pixels.</summary>
    public static void Ring(Rid c, Vector2 at, float radius, float width, Color color, float pixel = U)
    {
        int n = Mathf.Max(1, Mathf.RoundToInt(radius / pixel)), m = Mathf.Max(0, Mathf.RoundToInt((radius - width) / pixel));
        for (int y = -n; y < n; y++)
        {
            float dy = (y + 0.5f) * (y + 0.5f), half = Mathf.Round(Mathf.Sqrt(Mathf.Max(0f, n * n - dy))), hole = Mathf.Round(Mathf.Sqrt(Mathf.Max(0f, m * m - dy)));
            float top = at.Y + y * pixel;
            if (hole <= 0f)
            {
                Px(c, at.X - half * pixel, top, half * 2f * pixel, pixel, color);
                continue;
            }

            Px(c, at.X - half * pixel, top, (half - hole) * pixel, pixel, color);
            Px(c, at.X + hole * pixel, top, (half - hole) * pixel, pixel, color);
        }
    }

    /// <summary>A diamond of pixels.</summary>
    public static void Diamond(Rid c, Vector2 at, float radius, Color color, float pixel = U)
    {
        int n = Mathf.Max(1, Mathf.RoundToInt(radius / pixel));
        for (int y = -n; y < n; y++)
        {
            float half = n - (y < 0 ? -y - 1 : y);
            Px(c, at.X - half * pixel, at.Y + y * pixel, half * 2f * pixel, pixel, color);
        }
    }

    /// <summary>
    /// Any small shape, at any angle, made of pixels with a dark edge: arrows that turn. <paramref name="points"/> are
    /// around <paramref name="at"/>.
    /// </summary>
    public static void Shape(Rid c, Vector2 at, Vector2[] points, Color fill, Color edge, float pixel = U)
    {
        float reach = 0f;
        foreach (Vector2 p in points)
        {
            reach = Mathf.Max(reach, Mathf.Max(Mathf.Abs(p.X), Mathf.Abs(p.Y)));
        }

        int n = Mathf.CeilToInt(reach / pixel) + 1;
        bool In(int x, int y)
        {
            var p = new Vector2((x + 0.5f) * pixel, (y + 0.5f) * pixel);
            bool inside = false;
            for (int i = 0, j = points.Length - 1; i < points.Length; j = i++)
            {
                if (points[i].Y > p.Y != points[j].Y > p.Y && p.X < (points[j].X - points[i].X) * (p.Y - points[i].Y) / (points[j].Y - points[i].Y) + points[i].X)
                {
                    inside = !inside;
                }
            }

            return inside;
        }

        at = Snap(at);
        for (int y = -n; y < n; y++)
        {
            for (int x = -n; x < n; x++)
            {
                bool inside = In(x, y);
                if (inside || In(x - 1, y) || In(x + 1, y) || In(x, y - 1) || In(x, y + 1))
                {
                    Px(c, at.X + x * pixel, at.Y + y * pixel, pixel, pixel, inside ? fill : edge);
                }
            }
        }
    }

    /// <summary>An arrow head that points along <paramref name="towards"/>.</summary>
    public static void Arrow(Rid c, Vector2 at, Vector2 towards, float size, Color fill, Color edge, float pixel = U)
    {
        Vector2 f = towards.LengthSquared() > 0.01f ? towards.Normalized() : Vector2.Up, s = new(-f.Y, f.X);
        Shape(c, at, new[] { f * size, s * size * 0.75f - f * size * 0.75f, -f * size * 0.3f, -s * size * 0.75f - f * size * 0.75f }, fill, edge, pixel);
    }

    /// <summary>A bar over a thin line that shows how long it could be.</summary>
    public static void Bar(Rid c, Rect2 r, float value, Ramp ramp, Color rest, int seed = 14)
    {
        float y = Snap(r.Position.Y), h = Snap(r.Size.Y);
        Px(c, r.Position.X, y + Snap(h / 2f) - U / 2f, Snap(r.Size.X), U, rest);
        Stroke(c, new Rect2(r.Position.X, y, Snap(r.Size.X * Mathf.Clamp(value, 0f, 1f)), h), ramp, seed, 6f);
    }

    /// <summary>The grid things are kept in: quiet lines with a knot where they cross.</summary>
    public static void Cells(Rid c, Rect2 r, int columns, int rows, float cell)
    {
        for (int x = 0; x <= columns; x++)
        {
            Px(c, r.Position.X + x * cell - 1f, r.Position.Y, U, rows * cell, Line);
        }

        for (int y = 0; y <= rows; y++)
        {
            Px(c, r.Position.X, r.Position.Y + y * cell - 1f, columns * cell, U, Line);
        }

        for (int i = 0; i < (columns + 1) * (rows + 1); i++)
        {
            Px(c, r.Position.X + i % (columns + 1) * cell - 1f, r.Position.Y + i / (columns + 1) * cell - 1f, U, U, Knot);
        }
    }

    /// <summary>
    /// The place of a thing in a grid or in a slot. How rare it is shows in the stroke under it, not only in its
    /// colour: none, one thin line, a thick one, and a thick one with raised ends for the two at the top.
    /// </summary>
    public static void Item(Rid c, Rect2 r, Items.Rarity rarity, bool hover = false, bool chosen = false)
    {
        Rect(c, r.Grow(-1f), chosen ? Red.Dark : hover ? Ash.Light : Raised);
        if (rarity == Items.Rarity.Common)
        {
            return;
        }

        Color color = UiTheme.RarityColor(rarity);
        bool thick = rarity != Items.Rarity.Magic;
        float x = r.Position.X + 4f, w = r.Size.X - 8f, high = thick ? 2f * U : U, y = r.End.Y - 3f - high;
        Px(c, x, y, w - 2f * U, U, color);
        if (thick)
        {
            Px(c, x + 2f * U, y + U, w - 2f * U, U, color.Darkened(0.22f));
        }

        if (rarity is Items.Rarity.Majestic or Items.Rarity.Set)
        {
            Px(c, x, y - 3f * U, U, 3f * U, color);
            Px(c, x + w - U, y - 2f * U, U, 3f * U, color);
        }
    }

    /// <summary>How light a colour is to the eye, 0 to 1.</summary>
    private static float Luminance(Color c)
    {
        static float Channel(float v) => v <= 0.04045f ? v / 12.92f : Mathf.Pow((v + 0.055f) / 1.055f, 2.4f);
        return 0.2126f * Channel(c.R) + 0.7152f * Channel(c.G) + 0.0722f * Channel(c.B);
    }

    public static float Contrast(Color a, Color b)
    {
        float x = Luminance(a), y = Luminance(b);
        return (Mathf.Max(x, y) + 0.05f) / (Mathf.Min(x, y) + 0.05f);
    }

    /// <summary>The same hue at the strength of the interface's own colours, light enough to be read on ink.</summary>
    public static Color Calm(Color c)
    {
        c.ToHsv(out float h, out float s, out float v);
        return Color.FromHsv(h, Mathf.Min(s, 0.55f), Mathf.Clamp(v, 0.82f, 0.94f), c.A);
    }

    /// <summary>The same hue, dark enough to be read on paper.</summary>
    public static Color ForPaper(Color c)
    {
        // What is said in the ink's own colours is said in the paper's.
        foreach (UiTheme.Tone tone in Enum.GetValues<UiTheme.Tone>())
        {
            if (c.IsEqualApprox(UiTheme.ToneColor(tone)))
            {
                return UiTheme.ToneColor(tone, paper: true);
            }
        }

        c.ToHsv(out float h, out float s, out float v);
        var ink = c with { A = 1f };
        while (Contrast(ink, Paper) < 4.7f && v > 0.05f)
        {
            v -= 0.02f;
            s = Mathf.Min(s + 0.012f, s < 0.08f ? s : 0.9f);
            ink = Color.FromHsv(h, s, v);
        }

        return ink;
    }
}

/// <summary>A style box drawn by a function: any shape can be the skin of any Godot control.</summary>
public sealed partial class InkBox : StyleBox
{
    private readonly Action<Rid, Rect2> _paint;

    public InkBox() : this((_, _) => { })
    {
    }

    public InkBox(Action<Rid, Rect2> paint, float x = 16f, float y = 8f)
    {
        _paint = paint;
        ContentMarginLeft = ContentMarginRight = x;
        ContentMarginTop = ContentMarginBottom = y;
    }

    public override void _Draw(Rid toCanvasItem, Rect2 rect) => _paint(toCanvasItem, rect);
}
