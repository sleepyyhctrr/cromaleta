using System.Windows;
using System.Windows.Controls;
using System.Text.Json;
using System.IO;
using System.Diagnostics;
using Studio.Art;
using Studio.Core;
using Studio.Core.Platform;
using Studio.Updates;
using Microsoft.Win32;
using System.Windows.Media;
using System.Windows.Automation;
using System.Windows.Controls.Primitives;

namespace Studio.App;

internal partial class MainWindow
{
    void SavePreset() => SaveCopy(D);
    void SaveCopy(Design design)
    {
        var name = Field(Lang.Title(design), L("Nombre", "Name")); name.MaxLength = 60;
        Modal(L("Guardar como preset", "Save as preset"), name, () =>
        {
            var label = name.Text.Trim();
            if (label.Length == 0 || vm.Prefs.Presets.Any(d => d.Name.Equals(label, StringComparison.OrdinalIgnoreCase)))
            { Alert(L("Elige un nombre único.", "Choose a unique name."), true); return; }
            var d = design with { Name = label, English = label, Collection = "Presets" };
            AddPresets([d]); Dismiss(); vm.Edit(d); Navigate(4); Alert(L("Preset guardado", "Preset saved"));
        }, L("Guardar", "Save"));
        name.Focus(); name.SelectAll();
    }
    void ManagePreset(Design d)
    {
        var duplicate = ActionButton(L("Duplicar", "Duplicate"), "\uE8C8", () => SaveCopy(d));
        var export = ActionButton(L("Exportar", "Export"), "\uE74E", () => ExportPack([d]));
        var delete = ActionButton(L("Eliminar", "Delete"), "\uE74D", () => Modal(L("Eliminar preset", "Delete preset"), Body(d.Name), () =>
        {
            vm.Change(vm.Prefs.Presets, d, remove: true); Dismiss(); BuildPage();
        }, L("Eliminar", "Delete")));
        Modal(d.Name, Stack(duplicate, Gap(export, 0, 9, 0, 9), delete));
    }
    void AddPresets(List<Design> designs)
    {
        if (vm.Prefs.Presets.Count + designs.Count > 256) throw new InvalidDataException("Max. 256 presets");
        var old = vm.Prefs.Presets;
        vm.Prefs.Presets = [.. old, .. designs];
        try { vm.Save(); } catch { vm.Prefs.Presets = old; throw; }
    }
    void ExportPack(List<Design> designs)
    {
        if (designs.Count == 0) { Alert(L("Primero guarda un preset.", "Save a preset first.")); return; }
        var dialog = new SaveFileDialog { FileName = "Cromaleta", Filter = "Cromaleta|*.cromapack" };
        if (dialog.ShowDialog(this) == true) SaveExport(dialog.FileName, JsonSerializer.SerializeToUtf8Bytes(designs));
    }
    void LoadPack()
    {
        var dialog = new OpenFileDialog { Filter = "Cromaleta|*.cromapack" };
        if (dialog.ShowDialog(this) != true) return;
        var items = Workspace.Read<List<Design>>(dialog.FileName);
        if (items.Count is < 1 or > 256) throw new InvalidDataException("1–256 presets");
        var used = vm.Prefs.Presets.Select(x => x.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var designs = new List<Design>();
        foreach (var item in items)
        {
            var raw = item.Validate().Title(Lang != UiLanguage.Spanish);
            var label = raw[..Math.Min(raw.Length, 60)];
            var name = label; int i = 1;
            while (!used.Add(name)) name = label + " " + (++i);
            designs.Add(item with { Name = name, English = name, Collection = "Presets" });
        }
        Modal(L("Importar presets", "Import presets"), Body(string.Join("\n", designs.Select(d => d.Name))), () =>
        { AddPresets(designs); Dismiss(); Navigate(4); }, L("Importar", "Import"));
    }

    void Rules(StackPanel panel)
    {
        string[] types = Lang.Labels(["Nombre exacto", "Expresión regular", "Ubicación", "Profundidad", "Extensión", "Categoría", "Tipo de proyecto"], ["Exact name", "Regular expression", "Location", "Depth", "Extension", "Category", "Project type"]);
        string[] hints = [Lang == UiLanguage.SimplifiedChinese ? "项目" : "Projects", Lang == UiLanguage.SimplifiedChinese ? "^照片.*" : "^Photos.*", L("Ruta absoluta", "Absolute path"), "0, 1, 2…", "png, md, jpg…", "git, photos, docs, music, finance, code, video, downloads, backup, other", string.Join(", ", Rule.Projects)];
        panel.Children.Add(Body(L("La primera regla que coincida fija el diseño. Solo se ejecutan bajo demanda sobre la selección de Mis carpetas.",
            "The first match sets the design. Rules run on demand on the selection in My folders.")));
        int kind = 0;
        var input = Field("", L("Valor", "Value"));
        var hint = Body(hints[0]);
        int projectIndex = 0;
        var projects = Choice("Node.js", ["Node.js", "Rust", "Python", ".NET", "Docker", "Obsidian", "Git", "Go", "Java", "PHP", "Ruby", "Flutter", "CMake", "Unity"],
            i => input.Text = Rule.Projects[projectIndex = i], 0);
        projects.Visibility = Visibility.Collapsed;
        var dropdown = Choice(types[0], types, i =>
        {
            kind = i;
            bool project = i == (int)MatchKind.Project;
            input.Visibility = project ? Visibility.Collapsed : Visibility.Visible;
            projects.Visibility = project ? Visibility.Visible : Visibility.Collapsed;
            input.Text = project ? Rule.Projects[projectIndex] : "";
            hint.Text = hints[i];
        }, 0);
        panel.Children.Add(Heading(L("Nueva regla", "New rule")));
        panel.Children.Add(Gap(dropdown, 0, 0, 0, 8)); panel.Children.Add(input); panel.Children.Add(projects); panel.Children.Add(Gap(hint, 0, 6));
        panel.Children.Add(Gap(ActionButton(L("Añadir con diseño actual", "Add with current design"), "\uE710", () =>
        {
            var rule = new Rule((MatchKind)kind, input.Text.Trim(), D).Validate();
            vm.Change(vm.Prefs.Rules, rule, limit: 100);
            BuildPage();
        }), 0, 10));
        panel.Children.Add(Gap(ActionButton(L("Añadir reglas sugeridas", "Add suggested rules"), "\uE945", SuggestRules), 0, 8));
        if (vm.Prefs.Rules.Count == 0) return;
        panel.Children.Add(Heading(L("Orden de evaluación", "Evaluation order")));
        foreach (var (index, r) in vm.Prefs.Rules.Index())
        {
            var up = Key("\uE70E", L("Subir", "Move up"), () =>
            {
                vm.MoveRuleUp(index); BuildPage();
            });
            up.IsEnabled = index > 0;
            var remove = Key("\uE74D", L("Eliminar regla", "Delete rule"), () => Modal(L("Eliminar regla", "Delete rule"), Body(r.Value), () =>
            { vm.RemoveAt(vm.Prefs.Rules, index); Dismiss(); BuildPage(); }));
            panel.Children.Add(Gap(Box(Split(Split(Gap(Pic(Thumb(r.Style), 38), 0, 0, 10), Stack(T(types[(int)r.Kind] + " · " + r.Value, 13, "Text", true),
                T(Lang.Title(r.Style), 12, "Muted")), Dock.Left), H(up, remove))), 0, 4));
        }
        panel.Children.Add(Gap(Check(L("Incluir subcarpetas", "Include subfolders"), vm.Recursive, v => vm.Recursive = v), 0, 13));
        panel.Children.Add(Gap(ActionButton(L("Previsualizar reglas", "Preview rules"), "\uE945", () => Apply(true), true), 0, 15));
    }
    const string MenuKey = @"Software\Classes\Directory\shell\Cromaleta";
    const string QuickMenuKey = @"Software\Classes\Directory\shell\CromaletaQuick";
    const string NewMenuKey = @"Software\Classes\Directory\Background\shell\CromaletaNew";
    void ChangeContextMenu(bool enable)
    {
        string exe = Path.Combine(Installation.Root, "Cromaleta.exe");
        string command = "\"" + exe + "\" \"%1\"";
        string quickCommand = "\"" + exe + "\" --quick \"%1\"";
        string newCommand = "\"" + exe + "\" --new \"%V\"";
        using (var existing = Registry.CurrentUser.OpenSubKey(MenuKey))
            if (enable && existing != null) throw new IOException(L("La entrada ya existe.", "Entry already exists."));
        using (var key = Registry.CurrentUser.OpenSubKey(MenuKey + @"\command"))
            if (key != null && (string?)key.GetValue("") != command) throw new IOException(L("Otra instalación controla la entrada.", "Another install owns the entry."));
        if (enable)
        {
            using var k = Registry.CurrentUser.CreateSubKey(MenuKey);
            k.SetValue("", "Cromaleta"); k.SetValue("Icon", "\"" + exe + "\",0");
            using var sub = k.CreateSubKey("command"); sub.SetValue("", command);
            using var qk = Registry.CurrentUser.CreateSubKey(QuickMenuKey);
            qk.SetValue("", Lang.Text("Cromaleta · Quick Paint")); qk.SetValue("Icon", "\"" + exe + "\",0");
            using var qsub = qk.CreateSubKey("command"); qsub.SetValue("", quickCommand);
            using var nk = Registry.CurrentUser.CreateSubKey(NewMenuKey);
            nk.SetValue("", L("Nueva carpeta con Cromaleta", "New folder with Cromaleta")); nk.SetValue("Icon", "\"" + exe + "\",0");
            using var nsub = nk.CreateSubKey("command"); nsub.SetValue("", newCommand);
        }
        else
        {
            Registry.CurrentUser.DeleteSubKey(MenuKey + @"\command", false);
            Registry.CurrentUser.DeleteSubKey(MenuKey, false);
            using var qkey = Registry.CurrentUser.OpenSubKey(QuickMenuKey + @"\command");
            if (qkey == null || (string?)qkey.GetValue("") == quickCommand)
            {
                Registry.CurrentUser.DeleteSubKey(QuickMenuKey + @"\command", false);
                Registry.CurrentUser.DeleteSubKey(QuickMenuKey, false);
            }
            using var nkey = Registry.CurrentUser.OpenSubKey(NewMenuKey + @"\command");
            if (nkey == null || (string?)nkey.GetValue("") == newCommand)
            {
                Registry.CurrentUser.DeleteSubKey(NewMenuKey + @"\command", false);
                Registry.CurrentUser.DeleteSubKey(NewMenuKey, false);
            }
        }
        BuildPage();
    }
    void SetAppearance(int theme, int accent)
    {
        var prefs = vm.Prefs;
        var previous = (prefs.Theme, prefs.Accent);
        if (previous == (theme, accent)) return;
        (prefs.Theme, prefs.Accent) = (theme, accent);
        try { vm.Save(); }
        catch { (prefs.Theme, prefs.Accent) = previous; throw; }
        App.Theme(theme, accent);
        RefreshAppearance();
    }

    UniformGrid AccentPicker(Action? dismiss = null)
    {
        var row = new UniformGrid { Rows = 1 };
        bool compact = dismiss != null;
        foreach (var (index, option) in Appearance.Accents.Index())
        {
            var name = L(option.Spanish, option.English);
            bool selected = vm.Prefs.Accent == index;
            string hex = option.Hex(App.Dark);
            double size = compact ? 22 : 27;
            var dot = Box(selected ? I("\uE73E", compact ? 11 : 13, "CtaFg") : null, hex, 0, false, 20);
            dot.Width = dot.Height = size;
            var ring = new Border { Child = dot, Padding = new Thickness(2), CornerRadius = new CornerRadius(24) };
            ring.HorizontalAlignment = HorizontalAlignment.Center;
            ring.BorderThickness = new Thickness(2);
            ring.BorderBrush = selected ? C("Accent") : Brushes.Transparent;
            var column = Stack(ring);
            if (!compact)
            {
                var caption = T(name, 12, selected ? "Accent" : "Muted", selected);
                caption.TextAlignment = TextAlignment.Center;
                column.Children.Add(Gap(caption, 0, 5));
            }
            var button = B(column, () =>
            {
                dismiss?.Invoke();
                SetAppearance(vm.Prefs.Theme, index);
            }, name);
            button.Padding = compact ? new Thickness(1) : new Thickness(2, 6, 2, 6);
            AutomationProperties.SetAutomationId(button, "Accent-" + index);
            AutomationProperties.SetItemStatus(button, selected ? L("Seleccionado", "Selected") : "");
            row.Children.Add(button);
        }
        return row;
    }

    FrameworkElement ThemePicker(Action? dismiss = null)
    {
        var names = Lang.Labels(["Sistema", "AMOLED", "Claro", "Arena Nirela", "Noche Índigo", "Bosque"],
            ["System", "AMOLED", "Light", "Nirela Sand", "Midnight Indigo", "Forest"]);
        var row = new UniformGrid { Rows = 1 };
        bool compact = dismiss != null;
        foreach (var (index, name) in names.Index())
        {
            bool selected = vm.Prefs.Theme == index;
            var surface = Appearance.SurfaceFor(index == 0 ? 1 : index);
            var tile = Box(null, surface.Rail, 0, true, compact ? 14 : 8);
            tile.BorderBrush = C("Line");
            tile.Height = compact ? 24 : 56;
            tile.Width = compact ? 24 : double.NaN;
            if (index == 0)
            {
                var day = ColorsEx.Parse(Appearance.SurfaceFor(2).Rail);
                var night = ColorsEx.Parse(Appearance.SurfaceFor(1).Rail);
                tile.Background = new LinearGradientBrush(new GradientStopCollection {
                    new(day, 0), new(day, .495), new(night, .505), new(night, 1)
                }, 45);
            }
            else if (!compact)
            {
                var accent = Appearance.Accents[App.CurrentAccent].Hex(index is 1 or 4 or 5);
                var sidebar = Stack();
                foreach (var paint in new[] { accent, surface.Muted, surface.Muted })
                    sidebar.Children.Add(new Border { Background = C(paint), CornerRadius = new CornerRadius(2),
                        Height = 4, Width = 16, Margin = M(0, 3, 0, 3), Opacity = paint == accent ? 1 : .45 });
                sidebar.VerticalAlignment = VerticalAlignment.Center;
                var paper = Box(null, surface.Panel, 0, false, 5);
                var pane = Box(null, surface.Field, 0, false, 5);
                pane.Width = 18;
                tile.Child = Gap(Split(Gap(sidebar, 0, 0, 6), Split(paper, Gap(pane, 3)), Dock.Left), 6, 6, 5, 5);
            }
            var frame = new Border
            {
                Child = tile, Padding = new Thickness(2), BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(compact ? 18 : 11), MaxWidth = compact ? 32 : 104,
                BorderBrush = selected ? C("Accent") : Brushes.Transparent
            };
            var column = Stack(frame);
            if (!compact)
            {
                var caption = T(name, 12, selected ? "Accent" : "Muted", selected);
                caption.TextAlignment = TextAlignment.Center;
                column.Children.Add(Gap(caption, 0, 4));
            }
            var item = B(column, () =>
            {
                dismiss?.Invoke();
                SetAppearance(index, vm.Prefs.Accent);
            }, name);
            item.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            item.Padding = compact ? new Thickness(1) : M(2, 4, 2, 7);
            AutomationProperties.SetAutomationId(item, "Theme-" + index);
            AutomationProperties.SetItemStatus(item, selected ? L("Seleccionado", "Selected") : "");
            row.Children.Add(item);
        }
        return row;
    }

    StackPanel WorkspaceSwitches(Action? dismiss = null)
    {
        var list = Stack();
        void Add(string id, string name, bool enabled, Action toggle)
        {
            var control = new CheckBox { Content = name, IsChecked = enabled, Style = (Style)FindResource("PreferenceSwitch") };
            // UI Automation can change IsChecked without raising Click.
            void Changed(object sender, RoutedEventArgs args)
            {
                if (control.IsChecked == enabled) return;
                dismiss?.Invoke();
                try { toggle(); }
                catch { control.IsChecked = enabled; throw; }
            }
            control.Checked += Changed;
            control.Unchecked += Changed;
            AutomationProperties.SetAutomationId(control, id);
            AutomationProperties.SetName(control, name);
            list.Children.Add(control);
        }
        Add("StudioFloating", L("Modo compacto", "Compact mode"), vm.Prefs.StudioFloating, ToggleStudioFloating);
        Add("HoverSidebar", L("Expandir barra al pasar el cursor", "Auto-expand sidebar on hover"), vm.Prefs.HoverSidebar, ToggleHoverSidebar);
        Add("SuperDock", L("Super Dock flotante", "Floating Super Dock"), vm.Prefs.SuperDock, ToggleSuperDock);
        if (Modern) Add("SmartDock", L("Dock inteligente", "Smart Dock", "智能工具栏"), vm.Prefs.SmartDock, ToggleSmartDock);
        Add("LiveChroma", L("Croma vivo en las vistas previas", "Living chroma in previews"), vm.Prefs.LiveChroma, ToggleLiveChroma);
        return list;
    }

    void Settings(StackPanel panel)
    {
        panel.Children.Add(Heading(L("Apariencia y temas", "Appearance & themes")));
        panel.Children.Add(ThemePicker());
        panel.Children.Add(Heading(L("Color temático", "Accent color")));
        panel.Children.Add(Box(AccentPicker(), "Card", 8, false, 14));

        panel.Children.Add(Heading(L("Interfaz y espacio de trabajo", "Interface & workspace")));
        panel.Children.Add(Gap(LayoutPicker(), 0, 0, 0, 8));
        string[] descriptions =
        [
            L("Vista original con controles junto a la biblioteca.", "Original view with controls next to the library.", "原始布局，控件位于资源库旁。"),
            L("Lienzo amplio con herramientas debajo y ajustes a la derecha.", "Wide canvas with tools below and settings on the right.", "宽大画布，底部工具栏和右侧设置。"),
            L("Galería ampliada y herramientas verticales en el estudio.", "Large gallery and vertical studio tools.", "大图标资源库和竖排工作室工具。"),
            L("Más diseños a la vista y controles flotantes compactos.", "More designs in view with compact floating controls.", "紧凑的浮动控件，可同时浏览更多设计。")
        ];
        panel.Children.Add(Gap(Body(descriptions[vm.Prefs.WorkspaceLayout]), 4, 0, 4, 12));
        panel.Children.Add(Box(WorkspaceSwitches(), "Card", 6, false, 12));
        panel.Children.Add(Heading(L("Animaciones", "Animations")));
        panel.Children.Add(Box(Tabs(Lang.Labels(["Sistema", "Fluidas", "Reducidas"], ["System", "Fluid", "Reduced"]), vm.Prefs.MotionMode,
            i =>
            {
                var old = vm.Prefs.MotionMode;
                if (old == i) return;
                vm.Prefs.MotionMode = i;
                try { vm.Save(); }
                catch { vm.Prefs.MotionMode = old; throw; }
                Motion.Mode = i;
                RefreshAll();
                Alert(Motion.Enabled ? L("Animaciones fluidas activadas", "Fluid animations enabled") :
                    L("Movimiento reducido", "Reduced motion"));
            }), "Field", 3));
        if (SystemParameters.HighContrast)
            panel.Children.Add(Body(L("El contraste alto de Windows desactiva el movimiento.", "Windows high contrast turns motion off.")));
        panel.Children.Add(Heading(L("Idioma", "Language")));
        panel.Children.Add(Box(Tabs(["Español", "English", "简体中文"], (int)Lang,
            i => { vm.SelectLanguage((UiLanguage)i); RefreshAll(); }), "Field", 3));
        panel.Children.Add(Heading(L("Actualizaciones", "Updates")));
        UpdateSection(panel);
        ExplorerSection(panel);
        panel.Children.Add(Heading(L("Datos y copias locales", "Local data and backups")));
        panel.Children.Add(Body(Journal.IsPortable
            ? L("Modo portable activo (portable.flag detectado). Preferencias e historial se guardan en la carpeta data junto al ejecutable.",
                "Portable mode active (portable.flag detected). Preferences and history are stored in the data folder next to the executable.")
            : L("Los iconos viajan con la carpeta. Conserva el historial para restaurar originales. Para modo 100 % portable en USB, crea un archivo vacío «portable.flag» junto a Cromaleta.exe.",
                "Icons travel with folders. Keep history files to restore originals. For 100% USB portable mode, place an empty «portable.flag» file next to Cromaleta.exe.")));
        panel.Children.Add(Gap(ActionButton(L("Guardar copia", "Save backup"), "\uE74E", Backup), 0, 10));
        panel.Children.Add(Gap(ActionButton(L("Abrir datos locales", "Open local data"), "\uE8B7", () => Process.Start(new ProcessStartInfo(vm.Engine.History.Root) { UseShellExecute = true })), 0, 7));
        FeedbackSection(panel);
    }
    void ExplorerSection(StackPanel panel)
    {
        panel.Children.Add(Heading(L("Explorador de Windows", "File Explorer")));
        if (Installation.IsPackaged)
        {
            // MSIX redirects HKCU writes to a private hive, so the classic Explorer entries would never appear.
            panel.Children.Add(Body(L("En la versión de Microsoft Store, Windows no permite añadir el menú contextual clásico. Crea carpetas con diseño desde «Mis carpetas» o con Ctrl+N.",
                "In the Microsoft Store version, Windows does not allow the classic context menu. Create styled folders from My folders or with Ctrl+N.")));
            return;
        }
        using var entry = Registry.CurrentUser.OpenSubKey(MenuKey + @"\command");
        var enabled = entry != null;
        bool modernMenu = WindowsSupport.IsWindows11OrLater(App.WindowsBuild);
        panel.Children.Add(Body(modernMenu
            ? L("Añade «Cromaleta», «Cromaleta · Quick Paint» y «Nueva carpeta con Cromaleta» (clic derecho en el espacio vacío de cualquier carpeta o del Escritorio, bajo «Mostrar más opciones» o con Shift+Clic derecho) solo para este usuario. Quítalo aquí antes de mover el ejecutable.",
                "Adds «Cromaleta», «Cromaleta · Quick Paint», and «New folder with Cromaleta» (right-click empty space inside any folder or Desktop, under Show more options or with Shift+Right-click) for the current user. Remove it here before moving the executable.")
            : L("Añade «Cromaleta», «Cromaleta · Quick Paint» y «Nueva carpeta con Cromaleta» (clic derecho en el espacio vacío de cualquier carpeta o del Escritorio) solo para este usuario. Quítalo aquí antes de mover el ejecutable.",
                "Adds «Cromaleta», «Cromaleta · Quick Paint», and «New folder with Cromaleta» (right-click empty space inside any folder or Desktop) for the current user. Remove it here before moving the executable.")));
        panel.Children.Add(Gap(ActionButton(enabled ? L("Quitar acceso", "Remove shortcut") : L("Añadir acceso", "Add shortcut"), "\uE8B7", () => ChangeContextMenu(!enabled)), 0, 8));
    }
    void FeedbackSection(StackPanel panel)
    {
        panel.Children.Add(Heading(L("Ayuda y comentarios", "Help & feedback")));
        panel.Children.Add(Body(L("Al reportar un problema se abre un borrador en GitHub con la versión, el canal y la compilación de Windows. Revísalo antes de publicarlo.",
            "Reporting a problem opens a GitHub draft with the app version, distribution channel and Windows build. Review it before posting.")));
        var channel = Feedback.Channel(Installation.IsPackaged, Journal.IsPortable);
        panel.Children.Add(Gap(ActionButton(L("Reportar un problema", "Report a problem"), "\uEBE8",
            () => OpenLink(Feedback.IssueUrl(UpdateChecker.CurrentVersion, channel, Environment.OSVersion.Version))), 0, 8));
        panel.Children.Add(Gap(ActionButton(L("Proponer una idea", "Suggest an idea"), "\uEA80", () => OpenLink(Feedback.IdeasUrl)), 0, 7));
        if (Installation.IsPackaged)
            panel.Children.Add(Gap(ActionButton(L("Valorar en Microsoft Store", "Rate on Microsoft Store"), "\uE734", () => OpenLink(Feedback.StoreReviewUri)), 0, 7));
    }
    void OpenLink(string uri)
    {
        try { Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true }); }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            try { Clipboard.SetText(uri); }
            catch (System.Runtime.InteropServices.ExternalException)
            {
                Modal(L("Abrir enlace", "Open link", "打开链接"), Field(uri, L("Enlace", "Link", "链接")), null, null, 610);
                return;
            }
            Alert(L("No se pudo abrir el navegador. Enlace copiado al portapapeles.", "Could not open the browser. Link copied to clipboard."), true);
        }
    }
    void Backup()
    {
        var dialog = new SaveFileDialog { FileName = "Cromaleta-" + DateTime.Now.ToString("yyyyMMdd"), Filter = "ZIP|*.zip" };
        if (dialog.ShowDialog(this) != true) return;
        using var ms = new MemoryStream();
        using (var zip = new System.IO.Compression.ZipArchive(ms, System.IO.Compression.ZipArchiveMode.Create, true))
        {
            foreach (var path in Directory.EnumerateFiles(vm.Engine.History.Root, "*.json"))
            {
                if (File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint)) throw new IOException("Link");
                using var output = zip.CreateEntry(Path.GetFileName(path)).Open();
                using var input = File.OpenRead(path); input.CopyTo(output);
            }
        }
        SaveExport(dialog.FileName, ms.ToArray());
    }
}
