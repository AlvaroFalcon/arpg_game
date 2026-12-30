#nullable enable
using System;
using System.Collections.Generic;
using Godot;
using ArpgGame.Items;

namespace ArpgGame.UI;

/// <summary>One line of the loot feed: what was picked up. Lines with the same
/// <see cref="Key"/> that arrive while one is still showing merge into it (gold piles add up).</summary>
public readonly record struct LootEntry(string Key, Texture2D? Icon, string Name, Color Color, long Count);

/// <summary>
/// The loot feed's bus — docs/design/menus.md -> "Loot feed". Whatever this machine's player
/// picks up is reported here and every <see cref="LootFeedView"/> in the scene shows it.
/// Anything can be reported (an icon, a name, a colour, a count); gold and crafting
/// currency are wired today. Static like <see cref="Core.GameEvents"/>: with no view
/// listening (tests run scenes directly) a report costs a null check.
/// </summary>
public static class LootFeed
{
    public static event Action<LootEntry>? Reported;

    public static void Report(LootEntry entry) => Reported?.Invoke(entry);

    public static void Gold(Node context, long amount)
    {
        if (amount > 0)
        {
            Report(new LootEntry("gold", ItemArt.ForCurrency("gold"), "Gold", Ink.Ochre.Light, amount));
        }
    }

    public static void Currency(Node context, string id, int count)
    {
        if (Crafting.Find(id) is { } c && count > 0)
        {
            Report(new LootEntry(c.Id, ItemArt.ForCurrency(c.Id), c.Name, c.Color, count));
        }
    }

    /// <summary>A piece of gear (not wired yet: the bag shows it; kept for when the feed should).</summary>
    public static void Item(Node context, EquipmentItem item) =>
        Report(new LootEntry($"item:{item.GetInstanceId()}", ItemArt.ForItem(item), item.Descriptor.DisplayName, UiTheme.RarityColor(item.Rarity), 1));
}

/// <summary>
/// The loot feed on the left of the screen (the owner's sketch, 2026-10-29): one line per
/// pickup, its icon and its name on a stroke of ink, sliding in from the left edge, staying a
/// few seconds and sliding back out to the left. Lines under a leaving one move up to close
/// the gap. A repeat of a showing line (more gold) adds to its count and starts its timer again.
/// </summary>
public partial class LootFeedView : Control
{
    public const float RowWidth = 270f;
    public const float RowHeight = 34f;
    public const float RowGap = 6f;
    public const int MaxRows = 6;

    /// <summary>How long a line stays before it slides out.</summary>
    public const float Hold = 4f;

    private const float SlideIn = 0.28f;
    private const float SlideOut = 0.32f;

    private readonly List<Row> _rows = new();
    private bool _preview;

    /// <summary>The names on the lines showing now, top to bottom (tests).</summary>
    public IEnumerable<string> Lines
    {
        get
        {
            foreach (Row r in _rows)
            {
                yield return r.Text;
            }
        }
    }

    public override void _EnterTree() => LootFeed.Reported += OnReported;

    public override void _ExitTree() => LootFeed.Reported -= OnReported;

    public override void _Ready()
    {
        Name = "LootFeed";
        MouseFilter = MouseFilterEnum.Ignore;
        CustomMinimumSize = new Vector2(RowWidth, MaxRows * (RowHeight + RowGap));
        Size = CustomMinimumSize;
    }

    /// <summary>The HUD editor shows two sample lines while it is open.</summary>
    public void SetPreview(bool on)
    {
        _preview = on;
        if (on && _rows.Count == 0)
        {
            Add(new LootEntry("preview_gold", ItemArt.ForCurrency("gold"), "Gold", Ink.Ochre.Light, 120));
            Add(new LootEntry("preview_orb", ItemArt.ForCurrency("ash_orb"), "Picked-up loot shows here", Ink.Quiet, 1));
        }
    }

    private void OnReported(LootEntry entry)
    {
        if (!IsInsideTree())
        {
            return;
        }

        foreach (Row row in _rows)
        {
            if (row.Entry.Key == entry.Key && !row.Leaving)
            {
                row.Merge(entry.Count);
                return;
            }
        }

        Add(entry);
    }

    private void Add(LootEntry entry)
    {
        // Too many: the oldest still sitting there leaves early.
        int staying = 0;
        foreach (Row r in _rows)
        {
            staying += r.Leaving ? 0 : 1;
        }

        if (staying >= MaxRows)
        {
            foreach (Row r in _rows)
            {
                if (!r.Leaving)
                {
                    r.Leave();
                    break;
                }
            }
        }

        var row = new Row(entry) { Size = new Vector2(RowWidth, RowHeight) };
        AddChild(row);
        row.Position = new Vector2(-RowWidth - 20f, SlotY(_rows.Count));
        _rows.Add(row);
    }

    private static float SlotY(int index) => index * (RowHeight + RowGap);

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        int slot = 0;
        for (int i = 0; i < _rows.Count; i++)
        {
            Row row = _rows[i];
            row.Tick(dt, _preview);
            if (row.Gone)
            {
                row.QueueFree();
                _rows.RemoveAt(i);
                i--;
                continue;
            }

            // In and out along x; lines close up along y once a leaving one is gone.
            float targetY = SlotY(slot++);
            float y = Mathf.MoveToward(row.Position.Y, targetY, dt * 220f);
            row.Position = new Vector2(row.SlideX, y);
        }
    }

    private sealed partial class Row : Control
    {
        public LootEntry Entry { get; private set; }
        private float _age;
        private float _leaveAge = -1f;
        private float _pulse;

        public Row(LootEntry entry)
        {
            Entry = entry;
            MouseFilter = MouseFilterEnum.Ignore;
        }

        public bool Leaving => _leaveAge >= 0f;

        public bool Gone => Leaving && _leaveAge >= SlideOut;

        public string Text => Entry.Count > 1 || Entry.Key == "gold" ? $"{Entry.Name} {CountText}" : Entry.Name;

        private string CountText => Entry.Key == "gold" ? $"+{Entry.Count:N0}" : $"{Entry.Count:N0}";

        /// <summary>Where the line sits along x: sliding in from the left, then back out.</summary>
        public float SlideX
        {
            get
            {
                float hidden = -RowWidth - 20f;
                if (Leaving)
                {
                    float t = Mathf.Clamp(_leaveAge / SlideOut, 0f, 1f);
                    return Mathf.Lerp(0f, hidden, t * t);
                }

                float k = Mathf.Clamp(_age / SlideIn, 0f, 1f);
                return Mathf.Lerp(hidden, 0f, 1f - Mathf.Pow(1f - k, 3f));
            }
        }

        public void Merge(long count)
        {
            Entry = Entry with { Count = Entry.Count + count };
            _age = Mathf.Min(_age, SlideIn);
            _pulse = 1f;
            QueueRedraw();
        }

        public void Leave()
        {
            if (!Leaving)
            {
                _leaveAge = 0f;
            }
        }

        public void Tick(float dt, bool hold)
        {
            _age += dt;
            _pulse = Mathf.MoveToward(_pulse, 0f, dt * 3f);
            if (Leaving)
            {
                _leaveAge += dt;
            }
            else if (_age > SlideIn + Hold && !hold)
            {
                Leave();
            }

            if (_pulse > 0f)
            {
                QueueRedraw();
            }
        }

        public override void _Draw()
        {
            Rid c = GetCanvasItem();
            Color name = Ink.Calm(Entry.Color);
            bool counted = Entry.Count > 1 || Entry.Key == "gold";
            const float side = 28f, words = 12f + side + 12f;
            float wide = UiTheme.Measure(Entry.Name), end = words + wide + (counted ? 8f + UiTheme.Measure(CountText) : 0f);
            // Ink from the edge of the screen, as long as the words need.
            Ink.Stroke(c, new Rect2(-24f, 0f, end + 24f + 28f, Size.Y), Ink.Ramp.Flat(Ink.Black), 41 + Entry.Name.Length, 20f);
            var frame = new Rect2(12f, (Size.Y - side) / 2f, side, side);
            Ink.Rect(c, frame, Ink.Raised);
            if (Entry.Icon is { } icon)
            {
                ItemArt.DrawFitted(this, ItemArt.Fit(icon, (int)side - 4) ?? icon, frame.Grow(-2f));
            }

            float baseline = Size.Y / 2f + 6f;
            UiTheme.Write(this, new Vector2(words, baseline), Entry.Name, name.Lerp(Ink.White, _pulse));
            if (counted)
            {
                UiTheme.Write(this, new Vector2(words + wide + 8f, baseline), CountText, Ink.White);
            }
        }
    }
}
