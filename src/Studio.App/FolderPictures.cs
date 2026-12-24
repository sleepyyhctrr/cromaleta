using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Studio.App.Platform;
using Studio.Art;

namespace Studio.App;

/// <summary>How folders look now, asked to Windows, and how they will look. What is not at hand is made on other threads, and it is told when
/// it comes. It belongs to the thread of the window.</summary>
/// <param name="plain">A folder that nobody dresses, which has the icon of any of them.</param>
internal sealed class FolderPictures(Dispatcher home, string plain, Action<Exception> log)
{
    // With thousands of folders, all of them different, only the last ones that were looked at are kept.
    internal const int Kept = 1024;
    readonly Dictionary<string, (BitmapSource? Picture, int Age, long Used)> now = new(StringComparer.OrdinalIgnoreCase);
    readonly HashSet<string> asked = new(StringComparer.OrdinalIgnoreCase);
    readonly Stack<string> wanted = new();
    // The painter keeps the last ones that it has drawn, and the page those that are seen. Nobody else has to.
    readonly Dictionary<Design, WeakReference<BitmapSource>?> made = new(ReferenceEqualityComparer.Instance);
    readonly HashSet<Design> drawing = new(ReferenceEqualityComparer.Instance);
    // Most folders look the same, and one picture serves them all. Only the thread that reads uses it.
    readonly Dictionary<string, WeakReference<BitmapSource>> alike = [];
    int age, side = 256;
    long uses;
    bool reading, told;

    /// <summary>The side of the pictures in points. With many folders they are seen small, and small ones take a quarter of the memory.</summary>
    internal int Side
    {
        get => side;
        // The ones of the other size serve until the new ones come.
        set { if (side != value) { side = value; age++; made.Clear(); } }
    }
    internal bool Has(string folder) => now.ContainsKey(folder);
    /// <summary>How many folders have their picture at hand.</summary>
    internal int Known => now.Count;
    /// <summary>There are new pictures. However many there are, it is said once.</summary>
    internal event Action? Arrived;
    /// <summary>Nothing is on its way.</summary>
    internal bool Settled => !reading && drawing.Count == 0 && !told;

    /// <summary>The icon that Windows gives to a folder now or, while it is not known, that of any folder.</summary>
    internal BitmapSource? Now(string folder)
    {
        bool known = now.TryGetValue(folder, out var it);
        if (known) now[folder] = it with { Used = ++uses };
        if ((!known || it.Age != age) && asked.Add(folder))
        {
            wanted.Push(folder);
            if (!reading) { reading = true; _ = Read(); }
        }
        return it.Picture ?? (folder == plain ? null : Now(plain));
    }

    /// <summary>The icon of a folder that nobody has dressed.</summary>
    internal BitmapSource? Bare => Now(plain);

    /// <summary>A design as a folder, or nothing while it is being drawn.</summary>
    internal BitmapSource? Of(Design design)
    {
        if (made.TryGetValue(design, out var kept))
        {
            if (kept == null) return null;
            if (kept.TryGetTarget(out var ready)) return ready;
        }
        if (drawing.Add(design)) _ = Draw(design);
        return null;
    }

    /// <summary>What the folders look like now, snapshotted before anything is written to them.</summary>
    internal async Task<IReadOnlyDictionary<string, BitmapSource?>> Take(IEnumerable<string> folders)
    {
        var list = folders.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var result = new Dictionary<string, BitmapSource?>(StringComparer.OrdinalIgnoreCase);
        var missing = new List<string>();
        int of = age, side = Side;
        foreach (var folder in list)
        {
            if (now.TryGetValue(folder, out var it) && it.Age == of && it.Picture != null) result[folder] = it.Picture;
            else missing.Add(folder);
        }
        if (missing.Count > 0)
        {
            BitmapSource?[] found = [];
            try { found = await StaWork.Run(() => LookAll(missing, side)); }
            catch (Exception ex) { log(ex); }
            for (int i = 0; i < missing.Count; i++)
            {
                var pic = found.ElementAtOrDefault(i) ?? now.GetValueOrDefault(missing[i]).Picture;
                if (of == age) Keep(missing[i], pic);
                result[missing[i]] = pic;
            }
        }
        return result;
    }

    /// <summary>The folders may have changed. What is known serves until they are looked at again.</summary>
    internal void Forget() => age++;

    /// <summary>These folders left the shelf, so their pictures are dropped.</summary>
    internal void Drop(IEnumerable<string> folders)
    {
        foreach (var folder in folders) { now.Remove(folder); asked.Remove(folder); }
    }

    /// <summary>Nobody looks at them any more, and what they took goes back.</summary>
    internal void Clear() { age++; now.Clear(); made.Clear(); wanted.Clear(); asked.Clear(); lock (alike) alike.Clear(); }

    async Task Read()
    {
        while (wanted.Count > 0)
        {
            // The last ones to be asked for are the ones that are seen.
            var some = new List<string>();
            while (some.Count < 10 && wanted.TryPop(out string? one)) if (asked.Contains(one)) some.Add(one);
            if (some.Count == 0) break;
            int of = age, side = Side;
            BitmapSource?[] found = [];
            try { found = await StaWork.Run(() => LookAll(some, side)); }
            catch (Exception ex) { log(ex); }
            // They may have changed while they were being looked at. The ones that are still wanted are looked at again.
            if (of != age) { foreach (string one in some) if (asked.Contains(one)) wanted.Push(one); continue; }
            // One that cannot be read keeps what it had, and is not asked for again and again.
            for (int i = 0; i < some.Count; i++)
            {
                // One that has left the shelf meanwhile does not come back.
                if (asked.Remove(some[i])) Keep(some[i], found.ElementAtOrDefault(i) ?? now.GetValueOrDefault(some[i]).Picture);
            }
            Tell();
        }
        reading = false;
    }

    void Keep(string folder, BitmapSource? picture)
    {
        now[folder] = (picture, age, ++uses);
        if (now.Count <= Kept) return;
        foreach (string old in now.Where(p => p.Key != plain).OrderBy(p => p.Value.Used).Take(Kept / 4).Select(p => p.Key).ToArray()) now.Remove(old);
    }

    async Task Draw(Design design)
    {
        int of = age, side = Side;
        try
        {
            var drawn = await Task.Run(() => Painter.Draw(design, side));
            if (of == age && side == Side) made[design] = new(drawn);
        }
        catch (Exception ex) { log(ex); if (of == age && side == Side) made[design] = null; }
        drawing.Remove(design);
        // Also when it came too late: whoever waits for it has to ask again.
        Tell();
    }

    void Tell()
    {
        if (told) return;
        told = true;
        home.BeginInvoke(DispatcherPriority.Loaded, () => { told = false; Arrived?.Invoke(); });
    }

    BitmapSource?[] LookAll(IReadOnlyList<string> folders, int side)
    {
        try { return [.. folders.Select(folder => Look(folder, side))]; }
        // Making a picture gives its thread a dispatcher, whose window class would outlive the thread.
        finally { Dispatcher.FromThread(Thread.CurrentThread)?.InvokeShutdown(); }
    }

    BitmapSource? Look(string folder, int side)
    {
        try
        {
            var icon = Whole(ShellIcon.ReadHighRes(folder));
            if (icon.PixelWidth > side) icon = new TransformedBitmap(icon, new ScaleTransform((double)side / icon.PixelWidth, (double)side / icon.PixelHeight));
            var points = Points(icon, out int stride);
            string key = icon.PixelWidth + Convert.ToHexString(SHA256.HashData(points));
            lock (alike)
            {
                if (alike.TryGetValue(key, out var kept) && kept.TryGetTarget(out var same)) return same;
                var picture = BitmapSource.Create(icon.PixelWidth, icon.PixelHeight, 96, 96, PixelFormats.Pbgra32, null, points, stride);
                picture.Freeze();
                alike[key] = new(picture);
                return picture;
            }
        }
        catch (Exception ex) when (ex is Win32Exception or IOException or COMException or ArgumentException) { log(ex); return null; }
    }

    static byte[] Points(BitmapSource picture, out int stride)
    {
        var plainly = new FormatConvertedBitmap(picture, PixelFormats.Pbgra32, null, 0);
        stride = picture.PixelWidth * 4;
        var points = new byte[stride * picture.PixelHeight];
        plainly.CopyPixels(points, stride, 0);
        return points;
    }

    /// <summary>An icon that only has small pictures comes in a corner of a large one. It is taken out of there.</summary>
    internal static BitmapSource Whole(BitmapSource icon)
    {
        int wide = icon.PixelWidth, tall = icon.PixelHeight;
        if (wide < 128 || tall < 128) return icon;
        var points = Points(icon, out int stride);
        int left = wide, top = tall, right = 0, bottom = 0;
        for (int y = 0; y < tall; y++)
            for (int x = 0; x < wide; x++)
                if (points[y * stride + x * 4 + 3] > 8) (left, top, right, bottom) = (Math.Min(left, x), Math.Min(top, y), Math.Max(right, x), Math.Max(bottom, y));
        if (right == 0 || right >= wide / 2 || bottom >= tall / 2) return icon;
        // With the same air at both sides.
        int side = Math.Min(Math.Min(wide, tall), Math.Max(right + left, bottom + top) + 1);
        var part = new CroppedBitmap(icon, new Int32Rect(0, 0, side, side));
        part.Freeze();
        return part;
    }
}
