using System.Windows;
using System.Windows.Controls;
using System.Text.Json;
using System.IO;
using System.Diagnostics;
using Studio.Art;
using Studio.Core;
using Microsoft.Win32;

namespace Studio.App;

internal partial class MainWindow
{
    void Home(StackPanel panel)
    {
        panel.Children.Add(Heading(L("Tu escritorio, a tu manera", "A workspace of your own")));
        panel.Children.Add(Body(L("Arrastra carpetas a la ventana. Selecciona un diseño y revisa los cambios antes de aplicarlos. Cada operación queda en el historial.",
            "Drop folders onto the window. Choose a design, then review the changes before applying them. Find each operation in History.")));
        panel.Children.Add(Gap(ActionButton(L("Elegir carpetas", "Choose folders"), "\uE8B7", PickFolders, true), 0, 15));
        panel.Children.Add(Heading(L("Accesos rápidos", "Quick actions")));
        foreach (int i in new[] { 2, 3, 4, 5, 6 }) panel.Children.Add(Gap(ActionButton(Pages[i], glyphs[i], () => Navigate(i)), 0, 3, 0, 4));
        panel.Children.Add(Heading(L("Tu biblioteca", "Your library")));
        panel.Children.Add(Body(L($"{Catalog.All.Count} diseños · {vm.Prefs.Favorites.Count} favoritos · {vm.Prefs.Presets.Count} presets",
            $"{Catalog.All.Count} designs · {vm.Prefs.Favorites.Count} favorites · {vm.Prefs.Presets.Count} presets")));
    }

    void SavePreset() => SaveCopy(D);
    void SaveCopy(Design design)
    {
        var name = Field(design.Title(En), L("Nombre", "Name")); name.MaxLength = 60;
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
            vm.Prefs.Presets.Remove(d); vm.Save(); Dismiss(); BuildPage();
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
            var raw = item.Validate().Title(En);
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
        string[] types = En ? ["Exact name", "Regular expression", "Location", "Depth", "Extension", "Category"] :
            ["Nombre exacto", "Expresión regular", "Ubicación", "Profundidad", "Extensión", "Categoría"];
        string[] hints = ["Projects", "^Photos.*", L("Ruta absoluta", "Absolute path"), "0, 1, 2…", "png, md, jpg…", "git, photos, docs, music, finance, code, other"];
        panel.Children.Add(Body(L("La primera regla que coincida fija el diseño. Solo se ejecutan bajo demanda sobre la selección de Mis carpetas.",
            "The first match sets the design. Rules run on demand on the selection in My folders.")));
        int kind = 0;
        var input = Field("", L("Valor", "Value"));
        var hint = Body(hints[0]);
        var dropdown = Choice(types[0], types, i => { kind = i; hint.Text = hints[i]; }, 0);
        panel.Children.Add(Heading(L("Nueva regla", "New rule")));
        panel.Children.Add(Gap(dropdown, 0, 0, 0, 8)); panel.Children.Add(input); panel.Children.Add(Gap(hint, 0, 6));
        panel.Children.Add(Gap(ActionButton(L("Añadir con diseño actual", "Add with current design"), "\uE710", () =>
        {
            var rule = new Rule((MatchKind)kind, input.Text.Trim(), D).Validate();
            if (vm.Prefs.Rules.Count >= 100) throw new InvalidDataException("Max. 100");
            vm.Prefs.Rules.Add(rule);
            try { vm.Save(); } catch { vm.Prefs.Rules.RemoveAt(vm.Prefs.Rules.Count - 1); throw; }
            BuildPage();
        }), 0, 10));
        if (vm.Prefs.Rules.Count == 0) return;
        panel.Children.Add(Heading(L("Orden de evaluación", "Evaluation order")));
        foreach (var (index, r) in vm.Prefs.Rules.Index())
        {
            var up = Key("\uE70E", L("Subir", "Move up"), () =>
            {
                vm.Prefs.Rules.RemoveAt(index); vm.Prefs.Rules.Insert(index - 1, r); vm.Save(); BuildPage();
            });
            up.IsEnabled = index > 0;
            var remove = Key("\uE74D", L("Eliminar regla", "Delete rule"), () => Modal(L("Eliminar regla", "Delete rule"), Body(r.Value), () =>
            { vm.Prefs.Rules.RemoveAt(index); vm.Save(); Dismiss(); BuildPage(); }));
            panel.Children.Add(Gap(Box(Split(Split(Gap(Pic(Thumb(r.Style), 38), 0, 0, 10), Stack(T(types[(int)r.Kind] + " · " + r.Value, 13, "Text", true),
                T(r.Style.Title(En), 12, "Muted")), Dock.Left), H(up, remove))), 0, 4));
        }
        panel.Children.Add(Gap(Check(L("Incluir subcarpetas", "Include subfolders"), vm.Recursive, v => vm.Recursive = v), 0, 13));
        panel.Children.Add(Gap(ActionButton(L("Previsualizar reglas", "Preview rules"), "\uE945", () => Apply(true), true), 0, 15));
    }
    const string MenuKey = @"Software\Classes\Directory\shell\Cromaleta";
    const string QuickMenuKey = @"Software\Classes\Directory\shell\CromaletaQuick";
    void ChangeContextMenu(bool enable)
    {
        string exe = Environment.ProcessPath!;
        string command = "\"" + exe + "\" \"%1\"";
        string quickCommand = "\"" + exe + "\" --quick \"%1\"";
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
            qk.SetValue("", "Cromaleta · Quick Paint"); qk.SetValue("Icon", "\"" + exe + "\",0");
            using var qsub = qk.CreateSubKey("command"); qsub.SetValue("", quickCommand);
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
        }
        BuildPage();
    }
    void Settings(StackPanel panel)
    {
        panel.Children.Add(Heading(L("Apariencia", "Appearance")));
        panel.Children.Add(Box(Tabs(En ? ["System", "Dark", "Light"] : ["Sistema", "Oscuro", "Claro"], vm.Prefs.Theme,
            i => { vm.Prefs.Theme = i; vm.Save(); App.Theme(i); RefreshAll(); }), "Field", 3));
        panel.Children.Add(Heading(L("Idioma", "Language")));
        panel.Children.Add(Box(Tabs(["Español", "English"], En ? 1 : 0, i => { vm.Prefs.English = i == 1; vm.Save(); RefreshAll(); }), "Field", 3));
        panel.Children.Add(Heading(L("Explorador de Windows", "File Explorer")));
        using var entry = Registry.CurrentUser.OpenSubKey(MenuKey + @"\command");
        var enabled = entry != null;
        panel.Children.Add(Body(L("Añade «Cromaleta» y «Cromaleta · Quick Paint» en «Mostrar más opciones» solo para este usuario. Quítalo aquí antes de mover el ejecutable.",
            "Adds «Cromaleta» and «Cromaleta · Quick Paint» under Show more options for the current user. Remove it here before moving the executable.")));
        panel.Children.Add(Gap(ActionButton(enabled ? L("Quitar acceso", "Remove shortcut") : L("Añadir acceso", "Add shortcut"), "\uE8B7", () => ChangeContextMenu(!enabled)), 0, 8));
        panel.Children.Add(Heading(L("Datos y copias locales", "Local data and backups")));
        panel.Children.Add(Body(Journal.IsPortable
            ? L("Modo portable activo (portable.flag detectado). Preferencias e historial se guardan en la carpeta data junto al ejecutable.",
                "Portable mode active (portable.flag detected). Preferences and history are stored in the data folder next to the executable.")
            : L("Los iconos viajan con la carpeta. Conserva el historial para restaurar originales. Para modo 100 % portable en USB, crea un archivo vacío «portable.flag» junto a Cromaleta.exe.",
                "Icons travel with folders. Keep history files to restore originals. For 100% USB portable mode, place an empty «portable.flag» file next to Cromaleta.exe.")));
        panel.Children.Add(Gap(ActionButton(L("Guardar copia", "Save backup"), "\uE74E", Backup), 0, 10));
        panel.Children.Add(Gap(ActionButton(L("Abrir datos locales", "Open local data"), "\uE8B7", () => Process.Start(new ProcessStartInfo(vm.Engine.History.Root) { UseShellExecute = true })), 0, 7));
        panel.Children.Add(Heading($"Cromaleta   ·   {UpdateChecker.CurrentVersion}" + (Journal.IsPortable ? L("   ·   Portable", "   ·   Portable") : "")));
        panel.Children.Add(Body(L("Local y sin telemetría. Comprobar versiones y abrir Releases son acciones 100 % manuales.",
            "Local, no telemetry. Checking for updates and opening Releases are 100% manual actions.")));
        var repo = Field(vm.Prefs.Releases ?? "", "GitHub · owner/repo", s =>
        {
            if (s != "" && !UpdateChecker.IsValidRepo(s)) throw new FormatException("owner/repo");
            vm.Prefs.Releases = s; vm.Save();
        });
        panel.Children.Add(Gap(T(L("Repositorio GitHub (propietario/proyecto)", "GitHub repository (owner/project)"), 12, "Muted"), 0, 10));
        var checkBtn = ActionButton(L("Comprobar versión", "Check updates"), "\uE72C", () => CheckForUpdates());
        var openBtn = ActionButton("Releases", "\uE8A7", () =>
        {
            var path = vm.Prefs.Releases;
            if (string.IsNullOrEmpty(path)) { Alert(L("Configura primero un repositorio publicado.", "Set a published repository first.")); return; }
            Process.Start(new ProcessStartInfo($"https://github.com/{path}/releases/latest") { UseShellExecute = true });
        });
        panel.Children.Add(Gap(Split(repo, Gap(H(checkBtn, Gap(openBtn, 8)), 9)), 0, 5));
    }
    async void CheckForUpdates()
    {
        var path = vm.Prefs.Releases;
        if (string.IsNullOrEmpty(path) || !UpdateChecker.IsValidRepo(path))
        {
            Alert(L("Configura primero un repositorio válido (propietario/proyecto).", "Set a valid repository first (owner/project)."), true);
            return;
        }
        var token = Begin(L("Consultando última versión en GitHub…", "Checking latest release on GitHub…"), out _);
        try
        {
            var info = await UpdateChecker.CheckAsync(path, token);
            End();
            var content = Stack(
                T(info.IsNewer
                    ? L($"Nueva versión disponible: {info.Tag}", $"New version available: {info.Tag}")
                    : L($"Estás al día (v{UpdateChecker.CurrentVersion} · última {info.Tag})", $"You are up to date (v{UpdateChecker.CurrentVersion} · latest {info.Tag})"),
                    15, info.IsNewer ? "Accent" : "Good", true));
            if (!string.IsNullOrWhiteSpace(info.Notes))
                content.Children.Add(Gap(Body(info.Notes), 0, 10));
            Modal(L("Versiones", "Updates"), content,
                () => { Dismiss(); Process.Start(new ProcessStartInfo(info.Url) { UseShellExecute = true }); },
                L("Abrir en GitHub", "Open on GitHub"), 520);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            End();
            vm.Engine.History.Log(ex);
            Alert(L("No se pudo consultar GitHub: ", "Could not check GitHub: ") + ex.Message, true);
        }
        finally { if (busy) End(); }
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
