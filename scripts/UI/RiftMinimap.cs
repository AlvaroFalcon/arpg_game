#nullable enable
using System.Collections.Generic;
using Godot;
using ArpgGame.Run;

namespace ArpgGame.UI;

/// <summary>
/// The Survival Rift's party minimap — docs/design/multiplayer.md -> "Allies on the maps".
/// Co-op only (a party of two or more; solo play has no minimap and is unchanged): the
/// arena's outline, your white arrow, every ally as a dot in their party colour (hollow
/// while down), the boss once it is up and the exit portal once it opens. The arena is
/// one open room, so this is all it needs to tell you where your friends are.
/// </summary>
public partial class RiftMinimap : Control
{
    public RunState State = null!;
    public RunDirector Director = null!;
    public Player Player = null!;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        CustomMinimumSize = new Vector2(184f, 138f);
        Size = CustomMinimumSize;
        Visible = false;
    }

    /// <summary>Shown only with a party (re-checked as people leave).</summary>
    public bool Party => State is not null && State.Players.Count > 1;

    public override void _Process(double delta)
    {
        // Solo too since the shrines (docs/design/survival-roadmap.md -> M3): where to go next.
        Visible = Party || HudEditing || Core.Features.RiftShrines;
        if (Visible)
        {
            QueueRedraw();
        }
    }

    /// <summary>The HUD editor shows it even solo, so it can be placed.</summary>
    public bool HudEditing { get; set; }

    /// <summary>The party members this map shows (tests).</summary>
    public List<AllyMarker> Allies() => Player is not null && IsInstanceValid(Player) ? PartyMarkers.Allies(Player, Player) : new List<AllyMarker>();

    public override void _Draw()
    {
        if (Director?.Arena is not { } arena || !IsInstanceValid(arena) || Player is null || !IsInstanceValid(Player))
        {
            return;
        }

        Rect2 bounds = arena.Bounds;
        Rid c = GetCanvasItem();
        Ink.Blot(c, new Rect2(Vector2.Zero, Size), 23, 8f);
        float px = Mathf.Min((Size.X - 8f) / bounds.Size.X, (Size.Y - 8f) / bounds.Size.Y);
        Vector2 mapSize = bounds.Size * px;
        Vector2 origin = (Size - mapSize) / 2f;
        Vector2 ToMap(Vector2 world) => origin + (world - bounds.Position) * px;

        Ink.Rect(c, new Rect2(origin, mapSize), Ink.Raised);
        Ink.Frame(c, new Rect2(origin, mapSize), Ink.Knot);

        if (Director.ExitPortal is { } portal && IsInstanceValid(portal))
        {
            MapSigns.Exit(c, ToMap(portal.GlobalPosition));
        }

        foreach (Run.Shrine shrine in Director.Shrines)
        {
            if (!shrine.Used)
            {
                Ink.Diamond(c, Ink.Snap(ToMap(shrine.GlobalPosition)), 6f, Run.Shrine.ColorOf(shrine.Kind));
            }
        }

        foreach (Node node in GetTree().GetNodesInGroup(Run.RunState.PickupGroup))
        {
            if (node is Run.Pickup { Kind: Run.PickupKind.Chest } chest && chest.Visible && (chest.OwnerPlayer is null || chest.OwnerPlayer == Player))
            {
                Vector2 at = Ink.Snap(ToMap(chest.GlobalPosition));
                Ink.Rect(c, new Rect2(at - new Vector2(4f, 2f), new Vector2(8f, 6f)), Ink.Ochre.Light);
            }
        }

        foreach (Node node in GetTree().GetNodesInGroup(Combat.CombatQuery.EnemyGroup))
        {
            if (node is Enemies.Enemy { IsBoss: true } boss && !boss.Health.IsDead)
            {
                MapSigns.Boss(c, ToMap(boss.GlobalPosition));
            }
        }

        foreach (AllyMarker ally in Allies())
        {
            PartyMarkers.Draw(this, ToMap(bounds.GetCenter() + (ally.Position - bounds.GetCenter()).Clamp(-bounds.Size / 2f, bounds.Size / 2f)), ally, 4f, label: false);
        }

        PartyMarkers.DrawYou(this, ToMap(Player.GlobalPosition), Player.AimPoint - Player.GlobalPosition, 8f);
    }
}
