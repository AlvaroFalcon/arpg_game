#nullable enable
using System.Linq;
using Godot;
using ArpgGame.Characters;
using ArpgGame.Core;

namespace ArpgGame.UI;

/// <summary>
/// The ascendancy altar — docs/design/classes.md -> "Ascendancies". Locked
/// until the tier-5 reality boss falls (4 points; tier 12 adds 2). The first
/// visit picks one of the class's ascendancies for good; after that, points go
/// into its eight nodes. A node can be refunded for gold.
/// </summary>
public partial class AscendancyPanel : ModalPanel
{
    public Player Player { get; set; } = null!;

    protected override string Title => "Altar of Ascension";

    public override string? StationUid => "altar";

    protected override Vector2 FrameSize => new(1000f, 0f);

    private VBoxContainer _content = null!;

    /// <summary>How long the first click on "Become a ..." stays armed.</summary>
    public const double ConfirmSeconds = 3.0;

    private string? _pending;
    private ulong _pendingUntilMs;

    /// <summary>The ascendancy whose button is waiting for its second click, if any.</summary>
    public string? PendingChoice => _pending;

    private CharacterData? Character => CharacterBuild.Of(Player)?.Data ?? Profile.Get(this)?.Active;

    public static long RefundCost(CharacterData c) => 50 + c.Level * 5;

    protected override void Build(VBoxContainer body)
    {
        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(960f, 0f), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        body.AddChild(scroll);
        _content = UiTheme.VBox(scroll, 12);
        _content.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        // As tall as what it shows, up to what fits on the screen.
        _content.MinimumSizeChanged += () => scroll.CustomMinimumSize = new Vector2(960f, Mathf.Min(552f, _content.GetCombinedMinimumSize().Y));
    }

    public override void Refresh()
    {
        ClearChildren(_content);
        if (Character is not { } c)
        {
            return;
        }

        if (c.AscendancyPoints <= 0)
        {
            _content.AddChild(UiTheme.Label("The altar is dormant", UiTheme.Letter.Lead));
            _content.AddChild(UiTheme.Wrapped($"Defeat the boss of an Altered Reality of tier {AscendancyCatalog.Tier1Unlock} or higher to earn your first {AscendancyCatalog.FirstPoints} ascendancy points. A tier {AscendancyCatalog.Tier2Unlock} boss grants {AscendancyCatalog.SecondPoints} more.", 920f, UiTheme.Tone.Dim));
            AddChoices(c, false);
            return;
        }

        if (c.AscendancyDef is null)
        {
            _content.AddChild(UiTheme.Label($"Choose your path, {c.Class.Name}. This choice is permanent.", UiTheme.Letter.Lead));
            _content.AddChild(UiTheme.Wrapped("The altar reflects who you could have been in other realities. Choose one and you become it, face and all.", 920f, UiTheme.Tone.Dim));
            AddChoices(c, true);
            return;
        }

        AscendancyDefinition def = c.AscendancyDef;
        HBoxContainer columns = UiTheme.HBox(_content, 40);
        VBoxContainer who = UiTheme.VBox(columns, 8);
        who.CustomMinimumSize = new Vector2(200f, 0f);
        Control face = UiTheme.Portrait(def.Sprite, 128f);
        face.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        who.AddChild(face);
        UiTheme.Gap(who, 4f);
        who.AddChild(UiTheme.Label(def.Name, UiTheme.Letter.Head));
        who.AddChild(UiTheme.Wrapped(def.Tagline.TrimEnd('.'), 200f, UiTheme.Tone.Dim));
        UiTheme.Rule(who);
        UiTheme.Pair(who, "Points to spend", $"{c.AscendancyPointsFree} of {c.AscendancyPoints}", c.AscendancyPointsFree > 0 ? UiTheme.Tone.Accent : UiTheme.Tone.Normal);
        UiTheme.Pair(who, "Taking one back", $"{RefundCost(c):N0} gold");
        UiTheme.Amount(who, "gold", Player.Wallet.GetBalance(Profile.GoldId));

        VBoxContainer nodes = UiTheme.VBox(columns, 12);
        nodes.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        foreach (AscendancyNode node in AscendancyCatalog.For(def.Id))
        {
            bool taken = c.AscendancyNodes.Contains(node.Id);
            HBoxContainer row = UiTheme.HBox(nodes, 16);
            row.AddChild(Mark(node.Notable, taken));
            VBoxContainer text = UiTheme.VBox(row, 0);
            text.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            text.AddChild(UiTheme.Label(node.Name, UiTheme.Letter.Text, taken ? UiTheme.Tone.Accent : UiTheme.Tone.Normal));
            text.AddChild(UiTheme.Wrapped(node.Description.TrimEnd('.'), 520f, UiTheme.Tone.Dim));
            string id = node.Id;
            InkButton act = taken ? UiTheme.Button("Take back", () => Refund(id), 120f) : UiTheme.Button("Allocate", () => Allocate(id), 120f);
            act.CustomMinimumSize = new Vector2(120f, 36f);
            act.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            act.Disabled = taken ? Player.Wallet.GetBalance(Profile.GoldId) < RefundCost(c) : c.AscendancyPointsFree <= 0;
            row.AddChild(act);
            UiTheme.Gap(row, 0f);
        }
    }

    /// <summary>A diamond for what changes how you play, a dot for the rest; red once it is yours.</summary>
    private static Control Mark(bool notable, bool taken)
    {
        var mark = new Panel { CustomMinimumSize = new Vector2(20f, 20f), MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsVertical = Control.SizeFlags.ShrinkBegin };
        Color color = taken ? Ink.Red.Light : notable ? Ink.White : Ink.Faint;
        mark.AddThemeStyleboxOverride("panel", new InkBox((c, r) =>
        {
            Vector2 at = Ink.Snap(r.GetCenter());
            if (notable)
            {
                Ink.Diamond(c, at, 10f, color);
            }
            else
            {
                Ink.Disc(c, at, 4f, color);
            }
        }));
        return mark;
    }

    /// <summary>The two people the class can become, side by side, each on a sheet of its own.</summary>
    private void AddChoices(CharacterData c, bool selectable)
    {
        HBoxContainer pair = UiTheme.HBox(_content, 32);
        int seed = 41;
        foreach (string id in c.Class.Ascendancies)
        {
            AscendancyDefinition? def = ClassCatalog.GetAscendancy(id);
            if (def is null)
            {
                continue;
            }

            VBoxContainer choice = UiTheme.VBox(pair, 16);
            choice.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            PanelContainer sheet = UiTheme.Sheet(choice, out VBoxContainer page, 20f, 8, seed += 6);
            sheet.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
            HBoxContainer head = UiTheme.HBox(page, 20);
            head.AddChild(UiTheme.Portrait(def.Sprite, 112f));
            VBoxContainer titles = UiTheme.VBox(head, 4);
            titles.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            titles.AddChild(UiTheme.Label(def.Name, UiTheme.Letter.Head));
            titles.AddChild(UiTheme.Wrapped(def.Tagline.TrimEnd('.'), 250f, UiTheme.Tone.Dim));
            UiTheme.Rule(page);
            foreach (AscendancyNode notable in AscendancyCatalog.For(id).Where(n => n.Notable))
            {
                VBoxContainer entry = UiTheme.VBox(page, 0);
                entry.AddChild(UiTheme.Label(notable.Name));
                entry.AddChild(UiTheme.Wrapped(notable.Description.TrimEnd('.'), 400f, UiTheme.Tone.Dim));
            }

            if (selectable)
            {
                // Like deleting a character: the first click arms, the second commits.
                bool armed = _pending == id;
                string words = armed ? "This is permanent. Click again." : $"Become {("AEIOU".Contains(def.Name[0]) ? "an" : "a")} {def.Name}";
                InkButton become = armed ? UiTheme.PrimaryButton(words, () => Choose(id), 280f) : UiTheme.Button(words, () => Choose(id), 280f);
                become.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
                choice.AddChild(become);
            }
        }
    }

    /// <summary>
    /// A click on a "Become a ..." button (docs/design/quests.md -> "The altar's
    /// confirmation"): the first arms it for <see cref="ConfirmSeconds"/>, the second
    /// within that window chooses for good. Waiting, or clicking another card, resets.
    /// Returns true when the ascendancy was chosen.
    /// </summary>
    public bool Choose(string id)
    {
        if (Character is not { } c || c.Ascendancy is not null)
        {
            return false;
        }

        if (_pending != id || Time.GetTicksMsec() > _pendingUntilMs)
        {
            _pending = id;
            _pendingUntilMs = Time.GetTicksMsec() + (ulong)(ConfirmSeconds * 1000.0);
            Sfx.Play(this, "ui");
            Refresh();
            return false;
        }

        _pending = null;
        c.Ascendancy = id;
        Sfx.Play(this, "victory", -6f);
        GameEvents.Raise(GameEvents.AscendancyChosen, 0, id);
        Changed();
        return true;
    }

    public override void _Process(double delta)
    {
        base._Process(delta);
        if (_pending is not null && Time.GetTicksMsec() > _pendingUntilMs)
        {
            _pending = null;
            if (IsOpen)
            {
                Refresh();
            }
        }
    }

    protected override void OnClosed() => _pending = null;

    private void Allocate(string id)
    {
        if (Character is { } c && c.AscendancyPointsFree > 0 && c.AscendancyNodes.Add(id))
        {
            Sfx.Play(this, "levelup", -8f);
            Changed();
        }
    }

    private void Refund(string id)
    {
        if (Character is { } c && c.AscendancyNodes.Contains(id) && Player.Wallet.TrySpend(Profile.GoldId, RefundCost(c)))
        {
            c.AscendancyNodes.Remove(id);
            Changed();
        }
    }

    private void Changed()
    {
        CharacterBuild.Of(Player)?.Rebuild();
        Refresh();
    }
}
