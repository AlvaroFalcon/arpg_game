#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace ArpgGame.Tools;

/// <summary>A style box drawn by a function: any shape can be the skin of any Godot control.</summary>
public sealed partial class ShapeBox : StyleBox
{
    private readonly Action<Rid, Rect2> _paint;

    public ShapeBox() : this((_, _) => { })
    {
    }

    public ShapeBox(Action<Rid, Rect2> paint, float x = 16f, float y = 6f)
    {
        _paint = paint;
        ContentMarginLeft = ContentMarginRight = x;
        ContentMarginTop = ContentMarginBottom = y;
    }

    public override void _Draw(Rid toCanvasItem, Rect2 rect) => _paint(toCanvasItem, rect);
}

/// <summary>A control drawn by a function, told whether the mouse is over it.</summary>
public sealed partial class Drawn : Control
{
    public Action<Drawn>? Paint;
    public Action<Vector2>? Clicked;
    public bool Hover { get; private set; }

    public override void _Ready()
    {
        MouseEntered += () => { Hover = true; QueueRedraw(); };
        MouseExited += () => { Hover = false; QueueRedraw(); };
    }

    public override void _GuiInput(InputEvent e)
    {
        if (Clicked is not null && (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } or InputEventMouseMotion { ButtonMask: MouseButtonMask.Left }))
        {
            Clicked(((InputEventMouse)e).Position);
            QueueRedraw();
        }
    }

    public override void _Draw() => Paint?.Invoke(this);
}

/// <summary>Drawing on a canvas item by id, so that style boxes and controls share it.</summary>
public static class Ink
{
    public static Color Hex(string hex, float a = 1f) => new(Color.FromHtml(hex), a);

    public static void Rect(Rid c, Rect2 r, Color color) => RenderingServer.CanvasItemAddRect(c, r, color);

    public static void Frame(Rid c, Rect2 r, Color color, float w = 1f)
    {
        Rect(c, new Rect2(r.Position, r.Size.X, w), color);
        Rect(c, new Rect2(r.Position.X, r.End.Y - w, r.Size.X, w), color);
        Rect(c, new Rect2(r.Position.X, r.Position.Y + w, w, r.Size.Y - 2f * w), color);
        Rect(c, new Rect2(r.End.X - w, r.Position.Y + w, w, r.Size.Y - 2f * w), color);
    }

    public static void Poly(Rid c, Color color, params Vector2[] points)
    {
        RenderingServer.CanvasItemAddPolygon(c, points, new[] { color });
        if (color.A > 0.99f)
        {
            Outline(c, color, 1f, points); // smooth edges
        }
    }

    public static void Outline(Rid c, Color color, float w, params Vector2[] points) =>
        RenderingServer.CanvasItemAddPolyline(c, points.Append(points[0]).ToArray(), new[] { color }, w, true);

    public static void Line(Rid c, Vector2 a, Vector2 b, Color color, float w = 1f) => RenderingServer.CanvasItemAddLine(c, a, b, color, w, true);

    /// <summary>Colours from left to right, at even steps.</summary>
    public static void Across(Rid c, Rect2 r, params Color[] colors)
    {
        float step = r.Size.X / (colors.Length - 1);
        for (int i = 0; i < colors.Length - 1; i++)
        {
            float x = r.Position.X + step * i;
            RenderingServer.CanvasItemAddPolygon(c, new[] { new Vector2(x, r.Position.Y), new Vector2(x + step, r.Position.Y), new Vector2(x + step, r.End.Y), new Vector2(x, r.End.Y) },
                new[] { colors[i], colors[i + 1], colors[i + 1], colors[i] });
        }
    }

    public static void Down(Rid c, Rect2 r, Color top, Color bottom) =>
        RenderingServer.CanvasItemAddPolygon(c, new[] { r.Position, new Vector2(r.End.X, r.Position.Y), r.End, new Vector2(r.Position.X, r.End.Y) }, new[] { top, top, bottom, bottom });

    public static void Diamond(Rid c, Vector2 at, float radius, Color color) =>
        Poly(c, color, at + new Vector2(0f, -radius), at + new Vector2(radius, 0f), at + new Vector2(0f, radius), at + new Vector2(-radius, 0f));

    /// <summary>A rectangle with corners cut: top left, top right, bottom right, bottom left.</summary>
    public static Vector2[] Cut(Rect2 r, float tl, float tr, float br, float bl)
    {
        var p = new List<Vector2>();
        void Add(float x, float y)
        {
            var v = new Vector2(x, y);
            if (p.Count == 0 || p[^1] != v)
            {
                p.Add(v);
            }
        }

        Add(r.Position.X, r.Position.Y + tl);
        Add(r.Position.X + tl, r.Position.Y);
        Add(r.End.X - tr, r.Position.Y);
        Add(r.End.X, r.Position.Y + tr);
        Add(r.End.X, r.End.Y - br);
        Add(r.End.X - br, r.End.Y);
        Add(r.Position.X + bl, r.End.Y);
        Add(r.Position.X, r.End.Y - bl);
        if (p[^1] == p[0])
        {
            p.RemoveAt(p.Count - 1);
        }

        return p.ToArray();
    }

    /// <summary>A dry brush stroke: many bristles, each ending where its neighbours nearly do, with a few that
    /// run out of ink and leave streaks. Always the same for a seed.</summary>
    public static void Brush(Rid c, Rect2 r, Color color, int seed, float tear = 0.5f)
    {
        var rng = new RandomNumberGenerator { Seed = (ulong)(seed * 7919 + 13) };
        int bristles = Mathf.Clamp(Mathf.RoundToInt(r.Size.Y / 2.5f), 2, 34);
        float h = r.Size.Y / bristles, reach = Mathf.Min(r.Size.Y, 60f) * tear;
        float a = rng.Randf(), b = rng.Randf(), nextA = rng.Randf(), nextB = rng.Randf();
        for (int i = 0; i < bristles; i++)
        {
            // Two slow waves for the shape of the ends, a little noise for each hair.
            float t = i % 5 / 5f;
            if (i % 5 == 0)
            {
                (a, b, nextA, nextB) = (nextA, nextB, rng.Randf(), rng.Randf());
            }

            float round = Mathf.Pow(Mathf.Abs(2f * (i + 0.5f) / bristles - 1f), 3f) * 0.5f;
            float left = r.Position.X + reach * (Mathf.Lerp(a, nextA, t) * 0.6f + round + rng.Randf() * 0.22f);
            float right = r.End.X - reach * (Mathf.Lerp(b, nextB, t) * 0.9f + round + rng.Randf() * 0.5f);
            float y = r.Position.Y + i * h, tip = Mathf.Min(h * 3f, (right - left) / 3f);
            Hair(c, color, left, right, y, h, tip);
            if (bristles > 8 && rng.Randf() < 0.30f)
            {
                float from = right + rng.RandfRange(2f, 6f);
                Hair(c, color, from, from + reach * rng.RandfRange(0.15f, 0.5f), y + h * 0.2f, h * 0.55f, 2f);
            }
        }
    }

    private static void Hair(Rid c, Color color, float left, float right, float y, float h, float tip)
    {
        if (right - left > tip)
        {
            RenderingServer.CanvasItemAddPolygon(c, new[] { new Vector2(left, y + h * 0.5f), new Vector2(left + tip * 0.6f, y - 0.4f), new Vector2(right - tip, y - 0.4f), new Vector2(right, y + h * 0.5f), new Vector2(right - tip, y + h + 0.4f), new Vector2(left + tip * 0.6f, y + h + 0.4f) }, new[] { color });
        }
    }
}
