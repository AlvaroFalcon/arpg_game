#nullable enable
using System.Linq;
using Godot;
using ArpgGame.Combat;

namespace ArpgGame.UI;

/// <summary>
/// The playground's DPS meter (docs/design/playground.md -> "DPS meter"): everything
/// <see cref="Owner"/> deals — hits, and damage over time (bleed, ignite, corruption,
/// detonations) — counted by <see cref="DpsTracker"/> and broken down by source. Damage to
/// anything but a player counts, overkill included; damage the owner takes does not.
/// </summary>
public partial class DpsMeter : PanelContainer
{
    public Player Owner = null!;

    public DpsTracker Tracker { get; } = new();

    private Label _big = null!;
    private Label _stats = null!;
    private VBoxContainer _rows = null!;
    private float _redraw;

    /// <summary>Game time, not wall-clock: on a slow frame the game slows down too, and DPS
    /// must be damage per second of game.</summary>
    private double _clock;

    private float Now => (float)_clock;

    public override void _PhysicsProcess(double delta) => _clock += delta;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Stop;
        AddThemeStyleboxOverride("panel", new InkBox((c, r) => Ink.Blot(c, r, 27, 12f), 16f, 12f));
        VBoxContainer box = UiTheme.VBox(this, 4);
        HBoxContainer head = UiTheme.HBox(box, 8);
        Label title = UiTheme.Label("Damage per second", UiTheme.Letter.Text, UiTheme.Tone.Dim);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        head.AddChild(title);
        head.AddChild(UiTheme.KeyCap("F3"));
        _big = UiTheme.Label("0", UiTheme.Letter.Figure);
        box.AddChild(_big);
        _stats = UiTheme.Label("", UiTheme.Letter.Text, UiTheme.Tone.Dim);
        // Wrap inside the panel's width instead of pushing it off the right edge.
        _stats.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _stats.CustomMinimumSize = new Vector2(236f, 0f);
        box.AddChild(_stats);
        _rows = UiTheme.VBox(box, 0);
        UiTheme.Gap(box, 4f);
        Button reset = UiTheme.Button("Reset", Tracker.Reset, 96f);
        reset.FocusMode = FocusModeEnum.None;
        reset.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        box.AddChild(reset);
        Health.AnyHitResolved += OnHit;
        Health.AnyResolvedDamage += OnResolved;
        Show();
        Redraw();
    }

    public override void _ExitTree()
    {
        Health.AnyHitResolved -= OnHit;
        Health.AnyResolvedDamage -= OnResolved;
    }

    /// <summary>Whether this damage is the owner's, dealt to something that is not a player.</summary>
    private bool Counts(Health target, Node2D? source) =>
        IsInstanceValid(Owner) && source == Owner && target.GetParent() is not Player;

    private void OnHit(Health target, DamagePayload payload, float taken)
    {
        if (Counts(target, payload.SourceActor))
        {
            Tracker.Add(Now, taken, payload.Skill?.DisplayName ?? "Other", hit: true, crit: payload.IsCrit);
        }
    }

    private void OnResolved(Health target, float amount, Node2D? source, string label)
    {
        if (Counts(target, source))
        {
            Tracker.Add(Now, amount, label);
        }
    }

    public override void _Process(double delta)
    {
        _redraw -= (float)delta;
        if (_redraw <= 0f && Visible)
        {
            _redraw = 0.25f;
            Redraw();
        }
    }

    private static string Short(float v) => v >= 1_000_000f ? $"{v / 1_000_000f:0.00}M" : v >= 10_000f ? $"{v / 1000f:0.0}k" : $"{v:N0}";

    private void Redraw()
    {
        DpsTracker t = Tracker;
        float now = Now;
        bool idle = t.Started && now - t.Last > DpsTracker.IdleReset;
        _big.Text = t.Started ? Short(idle ? t.FightDps : t.Recent(now)) : "0";
        UiTheme.SetTone(_big, idle || !t.Started ? UiTheme.Tone.Dim : UiTheme.Tone.Normal, UiTheme.Letter.Figure);
        _stats.Text = !t.Started
            ? "Hit something to start. A pause of 5 s starts a new fight."
            : $"{(idle ? "Last fight" : "Last 5 s")}, {Short(t.FightDps)} over {t.FightSeconds:0.0} s\n"
              + $"{Short(t.Total)} in total, best second {Short(t.PeakSecond)}\n"
              + $"{t.Hits} hits" + (t.Hits > 0 ? $", {100f * t.Crits / t.Hits:0}% critical" : "");
        foreach (Node n in _rows.GetChildren())
        {
            n.QueueFree();
        }

        foreach ((string label, float total) in t.Breakdown.Take(7))
        {
            float share = t.Total > 0f ? total / t.Total : 0f;
            HBoxContainer row = UiTheme.HBox(_rows, 8);
            Label name = UiTheme.Label(label);
            name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            name.ClipText = true;
            row.AddChild(name);
            row.AddChild(UiTheme.Label(Short(total / t.FightSeconds), UiTheme.Letter.Text, UiTheme.Tone.Dim));
            Label part = UiTheme.Label($"{share * 100f:0}%", align: HorizontalAlignment.Right);
            part.CustomMinimumSize = new Vector2(44f, 0f);
            row.AddChild(part);
            ProgressBar bar = UiTheme.Bar(Ink.Bone.Base, 6f);
            bar.Value = share;
            _rows.AddChild(bar);
        }
    }
}
