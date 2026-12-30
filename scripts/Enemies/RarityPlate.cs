#nullable enable
using System.Linq;
using Godot;

namespace ArpgGame.Enemies;

/// <summary>
/// Rarity readability for a monster — docs/design/endgame.md -> "Monster rarity":
/// a coloured ring on the floor (blue magic, yellow rare, violet unique-rare,
/// pulsing for unique-rares), and above it the generated name, its modifiers
/// and a life bar. Normal monsters show nothing; magic ones show a small bar
/// once hurt. Counter-scaled so the text stays readable on a scaled-up monster.
/// </summary>
public partial class RarityPlate : Node2D
{
    private Enemy _enemy = null!;
    private Header _header = null!;

    public override void _Ready()
    {
        _enemy = GetParent<Enemy>();
        ZIndex = -1;
        _header = new Header { ZIndex = 30, Plate = this };
        AddChild(_header);
    }

    public override void _Process(double delta)
    {
        if (_enemy.Rarity == MonsterRarity.Normal)
        {
            Visible = false;
            return;
        }

        Visible = true;
        Scale = new Vector2(1f / Mathf.Max(0.01f, _enemy.Scale.X), 1f / Mathf.Max(0.01f, _enemy.Scale.Y));
        QueueRedraw();
        _header.QueueRedraw();
    }

    public override void _Draw()
    {
        Color c = MonsterRarities.Color(_enemy.Rarity);
        float r = 16f * _enemy.Scale.X;
        float pulse = _enemy.Rarity == MonsterRarity.Unique ? 0.5f + 0.5f * Mathf.Sin((float)Time.GetTicksMsec() * 0.006f) : 0.6f;
        // Under the feet: voxel models lean over the ground, flat figures stand upright just above it.
        float feet = _enemy.Sprite?.HasMeta(View3D.VoxelActor.FlatMeta) == true ? -5f : 6f;
        DrawSetTransform(new Vector2(0f, feet * _enemy.Scale.Y), 0f, new Vector2(1f, View3D.Diorama.RingSquash));
        DrawCircle(Vector2.Zero, r + 4f, c with { A = 0.18f + 0.12f * pulse });
        DrawArc(Vector2.Zero, r + 4f, 0f, Mathf.Tau, 32, c with { A = 0.85f }, 2.5f);
        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }

    /// <summary>How tall a flat figure stands on screen (it faces the camera, feet on the monster's
    /// origin), so the header clears its head; 0 for voxel models and plain 2D.</summary>
    private float FlatHeight() =>
        _enemy.Sprite is { } sprite && sprite.HasMeta(View3D.VoxelActor.FlatMeta) && View3D.DeathBurst.FrameOf(sprite) is { } frame
            ? frame.GetHeight() * Mathf.Abs(sprite.GlobalScale.Y) : 0f;

    private sealed partial class Header : Node2D, View3D.IUpright
    {
        public RarityPlate Plate = null!;

        public override void _Draw()
        {
            Enemy e = Plate._enemy;
            Color c = MonsterRarities.Color(e.Rarity);
            Rid canvas = GetCanvasItem();
            float top = Mathf.Round(Mathf.Min(-26f * e.Scale.Y - 8f, -Plate.FlatHeight() - 2f));
            const float barW = 56f;
            bool showName = e.Rarity >= MonsterRarity.Rare;

            if (showName || e.LifeFraction < 0.999f)
            {
                UI.Ink.Rect(canvas, new Rect2(-barW / 2f - 2f, top - 2f, barW + 4f, 8f), UI.Ink.Black);
                UI.Ink.Px(canvas, -barW / 2f, top, UI.Ink.Snap(barW * e.LifeFraction), 4f, UI.Ink.RedLit.Base);
            }

            if (!showName)
            {
                return;
            }

            UI.UiTheme.Write(this, new Vector2(-150f, top - 8f), e.ShownName, c, UI.UiTheme.Letter.Text, HorizontalAlignment.Center, 300f, outlined: true);
            string mods = string.Join(", ", e.Mods.Select(m => m.Name));
            if (mods.Length > 0)
            {
                UI.UiTheme.Write(this, new Vector2(-150f, top - 26f), mods, UI.Ink.Quiet, UI.UiTheme.Letter.Text, HorizontalAlignment.Center, 300f, outlined: true);
            }
        }
    }
}
