using Studio.Core;
using Studio.Updates;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Xunit;

namespace Studio.Core.Tests;

// Isolated fake installations under fresh temporary directories. No real installation,
// no Explorer and no registry are touched; the entry-point folder is injected so the
// Forward paths treat the lab as the base.
public sealed class VersionStoreTests : IDisposable
{
    const string Protocol = "cromaleta-win-x64-v1";
    static readonly string RootPrefix = Path.Combine(Path.GetTempPath(), "Cromaleta-store-test-");

    readonly List<string> labs = [];

    public void Dispose()
    {
        VersionStore.ExecutingFolder = null;
        VersionStore.LocalOverride = null;
        foreach (var lab in labs)
            if (Path.GetFullPath(lab).StartsWith(RootPrefix, StringComparison.OrdinalIgnoreCase))
                try { Directory.Delete(lab, true); } catch (IOException) { }
    }

    // A metadata-only assembly whose file version AssemblyName.GetAssemblyName can read.
    static void FakeDll(string folder, string version)
    {
        var name = new AssemblyName("Cromaleta") { Version = Version.Parse(version) };
        var builder = new PersistedAssemblyBuilder(name, typeof(object).Assembly);
        builder.DefineDynamicModule("Cromaleta");
        builder.Save(Path.Combine(folder, "Cromaleta.dll"));
    }

    string Lab(string baseVersion)
    {
        var root = Directory.CreateTempSubdirectory("Cromaleta-store-test-").FullName;
        labs.Add(root);
        File.WriteAllText(Path.Combine(root, "Cromaleta.distribution"), Protocol);
        FakeDll(root, baseVersion);
        return root;
    }

    static VersionStore Store(string root) => new(root, new UpdateChecker());

    static string StatePath(string root) => Path.Combine(root, ".cromaleta-versions", "active.json");

    static VersionStore.State ReadState(string root) =>
        JsonSerializer.Deserialize<VersionStore.State>(File.ReadAllText(StatePath(root)))!;

    static void WriteState(string root, VersionStore.State state)
    {
        Directory.CreateDirectory(Path.Combine(root, ".cromaleta-versions"));
        File.WriteAllText(StatePath(root), JsonSerializer.Serialize(state));
    }

    static string HashOf(byte[] data) => Convert.ToHexString(SHA256.HashData(data));

    (VersionStore.Slot Slot, string Folder) Slot(string root, string version, bool complete = true)
    {
        var id = Guid.NewGuid();
        var folder = Path.Combine(root, ".cromaleta-versions", id.ToString("N"));
        Directory.CreateDirectory(folder);
        var files = new Dictionary<string, string>();
        foreach (string name in new[] { "Cromaleta.distribution", "Cromaleta.exe", "Cromaleta.dll", "cromactl.exe",
            "cromactl.dll", "Studio.Updates.dll", "Studio.Core.dll", "Studio.Art.dll",
            "Cromaleta.runtimeconfig.json", "cromactl.runtimeconfig.json" })
        {
            if (!complete && name is "Studio.Updates.dll") continue;   // broken slot: incomplete manifest
            byte[] data = name == "Cromaleta.dll"
                ? PersistDll(version)
                : Encoding.UTF8.GetBytes(name == "Cromaleta.distribution" ? Protocol : name);
            File.WriteAllBytes(Path.Combine(folder, name), data);
            files[name] = HashOf(data);
        }
        return (new VersionStore.Slot(id, version, files), folder);
    }

    static byte[] PersistDll(string version)
    {
        using var output = new MemoryStream();
        var name = new AssemblyName("Cromaleta") { Version = Version.Parse(version) };
        var builder = new PersistedAssemblyBuilder(name, typeof(object).Assembly);
        builder.DefineDynamicModule("Cromaleta");
        builder.Save(output);
        return output.ToArray();
    }

    [Fact]
    public void ADamagedActiveJsonIsSetAsideAndTheBaseStarts()
    {
        var root = Lab("1.2.0");
        Directory.CreateDirectory(Path.Combine(root, ".cromaleta-versions"));
        File.WriteAllText(Path.Combine(root, ".cromaleta-versions", "active.json"), "{ not json ");
        var store = Store(root);
        VersionStore.ExecutingFolder = () => root;
        Assert.Null(store.Forward([], false));
        // Set aside, not deleted: the file survives as .bad and the next start is clean.
        Assert.False(File.Exists(StatePath(root)));
        Assert.True(File.Exists(StatePath(root) + ".bad"));
    }

    [Fact]
    public void ADamagedSlotIsRenamedBadAndTheBaseStarts()
    {
        var root = Lab("1.2.0");
        var (slot, folder) = Slot(root, "9.9.9", complete: false);
        WriteState(root, new VersionStore.State(slot, null, Confirmed: true, FirstRun: true));
        var store = Store(root);
        VersionStore.ExecutingFolder = () => root;
        Assert.Null(store.Forward([], false));
        Assert.False(Directory.Exists(folder));
        Assert.True(Directory.Exists(folder + ".bad"));
        Assert.False(File.Exists(StatePath(root)));
    }

    [Fact]
    public void ABaseCoveringTheSlotRetiresIt()
    {
        var root = Lab("9.9.9");   // base newer than the slot
        var (slot, folder) = Slot(root, "1.2.3");
        var dll = Path.Combine(folder, "Cromaleta.dll");
        // A file the manifest does not own: retire must preserve it.
        string unknown = Path.Combine(folder, "user-added.txt");
        File.WriteAllText(unknown, "user data");
        WriteState(root, new VersionStore.State(slot, null, Confirmed: true, FirstRun: true));
        var store = Store(root);
        VersionStore.ExecutingFolder = () => root;
        Assert.Null(store.Forward([], false));
        Assert.False(File.Exists(dll));                 // manifest-matching files are retired
        Assert.True(File.Exists(unknown));              // unknown files are preserved
        Assert.False(File.Exists(StatePath(root)));
    }

    [Fact]
    public void TheFirstRunAfterActivationIsGrantedAndThenConfirmed()
    {
        var root = Lab("1.2.0");
        var (slot, folder) = Slot(root, "9.9.9");
        WriteState(root, new VersionStore.State(slot, null, Confirmed: false, FirstRun: false));
        var store = Store(root);
        // The activation itself gets its single start...
        var granted = store.ChooseStart(ReadState(root));
        Assert.Equal(slot.Id, granted?.Id);
        Assert.True(ReadState(root).FirstRun);
        Assert.False(ReadState(root).Confirmed);
        // ...and the slot confirms once it starts.
        VersionStore.LocalOverride = () => store;
        VersionStore.ExecutingFolder = () => folder;
        VersionStore.ConfirmStartup();
        Assert.True(ReadState(root).Confirmed);
    }

    [Fact]
    public void ASecondUnconfirmedStartFallsBackToThePreviousVersion()
    {
        var root = Lab("1.2.0");
        var (older, _) = Slot(root, "1.3.0");
        var (newer, _) = Slot(root, "9.9.9");
        WriteState(root, new VersionStore.State(newer, older, Confirmed: false, FirstRun: true));
        var store = Store(root);
        var reverted = store.ChooseStart(ReadState(root));
        Assert.Equal(older.Id, reverted?.Id);
        var state = ReadState(root);
        Assert.Equal(older.Id, state.Active?.Id);
        Assert.Equal(newer.Id, state.Previous?.Id);
        Assert.True(state.Confirmed);   // the recovered version does not ping-pong back
    }

    [Fact]
    public void ASecondUnconfirmedStartWithoutPreviousFallsToTheBase()
    {
        var root = Lab("1.2.0");
        var (newer, _) = Slot(root, "9.9.9");
        WriteState(root, new VersionStore.State(newer, null, Confirmed: false, FirstRun: true));
        var store = Store(root);
        Assert.Null(store.ChooseStart(ReadState(root)));
        Assert.False(File.Exists(StatePath(root)));
    }

    [Fact]
    public void ASecondClickWhileTheUpdateOpensDoesNotRevertIt()
    {
        var root = Lab("1.2.0");
        var (newer, _) = Slot(root, "9.9.9");
        WriteState(root, new VersionStore.State(newer, null, Confirmed: false, FirstRun: false));
        var store = Store(root);
        Assert.Equal(newer.Id, store.ChooseStart(ReadState(root))?.Id);
        Assert.Equal(newer.Id, store.ChooseStart(ReadState(root))?.Id);
        WriteState(root, ReadState(root) with { Started = DateTimeOffset.UtcNow.AddMinutes(-5) });
        Assert.Null(store.ChooseStart(ReadState(root)));
    }

    [Fact]
    public void ABusyStateFileIsNotTreatedAsDamaged()
    {
        var root = Lab("1.2.0");
        var (newer, _) = Slot(root, "9.9.9");
        WriteState(root, new VersionStore.State(newer, null));
        VersionStore.ExecutingFolder = () => root;
        using (new FileStream(StatePath(root), FileMode.Open, FileAccess.Read, FileShare.None))
            Assert.Null(Store(root).Forward([], false));
        Assert.True(File.Exists(StatePath(root)));
        Assert.False(File.Exists(StatePath(root) + ".bad"));
    }

    [Theory]
    [InlineData("1.2.0", false)]
    [InlineData("1.3.0", true)]
    [InlineData("1.10.0", true)]
    public void OlderVersionsAreNeverStartedWithTheLibraryArgument(string version, bool expected) =>
        Assert.Equal(expected, VersionStore.KnowsLibraryTest(version));

    [Fact]
    public void LegacyStateFilesAreNeverAutoReverted()
    {
        var root = Lab("1.2.0");
        var (slot, _) = Slot(root, "9.9.9");
        // Old versions wrote no Confirmed/FirstRun fields; both default to trusted.
        Directory.CreateDirectory(Path.Combine(root, ".cromaleta-versions"));
        File.WriteAllText(StatePath(root), JsonSerializer.Serialize(new
        {
            Active = new { slot.Id, Version = slot.Version, Files = slot.Files },
            Previous = (object?)null
        }));
        var store = Store(root);
        Assert.Equal(slot.Id, store.ChooseStart(ReadState(root))?.Id);
        Assert.True(ReadState(root).Confirmed);
    }

    [Fact]
    public void OrphanSlotsAreQuarantinedButUnknownFoldersAreUntouched()
    {
        var root = Lab("1.2.0");
        var (active, _) = Slot(root, "9.9.9");
        var (orphan, orphanFolder) = Slot(root, "8.8.8");
        Directory.CreateDirectory(Path.Combine(root, ".cromaleta-versions", Guid.NewGuid().ToString("N")));
        // A GUID directory without the distribution marker is not ours: leave it alone.
        var unknown = Path.Combine(root, ".cromaleta-versions", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(unknown);
        File.WriteAllText(Path.Combine(unknown, "library.json"), "{}");
        var state = new VersionStore.State(active, null, Confirmed: true, FirstRun: true);
        Store(root).Sweep(state);
        Assert.False(Directory.Exists(orphanFolder));
        Assert.False(Directory.Exists(orphanFolder + ".bad"));
        Assert.True(Directory.Exists(unknown));
        Assert.True(File.Exists(Path.Combine(unknown, "library.json")));
    }

    [Fact]
    public void TheTrialOfAnUpdateAlwaysTakesTheLibraryAndStillSamplesHistory()
    {
        var source = Directory.CreateTempSubdirectory("Cromaleta-store-test-").FullName;
        labs.Add(source);
        // More than the budget of the sample by itself.
        using (var library = File.Create(Path.Combine(source, "library.json"))) library.SetLength(100L * 1024 * 1024);
        File.WriteAllText(Path.Combine(source, $"{Guid.NewGuid():N}.json"), "{}");

        var copy = VersionStore.CopyLibrary(source);
        try
        {
            Assert.NotNull(copy);
            Assert.Equal(100L * 1024 * 1024, new FileInfo(Path.Combine(copy, "library.json")).Length);
            Assert.Equal(2, Directory.GetFiles(copy).Length);
        }
        finally { if (copy != null) Directory.Delete(copy, true); }
    }
}
