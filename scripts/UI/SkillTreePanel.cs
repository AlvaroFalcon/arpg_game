#nullable enable
using System.Collections.Generic;
using System.Linq;
using Godot;
using ArpgGame.Characters;
using ArpgGame.Core;
using ArpgGame.Items;
using ArpgGame.Progression;
using ArpgGame.Skills;

namespace ArpgGame.UI;

/// <summary>Escaldón's two tabs (docs/design/skills.md -> "Escaldón sells the skills").</summary>
public enum EscaldonTab
{
    Upgrade,
    BuySkills,
}

/// <summary>
/// Escaldón's workshop — docs/design/skills.md -> "Skill upgrade trees" (owner's brief,
/// 2026-10-30). Left: every skill gem the character owns, with its level and unspent
/// points. Right: the chosen skill — its level and the gold to raise it (up to 20, each
/// level dearer), and its upgrade tree: three branches of nodes, lesser ones with several
/// ranks and notables at the end, some of them either/or. Left click spends a point,
/// right click takes one back for a little gold. Changes reach the equipped skill at once.
/// </summary>
public partial class SkillTreePanel : ModalPanel
{
    public Player Player { get; set; } = null!;

    /// <summary>The character to work on; defaults to the profile's active one (tests set it).</summary>
    public CharacterData? Character { get; set; }

    protected override string Title => "Escaldón";

    public override string? StationUid => "escaldon";

    protected override Vector2 FrameSize => new(1120f, 0f);

    public static readonly Color Accent = UiTheme.AccentInk;

    private VBoxContainer _list = null!;
    private Label _name = null!;
    private Label _level = null!;
    private Label _desc = null!;
    private InkButton _raise = null!;
    private Label _gold = null!;
    private Label _message = null!;
    private TreeCanvas _canvas = null!;
    private GemData? _gem;
    private Control _upgradePage = null!;
    private InkButton _upgradeTab = null!;
    private InkButton _buyTab = null!;
    private Control _buyDot = null!;
    private bool _gemsSeenThisVisit;

    /// <summary>The tab showing (the quest dialogue's "Open Buy skills" sets it).</summary>
    public EscaldonTab Tab { get; private set; }

    /// <summary>The skill shop (moved here from Odran's stall on 2026-11-01).</summary>
    public GemShopView Gems { get; private set; } = null!;

    /// <summary>The ember dot on the Buy skills tab: gems unlocked since it was last opened.</summary>
    public bool GemsTabDot => _buyDot.Visible;

    /// <summary>The tree's drawing (tests point the mouse at a node through it).</summary>
    public Control TreeView => _canvas;

    /// <summary>Points at a node as the mouse would (tests, captures); null clears it.</summary>
    public void HoverNode(string? id) => _canvas.Hover = id;

    /// <summary>The gem being worked on (tests).</summary>
    public GemData? Selected => _gem;

    /// <summary>The last line said to the player (tests).</summary>
    public string Message => _message.Text;

    private CharacterData? Who => Character ?? CharacterBuild.Of(Player)?.Data ?? Profile.Get(this)?.Active;

    protected override void Build(VBoxContainer body)
    {
        HBoxContainer tabs = UiTheme.HBox(body, 12);
        _upgradeTab = UiTheme.Tab("Your skills", () => ShowTab(EscaldonTab.Upgrade));
        _buyTab = UiTheme.Tab("Buy skills", () => ShowTab(EscaldonTab.BuySkills));
        tabs.AddChild(_upgradeTab);
        tabs.AddChild(_buyTab);
        // A red bead on the tab: something new to buy.
        _buyDot = new Panel { MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false, Size = new Vector2(8f, 8f) };
        _buyDot.AddThemeStyleboxOverride("panel", new InkBox((c, r) => Ink.Disc(c, r.GetCenter(), 4f, Ink.Red.Light)));
        _buyTab.AddChild(_buyDot);
        _buyDot.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight);
        _buyDot.Position = new Vector2(_buyTab.GetCombinedMinimumSize().X - 10f, 4f);
        Label quote = UiTheme.Label("\"Gold buys the practice, the choices are yours.\"", UiTheme.Letter.Text, UiTheme.Tone.Dim, HorizontalAlignment.Right);
        quote.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        quote.VerticalAlignment = VerticalAlignment.Center;
        tabs.AddChild(quote);

        Gems = new GemShopView { Player = Player, CharacterSource = () => Who, OpenSkills = OpenSkillsPanel, SizeFlagsVertical = Control.SizeFlags.ExpandFill, Name = "GemShopView", Visible = false };
        body.AddChild(Gems);

        var page = UiTheme.VBox(body, 8);
        _upgradePage = page;
        HBoxContainer columns = UiTheme.HBox(page, 20);
        VBoxContainer left = UiTheme.VBox(columns, 0);
        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(240f, 440f), SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        left.AddChild(scroll);
        _list = UiTheme.VBox(scroll, 0);
        _list.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;

        VBoxContainer right = UiTheme.VBox(columns, 8);
        right.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        HBoxContainer head = UiTheme.HBox(right, 16);
        VBoxContainer titles = UiTheme.VBox(head, 0);
        titles.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _name = UiTheme.Label("", UiTheme.Letter.Head);
        titles.AddChild(_name);
        _level = UiTheme.Label("", UiTheme.Letter.Text, UiTheme.Tone.Dim);
        titles.AddChild(_level);
        _raise = UiTheme.PrimaryButton("", () => RaiseLevel(), 280f);
        _raise.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        head.AddChild(_raise);
        UiTheme.Gap(head, 0f);
        UiTheme.InstantTooltip(_raise, () => _gem is null ? "" : CannotRaiseLevel(_gem) ?? $"One more point for its tree, {SkillInstance.DamagePerLevel * 100f:0}% more damage and {SkillInstance.CostPerLevel * 100f:0}% more mana cost per level");
        _desc = UiTheme.Wrapped("", TreeCanvas.Wide);
        right.AddChild(_desc);
        _canvas = new TreeCanvas { Panel = this, CustomMinimumSize = new Vector2(TreeCanvas.Wide, TreeCanvas.High) };
        right.AddChild(_canvas);

        HBoxContainer foot = UiTheme.HBox(page, 32);
        _gold = UiTheme.Amount(foot, "gold", 0);
        _gold.GetParent<Control>().CustomMinimumSize = new Vector2(224f, 0f);
        _message = UiTheme.Label("");
        _message.ClipText = true;
        _message.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        foot.AddChild(_message);
        StyleTabs();
    }

    /// <summary>Shows a tab (the quest dialogue's "Open Buy skills" uses this too).</summary>
    public void ShowTab(EscaldonTab tab)
    {
        Tab = tab;
        _upgradePage.Visible = tab == EscaldonTab.Upgrade;
        Gems.Visible = tab == EscaldonTab.BuySkills;
        StyleTabs();
        if (tab == EscaldonTab.BuySkills)
        {
            Gems.Player = Player;
            Gems.OnShown(!_gemsSeenThisVisit);
            _gemsSeenThisVisit = true;
        }
        else
        {
            Refresh();
        }

        UpdateDot();
    }

    private void StyleTabs()
    {
        _upgradeTab.Chosen = Tab == EscaldonTab.Upgrade;
        _buyTab.Chosen = Tab == EscaldonTab.BuySkills;
    }

    private void UpdateDot() => _buyDot.Visible = Tab != EscaldonTab.BuySkills && Who is { } c && GemShop.NewCount(c) > 0;

    private void OpenSkillsPanel()
    {
        CharacterPanels? panels = GetParent()?.GetNodeOrNull<CharacterPanels>("CharacterPanels");
        Close();
        panels?.Skills.Open();
    }

    protected override void OnClosed()
    {
        _gemsSeenThisVisit = false;
        Tab = EscaldonTab.Upgrade;
        _upgradePage.Visible = true;
        Gems.Visible = false;
        StyleTabs();
        // A gem bought or levelled here is saved when the panel closes, as at Odran's.
        Profile.Get(this)?.CaptureFrom(Player);
    }

    /// <summary>Picks the gem whose tree shows (tests, the list).</summary>
    public void Select(GemData gem)
    {
        _gem = gem;
        _message.Text = "";
        Refresh();
    }

    public override void Refresh()
    {
        if (Who is not { } c)
        {
            return;
        }

        Gems.Player = Player;
        UpdateDot();
        if (Tab == EscaldonTab.BuySkills)
        {
            Gems.Rebuild();
        }

        List<GemData> skills = c.Gems.Where(g => !g.IsSupport && SkillTrees.For(g.Id) is not null).OrderByDescending(g => Slot(c, g) is not null).ThenBy(g => GemLoot.NameOf(g.Id, false)).ToList();
        if (_gem is null || !skills.Contains(_gem))
        {
            _gem = skills.FirstOrDefault();
        }

        ClearChildren(_list);
        foreach (GemData g in skills)
        {
            Control row = SkillRow(c, g);
            _list.AddChild(row);
            if (g == _gem)
            {
                _list.GetParent<ScrollContainer>().CallDeferred("ensure_control_visible", row);
            }
        }

        _gold.Text = $"{Player.Wallet.GetBalance(Profile.GoldId):N0}";
        if (_gem is null || SkillTrees.For(_gem.Id) is not { } tree)
        {
            _name.Text = "No skills yet";
            _level.Text = "Buy your first skill in the Buy skills tab";
            _desc.Text = "";
            _raise.Visible = false;
            _canvas.Tree = null;
            _canvas.QueueRedraw();
            return;
        }

        SkillDefinition? def = UpgradeCatalog.FindSkill(_gem.Id)?.Definition;
        _name.Text = def?.DisplayName ?? _gem.Id;
        _level.Text = $"Level {_gem.Level} of {GemData.MaxLevel}  ·  {_gem.TreePointsFree} point{(_gem.TreePointsFree == 1 ? "" : "s")} to spend, {_gem.TreePointsSpent} spent";
        _desc.Text = def?.Description ?? "";
        _raise.Visible = true;
        string? why = CannotRaiseLevel(_gem);
        _raise.Text = _gem.Level >= GemData.MaxLevel ? "Mastered" : $"Raise to level {_gem.Level + 1} for {SkillTrees.LevelCost(_gem.Level):N0} gold";
        _raise.Disabled = why is not null;
        _raise.QueueRedraw();
        _canvas.Tree = tree;
        _canvas.Gem = _gem;
        _canvas.QueueRedraw();
    }

    private static string? Slot(CharacterData c, GemData g)
    {
        for (int i = 0; i < c.Loadout.Length; i++)
        {
            if (c.Loadout[i].SkillUid == g.Uid)
            {
                return CharacterData.SlotLabels[i];
            }
        }

        return null;
    }

    private Control SkillRow(CharacterData c, GemData g)
    {
        InkButton row = UiTheme.Row(GemLoot.NameOf(g.Id, false), () => Select(g), 52f);
        row.Icon = ItemArt.Fit(UpgradeCatalog.FindSkill(g.Id)?.Definition.Icon, 40);
        row.Sub = $"Level {g.Level}" + (Slot(c, g) is { } slot ? $", on {slot}" : "");
        row.Note = g.TreePointsFree > 0 ? $"+{g.TreePointsFree}" : "";
        row.NoteColor = UiTheme.AccentInk;
        row.Chosen = g == _gem;
        UiTheme.InstantTooltip(row, () => g.TreePointsFree > 0 ? $"{GemLoot.NameOf(g.Id, false)}\n{g.TreePointsFree} point{(g.TreePointsFree == 1 ? "" : "s")} to spend on its tree" : "");
        return row;
    }

    private string? CannotRaiseLevel(GemData gem)
    {
        if (gem.Level >= GemData.MaxLevel)
        {
            return "This skill is at its highest level";
        }

        long cost = SkillTrees.LevelCost(gem.Level);
        long gold = Player.Wallet.GetBalance(Profile.GoldId);
        return gold < cost ? $"Not enough gold: {cost - gold:N0} more" : null;
    }

    /// <summary>Spends the gold and raises the selected gem one level (tests call it too).</summary>
    public bool RaiseLevel()
    {
        if (_gem is null || CannotRaiseLevel(_gem) is { } why)
        {
            _message.Text = _gem is null ? "" : CannotRaiseLevel(_gem) ?? "";
            return false;
        }

        Player.Wallet.TrySpend(Profile.GoldId, SkillTrees.LevelCost(_gem.Level));
        _gem.Level++;
        _message.Text = $"{GemLoot.NameOf(_gem.Id, false)} reached level {_gem.Level}: one more point for its tree";
        Sfx.Play(this, "levelup", -6f);
        Apply();
        return true;
    }

    /// <summary>Spends a point on a node (left click).</summary>
    public bool RaiseNode(string nodeId)
    {
        if (_gem is null || SkillTrees.For(_gem.Id) is not { } tree || tree.Node(nodeId) is not { } node)
        {
            return false;
        }

        if (SkillTreeRules.CannotRaise(_gem, tree, node) is { } why)
        {
            _message.Text = why;
            return false;
        }

        SkillTreeRules.Raise(_gem, tree, node);
        _message.Text = $"{node.Name} {SkillTreeRules.RankOf(_gem, node.Id)}/{node.MaxRank}: {node.Describe(SkillTreeRules.RankOf(_gem, node.Id))}";
        Sfx.Play(this, "pickup", -4f);
        Apply();
        return true;
    }

    /// <summary>Takes a point back from a node for a little gold (right click).</summary>
    public bool LowerNode(string nodeId)
    {
        if (_gem is null || SkillTrees.For(_gem.Id) is not { } tree || tree.Node(nodeId) is not { } node)
        {
            return false;
        }

        if (SkillTreeRules.CannotLower(_gem, tree, node) is { } why)
        {
            _message.Text = why;
            return false;
        }

        long cost = SkillTrees.RefundCost(_gem.Level);
        if (!Player.Wallet.TrySpend(Profile.GoldId, cost))
        {
            _message.Text = $"Taking a point back costs {cost:N0} gold";
            return false;
        }

        SkillTreeRules.Lower(_gem, tree, node);
        _message.Text = $"Took a point back from {node.Name} for {cost:N0} gold";
        Sfx.Play(this, "ui", -4f);
        Apply();
        return true;
    }

    /// <summary>The equipped skill picks the change up at once.</summary>
    private void Apply()
    {
        CharacterBuild.Of(Player)?.EquipLoadout();
        Refresh();
    }

    /// <summary>The tree: branches as rows, depth as columns, lines to what each node needs.</summary>
    private sealed partial class TreeCanvas : Control
    {
        public SkillTreePanel Panel = null!;
        public SkillTree? Tree;
        public GemData? Gem;
        private string? _hover;

        private const float ColW = 292f;
        private const float NodeW = 236f;
        private const float RowH = 124f;
        private const float NodeH = 76f;
        private const float PairH = 46f;

        /// <summary>Three branches of three steps.</summary>
        public const float Wide = 2f * ColW + NodeW + 4f, High = 3f * RowH;

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Stop;
            // One tooltip per node, with every rank's full text (the node's own lines are cut to
            // its width): refilled whenever the mouse moves onto another node.
            UiTheme.InstantTooltip(this, FillTip);
        }

        /// <summary>Shows the tooltip of the node under the mouse now (or hides it).</summary>
        public void RefreshTip() => UiTheme.RefreshInstantTooltip(this, FillTip);

        /// <summary>The node whose tooltip shows (tests point at one).</summary>
        public string? Hover
        {
            get => _hover;
            set
            {
                _hover = value;
                QueueRedraw();
                RefreshTip();
            }
        }

        /// <summary>Where a node is drawn; two notables at the same spot (a choice) share it, one above the other.</summary>
        public Rect2 RectOf(SkillTreeNode node)
        {
            float x = 2f + node.Depth * ColW;
            float y = 22f + node.Branch * RowH;
            if (Tree is not null && node.Exclusive is not null)
            {
                List<SkillTreeNode> pair = Tree.Nodes.Where(n => n.Branch == node.Branch && n.Depth == node.Depth).ToList();
                if (pair.Count > 1)
                {
                    return new Rect2(x, y + pair.IndexOf(node) * (PairH + 4f), NodeW, PairH);
                }
            }

            return new Rect2(x, y, NodeW, NodeH);
        }

        private SkillTreeNode? At(Vector2 p) => Tree?.Nodes.FirstOrDefault(n => RectOf(n).HasPoint(p));

        public override void _GuiInput(InputEvent e)
        {
            if (e is InputEventMouseMotion m)
            {
                string? id = At(m.Position)?.Id;
                if (id != _hover)
                {
                    Hover = id;
                }
            }
            else if (e is InputEventMouseButton { Pressed: true } b && At(b.Position) is { } node)
            {
                if (b.ButtonIndex == MouseButton.Left)
                {
                    Panel.RaiseNode(node.Id);
                    AcceptEvent();
                }
                else if (b.ButtonIndex == MouseButton.Right)
                {
                    Panel.LowerNode(node.Id);
                    AcceptEvent();
                }

                // The rank changed: the tooltip's "now" and "next" too.
                RefreshTip();
            }
        }

        /// <summary>The hovered node, in full: every rank (the current one marked), what it
        /// needs, what it excludes, and what a click does.</summary>
        private void FillTip(HoverTooltip tip)
        {
            if (Tree is null || Gem is null || _hover is null || Tree.Node(_hover) is not { } node)
            {
                return;
            }

            int rank = SkillTreeRules.RankOf(Gem, node.Id);
            bool notable = node.Kind == SkillTreeNodeKind.Notable;
            tip.Begin(node.Name, Ink.White);
            tip.AddLine(notable ? "Notable, changes how the skill plays" : $"Rank {rank} of {node.MaxRank}", UiTheme.AccentInk);
            for (int i = 1; i <= node.MaxRank; i++)
            {
                string label = node.MaxRank == 1 ? "" : i == rank ? $"Rank {i}, now: " : $"Rank {i}: ";
                tip.AddLine($"{label}{node.Describe(i)}", i == rank || node.MaxRank == 1 ? Ink.White : Ink.Quiet);
            }

            List<(string Id, int Ranks)> ways = node.Parents.ToList();
            if (ways.Count > 0)
            {
                string needs = string.Join(" or ", ways.Select(p => $"{p.Ranks} point{(p.Ranks == 1 ? "" : "s")} in {Tree.Node(p.Id)?.Name ?? p.Id}"));
                tip.AddLine($"Needs {needs}", Ink.Quiet);
            }

            if (node.Exclusive is { } group && Tree.Nodes.Where(n => n.Exclusive == group && n.Id != node.Id).Select(n => n.Name).ToList() is { Count: > 0 } others)
            {
                tip.AddLine($"Choose one: excludes {string.Join(", ", others)}", UiTheme.BadInk);
            }

            if (rank < node.MaxRank)
            {
                string? why = SkillTreeRules.CannotRaise(Gem, Tree, node);
                // "Needs ... first" is already the line above.
                if (why is null || !why.StartsWith("Needs"))
                {
                    tip.AddLine(why ?? "Left-click to spend a point", why is null ? UiTheme.GoodInk : Ink.Quiet);
                }
            }

            if (rank > 0)
            {
                string? why = SkillTreeRules.CannotLower(Gem, Tree, node);
                tip.AddLine(why ?? $"Right-click to take one back for {SkillTrees.RefundCost(Gem.Level):N0} gold", Ink.Quiet);
            }
        }

        public override void _Draw()
        {
            if (Tree is null || Gem is null)
            {
                return;
            }

            Rid canvas = GetCanvasItem();
            for (int b = 0; b < Tree.Branches.Length; b++)
            {
                UiTheme.Write(this, new Vector2(2f, b * RowH + UiTheme.Ascent()), Tree.Branches[b], Ink.Quiet);
            }

            // Links first, under the nodes: a pen line, red once what it asks for is there.
            foreach (SkillTreeNode node in Tree.Nodes)
            {
                foreach ((string parentId, int ranks) in node.Parents)
                {
                    if (Tree.Node(parentId) is not { } parent)
                    {
                        continue;
                    }

                    Rect2 from = RectOf(parent), to = RectOf(node);
                    bool met = SkillTreeRules.RankOf(Gem, parentId) >= ranks;
                    Color line = met ? Ink.Red.Light : Ink.Knot;
                    float y0 = Ink.Snap(from.GetCenter().Y), y1 = Ink.Snap(to.GetCenter().Y), x0 = from.End.X + 4f, x1 = to.Position.X - 4f, turn = Ink.Snap(x0 + 8f);
                    Ink.Px(canvas, x0, y0, turn - x0, Ink.U, line);
                    Ink.Px(canvas, turn, Mathf.Min(y0, y1), Ink.U, Mathf.Abs(y1 - y0) + Ink.U, line);
                    Ink.Px(canvas, turn, y1, x1 - turn, Ink.U, line);
                    if (!met)
                    {
                        // How many points it asks for.
                        UiTheme.Write(this, new Vector2(turn + 6f, y1 - 5f), $"{ranks} pt", Ink.Quiet);
                    }
                }
            }

            foreach (SkillTreeNode node in Tree.Nodes)
            {
                DrawNode(canvas, node);
            }
        }

        private void DrawNode(Rid canvas, SkillTreeNode node)
        {
            Rect2 r = RectOf(node);
            int rank = SkillTreeRules.RankOf(Gem!, node.Id);
            bool can = SkillTreeRules.CannotRaise(Gem!, Tree!, node) is null, hover = node.Id == _hover, taken = rank > 0;
            Ink.Ramp ground = taken ? (hover ? Ink.RedLit : Ink.Red) : hover ? Ink.AshLit : can ? Ink.Ash : Ink.AshOff;
            Ink.Stroke(canvas, r, ground, node.Id.Length + node.Branch * 7 + node.Depth, 8f);
            if (node.Kind == SkillTreeNodeKind.Notable)
            {
                // A notable is framed: it changes the skill, the others only its numbers.
                Ink.Frame(canvas, r.Grow(3f), taken ? Ink.White : can ? Ink.Quiet : Ink.Knot);
            }

            Color words = taken ? Ink.OnRed : can ? Ink.White : Ink.Faint.Lightened(0.15f), quiet = taken ? Ink.OnRed with { A = 0.85f } : can ? Ink.Quiet : Ink.Faint;
            float x = r.Position.X + 12f, y = r.Position.Y + (r.Size.Y < NodeH ? 3f : 8f) + UiTheme.Ascent(), wide = r.Size.X - 24f;
            UiTheme.Write(this, new Vector2(x, y), node.Name, words);
            UiTheme.Write(this, new Vector2(x, y), node.MaxRank > 1 ? $"{rank}/{node.MaxRank}" : taken ? "Taken" : "", quiet, UiTheme.Letter.Text, HorizontalAlignment.Right, wide);
            UiTheme.WriteWrapped(this, new Vector2(x, y + UiTheme.LineHeight), node.Describe(rank > 0 ? rank : 1), quiet, wide, r.Size.Y < NodeH ? 1 : 2);
        }
    }
}
