using Microsoft.Win32;
using Studio.App.Platform;
using System.IO;
using Xunit;

namespace Studio.Core.Tests;

[CollectionDefinition("Context menu")]
public sealed class ContextMenuCollection;

// Runs the real context-menu logic against a temporary HKCU\Software\CromaletaTests\<guid>
// hive; the production Classes keys are never touched.
[Collection("Context menu")]
public sealed class ContextMenuTests
{
    const string Exe = @"C:\Cromaleta-menu-test\Cromaleta.exe";

    static RegistryKey Hive()
    {
        var name = @"Software\CromaletaTests\" + Guid.NewGuid().ToString("N");
        return Registry.CurrentUser.CreateSubKey(name)!;
    }

    static void Drop(RegistryKey hive)
    {
        string path = hive.Name[@"HKEY_CURRENT_USER\".Length..];
        hive.Dispose();
        Registry.CurrentUser.DeleteSubKeyTree(path, false);
    }

    static string? Command(RegistryKey hive, string key) => (string?)hive.OpenSubKey(key + @"\command")?.GetValue("");

    static readonly MenuText Labels = new("Back to the Windows icon", "Open in Cromaleta", "Quick Paint", "New folder with Cromaleta");
    static void Own(RegistryKey hive) => ContextMenu.Apply(hive, true, Exe, Labels);

    [Fact]
    public void EnableWritesTheSubmenuAndTheNewFolderEntry()
    {
        using var hive = Hive();
        try
        {
            Own(hive);
            Assert.Equal(MenuEntryState.Own, ContextMenu.State(hive, Exe));
            Assert.Equal("\"" + Exe + "\" \"%1\"", Command(hive, ContextMenu.MainKey));
            Assert.Equal("\"" + Exe + "\" --quick \"%1\"", Command(hive, ContextMenu.MainKey + @"\shell\31quick"));
            Assert.Null(hive.OpenSubKey(ContextMenu.QuickKey));
            Assert.Equal("\"" + Exe + "\" --new \"%V\"", Command(hive, ContextMenu.NewKey));
            Assert.Equal("Cromaleta", (string?)hive.OpenSubKey(ContextMenu.MainKey)!.GetValue("MUIVerb"));
            Assert.Equal("", (string?)hive.OpenSubKey(ContextMenu.MainKey)!.GetValue("SubCommands"));
            Assert.Null(hive.OpenSubKey(ContextMenu.MainKey)!.GetValue(""));
        }
        finally { Drop(hive); }
    }

    [Fact]
    public void EnableRepairsParentWithoutCommand()
    {
        using var hive = Hive();
        try
        {
            using (var parent = hive.CreateSubKey(ContextMenu.MainKey))
                parent.SetValue("", "leftover");
            Assert.Equal(MenuEntryState.Repairable, ContextMenu.State(hive, Exe));
            Own(hive);
            Assert.Equal(MenuEntryState.Own, ContextMenu.State(hive, Exe));
            Assert.Equal("\"" + Exe + "\" \"%1\"", Command(hive, ContextMenu.MainKey));
        }
        finally { Drop(hive); }
    }

    [Fact]
    public void EnableRepairsStaleExecutable()
    {
        using var hive = Hive();
        try
        {
            using (var parent = hive.CreateSubKey(ContextMenu.MainKey))
            using (var command = parent.CreateSubKey("command"))
                command.SetValue("", "\"C:\\Cromaleta-moved\\Cromaleta.exe\" \"%1\"");
            Assert.Equal(MenuEntryState.Repairable, ContextMenu.State(hive, Exe));
            Own(hive);
            Assert.Equal(MenuEntryState.Own, ContextMenu.State(hive, Exe));
        }
        finally { Drop(hive); }
    }

    [Fact]
    public void EnableRespectsAnotherLiveInstallation()
    {
        using var hive = Hive();
        string foreign = Path.Combine(Path.GetTempPath(), "cromaleta-menu-foreign.exe");
        File.WriteAllText(foreign, "foreign");
        try
        {
            using (var parent = hive.CreateSubKey(ContextMenu.MainKey))
            using (var command = parent.CreateSubKey("command"))
                command.SetValue("", "\"" + foreign + "\" \"%1\"");
            Assert.Equal(MenuEntryState.Foreign, ContextMenu.State(hive, Exe));
            var conflict = Assert.Throws<MenuConflictException>(() => Own(hive));
            Assert.Equal(MenuConflict.Foreign, conflict.Conflict);
            Assert.Equal("\"" + foreign + "\" \"%1\"", Command(hive, ContextMenu.MainKey));
        }
        finally { File.Delete(foreign); Drop(hive); }
    }

    [Fact]
    public void EnableRejectsOwnDuplicate()
    {
        using var hive = Hive();
        try
        {
            Own(hive);
            var conflict = Assert.Throws<MenuConflictException>(() => Own(hive));
            Assert.Equal(MenuConflict.Duplicate, conflict.Conflict);
        }
        finally { Drop(hive); }
    }

    [Fact]
    public void EnableRespectsForeignQuickEntriesButWritesItsOwn()
    {
        using var hive = Hive();
        string foreign = Path.Combine(Path.GetTempPath(), "cromaleta-menu-foreign2.exe");
        File.WriteAllText(foreign, "foreign");
        try
        {
            using (var parent = hive.CreateSubKey(ContextMenu.QuickKey))
            using (var command = parent.CreateSubKey("command"))
                command.SetValue("", "\"" + foreign + "\" --quick \"%1\"");
            Own(hive);
            // The main and new entries are ours; the live foreign quick entry is kept.
            Assert.Equal(MenuEntryState.Own, ContextMenu.State(hive, Exe));
            Assert.Equal("\"" + foreign + "\" --quick \"%1\"", Command(hive, ContextMenu.QuickKey));
            Assert.Equal("\"" + Exe + "\" --new \"%V\"", Command(hive, ContextMenu.NewKey));
        }
        finally { File.Delete(foreign); Drop(hive); }
    }

    [Fact]
    public void DisableRemovesOwnEntriesCompletely()
    {
        using var hive = Hive();
        try
        {
            Own(hive);
            ContextMenu.Apply(hive, false, Exe, Labels);
            // The parent keys hold values, so the whole key must go, not just the command.
            Assert.Null(hive.OpenSubKey(ContextMenu.MainKey));
            Assert.Null(hive.OpenSubKey(ContextMenu.QuickKey));
            Assert.Null(hive.OpenSubKey(ContextMenu.NewKey));
            Assert.Null(hive.OpenSubKey(ContextMenu.MainKey + @"\command"));
        }
        finally { Drop(hive); }
    }

    [Fact]
    public void DisableRemovesRepairableEntriesAndKeepsForeign()
    {
        using var hive = Hive();
        string foreign = Path.Combine(Path.GetTempPath(), "cromaleta-menu-foreign3.exe");
        File.WriteAllText(foreign, "foreign");
        try
        {
            Own(hive);
            using (var parent = hive.CreateSubKey(ContextMenu.QuickKey))
            using (var command = parent.CreateSubKey("command"))
                command.SetValue("", "\"" + foreign + "\" --quick \"%1\"");
            ContextMenu.Apply(hive, false, Exe, Labels);
            Assert.Null(hive.OpenSubKey(ContextMenu.MainKey));
            Assert.Null(hive.OpenSubKey(ContextMenu.NewKey));
            Assert.Equal("\"" + foreign + "\" --quick \"%1\"", Command(hive, ContextMenu.QuickKey));
        }
        finally { File.Delete(foreign); Drop(hive); }
    }

    [Fact]
    public void EnableRollsBackWhenALaterWriteFails()
    {
        using var hive = Hive();
        try
        {
            ContextMenu.FailAtWrite = 1;
            Assert.Throws<IOException>(() => Own(hive));
            // The first entry was written and must be gone again: no half-applied menu.
            Assert.Null(hive.OpenSubKey(ContextMenu.MainKey));
            Assert.Null(hive.OpenSubKey(ContextMenu.QuickKey));
            Assert.Null(hive.OpenSubKey(ContextMenu.NewKey));
        }
        finally { ContextMenu.FailAtWrite = -1; Drop(hive); }
    }

    [Fact]
    public void EnableRestoresPriorValuesAfterAFailedWrite()
    {
        using var hive = Hive();
        try
        {
            using (var parent = hive.CreateSubKey(ContextMenu.MainKey))
            using (var command = parent.CreateSubKey("command"))
            {
                parent.SetValue("", "previous");
                command.SetValue("", "\"C:\\gone\\prev.exe\" \"%1\"");
            }
            ContextMenu.FailAtWrite = 1;
            Assert.Throws<IOException>(() => Own(hive));
            using var restored = hive.OpenSubKey(ContextMenu.MainKey)!;
            Assert.Equal("previous", (string?)restored.GetValue(""));
            Assert.Equal("\"C:\\gone\\prev.exe\" \"%1\"", Command(hive, ContextMenu.MainKey));
        }
        finally { ContextMenu.FailAtWrite = -1; Drop(hive); }
    }
}
