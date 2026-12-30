#nullable enable
using System.Collections.Generic;
using Godot;

namespace ArpgGame.Tools;

public enum Part { Left, Right }

public enum Kind { Normal, Primary, Danger }

public enum State { Normal, Hover, Pressed, Disabled, Focus }

/// <summary>One proposal for the look of the interface: its type, colours and shapes. The sample menu
/// (<see cref="UiLab"/>) asks it how each element is drawn and puts the same content in all of them.</summary>
public abstract class LabLook
{
    public abstract string Name { get; }

    public Font Title = ThemeDB.FallbackFont, Body = ThemeDB.FallbackFont, Strong = ThemeDB.FallbackFont;
    public Font? Head;

    /// <summary>Pixel letters only fall on their grid at one size: no half steps up or down.</summary>
    public bool OneSize;
    public int TitleSize = 34, BodySize = 17, SmallSize = 14, HeadSize = 17, ItemSize = 22;
    public Rect2 Header = new(168f, 74f, 944f, 52f), Left = new(168f, 148f, 480f, 468f), Right = new(688f, 148f, 424f, 468f), Footer = new(168f, 630f, 944f, 26f);

    public abstract Color Text(Part part);
    public abstract Color Dim(Part part);
    public virtual Color Heading(Part part) => Dim(part);
    public abstract Color Good { get; }
    public abstract Color Bad { get; }
    public virtual Color Accent(Part part) => Text(part);

    /// <summary>0 normal, 1 magic, 2 rare, 3 set, 4 majestic.</summary>
    public virtual Color Rarity(int r) => r switch { 1 => Ink.Hex("86aef0"), 2 => Ink.Hex("e8c766"), 3 => Ink.Hex("7fc98a"), 4 => Ink.Hex("ec9152"), _ => Ink.Hex("cfccc6") };

    /// <summary>The same rarity as text on the card of the right.</summary>
    public virtual Color RarityText(int r) => Rarity(r);

    public abstract void Scene(Control root);
    public abstract StyleBox Button(Kind kind, State state, Part part);
    public abstract Color ButtonText(Kind kind, State state, Part part);
    public abstract StyleBox Tab(State state, bool selected);
    public abstract Color TabText(State state, bool selected);
    public abstract StyleBox Field(bool focus);
    public abstract StyleBox Row(State state, bool selected);
    public virtual Color RowText(bool selected) => Text(Part.Right);
    public abstract StyleBox Card();
    public abstract StyleBox KeyCap();
    public abstract Color KeyText { get; }
    public virtual StyleBox Badge() => new ShapeBox((c, r) => Ink.Diamond(c, r.GetCenter(), 9f, Accent(Part.Left)), 6f, 0f);
    public virtual Color BadgeText => Ink.Hex("15110f");
    public abstract void Portrait(Rid c, Rect2 r);
    public abstract void Cells(Rid c, Rect2 r, int columns, int rows, float cell);
    public abstract void Item(Rid c, Rect2 r, int rarity, bool hover, bool selected);
    public abstract void Slider(Rid c, Rect2 r, float value, bool hover, Part part);
    public abstract void Toggle(Rid c, Rect2 r, bool on, bool hover, Part part);
    public abstract void Bar(Rid c, Rect2 r, float value, Part part);
    public abstract void Divider(Rid c, Rect2 r, Part part);

    protected static Font Load(string file, int weight = 0, bool tabular = true)
    {
        var font = new FontFile();
        font.LoadDynamicFont($"res://assets/fonts/lab/{file}.ttf");
        font.Antialiasing = TextServer.FontAntialiasing.Gray;
        font.SubpixelPositioning = TextServer.SubpixelPositioning.Auto;
        var made = new FontVariation { BaseFont = font };
        if (weight > 0)
        {
            made.VariationOpentype = new Godot.Collections.Dictionary { [TextServerManager.GetPrimaryInterface().NameToTag("wght")] = weight };
        }

        if (tabular)
        {
            made.OpentypeFeatures = new Godot.Collections.Dictionary { [TextServerManager.GetPrimaryInterface().NameToTag("tnum")] = 1, [TextServerManager.GetPrimaryInterface().NameToTag("lnum")] = 1 };
        }

        return made;
    }

    protected static Drawn Layer(Control root, System.Action<Rid> paint)
    {
        var layer = new Drawn { MouseFilter = Control.MouseFilterEnum.Ignore };
        layer.Paint = d => paint(d.GetCanvasItem());
        root.AddChild(layer);
        layer.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        return layer;
    }

    /// <summary>What is behind, out of focus.</summary>
    protected static void Blur(Control root, float lod, Color tint, Rect2? area = null)
    {
        var shader = new Shader
        {
            Code = @"shader_type canvas_item;
uniform sampler2D screen : hint_screen_texture, repeat_disable, filter_linear_mipmap;
uniform float lod = 3.0;
uniform vec4 tint : source_color;
void fragment() {
	vec2 px = SCREEN_PIXEL_SIZE * exp2(lod);
	vec3 sum = vec3(0.0);
	float all = 0.0;
	for (int x = -2; x <= 2; x++) { for (int y = -2; y <= 2; y++) {
		float w = exp(-float(x * x + y * y) * 0.35);
		sum += textureLod(screen, SCREEN_UV + vec2(float(x), float(y)) * px * 0.75, lod).rgb * w;
		all += w;
	} }
	COLOR = vec4(mix(sum / all, tint.rgb, tint.a), 1.0);
}",
        };
        var material = new ShaderMaterial { Shader = shader };
        material.SetShaderParameter("lod", lod);
        material.SetShaderParameter("tint", tint);
        var rect = new ColorRect { Material = material, MouseFilter = Control.MouseFilterEnum.Ignore };
        root.AddChild(rect);
        if (area is { } a)
        {
            rect.Position = a.Position;
            rect.Size = a.Size;
        }
        else
        {
            rect.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        }
    }

    protected static Font LoadPixel(string file, int weight = 0)
    {
        var made = (FontVariation)Load(file, weight, false);
        var font = (FontFile)made.BaseFont;
        font.Antialiasing = TextServer.FontAntialiasing.None;
        font.Hinting = TextServer.Hinting.None;
        font.SubpixelPositioning = TextServer.SubpixelPositioning.Disabled;
        return made;
    }
}
