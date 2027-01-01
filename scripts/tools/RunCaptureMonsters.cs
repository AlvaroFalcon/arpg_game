#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using ArpgGame.Combat;
using ArpgGame.Core;
using ArpgGame.Enemies;
using ArpgGame.World;

namespace ArpgGame.Tools;

/// <summary>`--only=monsters -- --monster=Skeleton`: one kind of monster closing in on the Arcanist
/// from every side in the Bone Crypt, standing, as a rare with its header, and dying
/// (docs/design/art-pipeline.md -> "Sculpted sprites"). The same shots for every migrated figure.</summary>
public partial class RunCapture
{
    private async Task MonstersScript()
    {
        string type = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--monster="))?["--monster=".Length..] ?? "Skeleton";
        string file = type.ToLowerInvariant();
        SetupDemoProfile();
        if (Profile.Get(this) is { } profile)
        {
            profile.Select(profile.Characters.FindIndex(c => c.ClassId == "arcanist"));
        }

        ulong seed = 1;
        while (RealityLaunch.LayoutFor(seed).ThemeId != "crypt" && seed < 100)
        {
            seed++;
        }

        RealityLaunch.Seed = seed;
        RealityLaunch.Tier = 1;
        RealityLaunch.LayoutId = null;
        RealityLaunch.Modifiers = new List<string>();
        GetTree().ChangeSceneToFile(ArpgGame.Core.Scenes.Reality);
        await Wait(1.5f);
        if (GetTree().CurrentScene is not RealityController reality)
        {
            GD.Print("[CAPTURE] FAILED: no reality");
            GetTree().Quit();
            return;
        }

        reality.Player.Health!.IgnoreDamage = true;
        Vector2 home = OpenSpot(reality);
        reality.Player.GlobalPosition = home;
        foreach (Enemy other in reality.GetChildren().OfType<Enemy>().Where(e => e.GlobalPosition.DistanceTo(home) < 700f))
        {
            other.QueueFree();
        }

        // Eight around the player, one per compass direction, asleep and then awake.
        var ring = new List<Enemy>();
        for (int i = 0; i < 8; i++)
        {
            var enemy = GD.Load<PackedScene>($"res://scenes/enemies/{type}.tscn").Instantiate<Enemy>();
            enemy.Dormant = true;
            enemy.AggroRadius = 0f;
            enemy.Position = home + Vector2.FromAngle(Mathf.Tau * i / 8f) * new Vector2(190f, 140f);
            reality.AddChild(enemy);
            ring.Add(enemy);
        }

        await Wait(1.2f);
        await Snap($"monster-{file}-1-standing.png");
        ring[0].ApplyRarity(MonsterRarity.Rare);
        ring[4].ApplyRarity(MonsterRarity.Magic);
        ring.ForEach(e => e.Dormant = false);
        for (int i = 0; i < 4; i++)
        {
            await Wait(0.28f);
            await Snap($"monster-{file}-2-walk-{i}.png");
        }

        // Spread out again, so every death shows.
        for (int i = 0; i < ring.Count; i++)
        {
            ring[i].GlobalPosition = home + Vector2.FromAngle(Mathf.Tau * i / 8f) * new Vector2(150f, 110f);
        }

        await Wait(0.2f);
        await Snap($"monster-{file}-3-near.png");
        foreach (Enemy enemy in ring.Where(IsInstanceValid))
        {
            enemy.DamageNumberScene = null; // the numbers would cover the burst
            enemy.Health.TakeDamage(new DamagePayload(1e6f, DamageType.Physical, reality.Player, Faction.Player, default, DamageDeliveryKind.Hit));
        }

        for (int i = 0; i < 3; i++)
        {
            await Wait(0.12f);
            await Snap($"monster-{file}-4-death-{i}.png");
        }

        GD.Print("[CAPTURE] done");
        GetTree().Quit();
    }

    /// <summary>The walkable cell nearest the entrance with open floor all around it.</summary>
    private static Vector2 OpenSpot(RealityController reality)
    {
        FlowField field = reality.Field;
        Vector2I from = field.CellOf(reality.Player.GlobalPosition);
        Vector2I best = from;
        int bestDistance = int.MaxValue;
        for (int x = 0; x < field.Width; x++)
        {
            for (int y = 0; y < field.Height; y++)
            {
                int d = Mathf.Abs(x - from.X) + Mathf.Abs(y - from.Y);
                bool open = d < bestDistance;
                for (int dx = -7; open && dx <= 7; dx++)
                {
                    for (int dy = -5; open && dy <= 5; dy++)
                    {
                        open = field.IsWalkable(new Vector2I(x + dx, y + dy));
                    }
                }

                if (open)
                {
                    best = new Vector2I(x, y);
                    bestDistance = d;
                }
            }
        }

        return field.CenterOf(best);
    }
}
