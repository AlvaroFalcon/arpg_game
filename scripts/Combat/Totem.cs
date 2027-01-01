#nullable enable
using System.Collections.Generic;
using Godot;
using ArpgGame.Skills;
using ArpgGame.Stats;

namespace ArpgGame.Combat;

/// <summary>
/// A placed totem (docs/design/skills.md -> "Totems"): it casts <see cref="Skill"/> — the gem
/// socketed into the totem gem — at the nearest hostile it can see within <see cref="Reach"/>,
/// through its owner's <see cref="SkillUser"/> (so the owner's stats and the socketed gem's
/// tree apply), with the totem gem's own tree (<see cref="Modifiers"/>) on top, as often as
/// that skill's use time and cooldown allow (never faster than <see cref="Interval"/>).
/// Since 2026-11-04 it has life (<see cref="MaxLife"/>): it joins the players' group, so
/// monsters may pick it as a target and their hits, projectiles and bursts reach it; it
/// breaks at 0 life or sinks after <see cref="Lifetime"/>.
/// How it looks: docs/design/skill-art.md. On a co-op guest it is only a picture
/// (<see cref="Cosmetic"/>), told what happens to it by the host (<see cref="Changed"/>).
/// </summary>
public partial class Totem : Area2D
{
    public const string Group = "totems";

    private const string Art = "props/totem";
    private const float RiseSeconds = 0.17f;

    public SkillUser Owner = null!;
    public SkillInstance Skill = null!;
    public IReadOnlyList<CastModifier> Modifiers = System.Array.Empty<CastModifier>();
    public float Lifetime = 8f;
    public float Interval = 0.9f;
    public float Reach = 420f;
    public float DamageEffectiveness = 0.7f;
    public Faction Faction = Faction.Player;
    public float MaxLife = 60f;

    /// <summary>What happens to a totem that others have to see. Sent in co-op as a byte.</summary>
    public enum Change : byte
    {
        Stands,
        Casts,
        Hurt,
        Expired,
        Broken,
    }

    /// <summary>Raised on the machine that runs it, for the co-op host to pass on.</summary>
    public event System.Action<Change>? Changed;

    /// <summary>A co-op guest's picture of the host's totem: casts nothing and nothing can target it.</summary>
    public bool Cosmetic { get; init; }

    /// <summary>Its number in co-op (0: not sent).</summary>
    public ushort NetId;

    /// <summary>Radius of the ring of studs at its foot, in pixels.</summary>
    public const float RingReach = 21f;

    /// <summary>Life left, 0 to 1.</summary>
    public float LifeFraction { get; private set; } = 1f;

    /// <summary>Seconds it had already stood when it was put here (a co-op guest that joins late).</summary>
    public float Age { get; init; }

    /// <summary>Seconds it has stood.</summary>
    public float Standing => _age;

    /// <summary>The totem's life (a child "Health" with its own "Stats"), so every hit that
    /// reaches a player's Health reaches it too.</summary>
    public Health Health { get; private set; } = null!;

    /// <summary>Casts so far (tests).</summary>
    public int Casts { get; private set; }

    /// <summary>Seconds it waited after its last cast (tests).</summary>
    public float LastWait { get; private set; }

    private float _age;
    private float _timer = 0.25f;
    private float _flash;
    private float _hurt;
    private string _shown = "";
    private bool _gone;
    private AnimatedSprite2D _carving = null!;
    private FloorMark? _ring;

    public override void _Ready()
    {
        _age = Age;
        AddToGroup(Group);
        ZIndex = 2;
        CollisionLayer = 0;
        CollisionMask = 0;
        Monitoring = false;

        _carving = World.PropArt.Standing(Art, "rise");
        _carving.Position = new Vector2(0f, 6f);
        AddChild(_carving);
        Vector2 foot = GlobalPosition + FloorMark.Feet;
        _ring = FloorMark.Spawn(GetParent(), FloorMark.Look.Totem, foot, RingReach, FloorMark.Forever, width: Mathf.Max(0.1f, Lifetime - _age));
        SkillArt.TotemRises(this, GlobalPosition);
        if (Cosmetic)
        {
            return;
        }

        // Targetable like a player (monster AI, bursts, auto-aim); code that wants players
        // filters on `is Player`.
        AddToGroup(CombatQuery.PlayerGroup);

        // Enemy projectiles find their targets by physics: the totem sits on the players' layer.
        CollisionLayer = CollisionLayers.PlayerFaction;
        AddChild(new CollisionShape2D { Shape = new CircleShape2D { Radius = 14f }, Position = new Vector2(0f, -14f) });

        var bases = new StatBlock();
        bases.Entries.Add(new StatBlockEntry { Id = StatId.MaxLife, BaseValue = MaxLife });
        bases.Entries.Add(new StatBlockEntry { Id = StatId.LifeRegen, BaseValue = 0f });
        var stats = new ActorStats { Name = "Stats", Faction = Faction, IgnoresResourceCosts = true, Bases = bases };
        AddChild(stats);
        Health = new Health { Name = "Health" };
        AddChild(Health);
        Health.Died += () => Go(Change.Broken);
        Health.Damaged += _ =>
        {
            LifeFraction = stats.Life is { Max: > 0f } life ? Mathf.Clamp(life.Current / life.Max, 0f, 1f) : 1f;
            Show(Change.Hurt);
        };
    }

    /// <summary>What <paramref name="change"/> looks like; the machine that runs it also tells the others.</summary>
    private void Show(Change change)
    {
        switch (change)
        {
            case Change.Casts:
                _flash = 0.25f;
                SkillArt.TotemCasts(this, GlobalPosition);
                break;
            case Change.Hurt:
                _hurt = 1f;
                QueueRedraw();
                break;
        }

        Changed?.Invoke(change);
    }

    /// <summary>A co-op guest: the host's totem has changed.</summary>
    public void NetChange(Change change, float life)
    {
        LifeFraction = Mathf.Clamp(life, 0f, 1f);
        if (change is Change.Expired or Change.Broken)
        {
            Go(change);
        }
        else
        {
            Show(change);
        }
    }

    private void Go(Change how)
    {
        if (_gone)
        {
            return;
        }

        _gone = true;
        SkillArt.TotemGoes(this, GlobalPosition, how == Change.Broken);
        if (how == Change.Expired)
        {
            AnimatedSprite2D sinks = World.PropArt.Standing(Art, "fall");
            GetParent().AddChild(sinks);
            sinks.GlobalPosition = _carving.GlobalPosition;
            sinks.AnimationFinished += sinks.QueueFree;
        }

        Changed?.Invoke(how);
        QueueFree();
    }

    public override void _ExitTree()
    {
        if (IsInstanceValid(_ring))
        {
            _ring!.Leave();
        }
    }

    public void Expire()
    {
        _age = Mathf.Max(_age, Lifetime);
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _age += dt;
        _flash -= dt;
        _hurt = Mathf.Max(0f, _hurt - dt * 5f);
        float bright = 1f + _hurt * 0.8f;
        _carving.Modulate = new Color(bright, bright, bright);
        string animation = _flash > 0f ? "cast" : "idle";
        if (_shown != animation && _age - Age > RiseSeconds)
        {
            _shown = animation;
            _carving.Play(animation);
        }

        if (Cosmetic)
        {
            // The host says when it goes; this is for when its word is lost.
            if (_age >= Lifetime + 2f)
            {
                Go(Change.Expired);
            }

            return;
        }

        if (_age >= Lifetime || Health.IsDead || !IsInstanceValid(Owner) || Owner.GetParent() is not Node2D caster || (caster.GetNodeOrNull<Health>("Health")?.IsDead ?? false))
        {
            Go(Change.Expired);
            return;
        }

        _timer -= dt;
        if (_timer > 0f)
        {
            return;
        }

        if (CombatQuery.NearestHostile(GetTree(), GlobalPosition, Faction, Reach, requireSight: true) is not { } target)
        {
            _timer = 0.2f;
            return;
        }

        Vector2 aim = GlobalPosition.DirectionTo(target.GlobalPosition);
        float wait = Owner.CastFrom(Skill, this, aim == Vector2.Zero ? Vector2.Right : aim, target.GlobalPosition, Modifiers, DamageEffectiveness);
        _timer = Mathf.Max(Interval, wait);
        LastWait = _timer;
        Casts++;
        Show(Change.Casts);
    }

    /// <summary>Its life, over its feathers, once it has been hit: a bar like a monster's (<see cref="Enemies.RarityPlate"/>).</summary>
    public override void _Draw()
    {
        if (LifeFraction < 0.999f)
        {
            const float width = 28f, top = -60f;
            UI.Ink.Rect(GetCanvasItem(), new Rect2(-width / 2f - 2f, top - 2f, width + 4f, 8f), UI.Ink.Black);
            UI.Ink.Px(GetCanvasItem(), -width / 2f, top, UI.Ink.Snap(width * LifeFraction), 4f, UI.Ink.RedLit.Base);
        }
    }
}
