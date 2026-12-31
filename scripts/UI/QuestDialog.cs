#nullable enable
using System;
using Godot;
using ArpgGame.Items;
using ArpgGame.Quests;
using ArpgGame.World;

namespace ArpgGame.UI;

/// <summary>
/// The quest dialogue — docs/design/quests.md -> "The quest dialogue". Opens when you press F
/// at a station that has something to say: the explanation of a new quest (primary: open the
/// station on the tab that teaches it) or, with the objective met, the turn-in (primary:
/// claim the reward). Enter or, after a short guard so the E that opened it cannot also
/// confirm it, E presses the primary button; Esc is "Later".
/// </summary>
public partial class QuestDialog : ModalPanel
{
    /// <summary>The E that opened the dialogue is ignored for this long.</summary>
    public const double KeyGuardSeconds = 0.35;

    protected override string Title => "Quest";

    protected override bool ShowHeader => false;

    // 680 wide; the height is whatever the text needs (a turn-in is short, an explanation fills the screen).
    protected override Vector2 FrameSize => new(680f, 0f);

    /// <summary>The quest shown (null when closed).</summary>
    public QuestDef? Quest { get; private set; }

    /// <summary>Turn-in mode (objective met) rather than the explanation of a new quest.</summary>
    public bool TurnInMode { get; private set; }

    /// <summary>The primary button's text, for tests and captures.</summary>
    public string PrimaryText { get; private set; } = "";

    private Action? _primary;
    private ulong _openedAt;
    private VBoxContainer _content = null!;
    private bool _acting;

    protected override void Build(VBoxContainer body)
    {
        _content = UiTheme.VBox(body, 16);
        _content.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
    }

    /// <summary>
    /// Shows <paramref name="quest"/>; <paramref name="primary"/> runs when the primary button
    /// is pressed (after the dialogue has closed itself).
    /// </summary>
    public void Show(QuestDef quest, bool turnIn, QuestContext? ctx, Action primary)
    {
        Quest = quest;
        TurnInMode = turnIn;
        _primary = primary;
        _acting = false;
        _context = ctx;
        if (IsOpen)
        {
            Refresh();
        }
        else
        {
            Open();
        }

        _openedAt = Time.GetTicksMsec();
    }

    private QuestContext? _context;

    /// <summary>Presses the primary button (Enter, E after the guard, or a click).</summary>
    public void PressPrimary()
    {
        if (!IsOpen || _acting)
        {
            return;
        }

        _acting = true;
        Action? action = _primary;
        Close();
        action?.Invoke();
    }

    public override void Refresh()
    {
        ClearChildren(_content);
        if (Quest is not { } q)
        {
            return;
        }

        HBoxContainer head = UiTheme.HBox(_content, 20);
        head.AddChild(Portrait(q));
        VBoxContainer titles = UiTheme.VBox(head, 0);
        titles.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        titles.AddChild(UiTheme.Label(TurnInMode ? "Quest complete" : "New quest", UiTheme.Letter.Text, TurnInMode ? UiTheme.Tone.Good : UiTheme.Tone.Accent));
        titles.AddChild(UiTheme.Label(q.Title, UiTheme.Letter.Head));
        titles.AddChild(UiTheme.Label(HideoutCatalog.Prop(q.Station)?.Name ?? q.Speaker, UiTheme.Letter.Text, UiTheme.Tone.Dim));

        // What the station says, on its sheet; it scrolls when it is longer than the screen allows.
        UiTheme.Sheet(_content, out VBoxContainer page, 24f, 8, 103);
        string text = TurnInMode ? q.TurnIn : q.Explain(_context ?? new QuestContext { Character = Characters.CharacterData.Create("", "warrior") });
        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(TextWidth, 0f), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        page.AddChild(scroll);
        RichTextLabel said = QuestGlyphs.Page(text, TextWidth - 12f);
        said.MinimumSizeChanged += () => scroll.CustomMinimumSize = new Vector2(TextWidth, Mathf.Min(280f, said.GetCombinedMinimumSize().Y));
        scroll.AddChild(said);

        var facts = new GridContainer { Columns = 2 };
        facts.AddThemeConstantOverride("h_separation", 24);
        facts.AddThemeConstantOverride("v_separation", 12);
        _content.AddChild(facts);
        if (!TurnInMode)
        {
            Label what = UiTheme.Label("Objective", UiTheme.Letter.Text, UiTheme.Tone.Dim);
            what.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
            facts.AddChild(what);
            VBoxContainer lines = UiTheme.VBox(facts, 0);
            lines.AddChild(UiTheme.Label(q.Objective));
            lines.AddChild(UiTheme.Wrapped(q.Hint, 520f, UiTheme.Tone.Dim));
        }

        Label earned = UiTheme.Label("Reward", UiTheme.Letter.Text, UiTheme.Tone.Dim);
        earned.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        facts.AddChild(earned);
        QuestRewardRow.Build(facts, q, _context, TurnInMode ? 32f : 24f);

        HBoxContainer buttons = UiTheme.HBox(_content, 16);
        buttons.Alignment = BoxContainer.AlignmentMode.End;
        PrimaryText = TurnInMode ? "Claim reward" : q.OpenText;
        Button later = UiTheme.Button("Later", Close, 120f);
        later.FocusMode = Control.FocusModeEnum.None;
        buttons.AddChild(later);
        Button primary = UiTheme.PrimaryButton(PrimaryText, PressPrimary, 260f);
        primary.FocusMode = Control.FocusModeEnum.None;
        buttons.AddChild(primary);
    }

    private const float PortraitSize = 112f, TextWidth = 592f;

    private static Control Portrait(QuestDef q)
    {
        switch (q.Station)
        {
            case "merchant":
                return UiTheme.Portrait("paladin", PortraitSize);
            case "forge":
                return UiTheme.Portrait("sage", PortraitSize);
            case "escaldon":
                return UiTheme.Portrait("assassin", PortraitSize);
            case "arehucaz":
                return UiTheme.Portrait("arehucaz", PortraitSize);
        }

        Texture2D? tex = ResourceLoader.Exists($"res://assets/ui/mapicons/map_{q.Station}.png") ? GD.Load<Texture2D>($"res://assets/ui/mapicons/map_{q.Station}.png") : null;
        var frame = new PanelContainer { CustomMinimumSize = new Vector2(PortraitSize, PortraitSize), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        frame.AddThemeStyleboxOverride("panel", new InkBox((c, r) =>
        {
            Ink.Rect(c, r, Ink.Raised);
            Ink.Frame(c, r, Ink.Knot);
        }));
        frame.AddChild(UiTheme.PixelIcon(tex, 80f));
        return frame;
    }

    public override void _Process(double delta)
    {
        base._Process(delta);
        if (!IsOpen)
        {
            return;
        }

        bool guarded = Time.GetTicksMsec() - _openedAt < (ulong)(KeyGuardSeconds * 1000.0);
        if (Input.IsActionJustPressed("ui_accept") || (!guarded && Input.IsActionJustPressed("interact")))
        {
            PressPrimary();
        }
    }

    protected override void OnClosed()
    {
        _primary = null;
    }
}
