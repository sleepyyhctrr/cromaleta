using System.Buffers.Binary;
using Studio.Cli;

namespace Studio.CoreTests;

public sealed class CliTests : IDisposable
{
    readonly string root = Directory.CreateTempSubdirectory("Cromaleta-cli-unix-").FullName;

    public void Dispose()
    {
        Program.JournalRoot = null;
        try { Directory.Delete(root, true); } catch (DirectoryNotFoundException) { }
    }

    [Fact]
    public void ExportClassicMatterAndStickerIcons()
    {
        var classic = Path.Combine(root, "classic.png");
        var matter = Path.Combine(root, "matter.png");
        var sticker = Path.Combine(root, "sticker.png");
        var ico = Path.Combine(root, "matter.ico");

        var ct = TestContext.Current.CancellationToken;
        Assert.Equal(0, Program.Run(["export", "camera", classic], ct));
        Assert.Equal(0, Program.Run(["export", "camera+leather", matter], ct));
        Assert.Equal(0, Program.Run(["export", "tabler-rocket", sticker], ct));
        Assert.Equal(0, Program.Run(["export", "camera+leather", ico], ct));

        foreach (var path in new[] { classic, matter, sticker })
        {
            var bytes = File.ReadAllBytes(path);
            Assert.True(bytes.Length > 2_000, path);
            Assert.Equal([137, 80, 78, 71, 13, 10, 26, 10], bytes[..8]);
            Assert.Equal(512, BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16)));
            Assert.Equal(512, BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(20)));
        }
        Assert.False(File.ReadAllBytes(classic).AsSpan().SequenceEqual(File.ReadAllBytes(matter)));
        var icoBytes = File.ReadAllBytes(ico);
        Assert.Equal(13, BinaryPrimitives.ReadUInt16LittleEndian(icoBytes.AsSpan(4)));
    }

    [Fact]
    public void PlanApplyAndUndoWorkViaCliOnUnix()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Unix CLI apply/undo");
        var state = Path.Combine(root, "state");
        var target = Directory.CreateDirectory(Path.Combine(root, "work", "Photos")).FullName;
        Program.JournalRoot = () => state;

        var ct = TestContext.Current.CancellationToken;
        Assert.Equal(0, Program.Run(["plan", target, "--json"], ct));
        Assert.Equal(0, Program.Run(["apply", "camera+leather", target, "--yes", "--json"], ct));

        if (OperatingSystem.IsLinux())
        {
            Assert.True(File.Exists(Path.Combine(target, ".directory")));
            Assert.Single(Directory.GetFiles(target, ".cm-*.png"));
        }

        var journal = new Studio.Core.Journal(state);
        var entry = Assert.Single(journal.List(ct));
        Assert.Equal(0, Program.Run(["undo", entry.Id.ToString(), "--yes"], ct));
        Assert.Empty(Directory.GetFileSystemEntries(target));
    }
}
