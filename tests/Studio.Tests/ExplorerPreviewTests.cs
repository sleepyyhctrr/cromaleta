using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Studio.Art;
using Xunit;

namespace Studio.Core.Tests;

[Collection("Shell")]
public sealed class ExplorerPreviewTests : IDisposable
{
    private readonly string root = Directory.CreateTempSubdirectory("Cromaleta-preview-").FullName;
    private readonly Engine engine;

    public ExplorerPreviewTests()
    {
        engine = new Engine(new Journal(Path.Combine(root, "journal")));
    }

    public void Dispose()
    {
        foreach (var entry in Directory.EnumerateFileSystemEntries(root, "*", SearchOption.AllDirectories))
        {
            try { File.SetAttributes(entry, FileAttributes.Normal); } catch { }
        }
        try { File.SetAttributes(root, FileAttributes.Normal); } catch { }
        Directory.Delete(root, true);
        GC.SuppressFinalize(this);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Size { public int Width, Height; }

    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItemImageFactory
    {
        [PreserveSig] int GetImage(Size size, int flags, out nint bitmap);
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHCreateItemFromParsingName(string path, nint bindContext, ref Guid iid,
        [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory? factory);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(nint handle);

    private const int IconOnly = 0x4;

    // Same Shell request Explorer makes for a folder tile: flags 0 allows the cached content preview,
    // IconOnly asks for the folder icon alone. Returns BGRA pixels at 102 px.
    private static byte[] ReadFolderImage(string folder, int flags)
    {
        var iid = typeof(IShellItemImageFactory).GUID;
        Assert.Equal(0, SHCreateItemFromParsingName(folder, 0, ref iid, out var factory));
        Assert.NotNull(factory);
        try
        {
            Assert.Equal(0, factory!.GetImage(new Size { Width = 102, Height = 102 }, flags, out nint bitmap));
            Assert.NotEqual(0, bitmap);
            try
            {
                var source = Imaging.CreateBitmapSourceFromHBitmap(bitmap, 0, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                source.Freeze();
                var bgra = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
                bgra.Freeze();
                var pixels = new byte[bgra.PixelWidth * bgra.PixelHeight * 4];
                bgra.CopyPixels(pixels, bgra.PixelWidth * 4, 0);
                return pixels;
            }
            finally { DeleteObject(bitmap); }
        }
        finally { Marshal.ReleaseComObject(factory!); }
    }

    [Fact]
    public void ResetRestoresTheContentPreviewOnTheFirstRequest() => EngineTests.Sta(() =>
    {
        var folder = Directory.CreateDirectory(Path.Combine(root, "Photos")).FullName;
        WritePhotos(folder);
        var standardDate = Directory.GetLastWriteTimeUtc(folder);
        byte[] preview = ReadFolderImage(folder, 0);
        Assert.SkipUnless(!preview.AsSpan().SequenceEqual(ReadFolderImage(folder, IconOnly)),
            "This Windows session did not generate a distinct folder content preview.");
        var applied = engine.Apply(new Job(folder, "A", Painter.Ico(Catalog.All[0])));
        Assert.False(ReadFolderImage(folder, 0).AsSpan().SequenceEqual(preview));

        var reset = engine.Reset(folder);

        Assert.Equal(standardDate, Directory.GetLastWriteTimeUtc(folder));
        Assert.True(preview.AsSpan().SequenceEqual(ReadFolderImage(folder, 0)),
            "The Shell returned the standard folder icon instead of the content preview after Reset.");
        Assert.False(File.Exists(Path.Combine(folder, "desktop.ini")));
        engine.Undo(reset.Id);
        Assert.Equal(applied.After, File.ReadAllBytes(Path.Combine(folder, "desktop.ini")));
        return true;
    });

    private static void WritePhotos(string folder)
    {
        byte[] first = Painter.Png(Painter.Draw(Catalog.All[0].Validate(), 256));
        byte[] second = Painter.Png(Painter.Draw(Catalog.All[1].Validate(), 256));
        File.WriteAllBytes(Path.Combine(folder, "photo-one.png"), first);
        File.WriteAllBytes(Path.Combine(folder, "photo-two.png"), second);
    }

    [Fact]
    public void ApplyReplacesCachedContentPreviewInThumbnailRequests() => EngineTests.Sta(() =>
    {
        var folder = Directory.CreateDirectory(Path.Combine(root, "Videos")).FullName;
        // The original desktop.ini yaoiyiXu reported: only a Videos [ViewState] with empty Mode/Vid.
        byte[] originalIni = [0xFF, 0xFE, .. Encoding.Unicode.GetBytes("[ViewState]\r\nMode=\r\nVid=\r\nFolderType=Videos\r\n")];
        File.WriteAllBytes(Path.Combine(folder, "desktop.ini"), originalIni);
        File.SetAttributes(Path.Combine(folder, "desktop.ini"), FileAttributes.Hidden | FileAttributes.System);
        File.SetAttributes(folder, File.GetAttributes(folder) | FileAttributes.ReadOnly);

        // Two image files make Explorer generate and cache a folder content preview, as it did with videos.
        WritePhotos(folder);
        byte[] beforeThumbnail = ReadFolderImage(folder, 0);
        byte[] beforeIcon = ReadFolderImage(folder, IconOnly);
        // GitHub Actions' non-interactive runner has no desktop Shell preview provider, so both
        // requests return the plain folder icon and there is no cached preview to replace. Keep the
        // regression test active wherever the Shell can actually show a folder content preview.
        Assert.SkipUnless(!beforeIcon.AsSpan().SequenceEqual(beforeThumbnail),
            "This Windows session did not generate a distinct folder content preview, so the cached-preview path cannot be exercised.");

        var originalFolderAttributes = File.GetAttributes(folder);
        byte[] icon = Painter.Ico(Catalog.All[0]);
        var applied = engine.Apply(new Job(folder, "A", icon));

        // Explorer must switch both requests to the applied icon instead of keeping the cached preview.
        byte[] thumbnail = [], iconOnly = [];
        for (int attempt = 0; attempt < 40; attempt++)
        {
            thumbnail = ReadFolderImage(folder, 0);
            iconOnly = ReadFolderImage(folder, IconOnly);
            if (thumbnail.AsSpan().SequenceEqual(iconOnly) && !thumbnail.AsSpan().SequenceEqual(beforeThumbnail) &&
                !thumbnail.AsSpan().SequenceEqual(beforeIcon))
                break;
            Thread.Sleep(100);
        }
        Assert.NotEqual(Convert.ToHexString(beforeThumbnail), Convert.ToHexString(thumbnail));
        Assert.Equal(Convert.ToHexString(iconOnly), Convert.ToHexString(thumbnail));

        // The Shell refresh must leave the exact applied desktop.ini and folder attributes in place.
        Assert.Equal(applied.After, File.ReadAllBytes(Path.Combine(folder, "desktop.ini")));
        Assert.Equal(originalFolderAttributes, File.GetAttributes(folder));
        Assert.Equal(originalFolderAttributes & ~FileAttributes.ReadOnly, File.GetAttributes(folder) & ~FileAttributes.ReadOnly);

        engine.Undo(applied.Id);
        Assert.Equal(originalIni, File.ReadAllBytes(Path.Combine(folder, "desktop.ini")));
        Assert.Equal(originalFolderAttributes & ~FileAttributes.ReadOnly, File.GetAttributes(folder) & ~FileAttributes.ReadOnly);
        return true;
    });
}
