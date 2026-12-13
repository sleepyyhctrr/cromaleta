using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using Studio.Art;
using Studio.Core;
using System.IO;
using System.Windows.Threading;

namespace Studio.App;

internal partial class MainWindow
{
    void PickFolders()
    {
        var dialog = new OpenFolderDialog { Multiselect = true, Title = L("Elige carpetas", "Choose folders") };
        if (dialog.ShowDialog(this) == true) AddFolders(dialog.FolderNames);
    }
    public void AddFolders(IEnumerable<string> paths)
    {
        var list = vm.Engine.Plan(paths, false);
        foreach (var item in list.Where(t => t.Error == null))
        {
            if (!vm.Folders.Contains(item.Folder, StringComparer.OrdinalIgnoreCase)) vm.Folders.Add(item.Folder);
            vm.Checked.Add(item.Folder);
        }
        Navigate(1);
        var errors = list.Where(t => t.Error != null).ToArray();
        if (errors.Length > 0) Alert($"{errors.Length} · {errors[0].Error}", true);
    }
    void FolderPage(StackPanel panel)
    {
        var choose = ActionButton(L("Añadir carpetas", "Add folders"), "\uE710", PickFolders, true);
        panel.Children.Add(Gap(Body(L("Suelta carpetas y elige un diseño en la biblioteca. Usa el pin para fijar el diseño actual a una carpeta.", "Drop folders and select a design from the library. Pin the current design to a specific folder.")), 0, 0, 0, 14));
        panel.Children.Add(Split(choose, Check(L("Incluir subcarpetas", "Include subfolders"), vm.Recursive, v => vm.Recursive = v)));
        if (vm.Folders.Count != 0)
        {
            var all = Check(L("Todas", "All"), vm.Checked.Count == vm.Folders.Count, on =>
            {
                vm.Checked.Clear(); if (on) vm.Checked.UnionWith(vm.Folders); Navigate(1);
            });
            panel.Children.Add(Gap(Split(all, B(L("Vaciar selección", "Clear list"), () =>
            { vm.Checked.Clear(); vm.Folders.Clear(); vm.Assigned.Clear(); Navigate(1); })), 0, 14, 0, 7));
            foreach (string path in vm.Folders)
            {
                var check = Check("", vm.Checked.Contains(path), v =>
                {
                    if (v) vm.Checked.Add(path); else vm.Checked.Remove(path);
                    BuildRail(); BuildPage(); BuildInspector();
                });
                System.Windows.Automation.AutomationProperties.SetName(check, path);
                bool pin = vm.Assigned.TryGetValue(path, out var custom);
                var art = custom ?? D;
                var icon = Pic(Thumb(art), 42);
                var style = Key(pin ? "\uE77A" : "\uE718", pin ? L("Usar diseño general", "Use shared design") : L("Fijar el diseño actual", "Pin current design"), () =>
                {
                    if (!vm.Assigned.Remove(path)) vm.Assigned[path] = D;
                    BuildPage(); BuildInspector();
                }, pin ? "Accent" : "Muted");
                var remove = Key("\uE711", L("Quitar de la lista", "Remove from list"), () => { vm.Folders.Remove(path); vm.Checked.Remove(path); vm.Assigned.Remove(path); Navigate(1); });
                var name = Stack(T(Path.GetFileName(path), 14, "Text", true), Gap(T(path, 12, "Muted"), 0, 2),
                    T(art.Title(En) + (pin ? L(" · Fijado", " · Pinned") : ""), 12, "Accent"));
                name.ToolTip = path;
                var row = Split(Split(H(check, Gap(icon, 0, 0, 12)), name, Dock.Left), H(style, remove));
                panel.Children.Add(Gap(Box(row), 0, 0, 0, 8));
            }
            panel.Children.Add(Gap(H(
                ActionButton(L("Auto-carátulas", "Auto-covers"), "\uE91B", AutoCovers),
                Gap(ActionButton(L("Comparar antes y después", "Compare before and after"), "\uE740", Compare), 8)), 0, 4));
        }
        var entries = vm.Engine.History.List().Where(e => e.State == Phase.Applied).DistinctBy(e => e.Folder, StringComparer.OrdinalIgnoreCase).ToList();
        if (entries.Count > 0)
        {
            panel.Children.Add(Heading(L("Personalizadas en este equipo", "Styled on this PC")));
            foreach (var e in entries.Take(100))
                panel.Children.Add(Gap(Split(T(e.Folder, 13, "Muted"), B(L("Seleccionar", "Select"), () => AddFolders([e.Folder]), e.Folder, "Field")), 0, 5));
        }
    }

    async void AutoCovers()
    {
        if (busy) return;
        if (Selected.Length == 0) { PickFolders(); if (Selected.Length == 0) return; }
        var folders = Selected;
        var recursive = vm.Recursive;
        var template = D;
        var token = Begin(L("Buscando carátulas…", "Scanning covers…"), out var bar);
        try
        {
            var targets = await Task.Run(() => vm.Engine.Plan(folders, recursive, token), token);
            var valid = targets.Where(t => t.Error == null).ToArray();
            bar.IsIndeterminate = false;
            bar.Maximum = Math.Max(1, valid.Length);
            int found = 0;
            foreach (var t in valid)
            {
                if (token.IsCancellationRequested) break;
                var match = CoverScanner.Detect(t.Folder, template, true);
                if (match != null)
                {
                    vm.Assigned[match.Folder] = match.Style;
                    found++;
                }
                bar.Value++;
                await Dispatcher.Yield(DispatcherPriority.Background);
            }
            End();
            BuildPage();
            BuildInspector();
            if (found > 0) Alert(L($"{found} carátulas detectadas · pulsa Aplicar para revisar", $"{found} covers detected · click Apply to review"));
            else Alert(L("No se encontraron imágenes ni ejecutables en las carpetas seleccionadas.", "No cover images or executables found in selected folders."), true);
        }
        catch (OperationCanceledException) { }
        finally { if (busy) End(); }
    }
    record Proposed(Target Target, Design? Style);
    async void Apply(bool rules)
    {
        if (busy) return;
        if (Selected.Length == 0) { PickFolders(); if (Selected.Length == 0) return; }
        string[] folders = Selected.OrderByDescending(p => p.Length).ToArray();
        var recursive = vm.Recursive;
        var assignments = new Dictionary<string, Design>(vm.Assigned, StringComparer.OrdinalIgnoreCase);
        var defaultDesign = D;
        var ruleset = vm.Prefs.Rules.ToArray();
        var token = Begin(L("Revisando carpetas…", "Checking folders…"), out _);
        List<Proposed> plan = [];
        try
        {
            plan = await Task.Run(() =>
            {
                var list = vm.Engine.Plan(folders, recursive, token);
                var candidates = new List<Proposed>();
                foreach (var t in list)
                {
                    token.ThrowIfCancellationRequested();
                    if (t.Error != null) { candidates.Add(new(t, null)); continue; }
                    var parent = folders.First(p => t.Folder.Equals(p, StringComparison.OrdinalIgnoreCase) || t.Folder.StartsWith(p + "\\", StringComparison.OrdinalIgnoreCase));
                    int depth = t.Folder[parent.Length..].Count(c => c == '\\');
                    try
                    {
                        Design? style = rules ? ruleset.FirstOrDefault(r => r.Matches(t.Folder, depth))?.Style
                            : assignments.GetValueOrDefault(t.Folder) ?? assignments.GetValueOrDefault(parent, defaultDesign);
                        candidates.Add(new(t, style));
                    }
                    catch (Exception ex) { candidates.Add(new(t with { Error = ex.Message }, null)); }
                }
                return candidates;
            }, token);
        }
        catch (OperationCanceledException) { return; }
        finally { End(); }
        var accepted = plan.Where(p => p.Style != null).ToArray();
        var n = accepted.Length;
        var panel = Stack(Body(L($"{n} cambios · {plan.Count - n} omitidas. Se guardará una copia de los metadatos antes de escribir.",
            $"{n} changes · {plan.Count - n} skipped. Metadata will be backed up before writing.")));
        var list = new ListBox { Background = C("Canvas"), Foreground = C("Text"), BorderThickness = new Thickness(0), Height = 310, Margin = M(0, 12), FontSize = 13 };
        ScrollViewer.SetHorizontalScrollBarVisibility(list, ScrollBarVisibility.Auto);
        VirtualizingPanel.SetIsVirtualizing(list, true);
        list.ItemsSource = plan.Select(p => $"{p.Style?.Title(En) ?? p.Target.Error ?? L("Sin regla", "Unmatched")}   {(p.Target.HasIcon ? "[INI + ICO] " : p.Target.HasIni ? "[INI] " : "")} {p.Target.Folder}").ToArray();
        panel.Children.Add(list);
        if (accepted.Any(p => p.Target.HasIni)) panel.Children.Add(Body(L("[INI] Ya existe desktop.ini. [INI + ICO] Hay un icono personalizado. Se conservarán las demás opciones.", "[INI] A desktop.ini exists. [INI + ICO] A custom icon is present. Other settings will be preserved.")));
        if (n == 0) { Modal(L("Sin cambios", "No changes"), panel, null, null, 620); return; }
        Modal(L("Revisar operación", "Review changes"), panel, () => { Dismiss(); Execute(accepted); }, L($"Aplicar a {n}", $"Apply to {n}"), 640);
    }
    CancellationToken Begin(string message, out ProgressBar bar)
    {
        active = new CancellationTokenSource();
        bar = new ProgressBar { IsIndeterminate = true, Height = 6, Foreground = C("Accent"), Background = C("Field"), BorderThickness = new Thickness(0) };
        var stop = ActionButton(L("Cancelar", "Cancel"), "\uE711", () => active?.Cancel());
        var card = Box(Stack(T(message, 17, "Text", true), Gap(bar, 0, 17, 0, 16), stop), "Panel", 20);
        card.Width = 410; card.VerticalAlignment = VerticalAlignment.Center;
        overlay.Child = card; overlay.Visibility = Visibility.Visible; stop.Focus(); return active.Token;
    }
    void End() { active?.Dispose(); active = null; Dismiss(); }
    async void Execute(Proposed[] plan)
    {
        var token = Begin(L("Aplicando diseños…", "Applying designs…"), out var bar);
        try
        {
            var jobs = new List<Job>();
            var rendered = new Dictionary<Design, byte[]>();
            foreach (var p in plan)
            {
                if (token.IsCancellationRequested) return;
                var d = p.Style!;
                if (!rendered.TryGetValue(d, out var ico))
                {
                    rendered.Add(d, ico = Painter.Ico(d));
                    await Dispatcher.Yield(DispatcherPriority.Background);
                }
                jobs.Add(new Job(p.Target.Folder, d.Title(En), ico, p.Target.Revision));
            }
            bar.IsIndeterminate = false; bar.Maximum = jobs.Count;
            var results = await vm.Engine.ApplyAsync(jobs, new Progress<ProgressInfo>(p => bar.Value = p.Done), token);
            var errors = results.Where(r => r.Error != null).ToArray();
            int ok = results.Count - errors.Length;
            End(); Navigate(6);
            var msg = L($"{ok} aplicadas · {errors.Length} errores · {jobs.Count - results.Count} sin procesar", $"{ok} applied · {errors.Length} errors · {jobs.Count - results.Count} unprocessed");
            if (errors.Length == 0) Alert(msg);
            else Modal(msg, Body(string.Join("\n\n", errors.Select(r => r.Folder + "\n" + r.Error))), null, null, 610);
        }
        finally { if (busy) End(); }
    }
    int historyLimit = 50;
    void History(StackPanel panel)
    {
        panel.Children.Add(Body(L("Deshaz primero el último cambio de cada carpeta. Si el contenido ha cambiado, la restauración se detendrá.",
            "Undo the latest change per folder first. Restoration stops if the contents have changed.")));
        var entries = vm.Engine.History.List();
        if (entries.Count == 0)
        {
            panel.Children.Add(Heading(L("Sin operaciones", "No changes yet")));
            panel.Children.Add(Body(L("Aquí podrás revertir tus cambios.", "You can undo your changes here."))); return;
        }
        var latest = entries.Where(x => x.State != Phase.Restored).DistinctBy(x => x.Folder, StringComparer.OrdinalIgnoreCase).ToArray();
        if (latest.FirstOrDefault() is { } last)
        {
            var batch = latest.Where(x => x.Batch == last.Batch).ToArray();
            if (batch.Length > 1) panel.Children.Add(Gap(ActionButton(L($"Revertir último lote ({batch.Length})", $"Undo last batch ({batch.Length})"), "\uE7A7", () => Restore(batch)), 0, 14));
        }
        foreach (var entry in entries.Take(historyLimit))
        {
            var text = entry.State switch
            {
                Phase.Applied => L("Aplicado", "Applied"),
                Phase.Restored => L("Restaurado", "Restored"),
                _ => L("Interrumpido", "Interrupted")
            };
            var row = Stack(T(Path.GetFileName(entry.Folder) + "   ·   " + entry.Style, 14, "Text", true),
                Gap(T(entry.Folder, 12, "Muted"), 0, 3), Gap(T($"{entry.Time.LocalDateTime:g}   ·   {text}", 12, entry.State == Phase.Applied ? "Good" : "Muted"), 0, 5));
            row.ToolTip = entry.Folder;
            FrameworkElement el = row;
            if (latest.Contains(entry))
                el = Split(row, Key("\uE7A7", L("Restaurar", "Restore"), () => Restore([entry]), "Accent"));
            panel.Children.Add(Gap(Box(el), 0, 10));
        }
        if (entries.Count > historyLimit) panel.Children.Add(B(L("Mostrar más", "Show more"), () => { historyLimit += 50; BuildPage(); }));
    }
    void Restore(Entry[] entries)
    {
        Modal(L("Restaurar iconos", "Restore icons"), Body(string.Join("\n", entries.Select(e => e.Folder))), async () =>
        {
            Dismiss();
            var token = Begin(L("Restaurando…", "Restoring…"), out var bar);
            var errors = new List<string>();
            int ok = 0;
            try
            {
                bar.IsIndeterminate = false; bar.Maximum = entries.Length;
                foreach (var e in entries)
                {
                    if (token.IsCancellationRequested) break;
                    try { await Task.Run(() => vm.Engine.Undo(e.Id)); ok++; }
                    catch (Exception ex) { vm.Engine.History.Log(ex); errors.Add(e.Folder + "\n" + ex.Message); }
                    bar.Value++;
                }
            }
            finally { End(); BuildPage(); }
            if (errors.Count > 0) Modal(L("Revisar conflictos", "Review conflicts"), Body(string.Join("\n", errors)));
            else Alert(L($"{ok} restauradas", $"{ok} restored"));
        }, L("Restaurar", "Restore"));
    }
}
