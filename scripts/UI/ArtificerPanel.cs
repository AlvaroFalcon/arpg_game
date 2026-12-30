#nullable enable
using System.Collections.Generic;
using System.Linq;
using Godot;
using ArpgGame.Core;
using ArpgGame.Items;

namespace ArpgGame.UI;

/// <summary>
/// The Artificer's bench in the smithy — docs/design/crafting.md. Two tabs (orbs
/// themselves are used from the inventory's Crafting tab):
/// <list type="bullet">
/// <item><b>Disenchant</b>: right-click an item to break it into dust of its rarity.</item>
/// <item><b>Forge</b>: choose a base and a modifier, then spend dust to make a
/// new item that is guaranteed to carry it.</item>
/// </list>
/// </summary>
public partial class ArtificerPanel : ModalPanel
{
    public enum Tab
    {
        Disenchant,
        Forge,
    }

    public Player Player { get; set; } = null!;

    protected override string Title => "Artificer's Bench";

    public override string? StationUid => "forge";

    protected override Vector2 FrameSize => new(960f, 580f);

    public Tab Current { get; private set; } = Tab.Disenchant;

    public string LastMessage => _message.Text;

    private readonly RandomNumberGenerator _rng = new();
    private HBoxContainer _tabs = null!;
    private HBoxContainer _content = null!;
    private Label _message = null!;
    private InventoryGridControl? _grid;
    private VBoxContainer? _dustList;

    // Forge selections.
    private BaseItemDefinition? _forgeBase;
    private AffixDefinition? _forgeAffix;
    private VBoxContainer? _grades;

    protected override void Build(VBoxContainer body)
    {
        _rng.Randomize();
        _tabs = UiTheme.HBox(body, 12);
        _content = UiTheme.HBox(body, 48);
        _content.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        _message = UiTheme.Label("");
        body.AddChild(_message);
    }

    public override void Refresh()
    {
        ItemTooltipControl.Footer = FooterFor;
        ClearChildren(_tabs);
        foreach (Tab tab in System.Enum.GetValues<Tab>())
        {
            Tab t = tab;
            InkButton b = UiTheme.Tab(tab.ToString(), () => Show(t));
            b.Chosen = tab == Current;

            _tabs.AddChild(b);
        }

        ClearChildren(_content);
        _dustList = null;
        _grades = null;
        switch (Current)
        {
            case Tab.Disenchant:
                BuildDisenchant();
                break;
            case Tab.Forge:
                BuildForge();
                break;
        }
    }

    public void Show(Tab tab)
    {
        Current = tab;
        _message.Text = "";
        Refresh();
    }

    private VBoxContainer InventoryColumn(string heading)
    {
        VBoxContainer left = UiTheme.VBox(_content, 12);
        left.AddChild(UiTheme.Label(heading));
        var holder = new Control { CustomMinimumSize = new Vector2(Inventory.Width, Inventory.Height) * InventoryGridControl.CellPx };
        left.AddChild(holder);
        _grid = new InventoryGridControl { InventoryNode = Player.Inventory, EquipmentNode = Player.Equipment };
        holder.AddChild(_grid);
        return left;
    }

    private void Say(string text, UiTheme.Tone tone = UiTheme.Tone.Good)
    {
        _message.Text = text;
        UiTheme.SetTone(_message, tone);
    }

    // --- disenchant ------------------------------------------------------------------

    private void BuildDisenchant()
    {
        VBoxContainer left = InventoryColumn("Right-click an item to disenchant it");
        _grid!.RightClickOverride = Disenchant;
        Label how = UiTheme.Wrapped("Every item breaks down into the dust of its rarity: grey from common, azure from magic, gilded from rare, prismatic from majestic and set items. Dust pays for forging.", Inventory.Width * InventoryGridControl.CellPx, UiTheme.Tone.Dim);
        left.AddChild(how);
        UiTheme.Sheet(_content, out VBoxContainer right).SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
        right.CustomMinimumSize = new Vector2(280f, 0f);
        right.AddChild(UiTheme.Label("Dust", UiTheme.Letter.Lead));
        _dustList = UiTheme.VBox(right, 4);
        UpdateDust();
    }

    private void UpdateDust()
    {
        if (_dustList is null)
        {
            return;
        }

        ClearChildren(_dustList);
        foreach (CraftingCurrency dust in Crafting.Dusts)
        {
            DustLine(dust.Id, dust.Name, Player.Wallet.GetBalance(dust.Id));
        }

        DustLine("gold", "Gold", Player.Wallet.GetBalance(Core.Profile.GoldId));
    }

    private void DustLine(string id, string name, long amount)
    {
        HBoxContainer line = UiTheme.HBox(_dustList!, 12);
        line.AddChild(UiTheme.PixelIcon(ItemArt.ForCurrency(id), 24f));
        Label what = UiTheme.Label(name);
        what.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        what.CustomMinimumSize = new Vector2(140f, 0f);
        line.AddChild(what);
        line.AddChild(UiTheme.Label($"{amount:N0}", align: HorizontalAlignment.Right));
    }

    public bool Disenchant(EquipmentItem item)
    {
        if (!Player.Inventory.Placements.ContainsKey(item))
        {
            return false;
        }

        (CraftingCurrency dust, int amount) = Crafting.DisenchantYield(item);
        Player.Inventory.Remove(item);
        Player.Wallet.Add(dust.Id, amount);
        Say($"{item.Descriptor.DisplayName} → {amount} {dust.Name}");
        Sfx.Play(this, "hit", -6f);
        string rarity = item.Rarity.ToString();
        if (!item.IsInsideTree())
        {
            item.Free();
        }

        UpdateDust();
        GameEvents.Raise(GameEvents.Disenchanted, amount, rarity);
        return true;
    }

    // --- forge -----------------------------------------------------------------------

    public int ForgeItemLevel => Crafting.ForgeItemLevel(Core.Profile.Get(this)?.Active.HighestTierCleared ?? 1);

    private void BuildForge()
    {
        int ilvl = ForgeItemLevel;
        VBoxContainer left = UiTheme.VBox(_content, 8);
        left.CustomMinimumSize = new Vector2(380f, 0f);
        left.AddChild(UiTheme.Label("Base"));
        OptionButton bases = UiTheme.Options(System.Array.Empty<string>(), 0, null);
        List<BaseItemDefinition> all = ItemFactory.Bases.OrderBy(b => b.ItemClass).ThenBy(b => b.DisplayName).ToList();
        _forgeBase ??= all.FirstOrDefault();
        for (int i = 0; i < all.Count; i++)
        {
            if (ItemArt.Fit(ItemArt.ForBase(all[i].Id), 32) is { } icon)
            {
                bases.AddIconItem(icon, BaseName(all[i]), i);
            }
            else
            {
                bases.AddItem(BaseName(all[i]), i);
            }

            if (all[i] == _forgeBase)
            {
                bases.Selected = i;
            }
        }

        bases.ItemSelected += index =>
        {
            _forgeBase = all[(int)index];
            _forgeAffix = null;
            Refresh();
        };
        left.AddChild(bases);

        left.AddChild(UiTheme.Label("Modifier it will carry"));
        OptionButton affixes = UiTheme.Options(System.Array.Empty<string>(), 0, null);
        List<AffixDefinition> options = _forgeBase is null ? new() : Crafting.ForgeableAffixes(_forgeBase, ilvl);
        if (_forgeAffix is null || !options.Contains(_forgeAffix))
        {
            _forgeAffix = options.FirstOrDefault();
        }

        for (int i = 0; i < options.Count; i++)
        {
            affixes.AddItem($"{SpacedStat(options[i])}, {options[i].Pool.ToString().ToLowerInvariant()} ", i);
            if (options[i] == _forgeAffix)
            {
                affixes.Selected = i;
            }
        }

        affixes.ItemSelected += index =>
        {
            _forgeAffix = options[(int)index];
            Refresh();
        };
        affixes.Disabled = options.Count == 0;
        left.AddChild(affixes);

        Label level = UiTheme.Label($"Forged items are item level {ilvl}. Clear higher reality tiers to forge better tiers.", UiTheme.Letter.Text, UiTheme.Tone.Dim);
        level.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        left.AddChild(level);

        UiTheme.Gap(left, 4f);
        _dustList = UiTheme.VBox(left, 4);
        UpdateDust();

        VBoxContainer right = UiTheme.VBox(_content, 8);
        right.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _grades = UiTheme.VBox(right, 4);
        BuildGrades(ilvl);
    }

    private void BuildGrades(int ilvl)
    {
        if (_grades is null)
        {
            return;
        }

        ClearChildren(_grades);
        foreach (Crafting.ForgeGrade grade in Crafting.Grades)
        {
            bool affordable = Crafting.CanAfford(Player.Wallet, grade);
            if (_grades.GetChildCount() > 0)
            {
                UiTheme.Rule(_grades);
            }

            HBoxContainer row = UiTheme.HBox(_grades, 16);
            VBoxContainer text = UiTheme.VBox(row, 0);
            text.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            text.AddChild(UiTheme.Label(grade.Name, UiTheme.Letter.Lead, UiTheme.RarityColor(grade.Result)));
            text.AddChild(UiTheme.Label(grade.Summary, UiTheme.Letter.Text, UiTheme.Tone.Dim));
            if (_forgeAffix is { } affix)
            {
                int tier = Crafting.ForgeTier(affix, grade, ilvl);
                (float min, float max) = affix.ValueRangeForTier(tier);
                string values = grade.PerfectValue || Mathf.IsEqualApprox(min, max) ? ItemTooltipText.Number(max) : $"{ItemTooltipText.Number(min)}–{ItemTooltipText.Number(max)}";
                text.AddChild(UiTheme.Label($"+{values}{ItemTooltipText.Unit(affix.Type)} {ItemTooltipText.SpacedStatName(affix.Stat)}, tier {tier}"));
            }

            text.AddChild(UiTheme.Label(affordable ? Crafting.CostText(grade) : $"{Crafting.CostText(grade)}, not enough", UiTheme.Letter.Text, affordable ? UiTheme.Tone.Dim : UiTheme.Tone.Bad));
            Crafting.ForgeGrade chosen = grade;
            InkButton forge = UiTheme.Button("Forge", () => Forge(chosen), 112f);
            forge.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            forge.Disabled = _forgeBase is null || _forgeAffix is null || !affordable;
            row.AddChild(forge);
        }
    }

    public EquipmentItem? Forge(Crafting.ForgeGrade grade)
    {
        if (_forgeBase is not { } baseItem || _forgeAffix is not { } affix)
        {
            return null;
        }

        int ilvl = ForgeItemLevel;
        EquipmentItem item = Crafting.Forge(baseItem, affix, grade, ilvl, _rng);
        if (!Player.Inventory.TryFindFirstFit(item, out _))
        {
            item.Free();
            Say("Your inventory is full", UiTheme.Tone.Bad);
            return null;
        }

        if (!Crafting.TryPay(Player.Wallet, grade))
        {
            item.Free();
            Say("You can't afford that", UiTheme.Tone.Bad);
            return null;
        }

        Player.Inventory.TryAdd(item);
        Sfx.Play(this, "levelup", -6f);
        Say($"Forged {item.Descriptor.DisplayName}");
        UpdateDust();
        BuildGrades(ilvl);
        GameEvents.Raise(GameEvents.Forged, 0, grade.Result.ToString());
        return item;
    }

    /// <summary>For tests and captures: pick the forge's base and modifier.</summary>
    public void SelectForge(BaseItemDefinition baseItem, AffixDefinition affix)
    {
        _forgeBase = baseItem;
        _forgeAffix = affix;
        if (Current == Tab.Forge && IsOpen)
        {
            Refresh();
        }
    }

    private static string SpacedStat(AffixDefinition affix) => ItemTooltipText.SpacedStatName(affix.Stat).Capitalize1();

    private static string BaseName(BaseItemDefinition b) => $"{b.DisplayName}, {ItemTooltipText.Spaced(b.ItemClass.ToString())} ";

    // --- shared ----------------------------------------------------------------------

    private string? FooterFor(EquipmentItem item)
    {
        if (!Player.Inventory.Placements.ContainsKey(item))
        {
            return null;
        }

        switch (Current)
        {
            case Tab.Disenchant:
                (CraftingCurrency dust, int amount) = Crafting.DisenchantYield(item);
                return $"Disenchants into {amount} {dust.Name}";
            default:
                return null;
        }
    }

    protected override void OnClosed()
    {
        ItemTooltipControl.Footer = null;
        Core.Profile.Get(this)?.CaptureFrom(Player);
    }
}
