#nullable enable
using System.Collections.Generic;
using System.Linq;
using Godot;
using ArpgGame.Characters;
using ArpgGame.Core;
using ArpgGame.Items;

namespace ArpgGame.UI;

/// <summary>
/// The hideout merchant — docs/design/crafting.md -> "Merchant". Right-click an
/// item in your inventory to sell it for gold; everything sold this visit can be
/// bought back for the same price until the panel closes (a misclick never costs
/// a good item). The merchant also sells the common crafting shards. (Skill gems moved to
/// Escaldón on 2026-11-01: docs/design/skills.md -> "Escaldón sells the skills".)
/// </summary>
public partial class MerchantPanel : ModalPanel
{
    public Player Player { get; set; } = null!;

    protected override string Title => "Odran the Trader";

    public override string? StationUid => "merchant";

    protected override Vector2 FrameSize => new(1000f, 0f);

    private Control _inventoryHolder = null!;
    private Control _buybackHolder = null!;
    private VBoxContainer _wares = null!;
    private Label _gold = null!;
    private Label _message = null!;
    private Inventory _buyback = null!;
    private readonly Dictionary<EquipmentItem, long> _soldFor = new();

    public Inventory Buyback => _buyback;

    protected override void Build(VBoxContainer body)
    {
        _buyback = new Inventory { Columns = Inventory.Width, Rows = 2, Name = "Buyback" };
        AddChild(_buyback);

        const float gridWidth = Inventory.Width * InventoryGridControl.CellPx;
        HBoxContainer columns = UiTheme.HBox(body, 48);
        VBoxContainer left = UiTheme.VBox(columns, 8);
        UiTheme.Caption(left, "Your inventory", "Right-click to sell");
        _inventoryHolder = new Control { CustomMinimumSize = new Vector2(Inventory.Width, Inventory.Height) * InventoryGridControl.CellPx };
        left.AddChild(_inventoryHolder);
        UiTheme.Gap(left, 8f);
        UiTheme.Caption(left, "Sold this visit", "Right-click to buy back");
        _buybackHolder = new Control { CustomMinimumSize = new Vector2(Inventory.Width, 2) * InventoryGridControl.CellPx };
        left.AddChild(_buybackHolder);
        UiTheme.Gap(left, 4f);
        _gold = UiTheme.Amount(left, "gold", 0);
        _message = UiTheme.Wrapped("", gridWidth, UiTheme.Tone.Dim);
        _message.CustomMinimumSize = new Vector2(gridWidth, 2f * UiTheme.LineHeight);
        left.AddChild(_message);

        VBoxContainer right = UiTheme.VBox(columns, 8);
        right.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        UiTheme.Caption(right, "Crafting shards", "You have");
        _wares = UiTheme.VBox(right, 16);
    }

    public override void Refresh()
    {
        ItemTooltipControl.Footer = FooterFor;

        ClearChildren(_inventoryHolder);
        _inventoryHolder.AddChild(new InventoryGridControl
        {
            InventoryNode = Player.Inventory,
            EquipmentNode = Player.Equipment,
            RightClickOverride = Sell,
        });
        ClearChildren(_buybackHolder);
        _buybackHolder.AddChild(new InventoryGridControl
        {
            InventoryNode = _buyback,
            EquipmentNode = Player.Equipment,
            RightClickOverride = BuyBack,
        });
        RefreshWares();
    }

    private void RefreshWares()
    {
        ClearChildren(_wares);
        foreach (CraftingCurrency orb in Crafting.Orbs.Where(o => o.BuyPrice > 0))
        {
            HBoxContainer row = UiTheme.HBox(_wares, 16);
            TextureRect picture = UiTheme.PixelIcon(ItemArt.ForCurrency(orb.Id), 32f);
            picture.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            row.AddChild(picture);
            VBoxContainer text = UiTheme.VBox(row, 0);
            text.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            text.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            text.AddChild(UiTheme.Label(orb.Name));
            text.AddChild(UiTheme.Wrapped(orb.Effect.TrimEnd('.'), 280f, UiTheme.Tone.Dim));
            CraftingCurrency bought = orb;
            InkButton buy = UiTheme.Button($"{orb.BuyPrice:N0} gold", () => Buy(bought), 112f);
            buy.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            buy.Disabled = Player.Wallet.GetBalance(Core.Profile.GoldId) < orb.BuyPrice;
            row.AddChild(buy);
            Label owned = UiTheme.Label($"{Player.Wallet.GetBalance(orb.Id):N0}", align: HorizontalAlignment.Right);
            owned.CustomMinimumSize = new Vector2(40f, 0f);
            owned.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            row.AddChild(owned);
        }

        _gold.Text = $"{Player.Wallet.GetBalance(Core.Profile.GoldId):N0}";
    }

    private string? FooterFor(EquipmentItem item) => _soldFor.TryGetValue(item, out long paid)
        ? $"Buy back for {paid:N0} gold"
        : Player.Inventory.Placements.ContainsKey(item) ? $"Sells for {Crafting.SellPrice(item):N0} gold" : null;

    public bool Sell(EquipmentItem item)
    {
        if (!Player.Inventory.Placements.ContainsKey(item))
        {
            return false;
        }

        // The buyback shelf keeps the latest sales; the oldest falls off when full.
        while (!_buyback.TryFindFirstFit(item, out _) && _soldFor.Count > 0)
        {
            EquipmentItem oldest = _soldFor.Keys.First();
            _soldFor.Remove(oldest);
            _buyback.Remove(oldest);
            Discard(oldest);
        }

        long price = Crafting.SellPrice(item);
        Player.Inventory.Remove(item);
        _buyback.TryAdd(item);
        _soldFor[item] = price;
        Player.Wallet.Add(Core.Profile.GoldId, price);
        _message.Text = $"Sold {item.Descriptor.DisplayName} for {price:N0} gold";
        Sfx.Play(this, "pickup", -4f);
        RefreshWares();
        GameEvents.Raise(GameEvents.ItemSold, (int)price);
        return true;
    }

    public bool BuyBack(EquipmentItem item)
    {
        if (!_soldFor.TryGetValue(item, out long price))
        {
            return false;
        }

        if (!Player.Inventory.TryFindFirstFit(item, out Vector2I at))
        {
            _message.Text = "Your inventory is full";
            return false;
        }

        if (!Player.Wallet.TrySpend(Core.Profile.GoldId, price))
        {
            _message.Text = $"Buying it back costs {price:N0} gold";
            return false;
        }

        _soldFor.Remove(item);
        _buyback.Remove(item);
        Player.Inventory.TryPlaceAt(item, at);
        _message.Text = $"Bought back {item.Descriptor.DisplayName}";
        Sfx.Play(this, "pickup", -4f);
        RefreshWares();
        return true;
    }

    public bool Buy(CraftingCurrency orb)
    {
        if (orb.BuyPrice <= 0 || !Player.Wallet.TrySpend(Core.Profile.GoldId, orb.BuyPrice))
        {
            return false;
        }

        Player.Wallet.Add(orb.Id, 1);
        _message.Text = $"Bought a {orb.Name}";
        Sfx.Play(this, "pickup", -4f);
        RefreshWares();
        return true;
    }

    private static void Discard(EquipmentItem item)
    {
        if (IsInstanceValid(item) && !item.IsInsideTree())
        {
            item.Free();
        }
    }

    protected override void OnClosed()
    {
        ItemTooltipControl.Footer = null;
        // Unclaimed buybacks are gone once you walk away, as in every ARPG.
        foreach (EquipmentItem sold in _soldFor.Keys)
        {
            _buyback.Remove(sold);
            Discard(sold);
        }

        _soldFor.Clear();
        Core.Profile.Get(this)?.CaptureFrom(Player);
    }
}
