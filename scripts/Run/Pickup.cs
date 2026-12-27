#nullable enable
using System.Collections.Generic;
using Godot;
using ArpgGame.Stats;

namespace ArpgGame.Run;

public enum PickupKind
{
    Experience,
    Life,
    Gold,

    /// <summary>A Mirror Shard; <see cref="Pickup.Value"/> is its tier.</summary>
    Shard,

    /// <summary>A skill or support gem; see <see cref="Pickup.GemId"/>.</summary>
    Gem,

    /// <summary>A crafting orb; see <see cref="Pickup.CurrencyKey"/>.</summary>
    Currency,

    /// <summary>Survival Rift: the Cataclysm — kills every non-boss enemy on screen.</summary>
    Nuke,

    /// <summary>Survival Rift: the Lodestone — pulls in every experience gem and
    /// gold coin on the map, however far.</summary>
    Magnet,

    /// <summary>A Mirror Jewel (realities: bosses), socketed in the Mirror's jewel tree.</summary>
    Jewel,

    /// <summary>Survival Rift: a chest (docs/design/survival-roadmap.md -> M2); <see cref="Pickup.Value"/>
    /// is its size (1, 3, 5). Opened by touch; <see cref="Pickup.CurrencyKey"/> carries what it gave
    /// (the host fills it on opening, so a co-op client's "collected" record says what to apply).</summary>
    Chest,
}

/// <summary>Whoever runs the current activity (survival run, reality) and
/// knows what a collected pickup does.</summary>
public interface IPickupHandler
{
    void OnPickup(Pickup pickup, Player player);
}

/// <summary>
/// Something on the floor the player collects by walking near it — docs/design/run.md
/// -> "Pickups". Within the player's <see cref="StatId.PickupRadius"/> it is
/// pulled in (accelerating, so a big radius feels like a vacuum rather than a
/// slow drift) and collected on contact. Experience gems change sprite with
/// value; gold and life orbs are rarer drops.
///
/// Deliberately not an Area2D: a few hundred gems doing one distance check each
/// is cheaper and simpler than a few hundred physics bodies.
/// </summary>
public partial class Pickup : Node2D
{
    private const float CollectDistance = 18f;

    public PickupKind Kind;
    public float Value;
    public string GemId = "";
    public bool GemSupport;

    /// <summary>For <see cref="PickupKind.Currency"/>: the <see cref="Items.CraftingCurrency"/> id.</summary>
    public string CurrencyKey = "";

    public const string HandlerGroup = "pickup_handler";

    // --- co-op (docs/design/multiplayer.md -> "Loot") -------------------------------

    /// <summary>
    /// Instanced loot: the only player who can attract and collect this drop.
    /// Null = the local player (single-player, and every drop that predates co-op).
    /// On the host, drops owned by a remote player are invisible but still
    /// simulated there; that player's client shows its own cosmetic copy.
    /// </summary>
    public Player? OwnerPlayer;

    /// <summary>Co-op client: a copy of a drop the host owns. It flies to the
    /// local player like the real one but never applies anything; the host's
    /// "collected" event removes it.</summary>
    public bool Cosmetic;

    /// <summary>Co-op: the host's id for this drop (0 = not networked).</summary>
    public uint NetId;

    private float _cosmeticLinger = -1f;

    private static readonly Dictionary<string, SpriteFrames?> Loaded = new();

    /// <summary>The art of a pickup (assets/sprites/pickups, built by tools/art/sculpt/figures/effects.py).</summary>
    private static SpriteFrames? Load(string name)
    {
        if (!Loaded.TryGetValue(name, out SpriteFrames? frames))
        {
            string path = $"res://assets/sprites/pickups/{name}.tres";
            frames = ResourceLoader.Exists(path) ? GD.Load<SpriteFrames>(path) : null;
            Loaded[name] = frames;
        }

        return frames;
    }

    private AnimatedSprite2D _sprite = null!;
    private bool _attracted;
    private float _pullSpeed;
    private float _bob = GD.Randf() * Mathf.Tau;

    public static Pickup Spawn(Node parent, PickupKind kind, float value, Vector2 position)
    {
        var pickup = new Pickup { Kind = kind, Value = value, ZIndex = -1 };
        parent.AddChild(pickup);
        pickup.GlobalPosition = position;
        return pickup;
    }

    public override void _Ready()
    {
        AddToGroup(RunState.PickupGroup);
        TextureFilter = TextureFilterEnum.Nearest;
        _sprite = new AnimatedSprite2D { TextureFilter = TextureFilterEnum.Nearest };
        AddChild(_sprite);
        RefreshVisual();
    }

    /// <summary>Merges another gem's value into this one (gem cap, see RunState).</summary>
    public void Absorb(float value)
    {
        Value += value;
        RefreshVisual();
    }

    private void RefreshVisual()
    {
        string? art = Kind switch
        {
            PickupKind.Life => "life_orb",
            PickupKind.Gold => "gold",
            PickupKind.Gem => GemSupport ? "gem_support" : "gem_skill",
            PickupKind.Currency => null, // its own icon, drawn below
            PickupKind.Nuke => "nuke",
            PickupKind.Magnet => "magnet",
            PickupKind.Jewel => "jewel",
            PickupKind.Chest => Value >= 5f ? "chest_gold" : Value >= 3f ? "chest_silver" : "chest_bronze",
            PickupKind.Shard => World.RealityTiers.ShardSprite(Mathf.RoundToInt(Value)),
            _ => Value >= 20f ? "xp_large" : Value >= 4f ? "xp_medium" : "xp_small",
        };
        SpriteFrames? frames = art is null ? null : Load(art);
        _sprite.SpriteFrames = frames;
        _sprite.Visible = frames is not null;
        if (frames is not null)
        {
            _sprite.Play();
        }

        QueueRedraw();
    }

    public override void _Draw()
    {
        if (Kind is PickupKind.Shard or PickupKind.Gem)
        {
            // A light beam so rare drops are seen from across a room.
            Color beam = Kind == PickupKind.Shard
                ? World.RealityTiers.ShardColor(Mathf.RoundToInt(Value))
                : GemSupport ? new Color(0.4f, 1f, 0.5f) : new Color(1f, 0.55f, 0.3f);
            DrawRect(new Rect2(-3f, -90f, 6f, 90f), beam with { A = 0.18f });
            DrawRect(new Rect2(-1f, -90f, 2f, 90f), beam with { A = 0.35f });
        }

        switch (Kind)
        {
            case PickupKind.Nuke:
                DrawHalo(new Color(1f, 0.32f, 0.2f));
                break;
            case PickupKind.Magnet:
                DrawHalo(new Color(0.45f, 0.75f, 1f));
                break;
            case PickupKind.Chest:
                Color metal = Value >= 5f ? new Color(1f, 0.78f, 0.25f) : Value >= 3f ? new Color(0.78f, 0.84f, 0.92f) : new Color(0.78f, 0.5f, 0.28f);
                DrawHalo(metal, 21f);
                break;
            case PickupKind.Jewel:
                Color b = Color.FromHsv(Mathf.PosMod(_bob * 0.05f, 1f), 0.45f, 1f);
                DrawRect(new Rect2(-3f, -100f, 6f, 100f), b with { A = 0.2f });
                DrawRect(new Rect2(-1f, -100f, 2f, 100f), new Color(0.9f, 0.7f, 1f, 0.45f));
                DrawCircle(new Vector2(0f, 9f), 8f, new Color(0f, 0f, 0f, 0.3f));
                break;
            case PickupKind.Currency:
                if (Items.DropTables.OrbChance(CurrencyKey) < 0.1f)
                {
                    // Rarer orbs get a beam like shards and gems do.
                    Color c = Items.Crafting.Find(CurrencyKey)?.Color ?? Colors.White;
                    DrawRect(new Rect2(-2f, -70f, 4f, 70f), c with { A = 0.2f });
                }

                DrawCircle(new Vector2(0f, 6f), 7f, new Color(0f, 0f, 0f, 0.3f));
                if ((Items.ItemArt.CurrencyOnGround(CurrencyKey) ?? Items.ItemArt.ForCurrency(CurrencyKey)) is { } art)
                {
                    DrawTexture(art, new Vector2(-art.GetWidth() / 2, 8 - art.GetHeight()));
                }

                break;
        }
    }

    /// <summary>What marks the Rift's finds (power-ups, chests) from across the room: a beam and a ring that pulses (see _Process).</summary>
    private void DrawHalo(Color c, float radius = 16f)
    {
        float pulse = 0.5f + 0.5f * Mathf.Sin(_bob * 2f);
        DrawRect(new Rect2(-3f, -104f, 6f, 104f), c with { A = 0.16f });
        DrawRect(new Rect2(-1f, -104f, 2f, 104f), c with { A = 0.4f });
        DrawCircle(new Vector2(0f, 10f), radius * 0.6f, new Color(0f, 0f, 0f, 0.3f));
        DrawArc(Vector2.Zero, radius + pulse * 3f, 0f, Mathf.Tau, 28, c with { A = 0.35f + pulse * 0.3f }, 2f, true);
    }

    /// <summary>A Mirror Jewel in the UI (the jewel tree, quest rewards), the same drawing as on the ground;
    /// <paramref name="scale"/> 1 is its size there.</summary>
    public static void DrawJewel(CanvasItem c, Vector2 at, float scale)
    {
        if (Load("jewel")?.GetFrameTexture("default", 0) is { } art)
        {
            Vector2 size = art.GetSize() * scale;
            c.DrawTextureRect(art, new Rect2(at - size / 2f, size), false);
        }
    }

    public override void _Process(double delta)
    {
        if (Kind is PickupKind.Nuke or PickupKind.Magnet or PickupKind.Jewel or PickupKind.Chest)
        {
            QueueRedraw();
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        if (_cosmeticLinger >= 0f)
        {
            // Reached the player on a client: hidden, waiting for the host's word
            // (freed anyway if it never comes).
            _cosmeticLinger += dt;
            if (_cosmeticLinger > 3f)
            {
                QueueFree();
            }

            return;
        }

        Player? player = OwnerPlayer is { } owner && IsInstanceValid(owner) ? owner : Combat.CombatQuery.LocalPlayer(GetTree());
        if (player is null || player.Health is { IsDead: true })
        {
            return;
        }

        float distance = GlobalPosition.DistanceTo(player.GlobalPosition);
        // A refill orb stays on the ground while the flasks are full (items.md ->
        // "An orb is not consumed when the flask is already full").
        if (Kind == PickupKind.Life && Items.Flasks.Of(player) is { AllFull: true })
        {
            _attracted = false;
        }

        if (!_attracted && Kind == PickupKind.Chest)
        {
            // Opened by walking over it, never pulled in by the pickup radius.
            _bob += dt * 3f;
            if (distance <= ChestRules.OpenDistance)
            {
                Collect(player);
            }

            return;
        }

        if (!_attracted)
        {
            _bob += dt * 3f;
            _sprite.Position = new Vector2(0f, Mathf.Sin(_bob) * 2f);
            if (distance <= player.Stats.Get(StatId.PickupRadius).Value)
            {
                _attracted = true;
                _pullSpeed = 120f;
            }

            return;
        }

        _pullSpeed += 1400f * dt;
        GlobalPosition = GlobalPosition.MoveToward(player.GlobalPosition, _pullSpeed * dt);
        if (GlobalPosition.DistanceTo(player.GlobalPosition) <= CollectDistance)
        {
            Collect(player);
        }
    }

    /// <summary>Pulls this pickup in regardless of radius (vacuum effects, run end).</summary>
    public void Attract() => _attracted = true;

    private void Collect(Player player)
    {
        if (Cosmetic)
        {
            Visible = false;
            _cosmeticLinger = 0f;
            return;
        }

        if (GetTree().GetFirstNodeInGroup(HandlerGroup) is IPickupHandler handler)
        {
            handler.OnPickup(this, player);
        }

        QueueFree();
    }
}
