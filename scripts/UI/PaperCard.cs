#nullable enable
using Godot;

namespace ArpgGame.UI;

/// <summary>
/// A sheet of paper to choose, with a stroke of ink across its head — docs/design/menus.md -> "Look": the level-up
/// cards, the cash-out's two offers and the items of a reward. The stroke turns red under the mouse and stays red on
/// what was chosen. <see cref="Head"/> is on the ink (light letters), <see cref="Body"/> on the paper (dark ones).
/// It is as tall as its words need, never less than the size it was given, and it takes no keyboard focus unless told to.
/// </summary>
public partial class PaperCard : Button
{
    private const float Side = 24f, HeadTop = 20f, Foot = 20f;

    private readonly float _least;
    private readonly float _head;

    /// <summary>What is written on the ink.</summary>
    public HBoxContainer Head { get; }

    /// <summary>What is written on the paper.</summary>
    public VBoxContainer Body { get; }

    private bool _chosen;
    private (Label Label, Color Color)? _onInk;

    /// <summary>The one that was picked: its stroke stays red.</summary>
    public bool Chosen
    {
        get => _chosen;
        set
        {
            _chosen = value;
            QueueRedraw();
            Letters(false);
        }
    }

    public PaperCard() : this(Vector2.Zero, 1)
    {
    }

    public PaperCard(Vector2 size, int seed, float head = 68f)
    {
        _least = size.Y;
        _head = head;
        Theme = UiTheme.PaperTheme;
        CustomMinimumSize = size;
        FocusMode = FocusModeEnum.None;
        foreach ((string state, Ink.Ramp ink) in new[] { ("normal", Ink.Ramp.Flat(Ink.Black)), ("hover", Ink.Red), ("pressed", Ink.RedDeep), ("disabled", Ink.Ramp.Flat(Ink.Black)) })
        {
            AddThemeStyleboxOverride(state, new InkBox((c, r) =>
            {
                Ink.Sheet(c, r, seed);
                Ink.Stroke(c, new Rect2(r.Position.X + 12f, r.Position.Y + HeadTop - 4f, r.Size.X - 24f, head + 8f), _chosen ? Ink.Red : ink, seed + 5, 14f);
            }, 0f, 0f));
        }

        AddThemeStyleboxOverride("focus", new InkBox((c, r) => Ink.Frame(c, r, Ink.White), 0f, 0f));

        Head = new HBoxContainer { Theme = UiTheme.Theme, MouseFilter = MouseFilterEnum.Ignore };
        Head.AddThemeConstantOverride("separation", 12);
        AddChild(Head);
        Head.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
        Head.OffsetLeft = Side + 4f;
        Head.OffsetRight = -Side - 4f;
        Head.OffsetTop = HeadTop;
        Head.OffsetBottom = HeadTop + head;

        Body = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        Body.AddThemeConstantOverride("separation", 4);
        AddChild(Body);
        Body.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Body.OffsetLeft = Side;
        Body.OffsetRight = -Side;
        Body.OffsetTop = HeadTop + head + 16f;
        Body.OffsetBottom = -Foot;
        Body.MinimumSizeChanged += Fit;
        MouseEntered += () => Letters(true);
        MouseExited += () => Letters(false);
    }

    /// <summary>Words on the ink, in a colour that means something. They turn light while the stroke is red.</summary>
    public Label OnInk(string text, Color color)
    {
        Label l = UiTheme.Label(text, UiTheme.Letter.Text, color);
        l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        l.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        l.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        l.MouseFilter = MouseFilterEnum.Ignore;
        Head.AddChild(l);
        _onInk = (l, color);
        return l;
    }

    private void Letters(bool hover)
    {
        if (_onInk is var (label, color))
        {
            label.AddThemeColorOverride("font_color", _chosen || (hover && !Disabled) ? Ink.OnRed : color);
        }
    }

    /// <summary>The width of its lines.</summary>
    public float Column => CustomMinimumSize.X - Side * 2f;

    private void Fit() =>
        CustomMinimumSize = new Vector2(CustomMinimumSize.X, Mathf.Max(_least, HeadTop + _head + 16f + Body.GetCombinedMinimumSize().Y + Foot));

    /// <summary>A line of the body, as wide as the sheet.</summary>
    public Label Line(string text, UiTheme.Letter letter = UiTheme.Letter.Text, UiTheme.Tone tone = UiTheme.Tone.Normal)
    {
        Label l = UiTheme.Label(text, letter, tone);
        l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        l.CustomMinimumSize = new Vector2(Column, 0f);
        l.MouseFilter = MouseFilterEnum.Ignore;
        Body.AddChild(l);
        return l;
    }
}
