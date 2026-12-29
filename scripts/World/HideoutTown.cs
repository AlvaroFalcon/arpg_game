#nullable enable
using System;
using System.Collections.Generic;
using Godot;
using ArpgGame.Combat;

namespace ArpgGame.World;

/// <summary>
/// The hideout town's ground — docs/design/hideout.md. A hand-drawn map (central
/// plaza with the Mirror, the smithy, temple, vault, training yard, a canal with
/// three bridges, the rift gate up north) rasterised into one TileMap per tileset,
/// with wall and water collision and a navigation mesh of walkable cells. Cells
/// the player repaved with bought floor tiles come from <see cref="HideoutData.Floors"/>.
/// </summary>
public partial class HideoutTown : Node2D
{
    public const int CellPx = 32;

    // '#' wall · '.' cobblestone · 'o' plaza mosaic · '~' canal · 'p' planks
    // 'g' grass · 'm' marble · 'c' carpet.
    public static readonly string[] Map =
    {
        "##################################################",
        "#................................................#",
        "#..#######.#######......ooo......#######.#######.#",
        "#..#######.#######......ooo......#######.#######.#",
        "#..#######.#######......ooo......#######.#######.#",
        "#..#######.#######...............#######.#######.#",
        "#..#######...............................#######.#",
        "#................................................#",
        "#................................................#",
        "#..############.......ooooooo.......ggggggggggg..#",
        "#..#pppppppppp#......o.......o......ggggggggggg..#",
        "#..#pppppppppp#.....o.........o.....ggggggggggg..#",
        "#..#pppppppppp#....o...........o....ggggggggggg..#",
        "#..#pppppppppp#....o...........o....ggggggggggg..#",
        "#..#ppppppppppp....o....ooo....o....ggggggggggg..#",
        "#..#ppppppppppp....o....ooo....o....ggggggggggg..#",
        "#..#ppppppppppp....o....ooo....o....ggggggggggg..#",
        "#..#pppppppppp#....o...........o....ggggggggggg..#",
        "#..#pppppppppp#....o...........o....ggggggggggg..#",
        "#..#pppppppppp#.....o.........o.....ggggggggggg..#",
        "#..#pppppppppp#......o.......o......ggggggggggg..#",
        "#..############.......ooooooo....................#",
        "#................................................#",
        "#................................................#",
        "#~~~~~~~.....~~~~~~~~~~.....~~~~~~~~~~.....~~~~~~#",
        "#~~~~~~~.....~~~~~~~~~~.....~~~~~~~~~~.....~~~~~~#",
        "#................................................#",
        "#..######mmm#####................######ccc#####..#",
        "#..#mmmmmmmmmmmm#..gggggggggggg..#cccccccccccc#..#",
        "#..#mmmmmmmmmmmm#..gggggggggggg..#cccccccccccc#..#",
        "#..#mmmmmmmmmmmm#..gggggggggggg..#cccccccccccc#..#",
        "#..#mmmmmmmmmmmm#..gggggggggggg..#cccccccccccc#..#",
        "#..#mmmmmmmmmmmm#..gggggggggggg..#cccccccccccc#..#",
        "#..#mmmmmmmmmmmm#..gggggggggggg..#cccccccccccc#..#",
        "#..##############................##############..#",
        "##################################################",
    };

    public static int Width => Map[0].Length;
    public static int Height => Map.Length;

    /// <summary>Where a character appears: in the plaza, south of the Mirror.</summary>
    public static readonly Vector2I SpawnCell = new(25, 19);

    public HideoutData Data { get; set; } = new();

    /// <summary>Raised when cells of a TileMap changed (the voxel view rebuilds it).</summary>
    public event Action<TileMap>? MapChanged;

    private readonly Dictionary<string, TileMap> _maps = new();

    public static Vector2 World(Vector2I cell) => (new Vector2(cell.X, cell.Y) + Vector2.One * 0.5f) * CellPx;

    public static Vector2I CellOf(Vector2 world) => new(Mathf.FloorToInt(world.X / CellPx), Mathf.FloorToInt(world.Y / CellPx));

    public static bool InBounds(Vector2I c) => c.X >= 0 && c.Y >= 0 && c.X < Width && c.Y < Height;

    public static char BaseChar(Vector2I c) => InBounds(c) ? Map[c.Y][c.X] : '#';

    /// <summary>Open ground: everything but walls and the canal.</summary>
    public static bool Walkable(Vector2I c) => BaseChar(c) is not ('#' or '~');

    public static Rect2 Bounds => new(Vector2.Zero, new Vector2(Width, Height) * CellPx);

    public static string BaseStyle(Vector2I c) => BaseChar(c) switch
    {
        '#' => "wall",
        '~' => "water",
        'o' => "mosaic",
        'p' => "planks",
        'g' => "grass",
        'm' => "marble",
        'c' => "carpet",
        _ => "cobble",
    };

    /// <summary>The part of town a point is in ("Plaza", "Smithy"...), for the town guide.</summary>
    public static string QuarterOf(Vector2 world)
    {
        Vector2I c = CellOf(world);
        if (((Vector2)(c - new Vector2I(25, 15))).Length() < 7.5f)
        {
            return "Plaza";
        }

        return c switch
        {
            { X: >= 3 and <= 14, Y: >= 9 and <= 21 } => "Smithy",
            { X: >= 3 and <= 16, Y: >= 27 } => "Temple",
            { X: >= 33 and <= 46, Y: >= 27 } => "Vault",
            { X: >= 19 and <= 30, Y: >= 27 } => "Garden",
            { X: >= 35, Y: >= 8 and <= 21 } => "Training yard",
            { Y: <= 7 } => "North gate",
            { Y: >= 23 and <= 26 } => "Canal",
            _ => "Streets",
        };
    }

    public string StyleAt(Vector2I c) =>
        Walkable(c) && Data.Floors.TryGetValue(HideoutData.Key(c), out string? id) ? id : BaseStyle(c);

    public IEnumerable<TileMap> Maps => _maps.Values;

    public override void _Ready()
    {
        Name = "Town";
        foreach (string tileset in HideoutCatalog.Tilesets)
        {
            if (!ResourceLoader.Exists(tileset))
            {
                continue;
            }

            var map = new TileMap { TileSet = GD.Load<TileSet>(tileset), ZIndex = -20, Name = $"Tiles_{tileset.GetFile().GetBaseName()}" };
            AddChild(map);
            _maps[tileset] = map;
        }

        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                SetTile(new Vector2I(x, y));
            }
        }

        BuildCollision();
        BuildNavigation();
    }

    /// <summary>Repaints every cell from <see cref="Data"/> (another layout of the same town).</summary>
    public void Repaint()
    {
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                SetTile(new Vector2I(x, y));
            }
        }

        foreach (TileMap map in _maps.Values)
        {
            MapChanged?.Invoke(map);
        }
    }

    private void SetTile(Vector2I c)
    {
        FloorStyle style = HideoutCatalog.Floor(StyleAt(c));
        foreach (TileMap map in _maps.Values)
        {
            map.EraseCell(0, c);
        }

        if (_maps.TryGetValue(style.Tileset, out TileMap? target))
        {
            // A fixed per-cell variant so repaving looks the same every visit.
            int pick = (int)((uint)(c.X * 73856093 ^ c.Y * 19349663) % (uint)style.Atlas.Length);
            target.SetCell(0, c, 0, style.Atlas[pick]);
        }
    }

    /// <summary>Paves <paramref name="c"/> with a bought floor (one tile from stock);
    /// the tile it replaces goes back to stock unless it was the town's own.</summary>
    public bool Paint(Vector2I c, string styleId)
    {
        FloorStyle style = HideoutCatalog.Floor(styleId);
        if (!Walkable(c) || style.PackPrice <= 0 || StyleAt(c) == styleId || Data.StockOf(styleId) <= 0)
        {
            return false;
        }

        string old = StyleAt(c);
        Data.AddStock(styleId, -1);
        if (Data.Floors.ContainsKey(HideoutData.Key(c)))
        {
            Data.AddStock(old, 1);
        }

        Data.Floors[HideoutData.Key(c)] = styleId;
        Changed(c, old);
        return true;
    }

    /// <summary>Restores a repaved cell to the town's own floor and returns the tile to stock.</summary>
    public bool Unpaint(Vector2I c)
    {
        string key = HideoutData.Key(c);
        if (!Data.Floors.TryGetValue(key, out string? old))
        {
            return false;
        }

        Data.Floors.Remove(key);
        Data.AddStock(old, 1);
        Changed(c, old);
        return true;
    }

    private void Changed(Vector2I c, string oldStyle)
    {
        SetTile(c);
        if (_maps.TryGetValue(HideoutCatalog.Floor(oldStyle).Tileset, out TileMap? before))
        {
            MapChanged?.Invoke(before);
        }

        if (_maps.TryGetValue(HideoutCatalog.Floor(StyleAt(c)).Tileset, out TileMap? after) && after != before)
        {
            MapChanged?.Invoke(after);
        }
    }

    /// <summary>Walls and the canal block movement: merged runs of cells per row.</summary>
    private void BuildCollision()
    {
        var body = new StaticBody2D { CollisionLayer = CollisionLayers.World, CollisionMask = 0, Name = "Walls" };
        AddChild(body);
        for (int y = 0; y < Height; y++)
        {
            int x = 0;
            while (x < Width)
            {
                if (Walkable(new Vector2I(x, y)))
                {
                    x++;
                    continue;
                }

                int start = x;
                while (x < Width && !Walkable(new Vector2I(x, y)))
                {
                    x++;
                }

                body.AddChild(new CollisionShape2D
                {
                    Shape = new RectangleShape2D { Size = new Vector2((x - start) * CellPx, CellPx) },
                    Position = new Vector2((start + x) * 0.5f * CellPx, (y + 0.5f) * CellPx),
                });
            }
        }
    }

    private NavigationRegion2D? _navigation;

    /// <summary>Half a tile: how finely the floor under what stands is cut out of the click-to-move paths.</summary>
    private const int CutPx = CellPx / 2;

    /// <summary>Click-to-move paths: one navigation quad per walkable cell, sharing corner vertices with its
    /// neighbours so the mesh is connected.</summary>
    private void BuildNavigation() => CarveNavigation(System.Array.Empty<Rect2>());

    /// <summary>
    /// Click-to-move paths around <paramref name="solids"/> (docs/design/hideout.md -> "What stands is solid").
    /// A cell one of them touches is cut in four and loses the quarters it covers. A connected mesh needs whole
    /// shared edges, so the cells beside a cut one are fans of triangles whose outline has the same half edges.
    /// </summary>
    public void CarveNavigation(IReadOnlyList<Rect2> solids)
    {
        bool Covered(int x, int y) // a quarter, counted in quarters
        {
            // The player (12 px around) has to fit in the middle of a quarter: a gap too narrow is no way through.
            var quarter = new Rect2(x * CutPx, y * CutPx, CutPx, CutPx).Grow(4f);
            foreach (Rect2 solid in solids)
            {
                if (solid.Intersects(quarter))
                {
                    return true;
                }
            }

            return false;
        }

        var cut = new HashSet<Vector2I>();
        var covered = new HashSet<Vector2I>();
        foreach (Rect2 solid in solids)
        {
            Vector2I from = CellOf(solid.Position - Vector2.One * 4f), to = CellOf(solid.End + Vector2.One * 4f);
            for (int y = from.Y; y <= to.Y; y++)
            {
                for (int x = from.X; x <= to.X; x++)
                {
                    for (int q = 0; q < 4; q++)
                    {
                        var quarter = new Vector2I(x * 2 + q % 2, y * 2 + q / 2);
                        if (Walkable(new Vector2I(x, y)) && Covered(quarter.X, quarter.Y))
                        {
                            cut.Add(new Vector2I(x, y));
                            covered.Add(quarter);
                        }
                    }
                }
            }
        }

        var nav = new NavigationPolygon();
        var vertices = new List<Vector2>();
        var index = new Dictionary<Vector2I, int>();
        int Vertex(int x, int y) // in quarters
        {
            var key = new Vector2I(x, y);
            if (!index.TryGetValue(key, out int i))
            {
                i = vertices.Count;
                index[key] = i;
                vertices.Add(new Vector2(x, y) * CutPx);
            }

            return i;
        }

        var polygons = new List<int[]>();
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                var c = new Vector2I(x, y);
                if (!Walkable(c))
                {
                    continue;
                }

                int l = x * 2, t = y * 2;
                if (cut.Contains(c))
                {
                    for (int q = 0; q < 4; q++)
                    {
                        int qx = l + q % 2, qy = t + q / 2;
                        if (!covered.Contains(new Vector2I(qx, qy)))
                        {
                            polygons.Add(new[] { Vertex(qx, qy), Vertex(qx + 1, qy), Vertex(qx + 1, qy + 1), Vertex(qx, qy + 1) });
                        }
                    }

                    continue;
                }

                bool up = cut.Contains(c + Vector2I.Up), right = cut.Contains(c + Vector2I.Right), down = cut.Contains(c + Vector2I.Down), left = cut.Contains(c + Vector2I.Left);
                if (!(up || right || down || left))
                {
                    polygons.Add(new[] { Vertex(l, t), Vertex(l + 2, t), Vertex(l + 2, t + 2), Vertex(l, t + 2) });
                    continue;
                }

                var around = new List<int> { Vertex(l, t) };
                void Side(bool half, int mx, int my, int ex, int ey)
                {
                    if (half)
                    {
                        around.Add(Vertex(mx, my));
                    }

                    around.Add(Vertex(ex, ey));
                }

                Side(up, l + 1, t, l + 2, t);
                Side(right, l + 2, t + 1, l + 2, t + 2);
                Side(down, l + 1, t + 2, l, t + 2);
                Side(left, l, t + 1, l, t);
                int middle = Vertex(l + 1, t + 1);
                for (int k = 1; k < around.Count; k++)
                {
                    polygons.Add(new[] { middle, around[k - 1], around[k] });
                }
            }
        }

        nav.Vertices = vertices.ToArray();
        foreach (int[] p in polygons)
        {
            nav.AddPolygon(p);
        }

        if (_navigation is null)
        {
            AddChild(_navigation = new NavigationRegion2D { Name = "Navigation" });
        }

        _navigation.NavigationPolygon = nav;
    }
}
