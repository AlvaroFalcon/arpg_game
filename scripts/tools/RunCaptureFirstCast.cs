#nullable enable
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime;
using System.Threading.Tasks;
using Godot;
using ArpgGame.Combat;
using ArpgGame.Core;
using ArpgGame.Progression;
using ArpgGame.Skills;
using ArpgGame.World;

namespace ArpgGame.Tools;

/// <summary>`--only=firstcast [--skills=meteor,blink,kill] [--class=arcanist] [--once]`: how long the frames of a skill's first cast take, next to its
/// second and to one after the garbage collector has run ("kill": the same for a monster's death; --once: only the first; --cold: without FxWarmup; --straight: past the title screen, as with the co-op flags) (docs/design/performance.md -> "The first cast"). In real time: run it
/// without `--fixed-fps`, and with an empty XDG_DATA_HOME to measure the first run ever. No pictures.</summary>
public partial class RunCapture
{
    private async Task FirstCastScript()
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
        if (!args.Contains("--straight"))
        {
            GetTree().ChangeSceneToFile(ArpgGame.Core.Scenes.MainMenu); // "Compiling shaders", then the town
            for (int i = 0; i < 400 && GetTree().CurrentScene is not UI.MainMenu { Compiling: false }; i++)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                if (i == 8)
                {
                    await Snap("compiling.png");
                }
            }

            await Wait(0.8f);
            await Snap("title.png");
        }

        ArpgGame.Core.Scenes.Go(this, ArpgGame.Core.Scenes.Hideout); // through the loading screen, as in play
        for (int i = 0; i < 400 && GetTree().CurrentScene is not Hideout; i++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        await Wait(3f);
        ((Hideout)GetTree().CurrentScene).EnterPlayground();
        for (int i = 0; i < 400 && GetTree().CurrentScene is not RealityController; i++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        await Wait(3f);
        var ground = (RealityController)GetTree().CurrentScene;
        ground.GetNode<Playground>("Playground").ClearMonsters();
        Player player = ground.Player;
        player.Health!.IgnoreDamage = true;
        player.GlobalPosition = RasterLayout.World(ground.Raster.BossCell) + new Vector2(-120f, 0f);
        await Wait(1f);
        GetViewport().Scaling3DScale = 0.25f; // on a software renderer the usual frame would hide the rest
        ground.FindChildren("*", nameof(WorldEnvironment), true, false).OfType<WorldEnvironment>().First().Environment.VolumetricFogEnabled = false;
        await Wait(0.5f);
        await Frames("nothing", 1f);
        foreach (string id in (Arg("skills") ?? "meteor").Split(','))
        {
            foreach (string time in new[] { "first", "second", "after a collection" }.Take(args.Contains("--once") ? 1 : 3))
            {
                if (time == "after a collection")
                {
                    System.GC.Collect();
                    System.GC.WaitForPendingFinalizers();
                    await Wait(0.3f);
                }

                if (id == "kill")
                {
                    Enemies.Enemy victim = ground.SpawnPlaygroundHorde(1, "Brute", Enemies.MonsterRarity.Normal, player.GlobalPosition + new Vector2(150f, 0f))[0];
                    await Wait(1f);
                    Task death = Frames($"{id}, {time}", 1.4f);
                    victim.GetNode<Health>("Health").TakeDamage(new DamagePayload(1e7f, DamageType.Physical, null, Faction.Player, SkillTags.Melee, DamageDeliveryKind.Hit));
                    await death;
                    await Wait(1f);
                    continue;
                }

                var instance = new SkillInstance(UpgradeCatalog.FindSkill(id)!.Definition) { Level = 10 };
                if (instance.Definition is TotemSkillDefinition)
                {
                    instance.Socketed = new SkillInstance(UpgradeCatalog.FindSkill("fireball")!.Definition) { Level = 10 };
                }

                player.SkillUser.EquipSkill(SkillSlotId.Slot1, instance);
                if (player.Stats.Mana is { } mana)
                {
                    mana.Current = mana.Max;
                }

                await Wait(0.2f);
                Task frames = Frames($"{id}, {time}", 1.4f);
                if (player.SkillUser.TryCast(SkillSlotId.Slot1, Vector2.Right, player.GlobalPosition + new Vector2(150f, 0f)) is { } failure)
                {
                    GD.Print($"[FIRSTCAST] {id}: NOT CAST {failure}");
                }

                await frames;
                await Wait(2.5f); // until nothing of it is left
            }
        }

        GetTree().Quit();
    }

    /// <summary>Every frame of the next <paramref name="seconds"/>: the usual one, and those that take much longer.</summary>
    private async Task Frames(string what, float seconds)
    {
        var took = new List<(double At, double Ms, double Jit)>();
        var clock = Stopwatch.StartNew();
        double last = 0, jitted = JitInfo.GetCompilationTime().TotalMilliseconds;
        while (clock.Elapsed.TotalSeconds < seconds || took.Count < 9)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            double now = clock.Elapsed.TotalMilliseconds, jit = JitInfo.GetCompilationTime().TotalMilliseconds;
            took.Add((last, now - last, jit - jitted));
            last = now;
            jitted = jit;
        }

        double usual = took.Select(t => t.Ms).OrderBy(m => m).ElementAt(took.Count / 2);
        IEnumerable<string> slow = took.Where(t => t.Ms > usual * 1.5 + 4).OrderByDescending(t => t.Ms).Take(5).OrderBy(t => t.At).Select(t => $"{t.Ms:0} ms at {t.At:0} (jit {t.Jit:0})");
        GD.Print($"[FIRSTCAST] {what}: {took.Count} frames, usual {usual:0.0} ms, worst {took.Max(t => t.Ms):0} ms, over the usual {took.Sum(t => System.Math.Max(0, t.Ms - usual * 1.5)):0} ms; slow: {string.Join(", ", slow)}");
    }
}
