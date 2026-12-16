using System.IO;
using System.Text;
using System.Text.Json;
using System.Runtime.ExceptionServices;
using Studio.Art;
using Xunit;
using System.Windows.Media.Imaging;

namespace Studio.Core.Tests;

public sealed class EngineTests : IDisposable
{
    private readonly string root = Directory.CreateTempSubdirectory("Cromaleta-test-").FullName;
    private readonly Engine engine;
    private readonly string folder;
    private readonly byte[] icon = Sample.Value;
    private static readonly Lazy<byte[]> Sample = new(() => Sta(() => Painter.Ico(Catalog.All[0])));
    internal static T Sta<T>(Func<T> action)
    {
        T? result = default;
        Exception? error = null;
        Thread thread = new(() => { try { result = action(); } catch (Exception e) { error = e; } });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) ExceptionDispatchInfo.Capture(error).Throw();
        return result!;
    }

    public EngineTests()
    {
        folder = Directory.CreateDirectory(Path.Combine(root, "Diseño 雪")).FullName;
        engine = new Engine(new Journal(Path.Combine(root, "journal")));
    }
    public void Dispose()
    {
        if (!Path.GetFullPath(root).StartsWith(Path.Combine(Path.GetTempPath(), "Cromaleta-test-"), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException();
        Directory.Delete(root, true);
        GC.SuppressFinalize(this);
    }

    [Fact]
    public void ExactUndoInReverseOrder()
    {
        string ini = Path.Combine(folder, "desktop.ini");
        byte[] before = Encoding.UTF8.GetBytes("; keep me\n[.ShellClassInfo]\nIconFile=über.ico\nIconIndex=13\nLocalizedResourceName=Git\n[ViewState]\nMode=4\n");
        File.WriteAllBytes(ini, before);
        File.SetAttributes(ini, FileAttributes.Hidden);
        var original = File.GetAttributes(folder);
        var e = engine.Apply(new(folder, "A", icon));
        var f = engine.Apply(new(folder, "B", icon));
        Assert.Throws<IOException>(() => engine.Undo(e.Id));
        engine.Undo(f.Id);
        Assert.Equal(e.After, File.ReadAllBytes(ini));
        engine.Undo(e.Id);
        Assert.Equal(before, File.ReadAllBytes(ini));
        Assert.Equal(FileAttributes.Hidden, File.GetAttributes(ini));
        Assert.Equal(original, File.GetAttributes(folder));
        Assert.Single(Directory.GetFiles(folder));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ExternalChangesBlockUndo(bool changeIni)
    {
        var e = engine.Apply(new(folder, "A", icon));
        string path = Path.Combine(folder, changeIni ? "desktop.ini" : e.IconName);
        using (var stream = new FileStream(path, FileMode.Append)) stream.WriteByte(80);
        var content = File.ReadAllBytes(path);
        Assert.Throws<IOException>(() => engine.Undo(e.Id));
        Assert.Equal(content, File.ReadAllBytes(path));
        Assert.Equal(Phase.Applied, engine.History.List().Single().State);
        using (var stream = new FileStream(path, FileMode.Open, FileAccess.Write)) stream.SetLength(content.Length - 1);
        engine.Undo(e.Id);
    }

    [Fact]
    public void InterruptedAfterIni()
    {
        var e = engine.Apply(new(folder, "A", icon));
        File.WriteAllBytes(Path.Combine(engine.History.Root, $"{e.Id:N}.json"), JsonSerializer.SerializeToUtf8Bytes(e with { State = Phase.Pending }));
        var reopened = new Engine(new Journal(engine.History.Root));
        reopened.Undo(e.Id);
        Assert.Empty(Directory.GetFiles(folder));
        Assert.Equal(Phase.Restored, reopened.History.List().Single().State);
    }

    [Fact]
    public void JunctionCannotEscapeRoot()
    {
        var link = Path.Combine(root, "link");
        var p = new System.Diagnostics.ProcessStartInfo("cmd.exe") { UseShellExecute = false, CreateNoWindow = true };
        p.ArgumentList.Add("/d"); p.ArgumentList.Add("/c"); p.ArgumentList.Add("mklink"); p.ArgumentList.Add("/J"); p.ArgumentList.Add(link); p.ArgumentList.Add(folder);
        using var proc = System.Diagnostics.Process.Start(p)!;
        proc.WaitForExit();
        Assert.Equal(0, proc.ExitCode);
        try
        {
            Directory.CreateDirectory(Path.Combine(folder, "child"));
            Assert.Throws<IOException>(() => engine.Apply(new(Path.Combine(link, "child"), "A", icon)));
            Assert.NotNull(engine.Plan([link], true, TestContext.Current.CancellationToken).Single().Error);
            Assert.Empty(Directory.GetFiles(folder, "*", SearchOption.AllDirectories));
        }
        finally { Directory.Delete(link); }
    }

    [Fact]
    public void LongPaths()
    {
        var target = folder;
        for (int i = 0; i < 5; i++) target = Path.Combine(target, new string('é', 62));
        Directory.CreateDirectory(target);
        var e = engine.Apply(new(target, "A", icon));
        Assert.True(File.Exists(Path.Combine(target, e.IconName)));
        engine.Undo(e.Id);
        Assert.Empty(Directory.GetFiles(target));
    }

    [Fact]
    public void ShellIconReflectsApplyAndUndoImmediately() => Sta(() =>
    {
        var before = Painter.Png(ShellIcon.Read(folder));
        var e = engine.Apply(new(folder, "A", icon));
        var applied = Painter.Png(ShellIcon.Read(folder));
        Assert.False(applied.SequenceEqual(before));
        engine.Undo(e.Id);
        Assert.True(Painter.Png(ShellIcon.Read(folder)).SequenceEqual(before));
        return true;
    });

    [Fact]
    public void MalformedAndReadOnlyLeaveNoTraces()
    {
        var ini = Path.Combine(folder, "desktop.ini");
        File.WriteAllBytes(ini, [255, 254, 1]);
        Assert.Throws<InvalidDataException>(() => engine.Apply(new(folder, "A", icon)));
        File.WriteAllBytes(ini, [65]);
        File.SetAttributes(ini, FileAttributes.ReadOnly);
        try { Assert.Throws<UnauthorizedAccessException>(() => engine.Apply(new(folder, "A", icon))); }
        finally { File.SetAttributes(ini, FileAttributes.Normal); }
        Assert.Single(Directory.GetFiles(folder));
        Assert.Empty(engine.History.List());
        Assert.Throws<InvalidDataException>(() => engine.Apply(new(folder, "A", [1, 2])));
    }

    [Fact]
    public async Task RecursiveBatchAndCancelledBatch()
    {
        var child = Directory.CreateDirectory(Path.Combine(folder, "test")).FullName;
        var list = engine.Plan([folder, child], true, TestContext.Current.CancellationToken);
        Assert.Equal(2, list.Count);
        Job[] jobs = [new(folder, "A", icon), new(Path.Combine(folder, "missing"), "B", icon), new(child, "C", icon)];
        var results = await engine.ApplyAsync(jobs, null, CancellationToken.None);
        Assert.Equal(2, results.Count(r => r.Error == null));
        Assert.NotNull(results[1].Error);
        Assert.Equal(results[0].Record!.Batch, results[2].Record!.Batch);
        foreach (var e in engine.History.List()) engine.Undo(e.Id);
        using var src = new CancellationTokenSource();
        var stopped = await engine.ApplyAsync(jobs, new Cancel(src), src.Token);
        Assert.Single(stopped);
        engine.Undo(stopped[0].Record!.Id);
        Assert.Empty(Directory.GetFiles(folder, "*", SearchOption.AllDirectories));
    }
    private sealed class Cancel(CancellationTokenSource src) : IProgress<ProgressInfo>
    {
        public void Report(ProgressInfo info) => src.Cancel();
    }

    [Fact]
    public void InvalidPathsRejected()
    {
        foreach (string target in new[] { Path.GetPathRoot(root)!, @"\\server\share", @"..\bad", folder + ":stream", engine.History.Root, Environment.SystemDirectory })
            Assert.NotNull(engine.Plan([target], false, TestContext.Current.CancellationToken).Single().Error);
    }

    [Fact]
    public void WriteLockedIniIsLeftAlone()
    {
        string path = Path.Combine(folder, "desktop.ini");
        File.WriteAllText(path, "[.ShellClassInfo]\r\nIconResource=keep.ico,0");
        var before = File.ReadAllBytes(path);
        Assert.True(engine.Plan([folder], false, TestContext.Current.CancellationToken).Single().HasIcon);
        using (var blocker = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.NotNull(engine.Plan([folder], false, TestContext.Current.CancellationToken).Single().Error);
            Assert.Throws<System.ComponentModel.Win32Exception>(() => engine.Apply(new Job(folder, "A", icon)));
        }
        Assert.Equal(before, File.ReadAllBytes(path));
        Assert.Single(Directory.GetFiles(folder));
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    static extern bool CreateHardLinkW(string link, string target, nint reserved);

    [Fact]
    public void HardLinkedMetadataIsRejected()
    {
        string path = Path.Combine(folder, "desktop.ini");
        string outside = Path.Combine(root, "other.ini");
        File.WriteAllText(outside, "[Other]\r\nIconFile=alone.ico");
        Assert.False(DesktopIni.HasIcon(File.ReadAllBytes(outside)));
        Assert.True(CreateHardLinkW(path, outside, 0));
        Assert.Throws<InvalidDataException>(() => engine.Apply(new Job(folder, "A", icon)));
        Assert.Equal("[Other]\r\nIconFile=alone.ico", File.ReadAllText(outside));
        Assert.Empty(engine.History.List());
    }

    [Fact]
    public void PortableMarkerSwitchesDefaultDataRoot()
    {
        var appDir = Directory.CreateDirectory(Path.Combine(root, "portable-app")).FullName;
        var localApp = Path.Combine(root, "local-app");
        Assert.False(Journal.IsPortableDirectory(appDir));
        Assert.Equal(Path.Combine(localApp, "Cromaleta"), Journal.ResolveDefaultRoot(appDir, localApp));
        File.WriteAllText(Path.Combine(appDir, Journal.PortableMarker), "");
        Assert.True(Journal.IsPortableDirectory(appDir));
        var resolved = Journal.ResolveDefaultRoot(appDir, localApp);
        Assert.Equal(Path.Combine(appDir, "data"), resolved);
        var portableJournal = new Journal(resolved);
        Assert.True(Directory.Exists(portableJournal.Root));
    }

    [Fact]
    public void JournalCacheTracksUpdatesAndTampering()
    {
        var e = engine.Apply(new(folder, "A", icon));
        Assert.Equal(Phase.Applied, engine.History.List().Single().State);
        Assert.Equal(Phase.Applied, engine.History.List().Single().State);
        string record = Path.Combine(engine.History.Root, $"{e.Id:N}.json");
        File.WriteAllBytes(record, JsonSerializer.SerializeToUtf8Bytes(e with { After = [0xFF, 0xFE, 65, 0] }));
        Assert.Empty(engine.History.List());
        File.WriteAllBytes(record, JsonSerializer.SerializeToUtf8Bytes(e));
        Assert.Equal(Phase.Applied, engine.History.List().Single().State);
        engine.Undo(e.Id);
        Assert.Equal(Phase.Restored, engine.History.List().Single().State);
        File.Delete(record);
        Assert.Empty(engine.History.List());
    }

    [Fact]
    public void FramesAndCatalog() => Sta(() =>
    {
        Assert.True(Catalog.All.Count >= 60);
        var hashes = Catalog.All.Select(d => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Painter.Png(Painter.Draw(d.Validate(), 96))))).ToHashSet();
        Assert.Equal(Catalog.All.Count, hashes.Count);
        using var s = new MemoryStream(icon);
        var frames = new IconBitmapDecoder(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames;
        Assert.Equal(Painter.Sizes.ToArray(), frames.Select(f => f.PixelWidth).Order().ToArray());
        return true;
    });

    [Theory]
    [InlineData("<script/>")]
    [InlineData("<path d='M1,1L2,2' onload='x'/>")]
    [InlineData("<image href='file:///x'/>")]
    [InlineData("<rect fill='url(http://example.invalid/x)'/>")]
    public void ActiveSvgRejected(string part)
    {
        var path = Path.Combine(root, "test.svg");
        File.WriteAllText(path, $"<svg>{part}</svg>");
        Assert.Throws<InvalidDataException>(() => SafeImage.Import(path));
    }
}

