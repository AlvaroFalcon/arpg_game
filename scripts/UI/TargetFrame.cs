#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using ArpgGame.Combat;
using ArpgGame.Enemies;

namespace ArpgGame.UI;

/// <summary>
/// The target frame — docs/design/menus.md -> "Target frame". Laid out like the
/// owner's AION 2 reference: name and level over a wide bar, phase marks, a
/// recent-damage trail, a central emblem showing the boss's element and a rank
/// sign at the end; under it the monster's modifiers, a cast bar that fills
/// until a telegraphed attack lands, and the ailments on it. The bar is one
/// stroke of red on one of ink.
///
/// Shows the boss during its fight; otherwise whatever monster the mouse is
/// over (kept for a few seconds after), or else the nearest rare or unique
/// monster that is awake — so rares get their name, life and modifiers on
/// screen too.
/// </summary>
public partial class TargetFrame : Control
{
    public const float Width = 640f;
    public const float Height = 140f;

    public Player Player = null!;

    /// <summary>The boss to show while its fight is on (null otherwise).</summary>
    public Func<BossEnemy?> Boss = () => null;

    private const float BarLeft = 44f;
    private const float BarRight = Width - 44f;
    private const float BarTop = 34f;
    private const float BarH = 20f;
    private const float RareRange = 420f;
    private const float StickySeconds = 3f;

    private Enemy? _target;
    private Enemy? _hovered;
    private float _hoverTime;
    private float _trail = 1f;
    private float _alpha;
    private bool _preview;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        CustomMinimumSize = new Vector2(Width, Height);
        Size = new Vector2(Width, Height);
    }

    /// <summary>Who the frame is showing right now (null when hidden).</summary>
    public Enemy? Target => _target;

    /// <summary>Top centre of a full-rect parent.</summary>
    public void Dock(float top)
    {
        SetAnchorsPreset(LayoutPreset.CenterTop, true);
        OffsetLeft = -Width / 2f;
        OffsetRight = Width / 2f;
        OffsetTop = top;
        OffsetBottom = top + Height;
    }

    /// <summary>HUD editor placeholder: a sample target so the frame can be placed.</summary>
    public void Preview(bool on)
    {
        _preview = on;
        QueueRedraw();
    }

    public override void _ExitTree() => GameCursor.SetAttack(this, false);

    public override void _Process(double delta)
    {
        long t0 = Tools.Perf.BeginAlloc(out long b0);
        Follow(delta);
        Tools.Perf.EndAlloc(Tools.Perf.K.TargetFrame, t0, b0);
    }

    private void Follow(double delta)
    {
        float dt = (float)delta;
        Enemy? target = PickTarget(dt);
        if (target != _target)
        {
            _target = target;
            _trail = target?.LifeFraction ?? 1f;
        }

        if (_target is not null)
        {
            float life = _target.LifeFraction;
            _trail = life > _trail ? life : Mathf.MoveToward(_trail, life, dt * 0.5f);
        }

        _alpha = Mathf.MoveToward(_alpha, _target is not null ? 1f : 0f, dt * 5f);
        QueueRedraw();
    }

    private static bool Alive(Enemy? e) => e is not null && IsInstanceValid(e) && e.IsInsideTree() && !e.Health.IsDead;

    private static Vector2 Seen(Vector2 at, in View3D.Diorama.Lens? lens) => lens?.ToFlat(at) ?? at;

    private Enemy? PickTarget(float dt)
    {
        if (!IsInstanceValid(Player))
        {
            GameCursor.SetAttack(this, false);
            return null;
        }

        // Compared as they are seen, which is where the mouse is.
        Viewport viewport = GetViewport();
        View3D.Diorama.Lens? lens = View3D.Diorama.Shows(viewport) ? View3D.Diorama.LensOf(viewport) : null;
        if (Boss() is { } boss && Alive(boss))
        {
            GameCursor.SetAttack(this, Seen(boss.GlobalPosition, lens).DistanceTo(Player.GetGlobalMousePosition()) < 40f * boss.Scale.X);
            return boss;
        }

        // The monster under the mouse, kept a moment after the mouse moves on.
        Vector2 mouse = Player.GetGlobalMousePosition();
        Enemy? under = null;
        float best = 40f;
        // One pass, no LINQ: this runs every frame over every monster.
        Vector2 from = Player.GlobalPosition;
        Enemy? rare = null;
        float rareBest = RareRange;
        foreach (Node node in GetTree().GetNodesInGroup(EnemyGroupName))
        {
            if (node is not Enemy e || !Alive(e))
            {
                continue;
            }

            Vector2 at = e.GlobalPosition;
            float d = Seen(at, lens).DistanceTo(mouse) - 10f * e.Scale.X;
            if (d < best)
            {
                best = d;
                under = e;
            }

            if (e.Rarity >= MonsterRarity.Rare && !e.Dormant)
            {
                float r = at.DistanceTo(from);
                if (r < rareBest)
                {
                    rareBest = r;
                    rare = e;
                }
            }
        }

        GameCursor.SetAttack(this, under is not null);
        if (under is not null)
        {
            _hovered = under;
            _hoverTime = StickySeconds;
        }
        else
        {
            _hoverTime -= dt;
        }

        if (_hoverTime > 0f && Alive(_hovered) && _hovered!.GlobalPosition.DistanceTo(Player.GlobalPosition) < 700f)
        {
            return _hovered;
        }

        // Otherwise the nearest awake rare or unique.
        return rare;
    }

    private static readonly StringName EnemyGroupName = CombatQuery.EnemyGroup;

    // --- drawing ---------------------------------------------------------------------

    private readonly record struct View(string Name, int Level, float Life, float Trail, Color Colour, bool Boss, MonsterRarity Rarity, float[] Phases, DamageType? Element, IReadOnlyList<string> Tags, string Cast, float CastProgress, Ailments? Ailments);

    private View? Current()
    {
        if (_preview && _target is null)
        {
            return new View("Boss name", 20, 0.62f, 0.75f, Ink.White, true, MonsterRarity.Unique, new[] { 0.66f, 0.33f }, DamageType.Fire, new[] { "Hasted", "Volatile" }, "Attack name", 0.55f, null);
        }

        if (_target is null || !IsInstanceValid(_target))
        {
            return null;
        }

        Enemy e = _target;
        var boss = e as BossEnemy;
        string name = e.ShownName.Length > 0 ? e.ShownName : e.DisplayName;
        return new View(
            name,
            e.MonsterLevel,
            e.LifeFraction,
            _trail,
            boss is not null ? Ink.White : MonsterRarities.Color(e.Rarity),
            boss is not null,
            e.Rarity,
            boss?.PhaseThresholds ?? Array.Empty<float>(),
            boss?.Element,
            e.Mods.Select(m => m.Name).ToList(),
            boss?.CurrentAttack ?? "",
            boss?.CastProgress ?? -1f,
            e.Ailments);
    }

    public override void _Draw()
    {
        if (Current() is not { } v || (_alpha <= 0.01f && !_preview))
        {
            return;
        }

        Rid c = GetCanvasItem();
        // Fades as one thing, without touching the Modulate the HUD layout uses.
        SelfModulate = new Color(1f, 1f, 1f, _preview && _target is null ? 1f : _alpha);

        // --- the name in its rarity's colour, and the level after it ---
        string level = $"Level {v.Level}";
        float nameWide = UiTheme.Measure(v.Name, UiTheme.Letter.Lead), x = (Width - nameWide - 12f - UiTheme.Measure(level)) / 2f;
        UiTheme.Write(this, new Vector2(x, 20f), v.Name, v.Colour, UiTheme.Letter.Lead, outlined: true);
        UiTheme.Write(this, new Vector2(x + nameWide + 12f, 20f), level, Ink.Quiet, outlined: true);

        // --- the bar ---
        const float len = BarRight - BarLeft, mid = BarTop + BarH / 2f;
        Ink.Stroke(c, new Rect2(BarLeft - 24f, BarTop - 6f, len + 48f, BarH + 12f), Ink.Ramp.Flat(Ink.Black), 31, 24f);
        Ink.Px(c, BarLeft, mid - 1f, len, Ink.U, Ink.Line);
        if (v.Trail > v.Life + 0.005f)
        {
            float from = Ink.Snap(len * v.Life);
            Ink.Px(c, BarLeft + from, BarTop + 2f, Ink.Snap(len * v.Trail) - from, BarH - 4f, UiTheme.BadInk);
        }

        if (v.Life > 0.002f)
        {
            Ink.Stroke(c, new Rect2(BarLeft, BarTop, Mathf.Max(4f, len * v.Life), BarH), Ink.Red, 14, 8f);
        }

        // Phase marks: a cut in the bar; the next one turns white as life closes in on it.
        foreach (float t in v.Phases)
        {
            float at = Ink.Snap(BarLeft + len * t);
            bool next = v.Life > t && v.Life - t < 0.1f;
            Ink.Px(c, at - 4f, BarTop - 2f, 8f, BarH + 4f, Ink.Black);
            Ink.Px(c, at - 1f, BarTop - 4f, Ink.U, BarH + 8f, next ? Ink.White : Ink.Faint);
        }

        UiTheme.Write(this, new Vector2(0f, mid + 6f), $"{Mathf.CeilToInt(v.Life * 100f)}%", Ink.White, UiTheme.Letter.Text, HorizontalAlignment.Right, BarRight - 8f, outlined: true);

        // The boss's element in the middle.
        if (v.Element is { } element)
        {
            var at = new Vector2(Width / 2f, mid);
            Ink.Disc(c, at, 20f, Ink.Black);
            Ink.Ring(c, at, 18f, Ink.U, Ink.Bone.Dark);
            HudGlyphs.Draw(c, at, HudGlyphs.Of(element), UiTheme.DamageColor(element));
        }

        // Rank: a star for bosses and uniques, a diamond for rares.
        var end = new Vector2(BarRight + 14f, mid);
        if (v.Boss || v.Rarity == MonsterRarity.Unique)
        {
            HudGlyphs.Draw(c, end, HudGlyphs.Star, Ink.White);
        }
        else if (v.Rarity == MonsterRarity.Rare)
        {
            Ink.Diamond(c, end, 8f, v.Colour);
        }

        // --- the monster's modifiers ---
        float tx = BarLeft;
        for (int i = 0; i < v.Tags.Count; i++)
        {
            float wide = UiTheme.Measure(v.Tags[i]);
            Ink.Stroke(c, new Rect2(tx - 8f, 64f, wide + 24f, 22f), Ink.Ramp.Flat(Ink.Black), 33 + i, 8f);
            UiTheme.Write(this, new Vector2(tx + 4f, 80f), v.Tags[i], Ink.White);
            tx += wide + 24f;
        }

        // --- cast bar: fills until the telegraphed hit lands ---
        if (v.Cast.Length > 0 || v.CastProgress >= 0f)
        {
            const float wide = 300f;
            var cast = new Rect2(Width / 2f - wide / 2f, 92f, wide, 8f);
            if (v.Cast.Length > 0)
            {
                UiTheme.Write(this, new Vector2(0f, 84f), v.Cast, Ink.White, UiTheme.Letter.Text, HorizontalAlignment.Center, Width, outlined: true);
            }

            Ink.Rect(c, cast.Grow(2f), Ink.Black);
            if (v.CastProgress >= 0f)
            {
                Ink.Px(c, cast.Position.X, cast.Position.Y, Ink.Snap(wide * Mathf.Clamp(v.CastProgress, 0f, 1f)), cast.Size.Y, Ink.White);
            }
        }

        DrawAilments(c, v.Ailments);
    }

    private void DrawAilments(Rid c, Ailments? ail)
    {
        var icons = new List<(Color Color, string[] Glyph, float Left, int Stacks)>();
        Color fire = UiTheme.DamageFire, cold = UiTheme.DamageCold, blood = Ink.Red.Light;
        if (_preview && _target is null)
        {
            icons.Add((fire, HudGlyphs.Flame, 0.7f, 0));
            icons.Add((cold, HudGlyphs.Flake, 0.4f, 0));
            icons.Add((blood, HudGlyphs.Drop, 0.9f, 14));
        }
        else if (ail is not null && IsInstanceValid(ail))
        {
            // Stacking ailments: the count, and the fill is what is left of the stack that
            // runs out next (docs/design/skills.md -> "Stacking bleed and ignite").
            if (ail.IsIgnited) icons.Add((fire, HudGlyphs.Flame, Ailments.NextToExpire(ail.Ignites), ail.IgniteStacks));
            if (ail.IsOiled) icons.Add((Ink.Ochre.Light, HudGlyphs.Oil, ail.OilRemaining / Ailments.OilDuration, 0));
            if (ail.IsChilled) icons.Add((cold, HudGlyphs.Flake, ail.ChillRemaining / Ailments.ChillDuration, 0));
            if (ail.IsShocked) icons.Add((UiTheme.DamageLightning, HudGlyphs.Bolt, ail.ShockRemaining / Ailments.ShockDuration, 0));
            if (ail.BleedStacks > 0) icons.Add((blood, HudGlyphs.Drop, Ailments.NextToExpire(ail.Bleeds), ail.BleedStacks));
            if (ail.IsCursed) icons.Add((UiTheme.DamageShadow, HudGlyphs.Cross, 1f, 0));
        }

        const float size = 28f;
        float x = Ink.Snap(Width / 2f - (icons.Count * (size + 4f) - 4f) / 2f);
        foreach ((Color color, string[] glyph, float left, int stacks) in icons)
        {
            var r = new Rect2(x, 108f, size, size);
            float full = Ink.Snap(size * Mathf.Clamp(left, 0f, 1f));
            Ink.Rect(c, r, Ink.Black);
            Ink.Px(c, x, r.End.Y - full, size, full, color.Darkened(0.68f));
            HudGlyphs.Draw(c, r.GetCenter(), glyph, color);
            if (stacks > 1)
            {
                UiTheme.Write(this, new Vector2(x, r.End.Y), stacks.ToString(), Ink.White, UiTheme.Letter.Text, HorizontalAlignment.Right, size + 2f, outlined: true);
            }

            x += size + 4f;
        }
    }
}
