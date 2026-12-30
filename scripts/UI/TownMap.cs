#nullable enable
using System.Collections.Generic;
using Godot;
using ArpgGame.Quests;
using ArpgGame.World;

namespace ArpgGame.UI;

/// <summary>
/// The town's map — docs/design/hideout.md -> "Town map". The whole town fits, so
/// it never scrolls: the ground drawn from <see cref="HideoutTown.Map"/>, every
/// station as a dot in its colour, you, and the route while a station walk is
/// on. Small, it sits on top of the town directory (click it to open the big
/// one); big (<see cref="Big"/>, M or Tab) it covers the screen, each station
/// an icon in a badge with its name and what it does, decorations as dots, and
/// clicking a station closes the map and walks you there, like the directory.
/// </summary>
public partial class TownMap : Control
{
    public Hideout Hideout = null!;

    /// <summary>The overlay version: names, decorations, clickable stations.</summary>
    public bool Big;

    /// <summary>The quest log's version (docs/design/quests.md -> "The quest log"): the small map with
    /// this station ringed in gold and pulsing, the others dimmed to 40 %. Not clickable.</summary>
    public string? Highlight;

    /// <summary>False for the quest log's map: it neither opens the big map nor shows its tooltip.</summary>
    public bool Interactive = true;

    private float _t;

    private static readonly ImageTexture?[] Grounds = new ImageTexture?[2];
    private string? _hovered;
    private string? _hoveredNow;
    private Rect2 _area;

    /// <summary>Where the town is drawn inside the control (the big map's legend lines up with it).</summary>
    public Rect2 MapArea => _area;
    private float _px;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Stop;
        TextureFilter = TextureFilterEnum.Nearest;
        if (!Interactive)
        {
            MouseFilter = MouseFilterEnum.Ignore;
        }
        else if (!Big)
        {
            UiTheme.InstantTooltip(this, "Town map\nClick, or press Tab, for the big one");
            MouseDefaultCursorShape = CursorShape.PointingHand;
        }
    }

    public override void _Process(double delta)
    {
        if (IsVisibleInTree())
        {
            _t += (float)delta;
            QueueRedraw();
        }
    }

    /// <summary>The quest marker of a station, as drawn on the map (tests).</summary>
    public QuestMarker QuestMarkerOf(string uid) => Hideout is not null && IsInstanceValid(Hideout) ? QuestService.MarkerAt(Hideout, uid) : QuestMarker.None;

    /// <summary>One pixel per town tile: washes of colour on paper for the big map, on ink for the small one.</summary>
    private static ImageTexture Ground(bool paper)
    {
        ref ImageTexture? ground = ref Grounds[paper ? 1 : 0];
        if (ground is not null)
        {
            return ground;
        }

        var image = Image.Create(HideoutTown.Width, HideoutTown.Height, false, Image.Format.Rgba8);
        for (int y = 0; y < HideoutTown.Height; y++)
        {
            for (int x = 0; x < HideoutTown.Width; x++)
            {
                image.SetPixel(x, y, Ink.Hex(HideoutTown.Map[y][x] switch
                {
                    '#' => paper ? "2b2120" : "141012",
                    '~' => paper ? "7f9aae" : "2d4b6e",
                    'o' => paper ? "c4a469" : "6e5a35",
                    'p' => paper ? "b08d63" : "54402d",
                    'g' => paper ? "a4ab7c" : "3c4a31",
                    'm' => paper ? "ece4d6" : "6b625e",
                    'c' => paper ? "c08674" : "5c2c27",
                    _ => paper ? "cabda8" : "3d3535",
                }));
            }
        }

        ground = ImageTexture.CreateFromImage(image);
        return ground;
    }

    private static readonly Dictionary<string, Texture2D?> Icons = new();

    /// <summary>The station's map icon (tools/art/sculpt/figures/icons.py), or null.</summary>
    public static Texture2D? Icon(string id)
    {
        if (!Icons.TryGetValue(id, out Texture2D? tex))
        {
            string path = $"res://assets/ui/mapicons/map_{id}.png";
            tex = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
            Icons[id] = tex;
        }

        return tex;
    }

    /// <summary>A name on a slip of paper, centred.</summary>
    private void Slip(Rid canvas, string text, Vector2 centre, Color color, Color paper)
    {
        float w = Mathf.Ceil(UiTheme.Measure(text) / 2f) * 2f + 8f;
        Ink.Rect(canvas, new Rect2(Ink.Snap(centre - new Vector2(w / 2f, 9f)), new Vector2(w, 18f)), paper);
        UiTheme.Write(this, new Vector2(centre.X - w / 2f + 4f, centre.Y - UiTheme.LineHeight / 2f + UiTheme.Ascent()), text, color);
    }

    /// <summary>The party members this map shows (none offline; tests read it too).</summary>
    public List<AllyMarker> Allies() =>
        Hideout is not null && IsInstanceValid(Hideout) ? PartyMarkers.Allies(Hideout, Hideout.Player) : new List<AllyMarker>();

    /// <summary>Where a world point is drawn, in this control's coordinates (captures, tests).</summary>
    public Vector2 MapPointOf(Vector2 world) => ToMap(world);

    private Vector2 ToMap(Vector2 world) => _area.Position + world / HideoutTown.CellPx * _px;

    public override void _Draw()
    {
        if (Hideout is null || !IsInstanceValid(Hideout) || Hideout.Player is null)
        {
            return;
        }

        // Big: a chart on a sheet of paper over a dark veil (the town keeps going under it), its
        // legend in ink at the right. Small: the map fills its box.
        Vector2 padMin = Big ? new Vector2(64f, 96f) : new Vector2(4f, 4f);
        Vector2 padMax = Big ? new Vector2(352f, 48f) : new Vector2(4f, 4f);
        Vector2 room = Size - padMin - padMax;
        _px = Mathf.Min(room.X / HideoutTown.Width, room.Y / HideoutTown.Height);
        if (Big)
        {
            _px = Mathf.Max(Ink.U, Ink.Snap(_px));
        }

        Vector2 mapSize = new Vector2(HideoutTown.Width, HideoutTown.Height) * _px;
        _area = new Rect2((padMin + (room - mapSize) / 2f).Round(), mapSize);
        Rid canvas = GetCanvasItem();
        if (Big)
        {
            DrawRect(new Rect2(Vector2.Zero, Size), Ink.Hex("0d0a0b", 0.62f));
            Ink.Sheet(canvas, _area.GrowIndividual(24f, 60f, 24f, 24f), 53);
        }
        else
        {
            DrawRect(new Rect2(Vector2.Zero, Size), Ink.Black);
        }

        DrawTextureRect(Ground(Big), _area, false);
        if (Big)
        {
            Ink.Frame(canvas, _area.Grow(4f), Ink.OnPaper);
            // Decorations: small dots (they are what a walk goes around).
            foreach (PlacedProp prop in Hideout.Data.Props)
            {
                if (HideoutCatalog.Prop(prop.Kind) is { Station: false })
                {
                    Ink.Disc(canvas, Ink.Snap(ToMap(prop.Position)), 2f, Ink.OnPaperDim);
                }
            }
        }

        // The route of the walk under way, in red.
        if (Hideout.WalkingTo is { } walking && Hideout.Paths is { } paths)
        {
            List<Vector2> route = paths.Route(walking, Hideout.Player.GlobalPosition);
            for (int i = 1; i < route.Count; i++)
            {
                Ink.Line2(canvas, ToMap(route[i - 1]), ToMap(route[i]), Big ? Ink.Red.Base : Ink.Red.Light, Big ? 2 : 1);
            }
        }

        // Stations.
        _hoveredNow = null;
        var placed = new List<Rect2>();
        string info = "Click a place to walk there. Tab or Esc closes the map.";
        Vector2 mouse = GetLocalMousePosition();
        foreach (PlacedProp prop in Hideout.Data.Props)
        {
            if (HideoutCatalog.Prop(prop.Kind) is not { Station: true } def)
            {
                continue;
            }

            Vector2 at = Ink.Snap(ToMap(prop.Position));
            bool hover = Big && at.DistanceTo(mouse) < 24f;
            if (hover)
            {
                _hoveredNow = prop.Uid;
            }

            QuestMarker quest = QuestService.MarkerAt(Hideout, prop.Uid);
            if (!Big)
            {
                bool dim = Highlight is not null && Highlight != prop.Uid;
                Ink.Disc(canvas, at, 4f, dim ? Ink.Knot : Ink.White);
                if (Highlight == prop.Uid)
                {
                    Ink.Ring(canvas, at, 8f + (Mathf.Sin(_t * 5f) > 0f ? 2f : 0f), Ink.U, Ink.Red.Light);
                }
                else if (Highlight is null && quest != QuestMarker.None)
                {
                    QuestGlyphs.DrawMarker(this, at + new Vector2(0f, -12f), 7f, quest);
                }

                continue;
            }

            // Big: the station's icon on a drop of ink, its name above (or below, when it would run into
            // a name already placed: Ysolde and Odran stand side by side), red while the mouse is on it.
            bool chosen = hover || Hideout.WalkingTo == prop.Uid;
            const float r = 18f;
            Ink.Disc(canvas, at, r + 2f, Ink.PaperLight);
            Ink.Disc(canvas, at, r, chosen ? Ink.Red.Base : Ink.OnPaper);
            if (Icon(def.Id) is { } tex)
            {
                DrawTextureRect(Items.ItemArt.Fit(tex, 28) ?? tex, new Rect2(at - Vector2.One * 14f, Vector2.One * 28f), false);
            }

            string tail = quest switch { QuestMarker.New => "New quest", QuestMarker.Ready => "Turn in", _ => "" };
            float extra = tail.Length > 0 ? 18f : 0f, width = Mathf.Max(UiTheme.Measure(def.Name), tail.Length > 0 ? 80f : 0f) + 12f;
            Vector2 name = at + new Vector2(0f, -r - 13f);
            var rect = new Rect2(name.X - width / 2f, name.Y - 9f - extra, width, 18f + extra);
            if (placed.Exists(o => o.Intersects(rect)))
            {
                name = at + new Vector2(0f, r + 13f + extra);
                rect.Position = new Vector2(rect.Position.X, name.Y - 9f - extra);
            }

            placed.Add(rect);
            Slip(canvas, def.Name, name, chosen ? UiTheme.BadPaper : Ink.OnPaper, Ink.PaperLight);
            if (tail.Length > 0)
            {
                Slip(canvas, tail, name - new Vector2(0f, 18f), Ink.OnRed, Ink.Red.Base);
            }

            if (quest == QuestMarker.Active)
            {
                QuestGlyphs.DrawMarker(this, at + new Vector2(0.8f * r, -0.8f * r), 8f, quest);
            }

            if (hover)
            {
                // What it does, in the header (under the badge it would cover other names).
                string questTitle = quest != QuestMarker.None && QuestService.FirstAt(Hideout, prop.Uid) is { } q ? $"  ·  Quest: {q.Title}" : "";
                info = $"{def.Name}: {def.Verb.ToLowerInvariant()}{questTitle}";
            }
        }

        if (_hoveredNow != _hovered)
        {
            _hovered = _hoveredNow;
            MouseDefaultCursorShape = _hovered is not null || !Big ? CursorShape.PointingHand : CursorShape.Arrow;
        }

        // Allies home with you (docs/design/multiplayer.md -> "Allies on the maps"): a dot in
        // their party colour, their name on the big map.
        foreach (AllyMarker ally in Allies())
        {
            PartyMarkers.Draw(this, ToMap(ally.Position), ally, Big ? 6f : 4f, label: Big);
        }

        // You: an arrow pointing the way you face.
        PartyMarkers.DrawYou(this, ToMap(Hideout.Player.GlobalPosition), Hideout.Player.AimPoint - Hideout.Player.GlobalPosition, Big ? 10f : 7f);
        if (Big)
        {
            float baseline = _area.Position.Y - 18f;
            UiTheme.Write(this, new Vector2(_area.Position.X, baseline), "Town", Ink.OnPaper, UiTheme.Letter.Head);
            UiTheme.Write(this, new Vector2(_area.Position.X, baseline), info, _hovered is null ? Ink.OnPaperDim : Ink.OnPaper, UiTheme.Letter.Text, HorizontalAlignment.Right, _area.Size.X);
        }
        else
        {
            Ink.Frame(canvas, new Rect2(Vector2.Zero, Size), Ink.Knot);
        }
    }

    public override void _GuiInput(InputEvent e)
    {
        if (e is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
        {
            return;
        }

        AcceptEvent();
        if (!Big)
        {
            Hideout.Hud.ToggleBigMap();
        }
        else if (_hovered is { } uid)
        {
            PickStation(uid);
        }
    }

    /// <summary>A click on a station: close the map and walk there.</summary>
    public void PickStation(string uid)
    {
        Hideout.Hud.CloseBigMap();
        Hideout.WalkTo(uid);
    }
}
