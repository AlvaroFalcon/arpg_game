#nullable enable
using Godot;
using ArpgGame.Characters;
using ArpgGame.Core;
using ArpgGame.Items;
using ArpgGame.World;

namespace ArpgGame.UI;

/// <summary>
/// Arehucaz's cloth of wares — docs/design/endgame.md -> "Arehucaz". Left: the
/// dealer, his stock (five shard marks, lit while unsold) and when it comes back;
/// right: one row per tier the character has cleared, with the price and how many
/// they own. Purchases go straight to the character's shards.
/// </summary>
public partial class ShardVendorPanel : ModalPanel
{
    public Player Player { get; set; } = null!;

    /// <summary>The character to deal with; defaults to the profile's active one (tests set it).</summary>
    public CharacterData? Character { get; set; }

    protected override string Title => "Arehucaz";

    public override string? StationUid => "arehucaz";

    protected override Vector2 FrameSize => new(900f, 0f);

    private const float LeftWidth = 304f;

    private HBoxContainer _stock = null!;
    private Label _stockTitle = null!;
    private Label _restockInfo = null!;
    private Button _restock = null!;
    private VBoxContainer _rows = null!;
    private Label _gold = null!;
    private Label _message = null!;

    private CharacterData? Dealer => Character ?? Profile.Get(this)?.Active;

    protected override void Build(VBoxContainer body)
    {
        HBoxContainer columns = UiTheme.HBox(body, 40);
        VBoxContainer left = UiTheme.VBox(columns, 8);
        left.CustomMinimumSize = new Vector2(LeftWidth, 0f);
        HBoxContainer him = UiTheme.HBox(left, 20);
        him.AddChild(UiTheme.Portrait("arehucaz", 128f));
        PanelContainer said = UiTheme.Sheet(him, out VBoxContainer words, 12f, 0, 5);
        said.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        said.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        words.AddChild(UiTheme.Wrapped("\"Shards, for those who have already walked through. Never more than I have.\"", 128f));
        UiTheme.Gap(left, 8f);
        _stockTitle = UiTheme.Caption(left, "On the cloth");
        _stock = UiTheme.HBox(left, 8);
        _restockInfo = UiTheme.Wrapped("", LeftWidth, UiTheme.Tone.Dim);
        left.AddChild(_restockInfo);
        UiTheme.Gap(left, 4f);
        _restock = UiTheme.Button($"Restock now for {ShardVendor.RestockGold:N0} gold", Restock, LeftWidth);
        left.AddChild(_restock);

        VBoxContainer right = UiTheme.VBox(columns, 8);
        right.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        UiTheme.Caption(right, "Mirror Shards");
        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(0f, 368f), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        right.AddChild(scroll);
        _rows = UiTheme.VBox(scroll, 8);
        _rows.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;

        HBoxContainer foot = UiTheme.HBox(body, 40);
        _gold = UiTheme.Amount(foot, "gold", 0);
        _gold.GetParent<Control>().CustomMinimumSize = new Vector2(LeftWidth, 0f);
        _message = UiTheme.Label("");
        foot.AddChild(_message);
    }

    public override void Refresh()
    {
        CharacterData? c = Dealer;
        if (c is null)
        {
            return;
        }

        if (ShardVendor.Update(c))
        {
            _message.Text = "New shards glint on the cloth";
        }

        ClearChildren(_stock);
        for (int i = 0; i < ShardVendor.StockSize; i++)
        {
            TextureRect mark = UiTheme.PixelIcon(ItemArt.ForShard(10), 30f);
            // An empty place on the cloth is a shadow of a shard.
            mark.SelfModulate = i < c.ShardVendorStock ? Colors.White : new Color(0f, 0f, 0f, 0.55f);
            _stock.AddChild(mark);
        }

        int until = ShardVendor.ClearsUntilRestock(c);
        _stockTitle.Text = $"On the cloth, {c.ShardVendorStock} of {ShardVendor.StockSize}";
        _restockInfo.Text = c.ShardVendorStock >= ShardVendor.StockSize
            ? $"Once it is bare he restocks after you clear {ShardVendor.RestockClears} realities"
            : $"He restocks after {until} more cleared {(until == 1 ? "reality" : "realities")}, or now for a price";
        long gold = Player.Wallet.GetBalance(Profile.GoldId);
        _restock.Disabled = c.ShardVendorStock >= ShardVendor.StockSize || gold < ShardVendor.RestockGold;
        _gold.Text = $"{gold:N0}";

        ClearChildren(_rows);
        int max = ShardVendor.MaxTier(c);
        if (max < 2)
        {
            _rows.AddChild(UiTheme.Wrapped("\"Come back when you have cleared a reality beyond the first tier.\"\n\nTier 1 is always free at the Mirror.", 480f, UiTheme.Tone.Dim));
            return;
        }

        for (int tier = max; tier >= 2; tier--)
        {
            _rows.AddChild(TierRow(c, tier));
        }
    }

    private Control TierRow(CharacterData c, int tier)
    {
        HBoxContainer line = UiTheme.HBox(_rows, 12);
        _rows.RemoveChild(line);
        line.CustomMinimumSize = new Vector2(0f, 44f);
        TextureRect picture = UiTheme.PixelIcon(ItemArt.ForShard(tier), 32f);
        picture.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        line.AddChild(picture);
        VBoxContainer text = UiTheme.VBox(line, 0);
        text.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        text.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        text.AddChild(UiTheme.Label($"Tier {tier}"));
        text.AddChild(UiTheme.Label($"Monster level {RealityTiers.MonsterLevel(tier)}  ·  you have {c.ShardCount(tier)}", UiTheme.Letter.Text, UiTheme.Tone.Dim));
        int t = tier;
        InkButton buy = UiTheme.Button($"{ShardVendor.Price(tier):N0} gold", () => Buy(t), 128f);
        buy.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        string? why = ShardVendor.CannotBuy(c, Player.Wallet, tier);
        buy.Disabled = why is not null;
        UiTheme.InstantTooltip(buy, () => why is null ? "" : "Can't buy yet\n" + why);
        line.AddChild(buy);
        UiTheme.Gap(line, 4f);
        return line;
    }

    public bool Buy(int tier)
    {
        if (Dealer is not { } c)
        {
            return false;
        }

        bool ok = ShardVendor.TryBuy(c, Player.Wallet, tier, out string message);
        _message.Text = message;
        if (ok)
        {
            Sfx.Play(this, "pickup");
            Save();
            GameEvents.Raise(GameEvents.ShardBought, tier);
        }

        Refresh();
        return ok;
    }

    private void Restock()
    {
        if (Dealer is not { } c)
        {
            return;
        }

        bool ok = ShardVendor.TryRestock(c, Player.Wallet, out string message);
        _message.Text = message;
        if (ok)
        {
            Sfx.Play(this, "levelup", -6f);
            Save();
        }

        Refresh();
    }

    /// <summary>Gold lives in the wallet; capture it into the character and save.</summary>
    private void Save() => Profile.Get(this)?.CaptureFrom(Player);
}
