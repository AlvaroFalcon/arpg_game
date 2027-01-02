#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using ArpgGame.Combat;
using ArpgGame.Progression;
using ArpgGame.Skills;
using ArpgGame.Stats;

namespace ArpgGame.Tests;

/// <summary>
/// The skill kit of 2026-11-01 (docs/design/skills.md -> "Auras, totems and stacks"), cast
/// for real through <see cref="SkillUser"/> at target dummies: R and T are skill buttons and
/// Space takes a movement skill; bleed and ignite stack (99, each with its own timer); Douse
/// oils, Combust and Exsanguinate cash the stacks in; the seven auras grant their passive
/// while equipped and their active on use (Immolation toggles and drains); Titan stops
/// knockback; a totem casts the skill socketed into it; Blink and Leap Slam move the
/// player; and the owner's sheet changes (Fireball, Frost Nova, Curse of the World). Run:
///   ./scripts/run_headless.sh res://scenes/tests/SkillKitTest.tscn --quit-after 6000
/// </summary>
public partial class SkillKitTest : Node2D
{
    private bool _failed;
    private Player _player = null!;
    private SkillUser _skills = null!;
    private readonly List<string> _lines = new();

    public override void _Ready()
    {
        _player = GetNode<Player>("Player");
        _skills = _player.GetNode<SkillUser>("SkillUser");
        _ = Run();
    }

    private void Check(string name, bool ok, string detail)
    {
        _failed |= !ok;
        string line = $"[SKILLKIT] {name}: {(ok ? "PASS" : "FAIL")} — {detail}";
        _lines.Add(line);
        GD.Print(line);
    }

    private async Task Seconds(float s) => await ToSignal(GetTree().CreateTimer(s, processInPhysics: true), SceneTreeTimer.SignalName.Timeout);

    private readonly Dictionary<ulong, float> _taken = new();

    /// <summary>A dummy that counts the damage it takes, with ailments (dummies have none by default).</summary>
    private Node2D Dummy(Vector2 at, bool immortal = true)
    {
        var dummy = GD.Load<PackedScene>("res://scenes/combat/TargetDummy.tscn").Instantiate<TargetDummy>();
        dummy.Immortal = immortal;
        AddChild(dummy);
        dummy.GlobalPosition = at;
        dummy.AddChild(new Ailments { Name = "Ailments" });
        ulong id = dummy.GetInstanceId();
        _taken[id] = 0f;
        dummy.GetNode<Health>("Health").Damaged += amount => _taken[id] += amount;
        return dummy;
    }

    private float Missing(Node2D n) => _taken.TryGetValue(n.GetInstanceId(), out float t) ? t : 0f;

    private static Ailments Ail(Node2D n) => n.GetNode<Ailments>("Ailments");

    private SkillInstance Equip(string id, SkillSlotId slot = SkillSlotId.Slot1)
    {
        var instance = new SkillInstance(UpgradeCatalog.FindSkill(id)!.Definition);
        _skills.EquipSkill(slot, instance);
        return instance;
    }

    private void Ready(SkillInstance i)
    {
        i.UseTimeRemaining = 0f;
        i.ChargesAvailable = i.MaxCharges;
        i.RechargeTimer = 0f;
        if (_player.Stats.Mana is { } mana)
        {
            mana.Current = mana.Max;
        }
    }

    private async Task Run()
    {
        await Seconds(0.2f);
        _player.Stats.Get(StatId.MaxMana).AddModifier(new StatModifier(ModifierType.Flat, 2000f, "test"));
        _player.Stats.Get(StatId.MaxLife).AddModifier(new StatModifier(ModifierType.Flat, 900f, "test"));

        SheetChecks();
        PathChecks();
        SlotChecks();
        await StackChecks();
        await AfflictionChecks();
        await AuraChecks();
        await ImmolationChecks();
        await TitanChecks();
        await TotemChecks();
        await MovementChecks();
        await VolleyChecks();
        await PictureChecks();

        string verdict = _failed ? "[SKILLKIT] === RESULT: FAIL ===" : "[SKILLKIT] === RESULT: PASS ===";
        _lines.Add(verdict);
        GD.Print(verdict);
        DirAccess.MakeDirRecursiveAbsolute("user://test_results");
        using (var f = FileAccess.Open("user://test_results/SkillKitTest.txt", FileAccess.ModeFlags.Write))
        {
            f?.StoreString(string.Join("\n", _lines) + "\n");
        }

        GetTree().Quit();
    }

    /// <summary>What a ground skill draws on the floor is as big as what it hits (docs/design/skill-art.md).</summary>
    private async Task PictureChecks()
    {
        var marks = new Dictionary<FloorMark.Look, float>();
        float hits = 0f;
        void Seen(Node n)
        {
            switch (n)
            {
                case FloorMark m:
                    marks[m.Shape] = m.Reach;
                    break;
                case AreaBurst b:
                    hits = b.Radius;
                    break;
                case LineStrike l:
                    hits = l.Length;
                    break;
            }
        }

        ChildEnteredTree += Seen;
        foreach ((string id, FloorMark.Look[] looks) in new[]
        {
            ("frost_nova", new[] { FloorMark.Look.Frost }), ("meteor", new[] { FloorMark.Look.Falling, FloorMark.Look.Burnt }),
            ("sunder", new[] { FloorMark.Look.SplitGround }), ("ground_slam", new[] { FloorMark.Look.BrokenGround }),
            ("douse", new[] { FloorMark.Look.Oil }), ("combust", new[] { FloorMark.Look.FireWave }), ("exsanguinate", new[] { FloorMark.Look.Blood }),
            ("curse_elements", new[] { FloorMark.Look.Elements }), ("curse_time", new[] { FloorMark.Look.Clock }),
        })
        {
            marks.Clear();
            hits = 0f;
            Ready(Equip(id));
            _skills.TryCast(SkillSlotId.Slot1, Vector2.Right, _player.GlobalPosition + new Vector2(120f, 0f));
            await Seconds(1.1f);
            Check($"DRAWN-IS-HIT-{id.ToUpperInvariant()}", hits > 0f && looks.All(l => marks.TryGetValue(l, out float reach) && Mathf.IsEqualApprox(reach, hits)),
                $"hits {hits:0} px, drawn: {string.Join(", ", marks.Select(m => $"{m.Key} {m.Value:0}"))}");
        }

        // Fireball's burst, and what Combust does to a burning body: a burst that hits nobody else marks no floor,
        // the one Chain Reaction adds does, as far as it hits.
        Node2D dummy = Dummy(_player.GlobalPosition + new Vector2(120f, 0f));
        await Seconds(0.1f);
        foreach ((string name, string id, string node) in new[] { ("FIREBALL", "fireball", "blast"), ("BODY", "combust", ""), ("SPLASH", "combust", "chain_reaction") })
        {
            SkillInstance skill = Equip(id);
            if (node != "")
            {
                skill.TreeModifiers.AddRange(SkillTrees.ModifiersFor(id, new Dictionary<string, int> { [node] = 1 }));
            }

            Ail(dummy).ApplyIgnite(20f, _player);
            marks.Clear();
            hits = 0f;
            Ready(skill);
            _skills.TryCast(SkillSlotId.Slot1, Vector2.Right, dummy.GlobalPosition);
            await Seconds(0.8f);
            bool scorched = marks.TryGetValue(FloorMark.Look.Scorch, out float burnt);
            Check($"DRAWN-IS-HIT-{name}", hits > 0f && (name == "BODY" ? !scorched : scorched && Mathf.IsEqualApprox(burnt, hits)),
                $"last burst {hits:0} px, drawn: {string.Join(", ", marks.Select(m => $"{m.Key} {m.Value:0}"))}");
        }

        // Corruption shows on the body it caught, not where the mouse was, and over its head while it lasts.
        marks.Clear();
        Ready(Equip("corruption"));
        _skills.TryCast(SkillSlotId.Slot1, Vector2.Right, dummy.GlobalPosition + new Vector2(30f, 20f));
        await Seconds(0.1f);
        FloorMark? roots = GetChildren().OfType<FloorMark>().FirstOrDefault(m => m.Shape == FloorMark.Look.Rot);
        float off = roots?.GlobalPosition.DistanceTo(dummy.GlobalPosition) ?? -1f;
        int shown = CurseSigns.Find(dummy)?.Shown ?? 0;
        Curses curses = Curses.On(dummy)!;
        curses.Active[CurseKind.Corruption].Left = 0.05f;
        await Seconds(0.2f);
        Check("CURSE-SHOWN-ON-THE-BODY", off is >= 0f and < 8f && shown == 1 << (int)CurseKind.Corruption && CurseSigns.Find(dummy)?.Shown == 0,
            $"roots {off:0} px from the body; signs over it: {shown}, once it ends: {CurseSigns.Find(dummy)?.Shown}");

        dummy.QueueFree();
        ChildEnteredTree -= Seen;
        await AuraPictures();
        await TravelPictures();
        await TotemPictures();
        EffectsPrepared();

        // A pack that bursts at once: thirty bodies, 20 px apart, and a handful of marks.
        var fire = new HitProfile { Damage = 1f, Type = DamageType.Fire, Faction = Faction.Player };
        for (int i = 0; i < 30; i++)
        {
            AreaBurst.SpawnOnKill(this, new Vector2(-9000f + i % 6 * 20f, i / 6 * 20f), 80f, Colors.Orange, fire, EffectLook.Fire);
        }

        await Seconds(0.15f);
        int laid = GetChildren().OfType<FloorMark>().Count(m => m.Shape == FloorMark.Look.Scorch);
        Check("PACK-BURST-MARKS", laid is >= 4 and <= 12, $"30 bursts of fire over 100 x 80 px left {laid} marks on the floor");
        _skills.ClearSlot(SkillSlotId.Slot1);
    }

    /// <summary>Immolation's circle is what it burns and goes with the caster; the others share one ring at their feet.</summary>
    private async Task AuraPictures()
    {
        FloorMark? On(FloorMark.Look look) => GetChildren().OfType<FloorMark>().FirstOrDefault(m => m.Shape == look);
        SkillInstance fire = Equip("immolation");
        Ready(fire);
        _skills.TryCast(SkillSlotId.Slot1, Vector2.Right);
        await Seconds(0.1f);
        float burns = ((AuraSkillDefinition)fire.Definition).Radius * _player.Stats.Get(StatId.AreaOfEffect).Value;
        float drawn = On(FloorMark.Look.Immolation)?.Reach ?? 0f;
        Vector2 home = _player.GlobalPosition;
        _player.GlobalPosition += new Vector2(60f, 25f);
        await Seconds(0.1f);
        float behind = On(FloorMark.Look.Immolation)?.GlobalPosition.DistanceTo(_player.GlobalPosition) ?? -1f;
        var wider = new StatModifier(ModifierType.Flat, 0.5f, this);
        _player.Stats.Get(StatId.AreaOfEffect).AddModifier(wider);
        await Seconds(0.7f);
        float grown = On(FloorMark.Look.Immolation)?.Reach ?? 0f;
        _player.Stats.Get(StatId.AreaOfEffect).RemoveModifiersFromSource(this);
        Ready(fire);
        _skills.TryCast(SkillSlotId.Slot1, Vector2.Right);
        await Seconds(0.6f);
        Check("DRAWN-IS-HIT-IMMOLATION", Mathf.IsEqualApprox(drawn, burns) && grown > drawn * 1.2f && behind is >= 0f and < 2f && On(FloorMark.Look.Immolation) is null,
            $"burns {burns:0} px, drawn {drawn:0}; with more area {grown:0}; {behind:0.0} px from the caster after a step; switched off: {(On(FloorMark.Look.Immolation) is null ? "gone" : "still there")}");

        foreach ((string id, SkillSlotId slot) in new[] { ("titan", SkillSlotId.Slot1), ("precision", SkillSlotId.Slot2) })
        {
            Ready(Equip(id, slot));
            _skills.TryCast(slot, Vector2.Right);
        }

        await Seconds(0.1f);
        int rings = GetChildren().OfType<FloorMark>().Count(m => m.Shape == FloorMark.Look.Aura);
        byte up = AuraShow.Find(_player)?.Up ?? 0;
        FloorMark.Rune[] signs = AuraShow.SignsOf(up);
        _skills.Auras.EndAll();
        await Seconds(0.6f);
        Check("AURAS-SHARE-A-RING", rings == 1 && signs.Count(s => s == FloorMark.Rune.Fist) == 3 && signs.Count(s => s == FloorMark.Rune.Eye) == 3 && On(FloorMark.Look.Aura) is null,
            $"Titan and Precision: {rings} ring with {string.Join(" ", signs)}; once they end: {(On(FloorMark.Look.Aura) is null ? "gone" : "still there")}");
        _skills.ClearSlot(SkillSlotId.Slot2);
        _player.GlobalPosition = home;
    }

    /// <summary>Blink's light goes from where it left to where it came out, and its nodes' bursts are drawn as far as they hit; the
    /// knives show the picture of their heading instead of a turned one; the Ethereal Blades are as long as what they cut.</summary>
    private async Task TravelPictures()
    {
        var bursts = new List<AreaBurst>();
        var marks = new List<FloorMark>();
        SlashEffect? light = null;
        Projectile? knife = null;
        OrbitBlades? blades = null;
        void Seen(Node n)
        {
            switch (n)
            {
                case AreaBurst b: bursts.Add(b); break;
                case FloorMark m: marks.Add(m); break;
                case SlashEffect s: light = s; break;
                case Projectile p: knife = p; break;
                case OrbitBlades o: blades = o; break;
            }
        }

        ChildEnteredTree += Seen;
        Vector2 left = _player.GlobalPosition;
        SkillInstance blink = Equip("blink");
        blink.TreeModifiers.AddRange(SkillTrees.ModifiersFor("blink", new Dictionary<string, int> { ["static_wake"] = 3, ["frozen_arrival"] = 1 }));
        Ready(blink);
        _skills.TryCast(SkillSlotId.Slot1, Vector2.Down, left + new Vector2(0f, 150f));
        await Seconds(0.15f);
        float went = left.DistanceTo(_player.GlobalPosition);
        Check("BLINK-LIGHT", light is { Look: EffectLook.Blink } && went > 100f && Mathf.Abs(light.Range - went) < 2f && light.GlobalPosition.DistanceTo(left) < 2f,
            $"moved {went:0} px; a {light?.Look} of {light?.Range:0} px, {light?.GlobalPosition.DistanceTo(left):0} px from where it left");
        FloorMark? wake = marks.Find(m => m.Shape == FloorMark.Look.Shatter), frost = marks.Find(m => m.Shape == FloorMark.Look.Frost);
        Check("DRAWN-IS-HIT-BLINK", bursts.Count == 2 && wake is not null && frost is not null && bursts.TrueForAll(b => Mathf.IsEqualApprox(b.Radius, wake.Reach) && Mathf.IsEqualApprox(b.Radius, frost.Reach)),
            $"{bursts.Count} bursts of {string.Join(", ", bursts.Select(b => $"{b.Radius:0}"))} px, drawn: {string.Join(", ", marks.Select(m => $"{m.Shape} {m.Reach:0}"))}");

        marks.Clear();
        AreaBurst.Spawn(this, left + new Vector2(0f, -400f), 60f, 0f, Colors.White, new HitProfile { Faction = Faction.Player }, look: SkillArt.BurstOf(DamageType.Holy));
        await Seconds(0.05f);
        Check("DRAWN-IS-HIT-HOLY", marks.Count == 1 && marks[0] is { Shape: FloorMark.Look.Sun, Reach: 60f }, $"a burst of light of 60 px, drawn: {string.Join(", ", marks.Select(m => $"{m.Shape} {m.Reach:0}"))}");

        Ready(Equip("throwing_knives"));
        _skills.TryCast(SkillSlotId.Slot1, Vector2.Down, _player.GlobalPosition + new Vector2(0f, 200f));
        await Seconds(0.05f);
        AnimatedSprite2D? picture = knife?.GetNodeOrNull<AnimatedSprite2D>("Sprite");
        int ways = picture?.SpriteFrames.GetFrameCount("turn") ?? 0;
        float off = picture is null ? 1f : Mathf.Abs(Vector2.Right.Rotated(knife!.Rotation).AngleTo(Vector2.Right.Rotated(Mathf.Tau * picture.Frame / ways)));
        Check("KNIFE-FACES-ITS-WAY", picture is { Visible: true } && ways == 16 && Mathf.Abs(picture.GlobalRotation) < 0.001f && off <= Mathf.Tau / ways / 2f + 0.001f && picture.Frame is >= 3 and <= 5,
            $"thrown down: picture {picture?.Frame} of {ways}, {Mathf.RadToDeg(off):0}° off its way, turned {Mathf.RadToDeg(picture?.GlobalRotation ?? 0f):0}°");

        Ready(Equip("blades"));
        _skills.TryCast(SkillSlotId.Slot1, Vector2.Right, _player.GlobalPosition);
        await Seconds(0.05f);
        Check("BLADES-AS-LONG-AS-THEY-CUT", blades is not null && Mathf.Abs(blades.Length - 2f * blades.HitRadius) <= 2f, $"cut {2f * blades?.HitRadius:0} px, drawn {blades?.Length:0}");
        blades?.QueueFree();
        ChildEnteredTree -= Seen;
        _player.GlobalPosition = left;
    }

    /// <summary>The first Meteor stopped the game for a moment while the graphics card got its shaders ready (the owner's report of
    /// 2027-01-02). They are prepared behind the loading screen now, so every effect has to be on that list.</summary>
    private void EffectsPrepared()
    {
        // These are on screen from the start: scenery, and whoever stands in it.
        var scenery = new HashSet<string> { "figure", "floor_picture", "diorama_frame", "prop", "town_house", "voxel_liquid", "voxel_rock", "voxel_wall" };
        View3D.FxWarmup.Keep();
        List<string> shaders = DirAccess.GetFilesAt("res://resources/shaders").Where(f => f.EndsWith(".gdshader") && !scenery.Contains(f.GetBaseName())).Select(f => $"res://resources/shaders/{f}").ToList();
        List<string> sheets = DirAccess.GetFilesAt("res://assets/sprites/effects").Where(f => f.EndsWith(".png")).Select(f => $"res://assets/sprites/effects/{f}").ToList();
        List<string> missing = shaders.Concat(sheets).Where(p => !View3D.FxWarmup.Keeps(p)).ToList();
        Check("EFFECTS-PREPARED", shaders.Count > 0 && sheets.Count > 0 && missing.Count == 0, $"{shaders.Count} shaders and {sheets.Count} sheets of effects; not prepared before the first cast: {(missing.Count == 0 ? "none" : string.Join(", ", missing.Select(m => m.GetFile())))}");
    }

    /// <summary>A totem comes out of the floor inside its ring, and sinks back into it when its time is up.</summary>
    private async Task TotemPictures()
    {
        SkillInstance totem = Equip("totem");
        totem.Socketed = new SkillInstance(UpgradeCatalog.FindSkill("frost_shards")!.Definition);
        Ready(totem);
        _skills.TryCast(SkillSlotId.Slot1, Vector2.Right, _player.GlobalPosition + new Vector2(80f, 0f));
        await Seconds(0.05f);
        Totem? there = GetChildren().OfType<Totem>().LastOrDefault(t => !t.IsQueuedForDeletion());
        FloorMark? ring = GetChildren().OfType<FloorMark>().FirstOrDefault(m => m.Shape == FloorMark.Look.Totem);
        AnimatedSprite2D? carving = there?.GetChildren().OfType<AnimatedSprite2D>().FirstOrDefault();
        string first = carving?.Animation ?? "";
        float apart = ring is null || there is null ? -1f : ring.GlobalPosition.DistanceTo(there.GlobalPosition);
        await Seconds(0.4f);
        string then = carving?.Animation ?? "";
        there?.Expire();
        await Seconds(0.08f);
        string last = GetChildren().OfType<AnimatedSprite2D>().LastOrDefault()?.Animation ?? "";
        await Seconds(0.6f);
        bool gone = !GetChildren().OfType<AnimatedSprite2D>().Any() && !GetChildren().OfType<FloorMark>().Any(m => m.Shape == FloorMark.Look.Totem);
        Check("TOTEM-RISES-AND-SINKS", first == "rise" && then == "idle" && last == "fall" && apart is >= 0f and < 8f && gone,
            $"it shows '{first}', then '{then}', then '{last}'; its ring {apart:0} px from it; nothing left after: {gone}");
        _skills.ClearSlot(SkillSlotId.Slot1);
    }

    // --- the owner's sheet ------------------------------------------------------------------

    private void SheetChecks()
    {
        var fireball = (ProjectileSkillDefinition)UpgradeCatalog.FindSkill("fireball")!.Definition;
        var nova = (AreaSkillDefinition)UpgradeCatalog.FindSkill("frost_nova")!.Definition;
        SkillDefinition spark = UpgradeCatalog.FindSkill("spark")!.Definition;
        SkillDefinition world = UpgradeCatalog.FindSkill("curse_time")!.Definition;
        SkillDefinition slam = UpgradeCatalog.FindSkill("ground_slam")!.Definition;
        Check("SHEET-CHANGES", fireball.ExplodeRadius == 0f && nova.Knockback == 0f && Mathf.IsEqualApprox(spark.Costs[0].Amount, 7f)
                && world.DisplayName == "Curse of the World" && slam is MovementSkillDefinition { Kind: MovementKind.Leap },
            $"fireball burst {fireball.ExplodeRadius} px, nova knockback {nova.Knockback}, spark mana {spark.Costs[0].Amount}, curse_time is \"{world.DisplayName}\", ground_slam is {slam.GetType().Name}");

        // The burst and the push are tree nodes now.
        var ctx = new CastContext(null!, null!, Faction.Player, Vector2.Zero, Vector2.Right) { Projectile = ProjectileParams.FromDefinition(fireball) };
        SkillTrees.For("fireball")!.Node("blast")!.Apply(ctx, 1);
        var novaCtx = new CastContext(null!, null!, Faction.Player, Vector2.Zero, Vector2.Right);
        SkillTrees.For("frost_nova")!.Node("knock")!.Apply(novaCtx, 3);
        Check("SHEET-NODES", ctx.Projectile.ExplodeRadius > 0f && ctx.Projectile.ExplodeDamageFraction > 0f && novaCtx.ExtraKnockback > 0f,
            $"Impact Burst rank 1: {ctx.Projectile.ExplodeRadius:0} px at {ctx.Projectile.ExplodeDamageFraction:P0}; Gale rank 3: +{novaCtx.ExtraKnockback:0} knockback");

        string[] fresh = { "blink", "immolation", "elemental_ward", "elemental_storm", "precision", "bloodthirst", "titan", "vitality", "totem", "douse", "combust", "exsanguinate" };
        var missing = fresh.Where(id => UpgradeCatalog.FindSkill(id)?.Definition is not { Icon: not null } || SkillTrees.For(id) is null || Characters.GemShop.Find(id, false) is null).ToList();
        var inRift = fresh.Where(id => id is "blink" or "totem" or "immolation" or "precision" && SkillRules.InRift(UpgradeCatalog.FindSkill(id)!.Definition)).ToList();
        Check("NEW-SKILLS-LISTED", missing.Count == 0 && inRift.Count == 0,
            $"{fresh.Length} new skills; missing a definition/icon/tree/shop entry: [{string.Join(",", missing)}]; wrongly offered in the Rift: [{string.Join(",", inRift)}]");
    }

    /// <summary>A node reachable from two nodes (Escaldón's Workbench graphs): either path opens
    /// it, and a refund that would leave it with no way in is refused.</summary>
    private void PathChecks()
    {
        var a = new SkillTreeNode { Id = "a", Name = "A", MaxRank = 3 };
        var b = new SkillTreeNode { Id = "b", Name = "B", MaxRank = 3, Branch = 1 };
        var c = new SkillTreeNode { Id = "c", Name = "C", Kind = SkillTreeNodeKind.Notable, Requires = "a", RequiresRanks = 2, AlsoFrom = new[] { ("b", 1) } };
        var tree = new SkillTree { SkillId = "test", Branches = new[] { "x", "y", "z" }, Nodes = new[] { a, b, c } };
        var gem = new Characters.GemData { Id = "test", Level = 10 };
        bool closed = SkillTreeRules.CannotRaise(gem, tree, c) is { } why && why.Contains(" or ");
        SkillTreeRules.Raise(gem, tree, b);
        bool viaB = SkillTreeRules.Raise(gem, tree, c);
        bool bLocked = SkillTreeRules.CannotLower(gem, tree, b) is not null;
        SkillTreeRules.Raise(gem, tree, a);
        SkillTreeRules.Raise(gem, tree, a);
        bool bFree = SkillTreeRules.CannotLower(gem, tree, b) is null;
        Check("TREE-TWO-PATHS", closed && viaB && bLocked && bFree,
            $"closed with no points (\"Needs … or …\")={closed}; opened by 1 point in B={viaB}; B can't be refunded while it is C's only way in={bLocked}; once A has 2 points it can={bFree}");
    }

    /// <summary>Volley ("+1 projectile") really adds one: it used to only cost 10% damage
    /// (found 2026-11-04 while exporting the trees' numbers for the editor's analysis).</summary>
    private async Task VolleyChecks()
    {
        Vector2 at = new(14000f, 0f);
        _player.GlobalPosition = at;
        await Seconds(0.1f);
        int Count(bool volley)
        {
            SkillInstance fb = Equip("fireball");
            if (volley)
            {
                fb.TreeModifiers.AddRange(SkillTrees.ModifiersFor("fireball", new Dictionary<string, int> { ["velocity"] = 2, ["efficiency"] = 2, ["volley"] = 1 }));
            }

            Ready(fb);
            int before = GetChildren().OfType<Projectile>().Count();
            _skills.TryCast(SkillSlotId.Slot1, Vector2.Right);
            return GetChildren().OfType<Projectile>().Count() - before;
        }

        int plain = Count(false);
        int volley = Count(true);
        Check("VOLLEY-ADDS-A-PROJECTILE", plain == 1 && volley == 2, $"Fireball fires {plain}; with Volley {volley}");
        // Spark's Cold Current (2026-11-04): a share of each hit lands as cold.
        var spark = new HitProfile { Damage = 100f, Type = DamageType.Lightning, Faction = Faction.Player, Tags = SkillTags.Lightning | SkillTags.Projectile, ColdConversion = 0.2f };
        DamagePayload split = spark.BuildPayload(Vector2.Zero);
        float coldPart = split.Components.Where(x => x.Type == DamageType.Cold).Sum(x => x.Amount);
        float lightningPart = split.Components.Where(x => x.Type == DamageType.Lightning).Sum(x => x.Amount);
        var currentTree = SkillTrees.For("spark")!;
        Check("SPARK-COLD-CURRENT", Mathf.IsEqualApprox(coldPart, 20f) && Mathf.IsEqualApprox(lightningPart, 80f) && currentTree.Node("bounce") is null && currentTree.Node("cold_current") is not null,
            $"a 100 lightning hit with 20% Cold Current lands as {lightningPart:0} lightning + {coldPart:0} cold; Rebound is gone from Spark's tree");
        await Seconds(0.1f);
        foreach (Projectile p in GetChildren().OfType<Projectile>())
        {
            p.QueueFree();
        }

        _skills.ClearSlot(SkillSlotId.Slot1);
    }

    private void SlotChecks()
    {
        bool r = InputMap.HasAction("skill_slot_3") && InputMap.ActionGetEvents("skill_slot_3").OfType<InputEventKey>().Any(k => k.PhysicalKeycode == Key.R);
        bool t = InputMap.HasAction("skill_slot_4") && InputMap.ActionGetEvents("skill_slot_4").OfType<InputEventKey>().Any(k => k.PhysicalKeycode == Key.T);
        var bound = PlayerSkillInput.BoundSlots.ToList();
        Check("SLOTS-R-T-SPACE", r && t && bound.Contains(SkillSlotId.Slot3) && bound.Contains(SkillSlotId.Slot4) && bound.Count == 6 && SkillUser.SlotCount == 7
                && SkillRules.FitsSpace(UpgradeCatalog.FindSkill("blink")!.Definition) && !SkillRules.FitsSpace(UpgradeCatalog.FindSkill("fireball")!.Definition),
            $"R bound={r}, T bound={t}, {bound.Count} bound buttons, {SkillUser.SlotCount} slots; Space takes Blink, refuses Fireball");
    }

    // --- stacking bleed and ignite ----------------------------------------------------------

    private async Task StackChecks()
    {
        Vector2 at = new(2000f, 0f);
        _player.GlobalPosition = at + new Vector2(0f, -600f);
        Node2D dummy = Dummy(at);
        await Seconds(0.1f);
        Ailments ail = Ail(dummy);
        Health health = dummy.GetNode<Health>("Health");
        for (int i = 0; i < 30; i++)
        {
            health.TakeDamage(new DamagePayload(20f, DamageType.Physical, _player, Faction.Player, SkillTags.Attack, DamageDeliveryKind.Hit) { BleedChance = 1f });
        }

        int thirty = ail.BleedStacks;
        await Seconds(0.6f);
        // A second wave later: each stack keeps its own timer, so the first wave runs out first.
        for (int i = 0; i < 10; i++)
        {
            health.TakeDamage(new DamagePayload(20f, DamageType.Physical, _player, Faction.Player, SkillTags.Attack, DamageDeliveryKind.Hit) { BleedChance = 1f, BleedStacks = 2 });
        }

        int fifty = ail.BleedStacks;
        float ticked = Missing(dummy);
        await Seconds(Ailments.BleedDuration - 0.4f);
        int afterFirstWave = ail.BleedStacks;
        Check("BLEED-STACKS", thirty == 30 && fifty == 50 && afterFirstWave == 20 && ticked > 0f,
            $"30 hits → {thirty} stacks; 10 more hits at 2 stacks each → {fifty}; when the first wave ran out {afterFirstWave} were left (20 expected); damage so far {ticked:0}");

        for (int i = 0; i < 150; i++)
        {
            health.TakeDamage(new DamagePayload(5f, DamageType.Physical, _player, Faction.Player, SkillTags.Attack, DamageDeliveryKind.Hit) { BleedChance = 1f });
        }

        Check("BLEED-CAP-99", ail.BleedStacks == Ailments.MaxStacks, $"150 more bleeding hits → {ail.BleedStacks} stacks (cap {Ailments.MaxStacks})");

        for (int i = 0; i < 6; i++)
        {
            ail.ApplyIgnite(60f, _player);
        }

        Check("IGNITE-STACKS", ail.IgniteStacks == 6 && ail.IsIgnited, $"six ignites → {ail.IgniteStacks} stacks (they used to replace each other)");
        dummy.QueueFree();
    }

    // --- Douse, Combust, Exsanguinate -------------------------------------------------------

    private async Task AfflictionChecks()
    {
        Vector2 at = new(4000f, 0f);
        _player.GlobalPosition = at;
        Node2D dummy = Dummy(at + new Vector2(200f, 0f));
        await Seconds(0.1f);
        Ailments ail = Ail(dummy);
        Health health = dummy.GetNode<Health>("Health");

        // Without oil, a fire hit with no ignite chance does not ignite.
        _taken[dummy.GetInstanceId()] = 0f;
        health.TakeDamage(new DamagePayload(100f, DamageType.Fire, _player, Faction.Player, SkillTags.Spell | SkillTags.Fire, DamageDeliveryKind.Hit));
        float dry = Missing(dummy);
        bool dryIgnite = ail.IsIgnited;

        SkillInstance douse = Equip("douse");
        Ready(douse);
        CastFailure? fail = _skills.TryCast(SkillSlotId.Slot1, Vector2.Right, dummy.GlobalPosition);
        await Seconds(0.05f);
        _taken[dummy.GetInstanceId()] = 0f;
        health.TakeDamage(new DamagePayload(100f, DamageType.Fire, _player, Faction.Player, SkillTags.Spell | SkillTags.Fire, DamageDeliveryKind.Hit));
        float wet = Missing(dummy);
        Check("DOUSE-OILS", fail is null && ail.IsOiled && !dryIgnite && ail.IsIgnited && wet > dry * 1.2f,
            $"cast={fail?.ToString() ?? "ok"}; oiled={ail.IsOiled}; a fire hit took {dry:0} dry (ignited={dryIgnite}), {wet:0} oiled (ignited={ail.IsIgnited})");

        for (int i = 0; i < 9; i++)
        {
            ail.ApplyIgnite(90f, _player);
        }

        int before = ail.IgniteStacks;
        SkillInstance combust = Equip("combust", SkillSlotId.Slot2);
        Ready(combust);
        _taken[dummy.GetInstanceId()] = 0f;
        _skills.TryCast(SkillSlotId.Slot2, Vector2.Right, dummy.GlobalPosition);
        await Seconds(0.05f);
        float burst = Missing(dummy);
        Check("COMBUST-DETONATES", before >= 10 && ail.IgniteStacks == 0 && burst > 9f * 90f * 0.9f,
            $"{before} ignite stacks → {ail.IgniteStacks} after Combust; the burst dealt {burst:0} at once (9 stacks of 90 left ≈ 810, +30%)");

        for (int i = 0; i < 20; i++)
        {
            ail.AddBleed(40f, Ailments.BleedDuration, _player);
        }

        SkillInstance ex = Equip("exsanguinate", SkillSlotId.Slot3);
        Ready(ex);
        _taken[dummy.GetInstanceId()] = 0f;
        _skills.TryCast(SkillSlotId.Slot3, Vector2.Right, dummy.GlobalPosition);
        await Seconds(0.05f);
        float blood = Missing(dummy);
        Check("EXSANGUINATE-DETONATES", ail.BleedStacks == 0 && blood > 20f * 40f,
            $"20 bleed stacks of 40 → {ail.BleedStacks} left; the burst dealt {blood:0} (800 stored, +30%)");
        _skills.ClearSlot(SkillSlotId.Slot1);
        _skills.ClearSlot(SkillSlotId.Slot2);
        _skills.ClearSlot(SkillSlotId.Slot3);
        dummy.QueueFree();
    }

    // --- auras -----------------------------------------------------------------------------

    private async Task AuraChecks()
    {
        ActorStats stats = _player.Stats;
        float fire = stats.FireResistance.Value;
        SkillInstance ward = Equip("elemental_ward", SkillSlotId.Slot4);
        float passive = stats.FireResistance.Value;
        Ready(ward);
        _skills.TryCast(SkillSlotId.Slot4, Vector2.Right);
        float active = stats.FireResistance.Value;
        bool lit = _skills.Auras.IsActive(ward);
        await Seconds(6.3f);
        float after = stats.FireResistance.Value;
        _skills.ClearSlot(SkillSlotId.Slot4);
        float removed = stats.FireResistance.Value;
        Check("AURA-WARD", Mathf.IsEqualApprox(passive, fire + 10f) && Mathf.IsEqualApprox(active, fire + 50f) && lit && Mathf.IsEqualApprox(after, fire + 10f) && Mathf.IsEqualApprox(removed, fire),
            $"fire resistance {fire:0} → equipped {passive:0} → active {active:0} → after 6 s {after:0} → unequipped {removed:0}");

        // The tree: Warding rank 3 is +25 more, the owner's 5 / 10 / 25.
        var gemWard = new SkillInstance(UpgradeCatalog.FindSkill("elemental_ward")!.Definition);
        gemWard.TreeModifiers.AddRange(SkillTrees.ModifiersFor("elemental_ward", new Dictionary<string, int> { ["warding"] = 3 }));
        _skills.EquipSkill(SkillSlotId.Slot4, gemWard);
        float treed = stats.FireResistance.Value;
        _skills.ClearSlot(SkillSlotId.Slot4);
        Check("AURA-TREE", Mathf.IsEqualApprox(treed, fire + 35f), $"Warding 3 makes the passive +{treed - fire:0} (10 + 25)");

        float crit = stats.CritChance.Value;
        Equip("precision", SkillSlotId.Slot4);
        float critOn = stats.CritChance.Value;
        Equip("bloodthirst", SkillSlotId.Slot3);
        float bleed = stats.Get(StatId.BleedChance).Value;
        Equip("vitality", SkillSlotId.Slot2);
        float life = stats.Life!.Max;
        _skills.ClearSlot(SkillSlotId.Slot2);
        float lifeOff = stats.Life.Max;
        Check("AURA-PASSIVES", critOn > crit + 0.02f && bleed >= 0.15f && life > lifeOff * 1.1f,
            $"Precision: crit {crit:P0} → {critOn:P0}; Bloodthirst: physical attacks bleed {bleed:P0}; Vitality: max life {lifeOff:0} → {life:0}");

        SkillInstance vit = Equip("vitality", SkillSlotId.Slot2);
        stats.Life.Current = stats.Life.Max * 0.4f;
        float low = stats.Life.Current;
        float taken = stats.Get(StatId.DamageTaken).Value;
        Ready(vit);
        _skills.TryCast(SkillSlotId.Slot2, Vector2.Right);
        Check("AURA-VITALITY-ACTIVE", stats.Life.Current > low + stats.Life.Max * 0.2f && stats.Get(StatId.DamageTaken).Value < taken * 0.75f,
            $"life {low:0} → {stats.Life.Current:0} of {stats.Life.Max:0}; damage taken ×{taken:0.00} → ×{stats.Get(StatId.DamageTaken).Value:0.00}");

        SkillInstance storm = Equip("elemental_storm", SkillSlotId.Slot1);
        storm.TreeModifiers.AddRange(SkillTrees.ModifiersFor("elemental_storm", new Dictionary<string, int> { ["embers"] = 2, ["wildfire"] = 2, ["fire_focus"] = 1 }));
        _skills.EquipSkill(SkillSlotId.Slot1, storm);
        float fireDmg = Stat.ComputeFormula(100f, stats.GetModifiers(new ModifierQuery(StatId.Damage, SkillTags.Fire | SkillTags.Spell)), 1f);
        float coldDmg = Stat.ComputeFormula(100f, stats.GetModifiers(new ModifierQuery(StatId.Damage, SkillTags.Cold | SkillTags.Spell)), 1f);
        Check("AURA-STORM-FOCUS", fireDmg > coldDmg + 30f, $"focused on fire: a 100 fire hit becomes {fireDmg:0}, a 100 cold hit {coldDmg:0}");

        foreach (SkillSlotId slot in new[] { SkillSlotId.Slot1, SkillSlotId.Slot2, SkillSlotId.Slot3, SkillSlotId.Slot4 })
        {
            _skills.ClearSlot(slot);
        }

        Check("AURA-CLEARED", _skills.Auras.PassiveCount == 0 && Mathf.IsEqualApprox(stats.CritChance.Value, crit) && Mathf.IsEqualApprox(stats.Get(StatId.DamageTaken).Value, 1f),
            $"passives left {_skills.Auras.PassiveCount}; crit back to {stats.CritChance.Value:P0}; damage taken ×{stats.Get(StatId.DamageTaken).Value:0.00}");
    }

    private async Task ImmolationChecks()
    {
        Vector2 at = new(6000f, 0f);
        _player.GlobalPosition = at;
        Node2D near = Dummy(at + new Vector2(60f, 0f));
        Node2D far = Dummy(at + new Vector2(400f, 0f));
        await Seconds(0.1f);
        SkillInstance immo = Equip("immolation");
        Ready(immo);
        ResourcePool life = _player.Stats.Life!;
        life.Current = life.Max;
        float start = life.Current;
        _skills.TryCast(SkillSlotId.Slot1, Vector2.Right);
        bool on = _skills.Auras.IsActive(immo);
        await Seconds(2.1f);
        float drained = start - life.Current;
        Ready(immo);
        _skills.TryCast(SkillSlotId.Slot1, Vector2.Right);
        bool off = !_skills.Auras.IsActive(immo);
        float burnt = Missing(near);
        await Seconds(1.1f);
        bool stopped = Mathf.IsEqualApprox(burnt, Missing(near));
        Check("IMMOLATION-TOGGLE", on && off && burnt > 0f && Missing(far) == 0f && drained > life.Max * 0.02f && stopped,
            $"on={on}, off again={off}; the near dummy took {burnt:0}, the far one {Missing(far):0}; drained {drained:0} life in 2 s ({life.Max * 0.04f:0} expected); burning stopped={stopped}");
        _skills.ClearSlot(SkillSlotId.Slot1);
        near.QueueFree();
        far.QueueFree();
    }

    private async Task TitanChecks()
    {
        Vector2 at = new(8000f, 0f);
        _player.GlobalPosition = at;
        await Seconds(0.1f);
        _player.Health!.TakeDamage(new DamagePayload(1f, DamageType.Physical, null, Faction.Enemy, SkillTags.Melee, DamageDeliveryKind.Hit) { Knockback = new Vector2(400f, 0f) });
        await Seconds(0.4f);
        float pushed = _player.GlobalPosition.X - at.X;

        _player.GlobalPosition = at;
        SkillInstance titan = Equip("titan", SkillSlotId.Slot2);
        Ready(titan);
        _skills.TryCast(SkillSlotId.Slot2, Vector2.Right);
        await Seconds(0.05f);
        _player.Health.TakeDamage(new DamagePayload(1f, DamageType.Physical, null, Faction.Enemy, SkillTags.Melee, DamageDeliveryKind.Hit) { Knockback = new Vector2(400f, 0f) });
        await Seconds(0.4f);
        float held = _player.GlobalPosition.X - at.X;
        Check("TITAN-UNSTOPPABLE", pushed > 30f && Mathf.Abs(held) < 2f && _player.Stats.Armour.Value > 40f,
            $"a heavy hit pushed the player {pushed:0} px; with Titan's active {held:0} px; armour {_player.Stats.Armour.Value:0}");
        _skills.ClearSlot(SkillSlotId.Slot2);
    }

    private async Task TotemChecks()
    {
        Vector2 at = new(10000f, 0f);
        _player.GlobalPosition = at;
        Node2D dummy = Dummy(at + new Vector2(300f, 0f));
        await Seconds(0.1f);
        SkillInstance totem = Equip("totem");
        Ready(totem);
        CastFailure? empty = _skills.TryCast(SkillSlotId.Slot1, Vector2.Right, at + new Vector2(120f, 0f));
        totem.Socketed = new SkillInstance(UpgradeCatalog.FindSkill("frost_shards")!.Definition);
        totem.TreeModifiers.AddRange(SkillTrees.ModifiersFor("totem", new Dictionary<string, int> { ["quickened"] = 2, ["lingering"] = 2, ["ancestral_ring"] = 1 }));
        Ready(totem);
        CastFailure? placed = _skills.TryCast(SkillSlotId.Slot1, Vector2.Right, at + new Vector2(120f, 0f));
        Ready(totem);
        _skills.TryCast(SkillSlotId.Slot1, Vector2.Right, at + new Vector2(120f, 60f));
        await Seconds(2.5f);
        var totems = GetTree().GetNodesInGroup(Totem.Group).OfType<Totem>().ToList();
        int casts = totems.Sum(t => t.Casts);
        Check("TOTEM-CASTS", empty is not null && placed is null && totems.Count == 2 && casts >= 3 && Missing(dummy) > 0f,
            $"an empty totem is refused={empty is not null}; with Frost Shards socketed: {totems.Count} totems up (Ancestral Ring: 2), {casts} casts in 2.5 s, the dummy took {Missing(dummy):0}");
        // Owner, 2026-11-04: a totem waits for its skill's use time and cooldown, and has life.
        Totem first = totems[0];
        Check("TOTEM-HAS-LIFE", first.Health is { IsDead: false } && CombatQuery.NearestHostile(GetTree(), first.GlobalPosition, Faction.Enemy, 40f) == first,
            $"a totem has a Health and monsters' targeting finds it (nearest hostile to a monster beside it: {CombatQuery.NearestHostile(GetTree(), first.GlobalPosition, Faction.Enemy, 40f)?.Name})");
        first.Health.TakeDamage(new DamagePayload(1e6f, DamageType.Physical, null, Faction.Enemy, SkillTags.Melee, DamageDeliveryKind.Hit));
        await Seconds(0.1f);
        Check("TOTEM-BREAKS", !IsInstanceValid(first) || first.IsQueuedForDeletion(), "a monster's hit that takes all its life breaks it");
        foreach (Totem t in GetTree().GetNodesInGroup(Totem.Group).OfType<Totem>())
        {
            t.Expire();
        }

        await Seconds(0.1f);
        Ready(totem);
        totem.Socketed = new SkillInstance(UpgradeCatalog.FindSkill("meteor")!.Definition);
        _skills.TryCast(SkillSlotId.Slot1, Vector2.Right, at + new Vector2(120f, 0f));
        await Seconds(1.5f);
        Totem? slow = GetTree().GetNodesInGroup(Totem.Group).OfType<Totem>().FirstOrDefault(t => !t.IsQueuedForDeletion());
        float meteorCd = UpgradeCatalog.FindSkill("meteor")!.Definition.Cooldown;
        Check("TOTEM-RESPECTS-COOLDOWN", slow is { Casts: 1 } && slow.LastWait >= meteorCd * 0.8f,
            $"with Meteor (cooldown {meteorCd} s) socketed: {slow?.Casts} cast in 1.5 s, waits {slow?.LastWait:0.0} s before the next");
        await Seconds(10f);
        Check("TOTEM-EXPIRES", !GetTree().GetNodesInGroup(Totem.Group).OfType<Totem>().Any(t => !t.IsQueuedForDeletion()), "every totem is gone after its duration");
        _skills.ClearSlot(SkillSlotId.Slot1);
        dummy.QueueFree();
    }

    private async Task MovementChecks()
    {
        Vector2 at = new(12000f, 0f);
        _player.GlobalPosition = at;
        await Seconds(0.1f);
        Dodge dodge = _player.Dodge!;
        int charges = dodge.Charges;
        SkillInstance blink = Equip("blink", SkillSlotId.Space);
        Ready(blink);
        dodge.SpacePressed(Vector2.Right, at + new Vector2(600f, 0f));
        await Seconds(0.3f);
        float moved = _player.GlobalPosition.X - at.X;
        Check("BLINK-ON-SPACE", moved > 200f && moved < 250f && dodge.Charges == charges,
            $"Space with Blink moved the player {moved:0} px (range 230) and spent {charges - dodge.Charges} dodge charges");

        // Owner, 2026-11-04: Rewind (press again within 3 s: back where you started) and
        // Second Wind (+1 charge).
        at = _player.GlobalPosition;
        var tree = new Dictionary<string, int> { ["patience"] = 2, ["efficiency"] = 2, ["rewind"] = 1, ["far_step"] = 2, ["phasing"] = 2, ["second_wind"] = 1 };
        var blink2 = new SkillInstance(UpgradeCatalog.FindSkill("blink")!.Definition);
        blink2.TreeModifiers.AddRange(SkillTrees.ModifiersFor("blink", tree));
        _skills.EquipSkill(SkillSlotId.Space, blink2);
        Check("BLINK-SECOND-WIND", blink2.MaxCharges == 2 && blink2.ChargesAvailable == 2, $"with Second Wind: {blink2.ChargesAvailable}/{blink2.MaxCharges} charges");
        dodge.SpacePressed(Vector2.Right, at + new Vector2(600f, 0f));
        await Seconds(0.4f);
        float away = _player.GlobalPosition.X - at.X;
        dodge.SpacePressed(Vector2.Right, at + new Vector2(900f, 0f));
        await Seconds(0.4f);
        float back = Mathf.Abs(_player.GlobalPosition.X - at.X);
        Check("BLINK-REWIND", away > 150f && back < 8f && blink2.ChargesAvailable == 1,
            $"blinked {away:0} px, pressed again within 3 s and is {back:0} px from the start; charges left {blink2.ChargesAvailable}/2 (the rewind spends none)");
        dodge.SpacePressed(Vector2.Right, at + new Vector2(600f, 0f));
        await Seconds(0.4f);
        Check("BLINK-TWO-CHARGES", blink2.ChargesAvailable == 0 && _player.GlobalPosition.X - at.X > 150f, $"a second blink right away (Second Wind): charges {blink2.ChargesAvailable}");

        at = _player.GlobalPosition;
        Node2D dummy = Dummy(at + new Vector2(200f, 0f));
        await Seconds(0.1f);
        SkillInstance leap = Equip("ground_slam", SkillSlotId.Space);
        Ready(leap);
        dodge.SpacePressed(Vector2.Right, at + new Vector2(200f, 0f));
        bool untouchable = _player.Health!.IsInvulnerable;
        await Seconds(0.7f);
        float jumped = _player.GlobalPosition.X - at.X;
        Check("LEAP-SLAM", jumped > 120f && Missing(dummy) > 0f && untouchable,
            $"leapt {jumped:0} px, untouchable in the air={untouchable}, the dummy at the landing took {Missing(dummy):0}");

        _skills.ClearSlot(SkillSlotId.Space);
        _player.GlobalPosition = at;
        dodge.SpacePressed(Vector2.Left, at + new Vector2(-300f, 0f));
        Check("SPACE-EMPTY-ROLLS", dodge.IsDashing && dodge.Charges == charges - 1, $"with Space empty, Space rolls (charges {charges} → {dodge.Charges})");
        dummy.QueueFree();
        await Seconds(0.3f);
    }
}
