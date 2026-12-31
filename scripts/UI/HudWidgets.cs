#nullable enable
using System.Collections.Generic;
using Godot;
using ArpgGame.Skills;

namespace ArpgGame.UI;

/// <summary>
/// The skill bar either side of the mirror — docs/design/menus.md -> "HUD: the mirror": LMB
/// and RMB on the left, Q and E on the right (every slot shows, empty ones too, so the keys
/// are learnt, on one stroke of ink each side), with the mirror's width left free between
/// them and the key under each slot. The Survival Rift's auto-cast skills (up to six, no
/// keys) split the same way, bigger while there are few.
/// </summary>
public partial class SkillBar : Control
{
    public const float SlotSize = 52f; // the icon's 48 pixels and the frame
    public const float SmallSlot = 36f;
    public const float SlotGap = 6f;

    /// <summary>Room each side for its slots: two big ones, or up to four small ones
    /// (LMB, RMB, Q, E | R, T, Space since 2026-11-01).</summary>
    public const float SideWidth = 4f * SmallSlot + 3f * 6f;

    public const float Gap = 2f * PlayerHudBar.MirrorClearance;
    public const float TotalWidth = Gap + 2f * SideWidth;

    /// <summary>The line of keys under the small slots.</summary>
    public const float KeyRoom = 18f;

    /// <summary>Small slots and their keys, or a big slot with room around it.</summary>
    public const float Height = SmallSlot + KeyRoom;

    /// <summary>From the bar to the bottom of the screen.</summary>
    public const float Foot = 4f;

    /// <summary>How far the ink rises over the slots.</summary>
    public const float Brim = 8f;

    private readonly List<SkillSlotView> _views = new();
    private string _signature = "";

    public IReadOnlyList<SkillSlotView> Views => _views;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        CustomMinimumSize = new Vector2(TotalWidth, Height);
    }

    public override void _Draw()
    {
        // Its ground: one stroke each side of the mirror, down past the edge of the screen.
        for (int side = 0; side < 2; side++)
        {
            float x = side == 0 ? 0f : TotalWidth - SideWidth;
            DrawGround(GetCanvasItem(), new Rect2(x - 12f, -Brim, SideWidth + 24f, Height + Brim + Foot + 16f), 61 + side);
        }
    }

    /// <summary>The ink under a piece of the bar.</summary>
    public static void DrawGround(Rid c, Rect2 r, int seed) => Ink.Stroke(c, r, Ink.Ramp.Flat(Ink.Black), seed, 12f);

    /// <summary>Shows these slots (key label, skill or null for an empty slot); rebuilt only
    /// when something changed. The first half goes left of the mirror, the rest right.</summary>
    public void Show(IReadOnlyList<(string Key, SkillInstance? Skill)> slots)
    {
        var sb = new System.Text.StringBuilder();
        foreach ((string key, SkillInstance? skill) in slots)
        {
            sb.Append(key).Append(skill?.DisplayName).Append(skill?.Level).Append(skill?.Attached.Count)
                .Append(skill is not null && SkillSlotView.EvolutionReady?.Invoke(skill) == true ? "*" : "").Append('|');
        }

        string signature = sb.ToString();
        if (signature == _signature)
        {
            return;
        }

        _signature = signature;
        foreach (SkillSlotView view in _views)
        {
            view.QueueFree();
        }

        _views.Clear();
        int left = (slots.Count + 1) / 2;
        bool small = left > 2;
        float size = small ? SmallSlot : SlotSize;
        float gap = small ? 6f : SlotGap;
        float centre = TotalWidth / 2f;
        for (int i = 0; i < slots.Count; i++)
        {
            var view = new SkillSlotView(slots[i].Skill, slots[i].Key) { CustomMinimumSize = new Vector2(size, size), Size = new Vector2(size, size) };
            AddChild(view);
            // Outwards from the mirror on each side, keeping the bar's order left to right.
            float x = i < left
                ? centre - Gap / 2f - (left - i) * size - (left - i - 1) * gap
                : centre + Gap / 2f + (i - left) * (size + gap);
            view.Position = new Vector2(x, small ? 0f : (Height - size) / 2f);
            _views.Add(view);
        }
    }

    /// <summary>Updates the cooldown sweeps.</summary>
    public void Cooldowns(System.Func<SkillInstance, float> fraction)
    {
        foreach (SkillSlotView view in _views)
        {
            view.Cooldown = view.Skill is null ? 0f : fraction(view.Skill);
        }
    }

    /// <summary>Lights the slots of auras whose active is running (Immolation: switched on);
    /// the value is the fraction of the active left.</summary>
    public void Actives(System.Func<SkillInstance, float> fraction)
    {
        foreach (SkillSlotView view in _views)
        {
            view.Active = view.Skill is null ? 0f : fraction(view.Skill);
        }
    }
}

/// <summary>A skill bar slot: icon, cooldown sweep, level, support pips, and its key under it.</summary>
public partial class SkillSlotView : Control
{
    /// <summary>The skill in the slot; null for an empty one (it still shows its key).</summary>
    public SkillInstance? Skill { get; }
    private readonly string _key;

    /// <summary>Survival Rift (docs/design/survival-roadmap.md -> M5): set by the Rift HUD; true
    /// draws the "evolution ready" mark on a slot. Null elsewhere.</summary>
    public static System.Func<SkillInstance, bool>? EvolutionReady;
    private float _cooldown;
    private float _active;

    /// <summary>An aura's active running (0..1 left); draws a glowing frame.</summary>
    public float Active
    {
        set
        {
            if (!Mathf.IsEqualApprox(_active, value))
            {
                _active = value;
                QueueRedraw();
            }
        }
    }

    public float Cooldown
    {
        set
        {
            if (!Mathf.IsEqualApprox(_cooldown, value))
            {
                _cooldown = value;
                QueueRedraw();
            }
        }
    }

    /// <summary>The key a slot is bound to, as shown on the skill bar.</summary>
    public static string LabelOf(SkillSlotId slot) => slot switch
    {
        SkillSlotId.Lmb => "LMB",
        SkillSlotId.Rmb => "RMB",
        SkillSlotId.Slot1 => "Q",
        SkillSlotId.Slot2 => "E",
        SkillSlotId.Slot3 => "R",
        SkillSlotId.Slot4 => "T",
        _ => "Space",
    };

    public SkillSlotView(SkillInstance? skill, string key)
    {
        Skill = skill;
        _key = key;
        CustomMinimumSize = new Vector2(SkillBar.SlotSize, SkillBar.SlotSize);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw()
    {
        Rid c = GetCanvasItem();
        var rect = new Rect2(Vector2.Zero, Size);
        HudGlyphs.DrawKey(this, new Vector2(Size.X / 2f, Size.Y + 10f), _key);
        if (Skill is null)
        {
            Ink.Frame(c, rect, Ink.Line);
            return;
        }

        Ink.Rect(c, rect, Ink.Raised);
        if (Skill.Definition.Icon is { } icon)
        {
            DrawTextureRect(icon, rect.Grow(-2f), false);
        }

        if (_cooldown > 0f)
        {
            Ink.Rect(c, new Rect2(0f, 0f, Size.X, Ink.Snap(Size.Y * _cooldown)), Ink.Black with { A = 0.72f });
        }

        bool ready = !Skill.IsEvolved && EvolutionReady?.Invoke(Skill) == true;
        Ink.Frame(c, rect, _active > 0f ? Ink.Green.Light : Skill.IsEvolved || ready ? Ink.Ochre.Light : Ink.Knot);
        if (Skill.IsEvolved)
        {
            // An evolved skill has a second line inside the first.
            Ink.Frame(c, rect.Grow(-4f), Ink.Ochre.Base);
        }

        if (_active > 0f)
        {
            Ink.Px(c, 2f, Size.Y - 6f, Ink.Snap((Size.X - 4f) * _active), 4f, Ink.Green.Light);
        }

        // One mark for each support gem, along the top.
        int marks = 0;
        foreach (ISkillUpgrade upgrade in Skill.Attached)
        {
            if (upgrade is not Progression.EvolutionUpgrade)
            {
                var at = new Vector2(4f + marks++ * 8f, 4f);
                Ink.Rect(c, new Rect2(at, new Vector2(6f, 6f)), Ink.Black);
                Ink.Rect(c, new Rect2(at + Vector2.One, new Vector2(4f, 4f)), Ink.Green.Light);
            }
        }

        if (ready)
        {
            var sign = new Vector2(Size.X - 12f, 14f);
            Ink.Rect(c, new Rect2(sign - new Vector2(10f, 12f), new Vector2(20f, 24f)), Ink.Black);
            HudGlyphs.Draw(c, sign, HudGlyphs.Rise, Ink.Ochre.Light);
        }

        UiTheme.Write(this, new Vector2(0f, Size.Y - 6f), Skill.Level.ToString(), Ink.White, UiTheme.Letter.Text, HorizontalAlignment.Right, Size.X - 4f, outlined: true);
    }
}
