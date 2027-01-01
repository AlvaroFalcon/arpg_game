#nullable enable
using System;
using System.Linq;
using Godot;
using ArpgGame.Items;
using ArpgGame.World;

namespace ArpgGame.UI;

/// <summary>
/// "Your hideout" — the town guide (docs/design/menus.md -> "Hideout HUD"). Opens by
/// itself on an account's first visit and from the ? key cap afterwards: a card per
/// station (what it's for and where it stands now) and the controls that matter here.
/// </summary>
public partial class TownGuidePanel : ModalPanel
{
    public HideoutData Data { get; set; } = null!;

    /// <summary>Where "the guide has been seen" is kept: the account's own town (a guest
    /// browses the host's town but the flag is theirs). Null: <see cref="Data"/>.</summary>
    public HideoutData? SeenOn { get; set; }

    /// <summary>Walks to a station when its card's "Show me" is pressed.</summary>
    public Action<string>? ShowMe { get; set; }

    protected override string Title => "Your hideout";

    protected override Vector2 FrameSize => new(1160f, 0f);

    private VBoxContainer _cards = null!;

    protected override void Build(VBoxContainer body)
    {
        body.AddChild(UiTheme.Wrapped("Your town between realities. Walk up to a station and press F, or press Tab and click a place on the map to walk there.", 960f, UiTheme.Tone.Dim));
        HBoxContainer columns = UiTheme.HBox(body, 40);
        _cards = UiTheme.VBox(columns, 4);
        _cards.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;

        PanelContainer sheet = UiTheme.Sheet(columns, out VBoxContainer keys, 20f, 8, 17);
        sheet.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
        keys.AddChild(UiTheme.Label("Controls", UiTheme.Letter.Head));
        foreach ((string caps, string what) in new[]
        {
            ("Click", "Walk there"), ("F", "Use the station you're next to"), ("I", "Inventory and crafting orbs"), ("C", "Character"), ("K", "Skills"), ("P", "Passive tree"),
            ("J", "Quest log"), ("H", "Edit your town"), ("1 2", "Life and mana flasks"), ("Space", "Dodge"), ("Shift", "Sprint"), ("Tab", "Town map"), ("Esc", "Menu, settings and Edit HUD"),
        })
        {
            HBoxContainer row = UiTheme.HBox(keys, 12);
            HBoxContainer place = UiTheme.HBox(row, 4);
            place.CustomMinimumSize = new Vector2(64f, 0f);
            place.Alignment = BoxContainer.AlignmentMode.End;
            foreach (string cap in caps.Split(' '))
            {
                place.AddChild(UiTheme.KeyCap(cap, 26f, paper: true));
            }

            row.AddChild(UiTheme.Label(what));
        }

        body.AddChild(UiTheme.PrimaryButton("Let's go", Close, 160f));
        body.GetChild<Control>(body.GetChildCount() - 1).SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
    }

    public override void Refresh()
    {
        ClearChildren(_cards);
        foreach (PropDef def in HideoutCatalog.Props.Where(p => p.Station))
        {
            HBoxContainer row = UiTheme.HBox(_cards, 16);
            row.CustomMinimumSize = new Vector2(0f, 44f);
            TextureRect picture = UiTheme.PixelIcon(TownMap.Icon(def.Id), 32f);
            picture.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            row.AddChild(picture);
            VBoxContainer text = UiTheme.VBox(row, 0);
            text.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            text.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            UiTheme.Caption(text, def.Name, Data.Find(def.Id) is { } p ? HideoutTown.QuarterOf(p.Position) : "");
            text.AddChild(UiTheme.Wrapped(def.Blurb.TrimEnd('.'), 520f, UiTheme.Tone.Dim));
            string id = def.Id;
            InkButton go = UiTheme.Button("Show me", () => { Close(); ShowMe?.Invoke(id); }, 104f);
            go.CustomMinimumSize = new Vector2(104f, 36f);
            go.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            row.AddChild(go);
        }
    }

    protected override void OnClosed()
    {
        (SeenOn ?? Data).GuideSeen = true;
    }
}
