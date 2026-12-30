#nullable enable
using System;
using System.Linq;
using Godot;
using ArpgGame.Characters;
using ArpgGame.Core;

namespace ArpgGame.UI;

/// <summary>
/// Character select and creation — docs/design/menus.md -> "Characters".
/// Lists every character (class, level, best tier cleared) with Play and
/// Delete; "New character" picks a name and one of the three classes, each
/// shown with its sprite, description and class mechanic.
/// </summary>
public partial class CharacterSelect : PanelContainer
{
    public enum PlayPurpose
    {
        Solo,

        /// <summary>Main menu → Play → With friends: the character goes on to the co-op screen.</summary>
        Coop,
    }

    public event Action? Back;

    /// <summary>With friends: a character was chosen (and is the active one).</summary>
    public event Action? CoopChosen;

    /// <summary>Set before adding: what the chosen character is for.</summary>
    public PlayPurpose Purpose { get; set; }

    /// <summary>The "hasn't played the introduction" question is showing (tests).</summary>
    public bool TutorialPromptShowing { get; private set; }

    /// <summary>The title shown (tests).</summary>
    public string TitleText { get; private set; } = "";

    private VBoxContainer _body = null!;
    private string _newClass = "arcanist";
    private LineEdit? _name;
    private int _confirmDelete = -1;

    /// <summary>Set before adding: open on "New character" (from the co-op screen).</summary>
    public bool StartInCreate { get; set; }

    private bool _creating;

    private Profile? Profile => Core.Profile.Get(this);

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(880f, 0f);
        AddThemeStyleboxOverride("panel", UiTheme.Blot(24f));
        _body = UiTheme.VBox(this, 16);
        if (StartInCreate)
        {
            ShowCreate();
        }
        else
        {
            ShowList();
        }
    }

    /// <summary>Esc goes back one step, like every other menu.</summary>
    public override void _Input(InputEvent e)
    {
        if (!IsVisibleInTree() || !e.IsActionPressed("ui_cancel"))
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        if ((_creating && !StartInCreate) || TutorialPromptShowing)
        {
            ShowList();
        }
        else
        {
            Back?.Invoke();
        }
    }

    private void Clear()
    {
        TutorialPromptShowing = false;
        foreach (Node child in _body.GetChildren())
        {
            _body.RemoveChild(child);
            child.QueueFree();
        }
    }

    private void ShowList()
    {
        Clear();
        _creating = false;
        StartInCreate = false;
        TitleText = Purpose == PlayPurpose.Coop ? "Choose who plays with friends" : "Choose your hero";
        _body.AddChild(UiTheme.Label(TitleText, UiTheme.Letter.Title));
        Profile? profile = Profile;
        if (profile is null || !profile.HasCharacters)
        {
            _body.AddChild(UiTheme.Label("No characters yet", UiTheme.Letter.Text, UiTheme.Tone.Dim));
        }
        else
        {
            // More than four rows would push the buttons off a 720p screen: scroll.
            var scroll = new ScrollContainer
            {
                HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
                CustomMinimumSize = new Vector2(0f, Mathf.Min(profile.Characters.Count, 4) * 100f),
            };
            _body.AddChild(scroll);
            VBoxContainer list = UiTheme.VBox(scroll, 4);
            list.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            for (int i = 0; i < profile.Characters.Count; i++)
            {
                int index = i;
                CharacterData c = profile.Characters[i];
                bool last = index == profile.ActiveIndex;
                var row = new PanelContainer();
                row.AddThemeStyleboxOverride("panel", new InkBox((_, _) => { }, 12f, 10f));
                list.AddChild(row);
                HBoxContainer h = UiTheme.HBox(row, 24);
                h.AddChild(UiTheme.Portrait(c.AscendancyDef?.Sprite ?? c.Class.Sprite, 76f, last));
                VBoxContainer info = UiTheme.VBox(h, 4);
                info.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                info.Alignment = BoxContainer.AlignmentMode.Center;
                info.AddChild(UiTheme.Label(c.Name, UiTheme.Letter.Lead));
                info.AddChild(UiTheme.Label($"Level {c.Level} {c.AscendancyDef?.Name ?? c.Class.Name}{(last ? ", last played" : "")}"));
                info.AddChild(UiTheme.Label($"Best tier {c.HighestTierCleared}  ·  {Count(c.RealitiesCleared, "reality", "realities")}  ·  {Count(c.Deaths, "death", "deaths")}", UiTheme.Letter.Text, UiTheme.Tone.Dim));
                Button play = last ? UiTheme.PrimaryButton("Play", () => Play(index), 112f) : UiTheme.Button("Play", () => Play(index), 112f);
                play.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
                h.AddChild(play);
                // Asked twice: the second press deletes.
                Button delete = _confirmDelete == index ? UiTheme.DangerButton("Delete for good", () => Delete(index), 152f) : UiTheme.Button("Delete", () => Delete(index), 112f);
                delete.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
                h.AddChild(delete);
                if (last)
                {
                    UiTheme.FocusLater(play);
                    // Keep the last-played row in view when the list scrolls.
                    scroll.CallDeferred(ScrollContainer.MethodName.EnsureControlVisible, row);
                }
            }
        }

        HBoxContainer buttons = UiTheme.HBox(_body, 20);
        Button create = profile is null || !profile.HasCharacters
            ? UiTheme.PrimaryButton("New character", ShowCreate, 240f)
            : UiTheme.Button("New character", ShowCreate, 240f);
        buttons.AddChild(create);
        buttons.AddChild(UiTheme.Button("Back", () => Back?.Invoke(), 160f));
        if (profile is null || !profile.HasCharacters)
        {
            UiTheme.FocusLater(create);
        }
    }

    private static string Count(int n, string one, string many) => n == 1 ? $"1 {one}" : $"{n} {many}";

    /// <summary>Back, as the button or Esc (tests).</summary>
    public void PressBack() => Back?.Invoke();

    /// <summary>Plays character <paramref name="index"/> (the row's Play button; tests).</summary>
    public void Play(int index)
    {
        Profile?.Select(index);
        Chosen();
    }

    /// <summary>The active character was chosen: solo goes in; with friends goes to the co-op
    /// screen, first asking about the introduction if it is still ahead (docs/design/tutorial.md -> "With friends").</summary>
    private void Chosen()
    {
        if (Purpose != PlayPurpose.Coop)
        {
            Enter();
        }
        else if (Profile?.Active is { TutorialDone: false })
        {
            ShowTutorialPrompt();
        }
        else
        {
            CoopChosen?.Invoke();
        }
    }

    private void ShowTutorialPrompt()
    {
        CharacterData c = Profile!.Active;
        Clear();
        TutorialPromptShowing = true;
        TitleText = $"{c.Name} hasn't played the introduction";
        _body.AddChild(UiTheme.Label(TitleText, UiTheme.Letter.Title));
        Label text = UiTheme.Wrapped("The Threshold takes about 5 minutes and is played alone: it shows the basics, then leads home to your hideout. "
            + "Play it first and join your friends after, or skip it now, the same as \"Skip the introduction\" in its menu.", 760f);
        _body.AddChild(text);
        HBoxContainer buttons = UiTheme.HBox(_body, 20);
        Button first = UiTheme.Button("Play it first (solo)", Enter, 260f);
        Button skip = UiTheme.PrimaryButton("Skip it and play with friends", SkipTutorial, 340f);
        buttons.AddChild(first);
        buttons.AddChild(skip);
        buttons.AddChild(UiTheme.Button("Back", ShowList, 140f));
        UiTheme.FocusLater(skip);
    }

    /// <summary>"Skip it and play with friends" (tests press it).</summary>
    public void SkipTutorial()
    {
        if (Profile is { } profile)
        {
            profile.Active.TutorialDone = true;
            profile.Save();
        }

        CoopChosen?.Invoke();
    }

    /// <summary>New characters start in The Threshold, the introduction
    /// (docs/design/tutorial.md); everyone else goes home.</summary>
    private void Enter()
    {
        if (Profile?.Active is { TutorialDone: false })
        {
            World.RealityLaunch.Tutorial = true;
            Scenes.Go(this, Scenes.Reality);
            return;
        }

        Scenes.Go(this, Scenes.Hideout);
    }

    private void Delete(int index)
    {
        if (_confirmDelete != index)
        {
            _confirmDelete = index;
            ShowList();
            return;
        }

        _confirmDelete = -1;
        Profile?.DeleteCharacter(index);
        ShowList();
    }

    public void ShowCreate()
    {
        Clear();
        _creating = true;
        HBoxContainer head = UiTheme.HBox(_body, 24);
        Label title = UiTheme.Label("New character", UiTheme.Letter.Title);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        head.AddChild(title);
        Label nameLabel = UiTheme.Label("Name", UiTheme.Letter.Text, UiTheme.Tone.Dim);
        nameLabel.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        head.AddChild(nameLabel);
        string typed = _name?.Text ?? "";
        _name = UiTheme.Field("Hero", 280f);
        _name.Text = typed;
        _name.MaxLength = 20;
        _name.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _name.TextSubmitted += _ => Create();
        head.AddChild(_name);

        HBoxContainer cards = UiTheme.HBox(_body, 36);
        foreach (ClassDefinition cls in ClassCatalog.Classes)
        {
            string id = cls.Id;
            bool selected = id == _newClass;
            VBoxContainer v = UiTheme.VBox(cards, 12);
            v.CustomMinimumSize = new Vector2(CardWidth, 0f);
            v.AddChild(UiTheme.Portrait(cls.Sprite, new Vector2(CardWidth, 132f), selected));
            VBoxContainer titles = UiTheme.VBox(v, 0);
            titles.AddChild(UiTheme.Label(cls.Name, UiTheme.Letter.Head));
            titles.AddChild(UiTheme.Label($"Str {cls.Strength}  ·  Dex {cls.Dexterity}  ·  Int {cls.Intelligence}", UiTheme.Letter.Text, UiTheme.Tone.Dim));
            v.AddChild(UiTheme.Wrapped(cls.Description, CardWidth));
            v.AddChild(UiTheme.Wrapped(cls.Mechanic, CardWidth));
            string skill = GemLoot.NameOf(cls.StartingSkill, false);
            string support = GemLoot.NameOf(cls.StartingSupport, true);
            string starts = Features.SupportGems ? $"{skill} + {support}" : skill;
            v.AddChild(UiTheme.Wrapped($"Starts with {starts}, ascends into {string.Join(" or ", cls.Ascendancies.Select(a => ClassCatalog.GetAscendancy(a)?.Name ?? a))}", CardWidth, UiTheme.Tone.Dim));
            InkButton choose = UiTheme.Button(selected ? "✓ Chosen" : "Choose", () => { _newClass = id; ShowCreate(); }, CardWidth);
            choose.SizeFlagsVertical = SizeFlags.Expand | SizeFlags.ShrinkEnd;
            v.AddChild(choose);
        }

        HBoxContainer buttons = UiTheme.HBox(_body, 20);
        Button create = UiTheme.PrimaryButton("Create and play", Create, 260f);
        buttons.AddChild(create);
        if (Core.GameSettings.Get(this) is { AdminMode: true })
        {
            buttons.AddChild(UiTheme.Button($"Test character, level {CharacterData.MaxLevel}", CreateTest, 240f));
        }

        buttons.AddChild(UiTheme.Button("Back", () =>
        {
            if (StartInCreate)
            {
                Back?.Invoke();
            }
            else
            {
                ShowList();
            }
        }, 160f));
        UiTheme.FocusLater(_name);
    }

    private const float CardWidth = 260f;

    /// <summary>Admin mode: a max-level character with gold, shards and orbs, straight to the hideout.</summary>
    private void CreateTest()
    {
        Profile?.CreateTestCharacter(_name?.Text ?? "", _newClass);
        Chosen();
    }

    private void Create()
    {
        Profile?.CreateCharacter(_name?.Text ?? "", _newClass);
        Chosen();
    }
}
