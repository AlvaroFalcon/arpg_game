using System;
using System.Collections.Generic;
using System.Drawing;

namespace ArpgGameLauncher
{
    /// <summary>
    /// The game's brush for System.Drawing: the same strokes and colours as `scripts/UI/Ink.cs`
    /// (docs/design/menus.md -> "Look"), so the launcher and the game look like one thing.
    /// A change to a colour or to a stroke there goes here too.
    /// </summary>
    internal sealed class Ink : IDisposable
    {
        /// <summary>One drawn pixel, in units of the window's 960×540 canvas: as big as the art's.</summary>
        public const float U = 2f;

        public static readonly Color Black = Hex(0x141012), Dry = Hex(0x211a1c), Raised = Hex(0x241d1f), Line = Hex(0x352c2d), Faint = Hex(0x766c69);
        public static readonly Color White = Hex(0xf1ebe1), Quiet = Hex(0xa89f98), OnRed = Hex(0xfbf3ea), Bad = Hex(0xf08a76);

        /// <summary>The three tones of a stroke: lit along the top, darker below.</summary>
        public readonly struct Ramp
        {
            public readonly Color Dark, Base, Light;

            public Ramp(int dark, int mid, int light)
            {
                Dark = Hex(dark);
                Base = Hex(mid);
                Light = Hex(light);
            }
        }

        public static readonly Ramp Red = new Ramp(0x7e211b, 0xb3382c, 0xd4604c), RedLit = new Ramp(0x96291f, 0xbf3f31, 0xe87a62), RedDeep = new Ramp(0x5c1713, 0x8c281f, 0xa83a2e);
        public static readonly Ramp Ash = new Ramp(0x2a2223, 0x3d3333, 0x574a48), AshLit = new Ramp(0x463b3a, 0x645855, 0x85766f), AshOff = new Ramp(0x1b1618, 0x231d1f, 0x2a2324);
        public static readonly Ramp Green = new Ramp(0x2f5128, 0x4d7a3c, 0x7ea462), Ground = new Ramp(0x141012, 0x141012, 0x141012);

        private readonly Dictionary<int, SolidBrush> _brushes = new Dictionary<int, SolidBrush>();

        private static Color Hex(int rgb) => Color.FromArgb(255, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255);

        private static float Snap(float v) => (float)Math.Round(v / U) * U;

        public void Px(Graphics g, float x, float y, float w, float h, Color color)
        {
            if (w <= 0f || h <= 0f)
            {
                return;
            }

            if (!_brushes.TryGetValue(color.ToArgb(), out SolidBrush brush))
            {
                _brushes[color.ToArgb()] = brush = new SolidBrush(color);
            }

            g.FillRectangle(brush, x, y, w, h);
        }

        /// <summary>Chance with a seed: the same stroke in every frame.</summary>
        private struct Grain
        {
            private uint _s;

            public Grain(int seed) => _s = unchecked((uint)(seed * 7919 + 13) * 2654435761u | 1u);

            public float Next()
            {
                _s ^= _s << 13;
                _s ^= _s >> 17;
                _s ^= _s << 5;
                return (_s >> 8) / 16777216f;
            }

            public float Range(float a, float b) => a + (b - a) * Next();

            public int Int(int a, int b) => a + Math.Min((int)(Next() * (b - a + 1)), b - a);
        }

        private static float Clamp(float v, float a, float b) => Math.Max(a, Math.Min(b, v));

        /// <summary>A brush stroke: rows of hairs that end in steps, with a few loose pixels where the brush ran dry.</summary>
        public void Stroke(Graphics g, RectangleF r, Ramp ramp, int seed, float reach)
        {
            if (r.Width < U || r.Height < U)
            {
                return;
            }

            reach = Math.Min(reach, r.Width * 0.4f);
            var rng = new Grain(seed);
            float top = Snap(r.Y);
            int rows = Math.Max(1, (int)Math.Round(r.Height / U)), row = 0;
            bool toned = rows > 3 && ramp.Dark != ramp.Light;
            float a = rng.Next(), b = rng.Next();
            while (row < rows)
            {
                int run = Math.Min(rng.Int(1, rows > 24 ? 3 : 2), rows - row);
                float middle = Math.Abs(2f * (row + run / 2f) / rows - 1f), round = middle * middle * middle * 0.55f;
                a = Clamp(a + rng.Range(-0.45f, 0.45f), 0f, 1f);
                b = Clamp(b + rng.Range(-0.5f, 0.5f), 0f, 1f);
                float left = Snap(r.X + reach * (a * 0.5f + round)), right = Snap(r.Right - reach * (b * 0.8f + round));
                float y = top + row * U, h = run * U;
                Px(g, left, y, right - left, h, ramp.Base);
                if (toned)
                {
                    // Grain at both ends, never under the words.
                    for (int k = 0; k < 2; k++)
                    {
                        float w = Snap(rng.Range(4f, reach + 2f)), x = k == 0 ? left : right - w, part = (float)row / rows;
                        if (rng.Next() < 0.55f)
                        {
                            Color tone = part < 0.35f ? ramp.Light : part > 0.7f || k > 0 ? ramp.Dark : ramp.Base;
                            Px(g, Math.Max(x, left), y, Math.Min(w, right - Math.Max(x, left)), U, tone);
                        }
                    }
                }

                if (rows > 5 && rng.Next() < 0.45f)
                {
                    Px(g, right + U * rng.Int(1, 3), y, U * rng.Int(1, Math.Max(1, (int)(reach / 6f))), U, rng.Next() < 0.5f ? ramp.Dark : ramp.Base);
                }

                row += run;
            }

            if (toned)
            {
                float x = Snap(r.X + reach), w = Snap(r.Width - reach * 2f);
                Px(g, x, top, w, U, ramp.Light);
                Px(g, x, top + (rows - 1) * U, w, U, ramp.Dark);
            }
        }

        /// <summary>The ground of the window's foot: ink from side to side, torn along the top.</summary>
        public void Foot(Graphics g, float width, float top, float bottom, int seed)
        {
            var rng = new Grain(seed);
            int depth = 0;
            for (float x = 0f; x < width;)
            {
                float run = U * rng.Int(1, 9);
                depth = (int)Clamp(depth + rng.Int(-2, 2), -4, 4);
                float y = top + depth * U;
                Px(g, x, y, run, bottom - y, Black);
                if (rng.Next() < 0.16f)
                {
                    Px(g, x, y - U * rng.Int(2, 4), Math.Min(run, U * rng.Int(2, 6)), U, Black);
                }

                x += run;
            }

            // Where the brush went over twice, away from the words.
            for (int i = 0; i < 26; i++)
            {
                float w = U * rng.Int(3, 20);
                Px(g, Snap(rng.Range(0f, width - w)), Snap(rng.Range(top + 14f, bottom - U)), w, U, Dry);
            }
        }

        /// <summary>A line that a stroke fills from the left.</summary>
        public void Bar(Graphics g, RectangleF r, float from, float to, Ramp ramp, int seed)
        {
            Px(g, r.X, Snap(r.Y + r.Height / 2f - U / 2f), r.Width, U, Line);
            from = Clamp(from, 0f, 1f);
            to = Clamp(to, 0f, 1f);
            Stroke(g, new RectangleF(r.X + Snap(r.Width * from), r.Y, Snap(r.Width * (to - from)), r.Height), ramp, seed, 6f);
        }

        /// <summary>Pixels written as rows of text: # is a pixel.</summary>
        public void Bitmap(Graphics g, float x, float y, Color color, params string[] rows)
        {
            for (int j = 0; j < rows.Length; j++)
            {
                for (int i = 0; i < rows[j].Length; i++)
                {
                    if (rows[j][i] == '#')
                    {
                        Px(g, x + i * U, y + j * U, U, U, color);
                    }
                }
            }
        }

        public void Dispose()
        {
            foreach (SolidBrush brush in _brushes.Values)
            {
                brush.Dispose();
            }

            _brushes.Clear();
        }
    }
}
