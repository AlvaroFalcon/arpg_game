#nullable enable
using System.Collections.Generic;
using Godot;

namespace ArpgGame.Items;

/// <summary>
/// Inventory art — docs/design/items.md -> "Item art". Item icons live in
/// assets/sprites/items/&lt;base id&gt;.png (32 px per inventory cell, drawn at x1),
/// currency icons in assets/sprites/currency/&lt;id&gt;.png (32x32). Each has a smaller
/// drawing of the same model in its ground/ folder, for the floor. Anything without art
/// falls back to the old coloured box with a name.
/// </summary>
public static class ItemArt
{
    private static readonly Dictionary<string, Texture2D?> Textures = new();
    private static readonly Dictionary<(ulong, int), Texture2D?> Scaled = new();

    public static Texture2D? ForBase(string baseId) => Load($"res://assets/sprites/items/{baseId}.png");

    public static Texture2D? ForItem(EquipmentItem item) => item.Base is { } b ? ForBase(b.Id) : null;

    public static Texture2D? ForCurrency(string id) => Load($"res://assets/sprites/currency/{id}.png");

    public static Texture2D? OnGround(string baseId) => Load($"res://assets/sprites/items/ground/{baseId}.png");

    public static Texture2D? CurrencyOnGround(string id) => Load($"res://assets/sprites/currency/ground/{id}.png");

    /// <summary>The first idle frame of a prop sprite (hideout decorations).</summary>
    public static Texture2D? ForProp(string spritePath) =>
        ResourceLoader.Exists($"res://assets/sprites/{spritePath}.tres")
            ? GD.Load<SpriteFrames>($"res://assets/sprites/{spritePath}.tres")?.GetFrameTexture("idle", 0)
            : null;

    /// <summary>A Mirror Shard of a tier (its colour band's pickup sprite).</summary>
    public static Texture2D? ForShard(int tier) => ForProp($"pickups/{World.RealityTiers.ShardSprite(tier)}");

    private static Texture2D? Load(string path)
    {
        if (!Textures.TryGetValue(path, out Texture2D? texture))
        {
            texture = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
            Textures[path] = texture;
        }

        return texture;
    }

    /// <summary>A copy that fits in <paramref name="size"/> px, for what draws an icon at its native
    /// size (buttons) or below it: enlarged in whole steps so pixels stay square, or shrunk smoothly.</summary>
    public static Texture2D? Fit(Texture2D? source, int size)
    {
        if (source is null)
        {
            return null;
        }

        var key = (source.GetInstanceId(), size);
        if (!Scaled.TryGetValue(key, out Texture2D? result))
        {
            Image? image = source.GetImage();
            if (image is not null && !image.IsEmpty())
            {
                if (image.IsCompressed())
                {
                    image.Decompress();
                }

                float factor = size / (float)Mathf.Max(image.GetWidth(), image.GetHeight());
                bool shrink = factor < 1f;
                factor = shrink ? factor : Mathf.Floor(factor);
                image.Resize(Mathf.Max(1, Mathf.RoundToInt(image.GetWidth() * factor)), Mathf.Max(1, Mathf.RoundToInt(image.GetHeight() * factor)),
                    shrink ? Image.Interpolation.Lanczos : Image.Interpolation.Nearest);
                result = ImageTexture.CreateFromImage(image);
            }

            Scaled[key] = result;
        }

        return result;
    }

    /// <summary>Draws <paramref name="texture"/> as large as it fits in <paramref name="rect"/>,
    /// at a whole-number scale when possible so pixels stay square.</summary>
    public static void DrawFitted(CanvasItem canvas, Texture2D texture, Rect2 rect, Color? modulate = null)
    {
        Vector2 size = texture.GetSize();
        float scale = Mathf.Min(rect.Size.X / size.X, rect.Size.Y / size.Y);
        if (scale >= 1f)
        {
            scale = Mathf.Floor(scale);
        }

        Vector2 drawn = size * scale;
        canvas.DrawTextureRect(texture, new Rect2(rect.GetCenter() - drawn / 2f, drawn), false, modulate ?? Colors.White);
    }
}
