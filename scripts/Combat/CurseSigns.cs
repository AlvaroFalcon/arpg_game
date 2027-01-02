#nullable enable
using System.Collections.Generic;
using System.Linq;
using Godot;
using ArpgGame.Enemies;
using ArpgGame.Skills;

namespace ArpgGame.Combat;

/// <summary>
/// What floats over a cursed monster (docs/design/skill-art.md -> "Curses"): a skull for Corruption, three cracked stones for the
/// Curse of Elements, an hourglass for the Curse of the World. Sculpted sprites (tools/art/sculpt/figures/auras.py), clear of the
/// head and of its life bar and name. Only a picture: <see cref="Curses"/> says what is on it; on a co-op client, the host's snapshot.
/// </summary>
public partial class CurseSigns : Node2D, View3D.IUpright
{
    private const int Width = 26, Height = 28;
    private const int Rises = 3, Turns = 8, Goes = 3; // frames of each sheet
    private const float Beat = 0.1f;
    /// <summary>Their pictures, by <see cref="CurseKind"/>.</summary>
    public static readonly string[] Sheets = System.Array.ConvertAll(new[] { "curse_skull", "curse_shards", "curse_glass" }, s => $"res://assets/sprites/effects/{s}.png");

    private sealed class Sign
    {
        public CurseKind Kind;
        public Texture2D Art = null!;
        public float Age;
        public float Going = -1f; // seconds since the curse ended
    }

    private readonly List<Sign> _signs = new();
    private float _rots;

    /// <summary>One bit for each <see cref="CurseKind"/> on it.</summary>
    public byte Shown { get; private set; }

    public static CurseSigns? Find(Node bearer) => bearer is Enemy enemy ? enemy.CurseSigns : bearer.GetNodeOrNull<CurseSigns>("CurseSigns");

    public static void Show(Node bearer, byte curses)
    {
        CurseSigns? signs = Find(bearer);
        if (signs is null)
        {
            if (curses == 0)
            {
                return;
            }

            signs = new CurseSigns { Name = "CurseSigns", ZIndex = 60 };
            bearer.AddChild(signs);
            if (bearer is Enemy enemy)
            {
                enemy.CurseSigns = signs;
            }
        }

        signs.Set(curses);
    }

    private void Set(byte curses)
    {
        if (curses == Shown)
        {
            return;
        }

        for (int kind = 0; kind < Sheets.Length; kind++)
        {
            bool now = (curses >> kind & 1) != 0;
            if (now == ((Shown >> kind & 1) != 0))
            {
                continue;
            }

            Sign? known = _signs.FirstOrDefault(s => s.Kind == (CurseKind)kind);
            if (!now)
            {
                known!.Going = 0f;
            }
            else if (known is not null)
            {
                known.Going = -1f;
            }
            else
            {
                _signs.Add(new Sign { Kind = (CurseKind)kind, Art = GD.Load<Texture2D>(Sheets[kind]) });
            }
        }

        Shown = curses;
    }

    public override void _Process(double delta)
    {
        if (_signs.Count == 0)
        {
            return;
        }

        foreach (Sign s in _signs)
        {
            s.Age += (float)delta;
            s.Going = s.Going < 0f ? s.Going : s.Going + (float)delta;
        }

        _signs.RemoveAll(s => s.Going >= Goes * Beat);
        _rots -= (float)delta;
        if (_rots <= 0f && (Shown & 1 << (int)CurseKind.Corruption) != 0)
        {
            _rots = 0.5f; // as often as it hurts
            SkillArt.Rots(GetTree().CurrentScene, GetParent<Node2D>().GlobalPosition);
        }

        Vector2 scale = GetParent<Node2D>().Scale;
        Scale = new Vector2(1f / Mathf.Max(0.01f, scale.X), 1f / Mathf.Max(0.01f, scale.Y)); // a big monster's sign has the same pixels
        QueueRedraw();
    }

    public override void _Draw()
    {
        var enemy = GetParent() as Enemy;
        float head = enemy is null ? -40f : RarityPlate.TopOf(enemy);
        bool named = enemy is { Rarity: >= MonsterRarity.Rare };
        head += enemy is { Rarity: MonsterRarity.Normal } ? 6f : 0f; // it has no bar to stand on
        // Over its life bar; one with a name has it there, so its signs hang at the left of the bar, one under another.
        Vector2 first = named ? new Vector2(-RarityPlate.BarWidth / 2f - Width - 4f, head - 8f) : new Vector2(-_signs.Count * Width / 2f, head - Height - 2f);
        Vector2 step = named ? new Vector2(0f, Height) : new Vector2(Width, 0f);
        for (int i = 0; i < _signs.Count; i++)
        {
            DrawTextureRectRegion(_signs[i].Art, new Rect2((first + step * i).Round(), new Vector2(Width, Height)), new Rect2(FrameOf(_signs[i]) * Width, 0f, Width, Height));
        }
    }

    private static int FrameOf(Sign s)
    {
        if (s.Going >= 0f)
        {
            return Rises + Turns + Mathf.Min((int)(s.Going / Beat), Goes - 1);
        }

        int beat = (int)(s.Age / Beat);
        return beat < Rises ? beat : Rises + (beat - Rises) % Turns;
    }
}
