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

/// <summary>`--only=diorama -- [--classic-view] [--part=town|ashen_depths|bone_warrens|...|overlays|touching]`: the same
/// spots with the diorama view and with the classic one (docs/design/art-pipeline.md -> "Diorama view").
/// `overlays`: what is drawn in 2D over the world (warnings, names, drops, numbers), over the floor's own
/// tiles outlined in 2D, with a ring where the mouse was put. `touching`: the player right against walls and stations
/// (`--spots=temple,odran,...` for some of them).</summary>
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
        else if (part == "touching")
        {
            await TouchingShots(look);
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

    /// <summary>Right against what stands in the town: under walls and house fronts, whose stone or roof must not
    /// cut the figure nor open a window over it, and at each station from its four sides.</summary>
    private async Task TouchingShots(string look)
    {
        GetTree().ChangeSceneToFile(ArpgGame.Core.Scenes.Hideout);
        await Wait(1.2f);
        var hideout = (Hideout)GetTree().CurrentScene;
        hideout.GetNode<TownGuidePanel>("TownGuide").Close();
        Player player = hideout.Player;
        player.GlobalPosition = HideoutTown.World(HideoutTown.SpawnCell);
        await Wait(0.5f);
        float whole = await FigureShown(player);
        string[]? only = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--spots="))?[8..].Split(',');
        foreach ((string name, Vector2I cell, Vector2 walk) in new[]
        {
            ("temple", new Vector2I(8, 28), Vector2.Up), ("temple-corner", new Vector2I(14, 28), new Vector2(1f, -1f)), ("temple-door", new Vector2I(9, 27), Vector2.Right),
            ("house", new Vector2I(7, 7), Vector2.Up), ("gable", new Vector2I(14, 7), Vector2.Up), ("smithy", new Vector2I(8, 22), Vector2.Up),
            ("behind-temple", new Vector2I(6, 26), Vector2.Down), ("dealer", new Vector2I(36, 8), new Vector2(-1f, -1f)), ("escaldon", new Vector2I(35, 23), Vector2.Up),
            ("odran", new Vector2I(30, 20), Vector2.Up), ("odran-behind", new Vector2I(30, 16), Vector2.Down), ("ysolde", new Vector2I(19, 20), Vector2.Up),
            ("ysolde-behind", new Vector2I(19, 16), Vector2.Down), ("altar", new Vector2I(10, 30), Vector2.Down), ("forge", new Vector2I(8, 14), Vector2.Up),
        }.Where(s => only is null || only.Contains(s.Item1)))
        {
            hideout.Player.GlobalPosition = HideoutTown.World(cell);
            hideout.Player.StartAutoWalk(() => hideout.Player.GlobalPosition + walk * 50f);
            await Wait(0.7f);
            hideout.Player.StopAutoWalk();
            await Wait(0.4f);
            await Snap($"{look}-touch-{name}.png");
            float seen = await FigureShown(player) / whole;
            GD.Print($"[CAPTURE] {name}: {seen * 100f:0} % of the player shows{(seen < 0.9f ? " <-- something covers them" : "")}");
        }
    }

    /// <summary>How many pixels of the screen are the player (those that change when they are dyed another colour)
    /// for each pixel of the drawing they are wearing.</summary>
    private async Task<float> FigureShown(Player player)
    {
        var shots = new Image[2];
        for (int i = 0; i < 2; i++)
        {
            player.Modulate = i == 0 ? Colors.Red : Colors.Blue;
            for (int k = 0; k < 3; k++)
            {
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            }

            shots[i] = GetViewport().GetTexture().GetImage();
        }

        player.Modulate = Colors.White;
        Vector2 scale = (Vector2)shots[0].GetSize() / GetViewport().GetVisibleRect().Size;
        Vector2 feet = View3D.Diorama.ToScreen(GetViewport(), player.GlobalPosition) * scale;
        int count = 0;
        for (int y = (int)feet.Y - 130; y < (int)feet.Y + 12; y++)
        {
            for (int x = (int)feet.X - 60; x < (int)feet.X + 60; x++)
            {
                if (x >= 0 && y >= 0 && x < shots[0].GetWidth() && y < shots[0].GetHeight() && shots[0].GetPixel(x, y).R - shots[1].GetPixel(x, y).R > 0.12f)
                {
                    count++;
                }
            }
        }

        AnimatedSprite2D body = player.FindChildren("*", nameof(AnimatedSprite2D), true, false).OfType<AnimatedSprite2D>().First();
        Image drawing = body.SpriteFrames.GetFrameTexture(body.Animation, body.Frame).GetImage();
        int drawn = 0;
        for (int y = 0; y < drawing.GetHeight(); y++)
        {
            for (int x = 0; x < drawing.GetWidth(); x++)
            {
                drawn += drawing.GetPixel(x, y).A > 0.5f ? 1 : 0;
            }
        }

        return count / (float)drawn;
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
