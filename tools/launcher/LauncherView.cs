using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;

namespace ArpgGameLauncher
{
    /// <summary>What the launcher is doing, for <see cref="LauncherView"/> to draw.</summary>
    public enum LauncherPhase
    {
        Checking,

        /// <summary>Not installed: shows where it will go, with a Change link, and Install.</summary>
        ChooseFolder,
        Downloading,
        Installing,
        Ready,
        Offline,
        Failed,
    }

    /// <summary>
    /// Draws the whole launcher — docs/design/distribution.md -> "Look".
    /// Pure System.Drawing (no WinForms) so it can be rendered off-screen for
    /// previews: everything is laid out on a fixed 960×540 canvas that is scaled
    /// to the monitor's DPI. The cover (tools/art/sculpt/launcher.py) is drawn ×2
    /// with nearest-neighbour filtering, and the controls on it are the game's own:
    /// strokes of ink (<see cref="Ink"/>) and pixel letters (<see cref="Letters"/>).
    /// </summary>
    public sealed class LauncherView : IDisposable
    {
        public const int Width = 960;
        public const int Height = 540;

        public static readonly Rectangle PlayBounds = new Rectangle(708, 454, 220, 60);
        public static readonly Rectangle CloseBounds = new Rectangle(Width - 44, 0, 44, 36);
        public static readonly Rectangle MinimizeBounds = new Rectangle(Width - 84, 0, 40, 36);
        public static readonly Rectangle FolderBounds = new Rectangle(Width - 212, 0, 128, 36);

        /// <summary>"Change" next to the install path (only while choosing a folder).</summary>
        public static readonly Rectangle ChangeBounds = new Rectangle(556, 476, 104, 32);

        private const float Text = 18f, Left = 36f, TrackWidth = 624f;

        /// <summary>The mirror of the cover: its middle and the radius of its glass.</summary>
        private static readonly PointF Mirror = new PointF(558f, 234f);
        private const float Glass = 184f;

        /// <summary>Where the people of the cover stand: what flies passes behind them.</summary>
        private static readonly RectangleF[] People =
        {
            new RectangleF(130, 200, 90, 72), new RectangleF(116, 272, 122, 170), new RectangleF(290, 216, 66, 56), new RectangleF(256, 266, 154, 176),
            new RectangleF(228, 96, 40, 170), new RectangleF(698, 190, 80, 100), new RectangleF(682, 270, 126, 172),
        };

        /// <summary>Points of the cover that catch the light: edges of the glass and of the pieces in the air.</summary>
        private static readonly PointF[] Glints =
        {
            new PointF(196, 92), new PointF(864, 232), new PointF(552, 60), new PointF(412, 122), new PointF(818, 350),
            new PointF(164, 114), new PointF(700, 124), new PointF(78, 352), new PointF(836, 264), new PointF(252, 112),
        };

        private readonly Image _art;
        private readonly Ink _ink = new Ink();
        private readonly Letters _letters;
        private readonly Random _rng = new Random(3);
        private readonly Mote[] _embers = new Mote[16];
        private readonly Mote[] _slivers = new Mote[14];
        private float _time;

        private struct Mote
        {
            public float X, Y, VX, VY, Age, Life;
            public int Size;
        }

        public LauncherView(Image art, Stream letters, Stream index)
        {
            _art = art;
            _letters = new Letters(letters, index);
            for (int i = 0; i < _embers.Length; i++)
            {
                _embers[i] = NewEmber((float)_rng.NextDouble());
            }

            for (int i = 0; i < _slivers.Length; i++)
            {
                _slivers[i] = NewSliver((float)_rng.NextDouble());
            }
        }

        // --- state the form sets -------------------------------------------------------

        public LauncherPhase Phase { get; set; } = LauncherPhase.Checking;
        public string Status { get; set; } = "Checking for updates";
        public string Detail { get; set; } = "";
        public double Progress { get; set; } = -1;
        public bool CanPlay { get; set; }
        public bool HoverPlay { get; set; }
        public bool HoverClose { get; set; }
        public bool HoverMinimize { get; set; }
        public bool HoverFolder { get; set; }
        public bool HoverChange { get; set; }
        public bool PressPlay { get; set; }

        /// <summary>What the big button does right now.</summary>
        public string PlayLabel => Phase == LauncherPhase.ChooseFolder ? "Install"
            : Phase == LauncherPhase.Failed && !CanPlay ? "Retry"
            : CanPlay ? "Play"
            : Phase == LauncherPhase.Downloading || Phase == LauncherPhase.Installing ? "Updating"
            : "Please wait";

        public bool PlayClickable => CanPlay || Phase == LauncherPhase.Failed || Phase == LauncherPhase.ChooseFolder;

        /// <summary>The Change button is live while choosing, and after a failure on a fresh install.</summary>
        public bool ChangeVisible { get; set; }

        /// <summary>Shows the status line in red without leaving the current phase (a folder that can't be used).</summary>
        public bool StatusIsError { get; set; }

        // --- animation -----------------------------------------------------------------

        public void Tick(float dt)
        {
            _time += dt;
            for (int i = 0; i < _embers.Length; i++)
            {
                _embers[i] = Moved(_embers[i], dt, out bool done);
                if (done)
                {
                    _embers[i] = NewEmber(0f);
                }
            }

            for (int i = 0; i < _slivers.Length; i++)
            {
                _slivers[i] = Moved(_slivers[i], dt, out bool done);
                if (done)
                {
                    _slivers[i] = NewSliver(0f);
                }
            }
        }

        private static Mote Moved(Mote m, float dt, out bool done)
        {
            m.X += m.VX * dt;
            m.Y += m.VY * dt;
            m.Age += dt;
            done = m.Age >= m.Life;
            return m;
        }

        private float Between(float a, float b) => a + (b - a) * (float)_rng.NextDouble();

        /// <summary>A spark over the lava, inside the mirror. <paramref name="part"/>: how much of its life is behind it.</summary>
        private Mote NewEmber(float part)
        {
            var m = new Mote { X = Mirror.X + Between(-104f, 104f), Y = Mirror.Y + Between(118f, 146f), VX = Between(-6f, 6f), VY = Between(-34f, -14f), Life = Between(3f, 6f), Size = 1 };
            return Moved(m, m.Life * part, out _);
        }

        /// <summary>A piece of the glass, flying out of the mirror into the hall.</summary>
        private Mote NewSliver(float part)
        {
            double angle = _rng.NextDouble() * Math.PI * 2;
            float dx = (float)Math.Cos(angle), dy = (float)Math.Sin(angle) * 0.7f - 0.1f, speed = Between(10f, 26f);
            var m = new Mote { X = Mirror.X + dx * Glass * 0.92f, Y = Mirror.Y + dy * Glass * 0.92f, VX = dx * speed, VY = dy * speed + 3f, Life = Between(7f, 13f), Size = _rng.Next(1, 5) };
            return Moved(m, m.Life * part, out _);
        }

        // --- painting ------------------------------------------------------------------

        /// <summary>Paints the window at <paramref name="scale"/> monitor pixels per unit.</summary>
        public void Paint(Graphics g, float scale = 1f)
        {
            _letters.Scale = scale;
            g.ResetTransform();
            g.ScaleTransform(scale, scale);
            g.SmoothingMode = SmoothingMode.None;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(_art, new Rectangle(0, 0, Width, Height));
            g.PixelOffsetMode = PixelOffsetMode.None;

            PaintLife(g);
            PaintCorner(g);
            PaintFoot(g);
        }

        /// <summary>The mirror keeps breaking: pieces drift out of it, edges catch the light, sparks rise from the lava.</summary>
        private void PaintLife(Graphics g)
        {
            foreach (Mote m in _embers)
            {
                float left = 1f - m.Age / m.Life;
                _ink.Px(g, Grid(m.X), Grid(m.Y), Ink.U, Ink.U, left > 0.66f ? Spark : left > 0.3f ? Fire : Coal);
            }

            foreach (Mote m in _slivers)
            {
                if (Hidden(m.X, m.Y))
                {
                    continue;
                }

                // It turns as it flies: now its edge, now its face.
                float part = m.Age / m.Life, turn = (float)Math.Sin(m.Age * 2.2f + m.Life * 9f);
                Color face = part > 0.8f || part < 0.08f ? Deep : turn > 0.55f ? Shine : turn > -0.3f ? Pale : Deep;
                int lean = m.VX < 0f ? 1 : -1;
                for (int k = 0; k < m.Size; k++)
                {
                    float w = m.Size > 2 && k > 0 && k < m.Size - 1 ? Ink.U * 2f : Ink.U;
                    _ink.Px(g, Grid(m.X) + lean * (k + 1) / 2 * Ink.U, Grid(m.Y) - k * Ink.U, w, Ink.U, k == m.Size - 1 && turn > 0f ? Shine : face);
                }
            }

            for (int i = 0; i < Glints.Length; i++)
            {
                float at = (_time * 0.9f + i * 1.37f) % 7f;
                int arm = at < 0.12f ? 0 : at < 0.24f ? 1 : at < 0.42f ? 2 : at < 0.56f ? 1 : at < 0.68f ? 0 : -1;
                if (arm < 0)
                {
                    continue;
                }

                PointF p = Glints[i];
                _ink.Px(g, p.X - arm * Ink.U, p.Y, (arm * 2 + 1) * Ink.U, Ink.U, Pale);
                _ink.Px(g, p.X, p.Y - arm * Ink.U, Ink.U, (arm * 2 + 1) * Ink.U, Pale);
                _ink.Px(g, p.X, p.Y, Ink.U, Ink.U, Shine);
            }
        }

        private static bool Hidden(float x, float y)
        {
            foreach (RectangleF person in People)
            {
                if (person.Contains(x, y))
                {
                    return true;
                }
            }

            return false;
        }

        private static readonly Color Shine = Color.FromArgb(255, 255, 255), Pale = Color.FromArgb(131, 198, 255), Deep = Color.FromArgb(63, 143, 224);
        private static readonly Color Spark = Color.FromArgb(255, 201, 90), Fire = Color.FromArgb(245, 138, 42), Coal = Color.FromArgb(138, 36, 16);

        private static float Grid(float v) => (float)Math.Round(v / Ink.U) * Ink.U;

        private void PaintCorner(Graphics g)
        {
            _ink.Stroke(g, new RectangleF(FolderBounds.X - 14f, -8f, Width - FolderBounds.X + 40f, 44f), Ink.Ground, 7, 16f);
            string folder = "Game folder";
            float w = _letters.Measure(g, folder, Text);
            _letters.Write(g, folder, FolderBounds.X + (FolderBounds.Width - w) / 2f, 6f, 20f, Text, HoverFolder ? Ink.White : Ink.Quiet);

            _ink.Px(g, MinimizeBounds.X + 14f, 18f, 12f, Ink.U, HoverMinimize ? Ink.White : Ink.Quiet);
            if (HoverClose)
            {
                _ink.Stroke(g, new RectangleF(CloseBounds.X + 2f, 4f, 36f, 28f), Ink.Red, 5, 6f);
            }

            _ink.Bitmap(g, CloseBounds.X + 14f, 12f, HoverClose ? Ink.OnRed : Ink.Quiet, "#....#", ".#..#.", "..##..", "..##..", ".#..#.", "#....#");
        }

        private void PaintFoot(Graphics g)
        {
            _ink.Foot(g, Width, 436f, Height, 21);
            _letters.Write(g, "ARPG Game", Left, 436f, 44f, 48f, Ink.White, title: true);
            float title = _letters.Measure(g, "ARPG Game", 48f, title: true);
            _letters.Write(g, Detail, Left + title + 20f, 452f, 20f, Text, Ink.Quiet);
            PaintProgress(g);
            if (ChangeVisible)
            {
                _ink.Stroke(g, ChangeBounds, HoverChange ? Ink.AshLit : Ink.Ash, 12, 10f);
                Centred(g, "Change", ChangeBounds, Text, Ink.White);
            }

            PaintPlay(g);
        }

        private void Centred(Graphics g, string text, RectangleF r, float units, Color color) =>
            _letters.Write(g, text, r.X + (r.Width - _letters.Measure(g, text, units)) / 2f, r.Y, r.Height, units, color);

        private void PaintProgress(Graphics g)
        {
            var track = new RectangleF(Left, 512f, TrackWidth, 10f);
            double p = Progress;
            string percent = p > 0 && p < 1 ? $"{p * 100:0}%" : "";
            float right = ChangeVisible ? ChangeBounds.X - 12f : track.Right;
            if (percent.Length > 0)
            {
                float w = _letters.Measure(g, percent, Text);
                _letters.Write(g, percent, track.Right - w, 484f, 20f, Text, Ink.White);
                right = track.Right - w - 16f;
            }

            Color color = Phase == LauncherPhase.Failed || StatusIsError ? Ink.Bad : Ink.White;
            _letters.Write(g, Fitted(g, Status, right - track.X, path: Phase == LauncherPhase.ChooseFolder && !StatusIsError), track.X, 484f, 20f, Text, color);

            if (p < 0)
            {
                // How long it will take is not known: a stroke that goes along the line.
                float head = (_time * 0.45f) % 1.25f;
                _ink.Bar(g, track, head - 0.25f, head, Ink.Green, 14);
            }
            else
            {
                _ink.Bar(g, track, 0f, (float)p, Ink.Green, 14);
            }
        }

        /// <summary>Cuts a text to a width: a path loses its middle, so its drive and its last folder still show.</summary>
        private string Fitted(Graphics g, string text, float width, bool path)
        {
            if (_letters.Measure(g, text, Text) <= width)
            {
                return text;
            }

            for (int keep = text.Length - 2; keep > 4; keep--)
            {
                int tail = path ? keep / 2 : 0;
                string cut = text.Substring(0, keep - tail).TrimEnd() + "…" + text.Substring(text.Length - tail);
                if (_letters.Measure(g, cut, Text) <= width)
                {
                    return cut;
                }
            }

            return "…";
        }

        private void PaintPlay(Graphics g)
        {
            bool live = PlayClickable;
            Ink.Ramp ramp = !live ? Ink.AshOff : PressPlay ? Ink.RedDeep : HoverPlay ? Ink.RedLit : Ink.Red;
            _ink.Stroke(g, PlayBounds, ramp, 9, 18f);
            Centred(g, PlayLabel, PlayBounds, live ? Text * 2f : Text, live ? Ink.OnRed : Ink.Faint);
        }

        public void Dispose()
        {
            _ink.Dispose();
            _letters.Dispose();
        }
    }
}
