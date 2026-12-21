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
    public async void AddFolders(IEnumerable<string> paths)
    {
        var chosen = paths.ToArray();
        // Several launches from Explorer can arrive together. None of them is dropped.
        while (busy) await Task.Delay(150);
        IReadOnlyList<Target> list;
        // A sleeping or slow drive must not freeze the window.
        var checking = Task.Run(() => vm.Engine.Plan(chosen, false));
        if (await Task.WhenAny(checking, Task.Delay(250)) != checking)
        {
            var token = Begin(L("Revisando carpetas…", "Checking folders…"), out _);
            try { list = await checking.WaitAsync(token); }
            catch (OperationCanceledException) { return; }
            finally { End(); }
        }
        else list = await checking;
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
        if (vm.Folders.Count > 0)
            panel.Children.Add(Gap(ActionButton(L("Volver al icono de Windows", "Use the standard Windows icon", "恢复 Windows 默认图标"), "\uE7A7", ResetIcons), 0, 8));
        var host = Stack();
        panel.Children.Add(host);
        Load(() => vm.Engine.Current().Where(e => e.State == Phase.Applied && !e.Cleared).Take(101)
            .Select(e => e with { Folder = vm.Engine.Locate(e) ?? e.Folder }).ToArray(), entries =>
        {
            if (entries.Length == 0) return;
            StyledFolders(host, entries);
        });
    }

    // Reads the history away from the window. The result is dropped if the page has changed meanwhile.
    void Load<T>(Func<T> read, Action<T> show)
    {
        int visit = ++pageLoad;
        _ = Run();
        async Task Run()
        {
            try
            {
                var value = await Task.Run(read);
                if (visit == pageLoad && IsLoaded) show(value);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                vm.Engine.History.Log(ex);
                if (visit == pageLoad) Alert(Lang.Friendly(ex), true);
            }
        }
    }
    int pageLoad;

    void StyledFolders(StackPanel panel, Entry[] entries)
    {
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
    async void ResetIcons()
    {
        if (busy) return;
        var folders = Selected;
        if (folders.Length == 0) { Alert(L("Marca al menos una carpeta.", "Select at least one folder.", "请至少选择一个文件夹。"), true); return; }
        var recursive = vm.Recursive;
        var token = Begin(L("Revisando carpetas…", "Checking folders…"), out _);
        Target[] targets;
        try { targets = await Task.Run(() => vm.Engine.Plan(folders, recursive, token).Where(t => t.Error == null && t.HasIcon).ToArray(), token); }
        catch (OperationCanceledException) { return; }
        finally { End(); }
        if (targets.Length == 0) { Alert(L("Estas carpetas ya tienen el icono de Windows.", "These folders already have the Windows icon.", "这些文件夹已使用 Windows 默认图标。")); return; }
        Modal(L("Volver al icono de Windows", "Use the standard Windows icon", "恢复 Windows 默认图标"), Stack(
            Body(L("Quita el icono personalizado, aunque lo haya puesto otro programa. Los demás ajustes de la carpeta se conservan y podrás deshacerlo en Historial.",
                "Removes the custom icon, even if another program set it. Other folder settings are kept, and you can undo this in History.",
                "移除自定义图标（包括其他程序设置的图标）。文件夹的其他设置会保留，并可在历史记录中撤销。")),
            Gap(Body(string.Join("\n", targets.Take(200).Select(t => t.Folder)) + (targets.Length > 200 ? "\n…" : "")), 0, 12)), async () =>
        {
            Dismiss();
            var stop = Begin(L("Restaurando…", "Restoring…"), out var bar);
            var errors = new List<string>();
            int ok = 0;
            var batch = Guid.NewGuid();
            try
            {
                bar.IsIndeterminate = false; bar.Maximum = targets.Length;
                foreach (var t in targets)
                {
                    if (stop.IsCancellationRequested) break;
                    try { await Task.Run(() => vm.Engine.Reset(t.Folder, t.Revision, batch)); ok++; }
                    catch (Exception ex) { vm.Engine.History.Log(ex); errors.Add(t.Folder + "\n" + Lang.Friendly(ex)); }
                    bar.Value++;
                }
            }
            finally { End(); BuildPage(); }
            if (errors.Count > 0) Modal(L("Revisar conflictos", "Review conflicts"), Body(string.Join("\n", errors)));
            else Alert(L($"{ok} restauradas", $"{ok} restored", $"已恢复 {ok} 个文件夹"));
        }, L("Restaurar", "Restore"), 560);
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
                    catch (Exception ex) { candidates.Add(new(t with { Error = ex.Message }, null)); }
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
        if (accepted.Any(p => p.Target.FromInternet))
            panel.Children.Add(Body(L("[WEB] Esa carpeta trae ajustes descargados de Internet y Windows los ignora por seguridad. Al aplicar, Cromaleta los sustituye por un archivo nuevo solo con el icono. Los originales vuelven si deshaces.",
                "[WEB] That folder has settings downloaded from the Internet, and Windows ignores them for safety. Applying replaces them with a new file that contains only the icon. Undo brings the originals back.",
                "[WEB] 该文件夹带有从互联网下载的设置，Windows 出于安全考虑会忽略它们。应用时会替换为仅包含图标的新文件，撤销后可恢复原设置。")));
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
        public string Marker => (target.HasIcon ? "[INI + ICO]" : target.HasIni ? "[INI]" : "") + (target.FromInternet ? " [WEB]" : "");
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
            var shown = plan.Take(4).Select(p => (p.Target.Folder, Before: ReadShellIcon(p.Target.Folder))).ToArray();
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
                jobs.Add(new Job(p.Target.Folder, Lang.Title(d), ico, p.Target.Revision, p.Target.ManagedId, d.Positions[0].Visible ? d.Symbol : "", p.Target.FromInternet));
            }
            bar.IsIndeterminate = false; bar.Maximum = jobs.Count;
            var results = await vm.Engine.ApplyAsync(jobs, new Progress<ProgressInfo>(p => bar.Value = p.Done), token);
            var errors = results.Where(r => r.Error != null).ToArray();
            int ok = results.Count - errors.Length;
            End(); BuildPage(); RefreshDestination();
            var msg = L($"{ok} aplicadas · {errors.Length} errores · {jobs.Count - results.Count} sin procesar", $"{ok} applied · {errors.Length} errors · {jobs.Count - results.Count} unprocessed", $"已应用 {ok} 项 · 失败 {errors.Length} 项 · 未处理 {jobs.Count - results.Count} 项");
            if (errors.Length == 0 && ok == jobs.Count) msg = ok == 1 ? L("Carpeta personalizada", "Folder styled", "文件夹已个性化") : L($"{ok} carpetas personalizadas", $"{ok} folders styled", $"已个性化 {ok} 个文件夹");
            if (errors.Length == 0) ShowResult(msg, results.Where(r => r.Record != null).Select(r => r.Folder).ToArray(), shown);
            else Modal(msg, Body(string.Join("\n\n", errors.Select(r => r.Folder + "\n" + Lang.Error(r.Error)))), null, null, 610);
        }
        finally { if (busy) End(); }
    }
    System.Windows.Media.Imaging.BitmapSource? ReadShellIcon(string folder)
    {
        try { return ShellIcon.Read(folder); }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or IOException or System.Runtime.InteropServices.COMException)
        { vm.Engine.History.Log(ex); return null; }
    }

    // Show what Windows draws now, not what Cromaleta expects it to draw.
    void ShowResult(string message, string[] folders, (string Folder, System.Windows.Media.Imaging.BitmapSource? Before)[] shown)
    {
        if (folders.Length == 0) { Alert(message); return; }
        var body = Stack();
        foreach (var (folder, before) in shown.Where(s => folders.Contains(s.Folder)))
        {
            var icons = H();
            if (before != null) { icons.Children.Add(Pic(before, 38)); icons.Children.Add(Gap(I("\uE72A", 14, "Muted"), 12, 0, 12)); }
            if (ReadShellIcon(folder) is { } after) icons.Children.Add(Pic(after, 48));
            var name = T(Path.GetFileName(folder), 14, "Text", true);
            name.ToolTip = folder;
            body.Children.Add(Gap(Box(Split(name, icons)), 0, 0, 0, 8));
        }
        if (folders.Length > shown.Length)
            body.Children.Add(Body(L($"Y {folders.Length - shown.Length} más.", $"And {folders.Length - shown.Length} more.", $"还有 {folders.Length - shown.Length} 个。")));
        var history = ActionButton(Pages[6], "\uE81C", () => { Dismiss(); Navigate(6); });
        System.Windows.Automation.AutomationProperties.SetAutomationId(history, "ResultHistory");
        var open = ActionButton(L("Ver en el Explorador", "Show in Explorer", "在资源管理器中查看"), "\uE8B7", () => { Dismiss(); ShowInExplorer(folders[0]); }, true);
        var buttons = H(history, Gap(open, 9));
        buttons.HorizontalAlignment = HorizontalAlignment.Right;
        body.Children.Add(Gap(buttons, 0, 10));
        Modal(message, body, null, null, 520);
        open.Focus();
    }

    void ShowInExplorer(string folder)
    {
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", $"/select,\"{folder}\"") { UseShellExecute = false })?.Dispose(); }
        catch (System.ComponentModel.Win32Exception ex) { vm.Engine.History.Log(ex); Alert(Lang.Friendly(ex), true); }
    }
    int historyLimit = 50, folderLimit = 50;
    void History(StackPanel panel)
    {
        panel.Children.Add(Body(L("Deshaz primero el último cambio de cada carpeta. Si has movido o renombrado una carpeta, Cromaleta la busca en sus unidades locales. Si su contenido de icono ha cambiado por fuera, la restauración se detiene.",
            "Undo the latest change per folder first. If you moved or renamed a folder, Cromaleta looks for it on its local drives. Restoration stops if something else changed its icon settings.",
            "请先撤销每个文件夹的最近一次更改。文件夹移动或重命名后，Cromaleta 会在本地驱动器中查找。如果图标设置已被外部修改，恢复会停止。")));
        var host = Stack();
        panel.Children.Add(host);
        int limit = historyLimit;
        Load(() =>
        {
            var entries = vm.Engine.History.List();
            var latest = vm.Engine.Current();
            var places = new Dictionary<string, string?>();
            foreach (var e in entries.Take(limit).Concat(latest).Where(e => e.State != Phase.Restored))
                if (places.Count < limit * 2 && !places.ContainsKey(e.Identity)) places[e.Identity] = vm.Engine.Locate(e);
            return (entries, latest, places);
        }, data => ShowHistory(host, data.entries, data.latest, data.places));
    }

    void ShowHistory(StackPanel panel, IReadOnlyList<Entry> entries, IReadOnlyList<Entry> current, Dictionary<string, string?> places)
    {
        if (entries.Count == 0)
        {
            panel.Children.Add(Heading(L("Sin operaciones", "No changes yet")));
            panel.Children.Add(Body(L("Aquí podrás revertir tus cambios.", "You can undo your changes here."))); return;
        }
        var latest = current.ToHashSet();
        var steps = entries.Where(e => e.State != Phase.Restored).GroupBy(e => e.Identity).ToDictionary(g => g.Key, g => g.Count());
        if (current.FirstOrDefault() is { } last)
        {
            var batch = current.Where(x => x.Batch == last.Batch).ToArray();
            if (batch.Length > 1) panel.Children.Add(Gap(ActionButton(L($"Revertir último lote ({batch.Length})", $"Undo last batch ({batch.Length})", $"撤销上一批修改（{batch.Length} 项）"), "\uE7A7", () => Restore(batch)), 0, 14));
        }
        foreach (var entry in entries.Take(historyLimit))
        {
            string? place = places.GetValueOrDefault(entry.Identity, entry.Folder);
            bool missing = entry.State != Phase.Restored && place == null;
            var folder = entry.State == Phase.Restored ? entry.Folder : place ?? entry.Folder;
            bool moved = !missing && !folder.Equals(entry.Folder, StringComparison.OrdinalIgnoreCase);
            var text = entry.State switch
            {
                Phase.Applied => L("Aplicado", "Applied"),
                Phase.Restored => L("Restaurado", "Restored"),
                _ => L("Interrumpido", "Interrupted")
            };
            var status = missing ? L("Carpeta no encontrada", "Folder not found", "未找到文件夹") : moved ? text + " · " + L("carpeta movida", "folder moved", "文件夹已移动") : text;
            var style = entry.Cleared ? L("Icono de Windows", "Windows icon", "Windows 图标") : entry.Style;
            var row = Stack(T(Path.GetFileName(folder) + "   ·   " + style, 14, missing ? "Muted" : "Text", !missing),
                Gap(T(folder, 12, "Muted"), 0, 3),
                Gap(T($"{entry.Time.LocalDateTime:g}   ·   {status}", 12, missing ? "Danger" : entry.State == Phase.Applied ? "Good" : "Muted"), 0, 5));
            row.ToolTip = missing
                ? folder + "\n" + L("La carpeta se eliminó o su unidad no está conectada. Cromaleta no tocará otra carpeta en su lugar.",
                    "The folder was deleted or its drive is not connected. Cromaleta will not touch a different folder in its place.",
                    "该文件夹已被删除，或其驱动器未连接。Cromaleta 不会修改其他文件夹。")
                : moved ? folder + "\n" + L("Antes: ", "Before: ", "之前：") + entry.Folder : folder;
            FrameworkElement el = row;
            if (!missing && latest.Contains(entry))
            {
                var actions = H();
                if (steps.GetValueOrDefault(entry.Identity) > 1)
                    actions.Children.Add(B(L("Volver al original", "Back to original", "恢复到最初状态"), () => RestoreOriginal(entry, folder),
                        L("Deshace todos los cambios de esta carpeta", "Undoes every change to this folder", "撤销此文件夹的所有更改"), "Field"));
                actions.Children.Add(Gap(Key("\uE7A7", L("Restaurar", "Restore"), () => Restore([entry with { Folder = folder }]), "Accent"), 6));
                el = Split(row, actions);
            }
            panel.Children.Add(Gap(Box(el), 0, 10));
        }
        if (entries.Count > historyLimit) panel.Children.Add(B(L("Mostrar más", "Show more"), () => { historyLimit += 50; BuildPage(); }));
    }

    void RestoreOriginal(Entry entry, string folder)
    {
        Modal(L("Volver al original", "Back to original", "恢复到最初状态"), Body(folder), async () =>
        {
            Dismiss();
            Begin(L("Restaurando…", "Restoring…"), out _);
            string? error = null;
            try { await Task.Run(() => vm.Engine.UndoAll(entry.Id)); }
            catch (Exception ex) { vm.Engine.History.Log(ex); error = Lang.Friendly(ex); }
            finally { End(); BuildPage(); }
            if (error != null) Modal(L("Revisar conflictos", "Review conflicts"), Body(folder + "\n" + error));
            else Alert(L("Carpeta restaurada", "Folder restored", "文件夹已恢复"));
        }, L("Restaurar", "Restore"));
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
                    catch (Exception ex) { vm.Engine.History.Log(ex); errors.Add(e.Folder + "\n" + Lang.Friendly(ex)); }
                    bar.Value++;
                }
            }
            finally { End(); BuildPage(); }
            if (errors.Count > 0) Modal(L("Revisar conflictos", "Review conflicts"), Body(string.Join("\n", errors)));
            else Alert(L($"{ok} restauradas", $"{ok} restored", $"已恢复 {ok} 个文件夹"));
        }, L("Restaurar", "Restore"));
    }
}
