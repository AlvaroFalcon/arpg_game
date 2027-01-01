#nullable enable
using System.Collections.Generic;
using System.Linq;
using Godot;
using ArpgGame.Core;
using ArpgGame.Items;

namespace ArpgGame.UI;

/// <summary>
/// The Crafting tab of the inventory (I) — docs/design/crafting.md -> "Using orbs".
/// Lists the account's orbs and dust; click an orb to pick it up, then left-click an
/// item in the grid below to use it (Shift keeps it in hand, right-click or Esc puts
/// it away). The Artificer's Seal works the same way: pick it up, click an item,
/// then choose which modifier to protect from the next orb.
/// </summary>
public partial class CraftingBoard : Control
{
    public const float WidthPx = 384f;
    public const float HeightPx = 300f;

    public Player Player { get; set; } = null!;
    public InventoryGridControl Grid { get; set; } = null!;

    public CraftingCurrency? Armed { get; private set; }
    public bool SealArmed { get; private set; }
    public bool Holding => Armed is not null || SealArmed;
    public string LastMessage => _message.Text;

    private readonly RandomNumberGenerator _rng = new();
    private readonly List<(CraftingCurrency Orb, InkButton Button)> _orbButtons = new();
    private readonly Dictionary<string, Label> _counts = new();
    private InkButton _sealButton = null!;
    private Label _message = null!;
    private HBoxContainer _cursor = null!;
    private TextureRect _cursorIcon = null!;
    private Label _cursorText = null!;
    private PanelContainer _chooser = null!;
    private VBoxContainer _chooserBody = null!;
    private bool _active;

    public override void _Ready()
    {
        _rng.Randomize();
        CustomMinimumSize = new Vector2(WidthPx, HeightPx);
        Size = CustomMinimumSize;
        VBoxContainer column = UiTheme.VBox(this, 8);
        column.Size = CustomMinimumSize;

        var grid = new GridContainer { Columns = 3 };
        grid.AddThemeConstantOverride("h_separation", 0);
        grid.AddThemeConstantOverride("v_separation", 2);
        column.AddChild(grid);
        foreach (CraftingCurrency orb in Crafting.Orbs)
        {
            CraftingCurrency picked = orb;
            InkButton b = UiTheme.Row("", () => Arm(picked), 46f);
            // A third of the board each, whatever its name measures: a long one must not push the board off the screen.
            b.CustomMinimumSize = new Vector2(WidthPx / 3f, 46f);
            b.ClipText = true;
            b.AddThemeConstantOverride("h_separation", 4);
            b.Icon = ItemArt.Fit(ItemArt.ForCurrency(orb.Id), 32);
            UiTheme.InstantTooltip(b, tip => OrbTooltip(tip, picked));
            grid.AddChild(b);
            _orbButtons.Add((orb, b));
        }

        _sealButton = UiTheme.Row("Artificer's Seal", ArmSeal, 40f);
        _sealButton.Note = "protects one modifier";
        _sealButton.CustomMinimumSize = new Vector2(WidthPx, 40f);
        _sealButton.Icon = ItemArt.Fit(ItemArt.ForCurrency("artificer_seal"), 24);
        UiTheme.InstantTooltip(_sealButton, tip =>
        {
            tip.Begin("Artificer's Seal", UiTheme.RarityColor(Rarity.Rare));
            tip.AddLine("Protects one modifier of an item from the next orb. Each seal on the same item costs more: 40 gold, doubling, plus dust.", Ink.White);
            tip.AddLine(HowToUse, Ink.Quiet);
        });
        column.AddChild(_sealButton);

        // Dust and gold: a picture and a count each. They belong to all the player's characters, like the orbs.
        HBoxContainer dustRow = UiTheme.HBox(column, 20);
        foreach (string id in Crafting.Dusts.Select(d => d.Id).Append("gold"))
        {
            Label count = UiTheme.Amount(dustRow, id, 0, 16f);
            string dustId = id;
            UiTheme.InstantTooltip(count.GetParent<Control>(), tip => DustTooltip(tip, dustId));
            _counts[id] = count;
        }

        _message = UiTheme.Wrapped(Hint, WidthPx, UiTheme.Tone.Dim);
        column.AddChild(_message);

        _chooser = new PanelContainer { Visible = false, Position = new Vector2(-12f, -8f), CustomMinimumSize = new Vector2(WidthPx + 24f, 0f), Theme = UiTheme.PaperTheme };
        _chooser.AddThemeStyleboxOverride("panel", UiTheme.PaperBox(20f, 9));
        AddChild(_chooser);
        _chooserBody = UiTheme.VBox(_chooser, 4);

        // What is in hand goes with the pointer.
        _cursor = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore, TopLevel = true, ZIndex = 50 };
        AddChild(_cursor);
        _cursorIcon = UiTheme.PixelIcon(null, 32f);
        _cursor.AddChild(_cursorIcon);
        _cursorText = UiTheme.OverWorld(UiTheme.Label(""));
        _cursor.AddChild(_cursorText);
        Refresh();
    }

    private const string Hint = "Click an orb, then click an item. Orbs and dust are shared by all your characters.";
    private const string HowToUse = "Click to pick it up, then click an item. Shift keeps it in hand, right-click puts it away.";

    /// <summary>Title, effect, how many you have (and where to get more), how to use it.</summary>
    private void OrbTooltip(HoverTooltip tip, CraftingCurrency orb)
    {
        long n = Player?.Wallet?.GetBalance(orb.Id) ?? 0;
        tip.Begin(orb.Name, orb.Color);
        tip.AddLine(orb.Effect, Ink.White);
        if (n > 0)
        {
            tip.AddLine($"You have {n:N0}", Ink.Quiet);
        }
        else
        {
            string none = "You have none. Orbs drop in realities and the Survival Rift";
            tip.AddLine(orb.BuyPrice > 0 ? $"{none}. Odran sells it for {orb.BuyPrice:N0} gold" : none, Ink.Quiet);
        }

        tip.AddLine(HowToUse, Ink.Quiet);
    }

    private void DustTooltip(HoverTooltip tip, string id)
    {
        if (id == "gold")
        {
            tip.Begin("Gold", Ink.White);
            tip.AddLine("Sold items and rewards pay it. Odran, Ysolde and the Artificer take it.", Ink.White);
            return;
        }

        CraftingCurrency? dust = Crafting.Find(id);
        tip.Begin(dust?.Name ?? id, dust?.Color ?? Ink.White);
        if (dust is not null)
        {
            tip.AddLine(dust.Effect, Ink.White);
        }
    }

    /// <summary>The button of one orb (tests, tooltips).</summary>
    public Button? OrbButton(string id) => _orbButtons.FirstOrDefault(o => o.Orb.Id == id).Button;

    public Button SealButton => _sealButton;

    /// <summary>Takes over the grid's clicks while the tab is shown.</summary>
    public void Activate()
    {
        _active = true;
        Visible = true;
        Grid.LeftClickOverride = OnLeftClick;
        Grid.RightClickOverride = _ => { Disarm(); return true; };
        Grid.RightClickEmpty = Disarm;
        Grid.Tint = TintFor;
        ItemTooltipControl.Footer = FooterFor;
        Refresh();
    }

    public void Deactivate()
    {
        _active = false;
        Disarm();
        Visible = false;
        Grid.LeftClickOverride = null;
        Grid.RightClickOverride = null;
        Grid.RightClickEmpty = null;
        Grid.Tint = null;
        if (ItemTooltipControl.Footer == FooterFor)
        {
            ItemTooltipControl.Footer = null;
        }
    }

    public void Refresh()
    {
        // The player's wallet only exists once the player itself is ready.
        if (_message is null || Player?.Wallet is null)
        {
            return;
        }

        foreach ((CraftingCurrency orb, InkButton b) in _orbButtons)
        {
            long n = Player.Wallet.GetBalance(orb.Id);
            b.Text = $"{orb.Name.Replace(" Shard", "").Replace(" Orb", "")}\n{n:N0}";
            b.Disabled = n <= 0;
            b.Chosen = Armed == orb;
        }

        _sealButton.Chosen = SealArmed;
        foreach ((string id, Label count) in _counts)
        {
            count.Text = Player.Wallet.GetBalance(id == "gold" ? Profile.GoldId : id).ToString("N0");
        }
    }

    public void Arm(CraftingCurrency orb)
    {
        if (Player.Wallet.GetBalance(orb.Id) <= 0)
        {
            return;
        }

        CloseChooser();
        Armed = orb;
        SealArmed = false;
        Say($"{orb.Name} in hand. {orb.Effect}");
        Refresh();
    }

    public void ArmSeal()
    {
        CloseChooser();
        Armed = null;
        SealArmed = true;
        Say("Seal in hand. Click an item, then choose the modifier to protect. Each seal on the same item costs more.");
        Refresh();
    }

    public void Disarm()
    {
        if (!Holding && !_chooser.Visible)
        {
            return;
        }

        Armed = null;
        SealArmed = false;
        CloseChooser();
        Say(Hint, UiTheme.Tone.Dim);
        Refresh();
    }

    private bool OnLeftClick(EquipmentItem item)
    {
        if (SealArmed)
        {
            OpenChooser(item);
            return true;
        }

        return ApplyArmed(item);
    }

    /// <summary>Uses the orb in hand on <paramref name="item"/> (a left-click).</summary>
    public bool ApplyArmed(EquipmentItem item)
    {
        if (Armed is not { } orb)
        {
            return false;
        }

        if (Crafting.CannotApply(orb, item) is { } reason)
        {
            Say(reason, UiTheme.Tone.Bad);
            return true;
        }

        if (!Player.Wallet.TrySpend(orb.Id, 1) || !Crafting.Apply(orb, item, _rng, out string message))
        {
            return true;
        }

        Sfx.Play(this, "levelup", -10f);
        Say(message, UiTheme.Tone.Good);
        if (!Input.IsKeyPressed(Key.Shift) || Player.Wallet.GetBalance(orb.Id) <= 0)
        {
            Armed = null;
        }

        Refresh();
        return true;
    }

    private void OpenChooser(EquipmentItem item)
    {
        foreach (Node child in _chooserBody.GetChildren())
        {
            child.QueueFree();
        }

        if (Crafting.CannotSeal(item) is { } reason)
        {
            Say(reason, UiTheme.Tone.Bad);
            return;
        }

        (long gold, CraftingCurrency dust, int amount) = Crafting.SealCost(item);
        _chooserBody.AddChild(UiTheme.Wrapped($"Seal which modifier of {item.Descriptor.DisplayName}?", WidthPx - 16f));
        _chooserBody.AddChild(UiTheme.Label($"Costs {gold:N0} gold and {amount} {dust.Name}. Seals on this item so far: {item.SealCount}", UiTheme.Letter.Text, UiTheme.Tone.Dim));
        for (int i = 0; i < item.RolledAffixes.Count; i++)
        {
            int index = i;
            AffixRoller.RolledAffix affix = item.RolledAffixes[i];
            InkButton b = UiTheme.Row(ItemTooltipText.AffixLine(affix), () => SealChosen(item, index));
            b.Note = affix.Sealed ? "sealed" : "";
            _chooserBody.AddChild(b);
        }

        UiTheme.Gap(_chooserBody, 4f);
        _chooserBody.AddChild(UiTheme.Button("Cancel", Disarm, 112f));
        _chooser.Visible = true;
    }

    private void SealChosen(EquipmentItem item, int index)
    {
        bool ok = Crafting.Seal(item, index, Player.Wallet, out string message);
        Say(message, ok ? UiTheme.Tone.Good : UiTheme.Tone.Bad);
        if (ok)
        {
            Sfx.Play(this, "levelup", -10f);
            SealArmed = false;
            CloseChooser();
        }

        Refresh();
    }

    /// <summary>For tests: seal modifier <paramref name="index"/> of an item.</summary>
    public bool SealForTest(EquipmentItem item, int index)
    {
        ArmSeal();
        OpenChooser(item);
        SealChosen(item, index);
        return item.RolledAffixes[index].Sealed;
    }

    private void CloseChooser()
    {
        if (_chooser is not null)
        {
            _chooser.Visible = false;
        }
    }

    private void Say(string text, UiTheme.Tone tone = UiTheme.Tone.Normal)
    {
        _message.Text = text;
        UiTheme.SetTone(_message, tone);
    }

    /// <summary>What the orb in hand can't touch goes dark.</summary>
    private Color? TintFor(EquipmentItem item)
    {
        bool dark = SealArmed ? Crafting.CannotSeal(item) is not null : Armed is { } orb && Crafting.CannotApply(orb, item) is not null;
        return dark ? Ink.Black with { A = 0.72f } : null;
    }

    private string? FooterFor(EquipmentItem item)
    {
        if (!_active)
        {
            return null;
        }

        if (SealArmed)
        {
            if (Crafting.CannotSeal(item) is { } why)
            {
                return $"[color=#{ItemTooltipText.Worse}]{why}[/color]";
            }

            (long gold, CraftingCurrency dust, int amount) = Crafting.SealCost(item);
            return $"Seal for {gold:N0} gold and {amount} {dust.Name}";
        }

        if (Armed is { } orb)
        {
            return Crafting.CannotApply(orb, item) is { } reason
                ? $"[color=#{ItemTooltipText.Worse}]{reason}[/color]"
                : $"{orb.Name}: {orb.Effect}";
        }

        return null;
    }

    public override void _Process(double delta)
    {
        _cursor.Visible = _active && IsVisibleInTree() && Holding;
        if (_cursor.Visible)
        {
            _cursorIcon.Texture = ItemArt.ForCurrency(Armed?.Id ?? "artificer_seal");
            _cursorText.Text = Armed is { } a ? $"{Player.Wallet.GetBalance(a.Id):N0}" : "";
            _cursor.GlobalPosition = GetGlobalMousePosition() + new Vector2(14f, 4f);
        }

        if (_active && IsVisibleInTree())
        {
            Grid.QueueRedraw();
        }
    }
}
