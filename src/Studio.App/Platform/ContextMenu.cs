using Microsoft.Win32;
using System.IO;

namespace Studio.App.Platform;

// Explorer context-menu ownership. The registry hive is injected so tests can run the same
// code under a temporary HKCU subtree instead of the real Classes key. A parent without a
// command, or one whose executable no longer exists (a moved portable copy), is repairable
// and removable; an entry that a live installation owns is always respected.
internal enum MenuEntryState { Clean, Own, Repairable, Foreign }
internal enum MenuConflict { Foreign, Duplicate }

internal sealed class MenuConflictException(MenuConflict conflict) : Exception(conflict.ToString())
{
    internal MenuConflict Conflict { get; } = conflict;
}

/// <summary>The fixed labels of the menu, in the language of the person.</summary>
internal sealed record MenuText(string Reset, string Open, string Quick, string New);
/// <summary>One design of the submenu. The icon is a file of ours in the data folder.</summary>
internal sealed record MenuDesign(string Id, string Title, string Icon);

internal static class ContextMenu
{
    internal const string MainKey = @"Software\Classes\Directory\shell\Cromaleta";
    // Quick Paint used to be an entry of its own. It now lives in the submenu; the old key is only removed.
    internal const string QuickKey = @"Software\Classes\Directory\shell\CromaletaQuick";
    internal const string NewKey = @"Software\Classes\Directory\Background\shell\CromaletaNew";

    // Explorer shows at most 16 entries in a submenu: these, plus reset, open and Quick Paint.
    internal const int MaxDesigns = 8;

    const int SeparatorBefore = 0x20;

    // Tests force a failure at a given write index to exercise the rollback path.
    internal static int FailAtWrite = -1;

    /// <summary>A registry key with everything below it.</summary>
    internal sealed class Node
    {
        internal Dictionary<string, (object Value, RegistryValueKind Kind)> Values { get; } = new(StringComparer.OrdinalIgnoreCase);
        internal Dictionary<string, Node> Keys { get; } = new(StringComparer.OrdinalIgnoreCase);

        internal Node Set(string name, string value) { Values[name] = (value, RegistryValueKind.String); return this; }
        internal Node Set(string name, int value) { Values[name] = (value, RegistryValueKind.DWord); return this; }
        internal Node Add(string name, Node child) { Keys[name] = child; return this; }

        internal bool Same(Node? other) => other != null && Values.Count == other.Values.Count && Keys.Count == other.Keys.Count
            && Values.All(v => other.Values.TryGetValue(v.Key, out var x) && x.Kind == v.Value.Kind && Equals(x.Value, v.Value.Value))
            && Keys.All(k => other.Keys.TryGetValue(k.Key, out var x) && k.Value.Same(x));
    }

    sealed record Entry(string Key, string Command, Node? Desired);

    internal static string Command(string exe) => "\"" + exe + "\" \"%1\"";
    static string Icon(string path) => "\"" + path + "\",0";
    // "&" marks the access key of a menu entry and a leading "@" asks Windows to load the text from a file.
    internal static string Label(string text) =>
        new string([.. text.Where(c => !char.IsControl(c))]).TrimStart('@', ' ').Replace("&", "&&");

    static Entry[] Entries(string exe, MenuText text, IReadOnlyList<MenuDesign> designs)
    {
        static Node Verb(string label, string command) => new Node().Set("MUIVerb", label).Add("command", new Node().Set("", command));

        var verbs = new Node();
        var shown = designs.Take(MaxDesigns).ToArray();
        for (int i = 0; i < shown.Length; i++)
            verbs.Add($"0{i + 1}", Verb(Label(shown[i].Title), "\"" + exe + "\" --apply " + shown[i].Id + " \"%1\"")
                .Set("Icon", Icon(shown[i].Icon)).Set("MultiSelectModel", "Player"));
        var reset = Verb(Label(text.Reset), "\"" + exe + "\" --reset \"%1\"").Set("MultiSelectModel", "Player");
        if (shown.Length > 0) reset.Set("CommandFlags", SeparatorBefore);
        verbs.Add("20reset", reset);
        verbs.Add("30open", Verb(Label(text.Open), Command(exe)).Set("Icon", Icon(exe)).Set("CommandFlags", SeparatorBefore));
        verbs.Add("31quick", Verb(Label(text.Quick), "\"" + exe + "\" --quick \"%1\""));

        // The command of the parent is never run, because SubCommands turns it into a submenu. It says whose
        // the entry is, in the same way as before: older uninstallers look for it to remove the whole key.
        // The parent must have no default value: with one, Windows draws the submenu empty.
        var main = new Node().Set("MUIVerb", "Cromaleta").Set("Icon", Icon(exe))
            .Set("SubCommands", "").Set("MultiSelectModel", "Player")
            .Add("command", new Node().Set("", Command(exe)))
            .Add("shell", verbs);
        var create = new Node().Set("", text.New).Set("Icon", Icon(exe))
            .Add("command", new Node().Set("", "\"" + exe + "\" --new \"%V\""));

        return
        [
            new(MainKey, Command(exe), main),
            new(QuickKey, "\"" + exe + "\" --quick \"%1\"", null),
            new(NewKey, "\"" + exe + "\" --new \"%V\"", create)
        ];
    }

    static Entry[] Owned(string exe) => Entries(exe, new("", "", "", ""), []);

    internal static MenuEntryState State(RegistryKey hive, string exe) => Classify(hive, Owned(exe)[0]);

    static MenuEntryState Classify(RegistryKey hive, Entry entry)
    {
        using var parent = hive.OpenSubKey(entry.Key);
        if (parent == null) return MenuEntryState.Clean;
        using var command = parent.OpenSubKey("command");
        var value = command?.GetValue("") as string;
        if (value == null) return MenuEntryState.Repairable;
        // The same program can be started with its path in another case, and the uninstaller ignores it too.
        if (value.Equals(entry.Command, StringComparison.OrdinalIgnoreCase)) return MenuEntryState.Own;
        return ExecutableExists(value) ? MenuEntryState.Foreign : MenuEntryState.Repairable;
    }

    // A foreign command points at an executable that still exists: another live installation.
    static bool ExecutableExists(string command)
    {
        string exe;
        if (command.StartsWith('"'))
        {
            int end = command.IndexOf('"', 1);
            if (end < 0) return true;
            exe = command[1..end];
        }
        else
        {
            int space = command.IndexOf(' ');
            exe = space < 0 ? command : command[..space];
        }
        try { return File.Exists(exe); }
        catch { return true; }
    }

    internal static Node? Read(RegistryKey hive, string path)
    {
        using var key = hive.OpenSubKey(path);
        return key == null ? null : Read(key);
    }

    static Node Read(RegistryKey key)
    {
        var node = new Node();
        foreach (var name in key.GetValueNames())
            node.Values[name] = (key.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames)!, key.GetValueKind(name));
        foreach (var name in key.GetSubKeyNames())
        {
            using var child = key.OpenSubKey(name);
            if (child != null) node.Keys[name] = Read(child);
        }
        return node;
    }

    // The whole key is replaced, so that a favorite that is gone leaves nothing behind.
    static void Write(RegistryKey hive, string path, Node? node)
    {
        try { hive.DeleteSubKeyTree(path, false); } catch (ArgumentException) { }
        if (node == null) return;
        using var key = hive.CreateSubKey(path);
        Fill(key, node);
    }

    static void Fill(RegistryKey key, Node node)
    {
        foreach (var (name, (value, kind)) in node.Values) key.SetValue(name, value, kind);
        foreach (var (name, child) in node.Keys)
        {
            using var sub = key.CreateSubKey(name);
            Fill(sub, child);
        }
    }

    // Writes are rolled back when a later entry fails, so the registry never keeps a half-applied menu.
    static void WriteAll(RegistryKey hive, Entry[] entries)
    {
        var written = new List<(string Key, Node? Before)>();
        try
        {
            int index = 0;
            foreach (var entry in entries)
            {
                if (Classify(hive, entry) == MenuEntryState.Foreign) continue;   // never take over a live installation
                var before = Read(hive, entry.Key);
                if (entry.Desired == null && before == null || entry.Desired?.Same(before) == true) continue;
                written.Add((entry.Key, before));   // before the first write, so a partial entry is rolled back too
                if (entry.Desired != null && FailAtWrite == index++) throw new IOException("Injected write failure");
                Write(hive, entry.Key, entry.Desired);
            }
        }
        catch
        {
            foreach (var (key, before) in written.AsEnumerable().Reverse())
            {
                // One key that cannot be restored must not keep the others from it, nor hide the first error.
                try { Write(hive, key, before); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException) { }
            }
            throw;
        }
    }

    /// <summary>Adds or removes the Explorer entries, as the person asked.</summary>
    internal static void Apply(RegistryKey hive, bool enable, string exe, MenuText text, IReadOnlyList<MenuDesign>? designs = null)
    {
        var entries = Entries(exe, text, designs ?? []);
        if (!enable)
        {
            // The main key goes last: if one before it fails, the menu still counts as there and can be removed again.
            foreach (var entry in entries.AsEnumerable().Reverse())
                if (Classify(hive, entry) != MenuEntryState.Foreign) Write(hive, entry.Key, null);   // respect a live installation
            return;
        }
        var main = Classify(hive, entries[0]);
        if (main == MenuEntryState.Own) throw new MenuConflictException(MenuConflict.Duplicate);
        if (main == MenuEntryState.Foreign) throw new MenuConflictException(MenuConflict.Foreign);
        WriteAll(hive, entries);
    }

    /// <summary>Brings the entries that are already there up to date. Does nothing unless the person has them.</summary>
    internal static bool Refresh(RegistryKey hive, string exe, MenuText text, IReadOnlyList<MenuDesign> designs)
    {
        var entries = Entries(exe, text, designs);
        if (Classify(hive, entries[0]) != MenuEntryState.Own) return false;
        WriteAll(hive, entries);
        return true;
    }

    /// <summary>For the uninstaller: only what this very installation owns.</summary>
    internal static void RemoveOwn(RegistryKey hive, string exe)
    {
        foreach (var entry in Owned(exe).AsEnumerable().Reverse())
            if (Classify(hive, entry) == MenuEntryState.Own) Write(hive, entry.Key, null);
    }
}
