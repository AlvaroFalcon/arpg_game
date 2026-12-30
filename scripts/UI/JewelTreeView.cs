#nullable enable
using System;
using System.Linq;
using Godot;
using ArpgGame.World;

namespace ArpgGame.UI;

/// <summary>
/// The Mirror's jewel tree, drawn — docs/design/endgame.md -> "Mirror jewels". The
/// Mirror's Heart in the middle, six coloured branches; a socket glows when it
/// holds a jewel and is ringed green when one can go in. Left-click to socket,
/// right-click to take a jewel back out, drag to pan, wheel to zoom.
/// </summary>
public partial class JewelTreeView : Control
{
    public JewelData Data = new();

    /// <summary>Hovered socket (or null), for the panel's tooltip.</summary>
    public Action<JewelNode?>? Hovered;

    /// <summary>A socket was clicked: (node, remove?).</summary>
    public Action<JewelNode, bool>? Clicked;

    public Vector2 Offset;
    public float Zoom = 0.44f;
    private bool _dragging;
    private bool _moved;
    private Vector2 _dragStart;
    private JewelNode? _hover;
    private float _time;

    public override void _Ready()
    {
        ClipContents = true;
        MouseExited += () =>
        {
            _hover = null;
            Hovered?.Invoke(null);
            QueueRedraw();
        };
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        if (IsVisibleInTree())
        {
            QueueRedraw();
        }
    }

    private Vector2 ToScreen(Vector2 p) => Size / 2f + (p + Offset) * Zoom;

    private float Radius(JewelNode n) => (n.Kind switch
    {
        JewelNodeKind.Heart => 30f,
        JewelNodeKind.Notable => 20f,
        _ => 11f,
    }) * Mathf.Clamp(Zoom / 0.5f, 0.75f, 1.8f);

    private static Color BranchColor(JewelNode n) => n.Branch >= 0 ? JewelTree.BranchColors[n.Branch] : Ink.White;

    public override void _Draw()
    {
        Rid canvas = GetCanvasItem();
        Ink.Rect(canvas, new Rect2(Vector2.Zero, Size), Ink.Black);
        // The rings of the Mirror's frame behind the tree.
        Ink.Ring(canvas, Ink.Snap(ToScreen(Vector2.Zero)), 540f * Zoom, Ink.U, Ink.Line);
        Ink.Ring(canvas, Ink.Snap(ToScreen(Vector2.Zero)), 300f * Zoom, Ink.U, Ink.Dry);

        foreach (JewelNode n in JewelTree.Nodes.Values)
        {
            foreach (string l in n.Links)
            {
                if (string.CompareOrdinal(n.Id, l) > 0)
                {
                    continue;
                }

                JewelNode m = JewelTree.Nodes[l];
                bool lit = JewelTree.IsActive(Data, n.Id) && JewelTree.IsActive(Data, l);
                Ink.Line2(canvas, ToScreen(n.Position), ToScreen(m.Position), lit ? BranchColor(n.Kind == JewelNodeKind.Heart ? m : n) : Ink.Knot, lit ? 2 : 1);
            }
        }

        foreach (JewelNode n in JewelTree.Nodes.Values)
        {
            Vector2 p = Ink.Snap(ToScreen(n.Position));
            float r = Radius(n);
            bool on = JewelTree.IsActive(Data, n.Id), can = JewelTree.CanSocket(Data, n.Id);
            if (n.Kind == JewelNodeKind.Heart)
            {
                Ink.Disc(canvas, p, r + 4f, Ink.Red.Base);
                Ink.Disc(canvas, p, r, Ink.Black);
                Run.Pickup.DrawJewel(this, p, r / 14f);
                continue;
            }

            // A hole in the ink; its rim is white when a jewel can go in, and takes its branch's colour with one inside.
            Ink.Disc(canvas, p, r, on || can ? Ink.Raised : Ink.Dry);
            Color rim = on ? BranchColor(n) : can ? Ink.White : Ink.Knot;
            Ink.Ring(canvas, p, r, Ink.U, rim);
            if (n.Kind == JewelNodeKind.Notable)
            {
                Ink.Ring(canvas, p, r + 6f, Ink.U, rim);
            }

            if (on)
            {
                Run.Pickup.DrawJewel(this, p, r / 12f);
            }

            if (n == _hover)
            {
                Ink.Ring(canvas, p, r + 10f, Ink.U, Ink.Red.Light);
            }

        }

        // The names last, over every link and socket.
        foreach (JewelNode n in JewelTree.Nodes.Values)
        {
            if (n.Kind == JewelNodeKind.Notable && Zoom > 0.35f)
            {
                Vector2 at = Ink.Snap(ToScreen(n.Position)) + new Vector2(-100f, Radius(n) + 24f);
                UiTheme.Write(this, at, n.Name, JewelTree.IsActive(Data, n.Id) ? Ink.White : Ink.Quiet, UiTheme.Letter.Text, HorizontalAlignment.Center, 200f, outlined: true);
            }
        }
    }

    public JewelNode? NodeAt(Vector2 screen) =>
        JewelTree.Nodes.Values
            .Select(n => (n, d: ToScreen(n.Position).DistanceTo(screen)))
            .Where(t => t.d <= Radius(t.n) + 4f)
            .OrderBy(t => t.d)
            .Select(t => t.n)
            .FirstOrDefault();

    /// <summary>Where a socket is drawn, in this control's coordinates (tests, captures).</summary>
    public Vector2 ScreenOf(string id) => JewelTree.Get(id) is { } n ? ToScreen(n.Position) : Vector2.Zero;

    public override void _GuiInput(InputEvent e)
    {
        switch (e)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp, Pressed: true }:
                Zoom = Mathf.Min(1.4f, Zoom * 1.1f);
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelDown, Pressed: true }:
                Zoom = Mathf.Max(0.3f, Zoom / 1.1f);
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } mb:
                if (mb.Pressed)
                {
                    _dragging = true;
                    _moved = false;
                    _dragStart = mb.Position;
                }
                else
                {
                    _dragging = false;
                    if (!_moved && NodeAt(mb.Position) is { } n)
                    {
                        Clicked?.Invoke(n, false);
                    }
                }

                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true } rb:
                if (NodeAt(rb.Position) is { } node)
                {
                    Clicked?.Invoke(node, true);
                }

                break;
            case InputEventMouseMotion mm:
                if (_dragging)
                {
                    if (mm.Position.DistanceTo(_dragStart) > 4f)
                    {
                        _moved = true;
                    }

                    Offset += mm.Relative / Zoom;
                }

                JewelNode? hover = NodeAt(mm.Position);
                if (hover != _hover)
                {
                    _hover = hover;
                    Hovered?.Invoke(hover);
                }

                break;
        }
    }
}
