using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Studio.Art;
using Studio.Core;
using System.IO;
using System.ComponentModel;

namespace Studio.App;

internal partial class MainWindow
{
    void SuggestRules()
    {
        string[] projectKeys = ["brief", "tools", "code", "git", "book", "star", "references", "plane", "chip", "games", "physics", "camera", "recipes", "shield"];
        var categories = new Dictionary<string, string>
        {
            ["photos"] = "camera", ["docs"] = "docs", ["music"] = "music", ["finance"] = "coins",
            ["code"] = "code", ["video"] = "film", ["downloads"] = "download", ["backup"] = "archive"
        };
        Design Style(string symbol) => Catalog.All.First(d => d.Symbol == symbol);
        var candidates = Rule.Projects.Select((p, i) => new Rule(MatchKind.Project, p, Style(projectKeys[i])))
            .Concat(categories.Select(pair => new Rule(MatchKind.Category, pair.Key, Style(pair.Value))))
            .Where(r => !vm.Prefs.Rules.Any(x => x.Kind == r.Kind && x.Value.Equals(r.Value, StringComparison.OrdinalIgnoreCase)))
            .Take(100 - vm.Prefs.Rules.Count).ToList();
        if (candidates.Count == 0) { Alert(L("No quedan sugerencias o no hay espacio.", "No new suggestions or no room left.")); return; }
        var chosen = new HashSet<Rule>(candidates);
        var body = Stack(Body(L("Se añaden al final. Puedes cambiar su prioridad después.", "Added at the end. You can reorder them later.")));
        foreach (var r in candidates)
            body.Children.Add(Gap(Split(Check(r.Value + "   ·   " + Lang.Title(r.Style), true, v =>
            {
                if (v) chosen.Add(r); else chosen.Remove(r);
            }), Pic(Thumb(r.Style), 32)), 0, 6));
        Modal(L("Reglas sugeridas", "Suggested rules"), body, () =>
        {
            var old = vm.Prefs.Rules;
            vm.Prefs.Rules = [.. old, .. candidates.Where(chosen.Contains)];
            try { vm.Save(); } catch { vm.Prefs.Rules = old; throw; }
            Dismiss(); BuildPage();
        }, L("Añadir reglas", "Add rules"));
    }

    void GlobalTheme()
    {
        if (busy) return;
        bool keep = true;
        var panel = Stack(Pic(Painter.Draw(D, 128), 98),
            Body(L("Sustituye los diseños de todas las carpetas activas del historial por el actual. Las carpetas que hayan cambiado se omitirán. Podrás deshacer el lote.",
                "Replace designs on all active folders in history with the current one. Changed folders are skipped. You can undo the batch.")),
            Gap(Check(L("Conservar símbolos registrados", "Keep recorded symbols"), true, v => keep = v), 0, 15),
            Gap(Body(L("Los cambios anteriores a v0.3 usan el símbolo del diseño actual.", "Changes made before v0.3 use the current design’s symbol.")), 0, 9));
        Modal(L("Cambiar tema global", "Change global theme"), panel, () => { Dismiss(); PlanTheme(keep); }, L("Revisar carpetas", "Review folders"));
    }
    async void PlanTheme(bool keep)
    {
        if (busy) return;
        var token = Begin(L("Verificando historial…", "Checking history…"), out _);
        var style = D;
        List<Proposed> plan = [];
        try
        {
            var targets = await Task.Run(() => vm.Engine.PlanManaged(token), token);
            var variants = new Dictionary<string, Design>();
            foreach (var target in targets)
            {
                var design = style;
                if (keep && !style.FullImage && target.Symbol is { } key && (key == "" || Catalog.Has(key)))
                {
                    if (!variants.TryGetValue(key, out var saved))
                    {
                        var positions = style.Positions.ToArray();
                        positions[0] = positions[0] with { Visible = key != "" };
                        variants[key] = saved = StickerStack.Stuck(style with { Symbol = key == "" ? style.Symbol : key, Positions = positions });
                    }
                    design = saved;
                }
                plan.Add(new(target, target.Error == null ? design : null));
            }
        }
        catch (OperationCanceledException) { return; }
        finally { End(); }
        Review(plan);
    }

    async void ExploreTree()
    {
        if (busy) return;
        var roots = vm.Folders.ToArray();
        var token = Begin(L("Explorando ramas…", "Exploring branches…"), out _);
        IReadOnlyList<Target> plan;
        try { plan = await Task.Run(() => vm.Engine.Plan(roots, true, token), token); }
        catch (OperationCanceledException) { return; }
        finally { End(); }
        var nodes = plan.DistinctBy(t => t.Folder, StringComparer.OrdinalIgnoreCase)
            .Select(t => new Branch(t, vm.Checked.Contains(t.Folder), Lang)).OrderBy(n => n.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        var map = nodes.ToDictionary(n => n.Target.Folder, StringComparer.OrdinalIgnoreCase);
        var top = new List<Branch>();
        foreach (var node in nodes)
        {
            if (map.TryGetValue(Path.GetDirectoryName(node.Target.Folder) ?? "", out var parent))
                parent.Children.Add(node);
            else { top.Add(node); node.Expanded = true; }
        }
        var counter = Count(0);
        var list = new ListBox
        {
            Height = Math.Min(Math.Clamp(nodes.Count * 38 + 4, 150, 424), Math.Max(186, ActualHeight - 355)), Background = C("Canvas"), Foreground = C("Text"),
            HorizontalContentAlignment = HorizontalAlignment.Stretch, BorderThickness = M(),
            ItemTemplate = (DataTemplate)FindResource("BranchTemplate"),
            ItemContainerStyle = (Style)FindResource("BranchContainer")
        };
        ScrollViewer.SetHorizontalScrollBarVisibility(list, ScrollBarVisibility.Disabled);
        ScrollViewer.SetCanContentScroll(list, true);
        VirtualizingPanel.SetIsVirtualizing(list, true);
        VirtualizingPanel.SetVirtualizationMode(list, VirtualizationMode.Recycling);
        var search = Field("", L("Filtrar carpetas", "Filter folders"));
        void UpdateCount()
        {
            int n = nodes.Count(x => x.Chosen);
            counter.Text = L($"{n} de {nodes.Count} · {nodes.Count(x => !x.Enabled)} omitidas", $"{n} of {nodes.Count} · {nodes.Count(x => !x.Enabled)} skipped", $"已选 {n} / {nodes.Count} 项 · 已跳过 {nodes.Count(x => !x.Enabled)} 项");
        }
        void Draw()
        {
            var visible = new List<Branch>();
            var filter = search.Text.Trim();
            foreach (var node in top) node.Flatten(visible, filter);
            list.ItemsSource = visible;
            UpdateCount();
        }
        search.TextChanged += (_, _) => Draw();
        list.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler((_, e) =>
        {
            if (e.OriginalSource is not ButtonBase { DataContext: Branch node } b) return;
            if (b is CheckBox check) node.Chosen = check.IsChecked == true;
            else if (b.Tag as string == "toggle") { node.Expanded = !node.Expanded; Draw(); }
            else node.SelectBranch(!node.AllSelected());
            UpdateCount();
        }));
        Draw();
        var bar = H(B(L("Expandir", "Expand"), () => { foreach (var node in nodes) node.Expanded = true; Draw(); }),
            B(L("Contraer", "Collapse"), () => { foreach (var node in nodes) node.Expanded = false; Draw(); }),
            B(L("Limpiar", "Clear"), () => { foreach (var node in nodes) node.Chosen = false; UpdateCount(); }));
        var panel = Stack(Body(L("La casilla elige una carpeta. El botón de rama incluye también sus descendientes, incluso los ocultos por el filtro.",
            "Check one folder or use the branch button to include all descendants, even those hidden by a filter.")),
            Gap(Split(Split(Gap(I("\uE721", 15), 0, 0, 8), search, Dock.Left), Gap(bar, 7)), 0, 10, 0, 9), list, Gap(counter, 0, 12));
        Modal(L("Explorar árbol", "Explore tree"), panel, () =>
        {
            var known = vm.Folders.ToHashSet(StringComparer.OrdinalIgnoreCase);
            vm.Checked.Clear();
            foreach (var node in nodes.Where(n => n.Chosen))
            {
                if (known.Add(node.Target.Folder)) vm.Folders.Add(node.Target.Folder);
                vm.Checked.Add(node.Target.Folder);
            }
            vm.Recursive = false;
            Dismiss(); Navigate(1);
        }, L("Usar selección", "Use selection"), 706);
    }
}

internal sealed class Branch(Target target, bool chosen, UiLanguage language) : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    public Target Target { get; } = target;
    public List<Branch> Children { get; } = [];
    public string Name => Path.GetFileName(Target.Folder);
    public string Hint => Target.Error == null ? Target.Folder : Target.Folder + "\n" + language.Error(Target.Error);
    public bool Enabled => Target.Error == null;
    public string Status => !Enabled ? language.Tr("Omitida", "Skipped") : Target.HasIcon ? language.Tr("Personalizada", "Custom") : "";
    public string ToggleLabel => language.Tr("Expandir o contraer", "Expand or collapse");
    public string SelectLabel => language.Tr("Marcar o quitar rama", "Select or clear branch");
    public bool Expanded { get; set; }
    public string Chevron => Expanded ? "\uE70D" : "\uE76C";
    public Visibility Toggle => Children.Count == 0 ? Visibility.Hidden : Visibility.Visible;
    public Thickness Indent { get; private set; }
    public bool Chosen
    {
        get => field;
        set
        {
            if (!Enabled || field == value) return;
            field = value; PropertyChanged?.Invoke(this, new(nameof(Chosen)));
        }
    } = chosen && target.Error == null;

    IEnumerable<(Branch Node, int Level)> Walk(bool includeCollapsed)
    {
        var stack = new Stack<(Branch Node, int Level)>();
        stack.Push((this, 0));
        while (stack.TryPop(out var item))
        {
            yield return item;
            if (!includeCollapsed && !item.Node.Expanded) continue;
            var children = item.Node.Children;
            for (int i = children.Count - 1; i >= 0; i--)
                stack.Push((children[i], item.Level + 1));
        }
    }

    public bool AllSelected() => Walk(true).All(x => !x.Node.Enabled || x.Node.Chosen);
    public void SelectBranch(bool value)
    {
        foreach (var (node, _) in Walk(true)) node.Chosen = value;
    }
    public void Flatten(List<Branch> result, string filter)
    {
        foreach (var (node, level) in Walk(filter.Length != 0))
        {
            if (!node.Name.Contains(filter, StringComparison.CurrentCultureIgnoreCase)) continue;
            node.Indent = new Thickness(Math.Min(11, level) * 16, 0, 0, 0);
            result.Add(node);
        }
    }
}
