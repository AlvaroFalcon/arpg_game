#nullable enable
using System.Collections.Generic;
using Godot;
using ArpgGame.Characters;
using ArpgGame.Core;

namespace ArpgGame.UI;

/// <summary>
/// The passive tree (P) — docs/design/classes.md -> "Passive tree". One shared
/// tree, three class starts. Hovering an unallocated node previews the cheapest
/// path to it; left-click allocates the whole path (one point per node), right-click
/// refunds an allocated node for free if nothing beyond it would be cut off. Search
/// highlights nodes by name/description. Drag to pan, wheel to zoom (at the cursor).
/// </summary>
public partial class PassiveTreePanel : ModalPanel
{
    private const ulong ConfirmWindowMs = 3000;

    public Player Player { get; set; } = null!;

    protected override string Title => "Passive tree";

    protected override Vector2 FrameSize => new(1180f, 680f);

    private Label _points = null!;
    private Label _status = null!;
    private LineEdit _search = null!;
    private InkButton _reset = null!;
    private HoverTooltip _tooltip = null!;
    private TreeView _view = null!;
    private ulong _resetArmedAt;

    private CharacterData? Character => CharacterBuild.Of(Player)?.Data ?? Profile.Get(this)?.Active;

    protected override void Build(VBoxContainer body)
    {
        HBoxContainer bar = UiTheme.HBox(body, 12);
        _search = UiTheme.Field("Search a name or an effect", 280f);
        _search.ClearButtonEnabled = true;
        _search.TextChanged += text => _view.SetSearch(text);
        bar.AddChild(_search);
        bar.AddChild(UiTheme.Button("Whole tree", () => _view.FitAll(), 120f));
        bar.AddChild(UiTheme.Button("My start", () => _view.CentreOnStart(), 112f));
        _reset = UiTheme.Button("Reset tree", ResetPressed, 200f);
        bar.AddChild(_reset);
        _status = UiTheme.Label("", UiTheme.Letter.Text, UiTheme.Tone.Dim);
        _status.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _status.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        _status.ClipText = true;
        bar.AddChild(_status);
        _points = UiTheme.Label("", align: HorizontalAlignment.Right);
        _points.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        bar.AddChild(_points);

        _view = new TreeView { Panel = this, CustomMinimumSize = new Vector2(1140f, 488f), ClipContents = true, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        body.AddChild(_view);

        // What the marks mean, and how the mouse works.
        HBoxContainer key = UiTheme.HBox(body, 8);
        Legend(key, "Yours", (c, at) => Ink.Disc(c, at, 6f, Ink.Red.Base));
        Legend(key, "In reach", (c, at) => Ink.Ring(c, at, 6f, Ink.U, Ink.White));
        Legend(key, "The way there", (c, at) => Ink.Disc(c, at, 6f, Ink.White));
        Legend(key, "Found", (c, at) => Ink.Ring(c, at, 8f, Ink.U * 2f, Ink.Ochre.Light));
        Label how = UiTheme.Label("Left-click takes it, right-click gives it back. Drag to move, wheel to zoom.", UiTheme.Letter.Text, UiTheme.Tone.Dim, HorizontalAlignment.Right);
        how.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        key.AddChild(how);
        _tooltip = new HoverTooltip();
        Root.AddChild(_tooltip);
    }

    private static void Legend(Node row, string meaning, System.Action<Rid, Vector2> mark)
    {
        var drawn = new Panel { CustomMinimumSize = new Vector2(20f, 20f), MouseFilter = Control.MouseFilterEnum.Ignore };
        drawn.AddThemeStyleboxOverride("panel", new InkBox((c, r) => mark(c, Ink.Snap(r.GetCenter()))));
        row.AddChild(drawn);
        row.AddChild(UiTheme.Label(meaning, UiTheme.Letter.Text, UiTheme.Tone.Dim));
        UiTheme.Gap(row, 8f);
    }

    public override void Refresh()
    {
        if (Character is not { } c)
        {
            return;
        }

        _points.Text = c.PassivePointsFree > 0 ? $"{c.PassivePointsFree} of {c.PassivePointsTotal} points to spend" : $"All {c.PassivePointsTotal} points spent";
        UiTheme.SetTone(_points, c.PassivePointsFree > 0 ? UiTheme.Tone.Accent : UiTheme.Tone.Dim);
        _view.Sync(c);
    }

    public override void _Process(double delta)
    {
        if (IsOpen && _reset is not null && _resetArmedAt != 0 && Time.GetTicksMsec() - _resetArmedAt > ConfirmWindowMs)
        {
            DisarmReset();
        }

        // Esc first clears an active search; only then does it close the panel.
        if (IsOpen && _search is { Text.Length: > 0 } && Input.IsActionJustPressed("ui_cancel"))
        {
            _search.Text = "";
            _search.ReleaseFocus();
            _view.SetSearch("");
            return;
        }

        base._Process(delta);
    }

    /// <summary>Capture helper: types a search and previews the path to the farthest matching node.</summary>
    public void PreviewForCapture(string search)
    {
        _search.Text = search;
        _view.SetSearch(search);
        if (Character is { } c && _view.FarthestMatch(c) is { } node)
        {
            Hover(node);
        }
    }

    private void DisarmReset()
    {
        _resetArmedAt = 0;
        _reset.Text = "Reset tree";
        _reset.QueueRedraw();
    }

    private void ResetPressed()
    {
        if (Character is not { } c)
        {
            return;
        }

        if (_resetArmedAt == 0 || Time.GetTicksMsec() - _resetArmedAt > ConfirmWindowMs)
        {
            _resetArmedAt = Time.GetTicksMsec();
            _reset.Text = "Click again to confirm";
            _reset.QueueRedraw();
            return;
        }

        DisarmReset();
        PassiveTree.ResetAll(c);
        Sfx.Play(this, "ui");
        CharacterBuild.Of(Player)?.Rebuild();
        _status.Text = "Tree reset, all points are free again";
        Refresh();
        _tooltip.HideTooltip();
    }

    private void Hover(PassiveNode? node)
    {
        if (node is null || Character is not { } c)
        {
            _view.SetPath(null);
            _tooltip.HideTooltip();
            return;
        }

        bool taken = c.Passives.Contains(node.Id);
        List<string>? path = taken ? null : PassiveTree.PathTo(c, node.Id);
        _view.SetPath(path);
        int cost = path?.Count ?? 0;
        int free = c.PassivePointsFree;
        _tooltip.Begin(node.Name, Ink.White);
        _tooltip.AddLine(node.Kind switch { PassiveKind.Small => "Passive", PassiveKind.Start => "Where a class starts", _ => node.Kind.ToString() }, Ink.Quiet);
        foreach (string line in node.Describe().Split('\n'))
        {
            _tooltip.AddLine(line, Ink.White);
        }

        if (taken)
        {
            _tooltip.AddLine(PassiveTree.CanRefund(c, node.Id) ? "Yours. Right-click gives the point back for free." : "Yours", UiTheme.AccentInk);
        }
        else if (cost == 0)
        {
            _tooltip.AddLine("Not connected to your tree", Ink.Quiet);
        }
        else
        {
            string pts = $"{cost} point{(cost == 1 ? "" : "s")}";
            _tooltip.AddLine(cost <= free ? $"Left-click takes it for {pts}, you have {free}" : $"Needs {pts}, you have {free}", cost <= free ? UiTheme.GoodInk : UiTheme.BadInk);
        }

        _tooltip.ShowTooltip();
    }

    protected override void OnClosed()
    {
        _tooltip.HideTooltip();
        DisarmReset();
    }

    private void Click(PassiveNode node, bool refund)
    {
        if (Character is not { } c)
        {
            return;
        }

        if (!refund)
        {
            List<string> path = PassiveTree.PathTo(c, node.Id);
            if (path.Count == 0)
            {
                return;
            }

            if (path.Count > c.PassivePointsFree)
            {
                _status.Text = $"Needs {path.Count} point{(path.Count == 1 ? "" : "s")}, you have {c.PassivePointsFree}";
                Sfx.Play(this, "ui", -10f);
                return;
            }

            foreach (string id in path)
            {
                c.Passives.Add(id);
            }

            _status.Text = path.Count > 1 ? $"Took {path.Count} nodes" : "";
            Sfx.Play(this, "levelup", -8f);
        }
        else if (PassiveTree.CanRefund(c, node.Id))
        {
            c.Passives.Remove(node.Id);
            _status.Text = "";
            Sfx.Play(this, "ui");
        }
        else
        {
            return;
        }

        CharacterBuild.Of(Player)?.Rebuild();
        Refresh();
        Hover(node);
    }

    private sealed partial class TreeView : Control
    {
        private const float MinZoom = 0.12f;
        private const float MaxZoom = 2.5f;

        public PassiveTreePanel Panel = null!;
        public Vector2 Offset;
        public float Zoom = 0.7f;

        private readonly PassiveNode[] _nodes;
        private readonly Vector2[] _pos;
        private readonly string[] _search;
        private readonly Dictionary<string, int> _index = new();
        private readonly (int a, int b)[] _edges;
        private readonly bool[] _otherStart;
        private readonly bool[] _taken;
        private readonly bool[] _can;
        private readonly bool[] _onPath;
        private readonly bool[] _match;
        private List<int> _pathIdx = new();
        private bool _anyMatch;
        private CharacterData? _centredFor;
        private int _start = -1;
        private bool _dragging;
        private Vector2 _dragStart;
        private bool _moved;
        private int _hover = -1;

        public TreeView()
        {
            var list = new List<PassiveNode>(PassiveTree.Nodes.Values);
            _nodes = list.ToArray();
            int n = _nodes.Length;
            _pos = new Vector2[n];
            _search = new string[n];
            _otherStart = new bool[n];
            _taken = new bool[n];
            _can = new bool[n];
            _onPath = new bool[n];
            _match = new bool[n];
            for (int i = 0; i < n; i++)
            {
                _index[_nodes[i].Id] = i;
                _pos[i] = _nodes[i].Position;
                _search[i] = (_nodes[i].Name + "\n" + _nodes[i].Describe()).ToLowerInvariant();
            }

            var edges = new List<(int, int)>();
            for (int i = 0; i < n; i++)
            {
                foreach (string l in _nodes[i].Links)
                {
                    if (string.CompareOrdinal(_nodes[i].Id, l) < 0 && _index.TryGetValue(l, out int j))
                    {
                        edges.Add((i, j));
                    }
                }
            }

            _edges = edges.ToArray();
            FocusMode = FocusModeEnum.Click;
        }

        public override void _Ready()
        {
            MouseExited += () =>
            {
                _hover = -1;
                Panel.Hover(null);
                QueueRedraw();
            };
        }

        /// <summary>Re-reads allocation state (once per change, not per frame).</summary>
        public void Sync(CharacterData c)
        {
            for (int i = 0; i < _nodes.Length; i++)
            {
                PassiveNode node = _nodes[i];
                _taken[i] = c.Passives.Contains(node.Id);
                _can[i] = !_taken[i] && PassiveTree.CanAllocate(c, node.Id);
                _otherStart[i] = node.Kind == PassiveKind.Start && node.ClassId != c.ClassId;
            }

            _start = _index.TryGetValue(c.Class.TreeStart, out int s) ? s : -1;
            if (!ReferenceEquals(_centredFor, c))
            {
                _centredFor = c;
                _needCentre = true;
            }

            QueueRedraw();
        }

        private bool _needCentre;

        public void SetSearch(string text)
        {
            string q = text.Trim().ToLowerInvariant();
            _anyMatch = q.Length > 0;
            for (int i = 0; i < _match.Length; i++)
            {
                _match[i] = _anyMatch && _search[i].Contains(q);
            }

            QueueRedraw();
        }

        public PassiveNode? FarthestMatch(CharacterData c)
        {
            PassiveNode? best = null;
            int bestCost = 0;
            for (int i = 0; i < _nodes.Length; i++)
            {
                if (_match[i] && !_taken[i] && PassiveTree.PathTo(c, _nodes[i].Id).Count is var cost && cost > bestCost)
                {
                    bestCost = cost;
                    best = _nodes[i];
                }
            }

            return best;
        }

        public void SetPath(List<string>? path)
        {
            foreach (int i in _pathIdx)
            {
                _onPath[i] = false;
            }

            _pathIdx = new List<int>(path?.Count ?? 0);
            if (path is not null)
            {
                foreach (string id in path)
                {
                    if (_index.TryGetValue(id, out int i))
                    {
                        _onPath[i] = true;
                        _pathIdx.Add(i);
                    }
                }
            }

            QueueRedraw();
        }

        public void FitAll()
        {
            if (_pos.Length == 0 || Size.X < 10f)
            {
                return;
            }

            Vector2 min = _pos[0];
            Vector2 max = _pos[0];
            foreach (Vector2 p in _pos)
            {
                min = new Vector2(Mathf.Min(min.X, p.X), Mathf.Min(min.Y, p.Y));
                max = new Vector2(Mathf.Max(max.X, p.X), Mathf.Max(max.Y, p.Y));
            }

            Vector2 span = max - min + new Vector2(120f, 120f);
            Zoom = Mathf.Clamp(Mathf.Min(Size.X / span.X, Size.Y / span.Y), MinZoom, MaxZoom);
            Offset = -(min + max) / 2f;
            QueueRedraw();
        }

        public void CentreOnStart()
        {
            if (_start >= 0)
            {
                Zoom = 0.7f;
                Offset = -_pos[_start];
                QueueRedraw();
            }
        }

        private Vector2 ToScreen(Vector2 p) => Size / 2f + (p + Offset) * Zoom;

        private float Scale => Mathf.Clamp(Zoom / 0.9f, 0.6f, 1.6f);

        private static float Radius(PassiveNode n) => n.Kind switch
        {
            PassiveKind.Start => 20f,
            PassiveKind.Keystone => 17f,
            PassiveKind.Notable => 11f,
            _ => 5f,
        };

        public override void _Draw()
        {
            Rid canvas = GetCanvasItem();
            Ink.Rect(canvas, new Rect2(Vector2.Zero, Size), Ink.Black);
            if (_needCentre && Size.X > 10f)
            {
                _needCentre = false;
                CentreOnStart();
            }

            var view = new Rect2(-40f, -40f, Size.X + 80f, Size.Y + 80f);
            float scale = Scale;

            foreach ((int a, int b) in _edges)
            {
                Vector2 pa = ToScreen(_pos[a]);
                Vector2 pb = ToScreen(_pos[b]);
                if (!view.HasPoint(pa) && !view.HasPoint(pb))
                {
                    continue;
                }

                bool path = (_onPath[a] && (_onPath[b] || _taken[b])) || (_onPath[b] && _taken[a]), taken = _taken[a] && _taken[b];
                Ink.Line2(canvas, pa, pb, path ? Ink.White : taken ? Ink.Red.Base : Ink.Line, path || taken ? 2 : 1);
            }

            for (int i = 0; i < _nodes.Length; i++)
            {
                Vector2 p = ToScreen(_pos[i]);
                if (!view.HasPoint(p))
                {
                    continue;
                }

                p = Ink.Snap(p);
                PassiveNode n = _nodes[i];
                float r = Mathf.Max(4f, Ink.Snap(Radius(n) * scale));
                Color fill = _onPath[i] ? Ink.White : _taken[i] ? Ink.Red.Base : n.Kind == PassiveKind.Start && !_otherStart[i] ? Ink.Red.Base : _can[i] ? Ink.Raised : Ink.Line;
                Color rim = _onPath[i] || _can[i] ? Ink.White : _taken[i] ? Ink.Red.Light : Ink.Knot;
                if (n.Kind == PassiveKind.Keystone)
                {
                    Ink.Diamond(canvas, p, r + 6f, Ink.Black);
                    Ink.Diamond(canvas, p, r + 4f, rim);
                    Ink.Diamond(canvas, p, r, fill);
                }
                else
                {
                    Ink.Disc(canvas, p, r + 2f, Ink.Black);
                    Ink.Disc(canvas, p, r, fill);
                    if (n.Kind != PassiveKind.Small || _can[i])
                    {
                        Ink.Ring(canvas, p, r, Ink.U, rim);
                    }

                    if (n.Kind == PassiveKind.Notable)
                    {
                        Ink.Ring(canvas, p, r + 4f, Ink.U, rim);
                    }
                }

                if (_match[i])
                {
                    Ink.Ring(canvas, p, r + 10f, Ink.U * 2f, Ink.Ochre.Light);
                }

                if (i == _hover)
                {
                    Ink.Ring(canvas, p, r + 8f, Ink.U, Ink.Red.Light);
                }
            }

            // The names last, over every link.
            for (int i = 0; i < _nodes.Length && Zoom > 0.5f; i++)
            {
                Vector2 p = ToScreen(_pos[i]);
                if (_nodes[i].Kind != PassiveKind.Small && view.HasPoint(p))
                {
                    float r = Radius(_nodes[i]) * scale;
                    UiTheme.Write(this, Ink.Snap(p) + new Vector2(-120f, r + 22f), _nodes[i].Name, _taken[i] || _onPath[i] || _match[i] ? Ink.White : Ink.Quiet, UiTheme.Letter.Text, HorizontalAlignment.Center, 240f, outlined: true);
                }
            }
        }

        private int NodeAt(Vector2 screen)
        {
            float scale = Scale;
            int best = -1;
            float bestD = float.MaxValue;
            for (int i = 0; i < _nodes.Length; i++)
            {
                float d = ToScreen(_pos[i]).DistanceTo(screen);
                if (d <= Radius(_nodes[i]) * scale + 4f && d < bestD)
                {
                    bestD = d;
                    best = i;
                }
            }

            return best;
        }

        private void ZoomAt(Vector2 screen, float factor)
        {
            float nz = Mathf.Clamp(Zoom * factor, MinZoom, MaxZoom);
            Vector2 world = (screen - Size / 2f) / Zoom - Offset;
            Zoom = nz;
            Offset = (screen - Size / 2f) / nz - world;
            QueueRedraw();
        }

        public override void _GuiInput(InputEvent e)
        {
            switch (e)
            {
                case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp, Pressed: true } w:
                    ZoomAt(w.Position, 1.12f);
                    break;
                case InputEventMouseButton { ButtonIndex: MouseButton.WheelDown, Pressed: true } w:
                    ZoomAt(w.Position, 1f / 1.12f);
                    break;
                case InputEventMouseButton { ButtonIndex: MouseButton.Left } mb:
                    if (mb.Pressed)
                    {
                        GrabFocus();
                        _dragging = true;
                        _moved = false;
                        _dragStart = mb.Position;
                    }
                    else
                    {
                        _dragging = false;
                        int i = NodeAt(mb.Position);
                        if (!_moved && i >= 0)
                        {
                            Panel.Click(_nodes[i], false);
                        }
                    }

                    break;
                case InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true } rb:
                    int r = NodeAt(rb.Position);
                    if (r >= 0)
                    {
                        Panel.Click(_nodes[r], true);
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
                        QueueRedraw();
                    }

                    int hover = NodeAt(mm.Position);
                    if (hover != _hover)
                    {
                        _hover = hover;
                        Panel.Hover(hover >= 0 ? _nodes[hover] : null);
                        QueueRedraw();
                    }

                    break;
            }
        }
    }
}
