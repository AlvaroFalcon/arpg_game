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

/// <summary>`--only=diorama -- [--diorama] [--part=town|ashen_depths|bone_warrens|...]`: the same spots with
/// the classic view and with the diorama one (docs/design/art-pipeline.md -> "Diorama view").</summary>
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
            foreach ((string name, Vector2I cell) in new[] { ("plaza", new Vector2I(25, 20)), ("smithy", new Vector2I(13, 18)), ("canal", new Vector2I(25, 25)), ("temple", new Vector2I(9, 30)) })
            {
                hideout.Player.GlobalPosition = HideoutTown.World(cell);
                await Wait(0.7f);
                await Snap($"{look}-town-{name}.png");
            }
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
}
