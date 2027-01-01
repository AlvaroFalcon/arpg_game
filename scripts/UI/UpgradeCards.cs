#nullable enable
using System;
using System.Collections.Generic;
using Godot;
using ArpgGame.Progression;

namespace ArpgGame.UI;

/// <summary>
/// A row of clickable upgrade cards — the level-up screen and the starting
/// skill pick share it (docs/design/menus.md -> "Level-up"). Keys 1-9 pick a
/// card too (handled by <see cref="LevelUpScreen"/>, which owns the keyboard
/// while it is open and says under the row which keys reroll and banish). Cards take no keyboard focus, so Space or Enter pressed in
/// the heat of a fight never picks one, and clicks only count once the row is
/// <see cref="Armed"/>.
///
/// Each card has its own small reroll button underneath (docs/design/menus.md ->
/// "Level-up and results"): it raises <see cref="RerollRequested"/> with the
/// card's index and <see cref="ReplaceOffer"/> swaps just that card.
/// </summary>
public partial class UpgradeCards : HBoxContainer
{
    public event Action<UpgradeOffer>? Chosen;

    /// <summary>The reroll button under card <c>index</c> was pressed (only once armed).</summary>
    public event Action<int>? RerollRequested;

    /// <summary>The banish button under card <c>index</c> was pressed (docs/design/survival-roadmap.md -> M1).</summary>
    public event Action<int>? BanishRequested;

    private readonly List<Button> _banishButtons = new();
    private string _banishTip = "";

    /// <summary>Show a banish button next to each reroll button.</summary>
    public bool ShowBanish { get; set; }

    private readonly List<UpgradeOffer> _offers = new();
    private readonly List<Button> _rerollButtons = new();
    private string _rerollTip = "";
    private float _cardWidth = 264f;

    /// <summary>Show a reroll button under each card.</summary>
    public bool ShowRerolls { get; set; } = true;

    public IReadOnlyList<UpgradeOffer> Offers => _offers;

    /// <summary>Clicks before this moment (Time.GetTicksMsec) are ignored.</summary>
    public ulong ArmedAtMsec { get; set; }

    public bool Armed => Time.GetTicksMsec() >= ArmedAtMsec;

    public void SetOffers(IReadOnlyList<UpgradeOffer> offers)
    {
        foreach (Node child in GetChildren())
        {
            child.QueueFree();
        }

        _offers.Clear();
        _offers.AddRange(offers);
        _rerollButtons.Clear();
        _banishButtons.Clear();
        AddThemeConstantOverride("separation", 16);
        Alignment = AlignmentMode.Center;
        _cardWidth = offers.Count > 4 ? 212f : offers.Count == 4 ? 244f : 264f;
        for (int i = 0; i < offers.Count; i++)
        {
            AddChild(BuildColumn(offers[i], i));
        }
    }

    /// <summary>Swaps the card at <paramref name="index"/> for <paramref name="offer"/>, leaving the others alone.</summary>
    public void ReplaceOffer(int index, UpgradeOffer offer)
    {
        if (index < 0 || index >= _offers.Count || index >= GetChildCount())
        {
            return;
        }

        _offers[index] = offer;
        Node old = GetChild(index);
        Control column = BuildColumn(offer, index);
        AddChild(column);
        MoveChild(column, index);
        RemoveChild(old);
        old.QueueFree();
    }

    /// <summary>Enables or disables every reroll button (no charges left).</summary>
    public void SetRerollState(bool enabled, string tooltip = "")
    {
        _rerollTip = tooltip;
        foreach (Button b in _rerollButtons)
        {
            if (IsInstanceValid(b))
            {
                b.Disabled = !enabled;
            }
        }
    }

    /// <summary>Enables or disables every banish button, with its tooltip.</summary>
    public void SetBanishState(bool enabled, string tooltip = "")
    {
        _banishTip = tooltip;
        foreach (Button b in _banishButtons)
        {
            if (IsInstanceValid(b))
            {
                b.Disabled = !enabled;
                b.Visible = ShowBanish;
            }
        }
    }

    private static Button SmallButton(string text, string name)
    {
        InkButton b = InkButton.Create(text, InkButton.Look.Plain, null, new Vector2(88f, 36f));
        b.FocusMode = FocusModeEnum.None;
        b.Name = name;
        return b;
    }

    private Control BuildColumn(UpgradeOffer offer, int index)
    {
        var column = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 8);
        Control card = BuildCard(offer, index + 1, _cardWidth);
        card.SizeFlagsVertical = SizeFlags.ExpandFill; // as tall as the longest of the row
        column.AddChild(card);
        Button reroll = SmallButton("Reroll", $"Reroll{index + 1}");
        reroll.Visible = ShowRerolls;
        UiTheme.InstantTooltip(reroll, () => _rerollTip);
        reroll.Pressed += () =>
        {
            int at = _rerollButtons.IndexOf(reroll);
            if (Armed && at >= 0)
            {
                RerollRequested?.Invoke(at);
            }
        };
        if (index < _rerollButtons.Count)
        {
            _rerollButtons[index] = reroll;
        }
        else
        {
            _rerollButtons.Add(reroll);
        }

        Button banish = SmallButton("Banish", $"Banish{index + 1}");
        banish.Visible = ShowBanish;
        UiTheme.InstantTooltip(banish, () => _banishTip);
        banish.Pressed += () =>
        {
            int at = _banishButtons.IndexOf(banish);
            if (Armed && at >= 0)
            {
                BanishRequested?.Invoke(at);
            }
        };
        if (index < _banishButtons.Count)
        {
            _banishButtons[index] = banish;
        }
        else
        {
            _banishButtons.Add(banish);
        }

        var buttons = new HBoxContainer { Alignment = AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore };
        buttons.AddThemeConstantOverride("separation", 12);
        buttons.AddChild(reroll);
        buttons.AddChild(banish);
        column.AddChild(buttons);
        return column;
    }

    /// <summary>The colour of a card's kind, over the ink of its head; the words beside it say the same.</summary>
    public static Color KindColor(UpgradeOffer offer) => offer.Kind switch
    {
        UpgradeKind.Keystone => offer.KeystoneTier == KeystoneTier.Great ? UiTheme.RarityColor(Items.Rarity.Rare) : Ink.Bone.Light,
        UpgradeKind.NewSkill or UpgradeKind.SkillLevel => UiTheme.DamageFire,
        UpgradeKind.Support => UiTheme.GoodInk,
        _ => offer.Rarity switch
        {
            UpgradeRarity.Rare => UiTheme.RarityColor(Items.Rarity.Rare),
            UpgradeRarity.Magic => UiTheme.RarityColor(Items.Rarity.Magic),
            _ => Ink.White,
        },
    };

    private Control BuildCard(UpgradeOffer offer, int key, float width)
    {
        var card = new PaperCard(new Vector2(width, 240f), 30 + key);
        card.Pressed += () =>
        {
            if (Armed)
            {
                Choose(offer);
            }
        };

        TextureRect icon = UiTheme.PixelIcon(offer.Icon, 64f);
        icon.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        card.Head.AddChild(icon);
        card.OnInk(offer.Subtitle, KindColor(offer));
        card.Head.AddChild(UiTheme.KeyCap(key.ToString()));
        card.Line(offer.Title, UiTheme.Letter.Lead);
        card.Line(offer.Description);
        return card;
    }

    private void Choose(UpgradeOffer offer)
    {
        if (_offers.Count == 0)
        {
            return;
        }

        _offers.Clear();
        Chosen?.Invoke(offer);
    }

    /// <summary>Picks the card at <paramref name="index"/> as if clicked (tools, tests).</summary>
    public void ChooseIndex(int index)
    {
        if (index >= 0 && index < _offers.Count)
        {
            Choose(_offers[index]);
        }
    }

    public int OfferCount => _offers.Count;
}
