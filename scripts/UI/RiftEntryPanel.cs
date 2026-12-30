#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using ArpgGame.Core;
using ArpgGame.Run;

namespace ArpgGame.UI;

/// <summary>
/// The Survival Rift's entry panel — docs/design/survival-roadmap.md -> M4: the tier (1 up to one
/// above the highest cleared, account-wide) and up to three Fear cards, each harder in one way
/// and +20 % to every reward. Opened by the hideout portal and the Mirror's "Enter the Survival
/// Rift". "Enter" hands a <see cref="Net.RiftSpec"/> to <see cref="Enter"/> (solo: straight in;
/// a party: the proposal).
/// </summary>
public partial class RiftEntryPanel : ModalPanel
{
    public Action<Net.RiftSpec>? Enter { get; set; }

    protected override string Title => "The Survival Rift";

    protected override Vector2 FrameSize => new(1180f, 640f);

    private GridContainer _tiers = null!;
    private VBoxContainer _fears = null!;
    private Label _fearCount = null!;
    private VBoxContainer _tierInfo = null!;
    private Control _challengePage = null!;
    private VBoxContainer _challenges = null!;
    private Label _challengeCount = null!;

    /// <summary>The tier chosen (tests, captures).</summary>
    public int Tier { get; private set; } = 1;

    /// <summary>The Fear cards chosen (tests, captures).</summary>
    public List<string> Fears { get; } = new();

    private int Unlocked => Profile.Get(this)?.RiftTierUnlocked ?? 1;

    protected override void Build(VBoxContainer body)
    {
        body.AddChild(UiTheme.Label("Survive the waves, slay the Ember Colossus, then stay as long as you dare. A harder Rift pays more", UiTheme.Letter.Text, UiTheme.Tone.Dim));
        HBoxContainer columns = UiTheme.HBox(body, 28);
        columns.SizeFlagsVertical = Control.SizeFlags.ExpandFill;

        VBoxContainer left = UiTheme.VBox(columns, 8);
        left.AddChild(UiTheme.Label("Tier"));
        _tiers = new GridContainer { Columns = 5 };
        _tiers.AddThemeConstantOverride("h_separation", 8);
        _tiers.AddThemeConstantOverride("v_separation", 8);
        left.AddChild(_tiers);
        UiTheme.Gap(left, 8f);
        _tierInfo = UiTheme.VBox(left, 4);
        left.AddChild(new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill });
        InkButton enter = UiTheme.PrimaryButton("Enter the Rift", Go, 312f);
        enter.Name = "EnterRift";
        left.AddChild(enter);

        VBoxContainer right = UiTheme.VBox(columns, 8);
        right.CustomMinimumSize = new Vector2(400f, 0f);
        _fearCount = UiTheme.Label("");
        HBoxContainer fearHead = UiTheme.HBox(right, 12);
        _fearCount.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        fearHead.AddChild(_fearCount);
        fearHead.AddChild(UiTheme.Label($"+{Mathf.RoundToInt(RiftDifficulty.FearReward * 100)}% rewards each", UiTheme.Letter.Text, UiTheme.Tone.Dim));
        _fears = UiTheme.VBox(right, 4);

        // Rift challenges (docs/design/survival-roadmap.md -> M7), on the page they are read from.
        PanelContainer page = UiTheme.Sheet(columns, out VBoxContainer third, 24f, 8, 71);
        page.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _challengeCount = UiTheme.Label("Challenges", UiTheme.Letter.Lead);
        third.AddChild(_challengeCount);
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        third.AddChild(scroll);
        _challenges = UiTheme.VBox(scroll, 4);
        _challenges.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _challengePage = page;
    }

    public override void Refresh()
    {
        Tier = Mathf.Clamp(Tier, 1, Unlocked);
        foreach (Node c in _tiers.GetChildren())
        {
            _tiers.RemoveChild(c);
            c.QueueFree();
        }

        for (int t = 1; t <= RiftDifficulty.MaxTier; t++)
        {
            int tier = t;
            InkButton b = UiTheme.Button(t.ToString(), () => { Tier = tier; Refresh(); }, 56f);
            b.Name = $"Tier{t}";
            b.Disabled = t > Unlocked;
            b.Chosen = t == Tier;
            UiTheme.InstantTooltip(b, () => tier > Unlocked ? $"Slay the Ember Colossus on tier {tier - 1} to open it" : $"Tier {tier}");
            _tiers.AddChild(b);
        }

        foreach (Node c in _fears.GetChildren())
        {
            _fears.RemoveChild(c);
            c.QueueFree();
        }

        foreach (FearDefinition fear in RiftDifficulty.AllFears)
        {
            FearDefinition f = fear;
            bool on = Fears.Contains(f.Id);
            InkButton b = UiTheme.Row(f.Name, () => ToggleFear(f.Id), 56f);
            b.Name = $"Fear_{f.Id}";
            b.Sub = f.Description.TrimEnd('.');
            b.Chosen = on;
            b.Disabled = !on && Fears.Count >= RiftDifficulty.MaxFears;
            _fears.AddChild(b);
        }

        _fearCount.Text = $"Fear cards, {Fears.Count} of {RiftDifficulty.MaxFears}";
        RefreshChallenges();
        RiftDifficulty d = Preview();
        foreach (Node c in _tierInfo.GetChildren())
        {
            _tierInfo.RemoveChild(c);
            c.QueueFree();
        }

        Row("Monster life", d.Life - 1f);
        Row("Monster damage", d.Damage - 1f);
        Row("Magic monsters", d.MagicChance);
        UiTheme.Gap(_tierInfo, 8f);
        Row("Gold and orbs", d.Gold - 1f);
        Row("Item rarity", d.RarityBonus);
        UiTheme.Pair(_tierInfo, "Item level", $"+{d.ItemLevelBonus}", d.ItemLevelBonus > 0 ? UiTheme.Tone.Normal : UiTheme.Tone.Dim);
        UiTheme.Gap(_tierInfo, 8f);
        int best = Profile.Get(this)?.RiftTierCleared ?? 0;
        UiTheme.Pair(_tierInfo, "Highest cleared", best > 0 ? $"Tier {best}" : "None yet", best > 0 ? UiTheme.Tone.Normal : UiTheme.Tone.Dim);

        void Row(string name, float more) =>
            UiTheme.Pair(_tierInfo, name, $"+{Mathf.RoundToInt(more * 100f)}%", more > 0.004f ? UiTheme.Tone.Normal : UiTheme.Tone.Dim);
    }

    private void RefreshChallenges()
    {
        foreach (Node c in _challenges.GetChildren())
        {
            _challenges.RemoveChild(c);
            c.QueueFree();
        }

        _challengePage.Visible = Features.RiftChallenges;
        Dictionary<string, int> progress = Profile.Get(this)?.RiftChallenges ?? new Dictionary<string, int>();
        int done = 0;
        foreach (ChallengeDef c in RiftChallenges.All)
        {
            bool complete = RiftChallenges.IsDone(progress, c);
            done += complete ? 1 : 0;
            HBoxContainer row = UiTheme.HBox(_challenges, 12);
            Label title = UiTheme.Label(c.Title);
            title.Name = $"Challenge_{c.Id}";
            title.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            row.AddChild(title);
            row.AddChild(UiTheme.Label(complete ? "Done" : c.Count > 1 ? $"{RiftChallenges.ProgressOf(progress, c)} of {c.Count}" : "", UiTheme.Letter.Text, complete ? UiTheme.Tone.Good : UiTheme.Tone.Dim));
            Label line = UiTheme.Wrapped($"{c.Description.TrimEnd('.')}. {c.RewardText}", 280f, UiTheme.Tone.Dim);
            _challenges.AddChild(line);
            UiTheme.Gap(_challenges, 8f);
        }

        _challengeCount.Text = $"Challenges, {done} of {RiftChallenges.All.Count}";
    }

    private void ToggleFear(string id)
    {
        if (!Fears.Remove(id) && Fears.Count < RiftDifficulty.MaxFears)
        {
            Fears.Add(id);
        }

        Refresh();
    }

    /// <summary>Picks a tier and Fear cards (tests, captures).</summary>
    public void Choose(int tier, IEnumerable<string> fears)
    {
        Tier = tier;
        Fears.Clear();
        Fears.AddRange(fears.Where(id => RiftDifficulty.FindFear(id) is not null).Distinct().Take(RiftDifficulty.MaxFears));
        Refresh();
    }

    private RiftDifficulty Preview()
    {
        var d = new RiftDifficulty { Tier = Tier };
        d.Fears.AddRange(Fears.Select(RiftDifficulty.FindFear).Where(f => f is not null)!);
        return d;
    }

    /// <summary>The spec "Enter" sends.</summary>
    public Net.RiftSpec Spec => Net.RiftSpec.SurvivalRift(Tier, Fears);

    private void Go()
    {
        Net.RiftSpec spec = Spec;
        Close();
        Enter?.Invoke(spec);
    }
}
