#nullable enable
using System.Collections.Generic;
using Godot;

namespace ArpgGame.UI;

/// <summary>
/// Short news, one under another, each on its own stroke of ink — docs/design/menus.md -> "Look": a level, a shard, a
/// flask that is empty. A line stays five seconds and fades; past six the oldest goes. While something else stands
/// where the list does (the reality's info), <see cref="Shift"/> moves the lines under it.
/// </summary>
public partial class ToastList : Control
{
    public const int Most = 6;
    public const float RowHeight = 28f, RowGap = 4f;
    private const float Stay = 5f, Fade = 0.8f;

    private readonly VBoxContainer _rows = new() { Name = "Rows", MouseFilter = MouseFilterEnum.Ignore };
    private readonly List<(Control Row, float Left)> _live = new();
    private Control? _preview;

    public ToastList()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        CustomMinimumSize = new Vector2(400f, Most * (RowHeight + RowGap));
        Size = CustomMinimumSize;
        _rows.AddThemeConstantOverride("separation", (int)RowGap);
        AddChild(_rows);
    }

    /// <summary>How far down the lines begin.</summary>
    public float Shift
    {
        set => _rows.Position = new Vector2(0f, value);
    }

    /// <summary>Under the last line there could be.</summary>
    public Vector2 Below => GlobalPosition + new Vector2(0f, Most * (RowHeight + RowGap) * Scale.Y);

    public void Say(string text, Color color)
    {
        _live.Add((Row(text, Ink.Calm(color)), Stay));
        while (_live.Count > Most)
        {
            _live[0].Row.QueueFree();
            _live.RemoveAt(0);
        }
    }

    /// <summary>A sample line, so the (usually empty) list has something to grab in the HUD editor.</summary>
    public void Preview(bool on)
    {
        if (on && _preview is null)
        {
            _preview = Row("Notifications appear here", Ink.Quiet);
        }
        else if (!on && _preview is not null)
        {
            _preview.QueueFree();
            _preview = null;
        }
    }

    private Control Row(string text, Color color)
    {
        var row = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ShrinkBegin, CustomMinimumSize = new Vector2(0f, RowHeight) };
        row.AddThemeStyleboxOverride("panel", UiTheme.Stain(16f, 4f, 7 + text.Length));
        row.AddChild(UiTheme.Label(text, UiTheme.Letter.Text, color));
        _rows.AddChild(row);
        return row;
    }

    public override void _Process(double delta)
    {
        for (int i = _live.Count - 1; i >= 0; i--)
        {
            (Control row, float left) = _live[i];
            left -= (float)delta;
            _live[i] = (row, left);
            row.Modulate = new Color(1f, 1f, 1f, Mathf.Clamp(left / Fade, 0f, 1f));
            if (left <= 0f)
            {
                row.QueueFree();
                _live.RemoveAt(i);
            }
        }
    }
}
