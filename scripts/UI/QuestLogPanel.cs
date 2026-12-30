#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using ArpgGame.Core;
using ArpgGame.Quests;
using ArpgGame.World;

namespace ArpgGame.UI;

/// <summary>
/// The quest log (J) — docs/design/quests.md -> "The quest log". Left: Ready to turn in, Active
/// (new quests first) and Completed (collapsed). Right: the selected quest — what it teaches,
/// the objective as a checkbox, the rewards, and where to turn it in on a map of the town with
/// a "Walk there" button. Turning in is never done from here: you claim at the station,
/// which is what makes the "?" on the map mean something.
/// </summary>
public partial class QuestLogPanel : ModalPanel
{
    protected override string Title => "Quests";

    protected override Vector2 FrameSize => new(1080f, 0f);

    /// <summary>The hideout, when the log is opened there (its map and "Walk there"); null in realities.</summary>
    public Hideout? Hideout { get; set; }

    /// <summary>Set by whoever hosts the log: true keeps J from opening it (the town's edit mode).</summary>
    public Func<bool>? Blocked { get; set; }

    /// <summary>The quest whose detail is showing.</summary>
    public string? SelectedId { get; private set; }

    /// <summary>The Completed section is expanded.</summary>
    public bool CompletedOpen { get; private set; }

    /// <summary>The list as shown: section captions and quest ids in order (tests).</summary>
    public IReadOnlyList<string> Listing => _listing;

    /// <summary>The empty-state line is showing (tests).</summary>
    public bool ShowingEmpty { get; private set; }

    /// <summary>Text of the empty state.</summary>
    public const string EmptyText = "No quests yet. A quest appears when something new opens up in your town, and teaches you how it works.";

    private readonly List<string> _listing = new();
    private VBoxContainer _list = null!;
    private VBoxContainer _detail = null!;

    /// <summary>The turn-in strip (map and "Walk there"), outside the detail's scroll so the
    /// button is always on screen: inside it, a long explanation pushed it below the fold.</summary>
    private VBoxContainer _footer = null!;
    private Button? _walk;
    private string? _walkStation;

    /// <summary>The "Walk there" button is enabled (tests).</summary>
    public bool CanWalk => _walk is { Disabled: false };

    /// <summary>Where the "Walk there" button is on screen (tests click it for real).</summary>
    public Rect2 WalkButtonRect => _walk?.GetGlobalRect() ?? default;

    protected override void Build(VBoxContainer body)
    {
        HBoxContainer columns = UiTheme.HBox(body, 32);
        var listScroll = new ScrollContainer { CustomMinimumSize = new Vector2(ListWidth, 496f), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        columns.AddChild(listScroll);
        _list = UiTheme.VBox(listScroll, 0);
        _list.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;

        VBoxContainer right = UiTheme.VBox(columns, 12);
        right.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        PanelContainer sheet = UiTheme.Sheet(right, out VBoxContainer page, 24f, 8, 101);
        sheet.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        var detailScroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        page.AddChild(detailScroll);
        _detail = UiTheme.VBox(detailScroll, 8);
        _detail.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _footer = UiTheme.VBox(right, 8);
    }

    private const float ListWidth = 288f, TextWidth = 640f;

    /// <summary>Opens the log on a quest (a toast or a tracker row was clicked).</summary>
    public void OpenOn(string id)
    {
        SelectedId = id;
        if (IsOpen)
        {
            Refresh();
        }
        else if (!GetTree().Paused)
        {
            Open();
        }
    }

    protected override void OnClosed() => SelectedId = null;

    protected override void OnQuestsChanged() => Refresh();

    public override void Refresh()
    {
        ClearChildren(_list);
        ClearChildren(_detail);
        ClearChildren(_footer);
        _listing.Clear();
        _walk = null;
        _walkStation = null;
        var log = QuestService.Log(this).ToList();
        ShowingEmpty = log.Count == 0;
        if (log.Count == 0)
        {
            _list.AddChild(UiTheme.Label("Nothing here yet", UiTheme.Letter.Text, UiTheme.Tone.Dim));
            _detail.AddChild(UiTheme.Wrapped(EmptyText, TextWidth));
            return;
        }

        List<(QuestDef Def, QuestProgress Progress)> ready = log.Where(q => q.Progress.Status == QuestStatus.Ready).ToList();
        List<(QuestDef Def, QuestProgress Progress)> active = log.Where(q => q.Progress.Status is QuestStatus.New or QuestStatus.Active)
            .OrderBy(q => q.Progress.Status == QuestStatus.New ? 0 : 1).ToList();
        List<(QuestDef Def, QuestProgress Progress)> done = log.Where(q => q.Progress.Status == QuestStatus.Done).ToList();

        if (SelectedId is null || log.All(q => q.Def.Id != SelectedId))
        {
            SelectedId = ready.Concat(active).Concat(done).First().Def.Id;
        }

        AddSection($"Ready to turn in ({ready.Count})", ready, null);
        AddSection($"Active ({active.Count})", active, null);
        AddSection($"Completed ({done.Count})", done, () =>
        {
            CompletedOpen = !CompletedOpen;
            Refresh();
        });

        (QuestDef def, QuestProgress progress) = log.First(q => q.Def.Id == SelectedId);
        BuildDetail(def, progress);
    }

    private void AddSection(string caption, List<(QuestDef Def, QuestProgress Progress)> quests, Action? toggle)
    {
        if (quests.Count == 0 && toggle is null)
        {
            return;
        }

        _listing.Add(caption);
        _list.AddChild(new SectionHeader { Caption = caption, Collapsible = toggle is not null, Open = CompletedOpen, Toggle = toggle ?? (() => { }) });
        if (toggle is not null && !CompletedOpen)
        {
            return;
        }

        foreach ((QuestDef def, QuestProgress progress) in quests)
        {
            _listing.Add(def.Id);
            _list.AddChild(new ListRow
            {
                Quest = def,
                Status = progress.Status,
                Selected = def.Id == SelectedId,
                Pick = id =>
                {
                    SelectedId = id;
                    Refresh();
                },
            });
        }
    }

    // --- detail ---------------------------------------------------------------------------

    private void BuildDetail(QuestDef q, QuestProgress progress)
    {
        PropDef? station = HideoutCatalog.Prop(q.Station);
        Profile? profile = Profile.Get(this);
        PlacedProp? placed = profile?.Hideout.Find(q.Station);
        string quarter = placed is null ? "" : HideoutTown.QuarterOf(placed.Position);

        _detail.AddChild(UiTheme.Label(q.Title, UiTheme.Letter.Head));
        _detail.AddChild(UiTheme.Label($"From {station?.Name ?? q.Speaker}" + (quarter.Length > 0 ? $", {quarter.ToLowerInvariant()}" : ""), UiTheme.Letter.Text, UiTheme.Tone.Dim));

        QuestContext? ctx = profile is null ? null : QuestService.ContextOf(profile);
        string explanation = ctx is null ? "" : q.Explain(ctx);
        _detail.AddChild(QuestGlyphs.Page(explanation, TextWidth));
        string stationName = station?.Name ?? q.Speaker;
        bool finished = progress.Status == QuestStatus.Done, met = finished || progress.Status == QuestStatus.Ready;
        if (finished)
        {
            UiTheme.Rule(_detail);
            _detail.AddChild(UiTheme.Wrapped(q.TurnIn, TextWidth, UiTheme.Tone.Dim));
        }

        // Under the sheet, always in sight: the town map with the station ringed, what to do, what it
        // pays, and a button that walks there.
        HBoxContainer foot = UiTheme.HBox(_footer, 24);
        float room = TextWidth + 48f;
        PlacedProp? prop = Hideout is { } h && IsInstanceValid(h) ? h.Data.Find(q.Station) : null;
        if (prop is not null && !finished)
        {
            foot.AddChild(new TownMap { Hideout = Hideout!, Highlight = q.Station, Interactive = false, CustomMinimumSize = new Vector2(208f, 160f) });
            room -= 232f;
        }

        VBoxContainer side = UiTheme.VBox(foot, 12);
        side.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        HBoxContainer objective = UiTheme.HBox(side, 12);
        objective.AddChild(new CheckBox2 { Ticked = met });
        VBoxContainer lines = UiTheme.VBox(objective, 0);
        string count = q.Count > 1 ? $", {Math.Min(progress.Count, q.Count)} of {q.Count}" : "";
        lines.AddChild(UiTheme.Label(progress.Status == QuestStatus.Ready ? $"Done. Turn it in at {stationName}." : q.Objective + count, UiTheme.Letter.Text, met ? UiTheme.Tone.Good : UiTheme.Tone.Normal));
        lines.AddChild(UiTheme.Wrapped(q.Hint, room - 32f, UiTheme.Tone.Dim));

        HBoxContainer rewards = UiTheme.HBox(side, 16);
        rewards.AddChild(Caps(finished ? "Claimed" : "Reward"));
        QuestRewardRow.Build(rewards, q, ctx, 24f, finished ? UiTheme.Tone.Dim : UiTheme.Tone.Normal);
        if (finished)
        {
            return;
        }

        if (prop is null)
        {
            side.AddChild(UiTheme.Wrapped(quarter.Length > 0 ? $"Turn it in back in your hideout, at the {quarter.ToLowerInvariant()}." : $"Turn it in back in your hideout, at {stationName}.", room, UiTheme.Tone.Dim));
            return;
        }

        HBoxContainer go = UiTheme.HBox(side, 16);
        _walkStation = q.Station;
        _walk = UiTheme.PrimaryButton("Walk there", WalkThere, 160f);
        _walk.FocusMode = Control.FocusModeEnum.None;
        go.AddChild(_walk);
        go.AddChild(Caps($"{stationName}, {Mathf.RoundToInt(prop.Position.DistanceTo(Hideout!.Player.GlobalPosition) / 32f)} m away"));
    }

    private static Label Caps(string text)
    {
        Label l = UiTheme.Label(text, UiTheme.Letter.Text, UiTheme.Tone.Dim);
        l.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        return l;
    }

    /// <summary>Closes the log and walks to the turn-in station (the directory's walk).</summary>
    public void WalkThere()
    {
        if (_walkStation is not { } station || Hideout is not { } hideout || _walk is null || _walk.Disabled)
        {
            return;
        }

        Close();
        hideout.WalkTo(station);
    }

    // --- keys ---------------------------------------------------------------------------------

    public override void _Process(double delta)
    {
        base._Process(delta);
        if (!IsOpen)
        {
            return;
        }

        int step = Input.IsActionJustPressed("ui_down") ? 1 : Input.IsActionJustPressed("ui_up") ? -1 : 0;
        if (step != 0)
        {
            Move(step);
        }

        if (Input.IsActionJustPressed("ui_accept"))
        {
            WalkThere();
        }
    }

    /// <summary>Moves the selection through the quests the list shows.</summary>
    public void Move(int step)
    {
        List<string> ids = _listing.Where(l => QuestCatalog.Exists(l)).ToList();
        if (ids.Count == 0)
        {
            return;
        }

        int at = Math.Max(0, ids.IndexOf(SelectedId ?? ""));
        SelectedId = ids[Math.Clamp(at + step, 0, ids.Count - 1)];
        Refresh();
    }

    // --- controls -------------------------------------------------------------------------------

    private sealed partial class SectionHeader : Control
    {
        public string Caption = "";
        public bool Collapsible;
        public bool Open;
        public Action Toggle = () => { };

        public override void _Ready()
        {
            CustomMinimumSize = new Vector2(ListWidth - 12f, 32f);
            MouseFilter = Collapsible ? MouseFilterEnum.Stop : MouseFilterEnum.Ignore;
            if (Collapsible)
            {
                MouseDefaultCursorShape = CursorShape.PointingHand;
            }
        }

        public override void _GuiInput(InputEvent e)
        {
            if (Collapsible && e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
            {
                Toggle();
                AcceptEvent();
            }
        }

        public override void _Draw()
        {
            UiTheme.Write(this, new Vector2(0f, 6f + UiTheme.Ascent()), Caption, Ink.Quiet);
            if (Collapsible)
            {
                QuestGlyphs.DrawDisclosure(this, new Vector2(Size.X - 16f, Size.Y / 2f), Open, Ink.Quiet);
            }
        }
    }

    private sealed partial class ListRow : Control
    {
        public QuestDef Quest = null!;
        public QuestStatus Status;
        public bool Selected;
        public Action<string> Pick = _ => { };
        private bool _hover;

        public override void _Ready()
        {
            CustomMinimumSize = new Vector2(ListWidth - 12f, 48f);
            MouseFilter = MouseFilterEnum.Stop;
            MouseDefaultCursorShape = CursorShape.PointingHand;
            MouseEntered += () => { _hover = true; QueueRedraw(); };
            MouseExited += () => { _hover = false; QueueRedraw(); };
        }

        public override void _GuiInput(InputEvent e)
        {
            if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
            {
                Pick(Quest.Id);
                AcceptEvent();
            }
        }

        public override void _Draw()
        {
            Rid canvas = GetCanvasItem();
            if (Selected || _hover)
            {
                Ink.Stroke(canvas, new Rect2(Vector2.Zero, Size).Grow(-1f), Selected ? Ink.Red : Ink.Ash, 27, 10f);
            }

            var glyph = new Vector2(24f, Size.Y / 2f);
            if (Status == QuestStatus.Done)
            {
                QuestGlyphs.DrawCheck(this, new Rect2(glyph - new Vector2(9f, 9f), new Vector2(18f, 18f)), Selected ? Ink.OnRed : UiTheme.GoodInk);
            }
            else
            {
                QuestGlyphs.DrawMarker(this, glyph, 10f, Status switch { QuestStatus.Ready => QuestMarker.Ready, QuestStatus.New => QuestMarker.New, _ => QuestMarker.Active });
            }

            float y = (Size.Y - 2f * UiTheme.LineHeight) / 2f + UiTheme.Ascent();
            UiTheme.WriteWrapped(this, new Vector2(48f, y), Quest.Title, Selected ? Ink.OnRed : Status == QuestStatus.Done ? Ink.Quiet : Ink.White, Size.X - 60f, 1);
            UiTheme.WriteWrapped(this, new Vector2(48f, y + UiTheme.LineHeight), HideoutCatalog.Prop(Quest.Station)?.Name ?? Quest.Speaker, Selected ? Ink.OnRed with { A = 0.85f } : Ink.Quiet, Size.X - 60f, 1);
        }
    }

    /// <summary>The objective's checkbox: drawn, like every mark of the interface.</summary>
    private sealed partial class CheckBox2 : Control
    {
        public bool Ticked;

        public override void _Ready()
        {
            CustomMinimumSize = new Vector2(20f, 20f);
            SizeFlagsVertical = SizeFlags.ShrinkBegin;
            MouseFilter = MouseFilterEnum.Ignore;
        }

        public override void _Draw() =>
            QuestGlyphs.DrawCheckbox(this, new Rect2(0f, 0f, 20f, 20f), Ticked, Ink.Quiet);
    }
}
