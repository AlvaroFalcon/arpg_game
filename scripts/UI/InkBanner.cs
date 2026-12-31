#nullable enable
using Godot;

namespace ArpgGame.UI;

/// <summary>
/// Words over the world for a few seconds, on one stroke of ink — docs/design/menus.md -> "Look": where you have
/// arrived, a boss that wakes, a friend who joins. Fades out; saying something new replaces what was there.
/// </summary>
public partial class InkBanner : PanelContainer
{
    private const float Fade = 0.6f;

    private readonly Label _title, _sub;
    private readonly UiTheme.Letter _letter;
    private float _left;

    public InkBanner() : this(UiTheme.Letter.Title)
    {
    }

    /// <param name="letter">How big its first line is.</param>
    /// <param name="warning">Painted red: something is about to happen to you.</param>
    public InkBanner(UiTheme.Letter letter, bool warning = false)
    {
        _letter = letter;
        MouseFilter = MouseFilterEnum.Ignore;
        Visible = false;
        bool big = letter is UiTheme.Letter.Title or UiTheme.Letter.Display;
        AddThemeStyleboxOverride("panel", new InkBox((c, r) => Ink.Stroke(c, r, warning ? Ink.Red : Ink.Ramp.Flat(Ink.Black), 47, big ? 48f : 20f), big ? 72f : 28f, big ? 12f : 8f));
        VBoxContainer lines = UiTheme.VBox(this, 0);
        lines.MouseFilter = MouseFilterEnum.Ignore;
        _title = UiTheme.Label("", letter, align: HorizontalAlignment.Center);
        _sub = UiTheme.Label("", UiTheme.Letter.Text, UiTheme.Tone.Dim, HorizontalAlignment.Center);
        lines.AddChild(_title);
        lines.AddChild(_sub);
    }

    /// <summary>What it says while it shows, "" otherwise.</summary>
    public string Title => _left > 0f ? _title.Text : "";

    public string Sub => _left > 0f ? _sub.Text : "";

    /// <summary>Puts it in <paramref name="root"/>, centred, with its middle <paramref name="y"/> units from the top (negative: from the centre of the screen).</summary>
    public InkBanner In(Control root, float y, bool fromCentre = false)
    {
        root.AddChild(this);
        SetAnchorsPreset(fromCentre ? LayoutPreset.Center : LayoutPreset.CenterTop, true);
        GrowHorizontal = GrowDirection.Both;
        GrowVertical = GrowDirection.Both;
        OffsetLeft = OffsetRight = 0f;
        OffsetTop = OffsetBottom = y;
        return this;
    }

    public void Say(string title, string sub = "", float seconds = 3.2f, Color? color = null)
    {
        _title.Text = title;
        _sub.Text = sub;
        _sub.Visible = sub.Length > 0;
        if (color is { } own)
        {
            _title.AddThemeColorOverride("font_color", Ink.Calm(own));
        }
        else
        {
            UiTheme.SetTone(_title, UiTheme.Tone.Normal, _letter);
        }

        _left = seconds;
        Modulate = Colors.White;
        Visible = true;
        ResetSize();
    }

    public override void _Process(double delta)
    {
        if (_left <= 0f)
        {
            return;
        }

        _left -= (float)delta;
        Visible = _left > 0f;
        Modulate = new Color(1f, 1f, 1f, Mathf.Clamp(_left / Fade, 0f, 1f));
    }
}
