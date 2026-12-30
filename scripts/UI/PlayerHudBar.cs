#nullable enable
using System;
using System.Collections.Generic;
using Godot;
using ArpgGame.Characters;
using ArpgGame.Items;

namespace ArpgGame.UI;

/// <summary>
/// The bottom-centre player cluster — docs/design/menus.md -> "HUD: the mirror". Drawn
/// from the owner's sketch (2026-10-29): an oval mirror rising out of the bottom edge
/// (only its upper half shows), split down the middle, life filling the left half and
/// mana (or what stands in for it) the right, both rising from the screen edge like
/// liquid; its rim is the experience bar, which fills from the bottom left, over the top,
/// to the bottom right, cut into ten by black notches. Around it: the level on a small
/// gem at the top, dodge charges above that, the flasks (1 life, 2 mana) at the outer ends
/// of the skill bar and the class resource over the right skills. The skills themselves
/// are a separate control (<see cref="CreateSkillRow"/>, <see cref="SkillBar"/>) so the HUD
/// editor can move them on their own. All of it is made of pixels two units wide, and is
/// only drawn again when something it shows has changed.
/// </summary>
public partial class PlayerHudBar : Control
{
    /// <summary>What fills the right half when there is no mana to show (the Survival
    /// Rift: the danger level and what comes next).</summary>
    public readonly record struct SideGauge(string Label, string Detail, float Fraction, Ink.Ramp Ramp);

    public const float Width = 640f;
    public const float Height = 170f;

    /// <summary>The mirror's half-width and half-height.</summary>
    public const float MirrorRx = 70f;
    public const float MirrorRy = 92f;

    /// <summary>Room left either side of the mirror for the skill bar (<see cref="SkillBar.Gap"/>).</summary>
    public const float MirrorClearance = MirrorRx + 22f;

    public Player Player = null!;

    /// <summary>Level and experience fraction to show.</summary>
    public Func<(int Level, float Experience)> Progress = () => (1, 0f);

    /// <summary>The class resource (Rage, Combo...), if any.</summary>
    public Func<ClassResource?> Resource = () => null;

    /// <summary>Right half when mana is hidden; null leaves it empty.</summary>
    public Func<SideGauge?> RightGauge = () => null;

    private const float CenterX = Width / 2f;
    /// <summary>The oval's centre sits on the screen's bottom edge: only its upper half
    /// shows, like the sketch's mirror rising out of the frame.</summary>
    private static readonly Vector2 Mirror = new(CenterX, Height);

    /// <summary>Where the visible mirror ends (the screen's bottom edge): the liquids' floor.</summary>
    private const float BaseY = Height;

    /// <summary>The visible rim runs from the left end (π) over the top to the right end (2π).</summary>
    private const float ArcFrom = Mathf.Pi;
    private const float ArcTo = Mathf.Tau;
    private const float RimW = 8f;

    /// <summary>Top of the skill slots, in this control's coordinates (they sit on the same line).</summary>
    private const float SlotTop = Height - SkillBar.Foot - SkillBar.Height;

    private static readonly Color Empty = Ink.Hex("1d1719"), ShieldColor = Ink.Hex("c9dcea");

    private float _lifeTrail = 1f;
    private float _manaTrail = 1f;
    private float _time;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        CustomMinimumSize = new Vector2(Width, Height);
        Size = new Vector2(Width, Height);
    }

    /// <summary>The skill bar (LMB, RMB | mirror | Q, E), docked on the cluster's baseline.
    /// Its own control so the HUD editor can move it separately.</summary>
    public static SkillBar CreateSkillRow(Control root)
    {
        var bar = new SkillBar { Name = "SkillBar" };
        root.AddChild(bar);
        bar.SetAnchorsPreset(LayoutPreset.CenterBottom, true);
        bar.GrowHorizontal = GrowDirection.Both;
        bar.OffsetLeft = -SkillBar.TotalWidth / 2f;
        bar.OffsetRight = SkillBar.TotalWidth / 2f;
        bar.OffsetTop = -SkillBar.Foot - SkillBar.Height;
        bar.OffsetBottom = -SkillBar.Foot;
        return bar;
    }

    /// <summary>Places the cluster at the bottom centre of a full-rect parent.</summary>
    public void Dock()
    {
        SetAnchorsPreset(LayoutPreset.CenterBottom, true);
        OffsetLeft = -Width / 2f;
        OffsetRight = Width / 2f;
        OffsetTop = -Height;
        OffsetBottom = 0f;
    }

    /// <summary>The life and mana values show (hovering the mirror, or the character panel open).</summary>
    public bool NumbersShowing { get; private set; }

    /// <summary>The mouse is over the visible half of the mirror (the control itself ignores the mouse).</summary>
    private bool MirrorHovered()
    {
        Vector2 m = GetLocalMousePosition();
        if (m.Y > BaseY)
        {
            return false;
        }

        Vector2 d = m - Mirror;
        float rx = MirrorRx + RimW + 3f;
        float ry = MirrorRy + RimW + 3f;
        return d.X * d.X / (rx * rx) + d.Y * d.Y / (ry * ry) <= 1f;
    }

    private bool CharacterPanelOpen() =>
        GetTree().CurrentScene?.GetNodeOrNull<CharacterPanels>("CharacterPanels") is { Sheet.IsOpen: true };

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _time += dt;
        NumbersShowing = IsVisibleInTree() && (MirrorHovered() || CharacterPanelOpen());
        float life = Fraction(Player.Stats.Life);
        float mana = Fraction(Player.Stats.Mana);
        // The trail snaps up on heals and drains down a moment after damage.
        _lifeTrail = life > _lifeTrail ? life : Mathf.MoveToward(_lifeTrail, life, dt * 0.6f);
        _manaTrail = mana > _manaTrail ? mana : Mathf.MoveToward(_manaTrail, mana, dt * 0.6f);
        int shown = Shown(life, mana);
        if (shown != _shown)
        {
            _shown = shown;
            QueueRedraw();
        }
    }

    private int _shown;

    /// <summary>Everything the drawing depends on, as it would look: the same number, the same picture.</summary>
    private int Shown(float life, float mana)
    {
        var h = new HashCode();
        h.Add(Rows(life));
        h.Add(Rows(mana));
        h.Add(Rows(_lifeTrail));
        h.Add(Rows(_manaTrail));
        // The surface trembles only while something is being lost.
        h.Add(_lifeTrail > life + 0.01f || _manaTrail > mana + 0.01f ? Ripple : 0);
        h.Add(ShowMana);
        (int level, float xp) = Progress();
        h.Add(level);
        h.Add(Mathf.RoundToInt(xp * 200f));
        if (Player.Health is { MaxEnergyShield: > 0f } health)
        {
            h.Add(Mathf.RoundToInt(50f * health.EnergyShield / health.MaxEnergyShield));
        }

        if (Player.Dodge is { } dodge)
        {
            h.Add(dodge.MaxCharges);
            h.Add(dodge.Charges);
            h.Add(Mathf.RoundToInt(dodge.RechargeProgress * 8f));
        }

        if (Resource() is { } res)
        {
            h.Add(res.Value);
            h.Add(res.Max);
        }

        if (!ShowMana && RightGauge() is { } gauge)
        {
            h.Add(gauge.Label);
            h.Add(gauge.Detail);
            h.Add(Rows(gauge.Fraction));
        }

        if (Flasks.Of(Player) is { } flasks)
        {
            foreach (Flask flask in new[] { flasks.Life, flasks.Mana })
            {
                h.Add(flask.Enabled);
                h.Add(flask.Active);
                h.Add(Mathf.RoundToInt(flask.Charges * 16f));
            }
        }

        h.Add(NumbersShowing ? HashCode.Combine(Player.Stats.Life?.Current, Player.Stats.Mana?.Current) : 0);
        return h.ToHashCode();
    }

    private int Ripple => 1 + (int)(_time * 10f) % 4;

    /// <summary>How many rows of pixels a full or part full half shows.</summary>
    private static int Rows(float value) => Mathf.RoundToInt(MirrorRy / Ink.U * Mathf.Clamp(value, 0f, 1f));

    private static float Fraction(Stats.ResourcePool? pool) =>
        pool is null || pool.Max <= 0f ? 0f : Mathf.Clamp(pool.Current / pool.Max, 0f, 1f);

    private bool ShowMana => !Player.Stats.IgnoresResourceCosts && Player.Stats.Mana is not null;

    /// <summary>The cells of the rim, with how far along the bar each one is: worked out once.</summary>
    private static readonly List<(int X, int Y, float At)> RimCells = Band(2f, 2f + RimW);

    private static readonly List<(int X, int Y, float At)> ShieldCells = Band(-8f, -4f);

    /// <summary>The pixels between two ovals, <paramref name="inner"/> and <paramref name="outer"/> units off the
    /// mirror's edge, row by row, each with its place from the bottom left (0) over the top to the bottom right (1).</summary>
    private static List<(int X, int Y, float At)> Band(float inner, float outer)
    {
        var cells = new List<(int, int, float)>();
        int top = Mathf.CeilToInt((MirrorRy + outer) / Ink.U), side = Mathf.CeilToInt((MirrorRx + outer) / Ink.U);
        for (int y = -top; y < 0; y++)
        {
            for (int x = -side; x < side; x++)
            {
                var p = new Vector2((x + 0.5f) * Ink.U, (y + 0.5f) * Ink.U);
                if ((p / new Vector2(MirrorRx + inner, MirrorRy + inner)).Length() >= 1f && (p / new Vector2(MirrorRx + outer, MirrorRy + outer)).Length() < 1f)
                {
                    cells.Add((x, y, Mathf.Atan2(-p.Y / MirrorRy, -p.X / MirrorRx) / Mathf.Pi));
                }
            }
        }

        return cells;
    }

    /// <summary>Half the width of the oval, in pixels, at a row over the bottom of the screen.</summary>
    private static int HalfCells(int y, float grow)
    {
        float k = (y + 0.5f) * Ink.U / (MirrorRy + grow);
        return Mathf.RoundToInt((MirrorRx + grow) / Ink.U * Mathf.Sqrt(Mathf.Max(0f, 1f - k * k)));
    }

    private static void Cell(Rid c, int x, int y, int cells, Color color) => Ink.Px(c, Mirror.X + x * Ink.U, Mirror.Y + y * Ink.U, cells * Ink.U, Ink.U, color);

    public override void _Draw()
    {
        Rid c = GetCanvasItem();
        SideGauge? gauge = ShowMana ? null : RightGauge();
        DrawAround(c, gauge);

        // --- the ink it is painted on: an oval whose edge the brush left uneven ---
        var grain = new Ink.Grain(83);
        int top = Mathf.CeilToInt((MirrorRy + RimW + 6f) / Ink.U);
        for (int y = -top; y < 0; y++)
        {
            int half = HalfCells(y, RimW + 6f), left = half + grain.Int(0, 2), right = half + grain.Int(0, 2);
            Cell(c, -left, y, left + right, Ink.Black);
            if (grain.Next() < 0.2f)
            {
                Cell(c, right + 1, y, grain.Int(1, 3), Ink.Black);
            }
        }

        // --- the glass and its two liquids ---
        DrawHalf(c, -1, Fraction(Player.Stats.Life), _lifeTrail, Ink.Red, UiTheme.BadInk);
        if (ShowMana)
        {
            DrawHalf(c, 1, Fraction(Player.Stats.Mana), _manaTrail, Ink.Blue, Ink.Blue.Light);
        }
        else if (gauge is { } g)
        {
            DrawHalf(c, 1, g.Fraction, g.Fraction, g.Ramp, g.Ramp.Light);
        }
        else
        {
            DrawHalf(c, 1, 0f, 0f, Ink.Ash, Ink.Ash.Light);
        }

        // Energy shield: a pale band inside the life half, emptying downwards. A co-op
        // client never sees the host's shield numbers, so it shows none.
        if (Player.Health is { MaxEnergyShield: > 0f } health && !Net.NetMode.ClientSide)
        {
            float full = 0.5f * Mathf.Clamp(health.EnergyShield / health.MaxEnergyShield, 0f, 1f);
            DrawCells(c, ShieldCells, at => at < full ? ShieldColor : null);
        }

        // --- the rim: experience, ten parts ---
        (int level, float xp) = Progress();
        xp = Mathf.Clamp(xp, 0f, 1f);
        DrawCells(c, RimCells, at =>
        {
            float part = at * 10f, off = Mathf.Abs(part - Mathf.Round(part));
            return off < 0.07f && at is > 0.05f and < 0.95f ? null : at <= xp && xp > 0.002f ? Ink.Green.Light : Ink.Ash.Dark;
        });

        // --- numbers: the current value only, and only while the mirror is hovered or the
        // character panel is open (owner, 2026-10-29) ---
        if (NumbersShowing && Player.Stats.Life is { } life)
        {
            Number(Mathf.Min(Mathf.CeilToInt(life.Current), Mathf.RoundToInt(life.Max)), -1);
        }

        if (ShowMana && NumbersShowing)
        {
            Number(Mathf.FloorToInt(Player.Stats.Mana!.Current), 1);
        }

        // --- the level on a gem at the top of the rim ---
        Vector2 gem = Mirror + new Vector2(0f, -MirrorRy - RimW);
        Ink.Diamond(c, gem, 22f, Ink.Black);
        Ink.Diamond(c, gem, 20f, Ink.Bone.Dark);
        Ink.Diamond(c, gem, 18f, Ink.Black);
        UiTheme.Write(this, gem + new Vector2(-20f, 6f), level.ToString(), Ink.White, UiTheme.Letter.Text, HorizontalAlignment.Center, 40f);

        // Dodge charges: small diamonds over the gem.
        if (Player.Dodge is { } dodge)
        {
            float start = CenterX - (dodge.MaxCharges - 1) * 10f;
            for (int i = 0; i < dodge.MaxCharges; i++)
            {
                HudGlyphs.DrawCharge(c, new Vector2(start + i * 20f, gem.Y - 32f), 8f, i < dodge.Charges ? 1f : i == dodge.Charges ? dodge.RechargeProgress : 0f);
            }
        }
    }

    /// <summary>What stands beside the mirror: the flasks and, over the right skills, the class resource or the Rift's danger.</summary>
    private void DrawAround(Rid c, SideGauge? gauge)
    {
        const float side = SkillBar.SideWidth;
        float right = CenterX + MirrorClearance, brim = SlotTop - SkillBar.Brim;
        if (gauge is { } g)
        {
            // The Rift: the right half carries the run's pressure; its words sit over the right skills.
            float width = Mathf.Max(side, Mathf.Max(UiTheme.Measure(g.Label), UiTheme.Measure(g.Detail)));
            SkillBar.DrawGround(c, new Rect2(right - 12f, brim - 40f, width + 28f, 52f), 67);
            UiTheme.Write(this, new Vector2(right, brim - 20f), g.Label, Ink.White);
            UiTheme.Write(this, new Vector2(right, brim), g.Detail, Ink.Quiet);
        }
        else if (Resource() is { } res)
        {
            SkillBar.DrawGround(c, new Rect2(right - 12f, brim - 28f, side + 24f, 40f), 67);
            UiTheme.Write(this, new Vector2(right, brim - 10f), res.Label, Ink.Quiet);
            UiTheme.Write(this, new Vector2(right, brim - 10f), $"{res.Value} of {res.Max}", Ink.White, UiTheme.Letter.Text, HorizontalAlignment.Right, side);
            if (res.Max <= 12)
            {
                // Few enough to be counted.
                float each = Ink.Snap((side + 4f) / res.Max);
                for (int i = 0; i < res.Max; i++)
                {
                    Ink.Px(c, right + i * each, brim - 4f, each - 4f, 6f, i < res.Value ? res.Color : Ink.Line);
                }
            }
            else
            {
                Ink.Px(c, right, brim - 4f, side, 6f, Ink.Line);
                Ink.Px(c, right, brim - 4f, Ink.Snap(side * res.Value / Mathf.Max(1f, res.Max)), 6f, res.Color);
            }
        }

        if (Flasks.Of(Player) is { } flasks)
        {
            const float size = SkillBar.SmallSlot;
            DrawFlask(c, new Vector2(CenterX - MirrorClearance - side - 14f - size, SlotTop), flasks.Life, "1", Ink.Red);
            if (ShowMana && flasks.Mana.Enabled)
            {
                DrawFlask(c, new Vector2(right + side + 14f, SlotTop), flasks.Mana, "2", Ink.Blue);
            }
        }
    }

    /// <summary>Runs of cells of one colour go as one rectangle; null leaves a cell unpainted.</summary>
    private static void DrawCells(Rid c, List<(int X, int Y, float At)> cells, Func<float, Color?> colour)
    {
        int from = 0;
        Color? run = null;
        for (int i = 0; i <= cells.Count; i++)
        {
            Color? now = i < cells.Count ? colour(cells[i].At) : null;
            if (i > from && i < cells.Count && cells[i].Y == cells[i - 1].Y && cells[i].X == cells[i - 1].X + 1 && now == run)
            {
                continue;
            }

            if (i > from && run is { } paint)
            {
                Cell(c, cells[from].X, cells[from].Y, i - from, paint);
            }

            from = i;
            run = now;
        }
    }

    /// <summary>One half of the mirror (-1 left, 1 right) filled from the bottom up to <paramref name="value"/>,
    /// with what has just been lost still showing over it.</summary>
    private void DrawHalf(Rid c, int side, float value, float trail, Ink.Ramp ramp, Color lost)
    {
        int full = Mathf.RoundToInt(MirrorRy / Ink.U), liquid = Rows(value), was = Rows(trail), wave = was > liquid ? Ripple : 0;
        for (int y = -full; y < 0; y++)
        {
            // Two pixels of ink down the middle part the halves.
            int width = HalfCells(y, 0f) - 1;
            if (width <= 0)
            {
                continue;
            }

            void Run(int from, int cells, Color color)
            {
                cells = Mathf.Min(cells, width - from);
                if (cells > 0)
                {
                    Cell(c, side > 0 ? 1 + from : -1 - from - cells, y, cells, color);
                }
            }

            if (-y > liquid)
            {
                Run(0, width, -y <= was ? lost : Empty);
                if (-y == liquid + 1 && wave > 0)
                {
                    // The surface breaks where it falls.
                    for (int x = wave; x < width; x += 8)
                    {
                        Run(x, 3, ramp.Light);
                    }
                }

                continue;
            }

            Run(0, width, ramp.Base);
            // Darker by the glass and deep down, with one light on the left of each half.
            int shade = Mathf.Clamp(2 + (-y < 10 ? (10 + y) / 2 : 0), 2, 6), light = side < 0 ? width - 5 : 3;
            Run(width - shade, shade, ramp.Dark);
            if (y > -full * 0.82f && y < -full * 0.4f)
            {
                Run(light - (y < -full * 0.7f ? 1 : 0), 2, ramp.Light);
            }

            if (-y == liquid && liquid < full)
            {
                Run(0, width, ramp.Light);
            }
        }
    }

    private void Number(int value, int side) =>
        UiTheme.Write(this, new Vector2(Mirror.X + (side < 0 ? -MirrorRx : 0f), BaseY - 14f), value.ToString("N0"), Ink.White, UiTheme.Letter.Text, HorizontalAlignment.Center, MirrorRx, outlined: true);

    private static readonly string[] Bottle = { "...#####...", "....###....", "...#...#...", "...#...#...", "..#.....#..", ".#.......#.", "#.........#", "#.........#", "#.........#", "#.........#", "#.........#", ".#.......#.", "..#######.." };

    private void DrawFlask(Rid c, Vector2 at, Flask flask, string key, Ink.Ramp ramp)
    {
        const float size = SkillBar.SmallSlot;
        var r = new Rect2(at, new Vector2(size, size));
        bool empty = flask.Usable < 1;
        SkillBar.DrawGround(c, new Rect2(at.X - 12f, at.Y - SkillBar.Brim, size + 24f, SkillBar.Height + SkillBar.Brim + SkillBar.Foot + 16f), key == "1" ? 71 : 73);
        Ink.Rect(c, r, Ink.Raised);
        Ink.Frame(c, r, flask.Active ? ramp.Light : Ink.Knot);

        // The bottle; its liquid is the charges left.
        Vector2 bottle = at + new Vector2(6f, 4f);
        int rows = Mathf.RoundToInt(9f * Mathf.Clamp(flask.Charges / flask.MaxCharges, 0f, 1f));
        for (int i = 0; i < rows; i++)
        {
            string line = Bottle[11 - i];
            int from = line.IndexOf('#') + 1, to = line.LastIndexOf('#');
            Ink.Px(c, bottle.X + from * Ink.U, bottle.Y + (11 - i) * Ink.U, (to - from) * Ink.U, Ink.U, empty ? ramp.Dark : i == rows - 1 ? ramp.Light : ramp.Base);
        }

        Ink.Bitmap(c, bottle, Ink.Bone.Dark, Ink.U, Bottle);
        Ink.Px(c, bottle.X + 6f, bottle.Y, 10f, Ink.U, Ink.Ochre.Base);

        // Towards the next charge, along the foot.
        if (!flask.Full)
        {
            Ink.Px(c, at.X + 2f, r.End.Y - 4f, Ink.Snap((size - 4f) * flask.Partial), Ink.U, ramp.Light);
        }

        UiTheme.Write(this, new Vector2(at.X, r.End.Y - 6f), flask.Usable.ToString(), empty ? UiTheme.BadInk : Ink.White, UiTheme.Letter.Text, HorizontalAlignment.Right, size - 4f, outlined: true);
        HudGlyphs.DrawKey(this, new Vector2(at.X + size / 2f, r.End.Y + 10f), key);
    }
}
