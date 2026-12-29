using Microsoft.Win32;
using Studio.App;
using Studio.App.Platform;
using Studio.Art;
using System.IO;
using System.Runtime.InteropServices;
using Xunit;

namespace Studio.Core.Tests;

/// <summary>The Explorer menu from end to end: what is written in the registry, the files behind it and what a
/// click does. The registry is a temporary HKCU key of its own and every folder is a temporary one.</summary>
[Collection("Context menu")]
public sealed class MenuTests : IDisposable
{
    static readonly Design[] Tactile = [.. Catalog.All.Where(d => d.Collection is "Tactile" or "Craft" or "Elemental").Take(10)];
    static readonly string[] Hostile =
        ["with space", "100% %TEMP% %1 %V", "a & b ^ c", "it's; (odd) !x!", "--reset", "雪 ñ ‘quoted’", "$(x) `y`"];

    readonly string root = Directory.CreateTempSubdirectory("Cromaleta-menu-").FullName;
    readonly string hiveName = @"Software\Cromaleta-pruebas-" + Guid.NewGuid().ToString("N");
    readonly RegistryKey hive;
    readonly Journal journal;
    readonly Engine engine;
    readonly string exe;
    readonly List<(string Message, bool Offer)> notices = [];
    readonly List<string> opened = [];

    public MenuTests()
    {
        hive = Registry.CurrentUser.CreateSubKey(hiveName);
        journal = new Journal(Path.Combine(root, "data"));
        engine = new Engine(journal);
        exe = Path.Combine(root, "app", "Cromaleta.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(exe)!);
        File.WriteAllText(exe, "not a program");
    }

    public void Dispose()
    {
        hive.Dispose();
        Registry.CurrentUser.DeleteSubKeyTree(hiveName, false);
        if (!root.StartsWith(Path.Combine(Path.GetTempPath(), "Cromaleta-menu-"), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException();
        foreach (var file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)) File.SetAttributes(file, FileAttributes.Normal);
        foreach (var dir in Directory.EnumerateDirectories(root, "*", SearchOption.AllDirectories)) File.SetAttributes(dir, FileAttributes.Directory);
        Directory.Delete(root, true);
    }

    static MenuSource Source(params Design[] favorites) => Source(favorites, []);
    static MenuSource Source(Design[] favorites, Design[] presets) =>
        new(UiLanguage.English, [.. MenuStore.Choose(favorites.Select(MainWindow.FavKey), presets, Catalog.All)]);
    static T Sta<T>(Func<T> action) => EngineTests.Sta(action);
    static void Sta(Action action) => EngineTests.Sta(() => { action(); return true; });
    void Enable(MenuSource source) => Sta(() => MenuStore.Enable(hive, journal, exe, source));
    void Update(MenuSource source, string? program = null) => Sta(() => MenuStore.Update(hive, journal, program ?? exe, source));
    string Folder(string name) => Directory.CreateDirectory(Path.Combine(root, "folders", name)).FullName;
    int Run(params string[] args) => Sta(() => MenuCommand.Run(args, journal,
        (message, offer) => { lock (notices) notices.Add((message, offer)); return offer; },
        folders => { lock (opened) opened.AddRange(folders); }));
    string? Value(string key, string name = "") => (string?)hive.OpenSubKey(key)?.GetValue(name);
    string[] Verbs() => hive.OpenSubKey(ContextMenu.MainKey + @"\shell")!.GetSubKeyNames().Order(StringComparer.Ordinal).ToArray();
    string[] Icons() => Directory.Exists(MenuStore.Folder(journal))
        ? [.. Directory.EnumerateFiles(MenuStore.Folder(journal), "*.ico").Order()] : [];
    MenuFavorite First() => MenuStore.Load(journal)!.Items[0];
    IReadOnlyList<Entry> History() => engine.History.List(TestContext.Current.CancellationToken);

    // ---- registry and files

    [Fact]
    public void TheSubmenuShowsTheLatestFavoritesFirstAndThenPresets()
    {
        var presets = new[] { Tactile[8] with { Name = "Old", English = "Old" }, Tactile[9] with { Name = "@R&D", English = "@R&D" } };
        Enable(Source([.. Tactile.Take(3)], presets));

        Assert.Equal(["01", "02", "03", "04", "05", "20reset", "30open", "31quick"], Verbs());
        string Label(string verb) => Value(ContextMenu.MainKey + @"\shell\" + verb, "MUIVerb")!;
        Assert.Equal([Tactile[2].English, Tactile[1].English, Tactile[0].English, "R&&D", "Old"],
            Verbs().Take(5).Select(Label));
        foreach (var (verb, item) in Verbs().Take(5).Zip(MenuStore.Load(journal)!.Items))
        {
            var file = MenuStore.IconFile(journal, item.Id);
            Assert.StartsWith(journal.Root, file);
            Assert.Equal("\"" + file + "\",0", Value(ContextMenu.MainKey + @"\shell\" + verb, "Icon"));
            Assert.Equal("\"" + exe + "\" --apply " + item.Id + " \"%1\"", Value(ContextMenu.MainKey + @"\shell\" + verb + @"\command"));
            Assert.Equal("Player", Value(ContextMenu.MainKey + @"\shell\" + verb, "MultiSelectModel"));
        }
        Assert.Equal("\"" + exe + "\" --reset \"%1\"", Value(ContextMenu.MainKey + @"\shell\20reset\command"));
        Assert.Equal(0x20, hive.OpenSubKey(ContextMenu.MainKey + @"\shell\20reset")!.GetValue("CommandFlags"));
        Assert.Equal(5, Icons().Length);
    }

    [Fact]
    public void NoMoreThanEightDesignsAreOffered()
    {
        var chosen = MenuStore.Choose(Tactile.Select(MainWindow.FavKey), [Tactile[0] with { Name = "P" }], Catalog.All);
        Assert.Equal(Tactile.Reverse().Take(8), chosen);
    }

    [Fact]
    public void TheMenuFollowsFavoritesAndAForgottenOneLeavesNothing()
    {
        Enable(Source(Tactile[0], Tactile[1]));
        var gone = MenuStore.Load(journal)!.Items.Single(i => i.Title == Tactile[1].English);

        Update(Source(Tactile[0]));

        Assert.Equal(["01", "20reset", "30open", "31quick"], Verbs());
        Assert.False(File.Exists(MenuStore.IconFile(journal, gone.Id)));
        Assert.Single(Icons());
        Assert.Equal(Tactile[0].English, First().Title);
    }

    [Fact]
    public void NothingIsAddedForSomebodyWhoHasNoMenu()
    {
        Update(Source(Tactile[0]));
        Assert.Empty(hive.GetSubKeyNames());
        Assert.False(Directory.Exists(MenuStore.Folder(journal)));
    }

    [Fact]
    public void DisablingLeavesNothingAndKeepsWhatIsNotOurs()
    {
        using (var other = hive.CreateSubKey(@"Software\Classes\Directory\shell\Other\command")) other.SetValue("", "other.exe");
        Enable(Source(Tactile[0], Tactile[1]));

        Sta(() => MenuStore.Disable(hive, journal, exe));

        Assert.Equal(["Other"], hive.OpenSubKey(@"Software\Classes\Directory\shell")!.GetSubKeyNames());
        Assert.Equal("other.exe", Value(@"Software\Classes\Directory\shell\Other\command"));
        Assert.Empty(hive.OpenSubKey(@"Software\Classes\Directory\Background\shell")!.GetSubKeyNames());
        Assert.False(Directory.Exists(MenuStore.Folder(journal)));
    }

    [Fact]
    public void AnotherLiveInstallationKeepsItsEntriesAndItsMenu()
    {
        var other = Path.Combine(root, "other.exe");
        File.WriteAllText(other, "other");
        Sta(() => MenuStore.Enable(hive, journal, other, Source(Tactile[0])));
        var before = ContextMenu.Read(hive, ContextMenu.MainKey)!;
        var icons = Icons();

        Update(Source(Tactile[1]));
        Sta(() => MenuStore.Disable(hive, journal, exe));
        Sta(() => MenuStore.Uninstall(hive, journal, exe));

        Assert.True(before.Same(ContextMenu.Read(hive, ContextMenu.MainKey)));
        Assert.NotEmpty(icons);
    }

    [Fact]
    public void UninstallingRemovesWhatThisInstallationOwns()
    {
        Enable(Source(Tactile[0]));
        Sta(() => MenuStore.Uninstall(hive, journal, exe));
        Assert.Null(hive.OpenSubKey(ContextMenu.MainKey));
        Assert.Null(hive.OpenSubKey(ContextMenu.NewKey));
        Assert.False(Directory.Exists(MenuStore.Folder(journal)));
    }

    [Fact]
    public void TheEntriesOfBeforeBecomeTheSubmenu()
    {
        void Old(string key, string command)
        {
            using var entry = hive.CreateSubKey(key);
            entry.SetValue("", "Cromaleta");
            using var line = entry.CreateSubKey("command");
            line.SetValue("", command);
        }
        Old(ContextMenu.MainKey, "\"" + exe + "\" \"%1\"");
        Old(ContextMenu.QuickKey, "\"" + exe + "\" --quick \"%1\"");
        Old(ContextMenu.NewKey, "\"" + exe + "\" --new \"%V\"");

        Update(Source(Tactile[0]));

        Assert.Equal(["01", "20reset", "30open", "31quick"], Verbs());
        Assert.Null(hive.OpenSubKey(ContextMenu.QuickKey));
        // Older uninstallers look for this command to remove the whole key.
        Assert.Equal("\"" + exe + "\" \"%1\"", Value(ContextMenu.MainKey + @"\command"));
    }

    [Fact]
    public void AMovedPortableCopyRepairsItsOwnEntries()
    {
        Enable(Source(Tactile[0]));
        var moved = Path.Combine(root, "moved", "Cromaleta.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(moved)!);
        File.Move(exe, moved);
        Assert.Equal(MenuEntryState.Repairable, ContextMenu.State(hive, moved));

        Update(Source(Tactile[0]), moved);

        Assert.Equal(MenuEntryState.Own, ContextMenu.State(hive, moved));
        Assert.StartsWith("\"" + moved + "\" --apply ", Value(ContextMenu.MainKey + @"\shell\01\command"));
        Assert.Equal(moved, MenuStore.Load(journal)!.Exe);
    }

    [Fact]
    public void ADeadEntryThatWasNotOursIsNotTakenOver()
    {
        using (var line = hive.CreateSubKey(ContextMenu.MainKey + @"\command")) line.SetValue("", "\"C:\\gone\\Cromaleta.exe\" \"%1\"");
        Update(Source(Tactile[0]));
        Assert.Equal("\"C:\\gone\\Cromaleta.exe\" \"%1\"", Value(ContextMenu.MainKey + @"\command"));
        Assert.Null(hive.OpenSubKey(ContextMenu.MainKey + @"\shell"));
    }

    [Fact]
    public void AFailedUpdateLeavesTheMenuAsItWas()
    {
        Enable(Source(Tactile[0]));
        var before = ContextMenu.Read(hive, ContextMenu.MainKey)!;
        var icons = Icons();
        try
        {
            ContextMenu.FailAtWrite = 0;
            Assert.Throws<IOException>(() => Update(Source(Tactile[1])));
        }
        finally { ContextMenu.FailAtWrite = -1; }
        Assert.True(before.Same(ContextMenu.Read(hive, ContextMenu.MainKey)));
        Assert.Equal(icons, Icons());
        Assert.Equal(Tactile[0].English, First().Title);
    }

    [Fact]
    public void ThePathOfTheProgramIsOursInAnyCase()
    {
        Enable(Source(Tactile[0]));
        Assert.Equal(MenuEntryState.Own, ContextMenu.State(hive, exe.ToUpperInvariant()));
        Sta(() => MenuStore.Uninstall(hive, journal, exe.ToUpperInvariant()));
        Assert.Null(hive.OpenSubKey(ContextMenu.MainKey));
        Assert.Null(hive.OpenSubKey(ContextMenu.NewKey));
    }

    [Fact]
    public void AWindowWithAnOlderLibraryFollowsTheSavedOne() => Sta(() =>
    {
        var older = new Workspace(journal);
        older.Save();
        var newer = new Workspace(journal);
        newer.ToggleFavorite(MainWindow.FavKey(Tactile[0]));

        Assert.DoesNotContain(Tactile[0], MenuSource.Of(older).Designs);
        Assert.Contains(Tactile[0], MenuSource.Saved(journal)!.Designs);
    });

    // The real Windows shell reads the submenu from the temporary key: order, names and drawn icons.
    [Fact]
    public void WindowsBuildsTheSubmenuFromTheseKeys()
    {
        Enable(Source(Tactile[0], Tactile[1]));
        var folder = Folder("seen");
        var items = Sta(() => ShellMenu.Submenu(hive, folder, "Cromaleta"));

        Assert.Equal([Tactile[1].English, Tactile[0].English, "-", "Back to the Windows icon", "-", "Open in Cromaleta", "Quick Paint"],
            items.Select(i => i.Text));
        Assert.All(items.Take(2), i => Assert.True(i.HasIcon));
    }

    // ---- arguments

    [Fact]
    public void FolderNamesReachTheProgramAsOneArgument()
    {
        Enable(Source(Tactile[0]));
        var line = Value(ContextMenu.MainKey + @"\shell\01\command")!;
        foreach (var name in Hostile)
        {
            var folder = Folder(name);
            var args = Split(line.Replace("\"%1\"", "\"" + folder + "\""))[1..];
            Assert.Equal(["--apply", First().Id, folder], args);
            Assert.Equal(folder, MenuCommand.Parse(args)!.Folder);
        }
    }

    [Fact]
    public void HostileArgumentsChangeNothing()
    {
        Enable(Source(Tactile[0]));
        var folder = Folder("target");
        var id = First().Id;
        string[][] bad =
        [
            ["--apply", id], ["--apply", id, folder, folder], ["--apply", "..\\..\\x", folder], ["--apply", id + "0", folder],
            ["--apply", new string('z', 32), folder], ["--apply", "", folder], ["--reset"], ["--reset", ""], ["--reset", "folders"],
            ["--reset", "C:folders"], ["--reset", folder + "\" --apply \"x"], ["--reset", folder + "-missing"],
            ["--reset", folder + "\0"], ["--reset", "\\folders"], ["--reset", new string('a', 40000)], ["--other", folder]
        ];
        foreach (var args in bad)
        {
            Assert.Null(MenuCommand.Parse(args));
            Assert.Equal(1, Run(args));
        }
        Assert.Empty(Directory.EnumerateFileSystemEntries(folder));
        Assert.Empty(History());
        Assert.Empty(opened);
    }

    // ---- clicks

    [Fact]
    public void AClickAppliesTheFavoriteWithHistoryAndUndo()
    {
        Enable(Source(Tactile[0]));
        var folder = Folder("100% & one");

        Assert.Equal(0, Run("--apply", First().Id, folder));

        var entry = Assert.Single(History());
        Assert.Equal(Tactile[0].English, entry.Style);
        Assert.Equal(File.ReadAllBytes(MenuStore.IconFile(journal, First().Id)), File.ReadAllBytes(Path.Combine(folder, entry.IconName)));
        Assert.Empty(notices);
        engine.Undo(entry.Id);
        Assert.Empty(Directory.EnumerateFileSystemEntries(folder));
    }

    [Fact]
    public async Task TenSimultaneousClicksMakeOneBatchThatCanBeUndone()
    {
        Enable(Source(Tactile[0]));
        var folders = Enumerable.Range(0, 10).Select(i => Folder("many " + i)).ToArray();
        var id = First().Id;
        using var together = new Barrier(folders.Length);

        var codes = await Task.WhenAll(folders.Select(folder => StaWork.Run(() =>
        {
            together.SignalAndWait();
            return MenuCommand.Run(["--apply", id, folder], journal, (message, offer) => { lock (notices) notices.Add((message, offer)); return false; }, _ => { });
        })));

        Assert.All(codes, code => Assert.Equal(0, code));
        Assert.Empty(notices);
        var records = History();
        Assert.Equal(10, records.Count);
        Assert.All(records, r => Assert.Equal(Phase.Applied, r.State));
        Assert.Equal(folders.Order(), records.Select(r => r.Folder).Order());
        Assert.Single(records.Select(r => r.Batch).Distinct());
        Assert.Empty(Directory.EnumerateFiles(Path.Combine(MenuStore.Folder(journal), "queue")));
        foreach (var record in records) engine.Undo(record.Id);
        Assert.All(folders, folder => Assert.Empty(Directory.EnumerateFileSystemEntries(folder)));
    }

    [Fact]
    public void ARequestLeftByADeadProcessIsNotDoneLater()
    {
        Enable(Source(Tactile[0]));
        var old = Folder("old");
        var queue = Directory.CreateDirectory(Path.Combine(MenuStore.Folder(journal), "queue")).FullName;
        File.WriteAllText(Path.Combine(queue, $"{DateTime.UtcNow.AddHours(-1).Ticks:x16}-{Guid.NewGuid():N}.req"),
            System.Text.Json.JsonSerializer.Serialize(new { Id = First().Id, Folder = old }));

        Assert.Equal(0, Run("--apply", First().Id, Folder("new")));

        Assert.Empty(Directory.EnumerateFileSystemEntries(old));
        Assert.Single(History());
        Assert.Empty(Directory.EnumerateFiles(queue));
    }

    [Fact]
    public async Task ARequestThatCannotBeTakenOutDoesNotKeepTheMenuBusy()
    {
        Enable(Source(Tactile[0]));
        var stuck = Folder("stuck");
        var id = First().Id;
        var queue = Directory.CreateDirectory(Path.Combine(MenuStore.Folder(journal), "queue")).FullName;
        var file = Path.Combine(queue, $"{DateTime.UtcNow.Ticks:x16}-{Guid.NewGuid():N}.req");
        File.WriteAllText(file, System.Text.Json.JsonSerializer.Serialize(new { Id = id, Folder = stuck }));
        File.SetAttributes(file, FileAttributes.ReadOnly);
        var next = Folder("next");

        var work = StaWork.Run(() => MenuCommand.Run(["--apply", id, next], journal, (_, _) => false, _ => { }));
        try { Assert.Equal(0, await work.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken)); }
        finally { File.SetAttributes(file, FileAttributes.Normal); }

        Assert.Empty(Directory.EnumerateFileSystemEntries(stuck));
        Assert.Equal(next, Assert.Single(History()).Folder);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AnIconFromSomebodyElseIsNeverReplaced(bool reset)
    {
        Enable(Source(Tactile[0]));
        var folder = Folder("foreign");
        var ini = Path.Combine(folder, "desktop.ini");
        var before = "[.ShellClassInfo]\r\nIconResource=mine.ico,0\r\n"u8.ToArray();
        File.WriteAllBytes(ini, before);

        Assert.Equal(1, reset ? Run("--reset", folder) : Run("--apply", First().Id, folder));

        Assert.Equal(before, File.ReadAllBytes(ini));
        Assert.Empty(History());
        Assert.True(Assert.Single(notices).Offer);
        Assert.Contains("did not set", notices[0].Message);
        Assert.Equal([folder], opened);
    }

    [Fact]
    public void SettingsFromTheInternetNeedTheApp()
    {
        Enable(Source(Tactile[0]));
        var folder = Folder("downloaded");
        var ini = Path.Combine(folder, "desktop.ini");
        File.WriteAllText(ini, "[ViewState]\r\nFolderType=Videos\r\n");
        File.WriteAllText(ini + ":Zone.Identifier", "[ZoneTransfer]\r\nZoneId=3\r\n");

        Assert.Equal(1, Run("--apply", First().Id, folder));

        Assert.Contains("Internet", Assert.Single(notices).Message);
        Assert.Empty(History());
        Assert.True(File.Exists(ini + ":Zone.Identifier"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AChangeMadeByAnotherProgramIsKept(bool reset)
    {
        Enable(Source(Tactile[0]));
        var folder = Folder("changed");
        Assert.Equal(0, Run("--apply", First().Id, folder));
        var ini = Path.Combine(folder, "desktop.ini");
        File.SetAttributes(ini, FileAttributes.Normal);
        File.AppendAllText(ini, "[ViewState]\r\nFolderType=Videos\r\n");
        var theirs = File.ReadAllBytes(ini);

        Assert.Equal(1, reset ? Run("--reset", folder) : Run("--apply", First().Id, folder));

        Assert.Equal(theirs, File.ReadAllBytes(ini));
        Assert.Single(History());
        Assert.Contains("another program", Assert.Single(notices).Message);
    }

    [Fact]
    public void ProtectedAndReadOnlyFoldersAreLeftAlone()
    {
        Enable(Source(Tactile[0]));
        var git = Folder(".git");
        var locked = Folder("locked");
        var ini = Path.Combine(locked, "desktop.ini");
        File.WriteAllText(ini, "[ViewState]\r\n");
        File.SetAttributes(ini, FileAttributes.ReadOnly);

        Assert.Equal(1, Run("--apply", First().Id, git));
        Assert.Equal(1, Run("--apply", First().Id, locked));

        Assert.Empty(History());
        Assert.Empty(Directory.EnumerateFileSystemEntries(git));
        Assert.All(notices, n => Assert.False(n.Offer));
        Assert.Equal(2, notices.Count);
    }

    [Fact]
    public void AFavoriteThatIsGoneIsSaidAndNothingChanges()
    {
        Enable(Source(Tactile[0]));
        var folder = Folder("late");

        Assert.Equal(1, Run("--apply", new string('A', 32), folder));

        Assert.Empty(Directory.EnumerateFileSystemEntries(folder));
        Assert.True(Assert.Single(notices).Offer);
    }

    [Fact]
    public void BackToTheWindowsIconIsRecordedAndCanBeUndone()
    {
        Enable(Source(Tactile[0]));
        var folder = Folder("back");
        Assert.Equal(0, Run("--reset", folder));   // already plain: nothing to do
        Assert.Empty(History());
        Assert.Equal(0, Run("--apply", First().Id, folder));

        Assert.Equal(0, Run("--reset", folder));

        Assert.False(engine.Plan([folder], false, TestContext.Current.CancellationToken)[0].HasIcon);
        Assert.Equal(2, History().Count);
        engine.Undo(History()[0].Id);
        Assert.True(engine.Plan([folder], false, TestContext.Current.CancellationToken)[0].HasIcon);
        Assert.Empty(notices);
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern nint CommandLineToArgvW(string line, out int count);
    [DllImport("kernel32.dll")]
    static extern nint LocalFree(nint memory);
    static string[] Split(string line)
    {
        var all = CommandLineToArgvW(line, out var count);
        try { return [.. Enumerable.Range(0, count).Select(i => Marshal.PtrToStringUni(Marshal.ReadIntPtr(all, i * nint.Size))!)]; }
        finally { LocalFree(all); }
    }
}

/// <summary>Asks Windows itself for the context menu of a folder, taking the verbs from a given registry key
/// instead of the classes of the system. Nothing is registered and nothing is run.</summary>
static class ShellMenu
{
    internal sealed record Item(string Text, bool HasIcon);

    [StructLayout(LayoutKind.Sequential)]
    struct Definition
    {
        public nint Window, Callback, FolderId, Folder;
        public uint Count;
        public nint Children, Association;
        public uint KeyCount;
        public nint Keys;
    }

    [ComImport, Guid("000214f4-0000-0000-c000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IContextMenu2
    {
        [PreserveSig] int QueryContextMenu(nint menu, uint index, uint first, uint last, uint flags);
        [PreserveSig] int InvokeCommand(nint info);
        [PreserveSig] int GetCommandString(nint id, uint type, nint reserved, nint name, uint size);
        [PreserveSig] int HandleMenuMsg(uint message, nint wParam, nint lParam);
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct MenuItemInfo
    {
        public uint Size, Mask, Type, State, Id;
        public nint SubMenu, Checked, Unchecked, Data, Text;
        public uint Length;
        public nint Bitmap;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    static extern void SHParseDisplayName(string name, nint context, out nint id, uint flags, out uint attributes);
    [DllImport("shell32.dll", PreserveSig = false)]
    static extern void SHBindToParent(nint id, in Guid iid, out nint folder, out nint child);
    [DllImport("shell32.dll", PreserveSig = false)]
    static extern void SHCreateDefaultContextMenu(in Definition definition, in Guid iid, [MarshalAs(UnmanagedType.Interface)] out object menu);
    [DllImport("user32.dll")] static extern nint CreatePopupMenu();
    [DllImport("user32.dll")] static extern bool DestroyMenu(nint menu);
    [DllImport("user32.dll")] static extern int GetMenuItemCount(nint menu);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool GetMenuItemInfoW(nint menu, uint item, bool byPosition, ref MenuItemInfo info);

    static (string Text, nint SubMenu, bool Separator, bool Icon) Read(nint menu, int position)
    {
        var buffer = Marshal.AllocHGlobal(1024);
        try
        {
            // String, submenu, type and bitmap.
            var info = new MenuItemInfo { Size = (uint)Marshal.SizeOf<MenuItemInfo>(), Mask = 0x40 | 0x4 | 0x100 | 0x80, Text = buffer, Length = 512 };
            Assert.True(GetMenuItemInfoW(menu, (uint)position, true, ref info));
            bool separator = (info.Type & 0x800) != 0;
            return (separator || info.Length == 0 ? "" : Marshal.PtrToStringUni(buffer)!, info.SubMenu, separator, info.Bitmap != 0);
        }
        finally { Marshal.FreeHGlobal(buffer); }
    }

    internal static IReadOnlyList<Item> Submenu(RegistryKey hive, string folder, string name)
    {
        using var classes = hive.OpenSubKey(@"Software\Classes\Directory")!;
        SHParseDisplayName(folder, 0, out var full, 0, out _);
        SHBindToParent(full, new Guid("000214E6-0000-0000-C000-000000000046"), out var parent, out var child);
        var children = Marshal.AllocHGlobal(nint.Size);
        var keys = Marshal.AllocHGlobal(nint.Size);
        var menu = CreatePopupMenu();
        try
        {
            Marshal.WriteIntPtr(children, child);
            Marshal.WriteIntPtr(keys, classes.Handle.DangerousGetHandle());
            var definition = new Definition { Folder = parent, Count = 1, Children = children, KeyCount = 1, Keys = keys };
            SHCreateDefaultContextMenu(definition, new Guid("000214e4-0000-0000-c000-000000000046"), out var created);
            var context = (IContextMenu2)created;
            Assert.True(context.QueryContextMenu(menu, 0, 1, 0x7FFF, 0) >= 0);
            for (int i = 0; i < GetMenuItemCount(menu); i++)
            {
                var item = Read(menu, i);
                if (item.Text != name || item.SubMenu == 0) continue;
                context.HandleMenuMsg(0x117 /* WM_INITMENUPOPUP */, item.SubMenu, i);
                return [.. Enumerable.Range(0, GetMenuItemCount(item.SubMenu)).Select(n => Read(item.SubMenu, n))
                    .Select(x => new Item(x.Separator ? "-" : x.Text, x.Icon))];
            }
            return [];
        }
        finally
        {
            DestroyMenu(menu);
            Marshal.FreeHGlobal(children);
            Marshal.FreeHGlobal(keys);
            Marshal.Release(parent);
            Marshal.FreeCoTaskMem(full);
        }
    }
}
