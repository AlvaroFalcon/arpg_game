#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using ArpgGame.Characters;
using ArpgGame.Combat;
using ArpgGame.Core;
using ArpgGame.Skills;

namespace ArpgGame.UI;

/// <summary>
/// The Buy skills tab of Escaldón's panel (Odran's until 2026-11-01) — docs/design/hideout.md -> "Odran's Skill gems
/// tab". Left: a Skills / Supports toggle, filter chips, "Only what I can buy" and a
/// list of rows; right: the selected gem's details and its Buy button. The rules live
/// in <see cref="GemShop"/>; this only draws them and forwards clicks.
/// Keys: Up / Down select, Enter buys (the owner panel's Esc closes).
/// </summary>
public partial class GemShopView : VBoxContainer
{
    private static readonly (string Id, string Label, SkillTags Tag)[] SkillFilters =
    {
        ("all", "All", SkillTags.None), ("attack", "Attack", SkillTags.Attack), ("spell", "Spell", SkillTags.Spell),
        ("projectile", "Projectile", SkillTags.Projectile), ("melee", "Melee", SkillTags.Melee), ("area", "Area", SkillTags.Area),
        ("fire", "Fire", SkillTags.Fire), ("cold", "Cold", SkillTags.Cold), ("lightning", "Lightning", SkillTags.Lightning),
    };

    private static readonly (string Id, string Label, SkillTags Tag)[] SupportFilters =
    {
        ("all", "All", SkillTags.None), ("fits", "Fits my skills", SkillTags.None), ("projectile", "Projectile", SkillTags.Projectile),
        ("area", "Area", SkillTags.Area), ("melee", "Melee", SkillTags.Melee), ("spell", "Spell", SkillTags.Spell),
        ("attack", "Attack", SkillTags.Attack),
    };

    /// <summary>The character to sell to (the panel supplies it).</summary>
    public Func<CharacterData?> CharacterSource { get; set; } = () => null;

    public Player Player { get; set; } = null!;

    /// <summary>Closes Odran and opens the skills panel (K); set by the owning panel.</summary>
    public Action? OpenSkills { get; set; }

    public bool ShowingSupports { get; private set; }
    public string Filter { get; private set; } = "all";
    public bool OnlyBuyable { get; private set; }
    public GemOffer? Selected { get; private set; }

    /// <summary>The offers the list shows now, in row order.</summary>
    public IReadOnlyList<GemOffer> Offered => _visible;

    public Button BuyButton => _buy;
    public string ReasonText => _reason.Text;
    public string DetailTitle => _detailName.Text;
    public Button? OpenSkillsButton => _openSkills;

    private readonly List<GemOffer> _visible = new();
    private readonly Dictionary<GemOffer, InkButton> _rows = new();
    private InkButton _skillsKind = null!;
    private InkButton _supportsKind = null!;
    private CheckBox _only = null!;
    private VBoxContainer _chips = null!;
    private ScrollContainer _scroll = null!;
    private VBoxContainer _list = null!;
    private TextureRect _detailIcon = null!;
    private Label _detailName = null!;
    private Label _detailKind = null!;
    private Label _detailText = null!;
    private VBoxContainer _detailNumbers = null!;
    private Label _detailFits = null!;
    private Label _detailUnlock = null!;
    private InkButton _buy = null!;
    private Label _reason = null!;
    private Button _openSkills = null!;
    private Label _gold = null!;
    private int _newSince;
    private GemOffer? _justBought;

    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 12);
        HBoxContainer columns = UiTheme.HBox(this, 24);
        columns.SizeFlagsVertical = SizeFlags.ExpandFill;

        // What to look for.
        VBoxContainer side = UiTheme.VBox(columns, 0);
        side.CustomMinimumSize = new Vector2(128f, 0f);
        _skillsKind = UiTheme.Tab("Skills", () => SetKind(false), 128f);
        _supportsKind = UiTheme.Tab("Supports", () => SetKind(true), 128f);
        foreach (InkButton b in new[] { _skillsKind, _supportsKind })
        {
            b.FocusMode = FocusModeEnum.None;
            // With supports parked there is nothing to toggle between.
            b.Visible = Features.SupportGems;
            side.AddChild(b);
        }

        _chips = UiTheme.VBox(side, 0);

        // What there is.
        VBoxContainer left = UiTheme.VBox(columns, 8);
        left.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, CustomMinimumSize = new Vector2(0f, 360f) };
        left.AddChild(_scroll);
        _list = UiTheme.VBox(_scroll, 0);
        _list.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _only = UiTheme.Check("Only what I can buy", false, on => { OnlyBuyable = on; Rebuild(); });
        _only.FocusMode = FocusModeEnum.None;
        left.AddChild(_only);

        // What the chosen one does, and its price.
        VBoxContainer right = UiTheme.VBox(columns, 12);
        PanelContainer sheet = UiTheme.Sheet(right, out VBoxContainer page, 20f, 8, 23);
        sheet.SizeFlagsVertical = SizeFlags.ExpandFill;
        HBoxContainer head = UiTheme.HBox(page, 12);
        _detailIcon = UiTheme.PixelIcon(null, 48f);
        head.AddChild(_detailIcon);
        VBoxContainer titles = UiTheme.VBox(head, 0);
        titles.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _detailName = UiTheme.Label("", UiTheme.Letter.Lead);
        titles.AddChild(_detailName);
        _detailKind = UiTheme.Wrapped("", DetailWidth - 60f, UiTheme.Tone.Dim);
        titles.AddChild(_detailKind);
        UiTheme.Rule(page);
        _detailText = UiTheme.Wrapped("", DetailWidth);
        page.AddChild(_detailText);
        _detailNumbers = UiTheme.VBox(page, 0);
        _detailFits = UiTheme.Wrapped("", DetailWidth, UiTheme.Tone.Dim);
        page.AddChild(_detailFits);
        _detailUnlock = UiTheme.Wrapped("", DetailWidth, UiTheme.Tone.Dim);
        page.AddChild(_detailUnlock);

        _reason = UiTheme.Wrapped("", DetailWidth, UiTheme.Tone.Bad);
        right.AddChild(_reason);
        _buy = UiTheme.PrimaryButton("Buy", () => Buy(), DetailWidth);
        _buy.FocusMode = FocusModeEnum.None;
        right.AddChild(_buy);
        _openSkills = UiTheme.Button("Open skills (K)", () => OpenSkills?.Invoke(), DetailWidth);
        _openSkills.FocusMode = FocusModeEnum.None;
        _openSkills.Visible = false;
        right.AddChild(_openSkills);

        HBoxContainer foot = UiTheme.HBox(this, 24);
        _gold = UiTheme.Amount(foot, "gold", 0);
        _gold.GetParent<Control>().CustomMinimumSize = new Vector2(128f, 0f);
        foot.AddChild(UiTheme.Label("Skills go to your skills (K) at level 1, not to your bag", UiTheme.Letter.Text, UiTheme.Tone.Dim));
    }

    private const float DetailWidth = 280f;

    /// <summary>Called when the tab is shown: remembers what was new, marks it seen, selects the first row.</summary>
    public void OnShown(bool firstSinceOpen)
    {
        if (CharacterSource() is { } c)
        {
            if (firstSinceOpen)
            {
                _newSince = c.GemShopSeenLevel;
            }

            c.GemShopSeenLevel = c.Level;
        }

        _justBought = null;
        Rebuild();
    }

    public void SetKind(bool supports)
    {
        ShowingSupports = supports;
        Filter = "all";
        Selected = null;
        _justBought = null;
        Rebuild();
    }

    public void SetFilter(string id)
    {
        Filter = id;
        Rebuild();
    }

    public void SetOnlyBuyable(bool on)
    {
        OnlyBuyable = on;
        _only.SetPressedNoSignal(on);
        Rebuild();
    }

    public void Select(GemOffer offer)
    {
        if (Selected != offer)
        {
            _justBought = null;
        }

        Selected = offer;
        Rebuild();
        Callable.From(() => { if (IsInstanceValid(this) && Selected is { } s && _rows.TryGetValue(s, out InkButton? row) && IsInstanceValid(row)) { _scroll.EnsureControlVisible(row); } }).CallDeferred();
    }

    private bool Matches(CharacterData c, GemOffer o)
    {
        (string Id, string Label, SkillTags Tag)[] filters = ShowingSupports ? SupportFilters : SkillFilters;
        (string Id, string Label, SkillTags Tag) f = filters.FirstOrDefault(x => x.Id == Filter);
        if (f.Id is null || f.Id == "all")
        {
            return true;
        }

        if (f.Id == "fits")
        {
            return GemShop.FitsAny(c, o);
        }

        return (GemShop.TagsOf(o) & f.Tag) != 0;
    }

    public void Rebuild()
    {
        if (!IsNodeReady() || CharacterSource() is not { } c || Player is null)
        {
            return;
        }

        _skillsKind.Chosen = !ShowingSupports;
        _supportsKind.Chosen = ShowingSupports;

        // Filters.
        foreach (Node n in _chips.GetChildren())
        {
            _chips.RemoveChild(n);
            n.QueueFree();
        }

        foreach ((string id, string label, SkillTags _) in ShowingSupports ? SupportFilters : SkillFilters)
        {
            string chipId = id;
            InkButton chip = UiTheme.Row(label, () => SetFilter(chipId));
            chip.FocusMode = FocusModeEnum.None;
            chip.Name = $"Chip_{id}";
            chip.Chosen = Filter == id;
            _chips.AddChild(chip);
        }

        // Rows.
        foreach (Node n in _list.GetChildren())
        {
            _list.RemoveChild(n);
            n.QueueFree();
        }

        _rows.Clear();
        _visible.Clear();
        long gold = Player.Wallet.GetBalance(Profile.GoldId);
        foreach (GemOffer o in GemShop.Offers.Where(o => o.Support == ShowingSupports && Matches(c, o)))
        {
            if (OnlyBuyable && GemShop.CannotBuy(c, Player.Wallet, o) is not null)
            {
                continue;
            }

            _visible.Add(o);
        }

        if (Selected is null || !_visible.Contains(Selected))
        {
            Selected = _visible.FirstOrDefault();
        }

        foreach (GemOffer o in _visible)
        {
            InkButton row = BuildRow(c, o, gold);
            _rows[o] = row;
            _list.AddChild(row);
        }

        if (_visible.Count == 0)
        {
            _list.AddChild(UiTheme.Wrapped(OnlyBuyable ? "Nothing here you can buy right now. Untick \"Only what I can buy\" to see the whole shelf." : "Nothing matches this filter", 400f, UiTheme.Tone.Dim));
        }

        RefreshDetail(c, gold);
        _gold.Text = $"{gold:N0}";
    }

    private static Texture2D? IconOf(GemOffer o) => o.Support
        ? GD.Load<Texture2D>("res://assets/sprites/icons/icon_support.png")
        : GemShop.SkillOf(o)?.Icon;

    private static string TagText(GemOffer o)
    {
        SkillTags t = GemShop.TagsOf(o);
        var names = new List<string>();
        foreach (SkillTags tag in Enum.GetValues<SkillTags>())
        {
            if (tag != SkillTags.None && (t & tag) == tag && tag != SkillTags.Triggered)
            {
                names.Add(tag.ToString());
            }
        }

        // Elements last, like the plan's tables.
        names = names.OrderBy(n => n is "Fire" or "Cold" or "Lightning" ? 1 : 0).ToList();
        return string.Join(", ", names);
    }

    private InkButton BuildRow(CharacterData c, GemOffer o, long gold)
    {
        bool locked = GemShop.Locked(c, o);
        int owned = GemShop.Owned(c, o);
        InkButton row = UiTheme.Row(GemShop.NameOf(o), () => Select(o), 52f);
        row.Name = $"Row_{o.Id}";
        row.FocusMode = FocusModeEnum.None;
        row.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.Icon = Items.ItemArt.Fit(IconOf(o), 48);
        row.Sub = TagText(o);
        row.Chosen = o == Selected;
        if (locked)
        {
            row.Modulate = new Color(1f, 1f, 1f, 0.55f);
            row.Note = $"Level {o.Level}";
        }
        else if (!o.Support && owned > 0)
        {
            row.Note = $"Owned, level {GemShop.OwnedLevel(c, o)}";
        }
        else if (o.Support && owned >= GemShop.MaxCopies(o))
        {
            row.Note = $"{owned} of {GemShop.MaxCopies(o)} owned";
        }
        else
        {
            row.Note = o.Support && owned > 0 ? $"{owned} of {GemShop.MaxCopies(o)} owned, {o.Price:N0} gold" : $"{o.Price:N0} gold";
            row.NoteColor = gold >= o.Price ? Ink.White : UiTheme.BadInk;
            if (owned == 0 && o.Level > _newSince)
            {
                // What the last levels unlocked, until the shop is next opened.
                row.Note = $"New, {row.Note}";
            }
        }

        return row;
    }

    /// <summary>The state text of a row (tests).</summary>
    public string RowStateText(string id)
    {
        return GemShop.Offers.FirstOrDefault(o => o.Id == id && o.Support == ShowingSupports) is { } offer && _rows.TryGetValue(offer, out InkButton? row) ? $"{row.Text} {row.Sub} {row.Note}" : "";
    }

    public bool RowLocked(string id) =>
        GemShop.Offers.FirstOrDefault(o => o.Id == id && o.Support == ShowingSupports) is { } offer && _rows.TryGetValue(offer, out InkButton? row) && row.Modulate.A < 0.9f;

    private void RefreshDetail(CharacterData c, long gold)
    {
        if (Selected is not { } o)
        {
            _detailIcon.Texture = null;
            _detailName.Text = "";
            _detailKind.Text = "";
            ClearNumbers();
            foreach (Label l in new[] { _detailText, _detailFits, _detailUnlock, _reason })
            {
                l.Text = "";
            }

            _buy.Visible = false;
            _openSkills.Visible = false;
            return;
        }

        _buy.Visible = true;
        _detailIcon.Texture = IconOf(o);
        _detailName.Text = GemShop.NameOf(o);
        string tags = TagText(o);
        _detailKind.Text = o.Support ? $"Support for {(tags.Length > 0 ? tags.ToLowerInvariant() : "any skill")}" : tags;
        ClearNumbers();
        if (o.Support)
        {
            _detailText.Text = GemShop.SupportOf(o)?.Description.Replace("\n", " ") ?? "";
            string[] fits = GemShop.FitNames(c, o).ToArray();
            _detailFits.Text = fits.Length > 0 ? $"Fits your: {string.Join(", ", fits)}" : "None of your skills can use this yet";
            UiTheme.SetTone(_detailFits, fits.Length > 0 ? UiTheme.Tone.Good : UiTheme.Tone.Bad);
        }
        else
        {
            SkillDefinition? def = GemShop.SkillOf(o);
            _detailText.Text = def?.Description.Replace("\n", " ") ?? "";
            if (def is not null)
            {
                UiTheme.Pair(_detailNumbers, "Damage", $"{def.BaseDamage:0.#}");
                UiTheme.Pair(_detailNumbers, "Time to use", $"{def.BaseUseTime:0.00} s");
                if (def.Cooldown > 0f)
                {
                    UiTheme.Pair(_detailNumbers, "Cooldown", $"{def.Cooldown:0.#} s");
                }
            }

            _detailFits.Text = "";
        }

        _detailFits.Visible = _detailFits.Text.Length > 0;
        _detailUnlock.Text = GemShop.Locked(c, o) ? $"Unlocks at character level {o.Level}. You are level {c.Level}." : $"Unlocked at level {o.Level}";
        _buy.Text = $"Buy for {o.Price:N0} gold";
        string? why = GemShop.CannotBuy(c, Player.Wallet, o);
        _buy.Disabled = why is not null;
        _buy.QueueRedraw();
        bool boughtNow = _justBought == o;
        _reason.Text = boughtNow ? $"Bought {GemShop.NameOf(o)}. It's in your skills (K) at level 1." : why ?? "";
        UiTheme.SetTone(_reason, boughtNow ? UiTheme.Tone.Good : UiTheme.Tone.Bad);
        _openSkills.Visible = boughtNow;
        _buy.Visible = !boughtNow;
    }

    private void ClearNumbers()
    {
        foreach (Node n in _detailNumbers.GetChildren())
        {
            _detailNumbers.RemoveChild(n);
            n.QueueFree();
        }
    }

    /// <summary>Buys the selected gem (the Buy button, Enter).</summary>
    public bool Buy()
    {
        if (Selected is not { } o || CharacterSource() is not { } c || Player is null)
        {
            return false;
        }

        if (!GemShop.TryBuy(c, Player.Wallet, o, out string message))
        {
            _justBought = null;
            Rebuild();
            return false;
        }

        _justBought = o;
        Core.Sfx.Play(this, "pickup", -4f);
        _ = message;
        Rebuild();
        return true;
    }

    public override void _Input(InputEvent @event)
    {
        if (!IsVisibleInTree() || @event is not InputEventKey { Pressed: true, Echo: false } key || _visible.Count == 0)
        {
            return;
        }

        int step = key.Keycode switch { Key.Down => 1, Key.Up => -1, _ => 0 };
        if (step != 0)
        {
            int at = Mathf.Clamp(Selected is null ? 0 : _visible.IndexOf(Selected) + step, 0, _visible.Count - 1);
            Select(_visible[at]);
            GetViewport().SetInputAsHandled();
        }
        else if (key.Keycode is Key.Enter or Key.KpEnter)
        {
            Buy();
            GetViewport().SetInputAsHandled();
        }
    }
}
