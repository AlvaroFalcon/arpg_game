#nullable enable
using System.Linq;
using Godot;
using ArpgGame.Enemies;
using ArpgGame.World;

namespace ArpgGame.UI;

/// <summary>
/// The full-screen overlay map — docs/design/menus.md -> "Overlay map". Tab
/// toggles it, Diablo / Path of Exile style: a large, see-through map drawn
/// over the game and centred on the player, so you can keep fighting while
/// you read it. Explored floor is a thin wash of ink, walls are pale lines, and
/// markers show you, the entrance, the boss arena (or the exit portal once the
/// boss is down) and the monsters you can currently see.
/// </summary>
public partial class MapOverlay : Control
{
    public const string Action = "toggle_map";

    public RealityController Reality = null!;

    /// <summary>Pixels per layout cell on the overlay.</summary>
    [Export]
    public float CellPx = 14f;

    private static readonly Color Floor = Ink.Black with { A = 0.42f }, BossFloor = Ink.Red.Dark with { A = 0.5f };
    private static readonly Color Wall = Ink.Bone.Dark with { A = 0.8f };

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Visible = false;
    }

    public override void _Input(InputEvent e)
    {
        if (!GetTree().Paused && InputMap.HasAction(Action) && e.IsActionPressed(Action) && !e.IsEcho())
        {
            Toggle();
            GetViewport().SetInputAsHandled();
        }
    }

    public void Toggle() => Visible = !Visible;

    public override void _Process(double delta)
    {
        if (Visible)
        {
            QueueRedraw();
        }
    }

    /// <summary>The party members this map shows, named (none offline; tests).</summary>
    public System.Collections.Generic.List<AllyMarker> Allies() => PartyMarkers.Allies(Reality, Reality.Player);

    /// <summary>Screen position of a world point, with the player at the centre.</summary>
    private Vector2 ToScreen(Vector2 world) =>
        Size / 2f + (world - Reality.Player.GlobalPosition) / RasterLayout.CellPx * CellPx;

    private Vector2 CellCorner(Vector2I c) => ToScreen(new Vector2(c.X, c.Y) * RasterLayout.CellPx);

    public override void _Draw()
    {
        RasterLayout r = Reality.Raster;
        var gate = r.Gate.ToHashSet();
        var screen = new Rect2(Vector2.Zero, Size);
        foreach (Vector2I c in Reality.Explored)
        {
            if (!r.Walkable(c) && !gate.Contains(c))
            {
                continue;
            }

            Vector2 at = CellCorner(c);
            if (!screen.Grow(CellPx).HasPoint(at))
            {
                continue;
            }

            DrawRect(new Rect2(at, Vector2.One * CellPx), r.BossRegion.Contains(c) ? BossFloor : Floor);
            // Walls: an outline on every side that borders something solid.
            Edge(c, new Vector2I(1, 0), at + new Vector2(CellPx, 0f), at + new Vector2(CellPx, CellPx));
            Edge(c, new Vector2I(-1, 0), at, at + new Vector2(0f, CellPx));
            Edge(c, new Vector2I(0, 1), at + new Vector2(0f, CellPx), at + new Vector2(CellPx, CellPx));
            Edge(c, new Vector2I(0, -1), at, at + new Vector2(CellPx, 0f));
        }

        foreach (Vector2I c in r.Gate.Where(Reality.Explored.Contains))
        {
            Vector2 at = CellCorner(c);
            DrawRect(new Rect2(at + Vector2.One, Vector2.One * (CellPx - 2f)), Ink.Ochre.Base with { A = Reality.BossFightActive ? 1f : 0.45f });
        }

        // Entrance (a blue square), boss arena (a red ring) or exit portal (a pale one).
        Rid canvas = GetCanvasItem();
        MapSigns.Entrance(canvas, ToScreen(RasterLayout.World(r.Entrance)));
        if (Reality.ExitPortal is { } portal && IsInstanceValid(portal))
        {
            MapSigns.Exit(canvas, ToScreen(portal.GlobalPosition));
        }
        else if (Reality.Explored.Contains(r.BossCell) && !Reality.Completed)
        {
            Ink.Ring(canvas, Ink.Snap(ToScreen(RasterLayout.World(r.BossCell))), 10f, 4f, Ink.Red.Light);
        }

        // Monsters in explored ground: red dots, diamonds in their rarity's colour, a skull for the boss.
        foreach (Enemy e in Reality.GetChildren().OfType<Enemy>())
        {
            if (e.Health.IsDead || !Reality.Explored.Contains(Reality.Field.CellOf(e.GlobalPosition)))
            {
                continue;
            }

            Vector2 at = Ink.Snap(ToScreen(e.GlobalPosition));
            if (e.IsBoss)
            {
                MapSigns.Boss(canvas, at);
            }
            else if (e.Rarity == MonsterRarity.Normal)
            {
                Ink.Rect(canvas, new Rect2(at - Vector2.One * 2f, Vector2.One * 4f), Ink.Red.Light);
            }
            else
            {
                Ink.Diamond(canvas, at, e.Rarity == MonsterRarity.Magic ? 6f : 8f, Ink.Black);
                Ink.Diamond(canvas, at, e.Rarity == MonsterRarity.Magic ? 4f : 6f, MonsterRarities.Color(e.Rarity));
            }
        }

        // Allies (docs/design/multiplayer.md -> "Allies on the maps"): wherever they are, explored
        // or not; one beyond the edge of the screen sits at the edge, in their direction.
        foreach (AllyMarker ally in Allies())
        {
            Vector2 at = ToScreen(ally.Position);
            bool off = !screen.Grow(-24f).HasPoint(at);
            PartyMarkers.Draw(this, off ? PartyMarkers.ClampInto(screen, at, 24f) : at, ally, 6f, label: true);
        }

        // The player, at the centre, pointing the way they go.
        Vector2 me = Size / 2f;
        PartyMarkers.DrawYou(this, me, Reality.Player.Velocity.LengthSquared() > 25f ? Reality.Player.Velocity : Vector2.Up, 12f);

        // Its name is with the reality's info, top left; here only how to close it.
        const string hint = "closes the map";
        float key = UiTheme.Measure("Tab") + 16f, wide = key + 8f + UiTheme.Measure(hint);
        var foot = new Vector2(Ink.Snap((Size.X - wide) / 2f), Size.Y - 196f);
        Ink.Stroke(canvas, new Rect2(foot - new Vector2(20f, 4f), new Vector2(wide + 40f, 32f)), Ink.Ramp.Flat(Ink.Black), 29, 16f);
        UiTheme.KeyShape(canvas, new Rect2(foot, new Vector2(key, 24f)), Ink.Faint);
        UiTheme.Write(this, foot + new Vector2(0f, 17f), "Tab", Ink.White, UiTheme.Letter.Text, HorizontalAlignment.Center, key);
        UiTheme.Write(this, foot + new Vector2(key + 8f, 17f), hint, Ink.Quiet);
    }

    private void Edge(Vector2I c, Vector2I dir, Vector2 a, Vector2 b)
    {
        Vector2I n = c + dir;
        if (!Reality.Raster.Walkable(n) && !Reality.Raster.Gate.Contains(n))
        {
            Ink.Line2(GetCanvasItem(), a, b, Wall);
        }
    }
}

/// <summary>The signs every map shares, so a place looks the same on all of them.</summary>
public static class MapSigns
{
    public static void Entrance(Rid c, Vector2 at)
    {
        at = Ink.Snap(at);
        Ink.Rect(c, new Rect2(at - Vector2.One * 6f, Vector2.One * 12f), Ink.Black);
        Ink.Rect(c, new Rect2(at - Vector2.One * 4f, Vector2.One * 8f), Ink.Blue.Light);
    }

    public static void Exit(Rid c, Vector2 at)
    {
        at = Ink.Snap(at);
        Ink.Disc(c, at, 10f, Ink.Black);
        Ink.Ring(c, at, 8f, 2f, Ink.White);
        Ink.Disc(c, at, 2f, Ink.White);
    }

    public static void Boss(Rid c, Vector2 at)
    {
        at = Ink.Snap(at);
        Ink.Disc(c, at, 12f, Ink.Black);
        Ink.Disc(c, at, 10f, Ink.Red.Base);
        HudGlyphs.Draw(c, at, HudGlyphs.Skull, Ink.OnRed, 1.5f);
    }
}
