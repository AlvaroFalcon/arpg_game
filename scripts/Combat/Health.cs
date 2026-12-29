#nullable enable
using System.Collections.Generic;
using Godot;
using ArpgGame.Stats;

namespace ArpgGame.Combat;

/// <summary>
/// The damage receiver. Takes a <see cref="DamagePayload"/>, resolves crit and
/// mitigation, mutates the owning actor's <see cref="ActorStats.Life"/> pool, and
/// fires <see cref="Died"/> at zero. No AI, no movement, no retaliation — that
/// belongs to whatever is attached to the entity this component lives on, not to
/// this component.
///
/// Expects a sibling "Stats" node (an <see cref="ActorStats"/>) on the same parent,
/// mirroring the convention used by <see cref="Skills.SkillUser"/>. Life itself
/// lives on ActorStats (not duplicated here) so cost-resolution code and the
/// damage receiver share one source of truth for an actor's life pool.
///
/// docs/design/stats.md's second pass -> "Mitigation" names this class ("Applied
/// in Health.TakeDamage, which is the right owner: the target knows its own
/// defences") as the owner of armour/resistance mitigation, so crit is resolved
/// here too rather than at the source: both need to run "once per landed hit,"
/// and <see cref="TakeDamage"/> is called exactly once per hit already (a
/// piercing/forking projectile calls it once per target, guarded by its own
/// already-hit set).
/// </summary>
[GlobalClass]
public partial class Health : Node
{
    [Signal]
    public delegate void DiedEventHandler();

    [Signal]
    public delegate void DamagedEventHandler(float amount);

    /// <summary>
    /// docs/design/stats.md's third pass -> "Adding a damage type": the per-type
    /// switch that used to live inline in <see cref="TakeDamage"/> is now a table
    /// — <c>DamageType -&gt; (resistStatId, penetrationStatId)</c> — so a fourth
    /// element costs one <see cref="DamageType"/> entry, two <see cref="StatId"/>s,
    /// one row here, and one affix `.tres`, not a new switch arm to hand-write.
    /// <see cref="DamageType.Physical"/> is deliberately absent: it mitigates
    /// through <see cref="ActorStats.Armour"/>, not a resistance/penetration pair,
    /// so <see cref="TakeDamage"/> branches on it before ever consulting this table.
    /// </summary>
    private static readonly Dictionary<DamageType, (StatId Resistance, StatId Penetration)> ElementalMitigationStats = new()
    {
        { DamageType.Fire, (StatId.FireResistance, StatId.FirePenetration) },
        { DamageType.Cold, (StatId.ColdResistance, StatId.ColdPenetration) },
        { DamageType.Lightning, (StatId.LightningResistance, StatId.LightningPenetration) },
    };

    private ActorStats _stats = null!;

    /// <summary>Own RNG rather than a shared static one, matching
    /// <see cref="Items.DropSpawner"/>'s existing convention — every entity that
    /// rolls its own randomness owns its own generator.</summary>
    private readonly RandomNumberGenerator _critRng = new();

    public bool IsDead { get; private set; }

    /// <summary>
    /// docs/design/dodge.md -> "Invulnerability": seconds of remaining
    /// immunity. While above zero, <see cref="TakeDamage"/> ignores hits
    /// entirely — no damage, no ailments, no thorns. A timer rather than a bool
    /// so overlapping grants (a dodge during a post-hit grace window) simply
    /// take the longer of the two instead of one clearing the other.
    /// </summary>
    public float InvulnerableTime { get; private set; }

    public bool IsInvulnerable => InvulnerableTime > 0f || IgnoreDamage || Warded;

    /// <summary>Co-op: the player is choosing a level-up card (docs/design/multiplayer.md
    /// -> "Level-ups"). Ignores hits like <see cref="IgnoreDamage"/>, but is its own
    /// flag so it never clears a test's or a tool's immunity.</summary>
    public bool Warded { get; set; }

    /// <summary>
    /// Co-op client only: the host owns every life total, so a replica's life
    /// and death are written here from snapshots instead of from hits
    /// (docs/design/multiplayer.md -> "Replication"). No signals are raised.
    /// </summary>
    public void SetNetState(float current, bool dead, float max = 0f)
    {
        if (_stats?.Life is { } life)
        {
            // The host's maximum when it sends one (players): never clamp to a stale local ceiling.
            if (max > 0f && float.IsFinite(max))
            {
                life.NetMax = max;
            }

            life.Current = Mathf.Clamp(current, 0f, life.Max);
        }

        IsDead = dead;
    }

    /// <summary>Capture tools and tests only: every hit is ignored, with none of
    /// the visual flicker real invulnerability shows.</summary>
    public bool IgnoreDamage { get; set; }

    /// <summary>Extra multiplier on fire damage taken (oil: docs/design/skills.md -> "Oil").
    /// Set by <see cref="Ailments"/>; 1 = none.</summary>
    public float FireDamageTakenMultiplier { get; set; } = 1f;

    public void GrantInvulnerability(float seconds) => InvulnerableTime = Mathf.Max(InvulnerableTime, seconds);

    /// <summary>
    /// Fired after a hit has been fully resolved and applied, with the
    /// post-mitigation amount. A plain C# event rather than a Godot signal
    /// because the payload is a C# class; consumed by
    /// <see cref="Ailments"/> and on-hit feedback (flash, damage numbers).
    /// </summary>
    public event System.Action<DamagePayload, float>? HitResolved;

    /// <summary>
    /// Every resolved hit on any actor, globally — for attacker-side reactions
    /// that must work whatever delivered the hit (projectile, area, orbit, melee):
    /// class resources, leech, ascendancy triggers (docs/design/classes.md).
    /// Subscribers must unsubscribe when they leave the tree.
    /// </summary>
    public static event System.Action<Health, DamagePayload, float>? AnyHitResolved;

    /// <summary>
    /// Presentation only (damage numbers, docs/design/menus.md -> "Damage numbers"):
    /// raised after every gameplay listener of <see cref="HitResolved"/> and
    /// <see cref="AnyHitResolved"/> has run, so what the hit applied (an ignite, a
    /// chill — <see cref="Ailments.LastHitApplied"/>) is already known.
    /// </summary>
    public event System.Action<DamagePayload, float>? HitPresented;

    /// <summary>The hit being resolved while <see cref="Damaged"/> is raised, null for
    /// already-resolved damage (an ignite tick, an explosion). Lets a
    /// <see cref="Damaged"/> handler tell the two apart.</summary>
    public DamagePayload? ResolvingHit { get; private set; }

    /// <summary>A hit that invulnerability (a dodge) or a hook (block, evasion) negated.</summary>
    public static event System.Action<Health, DamagePayload, bool>? AnyHitNegated;

    /// <summary>Who landed the killing blow (or the last hit), for on-kill
    /// effects such as Life on Kill. Null when the hit had no attribution.</summary>
    public Node2D? LastHitSource { get; private set; }

    // --- energy shield (docs/design/progression.md -> "Energy Shield") ---------------

    /// <summary>Seconds without taking damage before energy shield starts to recharge.</summary>
    public const float ShieldRechargeDelay = 2f;

    /// <summary>Recharge speed once it starts: this share of the maximum per second.</summary>
    public const float ShieldRechargePerSecond = 0.5f;

    /// <summary>Current energy shield: hits take it before Life (only hits, not
    /// ignites or other already-resolved damage). Starts full.</summary>
    public float EnergyShield { get; private set; }

    public float MaxEnergyShield => _shieldStat is null ? 0f : Mathf.Max(0f, _shieldStat.Value);

    private float _shieldDelay;
    private float _lastMaxShield;
    private Stat? _shieldStat;

    public override void _PhysicsProcess(double delta) => Tick(delta);

    /// <summary>One physics step of this component. A monster drives it from its own
    /// <c>_PhysicsProcess</c> (its Health has physics processing turned off): one engine callback
    /// per monster instead of four (docs/design/performance.md -> "Frame budget pass", I5).</summary>
    public void Tick(double delta)
    {
        float dt = (float)delta;
        if (InvulnerableTime > 0f)
        {
            InvulnerableTime -= dt;
        }

        float maxShield = MaxEnergyShield;
        if (maxShield <= 0f && EnergyShield <= 0f)
        {
            _lastMaxShield = 0f;
            return;
        }

        // New shield (a card, a keystone) arrives charged: the increase is added at once.
        if (maxShield > _lastMaxShield)
        {
            EnergyShield += maxShield - _lastMaxShield;
        }

        _lastMaxShield = maxShield;

        if (_shieldDelay > 0f)
        {
            _shieldDelay -= dt;
        }
        else if (!IsDead)
        {
            EnergyShield = Mathf.Min(maxShield, EnergyShield + maxShield * ShieldRechargePerSecond * dt);
        }

        EnergyShield = Mathf.Min(EnergyShield, maxShield);
    }

    /// <summary>
    /// Damage that has already been resolved elsewhere — an ignite tick, a
    /// keystone explosion — and must not roll crit or mitigation a second time.
    /// Still respects invulnerability and death, and still counts as a hit for
    /// <see cref="Damaged"/>/<see cref="Died"/>.
    /// </summary>
    public void ApplyResolvedDamage(float amount, Node2D? source, string label = "Other")
    {
        // A co-op client never resolves damage: the host does (Net.NetMode).
        if (Net.NetMode.ClientSide || IsDead || IsInvulnerable || amount <= 0f || _stats.Life is not { } life)
        {
            return;
        }

        if (source is not null && IsInstanceValid(source))
        {
            LastHitSource = source;
        }

        life.Current = Mathf.Max(0f, life.Current - amount);
        EmitSignal(SignalName.Damaged, amount);
        AnyResolvedDamage?.Invoke(this, amount, source, label);
        if (life.Current <= 0f)
        {
            IsDead = true;
            EmitSignal(SignalName.Died);
        }
    }

    /// <summary>
    /// Dies on the spot without taking damage: an imp spent by its own blast, the Rift's arena
    /// clear, a Cataclysm. Raises only <see cref="Died"/>, so no damage number is drawn and no
    /// DPS meter counts it, unlike a huge <see cref="ApplyResolvedDamage"/>. Ignored in the same
    /// cases as that one. <paramref name="source"/> gets the credit for the kill, if any.
    /// </summary>
    public void Kill(Node2D? source = null)
    {
        if (Net.NetMode.ClientSide || IsDead || IsInvulnerable || _stats.Life is not { } life)
        {
            return;
        }

        if (source is not null && IsInstanceValid(source))
        {
            LastHitSource = source;
        }

        life.Current = 0f;
        IsDead = true;
        EmitSignal(SignalName.Died);
    }

    /// <summary>Every <see cref="ApplyResolvedDamage"/> (damage over time, detonations), with who
    /// dealt it and what it was ("Bleed", "Ignite"...): the playground's DPS meter listens.</summary>
    public static event System.Action<Health, float, Node2D?, string>? AnyResolvedDamage;

    /// <summary>Brings a dead actor back at full life (a reality's portal respawn).</summary>
    public void Revive()
    {
        IsDead = false;
        if (_stats.Life is { } life)
        {
            life.Current = life.Max;
        }
    }

    /// <summary>Co-op revive: back on their feet with part of their life.</summary>
    public void Revive(float lifeFraction)
    {
        Revive();
        if (_stats.Life is { } life)
        {
            life.Current = life.Max * Mathf.Clamp(lifeFraction, 0.01f, 1f);
        }
    }

    /// <summary>Restores life, clamped to Max. Never revives the dead.</summary>
    public void Heal(float amount)
    {
        if (IsDead || amount <= 0f || _stats.Life is not { } life)
        {
            return;
        }

        life.Current = Mathf.Min(life.Max, life.Current + amount);
    }

    public Faction Faction => _stats.Faction;

    public override void _Ready()
    {
        _stats = GetParent().GetNode<ActorStats>("Stats");
        _shieldStat = _stats.Get(StatId.EnergyShield);
        _critRng.Randomize();
    }

    public void TakeDamage(DamagePayload payload)
    {
        // A co-op client never resolves damage: the host does (Net.NetMode).
        if (IsDead || Net.NetMode.ClientSide)
        {
            return;
        }

        // Defense in depth: collision layers already keep same-faction hits from
        // ever reaching here in the normal case, but this check is what makes
        // correctness independent of getting the physics layers exactly right.
        if (payload.SourceFaction == _stats.Faction)
        {
            return;
        }

        if (IsInvulnerable)
        {
            AnyHitNegated?.Invoke(this, payload, true);
            return;
        }

        float hookMultiplier = DamageHooks.Multiplier(this, payload);
        if (hookMultiplier <= 0f)
        {
            AnyHitNegated?.Invoke(this, payload, false);
            return;
        }

        // The attacker's stats, if it still has any (SourceActor is null for the
        // "no attribution" hits some test/tool code deals, and a dead attacker's
        // node may already be gone) — Crit and Penetration are the *attacker's*
        // numbers, not the target's, so they're read off here rather than _stats.
        ActorStats? sourceStats = payload.SourceActor is not null && IsInstanceValid(payload.SourceActor)
            ? payload.SourceActor.GetNodeOrNull<ActorStats>("Stats")
            : null;

        bool isCrit = sourceStats is not null && _critRng.Randf() < sourceStats.CritChance.Value;
        payload.IsCrit = isCrit;
        float critMultiplier = isCrit ? sourceStats!.CritMultiplier.Value : 1f;

        float totalTaken = 0f;
        foreach ((DamageType type, float amount) in payload.Components)
        {
            // Crit is rolled once per hit and applied *before* mitigation — see
            // docs/design/stats.md -> "Critical strikes": this is what makes
            // armour meaningfully worse against crits.
            float afterCrit = amount * critMultiplier;

            if (type == DamageType.Physical)
            {
                totalTaken += DamageMitigation.MitigatePhysical(afterCrit, _stats.Armour.Value)
                    * Mathf.Max(0f, _stats.Get(StatId.PhysicalDamageTaken).Value);
                continue;
            }

            // Shadow and Holy: no resistance or armour applies (docs/design/classes.md).
            if (!ElementalMitigationStats.ContainsKey(type))
            {
                totalTaken += afterCrit;
                continue;
            }

            // Table lookup rather than a hand-written switch arm per element —
            // see ElementalMitigationStats' doc comment.
            (StatId resistId, StatId penetrationId) = ElementalMitigationStats[type];
            float resistance = _stats.Get(resistId).Value;
            float penetration = sourceStats?.Get(penetrationId).Value ?? 0f;
            totalTaken += DamageMitigation.MitigateElemental(afterCrit, resistance, penetration)
                * Mathf.Max(0f, _stats.Get(StatId.ElementalDamageTaken).Value)
                * (type == DamageType.Fire ? FireDamageTakenMultiplier : 1f);
        }

        // docs/design/progression.md -> "Run stats": a single base-1.0
        // multiplier for "less/more damage taken" (keystones, shock), applied
        // after mitigation so it scales what actually lands.
        totalTaken *= Mathf.Max(0f, _stats.Get(StatId.DamageTaken).Value) * hookMultiplier;

        if (payload.SourceActor is not null && IsInstanceValid(payload.SourceActor))
        {
            LastHitSource = payload.SourceActor;
        }

        if (EnergyShield > 0f && totalTaken > 0f)
        {
            float absorbed = Mathf.Min(EnergyShield, totalTaken);
            EnergyShield -= absorbed;
            totalTaken -= absorbed;
        }

        if (MaxEnergyShield > 0f)
        {
            _shieldDelay = ShieldRechargeDelay;
        }

        ResourcePool life = _stats.Life!;
        float lifeBefore = life.Current;
        life.Current = Mathf.Max(0f, life.Current - totalTaken);
        ResolvingHit = payload;
        EmitSignal(SignalName.Damaged, totalTaken);
        HitResolved?.Invoke(payload, totalTaken);
        AnyHitResolved?.Invoke(this, payload, totalTaken);
        ResolvingHit = null;
        HitPresented?.Invoke(payload, totalTaken);
        ApplyLeech(payload, Mathf.Min(totalTaken, lifeBefore), sourceStats);

        if (life.Current <= 0f)
        {
            IsDead = true;
            EmitSignal(SignalName.Died);
        }

        ReflectThorns(payload);
    }

    /// <summary>Fraction of max life per second the leech may restore (exploit cap).</summary>
    public const float LeechCapPerSecond = 0.1f;

    private float _leechWindowStart;
    private float _leechedInWindow;

    /// <summary>
    /// <see cref="StatId.LifeLeech"/> (percent): the attacker recovers that share of the damage
    /// the target actually lost. Capped at 10% of max life per second so burst/AoE
    /// stacking cannot make the player immortal. Not for thorns reflections.
    /// </summary>
    private void ApplyLeech(DamagePayload payload, float dealt, ActorStats? sourceStats)
    {
        if (dealt <= 0f || payload.IsThornsReflection || sourceStats is null || payload.SourceActor is null)
        {
            return;
        }

        float leechPercent = sourceStats.Get(StatId.LifeLeech).Value;
        if (leechPercent <= 0f)
        {
            return;
        }

        Health? sourceHealth = payload.SourceActor.GetNodeOrNull<Health>("Health");
        sourceHealth?.GrantLeech(dealt * leechPercent / 100f);
    }

    private void GrantLeech(float amount)
    {
        if (IsDead || _stats.Life is not { } life)
        {
            return;
        }

        float now = Time.GetTicksMsec() / 1000f;
        if (now - _leechWindowStart >= 1f)
        {
            _leechWindowStart = now;
            _leechedInWindow = 0f;
        }

        float room = Mathf.Max(0f, life.Max * LeechCapPerSecond - _leechedInWindow);
        float granted = Mathf.Min(amount, room);
        _leechedInWindow += granted;
        Heal(granted);
    }

    /// <summary>
    /// docs/design/affixes.md -> "Thorns needs a recursion guard": returns
    /// <see cref="ActorStats.ThornsDamage"/> to the attacker as a fresh Physical
    /// hit, stamped <see cref="DamagePayload.IsThornsReflection"/> so the
    /// attacker's own <see cref="TakeDamage"/> call skips this step entirely —
    /// <b>the guard is the early-return at the top of this method</b>, checked
    /// before anything else runs. Without it, two Thorns-carrying entities
    /// trading hits would reflect into each other forever and hang the game.
    /// </summary>
    private void ReflectThorns(DamagePayload payload)
    {
        if (payload.IsThornsReflection)
        {
            return;
        }

        float thorns = _stats.ThornsDamage.Value;
        if (thorns <= 0f || payload.SourceActor is null || !IsInstanceValid(payload.SourceActor))
        {
            return;
        }

        Health? attackerHealth = payload.SourceActor.GetNodeOrNull<Health>("Health");
        if (attackerHealth is null || attackerHealth.IsDead)
        {
            return;
        }

        var reflected = new DamagePayload(
            thorns,
            DamageType.Physical,
            GetParent<Node2D>(),
            _stats.Faction,
            SkillTags.None,
            DamageDeliveryKind.Hit,
            isThornsReflection: true);

        attackerHealth.TakeDamage(reflected);
    }
}
