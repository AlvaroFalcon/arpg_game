#nullable enable
using System;
using System.Collections.Generic;
using Godot;

namespace ArpgGame.UI;

/// <summary>
/// The shared look of every menu and overlay — docs/design/menus.md -> "Look".
/// Built in code (one place to tune) and matched to the art's palette: deep
/// violet panels, gold accents for anything selectable, ember orange for
/// warnings. Screens are assembled from these helpers rather than hand-placed
/// .tscn layouts so they stay consistent and survive resolution changes.
/// </summary>
public static class UiTheme
{
    /// <summary>Gives <paramref name="control"/> keyboard focus at the end of the frame, if it is
    /// still in the tree then (a rebuilt view may have freed or detached it meanwhile).</summary>
    public static void FocusLater(Control control) =>
        Callable.From(() =>
        {
            if (GodotObject.IsInstanceValid(control) && control.IsInsideTree())
            {
                control.GrabFocus();
            }
        }).CallDeferred();

    // LEGACY
    public static readonly Color Background = Ink.Black, Panel = Ink.Black, PanelBorder = Ink.Line, Gold = Ink.White, Ember = new(0.94f, 0.6f, 0.55f), Text = Ink.White, TextDim = Ink.Quiet, Life = Ink.Red.Base, Mana = Ink.Blue.Base, Experience = new(0.56f, 0.71f, 0.45f);

    public static StyleBoxFlat Box(Color bg, Color border, int borderWidth = 2, int radius = 4, int padding = 10)
    {
        var box = new StyleBoxFlat { BgColor = bg, BorderColor = border, ContentMarginLeft = padding, ContentMarginRight = padding, ContentMarginTop = padding * 0.6f, ContentMarginBottom = padding * 0.6f };
        box.SetBorderWidthAll(borderWidth);
        return box;
    }

    // END LEGACY

    // Damage numbers (docs/design/menus.md -> "Damage numbers"). Warm gold is the
    // player's own damage; each element keeps a hue that reads on dark caverns and
    // stays apart from the gold; crits go brighter and more orange; damage taken is red.
    public static readonly Color DamagePhysical = new(1f, 0.85f, 0.52f);
    public static readonly Color DamageFire = new(1f, 0.55f, 0.24f);
    public static readonly Color DamageCold = new(0.55f, 0.85f, 1f);
    public static readonly Color DamageLightning = new(0.84f, 0.74f, 1f);
    public static readonly Color DamagePoison = new(0.56f, 0.95f, 0.42f);
    public static readonly Color DamageShadow = new(0.78f, 0.45f, 1f);
    public static readonly Color DamageHoly = new(1f, 0.95f, 0.65f);
    public static readonly Color DamageCrit = new(1f, 0.72f, 0.16f);
    public static readonly Color DamageStreak = new(1f, 0.74f, 0.22f);
    public static readonly Color DamageTaken = new(1f, 0.3f, 0.28f);
    public static readonly Color NumberOutline = new(0.07f, 0.035f, 0.02f, 0.92f);

    public static Color DamageColor(Combat.DamageType type) => type switch
    {
        Combat.DamageType.Fire => DamageFire,
        Combat.DamageType.Cold => DamageCold,
        Combat.DamageType.Lightning => DamageLightning,
        Combat.DamageType.Shadow => DamageShadow,
        Combat.DamageType.Holy => DamageHoly,
        _ => DamagePhysical,
    };

    /// <summary>Damage numbers and their tags.</summary>
    public static Font NumberFont => TextFont;

    /// <summary>The big-hit number.</summary>
    public static Font BigNumberFont => TextFont;

    // ---- Letters

    /// <summary>The sizes of the interface: few, and only those at which a pixel of the letter is a pixel of the screen.</summary>
    public enum Letter
    {
        /// <summary>Everything that is read.</summary>
        Text,

        /// <summary>The name of a thing: an item, a character, a skill.</summary>
        Lead,

        /// <summary>A number that matters.</summary>
        Figure,

        /// <summary>The heading of a section, in blackletter.</summary>
        Head,

        /// <summary>The title of a panel.</summary>
        Title,

        /// <summary>The name of the game, and how a run ended.</summary>
        Display,
    }

    /// <summary>What a text means. Each surface, ink or paper, has its own colour for it.</summary>
    public enum Tone
    {
        Normal,
        Dim,
        Good,
        Bad,
        Accent,
    }

    public const int TextSize = 18, LeadSize = 24, FigureSize = 36, HeadSize = 36, TitleSize = 48, DisplaySize = 96;

    /// <summary>The height of a line of text.</summary>
    public const float LineHeight = 20f;

    private const string FontFolder = "res://assets/fonts/ui/";
    private static readonly Dictionary<string, FontFile> Files = new();
    private static readonly FontVariation Texts = new(), Leads = new();
    private static float _scale;

    public static Font TextFont => Fitted(Texts);

    public static Font LeadFont => Fitted(Leads);

    public static Font HeadFont => File("InkHead");

    public static Font TitleFont => File("InkTitle");

    /// <summary>Screen pixels in a unit of the interface.</summary>
    public static float Scale
    {
        get
        {
            Fitted(Texts);
            return _scale;
        }
    }

    /// <summary>To whole pixels of the screen, for what is drawn by hand.</summary>
    public static float Pixel(float v) => Mathf.Round(v * Scale) / Scale;

    private static FontFile File(string name)
    {
        if (!Files.TryGetValue(name, out FontFile? file))
        {
            file = GD.Load<FontFile>($"{FontFolder}{name}.ttf");
            file.Antialiasing = TextServer.FontAntialiasing.None;
            file.Hinting = TextServer.Hinting.None;
            file.SubpixelPositioning = TextServer.SubpixelPositioning.Disabled;
            file.GenerateMipmaps = false;
            Files[name] = file;
        }

        return file;
    }

    private static Font Fitted(FontVariation font)
    {
        if (_scale == 0f)
        {
            Window? window = (Engine.GetMainLoop() as SceneTree)?.Root;
            FitLetters(window);
            if (window is not null)
            {
                window.SizeChanged += () => FitLetters(window);
            }
        }

        return font;
    }

    /// <summary>
    /// The same letters exist drawn with few pixels and with more: takes the ones whose pixels fall on the screen's at
    /// this window size (small ones at 720p and 1440p, tall ones at 1080p). In between no pixel letter can be sharp,
    /// so there their edges are smoothed.
    /// </summary>
    private static void FitLetters(Window? window)
    {
        Vector2 size = window?.Size ?? new Vector2I(1280, 720);
        float scale = Mathf.Max(0.25f, Mathf.Min(size.X / 1280f, size.Y / 720f));
        if (Mathf.IsEqualApprox(scale, _scale))
        {
            return;
        }

        _scale = scale;
        static bool Whole(float v) => v > 0.9f && Mathf.Abs(v - Mathf.Round(v)) < 0.02f;
        (string Small, string Tall, float Ratio)[] kinds = { ("InkText10", "InkText15", 1.5f), ("InkLead15", "InkLead20", 1.5f) };
        for (int i = 0; i < kinds.Length; i++)
        {
            bool tall = !Whole(scale) && (Whole(scale / kinds[i].Ratio) || scale > 1.2f);
            FontFile file = File(tall ? kinds[i].Tall : kinds[i].Small);
            bool sharp = Whole(scale) || Whole(scale / kinds[i].Ratio);
            file.Antialiasing = sharp ? TextServer.FontAntialiasing.None : TextServer.FontAntialiasing.Gray;
            (i == 0 ? Texts : Leads).BaseFont = file;
        }

        bool even = Whole(scale * 2f);
        File("InkHead").Antialiasing = File("InkTitle").Antialiasing = even ? TextServer.FontAntialiasing.None : TextServer.FontAntialiasing.Gray;
    }

    private static (Font Font, int Size) Face(Letter letter) => letter switch
    {
        Letter.Lead => (LeadFont, LeadSize),
        Letter.Figure => (TextFont, FigureSize),
        Letter.Head => (HeadFont, HeadSize),
        Letter.Title => (TitleFont, TitleSize),
        Letter.Display => (TitleFont, DisplaySize),
        _ => (TextFont, TextSize),
    };

    // ---- Colours

    public static readonly Color GoodInk = Ink.Hex("9cc47f"), BadInk = Ink.Hex("f0998c"), AccentInk = Ink.Hex("e07a66");
    public static readonly Color GoodPaper = Ink.Hex("2f5f24"), BadPaper = Ink.Hex("a32a20");

    public static Color ToneColor(Tone tone, bool paper = false) => tone switch
    {
        Tone.Dim => paper ? Ink.OnPaperDim : Ink.Quiet,
        Tone.Good => paper ? GoodPaper : GoodInk,
        Tone.Bad => paper ? BadPaper : BadInk,
        Tone.Accent => paper ? BadPaper : AccentInk,
        _ => paper ? Ink.OnPaper : Ink.White,
    };

    /// <summary>The colour of a rarity on ink; <see cref="Ink.ForPaper"/> gives its reading on paper.</summary>
    public static Color RarityColor(Items.Rarity rarity) => rarity switch
    {
        Items.Rarity.Magic => Ink.Hex("8fb0e8"),
        Items.Rarity.Rare => Ink.Hex("e6c65a"),
        Items.Rarity.Majestic => Ink.Hex("e88fb4"),
        Items.Rarity.Set => Ink.Hex("e8954c"),
        _ => Ink.Hex("d8d0c4"),
    };

    // ---- Theme

    private static Theme? _theme, _paper;

    /// <summary>The theme of everything that lies on ink.</summary>
    public static Theme Theme => _theme ??= Build(paper: false);

    /// <summary>The theme of what lies on paper: the same controls, dark letters.</summary>
    public static Theme PaperTheme => _paper ??= Build(paper: true);

    /// <summary>A panel's ground: ink that runs past its frame, the way a wide brush leaves it.</summary>
    public static StyleBox Blot(float padding = 24f, float reach = 40f, int seed = 1) => new InkBox((c, r) => Ink.Blot(c, r, seed, reach), padding, padding);

    /// <summary>One stroke of ink behind a few words, over the world.</summary>
    public static StyleBox Stain(float x = 20f, float y = 8f, int seed = 3) => new InkBox((c, r) => Ink.Stroke(c, r.GrowIndividual(6f, 0f, 6f, 0f), Ink.Ramp.Flat(Ink.Black), seed, 16f), x, y);

    /// <summary>A torn sheet of paper.</summary>
    public static StyleBox PaperBox(float padding = 24f, int seed = 11) => new InkBox((c, r) => Ink.Sheet(c, r, seed), padding, padding);

    /// <summary>A place set into the ink, a step lighter.</summary>
    public static StyleBox Well(float x = 12f, float y = 8f) => new InkBox((c, r) => Ink.Rect(c, r, Ink.Raised), x, y);

    public static readonly StyleBox Nothing = new StyleBoxEmpty();

    private static string VariationName(Letter letter, Tone tone) => $"Ink{letter}{tone}";

    private static Theme Build(bool paper)
    {
        var theme = new Theme { DefaultFont = TextFont, DefaultFontSize = TextSize };
        Color text = ToneColor(Tone.Normal, paper), dim = ToneColor(Tone.Dim, paper), off = paper ? Ink.Hex("94866f") : Ink.Faint;
        theme.SetColor("font_color", "Label", text);
        theme.SetConstant("line_spacing", "Label", 0);
        foreach (Letter letter in Enum.GetValues<Letter>())
        {
            foreach (Tone tone in Enum.GetValues<Tone>())
            {
                string name = VariationName(letter, tone);
                theme.SetTypeVariation(name, "Label");
                (Font font, int size) = Face(letter);
                theme.SetFont("font", name, font);
                theme.SetFontSize("font_size", name, size);
                theme.SetColor("font_color", name, ToneColor(tone, paper));
            }
        }

        foreach (string part in new[] { "normal", "bold", "italics", "bold_italics", "mono" })
        {
            theme.SetFont($"{part}_font", "RichTextLabel", TextFont);
            theme.SetFontSize($"{part}_font_size", "RichTextLabel", TextSize);
        }

        // [b] is the name of the thing a text is about.
        theme.SetFont("bold_font", "RichTextLabel", LeadFont);
        theme.SetFontSize("bold_font_size", "RichTextLabel", LeadSize);
        theme.SetColor("default_color", "RichTextLabel", text);
        theme.SetConstant("line_separation", "RichTextLabel", 0);

        BuildButtons(theme, paper, text, dim, off);
        theme.SetStylebox("panel", "PanelContainer", new InkBox((c, r) => Ink.Rect(c, r, Ink.Black)));
        theme.SetStylebox("panel", "Panel", new InkBox((c, r) => Ink.Rect(c, r, Ink.Black)));

        // Text fields: a line to write on. It is drawn twice when focused; an error turns it red (FieldError).
        theme.SetStylebox("normal", "LineEdit", WritingLine(off, false));
        theme.SetStylebox("read_only", "LineEdit", WritingLine(paper ? Ink.PaperShade : Ink.Line, false));
        theme.SetStylebox("focus", "LineEdit", WritingLine(text, true));
        theme.SetColor("font_color", "LineEdit", text);
        theme.SetColor("font_uneditable_color", "LineEdit", dim);
        theme.SetColor("font_placeholder_color", "LineEdit", paper ? Ink.Hex("7a6c5e") : Ink.Hex("8a807a"));
        theme.SetColor("caret_color", "LineEdit", paper ? Ink.Red.Base : Ink.Red.Light);
        theme.SetColor("selection_color", "LineEdit", Ink.Red.Base with { A = 0.6f });
        theme.SetConstant("caret_width", "LineEdit", 2);

        theme.SetStylebox("normal", "TextEdit", Well(8f, 6f));
        theme.SetStylebox("read_only", "TextEdit", Well(8f, 6f));
        theme.SetStylebox("focus", "TextEdit", new InkBox((c, r) => Ink.Frame(c, r, text), 8f, 6f));
        theme.SetColor("font_color", "TextEdit", text);
        theme.SetColor("font_placeholder_color", "TextEdit", Ink.Hex("8a807a"));
        theme.SetColor("caret_color", "TextEdit", Ink.Red.Light);
        theme.SetColor("selection_color", "TextEdit", Ink.Red.Base with { A = 0.6f });
        theme.SetConstant("line_spacing", "TextEdit", 0);

        // Sliders: a stroke of ink to where it is set, and a red bead on it.
        Ink.Ramp rail = paper ? Ink.Soot : Ink.Bone;
        theme.SetStylebox("slider", "HSlider", new InkBox((c, r) => Ink.Px(c, r.Position.X, Ink.Snap(r.GetCenter().Y) - 1f, r.Size.X, Ink.U, paper ? Ink.PaperShade : Ink.Knot), 0f, 5f));
        StyleBox laid = new InkBox((c, r) => Ink.Stroke(c, new Rect2(r.Position.X, Ink.Snap(r.GetCenter().Y) - 5f, r.Size.X, 10f), rail, 9, 6f), 0f, 5f);
        theme.SetStylebox("grabber_area", "HSlider", laid);
        theme.SetStylebox("grabber_area_highlight", "HSlider", laid);
        theme.SetIcon("grabber", "HSlider", Bead(Ink.Red));
        theme.SetIcon("grabber_highlight", "HSlider", Bead(Ink.RedLit));
        theme.SetIcon("grabber_disabled", "HSlider", Bead(Ink.Ash));

        // Scroll bars: a thin line and a thumb of bone.
        foreach (string bar in new[] { "VScrollBar", "HScrollBar" })
        {
            bool tall = bar[0] == 'V';
            InkBox Thumb(Color color, float wide) => new((c, r) => Ink.Rect(c, tall ? new Rect2(Ink.Snap(r.GetCenter().X) - wide / 2f, r.Position.Y, wide, r.Size.Y) : new Rect2(r.Position.X, Ink.Snap(r.GetCenter().Y) - wide / 2f, r.Size.X, wide), color), 5f, 5f);
            theme.SetStylebox("scroll", bar, Thumb(paper ? Ink.PaperShade : Ink.Line, 2f));
            theme.SetStylebox("scroll_focus", bar, Thumb(paper ? Ink.PaperShade : Ink.Line, 2f));
            theme.SetStylebox("grabber", bar, Thumb(paper ? Ink.OnPaperDim : Ink.Faint, 6f));
            theme.SetStylebox("grabber_highlight", bar, Thumb(paper ? Ink.OnPaper : Ink.Quiet, 6f));
            theme.SetStylebox("grabber_pressed", bar, Thumb(Ink.Red.Base, 6f));
        }

        theme.SetStylebox("separator", "HSeparator", new InkBox((c, r) => Ink.Rule(c, r.Position.X, r.GetCenter().Y, r.Size.X, paper ? Ink.OnPaper : Ink.Knot), 0f, 2f));
        theme.SetConstant("separation", "HSeparator", 12);
        theme.SetStylebox("background", "ProgressBar", new InkBox((c, r) => Ink.Px(c, r.Position.X, Ink.Snap(r.GetCenter().Y) - 1f, r.Size.X, Ink.U, paper ? Ink.PaperShade : Ink.Knot), 0f, 0f));
        theme.SetStylebox("fill", "ProgressBar", Fill(paper ? Ink.Soot : Ink.Bone));

        // Pages of a TabContainer (settings).
        theme.SetStylebox("panel", "TabContainer", Nothing);
        theme.SetStylebox("tabbar_background", "TabContainer", Nothing);
        theme.SetStylebox("tab_selected", "TabContainer", TabBox(Ink.Red));
        theme.SetStylebox("tab_unselected", "TabContainer", new InkBox((_, _) => { }, 24f, 8f));
        theme.SetStylebox("tab_disabled", "TabContainer", new InkBox((_, _) => { }, 20f, 8f));
        theme.SetColor("font_selected_color", "TabContainer", Ink.OnRed);
        theme.SetColor("font_unselected_color", "TabContainer", dim);
        theme.SetColor("font_hovered_color", "TabContainer", text);
        theme.SetConstant("side_margin", "TabContainer", 0);

        // A safety net: anything that still sets a built-in TooltipText looks like ours; the screens use InstantTooltip.
        theme.SetStylebox("panel", "TooltipPanel", PaperBox(16f));
        theme.SetColor("font_color", "TooltipLabel", Ink.OnPaper);
        theme.SetColor("font_shadow_color", "TooltipLabel", Colors.Transparent);
        theme.SetFontSize("font_size", "TooltipLabel", TextSize);
        return theme;
    }

    private static StyleBox TabBox(Ink.Ramp ramp) => new InkBox((c, r) => Ink.Stroke(c, r.GrowIndividual(4f, 0f, 6f, -2f), ramp, 21, 16f), 20f, 8f);

    private static StyleBox WritingLine(Color color, bool focused) => new InkBox((c, r) =>
    {
        float y = Ink.Snap(r.End.Y) - 2f * Ink.U;
        Ink.Px(c, r.Position.X, y, Ink.Snap(r.Size.X * 0.62f), Ink.U, color);
        Ink.Px(c, r.Position.X + 3f * Ink.U, y + Ink.U, Ink.Snap(r.Size.X) - 3f * Ink.U, Ink.U, color);
        if (focused)
        {
            Ink.Px(c, r.Position.X + 8f * Ink.U, y + 2f * Ink.U, Ink.Snap(r.Size.X * 0.7f), Ink.U, color);
        }
    }, 4f, 8f);

    private static StyleBox Fill(Ink.Ramp ramp) => new InkBox((c, r) => Ink.Stroke(c, r, ramp, 14, 6f), 0f, 0f);

    private static void BuildButtons(Theme theme, bool paper, Color text, Color dim, Color off)
    {
        // The engine draws a button's ground and icon; its letters are drawn by InkButton.
        void Kind(string type, string from, float x, float y, Action<Rid, Rect2, ButtonState> paint)
        {
            if (type != from)
            {
                theme.SetTypeVariation(type, from);
            }

            foreach ((string box, ButtonState state) in new[] { ("normal", ButtonState.Normal), ("hover", ButtonState.Hover), ("pressed", ButtonState.Pressed), ("hover_pressed", ButtonState.Pressed), ("disabled", ButtonState.Off), ("focus", ButtonState.Focus) })
            {
                ButtonState s = state;
                theme.SetStylebox(box, type, new InkBox((c, r) => paint(c, r, s), x, y));
            }
        }

        void Brush(Rid c, Rect2 r, ButtonState state, Ink.Ramp normal, Ink.Ramp hover, Ink.Ramp pressed, int seed)
        {
            if (state == ButtonState.Focus)
            {
                Ink.Frame(c, r.Grow(4f), text);
                return;
            }

            Ink.Ramp ramp = state switch { ButtonState.Hover => hover, ButtonState.Pressed => pressed, ButtonState.Off => paper ? Ink.Ramp.Flat(Ink.PaperFibre) : Ink.AshOff, _ => normal };
            Ink.Stroke(c, r.GrowIndividual(4f, 0f, 4f, 0f), ramp, seed + (int)r.Size.X, Mathf.Min(14f, r.Size.Y * 0.4f));
        }

        Kind("Button", "Button", 16f, 8f, (c, r, s) => Brush(c, r, s, Ink.Ash, Ink.AshLit, Ink.AshDeep, 1));
        Kind("InkPrimary", "Button", 16f, 8f, (c, r, s) => Brush(c, r, s, Ink.Red, Ink.RedLit, Ink.RedDeep, 0));
        Kind("InkTab", "Button", 16f, 6f, (c, r, s) =>
        {
            if (s is ButtonState.Hover or ButtonState.Pressed or ButtonState.Focus)
            {
                Brush(c, r, s, Ink.Ash, Ink.Ash, Ink.AshDeep, 21);
            }
        });
        Kind("InkTabOn", "Button", 16f, 6f, (c, r, s) => Brush(c, r, s == ButtonState.Off ? ButtonState.Normal : s, Ink.Red, Ink.Red, Ink.RedDeep, 21));
        Kind("InkRow", "Button", 16f, 6f, (c, r, s) =>
        {
            if (s is ButtonState.Hover or ButtonState.Pressed)
            {
                Ink.Stroke(c, r.GrowIndividual(4f, 0f, 4f, 0f), paper ? Ink.Sand : Ink.Ash, 33, 12f);
            }
            else if (s == ButtonState.Focus)
            {
                Ink.Frame(c, r.Grow(2f), text);
            }
        });
        Kind("InkRowOn", "Button", 16f, 6f, (c, r, s) =>
        {
            if (s == ButtonState.Focus)
            {
                Ink.Frame(c, r.Grow(2f), text);
                return;
            }

            Ink.Stroke(c, r.GrowIndividual(4f, 0f, 4f, 0f), s == ButtonState.Hover ? Ink.RedLit : Ink.Red, 33, 12f);
        });
        Kind("InkKey", "Button", 10f, 3f, (c, r, s) =>
        {
            KeyShape(c, r, s switch { ButtonState.Hover or ButtonState.Focus => text, ButtonState.Pressed => Ink.Red.Light, ButtonState.Off => off, _ => paper ? Ink.OnPaperDim : Ink.Faint });
        });
        foreach (string state in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color", "font_disabled_color" })
        {
            theme.SetColor(state, "Button", state switch { "font_disabled_color" => off, _ => Ink.OnRed });
        }

        theme.SetConstant("h_separation", "Button", 8);
        theme.SetConstant("outline_size", "Button", 0);

        // Tick boxes.
        theme.SetIcon("checked", "CheckBox", TickIcon(true, false, paper));
        theme.SetIcon("unchecked", "CheckBox", TickIcon(false, false, paper));
        theme.SetIcon("checked_disabled", "CheckBox", TickIcon(true, true, paper));
        theme.SetIcon("unchecked_disabled", "CheckBox", TickIcon(false, true, paper));
        foreach (string box in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled" })
        {
            theme.SetStylebox(box, "CheckBox", new InkBox((_, _) => { }, 4f, 4f));
        }

        theme.SetStylebox("focus", "CheckBox", new InkBox((c, r) => Ink.Frame(c, r.Grow(2f), text), 4f, 4f));
        foreach (string state in new[] { "font_color", "font_focus_color" })
        {
            theme.SetColor(state, "CheckBox", text);
        }

        foreach (string state in new[] { "font_hover_color", "font_pressed_color", "font_hover_pressed_color" })
        {
            theme.SetColor(state, "CheckBox", paper ? Ink.OnPaper : Colors.White);
        }

        theme.SetColor("font_disabled_color", "CheckBox", off);
        theme.SetConstant("h_separation", "CheckBox", 12);

        // A choice from a list: a writing line with an arrow, and a slip of ink that opens under it.
        foreach ((string box, Color color) in new[] { ("normal", off), ("hover", text), ("pressed", text), ("disabled", paper ? Ink.PaperShade : Ink.Line), ("focus", text) })
        {
            theme.SetStylebox(box, "OptionButton", WritingLine(color, box == "focus"));
        }

        foreach (string state in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color" })
        {
            theme.SetColor(state, "OptionButton", text);
        }

        theme.SetColor("font_disabled_color", "OptionButton", off);
        theme.SetIcon("arrow", "OptionButton", Bitmap(dim, "..........", "##......##", ".##....##.", "..##..##..", "...####...", "....##...."));
        theme.SetConstant("arrow_margin", "OptionButton", 8);
        theme.SetConstant("modulate_arrow", "OptionButton", 0);
        theme.SetStylebox("panel", "PopupMenu", new InkBox((c, r) =>
        {
            Ink.Rect(c, r, Ink.Black);
            Ink.Frame(c, r, Ink.Knot);
        }, 8f, 8f));
        theme.SetStylebox("hover", "PopupMenu", new InkBox((c, r) => Ink.Stroke(c, r, Ink.Red, 33, 10f), 0f, 0f));
        theme.SetColor("font_color", "PopupMenu", Ink.White);
        theme.SetColor("font_hover_color", "PopupMenu", Ink.OnRed);
        theme.SetColor("font_disabled_color", "PopupMenu", Ink.Faint);
        theme.SetConstant("v_separation", "PopupMenu", 10);
        theme.SetConstant("item_start_padding", "PopupMenu", 12);
        theme.SetConstant("item_end_padding", "PopupMenu", 12);
        Texture2D bead = Bead(Ink.Red), hollow = Bitmap(Ink.Knot, "........", "........", "........", "...##...", "...##...", "........", "........", "........");
        theme.SetIcon("radio_checked", "PopupMenu", bead);
        theme.SetIcon("radio_unchecked", "PopupMenu", hollow);
    }

    private enum ButtonState
    {
        Normal,
        Hover,
        Pressed,
        Off,
        Focus,
    }

    /// <summary>A small picture made of the interface's pixels, for the places where the engine wants a texture.</summary>
    private static ImageTexture Bitmap(Color color, params string[] rows) => Picture(rows[0].Length, rows.Length, (x, y) => rows[y][x] == '#' ? color : Colors.Transparent);

    private static ImageTexture Picture(int w, int h, Func<int, int, Color> at)
    {
        var image = Image.Create(w, h, false, Image.Format.Rgba8);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                image.SetPixel(x, y, at(x, y));
            }
        }

        var texture = ImageTexture.CreateFromImage(image);
        texture.SetSizeOverride(new Vector2I(w, h) * (int)Ink.U);
        return texture;
    }

    private static ImageTexture Bead(Ink.Ramp ramp) => Picture(8, 8, (x, y) =>
        Ink.Dot[y][x] != '#' ? Colors.Transparent : (y == 1 && x is 2 or 3) || (x == 1 && y is 2 or 3) ? ramp.Light : y == 7 && x is > 1 and < 6 ? ramp.Dark : ramp.Base);

    private static ImageTexture TickIcon(bool on, bool disabled, bool paper)
    {
        Color frame = disabled ? (paper ? Ink.PaperShade : Ink.Knot) : paper ? Ink.OnPaper : Ink.Quiet, tick = disabled ? frame : paper ? Ink.Red.Base : Ink.Red.Light;
        return Picture(14, 14, (x, y) =>
        {
            int tx = x - 2, ty = y;
            if (on && ty < Ink.Tick.Length && tx >= 0 && tx < Ink.Tick[0].Length && Ink.Tick[ty][tx] == '#')
            {
                return tick;
            }

            int fy = y - 2;
            bool corner = x is 0 or 11 && fy is 0 or 11, edge = x is 0 or 11 || fy is 0 or 11;
            return fy >= 0 && x < 12 && edge && !corner ? frame : Colors.Transparent;
        });
    }

    // ---- Pieces

    /// <summary>A text. Its size and colour come from the surface it lies on.</summary>
    public static Label Label(string text, Letter letter = Letter.Text, Tone tone = Tone.Normal, HorizontalAlignment align = HorizontalAlignment.Left) =>
        new() { Text = text, HorizontalAlignment = align, ThemeTypeVariation = VariationName(letter, tone) };

    /// <summary>A text with a colour that means something of its own (a rarity, an element).</summary>
    public static Label Label(string text, Letter letter, Color color, HorizontalAlignment align = HorizontalAlignment.Left)
    {
        Label label = Label(text, letter, Tone.Normal, align);
        label.AddThemeColorOverride("font_color", color);
        return label;
    }

    /// <summary>Changes what a text means.</summary>
    public static void SetTone(Label label, Tone tone, Letter letter = Letter.Text)
    {
        label.RemoveThemeColorOverride("font_color");
        label.ThemeTypeVariation = VariationName(letter, tone);
    }

    /// <summary>A text straight over the world: ink around the letters keeps it readable on anything.</summary>
    public static Label OverWorld(Label label)
    {
        label.AddThemeConstantOverride("outline_size", 6);
        label.AddThemeColorOverride("font_outline_color", Ink.Black);
        return label;
    }

    /// <summary>Text drawn by hand, with its baseline at <paramref name="at"/>, on whole pixels of the screen.</summary>
    public static void Write(CanvasItem on, Vector2 at, string text, Color color, Letter letter = Letter.Text, HorizontalAlignment align = HorizontalAlignment.Left, float width = -1f, bool outlined = false)
    {
        (Font font, int size) = Face(letter);
        if (width > 0f && align != HorizontalAlignment.Left)
        {
            float free = width - Measure(text, letter);
            at.X += align == HorizontalAlignment.Center ? free / 2f : free;
        }

        at = new Vector2(Pixel(at.X), Pixel(at.Y));
        if (outlined)
        {
            on.DrawStringOutline(font, at, text, HorizontalAlignment.Left, -1f, size, 6, Ink.Black with { A = color.A });
        }

        on.DrawString(font, at, text, HorizontalAlignment.Left, -1f, size, color);
    }

    /// <summary>Text drawn by hand over as many lines as it needs, up to <paramref name="lines"/>; what is left over is cut with dots. Returns how many it took.</summary>
    public static int WriteWrapped(CanvasItem on, Vector2 at, string text, Color color, float width, int lines, Letter letter = Letter.Text)
    {
        string[] words = text.Replace('\n', ' ').Split(' ', StringSplitOptions.RemoveEmptyEntries);
        string line = "";
        int row = 0;
        for (int i = 0; i < words.Length; i++)
        {
            string longer = line.Length == 0 ? words[i] : $"{line} {words[i]}";
            if (line.Length == 0 || Measure(longer, letter) <= width)
            {
                line = longer;
                continue;
            }

            if (row == lines - 1)
            {
                while (line.Length > 1 && Measure(line + "...", letter) > width)
                {
                    line = line[..^1].TrimEnd();
                }

                Write(on, at + new Vector2(0f, row * LineHeight), line + "...", color, letter);
                return lines;
            }

            Write(on, at + new Vector2(0f, row * LineHeight), line, color, letter);
            row++;
            line = words[i];
        }

        Write(on, at + new Vector2(0f, row * LineHeight), line, color, letter);
        return row + 1;
    }

    /// <summary>How wide a line of text is.</summary>
    public static float Measure(string text, Letter letter = Letter.Text)
    {
        (Font font, int size) = Face(letter);
        return font.GetStringSize(text, HorizontalAlignment.Left, -1f, size).X;
    }

    /// <summary>From the top of a line to its baseline.</summary>
    public static float Ascent(Letter letter = Letter.Text)
    {
        (Font font, int size) = Face(letter);
        return font.GetAscent(size);
    }

    public static InkButton Button(string text, Action onPressed, float minWidth = 240f) => InkButton.Create(text, InkButton.Look.Plain, onPressed, new Vector2(minWidth, 44f));

    /// <summary>The one action a screen is for, in red (docs/design/menus.md -> "Look").</summary>
    public static InkButton PrimaryButton(string text, Action onPressed, float minWidth = 240f) => InkButton.Create(text, InkButton.Look.Primary, onPressed, new Vector2(minWidth, 44f));

    /// <summary>Something that can't be undone: the same stroke, its words in red.</summary>
    public static InkButton DangerButton(string text, Action onPressed, float minWidth = 240f) => InkButton.Create(text, InkButton.Look.Danger, onPressed, new Vector2(minWidth, 44f));

    /// <summary>One of a row of pages; the open one is painted red.</summary>
    public static InkButton Tab(string text, Action onPressed, float minWidth = 0f) => InkButton.Create(text, InkButton.Look.Tab, onPressed, new Vector2(minWidth, 36f));

    /// <summary>One of a list; the chosen one is painted red.</summary>
    public static InkButton Row(string text, Action onPressed, float height = 36f) => InkButton.Create(text, InkButton.Look.Row, onPressed, new Vector2(0f, height));

    /// <summary>A key that can also be clicked: how panels close ("Esc").</summary>
    public static InkButton KeyButton(string key, Action onPressed)
    {
        InkButton b = InkButton.Create(key, InkButton.Look.Key, onPressed, new Vector2(0f, 28f));
        b.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        b.FocusMode = Control.FocusModeEnum.None;
        return b;
    }

    /// <summary>A sheet of paper with a column on it; what is added to the column reads in dark letters.</summary>
    public static PanelContainer Sheet(Node parent, out VBoxContainer column, float padding = 24f, int separation = 8, int seed = 11)
    {
        var sheet = new PanelContainer { Theme = PaperTheme };
        sheet.AddThemeStyleboxOverride("panel", PaperBox(padding, seed));
        parent.AddChild(sheet);
        column = VBox(sheet, separation);
        return sheet;
    }

    /// <summary>The head of a panel: its title, and at the other end the key that closes it.</summary>
    public static Label Header(Node parent, string title, Action? close = null, string key = "Esc")
    {
        HBoxContainer row = HBox(parent, 20);
        Label name = Label(title, Letter.Title);
        name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        row.AddChild(name);
        if (close is not null)
        {
            row.AddChild(KeyButton(key, close));
        }

        return name;
    }

    /// <summary>The head of a column: what it is, and how it is used in quiet words at the other end.</summary>
    public static Label Caption(Node parent, string title, string hint = "")
    {
        HBoxContainer row = HBox(parent, 16);
        Label name = Label(title);
        name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        row.AddChild(name);
        if (hint.Length > 0)
        {
            row.AddChild(Label(hint, Letter.Text, Tone.Dim, HorizontalAlignment.Right));
        }

        return name;
    }

    /// <summary>A text of several lines, as wide as <paramref name="width"/>.</summary>
    public static Label Wrapped(string text, float width, Tone tone = Tone.Normal, HorizontalAlignment align = HorizontalAlignment.Left)
    {
        Label label = Label(text, Letter.Text, tone, align);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.CustomMinimumSize = new Vector2(width, 0f);
        return label;
    }

    /// <summary>Empty room in a column or a row.</summary>
    public static Control Gap(Node parent, float size)
    {
        var gap = new Control { CustomMinimumSize = new Vector2(size, size), MouseFilter = Control.MouseFilterEnum.Ignore };
        parent.AddChild(gap);
        return gap;
    }

    /// <summary>A pen rule across a column.</summary>
    public static HSeparator Rule(Node parent)
    {
        var rule = new HSeparator { MouseFilter = Control.MouseFilterEnum.Ignore };
        parent.AddChild(rule);
        return rule;
    }

    /// <summary>A name on the left and its value on the right, one under another in a list.</summary>
    public static Label Pair(Node parent, string name, string value, Tone tone = Tone.Normal)
    {
        HBoxContainer row = HBox(parent, 12);
        Label left = Label(name, Letter.Text, Tone.Dim);
        left.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        row.AddChild(left);
        Label right = Label(value, Letter.Text, tone, HorizontalAlignment.Right);
        row.AddChild(right);
        return right;
    }

    /// <summary>An amount of something with its picture: gold, dust, orbs. Returns the number.</summary>
    public static Label Amount(Node parent, string currency, long amount, float icon = 24f)
    {
        HBoxContainer row = HBox(parent, 8);
        TextureRect picture = PixelIcon(Items.ItemArt.ForCurrency(currency), icon);
        picture.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        row.AddChild(picture);
        Label number = Label($"{amount:N0}");
        number.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        row.AddChild(number);
        return number;
    }

    /// <summary>A text field with a placeholder, themed (see Build).</summary>
    public static LineEdit Field(string placeholder, float minWidth) => new() { PlaceholderText = placeholder, CustomMinimumSize = new Vector2(minWidth, 40f) };

    /// <summary>Marks a field wrong (its line turns red) or clears it.</summary>
    public static void FieldError(LineEdit field, bool wrong)
    {
        if (wrong)
        {
            field.AddThemeStyleboxOverride("normal", WritingLine(Ink.Red.Light, false));
            field.AddThemeStyleboxOverride("focus", WritingLine(Ink.Red.Light, true));
        }
        else
        {
            field.RemoveThemeStyleboxOverride("normal");
            field.RemoveThemeStyleboxOverride("focus");
        }
    }

    /// <summary>A choice from a list.</summary>
    public static OptionButton Options(IEnumerable<string> items, int selected, Action<int>? onChanged)
    {
        var options = new OptionButton { CustomMinimumSize = new Vector2(0f, 36f), FitToLongestItem = false };
        foreach (string item in items)
        {
            options.AddItem(item + " "); // the engine cuts the last pixel of a button's text: what is cut is a space
        }

        if (options.ItemCount > 0)
        {
            options.Selected = Mathf.Clamp(selected, 0, options.ItemCount - 1);
        }

        options.ItemSelected += i => onChanged?.Invoke((int)i);
        return options;
    }

    public static CheckBox Check(string text, bool on, Action<bool>? onChanged)
    {
        var check = new CheckBox { Text = text + " ", ButtonPressed = on, CustomMinimumSize = new Vector2(0f, 36f) };
        check.Toggled += v => onChanged?.Invoke(v);
        return check;
    }

    public static ProgressBar Bar(Color fill, float height = 12f)
    {
        var bar = new ProgressBar { ShowPercentage = false, CustomMinimumSize = new Vector2(0f, height), MaxValue = 1, Step = 0 };
        bar.AddThemeStyleboxOverride("fill", Fill(Ink.Ramp.Of(fill)));
        return bar;
    }

    /// <summary>A full-screen root Control with the theme applied.</summary>
    public static Control FullRect(Node parent)
    {
        var root = new Control { Theme = Theme, MouseFilter = Control.MouseFilterEnum.Ignore };
        parent.AddChild(root);
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        return root;
    }

    /// <summary>A dimmed full-screen backdrop that eats clicks.</summary>
    public static ColorRect Dim(Control parent, float alpha = 0.5f)
    {
        var dim = new ColorRect { Color = Ink.Hex("0d0a0b", alpha), MouseFilter = Control.MouseFilterEnum.Stop };
        parent.AddChild(dim);
        dim.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        return dim;
    }

    public static CenterContainer Center(Control parent)
    {
        var center = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        parent.AddChild(center);
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        return center;
    }

    public static VBoxContainer VBox(Node parent, int separation = 10)
    {
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", separation);
        parent.AddChild(box);
        return box;
    }

    public static HBoxContainer HBox(Node parent, int separation = 10)
    {
        var box = new HBoxContainer();
        box.AddThemeConstantOverride("separation", separation);
        parent.AddChild(box);
        return box;
    }

    /// <summary>Crisp pixels, or smooth when the art is larger than its place: dropping pixels would garble it.</summary>
    private static CanvasItem.TextureFilterEnum PixelFilter(Texture2D? texture, float size) =>
        texture is not null && Mathf.Max(texture.GetWidth(), texture.GetHeight()) > size ? CanvasItem.TextureFilterEnum.Linear : CanvasItem.TextureFilterEnum.Nearest;

    /// <summary>A pixel-art icon (orbs, dust, items) kept crisp at <paramref name="size"/>.</summary>
    public static TextureRect PixelIcon(Texture2D? texture, float size) => new()
    {
        Texture = texture,
        TextureFilter = PixelFilter(texture, size),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        CustomMinimumSize = new Vector2(size, size),
        MouseFilter = Control.MouseFilterEnum.Ignore,
    };

    /// <summary>A key cap ("E", "Esc", "C · K · P").</summary>
    public static PanelContainer KeyCap(string key, float minWidth = 0f, bool paper = false)
    {
        var box = new PanelContainer { CustomMinimumSize = new Vector2(minWidth, 0f), MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        box.AddThemeStyleboxOverride("panel", new InkBox((c, r) => KeyShape(c, r, paper ? Ink.OnPaperDim : Ink.Faint, !paper), 8f, 3f));
        Label text = Label(key, Letter.Text, Tone.Normal, HorizontalAlignment.Center);
        box.AddChild(text);
        return box;
    }

    /// <summary>The shape of a key: a frame, thicker along the bottom.</summary>
    public static void KeyShape(Rid c, Rect2 r, Color line, bool filled = true)
    {
        r = new Rect2(Ink.Snap(r.Position), Ink.Snap(r.Size));
        if (filled)
        {
            Ink.Rect(c, r.GrowIndividual(-2f, 0f, -2f, 0f), Ink.Black);
        }

        Ink.Frame(c, r, line);
        Ink.Px(c, r.Position.X + Ink.U, r.End.Y - 2f * Ink.U, r.Size.X - 2f * Ink.U, Ink.U, line.Darkened(0.45f));
    }

    public static TextureRect Icon(Texture2D? texture, float size)
    {
        return new TextureRect
        {
            Texture = texture,
            CustomMinimumSize = new Vector2(size, size),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = PixelFilter(texture, size),
        };
    }

    /// <summary>
    /// Where each portrait's face is, in its own pixels: a frame smaller than the picture shows the part around it.
    /// </summary>
    private static readonly Dictionary<string, Vector2> PortraitFaces = new()
    {
        ["player"] = new(60f, 66f),
        ["rogue"] = new(57f, 52f),
        ["barbarian"] = new(54f, 50f),
        ["warlock"] = new(60f, 52f),
        ["warrior"] = new(51f, 60f),
        ["paladin"] = new(54f, 50f),
        ["samurai"] = new(48f, 50f),
        ["ascendant"] = new(57f, 55f),
        ["ninja"] = new(59f, 47f),
        ["sage"] = new(59f, 42f),
        ["assassin"] = new(53f, 44f),
        ["arehucaz"] = new(54f, 46f),
    };

    /// <summary>
    /// A character's portrait (assets/portraits, 128×128, docs/design/art-pipeline.md -> "Portraits") in a
    /// brushed frame, red for the one chosen, never resized: a frame that is too small for it closes in on the face, so its pixels stay as big as
    /// the rest of the game's. Falls back to the idle frame of the class sprite.
    /// </summary>
    public static Control Portrait(string sprite, float size, bool chosen = false) => Portrait(sprite, new Vector2(size, size), chosen);

    public static Control Portrait(string sprite, Vector2 size, bool chosen = false)
    {
        // The strokes pass the edge, the picture does not: it is the hole inside that clips.
        var frame = new PanelContainer { CustomMinimumSize = size, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        frame.AddThemeStyleboxOverride("panel", new InkBox((c, r) =>
        {
            Ink.Stroke(c, r.GrowIndividual(7f, 4f, 8f, 5f), chosen ? Ink.Red : Ink.Ash, 6, 8f);
            Ink.Rect(c, r, Ink.Black);
        }, 0f, 0f));
        Vector2 inner = size;
        string portrait = $"res://assets/portraits/{sprite}.png";
        string frames = $"res://assets/sprites/player/{sprite}.tres";
        TextureRect picture;
        if (ResourceLoader.Exists(portrait))
        {
            var texture = GD.Load<Texture2D>(portrait);
            Vector2 whole = texture.GetSize();
            var part = new Vector2(Mathf.Floor(Mathf.Min(inner.X, whole.X)), Mathf.Floor(Mathf.Min(inner.Y, whole.Y)));
            Vector2 corner = (PortraitFaces.GetValueOrDefault(sprite, whole / 2f) - part / 2f).Clamp(Vector2.Zero, whole - part).Floor();
            picture = new TextureRect
            {
                Texture = new AtlasTexture { Atlas = texture, Region = new Rect2(corner, part) },
                StretchMode = TextureRect.StretchModeEnum.KeepCentered,
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                SizeFlagsVertical = Control.SizeFlags.ShrinkEnd,
            };
        }
        else
        {
            Texture2D? texture = ResourceLoader.Exists(frames) && GD.Load<SpriteFrames>(frames) is { } sf && sf.HasAnimation("idle") ? sf.GetFrameTexture("idle", 0) : null;
            picture = Icon(texture, Mathf.Min(inner.X, inner.Y));
        }

        picture.MouseFilter = Control.MouseFilterEnum.Ignore;
        var hole = new PanelContainer { ClipContents = true, MouseFilter = Control.MouseFilterEnum.Ignore };
        hole.AddThemeStyleboxOverride("panel", Nothing);
        hole.AddChild(picture);
        frame.AddChild(hole);
        return frame;
    }

    private const string InstantTooltipName = "InstantTooltip";

    /// <summary>
    /// The one tooltip of the UI: shows on the very frame the mouse enters
    /// <paramref name="target"/> (Godot's built-in one waits for the mouse to rest
    /// and is unthemed) — docs/design/crafting.md -> "Orb tooltips". One
    /// <see cref="HoverTooltip"/> per canvas layer is shared by every control on it.
    /// <paramref name="fill"/> runs on every enter and builds the content with
    /// <see cref="HoverTooltip.Begin"/> / <see cref="HoverTooltip.AddLine"/>.
    /// Disabled buttons still get it (a disabled BaseButton keeps its mouse filter).
    /// </summary>
    public static void InstantTooltip(Control target, Action<HoverTooltip> fill)
    {
        if (target.MouseFilter == Control.MouseFilterEnum.Ignore)
        {
            target.MouseFilter = Control.MouseFilterEnum.Pass;
        }

        // Disabled or hidden: hide only if this control's tooltip is the one up.
        void Hide()
        {
            if (FindTooltip(target) is { } tip && tip.Source == target)
            {
                tip.Source = null;
                tip.HideTooltip();
            }
        }

        target.MouseEntered += () =>
        {
            if (EnsureTooltip(target) is not { } tip)
            {
                return;
            }

            tip.Source = target;
            tip.HideTooltip();
            tip.Clear();
            fill(tip);
            if (tip.HasContent)
            {
                tip.ShowTooltip();
            }
        };
        target.MouseExited += Hide;
        target.VisibilityChanged += () =>
        {
            if (!target.IsVisibleInTree())
            {
                Hide();
            }
        };
        target.TreeExiting += Hide;
    }

    /// <summary>
    /// Refills a control's instant tooltip while the mouse is still inside it: for a control
    /// that draws several things the mouse can point at (Escaldón's tree canvas), where the
    /// tooltip must follow the item under the mouse rather than be filled once on entry.
    /// <paramref name="fill"/> adding nothing hides it.
    /// </summary>
    public static void RefreshInstantTooltip(Control target, Action<HoverTooltip> fill)
    {
        if (EnsureTooltip(target) is not { } tip)
        {
            return;
        }

        tip.Source = target;
        tip.Clear();
        fill(tip);
        if (tip.HasContent)
        {
            tip.ShowTooltip();
        }
        else
        {
            tip.HideTooltip();
        }
    }

    /// <summary>A plain tooltip: the first line is the title, the rest dim text.</summary>
    public static void InstantTooltip(Control target, Func<string> text) => InstantTooltip(target, tip =>
    {
        string[] lines = text().Split('\n');
        if (lines.Length == 0 || lines[0].Length == 0)
        {
            return;
        }

        tip.Begin(lines[0], Gold);
        foreach (string line in lines[1..])
        {
            tip.AddLine(line, Text);
        }
    });

    public static void InstantTooltip(Control target, string text) => InstantTooltip(target, () => text);

    private static Node? TooltipParent(Control target)
    {
        Node? n = target.GetParent();
        while (n is not null and not CanvasLayer)
        {
            n = n.GetParent();
        }

        return n ?? target.GetWindow();
    }

    private static HoverTooltip? FindTooltip(Control target) => TooltipParent(target)?.GetNodeOrNull<HoverTooltip>(InstantTooltipName);

    private static HoverTooltip? EnsureTooltip(Control target)
    {
        Node? parent = TooltipParent(target);
        if (parent is null)
        {
            return null;
        }

        if (parent.GetNodeOrNull<HoverTooltip>(InstantTooltipName) is { } existing)
        {
            return existing;
        }

        var tip = new HoverTooltip { Name = InstantTooltipName, Theme = Theme };
        parent.AddChild(tip);
        return tip;
    }

    public static string FormatTime(float seconds)
    {
        int s = Mathf.Max(0, Mathf.FloorToInt(seconds));
        return $"{s / 60:00}:{s % 60:00}";
    }
}
