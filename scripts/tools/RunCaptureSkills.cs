#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using ArpgGame.Combat;
using ArpgGame.Core;
using ArpgGame.Enemies;
using ArpgGame.Progression;
using ArpgGame.Skills;
using ArpgGame.Stats;
using ArpgGame.World;

namespace ArpgGame.Tools;

/// <summary>`--only=skills [--skills=spark,meteor] [--class=arcanist] [--zoom=2] [--film=36] [--wall] [--tree=power,blast]
/// [--aim=down|left|up] [--also=titan,precision] [--rarity=Rare] [--burst=Holy] [--totem=Hurt|Broken|Expired]`: every skill cast in the playground at monsters that stand
/// still, six moments of each cast without the interface, to judge its look (with --film, that many frames in a row; with --wall, at a wall and without monsters; --also: skills cast just before, at the same place;
/// --burst: in place of the skill, a burst with that EffectLook on three of the monsters; --totem: what happens to it after the first shot). Run with `--fixed-fps 30`, so a moment is the same
/// however slow the machine draws; only the frames that are saved are drawn.</summary>
public partial class RunCapture
{
    private static readonly float[] Aura = { 0.1f, 0.24f, 0.4f, 0.6f, 1.0f, 2.0f }, Curse = { 0.1f, 0.24f, 0.44f, 0.7f, 1.0f, 1.6f };

    // Seconds after the cast; skills not here use the last line.
    private static readonly Dictionary<string, float[]> Moments = new()
    {
        ["meteor"] = new[] { 0.1f, 0.4f, 0.67f, 0.74f, 0.84f, 1.0f },
        ["fireball"] = new[] { 0.07f, 0.27f, 0.47f, 0.54f, 0.64f, 0.8f },
        ["spark"] = new[] { 0.1f, 0.3f, 0.5f, 0.7f, 0.9f, 1.2f },
        ["frost_shards"] = new[] { 0.04f, 0.1f, 0.17f, 0.24f, 0.34f, 0.5f },
        ["throwing_knives"] = new[] { 0.04f, 0.1f, 0.17f, 0.24f, 0.3f, 0.4f },
        ["blades"] = new[] { 0.1f, 0.5f, 1.0f, 1.5f, 2.0f, 3.6f },
        ["totem"] = new[] { 0.1f, 0.4f, 0.6f, 0.9f, 1.4f, 2.0f },
        ["immolation"] = new[] { 0.1f, 0.5f, 0.8f, 1.1f, 1.5f, 2.0f },
        ["elemental_ward"] = Aura, ["elemental_storm"] = Aura, ["precision"] = Aura, ["bloodthirst"] = Aura, ["titan"] = Aura, ["vitality"] = Aura,
        ["corruption"] = Curse, ["curse_elements"] = Curse, ["curse_time"] = Curse,
        ["ground_slam"] = new[] { 0.07f, 0.17f, 0.27f, 0.37f, 0.44f, 0.6f },
        ["sunder"] = new[] { 0.04f, 0.1f, 0.14f, 0.2f, 0.3f, 0.4f },
        [""] = new[] { 0.04f, 0.07f, 0.14f, 0.2f, 0.34f, 0.7f },
    };

    private async Task SkillsScript()
    {
        string[] args = OS.GetCmdlineUserArgs();
        string? Arg(string name) => args.FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..];
        SetupDemoProfile();
        Profile profile = Profile.Get(this)!;
        Characters.CharacterData who = profile.CreateCharacter("Kaela", Arg("class") ?? "arcanist");
        who.Level = 30;
        who.TutorialDone = true;
        profile.Select(profile.Characters.IndexOf(who));
        profile.Hideout.GuideSeen = true;
        GameSettings.Get(this)?.SetDamageNumberMode(DamageNumberMode.Off);

        RenderingServer.RenderLoopEnabled = false; // needs --fixed-fps: waits are then counted in frames nobody draws
        GetTree().ChangeSceneToFile(ArpgGame.Core.Scenes.Hideout);
        await Wait(1f);
        GD.Print("[CAPTURE] in the hideout");
        ((Hideout)GetTree().CurrentScene).EnterPlayground();
        await Wait(3f);
        var ground = (RealityController)GetTree().CurrentScene;
        var pg = ground.GetNode<Playground>("Playground");
        pg.SetMonsters(true, true);
        GD.Print("[CAPTURE] in the playground");
        Player player = ground.Player;
        player.Health!.IgnoreDamage = true;
        Vector2 home = RasterLayout.World(ground.Raster.BossCell) + new Vector2(-120f, 0f);
        ground.SetPlaygroundTier(20);
        float turn = Arg("aim") switch { "down" => Mathf.Pi / 2f, "left" => Mathf.Pi, "up" => -Mathf.Pi / 2f, _ => 0f };
        bool wall = args.Contains("--wall");
        if (wall)
        {
            // Beside the first wall to the right, with nobody in between.
            var ray = PhysicsRayQueryParameters2D.Create(home, home + new Vector2(4000f, 0f), CollisionLayers.World);
            home = (Vector2)ground.GetWorld2D().DirectSpaceState.IntersectRay(ray)["position"] - new Vector2(130f, 0f);
        }

        if (Arg("zoom") is { } zoom)
        {
            var camera = player.GetNode<Camera2D>("Camera2D");
            camera.Zoom *= zoom.ToFloat();
            camera.Offset = new Vector2(90f, 0f);
        }

        if (Arg("area") is { } area)
        {
            player.Stats.Get(StatId.AreaOfEffect).AddModifier(new StatModifier(ModifierType.Flat, area.ToFloat() - 1f, this));
        }

        int film = Arg("film")?.ToInt() ?? 0;
        string[]? only = Arg("skills")?.Split(',');
        foreach (SkillEntry entry in UpgradeCatalog.Skills.Where(s => only is null || only.Contains(s.Id)))
        {
            SkillDefinition skill = entry.Definition;
            pg.ClearMonsters();
            player.SkillUser.Auras.EndAll();
            player.GlobalPosition = home;
            await Wait(0.8f);
            foreach (CanvasLayer layer in ground.FindChildren("*", nameof(CanvasLayer), true, false).Where(n => n.GetParent() is not View3D.DioramaOverlay).OfType<CanvasLayer>())
            {
                layer.Visible = false;
            }

            // Near ones for blows, two groups further off for what flies or falls.
            bool near = skill is MeleeSkillDefinition { Line: false } or OrbitSkillDefinition or AuraSkillDefinition or AreaSkillDefinition { AtTarget: false };
            Vector2[] spots = near
                ? new Vector2[] { new(72f, -8f), new(48f, 52f), new(44f, -58f), new(-66f, 28f) }
                : new Vector2[] { new(168f, -6f), new(206f, 44f), new(212f, -52f), new(140f, 62f) };
            spots = spots.Select(s => s.Rotated(turn)).ToArray();
            spots = wall ? System.Array.Empty<Vector2>() : spots;
            List<Enemy> monsters = ground.SpawnPlaygroundHorde(spots.Length, "Brute", System.Enum.Parse<MonsterRarity>(Arg("rarity") ?? "Normal"), home + new Vector2(200f, 0f));
            for (int i = 0; i < spots.Length; i++)
            {
                monsters[i].GlobalPosition = home + spots[i];
            }

            await Wait(0.5f);
            foreach (Enemy e in monsters)
            {
                var ailments = e.GetNodeOrNull<Ailments>("Ailments");
                for (int i = 0; i < 6; i++)
                {
                    if (entry.Id == "combust")
                    {
                        ailments?.ApplyIgnite(40f, player);
                    }
                    else if (entry.Id == "exsanguinate")
                    {
                        ailments?.AddBleed(40f, 4f, player);
                    }
                }
            }

            var instance = new SkillInstance(skill) { Level = 10 };
            if (skill is TotemSkillDefinition)
            {
                instance.Socketed = new SkillInstance(UpgradeCatalog.FindSkill("fireball")!.Definition) { Level = 10 };
            }
            else if (Arg("tree") is { } tree)
            {
                instance.TreeModifiers.AddRange(SkillTrees.ModifiersFor(entry.Id, tree.Split(',').ToDictionary(n => n, n => SkillTrees.For(entry.Id)!.Node(n)!.MaxRank)));
            }
            else if (entry.Id == "fireball")
            {
                instance.TreeModifiers.AddRange(SkillTrees.ModifiersFor("fireball", new Dictionary<string, int> { ["power"] = 3, ["blast"] = 3 }));
            }

            player.SkillUser.EquipSkill(SkillSlotId.Slot1, instance);
            if (player.Stats.Mana is { } mana)
            {
                mana.Current = mana.Max;
            }

            Vector2 target = home + (skill is TotemSkillDefinition ? new Vector2(60f, 20f) : skill is MovementSkillDefinition ? new Vector2(120f, 10f) : new Vector2(180f, 0f)).Rotated(turn);
            // She faces the mouse, as in play.
            GetViewport().WarpMouse(View3D.Diorama.ToScreen(GetViewport(), target));
            await Wait(0.1f);
            float[] moments = film > 0 ? Enumerable.Range(1, film).Select(i => i / 30f).ToArray() : Moments.TryGetValue(entry.Id, out float[]? own) ? own : Moments[""];
            foreach ((string also, int i) in (Arg("also")?.Split(',') ?? System.Array.Empty<string>()).Select((s, i) => (s, i)))
            {
                SkillSlotId slot = SkillSlotId.Slot2 + i;
                player.SkillUser.EquipSkill(slot, new SkillInstance(UpgradeCatalog.FindSkill(also)!.Definition) { Level = 10 });
                CastFailure? no = player.SkillUser.TryCast(slot, Vector2.Right.Rotated(turn), target);
                GD.Print($"[CAPTURE] also {also}: {(no is null ? "cast" : $"NOT CAST {no}")}");
                await Wait(0.6f);
            }

            if (Arg("burst") is { } look)
            {
                foreach (Vector2 spot in spots.Take(3).DefaultIfEmpty(new Vector2(90f, 0f)))
                {
                    var hit = new HitProfile { Damage = 1f, Faction = Faction.Player, Source = player };
                    AreaBurst.Spawn(ground, home + spot, 60f, 0f, Colors.White, hit, look: System.Enum.Parse<EffectLook>(look));
                }
            }
            else
            {
                CastFailure? failure = player.SkillUser.TryCast(SkillSlotId.Slot1, Vector2.Right.Rotated(turn), target);
                GD.Print($"[CAPTURE] {entry.Id}: {(failure is null ? "cast" : $"NOT CAST {failure}")}");
            }

            string? fate = skill is TotemSkillDefinition ? Arg("totem") : null;
            moments = fate is null ? moments : new[] { 0.6f, 0.64f, 0.7f, 0.77f, 0.87f, 1.0f };
            float clock = 0f;
            for (int i = 0; i < moments.Length; i++)
            {
                while (clock < moments[i] - 1f / 30f)
                {
                    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                    clock += 1f / 30f;
                }

                RenderingServer.RenderLoopEnabled = true;
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                clock += 1f / 30f;
                await Snap(film > 0 ? $"{entry.Id}-{i:00}.png" : $"{entry.Id}-{i}.png");
                RenderingServer.RenderLoopEnabled = false;
                if (i == 0 && fate is not null && GetTree().GetFirstNodeInGroup(Totem.Group) is Totem totem)
                {
                    float life = totem.MaxLife * (fate == "Hurt" ? 0.4f : 2f);
                    if (fate == "Expired")
                    {
                        totem.Expire();
                    }
                    else
                    {
                        totem.Health.TakeDamage(new DamagePayload(life, DamageType.Physical, null, Faction.Enemy, SkillTags.Melee, DamageDeliveryKind.Hit));
                    }
                }
            }
        }

        GetTree().Quit();
    }
}
