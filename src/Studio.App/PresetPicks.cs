using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;
using Studio.Art;
using Studio.Core;

namespace Studio.App;

/// <summary>Several presets at once, picked as files are in the Explorer: Ctrl, Shift, Ctrl+A, Delete and Escape.</summary>
internal partial class MainWindow
{
    readonly HashSet<Design> presetPicks = new(ReferenceEqualityComparer.Instance);
    Design? presetFrom;
    Border? presetBar;

    void PressPreset(Design d)
    {
        var keys = Keyboard.Modifiers;
        if (page != 4 || (keys & (ModifierKeys.Control | ModifierKeys.Shift)) == 0)
        {
            presetFrom = d;
            if (presetPicks.Count > 0) { presetPicks.Clear(); ShowPresetPicks(); }
            vm.Edit(d);
            return;
        }
        PickPreset(d, keys.HasFlag(ModifierKeys.Shift));
    }

    internal void PickPreset(Design d, bool range)
    {
        var all = vm.Prefs.Presets;
        // The one that was in use goes with the first that is added, as in the Explorer.
        if (presetPicks.Count == 0 && highlighted != null && !range && !ReferenceEquals(highlighted, d) && all.Any(p => ReferenceEquals(p, highlighted))) presetPicks.Add(highlighted);
        int from = presetFrom == null ? -1 : all.FindIndex(p => ReferenceEquals(p, presetFrom)), to = all.FindIndex(p => ReferenceEquals(p, d));
        if (range && from >= 0) { presetPicks.Clear(); foreach (var p in all.Skip(Math.Min(from, to)).Take(Math.Abs(from - to) + 1).Where(Shown)) presetPicks.Add(p); }
        else { if (!presetPicks.Remove(d)) presetPicks.Add(d); presetFrom = d; }
        ShowPresetPicks();
    }

    // What the search hides is never picked without seeing it.
    bool Shown(Design d) => tiles.TryGetValue(d, out var tile) && (tile.Parent as UIElement)?.Visibility == Visibility.Visible;

    void PresetKeys(object sender, KeyEventArgs e)
    {
        if (page != 4 || busy || Keyboard.FocusedElement is TextBox) return;
        if (e.Key == KeyCode.A && Keyboard.Modifiers == ModifierKeys.Control) { presetPicks.Clear(); foreach (var d in vm.Prefs.Presets.Where(Shown)) presetPicks.Add(d); }
        else if (e.Key == KeyCode.Escape && presetPicks.Count > 0) presetPicks.Clear();
        else if (e.Key == KeyCode.Delete && presetPicks.Count > 0) { e.Handled = true; DeletePresets(); return; }
        else return;
        e.Handled = true;
        ShowPresetPicks();
    }

    void ShowPresetPicks()
    {
        foreach (var (d, mark) in marks)
        {
            bool on = presetPicks.Count > 0 ? presetPicks.Contains(d) : ReferenceEquals(d, highlighted);
            mark.Visibility = on ? Visibility.Visible : Visibility.Hidden;
            tiles[d].Background = on ? C("Tint") : vm.Prefs.List ? C("Card") : System.Windows.Media.Brushes.Transparent;
            AutomationProperties.SetItemStatus(tiles[d], presetPicks.Contains(d) ? L("Seleccionado", "Selected") : "");
        }
        if (presetBar == null) return;
        int n = presetPicks.Count;
        var export = ActionButton(n > 0 ? L("Exportar", "Export") : L("Exportar todos", "Export all"), "\uE74E", () => ExportDesigns(n > 0 ? [.. vm.Prefs.Presets.Where(presetPicks.Contains)] : vm.Prefs.Presets));
        AutomationProperties.SetAutomationId(export, "PresetsExport");
        if (n == 0) { export.HorizontalAlignment = HorizontalAlignment.Left; presetBar.Child = export; return; }
        var delete = ActionButton(L("Eliminar", "Delete"), "\uE74D", DeletePresets);
        AutomationProperties.SetAutomationId(delete, "PresetsDelete");
        var none = Key("\uE711", L("Quitar selección", "Clear selection", "取消选择"), () => { presetPicks.Clear(); ShowPresetPicks(); });
        none.VerticalAlignment = VerticalAlignment.Center;
        var count = Count(n); AutomationProperties.SetAutomationId(count, "PresetsPicked");
        presetBar.Child = H(count, Gap(export, 10), Gap(delete, 8), Gap(none, 6));
    }

    void DeletePresets()
    {
        var gone = vm.Prefs.Presets.Where(presetPicks.Contains).ToList();
        if (gone.Count == 0) return;
        Modal(gone.Count == 1 ? L("Eliminar preset", "Delete preset") : L($"Eliminar {gone.Count} presets", $"Delete {gone.Count} presets", $"删除 {gone.Count} 个预设"),
            Body(string.Join("\n", gone.Take(12).Select(d => d.Name)) + (gone.Count > 12 ? "\n…" : "")), () =>
        {
            var before = vm.Prefs.Presets;
            vm.Prefs.Presets = [.. before.Where(d => !presetPicks.Contains(d))];
            try { vm.Save(); } catch { vm.Prefs.Presets = before; throw; }
            Dismiss(); BuildPage();
        }, L("Eliminar", "Delete"));
    }

    /// <summary>As a pack, or each one as a picture or an icon beside the others.</summary>
    void ExportDesigns(List<Design> designs)
    {
        if (designs.Count == 0) { Alert(L("Primero guarda un preset.", "Save a preset first.")); return; }
        var dialog = new SaveFileDialog { FileName = designs.Count == 1 ? FileNameOf(designs[0]) : "Cromaleta", Filter = "Cromaleta|*.cromapack|PNG|*.png|ICO|*.ico", OverwritePrompt = true };
        if (dialog.ShowDialog(this) != true) return;
        if (dialog.FilterIndex == 1) SaveExport(dialog.FileName, JsonSerializer.SerializeToUtf8Bytes(designs));
        else if (designs.Count == 1) SaveExport(dialog.FileName, Drawn(designs[0], dialog.FilterIndex == 3));
        else
        {
            try
            {
                string folder = Path.GetDirectoryName(dialog.FileName)!;
                if ((folder + Path.DirectorySeparatorChar).StartsWith(vm.Engine.History.Root + Path.DirectorySeparatorChar, FolderPaths.Comparison)) throw new UnauthorizedAccessException(folder);
                Alert(L($"{WriteAll(designs, folder, dialog.FilterIndex == 3)} iconos exportados", $"{designs.Count} icons exported", $"已导出 {designs.Count} 个图标"));
            }
            catch (Exception ex) { vm.Engine.History.Log(ex); Alert(Lang.Friendly(ex), true); }
        }
    }

    static byte[] Drawn(Design d, bool ico) => ico ? Painter.Ico(d) : Painter.Png(Painter.Draw(d, 512));
    internal static string FileNameOf(Design d)
    {
        string name = string.Concat(d.Name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? ' ' : c)).Trim().TrimEnd('.');
        // Windows keeps some names for itself, whatever comes after the first dot. The others are the ones Cromaleta uses inside a folder.
        return name.Length == 0 || System.Text.RegularExpressions.Regex.IsMatch(name, @"^((con|prn|aux|nul|com\d|lpt\d) *(\.|$)|cm-)", System.Text.RegularExpressions.RegexOptions.IgnoreCase) ? "Cromaleta " + name : name;
    }

    /// <summary>A file for each one. None that was there is written over.</summary>
    internal static int WriteAll(IEnumerable<Design> designs, string folder, bool ico)
    {
        int written = 0;
        foreach (var d in designs)
        {
            string name = FileNameOf(d), kind = ico ? ".ico" : ".png", file = Path.Combine(folder, name + kind);
            for (int i = 2; File.Exists(file); i++) file = Path.Combine(folder, $"{name} {i}{kind}");
            using var to = new FileStream(file, FileMode.CreateNew, FileAccess.Write);
            to.Write(Drawn(d, ico));
            written++;
        }
        return written;
    }
}
