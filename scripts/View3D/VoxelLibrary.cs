#nullable enable
using System.Collections.Generic;
using Godot;

namespace ArpgGame.View3D;

/// <summary>
/// The voxel models built by tools/art/sculpt (docs/design/art-pipeline.md -> "Voxels"):
/// one .glb per prop and projectile with a node per animation frame
/// (<c>f&lt;index&gt;</c>), one per tileset with its wall; a tileset's floors are
/// slabs with the 2D tile on top. Loaded on demand and cached.
/// </summary>
public static class VoxelLibrary
{
    private static readonly Dictionary<string, Dictionary<string, Mesh>?> Sets = new();

    /// <summary>All meshes of one .glb by node name, or null if it doesn't exist.</summary>
    public static Dictionary<string, Mesh>? Load(string path)
    {
        if (Sets.TryGetValue(path, out Dictionary<string, Mesh>? set))
        {
            return set;
        }

        set = null;
        if (ResourceLoader.Exists(path) && GD.Load<PackedScene>(path) is { } scene)
        {
            set = new Dictionary<string, Mesh>();
            Node root = scene.Instantiate();
            // The caverns' lights are part of the scenery and stay as they are; the rest of the props stand.
            bool stands = path.StartsWith("res://assets/voxels/props/") && !path.GetFile().StartsWith("glow_");
            Collect(root, set, stands);
            root.Free();
        }

        Sets[path] = set;
        return set;
    }

    /// <summary>The materials of what stands on the floor, plain and shining (resources/shaders/prop.gdshader).</summary>
    private static readonly ShaderMaterial?[] Props = new ShaderMaterial?[2];

    private static ShaderMaterial Prop(bool shines)
    {
        if (Props[shines ? 1 : 0] is { } made)
        {
            return made;
        }

        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://resources/shaders/prop.gdshader") };
        material.SetShaderParameter("shines", shines ? 1f : 0f);
        return Props[shines ? 1 : 0] = material;
    }

    private static void Collect(Node node, Dictionary<string, Mesh> into, bool stands)
    {
        if (node is MeshInstance3D { Mesh: { } mesh } mi)
        {
            for (int s = 0; s < mesh.GetSurfaceCount(); s++)
            {
                // Colours travel per vertex, as the sprite's own sRGB bytes.
                if (mesh.SurfaceGetMaterial(s) is BaseMaterial3D material && mesh.SurfaceGetArrays(s)[(int)Mesh.ArrayType.Color].Obj is not null)
                {
                    material.VertexColorUseAsAlbedo = true;
                    material.VertexColorIsSrgb = true;
                    if (stands)
                    {
                        mesh.SurfaceSetMaterial(s, Prop(material.ShadingMode == BaseMaterial3D.ShadingModeEnum.Unshaded));
                    }
                }
            }

            into[mi.Name] = mesh;
        }

        foreach (Node child in node.GetChildren())
        {
            Collect(child, into, stands);
        }
    }

    /// <summary>"res://assets/sprites/enemies/slime.tres" → "res://assets/voxels/enemies/slime.glb".</summary>
    public static string? ModelPathFor(SpriteFrames? frames)
    {
        string? path = frames?.ResourcePath;
        if (string.IsNullOrEmpty(path) || !path.StartsWith("res://assets/sprites/"))
        {
            return null;
        }

        return path.Replace("res://assets/sprites/", "res://assets/voxels/").Replace(".tres", ".glb");
    }

    /// <summary>
    /// The voxel mesh for the frame a 2D sprite is showing. Frames are matched
    /// through the AtlasTexture region: its cell in the spritesheet is
    /// the frame's index in the sheet, which is how the .glb names its nodes.
    /// </summary>
    public static Mesh? MeshFor(AnimatedSprite2D sprite) => MeshFor(sprite.SpriteFrames, sprite.Animation, sprite.Frame);

    /// <summary>One mesh per animation frame of a SpriteFrames, resolved once
    /// (docs/design/performance.md -> "Frame budget pass", I3): a lookup per frame
    /// built a model path and an "f{index}" string for every actor every frame.</summary>
    private static readonly Dictionary<ulong, Dictionary<StringName, Mesh?[]>?> FrameTables = new();

    /// <summary>The mesh of <paramref name="frame"/> of <paramref name="anim"/>, from the
    /// per-SpriteFrames table; null when there is no model or no such animation.</summary>
    public static Mesh? MeshFor(SpriteFrames? frames, StringName? anim, int frame) =>
        MeshesFor(frames, anim) is { Length: > 0 } meshes ? meshes[Mathf.Clamp(frame, 0, meshes.Length - 1)] : null;

    /// <summary>The meshes of every frame of <paramref name="anim"/> (index = frame), from the
    /// per-SpriteFrames table; null when there is no model or no such animation.</summary>
    public static Mesh?[]? MeshesFor(SpriteFrames? frames, StringName? anim)
    {
        if (frames is null || anim is null)
        {
            return null;
        }

        ulong id = frames.GetInstanceId();
        if (!FrameTables.TryGetValue(id, out Dictionary<StringName, Mesh?[]>? table))
        {
            FrameTables[id] = table = BuildFrameTable(frames);
        }

        return table is not null && table.TryGetValue(anim, out Mesh?[]? meshes) ? meshes : null;
    }

    private static Dictionary<StringName, Mesh?[]>? BuildFrameTable(SpriteFrames frames)
    {
        if (ModelPathFor(frames) is not { } path || Load(path) is null)
        {
            return null;
        }

        var table = new Dictionary<StringName, Mesh?[]>();
        foreach (string name in frames.GetAnimationNames())
        {
            var anim = new StringName(name);
            int count = frames.GetFrameCount(anim);
            var meshes = new Mesh?[count];
            for (int i = 0; i < count; i++)
            {
                meshes[i] = ResolveFrame(frames, anim, i);
            }

            table[anim] = meshes;
        }

        return table;
    }

    /// <summary>
    /// The lookup by name, as it ran every frame before the table: the region's
    /// cell index → node "f{index}", falling back to "f0". Kept as the reference
    /// the table is built from and checked against (EndgameSmokeTest
    /// VOXEL-FRAME-TABLE-MATCHES).
    /// </summary>
    public static Mesh? ResolveFrame(SpriteFrames? frames, StringName anim, int frame)
    {
        if (frames is null || ModelPathFor(frames) is not { } path || Load(path) is not { } set)
        {
            return null;
        }

        if (!frames.HasAnimation(anim) || frames.GetFrameCount(anim) == 0)
        {
            return null;
        }

        frame = Mathf.Clamp(frame, 0, frames.GetFrameCount(anim) - 1);
        if (frames.GetFrameTexture(anim, frame) is AtlasTexture { Atlas: { } atlas } at && at.Region.Size.X > 0f)
        {
            int cols = Mathf.Max(1, Mathf.RoundToInt(atlas.GetWidth() / at.Region.Size.X));
            int index = Mathf.RoundToInt(at.Region.Position.Y / at.Region.Size.Y) * cols + Mathf.RoundToInt(at.Region.Position.X / at.Region.Size.X);
            if (set.TryGetValue($"f{index}", out Mesh? mesh))
            {
                return mesh;
            }
        }

        return set.TryGetValue("f0", out Mesh? first) ? first : null;
    }

    private static readonly Dictionary<string, Dictionary<string, Mesh>?> Terrains = new();

    /// <summary>The terrain of "res://assets/tiles/bone_crypt_tileset.tres": the wall from its .glb,
    /// and a slab per floor tile ("floor0".."floor3", "rune") with the tile itself on top.</summary>
    public static Dictionary<string, Mesh>? TerrainFor(TileSet? tileSet)
    {
        string? path = tileSet?.ResourcePath;
        if (string.IsNullOrEmpty(path))
        {
            return null;
        }

        if (Terrains.TryGetValue(path, out Dictionary<string, Mesh>? terrain))
        {
            return terrain;
        }

        string name = path.GetFile().Replace("_tileset.tres", "").Replace(".tres", "");
        if (Load($"res://assets/voxels/tiles/{name}.glb") is { } wall && tileSet!.GetSource(0) is TileSetAtlasSource { Texture: { } sheet } source)
        {
            terrain = new Dictionary<string, Mesh>(wall);
            Image image = sheet.GetImage();
            for (int i = 0; i < 4; i++)
            {
                terrain[$"floor{i}"] = FloorSlab(image.GetRegion(source.GetTileTextureRegion(new Vector2I(i, 0))));
            }

            terrain["rune"] = FloorSlab(image.GetRegion(source.GetTileTextureRegion(new Vector2I(3, 1))));
        }

        Terrains[path] = terrain;
        return terrain;
    }

    /// <summary>Two voxels of the old 16 px tile: what everything standing on the floor is measured from.</summary>
    public const float FloorThickness = 0.125f;

    /// <summary>A 1x1 slab, top at <see cref="FloorThickness"/>, the tile's pixels on it and its sides in their shade.</summary>
    private static ArrayMesh FloorSlab(Image tile)
    {
        Image average = (Image)tile.Duplicate();
        average.Resize(1, 1, Image.Interpolation.Trilinear);
        Color side = average.GetPixel(0, 0).Darkened(0.55f);
        tile.GenerateMipmaps();
        var top = new StandardMaterial3D
        {
            AlbedoTexture = ImageTexture.CreateFromImage(tile),
            TextureFilter = BaseMaterial3D.TextureFilterEnum.NearestWithMipmapsAnisotropic,
            TextureRepeat = false,
            Roughness = 1f,
        };

        const float h = FloorThickness;
        var mesh = new ArrayMesh();
        AddQuads(mesh, top, (Vector3.Up, new Vector3(-0.5f, h, -0.5f), new Vector3(0.5f, h, -0.5f), new Vector3(0.5f, h, 0.5f), new Vector3(-0.5f, h, 0.5f)));
        AddQuads(mesh, new StandardMaterial3D { AlbedoColor = side, Roughness = 1f },
            (Vector3.Back, new Vector3(-0.5f, h, 0.5f), new Vector3(0.5f, h, 0.5f), new Vector3(0.5f, 0f, 0.5f), new Vector3(-0.5f, 0f, 0.5f)),
            (Vector3.Right, new Vector3(0.5f, h, 0.5f), new Vector3(0.5f, h, -0.5f), new Vector3(0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, 0.5f)),
            (Vector3.Left, new Vector3(-0.5f, h, -0.5f), new Vector3(-0.5f, h, 0.5f), new Vector3(-0.5f, 0f, 0.5f), new Vector3(-0.5f, 0f, -0.5f)));
        return mesh;
    }

    /// <summary>One surface of quads, corners clockwise from the texture's top left as seen from their front.</summary>
    private static void AddQuads(ArrayMesh mesh, Material material, params (Vector3 Normal, Vector3 A, Vector3 B, Vector3 C, Vector3 D)[] quads)
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        foreach (var q in quads)
        {
            st.SetNormal(q.Normal);
            foreach ((Vector3 at, Vector2 uv) in new[] { (q.A, Vector2.Zero), (q.B, Vector2.Right), (q.C, Vector2.One), (q.A, Vector2.Zero), (q.C, Vector2.One), (q.D, Vector2.Down) })
            {
                st.SetUV(uv);
                st.AddVertex(at);
            }
        }

        st.SetMaterial(material);
        st.Commit(mesh);
    }
}
