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
        var known = vm.Folders.ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var item in list.Where(t => t.Error == null))
        {
            if (known.Add(item.Folder)) vm.Folders.Add(item.Folder);
            vm.Checked.Add(item.Folder);
        }
        Navigate(1);
        var errors = list.Where(t => t.Error != null).ToArray();
        if (errors.Length > 0) Alert($"{errors.Length} · {Lang.Error(errors[0].Error)}", true);
    }
    readonly List<(Image Icon, TextBlock Name)> sharedRows = [];
    void FolderPage(StackPanel panel)
    {
        var choose = ActionButton(L("Añadir carpetas", "Add folders"), "\uE710", PickFolders, true);
        var create = ActionButton(L("Nueva carpeta", "New folder"), "\uE8F4", () => OpenNewStyledFolder());
        panel.Children.Add(Gap(Body(L("Suelta carpetas y elige un diseño en la biblioteca. Usa el pin para fijar el diseño actual a una carpeta.", "Drop folders and select a design from the library. Pin the current design to a specific folder.")), 0, 0, 0, 14));
        panel.Children.Add(Split(H(choose, Gap(create, 8)), Gap(Check(L("Incluir subcarpetas", "Include subfolders"), vm.Recursive, v => vm.Recursive = v), 14)));
        if (vm.Folders.Count != 0)
        {
            var all = Check(L("Todas", "All"), vm.Checked.Count == vm.Folders.Count, on =>
            {
                vm.Checked.Clear(); if (on) vm.Checked.UnionWith(vm.Folders); Navigate(1);
            });
            panel.Children.Add(Gap(Split(all, B(L("Vaciar selección", "Clear list"), () =>
            { vm.Checked.Clear(); vm.Folders.Clear(); vm.Assigned.Clear(); folderLimit = 50; Navigate(1); })), 0, 14, 0, 7));
            panel.Children.Add(Gap(Split(ActionButton(L("Explorar árbol", "Explore tree"), "\uE8B7", ExploreTree),
                Gap(ActionButton(L("Repartir colores", "Distribute colors"), "\uE790", Palettes), 8)), 0, 0, 0, 10));
            var thumbnails = new Dictionary<Design, System.Windows.Media.Imaging.BitmapSource>();
            foreach (string path in vm.Folders.Take(folderLimit))
            {
                Border? rowCard = null;
                var check = Check("", vm.Checked.Contains(path), v =>
                {
                    if (v) vm.Checked.Add(path); else vm.Checked.Remove(path);
                    all.IsChecked = vm.Checked.Count == vm.Folders.Count;
                    rowCard!.BorderBrush = C(v ? "Accent" : "Line");
                    RefreshCount(); RefreshDestination();
                });
                System.Windows.Automation.AutomationProperties.SetName(check, path);
                bool pin = vm.Assigned.TryGetValue(path, out var custom);
                var art = custom ?? D;
                if (!thumbnails.TryGetValue(art, out var thumb)) thumbnails[art] = thumb = Thumb(art);
                var icon = Pic(thumb, 42);
                var style = Key(pin ? "\uE77A" : "\uE718", pin ? L("Usar diseño general", "Use shared design") : L("Fijar el diseño actual", "Pin current design"), () =>
                {
                    if (!vm.Assigned.Remove(path)) vm.Assigned[path] = D;
                    BuildPage(); RefreshDestination();
                }, pin ? "Accent" : "Muted");
                var remove = Key("\uE711", L("Quitar de la lista", "Remove from list"), () => { vm.Folders.Remove(path); vm.Checked.Remove(path); vm.Assigned.Remove(path); Navigate(1); });
                var caption = T(Lang.Title(art) + (pin ? L(" · Fijado", " · Pinned") : ""), 12, "Accent");
                if (!pin) sharedRows.Add((icon, caption));
                var name = Stack(T(Path.GetFileName(path), 14, "Text", true), Gap(T(path, 12, "Muted"), 0, 2), caption);
                name.ToolTip = path;
                var row = Split(Split(H(check, Gap(icon, 0, 0, 12)), name, Dock.Left), H(style, remove));
                rowCard = Box(row); rowCard.BorderBrush = C(vm.Checked.Contains(path) ? "Accent" : "Line");
                panel.Children.Add(Gap(rowCard, 0, 0, 0, 8));
            }
            if (vm.Folders.Count > folderLimit)
                panel.Children.Add(B(L("Mostrar más", "Show more"), () => { folderLimit += 50; RebuildEditor(); }));
            panel.Children.Add(Gap(H(
                ActionButton(L("Auto-carátulas", "Auto-covers"), "\uE91B", AutoCovers),
                Gap(ActionButton(L("Comparar antes y después", "Compare before and after"), "\uE740", Compare), 8)), 0, 4));
        }
        var entries = vm.Engine.History.List().Where(e => e.State != Phase.Restored).DistinctBy(e => e.Folder, StringComparer.OrdinalIgnoreCase).Where(e => e.State == Phase.Applied).ToList();
        if (entries.Count > 0)
        {
            panel.Children.Add(Heading(L("Personalizadas en este equipo", "Styled on this PC")));
            panel.Children.Add(Gap(ActionButton(L("Cambiar tema global", "Change global theme"), "\uE790", GlobalTheme), 0, 3, 0, 8));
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
            if (found > 0) Alert(L($"{found} carátulas detectadas · pulsa Aplicar para revisar", $"{found} covers detected · click Apply to review", $"找到 {found} 张封面 · 点击“应用”查看修改"));
            else Alert(L("No se encontraron imágenes ni ejecutables en las carpetas seleccionadas.", "No cover images or executables found in selected folders."), true);
        }
        catch (OperationCanceledException) { }
        finally { if (busy) End(); }
    }
    record Proposed(Target Target, Design? Style);
    async void Apply(bool rules, string[]? palette = null)
    {
        if (busy) return;
        if (Selected.Length == 0) { PickFolders(); if (Selected.Length == 0) return; }
        string[] folders = Selected;
        var roots = new HashSet<string>(folders, StringComparer.OrdinalIgnoreCase);
        int colorIndex = 0;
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
                    var parent = t.Folder;
                    while (!roots.Contains(parent)) parent = Path.GetDirectoryName(parent) ?? throw new InvalidDataException("Root");
                    int depth = t.Folder[parent.Length..].Count(c => c == '\\');
                    try
                    {
                        Design? style = rules ? vm.Engine.Inspect(t, path => Rule.FirstStyle(ruleset, path, depth))
                            : assignments.GetValueOrDefault(t.Folder) ?? assignments.GetValueOrDefault(parent, defaultDesign);
                        if (style != null && palette != null)
                            style = Palette.Tint(style, palette[colorIndex++ % palette.Length]);
                        candidates.Add(new(t, style));
                    }
                    catch (Exception ex) { candidates.Add(new(t with { Error = Lang.Text(ex.Message) }, null)); }
                }
                return candidates;
            }, token);
        }
        catch (OperationCanceledException) { return; }
        finally { End(); }
        Review(plan);
    }
    void Review(List<Proposed> plan)
    {
        var accepted = plan.Where(p => p.Style != null).ToArray();
        var n = accepted.Length;
        var panel = Stack(Body(L($"{n} cambios · {plan.Count - n} omitidas. Se guardará una copia de los metadatos antes de escribir.",
            $"{n} changes · {plan.Count - n} skipped. Metadata will be backed up before writing.", $"将修改 {n} 个文件夹，跳过 {plan.Count - n} 个。写入前会备份原有的图标设置。")));
        var list = new ListBox { Background = C("Canvas"), Foreground = C("Text"), BorderThickness = new Thickness(0), Height = Math.Clamp(plan.Count * 55 + 4, 110, 330), Margin = M(0, 12), FontSize = 13 };
        ScrollViewer.SetHorizontalScrollBarVisibility(list, ScrollBarVisibility.Disabled);
        VirtualizingPanel.SetIsVirtualizing(list, true);
        VirtualizingPanel.SetVirtualizationMode(list, VirtualizationMode.Recycling);
        list.ItemTemplate = (DataTemplate)FindResource("PlanTemplate");
        list.ItemContainerStyle = (Style)FindResource("BranchContainer");
        var samples = new Dictionary<Design, System.Windows.Media.Imaging.BitmapSource>();
        list.ItemsSource = plan.Select(p => new PlanRow(p.Target, p.Style, Lang, samples)).ToArray();
        panel.Children.Add(list);
        if (accepted.Any(p => p.Target.HasIni)) panel.Children.Add(Body(L("[INI] Ya existe desktop.ini. [INI + ICO] Hay un icono personalizado. Se conservarán las demás opciones.", "[INI] A desktop.ini exists. [INI + ICO] A custom icon is present. Other settings will be preserved.")));
        if (accepted.Any(p => p.Target.InGitRepository))
            panel.Children.Add(Body(L("Git ignorará desktop.ini y cm-*.ico mediante .git/info/exclude. Estas reglas locales se conservan al deshacer.",
                "Git will ignore desktop.ini and cm-*.ico via .git/info/exclude. These local rules remain after undo.")));
        if (n == 0) { Modal(L("Sin cambios", "No changes"), panel, null, null, 620); return; }
        Modal(L("Revisar operación", "Review changes"), panel, () => { Dismiss(); Execute(accepted); }, L($"Aplicar a {n}", $"Apply to {n}", $"应用到 {n} 个文件夹"), 640);
    }
    sealed class PlanRow(Target target, Design? style, UiLanguage language,
        Dictionary<Design, System.Windows.Media.Imaging.BitmapSource> samples)
    {
        public string Name => Path.GetFileName(target.Folder);
        public string Folder => target.Folder;
        public string Label => style == null ? language.Error(target.Error) ?? language.Tr("Sin regla", "Unmatched")
            : language.Title(style) + " · " + style.Color;
        public string Marker => target.HasIcon ? "[INI + ICO]" : target.HasIni ? "[INI]" : "";
        public string Details => Folder + "\n" + Label;
        public System.Windows.Media.Imaging.BitmapSource? Preview
        {
            get
            {
                if (style == null) return null;
                if (!samples.TryGetValue(style, out var sample)) samples[style] = sample = Painter.Draw(style, 48);
                return sample;
            }
        }
        public Visibility Show => style == null ? Visibility.Collapsed : Visibility.Visible;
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
                jobs.Add(new Job(p.Target.Folder, Lang.Title(d), ico, p.Target.Revision, p.Target.ManagedId, d.Positions[0].Visible ? d.Symbol : ""));
            }
            bar.IsIndeterminate = false; bar.Maximum = jobs.Count;
            var results = await vm.Engine.ApplyAsync(jobs, new Progress<ProgressInfo>(p => bar.Value = p.Done), token);
            var errors = results.Where(r => r.Error != null).ToArray();
            int ok = results.Count - errors.Length;
            End(); Navigate(6);
            var msg = L($"{ok} aplicadas · {errors.Length} errores · {jobs.Count - results.Count} sin procesar", $"{ok} applied · {errors.Length} errors · {jobs.Count - results.Count} unprocessed", $"已应用 {ok} 项 · 失败 {errors.Length} 项 · 未处理 {jobs.Count - results.Count} 项");
            if (errors.Length == 0) Alert(msg);
            else Modal(msg, Body(string.Join("\n\n", errors.Select(r => r.Folder + "\n" + Lang.Error(r.Error)))), null, null, 610);
        }
        finally { if (busy) End(); }
    }
    int historyLimit = 50, folderLimit = 50;
    void History(StackPanel panel)
    {
        panel.Children.Add(Body(L("Deshaz primero el último cambio de cada carpeta. Si el contenido ha cambiado, la restauración se detendrá; si la carpeta se movió, la fila aparece en gris para restaurarla a mano.",
            "Undo the latest change per folder first. Restoration stops if the contents have changed; if the folder was moved, its row appears greyed out for manual restoration.")));
        var entries = vm.Engine.History.List();
        if (entries.Count == 0)
        {
            panel.Children.Add(Heading(L("Sin operaciones", "No changes yet")));
            panel.Children.Add(Body(L("Aquí podrás revertir tus cambios.", "You can undo your changes here."))); return;
        }
        var latest = entries.Where(x => x.State != Phase.Restored).DistinctBy(x => x.Folder, StringComparer.OrdinalIgnoreCase).ToArray();
        var locationCache = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        bool Moved(Entry entry)
        {
            if (entry.State == Phase.Restored) return false;
            var key = entry.Folder + "\u0000" + entry.Identity;
            if (!locationCache.TryGetValue(key, out var moved))
                locationCache[key] = moved = !vm.Engine.CanRestoreAtOriginalLocation(entry);
            return moved;
        }
        if (latest.FirstOrDefault() is { } last)
        {
            var batch = latest.Where(x => x.Batch == last.Batch).ToArray();
            if (batch.Length > 1) panel.Children.Add(Gap(ActionButton(L($"Revertir último lote ({batch.Length})", $"Undo last batch ({batch.Length})", $"撤销上一批修改（{batch.Length} 项）"), "\uE7A7", () => Restore(batch)), 0, 14));
        }
        foreach (var entry in entries.Take(historyLimit))
        {
            var moved = Moved(entry);
            var text = entry.State switch
            {
                Phase.Applied => L("Aplicado", "Applied"),
                Phase.Restored => L("Restaurado", "Restored"),
                _ => L("Interrumpido", "Interrupted")
            };
            var status = moved ? L("Carpeta movida · restaurar a mano", "Folder moved · restore manually") : text;
            var row = Stack(T(Path.GetFileName(entry.Folder) + "   ·   " + entry.Style, 14, moved ? "Quiet" : "Text", !moved),
                Gap(T(entry.Folder, 12, moved ? "Quiet" : "Muted"), 0, 3),
                Gap(T($"{entry.Time.LocalDateTime:g}   ·   {status}", 12, moved ? "Quiet" : entry.State == Phase.Applied ? "Good" : "Muted"), 0, 5));
            row.ToolTip = moved
                ? entry.Folder + "\n" + L("La carpeta original ya no está en esa ruta o el volumen no coincide. Cromaleta no tocará otra carpeta en su lugar.",
                    "The original folder is no longer at that path or the volume does not match. Cromaleta will not touch a different folder in its place.")
                : entry.Folder;
            FrameworkElement el = row;
            if (moved)
                el.Opacity = 0.78;
            else if (latest.Contains(entry))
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
                    catch (Exception ex) { vm.Engine.History.Log(ex); errors.Add(e.Folder + "\n" + Lang.Text(ex.Message)); }
                    bar.Value++;
                }
            }
            finally { End(); BuildPage(); }
            if (errors.Count > 0) Modal(L("Revisar conflictos", "Review conflicts"), Body(string.Join("\n", errors)));
            else Alert(L($"{ok} restauradas", $"{ok} restored", $"已恢复 {ok} 个文件夹"));
        }, L("Restaurar", "Restore"));
    }
}
