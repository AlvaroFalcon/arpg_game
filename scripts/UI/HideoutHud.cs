#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using ArpgGame.Characters;
using ArpgGame.Core;
using ArpgGame.Items;
using ArpgGame.Quests;
using ArpgGame.Skills;
using ArpgGame.World;

namespace ArpgGame.UI;

/// <summary>
/// The hideout's HUD — docs/design/menus.md -> "Hideout HUD". Replaces the old
/// two-line wall of key hints with pieces that explain themselves:
/// <list type="bullet">
/// <item>a <b>character plate</b> (portrait, level, XP, gold, unspent points);</item>
/// <item>a <b>menu bar</b> of key caps (I, C, K, P, H, ?, Esc) that also work as buttons;</item>
/// <item>the <b>town directory</b>: every station, what quarter it's in, which way and
/// how far — click one to walk there;</item>
/// <item>a floating <b>F prompt</b> over the station you're next to, saying what it does;</item>
/// <item>the same life/mana cluster and skill row as in realities.</item>
/// </list>
/// </summary>
public partial class HideoutHud : CanvasLayer
{
    public Hideout Hideout { get; set; } = null!;

    private Player Player => Hideout.Player;

    private Control _root = null!;
    private VBoxContainer _directory = null!;
    private Control _directoryHost = null!;
    private Control _directoryPanel = null!;

    /// <summary>Puts the directory just right of the big map's drawn area, top-aligned with it.</summary>
    private void PlaceDirectory()
    {
        if (_bigMap is null || !_directoryHost.Visible)
        {
            return;
        }

        Rect2 area = _bigMap.MapArea;
        float x = Mathf.Min(area.End.X + 56f, _root.Size.X - _directoryPanel.Size.X - 16f);
        _directoryPanel.Position = new Vector2(x, area.Position.Y - 44f);
    }

    /// <summary>The town directory shows (only with the big map; tests).</summary>
    public bool DirectoryShowing => _directoryHost.Visible;
    private readonly List<DirectoryRow> _rows = new();
    private readonly List<KeyChip> _chips = new();
    private PanelContainer _prompt = null!;
    private Label _promptName = null!;
    private Label _promptVerb = null!;
    private InkBanner _banner = null!;
    private SkillBar _skillRow = null!;
    private QuestTracker _tracker = null!;
    private QuestBadge _promptBadge = null!;

    /// <summary>The prompt's text while it shows (tests).</summary>
    public string PromptText => _prompt.Visible ? $"{_promptName.Text}: {_promptVerb.Text}" : "";

    /// <summary>The marker on the E prompt's card (tests).</summary>
    public QuestMarker PromptMarker => _prompt.Visible ? _promptBadge.Marker : QuestMarker.None;

    public IReadOnlyList<string> DirectoryEntries => _rows.Select(r => r.Kind).ToList();

    /// <summary>The quest marker each directory row shows (tests).</summary>
    public IReadOnlyDictionary<string, QuestMarker> DirectoryMarkers => _rows.ToDictionary(r => r.Kind, r => r.Quest);

    /// <summary>The small town map above the directory (tests, captures).</summary>
    public TownMap Minimap => (TownMap)_corner.Map!;

    /// <summary>The big map (M).</summary>
    public TownMap BigMap => _bigMap!;

    /// <summary>The arrival banner's second line (tests).</summary>
    public string BannerSub => _banner.Sub;

    /// <summary>The badge on a menu-bar chip by its key ("J"), 0 when it has none (tests).</summary>
    public int ChipBadge(string key) => _chips.FirstOrDefault(c => c.Key == key)?.Badge?.Invoke() ?? 0;

    public override void _Ready()
    {
        Layer = 4;
        _root = UiTheme.FullRect(this);
        _root.MouseFilter = Control.MouseFilterEnum.Ignore;
        BuildTracker();
        BuildMenuBar();
        BuildVitals();
        BuildPrompt();
        BuildBanner();
        BuildParty();
        // The big map's veil goes over the whole HUD (vitals, skills, menu bar); its legend over the map.
        BuildBigMap();
        BuildDirectory();
    }

    private CharacterPanels? Panels => Hideout.GetNodeOrNull<CharacterPanels>("CharacterPanels");

    // --- quest tracker (under the plate) -------------------------------------------

    /// <summary>The quest tracker (tests, captures).</summary>
    public QuestTracker Tracker => _tracker;

    private HudCorner _corner = null!;

    /// <summary>The top-right corner: the town minimap, the local time, the quests (tests).</summary>
    public HudCorner Corner => _corner;

    /// <summary>The top-right corner (docs/design/menus.md -> "HUD: top-right corner"): the
    /// square town minimap, the clock and the quest tracker under it.</summary>
    private void BuildTracker()
    {
        _tracker = new QuestTracker { OpenLog = id => Panels?.Quests.OpenOn(id) };
        _corner = new HudCorner
        {
            Map = new TownMap { Hideout = Hideout, Name = "Minimap" },
            Tracker = _tracker,
            BigMapOpen = () => BigMapOpen,
        };
        _root.AddChild(_corner);
        _corner.Dock();
        HudLayout.Register(_corner, "corner", "Minimap, clock & quests", _tracker.SetPreview, HudAvoid.Hide);
    }

    /// <summary>Where the quest toast's card goes: 8 px under the top-right corner, right-aligned with it.</summary>
    public Vector2 ToastAnchor()
    {
        Rect2 corner = _corner.GetGlobalRect();
        return new Vector2(corner.End.X - QuestToast.CardWidth, corner.End.Y + 8f);
    }

    // --- menu bar (bottom right) -----------------------------------------------------

    private void BuildMenuBar()
    {
        var bar = new PanelContainer { Name = "MenuBar" };
        // Bottom right, a little off the edges (owner, 2026-10-29).
        bar.AddThemeStyleboxOverride("panel", UiTheme.Stain(12f, 6f, 61));
        _root.AddChild(bar);
        bar.SetAnchorsPreset(Control.LayoutPreset.BottomRight, true);
        bar.GrowHorizontal = Control.GrowDirection.Begin;
        bar.GrowVertical = Control.GrowDirection.Begin;
        bar.OffsetRight = -12f;
        bar.OffsetBottom = -12f;
        HBoxContainer row = UiTheme.HBox(bar, 4);
        AddChip(row, "I", "Inventory", () => ToggleInventory());
        AddChip(row, "C", "Character", () => Panels?.Sheet.Toggle());
        AddChip(row, "K", "Skills", () => Panels?.Skills.Toggle());
        AddChip(row, "P", "Passives", () => Panels?.Tree.Toggle(), () => CharacterBuild.Of(Player)?.Data.PassivePointsFree ?? 0);
        AddChip(row, "J", "Quests", () => Panels?.Quests.Toggle(), () => QuestService.Attention(Hideout));
        AddChip(row, "H", "Edit town", Hideout.OpenEditor, blocked: () => Hideout.EditBlockedReason);
        AddChip(row, "?", "Guide", Hideout.OpenGuide);
        AddChip(row, "Esc", "Menu", OpenPauseMenu);
        HudLayout.Register(bar, "hideout_menu", "Menu bar", avoid: HudAvoid.Slide);
    }

    private void AddChip(HBoxContainer row, string key, string label, Action press, Func<int>? badge = null, Func<string?>? blocked = null)
    {
        var chip = new KeyChip { Key = key, Caption = label, Pressed = press, Badge = badge, Blocked = blocked };
        row.AddChild(chip);
        _chips.Add(chip);
    }

    private void ToggleInventory()
    {
        if (Player.GetNodeOrNull<InventoryUI>("InventoryUI") is { } inv)
        {
            inv.SetOpen(!inv.IsOpen);
        }
    }

    private void OpenPauseMenu()
    {
        if (Hideout.GetChildren().OfType<PauseMenu>().FirstOrDefault() is { } menu)
        {
            menu.Open();
        }
    }

    // --- town directory (top right) ------------------------------------------------

    private void BuildDirectory()
    {
        // Only while the big map is open, as its legend, next to the map's right edge
        // (owner, 2026-10-29). Over the map's veil, which itself covers the rest of the HUD.
        _directoryHost = new Control { Name = "TownDirectoryHost", MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
        _root.AddChild(_directoryHost);
        var panel = new PanelContainer { Name = "TownDirectory" };
        panel.AddThemeStyleboxOverride("panel", UiTheme.Blot(12f, 20f, 67));
        _directoryHost.AddChild(panel);
        _directoryPanel = panel;
        VBoxContainer column = UiTheme.VBox(panel, 4);
        UiTheme.Caption(column, "Places", "Click to walk");
        _directory = UiTheme.VBox(column, 0);
        foreach (PropDef def in HideoutCatalog.Props.Where(p => p.Station))
        {
            var row = new DirectoryRow { Kind = def.Id, Def = def, Hud = this };
            _directory.AddChild(row);
            _rows.Add(row);
        }
    }

    // --- big map (M / Tab) -----------------------------------------------------------

    private TownMap? _bigMap;

    /// <summary>Whether the big town map is showing.</summary>
    public bool BigMapOpen => _bigMap is { Visible: true };

    private void BuildBigMap()
    {
        _bigMap = new TownMap { Hideout = Hideout, Big = true, Name = "BigMap", Visible = false };
        _root.AddChild(_bigMap);
        _bigMap.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
    }

    public void ToggleBigMap()
    {
        if (_bigMap is not null && !Hideout.Editing)
        {
            _bigMap.Visible = !_bigMap.Visible;
            _directoryHost.Visible = _bigMap.Visible;
        }
    }

    public void CloseBigMap()
    {
        if (_bigMap is not null)
        {
            _bigMap.Visible = false;
            _directoryHost.Visible = false;
        }
    }

    /// <summary>M or Tab toggles the big map; Esc closes it before anything else.</summary>
    public override void _Input(InputEvent e)
    {
        if (GetTree().Paused || Hideout.Editing || e.IsEcho())
        {
            return;
        }

        if (InputMap.HasAction(MapOverlay.Action) && e.IsActionPressed(MapOverlay.Action) && !PanelStack.HasOpen)
        {
            ToggleBigMap();
            GetViewport().SetInputAsHandled();
        }
        else if (BigMapOpen && e.IsActionPressed("ui_cancel"))
        {
            CloseBigMap();
            PanelStack.MarkClosedThisFrame();
            GetViewport().SetInputAsHandled();
        }
    }

    // --- vitals and skills (bottom centre, as in realities) ------------------------

    private void BuildVitals()
    {
        CharacterBuild? build = CharacterBuild.Of(Player);
        var bar = new PlayerHudBar
        {
            Player = Player,
            Progress = () => CharacterBuild.Of(Player) is { } b ? (b.Data.Level, b.ExperienceFraction) : (Profile.Get(this)?.Active.Level ?? 1, 0f),
            Resource = () => CharacterBuild.Of(Player)?.Resource,
        };
        _root.AddChild(bar);
        bar.Dock();
        _skillRow = PlayerHudBar.CreateSkillRow(_root);
        HudLayout.Register(bar, "vitals", "Life, mana & flasks");
        HudLayout.Register(_skillRow, "skills", "Skills");
        _ = build;
    }

    private void UpdateSkills()
    {
        _skillRow.Show(CharacterBuild.Slots.Select(slot => (SkillSlotView.LabelOf(slot), Player.SkillUser.GetSkill(slot))).ToList());
        _skillRow.Cooldowns(Player.SkillUser.CooldownFraction);
        _skillRow.Actives(Player.SkillUser.Auras.ActiveFraction);
    }

    // --- F prompt (over the nearest station) ---------------------------------------

    private void BuildPrompt()
    {
        _prompt = new PanelContainer { Name = "Prompt", Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        _prompt.AddThemeStyleboxOverride("panel", UiTheme.Stain(16f, 8f, 71));
        _root.AddChild(_prompt);
        HBoxContainer row = UiTheme.HBox(_prompt, 12);
        row.AddChild(UiTheme.KeyCap("F"));
        VBoxContainer text = UiTheme.VBox(row, 0);
        _promptName = UiTheme.Label("");
        _promptVerb = UiTheme.Label("", UiTheme.Letter.Text, UiTheme.Tone.Dim);
        text.AddChild(_promptName);
        text.AddChild(_promptVerb);
        _promptBadge = new QuestBadge { Visible = false };
        row.AddChild(_promptBadge);
    }

    private void UpdatePrompt()
    {
        if (Hideout.Editing || GetTree().Paused || PanelStack.HasOpen || Hideout.NearestStation() is not { } near)
        {
            _prompt.Visible = false;
            Hideout.HighlightStation(null);
            return;
        }

        (PlacedProp prop, PropDef def) = near;
        _promptName.Text = def.Name;
        QuestMarker marker = QuestService.MarkerAt(Hideout, prop.Uid);
        _promptVerb.Text = (def.Id == "portal" ? def.Blurb.TrimEnd('.') : def.Verb) + marker switch
        {
            QuestMarker.New => "  ·  New quest",
            QuestMarker.Ready => "  ·  Quest ready to turn in",
            QuestMarker.Active => "  ·  Quest in progress",
            _ => "",
        };
        _promptBadge.Marker = marker;
        _promptBadge.Visible = marker != QuestMarker.None;
        _prompt.Visible = true;
        _prompt.ResetSize();
        Vector2 anchor = View3D.Diorama.ToScreen(GetViewport(), prop.Position, new Vector2(0f, -Hideout.LabelHeightOf(def) - 6f));
        Vector2 at = anchor - new Vector2(_prompt.Size.X / 2f, _prompt.Size.Y);
        Vector2 screen = _root.Size;
        _prompt.Position = new Vector2(Mathf.Clamp(at.X, 8f, screen.X - _prompt.Size.X - 8f), Mathf.Clamp(at.Y, 80f, screen.Y - _prompt.Size.Y - 230f));
        Hideout.HighlightStation(prop.Uid);
    }

    // --- banner ----------------------------------------------------------------------

    private void BuildBanner() => _banner = new InkBanner().In(_root, -150f, fromCentre: true);

    public void ShowBanner(string title, string sub) => _banner.Say(title, sub);

    // --- frame -------------------------------------------------------------------------

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        bool editing = Hideout.Editing;
        _root.Visible = !editing;
        if (editing)
        {
            return;
        }

        UpdateSkills();
        UpdatePrompt();
        _directoryHost.Visible = BigMapOpen;
        PlaceDirectory();
        foreach (DirectoryRow row in _rows)
        {
            row.Refresh();
        }

        foreach (KeyChip chip in _chips)
        {
            chip.Modulate = chip.Blocked?.Invoke() is null ? Colors.White : new Color(1f, 1f, 1f, 0.45f);
            chip.QueueRedraw();
        }

        _partyBox.Visible = _partyLine.Text.Length > 0;
    }

    // --- party (docs/design/multiplayer.md -> "Shared hideout") ----------------------------

    private InkBanner _toast = null!;
    private PanelContainer _partyBox = null!;
    private Label _partyLine = null!;

    /// <summary>The last party toast while it shows (tests).</summary>
    public string ToastText => _toast.Title;

    /// <summary>The standing party line ("Ana's party is in the Survival Rift · 3:12"), "" when hidden.</summary>
    public string PartyLine
    {
        get => _partyLine.Text;
        set => _partyLine.Text = value;
    }

    private void BuildParty()
    {
        _toast = new InkBanner(UiTheme.Letter.Text) { Name = "PartyToast" }.In(_root, 124f);

        _partyBox = new PanelContainer { Name = "PartyLine", MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
        _partyBox.AddThemeStyleboxOverride("panel", UiTheme.Stain(20f, 8f, 73));
        _root.AddChild(_partyBox);
        _partyBox.SetAnchorsPreset(Control.LayoutPreset.CenterTop, true);
        _partyBox.GrowHorizontal = Control.GrowDirection.Both;
        _partyBox.OffsetTop = 60f;
        _partyLine = UiTheme.Label("", align: HorizontalAlignment.Center);
        _partyBox.AddChild(_partyLine);
    }

    /// <summary>A short party message under the menu bar ("Bo is here").</summary>
    public void ShowToast(string text, Color colour) => _toast.Say(text, seconds: 3.5f, color: colour);

    /// <summary>A key cap with its action underneath; clicking it does the same as the key.</summary>
    private sealed partial class KeyChip : Control
    {
        public string Key = "";
        public string Caption = "";
        public Action Pressed = () => { };
        public Func<int>? Badge;

        /// <summary>Why the chip can't be used now (greyed, said in its tooltip), or null.</summary>
        public Func<string?>? Blocked;
        private bool _hover;

        public override void _Ready()
        {
            // A key cap alone; what it does is its tooltip.
            CustomMinimumSize = new Vector2(Mathf.Max(28f, Mathf.Ceil(UiTheme.Measure(Key) / 2f) * 2f + 16f), 28f);
            MouseFilter = MouseFilterEnum.Stop;
            MouseDefaultCursorShape = CursorShape.PointingHand;
            MouseEntered += () => { _hover = true; QueueRedraw(); };
            MouseExited += () => { _hover = false; QueueRedraw(); };
            UiTheme.InstantTooltip(this, () => Blocked?.Invoke() ?? $"{Caption} ({Key})");
        }

        public override void _GuiInput(InputEvent e)
        {
            if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
            {
                Pressed();
                AcceptEvent();
            }
        }

        public override void _Draw()
        {
            UiTheme.KeyShape(GetCanvasItem(), new Rect2(Vector2.Zero, Size), _hover ? Ink.White : Ink.Faint);
            UiTheme.Write(this, new Vector2(0f, 3f + UiTheme.Ascent()), Key, Ink.White, UiTheme.Letter.Text, HorizontalAlignment.Center, Size.X);
            if (Badge?.Invoke() is > 0 and var n)
            {
                // How many wait behind the key, on a drop of red over its corner.
                string count = n > 9 ? "9+" : n.ToString();
                Vector2 at = new(Size.X - 3f, 1f);
                Ink.Disc(GetCanvasItem(), at, 10f, Ink.Black);
                Ink.Disc(GetCanvasItem(), at, 8f, Ink.Red.Base);
                UiTheme.Write(this, at + new Vector2(-10f, UiTheme.Ascent() - 10f), count, Ink.OnRed, UiTheme.Letter.Text, HorizontalAlignment.Center, 20f);
            }
        }
    }

    /// <summary>One station in the town directory: accent, name, quarter, distance and
    /// an arrow pointing at it from the player. Clicking walks there.</summary>
    private sealed partial class DirectoryRow : Control
    {
        public string Kind = "";
        public PropDef Def = null!;
        public HideoutHud Hud = null!;
        private bool _hover;
        private string _where = "";
        private float _angle;
        private bool _alert;
        private QuestMarker _quest;

        /// <summary>The quest marker the row shows (tests).</summary>
        public QuestMarker Quest => _quest;

        public override void _Ready()
        {
            CustomMinimumSize = new Vector2(240f, 48f);
            MouseFilter = MouseFilterEnum.Stop;
            MouseDefaultCursorShape = CursorShape.PointingHand;
            UiTheme.InstantTooltip(this, () => $"{Def.Name}\n{Def.Blurb}");
            MouseEntered += () => { _hover = true; QueueRedraw(); };
            MouseExited += () => { _hover = false; QueueRedraw(); };
        }

        public void Refresh()
        {
            Hideout h = Hud.Hideout;
            if (h.Data.Find(Kind) is not { } prop)
            {
                return;
            }

            Vector2 d = prop.Position - h.Player.GlobalPosition;
            _angle = d.Angle();
            _where = $"{HideoutTown.QuarterOf(prop.Position)}, {Mathf.RoundToInt(d.Length() / 32f)} m";
            CharacterData? c = CharacterBuild.Of(h.Player)?.Data;
            _alert = Kind == "altar" && c is not null && (c.AscendancyPointsFree > 0 || c is { AscendancyPoints: > 0, Ascendancy: null });
            _quest = QuestService.MarkerAt(h, Kind);
            QueueRedraw();
        }

        public override void _GuiInput(InputEvent e)
        {
            if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
            {
                Hud.Hideout.WalkTo(Kind);
                AcceptEvent();
            }
        }

        public override void _Draw()
        {
            Rid canvas = GetCanvasItem();
            if (_hover)
            {
                Ink.Stroke(canvas, new Rect2(Vector2.Zero, Size).Grow(-1f), Ink.Ash, 33, 10f);
            }

            float y = (Size.Y - 2f * UiTheme.LineHeight) / 2f + UiTheme.Ascent();
            UiTheme.Write(this, new Vector2(8f, y), Def.Name, Ink.White);
            UiTheme.Write(this, new Vector2(8f, y + UiTheme.LineHeight), _where, Ink.Quiet);
            // A quest's marker wins over the ascendancy points' dot (the altar has both).
            var mark = new Vector2(Size.X - 44f, Size.Y / 2f);
            if (_quest != QuestMarker.None)
            {
                QuestGlyphs.DrawMarker(this, mark, 9f, _quest);
            }
            else if (_alert)
            {
                Ink.Disc(canvas, Ink.Snap(mark), 4f, Ink.Red.Light);
            }

            // Which way to walk; red when a quest waits here.
            bool waiting = _quest is QuestMarker.New or QuestMarker.Ready;
            Ink.Arrow(canvas, new Vector2(Size.X - 18f, Size.Y / 2f), Vector2.FromAngle(_angle), 9f, waiting ? Ink.Red.Light : Ink.Quiet, Ink.Black);
        }
    }

    /// <summary>The 22 px quest marker on the E prompt's card.</summary>
    private sealed partial class QuestBadge : Control
    {
        private QuestMarker _marker;

        public QuestMarker Marker
        {
            get => _marker;
            set
            {
                _marker = value;
                QueueRedraw();
            }
        }

        public override void _Ready()
        {
            CustomMinimumSize = new Vector2(24f, 24f);
            SizeFlagsVertical = SizeFlags.ShrinkCenter;
            MouseFilter = MouseFilterEnum.Ignore;
        }

        public override void _Draw() => QuestGlyphs.DrawMarker(this, new Vector2(12f, 12f), 11f, _marker);
    }
}
