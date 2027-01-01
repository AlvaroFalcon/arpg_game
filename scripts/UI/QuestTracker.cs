#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using ArpgGame.Core;
using ArpgGame.Quests;
using ArpgGame.World;

namespace ArpgGame.UI;

/// <summary>
/// The hideout HUD's quest tracker — docs/design/quests.md -> "The quest tracker". Under the
/// character plate: up to three rows (the glyph, the title, the station), a "2 more" line,
/// each a click away from the quest log. Hidden when nothing is New, Active or Ready. Rebuilt
/// when a quest changes, not every frame.
/// </summary>
public partial class QuestTracker : PanelContainer
{
    public const int MaxRows = 3;
    public const float DefaultWidth = 286f;

    /// <summary>The panel's width (the top-right corner matches it to the minimap).</summary>
    public float PanelWidth { get; set; } = DefaultWidth;

    /// <summary>Opens the quest log on a quest.</summary>
    public Action<string>? OpenLog { get; set; }

    /// <summary>Quest ids of the rows showing, top to bottom (tests).</summary>
    public IReadOnlyList<string> RowIds => _ids;

    /// <summary>The "2 more" line, or "" (tests).</summary>
    public string MoreText { get; private set; } = "";

    private VBoxContainer _rows = null!;
    private readonly List<string> _ids = new();
    private Profile? _profile;
    private bool _preview;

    public override void _EnterTree()
    {
        _profile = Profile.Get(this);
        if (_profile is not null)
        {
            _profile.QuestChanged += OnChanged;
        }
    }

    public override void _ExitTree()
    {
        if (_profile is not null && IsInstanceValid(_profile))
        {
            _profile.QuestChanged -= OnChanged;
        }

        _profile = null;
    }

    private void OnChanged(string id, int status) => Rebuild();

    public override void _Ready()
    {
        Name = "QuestTracker";
        CustomMinimumSize = new Vector2(PanelWidth, 0f);
        MouseFilter = MouseFilterEnum.Pass;
        AddThemeStyleboxOverride("panel", UiTheme.Blot(8f, 12f, 109));
        VBoxContainer column = UiTheme.VBox(this, 2);
        HBoxContainer head = UiTheme.HBox(column, 6);
        Label title = UiTheme.Label("Quests", UiTheme.Letter.Text, UiTheme.Tone.Dim);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        head.AddChild(title);
        PanelContainer key = UiTheme.KeyCap("J");
        key.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        head.AddChild(key);
        _rows = UiTheme.VBox(column, 0);
        Rebuild();
    }

    /// <summary>The HUD editor shows a sample row while it is open and the tracker is empty.</summary>
    public void SetPreview(bool on)
    {
        _preview = on;
        Rebuild();
    }

    public void Rebuild()
    {
        if (_rows is null)
        {
            return;
        }

        foreach (Node child in _rows.GetChildren())
        {
            _rows.RemoveChild(child);
            child.QueueFree();
        }

        _ids.Clear();
        MoreText = "";
        List<(QuestDef Def, QuestProgress Progress)> all = _profile is not null && QuestService.BookOf(_profile) is { } book ? book.Log().ToList() : new();
        List<(QuestDef Def, QuestProgress Progress)> open = all
            .Where(q => q.Progress.Status is QuestStatus.New or QuestStatus.Active or QuestStatus.Ready)
            .OrderByDescending(q => Rank(q.Progress.Status))
            .ToList();
        if (open.Count == 0 && _preview)
        {
            open.Add((QuestCatalog.Get(QuestCatalog.AscendId)!, new QuestProgress { Status = QuestStatus.New }));
        }

        Visible = open.Count > 0;
        foreach ((QuestDef def, QuestProgress progress) in open.Take(MaxRows))
        {
            _ids.Add(def.Id);
            var row = new Row { Quest = def, Marker = MarkerOf(progress.Status), Open = id => OpenLog?.Invoke(id), RowWidth = PanelWidth - 16f };
            _rows.AddChild(row);
        }

        if (open.Count > MaxRows)
        {
            MoreText = $"{open.Count - MaxRows} more";
            _rows.AddChild(UiTheme.Label(MoreText, UiTheme.Letter.Text, UiTheme.Tone.Dim));
        }

        ResetSize();
    }

    private static int Rank(QuestStatus s) => s switch { QuestStatus.Ready => 3, QuestStatus.New => 2, _ => 1 };

    private static QuestMarker MarkerOf(QuestStatus s) => s switch
    {
        QuestStatus.Ready => QuestMarker.Ready,
        QuestStatus.New => QuestMarker.New,
        _ => QuestMarker.Active,
    };

    private sealed partial class Row : Control
    {
        public QuestDef Quest = null!;
        public QuestMarker Marker;
        public Action<string> Open = _ => { };
        public float RowWidth = DefaultWidth - 16f;
        private bool _hover;

        public override void _Ready()
        {
            CustomMinimumSize = new Vector2(RowWidth, 44f);
            MouseFilter = MouseFilterEnum.Stop;
            MouseDefaultCursorShape = CursorShape.PointingHand;
            MouseEntered += () => { _hover = true; QueueRedraw(); };
            MouseExited += () => { _hover = false; QueueRedraw(); };
        }

        public override void _GuiInput(InputEvent e)
        {
            if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
            {
                Open(Quest.Id);
                AcceptEvent();
            }
        }

        public override void _Draw()
        {
            if (_hover)
            {
                Ink.Stroke(GetCanvasItem(), new Rect2(Vector2.Zero, Size).Grow(-1f), Ink.Ash, 37, 8f);
            }

            QuestGlyphs.DrawMarker(this, new Vector2(12f, Size.Y / 2f), 9f, Marker);
            float y = (Size.Y - 2f * UiTheme.LineHeight) / 2f + UiTheme.Ascent(), room = Size.X - 32f;
            UiTheme.WriteWrapped(this, new Vector2(30f, y), Quest.Title, Ink.White, room, 1);
            UiTheme.WriteWrapped(this, new Vector2(30f, y + UiTheme.LineHeight), HideoutCatalog.Prop(Quest.Station)?.Name ?? "", Ink.Quiet, room, 1);
        }
    }
}
