#nullable enable
using System;
using Godot;

namespace ArpgGame.UI;

/// <summary>
/// An entry of the title and pause menus — docs/design/menus.md -> "Title screen": bare text, and behind the one
/// selected a red brush stroke that sweeps in from the left. Hovering with the mouse selects it too (it takes focus),
/// so mouse and arrow keys share one highlight. A <see cref="Button"/> underneath, so focus, Enter/Space and clicks
/// behave as usual.
/// </summary>
public partial class BrushMenuOption : Button
{
    private float _reveal;

    public static BrushMenuOption Create(string text, Action onPressed)
    {
        var option = new BrushMenuOption { Text = text, Name = text, CustomMinimumSize = new Vector2(320f, 44f) };
        option.Pressed += () =>
        {
            Core.Sfx.Play(option, "ui");
            onPressed();
        };
        return option;
    }

    public override void _Ready()
    {
        FocusMode = FocusModeEnum.All;
        SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        foreach (string state in new[] { "normal", "hover", "pressed", "focus", "disabled", "hover_pressed" })
        {
            AddThemeStyleboxOverride(state, UiTheme.Nothing);
        }

        // The words are drawn below, over the stroke.
        foreach (string state in new[] { "font_color", "font_hover_color", "font_focus_color", "font_pressed_color", "font_hover_pressed_color", "font_disabled_color" })
        {
            AddThemeColorOverride(state, Colors.Transparent);
        }

        FocusEntered += () => Core.Sfx.Play(this, "ui", -14f);
        MouseEntered += () =>
        {
            if (!Disabled)
            {
                GrabFocus();
            }
        };
    }

    /// <summary>Selected (focused) now, what the stroke shows (tests).</summary>
    public bool Selected => HasFocus();

    public override void _Process(double delta)
    {
        float target = HasFocus() ? 1f : 0f, reveal = Mathf.MoveToward(_reveal, target, (float)delta * (target > 0f ? 6f : 9f));
        if (reveal != _reveal)
        {
            _reveal = reveal;
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        float words = UiTheme.Measure(Text, UiTheme.Letter.Lead);
        if (_reveal > 0.01f)
        {
            float wide = Mathf.Min(Size.X, words + 88f), eased = 1f - Mathf.Pow(1f - _reveal, 3f);
            Ink.Stroke(GetCanvasItem(), new Rect2((Size.X - wide) / 2f, 2f, wide * eased, Size.Y - 4f), GetDrawMode() == DrawMode.Pressed || GetDrawMode() == DrawMode.HoverPressed ? Ink.RedDeep : Ink.Red, Text.Length + 5, 22f);
        }

        float y = Mathf.Round((Size.Y - 28f) / 2f) + UiTheme.Ascent(UiTheme.Letter.Lead);
        UiTheme.Write(this, new Vector2(0f, y), Text, Ink.Quiet.Lerp(Ink.OnRed, _reveal), UiTheme.Letter.Lead, HorizontalAlignment.Center, Size.X);
    }
}
