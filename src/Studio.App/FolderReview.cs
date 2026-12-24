using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Studio.App.Platform;
using Studio.Art;
using Studio.Core;

namespace Studio.App;

/// <summary>What would be done with a folder. Without a design it stays as it is.</summary>
/// <param name="Strange">Its icon was put by another program.</param>
internal sealed record Proposed(Target Target, Design? Style, bool Strange = false);

/// <summary>Something to know before saying yes, in a few words, and all that there is to say about it.</summary>
/// <param name="Of">The folders that it is about, which carry the same mark.</param>
internal sealed record Notice(string Glyph, string Text, string Help, IReadOnlySet<string> Of);

/// <summary>What is told before anything is written.</summary>
internal static class Notices
{
    internal const string Lock = "\uE72E", Warning = "\uE7BA", Globe = "\uE774", Stays = "\uE738", Branch = "\uE943";

    internal static IReadOnlyList<Notice> About(IReadOnlyList<Proposed> plan, UiLanguage language)
    {
        static string Name(Proposed p) => Path.GetFileName(p.Target.Folder) is { Length: > 0 } name ? name : p.Target.Folder;
        var told = new List<Notice>();
        void Tell(string glyph, Proposed[] those, Func<string, string> one, Func<int, string> many, string help)
        {
            if (those.Length > 0) told.Add(new(glyph, those.Length == 1 ? one(Name(those[0])) : many(those.Length), help, those.Select(p => p.Target.Folder).ToHashSet(StringComparer.OrdinalIgnoreCase)));
        }
        // The reason is told once for all those that share it. Its first sentence says what happens, and the rest what to do about it.
        foreach (var same in plan.Where(p => p.Target.Error != null).GroupBy(p => language.Error(p.Target.Error)!).OrderByDescending(g => g.Count()))
        {
            string reason = FirstSentence(same.Key);
            Tell(Lock, [.. same], name => language.Tr($"{name} no cambia: ", $"{name} stays as it is: ", $"“{name}”保持不变：") + reason,
                n => language.Tr($"{n} no cambian: ", $"{n} stay as they are: ", $"{n} 个保持不变：") + reason, same.Key);
        }
        Tell(Stays, [.. plan.Where(p => p.Style == null && p.Target.Error == null)], name => language.Tr($"{name} no cambia: ninguna regla la nombra.", $"{name} stays as it is: no rule matches it.", $"“{name}”保持不变：没有匹配的规则。"),
            n => language.Tr($"{n} no cambian: ninguna regla las nombra.", $"{n} stay as they are: no rule matches them.", $"{n} 个保持不变：没有匹配的规则。"), "");
        var going = plan.Where(p => p.Style != null).ToArray();
        Tell(Warning, [.. going.Where(p => p.Strange)], name => language.Tr($"{name} pierde el icono de otro programa.", $"{name} loses an icon from another program.", $"“{name}”将失去其他程序设置的图标。"),
            n => language.Tr($"{n} pierden el icono de otro programa.", $"{n} lose an icon from another program.", $"{n} 个文件夹将失去其他程序设置的图标。"),
            language.Tr("Ya tiene un icono personalizado que no ha puesto Cromaleta. Vuelve si deshaces.", "It already has a custom icon that Cromaleta did not set. Undo brings it back.", "已有并非由 Cromaleta 设置的自定义图标，撤销后可恢复。"));
        Tell(Globe, [.. going.Where(p => p.Target.FromInternet)], name => language.Tr($"{name} trae ajustes de Internet, que se sustituyen.", $"{name} has settings from the Internet, which are replaced.", $"“{name}”带有来自互联网的设置，将被替换。"),
            n => language.Tr($"{n} traen ajustes de Internet, que se sustituyen.", $"{n} have settings from the Internet, which are replaced.", $"{n} 个文件夹带有来自互联网的设置，将被替换。"),
            language.Tr("Windows ignora por seguridad los ajustes descargados de Internet. Al aplicar, Cromaleta los sustituye por un archivo nuevo solo con el icono. Los originales vuelven si deshaces.",
                "Windows ignores settings downloaded from the Internet for safety. Applying replaces them with a new file that contains only the icon. Undo brings the originals back.",
                "Windows 出于安全考虑会忽略从互联网下载的设置。应用时会替换为仅包含图标的新文件，撤销后可恢复原设置。"));
        if (going.Any(p => p.Target.InGitRepository))
            told.Add(new(Branch, language.Tr("Git ignorará los iconos, también si deshaces.", "Git will ignore the icons, also after undo.", "Git 将忽略这些图标，撤销后仍然如此。"),
                language.Tr("Git ignorará desktop.ini y cm-*.ico mediante .git/info/exclude. Estas reglas locales se conservan al deshacer.", "Git will ignore desktop.ini and cm-*.ico via .git/info/exclude. These local rules remain after undo.",
                    "Git 将通过 .git/info/exclude 忽略 desktop.ini 和 cm-*.ico。撤销后，这些本地规则仍会保留。"), new HashSet<string>()));
        return told;
    }

    // «desktop.ini» has a stop that does not end anything.
    static string FirstSentence(string text)
    {
        for (int i = 0; i < text.Length; i++)
            if (text[i] == '。' || text[i] == '.' && (i + 1 == text.Length || text[i + 1] == ' ')) return text[..(i + 1)];
        return text;
    }

    /// <summary>What is always done before writing.</summary>
    internal static string Kept(IReadOnlyList<Proposed> plan, UiLanguage language) => language.Tr("Antes se guarda una copia.", "A backup is kept first.", "更改前会先保存备份。")
        + (plan.Any(p => p.Style != null && p.Target.HasIni && !p.Target.FromInternet) ? language.Tr(" Los demás ajustes de cada carpeta se conservan.", " Other settings of each folder are kept.", "文件夹的其他设置会保留。") : "");
}

internal partial class MainWindow
{
    // ---- Before and after, side by side

    /// <summary>A folder in a sheet. Without what it will be, it stays as it is.</summary>
    sealed record Pair(string Folder, Func<BitmapSource?> Was, Func<BitmapSource?>? Will, string Look = "", string Glyph = "", string Help = "");

    /// <summary>A folder as it is, an arrow and the folder as it will be.</summary>
    sealed class PairTile : Border
    {
        internal readonly Image Was = new() { Stretch = Stretch.Uniform, VerticalAlignment = VerticalAlignment.Center }, Will = new() { Stretch = Stretch.Uniform, VerticalAlignment = VerticalAlignment.Center };
        internal readonly TextBlock Arrow = I("\uE72A", 12, "Muted"), Title = T("", 12.5), Place = T("", 11.5, "Muted");
        internal readonly StackPanel Marks = new() { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        internal PairTile()
        {
            Arrow.Margin = M(8, 0, 8);
            Title.TextAlignment = Place.TextAlignment = TextAlignment.Center;
            var row = H(Was, Arrow, Will); row.HorizontalAlignment = HorizontalAlignment.Center;
            var name = new DockPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = M(0, 5), Children = { Marks, Title } };
            Child = Stack(row, name, Place);
            Padding = M(4, 6, 4, 6); Background = Brushes.Transparent;
            AutomationProperties.SetAutomationId(this, "Pair");
        }
    }

    /// <summary>As many folders as there are, each one as it is and as it will be.</summary>
    /// <param name="most">How tall it can be. If they do not fit, the wheel and the arrows bring the rest.</param>
    FrameworkElement Sheet(IReadOnlyList<Pair> pairs, double most)
    {
        // Where they are only matters when they are not all in the same place.
        bool apart = pairs.Select(p => Path.GetDirectoryName(p.Folder)).Distinct(StringComparer.OrdinalIgnoreCase).Skip(1).Any();
        bool one = pairs.Count == 1, few = pairs.Count <= 3;
        int columns = few ? pairs.Count : 4;
        double side = one ? 128 : few ? 88 : 60, step = side + (one || apart ? 56 : 40);
        Tiles<PairTile> tiles = null!;
        tiles = new(() => new(), (tile, i) =>
        {
            var pair = pairs[i];
            tile.Width = tiles.Grille.StepX;
            tile.Title.Text = NameIn(pair.Folder);
            tile.Title.FontSize = one ? 15 : 12.5; tile.Title.FontWeight = one ? FontWeights.SemiBold : FontWeights.Normal;
            tile.Place.Text = one ? pair.Folder : apart ? NameIn(Path.GetDirectoryName(pair.Folder) ?? pair.Folder) : "";
            tile.Place.Visibility = tile.Place.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            tile.Marks.Children.Clear();
            foreach (string glyph in pair.Glyph.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                tile.Marks.Children.Add(Gap(I(glyph, 11.5, "Accent"), 0, 1, 4));
            tile.Marks.Visibility = tile.Marks.Children.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            AutomationProperties.SetName(tile.Marks, pair.Help);
            bool stays = pair.Will == null;
            var was = pair.Was(); var will = pair.Will?.Invoke();
            tile.Was.Source = was; tile.Will.Source = will;
            tile.Was.Width = tile.Was.Height = stays ? side : Math.Round(side * .72); tile.Will.Width = tile.Will.Height = side;
            tile.Was.Visibility = was == null ? Visibility.Hidden : Visibility.Visible;
            tile.Will.Visibility = stays ? Visibility.Collapsed : will == null ? Visibility.Hidden : Visibility.Visible;
            tile.Arrow.Visibility = stays ? Visibility.Collapsed : Visibility.Visible;
            tile.Was.Opacity = stays && !Appearance.IsHighContrast ? .5 : 1;
            tile.Title.Foreground = C(stays ? "Muted" : "Text");
            tile.ToolTip = string.Join("\n", new[] { pair.Folder, pair.Look, pair.Help }.Where(t => t.Length > 0));
        }, (count, wide, tall) => new(columns, Math.Floor(wide / columns), step, Math.Floor(wide % columns / 2), 0, side));
        int rows = (pairs.Count + columns - 1) / columns;
        // Part of a row at the edge says that there are more.
        double all = rows * step, seen = Math.Max(1, Math.Floor(most / step - .4)) + .4;
        tiles.Height = all <= most ? all : Math.Floor(seen * step);
        bool walks = all > most;
        AutomationProperties.SetName(tiles, L("Antes y después", "Before and after", "更改前后"));
        AutomationProperties.SetAutomationId(tiles, "PairSheet");
        if (walks) { tiles.Focusable = true; tiles.FocusVisualStyle = null; }
        void Fresh() => tiles.Refresh();
        tiles.Loaded += (_, _) => { Pictures.Arrived += Fresh; tiles.Show(pairs.Count); };
        tiles.Unloaded += (_, _) => Pictures.Arrived -= Fresh;
        var frame = new Border { Child = tiles, CornerRadius = new(10), BorderThickness = new(1.5), BorderBrush = Brushes.Transparent };
        tiles.IsKeyboardFocusedChanged += (_, _) => frame.BorderBrush = tiles.IsKeyboardFocused ? C("Accent") : Brushes.Transparent;
        return frame;
    }

    /// <summary>What there is to know, one line each. All that there is to say is in its help.</summary>
    StackPanel NoticeLines(IReadOnlyList<Notice> notices)
    {
        var lines = Stack();
        foreach (var notice in notices)
        {
            var words = Body(notice.Text); words.Foreground = C("Text");
            var line = Split(Gap(I(notice.Glyph, 14, "Accent"), 0, 2, 9), words, Dock.Left);
            ((FrameworkElement)line.Children[0]).VerticalAlignment = VerticalAlignment.Top;
            line.Background = Brushes.Transparent;
            line.ToolTip = notice.Help.Length > 0 ? notice.Help : null;
            AutomationProperties.SetHelpText(words, notice.Help); AutomationProperties.SetAutomationId(words, "Notice");
            lines.Children.Add(Gap(line, 0, 0, 0, 5));
        }
        return lines;
    }

    // What a dialog leaves for its sheet, once its title, its lines and its buttons are in place.
    double SheetRoom(int lines) => Math.Max(116, ActualHeight - 88 - 42 - 48 - 56 - lines * 26 - 34);

    // ---- To put a design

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
                // An icon that Cromaleta did not put belongs to somebody, and that is told before it goes.
                HashSet<string> ours = list.Any(t => t.HasIcon) ? vm.Engine.PlanManaged(token).Where(t => t.Error == null).Select(t => t.Folder).ToHashSet(StringComparer.OrdinalIgnoreCase) : [];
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
                        candidates.Add(new(t, style, t.HasIcon && !ours.Contains(t.Folder)));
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
        // The global theme can find no folder at all.
        if (plan.Count == 0) { Alert(L("Sin cambios", "No changes")); return; }
        var accepted = plan.Where(p => p.Style != null).ToArray();
        int n = accepted.Length;
        var notices = Notices.About(plan, Lang);
        Pair Of(Proposed p)
        {
            string folder = p.Target.Folder;
            var about = notices.Where(t => t.Of.Contains(folder)).ToArray();
            return new(folder, () => Pictures.Now(folder), p.Style is { } style ? () => Pictures.Of(style) : null, p.Style is { } look ? Lang.Title(look) : "",
                string.Join(" ", about.Select(t => t.Glyph).Distinct()), string.Join("\n", about.Select(t => t.Help.Length > 0 ? t.Help : t.Text)));
        }
        // The ones that need to be looked at go first.
        var sheet = Sheet([.. plan.Select(Of).OrderBy(p => p.Glyph.Length > 0 ? 0 : 1)], SheetRoom(notices.Count + 1));
        var panel = Stack(Gap(sheet, 0, 4, 0, 14), NoticeLines(notices));
        double wide = plan.Count == 1 ? 470 : 660;
        if (n == 0) { Modal(L("Sin cambios", "No changes"), panel, null, null, wide); return; }
        var kept = Body(Notices.Kept(plan, Lang));
        AutomationProperties.SetAutomationId(kept, "ReviewKept");
        panel.Children.Add(kept);
        Modal(n == 1 ? L("Cambia 1 carpeta", "1 folder will change", "将更改 1 个文件夹") : L($"Cambian {n} carpetas", $"{n} folders will change", $"将更改 {n} 个文件夹"),
            panel, () => { Dismiss(); Execute(accepted); }, L($"Aplicar a {n}", $"Apply to {n}", $"应用到 {n} 个文件夹"), wide);
    }

    async void Execute(Proposed[] plan)
    {
        var token = Begin(L("Aplicando diseños…", "Applying designs…"), out var bar);
        try
        {
            var was = await Pictures.Take(plan.Take(Told).Select(p => p.Target.Folder));
            var jobs = new List<Job>();
            var rendered = new Dictionary<Design, byte[]>();
            foreach (var p in plan)
            {
                if (token.IsCancellationRequested) return;
                var d = p.Style!;
                if (!rendered.TryGetValue(d, out var ico))
                {
                    rendered.Add(d, ico = vm.Looks.Icon(d));
                    await Dispatcher.Yield(DispatcherPriority.Background);
                }
                jobs.Add(new Job(p.Target.Folder, Lang.Title(d), ico, p.Target.Revision, p.Target.ManagedId, d.Positions[0].Visible ? d.Symbol : "", p.Target.FromInternet));
            }
            bar.IsIndeterminate = false; bar.Maximum = jobs.Count;
            var results = await vm.Engine.ApplyAsync(jobs, new Progress<ProgressInfo>(p => bar.Value = p.Done), token);
            var errors = results.Where(r => r.Error != null).ToArray();
            int ok = results.Count - errors.Length;
            End(); FoldersWritten();
            var msg = L($"{ok} aplicadas · {errors.Length} errores · {jobs.Count - results.Count} sin procesar", $"{ok} applied · {errors.Length} errors · {jobs.Count - results.Count} unprocessed", $"已应用 {ok} 项 · 失败 {errors.Length} 项 · 未处理 {jobs.Count - results.Count} 项");
            if (errors.Length == 0 && ok == jobs.Count) msg = ok == 1 ? L("Carpeta personalizada", "Folder styled", "文件夹已个性化") : L($"{ok} carpetas personalizadas", $"{ok} folders styled", $"已个性化 {ok} 个文件夹");
            ShowResult(msg, [.. results.Where(r => r.Error == null).Select(r => r.Folder)], was, Failed(errors.Select(r => (r.Folder, r.Error!))));
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            vm.Engine.History.Log(ex);
            if (busy) End();
            Alert(Lang.Friendly(ex), true);
        }
        finally { if (busy) End(); }
    }

    // How many of them the result shows. The rest are counted.
    const int Told = 12;

    /// <summary>Those that could not be changed, told as the ones that were left out before.</summary>
    IReadOnlyList<Notice> Failed(IEnumerable<(string Folder, string Error)> errors) => Notices.About([.. errors.Select(e => new Proposed(new(e.Folder, false, e.Error), null))], Lang);

    // Show what Windows draws now, not what Cromaleta expects it to draw.
    void ShowResult(string message, string[] folders, IReadOnlyDictionary<string, BitmapSource?> was, IReadOnlyList<Notice> failed)
    {
        if (folders.Length == 0 && failed.Count == 0) { Alert(message); return; }
        var body = Stack();
        string[] seen = [.. folders.Take(Told)];
        if (seen.Length > 0)
            body.Children.Add(Gap(Sheet([.. seen.Select(f => new Pair(f, () => was.GetValueOrDefault(f) ?? Pictures.Bare, () => Pictures.Now(f)))], SheetRoom(failed.Count + 1)), 0, 4, 0, 12));
        if (folders.Length > seen.Length)
            body.Children.Add(Gap(Body(L($"Y {folders.Length - seen.Length} más.", $"And {folders.Length - seen.Length} more.", $"还有 {folders.Length - seen.Length} 个。")), 0, 0, 0, 8));
        body.Children.Add(NoticeLines(failed));
        double wide = seen.Length <= 1 ? 470 : 660;
        if (seen.Length == 0) { Modal(message, body, null, null, wide); return; }
        var history = ActionButton(Pages[TimePage], glyphs[TimePage], () => { Dismiss(); OpenTime(); });
        AutomationProperties.SetAutomationId(history, "ResultTime");
        var open = ActionButton(L("Ver en el Explorador", "Show in Explorer", "在资源管理器中查看"), "\uE8B7", () => { Dismiss(); ShowInExplorer(folders[0]); }, true);
        var buttons = H(history, Gap(open, 9));
        buttons.HorizontalAlignment = HorizontalAlignment.Right;
        body.Children.Add(Gap(buttons, 0, 8));
        Modal(message, body, null, null, wide);
        open.Focus();
    }

    BitmapSource? ReadShellIcon(string folder)
    {
        try { return ShellIcon.Read(folder); }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or IOException or System.Runtime.InteropServices.COMException)
        { vm.Engine.History.Log(ex); return null; }
    }

    // ---- To take it off

    async void ResetIcons()
    {
        if (busy) return;
        var folders = Selected;
        if (folders.Length == 0) { Alert(L("Marca al menos una carpeta.", "Select at least one folder.", "请至少选择一个文件夹。"), true); return; }
        var recursive = vm.Recursive;
        var token = Begin(L("Revisando carpetas…", "Checking folders…"), out _);
        Target[] planned;
        try { planned = await Task.Run(() => vm.Engine.Plan(folders, recursive, token).ToArray(), token); }
        catch (OperationCanceledException) { return; }
        catch (Exception ex) { vm.Engine.History.Log(ex); Alert(Lang.Friendly(ex), true); return; }
        finally { if (busy) End(); }
        var targets = planned.Where(t => t.Error == null && t.HasIcon).ToArray();
        var blocked = planned.Where(t => t.Error != null).ToArray();
        if (targets.Length == 0)
        {
            if (blocked.Length > 0) Modal(L("Sin cambios", "No changes"), NoticeLines(Notices.About([.. blocked.Select(t => new Proposed(t, null))], Lang)));
            else Alert(L("Estas carpetas ya tienen el icono de Windows.", "These folders already have the Windows icon.", "这些文件夹已使用 Windows 默认图标。"));
            return;
        }
        var words = Body(L("También los que puso otro programa. Los demás ajustes se conservan y podrás deshacerlo en la Máquina del tiempo.",
            "Including those set by other programs. Other settings are kept, and you can undo this in the Time machine.",
            "包括其他程序设置的图标。其他设置会保留，并可在时光机中撤销。"));
        AutomationProperties.SetAutomationId(words, "ResetWords");
        var content = Stack(Gap(Sheet([.. targets.Select(t => new Pair(t.Folder, () => Pictures.Now(t.Folder), () => Pictures.Bare))], SheetRoom(2 + (blocked.Length > 0 ? 1 : 0))), 0, 4, 0, 14));
        if (blocked.Length > 0) content.Children.Add(Gap(NoticeLines(Notices.About([.. blocked.Select(t => new Proposed(t, null))], Lang)), 0, 0, 0, 8));
        content.Children.Add(words);
        Modal(L("Volver al icono de Windows", "Use the standard Windows icon", "恢复 Windows 默认图标"),
            content, async () =>
        {
            Dismiss();
            var stop = Begin(L("Restaurando…", "Restoring…"), out var bar);
            var errors = new List<(string, string)>();
            int ok = 0;
            var batch = Guid.NewGuid();
            try
            {
                bar.IsIndeterminate = false; bar.Maximum = targets.Length;
                foreach (var t in targets)
                {
                    if (stop.IsCancellationRequested) break;
                    try { await Task.Run(() => vm.Engine.Reset(t.Folder, t.Revision, batch)); ok++; }
                    catch (Exception ex) { vm.Engine.History.Log(ex); errors.Add((t.Folder, ex.Message)); }
                    bar.Value++;
                }
            }
            finally { End(); FoldersWritten(); }
            if (errors.Count > 0) Modal(L("Revisar conflictos", "Review conflicts"), NoticeLines(Failed(errors)));
            else Alert(L($"{ok} restauradas", $"{ok} restored", $"已恢复 {ok} 个文件夹"));
        }, L("Restaurar", "Restore"), targets.Length == 1 ? 470 : 660);
    }
}
