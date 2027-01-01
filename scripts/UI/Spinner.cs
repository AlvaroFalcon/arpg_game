#nullable enable
using Godot;

namespace ArpgGame.UI;

/// <summary>A ring of eight drops, the fresh one walking round, for anything that takes more than a moment
/// (docs/design/menus.md -> "Look": slow actions show progress).</summary>
public partial class Spinner : Control
{
    private int _step;
    private float _t;

    public Spinner(float size = 28f)
    {
        CustomMinimumSize = new Vector2(size, size);
        MouseFilter = MouseFilterEnum.Ignore;
        ProcessMode = ProcessModeEnum.Always;
    }

    public Spinner() : this(28f)
    {
    }

    public override void _Process(double delta)
    {
        _t += (float)delta * 9f;
        if ((int)_t % 8 != _step)
        {
            _step = (int)_t % 8;
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        Vector2 centre = Size / 2f;
        float radius = Mathf.Min(Size.X, Size.Y) * 0.38f, drop = Mathf.Max(Ink.U * 2f, Ink.Snap(radius * 0.4f));
        for (int i = 0; i < 8; i++)
        {
            int age = (_step - i + 8) % 8;
            Vector2 at = Ink.Snap(centre + Vector2.Up.Rotated(Mathf.Tau * i / 8f) * radius - Vector2.One * drop / 2f);
            Ink.Px(GetCanvasItem(), at.X, at.Y, drop, drop, age == 0 ? Ink.Red.Light : age < 3 ? Ink.Red.Base : Ink.Knot);
        }
    }
}
