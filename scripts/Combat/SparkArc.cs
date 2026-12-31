#nullable enable
using System.Collections.Generic;
using Godot;

namespace ArpgGame.Combat;

/// <summary>
/// What a Spark looks like (docs/design/skills.md -> "Fireball and Spark"): a small bolt of lightning that crawls along the floor. It follows the
/// last stretch the projectile flew, breaks into a new zigzag about fifteen times a second and throws short side arcs. Drawn on the
/// art's pixel grid with the palette's own colours (tools/art/sculpt/palette.json: gleam, frost), so it matches the sprites. Only a
/// picture: the projectile does the hitting.
/// </summary>
public partial class SparkArc : Node2D
{
    private const float Beat = 0.066f;
    private const float Knot = 6f;

    private static readonly Color Core = new("ffffff"), Body = new("fff0a0"), Edge = new("ffcf4f"), Rim = new("e09a24"), Side = new("83c6ff"), SideCore = new("cdeeff");

    /// <summary>How long the bolt is, in pixels.</summary>
    public float Length = 52f;

    private readonly List<Vector2> _path = new();
    private readonly Dictionary<Vector2I, Color> _pixels = new();
    private readonly RandomNumberGenerator _rng = new();
    private float _beat;

    public override void _Ready()
    {
        TopLevel = true;
        _rng.Randomize();
    }

    /// <summary>The projectile is here now.</summary>
    public void Follow(Vector2 at)
    {
        if (_path.Count == 0 || _path[^1].DistanceSquaredTo(at) > 1f)
        {
            _path.Add(at);
        }

        float length = 0f;
        for (int i = _path.Count - 1; i > 0; i--)
        {
            length += _path[i].DistanceTo(_path[i - 1]);
            if (length > Length)
            {
                _path.RemoveRange(0, i - 1);
                break;
            }
        }
    }

    public override void _Process(double delta)
    {
        _beat -= (float)delta;
        if (_beat <= 0f)
        {
            _beat = Beat;
            Break();
            QueueRedraw();
        }
    }

    /// <summary>A new zigzag over the path, and new side arcs.</summary>
    private void Break()
    {
        _pixels.Clear();
        if (_path.Count < 2)
        {
            return;
        }

        var knots = new List<Vector2> { _path[^1] };
        float left = Knot;
        for (int i = _path.Count - 1; i > 0; i--)
        {
            Vector2 from = _path[i], step = _path[i - 1] - from;
            float length = step.Length();
            for (; left <= length; left += Knot * _rng.RandfRange(0.8f, 1.4f))
            {
                float side = (knots.Count % 2 == 0 ? 1f : -1f) * _rng.RandfRange(1.5f, 4.5f);
                knots.Add(from + step / length * left + new Vector2(-step.Y, step.X) / length * side);
            }

            left -= length;
        }

        // Side arcs first: the bolt is drawn over them.
        for (int k = 0; k < 3; k++)
        {
            Vector2 at = knots[_rng.RandiRange(0, knots.Count - 1)];
            Vector2 way = Vector2.Right.Rotated(_rng.RandfRange(0f, Mathf.Tau));
            for (int j = 0; j < 2; j++)
            {
                Vector2 next = at + way.Rotated(_rng.RandfRange(-0.9f, 0.9f)) * _rng.RandfRange(4f, 7f);
                Stroke(at, next, 0, j == 0 ? SideCore : Side, Side);
                at = next;
            }
        }

        for (int i = knots.Count - 1; i > 0; i--)
        {
            float tail = i / (float)knots.Count; // 0 at the point, 1 at the end
            Stroke(knots[i], knots[i - 1], tail < 0.45f ? 2 : tail < 0.75f ? 1 : 0, tail < 0.6f ? Core : Body, tail < 0.4f ? Edge : Rim);
        }
    }

    /// <summary>A line of whole pixels, <paramref name="wide"/> of them thick, with a rim around it (0: one, without a rim).</summary>
    private void Stroke(Vector2 a, Vector2 b, int wide, Color core, Color rim)
    {
        int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(b.X - a.X), Mathf.Abs(b.Y - a.Y))));
        for (int i = 0; i <= steps; i++)
        {
            var at = (Vector2I)a.Lerp(b, i / (float)steps).Round();
            if (wide > 0)
            {
                foreach (Vector2I next in wide > 1 ? AroundTwo : Around)
                {
                    if (!_pixels.TryGetValue(at + next, out Color there) || there != Core && there != Body)
                    {
                        _pixels[at + next] = rim;
                    }
                }
            }

            _pixels[at] = core;
            if (wide > 1)
            {
                _pixels[at + Vector2I.Down] = core;
            }
        }
    }

    private static readonly Vector2I[] Around = { Vector2I.Left, Vector2I.Right, Vector2I.Up, Vector2I.Down };
    private static readonly Vector2I[] AroundTwo = { Vector2I.Left, Vector2I.Right, Vector2I.Up, new(-1, 1), new(1, 1), new(0, 2) };

    /// <summary>One drawing command for the whole bolt: a build can have dozens of Sparks out, and each has some 200 pixels.</summary>
    public override void _Draw()
    {
        if (_pixels.Count == 0)
        {
            return;
        }

        var points = new Vector2[_pixels.Count * 4];
        var colours = new Color[_pixels.Count * 4];
        var corners = new int[_pixels.Count * 6];
        int p = 0, c = 0;
        foreach ((Vector2I at, Color colour) in _pixels)
        {
            corners[c++] = p;
            corners[c++] = p + 1;
            corners[c++] = p + 2;
            corners[c++] = p;
            corners[c++] = p + 2;
            corners[c++] = p + 3;
            foreach (Vector2I corner in Square)
            {
                points[p] = at + corner;
                colours[p++] = colour;
            }
        }

        RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(), corners, points, colours);
    }

    private static readonly Vector2I[] Square = { Vector2I.Zero, Vector2I.Right, Vector2I.One, Vector2I.Down };
}
