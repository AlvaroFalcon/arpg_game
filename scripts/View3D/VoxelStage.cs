#nullable enable
using System.Collections.Generic;
using System.Linq;
using Godot;
using ArpgGame.Combat;
using ArpgGame.Enemies;
using ArpgGame.World;

namespace ArpgGame.View3D;

/// <summary>What fills a level's liquid tiles (VoxelStage.LiquidLook).</summary>
public enum LiquidStyle
{
    Lava,
    Water,
    Ooze,
}

/// <summary>
/// The HD-2D voxel view of one scene — docs/design/art-pipeline.md -> "Voxels".
///
/// The game still simulates in 2D; this node renders it in 3D underneath the
/// 2D canvas, in one of two framings. The diorama view (<see cref="Diorama"/>, the
/// default) is a perspective camera; <see cref="DioramaOverlay"/> brings the 2D
/// overlays and the mouse to it. The classic view (<c>-- --classic-view</c>) is an
/// orthographic camera pitched down by <see cref="PitchDegrees"/> that
/// follows the active Camera2D, and the 3D world is stretched in depth by
/// 1/sin(pitch) so the ground plane lands on screen exactly where the 2D world
/// would have been drawn: telegraphs, labels, damage numbers and every other 2D
/// overlay keep lining up with the voxel world without changing a line of
/// gameplay code. In both, things with height (walls, characters) rise up the screen
/// the way 2D sprites already did.
///
/// What it does: builds voxel terrain from the scene's TileMaps (floor slabs,
/// glowing liquids with lights, tall walls that dither away in front of the
/// player), mirrors every AnimatedSprite2D that has a voxel model with a
/// <see cref="VoxelActor"/>, lights the scene (key light with shadows, a
/// light following the player, lights over lava/water), and bursts monsters
/// into voxel debris when they die.
/// </summary>
public partial class VoxelStage : Node3D
{
    /// <summary>World pixels per metre: a tile (32 px) is one metre.</summary>
    public const float PixelsPerMeter = 32f;

    public const float PitchDegrees = 40f;

    /// <summary>What the depth of the world is divided by. The diorama view (<see cref="Diorama"/>)
    /// shows the floor foreshortened, as it is, and stretches nothing.</summary>
    public static readonly float SinPitch = Diorama.On ? 1f : Mathf.Sin(Mathf.DegToRad(PitchDegrees));

    /// <summary>The (depth-stretched) node every 3D object of the scene lives under.</summary>
    public Node3D World { get; private set; } = null!;

    public Camera3D Camera { get; private set; } = null!;

    /// <summary>The loose pieces of the skills' effects.</summary>
    public FxPieces Pieces { get; private set; } = null!;

    private DirectionalLight3D _sun = null!;
    private OmniLight3D _playerLight = null!;

    /// <summary>Render layer of the flat figures: the light the player carries is for the floor, and
    /// right over a face it would burn its colours.</summary>
    public const uint FigureLayer = 2;

    /// <summary>Render layer of the liquids: their own glow lights the shore, not themselves.</summary>
    private const uint LiquidLayer = 4;

    /// <summary>Sun and ambient together show a flat floor at about the colours it was drawn with
    /// (docs/design/art-pipeline.md -> "Style contract"): brighter washes the palette out.</summary>
    private const float SunEnergy = 0.72f;
    private const float AmbientEnergy = 0.62f;
    private WorldEnvironment _environment = null!;
    private readonly List<ShaderMaterial> _wallMaterials = new();

    /// <summary>The town's walls never change, so repaving a floor does not build its houses again.</summary>
    private bool _hasHouses;

    /// <summary>Wall blocks by whole-metre ground cell (for chips on heavy hits) and their colour.</summary>
    private readonly Dictionary<Vector2I, Vector3> _walls = new();
    private Color _wallColor = new(0.45f, 0.38f, 0.35f);
    private Node2D? _player;

    /// <summary>The theme's look; realities set it from their theme.</summary>
    public Color AmbientColor = new(0.75f, 0.7f, 0.72f);

    public Color SunColor = new(1f, 0.9f, 0.8f);

    public Color HazardLightColor = new(1f, 0.45f, 0.15f);

    /// <summary>What fills the liquid tiles (the surface shader's look).</summary>
    public LiquidStyle Liquid = LiquidStyle.Lava;

    /// <summary>
    /// Generated caverns (docs/design/endgame.md -> "Caverns"): rock walls rise to
    /// uneven heights and glowing clusters (embers, ghost-lights, crystals in
    /// <see cref="GlowColor"/>) dot the cave walls with flickering light.
    /// </summary>
    public bool Caverns;

    public Color GlowColor = new(1f, 0.5f, 0.2f);

    /// <summary>What those clusters are: a model of assets/voxels/props whose frames are its variants.</summary>
    public string GlowModel = "glow_embers";

    /// <summary>Lights that flicker: liquid glows and cave glows.</summary>
    private readonly List<(OmniLight3D Light, float Energy, float Phase, float Speed, float Depth)> _flicker = new();
    private float _time;
    private BaseMaterial3D? _shine;

    /// <summary>Maps a 2D world position (and a height in metres) into <see cref="World"/>.</summary>
    public static Vector3 Ground(Vector2 world2D, float height = 0f) =>
        new(world2D.X / PixelsPerMeter, height, world2D.Y / PixelsPerMeter);

    public static VoxelStage? Of(Node context) =>
        context.GetTree().CurrentScene?.GetNodeOrNull<VoxelStage>("VoxelStage");

    public override void _Ready()
    {
        Name = "VoxelStage";
        EnsureGlobals();
        RenderingServer.GlobalShaderParameterSet(PlayerPosName, NoPlayer);
        RenderingServer.GlobalShaderParameterSet(PlayerWindowName, 0f);
        World = new Node3D { Name = "World", Scale = new Vector3(1f, 1f, 1f / SinPitch) };
        AddChild(World);
        World.AddChild(Pieces = new FxPieces { Name = "Pieces" });

        Camera = new Camera3D
        {
            Projection = Diorama.On ? Camera3D.ProjectionType.Perspective : Camera3D.ProjectionType.Orthogonal,
            Fov = Diorama.Fov,
            Far = 300f,
            Near = Diorama.On ? 1f : 0.05f,
            RotationDegrees = new Vector3(Diorama.On ? -Diorama.Pitch : -PitchDegrees, 0f, 0f),
            Current = true,
        };
        AddChild(Camera);

        _sun = new DirectionalLight3D
        {
            RotationDegrees = new Vector3(-58f, 28f, 0f),
            LightEnergy = SunEnergy,
            LightColor = SunColor,
            ShadowEnabled = true,
            ShadowBias = 0.03f,
            DirectionalShadowMaxDistance = 60f,
        };
        AddChild(_sun);

        _playerLight = new OmniLight3D { OmniRange = 6f, LightEnergy = 0.5f, LightColor = new Color(1f, 0.82f, 0.6f), ShadowEnabled = false, LightCullMask = uint.MaxValue & ~FigureLayer };
        World.AddChild(_playerLight);
        if (Caverns)
        {
            // Under the caverns' dim light the figures still have to read against the floor.
            AddChild(new DirectionalLight3D
            {
                Name = "FigureLight",
                RotationDegrees = new Vector3(-50f, 0f, 0f),
                LightEnergy = 0.35f,
                LightCullMask = FigureLayer,
                SkyMode = DirectionalLight3D.SkyModeEnum.LightOnly,
            });
        }

        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.ClearColor,
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = AmbientColor,
            AmbientLightEnergy = AmbientEnergy,
            TonemapMode = Godot.Environment.ToneMapper.Linear,
            TonemapExposure = 1.15f,
            GlowEnabled = true,
            GlowIntensity = 0.7f,
            GlowBloom = 0.08f,
            GlowHdrThreshold = 0.9f,
            AdjustmentEnabled = true,
            AdjustmentSaturation = 1.12f,
            AdjustmentContrast = 1.05f,
        };
        _environment = new WorldEnvironment { Environment = env };

        // Tilt-shift: the top (far) and bottom (near) of the screen blur, the
        // classic HD-2D diorama look. Forward+ only; ignored by Compatibility.
        _environment.CameraAttributes = new CameraAttributesPractical
        {
            DofBlurFarEnabled = true,
            DofBlurFarDistance = 46f,
            DofBlurFarTransition = 12f,
            DofBlurNearEnabled = true,
            DofBlurNearDistance = 32f,
            DofBlurNearTransition = 6f,
            DofBlurAmount = 0.06f,
        };
        AddChild(_environment);
        if (Diorama.On)
        {
            DioramaLook();
        }

        Enemy.AnyKilled += OnEnemyKilled;
    }

    /// <summary>The diorama's light: a low warm sun, a dimmer and cooler air, mist the sun cuts through,
    /// more bloom and a frame around the picture.</summary>
    private void DioramaLook()
    {
        _sun.RotationDegrees = new Vector3(-38f, 48f, 0f);
        // The darker a cave's stone, the more light it takes to read.
        float cave = Liquid switch { LiquidStyle.Lava => 1.5f, LiquidStyle.Ooze => 1.1f, _ => 0.75f };
        _sun.LightEnergy = Caverns ? cave : 1.25f;
        _sun.DirectionalShadowMaxDistance = 90f;
        Godot.Environment env = _environment.Environment;
        env.AmbientLightEnergy = Caverns ? cave : 0.42f;
        env.TonemapMode = Godot.Environment.ToneMapper.Aces;
        env.TonemapExposure = 1.25f;
        env.TonemapWhite = 4f;
        env.AdjustmentSaturation = 1f;
        env.GlowIntensity = 0.9f;
        env.GlowBloom = 0.12f;
        env.SsaoEnabled = true;
        env.SsaoRadius = 0.8f;
        env.SsaoIntensity = 2.5f;
        if (Diorama.Fog > 0f)
        {
            env.VolumetricFogEnabled = true;
            env.VolumetricFogDensity = Diorama.Fog;
            env.VolumetricFogAlbedo = SunColor;
            env.VolumetricFogAnisotropy = 0.5f;
            env.VolumetricFogLength = 80f;
            env.VolumetricFogAmbientInject = 0.3f;
        }
    }

    /// <summary>Sharp around the middle of the screen, blurred towards the top and the bottom.</summary>
    private void SyncBlur(float distance)
    {
        if (_environment.CameraAttributes is CameraAttributesPractical lens)
        {
            lens.DofBlurFarDistance = distance + 5f;
            lens.DofBlurFarTransition = 9f;
            lens.DofBlurNearDistance = distance - 4.5f;
            lens.DofBlurNearTransition = 5f;
            lens.DofBlurAmount = Diorama.Blur;
        }
    }

    /// <summary>The lights of a town at dusk: what burns or shines lights the ground around it.</summary>
    private static readonly Dictionary<string, (Color Color, float Height, float Range, float Energy)> PropLights = new()
    {
        ["brazier"] = (new Color(1f, 0.55f, 0.2f), 1.3f, 6f, 3.2f),
        ["lamp_post"] = (new Color(1f, 0.75f, 0.4f), 2.2f, 6.5f, 2.8f),
        ["forge"] = (new Color(1f, 0.45f, 0.15f), 0.9f, 6f, 3f),
        ["mirror"] = (new Color(0.4f, 0.85f, 1f), 1.6f, 6f, 2.4f),
        ["altar"] = (new Color(0.75f, 0.6f, 1f), 1.2f, 5f, 2f),
    };

    private void LightProp(AnimatedSprite2D sprite)
    {
        if (!Diorama.On || !PropLights.TryGetValue(sprite.SpriteFrames.ResourcePath.GetFile().GetBaseName(), out var look))
        {
            return;
        }

        var light = new OmniLight3D
        {
            Position = Ground(sprite.GlobalPosition, look.Height) + new Vector3(0f, 0f, 0.4f),
            LightColor = look.Color, OmniRange = look.Range, LightEnergy = look.Energy, OmniAttenuation = 1.2f, ShadowEnabled = true,
        };
        World.AddChild(light);
        _flicker.Add((light, look.Energy, _flicker.Count * 1.3f, 3f, look.Color.R > 0.9f ? 0.12f : 0.05f));
    }

    public override void _ExitTree()
    {
        Enemy.AnyKilled -= OnEnemyKilled;
        RenderingServer.GlobalShaderParameterSet(PlayerPosName, NoPlayer);
        RenderingServer.GlobalShaderParameterSet(PlayerWindowName, 0f);
    }

    /// <summary>The walls' see-through test reads the player's feet from this global
    /// shader uniform (declared in project.godot's [shader_globals]).</summary>
    private static readonly StringName PlayerPosName = "player_pos";

    /// <summary>Where the camera is, for what is drawn one way for it and another for a light's
    /// shadow (resources/shaders/upright.gdshaderinc, player_window.gdshaderinc).</summary>
    private static readonly StringName CameraPosName = "camera_pos";

    /// <summary>How open the see-through window around the player is, 0 to 1 (<see cref="OpenWindow"/>).</summary>
    private static readonly StringName PlayerWindowName = "player_window";
    private float _window;
    private PhysicsRayQueryParameters2D? _southOfPlayer;

    private static readonly Vector3 NoPlayer = new(0f, -100f, 0f);

    /// <summary>Declares the globals the project settings didn't (they are in
    /// project.godot, and the rendering server loads them at startup; this only guards a
    /// build that lost them, where the shaders would fail to compile). The server's own
    /// list/get calls are editor-only, so the setting is what's checked.</summary>
    private static void EnsureGlobals()
    {
        foreach ((StringName name, RenderingServer.GlobalShaderParameterType type, Variant value) in new[]
        {
            (PlayerPosName, RenderingServer.GlobalShaderParameterType.Vec3, Variant.From(NoPlayer)),
            (CameraPosName, RenderingServer.GlobalShaderParameterType.Vec3, Variant.From(NoPlayer)),
            (PlayerWindowName, RenderingServer.GlobalShaderParameterType.Float, Variant.From(0f)),
        })
        {
            if (!ProjectSettings.HasSetting($"shader_globals/{name}"))
            {
                GD.PushWarning($"VoxelStage: the {name} shader global was missing; adding it at run time");
                RenderingServer.GlobalShaderParameterAdd(name, type, value);
            }
        }
    }

    /// <summary>Applies a theme's colours (realities).</summary>
    public void SetMood(Color ambient, Color sun, Color hazard, LiquidStyle liquid = LiquidStyle.Lava)
    {
        Liquid = liquid;
        AmbientColor = ambient;
        SunColor = sun;
        HazardLightColor = hazard;
        if (_environment?.Environment is { } env)
        {
            env.AmbientLightColor = ambient;
        }

        if (_sun is not null)
        {
            _sun.LightColor = sun;
        }
    }

    public override void _Process(double delta)
    {
        long t0 = Tools.Perf.Begin();
        Follow(delta);
        Tools.Perf.End(Tools.Perf.K.VoxStage, t0);
    }

    private void Follow(double delta)
    {
        SyncCamera();
        _time += (float)delta;
        foreach ((OmniLight3D light, float energy, float phase, float speed, float depth) in _flicker)
        {
            if (IsInstanceValid(light))
            {
                float wobble = Mathf.Sin(_time * speed + phase) * 0.6f + Mathf.Sin(_time * speed * 2.7f + phase * 1.9f) * 0.4f;
                light.LightEnergy = energy * (1f + depth * wobble);
            }
        }

        if (_player is null || !IsInstanceValid(_player))
        {
            _player = CombatQuery.LocalPlayer(GetTree());
        }

        if (_player is not null)
        {
            Vector3 local = Ground(_player.GlobalPosition, 1.4f);
            _playerLight.Position = local;
            // One global for every wall and rock material (docs/design/performance.md ->
            // "Frame budget pass", I6): the per-material loop grew with the terrain chunks.
            RenderingServer.GlobalShaderParameterSet(PlayerPosName, World.ToGlobal(Ground(_player.GlobalPosition)));
            OpenWindow(_player, (float)delta);
        }
    }

    /// <summary>
    /// Opens the window in the walls while one stands right in front of the player, and closes it otherwise:
    /// a wall beside them, as in a doorway, hides nothing and stays whole. The shader decides how much of it
    /// opens (resources/shaders/player_window.gdshaderinc).
    /// </summary>
    private void OpenWindow(Node2D player, float delta)
    {
        // Narrower than their collision circle (12), which may be touching the wall beside them; no wall or roof
        // further south than the reach gets to their figure.
        const float halfFigure = 9f, reach = 128f;
        PhysicsRayQueryParameters2D ray = _southOfPlayer ??= new PhysicsRayQueryParameters2D { CollisionMask = CollisionLayers.World, CollideWithAreas = false };
        PhysicsDirectSpaceState2D space = player.GetWorld2D().DirectSpaceState;
        bool covered = false;
        for (int side = -1; side <= 1 && !covered; side += 2)
        {
            ray.From = player.GlobalPosition + new Vector2(side * halfFigure, 0f);
            ray.To = ray.From + new Vector2(0f, reach);
            covered = space.IntersectRay(ray).Count > 0;
        }

        float window = Mathf.MoveToward(_window, covered ? 1f : 0f, delta * 7f);
        if (window != _window)
        {
            _window = window;
            RenderingServer.GlobalShaderParameterSet(PlayerWindowName, window);
        }
    }

    /// <summary>Puts the camera where the Camera2D is looking, at the same zoom.</summary>
    public void SyncCamera()
    {
        PlaceCamera();
        RenderingServer.GlobalShaderParameterSet(CameraPosName, Camera.GlobalPosition);
    }

    private void PlaceCamera()
    {
        Viewport viewport = GetViewport();
        if (Diorama.On)
        {
            Diorama.Lens lens = Diorama.LensOf(viewport);
            float metres = lens.Distance / PixelsPerMeter;
            SyncBlur(metres);
            Camera.GlobalPosition = World.ToGlobal(Ground(lens.Center)) + new Vector3(0f, lens.Sin, lens.Cos) * metres;
            return;
        }

        Vector2 size = viewport.GetVisibleRect().Size;
        Vector2 center = size / 2f;
        float zoom = 1f;
        if (viewport.GetCamera2D() is { } cam)
        {
            center = cam.GetScreenCenterPosition();
            zoom = cam.Zoom.Y;
        }

        Vector3 target = World.ToGlobal(Ground(center));
        float pitch = Mathf.DegToRad(PitchDegrees);
        Camera.Size = size.Y / (zoom * PixelsPerMeter);
        Camera.GlobalPosition = target + new Vector3(0f, Mathf.Sin(pitch), Mathf.Cos(pitch)) * 40f;
    }

    // --- terrain -----------------------------------------------------------------------

    /// <summary>Builds voxel terrain for a TileMap and hides the 2D one.</summary>
    public void BuildTerrain(TileMap map)
    {
        if (VoxelLibrary.TerrainFor(map.TileSet) is not { } pieces)
        {
            return;
        }

        var created = new List<Node>();
        _terrain[map.GetInstanceId()] = created;

        var byPiece = new Dictionary<string, List<Transform3D>>();
        var hazards = new List<Vector3>();
        var liquidCells = new Dictionary<Vector2I, Transform3D>();
        var floorCells = new Dictionary<Vector2I, Vector3>();
        var wallCells = new HashSet<Vector2I>();
        foreach (Vector2I cell in map.GetUsedCells(0))
        {
            Vector2I atlas = map.GetCellAtlasCoords(0, cell);
            string piece = atlas.Y == 0 ? $"floor{Mathf.Clamp(atlas.X, 0, 3)}" : atlas.X switch
            {
                0 => "hazard0",
                1 => "hazard1",
                2 => "wall",
                _ => "rune",
            };

            Vector2 world2D = map.ToGlobal(map.MapToLocal(cell));
            float tileMeters = map.TileSet.TileSize.X * map.GlobalScale.X / PixelsPerMeter;
            var basis = Basis.Identity.Scaled(Vector3.One * tileMeters);
            Vector3 at = Ground(world2D);
            _built.Add(new Vector2I(Mathf.FloorToInt(at.X), Mathf.FloorToInt(at.Z)));
            if (!byPiece.TryGetValue(piece, out List<Transform3D>? list))
            {
                byPiece[piece] = list = new List<Transform3D>();
            }

            Transform3D placed = new(Diorama.On && piece == "wall" ? basis.Scaled(new Vector3(1f, Diorama.WallHeight, 1f)) : basis, at);
            if (piece == "wall" && Caverns)
            {
                // Cave rock is one mesh (CaveWalls, built below), not a block per
                // cell; the cell gets a floor under it for the chamfered corners.
                string under = $"floor{Mathf.Abs(cell.X * 7 + cell.Y * 13) % 2}";
                if (!byPiece.TryGetValue(under, out List<Transform3D>? unders))
                {
                    byPiece[under] = unders = new List<Transform3D>();
                }

                unders.Add(new Transform3D(basis, at));
            }
            else
            {
                list.Add(placed);
            }

            if (piece.StartsWith("floor"))
            {
                floorCells[cell] = at;
            }

            if (piece == "wall")
            {
                wallCells.Add(cell);
                _walls[new Vector2I(Mathf.FloorToInt(at.X), Mathf.FloorToInt(at.Z))] = at;
            }

            if (piece.StartsWith("hazard"))
            {
                hazards.Add(at);
                liquidCells[cell] = new Transform3D(basis, at);
                // The liquid surface rounds its shore and cuts the land side away,
                // so the bed under it is ordinary floor (seen at the rounded edges).
                list.RemoveAt(list.Count - 1);
                string bed = $"floor{Mathf.Abs(cell.X * 7 + cell.Y * 13) % 2}";
                if (!byPiece.TryGetValue(bed, out List<Transform3D>? beds))
                {
                    byPiece[bed] = beds = new List<Transform3D>();
                }

                beds.Add(new Transform3D(basis, at));
            }
        }

        if (Caverns && wallCells.Count > 0 && pieces.TryGetValue("wall", out Mesh? rockSource))
        {
            created.Add(AddCaveRock(map, wallCells, rockSource));
        }

        foreach ((string piece, List<Transform3D> transforms) in byPiece)
        {
            if (transforms.Count == 0 || !pieces.TryGetValue(piece, out Mesh? mesh))
            {
                continue;
            }

            if (piece == "wall")
            {
                if (mesh.GetSurfaceCount() > 0 && mesh.SurfaceGetMaterial(0) is BaseMaterial3D wm)
                {
                    _wallColor = wm.AlbedoColor;
                }

                mesh = SeeThroughWall(mesh);
            }

            var multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = transforms.Count };
            for (int i = 0; i < transforms.Count; i++)
            {
                multimesh.SetInstanceTransform(i, transforms[i]);
            }

            var instance = new MultiMeshInstance3D
            {
                Multimesh = multimesh,
                Name = $"Terrain_{piece}",
                CastShadow = piece == "wall" ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off,
            };
            World.AddChild(instance);
            created.Add(instance);
        }

        created.AddRange(AddHazardLights(hazards));
        if (Diorama.On && !_hasHouses && map.GetParent() is HideoutTown && wallCells.Count > 0 && pieces.TryGetValue("wall", out Mesh? block))
        {
            _hasHouses = true;
            AddHouses(map, wallCells, block.GetAabb().End.Y * Diorama.WallHeight + 0.01f);
        }

        if (Caverns)
        {
            created.AddRange(AddCaveGlows(floorCells, wallCells, map.TileSet.TileSize.X * map.GlobalScale.X / PixelsPerMeter));
        }

        if (liquidCells.Count > 0)
        {
            Vector3 GlobalOf(Vector2I c) => World.ToGlobal(Ground(map.ToGlobal(map.MapToLocal(c))));
            created.Add(AddLiquidSurface(liquidCells, floorCells, GlobalOf));
        }

        map.Visible = false;
    }

    /// <summary>The town's houses over its wall blocks (<see cref="TownHouses"/>), each with a lantern lit at its door.</summary>
    private void AddHouses(TileMap map, HashSet<Vector2I> walls, float height)
    {
        foreach ((Mesh mesh, Vector3? lantern) in TownHouses.Build(walls, c => Ground(map.ToGlobal(map.MapToLocal(c))), height))
        {
            var house = new MeshInstance3D { Mesh = mesh, Name = "House", CastShadow = GeometryInstance3D.ShadowCastingSetting.On };
            World.AddChild(house);
            if (lantern is { } at)
            {
                house.AddChild(new OmniLight3D { Position = at, OmniRange = 3.4f, LightEnergy = 1.1f, LightColor = new Color(1f, 0.75f, 0.42f) });
            }
        }
    }

    /// <summary>
    /// The animated liquid surface (resources/shaders/voxel_liquid.gdshader). The
    /// shoreline does not follow the tiles: the liquid tiles are written into a mask
    /// (one texel per tile), blurred, and the shader cuts the surface where the
    /// blurred mask crosses one half — so the map's square steps become a smooth,
    /// rounded bank. One subdivided quad per liquid tile and per floor tile around
    /// it (inside corners fill out over the floor a little); land is cut away and the
    /// floor drawn beneath shows through.
    /// </summary>
    private MultiMeshInstance3D AddLiquidSurface(Dictionary<Vector2I, Transform3D> cells, Dictionary<Vector2I, Vector3> floors, System.Func<Vector2I, Vector3> globalOf)
    {
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://resources/shaders/voxel_liquid.gdshader") };
        foreach ((string name, Variant value) in LiquidLook(Liquid))
        {
            material.SetShaderParameter(name, value);
        }

        // The mask: liquid tiles = 1, a margin of three tiles, then a 5-tap Gaussian
        // blur in each direction (about one tile of rounding).
        const int margin = 3;
        int minX = cells.Keys.Min(c => c.X) - margin;
        int minY = cells.Keys.Min(c => c.Y) - margin;
        int w = cells.Keys.Max(c => c.X) - minX + 1 + margin;
        int h = cells.Keys.Max(c => c.Y) - minY + 1 + margin;
        var mask = new float[w, h];
        foreach (Vector2I c in cells.Keys)
        {
            mask[c.X - minX, c.Y - minY] = 1f;
        }

        float[] k = { 1f / 16f, 4f / 16f, 6f / 16f, 4f / 16f, 1f / 16f };
        var tmp = new float[w, h];
        for (int x = 0; x < w; x++)
        {
            for (int y = 0; y < h; y++)
            {
                float sum = 0f;
                for (int i = -2; i <= 2; i++)
                {
                    sum += k[i + 2] * mask[Mathf.Clamp(x + i, 0, w - 1), y];
                }

                tmp[x, y] = sum;
            }
        }

        Image image = Image.Create(w, h, false, Image.Format.Rf);
        for (int x = 0; x < w; x++)
        {
            for (int y = 0; y < h; y++)
            {
                float sum = 0f;
                for (int i = -2; i <= 2; i++)
                {
                    sum += k[i + 2] * tmp[x, Mathf.Clamp(y + i, 0, h - 1)];
                }

                image.SetPixel(x, y, new Color(sum, 0f, 0f));
            }
        }

        // Where texel (0,0)'s centre is in the shader's world space, and one tile's step.
        Vector3 g0 = globalOf(new Vector2I(minX, minY));
        Vector3 gx = globalOf(new Vector2I(minX + 1, minY));
        Vector3 gz = globalOf(new Vector2I(minX, minY + 1));
        material.SetShaderParameter("shore_mask", ImageTexture.CreateFromImage(image));
        material.SetShaderParameter("mask_origin", new Vector2(g0.X, g0.Z));
        material.SetShaderParameter("mask_step", new Vector2(gx.X - g0.X, gz.Z - g0.Z));
        material.SetShaderParameter("mask_size", new Vector2(w, h));

        // The surface floats just over the floor (two voxels, 2/16 of a tile), high
        // enough that wave troughs never dip under it.
        var quad = new PlaneMesh { Size = Vector2.One, SubdivideWidth = 3, SubdivideDepth = 3, CenterOffset = new Vector3(0f, 2.7f / 16f, 0f), Material = material };
        Basis basis = cells.Values.First().Basis;
        var placed = new List<Transform3D>(cells.Values);
        foreach ((Vector2I c, Vector3 at) in floors)
        {
            bool beside = false;
            for (int dx = -1; dx <= 1 && !beside; dx++)
            {
                for (int dy = -1; dy <= 1 && !beside; dy++)
                {
                    beside = cells.ContainsKey(c + new Vector2I(dx, dy));
                }
            }

            if (beside)
            {
                placed.Add(new Transform3D(basis, at));
            }
        }

        var multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = quad, InstanceCount = placed.Count };
        for (int i = 0; i < placed.Count; i++)
        {
            multimesh.SetInstanceTransform(i, placed[i]);
        }

        var instance = new MultiMeshInstance3D { Multimesh = multimesh, Name = "LiquidSurface", CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Layers = LiquidLayer };
        World.AddChild(instance);
        return instance;
    }

    /// <summary>Shader uniforms per liquid: clear moving water, slow glowing lava, sickly ooze.</summary>
    public static (string, Variant)[] LiquidLook(LiquidStyle style) => style switch
    {
        LiquidStyle.Water => new (string, Variant)[]
        {
            ("deep_color", new Color(0.03f, 0.14f, 0.28f)), ("shallow_color", new Color(0.1f, 0.45f, 0.6f)), ("foam_color", new Color(0.85f, 0.95f, 1f)),
            ("emission_strength", 0.08f), ("flow_speed", 1f), ("wave_height", 0.035f), ("caustics", 0.9f), ("style", 0),
            ("ramp", Tones("161f38", "22355a", "33548a", "5a80b0", "a3c0d8", "f2ead8")),
        },
        LiquidStyle.Ooze => new (string, Variant)[]
        {
            ("deep_color", new Color(0.06f, 0.2f, 0.05f)), ("shallow_color", new Color(0.3f, 0.8f, 0.2f)), ("foam_color", new Color(0.75f, 1f, 0.5f)),
            ("emission_strength", 0.45f), ("flow_speed", 0.45f), ("wave_height", 0.05f), ("caustics", 0.3f), ("style", 2),
            ("ramp", Tones("12301f", "1f5a2e", "3a8f3a", "74c653", "c9f08a", "d2ff9a")),
        },
        _ => new (string, Variant)[]
        {
            ("deep_color", new Color(0.16f, 0.04f, 0.03f)), ("shallow_color", new Color(1f, 0.36f, 0.06f)), ("foam_color", new Color(1f, 0.85f, 0.45f)),
            ("crack_color", new Color(1f, 0.85f, 0.38f)),
            ("emission_strength", 1.5f), ("flow_speed", 1f), ("wave_height", 0.03f), ("caustics", 0.6f), ("style", 1),
            ("ramp", Tones("1a1418", "2b0d12", "8a2410", "d0451a", "f58a2a", "ffc95a")),
        },
    };

    /// <summary>A liquid's six tones, dark to light, from tools/art/sculpt/palette.json.</summary>
    private static Color[] Tones(params string[] hex) => System.Array.ConvertAll(hex, h => new Color(h));

    private readonly Dictionary<ulong, List<Node>> _terrain = new();

    /// <summary>The metres of the level where there is something, floor or wall.</summary>
    private readonly HashSet<Vector2I> _built = new();

    /// <summary>Whether the level goes on at that point of the 2D world: false over the void outside it.</summary>
    public bool IsBuilt(Vector2 at) => _built.Count == 0 || _built.Contains(new Vector2I(Mathf.FloorToInt(at.X / PixelsPerMeter), Mathf.FloorToInt(at.Y / PixelsPerMeter)));

    /// <summary>Rebuilds one TileMap's terrain after its cells changed (the hideout
    /// floor being repaved — docs/design/hideout.md).</summary>
    public void RebuildTerrain(TileMap map)
    {
        if (_terrain.Remove(map.GetInstanceId(), out List<Node>? old))
        {
            foreach (Node n in old)
            {
                if (((n as MultiMeshInstance3D)?.Multimesh?.Mesh ?? (n as MeshInstance3D)?.Mesh) is ArrayMesh mesh)
                {
                    for (int s = 0; s < mesh.GetSurfaceCount(); s++)
                    {
                        if (mesh.SurfaceGetMaterial(s) is ShaderMaterial m)
                        {
                            _wallMaterials.Remove(m);
                        }
                    }
                }

                n.QueueFree();
            }
        }

        BuildTerrain(map);
    }

    /// <summary>
    /// A cavern's walls as one rock mesh (<see cref="CaveWalls"/>, docs/design/art-pipeline.md
    /// -> "Cave walls"): heights from a continuous noise field around the tile wall's
    /// height, drawn by voxel_rock.gdshader in the tileset wall's own five tones, so
    /// each theme keeps its stone.
    /// </summary>
    private MeshInstance3D AddCaveRock(TileMap map, HashSet<Vector2I> wallCells, Mesh wallMesh)
    {
        Vector3 origin = Ground(map.ToGlobal(map.MapToLocal(Vector2I.Zero)));
        Vector3 ex = Ground(map.ToGlobal(map.MapToLocal(Vector2I.Right))) - origin;
        Vector3 ey = Ground(map.ToGlobal(map.MapToLocal(Vector2I.Down))) - origin;
        float tileMeters = map.TileSet.TileSize.X * map.GlobalScale.X / PixelsPerMeter;
        float baseHeight = Mathf.Max(0.5f, wallMesh.GetAabb().End.Y) * tileMeters * (Diorama.On ? Diorama.WallHeight : 1f);
        var swell = new FastNoiseLite { Seed = 7, Frequency = 0.12f };
        var grain = new FastNoiseLite { Seed = 11, Frequency = 0.6f };
        float Height(Vector2 p) =>
            baseHeight * (0.75f + 0.55f * (swell.GetNoise2D(p.X, p.Y) * 0.5f + 0.5f) + 0.1f * grain.GetNoise2D(p.X, p.Y));

        // Every cell of the map's rectangle that is not open ground is rock — the
        // empty cells the rasteriser leaves deep inside the rock too, which used to
        // show as black pits — so the cave reads as carved out of one mass.
        var open = new HashSet<Vector2I>(map.GetUsedCells(0));
        open.ExceptWith(wallCells);
        Rect2I bounds = map.GetUsedRect();
        var rock = new HashSet<Vector2I>(wallCells);
        for (int x = bounds.Position.X; x < bounds.End.X; x++)
        {
            for (int y = bounds.Position.Y; y < bounds.End.Y; y++)
            {
                var c = new Vector2I(x, y);
                if (!open.Contains(c))
                {
                    rock.Add(c);
                }
            }
        }

        ArrayMesh mesh = CaveWalls.Build(rock, p => origin + ex * p.X + ey * p.Y, Height);

        var palette = new List<Color>();
        for (int s = 0; s < wallMesh.GetSurfaceCount(); s++)
        {
            if (wallMesh.SurfaceGetMaterial(s) is BaseMaterial3D bm)
            {
                palette.Add(bm.AlbedoColor);
            }
        }

        palette.Sort((a, b) => a.Luminance.CompareTo(b.Luminance));
        Color mid = palette.Count > 0 ? palette[palette.Count / 2] : _wallColor;
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://resources/shaders/voxel_rock.gdshader") };
        var tones = new Color[5];
        for (int i = 0; i < tones.Length; i++)
        {
            tones[i] = palette.Count > 0 ? palette[i * (palette.Count - 1) / (tones.Length - 1)] : _wallColor;
        }

        material.SetShaderParameter("ramp", tones);
        mesh.SurfaceSetMaterial(0, material);
        _wallMaterials.Add(material);
        _wallColor = mid;
        var instance = new MeshInstance3D { Mesh = mesh, Name = "Terrain_rock", CastShadow = GeometryInstance3D.ShadowCastingSetting.On };
        World.AddChild(instance);
        return instance;
    }

    /// <summary>Copies the wall mesh with the dithering wall shader on every colour surface.</summary>
    private Mesh SeeThroughWall(Mesh source)
    {
        if (source is not ArrayMesh array)
        {
            return source;
        }

        var copy = (ArrayMesh)array.Duplicate();
        var shader = GD.Load<Shader>("res://resources/shaders/voxel_wall.gdshader");
        for (int s = 0; s < copy.GetSurfaceCount(); s++)
        {
            Color albedo = copy.SurfaceGetMaterial(s) is BaseMaterial3D bm ? bm.AlbedoColor : Colors.Gray;
            var material = new ShaderMaterial { Shader = shader };
            material.SetShaderParameter("albedo", albedo);
            copy.SurfaceSetMaterial(s, material);
            _wallMaterials.Add(material);
        }

        return copy;
    }

    /// <summary>
    /// Glowing clusters along cave walls (<see cref="GlowModel"/>) with a soft
    /// flickering light, at least seven metres apart, at most thirty: split embers
    /// in the Ashen Depths, glowing mushrooms in the Bone Warrens, crystals in the
    /// Drowned Grotto (tools/art/sculpt/figures/landmarks.py).
    /// </summary>
    private List<Node> AddCaveGlows(Dictionary<Vector2I, Vector3> floors, HashSet<Vector2I> walls, float tileMeters)
    {
        var created = new List<Node>();
        var rng = new RandomNumberGenerator { Seed = (ulong)(floors.Count * 7919 + walls.Count) };
        Mesh[] variants = VoxelLibrary.Load($"res://assets/voxels/props/{GlowModel}.glb")?.OrderBy(m => m.Key).Select(m => m.Value).ToArray() ?? System.Array.Empty<Mesh>();
        var placed = new List<Vector3>();
        foreach ((Vector2I cell, Vector3 at) in floors.OrderBy(_ => rng.Randi()))
        {
            if (placed.Count >= 30)
            {
                break;
            }

            Vector2I? toWall = null;
            foreach (Vector2I d in new[] { Vector2I.Up, Vector2I.Left, Vector2I.Right }) // a wall below would hide it
            {
                if (walls.Contains(cell + d))
                {
                    toWall = d;
                    break;
                }
            }

            if (toWall is not { } dir || placed.Any(p => p.DistanceSquaredTo(at) < 49f))
            {
                continue;
            }

            placed.Add(at);
            var cluster = new Node3D { Name = "CaveGlow", Position = at + new Vector3(dir.X, 0f, dir.Y) * 0.3f * tileMeters + new Vector3(0f, 0.12f * tileMeters, 0f) };
            if (variants.Length > 0)
            {
                var body = new MeshInstance3D { Mesh = variants[placed.Count % variants.Length], CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
                cluster.AddChild(body);
                for (int s = 0; Diorama.On && s < body.Mesh.GetSurfaceCount(); s++)
                {
                    // What shines is drawn at full strength, and the diorama's brighter exposure would bleach it.
                    if (body.Mesh.SurfaceGetMaterial(s) is BaseMaterial3D { ShadingMode: BaseMaterial3D.ShadingModeEnum.Unshaded } shining)
                    {
                        _shine ??= (BaseMaterial3D)shining.Duplicate();
                        _shine.AlbedoColor = Colors.White.Lerp(GlowColor, 0.85f);
                        body.SetSurfaceOverrideMaterial(s, _shine);
                    }
                }
            }

            var light = new OmniLight3D { Position = new Vector3(0f, 0.5f, 0f), OmniRange = 3.2f, LightEnergy = 1f, LightColor = GlowColor };
            if (Diorama.On)
            {
                // The cave's own lights carry the picture: they reach further, up the taller walls too.
                (light.OmniRange, light.LightEnergy, light.Position) = (7.5f, 4f, new Vector3(0f, 1.1f, 0.3f));
            }

            cluster.AddChild(light);
            _flicker.Add((light, light.LightEnergy, rng.RandfRange(0f, Mathf.Tau), rng.RandfRange(1.2f, 2.4f), 0.25f));
            World.AddChild(cluster);
            created.Add(cluster);
        }

        return created;
    }

    /// <summary>A light over every few liquid tiles (spaced out, capped) so lava and water glow on their surroundings.</summary>
    private List<Node> AddHazardLights(List<Vector3> hazards)
    {
        var lights = new List<Node>();
        var placed = new List<Vector3>();
        foreach (Vector3 h in hazards)
        {
            if (placed.Count >= 40)
            {
                break;
            }

            bool near = false;
            foreach (Vector3 p in placed)
            {
                if (p.DistanceSquaredTo(h) < 16f)
                {
                    near = true;
                    break;
                }
            }

            if (near)
            {
                continue;
            }

            placed.Add(h);
            var light = new OmniLight3D
            {
                Position = h + new Vector3(0f, 0.6f, 0f),
                OmniRange = Liquid == LiquidStyle.Lava ? 4.2f : 3.5f,
                LightEnergy = Liquid == LiquidStyle.Lava ? 1.6f : 1.3f,
                LightColor = HazardLightColor,
                LightCullMask = uint.MaxValue & ~LiquidLayer,
            };
            if (Diorama.On && Caverns)
            {
                light.OmniRange *= 1.6f;
                light.LightEnergy *= 1.8f;
            }

            World.AddChild(light);
            lights.Add(light);
            // Lava flickers hard and fast, ooze pulses slowly, water barely shimmers.
            (float speed, float depth) = Liquid switch { LiquidStyle.Lava => (2.6f, 0.35f), LiquidStyle.Ooze => (0.9f, 0.25f), _ => (1.2f, 0.1f) };
            _flicker.Add((light, light.LightEnergy, placed.Count * 1.7f, speed, depth));
        }

        return lights;
    }

    // --- actors ------------------------------------------------------------------------

    /// <summary>Mirrors a 2D sprite with a voxel actor, if it has a voxel model or is a flat
    /// figure. True when the sprite is in the 3D view (now or already).</summary>
    public bool Track(AnimatedSprite2D sprite)
    {
        if (sprite.HasMeta("voxel_actor"))
        {
            return true;
        }

        bool voxel = VoxelLibrary.ModelPathFor(sprite.SpriteFrames) is { } path && VoxelLibrary.Load(path) is not null;
        // Figures without a voxel model (art migrated to flat sprites) are shown flat;
        // anything else without one stays 2D-only, as before.
        bool flat = !voxel && IsFigure(sprite);
        if (!voxel && !flat)
        {
            return false;
        }

        var actor = new VoxelActor { Sprite = sprite, Stage = this, Flat = flat };
        sprite.SetMeta("voxel_actor", true);
        World.AddChild(actor);
        LightProp(sprite);
        return true;
    }

    /// <summary>Someone, not something (docs/design/art-pipeline.md -> "HD-2D with flat figures"):
    /// a character, a monster, a boss or its reflection, or a townsperson. Also what flies with a picture for each heading.</summary>
    private static bool IsFigure(AnimatedSprite2D sprite) =>
        sprite.SpriteFrames?.HasAnimation(Combat.Projectile.Turns) == true || sprite.SpriteFrames?.ResourcePath is { } p
        && (p.StartsWith("res://assets/sprites/player/") || p.StartsWith("res://assets/sprites/enemies/")
            || p.StartsWith("res://assets/sprites/bosses/") || p.StartsWith("res://assets/sprites/props/"));

    // --- effects -----------------------------------------------------------------------

    private void OnEnemyKilled(Enemy enemy)
    {
        if (!IsInstanceValid(enemy) || enemy.Sprite is not { } sprite)
        {
            return;
        }

        // Flat figures burst into their own pixels (DeathBurst: style and tuning in one place).
        if (sprite.HasMeta(VoxelActor.FlatMeta))
        {
            if (DeathBurst.FrameOf(sprite) is { } frame)
            {
                DeathBurst.Play(World, frame, Ground(enemy.GlobalPosition), sprite.GlobalScale.X / 2f, enemy.IsBoss);
            }

            return;
        }

        if (VoxelLibrary.MeshFor(sprite) is not { } mesh)
        {
            return;
        }

        float scale = sprite.GlobalScale.X / 2f;
        // Bosses explode; ordinary monsters crumble — a few cubes that barely
        // leave the ground, so packs dying don't bury the screen in debris.
        if (enemy.IsBoss)
        {
            VoxelDebris.Burst(World, mesh, Ground(enemy.GlobalPosition), scale, 220);
            return;
        }

        // Every crumble of this frame goes into one MultiMesh (docs/design/performance.md
        // -> "Mass deaths"): a pack dying at once is one node and one draw, not sixty.
        if (_crumbles.Count == 0)
        {
            CallDeferred(nameof(FlushCrumbles));
        }

        _crumbles.Add((mesh, Ground(enemy.GlobalPosition), scale));
    }

    private readonly List<(Mesh Model, Vector3 At, float Scale)> _crumbles = new();

    private void FlushCrumbles()
    {
        VoxelDebris.BurstMany(World, _crumbles, 16, 0.35f);
        _crumbles.Clear();
    }

    /// <summary>Cosmetic budget for <see cref="Impact"/>: floor-cube puffs started this frame.</summary>
    private ulong _impactFrame;
    private readonly List<Vector3> _impactsThisFrame = new();
    private const int MaxImpactsPerFrame = 6;

    /// <summary>Ground debris where a big hit lands (slams, meteors, explosions).</summary>
    public void Impact(Vector2 at2D, float radiusPx, Color tint)
    {
        int count = Mathf.Clamp(Mathf.RoundToInt(radiusPx / 4f), 8, 60);
        Vector3 at = Ground(at2D);
        float radius = radiusPx / PixelsPerMeter;

        // Many blasts landing together (a volatile pack) would each kick up their own
        // floor and wall cubes in one frame. Cosmetic only: past a few per frame, or
        // on top of one already kicked up this frame, the extra puffs are skipped.
        ulong frame = Engine.GetProcessFrames();
        if (frame != _impactFrame)
        {
            _impactFrame = frame;
            _impactsThisFrame.Clear();
        }

        if (_impactsThisFrame.Count >= MaxImpactsPerFrame)
        {
            return;
        }

        foreach (Vector3 other in _impactsThisFrame)
        {
            if (other.DistanceSquaredTo(at) < radius * radius * 0.25f)
            {
                return;
            }
        }

        _impactsThisFrame.Add(at);
        VoxelDebris.Puff(World, at, radius, tint, count);

        // Walls caught in the blast lose a few bricks.
        int chipped = 0;
        int r = Mathf.CeilToInt(radius) + 1;
        Vector2I c = new(Mathf.FloorToInt(at.X), Mathf.FloorToInt(at.Z));
        for (int dx = -r; dx <= r && chipped < 4; dx++)
        {
            for (int dz = -r; dz <= r && chipped < 4; dz++)
            {
                if (_walls.TryGetValue(c + new Vector2I(dx, dz), out Vector3 wall) && wall.DistanceTo(at) <= radius + 0.7f)
                {
                    VoxelDebris.Puff(World, wall + new Vector3(0f, 0.9f, 0f), 0.4f, _wallColor, 10);
                    chipped++;
                }
            }
        }
    }
}
