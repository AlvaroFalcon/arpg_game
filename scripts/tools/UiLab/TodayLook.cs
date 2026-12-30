#nullable enable
using ArpgGame.UI;
using Godot;

namespace ArpgGame.Tools;

/// <summary>The interface as it is now, from <see cref="UiTheme"/>, to compare with.</summary>
public sealed class TodayLook : LabLook
{
    private readonly Theme _theme = UiTheme.Theme;

    public TodayLook()
    {
        TitleSize = 30;
        BodySize = 16;
    }

    public override string Name => "Today";
    public override Color Text(Part part) => UiTheme.Text;
    public override Color Dim(Part part) => UiTheme.TextDim;
    public override Color Heading(Part part) => UiTheme.Ember;
    public override Color Good => new(0.35f, 1f, 0.35f);
    public override Color Bad => new(1f, 0.35f, 0.35f);
    public override Color Accent(Part part) => UiTheme.Gold;
    public override Color Rarity(int r) => r switch { 1 => new Color(0.45f, 0.55f, 1f), 2 => new Color(1f, 1f, 0.35f), 3 => new Color(0.3f, 1f, 0.3f), 4 => new Color(1f, 0.55f, 0.15f), _ => new Color(0.8f, 0.8f, 0.8f) };

    public override void Scene(Control root) => Layer(root, c =>
    {
        Ink.Rect(c, new Rect2(0f, 0f, 1280f, 720f), new Color(0f, 0f, 0f, 0.55f));
        UiTheme.Box(UiTheme.Panel, UiTheme.PanelBorder).Draw(c, new Rect2(136f, 56f, 1008f, 616f));
    });

    private static string Of(State s) => s switch { State.Hover => "hover", State.Pressed => "pressed", State.Disabled => "disabled", State.Focus => "focus", _ => "normal" };

    public override StyleBox Button(Kind kind, State state, Part part) =>
        kind == Kind.Primary && state is State.Normal or State.Hover && kind == Kind.Primary ? UiTheme.Box(new Color(0.42f, 0.27f, 0.11f), UiTheme.Gold) : _theme.GetStylebox(Of(state), "Button");

    public override Color ButtonText(Kind kind, State state, Part part) => state == State.Disabled ? new Color(UiTheme.TextDim, 0.5f) : UiTheme.Text;
    public override StyleBox Tab(State state, bool selected) => _theme.GetStylebox(selected ? "pressed" : Of(state), "Button");
    public override Color TabText(State state, bool selected) => selected ? UiTheme.Gold : UiTheme.Text;
    public override StyleBox Field(bool focus) => _theme.GetStylebox(focus ? "focus" : "normal", "LineEdit");
    public override StyleBox Row(State state, bool selected) => _theme.GetStylebox(selected ? "pressed" : Of(state), "Button");
    public override StyleBox Card() => UiTheme.Box(UiTheme.Background, UiTheme.PanelBorder);
    public override StyleBox KeyCap() => UiTheme.Box(new Color(0.9f, 0.86f, 0.74f), new Color(0.5f, 0.45f, 0.35f), 2, 4, 5);
    public override Color KeyText => new(0.12f, 0.1f, 0.08f);
    public override void Portrait(Rid c, Rect2 r) => Ink.Rect(c, r, UiTheme.Gold);

    public override void Cells(Rid c, Rect2 r, int columns, int rows, float cell)
    {
        Ink.Rect(c, r, new Color(0.04f, 0.035f, 0.06f));
        for (int i = 0; i < columns * rows; i++)
        {
            Ink.Frame(c, new Rect2(r.Position + new Vector2(i % columns, i / columns) * cell, cell, cell), new Color(0.35f, 0.28f, 0.62f, 0.35f));
        }
    }

    public override void Item(Rid c, Rect2 r, int rarity, bool hover, bool selected)
    {
        Ink.Rect(c, r, new Color(Rarity(rarity), 0.14f));
        Ink.Frame(c, r, selected || hover ? UiTheme.Gold : new Color(Rarity(rarity), 0.7f), 2f);
    }

    public override void Slider(Rid c, Rect2 r, float value, bool hover, Part part)
    {
        float y = r.GetCenter().Y;
        Ink.Rect(c, new Rect2(r.Position.X, y - 3f, r.Size.X, 6f), new Color(0.05f, 0.04f, 0.08f));
        Ink.Rect(c, new Rect2(r.Position.X, y - 3f, r.Size.X * value, 6f), UiTheme.PanelBorder);
        Ink.Rect(c, new Rect2(r.Position.X + r.Size.X * value - 5f, y - 8f, 10f, 16f), UiTheme.Gold);
    }

    public override void Toggle(Rid c, Rect2 r, bool on, bool hover, Part part)
    {
        var box = new Rect2(r.End.X - 20f, r.GetCenter().Y - 10f, 20f, 20f);
        Ink.Rect(c, box, UiTheme.Background);
        Ink.Frame(c, box, UiTheme.PanelBorder, 2f);
        if (on)
        {
            Ink.Rect(c, box.Grow(-5f), UiTheme.Gold);
        }
    }

    public override void Bar(Rid c, Rect2 r, float value, Part part)
    {
        Ink.Rect(c, r, UiTheme.Background);
        Ink.Rect(c, new Rect2(r.Position, r.Size.X * value, r.Size.Y), UiTheme.Experience);
        Ink.Frame(c, r, UiTheme.PanelBorder);
    }

    public override void Divider(Rid c, Rect2 r, Part part) => Ink.Rect(c, new Rect2(r.Position.X, r.GetCenter().Y, r.Size.X, 1f), UiTheme.PanelBorder);
}
