using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;

namespace ArpgGameLauncher
{
    /// <summary>
    /// The game's pixel letters, as a sheet of pictures (Assets/letters.png and letters.txt, baked from
    /// assets/fonts/ui by tools/art/sculpt/launcher.py). Drawn at whole multiples of their own pixels at
    /// any DPI, so they stay sharp: Windows would blur or bend a font this small.
    /// </summary>
    internal sealed class Letters : IDisposable
    {
        private sealed class Face
        {
            public int Size, Y, Height;
            public readonly Dictionary<char, int[]> Glyphs = new Dictionary<char, int[]>(); // x in the sheet, advance
        }

        private const int Pad = 2;
        private readonly Bitmap _sheet;
        private readonly List<Face> _text = new List<Face>();
        private Face _title;
        private readonly Dictionary<int, ImageAttributes> _tints = new Dictionary<int, ImageAttributes>();

        /// <summary>Monitor pixels per unit of the canvas.</summary>
        public float Scale { get; set; } = 1f;

        public Letters(Stream sheet, Stream index)
        {
            // A copy: a Bitmap made from a stream needs it open for as long as it lives.
            using (var read = new Bitmap(sheet))
            {
                _sheet = new Bitmap(read);
            }

            using (var reader = new StreamReader(index))
            {
                Face face = null;
                for (string line = reader.ReadLine(); line != null; line = reader.ReadLine())
                {
                    string[] p = line.Split(' ');
                    if (p[0] == "face")
                    {
                        face = new Face { Size = Number(p[2]), Y = Number(p[3]), Height = Number(p[4]) };
                        if (p[1] == "title")
                        {
                            _title = face;
                        }
                        else
                        {
                            _text.Add(face);
                        }
                    }
                    else
                    {
                        face.Glyphs[(char)Number(p[0])] = new[] { Number(p[1]), Number(p[2]) };
                    }
                }
            }
        }

        private static int Number(string s) => int.Parse(s, CultureInfo.InvariantCulture);

        /// <summary>The face and the whole multiple of it nearest to <paramref name="units"/>, never much bigger: a text
        /// that grows more than the window would run over its neighbours.</summary>
        private Face Pick(float units, bool title, out int times)
        {
            float want = units * Scale * 1.1f;
            Face best = null;
            times = 1;
            foreach (Face face in title ? new List<Face> { _title } : _text)
            {
                int k = Math.Max(1, (int)(want / face.Size));
                if (best == null || (face.Size * k <= want && face.Size * k > best.Size * times))
                {
                    best = face;
                    times = k;
                }
            }

            return best;
        }

        private static bool Knows(Face face, string text)
        {
            foreach (char c in text)
            {
                if (!face.Glyphs.ContainsKey(c))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>The width of a text, in units of the canvas.</summary>
        public float Measure(Graphics g, string text, float units, bool title = false)
        {
            Face face = Pick(units, title, out int k);
            if (!Knows(face, text))
            {
                using (var font = Fallback(units))
                {
                    return g.MeasureString(text, font, PointF.Empty, StringFormat.GenericTypographic).Width;
                }
            }

            int w = 0;
            foreach (char c in text)
            {
                w += face.Glyphs[c][1];
            }

            return w * k / Scale;
        }

        /// <summary>Writes a line inside a band <paramref name="height"/> units tall, centred in it from top to bottom.</summary>
        public void Write(Graphics g, string text, float x, float top, float height, float units, Color color, bool title = false)
        {
            Face face = Pick(units, title, out int k);
            if (!Knows(face, text))
            {
                // A folder name in letters the game doesn't have (Cyrillic, Chinese): Windows' own.
                using (var font = Fallback(units))
                using (var brush = new SolidBrush(color))
                {
                    g.DrawString(text, font, brush, x, top + (height - font.Height) / 2f, StringFormat.GenericTypographic);
                }

                return;
            }

            GraphicsState before = g.Save();
            g.ResetTransform();
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            int left = (int)Math.Round(x * Scale), y = (int)Math.Round((top + height / 2f) * Scale - face.Height * k / 2f);
            foreach (char c in text)
            {
                int[] glyph = face.Glyphs[c];
                if (c != ' ')
                {
                    int w = glyph[1] + Pad * 2;
                    g.DrawImage(_sheet, new Rectangle(left - Pad * k, y, w * k, face.Height * k), glyph[0], face.Y, w, face.Height, GraphicsUnit.Pixel, Tint(color));
                }

                left += glyph[1] * k;
            }

            g.Restore(before);
        }

        private static Font Fallback(float units) => new Font("Segoe UI", units * 0.72f, GraphicsUnit.Pixel);

        private ImageAttributes Tint(Color c)
        {
            if (!_tints.TryGetValue(c.ToArgb(), out ImageAttributes tint))
            {
                tint = new ImageAttributes();
                tint.SetColorMatrix(new ColorMatrix(new[]
                {
                    new[] { c.R / 255f, 0f, 0f, 0f, 0f },
                    new[] { 0f, c.G / 255f, 0f, 0f, 0f },
                    new[] { 0f, 0f, c.B / 255f, 0f, 0f },
                    new[] { 0f, 0f, 0f, c.A / 255f, 0f },
                    new[] { 0f, 0f, 0f, 0f, 1f },
                }));
                _tints[c.ToArgb()] = tint;
            }

            return tint;
        }

        public void Dispose()
        {
            foreach (ImageAttributes tint in _tints.Values)
            {
                tint.Dispose();
            }

            _sheet.Dispose();
        }
    }
}
