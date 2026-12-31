#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace ArpgGame.UI;

/// <summary>
/// HUD edit mode — docs/design/menus.md -> "HUD layout editor". Opened from the
/// pause menu: the game stays paused, every movable HUD panel gets a labelled
/// frame that can be dragged anywhere on screen, and "Done" (or Esc) saves the
/// layout. "Reset layout" puts everything back where it started.
/// </summary>
public partial class HudEditor : CanvasLayer
{
    public event Action? Closed;

    private readonly List<(HudMovable Movable, Panel Frame, Label Name)> _frames = new();
    private HudMovable? _dragging;
    private HudMovable? _resizing;
    private float _resizeStartScale;
    private float _resizeStartDistance;
    private Vector2 _resizeCenter;
    private Control _root = null!;
    private readonly StyleBox _idle = Frame(Ink.Black with { A = 0.35f }, Ink.Quiet), _hot = Frame(Ink.Red.Base with { A = 0.35f }, Ink.Red.Light);

    public override void _Ready()
    {
        Layer = 110;
        ProcessMode = ProcessModeEnum.Always;
        _root = UiTheme.FullRect(this);
        _root.MouseFilter = Control.MouseFilterEnum.Ignore;
        _root.AddChild(new ColorRect { Color = Ink.Black with { A = 0.35f }, MouseFilter = Control.MouseFilterEnum.Ignore, AnchorRight = 1f, AnchorBottom = 1f });

        foreach (HudMovable m in GetTree().GetNodesInGroup(HudLayout.Group).OfType<HudMovable>())
        {
            if (!IsInstanceValid(m.Target) || !m.IsSettled)
            {
                continue;
            }

            m.Preview?.Invoke(true);
            var frame = new Panel { MouseFilter = Control.MouseFilterEnum.Stop, MouseDefaultCursorShape = Control.CursorShape.Move, TooltipText = "" };
            frame.AddThemeStyleboxOverride("panel", _idle);
            Label name = UiTheme.OverWorld(UiTheme.Label(m.Label));
            name.MouseFilter = Control.MouseFilterEnum.Ignore;
            name.Position = new Vector2(8f, 4f);
            frame.AddChild(name);
            HudMovable movable = m;

            // Resize grip in the bottom-right corner (the mouse wheel works too).
            var grip = new Panel { MouseFilter = Control.MouseFilterEnum.Stop, MouseDefaultCursorShape = Control.CursorShape.Fdiagsize, CustomMinimumSize = new Vector2(14f, 14f), Size = new Vector2(14f, 14f) };
            grip.AddThemeStyleboxOverride("panel", new InkBox((c, r) =>
            {
                // Three steps of a corner.
                for (int i = 0; i < 3; i++)
                {
                    Ink.Px(c, r.End.X - 4f - i * 4f, r.End.Y - 4f - (2 - i) * 4f, 4f + i * 4f, 4f, Ink.White);
                }
            }, 0f, 0f));
            grip.SetAnchorsPreset(Control.LayoutPreset.BottomRight, true);
            grip.OffsetLeft = -16f;
            grip.OffsetTop = -16f;
            grip.OffsetRight = -2f;
            grip.OffsetBottom = -2f;
            grip.GuiInput += e => OnGripInput(movable, grip, e);
            frame.AddChild(grip);
            frame.GuiInput += e => OnFrameInput(movable, frame, e);
            frame.MouseEntered += () => frame.AddThemeStyleboxOverride("panel", _hot);
            frame.MouseExited += () =>
            {
                if (_dragging != movable)
                {
                    frame.AddThemeStyleboxOverride("panel", _idle);
                }
            };
            _root.AddChild(frame);
            _frames.Add((m, frame, name));
        }

        // The instructions, in the middle of the screen, where no HUD panel lives by default.
        var bar = new PanelContainer();
        bar.AddThemeStyleboxOverride("panel", UiTheme.Blot(24f, 24f, 45));
        _root.AddChild(bar);
        bar.SetAnchorsPreset(Control.LayoutPreset.Center, true);
        bar.GrowHorizontal = Control.GrowDirection.Both;
        bar.OffsetLeft = bar.OffsetRight = 0f;
        bar.OffsetTop = bar.OffsetBottom = -100f;
        HBoxContainer row = UiTheme.HBox(bar, 16);
        VBoxContainer text = UiTheme.VBox(row, 4);
        text.AddChild(UiTheme.Label("Edit HUD", UiTheme.Letter.Head));
        text.AddChild(UiTheme.Label("Drag a panel to move it, drag its corner or turn the wheel to resize it", UiTheme.Letter.Text, UiTheme.Tone.Dim));
        InkButton reset = UiTheme.Button("Reset layout", ResetLayout, 140f), done = UiTheme.PrimaryButton("Done", Finish, 100f);
        reset.SizeFlagsVertical = done.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        row.AddChild(reset);
        row.AddChild(done);
        UiTheme.FocusLater(done);
        PlaceFrames();
    }

    private static StyleBox Frame(Color fill, Color border) => new InkBox((c, r) =>
    {
        Ink.Rect(c, r, fill);
        Ink.Frame(c, r, border);
    }, 0f, 0f);

    public override void _Process(double delta)
    {
        PlaceFrames();
        if (Input.IsActionJustPressed("ui_cancel"))
        {
            Finish();
        }
    }

    /// <summary>Frames follow their panels (which can change size, e.g. the skill row).</summary>
    private void PlaceFrames()
    {
        foreach ((HudMovable m, Panel frame, Label name) in _frames)
        {
            if (!IsInstanceValid(m) || !IsInstanceValid(m.Target))
            {
                frame.Visible = false;
                continue;
            }

            name.Text = Mathf.Abs(m.Scale - 1f) < 0.01f ? m.Label : $"{m.Label}, {Mathf.RoundToInt(m.Scale * 100f)}%";

            Rect2 r = m.Target.GetGlobalRect();
            if (r.Size.X < 60f || r.Size.Y < 24f)
            {
                // Tiny or empty panels still get a grabbable frame.
                r = new Rect2(r.Position, new Vector2(Mathf.Max(r.Size.X, 160f), Mathf.Max(r.Size.Y, 28f)));
            }

            frame.Position = r.Position - Vector2.One * 4f;
            frame.Size = r.Size + Vector2.One * 8f;
        }
    }

    private void OnFrameInput(HudMovable movable, Panel frame, InputEvent e)
    {
        switch (e)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } button:
                _dragging = button.Pressed ? movable : null;
                frame.AddThemeStyleboxOverride("panel", button.Pressed ? _hot : _idle);
                frame.AcceptEvent();
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown, Pressed: true } wheel:
                movable.SetScale(movable.Scale + (wheel.ButtonIndex == MouseButton.WheelUp ? 0.05f : -0.05f));
                PlaceFrames();
                frame.AcceptEvent();
                break;
            case InputEventMouseMotion motion when _dragging == movable:
                movable.MoveBy(motion.Relative, _root.Size);
                PlaceFrames();
                frame.AcceptEvent();
                break;
        }
    }

    /// <summary>Corner drag: panels scale around their centre, so the size follows the
    /// mouse's distance from the centre and the corner stays under the cursor.</summary>
    private void OnGripInput(HudMovable movable, Panel grip, InputEvent e)
    {
        Vector2 mouse = _root.GetGlobalMousePosition();
        switch (e)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } button:
                if (button.Pressed)
                {
                    _resizing = movable;
                    _resizeCenter = movable.Target.GetGlobalRect().GetCenter();
                    _resizeStartScale = movable.Scale;
                    _resizeStartDistance = Mathf.Max(8f, mouse.DistanceTo(_resizeCenter));
                }
                else
                {
                    _resizing = null;
                }

                grip.AcceptEvent();
                break;
            case InputEventMouseMotion when _resizing == movable:
                movable.SetScale(_resizeStartScale * mouse.DistanceTo(_resizeCenter) / _resizeStartDistance);
                PlaceFrames();
                grip.AcceptEvent();
                break;
        }
    }

    private void ResetLayout()
    {
        HudLayout.Reset();
        foreach ((HudMovable m, Panel _, Label _) in _frames)
        {
            if (IsInstanceValid(m))
            {
                m.ResetPosition();
            }
        }

        PlaceFrames();
    }

    private void Finish()
    {
        HudLayout.Save();
        foreach ((HudMovable m, Panel _, Label _) in _frames)
        {
            if (IsInstanceValid(m))
            {
                m.Preview?.Invoke(false);
            }
        }

        Closed?.Invoke();
        QueueFree();
    }
}
