#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using ArpgGame.Core;
using ArpgGame.Items;
using ArpgGame.Progression;
using ArpgGame.Run;

namespace ArpgGame.UI;

/// <summary>
/// End of run — docs/design/menus.md -> "Results" and docs/design/run.md ->
/// "Rewards". Shows how the run went and offers a choice of three pieces of
/// gear rolled through the normal item pipeline; the one picked goes to the
/// persistent inventory. Better runs (more time, bosses killed, victory) roll
/// higher item levels and better rarities — the run feeds the character.
/// </summary>
public partial class ResultsScreen : CanvasLayer
{
    public Action? OnHideout { get; set; }
    public Action? OnMenu { get; set; }

    /// <summary>The results are on screen (tests).</summary>
    public bool Showing => _root?.Visible == true;

    private Control _root = null!;
    private VBoxContainer _box = null!;
    private HBoxContainer _rewards = null!;
    private Label _rewardHint = null!;
    private int _claimed;
    private int _keep = 1;

    /// <summary>The last reward claimed and where it went (tests, captures).</summary>
    public Profile.RewardClaim? LastClaim { get; private set; }

    /// <summary>The hint above the item cards (tests, captures).</summary>
    public string RewardHint => _rewardHint?.Text ?? "";

    /// <summary>Claims item card <paramref name="index"/> as if clicked (tests, captures).</summary>
    public void ClaimIndex(int index)
    {
        if (index >= 0 && index < _rewards.GetChildCount() && _rewards.GetChild(index) is Button b)
        {
            b.EmitSignal(BaseButton.SignalName.Pressed);
        }
    }

    /// <summary>Item cards on offer (tests).</summary>
    public int RewardCount => _rewards?.GetChildCount() ?? 0;

    public override void _Ready()
    {
        Layer = 25;
        ProcessMode = ProcessModeEnum.Always;
        _root = UiTheme.FullRect(this);
        _root.Visible = false;
    }

    public void ShowResults(RunState state, RunBuild build, RunRewards? rewards = null)
    {
        var rng = new RandomNumberGenerator();
        rng.Randomize();
        rewards ??= RunRewards.For(state.Elapsed, state.BossesKilled, state.Kills, state.Victory, rng, state.Difficulty);
        _keep = rewards.Keep;
        GetTree().Paused = true;
        _root.Visible = true;
        UiTheme.Dim(_root, 0.7f);
        CenterContainer center = UiTheme.Center(_root);
        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", UiTheme.Blot(20f, 40f, 23));
        center.AddChild(panel);
        _box = UiTheme.VBox(panel, 12);

        // How it ended, and the run in numbers at its right.
        HBoxContainer head = UiTheme.HBox(_box, 28);
        VBoxContainer ended = UiTheme.VBox(head, 4);
        ended.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        ended.AddChild(UiTheme.Label(state.Victory ? "Victory" : "You have fallen", UiTheme.Letter.Title, state.Victory ? UiTheme.Tone.Normal : UiTheme.Tone.Accent));
        if (state.Victory && state.Fell)
        {
            // Falling in the endless phase is still a win: the Colossus was already down.
            Label fell = UiTheme.Label($"You fell at {UiTheme.FormatTime(state.Elapsed)} in the endless phase. The reward is yours");
            fell.Name = "FellSubtitle";
            ended.AddChild(fell);
        }

        foreach ((string number, string of) in new[]
        {
            (UiTheme.FormatTime(state.Elapsed), "survived"),
            ($"{state.Level}", "level"),
            ($"{state.Kills:N0}", state.Kills == 1 ? "kill" : "kills"),
            ($"{state.ElitesKilled:N0}", state.ElitesKilled == 1 ? "elite" : "elites"),
            ($"{state.BossesKilled:N0}", state.BossesKilled == 1 ? "boss" : "bosses"),
            ($"{state.ChestsOpened:N0}", state.ChestsOpened == 1 ? "chest" : "chests"),
            ($"{state.GoldCollected:N0}", "gold found"),
        })
        {
            VBoxContainer figure = UiTheme.VBox(head, 0);
            figure.AddChild(UiTheme.Label(number, UiTheme.Letter.Lead));
            figure.AddChild(UiTheme.Label(of, UiTheme.Letter.Text, UiTheme.Tone.Dim));
        }

        string played = LevelUpScreen.BuildSummary(build);
        if (state.Difficulty.Describe() is { Length: > 0 } difficulty)
        {
            // docs/design/survival-roadmap.md -> M4: the tier and Fear cards it was played on.
            played = $"Played on {difficulty}\n{played}";
        }

        _box.AddChild(UiTheme.Wrapped(played, 900f, UiTheme.Tone.Dim));
        _box.AddChild(CurrencyRow(rewards));

        HBoxContainer ask = UiTheme.HBox(_box, 24);
        _rewardHint = UiTheme.Label(rewards.ItemsEarned ? KeepText(rewards.Keep) : rewards.NoItemReason, UiTheme.Letter.Text, rewards.ItemsEarned ? UiTheme.Tone.Normal : UiTheme.Tone.Dim);
        _rewardHint.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _rewardHint.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        ask.AddChild(_rewardHint);
        if (state.Victory && state.Elapsed > 0f && rewards.Choices < 5)
        {
            // A hint at why staying in the endless phase pays (dropped at five cards: nothing left to add).
            ask.AddChild(UiTheme.Label("Every minute survived pays more", UiTheme.Letter.Text, UiTheme.Tone.Dim));
        }

        _rewards = UiTheme.HBox(_box, 12);
        // Up to five cards: narrow them so they always fit the screen.
        float cardWidth = Mathf.Min(292f, (1168f - 12f * (rewards.Choices - 1)) / Mathf.Max(1, rewards.Choices));
        foreach (EquipmentItem item in RollRewards(rewards))
        {
            _rewards.AddChild(RewardCard(item, Ink.Snap(cardWidth)));
        }

        HBoxContainer buttons = UiTheme.HBox(_box, 16);
        InkButton hideout = UiTheme.PrimaryButton("Return to hideout", () => { });
        InkButton menu = UiTheme.Button("Main menu", () => { }, 160f);
        hideout.Pressed += () => LeaveOrConfirm(hideout, OnHideout);
        menu.Pressed += () => LeaveOrConfirm(menu, OnMenu);
        buttons.AddChild(hideout);
        buttons.AddChild(menu);
        Core.Sfx.Play(this, state.Victory ? "victory" : "defeat");
    }

    /// <summary>Leaving before choosing forfeits the reward: the first press asks
    /// (docs/design/menus.md -> "Results"), the second leaves.</summary>
    private void LeaveOrConfirm(InkButton button, Action? next)
    {
        bool unclaimed = _claimed < _keep && _rewards.GetChildCount() > 0;
        if (unclaimed && !button.HasMeta("confirm"))
        {
            button.SetMeta("confirm", true);
            button.Text = "Leave without an item?";
            _rewardHint.Text = _claimed == 0
                ? "You haven't chosen an item yet. Press again to leave without one"
                : $"{_keep - _claimed} more to choose. Press again to leave without them";
            return;
        }

        Leave(next);
    }

    /// <summary>Public for tests and scripts.</summary>
    public void Leave(Action? next)
    {
        GetTree().Paused = false;
        next?.Invoke();
    }

    private static string KeepText(int keep) => keep == 1 ? "Choose one item to keep" : $"Choose {keep} items to keep";

    /// <summary>The gold and an icon per orb earned (already in the wallet).</summary>
    private static Control CurrencyRow(RunRewards rewards)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 20);
        Earned("gold", $"{rewards.Gold:N0} gold");
        foreach (IGrouping<string, string> group in rewards.Orbs.GroupBy(o => o))
        {
            Earned(group.Key, $"{group.Count()} {Crafting.Find(group.Key)?.Name ?? group.Key}");
        }

        void Earned(string currency, string text)
        {
            HBoxContainer one = UiTheme.HBox(row, 8);
            one.AddChild(UiTheme.PixelIcon(ItemArt.ForCurrency(currency), 32f));
            Label name = UiTheme.Label(text);
            name.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            one.AddChild(name);
        }

        return row;
    }

    public static List<EquipmentItem> RollRewards(RunRewards rewards)
    {
        var rng = new RandomNumberGenerator();
        rng.Randomize();
        var items = new List<EquipmentItem>();
        var usedBases = new HashSet<string>();
        for (int i = 0; i < rewards.Choices; i++)
        {
            EquipmentItem item;
            int guard = 0;
            do
            {
                item = ItemFactory.RollRandom(rewards.ItemLevel, DropSource.RiftReward, rewards.RarityMultiplier, rng);
            }
            while (!usedBases.Add(item.Base!.Id) && ++guard < 10);

            // Tier V and up guarantee some cards Rare or better (docs/design/run.md -> "Reward tiers"):
            // the first cards are re-rolled until they are, else made Rare outright.
            if (i < rewards.GuaranteedRare && item.Rarity < Rarity.Rare)
            {
                EquipmentItem? better = null;
                for (int tries = 0; tries < 40 && better is null; tries++)
                {
                    EquipmentItem candidate = ItemFactory.RollRandom(rewards.ItemLevel, DropSource.RiftReward, rewards.RarityMultiplier, rng);
                    if (candidate.Rarity >= Rarity.Rare)
                    {
                        better = candidate;
                    }
                    else
                    {
                        candidate.Free();
                    }
                }

                better ??= ItemFactory.Roll(item.Base!, Rarity.Rare, rewards.ItemLevel, rng);
                item.Free();
                item = better;
            }

            items.Add(item);
        }

        return items;
    }

    private Control RewardCard(EquipmentItem item, float width)
    {
        var card = new PaperCard(new Vector2(width, 240f), 60 + _rewards.GetChildCount()) { FocusMode = Control.FocusModeEnum.All };
        Texture2D? art = ItemArt.ForItem(item);
        TextureRect picture = UiTheme.PixelIcon(art is null ? null : ItemArt.Fit(art, 64) ?? art, 64f);
        picture.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        card.Head.AddChild(picture);
        card.OnInk(item.Descriptor.DisplayName, UiTheme.RarityColor(item.Rarity));
        // The tooltip text carries BBCode colour tags, same as the in-game tooltip, so it needs a RichTextLabel.
        var text = new RichTextLabel
        {
            BbcodeEnabled = true,
            Text = ItemTooltipText.Build(item, false, hint: false, name: false).Replace(ItemTooltipText.Separator + "\n", ""),
            FitContent = true,
            ScrollActive = false,
            CustomMinimumSize = new Vector2(card.Column, 0f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        card.Body.AddChild(text);
        card.Pressed += () => Claim(item, card);
        return card;
    }

    private void Claim(EquipmentItem item, PaperCard card)
    {
        if (_claimed >= _keep || card.Disabled)
        {
            return;
        }

        Profile? profile = Profile.Get(this);
        if (profile is null)
        {
            _rewardHint.Text = "No profile to keep the item in";
            return;
        }

        // A full inventory is no reason to lose a reward: it goes to Pending items
        // (docs/design/items.md -> "Pending items"), opened from the hideout stash.
        Profile.RewardClaim claim = profile.ClaimReward(item);
        if (!claim.Stored)
        {
            _rewardHint.Text = "That item could not be stored";
            return;
        }

        _claimed++;
        Core.Sfx.Play(this, "pickup");
        card.Disabled = true;
        card.Chosen = true;
        int left = _keep - _claimed;
        string where = claim.ToOverflow
            ? $"{item.Descriptor.DisplayName} sent to Pending items, your inventory is full. Take it from the stash in the hideout"
            : $"{item.Descriptor.DisplayName} added to your inventory";
        if (claim.SoldOldest is { } sold)
        {
            where += $"\nPending items was full: {sold.Descriptor.DisplayName}, the oldest, was sold for {claim.SoldFor} gold to make room";
            if (!sold.IsInsideTree())
            {
                sold.QueueFree();
            }
        }

        _rewardHint.Text = left > 0 ? $"{where}\n{left} more to choose" : where;
        LastClaim = claim;
        if (left > 0)
        {
            return;
        }

        foreach (Node child in _rewards.GetChildren())
        {
            if (child is PaperCard b)
            {
                b.Disabled = true;
                b.Modulate = b.Chosen ? Colors.White : new Color(1f, 1f, 1f, 0.35f);
            }
        }
    }
}
