using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Win32;
using Studio.Art;
using Studio.Core;

namespace Studio.App.Platform;

/// <summary>A design of the menu as it was drawn: what applying it needs, without drawing anything again.</summary>
internal sealed record MenuFavorite(string Id, string Title, string Symbol);
internal sealed record MenuManifest(string Exe, int Language, string Signature, MenuFavorite[] Items);
/// <summary>What the menu is made from, taken on the thread that owns the library.</summary>
internal sealed record MenuSource(UiLanguage Language, Design[] Designs)
{
    internal static MenuSource Of(Workspace vm) => Of(vm.Prefs);
    static MenuSource Of(Preferences prefs) => new(prefs.Language, [.. MenuStore.Choose(prefs.Favorites, prefs.Presets, Catalog.All)]);

    /// <summary>What the library file says now. Another window may have saved it after this one read it.
    /// Null when there is no library to follow yet.</summary>
    internal static MenuSource? Saved(Journal journal)
    {
        var file = Path.Combine(journal.Root, "library.json");
        return File.Exists(file) ? Of(Workspace.Read<Preferences>(file)) : null;
    }
}

/// <summary>The files behind the Explorer menu. They live in the data folder of the app, never in the folders
/// of the person: the list of designs and one icon for each.</summary>
internal static class MenuStore
{
    // Every open window keeps the menu up to date, each in its own process, and all write the same keys.
    sealed class Turn : IDisposable
    {
        readonly Mutex? mutex;

        internal Turn()
        {
            try { mutex = new Mutex(false, @"Local\Cromaleta.MenuStore"); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or WaitHandleCannotBeOpenedException) { return; }
            bool mine;
            try { mine = mutex.WaitOne(TimeSpan.FromSeconds(10)); }
            catch (AbandonedMutexException) { mine = true; /* a process that died left it to us */ }
            if (mine) return;
            mutex.Dispose();
            throw new TimeoutException();
        }

        public void Dispose()
        {
            mutex?.ReleaseMutex();
            mutex?.Dispose();
        }
    }

    internal static string Folder(Journal journal) => Path.Combine(journal.Root, "menu");
    internal static string IconFile(Journal journal, string id) => Path.Combine(Folder(journal), id + ".ico");
    static string ManifestFile(Journal journal) => Path.Combine(Folder(journal), "menu.json");

    internal static string IdOf(byte[] icon) => Convert.ToHexString(SHA256.HashData(icon))[..32];
    internal static bool IsId(string value) => value.Length == 32 && value.All(char.IsAsciiHexDigit);

    internal static MenuText Text(UiLanguage language) => new(
        language.Tr("Volver al icono de Windows", "Back to the Windows icon", "恢复 Windows 默认图标"),
        language.Tr("Abrir en Cromaleta", "Open in Cromaleta", "在 Cromaleta 中打开"),
        language.Text("Quick Paint"),
        language.Tr("Nueva carpeta con Cromaleta", "New folder with Cromaleta"));

    /// <summary>Favorites first and, if there is room, saved presets. The latest of each comes first.</summary>
    internal static IReadOnlyList<Design> Choose(IEnumerable<string> favorites, IEnumerable<Design> presets, IEnumerable<Design> catalog)
    {
        var all = catalog as Design[] ?? catalog.ToArray();
        var marked = favorites.Reverse()
            .Select(key => all.FirstOrDefault(d => string.Equals(MainWindow.FavKey(d), key, StringComparison.OrdinalIgnoreCase)))
            .OfType<Design>();
        return [.. marked.Concat(presets.Reverse()).Distinct().Take(ContextMenu.MaxDesigns)];
    }

    internal static MenuManifest? Load(Journal journal)
    {
        try
        {
            var file = ManifestFile(journal);
            if (!File.Exists(file) || new FileInfo(file).Length > 1024 * 1024) return null;
            var manifest = JsonSerializer.Deserialize<MenuManifest>(File.ReadAllBytes(file));
            return manifest is { Exe: not null, Items: not null } && Enum.IsDefined((UiLanguage)manifest.Language)
                && manifest.Items.All(i => i is { Id: not null, Title: not null, Symbol: not null } && IsId(i.Id)) ? manifest : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { return null; }
    }

    /// <summary>Adds the menu, because the person asked for it.</summary>
    internal static void Enable(RegistryKey hive, Journal journal, string exe, MenuSource source)
    {
        using (new Turn())
        {
            var (manifest, designs) = Draw(journal, exe, source);
            try { ContextMenu.Apply(hive, true, exe, Text(source.Language), designs); }
            catch { Prune(journal, Load(journal)); throw; }
            Keep(journal, manifest);
        }
    }

    internal static void Disable(RegistryKey hive, Journal journal, string exe)
    {
        using (new Turn())
        {
            ContextMenu.Apply(hive, false, exe, Text(UiLanguage.English));
            Clear(journal);
        }
    }

    /// <summary>For the uninstaller: entries of this installation and, once no entry is left, its icons.</summary>
    internal static void Uninstall(RegistryKey hive, Journal journal, string exe)
    {
        using (new Turn())
        {
            ContextMenu.RemoveOwn(hive, exe);
            if (ContextMenu.State(hive, exe) == MenuEntryState.Clean) Clear(journal);
        }
    }

    /// <summary>Brings the menu up to date, only for somebody who has it. A portable copy that has moved
    /// finds its own broken entries, by the path it wrote down, and repairs them.</summary>
    internal static void Update(RegistryKey hive, Journal journal, string exe, MenuSource source)
    {
        using (new Turn())
        {
            var known = Load(journal);
            var state = ContextMenu.State(hive, exe);
            bool moved = state == MenuEntryState.Repairable && known != null && known.Exe != exe && !File.Exists(known.Exe)
                && ContextMenu.State(hive, known.Exe) == MenuEntryState.Own;
            if (state == MenuEntryState.Clean) { Clear(journal); return; }
            if (state != MenuEntryState.Own && !moved) return;
            // Nothing to draw again: the same designs, language and program, and every icon still here.
            if (!moved && known != null && known.Exe == exe && known.Signature == Signature(source)
                && known.Items.All(i => File.Exists(IconFile(journal, i.Id)))
                && ContextMenu.Read(hive, ContextMenu.QuickKey) == null) return;
            var (manifest, designs) = Draw(journal, exe, source);
            try
            {
                if (moved) ContextMenu.Apply(hive, true, exe, Text(source.Language), designs);
                else ContextMenu.Refresh(hive, exe, Text(source.Language), designs);
            }
            catch { Prune(journal, known); throw; }
            Keep(journal, manifest);
        }
    }

    static string Signature(MenuSource source) => Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(
        new object[] { Workspace.AppVersion, (int)source.Language, source.Designs })));

    /// <summary>Draws the icons of the menu. The list is only written down once the menu shows them.</summary>
    internal static (MenuManifest Manifest, IReadOnlyList<MenuDesign> Designs) Draw(Journal journal, string exe, MenuSource source)
    {
        var looks = new Looks(journal);
        var items = new List<MenuFavorite>();
        var shown = new List<MenuDesign>();
        Directory.CreateDirectory(Folder(journal));
        CheckFolder(journal);
        foreach (var design in source.Designs)
        {
            byte[] icon;
            try { icon = looks.Icon(design); }
            catch (Exception ex) when (ex is InvalidDataException or FormatException or ArgumentException or NotSupportedException)
            {
                journal.Log(ex);   // one design that cannot be drawn does not take the menu with it
                continue;
            }
            var id = IdOf(icon);
            if (items.Any(i => i.Id == id)) continue;
            var file = IconFile(journal, id);
            if (!File.Exists(file) || !File.ReadAllBytes(file).AsSpan().SequenceEqual(icon)) Journal.Atomic(file, icon, true);
            var title = source.Language.Title(design);
            items.Add(new(id, title, design.Positions[0].Visible ? design.Symbol : ""));
            shown.Add(new(id, title, file));
        }
        return (new(exe, (int)source.Language, Signature(source), [.. items]), shown);
    }

    internal static void Keep(Journal journal, MenuManifest manifest)
    {
        Directory.CreateDirectory(Folder(journal));
        Journal.Atomic(ManifestFile(journal), JsonSerializer.SerializeToUtf8Bytes(manifest), true);
        Prune(journal, manifest);
    }

    static void CheckFolder(Journal journal)
    {
        if (File.GetAttributes(Folder(journal)).HasFlag(FileAttributes.ReparsePoint)) throw new IOException("Linked history path");
    }

    // Only files that carry our names. Anything else in the folder is left where it is.
    static void Prune(Journal journal, MenuManifest? keep)
    {
        try
        {
            if (!Directory.Exists(Folder(journal))) return;
            CheckFolder(journal);
            foreach (var file in Directory.EnumerateFiles(Folder(journal), "*.ico"))
            {
                var id = Path.GetFileNameWithoutExtension(file);
                if (IsId(id) && keep?.Items.Any(i => i.Id == id) != true) File.Delete(file);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { journal.Log(ex); }
    }

    static void Clear(Journal journal)
    {
        try
        {
            var folder = Folder(journal);
            if (!Directory.Exists(folder)) return;
            CheckFolder(journal);
            Prune(journal, null);
            File.Delete(ManifestFile(journal));
            var queue = Path.Combine(folder, "queue");
            if (Directory.Exists(queue) && !File.GetAttributes(queue).HasFlag(FileAttributes.ReparsePoint))
            {
                foreach (var request in Directory.EnumerateFiles(queue, "*.req")) File.Delete(request);
                if (!Directory.EnumerateFileSystemEntries(queue).Any()) Directory.Delete(queue);
            }
            if (!Directory.EnumerateFileSystemEntries(folder).Any()) Directory.Delete(folder);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { journal.Log(ex); }
    }
}
