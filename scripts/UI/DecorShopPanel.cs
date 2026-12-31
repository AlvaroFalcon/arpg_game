#nullable enable
using System.Linq;
using Godot;
using ArpgGame.Core;
using ArpgGame.World;

namespace ArpgGame.UI;

/// <summary>
/// Ysolde's Furnishings, in the hideout plaza — docs/design/hideout.md -> "Shop".
/// Sells floor tiles in packs and decorations for gold. What you buy goes into the
/// hideout's storage (shared by every character); you lay it out in edit mode (H).
/// </summary>
public partial class DecorShopPanel : ModalPanel
{
    public Player Player { get; set; } = null!;
    public HideoutData Data { get; set; } = null!;

    /// <summary>Set when shopping in a friend's town: whose town this is (purchases still go to your own storage).</summary>
    public string? HostName { get; set; }

    protected override string Title => "Ysolde's Furnishings";

    protected override Vector2 FrameSize => new(1000f, 600f);

    private VBoxContainer _floors = null!;
    private VBoxContainer _decor = null!;
    private Label _gold = null!;

    protected override void Build(VBoxContainer body)
    {
        body.AddChild(UiTheme.Wrapped(HostName is { } host
            ? $"You're in {host}'s town. Everything you buy is delivered to your own town's storage, for your whole account."
            : "Everything you buy is stored for your whole account. Press H in the hideout to pave floors and place decorations.", 920f, UiTheme.Tone.Dim));
        HBoxContainer columns = UiTheme.HBox(body, 40);
        columns.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        _floors = Column(columns, "Floor tiles", $"Packs of {HideoutCatalog.FloorPack}");
        _decor = Column(columns, "Decorations", "");
        _gold = UiTheme.Amount(body, "gold", 0);
    }

    private static VBoxContainer Column(HBoxContainer parent, string title, string hint)
    {
        VBoxContainer column = UiTheme.VBox(parent, 8);
        column.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        UiTheme.Caption(column, title, hint);
        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(440f, 400f), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        column.AddChild(scroll);
        VBoxContainer list = UiTheme.VBox(scroll, 8);
        list.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        return list;
    }

    public override void Refresh()
    {
        long gold = Player.Wallet.GetBalance(Profile.GoldId);
        ClearChildren(_floors);
        foreach (FloorStyle style in HideoutCatalog.FloorsForSale)
        {
            FloorStyle s = style;
            Row(_floors, HideoutCatalog.TilePicture(style), style.Name, $"{Data.StockOf(style.Id)} in storage, {Data.Floors.Values.Count(v => v == style.Id)} laid", style.PackPrice, gold, () => BuyFloor(s));
        }

        ClearChildren(_decor);
        foreach (PropDef def in HideoutCatalog.Decorations.Where(d => d.Price > 0))
        {
            PropDef d = def;
            Row(_decor, Items.ItemArt.ForProp(def.Sprite), def.Name, $"{Data.StockOf(def.Id)} in storage, {Data.Props.Count(p => p.Kind == def.Id)} placed", def.Price, gold, () => BuyDecor(d));
        }

        _gold.Text = $"{gold:N0}";
    }

    private static void Row(VBoxContainer list, Texture2D? picture, string name, string detail, long price, long gold, System.Action buy)
    {
        HBoxContainer row = UiTheme.HBox(list, 16);
        row.CustomMinimumSize = new Vector2(0f, 44f);
        TextureRect icon = UiTheme.PixelIcon(picture, 40f);
        icon.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        row.AddChild(icon);
        VBoxContainer text = UiTheme.VBox(row, 0);
        text.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        text.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        text.AddChild(UiTheme.Label(name));
        text.AddChild(UiTheme.Label(detail, UiTheme.Letter.Text, UiTheme.Tone.Dim));
        InkButton pay = UiTheme.Button($"{price:N0} gold", buy, 112f);
        pay.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        pay.Disabled = gold < price;
        row.AddChild(pay);
        UiTheme.Gap(row, 4f);
    }

    public bool BuyFloor(FloorStyle style)
    {
        if (style.PackPrice <= 0 || !Player.Wallet.TrySpend(Profile.GoldId, style.PackPrice))
        {
            return false;
        }

        Data.AddStock(style.Id, HideoutCatalog.FloorPack);
        Sfx.Play(this, "pickup", -4f);
        Refresh();
        return true;
    }

    public bool BuyDecor(PropDef def)
    {
        if (def.Station || def.Price <= 0 || !Player.Wallet.TrySpend(Profile.GoldId, def.Price))
        {
            return false;
        }

        Data.AddStock(def.Id, 1);
        Sfx.Play(this, "pickup", -4f);
        Refresh();
        return true;
    }

    protected override void OnClosed()
    {
        if (Profile.Get(this) is { } profile)
        {
            profile.Hideout = Data;
            profile.CaptureFrom(Player);
        }
    }
}
