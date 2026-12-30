#nullable enable
using System;
using Godot;

namespace ArpgGame.UI;

/// <summary>
/// The button of the interface: a brush stroke with words on it — docs/design/menus.md -> "Look". Its ground and its
/// icon are the engine's, from the theme; the letters are drawn here, on whole pixels of the screen, because the
/// engine rounds the width of a button's text down and drops the last letter when the window is not a whole multiple
/// of the interface ("Sort" read "Sor" at 1080p).
/// </summary>
public partial class InkButton : Button
{
    public enum Look
    {
        Plain,
        Primary,
        Danger,
        Tab,
        Row,
        Key,
    }

    private Look _look;
    private bool _chosen;

    public static InkButton Create(string text, Look look, Action? onPressed, Vector2 minSize)
    {
        var button = new InkButton { Text = text, _look = look, CustomMinimumSize = minSize, FocusMode = FocusModeEnum.All };
        button.Alignment = look == Look.Row ? HorizontalAlignment.Left : HorizontalAlignment.Center;
        button.Dress();
        if (onPressed is not null)
        {
            button.Pressed += () =>
            {
                Core.Sfx.Play(button, "ui");
                onPressed();
            };
        }

        return button;
    }

    public Look Kind
    {
        get => _look;
        set
        {
            _look = value;
            Dress();
        }
    }

    /// <summary>The open page or the picked row: painted red.</summary>
    public bool Chosen
    {
        get => _chosen;
        set
        {
            _chosen = value;
            Dress();
        }
    }

    /// <summary>A colour of its own for the words (a rarity, a skill), or null for the surface's.</summary>
    public Color? WordColor { get; set; }

    /// <summary>A second text at the right end, quiet: a price, a count, a key.</summary>
    public string Note { get; set; } = "";

    /// <summary>The colour of the note when it says something of its own (a price out of reach).</summary>
    public Color? NoteColor { get; set; }

    /// <summary>A second line under the words, quiet: what kind of thing it is.</summary>
    public string Sub { get; set; } = "";

    private void Dress()
    {
        ThemeTypeVariation = _look switch
        {
            Look.Primary => "InkPrimary",
            Look.Tab => _chosen ? "InkTabOn" : "InkTab",
            Look.Row => _chosen ? "InkRowOn" : "InkRow",
            Look.Key => "InkKey",
            _ => _chosen ? "InkPrimary" : "",
        };
        foreach (string name in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color", "font_disabled_color" })
        {
            AddThemeColorOverride(name, Colors.Transparent);
        }

        QueueRedraw();
    }

    private bool OnPaper => GetThemeColor("font_color", "Label") == Ink.OnPaper;

    private Color Words(bool hover)
    {
        bool paper = OnPaper;
        if (Disabled && !_chosen)
        {
            return paper ? Ink.Hex("94866f") : Ink.Faint;
        }

        if (WordColor is { } own)
        {
            return paper && _look is Look.Row or Look.Tab && !_chosen ? Ink.ForPaper(own) : _chosen ? Ink.OnRed : own;
        }

        return _look switch
        {
            Look.Danger => hover ? Ink.Hex("ffc4b8") : UiTheme.BadInk,
            Look.Tab or Look.Row when _chosen => Ink.OnRed,
            Look.Tab => hover ? (paper ? Ink.OnPaper : Ink.White) : paper ? Ink.OnPaperDim : Ink.Quiet,
            Look.Row => paper ? Ink.OnPaper : Ink.White,
            _ => Ink.OnRed,
        };
    }

    public override void _Draw()
    {
        if (Text.Length == 0 && Note.Length == 0)
        {
            return;
        }

        StyleBox box = GetThemeStylebox("normal");
        float left = box.ContentMarginLeft, right = Size.X - box.ContentMarginRight;
        if (Icon is { } icon && !ExpandIcon && IconAlignment == HorizontalAlignment.Left)
        {
            left += icon.GetWidth() + GetThemeConstant("h_separation");
        }

        Color color = Words(IsHovered() || HasFocus());
        Color quiet = Disabled || !_chosen ? color.Lerp(OnPaper ? Ink.Paper : Ink.Black, 0.32f) : color with { A = 0.85f };
        string[] lines = Text.Split('\n');
        float line = UiTheme.LineHeight, y = (Size.Y - line * (lines.Length + (Sub.Length > 0 ? 1 : 0))) / 2f + UiTheme.Ascent();
        foreach (string words in lines)
        {
            UiTheme.Write(this, new Vector2(left, y), words, color, UiTheme.Letter.Text, Alignment, right - left);
            y += line;
        }

        if (Sub.Length > 0)
        {
            UiTheme.Write(this, new Vector2(left, y), Sub, WordColor is null || _chosen ? quiet : OnPaper ? Ink.OnPaperDim : Ink.Quiet, UiTheme.Letter.Text, Alignment, right - left);
        }

        if (Note.Length > 0)
        {
            UiTheme.Write(this, new Vector2(left, (Size.Y - line) / 2f + UiTheme.Ascent()), Note, _chosen ? Ink.OnRed : NoteColor ?? quiet, UiTheme.Letter.Text, HorizontalAlignment.Right, right - left);
        }
    }
}
