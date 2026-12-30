#nullable enable
using Godot;

namespace ArpgGame.UI;

/// <summary>
/// Frame-rate readout for debugging — docs/design/menus.md -> "Settings" (Show
/// FPS; F3 toggles it anywhere). Lives under the <see cref="Core.GameSettings"/>
/// autoload so it survives scene changes, on top of every other layer.
/// Shows frames per second, the average frame time and the worst frame of the
/// last second: a hitch (one 80 ms frame among sixty fast ones) barely moves
/// the FPS figure but shows up plainly in the worst-frame number.
/// </summary>
public partial class FpsOverlay : CanvasLayer
{
    private Label _label = null!;
    private float _window;
    private int _frames;
    private float _worst;
    private float _sum;

    public override void _Ready()
    {
        Layer = 128;
        ProcessMode = ProcessModeEnum.Always;
        _label = UiTheme.OverWorld(UiTheme.Label(""));
        _label.Theme = UiTheme.Theme;
        _label.Position = new Vector2(8f, 4f);
        _label.MouseFilter = Control.MouseFilterEnum.Ignore;
        AddChild(_label);
    }

    public override void _Process(double delta)
    {
        float ms = (float)delta * 1000f;
        _frames++;
        _sum += ms;
        _worst = Mathf.Max(_worst, ms);
        _window += (float)delta;
        if (_window < 1f)
        {
            return;
        }

        float fps = _frames / _window;
        float avg = _sum / _frames;
        _label.Text = $"{fps:0} FPS, {avg:0.0} ms, worst {_worst:0.0} ms";
        UiTheme.SetTone(_label, _worst > 50f ? UiTheme.Tone.Bad : _worst > 25f ? UiTheme.Tone.Normal : UiTheme.Tone.Good);
        _window = 0f;
        _frames = 0;
        _sum = 0f;
        _worst = 0f;
    }
}
