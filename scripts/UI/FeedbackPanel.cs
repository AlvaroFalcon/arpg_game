#nullable enable
using System;
using Godot;
using ArpgGame.Core;

namespace ArpgGame.UI;

/// <summary>
/// Esc menu → Send feedback (docs/design/menus.md -> "Feedback"). Pick a kind (bug,
/// idea, feature request), write a title and a description, optionally include the
/// game info, and "Open on GitHub" opens the project's new-issue page with all of it
/// filled in and the right label applied by the issue form; the player only presses
/// Submit there. "Copy text" puts the same report on the clipboard.
/// </summary>
public partial class FeedbackPanel : PanelContainer
{
    public event Action? Closed;

    public FeedbackKind Kind { get; private set; } = FeedbackKind.Bug;

    /// <summary>The last URL opened (tests and the status line).</summary>
    public string LastUrl { get; private set; } = "";

    /// <summary>Tests set this so nothing really opens a browser.</summary>
    public Action<string> OpenUrl { get; set; } = url => OS.ShellOpen(url);

    private readonly InkButton[] _kinds = new InkButton[3];
    private LineEdit _title = null!;
    private TextEdit _description = null!;
    private Label _extraLabel = null!;
    private TextEdit _extra = null!;
    private CheckBox _includeInfo = null!;
    private Label _info = null!;
    private Button _send = null!;
    private Label _status = null!;

    private static readonly (FeedbackKind Kind, string Text, string Hint)[] Kinds =
    {
        (FeedbackKind.Bug, "Bug", "Something broken: what happened, and what did you expect?"),
        (FeedbackKind.Idea, "Idea", "A thought about the game: balance, feel, art, anything."),
        (FeedbackKind.FeatureRequest, "Feature request", "Something you'd like the game to have."),
    };

    public static FeedbackPanel Create(Control parent)
    {
        var panel = new FeedbackPanel { Theme = UiTheme.Theme, CustomMinimumSize = new Vector2(640f, 0f) };
        parent.AddChild(panel);
        return panel;
    }

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        AddThemeStyleboxOverride("panel", UiTheme.Blot(28f));
        VBoxContainer box = UiTheme.VBox(this, 12);
        box.AddChild(UiTheme.Label("Send feedback", UiTheme.Letter.Title));

        HBoxContainer kinds = UiTheme.HBox(box, 12);
        for (int i = 0; i < Kinds.Length; i++)
        {
            FeedbackKind k = Kinds[i].Kind;
            _kinds[i] = UiTheme.Tab(Kinds[i].Text, () => SetKind(k));
            kinds.AddChild(_kinds[i]);
        }

        _title = UiTheme.Field("Title, in one line", 0f);
        _title.MaxLength = 120;
        _title.TextChanged += _ => Validate();
        box.AddChild(_title);
        _description = new TextEdit { CustomMinimumSize = new Vector2(0f, 120f), WrapMode = TextEdit.LineWrappingMode.Boundary };
        _description.TextChanged += Validate;
        box.AddChild(_description);
        _extraLabel = UiTheme.Label("", UiTheme.Letter.Text, UiTheme.Tone.Dim);
        box.AddChild(_extraLabel);
        _extra = new TextEdit { CustomMinimumSize = new Vector2(0f, 70f), WrapMode = TextEdit.LineWrappingMode.Boundary };
        box.AddChild(_extra);

        _includeInfo = UiTheme.Check("Include game info: version, system and where you are, nothing personal", true, on => _info.Visible = on);
        box.AddChild(_includeInfo);
        _info = UiTheme.Label(Feedback.GameInfo(this), UiTheme.Letter.Text, UiTheme.Tone.Dim);
        box.AddChild(_info);

        Label how = UiTheme.Wrapped("Opens the project's GitHub in your browser with everything filled in and tagged. You press Submit there; it needs a free GitHub account.", 640f, UiTheme.Tone.Dim);
        box.AddChild(how);

        HBoxContainer buttons = UiTheme.HBox(box, 20);
        _send = UiTheme.PrimaryButton("Open on GitHub", Send, 200f);
        buttons.AddChild(_send);
        buttons.AddChild(UiTheme.Button("Copy text", Copy, 140f));
        buttons.AddChild(UiTheme.Button("Back", Close, 120f));
        _status = UiTheme.Label("", UiTheme.Letter.Text, UiTheme.Tone.Good);
        box.AddChild(_status);

        SetKind(FeedbackKind.Bug);
        UiTheme.FocusLater(_title);
    }

    public void SetKind(FeedbackKind kind)
    {
        Kind = kind;
        for (int i = 0; i < Kinds.Length; i++)
        {
            bool on = Kinds[i].Kind == kind;
            _kinds[i].Chosen = on;
            if (on)
            {
                _description.PlaceholderText = Kinds[i].Hint;
            }
        }

        _extraLabel.Text = kind switch
        {
            FeedbackKind.Bug => "Steps to reproduce (optional)",
            FeedbackKind.FeatureRequest => "Why would it help? (optional)",
            _ => "",
        };
        _extraLabel.Visible = _extra.Visible = kind != FeedbackKind.Idea;
        Validate();
    }

    /// <summary>Fills the form (tests).</summary>
    public void Fill(string title, string description, string extra = "")
    {
        _title.Text = title;
        _description.Text = description;
        _extra.Text = extra;
        Validate();
    }

    private void Validate() => _send.Disabled = _title.Text.Trim().Length == 0 || _description.Text.Trim().Length == 0;

    private string Info => _includeInfo.ButtonPressed ? Feedback.GameInfo(this) : "";

    private string Extra => Kind == FeedbackKind.Idea ? "" : _extra.Text;

    public void Send()
    {
        if (_send.Disabled)
        {
            return;
        }

        LastUrl = Feedback.BuildUrl(Kind, _title.Text, _description.Text, Extra, Info);
        OpenUrl(LastUrl);
        _status.Text = "Opened in your browser: press Submit there. Thank you";
    }

    private void Copy()
    {
        DisplayServer.ClipboardSet(Feedback.AsMarkdown(Kind, _title.Text, _description.Text, Extra, Info));
        _status.Text = "Copied to the clipboard";
    }

    public void Close()
    {
        Closed?.Invoke();
        QueueFree();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("ui_cancel"))
        {
            GetViewport().SetInputAsHandled();
            Close();
        }
    }
}
