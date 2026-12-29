using System.Diagnostics;
using System.Net;
using System.Security.Cryptography;
using System.Xml.Linq;
using Studio.App.Platform;
using Studio.Art;
using Studio.Updates;

namespace Studio.BeyondTests;

public sealed class DesktopTests : IDisposable
{
    readonly string root = Directory.CreateTempSubdirectory("Cromaleta-tests-").FullName;
    public void Dispose() => Directory.Delete(root, true);

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void MenuEntriesComeAndGoWithoutTouchingOthers(bool mac, bool native)
    {
        // Apostrophes, spaces and a dollar must reach the program untouched.
        string program = Path.Combine(root, "it's $HOME \"app\"", "Cromaleta");
        if (OperatingSystem.IsWindows()) program = Path.Combine(root, "it's $HOME app", "Cromaleta");
        var data = Path.Combine(root, "data");
        var menu = new FileManagerMenu(root, data, program, mac, native);
        Assert.False(menu.Enabled);
        menu.Remove();
        var items = menu.Items("Cromaleta · Quick Paint", "New folder with Cromaleta");
        menu.Install("Cromaleta · Quick Paint", "New folder with Cromaleta");
        Assert.True(menu.Enabled);
        Assert.All(items, i => Assert.True(File.Exists(i.Path), i.Path));
        // Another language replaces the previous labels.
        menu.Install("Cromaleta · Pintura", "Carpeta nueva");
        Assert.False(File.Exists(items[^1].Path) && items[^1].Path.Contains("New folder"));
        Assert.False(new FileManagerMenu(root, data, "/other/Cromaleta", mac, native).Enabled);
        menu.Remove();
        Assert.False(menu.Enabled);
        Assert.Empty(Directory.GetFiles(root, "*", SearchOption.AllDirectories));

        Directory.CreateDirectory(Path.GetDirectoryName(items[0].Path)!);
        File.WriteAllText(items[0].Path, "someone else's");
        Assert.Throws<MenuConflictException>(() => menu.Install("Cromaleta · Quick Paint", "New folder with Cromaleta"));
        menu.Remove();
        Assert.Equal("someone else's", File.ReadAllText(items[0].Path));
        if (mac) foreach (var item in items) XDocument.Parse(item.Text[item.Text.IndexOf("<plist", StringComparison.Ordinal)..]);
    }

    [Fact]
    public void ScriptsPassTheFolderAsOneArgument()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Shell scripts");
        var program = Path.Combine(Directory.CreateDirectory(Path.Combine(root, "it's $HOME `x` \"app\"")).FullName, "Cromaleta");
        File.WriteAllText(program, "#!/bin/sh\nfor a in \"$@\"; do printf '%s\\n' \"$a\"; done\n");
        File.SetUnixFileMode(program, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        var menu = new FileManagerMenu(root, Path.Combine(root, "data"), program, false);
        menu.Install("Quick", "New");
        string odd = Directory.CreateDirectory(Path.Combine(root, "a 'b' $c; rm")).FullName;
        string Run(string name, params string[] arguments)
        {
            var start = new ProcessStartInfo(Path.Combine(root, "data", "nautilus", "scripts", name), arguments) { RedirectStandardOutput = true, WorkingDirectory = odd };
            using var p = Process.Start(start)!;
            return p.StandardOutput.ReadToEnd();
        }
        Assert.Equal(odd + "\n", Run("Cromaleta", odd));
        Assert.Equal($"{odd}/x y\n{odd}/z\n", Run("Cromaleta", "x y", "z"));
        Assert.Equal("--quick\n" + odd + "\n", Run("Quick", odd));
        Assert.Equal("--new\n" + odd + "\n", Run("New"));
    }

    [Fact]
    public void AWindowsProgramGivesItsIcon()
    {
        // The apphost of this repository's own Windows icon, wrapped by hand in the smallest valid resource tree.
        var file = Path.Combine(root, "game.exe");
        File.WriteAllBytes(file, Executable(Painter.Ico(Catalog.All[3])));
        var icon = ShellIcon.ReadHighRes(file);
        Assert.Equal(256, icon.PixelWidth);
        foreach (int cut in new[] { 10, 200, 700, 1200 }) { File.WriteAllBytes(file, Executable(Painter.Ico(Catalog.All[3]))[..cut]); Assert.ThrowsAny<Exception>(() => ShellIcon.ReadHighRes(file)); }
        var random = new Random(7);
        var noise = Executable(Painter.Ico(Catalog.All[3]));
        for (int i = 0; i < 300; i++)
        {
            var broken = (byte[])noise.Clone();
            for (int k = 0; k < 6; k++) broken[random.Next(1400)] = (byte)random.Next(256);
            File.WriteAllBytes(file, broken);
            // A damaged program is an ordinary "no cover", never a crash of another kind.
            try { ShellIcon.ReadHighRes(file); } catch (Exception ex) when (ex is IOException or InvalidDataException or FormatException) { }
        }
    }
    static byte[] Executable(byte[] ico)
    {
        int count = ico[4];
        using var stream = new MemoryStream(); using var w = new BinaryWriter(stream);
        const int Raw = 512, Address = 0x1000;
        w.Write((ushort)0x5A4D); stream.Position = 60; w.Write(64);
        w.Write(0x4550); w.Write((ushort)0x8664); w.Write((ushort)1); w.Write(new byte[12]); w.Write((ushort)240); w.Write((ushort)0);
        long optional = stream.Position; w.Write((ushort)0x20B);
        stream.Position = optional + 112 + 16; w.Write(Address); w.Write(4096);
        stream.Position = optional + 240; w.Write(".rsrc\0\0\0"u8); w.Write(1 << 20); w.Write(Address); w.Write(1 << 20); w.Write(Raw); w.Write(new byte[16]);
        stream.Position = Raw;
        void Head(int n) { w.Write(new byte[12]); w.Write((ushort)0); w.Write((ushort)n); }
        const uint Folder = 0x80000000;
        int types = 0, icons = 32, groups = icons + 16 + 8 * count, languages = groups + 24, leaves = languages + 24 * (count + 1), data = leaves + 16 * (count + 1);
        Head(2); w.Write(3); w.Write(Folder | (uint)icons); w.Write(14); w.Write(Folder | (uint)groups);
        Head(count); for (int i = 0; i < count; i++) { w.Write(i + 1); w.Write(Folder | (uint)(languages + 24 * i)); }
        Head(1); w.Write(1); w.Write(Folder | (uint)(languages + 24 * count));
        for (int i = 0; i <= count; i++) { Head(1); w.Write(1033); w.Write(leaves + 16 * i); }
        int at = data; var bodies = new List<byte[]>();
        for (int i = 0; i < count; i++) { int size = BitConverter.ToInt32(ico, 6 + 16 * i + 8), from = BitConverter.ToInt32(ico, 6 + 16 * i + 12); bodies.Add(ico[from..(from + size)]); }
        using var group = new MemoryStream(); group.Write(ico, 0, 6);
        for (int i = 0; i < count; i++) { group.Write(ico, 6 + 16 * i, 12); group.Write(BitConverter.GetBytes((ushort)(i + 1))); }
        bodies.Add(group.ToArray());
        foreach (var body in bodies) { w.Write(Address + at); w.Write(body.Length); w.Write(0L); at += body.Length; }
        foreach (var body in bodies) w.Write(body);
        return stream.ToArray();
    }

    sealed class Server(byte[] package, byte[] sums, byte[] signature) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(Path.GetFileName(request.RequestUri!.AbsolutePath) switch
                {
                    "SHA256SUMS.txt" => sums,
                    "SHA256SUMS.txt.sig" => signature,
                    _ => package
                })
            });
    }

    [Fact]
    public async Task AnAppImageIsReplacedOnlyAfterEveryCheck()
    {
        var token = TestContext.Current.CancellationToken;
        var image = Path.Combine(root, "Cromaleta.AppImage");
        byte[] old = "old program"u8.ToArray(), next = "new program"u8.ToArray();
        File.WriteAllBytes(image, old);
        var tag = "v99.0.0";
        var url = $"https://github.com/sleepyyhctrr/cromaleta/releases/download/{tag}/{UpdateChecker.Name(tag)}";
        ReleaseInfo Release(byte[] body) => new(tag, "", true, new(url, body.Length, Convert.ToHexString(SHA256.HashData(body))));
        int probe = 1; string? started = null;
        byte[] sums = System.Text.Encoding.UTF8.GetBytes($"{Convert.ToHexString(SHA256.HashData(next))}  {UpdateChecker.Name(tag)}\n");
        using var signer = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        using var client = new HttpClient(new Server(next, sums, signer.SignData(sums, HashAlgorithmName.SHA256)));
        var store = new AppImageStore(image, Path.Combine(root, "state"), new UpdateChecker(client) { SigningKey = signer.ExportSubjectPublicKeyInfoPem() })
        { Probe = (_, _) => Task.FromResult(probe), Restart = path => started = path };

        await Assert.ThrowsAsync<InvalidDataException>(() => store.Install(Release("other bytes"u8.ToArray()), null, token));
        await Assert.ThrowsAsync<InvalidDataException>(() => store.Install(Release(next), null, token));   // does not start
        Assert.Equal(old, File.ReadAllBytes(image));
        Assert.Single(Directory.GetFiles(root), f => !f.EndsWith(".lock", StringComparison.Ordinal));
        Assert.Null(store.PreviousVersion());

        probe = 0;
        await store.Install(Release(next), null, token);
        Assert.Equal((image, true), (started, File.ReadAllBytes(image).AsSpan().SequenceEqual(next)));
        Assert.Equal(UpdateChecker.CurrentVersion, store.PreviousVersion());
        await store.Rollback(token);
        Assert.Equal(old, File.ReadAllBytes(image));
        await store.Rollback(token);
        Assert.Equal(next, File.ReadAllBytes(image));
        File.WriteAllText(image + ".previous", "tampered");
        await Assert.ThrowsAsync<InvalidDataException>(() => store.Rollback(token));
        Assert.Equal(next, File.ReadAllBytes(image));
    }

    [Fact]
    public void NoTextSendsLinuxUsersToWindows()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Adapted texts");
        Assert.DoesNotContain("Windows", NativeText.Adapt("Volver al icono de Windows"));
        Assert.Equal("Windows 11", NativeText.Adapt("Windows 11"));
    }

    [Fact]
    public void ANewAccountKeepsItsHistoryInTheDataFolder()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "XDG folders");
        // A home without ~/.local/share, as on the first day of an account.
        var home = Directory.CreateDirectory(Path.Combine(root, "home")).FullName;
        var start = new ProcessStartInfo("dotnet", [Path.Combine(AppContext.BaseDirectory, "cromactl.dll"), "history"]) { WorkingDirectory = home, RedirectStandardError = true };
        start.Environment["HOME"] = home; start.Environment.Remove("XDG_DATA_HOME");
        using var process = Process.Start(start)!;
        process.WaitForExit();
        Assert.Equal((0, ""), (process.ExitCode, process.StandardError.ReadToEnd()));
        Assert.True(Directory.Exists(Path.Combine(home, ".local", "share", "Cromaleta")));
        Assert.Equal([".local"], Directory.GetFileSystemEntries(home).Select(Path.GetFileName));
    }

    [Fact]
    public void ThumbnailNamesAreThoseOfTheDesktop() =>
        Assert.Equal("file:///home/me/A%20b/%C3%91%20(1)%20%5Bx%5D%20'q'%23", Studio.Core.Unix.Thumbnails.Address("/home/me/A b/Ñ (1) [x] 'q'#"));
}
