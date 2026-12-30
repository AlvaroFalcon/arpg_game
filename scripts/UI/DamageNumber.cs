#nullable enable
using Godot;
using ArpgGame.Combat;

namespace ArpgGame.UI;

/// <summary>Who a damage number belongs to — it decides the style (docs/design/menus.md
/// -> "Damage numbers").</summary>
public enum DamageNumberKind : byte
{
    /// <summary>The local player's hit (or an unattributed one): full emphasis.</summary>
    Own,

    /// <summary>Damage over time (ignite, poison) or an explosion: a small row that sums its ticks.</summary>
    Tick,

    /// <summary>Damage the local player takes: red, beside the character, never in a column.</summary>
    Incoming,
}

/// <summary>The qualities of one hit a number can show on its tag line. Only what the
/// game already resolves per hit: the crit roll and the ailments the hit applied.</summary>
[System.Flags]
public enum HitTag : byte
{
    None = 0,
    Critical = 1,
    Ignite = 2,
    Chill = 4,
    Shock = 8,
    Freeze = 16,
}

/// <summary>Everything a damage number shows about one hit.</summary>
public struct DamageHit
{
    public float Amount;
    public DamageType Type;
    public HitTag Tags;
    public Texture2D? Icon;
    public DamageNumberKind Kind;

    /// <summary>A large share of an elite's or a boss's life: shown big like a crit.</summary>
    public bool Heavy;

    /// <summary>The target is an elite or a boss: its hits keep full emphasis in a crowd.</summary>
    public bool Important;

    /// <summary>Colour override (ticks: the ailment's colour).</summary>
    public Color? Tint;

    /// <summary>Text instead of a number ("Avoided").</summary>
    public string? Word;
}

/// <summary>
/// One line of a damage-number column (docs/design/menus.md -> "Damage numbers"): an
/// optional skill icon, an optional tag line ("Critical Ignite"), and the number, on a
/// red brush stroke when it is a big crit (an ink one when it is only big). Drawn in screen
/// pixels by <see cref="_Draw"/>; <see cref="DamageNumberLayer"/> owns every row,
/// moves them, scales them against the camera zoom and pools them (a finished row
/// hides and waits to be reused: docs/design/performance.md -> "Mass deaths").
/// No Label, no theme lookups: one canvas item per row, redrawn only while its
/// stroke is being laid.
/// </summary>
[GlobalClass]
public partial class DamageNumber : Node2D
{
    // --- what the row shows (set by Configure) ---------------------------------------
    public DamageNumberKind Kind { get; private set; }
    public HitTag Tags { get; private set; }
    public DamageType Type { get; private set; }
    public float Amount { get; private set; }
    public string Text { get; private set; } = "";
    public string TagText { get; private set; } = "";

    /// <summary>Big style: huge number, punch, brush stroke.</summary>
    public bool Big { get; private set; }

    /// <summary>A crit shown without the stroke (Compact, or too many big hits at once).</summary>
    public bool Medium { get; private set; }

    public Texture2D? Icon { get; private set; }

    /// <summary>How many hits this row has summed (merged ticks or rapid small hits).</summary>
    public int Merged { get; private set; }

    // --- animation state (driven by DamageNumberLayer) -----------------------------
    internal DamageNumberLayer.Column? Column;
    internal float Age;

    /// <summary>Seconds since the row started (merges reset <see cref="Age"/>, not this).</summary>
    internal float Since;
    internal float Life;
    internal float Y;
    internal float TargetY;
    internal bool Leaving;
    internal float LeaveAge;
    internal Vector2 WorldAnchor;

    /// <summary>Height of the row in screen pixels (for stacking).</summary>
    internal float Height;

    private Color _color;
    private UiTheme.Letter _letter;
    private float _size;
    private float _textWidth;
    private bool _showTags;
    private bool _rightAlign;
    private float _flash;

    private const float TagHeight = UiTheme.LineHeight;

    /// <summary>How long the brush takes to cross.</summary>
    private const float StrokeTime = 0.1f;

    internal void Configure(in DamageHit hit, bool big, bool medium, bool full, bool crowd = false)
    {
        Kind = hit.Kind;
        Tags = hit.Tags;
        Type = hit.Type;
        Amount = hit.Amount;
        Big = big;
        Medium = medium && !big;
        Merged = 1;
        Icon = full && hit.Kind == DamageNumberKind.Own ? hit.Icon : null;
        _showTags = full && hit.Kind == DamageNumberKind.Own && hit.Tags != HitTag.None;
        _rightAlign = hit.Kind == DamageNumberKind.Incoming;
        bool crit = (hit.Tags & HitTag.Critical) != 0;

        _color = hit.Kind switch
        {
            DamageNumberKind.Incoming => hit.Word is null ? UiTheme.DamageTaken : Ink.White,
            DamageNumberKind.Tick => hit.Tint ?? Ink.Quiet,
            _ => crit && big ? Ink.OnRed : crit ? UiTheme.DamageCrit : UiTheme.DamageColor(hit.Type),
        };

        // Only the letters' own sizes: a pixel of a number is as big as any other pixel.
        _letter = hit.Kind switch
        {
            DamageNumberKind.Incoming => hit.Heavy ? UiTheme.Letter.Figure : hit.Word is null ? UiTheme.Letter.Lead : UiTheme.Letter.Text,
            DamageNumberKind.Tick => UiTheme.Letter.Text,
            _ => big ? UiTheme.Letter.Figure : Medium || !crowd ? UiTheme.Letter.Lead : UiTheme.Letter.Text,
        };
        _size = _letter switch { UiTheme.Letter.Figure => UiTheme.FigureSize, UiTheme.Letter.Lead => UiTheme.LeadSize, _ => UiTheme.TextSize };

        Life = big ? 1.35f : hit.Kind == DamageNumberKind.Tick ? 0.9f : hit.Kind == DamageNumberKind.Incoming ? 0.95f : 1.0f;
        TagText = _showTags ? TagLine(hit.Tags) : "";
        SetText(hit.Word ?? Format(hit.Amount));
        Height = _size + 4f + (_showTags ? TagHeight - 4f : 0f);
        Age = 0f;
        Since = 0f;
        LeaveAge = 0f;
        Leaving = false;
        _flash = big ? StrokeTime : 0f;
        QueueRedraw();
    }

    /// <summary>Adds a merged hit or tick: the row shows the running total and pops again.</summary>
    internal void Add(float amount, float holdFrom)
    {
        Amount += amount;
        Merged++;
        SetText(Format(Amount));
        Age = Mathf.Min(Age, holdFrom);
        QueueRedraw();
    }

    private void SetText(string text)
    {
        Text = text;
        _textWidth = UiTheme.Measure(text, _letter);
    }

    /// <summary>"Critical Ignite Chill" — in the order a player reads importance.</summary>
    public static string TagLine(HitTag tags)
    {
        if (tags == HitTag.None)
        {
            return "";
        }

        var parts = new System.Collections.Generic.List<string>(4);
        if ((tags & HitTag.Critical) != 0)
        {
            parts.Add("Critical");
        }

        if ((tags & HitTag.Freeze) != 0)
        {
            parts.Add("Freeze");
        }
        else if ((tags & HitTag.Chill) != 0)
        {
            parts.Add("Chill");
        }

        if ((tags & HitTag.Ignite) != 0)
        {
            parts.Add("Ignite");
        }

        if ((tags & HitTag.Shock) != 0)
        {
            parts.Add("Shock");
        }

        return string.Join(" ", parts);
    }

    public static string Format(float amount)
    {
        float a = Mathf.Max(0f, amount);
        return a >= 1e6f ? $"{a / 1e6f:0.0}M" : a >= 100000f ? $"{a / 1000f:0}k" : Mathf.RoundToInt(a).ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>Per-frame animation; returns false when the row is finished.</summary>
    internal bool Step(float dt, float inv, Vector2 anchor)
    {
        Age += dt;
        Since += dt;
        if (Leaving)
        {
            LeaveAge += dt;
        }

        if (_flash > 0f)
        {
            _flash = Mathf.Max(0f, _flash - dt);
            QueueRedraw();
        }

        float fadeStart = Life - 0.3f;
        float a = Age < fadeStart ? 1f : 1f - (Age - fadeStart) / 0.3f;
        if (Leaving)
        {
            a = Mathf.Min(a, 0.7f * (1f - LeaveAge / 0.16f));
        }

        if (a <= 0f)
        {
            return false;
        }

        float punch = 1f;
        if (Big && Age < 0.16f)
        {
            float t = Age / 0.16f;
            punch = 1f + 0.8f * (1f - t) * (1f - t);
        }
        else if (Age < 0.08f && Kind != DamageNumberKind.Tick)
        {
            punch = 1f + 0.25f * (1f - Age / 0.08f);
        }

        float k = 1f - Mathf.Exp(-18f * dt);
        Y = Mathf.Lerp(Y, TargetY, k);
        float drift = Leaving ? -10f * LeaveAge / 0.16f : Column is null ? -40f * Age / Life : 0f;
        Position = anchor + new Vector2(0f, (Y + drift) * inv);
        Scale = new Vector2(inv * punch, inv * punch);
        Modulate = new Color(1f, 1f, 1f, Mathf.Clamp(a, 0f, 1f));
        return true;
    }

    public override void _Draw()
    {
        Rid c = GetCanvasItem();
        float x = 0f;
        if (Icon is not null)
        {
            float side = Big ? 32f : Medium ? 24f : 20f;
            Ink.Rect(c, new Rect2(-2f, -side / 2f - 2f, side + 4f, side + 4f), UiTheme.NumberOutline);
            DrawTextureRect(Items.ItemArt.Fit(Icon, (int)side) ?? Icon, new Rect2(0f, -side / 2f, side, side), false);
            x = side + 8f;
        }

        if (_rightAlign)
        {
            x = -_textWidth;
        }

        if (Big)
        {
            // One stroke, laid from the left as the number lands: red for a crit, ink for any other big hit.
            bool crit = (Tags & HitTag.Critical) != 0;
            float across = 1f - _flash / StrokeTime;
            Ink.Stroke(c, new Rect2(x - 14f, -20f, Mathf.Max(20f, (_textWidth + 44f) * across), 40f), crit ? Ink.Red : Ink.Ramp.Flat(Ink.Black), 5 + Text.Length, 14f);
        }

        UiTheme.Write(this, new Vector2(x, Ink.Snap(_size * 0.34f)), Text, _color, _letter, outlined: !Big);
        if (_showTags)
        {
            DrawTags(new Vector2(x + 2f, Big ? -26f : -_size * 0.5f - 4f));
        }
    }

    private void DrawTags(Vector2 at)
    {
        float x = at.X;
        foreach (string word in TagText.Split(' '))
        {
            Color color = word switch
            {
                "Critical" => UiTheme.DamageCrit,
                "Ignite" => UiTheme.DamageFire,
                "Chill" or "Freeze" => UiTheme.DamageCold,
                "Shock" => UiTheme.DamageLightning,
                _ => Ink.White,
            };
            UiTheme.Write(this, new Vector2(x, at.Y), word, color, outlined: true);
            x += UiTheme.Measure(word) + 8f;
        }
    }
}
