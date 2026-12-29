#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using ArpgGame.World;

namespace ArpgGame.Tests;

public partial class EndgameSmokeTest
{
    /// <summary>
    /// docs/design/hideout.md -> "What stands is solid": nobody stands inside what the town shows (measured on
    /// the drawn models, not on the numbers of the catalog), a clicked walk goes around it, and a prop dropped on
    /// the player leaves them beside it.
    /// </summary>
    private async Task TownSolidChecks(Hideout hideout)
    {
        Player player = hideout.Player;
        Vector2 spawn = HideoutTown.World(HideoutTown.SpawnCell);
        PhysicsDirectSpaceState2D space = hideout.GetWorld2D().DirectSpaceState;
        bool Blocked(Vector2 at) => space.IntersectShape(new PhysicsShapeQueryParameters2D
        {
            Shape = new CircleShape2D { Radius = 12f },
            CollisionMask = player.CollisionMask,
            CollideWithAreas = false,
            Exclude = new Godot.Collections.Array<Rid> { player.GetRid() },
            Transform = new Transform2D(0f, at),
        }, 1).Count > 0;

        var through = new List<string>();
        int looked = 0;
        foreach ((string uid, Node2D prop) in hideout.Props)
        {
            if (hideout.Data.Find(uid)?.Kind == "portal")
            {
                continue; // it is there to be walked into
            }

            foreach (AnimatedSprite2D sprite in prop.FindChildren("*", nameof(AnimatedSprite2D), true, false).OfType<AnimatedSprite2D>())
            {
                looked++;
                Rect2 drawn = BaseOf(sprite);
                Vector2 middle = sprite.GlobalPosition + drawn.GetCenter(), half = drawn.Size / 2f;
                string art = sprite.SpriteFrames.ResourcePath.GetFile().GetBaseName();
                foreach (Vector2 side in new[] { Vector2.Zero, new Vector2(half.X, 0f), new Vector2(-half.X, 0f), new Vector2(0f, half.Y), new Vector2(0f, -half.Y) })
                {
                    if (!Blocked(middle + side))
                    {
                        through.Add($"{uid} ({art})");
                        break;
                    }
                }
            }
        }

        Check("TOWN-PROPS-ARE-SOLID", looked > 40 && through.Count == 0,
            $"{looked} drawn things; the player can stand inside {through.Count}: {string.Join(", ", through.Take(12))}");

        // The whole catalog, for what nobody has placed yet: its base covers its model's foot.
        var unfit = new List<string>();
        foreach (PropDef def in HideoutCatalog.Props.Where(p => p.Sprite.Length > 0 && p.Id is not ("portal" or "decorator")))
        {
            AnimatedSprite2D model = PropArt.Standing(def.Sprite);
            Rect2 foot = BaseOf(model);
            model.Free();
            if (!def.Base.Grow(4f).Encloses(foot))
            {
                unfit.Add($"{def.Id} (base {def.Base}, foot {foot})");
            }
        }

        Check("TOWN-CATALOG-HAS-BASES", unfit.Count == 0, $"{HideoutCatalog.Props.Count} things in the catalog; without a base as big as their foot: {(unfit.Count == 0 ? "none" : string.Join(", ", unfit))}");

        // Walking for real: straight at Ysolde's crate from the south, as with the keys.
        Engine.TimeScale = 4.0;
        Vector2 crate = hideout.Data.Find("decorator")!.Position + new Vector2(-34f, 0f);
        player.GlobalPosition = crate + new Vector2(0f, 60f);
        await Frames(2);
        player.StartAutoWalk(() => player.GlobalPosition + Vector2.Up * 50f);
        await Frames(60);
        player.StopAutoWalk();
        float gap = player.GlobalPosition.Y - crate.Y;
        Check("TOWN-CRATE-STOPS-A-WALK", gap > 14f && gap < 40f, $"walking up at the crate ends {gap:0} px south of its middle (its front is at 14, the player's radius 12)");

        // A click behind the trader's stall.
        Vector2 stall = hideout.Data.Find("merchant")!.Position;
        Vector2 goal = stall + new Vector2(0f, -50f);
        player.GlobalPosition = stall + new Vector2(0f, 50f);
        hideout.InvalidatePaths();
        await Frames(6);
        player.GetNode<NavigationAgent2D>("NavigationAgent2D").TargetPosition = goal;
        float nearest = float.MaxValue;
        for (int i = 0; i < 240 && nearest > 24f; i++)
        {
            await Frames(1);
            nearest = Mathf.Min(nearest, player.GlobalPosition.DistanceTo(goal));
        }

        Check("TOWN-CLICK-GOES-AROUND", Blocked(stall) && nearest <= 24f, $"the stall is solid={Blocked(stall)}; a click behind it brings the player to {nearest:0} px from there");

        // The widest of them, the altar, put right on the player with the editor: they end up beside it, free.
        Vector2 altar = hideout.Data.Find("altar")!.Position;
        player.GlobalPosition = spawn;
        player.GetNode<NavigationAgent2D>("NavigationAgent2D").TargetPosition = spawn; // done walking
        await Frames(6);
        float strayed = player.GlobalPosition.DistanceTo(spawn);
        hideout.MoveProp("altar", spawn - new Vector2(2f, 24f));
        hideout.InvalidatePaths();
        await Frames(30);
        Vector2 beside = player.GlobalPosition;
        Check("TOWN-PROP-ON-THE-PLAYER", strayed < 12f && Blocked(spawn) && !Blocked(beside + spawn.DirectionTo(beside)) && beside.DistanceTo(spawn) < 90f,
            $"the altar on top of the player blocks the spot={Blocked(spawn)} and leaves them {beside.DistanceTo(spawn):0} px away (they stood {strayed:0} px from it), free={!Blocked(beside + spawn.DirectionTo(beside))}");
        hideout.MoveProp("altar", altar);
        hideout.InvalidatePaths();

        Engine.TimeScale = 1.0;
        player.GlobalPosition = spawn;
        await Frames(6);
    }

    /// <summary>The floor under the lowest six pixels of a sprite's model, or a small square around the feet of a flat figure.</summary>
    private static Rect2 BaseOf(AnimatedSprite2D sprite)
    {
        if (View3D.VoxelLibrary.MeshFor(sprite) is not { } mesh)
        {
            return new Rect2(-5f, -5f, 10f, 10f);
        }

        const float px = 16f; // a pixel of the art is 1/16 of the model's unit
        var points = new List<Vector3>();
        for (int s = 0; s < mesh.GetSurfaceCount(); s++)
        {
            points.AddRange(mesh.SurfaceGetArrays(s)[(int)Mesh.ArrayType.Vertex].AsVector3Array());
        }

        float floor = points.Min(p => p.Y);
        List<Vector3> low = points.Where(p => p.Y < floor + 6f / px).ToList();
        var from = new Vector2(low.Min(p => p.X), low.Min(p => p.Z)) * px;
        var to = new Vector2(low.Max(p => p.X), low.Max(p => p.Z)) * px;
        return new Rect2(from, to - from);
    }
}
