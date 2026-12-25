using System.Diagnostics;
using System.IO;
using Xunit;

namespace Studio.Core.Tests;

public sealed class FolderStoryTests : IDisposable
{
    readonly string temp = Directory.CreateTempSubdirectory("Cromaleta-story-").FullName;
    static readonly DateTimeOffset Now = new(2026, 12, 23, 12, 0, 0, TimeSpan.Zero);

    public void Dispose()
    {
        if (Path.GetFullPath(temp).StartsWith(Path.Combine(Path.GetTempPath(), "Cromaleta-story-"), StringComparison.OrdinalIgnoreCase))
        {
            ClearReadOnlyAndJunctions(temp);
            Directory.Delete(temp, true);
        }
        GC.SuppressFinalize(this);
    }

    private static void ClearReadOnlyAndJunctions(string root)
    {
        if (!Directory.Exists(root)) return;
        foreach (var dir in Directory.EnumerateDirectories(root))
        {
            var attr = File.GetAttributes(dir);
            if ((attr & FileAttributes.ReparsePoint) != 0)
            {
                Directory.Delete(dir, false);
                continue;
            }
            if ((attr & FileAttributes.ReadOnly) != 0) File.SetAttributes(dir, attr & ~FileAttributes.ReadOnly);
            ClearReadOnlyAndJunctions(dir);
        }
        foreach (var file in Directory.EnumerateFiles(root))
        {
            var attr = File.GetAttributes(file);
            if ((attr & FileAttributes.ReadOnly) != 0) File.SetAttributes(file, attr & ~FileAttributes.ReadOnly);
        }
    }

    [Fact]
    public void AFolderWithoutPermissionIsToldAndTheRestIsCounted()
    {
        string closed = Path.Combine(temp, "A closed"), open = Path.Combine(temp, "B open");
        CreateFile(closed, "secret.txt", Now.AddDays(-2));
        CreateFile(open, "seen.txt", Now.AddDays(-1));
        var info = new DirectoryInfo(closed);
        var me = System.Security.Principal.WindowsIdentity.GetCurrent().User!;
        var rule = new System.Security.AccessControl.FileSystemAccessRule(me, System.Security.AccessControl.FileSystemRights.ListDirectory, System.Security.AccessControl.AccessControlType.Deny);
        var rules = info.GetAccessControl();
        rules.AddAccessRule(rule); info.SetAccessControl(rules);
        try
        {
            var alone = FolderStory.Read(closed, Now, TestContext.Current.CancellationToken);
            Assert.False(alone.Complete);
            Assert.Equal(0, alone.Files);
            var all = FolderStory.Read(temp, Now, TestContext.Current.CancellationToken);
            Assert.False(all.Complete);
            Assert.Equal(1, all.Files);
        }
        finally { rules.RemoveAccessRule(rule); info.SetAccessControl(rules); }
        Assert.True(FolderStory.Read(temp, Now, TestContext.Current.CancellationToken) is { Complete: true, Files: 2 });
    }

    private string CreateFile(string folder, string name, DateTimeOffset written, int bytes = 16)
    {
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, name);
        File.WriteAllBytes(path, new byte[bytes]);
        File.SetLastWriteTimeUtc(path, written.UtcDateTime);
        return path;
    }

    [Fact]
    public void EmptyFolderReturnsZeroAndComplete()
    {
        var dir = Directory.CreateDirectory(Path.Combine(temp, "empty")).FullName;
        var story = FolderStory.Read(dir, Now, TestContext.Current.CancellationToken);

        Assert.Equal(0, story.Files);
        Assert.Equal(0, story.Bytes);
        Assert.Null(story.First);
        Assert.Null(story.Last);
        Assert.Empty(story.Periods);
        Assert.True(story.Complete);
        Assert.Equal(0, story.IgnoredDates);
    }

    [Fact]
    public void SingleFileProducesThreeDayRings()
    {
        var dir = Directory.CreateDirectory(Path.Combine(temp, "one")).FullName;
        var when = Now.AddHours(-3);
        CreateFile(dir, "note.txt", when, 128);

        var story = FolderStory.Read(dir, Now, TestContext.Current.CancellationToken);

        Assert.Equal(1, story.Files);
        Assert.Equal(128, story.Bytes);
        Assert.Equal(RingScale.Days, story.Scale);
        Assert.InRange(story.Periods.Count, 3, 24);
        Assert.Equal(1, story.Periods.Sum(p => p.Files));
        Assert.Equal(128, story.Periods.Sum(p => p.Bytes));
        Assert.True(story.Complete);
        Assert.NotNull(story.First);
        Assert.Equal(story.First, story.Last);
    }

    [Fact]
    public void ThousandsOfFilesAndLimitTruncation()
    {
        var dir = Directory.CreateDirectory(Path.Combine(temp, "many")).FullName;
        for (int i = 0; i < 2100; i++)
        {
            var path = Path.Combine(dir, $"f{i:D4}.bin");
            File.WriteAllBytes(path, [(byte)(i & 255)]);
            File.SetLastWriteTimeUtc(path, Now.AddDays(-(i % 120)).UtcDateTime);
        }

        var full = FolderStory.Read(dir, Now, TestContext.Current.CancellationToken);
        Assert.Equal(2100, full.Files);
        Assert.Equal(2100, full.Bytes);
        Assert.True(full.Complete);
        Assert.InRange(full.Periods.Count, 3, 24);
        Assert.Equal(2100, full.Periods.Sum(p => p.Files));

        var truncated = FolderStory.Read(dir, Now, TestContext.Current.CancellationToken, maxFiles: 150);
        Assert.Equal(150, truncated.Files);
        Assert.False(truncated.Complete);
    }

    [Fact]
    public void ImpossibleDatesAreExcludedFromHistory()
    {
        var dir = Directory.CreateDirectory(Path.Combine(temp, "dates")).FullName;
        CreateFile(dir, "future.txt", Now.AddDays(5), 10);
        CreateFile(dir, "filetime.txt", new DateTimeOffset(1601, 1, 1, 0, 0, 0, TimeSpan.Zero), 10);
        CreateFile(dir, "dos.txt", new DateTimeOffset(1980, 1, 1, 0, 0, 0, TimeSpan.Zero), 10);
        CreateFile(dir, "real.txt", Now.AddMonths(-6), 20);

        var story = FolderStory.Read(dir, Now, TestContext.Current.CancellationToken);

        Assert.Equal(4, story.Files);
        Assert.Equal(50, story.Bytes);
        Assert.Equal(3, story.IgnoredDates);
        Assert.Equal(1, story.Periods.Sum(p => p.Files));
        Assert.Equal(story.First, story.Last);
        Assert.Equal(Now.AddMonths(-6).UtcDateTime, story.First!.Value.UtcDateTime, TimeSpan.FromSeconds(2));
    }

    [Fact]
    public void SkipsOwnFilesAndIgnoredToolDirectories()
    {
        var dir = Directory.CreateDirectory(Path.Combine(temp, "repo")).FullName;
        CreateFile(dir, "app.cs", Now.AddDays(-2), 50);
        CreateFile(dir, "desktop.ini", Now.AddDays(-100), 100);
        CreateFile(dir, "cm-0123456789abcdef0123456789abcdef.ico", Now.AddDays(-100), 5000);
        CreateFile(Path.Combine(dir, ".git"), "HEAD", Now.AddDays(-300), 200);
        CreateFile(Path.Combine(dir, "node_modules"), "pkg.js", Now.AddDays(-300), 900);
        CreateFile(Path.Combine(dir, "__pycache__"), "mod.pyc", Now.AddDays(-300), 900);

        var venv = Path.Combine(dir, "env");
        CreateFile(venv, "pyvenv.cfg", Now.AddDays(-300), 20);
        CreateFile(venv, "python.exe", Now.AddDays(-300), 900);

        var hidden = Directory.CreateDirectory(Path.Combine(dir, "secret_hidden")).FullName;
        File.SetAttributes(hidden, FileAttributes.Hidden | FileAttributes.Directory);
        CreateFile(hidden, "ignored.txt", Now.AddDays(-300), 900);

        var story = FolderStory.Read(dir, Now, TestContext.Current.CancellationToken);
        Assert.Equal(1, story.Files);
        Assert.Equal(50, story.Bytes);
    }

    [Fact]
    public void DoesNotFollowDirectoryJunction()
    {
        var root = Directory.CreateDirectory(Path.Combine(temp, "scan-root")).FullName;
        var outside = Directory.CreateDirectory(Path.Combine(temp, "outside-target")).FullName;
        CreateFile(root, "inside.txt", Now.AddDays(-1), 40);
        CreateFile(outside, "escaped.txt", Now.AddYears(-2), 9999);

        var junction = Path.Combine(root, "link-out");
        using var proc = Process.Start(new ProcessStartInfo("cmd.exe", $"/c mklink /J \"{junction}\" \"{outside}\"")
        {
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        })!;
        proc.WaitForExit();
        Assert.Equal(0, proc.ExitCode);

        var story = FolderStory.Read(root, Now, TestContext.Current.CancellationToken);
        Assert.Equal(1, story.Files);
        Assert.Equal(40, story.Bytes);
        Assert.True(story.Complete);
    }

    [Fact]
    public void RespectsCancellation()
    {
        var dir = Directory.CreateDirectory(Path.Combine(temp, "cancel")).FullName;
        CreateFile(dir, "a.txt", Now.AddDays(-1));
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        Assert.Throws<OperationCanceledException>(() => FolderStory.Read(dir, Now, cts.Token));
    }

    [Fact]
    public void ReadingDoesNotMutateTimestampsOrAttributes()
    {
        var dir = Directory.CreateDirectory(Path.Combine(temp, "ro")).FullName;
        var file = CreateFile(dir, "doc.md", Now.AddDays(-10), 64);
        var originalAttr = FileAttributes.ReadOnly | FileAttributes.Archive;
        File.SetAttributes(file, originalAttr);
        var fileWriteBefore = File.GetLastWriteTimeUtc(file);
        var dirWriteBefore = Directory.GetLastWriteTimeUtc(dir);
        var dirAttrBefore = File.GetAttributes(dir);

        var story = FolderStory.Read(dir, Now, TestContext.Current.CancellationToken);

        Assert.Equal(1, story.Files);
        Assert.Equal(fileWriteBefore, File.GetLastWriteTimeUtc(file));
        Assert.Equal(originalAttr, File.GetAttributes(file));
        Assert.Equal(dirWriteBefore, Directory.GetLastWriteTimeUtc(dir));
        Assert.Equal(dirAttrBefore, File.GetAttributes(dir));
    }

    [Theory]
    [InlineData(5, RingScale.Days)]
    [InlineData(60, RingScale.Weeks)]
    [InlineData(300, RingScale.Months)]
    [InlineData(1800, RingScale.Years)]
    [InlineData(14000, RingScale.Years)]
    public void SelectsScaleKeepingThreeToTwentyFourRings(int spanDays, RingScale expectedScale)
    {
        var dir = Directory.CreateDirectory(Path.Combine(temp, $"scale-{spanDays}")).FullName;
        CreateFile(dir, "old.txt", Now.AddDays(-spanDays), 10);
        CreateFile(dir, "mid.txt", Now.AddDays(-spanDays / 2), 10);
        CreateFile(dir, "new.txt", Now.AddDays(-1), 10);

        var story = FolderStory.Read(dir, Now, TestContext.Current.CancellationToken);
        Assert.Equal(expectedScale, story.Scale);
        Assert.InRange(story.Periods.Count, 3, 24);
        Assert.Equal(3, story.Periods.Sum(p => p.Files));
    }
}
