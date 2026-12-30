#nullable enable
using System.Collections.Generic;
using System.Linq;
using Godot;
using ArpgGame.Enemies;
using ArpgGame.Progression;
using ArpgGame.Run;
using ArpgGame.Skills;

namespace ArpgGame.UI;

/// <summary>
/// The in-run HUD — docs/design/menus.md -> "HUD". Top: experience bar, level,
/// timer, kills. Bottom-centre: the life cluster — life on the left, the
/// danger gauge on the right (no mana in the Rift) — plus dodge charges.
/// Bottom-centre: the skill bar (icon, cooldown sweep, level, support pips).
/// Top-centre when a boss is up: its bar with phase markers and the name of
/// the attack it is performing. Centre: announcement banners and boss
/// mechanic callouts.
/// </summary>
public partial class RunHud : CanvasLayer
{
    public RunState State { get; set; } = null!;
    public Player Player { get; set; } = null!;
    public RunBuild Build { get; set; } = null!;
    public RunDirector Director { get; set; } = null!;

    private ProgressBar _xpBar = null!;
    private Label _levelLabel = null!;
    private Label _timerLabel = null!;
    private Label _killsLabel = null!;
    private SkillBar _skillRow = null!;
    private InkBanner _banner = null!;
    private InkBanner _callout = null!;
    private Control _controlsHint = null!;
    private InkBanner _toast = null!;
    private BossEnemy? _boss;

    /// <summary>Points at the current boss while it is alive and off screen (tests).</summary>
    public OffscreenIndicator BossIndicator { get; private set; } = null!;
    private TargetFrame _target = null!;

    // The reward panel of the endless phase (docs/design/run.md -> "Cash-out offer and the infinite Rift").
    private PanelContainer _rewardPanel = null!;
    private Label _rwTitle = null!;
    private Label _rwLine1 = null!;
    private Label _rwLine2 = null!;
    private ProgressBar _rwBar = null!;
    private Label _rwNext = null!;
    private float _rwRefresh;
    private float _rwFlash;
    private int _rwTier;

    /// <summary>Co-op: the party minimap (hidden solo).</summary>
    public RiftMinimap PartyMap { get; private set; } = null!;

    /// <summary>The reward panel's lines, for tests and captures.</summary>
    public bool RewardPanelVisible => _rewardPanel.Visible;
    public string ToastText => _toast.Title;
    public string RewardTitle => _rwTitle.Text;
    public string RewardNextText => _rwNext.Text;
    public string RewardLine1 => _rwLine1.Text;
    public string RewardLine2 => _rwLine2.Text;

    public override void _Ready()
    {
        Layer = 10;
        Control root = UiTheme.FullRect(this);

        // --- top bar ---
        _xpBar = UiTheme.Bar(Ink.Green.Base, 8f);
        root.AddChild(_xpBar);
        _xpBar.SetAnchorsPreset(Control.LayoutPreset.TopWide, true);
        _xpBar.OffsetBottom = 8f;

        _levelLabel = UiTheme.OverWorld(UiTheme.Label("Level 1", UiTheme.Letter.Lead));
        root.AddChild(_levelLabel);
        _levelLabel.Position = new Vector2(16f, 16f);

        _timerLabel = UiTheme.OverWorld(UiTheme.Label("00:00", UiTheme.Letter.Figure, align: HorizontalAlignment.Center));
        root.AddChild(_timerLabel);
        _timerLabel.SetAnchorsPreset(Control.LayoutPreset.CenterTop, true);
        _timerLabel.OffsetLeft = -100f;
        _timerLabel.OffsetRight = 100f;
        _timerLabel.OffsetTop = 14f;

        // Kills beside the timer (the target's name is under it); the top right holds the local time like every HUD.
        _killsLabel = UiTheme.OverWorld(UiTheme.Label("0 kills", UiTheme.Letter.Text, UiTheme.Tone.Dim));
        root.AddChild(_killsLabel);
        _killsLabel.SetAnchorsPreset(Control.LayoutPreset.CenterTop, true);
        _killsLabel.OffsetLeft = 76f;
        _killsLabel.OffsetRight = 236f;
        _killsLabel.OffsetTop = 26f;
        var corner = new HudCorner();
        root.AddChild(corner);
        corner.Dock();
        corner.OffsetTop = 22f;

        BuildRewardPanel(root);

        // --- co-op: where the party is (docs/design/multiplayer.md -> "Allies on the maps") ---
        PartyMap = new RiftMinimap { State = State, Director = Director, Player = Player, Name = "PartyMap", Position = new Vector2(16f, 50f) };
        root.AddChild(PartyMap);

        // --- boss bar ---
        _target = new TargetFrame { Player = Player, Boss = () => _boss, Name = "TargetFrame" };
        root.AddChild(_target);
        _target.Dock(56f);

        // --- an arrow at the screen's edge while the boss is off screen (docs/design/bosses.md -> "Off-screen indicator") ---
        BossIndicator = new OffscreenIndicator { Name = "BossIndicator", Target = () => _boss };
        root.AddChild(BossIndicator);

        // --- bottom centre: life, level badge, flask, skills (no mana here) ---
        var bar = new PlayerHudBar { Player = Player, Progress = () => (State.Level, State.ExperienceFraction), RightGauge = DangerGauge };
        root.AddChild(bar);
        bar.Dock();
        _skillRow = PlayerHudBar.CreateSkillRow(root);

        LootFeedView feed = RealityHud.AddLootFeed(root);

        // Movable in the HUD editor (pause menu → Edit HUD); ids shared with the realities.
        HudLayout.Register(_levelLabel, "run_level", "Level");
        HudLayout.Register(_timerLabel, "timer", "Timer");
        HudLayout.Register(_killsLabel, "kills", "Kills");
        HudLayout.Register(corner, "corner", "Minimap, clock & quests");
        HudLayout.Register(_rewardPanel, "rift_reward", "Rift reward", PreviewReward);
        HudLayout.Register(_target, "boss", "Target / boss life", _target.Preview, HudAvoid.Slide);
        HudLayout.Register(PartyMap, "party_map", "Party minimap (co-op)", on => PartyMap.HudEditing = on);
        HudLayout.Register(bar, "vitals", "Life & flask");
        HudLayout.Register(_skillRow, "skills", "Skills");
        HudLayout.Register(feed, "loot_feed", "Loot picked up", feed.SetPreview);

        // --- words over the world ---
        _banner = new InkBanner { Name = "Banner" }.In(root, -150f, fromCentre: true);
        _callout = new InkBanner(UiTheme.Letter.Head, warning: true) { Name = "Callout" }.In(root, 116f, fromCentre: true);
        // Pickups (orbs, power-ups), above the life cluster.
        _toast = new InkBanner(UiTheme.Letter.Text) { Name = "Toast" }.In(root, 200f, fromCentre: true);

        // First-seconds controls reminder, between the pickups and the skills.
        var hint = new PanelContainer { Name = "ControlsHint", MouseFilter = Control.MouseFilterEnum.Ignore };
        hint.AddThemeStyleboxOverride("panel", UiTheme.Stain(24f, 6f, 9));
        root.AddChild(hint);
        hint.SetAnchorsPreset(Control.LayoutPreset.Center, true);
        hint.GrowHorizontal = Control.GrowDirection.Both;
        hint.OffsetLeft = hint.OffsetRight = 0f;
        hint.OffsetTop = hint.OffsetBottom = 140f;
        HBoxContainer keys = UiTheme.HBox(hint, 8);
        foreach ((string key, string does) in new[] { ("WASD", "move"), ("Space", "dodge"), ("Esc", "pause") })
        {
            keys.AddChild(UiTheme.KeyCap(key));
            keys.AddChild(UiTheme.Label(does + " ", UiTheme.Letter.Text, UiTheme.Tone.Dim));
        }

        keys.AddChild(UiTheme.Label("Skills fire on their own", UiTheme.Letter.Text, UiTheme.Tone.Dim));
        _controlsHint = hint;
        State.Toast += ShowToast;

        Director.Announced += ShowBanner;
        Director.BossSpawned += OnBossSpawned;

        // Evolutions (docs/design/survival-roadmap.md -> M5): the slot's mark, and a banner.
        SkillSlotView.EvolutionReady = skill => IsInstanceValid(Build) && Build.EvolutionReady(skill);
        Build.Evolved += (skill, evo) => ShowBanner($"{skill.Definition.DisplayName} evolves", $"{evo.Name}: {evo.Description}", Ink.Ochre.Light);
    }

    public override void _EnterTree() => RiftChallenges.Completed += OnChallenge;

    public override void _ExitTree()
    {
        SkillSlotView.EvolutionReady = null;
        RiftChallenges.Completed -= OnChallenge;
    }

    /// <summary>A Rift challenge completed (docs/design/survival-roadmap.md -> M7).</summary>
    private void OnChallenge(ChallengeDef c) => ShowToast($"Challenge complete: {c.Title}. {c.RewardText}", UiTheme.GoodInk);


    private void BuildRewardPanel(Control root)
    {
        _rewardPanel = new PanelContainer { Name = "RewardPanel", Position = new Vector2(1000f, 60f), CustomMinimumSize = new Vector2(260f, 0f), Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        _rewardPanel.AddThemeStyleboxOverride("panel", new InkBox((c, r) => Ink.Blot(c, r, 35, 12f), 16f, 12f));
        root.AddChild(_rewardPanel);
        VBoxContainer box = UiTheme.VBox(_rewardPanel, 0);
        _rwTitle = UiTheme.Label("", UiTheme.Letter.Lead);
        _rwLine1 = UiTheme.Label("");
        _rwLine2 = UiTheme.Label("", UiTheme.Letter.Text, UiTheme.Tone.Dim);
        _rwBar = UiTheme.Bar(Ink.Bone.Base, 8f);
        _rwNext = UiTheme.Label("", UiTheme.Letter.Text, UiTheme.Tone.Dim);
        box.AddChild(_rwTitle);
        box.AddChild(_rwLine1);
        box.AddChild(_rwLine2);
        UiTheme.Gap(box, 8f);
        box.AddChild(_rwBar);
        UiTheme.Gap(box, 4f);
        box.AddChild(_rwNext);
        box.AddChild(UiTheme.Label("Leave through the portal, or with Esc", UiTheme.Letter.Text, UiTheme.Tone.Dim));
        foreach (Node node in box.GetChildren())
        {
            ((Control)node).MouseFilter = Control.MouseFilterEnum.Ignore;
        }
    }

    private bool _rewardPreview;

    /// <summary>HUD edit mode: the panel shows a sample so it can be placed before the Colossus falls.</summary>
    private void PreviewReward(bool on)
    {
        _rewardPreview = on;
        if (on)
        {
            RunRewards sample = RunRewards.Preview(600f, 3, 300, true);
            _rwTitle.Text = $"Reward tier {RunRewards.Roman(sample.Tier)}";
            _rwLine1.Text = $"{sample.Gold:N0} gold, {sample.OrbCount} orbs";
            _rwLine2.Text = $"{sample.Choices} cards, keep {sample.Keep}, item level {sample.ItemLevel}";
            _rwNext.Text = sample.NextTierText;
            _rwBar.Value = 0.6f;
        }

        _rewardPanel.Visible = on || Director.ColossusDefeated;
    }

    private string GaugeRewardLine()
    {
        RunRewards r = CurrentReward();
        return $"Reward tier {RunRewards.Roman(Mathf.Max(1, r.Tier))}, next at {UiTheme.FormatTime(r.NextTierAt)}";
    }

    private RunRewards CurrentReward() => RunRewards.Preview(State.Elapsed, State.BossesKilled, State.Kills, Director.ColossusDefeated, State.Difficulty);

    /// <summary>Four times a second: the reward as it stands, the bar to the next tier, a toast and a flash on a new tier.</summary>
    private void UpdateReward(float dt)
    {
        _rewardPanel.Visible = Director.ColossusDefeated || _rewardPreview;
        if (_rwFlash > 0f)
        {
            _rwFlash -= dt;
            UiTheme.SetTone(_rwTitle, _rwFlash > 0f ? UiTheme.Tone.Accent : UiTheme.Tone.Normal, UiTheme.Letter.Lead);
        }

        _rwRefresh -= dt;
        if (!Director.ColossusDefeated || _rwRefresh > 0f)
        {
            return;
        }

        _rwRefresh = 0.25f;
        RunRewards r = CurrentReward();
        _rwTitle.Text = $"Reward tier {RunRewards.Roman(Mathf.Max(1, r.Tier))}";
        _rwLine1.Text = $"{r.Gold:N0} gold, {r.OrbCount} orbs";
        _rwLine2.Text = r.ItemsEarned ? $"{r.Choices} cards, keep {r.Keep}, item level {r.ItemLevel}" : $"No item yet, item level {r.ItemLevel}";
        float from = Mathf.Max(RunRewards.TierStart(Mathf.Max(1, r.Tier)), r.Tier <= 1 ? Director.ColossusTime : 0f);
        _rwBar.Value = Mathf.Clamp((State.Elapsed - from) / Mathf.Max(1f, r.NextTierAt - from), 0f, 1f);
        _rwNext.Text = r.NextTierText;
        if (_rwTier > 0 && r.Tier > _rwTier)
        {
            ShowToast(RunRewards.TierToast(r.Tier), Ink.White);
            Core.Sfx.Play(this, "levelup", -8f);
            _rwFlash = 1.2f;
        }

        _rwTier = r.Tier;
    }

    public void ShowBanner(string title, string subtitle, Color color) => _banner.Say(title, subtitle, 3f, color);

    public void ShowToast(string text, Color color) => _toast.Say(text, seconds: 2.2f, color: color);

    /// <summary>The right-hand bar of the life-only cluster: the danger level,
    /// filling towards the next one, and what is coming.</summary>
    public PlayerHudBar.SideGauge? DangerGauge()
    {
        float t = State.Elapsed;
        int danger = RunDirector.Danger(t);
        float frac = t / 60f - Mathf.Floor(t / 60f);
        string next = Director.Surging ? "A surge: the horde presses in"
            : Director.InOnslaught ? "The Onslaught: hold until the Colossus wakes"
            : Director.ColossusDefeated ? GaugeRewardLine() + (Director.EndlessStarted && Director.NextMilestone > 0 ? $", chest at {Director.NextMilestone} min deep" : "")
            : t < Director.HeraldTime ? $"Bone Herald in {UiTheme.FormatTime(Director.HeraldTime - t)}"
            : t < Director.ColossusTime ? $"Ember Colossus in {UiTheme.FormatTime(Director.ColossusTime - t)}"
            : "The Ember Colossus";
        // Amber early, blood red as it climbs.
        float heat = Mathf.Clamp((danger - 1) / 10f, 0f, 1f);
        Color color = Ink.Ochre.Base.Lerp(Ink.Red.Base, heat);
        // Tier, Fear cards and Greed (docs/design/survival-roadmap.md -> M3, M4): the gauge says why it is harder.
        string extra = State.Difficulty.Describe();
        string title = extra.Length > 0 ? $"Danger {danger}, {extra}" : $"Danger {danger}";
        return new PlayerHudBar.SideGauge(title, next, frac, Ink.Ramp.Of(color));
    }

    private void OnBossSpawned(Node2D boss)
    {
        if (boss is not BossEnemy b)
        {
            return;
        }

        _boss = b;
        b.MechanicCalled += (text, _) => _callout.Say(text, seconds: 2.2f, color: Ink.OnRed);
        b.PhaseChanged += (_, message) => ShowBanner($"Phase {b.Phase}", message, Ink.White);
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _xpBar.Value = State.ExperienceFraction;
        _levelLabel.Text = $"Level {State.Level}";
        _timerLabel.Text = UiTheme.FormatTime(State.Elapsed);
        float toBoss = (Director.ColossusTime - State.Elapsed);
        UiTheme.SetTone(_timerLabel, toBoss is > 0f and < 30f ? UiTheme.Tone.Bad : UiTheme.Tone.Normal, UiTheme.Letter.Figure);
        _killsLabel.Text = $"{State.Kills:N0} {(State.Kills == 1 ? "kill" : "kills")}";

        float hintAlpha = Mathf.Clamp((25f - State.Elapsed) / 3f, 0f, 1f);
        _controlsHint.Visible = hintAlpha > 0f;
        _controlsHint.Modulate = new Color(1f, 1f, 1f, hintAlpha);

        UpdateSkills();
        UpdateReward(dt);
    }

    private void UpdateSkills()
    {
        // Survival: everything auto-casts, so no key labels; half the skills each side of the mirror.
        _skillRow.Show(Build.Skills.Select(skill => ("", (SkillInstance?)skill)).ToList());
        var input = Player.GetNodeOrNull<PlayerSkillInput>("PlayerSkillInput");
        _skillRow.Cooldowns(skill =>
        {
            // The auto-cast timer is what the player waits on in the Rift.
            float auto = 0f;
            if (input is not null)
            {
                foreach (SkillSlotId slot in new[] { SkillSlotId.Lmb, SkillSlotId.Rmb, SkillSlotId.Slot1, SkillSlotId.Slot2, SkillSlotId.Slot3, SkillSlotId.Slot4 })
                {
                    if (Player.SkillUser.GetSkill(slot) == skill)
                    {
                        auto = input.AutoCastFraction(slot);
                    }
                }
            }

            return Mathf.Max(Player.SkillUser.CooldownFraction(skill), auto);
        });
    }

}
