#nullable enable
using Godot;

namespace ArpgGame.UI;

/// <summary>
/// Small life and mana bars floating over the player — docs/design/menus.md ->
/// "Overhead bars". The owner's ask: "so you don't have to keep looking down".
/// A world-space child of the Player (it follows the character; it stands, so
/// <see cref="View3D.DioramaOverlay"/> puts it over the figure in the diorama view),
/// drawn above everything in the world. Turn it off in Settings.
/// </summary>
public partial class OverheadBars : Node2D, View3D.IUpright
{
    private const float Width = 40f;
    private const float LifeH = 4f;
    private const float ManaH = 3f;
    private const float StaminaH = 2f;

    /// <summary>Height above the character's feet, in world pixels.</summary>
    [Export]
    public float Lift = 46f;

    private Player _player = null!;
    private AnimatedSprite2D? _sprite;
    private float _flatLift;
    private float _trail = 1f;

    public override void _Ready()
    {
        _player = GetParent<Player>();
        _sprite = _player.GetNodeOrNull<AnimatedSprite2D>("Sprite");
        ZIndex = 100;
        ZAsRelative = false;
        Position = new Vector2(0f, -Lift);
    }

    public override void _Process(double delta)
    {
        bool on = Core.GameSettings.Get(this)?.OverheadBars ?? true;
        Visible = on && !(_player.Health?.IsDead ?? true) && _player.IsVisibleInTree();
        if (!Visible)
        {
            return;
        }

        // A flat figure (docs/design/art-pipeline.md -> "HD-2D with flat figures") stands
        // its full height above the feet on screen: lift the bars over its head.
        if (_flatLift == 0f && _sprite is not null && _sprite.HasMeta(View3D.VoxelActor.FlatMeta)
            && _sprite.SpriteFrames is { } frames && frames.HasAnimation("idle") && frames.GetFrameTexture("idle", 0) is { } frame)
        {
            _flatLift = Mathf.Max(Lift, frame.GetHeight() * Mathf.Abs(_sprite.GlobalScale.Y) + 10f);
            Position = new Vector2(0f, -_flatLift);
        }

        float life = Fraction(_player.Stats.Life);
        _trail = life > _trail ? life : Mathf.MoveToward(_trail, life, (float)delta * 0.7f);
        QueueRedraw();
    }

    private static float Fraction(Stats.ResourcePool? pool) =>
        pool is null || pool.Max <= 0f ? 0f : Mathf.Clamp(pool.Current / pool.Max, 0f, 1f);

    public override void _Draw()
    {
        bool mana = !_player.Stats.IgnoresResourceCosts && _player.Stats.Mana is not null;
        // Stamina under the mana bar (owner, 2026-10-29: its only place now).
        bool stamina = _player.MaxStamina > 0f;
        float height = LifeH + (mana ? ManaH + 1f : 0f) + (stamina ? StaminaH + 1f : 0f);
        Rid c = GetCanvasItem();
        Ink.Rect(c, new Rect2(-Width / 2f - 2f, -2f, Width + 4f, height + 4f), Ink.Black);

        float life = Fraction(_player.Stats.Life);
        if (_trail > life)
        {
            Ink.Px(c, -Width / 2f, 0f, Width * _trail, LifeH, UiTheme.BadInk);
        }

        // Low life turns the bar pale and back, so it reads at a glance.
        bool alarm = life < 0.3f && Time.GetTicksMsec() / 240 % 2 == 0;
        Ink.Px(c, -Width / 2f, 0f, Width * life, LifeH, alarm ? Ink.Red.Light : Ink.RedLit.Base);
        Ink.Px(c, -Width / 2f, 0f, Width * life, 1f, alarm ? Ink.OnRed : Ink.Red.Light);
        if (mana)
        {
            Ink.Px(c, -Width / 2f, LifeH + 1f, Width * Fraction(_player.Stats.Mana), ManaH, Ink.Blue.Light);
        }

        if (stamina)
        {
            float s = Mathf.Clamp(Mathf.Max(0f, _player.Stamina) / _player.MaxStamina, 0f, 1f);
            float y = LifeH + 1f + (mana ? ManaH + 1f : 0f);
            Ink.Px(c, -Width / 2f, y, Width * s, StaminaH, _player.Exhausted ? Ink.Red.Light : Ink.Ochre.Light);
        }
    }
}
