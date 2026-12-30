#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace ArpgGame.Tools;

/// <summary>
/// The same small menu in every proposed look, to choose one (docs/design/ui-proposals.md). Keys 1 to 6 change
/// the look and 0 shows today's; everything answers to the mouse. `-- --out=DIR` saves a picture of each and quits.
/// </summary>
public partial class UiLab : Control
{
    private static readonly Func<LabLook>[] Looks = { () => new TodayLook(), () => new GlassLook(), () => new ShardLook(), () => new BrushLook(), () => new PixelLook(), () => new PixelInkLook(false), () => new PixelInkLook(true) };

    private sealed record Thing(string Art, int X, int Y, int W, int H, int Rarity);

    private static readonly Thing[] Bag =
    {
        new("bone_dagger", 0, 0, 1, 2, 2), new("iron_axe", 1, 0, 2, 3, 0), new("ringmail_vest", 3, 0, 2, 3, 2), new("iron_wand", 5, 0, 1, 2, 1), new("oak_buckler", 6, 0, 2, 2, 1),
        new("rawhide_boots", 8, 0, 2, 2, 4), new("copper_ring", 5, 2, 1, 1, 1), new("copper_amulet", 6, 2, 1, 1, 3), new("rope_belt", 7, 2, 2, 1, 0), new("leather_cap", 10, 0, 2, 2, 0),
    };

    private LabLook _look = null!;
    private Control? _menu;
    private int _selected;
    private Button? _hovered;

    public override async void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var image = GD.Load<Texture2D>("res://assets/ui/lab/backdrop.jpg");
        var back = new TextureRect { Texture = image, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, TextureFilter = TextureFilterEnum.Linear };
        AddChild(back);
        back.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        string? dir = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--out="))?[6..];
        string[]? only = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--looks="))?[8..].Split(',');
        if (dir is null)
        {
            Show(1);
            return;
        }

        for (int i = 0; i < Looks.Length; i++)
        {
            if (only is not null && !only.Contains(i.ToString()))
            {
                continue;
            }

            Show(i);
            await Frames(3);
            GetViewport().PushInput(new InputEventMouseMotion { Position = GetViewport().GetFinalTransform() * _hovered!.GetGlobalRect().GetCenter() });
            if (OS.GetCmdlineUserArgs().Contains("--focus"))
            {
                _hovered.GrabFocus();
            }

            await Frames(3);
            GetViewport().GetTexture().GetImage().SavePng($"{dir}/look-{i}.png");
            GD.Print($"[UILAB] {i} {_look.Name}");
        }

        GetTree().Quit();
    }

    private async Task Frames(int n)
    {
        for (int i = 0; i < n; i++)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        }
    }

    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true } key && key.Keycode is >= Key.Key0 and <= Key.Key6)
        {
            Show((int)(key.Keycode - Key.Key0));
        }
    }

    private void Show(int i)
    {
        _menu?.QueueFree();
        _look = Looks[i]();
        _menu = new Control { MouseFilter = MouseFilterEnum.Ignore, Theme = new Theme { DefaultFont = _look.Body, DefaultFontSize = _look.BodySize } };
        AddChild(_menu);
        _menu.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _look.Scene(_menu);
        Header();
        LeftColumn(Column(_look.Left));
        RightColumn(Column(_look.Right));
        Footer();
    }

    private Control At(Rect2 r, Control c)
    {
        _menu!.AddChild(c);
        c.Position = r.Position;
        c.Size = r.Size;
        return c;
    }

    private VBoxContainer Column(Rect2 r)
    {
        var box = (VBoxContainer)At(r, new VBoxContainer());
        box.AddThemeConstantOverride("separation", 0);
        return box;
    }

    private Label Say(Node parent, string text, Color color, int size, Font? font = null, bool grow = false)
    {
        var label = new Label { Text = text, VerticalAlignment = VerticalAlignment.Center };
        label.AddThemeFontOverride("font", font ?? _look.Body);
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color);
        label.AddThemeConstantOverride("line_spacing", 0);
        label.SizeFlagsHorizontal = grow ? SizeFlags.ExpandFill : SizeFlags.Fill;
        parent.AddChild(label);
        return label;
    }

    private static Control Gap(Node parent, float h)
    {
        var gap = new Control { CustomMinimumSize = new Vector2(0f, h), MouseFilter = MouseFilterEnum.Ignore };
        parent.AddChild(gap);
        return gap;
    }

    private static HBoxContainer Line(Node parent, float height, int separation = 8)
    {
        var line = new HBoxContainer { CustomMinimumSize = new Vector2(0f, height) };
        line.AddThemeConstantOverride("separation", separation);
        parent.AddChild(line);
        return line;
    }

    private static Drawn Draw(Node parent, Vector2 size, Action<Drawn> paint)
    {
        var d = new Drawn { CustomMinimumSize = size, Paint = paint, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        parent.AddChild(d);
        return d;
    }

    private Button Press(Node parent, string text, Kind kind, Part part, float width = 0f, bool disabled = false)
    {
        var b = new Button { Text = Whole(text), Disabled = disabled, CustomMinimumSize = new Vector2(width, 40f), FocusMode = FocusModeEnum.All };
        b.AddThemeFontOverride("font", _look.Strong);
        foreach ((string name, State s) in new[] { ("normal", State.Normal), ("hover", State.Hover), ("pressed", State.Pressed), ("disabled", State.Disabled), ("focus", State.Focus) })
        {
            b.AddThemeStyleboxOverride(name, _look.Button(kind, s, part));
        }

        foreach ((string name, State s) in new[] { ("font_color", State.Normal), ("font_hover_color", State.Hover), ("font_pressed_color", State.Pressed), ("font_disabled_color", State.Disabled), ("font_focus_color", State.Normal) })
        {
            b.AddThemeColorOverride(name, _look.ButtonText(kind, s, part));
        }

        parent.AddChild(b);
        return b;
    }

    private void Cap(Node parent, string key, string? what, Part part)
    {
        var box = new PanelContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        box.AddThemeStyleboxOverride("panel", _look.KeyCap());
        parent.AddChild(box);
        Label l = Say(box, key, _look.KeyText, _look.SmallSize, _look.Strong);
        l.HorizontalAlignment = HorizontalAlignment.Center;
        if (what is not null)
        {
            Say(parent, what, _look.Dim(part), _look.SmallSize);
        }
    }

    private void Header()
    {
        var line = (HBoxContainer)At(_look.Header, new HBoxContainer());
        line.AddThemeConstantOverride("separation", 8);
        Say(line, "Inventory", _look.Text(Part.Left), _look.TitleSize, _look.Title);
        line.AddChild(new Control { CustomMinimumSize = new Vector2(24f, 0f) });
        foreach ((string name, bool on, int badge) in new[] { ("Gear", true, 0), ("Crafting", false, 2), ("Settings", false, 0) })
        {
            var tab = new Button { Text = Whole(name), SizeFlagsVertical = SizeFlags.ShrinkCenter, CustomMinimumSize = new Vector2(104f, 38f), FocusMode = FocusModeEnum.None };
            tab.AddThemeFontOverride("font", _look.Strong);
            foreach ((string box, State s) in new[] { ("normal", State.Normal), ("hover", State.Hover), ("pressed", State.Pressed) })
            {
                tab.AddThemeStyleboxOverride(box, _look.Tab(s, on));
            }

            tab.AddThemeColorOverride("font_color", _look.TabText(State.Normal, on));
            tab.AddThemeColorOverride("font_hover_color", _look.TabText(State.Hover, on));
            tab.AddThemeColorOverride("font_pressed_color", _look.TabText(State.Hover, on));
            line.AddChild(tab);
            if (badge > 0)
            {
                var b = new PanelContainer { Position = new Vector2(92f, -4f), CustomMinimumSize = new Vector2(20f, 20f) };
                b.AddThemeStyleboxOverride("panel", _look.Badge());
                tab.AddChild(b);
                Say(b, badge.ToString(), _look.BadgeText, 13, _look.Strong).HorizontalAlignment = HorizontalAlignment.Center;
            }
        }

        line.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        line.AddChild(UI.UiTheme.PixelIcon(Items.ItemArt.ForCurrency("gold"), 24f));
        Say(line, "2,100", _look.Text(Part.Left), Step(1), _look.Strong);
        line.AddChild(new Control { CustomMinimumSize = new Vector2(12f, 0f) });
        Cap(line, "Esc", null, Part.Left);
    }

    private void LeftColumn(VBoxContainer box)
    {
        HBoxContainer who = Line(box, 72f, 16);
        var face = new AtlasTexture { Atlas = GD.Load<Texture2D>("res://assets/portraits/barbarian.png"), Region = new Rect2(18f, 14f, 72f, 72f) };
        Draw(who, new Vector2(72f, 72f), d =>
        {
            _look.Portrait(d.GetCanvasItem(), new Rect2(Vector2.Zero, d.Size));
            d.TextureFilter = TextureFilterEnum.Nearest;
            d.DrawTextureRect(face, new Rect2(3f, 3f, 66f, 66f), false);
        });
        var about = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        about.AddThemeConstantOverride("separation", 2);
        who.AddChild(about);
        HBoxContainer name = Line(about, 0f);
        Say(name, "Kaelen", _look.Text(Part.Left), Step(3), _look.Strong, true);
        Say(name, "4,136 / 6,462", _look.Dim(Part.Left), _look.SmallSize);
        Say(about, "Level 24 Juggernaut", _look.Dim(Part.Left), Step(-1));
        Gap(about, 4f);
        Draw(about, new Vector2(0f, 8f), d => _look.Bar(d.GetCanvasItem(), new Rect2(Vector2.Zero, d.Size), 0.64f, Part.Left));
        Gap(box, 20f);

        const float Cell = 40f;
        const int Columns = 12, Rows = 6;
        var grid = Draw(box, new Vector2(Columns * Cell, Rows * Cell), d =>
        {
            Rid c = d.GetCanvasItem();
            d.TextureFilter = TextureFilterEnum.Linear;
            _look.Cells(c, new Rect2(Vector2.Zero, Columns * Cell, Rows * Cell), Columns, Rows, Cell);
            for (int i = 0; i < Bag.Length; i++)
            {
                Thing t = Bag[i];
                var r = new Rect2(t.X * Cell, t.Y * Cell, t.W * Cell, t.H * Cell);
                _look.Item(c, r, t.Rarity, d.Hover && r.HasPoint(d.GetLocalMousePosition()), i == _selected);
                if (Items.ItemArt.ForBase(t.Art) is { } art)
                {
                    d.DrawTextureRect(art, new Rect2(r.GetCenter() - art.GetSize() / 2f, art.GetSize()), false);
                }
            }
        });
        grid.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        grid.Clicked = at =>
        {
            int hit = Array.FindIndex(Bag, t => new Rect2(t.X * Cell, t.Y * Cell, t.W * Cell, t.H * Cell).HasPoint(at));
            _selected = hit >= 0 ? hit : _selected;
        };
        Gap(box, 16f);
        HBoxContainer find = Line(box, 38f, 12);
        var field = new LineEdit { PlaceholderText = "Search items", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        field.AddThemeStyleboxOverride("normal", _look.Field(false));
        field.AddThemeStyleboxOverride("focus", _look.Field(true));
        field.AddThemeColorOverride("font_color", _look.Text(Part.Left));
        field.AddThemeColorOverride("font_placeholder_color", _look.Dim(Part.Left));
        field.AddThemeColorOverride("caret_color", _look.Accent(Part.Left));
        find.AddChild(field);
        Press(find, "Sort", Kind.Normal, Part.Left, 104f);
        Gap(box, 24f);
        HBoxContainer actions = Line(box, 44f, 12);
        Press(actions, "Equip", Kind.Primary, Part.Left, 152f);
        _hovered = Press(actions, "Salvage", Kind.Normal, Part.Left, 104f);
        Press(actions, "Seal", Kind.Normal, Part.Left, 92f, true);
        Press(actions, "Drop", Kind.Danger, Part.Left, 92f);
    }

    private void RightColumn(VBoxContainer box)
    {
        var card = new PanelContainer();
        card.AddThemeStyleboxOverride("panel", _look.Card());
        box.AddChild(card);
        var info = new VBoxContainer();
        info.AddThemeConstantOverride("separation", 1);
        card.AddChild(info);
        Say(info, "Frost Reach", _look.RarityText(2), _look.ItemSize, _look.Strong);
        HBoxContainer kind = Line(info, 0f);
        Say(kind, "Rare bone dagger", _look.Dim(Part.Right), _look.SmallSize + (_look.OneSize ? 0 : 1), null, true);
        Say(kind, "Equipped: Void Ember", _look.Dim(Part.Right), _look.SmallSize);
        Gap(info, 6f);
        Draw(info, new Vector2(0f, 8f), d => _look.Divider(d.GetCanvasItem(), new Rect2(Vector2.Zero, d.Size), Part.Right));
        Gap(info, 2f);
        foreach ((string what, string value, string change) in new[] { ("Damage", "5", "−7"), ("Critical chance", "29%", "+29%"), ("Projectile speed", "13%", "+13%"), ("Maximum life", "5%", "+5%"), ("Cold resistance", "12%", "+12%") })
        {
            HBoxContainer line = Line(info, 24f);
            Say(line, what, _look.Text(Part.Right), _look.BodySize, null, true);
            Label v = Say(line, value, _look.Text(Part.Right), _look.BodySize, _look.Strong);
            v.HorizontalAlignment = HorizontalAlignment.Right;
            Label c = Say(line, change, change[0] == '+' ? _look.Good : _look.Bad, _look.BodySize, _look.Strong);
            c.CustomMinimumSize = new Vector2(64f, 0f);
            c.HorizontalAlignment = HorizontalAlignment.Right;
        }

        Gap(box, 18f);
        Say(box, "Settings", _look.Heading(Part.Right), _look.HeadSize, _look.Head ?? _look.Strong);
        Gap(box, 4f);
        float volume = 0.7f;
        bool on = true;
        HBoxContainer one = Line(box, 34f);
        Say(one, "Music", _look.Text(Part.Right), _look.BodySize, null, true);
        Label percent = null!;
        Drawn slider = Draw(one, new Vector2(176f, 24f), d => _look.Slider(d.GetCanvasItem(), new Rect2(Vector2.Zero, d.Size), volume, d.Hover, Part.Right));
        slider.Clicked = at =>
        {
            volume = Mathf.Clamp(at.X / slider.Size.X, 0f, 1f);
            percent.Text = $"{volume * 100f:0}";
        };
        percent = Say(one, "70", _look.Dim(Part.Right), _look.BodySize);
        percent.CustomMinimumSize = new Vector2(32f, 0f);
        percent.HorizontalAlignment = HorizontalAlignment.Right;
        HBoxContainer two = Line(box, 34f);
        Say(two, "Pick up gold automatically", _look.Text(Part.Right), _look.BodySize, null, true);
        Drawn toggle = Draw(two, new Vector2(48f, 24f), d => _look.Toggle(d.GetCanvasItem(), new Rect2(Vector2.Zero, d.Size), on, d.Hover, Part.Right));
        toggle.Clicked = _ => on = !on;
        Gap(box, 16f);
        Say(box, "Quests", _look.Heading(Part.Right), _look.HeadSize, _look.Head ?? _look.Strong);
        Gap(box, 6f);
        foreach ((string quest, string at, bool chosen) in new[] { ("The shard dealer", "New", true), ("Eleven broken mirrors", "3 / 11", false) })
        {
            var row = new Button { CustomMinimumSize = new Vector2(0f, 36f), FocusMode = FocusModeEnum.None };
            foreach ((string b, State s) in new[] { ("normal", State.Normal), ("hover", State.Hover), ("pressed", State.Pressed) })
            {
                row.AddThemeStyleboxOverride(b, _look.Row(s, chosen));
            }

            box.AddChild(row);
            var line = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            row.AddChild(line);
            line.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            line.OffsetLeft = 14f;
            line.OffsetRight = -14f;
            Say(line, quest, RowText(chosen), _look.BodySize, chosen ? _look.Strong : null, true);
            Say(line, at, chosen ? RowText(true) : _look.Dim(Part.Right), Step(-1));
        }
    }

    /// <summary>Godot 4.1 cuts a button's text to a whole number of units, and with pixel letters at one and a half
    /// times the size the last one fell off ("Sor"): what is cut now is a space.</summary>
    private string Whole(string text) => _look.OneSize ? $" {text} " : text;

    private int Step(int by) => _look.BodySize + (_look.OneSize ? 0 : by);

    private Color RowText(bool chosen) => _look.RowText(chosen);

    private void Footer()
    {
        var line = (HBoxContainer)At(_look.Footer, new HBoxContainer());
        line.AddThemeConstantOverride("separation", 8);
        foreach ((string key, string what) in new[] { ("LMB", "Pick up"), ("RMB", "Equip"), ("Alt", "Modifier tiers"), ("Tab", "Next page") })
        {
            Cap(line, key, what, Part.Left);
            line.AddChild(new Control { CustomMinimumSize = new Vector2(10f, 0f) });
        }
    }
}
