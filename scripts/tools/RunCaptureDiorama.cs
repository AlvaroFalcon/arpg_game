#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using ArpgGame.Core;
using ArpgGame.Enemies;
using ArpgGame.UI;
using ArpgGame.World;

namespace ArpgGame.Tools;

/// <summary>`--only=diorama -- [--classic-view] [--part=town|ashen_depths|bone_warrens|...|overlays]`: the same
/// spots with the diorama view and with the classic one (docs/design/art-pipeline.md -> "Diorama view").
/// `overlays`: what is drawn in 2D over the world (warnings, names, drops, numbers), over the floor's own
/// tiles outlined in 2D, with a ring where the mouse was put.</summary>
public partial class RunCapture
{
    private async Task DioramaScript()
    {
        string part = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--part="))?[7..] ?? "town";
        string look = View3D.Diorama.On ? "diorama" : "classic";
        SetupDemoProfile();
        if (part == "town")
        {
            GetTree().ChangeSceneToFile(ArpgGame.Core.Scenes.Hideout);
            await Wait(1.2f);
            var hideout = (Hideout)GetTree().CurrentScene;
            hideout.GetNode<TownGuidePanel>("TownGuide").Close();
            foreach ((string name, Vector2I cell) in new[] { ("plaza", new Vector2I(25, 20)), ("smithy", new Vector2I(13, 18)), ("canal", new Vector2I(25, 25)), ("temple", new Vector2I(9, 30)), ("houses", new Vector2I(12, 8)), ("gate", new Vector2I(33, 8)), ("behind", new Vector2I(14, 1)) })
            {
                hideout.Player.GlobalPosition = HideoutTown.World(cell);
                await Wait(0.7f);
                await Snap($"{look}-town-{name}.png");
            }
        }
        else if (part == "overlays")
        {
            await OverlayShots(look);
        }
        else
        {
            RealityLaunch.Seed = 11;
            RealityLaunch.Tier = 3;
            RealityLaunch.LayoutId = part;
            RealityLaunch.Modifiers = new List<string>();
            GetTree().ChangeSceneToFile(ArpgGame.Core.Scenes.Reality);
            await Wait(1.8f);
            var reality = (RealityController)GetTree().CurrentScene;
            reality.Player.Health!.IgnoreDamage = true;
            await Snap($"{look}-{part}-start.png");
            await SnapNextToWall(reality, new Vector2I(0, -1), $"{look}-{part}-wall.png");
            // Behind a wall, seen from the camera: the player and a monster each step further from it.
            await SnapNextToWall(reality, new Vector2I(0, 1), $"{look}-{part}-behind.png", 5);
            Vector2 home = reality.Player.GlobalPosition;
            int k = 0;
            foreach (Enemy e in reality.GetChildren().OfType<Enemy>().Where(e => !e.IsBoss).OrderBy(e => e.GlobalPosition.DistanceTo(home)).Take(7))
            {
                e.GlobalPosition = home + new Vector2(120f + 35f * (k % 3), 20f + 40f * (k++ / 2));
            }

            reality.Player.GetNode<PlayerSkillInput>("PlayerSkillInput").ForceAutoCast = true;
            await Wait(0.7f);
            await Snap($"{look}-{part}-fight.png");
        }

        GD.Print("[CAPTURE] done");
        GetTree().Quit();
    }

    private async Task OverlayShots(string look)
    {
        RealityLaunch.Seed = 11;
        RealityLaunch.Tier = 3;
        RealityLaunch.LayoutId = "ashen_halls";
        RealityLaunch.Modifiers = new List<string>();
        GetTree().ChangeSceneToFile(ArpgGame.Core.Scenes.Reality);
        await Wait(1.8f);
        var reality = (RealityController)GetTree().CurrentScene;
        Player player = reality.Player;
        player.Health!.IgnoreDamage = true;
        player.GlobalPosition = RasterLayout.World(reality.Raster.BossCell) + new Vector2(0f, 40f);
        reality.Boss!.GlobalPosition += new Vector2(2000f, 0f);
        await Wait(3.5f); // the boss's banner leaves
        Vector2 home = player.GlobalPosition;
        Vector2 size = GetViewport().GetVisibleRect().Size;

        var grid = new TileGrid { Cell = RasterLayout.World(Vector2I.One).X - RasterLayout.World(Vector2I.Zero).X, Around = home };
        reality.AddChild(grid);
        await Wait(0.1f);
        await Snap($"{look}-overlays-grid.png");
        grid.QueueFree();

        // The mouse near the corners: a ring at the point it says it is over, whose middle must be the mouse's place.
        foreach (Vector2 at in new[] { new Vector2(0.15f, 0.2f), new Vector2(0.85f, 0.2f), new Vector2(0.15f, 0.75f), new Vector2(0.85f, 0.75f) })
        {
            GetViewport().WarpMouse(at * size);
            await Wait(0.05f);
            Vector2 aim = player.AimPoint;
            GD.Print($"[CAPTURE] mouse {at * size} aims at {aim - home}, seen at {View3D.Diorama.ToScreen(GetViewport(), aim)}");
            Combat.AreaBurst.Spawn(reality, aim, 70f, 3f, Colors.Cyan, new Combat.HitProfile { Faction = Combat.Faction.Player }, harmless: true);
        }

        int k = 0;
        foreach (Enemy e in reality.GetChildren().OfType<Enemy>().Where(e => !e.IsBoss).OrderBy(e => e.GlobalPosition.DistanceTo(home)).Take(6))
        {
            e.ApplyRarity(k switch { < 2 => MonsterRarity.Normal, < 4 => MonsterRarity.Magic, 4 => MonsterRarity.Rare, _ => MonsterRarity.Unique });
            e.GlobalPosition = home + new Vector2(-260f + 105f * k, -150f + 50f * (k % 2));
            DamageNumberLayer.Get(e)?.Hit(e, new Vector2(0f, -40f), new DamageHit { Kind = DamageNumberKind.Own, Amount = 120f + k * 37f });
            k++;
        }

        for (int i = 0; i < 4; i++)
        {
            reality.DropItem(home + new Vector2(-200f + 130f * i, 110f), Items.DropSource.Boss);
        }

        reality.DropGem(home + new Vector2(250f, 60f));
        reality.DropShard(home + new Vector2(-280f, 40f), 3);
        reality.DropCurrency(home + new Vector2(180f, 150f));
        Combat.AreaBurst.Spawn(reality, home + new Vector2(0f, -20f), 120f, 2f, Colors.Red, new Combat.HitProfile { Faction = Combat.Faction.Enemy }, harmless: true);
        Combat.LineStrike.Spawn(reality, home + new Vector2(120f, 20f), Vector2.Right, 420f, 60f, 2f, new Combat.HitProfile { Faction = Combat.Faction.Enemy });
        await Wait(0.45f);
        await Snap($"{look}-overlays.png");

        // Two allies, one of them down and being revived: their names, "DOWN" and the bar stand over them.
        for (int i = 0; i < 2; i++)
        {
            Player ally = Net.PartySpawner.Build(reality, new Net.LobbyMember { PeerId = 2 + i, Name = i == 0 ? "Standing" : "Fallen" }, puppet: true, commanded: false, home + new Vector2(-300f - 70f * i, 90f - 130f * i));
            if (i == 1)
            {
                ally.Health!.ApplyResolvedDamage(1_000_000f, null);
                ally.ReviveProgress = 0.6f;
            }
        }

        await Wait(0.4f);
        await Snap($"{look}-allies.png");
    }

    /// <summary>The outline of the floor's tiles, drawn in 2D: it has to fall on the joints of the 3D ones.</summary>
    private sealed partial class TileGrid : Node2D
    {
        public float Cell;
        public Vector2 Around;

        public override void _Draw()
        {
            Vector2 from = ((Around / Cell).Floor() - new Vector2(16f, 12f)) * Cell;
            for (int i = 0; i <= 32; i++)
            {
                DrawLine(from + new Vector2(i * Cell, 0f), from + new Vector2(i * Cell, 24f * Cell), new Color(0f, 1f, 1f, 0.8f), 1f);
                DrawLine(from + new Vector2(0f, Mathf.Min(i, 24) * Cell), from + new Vector2(32f * Cell, Mathf.Min(i, 24) * Cell), new Color(0f, 1f, 1f, 0.8f), 1f);
            }
        }
    }
}
