#nullable enable
using Godot;
using ArpgGame.Items;

namespace ArpgGame.UI;

/// <summary>
/// Draws the 12x5 grid (docs/design/items.md -&gt; "Grid inventory") and owns
/// every grid-side interaction from "Inventory interaction": drag-to-rearrange,
/// drag to/from the equipment strip, and the right-click equip shortcut.
///
/// A single <see cref="Control"/> rather than one child Control per cell or
/// item — items can span multiple cells and the whole grid is 60 cells, so
/// hand-rolled hit-testing against <see cref="Items.Inventory.GetItemAt"/> plus
/// one <c>_Draw</c> call is simpler than 60 nodes' worth of scene structure,
/// and it still goes entirely through Godot's documented
/// <c>_GuiInput</c>/<c>_GetDragData</c>/<c>_CanDropData</c>/<c>_DropData</c>
/// contract rather than hand-rolled mouse tracking.
///
/// <b>Mutation timing:</b> <see cref="_GetDragData"/> only reads —
/// nothing is removed from <see cref="Items.Inventory"/> or
/// <see cref="Equipment"/> until a drop is actually accepted in
/// <see cref="_DropData"/>. See <see cref="InventoryDragPayload"/>'s class doc
/// for why that is what makes "drop on nothing returns it to where it came
/// from" free.
/// </summary>
[GlobalClass]
public partial class InventoryGridControl : Control
{
    public const int CellPx = 32;

    [Export]
    public NodePath InventoryPath = new();

    [Export]
    public NodePath EquipmentPath = new();

    /// <summary>Optional explicit wiring to the shared hover tooltip
    /// (docs/design/items.md -> "Item tooltips"), same fallback convention as
    /// <see cref="Items.GroundLabelPool"/> — see
    /// <see cref="ItemTooltipControl"/>'s class doc.</summary>
    [Export]
    public NodePath ItemTooltipPath = new();

    private Inventory _inventory = null!;
    private Equipment _equipment = null!;
    private ItemTooltipControl? _tooltip;

    /// <summary>Code-built grids (the stash panel) set these instead of the paths.</summary>
    public Inventory? InventoryNode { get; set; }

    public Equipment? EquipmentNode { get; set; }

    /// <summary>Replaces right-click-to-equip (the stash panel uses it to move
    /// items between the stash and the inventory). Returns whether it acted.</summary>
    public System.Func<EquipmentItem, bool>? RightClickOverride { get; set; }

    /// <summary>Left-click on an item (an armed crafting orb, docs/design/crafting.md).
    /// Returning true consumes the click: no drag starts from it.</summary>
    public System.Func<EquipmentItem, bool>? LeftClickOverride { get; set; }

    /// <summary>Right-click on an empty cell (cancels an armed orb).</summary>
    public System.Action? RightClickEmpty { get; set; }

    /// <summary>An overlay colour per item (which items an armed orb can touch).</summary>
    public System.Func<EquipmentItem, Color?>? Tint { get; set; }

    private bool _clickConsumed;

    public Inventory Inventory => _inventory;

    public override void _Ready()
    {
        _inventory = InventoryNode ?? GetNode<Inventory>(InventoryPath);
        _equipment = EquipmentNode ?? GetNode<Equipment>(EquipmentPath);
        _tooltip = GetNodeOrNull<ItemTooltipControl>(ItemTooltipPath)
            ?? GetTree().CurrentScene.GetNodeOrNull<ItemTooltipControl>("ItemTooltip");

        // Every tooltip call site is null-conditional, so an unresolved tooltip
        // disables the whole feature in total silence. Say so instead.
        if (_tooltip is null)
        {
            GD.PushWarning("[grid] ItemTooltipControl not found: no 'ItemTooltip' node on the current scene, and ItemTooltipPath is unset. Tooltips are disabled.");
        }

        CustomMinimumSize = new Vector2(_inventory.Columns * CellPx, _inventory.Rows * CellPx);
        MouseFilter = MouseFilterEnum.Stop;
        TextureFilter = TextureFilterEnum.Nearest;
    }

    public override void _Process(double delta)
    {
        // The world keeps running behind the panel (docs/design/items.md ->
        // "Inventory interaction": "the world keeps running"), so a pickup can
        // land in the grid while it's open — redraw every visible frame rather
        // than only on explicit mutation, to stay cheap-but-correct at 60 cells.
        // IsVisibleInTree, not Visible: this control stays Visible while the
        // inventory panel around it is hidden, and must not show tooltips then.
        if (IsVisibleInTree())
        {
            QueueRedraw();
            UpdateHoverTooltip();
        }
        else
        {
            _tooltip?.Clear(this);
        }
    }

    /// <summary>
    /// Polled every visible frame rather than driven by <c>MouseEntered</c>/
    /// <c>MouseExited</c> signals, same "cheap-but-correct at 60 cells" call
    /// this type's class doc already makes for redraw: a single Control covers
    /// the whole grid, so "which item (if any) is under the cursor right now"
    /// has to be recomputed per cell anyway, and doing it here piggybacks on
    /// the redraw poll this method already runs alongside.
    /// </summary>
    /// <summary>A grid rebuilt or closed under the cursor (a panel switching tabs)
    /// must take its tooltip with it.</summary>
    public override void _ExitTree()
    {
        if (_tooltip is not null && IsInstanceValid(_tooltip))
        {
            _tooltip.Clear(this);
        }
    }

    private void UpdateHoverTooltip()
    {
        var gridRect = new Rect2(Vector2.Zero, new Vector2(_inventory.Columns * CellPx, _inventory.Rows * CellPx));
        Vector2 mouseLocal = GetLocalMousePosition();

        EquipmentItem? hovered = gridRect.HasPoint(mouseLocal) ? _inventory.GetItemAt(CellAt(mouseLocal)) : null;
        if (hovered is not null)
        {
            _tooltip?.Show(hovered, this);
        }
        else
        {
            _tooltip?.Clear(this);
        }
    }

    private static Vector2I CellAt(Vector2 localPosition) =>
        new(Mathf.FloorToInt(localPosition.X / CellPx), Mathf.FloorToInt(localPosition.Y / CellPx));

    /// <summary>Right-click equip shortcut (docs/design/items.md -&gt; "The
    /// equipment strip"). Left-click drag is handled entirely through
    /// <see cref="_GetDragData"/> and needs no code here — Godot's Control
    /// drag machinery detects the press-and-move itself.</summary>
    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left } left)
        {
            if (!left.Pressed)
            {
                _clickConsumed = false;
            }
            else if (LeftClickOverride is { } onLeft && _inventory.GetItemAt(CellAt(left.Position)) is { } clicked && onLeft(clicked))
            {
                _clickConsumed = true;
                QueueRedraw();
                AcceptEvent();
            }

            return;
        }

        if (@event is not InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true } mouseButton)
        {
            return;
        }

        EquipmentItem? item = _inventory.GetItemAt(CellAt(mouseButton.Position));
        if (item is null)
        {
            RightClickEmpty?.Invoke();
            return;
        }

        if (RightClickOverride is { } moveElsewhere)
        {
            moveElsewhere(item);
        }
        else
        {
            _inventory.TryRightClickEquip(item, _equipment);
        }

        QueueRedraw();
        AcceptEvent();
    }

    public override Variant _GetDragData(Vector2 atPosition)
    {
        EquipmentItem? item = _inventory.GetItemAt(CellAt(atPosition));
        if (_clickConsumed || item is null || !_inventory.Placements.TryGetValue(item, out Vector2I origin))
        {
            return default;
        }

        SetDragPreview(BuildPreview(item));
        return InventoryDragPayload.FromGrid(item, origin).ToVariant();
    }

    public override bool _CanDropData(Vector2 atPosition, Variant data)
    {
        // Dragging only moves within one grid (or from an equipment slot);
        // grid-to-grid transfers go through right-click (see RightClickOverride).
        return InventoryDragPayload.TryParse(data, out InventoryDragPayload payload)
            && (payload.Kind == DragSourceKind.EquipmentSlot || _inventory.Placements.ContainsKey(payload.Item))
            && _inventory.CanPlaceAt(payload.Item, CellAt(atPosition), ignore: payload.Item);
    }

    public override void _DropData(Vector2 atPosition, Variant data)
    {
        if (!InventoryDragPayload.TryParse(data, out InventoryDragPayload payload))
        {
            return;
        }

        // Coming from a slot: it is still equipped right up to this point (see
        // this type's class doc on mutation timing), so take it off now that a
        // grid landing spot has actually been confirmed.
        if (payload.Kind == DragSourceKind.EquipmentSlot)
        {
            _equipment.Unequip(payload.Slot);
        }

        _inventory.TryPlaceAt(payload.Item, CellAt(atPosition));
        QueueRedraw();
    }

    private static Control BuildPreview(EquipmentItem item)
    {
        if (ItemArt.ForItem(item) is { } icon)
        {
            return new TextureRect
            {
                Texture = icon,
                TextureFilter = TextureFilterEnum.Nearest,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                Size = icon.GetSize() * 2f,
                Modulate = new Color(1, 1, 1, 0.85f),
            };
        }

        return new Label
        {
            Text = item.Descriptor.DisplayName,
            Modulate = new Color(1, 1, 1, 0.85f),
        };
    }

    public override void _Draw()
    {
        Rid c = GetCanvasItem();
        Ink.Cells(c, new Rect2(Vector2.Zero, _inventory.Columns * CellPx, _inventory.Rows * CellPx), _inventory.Columns, _inventory.Rows, CellPx);
        EquipmentItem? pointed = new Rect2(Vector2.Zero, Size).HasPoint(GetLocalMousePosition()) ? _inventory.GetItemAt(CellAt(GetLocalMousePosition())) : null;
        foreach ((EquipmentItem item, Vector2I origin) in _inventory.Placements)
        {
            if (item.Base is null)
            {
                continue;
            }

            // Exactly x1: the art is 32 px per cell, like the cells (docs/design/items.md -> "Item art").
            var rect = new Rect2(origin * CellPx, new Vector2(item.Base.Width, item.Base.Height) * CellPx);
            Ink.Item(c, rect, item.Rarity, item == pointed);
            if (ItemArt.ForItem(item) is { } icon)
            {
                ItemArt.DrawFitted(this, icon, rect);
            }
            else
            {
                UiTheme.Write(this, rect.Position + new Vector2(4f, 20f), item.Base.DisplayName, UiTheme.RarityColor(item.Rarity), width: rect.Size.X - 8f);
            }

            if (Tint?.Invoke(item) is { } over)
            {
                DrawRect(rect.Grow(-1f), over);
            }
        }
    }
}
