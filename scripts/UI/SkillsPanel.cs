#nullable enable
using System.Collections.Generic;
using System.Linq;
using Godot;
using ArpgGame.Characters;
using ArpgGame.Core;
using ArpgGame.Progression;
using ArpgGame.Skills;
using LoadoutSlot = ArpgGame.Characters.LoadoutSlot;

namespace ArpgGame.UI;

/// <summary>
/// The skills panel (K) — docs/design/classes.md -> "Gems as items". Seven
/// loadout slots, each a skill gem plus support sockets (2, +1 at levels 12
/// and 28). Click a slot or socket to target it, then click a gem from the
/// collection beside them to socket it there; a gem already socketed elsewhere moves.
/// Right-click a slot or socket to empty it. Supports only list when they fit
/// the targeted skill.
/// </summary>
public partial class SkillsPanel : ModalPanel
{
    public Player Player { get; set; } = null!;

    protected override string Title => Features.SupportGems ? "Skills and supports" : "Skills";

    protected override Vector2 FrameSize => new(1120f, 0f);

    private VBoxContainer _slots = null!;
    private Label _listTitle = null!;
    private Label _hint = null!;
    private VBoxContainer _gems = null!;
    private VBoxContainer _detail = null!;
    private GemData? _shown;
    private int _targetSlot;
    private int _targetSocket = -1;

    /// <summary><see cref="_targetSocket"/> value for "the skill a totem casts".</summary>
    private const int TotemSocket = -2;

    private CharacterData? Character => CharacterBuild.Of(Player)?.Data ?? Profile.Get(this)?.Active;

    protected override void Build(VBoxContainer body)
    {
        HBoxContainer columns = UiTheme.HBox(body, 32);

        // The keys, and what sits on each.
        VBoxContainer left = UiTheme.VBox(columns, 8);
        left.CustomMinimumSize = new Vector2(320f, 0f);
        UiTheme.Caption(left, "Your keys", "Right-click to empty");
        _slots = UiTheme.VBox(left, 4);

        // What can go on the chosen one.
        VBoxContainer middle = UiTheme.VBox(columns, 8);
        middle.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _listTitle = UiTheme.Label("");
        middle.AddChild(_listTitle);
        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(0f, 400f), SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        middle.AddChild(scroll);
        _gems = UiTheme.VBox(scroll, 0);
        _gems.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;

        // What the one under the mouse does.
        PanelContainer sheet = UiTheme.Sheet(columns, out _detail, 20f, 8, 97);
        sheet.CustomMinimumSize = new Vector2(DetailWidth + 40f, 0f);

        _hint = UiTheme.Label("", UiTheme.Letter.Text, UiTheme.Tone.Dim);
        body.AddChild(_hint);
    }

    private const float DetailWidth = 280f;

    private static string KeyName(int slot) => CharacterData.SlotLabels[slot] switch { "LMB" => "Left click", "RMB" => "Right click", var key => key };

    /// <summary>A key inside a sentence: "left click", but "Q" and "Space" as they are written on it.</summary>
    private static string InWords(string key) => key.Contains(' ') ? key.ToLowerInvariant() : key;

    private static Texture2D? IconOf(GemData? g, int size = 48) => g is null ? null
        : Items.ItemArt.Fit(g.IsSupport ? GD.Load<Texture2D>("res://assets/sprites/icons/icon_support.png") : SkillOf(g)?.Icon, size);

    public static string GemName(GemData g) => GemLoot.NameOf(g.Id, g.IsSupport);

    private static SkillDefinition? SkillOf(GemData? g) => g is { IsSupport: false } ? UpgradeCatalog.FindSkill(g.Id)?.Definition : null;

    private static SupportDefinition? SupportOf(GemData? g) => g is { IsSupport: true } ? UpgradeCatalog.Supports.FirstOrDefault(s => s.Id == g.Id) : null;

    public override void Refresh()
    {
        if (Character is not { } c)
        {
            return;
        }

        ClearChildren(_slots);
        for (int i = 0; i < CharacterData.LoadoutSlots; i++)
        {
            LoadoutSlot slot = c.Loadout[i];
            GemData? skill = c.FindGem(slot.SkillUid);
            AddSlot(skill, skill is null ? "Empty" : GemName(skill), skill is null ? "" : $"Level {skill.Level}", KeyName(i), i, -1);

            // A totem holds one skill of its own (docs/design/skills.md -> "Totems").
            if (SkillOf(skill) is TotemSkillDefinition)
            {
                GemData? held = c.FindGem(skill!.Socket);
                AddSlot(held, held is null ? "Choose what it casts" : GemName(held), "", "Totem casts", i, TotemSocket);
            }

            for (int s = 0; s < (Features.SupportGems && skill is not null && _targetSlot == i ? c.SupportSockets : 0); s++)
            {
                GemData? sup = s < slot.SupportUids.Count ? c.FindGem(slot.SupportUids[s]) : null;
                AddSlot(sup, sup is null ? "Add a support" : GemName(sup), "", "Support", i, s);
            }
        }

        LoadoutSlot target = c.Loadout[_targetSlot];
        SkillDefinition? targetSkill = SkillOf(c.FindGem(target.SkillUid));
        if (_targetSocket == TotemSocket && targetSkill is not TotemSkillDefinition)
        {
            _targetSocket = -1;
        }

        bool supports = _targetSocket >= 0 && targetSkill is not null;
        bool totem = _targetSocket == TotemSocket;
        bool space = _targetSlot == CharacterData.SpaceSlot && !totem;
        _listTitle.Text = supports ? $"Supports that fit {targetSkill!.DisplayName}"
            : totem ? "Skills the totem can cast"
            : space ? "Movement skills, for Space"
            : $"Skills for {InWords(KeyName(_targetSlot))}";
        _hint.Text = supports ? "Supports never level up. Rare monsters and bosses drop them."
            : totem ? "A totem casts any skill that hits, with that skill's own level and tree."
            : space ? "While Space is empty it is the dodge roll. Blink and Leap Slam fit here."
            : "Reality bosses drop more skills, and Escaldón sells them all and raises their level.";

        ClearChildren(_gems);
        IEnumerable<GemData> list = c.Gems.Where(g => g.IsSupport == supports).OrderBy(g => GemName(g)).ThenByDescending(g => g.Level);
        foreach (GemData g in list)
        {
            if (supports && SupportOf(g) is { } def && !def.Accepts(targetSkill!))
            {
                continue;
            }

            if (totem && (SkillOf(g) is not { } held || !SkillRules.FitsTotem(held)))
            {
                continue;
            }

            if (space && (SkillOf(g) is not { } move || !SkillRules.FitsSpace(move)))
            {
                continue;
            }

            InkButton b = UiTheme.Row(GemName(g), () => Socket(g), 60f);
            b.Icon = IconOf(g);
            b.Sub = g.IsSupport ? "Support" : $"Level {g.Level}";
            string where = WhereSocketed(c, g.Uid);
            b.Note = where.Length > 0 ? $"On {InWords(where)}" : "";
            b.MouseEntered += () => Show(g);
            _gems.AddChild(b);
        }

        if (_gems.GetChildCount() == 0)
        {
            _gems.AddChild(UiTheme.Wrapped(supports ? "None of your supports fits this skill yet. Rare monsters and bosses drop them."
                : space ? "No movement skills yet. Escaldón sells Blink and Leap Slam." : "No skills yet. Escaldón sells them.", 320f, UiTheme.Tone.Dim));
        }

        Show(c.FindGem(_shown?.Uid) ?? CurrentGem(c));
    }

    /// <summary>What sits in the socket being filled.</summary>
    private GemData? CurrentGem(CharacterData c)
    {
        LoadoutSlot slot = c.Loadout[_targetSlot];
        GemData? skill = c.FindGem(slot.SkillUid);
        return _targetSocket == TotemSocket ? c.FindGem(skill?.Socket) ?? skill
            : _targetSocket >= 0 && _targetSocket < slot.SupportUids.Count ? c.FindGem(slot.SupportUids[_targetSocket]) : skill;
    }

    private void AddSlot(GemData? gem, string text, string sub, string note, int slot, int socket)
    {
        InkButton b = UiTheme.Row(text, () => Target(slot, socket), socket == -1 ? 60f : 36f);
        b.Icon = IconOf(gem, socket == -1 ? 48 : 32);
        b.Sub = sub;
        b.Note = note;
        b.NoteColor = Ink.White;
        b.WordColor = gem is null ? Ink.Quiet : null;
        b.Chosen = _targetSlot == slot && _targetSocket == socket;
        b.GuiInput += e => RightClickClear(e, slot, socket);
        b.MouseEntered += () => Show(gem ?? _shown);
        _slots.AddChild(b);
    }

    /// <summary>Writes on the sheet what <paramref name="gem"/> does.</summary>
    private void Show(GemData? gem)
    {
        _shown = gem;
        ClearChildren(_detail);
        if (gem is null)
        {
            _detail.AddChild(UiTheme.Wrapped("Choose a key on the left, then the skill it uses.", DetailWidth, UiTheme.Tone.Dim));
            return;
        }

        HBoxContainer head = UiTheme.HBox(_detail, 12);
        head.AddChild(UiTheme.PixelIcon(gem.IsSupport ? GD.Load<Texture2D>("res://assets/sprites/icons/icon_support.png") : SkillOf(gem)?.Icon, 48f));
        VBoxContainer titles = UiTheme.VBox(head, 0);
        titles.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        titles.AddChild(UiTheme.Label(GemName(gem), UiTheme.Letter.Lead));
        SkillDefinition? skill = SkillOf(gem);
        titles.AddChild(UiTheme.Wrapped(skill is null ? "Support" : skill.Tags.ToString(), DetailWidth - 60f, UiTheme.Tone.Dim));
        UiTheme.Rule(_detail);
        _detail.AddChild(UiTheme.Wrapped((skill?.Description ?? SupportOf(gem)?.Description ?? gem.Id).Replace('\n', ' '), DetailWidth));
        if (skill is null)
        {
            return;
        }

        VBoxContainer numbers = UiTheme.VBox(_detail, 0);
        UiTheme.Pair(numbers, "Level", $"{gem.Level} of {GemData.MaxLevel}");
        UiTheme.Pair(numbers, "Damage", $"{skill.BaseDamage:0.#}");
        UiTheme.Pair(numbers, "Time to use", $"{skill.BaseUseTime:0.00} s");
        if (skill.Cooldown > 0f)
        {
            UiTheme.Pair(numbers, "Cooldown", $"{skill.Cooldown:0.#} s");
        }

        if (!Mathf.IsEqualApprox(skill.AddedDamageEffectiveness, 1f))
        {
            UiTheme.Pair(numbers, "Use of added damage", $"{skill.AddedDamageEffectiveness * 100f:0}%");
        }
    }

    private static string WhereSocketed(CharacterData c, string uid)
    {
        for (int i = 0; i < c.Loadout.Length; i++)
        {
            if (c.Loadout[i].SkillUid == uid || c.Loadout[i].SupportUids.Contains(uid))
            {
                return KeyName(i);
            }
        }

        return "";
    }

    private void Target(int slot, int socket)
    {
        _targetSlot = slot;
        _targetSocket = socket;
        _shown = null;
        Refresh();
    }

    private void RightClickClear(InputEvent e, int slot, int socket)
    {
        if (e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right } || Character is not { } c)
        {
            return;
        }

        LoadoutSlot s = c.Loadout[slot];
        if (socket == TotemSocket)
        {
            if (c.FindGem(s.SkillUid) is { } totemGem)
            {
                totemGem.Socket = null;
            }
        }
        else if (socket < 0)
        {
            s.SkillUid = null;
            s.SupportUids.Clear();
        }
        else if (socket < s.SupportUids.Count)
        {
            s.SupportUids.RemoveAt(socket);
        }

        Changed();
    }

    private void Socket(GemData gem)
    {
        if (Character is not { } c)
        {
            return;
        }

        if (_targetSocket == TotemSocket)
        {
            // The totem casts this gem; the gem may also sit on the bar.
            if (c.FindGem(c.Loadout[_targetSlot].SkillUid) is { } totemGem && totemGem.Uid != gem.Uid)
            {
                totemGem.Socket = gem.Uid;
            }

            Changed();
            return;
        }

        if (_targetSlot == CharacterData.SpaceSlot && (SkillOf(gem) is not { } move || !SkillRules.FitsSpace(move)))
        {
            return;
        }

        // A gem lives in one place: take it out of wherever it is first.
        foreach (LoadoutSlot s in c.Loadout)
        {
            if (s.SkillUid == gem.Uid)
            {
                s.SkillUid = null;
            }

            s.SupportUids.Remove(gem.Uid);
        }

        LoadoutSlot target = c.Loadout[_targetSlot];
        if (!gem.IsSupport)
        {
            target.SkillUid = gem.Uid;
            // Supports that no longer fit fall out.
            SkillDefinition? skill = SkillOf(gem);
            target.SupportUids.RemoveAll(uid => skill is null || SupportOf(c.FindGem(uid)) is not { } d || !d.Accepts(skill));
        }
        else if (target.SkillUid is not null)
        {
            // One copy of each support per skill.
            target.SupportUids.RemoveAll(uid => c.FindGem(uid)?.Id == gem.Id);
            if (_targetSocket < target.SupportUids.Count)
            {
                target.SupportUids.RemoveAt(_targetSocket);
                target.SupportUids.Insert(_targetSocket, gem.Uid);
            }
            else
            {
                target.SupportUids.Add(gem.Uid);
            }

            while (target.SupportUids.Count > c.SupportSockets)
            {
                target.SupportUids.RemoveAt(target.SupportUids.Count - 1);
            }

            _targetSocket = Mathf.Min(_targetSocket + 1, c.SupportSockets - 1);
        }

        Sfx.Play(this, "ui");
        Changed();
    }

    private void Changed()
    {
        CharacterBuild.Of(Player)?.EquipLoadout();
        Refresh();
    }
}
