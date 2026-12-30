#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using ArpgGame.Characters;
using ArpgGame.Core;
using ArpgGame.Items;
using ArpgGame.World;

namespace ArpgGame.UI;

/// <summary>
/// The Mirror of Realities — docs/design/endgame.md -> "The Mirror". Pick a
/// shard tier (tier 1 is always free), optionally empower it for gold (rolls
/// one to three shard modifiers: harder, more loot), and step through. The
/// Survival Rift (the original survivor mode) is offered here too. The Jewels tab
/// holds the Mirror's jewel tree (docs/design/endgame.md -> "Mirror jewels").
/// </summary>
public partial class MirrorPanel : ModalPanel
{
    public Player Player { get; set; } = null!;

    /// <summary>Called with the scene to travel to (the hideout saves first).</summary>
    public Action<string>? Travel { get; set; }

    /// <summary>In a co-op party: the rift is proposed to everyone instead of travelled to
    /// (docs/design/multiplayer.md -> "Proposals").</summary>
    public Action<Net.RiftSpec>? Propose { get; set; }

    /// <summary>Whether this machine is in a party right now.</summary>
    public Func<bool>? InParty { get; set; }

    /// <summary>Opens the Survival Rift's entry panel (tier, Fear cards); null keeps the old direct entry.</summary>
    public Action? OpenRift { get; set; }

    private bool Party => InParty?.Invoke() == true && Propose is not null;

    protected override string Title => "Mirror of Realities";

    public override string? StationUid => "mirror";

    protected override Vector2 FrameSize => new(1080f, 640f);

    private InkButton _realitiesTab = null!;
    private InkButton _jewelsTab = null!;
    private VBoxContainer _realityPage = null!;
    private VBoxContainer _jewelPage = null!;
    private JewelTreeView _jewelView = null!;
    private Label _jewelSummary = null!;
    private VBoxContainer _jewelTotals = null!;
    private HoverTooltip _tooltip = null!;

    /// <summary>The Jewels tab is showing.</summary>
    public bool ShowingJewels { get; private set; }

    public JewelTreeView JewelView => _jewelView;

    private GridContainer _tiers = null!;
    private Label _tierTitle = null!;
    private VBoxContainer _tierFacts = null!;
    private Label _modsLabel = null!;
    private Label _modsReward = null!;
    private InkButton _empower = null!;
    private InkButton _open = null!;
    private Label _gold = null!;
    private int _selected = 1;
    private List<string> _mods = new();
    private readonly RandomNumberGenerator _rng = new();

    private CharacterData? Character => Profile.Get(this)?.Active;

    private long Gold => Player.Wallet.GetBalance(Profile.GoldId);

    protected override void Build(VBoxContainer outer)
    {
        _rng.Randomize();
        HBoxContainer tabs = UiTheme.HBox(outer, 12);
        _realitiesTab = UiTheme.Tab("Realities", () => ShowTab(false));
        _jewelsTab = UiTheme.Tab("Jewels", () => ShowTab(true));
        tabs.AddChild(_realitiesTab);
        tabs.AddChild(_jewelsTab);
        _realityPage = UiTheme.VBox(outer, 12);
        _realityPage.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        BuildJewelPage(outer);
        VBoxContainer body = _realityPage;
        HBoxContainer columns = UiTheme.HBox(body, 40);
        columns.SizeFlagsVertical = Control.SizeFlags.ExpandFill;

        VBoxContainer left = UiTheme.VBox(columns, 8);
        UiTheme.Caption(left, "Mirror Shards by tier", "You have");
        _tiers = new GridContainer { Columns = 4 };
        _tiers.AddThemeConstantOverride("h_separation", 4);
        _tiers.AddThemeConstantOverride("v_separation", 4);
        left.AddChild(_tiers);
        UiTheme.Gap(left, 4f);
        left.AddChild(UiTheme.Wrapped("Each shard opens one Altered Reality of its tier. Bosses drop shards of the same tier or higher.", 4f * TileWidth + 12f, UiTheme.Tone.Dim));

        VBoxContainer right = UiTheme.VBox(columns, 16);
        right.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        PanelContainer sheet = UiTheme.Sheet(right, out VBoxContainer page, 24f, 8, 31);
        sheet.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        _tierTitle = UiTheme.Label("", UiTheme.Letter.Head);
        page.AddChild(_tierTitle);
        HBoxContainer facts = UiTheme.HBox(page, 32);
        _tierFacts = UiTheme.VBox(facts, 4);
        _tierFacts.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        // The door itself, at twice its size.
        if (ItemArt.ForProp("props/mirror") is { } mirror)
        {
            facts.AddChild(new TextureRect
            {
                Texture = mirror, CustomMinimumSize = mirror.GetSize() * 2f, StretchMode = TextureRect.StretchModeEnum.Scale,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, MouseFilter = Control.MouseFilterEnum.Ignore,
            });
        }

        UiTheme.Rule(page);
        _modsLabel = UiTheme.Wrapped("", 0f);
        page.AddChild(_modsLabel);
        _modsReward = UiTheme.Wrapped("", 0f, UiTheme.Tone.Good);
        page.AddChild(_modsReward);

        HBoxContainer actions = UiTheme.HBox(right, 16);
        _open = UiTheme.PrimaryButton("Step through the Mirror", OpenReality, 232f);
        actions.AddChild(_open);
        _empower = UiTheme.Button("Empower", Empower, 200f);
        actions.AddChild(_empower);
        _gold = UiTheme.Amount(actions, "gold", 0);

        // The other door.
        UiTheme.Rule(body);
        HBoxContainer rift = UiTheme.HBox(body, 16);
        Label about = UiTheme.Label("Survival Rift, the endless arena: gear, gold and character experience", UiTheme.Letter.Text, UiTheme.Tone.Dim);
        about.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        about.VerticalAlignment = VerticalAlignment.Center;
        rift.AddChild(about);
        rift.AddChild(UiTheme.Button("Enter the Survival Rift", EnterRift, 232f));
        UiTheme.InstantTooltip(_open, () => Party && !Net.PartyRules.CoopRealities
            ? "Altered Realities with friends arrive in the next update. The Survival Rift already opens for the whole party."
            : "");
        ShowTab(false);
    }

    private const float TileWidth = 104f;

    private void BuildJewelPage(VBoxContainer outer)
    {
        _jewelPage = UiTheme.VBox(outer, 12);
        _jewelPage.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        _jewelSummary = UiTheme.Label("");
        _jewelPage.AddChild(_jewelSummary);
        HBoxContainer row = UiTheme.HBox(_jewelPage, 24);
        row.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        _jewelView = new JewelTreeView { CustomMinimumSize = new Vector2(736f, 440f), SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        _jewelView.Hovered = HoverJewel;
        _jewelView.Clicked = (n, remove) => ClickJewel(n, remove);
        row.AddChild(_jewelView);
        PanelContainer sheet = UiTheme.Sheet(row, out VBoxContainer side, 20f, 8, 37);
        sheet.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        side.AddChild(UiTheme.Label("Your jewels", UiTheme.Letter.Head));
        _jewelTotals = UiTheme.VBox(side, 4);
        UiTheme.Rule(side);
        side.AddChild(UiTheme.Wrapped("Left-click a socket to fill it, right-click to take the jewel out. Drag to move, wheel to zoom.", 200f, UiTheme.Tone.Dim));
        _tooltip = new HoverTooltip();
        Root.AddChild(_tooltip);
        _jewelPage.Visible = false;
    }

    public void ShowTab(bool jewels)
    {
        ShowingJewels = jewels;
        _realityPage.Visible = !jewels;
        _jewelPage.Visible = jewels;
        _realitiesTab.Chosen = !jewels;
        _jewelsTab.Chosen = jewels;
        _tooltip.HideTooltip();
        Refresh();
    }

    private JewelData Jewels => Profile.Get(this)?.Jewels ?? _testJewels;

    private readonly JewelData _testJewels = new();

    private void RefreshJewels()
    {
        JewelData data = Jewels;
        _jewelView.Data = data;
        int next = JewelTree.RequiredTier(data.Found);
        string source = next == 0 ? "every socket can be filled, no more drop"
            : next == 1 ? $"any reality boss can drop one of the first {JewelTree.EasyJewels}"
            : $"only bosses of tier {next} and above drop more";
        _jewelSummary.Text = $"{data.Free} jewel{(data.Free == 1 ? "" : "s")} to socket, {data.Socketed.Count} of {JewelTree.Sockets} sockets filled, {data.Found} found, {source}";
        JewelBonuses b = JewelTree.Bonuses(data);
        ClearChildren(_jewelTotals);
        foreach (JewelStat stat in Enum.GetValues<JewelStat>().Where(s => b[s] > 0f))
        {
            _jewelTotals.AddChild(UiTheme.Wrapped(JewelTree.Text(stat, b[stat]), 200f));
        }

        if (_jewelTotals.GetChildCount() == 0)
        {
            _jewelTotals.AddChild(UiTheme.Wrapped("Nothing yet. Socket a jewel next to the Mirror's Heart.", 200f));
        }

        _jewelsTab.Text = data.Free > 0 ? $"Jewels, {data.Free} free" : "Jewels";
        _jewelView.QueueRedraw();
    }

    private void HoverJewel(JewelNode? node)
    {
        if (node is null)
        {
            _tooltip.HideTooltip();
            return;
        }

        JewelData data = Jewels;
        _tooltip.Begin(node.Name, Ink.White);
        _tooltip.AddLine(node.Kind switch { JewelNodeKind.Heart => "The root of the tree", JewelNodeKind.Notable => "Notable socket", _ => "Socket" }, Ink.Quiet);
        foreach (string line in node.Describe().Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            _tooltip.AddLine(line, Ink.White);
        }

        if (node.Kind != JewelNodeKind.Heart)
        {
            bool on = data.Socketed.Contains(node.Id);
            string state = on ? (JewelTree.CanUnsocket(data, node.Id) ? "Socketed. Right-click to take the jewel out." : "Socketed, and others depend on it")
                : JewelTree.CanSocket(data, node.Id) ? "Left-click to socket a jewel"
                : data.Free == 0 ? "No jewels to socket" : "Not connected yet";
            _tooltip.AddLine(state, on ? UiTheme.AccentInk : JewelTree.CanSocket(data, node.Id) ? UiTheme.GoodInk : Ink.Quiet);
        }

        _tooltip.ShowTooltip();
    }

    public bool ClickJewel(JewelNode node, bool remove)
    {
        JewelData data = Jewels;
        bool changed = remove ? JewelTree.Unsocket(data, node.Id) : JewelTree.Socket(data, node.Id);
        if (!changed)
        {
            return false;
        }

        Sfx.Play(this, remove ? "ui" : "levelup", -8f);
        Profile.Get(this)?.Save();
        RefreshJewels();
        HoverJewel(node);
        if (!remove)
        {
            GameEvents.Raise(GameEvents.JewelSocketed, 0, node.Id);
        }

        return true;
    }

    protected override void OnClosed() => _tooltip.HideTooltip();

    public override void Refresh()
    {
        RefreshJewels();
        CharacterData? c = Character;
        ClearChildren(_tiers);
        for (int tier = 1; tier <= RealityTiers.MaxTier; tier++)
        {
            int t = tier;
            int owned = c?.ShardCount(tier) ?? 0;
            InkButton b = UiTheme.Row(tier.ToString(), () => Select(t), 44f);
            b.CustomMinimumSize = new Vector2(TileWidth, 44f);
            b.Icon = ItemArt.Fit(ItemArt.ForShard(tier), 24);
            b.Note = tier == 1 ? "free" : owned > 0 ? owned.ToString() : "";
            b.Disabled = tier > 1 && owned <= 0;
            b.Chosen = tier == _selected;
            if (b.Disabled)
            {
                b.Modulate = new Color(1f, 1f, 1f, 0.6f);
            }

            _tiers.AddChild(b);
        }

        int t2 = _selected;
        _tierTitle.Text = $"Tier {t2} reality";
        ClearChildren(_tierFacts);
        foreach ((string name, string value) in new[]
        {
            ("Monster level", $"{RealityTiers.MonsterLevel(t2)}"),
            ("Monster life", $"+{(RealityTiers.LifeMultiplier(t2) - 1f) * 100f:0}%"),
            ("Monster damage", $"+{(RealityTiers.DamageMultiplier(t2) - 1f) * 100f:0}%"),
            ("Magic packs", $"{RealityTiers.MagicPackChance(t2) * 100f:0}%"),
            ("Rare packs", $"{RealityTiers.RarePackChance(t2) * 100f:0}%"),
            ("Unique-rare chance", $"{RealityTiers.UniqueChance(t2) * 100f:0}%"),
            ("Portals", $"{RealityTiers.Portals(t2)}"),
            ("Highest tier cleared", c is null || c.HighestTierCleared == 0 ? "None" : $"{c.HighestTierCleared}"),
        })
        {
            Label shown = UiTheme.Pair(_tierFacts, name, value);
            if (name == "Portals")
            {
                UiTheme.InstantTooltip(shown.GetParent<Control>(), "Portals\nEach death uses one. With none left the reality is lost.");
            }
        }

        (float q, float r) = RealityLaunch.Bonuses(_mods);
        _modsLabel.Text = _mods.Count == 0
            ? "Not empowered. Empowering adds one to three modifiers: harder monsters, better loot."
            : string.Join("\n", _mods.Select(m => RealityModifier.Find(m)?.Text ?? m));
        UiTheme.SetTone(_modsLabel, _mods.Count == 0 ? UiTheme.Tone.Dim : UiTheme.Tone.Normal);
        _modsReward.Text = _mods.Count == 0 ? "" : $"{q * 100f:0}% more items and {r * 100f:0}% rarer items";
        long cost = RealityLaunch.EmpowerCost(t2);
        _gold.Text = $"{Gold:N0}";
        _empower.Text = _mods.Count == 0 ? $"Empower for {cost:N0} gold" : $"Reroll for {cost:N0} gold";
        _empower.Disabled = Gold < cost;
        _empower.QueueRedraw();
        _open.Disabled = (c is not null && t2 > 1 && c.ShardCount(t2) <= 0) || (Party && !Net.PartyRules.CoopRealities);
        _open.QueueRedraw();
    }

    public void Select(int tier)
    {
        if (tier != _selected)
        {
            _mods = new List<string>();
        }

        _selected = tier;
        Refresh();
    }

    public void Empower()
    {
        if (!Player.Wallet.TrySpend(Profile.GoldId, RealityLaunch.EmpowerCost(_selected)))
        {
            return;
        }

        _mods = RealityLaunch.RollModifiers(_selected, _rng);
        Sfx.Play(this, "levelup", -6f);
        Refresh();
    }

    private void EnterRift()
    {
        if (Features.RiftTiers && OpenRift is not null)
        {
            Close();
            OpenRift();
            return;
        }

        if (Party)
        {
            Close();
            Propose!(Net.RiftSpec.SurvivalRift());
            return;
        }

        Leave(Scenes.Run);
    }

    private void OpenReality()
    {
        if (Party)
        {
            // The shard is the proposer's, spent only once the rift starts (never on a cancel).
            if (!Net.PartyRules.CoopRealities)
            {
                return;
            }

            Close();
            Propose!(Net.RiftSpec.Reality(_selected, _mods));
            _mods = new List<string>();
            return;
        }

        if (Character is { } c && !c.TrySpendShard(_selected))
        {
            return;
        }

        RealityLaunch.Tier = _selected;
        RealityLaunch.LayoutId = null;
        RealityLaunch.Modifiers = new List<string>(_mods);
        _mods = new List<string>();
        Leave(Scenes.Reality);
    }

    private void Leave(string scene)
    {
        Close();
        Travel?.Invoke(scene);
    }
}
