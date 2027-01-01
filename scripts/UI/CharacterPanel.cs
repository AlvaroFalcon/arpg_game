#nullable enable
using Godot;
using ArpgGame.Characters;
using ArpgGame.Core;
using ArpgGame.Items;
using ArpgGame.Stats;

namespace ArpgGame.UI;

/// <summary>
/// The character sheet (C) — docs/design/menus.md -> "Character panels". Live
/// values from the player's stats, grouped like an ARPG sheet: who you are,
/// attributes (with what each one grants), defences, offence and utility.
/// Numbers of magnitude 1+ are shown whole; multipliers as percentages.
/// </summary>
public partial class CharacterPanel : ModalPanel
{
    public Player Player { get; set; } = null!;

    protected override string Title => "Character";

    protected override Vector2 FrameSize => new(1160f, 0f);

    // The character plate: it lived on the hideout HUD until 2026-10-29 (owner: show it
    // with the character panel instead) — docs/design/menus.md -> "Hideout HUD".
    private Control _portraitHost = null!;
    private string _portraitSprite = "";
    private Label _name = null!;
    private Label _header = null!;
    private ProgressBar _xp = null!;
    private Label _xpText = null!;
    private Label _gold = null!;
    private VBoxContainer _who = null!;
    private HBoxContainer _columns = null!;

    protected override void Build(VBoxContainer body)
    {
        HBoxContainer halves = UiTheme.HBox(body, 32);

        // Who you are, on the ink.
        VBoxContainer left = UiTheme.VBox(halves, 8);
        left.Name = "CharacterPlate";
        left.CustomMinimumSize = new Vector2(LeftWidth, 0f);
        HBoxContainer plate = UiTheme.HBox(left, 16);
        _portraitHost = new Control { CustomMinimumSize = new Vector2(112f, 112f) };
        plate.AddChild(_portraitHost);
        VBoxContainer text = UiTheme.VBox(plate, 0);
        text.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        _name = UiTheme.Label("", UiTheme.Letter.Head);
        text.AddChild(_name);
        _header = UiTheme.Wrapped("", LeftWidth - 128f, UiTheme.Tone.Dim);
        text.AddChild(_header);
        UiTheme.Gap(text, 8f);
        _gold = UiTheme.Amount(text, "gold", 0);
        UiTheme.Gap(left, 0f);
        _xp = UiTheme.Bar(Ink.Green.Base, 12f);
        left.AddChild(_xp);
        _xpText = UiTheme.Label("", UiTheme.Letter.Text, UiTheme.Tone.Dim);
        left.AddChild(_xpText);
        _who = UiTheme.VBox(left, 4);

        // The numbers, on paper.
        PanelContainer sheet = UiTheme.Sheet(halves, out VBoxContainer page, 24f, 8, 89);
        sheet.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _columns = UiTheme.HBox(page, 40);
    }

    private const float LeftWidth = 300f;

    private ActorStats S => Player.Stats;

    private float V(StatId id) => S.Get(id).Value;

    private static string N(float v) => ItemTooltipText.Number(v);

    private static string Pct(float multiplier) => $"{(multiplier - 1f) * 100f:+0;-0;0}%";

    public override void Refresh()
    {
        CharacterData? c = CharacterBuild.Of(Player)?.Data ?? Profile.Get(this)?.Active;
        CharacterBuild? build = CharacterBuild.Of(Player);
        if (c is not null)
        {
            _name.Text = c.Name;
            _header.Text = $"Level {c.Level} {c.AscendancyDef?.Name ?? c.Class.Name}";
            _xp.Value = build?.ExperienceFraction ?? 0f;
            _xpText.Text = c.Level >= CharacterData.MaxLevel ? "Highest level" : $"{N(c.Experience)} of {N(CharacterData.ExperienceToNext(c.Level))} experience to level {c.Level + 1}";
            _gold.Text = Player.Wallet.GetBalance(Profile.GoldId).ToString("N0");
            string sprite = c.AscendancyDef?.Sprite is { Length: > 0 } sp ? sp : c.Class.Sprite;
            if (sprite != _portraitSprite)
            {
                _portraitSprite = sprite;
                ClearChildren(_portraitHost);
                _portraitHost.AddChild(UiTheme.Portrait(sprite, 112f));
            }
        }

        ClearChildren(_who);
        ClearChildren(_columns);
        if (c is not null)
        {
            bool choose = c is { AscendancyPoints: > 0, Ascendancy: null };
            UiTheme.Pair(_who, "Passive points to spend", $"{c.PassivePointsFree}", c.PassivePointsFree > 0 ? UiTheme.Tone.Accent : UiTheme.Tone.Dim);
            UiTheme.Pair(_who, "Ascendancy points to spend", choose ? "Choose at the altar" : $"{c.AscendancyPointsFree}", choose || c.AscendancyPointsFree > 0 ? UiTheme.Tone.Accent : UiTheme.Tone.Dim);
        }

        UiTheme.Rule(_who);
        float str = V(StatId.Strength), dex = V(StatId.Dexterity), intel = V(StatId.Intelligence);
        Attribute("Strength", N(str), $"{N(str * 2f)} life and {N(str)} armour");
        Attribute("Dexterity", N(dex), $"{N(dex * 0.5f)}% critical chance");
        Attribute("Intelligence", N(intel), $"{N(intel * 2f)} mana and {intel * 0.05f:0.##} mana per second");
        if (build?.Resource is { } res)
        {
            UiTheme.Rule(_who);
            UiTheme.Pair(_who, res.Label, $"{res.Value} / {res.Max}");
        }

        if (c is not null)
        {
            UiTheme.Rule(_who);
            UiTheme.Pair(_who, "Highest tier cleared", c.HighestTierCleared == 0 ? "None" : $"{c.HighestTierCleared}");
            UiTheme.Pair(_who, "Realities cleared", $"{c.RealitiesCleared:N0}");
            UiTheme.Pair(_who, "Monsters slain", $"{c.TotalKills:N0}");
            UiTheme.Pair(_who, "Deaths", $"{c.Deaths:N0}");
        }

        VBoxContainer defence = Column("Defence");
        Row(defence, "Life", $"{N(S.Life?.Current ?? 0f)} / {N(S.Life?.Max ?? 0f)}");
        Row(defence, "Life per second", $"{V(StatId.LifeRegen):0.#}");
        Row(defence, "Mana", $"{N(S.Mana?.Current ?? 0f)} / {N(S.Mana?.Max ?? 0f)}");
        Row(defence, "Mana per second", $"{V(StatId.ManaRegen):0.#}");
        Row(defence, "Stamina", $"{N(Player.Stamina)} / {N(Player.MaxStamina)}");
        Row(defence, "Stamina per second", N(V(StatId.StaminaRegen)));
        Row(defence, "Armour", N(V(StatId.Armour)));
        Row(defence, "Fire resistance", $"{N(V(StatId.FireResistance))}%");
        Row(defence, "Cold resistance", $"{N(V(StatId.ColdResistance))}%");
        Row(defence, "Lightning resistance", $"{N(V(StatId.LightningResistance))}%");
        Row(defence, "Damage taken", Pct(V(StatId.DamageTaken)));
        Row(defence, "Elemental damage taken", Pct(V(StatId.ElementalDamageTaken)));
        Row(defence, "Physical damage taken", Pct(V(StatId.PhysicalDamageTaken)));
        Row(defence, "Dodge charges", N(V(StatId.DodgeCharges)));
        Row(defence, "Dodge recovery", Pct(V(StatId.DodgeRecovery)));

        VBoxContainer offence = Column("Offence");
        Row(offence, "Attack speed", Pct(V(StatId.AttackSpeed)));
        Row(offence, "Cast speed", Pct(V(StatId.CastSpeed)));
        Row(offence, "Cooldown recovery", Pct(V(StatId.CooldownRecovery)));
        Row(offence, "Critical chance", $"{V(StatId.CritChance) * 100f:0.#}%");
        Row(offence, "Critical damage", $"{V(StatId.CritMultiplier) * 100f:0}%");
        Row(offence, "Area of effect", Pct(V(StatId.AreaOfEffect)));
        Row(offence, "Skill duration", Pct(V(StatId.SkillDuration)));
        Row(offence, "Projectile speed", Pct(V(StatId.ProjectileSpeed)));
        Row(offence, "Extra projectiles", N(V(StatId.ExtraProjectiles)));
        Row(offence, "Extra chains", N(V(StatId.ExtraChains)));
        Row(offence, "Extra pierce", N(V(StatId.ExtraPierce)));
        Row(offence, "Ignite chance", $"{V(StatId.IgniteChance) * 100f:0}%");
        Row(offence, "Shock chance", $"{V(StatId.ShockChance) * 100f:0}%");
        Row(offence, "Freeze chance", $"{V(StatId.FreezeChance) * 100f:0}%");
        Row(offence, "Life leech", $"{V(StatId.LifeLeech):0.#}%");

        VBoxContainer utility = Column("Utility");
        Row(utility, "Movement speed", N(V(StatId.MovementSpeed)));
        Row(utility, "Sprint speed", $"+{(Player.SprintMultiplier - 1f) * 100f:0}%");
        Row(utility, "Pickup radius", N(V(StatId.PickupRadius)));
        Row(utility, "Experience gain", Pct(V(StatId.ExperienceGain)));
        Row(utility, "Life on kill", N(V(StatId.LifeOnKill)));
        Row(utility, "Mana on kill", N(V(StatId.ManaOnKill)));
        Row(utility, "Mana cost of skills", Pct(V(StatId.ManaCostMultiplier)));
        Row(utility, "Thorns", N(V(StatId.ThornsDamage)));
    }

    private void Attribute(string name, string value, string grants)
    {
        VBoxContainer entry = UiTheme.VBox(_who, 0);
        UiTheme.Pair(entry, name, value).GetParent().GetChild<Label>(0).ThemeTypeVariation = "InkTextNormal";
        entry.AddChild(UiTheme.Label(grants, UiTheme.Letter.Text, UiTheme.Tone.Dim));
    }

    private VBoxContainer Column(string title)
    {
        VBoxContainer col = UiTheme.VBox(_columns, 4);
        col.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        col.AddChild(UiTheme.Label(title, UiTheme.Letter.Lead));
        return col;
    }

    /// <summary>One number; what nothing has changed yet stays quiet.</summary>
    private static void Row(VBoxContainer col, string name, string value) =>
        UiTheme.Pair(col, name, value, value is "0" or "0%" or "+0%" ? UiTheme.Tone.Dim : UiTheme.Tone.Normal);

    public override void _Process(double delta)
    {
        base._Process(delta);
        if (IsOpen && Engine.GetProcessFrames() % 30 == 0)
        {
            Refresh();
        }
    }
}
