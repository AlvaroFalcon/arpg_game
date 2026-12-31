#nullable enable
using Godot;
using ArpgGame.View3D;

namespace ArpgGame.Combat;

/// <summary>How a skill's blow or burst looks (docs/design/skill-art.md). Sent in co-op as a byte: add new ones at the end.</summary>
public enum EffectLook : byte
{
    /// <summary>A blow: a cut of steel. A burst: the plain ring of its colour.</summary>
    Plain,
    Stab,
    Ice,
    Lightning,
    Frost,
    Slam,
    Meteor,
}

/// <summary>
/// Puts together what each skill leaves: marks on the floor (<see cref="FloorMark"/>) and the pieces it throws up
/// (<see cref="FxPieces"/>). Only pictures, of the size of what the skill hits; without a 3D view the pieces are left out.
/// </summary>
public static class SkillArt
{
    private static readonly RandomNumberGenerator Rng = new();

    /// <summary>Frost Nova: a wave of frost over the floor, and crystals that shoot up as it passes.</summary>
    public static void FrostNova(Node scene, Vector2 at, float radius)
    {
        FloorMark.Spawn(scene, FloorMark.Look.Frost, at, radius, 1.15f);
        if (FxPieces.Of(scene) is not { } pieces)
        {
            return;
        }

        foreach (float ring in new[] { 0.4f, 0.68f, 0.92f })
        {
            float far = radius * ring;
            int count = Around(far, 34f, 5);
            float turn = Rng.Randf() * Mathf.Tau;
            for (int i = 0; i < count; i++)
            {
                Vector2 spot = at + Vector2.Right.Rotated(turn + Mathf.Tau * (i + Rng.RandfRange(-0.25f, 0.25f)) / count) * far * Rng.RandfRange(0.93f, 1.05f);
                if (Open(scene, spot))
                {
                    pieces.Add(FxPieces.Ice, spot, 0.16f * ring + Rng.Randf() * 0.04f, Rng.RandfRange(0.62f, 0.86f));
                }
            }
        }
    }

    /// <summary>Glacial Hammer: ice along the arc the blow crosses, as the stroke gets there.</summary>
    public static void IceAlong(Node scene, Vector2 at, Vector2 way, float range, float arc, bool back)
    {
        if (FxPieces.Of(scene) is not { } pieces)
        {
            return;
        }

        foreach ((float far, int count) in new[] { (0.86f, 6), (0.55f, 3) })
        {
            for (int i = 0; i < count; i++)
            {
                float u = (i + 0.5f) / count;
                Vector2 spot = at + way.Rotated((u - 0.5f) * arc * 0.94f * (back ? -1f : 1f)) * range * far * Rng.RandfRange(0.94f, 1.05f);
                if (Open(scene, spot))
                {
                    pieces.Add(FxPieces.Ice, spot, 0.02f + 0.1f * u, Rng.RandfRange(0.42f, 0.58f));
                }
            }
        }
    }

    /// <summary>Leap Slam: the floor breaks from the feet outwards, its slabs tip up and stones fly.</summary>
    public static void Slam(Node scene, Vector2 at, float radius)
    {
        FloorMark.Spawn(scene, FloorMark.Look.BrokenGround, at, radius, 1.5f);
        if (FxPieces.Of(scene) is not { } pieces)
        {
            return;
        }

        foreach (float ring in new[] { 0.36f, 0.74f })
        {
            int count = Around(radius * ring, 42f, 5);
            float turn = Rng.Randf() * Mathf.Tau;
            for (int i = 0; i < count; i++)
            {
                Vector2 out_ = Vector2.Right.Rotated(turn + Mathf.Tau * (i + Rng.RandfRange(-0.2f, 0.2f)) / count);
                Vector2 spot = at + out_ * radius * ring * Rng.RandfRange(0.92f, 1.08f);
                if (Open(scene, spot))
                {
                    pieces.Add(FxPieces.Slab, spot, 0.09f * ring, Rng.RandfRange(0.5f, 0.75f), flip: out_.X < 0f);
                }
            }
        }

        Dust(pieces, scene, at, radius * 0.95f, Around(radius, 50f, 6));
        Stones(pieces, at, radius, Around(radius, 50f, 6));
    }

    /// <summary>Sunder: the ground opens from the caster to the end of the lane, over ember, with its slabs thrown to both sides.</summary>
    public static void Split(Node scene, Vector2 from, Vector2 way, float length, float width, float delay)
    {
        FloorMark.Spawn(scene, FloorMark.Look.SplitGround, from, length, 1.5f, way, width);
        if (FxPieces.Of(scene) is not { } pieces)
        {
            return;
        }

        var aside = new Vector2(-way.Y, way.X);
        for (float far = 22f; far < length; far += 21f)
        {
            float wait = delay * far / length;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 spot = from + way * (far + Rng.RandfRange(-6f, 6f)) + aside * side * width * Rng.RandfRange(0.2f, 0.42f);
                if (!Open(scene, spot))
                {
                    continue;
                }

                pieces.Add(FxPieces.Slab, spot, wait, Rng.RandfRange(0.45f, 0.7f), flip: aside.X * side < 0f);
                if (Rng.Randf() < 0.5f)
                {
                    pieces.Add(FxPieces.Stone, spot, wait, 1f, 4f, aside * side * Rng.RandfRange(20f, 60f), Rng.RandfRange(90f, 160f), 420f);
                }

                if (Rng.Randf() < 0.55f)
                {
                    pieces.Add(FxPieces.Dust, spot + aside * side * 5f, wait + 0.05f);
                }
            }
        }
    }

    /// <summary>Meteor, from the cast: the shadow and the ring it will fill, and the rock on its way down.</summary>
    public static void MeteorFalls(Node scene, Vector2 at, float radius, float delay)
    {
        FloorMark.Spawn(scene, FloorMark.Look.Falling, at, radius, delay);
        // The sheet has its rock 9 pixels to the left of the middle, and it comes from the upper right.
        const float high = 430f;
        float time = Mathf.Min(delay, 0.5f);
        var start = new Vector2(high * 0.577f + 9f, 0f);
        if (!Open(scene, at))
        {
            return;
        }

        FxPieces.Of(scene)?.Add(FxPieces.Meteor, at + start, delay - time, time, high, new Vector2(-high * 0.577f / time, 0f), -high / time, flip: false);
    }

    /// <summary>Meteor, when it lands: fire, stones, and ground that stays burning.</summary>
    public static void MeteorLands(Node scene, Vector2 at, float radius)
    {
        FloorMark.Spawn(scene, FloorMark.Look.Burnt, at, radius, 2.4f);
        if (FxPieces.Of(scene) is not { } pieces)
        {
            return;
        }

        if (Open(scene, at))
        {
            pieces.Add(FxPieces.Blast, at + new Vector2(0f, 6f), -FxPieces.Blast.Beat); // already open: the rock was there a frame ago
            Stones(pieces, at, radius, Around(radius, 45f, 6));
        }

        int fires = Around(radius * 0.5f, 66f, 4);
        for (int i = 0; i < fires; i++)
        {
            Vector2 spot = at + Vector2.Right.Rotated(Mathf.Tau * (i + Rng.RandfRange(0.1f, 0.6f)) / fires) * radius * 0.5f;
            if (Open(scene, spot))
            {
                pieces.Add(FxPieces.Blast, spot, 0.05f + 0.12f * i / fires);
            }
        }

        int flames = Around(radius, 38f, 8);
        for (int i = 0; i < flames; i++)
        {
            float ring = i % 3 == 0 ? 0.45f : 0.86f;
            Vector2 spot = at + Vector2.Right.Rotated(Mathf.Tau * (i + Rng.RandfRange(-0.3f, 0.3f)) / flames) * radius * ring * Rng.RandfRange(0.9f, 1.05f);
            if (Open(scene, spot))
            {
                pieces.Add(FxPieces.Fire, spot, 0.12f + Rng.Randf() * 0.15f, Rng.RandfRange(0.7f, 1.5f));
            }
        }
    }

    private static void Dust(FxPieces pieces, Node scene, Vector2 at, float radius, int count)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 out_ = Vector2.Right.Rotated(Mathf.Tau * (i + Rng.RandfRange(-0.3f, 0.3f)) / count);
            if (Open(scene, at + out_ * radius))
            {
                pieces.Add(FxPieces.Dust, at + out_ * radius * 0.7f, 0.06f + Rng.Randf() * 0.05f, velocity: out_ * radius * 0.7f);
            }
        }
    }

    private static void Stones(FxPieces pieces, Vector2 at, float radius, int count)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 out_ = Vector2.Right.Rotated(Rng.Randf() * Mathf.Tau);
            pieces.Add(FxPieces.Stone, at + out_ * radius * 0.2f, Rng.Randf() * 0.05f, 1.5f, 4f, out_ * radius * Rng.RandfRange(0.7f, 1.7f), Rng.RandfRange(120f, 230f), 460f);
        }
    }

    /// <summary>How many pieces go round a circle, one every <paramref name="gap"/> pixels: a grown area is as full as the plain one.</summary>
    private static int Around(float radius, float gap, int least) => Mathf.Clamp(Mathf.RoundToInt(radius * Mathf.Tau / gap), least, 60);

    private static PhysicsPointQueryParameters2D? _point;

    /// <summary>Whether a piece can stand there: not inside a wall, nor over the void outside the level.</summary>
    private static bool Open(Node scene, Vector2 at)
    {
        if (VoxelStage.Of(scene)?.IsBuilt(at) == false)
        {
            return false;
        }

        _point ??= new PhysicsPointQueryParameters2D { CollisionMask = CollisionLayers.World };
        _point.Position = at;
        return scene is not Node2D world || world.GetWorld2D().DirectSpaceState.IntersectPoint(_point, 1).Count == 0;
    }
}
