#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace ArpgGame.View3D;

/// <summary>
/// The town's buildings in the diorama view (docs/design/art-pipeline.md -> "Town houses"). The map only has
/// wall tiles: a solid block of them gets a half-timbered front with its door, lit windows and a roof; a ring
/// of them around a floor (the smithy, the temple, the vault) stays open like a doll's house, so whoever is
/// inside can be seen, and its walls get the same fronts. What touches the edge of the map is the town wall
/// and stays stone. The pictures come from tools/art/sculpt/figures/town.py, one bay or roof tile to the metre.
/// </summary>
public static class TownHouses
{
    private const string Front = "res://assets/tiles/house_front.png";
    private const string Light = "res://assets/tiles/house_light.png";
    private const string Roof = "res://assets/tiles/house_roof.png";

    private const int Tile = 32;
    private const float Floor = VoxelLibrary.FloorThickness;
    private const float Eaves = 0.4f;

    // The bays of a front, as town.py draws them, and the tiles of the roof sheet after them.
    private const int PlainLeft = 0, Window = 1, Door = 2, Flowers = 3, PlainRight = 4;
    private const int Clay = 5, Slate = 6, Boards = 7, Trim = 8, Bricks = 9;

    private static Material[]? _materials;

    private static readonly Vector2I[] Around = { Vector2I.Right, Vector2I.Left, Vector2I.Down, Vector2I.Up };

    /// <summary>The buildings standing on <paramref name="walls"/>: a mesh for each, and where its door lantern
    /// hangs. <paramref name="ground"/> gives a cell's middle; <paramref name="height"/> is the wall's.</summary>
    public static IEnumerable<(Mesh Mesh, Vector3? Lantern)> Build(HashSet<Vector2I> walls, Func<Vector2I, Vector3> ground, float height)
    {
        if (_materials is null && !ResourceLoader.Exists(Front))
        {
            yield break;
        }

        int index = 0;
        foreach (HashSet<Vector2I> block in Blocks(walls))
        {
            Vector2I min = new(block.Min(c => c.X), block.Min(c => c.Y));
            Vector2I max = new(block.Max(c => c.X), block.Max(c => c.Y));
            Vector2I size = max - min + Vector2I.One;
            var pen = new Pen();
            if (block.Count == size.X * size.Y)
            {
                Vector3 a = ground(min) - new Vector3(0.5f, 0f, 0.5f);
                Vector3 lantern = House(pen, a, a + new Vector3(size.X, 0f, size.Y), height, index++);
                yield return (pen.Commit(), lantern);
            }
            else
            {
                Room(pen, block, new Rect2I(min, size), ground, height);
                yield return (pen.Commit(), null);
            }
        }
    }

    /// <summary>The groups of touching wall cells, west to east then north to south, without the wall around the town.</summary>
    public static List<HashSet<Vector2I>> Blocks(HashSet<Vector2I> walls)
    {
        var blocks = new List<HashSet<Vector2I>>();
        if (walls.Count == 0)
        {
            return blocks;
        }

        Vector2I low = new(walls.Min(c => c.X), walls.Min(c => c.Y));
        var seen = new HashSet<Vector2I>();
        foreach (Vector2I start in walls.OrderBy(c => c.X).ThenBy(c => c.Y))
        {
            if (!seen.Add(start))
            {
                continue;
            }

            var block = new HashSet<Vector2I> { start };
            var todo = new Queue<Vector2I>(block);
            while (todo.TryDequeue(out Vector2I c))
            {
                foreach (Vector2I step in Around)
                {
                    if (walls.Contains(c + step) && seen.Add(c + step))
                    {
                        block.Add(c + step);
                        todo.Enqueue(c + step);
                    }
                }
            }

            if (!block.Any(c => c.X == low.X || c.Y == low.Y))
            {
                blocks.Add(block);
            }
        }

        return blocks;
    }

    /// <summary>A whole house on the rectangle from <paramref name="a"/> to <paramref name="b"/>. Neighbours differ:
    /// every other one shows its gable to the street, and roofs change colour. Returns where its lantern hangs.</summary>
    private static Vector3 House(Pen pen, Vector3 a, Vector3 b, float top, int index)
    {
        int wide = Mathf.RoundToInt(b.X - a.X), deep = Mathf.RoundToInt(b.Z - a.Z);
        int door = index % 2 == 0 ? wide / 2 : wide / 2 - 1;
        for (int k = 0; k < wide; k++)
        {
            int bay = k == door ? Door : k == 0 ? PlainLeft : k == wide - 1 ? PlainRight : (k + index) % 2 == 0 ? Window : Flowers;
            pen.South(bay, a.X + k, b.Z, Floor, top);
        }

        for (int k = 0; k < deep; k++)
        {
            int bay = k == deep / 2 ? Window : k < deep / 2 ? PlainLeft : PlainRight;
            pen.East(bay, b.X, a.Z + k, Floor, top);
            pen.West(bay, a.X, a.Z + k, Floor, top);
        }

        int tiles = index % 4 is 0 or 3 ? Clay : Slate;
        bool gableToStreet = index % 2 == 1;
        // The same roof either way: `along` runs with the ridge, `across` down the slope.
        float half = (gableToStreet ? wide : deep) / 2f;
        float slope = gableToStreet ? 0.72f : 0.85f;
        float rest = top + 0.08f; // clear of the top of the walls it lies on
        float ridge = rest + half * slope, eave = rest - Eaves * slope;
        float from = (gableToStreet ? a.Z : a.X) - Eaves, to = (gableToStreet ? b.Z : b.X) + Eaves;
        float middle = gableToStreet ? (a.X + b.X) / 2f : (a.Z + b.Z) / 2f;
        Vector3 At(float along, float across, float y) => gableToStreet ? new Vector3(middle + across, y, along) : new Vector3(along, y, middle + across);
        foreach (int side in new[] { 1, -1 })
        {
            float edge = side * (half + Eaves);
            float length = new Vector2(half + Eaves, ridge - eave).Length();
            Vector3 normal = (At(0f, side * slope, 1f) - At(0f, 0f, 0f)).Normalized();
            pen.Quad(tiles, normal, new Rect2(from, 0f, to - from, length), At(from, 0f, ridge), At(to, 0f, ridge), At(to, edge, eave), At(from, edge, eave));
            // The board under the eaves, the cap along the ridge, and the boards up the gables.
            Vector3 outward = At(0f, side, 0f) - At(0f, 0f, 0f);
            pen.Quad(Trim, outward, new Rect2(from, 0f, to - from, 0.2f), At(from, edge, eave), At(to, edge, eave), At(to, edge, eave - 0.2f), At(from, edge, eave - 0.2f));
            pen.Quad(Trim, normal, new Rect2(from, 0f, to - from, 0.25f), At(from, 0f, ridge + 0.09f), At(to, 0f, ridge + 0.09f),
                At(to, side * 0.2f, ridge + 0.09f - 0.2f * slope), At(from, side * 0.2f, ridge + 0.09f - 0.2f * slope));
            foreach ((float end, float wall, int way) in new[] { (from, from + Eaves, -1), (to, to - Eaves, 1) })
            {
                Vector3 facing = At(way, 0f, 0f) - At(0f, 0f, 0f);
                pen.Quad(Trim, facing, new Rect2(0f, 0f, length, 0.25f), At(end, 0f, ridge + 0.07f), At(end, edge, eave + 0.07f), At(end, edge, eave - 0.18f), At(end, 0f, ridge - 0.18f));
                pen.Triangle(Boards, facing, At(wall, 0f, ridge), At(wall, side * half, rest), At(wall, 0f, top - 0.1f), gableToStreet);
            }
        }

        if (gableToStreet)
        {
            // An attic window, out of the upper storey of a window bay.
            float z = b.Z + 0.03f, low = top + 0.35f, high = low + 0.85f;
            pen.Quad(Window, Vector3.Back, new Rect2(9f / Tile, 7f / Tile, 14f / Tile, 17f / Tile), new Vector3(middle - 0.35f, high, z),
                new Vector3(middle + 0.35f, high, z), new Vector3(middle + 0.35f, low, z), new Vector3(middle - 0.35f, low, z));
        }

        Vector3 stack = At(from + (to - from) * (index % 2 == 0 ? 0.76f : 0.4f), -half * 0.35f, ridge - 0.9f);
        pen.Box(Bricks, stack - new Vector3(0.35f, 0f, 0.35f), stack + new Vector3(0.35f, 1.5f, 0.35f));
        pen.Box(Trim, stack + new Vector3(-0.42f, 1.5f, -0.42f), stack + new Vector3(0.42f, 1.62f, 0.42f));
        return new Vector3(a.X + door + 0.5f, top - 0.5f, b.Z + 0.35f);
    }

    /// <summary>An open building: fronts on the faces of its walls, bare towards the inside, and timber along their tops.</summary>
    private static void Room(Pen pen, HashSet<Vector2I> block, Rect2I bounds, Func<Vector2I, Vector3> ground, float top)
    {
        foreach (Vector2I c in block)
        {
            Vector3 a = ground(c) - new Vector3(0.5f, 0f, 0.5f), b = a + new Vector3(1f, 0f, 1f);
            int plain = (c.X + c.Y) % 2 == 0 ? PlainLeft : PlainRight;
            bool corner = c.X == bounds.Position.X || c.X == bounds.End.X - 1;
            if (!block.Contains(c + Vector2I.Down))
            {
                bool street = c.Y == bounds.End.Y - 1;
                pen.South(street && !corner && c.X % 3 != 0 ? c.X % 3 == 1 ? Window : Flowers : plain, a.X, b.Z, Floor, top);
            }

            if (!block.Contains(c + Vector2I.Right))
            {
                pen.East(plain, b.X, a.Z, Floor, top);
            }

            if (!block.Contains(c + Vector2I.Left))
            {
                pen.West(plain, a.X, a.Z, Floor, top);
            }

            pen.Quad(Trim, Vector3.Up, new Rect2(a.X, a.Z, 1f, 1f), new Vector3(a.X, top, a.Z), new Vector3(b.X, top, a.Z), new Vector3(b.X, top, b.Z), new Vector3(a.X, top, b.Z));
        }
    }

    /// <summary>One material per bay and roof tile: each has its own texture, so the small versions of one
    /// (seen from far) do not mix with the next one's.</summary>
    private static Material[] Materials()
    {
        if (_materials is not null)
        {
            return _materials;
        }

        var shader = GD.Load<Shader>("res://resources/shaders/town_house.gdshader");
        Image front = GD.Load<Texture2D>(Front).GetImage(), light = GD.Load<Texture2D>(Light).GetImage(), roof = GD.Load<Texture2D>(Roof).GetImage();
        for (int y = 0; y < front.GetHeight(); y++)
        {
            for (int x = 0; x < front.GetWidth(); x++)
            {
                if (light.GetPixel(x, y).A > 0.5f)
                {
                    front.SetPixel(x, y, new Color(front.GetPixel(x, y), 0f)); // town_house.gdshader: it shines
                }
            }
        }

        Material Of(Image sheet, int index)
        {
            Image piece = sheet.GetRegion(new Rect2I(index * Tile, 0, Tile, sheet.GetHeight()));
            piece.GenerateMipmaps();
            var material = new ShaderMaterial { Shader = shader };
            material.SetShaderParameter("art", ImageTexture.CreateFromImage(piece));
            return material;
        }

        return _materials = Enumerable.Range(0, 5).Select(i => Of(front, i)).Concat(Enumerable.Range(0, 5).Select(i => Of(roof, i))).ToArray();
    }

    /// <summary>Collects a building's faces, one surface per picture. Texture coordinates are in metres.</summary>
    private sealed class Pen
    {
        private const float Off = 0.03f; // in front of the stone behind it

        private readonly SurfaceTool?[] _surfaces = new SurfaceTool?[10];

        private SurfaceTool Of(int picture)
        {
            if (_surfaces[picture] is { } st)
            {
                return st;
            }

            _surfaces[picture] = st = new SurfaceTool();
            st.Begin(Mesh.PrimitiveType.Triangles);
            return st;
        }

        private void Face(int picture, Vector3 normal, params (Vector3 At, Vector2 Uv)[] corners)
        {
            // Whichever way they were given, clockwise as seen from the front.
            if ((corners[1].At - corners[0].At).Cross(corners[2].At - corners[0].At).Dot(normal) > 0f)
            {
                Array.Reverse(corners);
            }

            SurfaceTool st = Of(picture);
            for (int k = 2; k < corners.Length; k++)
            {
                foreach ((Vector3 at, Vector2 uv) in new[] { corners[0], corners[k - 1], corners[k] })
                {
                    st.SetNormal(normal);
                    st.SetUV(uv);
                    st.AddVertex(at);
                }
            }
        }

        /// <summary>A quad from its top left corner clockwise, with the part of the picture it shows, in metres.</summary>
        public void Quad(int picture, Vector3 normal, Rect2 uv, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Vector2 size = picture < Clay ? new Vector2(1f, Tall) : Vector2.One;
            Face(picture, normal, (a, uv.Position / size), (b, new Vector2(uv.End.X, uv.Position.Y) / size), (c, uv.End / size), (d, new Vector2(uv.Position.X, uv.End.Y) / size));
        }

        /// <summary>A bay's height in metres.</summary>
        private const float Tall = 80f / Tile;

        private static readonly Rect2 Whole = new(0f, 0f, 1f, Tall);

        public void Triangle(int picture, Vector3 normal, Vector3 a, Vector3 b, Vector3 c, bool alongX)
        {
            Vector3 off = normal * 0.01f;
            Vector2 Uv(Vector3 p) => new(alongX ? p.X : p.Z, -p.Y);
            Face(picture, normal, (a + off, Uv(a)), (b + off, Uv(b)), (c + off, Uv(c)));
        }

        /// <summary>A bay facing south, from <paramref name="x"/> one metre east.</summary>
        public void South(int bay, float x, float z, float low, float top) =>
            Quad(bay, Vector3.Back, Whole, new Vector3(x, top, z + Off), new Vector3(x + 1f, top, z + Off), new Vector3(x + 1f, low, z + Off), new Vector3(x, low, z + Off));

        public void East(int bay, float x, float z, float low, float top) =>
            Quad(bay, Vector3.Right, Whole, new Vector3(x + Off, top, z + 1f), new Vector3(x + Off, top, z), new Vector3(x + Off, low, z), new Vector3(x + Off, low, z + 1f));

        public void West(int bay, float x, float z, float low, float top) =>
            Quad(bay, Vector3.Left, Whole, new Vector3(x - Off, top, z), new Vector3(x - Off, top, z + 1f), new Vector3(x - Off, low, z + 1f), new Vector3(x - Off, low, z));

        public void Box(int picture, Vector3 a, Vector3 b)
        {
            Vector3 s = b - a;
            Quad(picture, Vector3.Back, new Rect2(0f, 0f, s.X, s.Y), new Vector3(a.X, b.Y, b.Z), b, new Vector3(b.X, a.Y, b.Z), new Vector3(a.X, a.Y, b.Z));
            Quad(picture, Vector3.Right, new Rect2(0f, 0f, s.Z, s.Y), b, new Vector3(b.X, b.Y, a.Z), new Vector3(b.X, a.Y, a.Z), new Vector3(b.X, a.Y, b.Z));
            Quad(picture, Vector3.Left, new Rect2(0f, 0f, s.Z, s.Y), new Vector3(a.X, b.Y, a.Z), new Vector3(a.X, b.Y, b.Z), new Vector3(a.X, a.Y, b.Z), a);
            Quad(picture, Vector3.Up, new Rect2(0f, 0f, s.X, s.Z), new Vector3(a.X, b.Y, a.Z), new Vector3(b.X, b.Y, a.Z), b, new Vector3(a.X, b.Y, b.Z));
        }

        public ArrayMesh Commit()
        {
            Material[] materials = Materials();
            var mesh = new ArrayMesh();
            for (int i = 0; i < _surfaces.Length; i++)
            {
                if (_surfaces[i] is { } st)
                {
                    st.SetMaterial(materials[i]);
                    st.Commit(mesh);
                }
            }

            return mesh;
        }
    }
}
