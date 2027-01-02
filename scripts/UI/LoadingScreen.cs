#nullable enable
using Godot;

namespace ArpgGame.UI;

/// <summary>
/// The loading screen between scenes — docs/design/menus.md -> "Loading screen".
/// Shown before the scene change starts (so the frozen frame of a heavy load — a
/// reality generating its cavern and building the voxel world — is never seen),
/// held until the new scene has run a few frames, then faded out. It lives on the
/// tree root, so it survives the change.
/// </summary>
public partial class LoadingScreen : CanvasLayer
{
    private const float MinimumSeconds = 0.45f;
    private const float FadeSeconds = 0.35f;

    private Control _root = null!;
    private Spinner _spinner = null!;

    public static void Go(SceneTree tree, string path, string title, string subtitle)
    {
        var screen = new LoadingScreen { Name = "LoadingScreen" };
        tree.Root.AddChild(screen);
        screen.Build(title, subtitle);
        screen.Run(path);
    }

    private void Build(string title, string subtitle)
    {
        Layer = 128;
        ProcessMode = ProcessModeEnum.Always;
        _root = UiTheme.FullRect(this);
        _root.MouseFilter = Control.MouseFilterEnum.Stop;
        var back = new ColorRect { Color = Ink.Hex("0d0a0b"), MouseFilter = Control.MouseFilterEnum.Ignore };
        _root.AddChild(back);
        back.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        CenterContainer center = UiTheme.Center(_root);
        VBoxContainer box = UiTheme.VBox(center, 8);
        _spinner = new Spinner(48f) { SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
        box.AddChild(UiTheme.Label(title, UiTheme.Letter.Title, align: HorizontalAlignment.Center));
        box.AddChild(UiTheme.Label(subtitle, UiTheme.Letter.Text, UiTheme.Tone.Dim, HorizontalAlignment.Center));
        UiTheme.Gap(box, 12f);
        box.AddChild(_spinner);
    }

    private async void Run(string path)
    {
        SceneTree tree = GetTree();
        ulong started = Time.GetTicksMsec();
        // Let the screen draw before the (blocking) load starts.
        await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        tree.ChangeSceneToFile(path);
        // The new scene builds in its _Ready; give it a few frames to settle.
        for (int i = 0; i < 4; i++)
        {
            await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }

        await View3D.FxWarmup.Run(tree); // only when the title screen was skipped
        float waited = (Time.GetTicksMsec() - started) / 1000f;
        if (waited < MinimumSeconds)
        {
            await ToSignal(tree.CreateTimer(MinimumSeconds - waited, processAlways: true, ignoreTimeScale: true), SceneTreeTimer.SignalName.Timeout);
        }

        if (OS.IsDebugBuild())
        {
            GD.Print($"[LOADING] {path} ready after {Time.GetTicksMsec() - started} ms");
        }

        Tween fade = CreateTween();
        fade.TweenProperty(_root, "modulate:a", 0f, FadeSeconds);
        fade.TweenCallback(Callable.From(QueueFree));
    }
}
