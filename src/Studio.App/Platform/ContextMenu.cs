using Microsoft.Win32;
using System.IO;

namespace Studio.App.Platform;

// Explorer context-menu ownership. The registry hive is injected so tests can run the same
// code under a temporary HKCU\Software\CromaletaTests\<guid> subtree instead of the real
// Classes key. A parent without a command, or one whose executable no longer exists (a
// moved portable copy), is repairable and removable; an entry that a live installation
// owns is always respected.
internal enum MenuEntryState { Clean, Own, Repairable, Foreign }
internal enum MenuConflict { Foreign, Duplicate }

internal sealed class MenuConflictException(MenuConflict conflict) : Exception(conflict.ToString())
{
    internal MenuConflict Conflict { get; } = conflict;
}

internal static class ContextMenu
{
    internal const string MainKey = @"Software\Classes\Directory\shell\Cromaleta";
    internal const string QuickKey = @"Software\Classes\Directory\shell\CromaletaQuick";
    internal const string NewKey = @"Software\Classes\Directory\Background\shell\CromaletaNew";

    // Tests force a failure at a given write index to exercise the rollback path.
    internal static int FailAtWrite = -1;

    internal sealed record Entry(string Key, string Label, string Command);

    static Entry[] Entries(string exe, string quickLabel, string newLabel) =>
    [
        new(MainKey, "Cromaleta", "\"" + exe + "\" \"%1\""),
        new(QuickKey, quickLabel, "\"" + exe + "\" --quick \"%1\""),
        new(NewKey, newLabel, "\"" + exe + "\" --new \"%V\"")
    ];

    internal static MenuEntryState State(RegistryKey hive, string exe) =>
        Classify(hive, Entries(exe, "", "")[0]);

    static MenuEntryState Classify(RegistryKey hive, Entry entry)
    {
        using var parent = hive.OpenSubKey(entry.Key);
        if (parent == null) return MenuEntryState.Clean;
        using var command = parent.OpenSubKey("command");
        var value = (string?)command?.GetValue("");
        if (value == null) return MenuEntryState.Repairable;
        if (value == entry.Command) return MenuEntryState.Own;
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

    sealed record Snapshot(bool Parent, string? Label, string? Icon, bool CommandKey, string? Command);

    static Snapshot Capture(RegistryKey hive, Entry entry)
    {
        using var parent = hive.OpenSubKey(entry.Key);
        using var command = parent?.OpenSubKey("command");
        return new(parent != null, (string?)parent?.GetValue(""), (string?)parent?.GetValue("Icon"),
            command != null, (string?)command?.GetValue(""));
    }

    static void SetValue(RegistryKey key, string name, string? value)
    {
        if (value == null) key.DeleteValue(name, false);
        else key.SetValue(name, value);
    }

    static void Restore(RegistryKey hive, Entry entry, Snapshot before)
    {
        if (!before.Parent)
        {
            try { hive.DeleteSubKeyTree(entry.Key, false); } catch (ArgumentException) { }
            return;
        }
        using var parent = hive.CreateSubKey(entry.Key);
        SetValue(parent, "", before.Label);
        SetValue(parent, "Icon", before.Icon);
        if (before.CommandKey)
        {
            using var command = parent.CreateSubKey("command");
            SetValue(command, "", before.Command);
        }
        else parent.DeleteSubKey("command", false);
    }

    // Apply persists or removes the three Explorer entries. Writes are rolled back when a
    // later entry fails, so the registry never keeps a half-applied menu.
    internal static void Apply(RegistryKey hive, bool enable, string exe, string quickLabel, string newLabel)
    {
        var entries = Entries(exe, quickLabel, newLabel);
        if (enable)
        {
            var main = Classify(hive, entries[0]);
            if (main == MenuEntryState.Own) throw new MenuConflictException(MenuConflict.Duplicate);
            if (main == MenuEntryState.Foreign) throw new MenuConflictException(MenuConflict.Foreign);
        }
        if (!enable)
        {
            foreach (var entry in entries)
            {
                if (Classify(hive, entry) is MenuEntryState.Foreign) continue;   // respect a live installation
                try { hive.DeleteSubKeyTree(entry.Key, false); } catch (ArgumentException) { }
            }
            return;
        }
        var written = new List<(Entry Entry, Snapshot Before)>();
        try
        {
            for (int index = 0; index < entries.Length; index++)
            {
                var entry = entries[index];
                if (Classify(hive, entry) == MenuEntryState.Foreign) continue;   // never take over a live installation
                var before = Capture(hive, entry);
                written.Add((entry, before));   // before the first write, so a partial entry is rolled back too
                if (FailAtWrite == index) throw new IOException("Injected write failure");
                using var parent = hive.CreateSubKey(entry.Key);
                parent.SetValue("", entry.Label);
                parent.SetValue("Icon", "\"" + exe + "\",0");
                using var command = parent.CreateSubKey("command");
                command.SetValue("", entry.Command);
            }
        }
        catch
        {
            foreach (var (entry, before) in written.AsEnumerable().Reverse()) Restore(hive, entry, before);
            throw;
        }
    }
}
