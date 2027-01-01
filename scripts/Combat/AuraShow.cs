#nullable enable
using System.Collections.Generic;
using System.Linq;
using Godot;
using ArpgGame.Skills;

namespace ArpgGame.Combat;

/// <summary>
/// What shows which auras someone has up (docs/design/skill-art.md -> "Auras"): one ring at their feet whose signs are shared out
/// among them, and Immolation's fire around all it burns. Only a picture. <see cref="AuraController"/> says what is up; on a
/// co-op client, the host's snapshot does.
/// </summary>
public partial class AuraShow : Node
{
    private const float RingReach = 34f;

    /// <summary>One bit for each <see cref="AuraKind"/> that is up.</summary>
    public byte Up { get; private set; }

    /// <summary>The radius Immolation burns, in pixels.</summary>
    public float Burning { get; private set; }

    /// <summary>The ring at the feet and Immolation's circle, while they are there.</summary>
    public FloorMark? Feet { get; private set; }

    public FloorMark? Fire { get; private set; }

    private Node2D _who = null!;
    private byte _drawn;
    private float _stirs;

    public static AuraShow? Find(Node who) => who.GetNodeOrNull<AuraShow>("AuraShow");

    public static AuraShow Of(Node2D who)
    {
        if (Find(who) is { } known)
        {
            return known;
        }

        var show = new AuraShow { Name = "AuraShow", _who = who };
        who.AddChild(show);
        return show;
    }

    /// <summary>An aura goes up (each time it is cast) or ends.</summary>
    public void Set(AuraKind kind, bool up, float radius = 0f)
    {
        byte bit = (byte)(1 << (int)kind);
        Up = (byte)(up ? Up | bit : Up & ~bit);
        if (kind == AuraKind.Immolation && up)
        {
            Burning = radius;
        }

        if (up && _who.IsInsideTree())
        {
            SkillArt.AuraRises(_who.GetTree().CurrentScene, kind, _who.GlobalPosition);
        }
    }

    /// <summary>Immolation's radius has changed (gear, its tree).</summary>
    public void Grow(float radius) => Burning = radius;

    /// <summary>Co-op client: what the host says is up.</summary>
    public void Read(byte up, float radius)
    {
        foreach (AuraKind kind in up == Up ? System.Array.Empty<AuraKind>() : System.Enum.GetValues<AuraKind>()) // twenty times a second
        {
            bool now = (up >> (int)kind & 1) != 0;
            if (now != ((Up >> (int)kind & 1) != 0))
            {
                Set(kind, now, radius);
            }
        }

        if (radius > 0f)
        {
            Burning = radius;
        }
    }

    public override void _Process(double delta)
    {
        if (Up != _drawn)
        {
            _drawn = Up;
            _stirs = 0.8f; // once what it raised has gone
            Redraw();
        }

        if (Up == 0)
        {
            return;
        }

        Fire?.Resize(Burning);
        _stirs -= (float)delta;
        if (_stirs <= 0f)
        {
            _stirs += 0.12f;
            foreach (AuraKind kind in System.Enum.GetValues<AuraKind>())
            {
                if ((Up >> (int)kind & 1) != 0)
                {
                    SkillArt.AuraStirs(_who.GetTree().CurrentScene, kind, _who.GlobalPosition, Burning);
                }
            }
        }
    }

    private void Redraw()
    {
        bool burns = (Up & 1 << (int)AuraKind.Immolation) != 0;
        if (burns && Fire is null)
        {
            Fire = FloorMark.Follow(_who, FloorMark.Look.Immolation, Burning);
        }
        else if (!burns)
        {
            Fire?.Leave();
            Fire = null;
        }

        FloorMark.Rune[] signs = SignsOf(Up);
        if (signs.Length == 0)
        {
            Feet?.Leave();
            Feet = null;
            return;
        }

        Feet ??= FloorMark.Follow(_who, FloorMark.Look.Aura, RingReach, FloorMark.Feet);
        Feet.Runes(signs);
    }

    /// <summary>The six signs of the ring: each aura gets as many as the others, in turns. None: no ring.</summary>
    public static FloorMark.Rune[] SignsOf(byte up)
    {
        AuraKind[] kinds = System.Enum.GetValues<AuraKind>().Where(k => k != AuraKind.Immolation && (up >> (int)k & 1) != 0).ToArray();
        return kinds.Length == 0 ? System.Array.Empty<FloorMark.Rune>() : Enumerable.Range(0, 6).Select(i => SignOf(kinds[i % kinds.Length], i / kinds.Length)).ToArray();
    }

    private static FloorMark.Rune SignOf(AuraKind kind, int turn) => kind switch
    {
        AuraKind.ElementalWard => FloorMark.Rune.Shield,
        AuraKind.ElementalStorm => (FloorMark.Rune)(turn % 3), // flame, flake, bolt
        AuraKind.Precision => FloorMark.Rune.Eye,
        AuraKind.Bloodthirst => FloorMark.Rune.Drop,
        AuraKind.Titan => FloorMark.Rune.Fist,
        _ => FloorMark.Rune.Leaf,
    };
}
