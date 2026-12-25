using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Studio.Art;

namespace Studio.App;

internal partial class MainWindow
{
    // -1 is the original symbol, so the first edit also works with a legacy design.
    int stickerIndex = -1;
    int ExtraIndex(Design d) => InStudio && studioTool == PhotoTool ? PhotoIn(d) :
        StickersOpen && (uint)stickerIndex < d.Stickers.Length ? stickerIndex : -1;
    bool StickersOpen => InStudio && studioTool == 1;
    // A picture has neither symbol nor ink.
    bool StickerIsPhoto => ExtraIndex(D) is >= 0 and var i && D.Stickers[i].Picture != null;
    string ActiveSymbol => ExtraIndex(D) is >= 0 and var i ? D.Stickers[i].Symbol : D.Symbol;
    Placement StickerPosition => PositionOf(D, Layer.Symbol);

    Placement PositionOf(Design d, Layer target)
    {
        int i = ExtraIndex(d);
        return target == Layer.Symbol && i >= 0 ? d.Stickers[i].Position : d.Positions[(int)target];
    }

    bool Pinned(Design d, Layer target)
    {
        int i = ExtraIndex(d);
        return target == Layer.Symbol && i >= 0 ? d.Stickers[i].Locked : d.IsPinned(target);
    }

    Design WithPlacement(Design d, Layer target, Placement next)
    {
        if (Pinned(d, target) || PositionOf(d, target) == next) return d;
        int i = ExtraIndex(d);
        if (target == Layer.Symbol && i >= 0)
            return d with { Stickers = StickerStack.Replace(d.Stickers, i, d.Stickers[i] with { Position = next }) };
        var placements = d.Positions.ToArray();
        placements[(int)target] = next;
        return d with { Positions = placements };
    }

    Button PositionLock(Layer target, bool extra = false)
    {
        int index = extra ? ExtraIndex(D) : -1;
        bool locked = index < 0 ? D.IsPinned(target) : D.Stickers[index].Locked;
        var pin = Key(locked ? "\uE72E" : "\uE785",
            locked ? L("Desbloquear posición", "Unlock position", "解锁位置") : L("Bloquear posición", "Lock position", "锁定位置"),
            () =>
            {
                if (index < 0) Edit(D with { PositionLocks = D.PositionLocks ^ (1 << (int)target) });
                else Edit(D with { Stickers = StickerStack.Replace(D.Stickers, index, D.Stickers[index] with { Locked = !locked }) });
            }, locked ? "Accent" : "Muted");
        AutomationProperties.SetAutomationId(pin, extra ? "StickerLock" : "LayerLock-" + target);
        return pin;
    }

    FrameworkElement StickerLayers()
    {
        int selected = stickerIndex = ExtraIndex(D);
        var names = new[] { Lang.Symbol(D.Symbol) }.Concat(D.Stickers.Select(s => s.IsEmoji ? "Emoji" : s.Picture != null ? L("Foto", "Photo", "照片") : Lang.Symbol(s.Symbol)))
            .Select((s, i) => $"{i + 1}   {s}").ToArray();
        var caption = InspectorDensity == 0 && names.Length > 1 ? $"{selected + 2} / {names.Length}" : names[selected + 1];
        var pick = Choice(caption, names, i => { stickerIndex = i - 1; RebuildEditor(); }, selected + 1);
        pick.ToolTip = names[selected + 1];
        AutomationProperties.SetName(pick, names[selected + 1]);
        AutomationProperties.SetAutomationId(pick, "StickerPicker");
        var add = Key("\uE710", L("Añadir sticker", "Add sticker", "添加贴纸"), AddSticker, "Accent");
        AutomationProperties.SetAutomationId(add, "StickerAdd");
        add.IsEnabled = D.Stickers.Length < StickerStack.Limit;
        var remove = Key("\uE74D", L("Quitar sticker", "Remove sticker", "移除贴纸"), RemoveSticker);
        remove.IsEnabled = CanRemoveSticker;
        AutomationProperties.SetAutomationId(remove, "StickerRemove");
        var actions = H();
        if (D.Stickers.Length > 0)
        {
            foreach (int dir in new[] { 1, -1 })
            {
                int next = selected + dir;
                var arrow = Key(dir > 0 ? "\uE70E" : "\uE70D", dir > 0 ? L("Subir", "Move up") : L("Bajar", "Move down"), () =>
                {
                    if (Math.Min(selected, next) == -1)
                    {
                        // Crossing the base symbol never changes the ink used by text and badges.
                        var items = D.Stickers.ToArray();
                        var first = items[0];
                        var pos = D.Positions.ToArray();
                        items[0] = new Sticker(D.Symbol, BaseStickerInk(), pos[0]);
                        pos[0] = first.Position;
                        stickerIndex = next;
                        Edit(D with { Symbol = first.Symbol, SymbolInk = first.Ink, Positions = pos, Stickers = items });
                    }
                    else
                    {
                        var items = StickerStack.Move(D.Stickers, selected, dir);
                        if (items == D.Stickers) return;
                        stickerIndex = next;
                        Edit(D with { Stickers = items });
                    }
                });
                arrow.IsEnabled = next >= -1 && next < D.Stickers.Length && !Pinned(D, Layer.Symbol) &&
                    (next < 0 ? !D.IsPinned(Layer.Symbol) : !D.Stickers[next].Locked) &&
                    // The first one is a symbol: a picture stays above it.
                    (Math.Min(next, selected) >= 0 || D.Stickers[0].Picture == null && D.GlyphStyle == GlyphStyle.Sticker && D.Effect != Embellish.Cutout);
                AutomationProperties.SetAutomationId(arrow, dir > 0 ? "StickerUp" : "StickerDown");
                actions.Children.Add(arrow);
            }
        }
        actions.Children.Add(PositionLock(Layer.Symbol, true));
        actions.Children.Add(remove);
        actions.Children.Add(add);
        return Split(pick, Gap(actions, 3));
    }

    string BaseStickerInk()
    {
        if (D.SymbolInk != null) return D.SymbolInk;
        var ink = ColorsEx.Parse(D.Ink);
        return .299 * ink.R + .587 * ink.G + .114 * ink.B > 185 ? "#18181E" : D.Ink;
    }

    Button StickerColor()
    {
        int selected = ExtraIndex(D);
        string ink = selected < 0 ? BaseStickerInk() : D.Stickers[selected].Ink;
        Design Tint(string value) => selected < 0
            ? D with { SymbolInk = value }
            : D with { Stickers = StickerStack.Replace(D.Stickers, selected, D.Stickers[selected] with { Ink = value }) };
        var button = B(H(Swatch(ink, 13), Gap(T(ink, 11.5, "Text", true), 6)),
            () => ColorPicker(ink, value => Edit(Tint(value)), Tint),
            L("Color del sticker", "Sticker color", "贴纸颜色"), "Field");
        button.Padding = M(7, 4, 7, 4);
        AutomationProperties.SetAutomationId(button, "StickerColor");
        return button;
    }

    bool CanRemoveSticker => !Pinned(D, Layer.Symbol) && StickerPosition.Visible;
    bool CanDuplicateSticker => StickerPosition.Visible && D.Stickers.Length < StickerStack.Limit;

    void RemoveSticker()
    {
        if (!CanRemoveSticker) return;
        int selected = ExtraIndex(D);
        if (selected < 0) { Place(Layer.Symbol, StickerPosition with { Visible = false }, true); return; }
        var items = StickerStack.Remove(D.Stickers, selected);
        stickerIndex = Math.Min(selected, items.Length - 1);
        Edit(D with { Stickers = items });
    }

    internal void DuplicateSticker()
    {
        if (!CanDuplicateSticker) { if (StickerPosition.Visible) Alert(Full, true); return; }
        int selected = ExtraIndex(D);
        var copy = StickerStack.Twin(selected < 0 ? new Sticker(D.Symbol, BaseStickerInk(), D.Positions[0]) : D.Stickers[selected]);
        stickerIndex = D.Stickers.Length;
        Edit(D with { Stickers = [.. D.Stickers, copy] });
    }

    /// <summary>The sticker under a point of the canvas, the one above first. -1 is the original symbol and null, none.</summary>
    int? StickerAt(Point point)
    {
        for (int i = D.Stickers.Length - 1; i >= -1; i--)
        {
            var p = i < 0 ? D.Positions[0] : D.Stickers[i].Position;
            if (p.Visible && p.Opacity > 0 && (point - Anchor(Layer.Symbol, p)).Length <= Math.Max(12, p.Scale * 60)) return i;
        }
        return null;
    }

    IEnumerable<MenuRow?> StickerMenu(bool any)
    {
        if (any)
        {
            yield return new("\uE8C8", L("Duplicar sticker", "Duplicate sticker", "复制贴纸"), "StickerMenuDuplicate", DuplicateSticker, "Ctrl D", CanDuplicateSticker);
            yield return new("\uE74D", L("Quitar sticker", "Remove sticker", "移除贴纸"), "StickerMenuRemove", RemoveSticker, DeleteKey, CanRemoveSticker);
            yield return null;
        }
        yield return new("\uE710", L("Añadir sticker", "Add sticker", "添加贴纸"), "StickerMenuAdd", AddSticker, Can: D.Stickers.Length < StickerStack.Limit);
    }

    void AddSticker()
    {
        if (D.Stickers.Length >= StickerStack.Limit) return;
        var used = D.Stickers.Select(s => s.Position).Append(D.Positions[0]).Where(p => p.Visible).ToArray();
        var slots = new[] { (76, 51), (-76, 51), (76, -45), (-76, -45), (0, 51), (0, -45), (76, 3), (-76, 3) };
        var (x, y) = slots.OrderByDescending(c => used.Length == 0 ? 0 :
            used.Min(p => Math.Pow(p.X - c.Item1, 2) + Math.Pow(p.Y - c.Item2, 2))).First();
        var key = new[] { "spark", "heart", "star", "leaf", "music", "camera", "code", "book" }
            .FirstOrDefault(k => k != D.Symbol && D.Stickers.All(s => s.Symbol != k)) ?? "spark";
        var pos = new Placement(x, y, .4, x < 0 ? 7 : -7);
        if (!D.Positions[0].Visible && D.Stickers.Length == 0 && !D.IsPinned(Layer.Symbol))
        {
            stickerIndex = -1;
            ApplySticker(key, pos);
            return;
        }
        stickerIndex = D.Stickers.Length;
        Edit(D with { Stickers = [..D.Stickers, new Sticker(key, BaseStickerInk(), pos)] });
    }
}
