#nullable enable
using System;
using Godot;
using ArpgGame.Core;

namespace ArpgGame.UI;

/// <summary>
/// Audio / display / gameplay settings — docs/design/menus.md -> "Settings".
/// One panel used by both the main menu and the pause menu. Every control
/// writes straight through to <see cref="GameSettings"/> (changes apply
/// live); the file is saved when the panel closes.
/// </summary>
public partial class SettingsPanel : PanelContainer
{
    public event Action? Closed;

    /// <summary>Wide enough for the widest row (the ultrawide toggle) on every tab.</summary>
    public const float PanelWidth = 720f;

    public static SettingsPanel Create(Control parent)
    {
        var panel = new SettingsPanel { Theme = UiTheme.Theme, CustomMinimumSize = new Vector2(PanelWidth, 0f) };
        parent.AddChild(panel);
        return panel;
    }

    public override void _Ready()
    {
        GameSettings? settings = GameSettings.Get(this);
        VBoxContainer root = UiTheme.VBox(this, 16);
        AddThemeStyleboxOverride("panel", UiTheme.Blot(28f, 40f, 8));
        root.AddChild(UiTheme.Label("Settings", UiTheme.Letter.Title));

        // Three tabs, each scrolling on its own: the panel never grows past the
        // screen (it used to, and the Gameplay section and Back fell off the bottom).
        // The panel keeps one size whichever tab is open (owner report: it used to
        // resize on every tab switch, since a TabContainer measures only the open
        // tab by default and Display's rows are the widest).
        var tabs = new TabContainer { SizeFlagsVertical = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0f, 436f), UseHiddenTabsForMinSize = true, Name = "Tabs" };
        root.AddChild(tabs);

        VBoxContainer audio = Tab(tabs, "Audio");
        AddSlider(audio, "Master volume", settings?.MasterVolume ?? 0.8f, v => settings?.SetMasterVolume(v));
        AddSlider(audio, "Music volume", settings?.MusicVolume ?? 0.7f, v => settings?.SetMusicVolume(v));
        AddSlider(audio, "Effects volume", settings?.SfxVolume ?? 0.8f, v => settings?.SetSfxVolume(v));

        VBoxContainer display = Tab(tabs, "Display");
        OptionButton? size = null;
        AddOptions(display, "Window mode", new[] { "Windowed", "Borderless", "Fullscreen" }, (int)(settings?.WindowMode ?? WindowModeKind.Borderless), i =>
        {
            settings?.SetWindowMode((WindowModeKind)i);
            if (size is not null)
            {
                size.Disabled = i != (int)WindowModeKind.Windowed;
            }
        });
        Vector2I current = settings?.WindowSize ?? new Vector2I(1600, 900);
        size = AddOptions(display, "Window size", Array.ConvertAll(GameSettings.WindowSizes, v => $"{v.X} × {v.Y}{AspectLabel(v)}"),
            Math.Max(0, Array.IndexOf(GameSettings.WindowSizes, current)), i => settings?.SetWindowSize(GameSettings.WindowSizes[i]));
        size.Disabled = settings?.WindowMode != WindowModeKind.Windowed;
        AddToggle(display, "Fill ultrawide screens (off: 16:9 with side bars)", settings?.FillWideScreens ?? true, v => settings?.SetFillWideScreens(v));
        AddToggle(display, "V-Sync", settings?.VSync ?? true, v => settings?.SetVSync(v));
        AddToggle(display, "Show FPS (F3)", settings?.ShowFps ?? false, v => settings?.SetShowFps(v));

        VBoxContainer gameplay = Tab(tabs, "Gameplay");
        AddToggle(gameplay, "Life and mana bars over your character", settings?.OverheadBars ?? true, v => settings?.SetOverheadBars(v));
        AddToggle(gameplay, "Screen shake", settings?.ScreenShake ?? true, v => settings?.SetScreenShake(v));
        AddOptions(gameplay, "Damage numbers", new[] { "Full (tags, skill icons, big-hit flash)", "Compact (numbers only)", "Off" },
            (int)(settings?.DamageNumberMode ?? DamageNumberMode.Full), i => settings?.SetDamageNumberMode((DamageNumberMode)i));
        AddToggle(gameplay, "Admin mode (max-level test characters)", settings?.AdminMode ?? false, v => settings?.SetAdminMode(v));
        UiTheme.Gap(gameplay, 4f);
        gameplay.AddChild(UiTheme.Label("Controls", UiTheme.Letter.Text, UiTheme.Tone.Dim));
        var keys = new GridContainer { Columns = 6 };
        keys.AddThemeConstantOverride("h_separation", 12);
        keys.AddThemeConstantOverride("v_separation", 4);
        gameplay.AddChild(keys);
        foreach ((string key, string what) in new[]
        {
            ("WASD", "Move"), ("F", "Interact"), ("I", "Inventory"),
            ("Space", "Dodge"), ("G", "Pick up"), ("C", "Character"),
            ("Shift", "Sprint"), ("Tab", "Map"), ("K", "Skills"),
            ("LMB RMB Q E", "Skills"), ("1 2", "Flasks"), ("P", "Passive tree"),
            ("J", "Quests"), ("F3", "FPS"), ("Esc", "Menu"),
        })
        {
            PanelContainer cap = UiTheme.KeyCap(key);
            cap.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
            keys.AddChild(cap);
            Label does = UiTheme.Label(what, UiTheme.Letter.Text, UiTheme.Tone.Dim);
            does.CustomMinimumSize = new Vector2(96f, 0f);
            keys.AddChild(does);
        }

        Button back = UiTheme.Button("Back", Close);
        back.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        root.AddChild(back);
        UiTheme.FocusLater(back);
    }

    private static string AspectLabel(Vector2I v) => (v.X / (float)v.Y) switch { > 3f => "  (32:9)", > 2f => "  (21:9)", _ => "" };

    /// <summary>A tab page that scrolls vertically if its rows don't fit.</summary>
    private static VBoxContainer Tab(TabContainer tabs, string title)
    {
        var scroll = new ScrollContainer { Name = title, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        tabs.AddChild(scroll);
        var box = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        box.AddThemeConstantOverride("separation", 8);
        var pad = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foreach (string side in new[] { "left", "right", "top", "bottom" })
        {
            pad.AddThemeConstantOverride($"margin_{side}", 12);
        }

        scroll.AddChild(pad);
        pad.AddChild(box);
        return box;
    }

    private const float NameWidth = 220f;

    private static HBoxContainer Row(VBoxContainer box, string text)
    {
        HBoxContainer row = UiTheme.HBox(box, 16);
        row.CustomMinimumSize = new Vector2(0f, 36f);
        Label label = UiTheme.Label(text);
        label.CustomMinimumSize = new Vector2(NameWidth, 0f);
        label.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(label);
        return row;
    }

    private static OptionButton AddOptions(VBoxContainer box, string text, string[] items, int selected, Action<int> onChanged)
    {
        OptionButton options = UiTheme.Options(items, selected, onChanged);
        options.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        Row(box, text).AddChild(options);
        return options;
    }

    public void Close()
    {
        GameSettings.Get(this)?.Save();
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

    private static void AddSlider(VBoxContainer box, string text, float value, Action<float> onChanged)
    {
        HBoxContainer row = Row(box, text);
        var slider = new HSlider { MinValue = 0, MaxValue = 1, Step = 0.05, Value = value, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter, CustomMinimumSize = new Vector2(240f, 24f) };
        Label pct = UiTheme.Label($"{Mathf.RoundToInt(value * 100)}%", UiTheme.Letter.Text, UiTheme.Tone.Dim, HorizontalAlignment.Right);
        pct.CustomMinimumSize = new Vector2(52f, 0f);
        pct.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        slider.ValueChanged += v =>
        {
            onChanged((float)v);
            pct.Text = $"{Mathf.RoundToInt((float)v * 100)}%";
        };
        row.AddChild(slider);
        row.AddChild(pct);
    }

    private static void AddToggle(VBoxContainer box, string text, bool value, Action<bool> onChanged) => box.AddChild(UiTheme.Check(text, value, onChanged));
}
