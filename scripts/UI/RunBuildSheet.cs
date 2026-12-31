#nullable enable
using System.Linq;
using System.Text.RegularExpressions;
using Godot;
using ArpgGame.Progression;
using ArpgGame.Skills;

namespace ArpgGame.UI;

/// <summary>
/// What this run's cards have built so far, on a sheet of paper beside the pause menu — docs/design/menus.md ->
/// "Pause": the skills with their level, every upgrade with the sum of what its cards gave, and the keystones
/// with what they do. Built anew each time the menu opens.
/// </summary>
public static class RunBuildSheet
{
    private const float Width = 600f, Height = 520f, Gap = 24f, Bar = 28f;

    public static Control Create(RunBuild build)
    {
        var holder = new MarginContainer { Name = "RunBuildSheet" };
        PanelContainer sheet = UiTheme.Sheet(holder, out VBoxContainer page);
        sheet.Name = "Sheet";
        page.AddChild(UiTheme.Label("Your build", UiTheme.Letter.Lead));
        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        page.AddChild(scroll);
        VBoxContainer list = UiTheme.VBox(scroll, 8);
        list.CustomMinimumSize = new Vector2(Width, 0f); // clear of the scroll bar
        list.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;

        GridContainer skills = Grid(list);
        foreach (SkillInstance skill in build.Skills)
        {
            HBoxContainer row = UiTheme.HBox(skills, 8);
            row.AddChild(UiTheme.PixelIcon(skill.Definition.Icon, 32f));
            string supports = string.Join(", ", skill.Attached.OfType<SupportGem>().Select(g => g.Definition.Name));
            Entry(row, skill.DisplayName, $"Level {skill.Level} of {RunBuild.MaxSkillLevel}" + (supports.Length > 0 ? $", {supports}" : ""), Column - 40f);
        }

        Section(list, "Upgrades");
        if (build.PassiveRanks.Count == 0)
        {
            list.AddChild(UiTheme.Wrapped("None yet. Level up and choose an upgrade", Width, UiTheme.Tone.Dim));
        }

        GridContainer upgrades = Grid(list);
        foreach ((PassiveDefinition passive, int rank, float power) in build.Upgrades)
        {
            // A discrete upgrade says the same on every card: its text is one card's worth.
            string effect = passive.Describe(power) + (!passive.Scales && rank > 1 ? "\nEach time" : "");
            Entry(upgrades, passive.Name, effect, Column, rank > 1 ? $"{rank} times" : "");
        }

        if (build.Keystones.Count > 0)
        {
            Section(list, "Keystones");
            GridContainer keystones = Grid(list);
            foreach (string id in build.Keystones)
            {
                KeystoneDefinition keystone = UpgradeCatalog.Keystones.First(k => k.Id == id);
                Entry(keystones, keystone.Name, Flow(keystone.Description), Column);
            }
        }

        // As tall as what it holds, up to the height of the screen; the wheel moves the rest.
        void Fit() => scroll.CustomMinimumSize = new Vector2(Width + Bar, Mathf.Min(Height, list.GetCombinedMinimumSize().Y));
        list.MinimumSizeChanged += Fit;
        Fit();
        return holder;
    }

    private const float Column = (Width - Gap) / 2f;

    /// <summary>A card breaks some sentences by hand for its own width: here they run on.</summary>
    private static string Flow(string text) => Regex.Replace(text, @"\n(?=\p{Ll})", " ");

    private static GridContainer Grid(Node parent)
    {
        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", (int)Gap);
        grid.AddThemeConstantOverride("v_separation", 12);
        parent.AddChild(grid);
        return grid;
    }

    private static void Section(Node list, string title)
    {
        UiTheme.Rule(list);
        list.AddChild(UiTheme.Label(title, UiTheme.Letter.Lead));
    }

    private static void Entry(Node parent, string name, string says, float width, string note = "")
    {
        VBoxContainer box = UiTheme.VBox(parent, 0);
        box.CustomMinimumSize = new Vector2(width, 0f);
        UiTheme.Caption(box, name, note);
        box.AddChild(UiTheme.Wrapped(says, width, UiTheme.Tone.Dim));
    }
}
