#nullable enable
using System.Text.RegularExpressions;
using Godot;
using ArpgGame.Quests;

namespace ArpgGame.UI;

/// <summary>
/// How quests are drawn — docs/design/quests.md -> "Markers": a drop of ink with a "!" or a "?" in it, red when
/// there is something to do there and grey while the quest runs. One place so the world marker, the prompt, the
/// directory, the maps, the tracker, the log and the toast agree.
/// </summary>
public static class QuestGlyphs
{
    private static readonly string[] New = { "##", "##", "##", "##", "..", "##" };
    private static readonly string[] Ask = { "####", "..##", ".##.", ".##.", "....", ".##." };
    private static readonly string[] Right = { "#...", "##..", "###.", "####", "###.", "##..", "#..." };
    private static readonly string[] Down = { "#######", ".#####.", "..###..", "...#..." };

    /// <summary>Red for New and Ready, grey for Active.</summary>
    public static Color ColorOf(QuestMarker marker) => marker == QuestMarker.Active ? Ink.Quiet : UiTheme.AccentInk;

    /// <summary>"!" for something new, "?" for in progress and ready.</summary>
    public static string GlyphOf(QuestMarker marker) => marker == QuestMarker.New ? "!" : "?";

    /// <summary>The marker, <paramref name="radius"/> units from the middle.</summary>
    public static void DrawMarker(CanvasItem canvas, Vector2 center, float radius, QuestMarker marker)
    {
        if (marker == QuestMarker.None)
        {
            return;
        }

        Rid c = canvas.GetCanvasItem();
        float pixel = radius >= 12f ? 3f : radius >= 8f ? 2f : 1f;
        center = Ink.Snap(center);
        Ink.Disc(c, center, radius + 2f, Ink.Black);
        Ink.Disc(c, center, radius, marker == QuestMarker.Active ? Ink.Knot : Ink.Red.Base);
        string[] glyph = marker == QuestMarker.New ? New : Ask;
        Ink.Bitmap(c, center - new Vector2(glyph[0].Length, glyph.Length) * pixel / 2f, Ink.OnRed, pixel, glyph);
    }

    /// <summary>A tick in the middle of <paramref name="box"/>.</summary>
    public static void DrawCheck(CanvasItem canvas, Rect2 box, Color color)
    {
        Ink.Bitmap(canvas.GetCanvasItem(), Ink.Snap(box.GetCenter() - new Vector2(12f, 11f)), color, Ink.U, Ink.Tick);
    }

    /// <summary>An empty or ticked box.</summary>
    public static void DrawCheckbox(CanvasItem canvas, Rect2 box, bool ticked, Color color)
    {
        Rid c = canvas.GetCanvasItem();
        Ink.Frame(c, box, color);
        if (ticked)
        {
            Ink.Bitmap(c, Ink.Snap(box.Position + new Vector2(2f, -4f)), Ink.Red.Light, box.Size.X >= 20f ? 2f : 1.5f, Ink.Tick);
        }
    }

    /// <summary>A section arrow: pointing right when collapsed, down when open.</summary>
    public static void DrawDisclosure(CanvasItem canvas, Vector2 center, bool open, Color color)
    {
        string[] shape = open ? Down : Right;
        Ink.Bitmap(canvas.GetCanvasItem(), Ink.Snap(center - new Vector2(shape[0].Length, shape.Length)), color, Ink.U, shape);
    }

    private static readonly Regex Emphasis = new(@"\*\*(.+?)\*\*", RegexOptions.Compiled);

    /// <summary>The copy's <c>**emphasis**</c> in red ink, for a sheet of paper.</summary>
    public static string Rich(string text) =>
        Emphasis.Replace(text, $"[color=#{UiTheme.ToneColor(UiTheme.Tone.Accent, paper: true).ToHtml(false)}]$1[/color]").Replace("\n\n", "\n[font_size=7] [/font_size]\n");

    /// <summary>A text with its emphasis, <paramref name="width"/> wide, for a sheet of paper.</summary>
    public static RichTextLabel Page(string text, float width) => new()
    {
        BbcodeEnabled = true,
        FitContent = true,
        ScrollActive = false,
        CustomMinimumSize = new Vector2(width, 0f),
        SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        MouseFilter = Control.MouseFilterEnum.Ignore,
        Text = Rich(text),
    };

    /// <summary>The same text without the markers.</summary>
    public static string Plain(string text) => Emphasis.Replace(text, "$1");
}
