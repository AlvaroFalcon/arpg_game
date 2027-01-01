#nullable enable
using System.Collections.Generic;
using System.Linq;
using Godot;
using ArpgGame.Characters;
using ArpgGame.Core;
using ArpgGame.Enemies;
using ArpgGame.Items;
using ArpgGame.Skills;
using ArpgGame.World;

namespace ArpgGame.UI;

/// <summary>
/// The HUD inside an Altered Reality — docs/design/endgame.md -> "Reality HUD".
/// Same vitals/skill bar/boss bar language as the survival HUD, plus what a
/// dungeon needs: the character's experience bar and level, the reality's name,
/// tier, modifiers and portals left, a cleared counter, a minimap of explored
/// cells, the class resource, and a stack of loot/level toasts.
/// </summary>
public partial class RealityHud : CanvasLayer
{
    public RealityController Reality { get; set; } = null!;

    private Player Player => Reality.Player;

    private PlayerHudBar _bar = null!;
    private Control _infoHost = null!;

    /// <summary>The reality's info shows (only with the Tab map; tests).</summary>
    public bool InfoShowing => _infoHost.Visible;
    private Label _titleLabel = null!;
    private Label _infoLabel = null!;
    private Label _modsLabel = null!;
    private SkillBar _skillRow = null!;
    private InkBanner _banner = null!;
    private InkBanner _callout = null!;
    private ToastList _toasts = null!;
    private Control _info = null!;
    private Minimap _minimap = null!;
    private HudCorner _corner = null!;

    /// <summary>The top-right corner: minimap, clock, quests (tests).</summary>
    public HudCorner Corner => _corner;
    private BossEnemy? _boss;
    private TargetFrame _target = null!;

    /// <summary>Points at the boss while its fight is on and it is off screen (tests).</summary>
    public OffscreenIndicator BossIndicator { get; private set; } = null!;
    private CharacterBuild? _build;

    public override void _Ready()
    {
        Layer = 10;
        Control root = UiTheme.FullRect(this);


        // --- top-left, under the character: the reality's name, tier, state and modifiers ---
        // Only while the Tab map is open, over it (owner, 2026-10-30); the character's name
        // and level left the HUD (they are in the character panel, C).
        _infoHost = new Control { Name = "RealityInfoHost", MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
        var info = new PanelContainer { Name = "RealityInfo", MouseFilter = Control.MouseFilterEnum.Ignore, Position = new Vector2(16f, 16f) };
        info.AddThemeStyleboxOverride("panel", new InkBox((c, r) => Ink.Blot(c, r, 25, 12f), 16f, 12f));
        _infoHost.AddChild(info);
        VBoxContainer facts = UiTheme.VBox(info, 4);
        facts.MouseFilter = Control.MouseFilterEnum.Ignore;
        _titleLabel = UiTheme.Label("", UiTheme.Letter.Lead, Ink.Calm(RealityTiers.ShardColor(Reality.Tier)));
        facts.AddChild(_titleLabel);
        _infoLabel = UiTheme.Label("");
        facts.AddChild(_infoLabel);
        _modsLabel = UiTheme.Wrapped("", 330f, UiTheme.Tone.Dim);
        facts.AddChild(_modsLabel);

        // --- top-right: the minimap, the local time, the quests (docs/design/menus.md -> "HUD: top-right corner") ---
        _minimap = new Minimap { Reality = Reality };
        MapOverlay overlay = new() { Reality = Reality, Name = "MapOverlay" };
        _corner = new HudCorner
        {
            Map = _minimap,
            Tracker = new QuestTracker { OpenLog = id => Reality.GetNodeOrNull<CharacterPanels>("CharacterPanels")?.Quests.OpenOn(id) },
            BigMapOpen = () => overlay.Visible,
        };

        // --- boss bar ---
        _target = new TargetFrame { Player = Player, Boss = () => Reality.BossFightActive ? _boss : null, Name = "TargetFrame" };
        root.AddChild(_target);
        _target.Dock(30f);

        // --- the Tab overlay map, under every other HUD element ---
        root.AddChild(overlay);
        root.AddChild(_infoHost);
        root.AddChild(_corner);
        _corner.Dock();

        // --- an arrow at the screen's edge while the boss is off screen (docs/design/bosses.md -> "Off-screen indicator") ---
        BossIndicator = new OffscreenIndicator { Name = "BossIndicator", Target = () => Reality.BossFightActive ? _boss : null, Suppressed = () => overlay.Visible };
        root.AddChild(BossIndicator);

        // --- bottom centre: life, mana, level badge, flasks, skills ---
        _bar = new PlayerHudBar
        {
            Player = Player,
            Progress = () => _build is null ? (Profile.Get(this)?.Active.Level ?? 1, 0f) : (_build.Data.Level, _build.ExperienceFraction),
            Resource = () => _build?.Resource,
        };
        root.AddChild(_bar);
        _bar.Dock();
        _skillRow = PlayerHudBar.CreateSkillRow(root);
        if (Flasks.Of(Player) is { } flasks)
        {
            flasks.Refused += reason => ShowToast(reason, Ink.White);
        }

        // --- toasts (top left; under the reality's info while that shows) ---
        _toasts = new ToastList { Name = "Toasts", Position = new Vector2(16f, 16f) };
        root.AddChild(_toasts);

        // --- loot feed (left, mid-height) ---
        LootFeedView feed = AddLootFeed(root);

        // --- words over the world ---
        _banner = new InkBanner { Name = "Banner" }.In(root, -150f, fromCentre: true);
        _callout = new InkBanner(UiTheme.Letter.Head, warning: true) { Name = "Callout" }.In(root, 116f, fromCentre: true);

        // Movable in the HUD editor (pause menu → Edit HUD).
        HudLayout.Register(info, "reality_info", "Reality info (Tab map)", on => _infoHost.Visible = on || _corner.BigMapOpen(), HudAvoid.Hide);
        HudLayout.Register(_corner, "corner", "Minimap, clock & quests", on => _corner.Tracker?.SetPreview(on), HudAvoid.Hide);
        HudLayout.Register(_target, "boss", "Target / boss life", _target.Preview, HudAvoid.Slide);
        HudLayout.Register(_bar, "vitals", "Life, mana & flasks");
        HudLayout.Register(_skillRow, "skills", "Skills");
        HudLayout.Register(_toasts, "toasts", "Notifications", _toasts.Preview);
        HudLayout.Register(feed, "loot_feed", "Loot picked up", feed.SetPreview);

        Reality.Announced += ShowBanner;
        Reality.Toast += ShowToast;
        Reality.BossStarted += OnBossStarted;

        _build = CharacterBuild.Of(Player);
        if (_build is not null)
        {
            _build.LevelledUp += level => ShowToast($"Level {level}. A passive point is waiting (P)", Ink.White);
            _build.GemLevelled += (name, level) => ShowToast($"{name} is now level {level}", Ink.Ochre.Light);
        }

        _info = info;
        string mods = string.Join("\n", Reality.Modifiers.Select(m => RealityModifier.Find(m)?.Text ?? m));
        _modsLabel.Text = mods;
        _modsLabel.Visible = mods.Length > 0;
        _titleLabel.Text = $"{Reality.Layout.Name}, tier {Reality.Tier}";
    }

    /// <summary>The loot feed on the left edge, a little above mid-height (docs/design/menus.md -> "Loot feed").</summary>
    public static LootFeedView AddLootFeed(Control root)
    {
        var feed = new LootFeedView();
        root.AddChild(feed);
        feed.SetAnchorsPreset(Control.LayoutPreset.CenterLeft, true);
        feed.OffsetLeft = 0f;
        feed.OffsetTop = -110f;
        feed.OffsetRight = LootFeedView.RowWidth;
        feed.OffsetBottom = -110f + LootFeedView.MaxRows * (LootFeedView.RowHeight + LootFeedView.RowGap);
        return feed;
    }

    public void ShowBanner(string title, string subtitle, Color color) => _banner.Say(title, subtitle, 3.2f, color);

    /// <summary>Where the quest toast's card goes: under the loot toasts' lines, wherever Edit HUD put them.</summary>
    public Vector2 QuestToastAnchor() => _toasts.Below;

    public void ShowToast(string text, Color color) => _toasts.Say(text, color);

    private void OnBossStarted(Node2D boss)
    {
        if (boss is not BossEnemy b || b == _boss)
        {
            return;
        }

        _boss = b;
        b.MechanicCalled += (text, _) => _callout.Say(text, seconds: 2.2f, color: Ink.OnRed);
        b.PhaseChanged += (_, message) => ShowBanner($"Phase {b.Phase}", message, Ink.White);
    }

    public override void _Process(double delta)
    {
        _infoHost.Visible = _corner.BigMapOpen();
        _toasts.Shift = _infoHost.Visible && _info.GetGlobalRect().Intersects(new Rect2(_toasts.GlobalPosition, _toasts.Size)) ? _info.GetGlobalRect().End.Y - _toasts.GlobalPosition.Y + 12f : 0f;

        int portals = Reality.PortalsLeft;
        string cleared = Reality.MonstersTotal > 0 ? $"{Mathf.RoundToInt(100f * Reality.Kills / Reality.MonstersTotal)}%" : "0%";
        _infoLabel.Text = $"Monster level {Reality.MonsterLevel}, {portals} portal{(portals == 1 ? "" : "s")} left\n{cleared} cleared in {UiTheme.FormatTime(Reality.Elapsed)}";

        UpdateSkills();
        _minimap.QueueRedraw();
    }

    private void UpdateSkills()
    {
        // Fixed bar order matching the bindings: LMB, RMB | mirror | Q, E (empty slots show too).
        _skillRow.Show(CharacterBuild.Slots.Select(slot => (SkillSlotView.LabelOf(slot), Player.SkillUser.GetSkill(slot))).ToList());
        _skillRow.Cooldowns(Player.SkillUser.CooldownFraction);
        _skillRow.Actives(Player.SkillUser.Auras.ActiveFraction);
    }

    /// <summary>The minimap (tests read its allies).</summary>
    public Control MinimapControl => _minimap;

    /// <summary>The party members on the minimap (none offline; tests).</summary>
    public List<AllyMarker> MinimapAllies() => _minimap.Allies();

    /// <summary>Explored floor, the player, the allies, the boss room and the exit, PoE-style.</summary>
    private sealed partial class Minimap : Control
    {
        public RealityController Reality = null!;

        public List<AllyMarker> Allies() => PartyMarkers.Allies(Reality, Reality.Player);

        public override void _Draw()
        {
            RasterLayout r = Reality.Raster;
            Rid canvas = GetCanvasItem();
            float px = Mathf.Min(Size.X / r.Width, Size.Y / r.Height);
            Vector2 origin = (Size - new Vector2(r.Width, r.Height) * px) / 2f;
            foreach (Vector2I c in Reality.Explored)
            {
                if (!r.Walkable(c))
                {
                    continue;
                }

                Ink.Rect(canvas, new Rect2(origin + new Vector2(c.X, c.Y) * px, Vector2.One * px), r.BossRegion.Contains(c) ? Ink.Red.Dark : Ink.Knot);
            }

            // Allies (docs/design/multiplayer.md -> "Allies on the maps"), under your own dot.
            foreach (AllyMarker ally in Allies())
            {
                Vector2I a = Reality.Field.CellOf(ally.Position);
                PartyMarkers.Draw(this, origin + (new Vector2(a.X, a.Y) + Vector2.One * 0.5f) * px, ally, 4f, label: false);
            }

            MapSigns.Entrance(canvas, At(r.Entrance));
            if (Reality.Completed)
            {
                MapSigns.Exit(canvas, At(r.BossCell));
            }

            Vector2 At(Vector2I cell) => origin + (new Vector2(cell.X, cell.Y) + Vector2.One * 0.5f) * px;
            PartyMarkers.DrawYou(this, At(Reality.Field.CellOf(Reality.Player.GlobalPosition)), Reality.Player.Velocity.LengthSquared() > 25f ? Reality.Player.Velocity : Vector2.Up, 8f);
        }
    }
}
