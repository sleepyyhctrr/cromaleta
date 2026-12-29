using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using Studio.Art;

namespace Studio.App;

/// <summary>How a picture goes on the folder: all over its front, rising above it or as one more sticker.</summary>
internal enum Worn { Front, Rising, Sticker }

/// <summary>A picture that its owner brought and what was found in it. It is the same one whichever way it is worn.</summary>
internal sealed class Snap
{
    // Designs only carry the bytes of a picture, also those of the history. Through them each one finds the rest again.
    static readonly ConditionalWeakTable<byte[], Snap> known = new();
    internal static Snap? Of(byte[] png) => known.TryGetValue(png, out var snap) ? snap : null;

    readonly Sticker whole;
    readonly Sticker? cut;
    internal byte[] Whole { get; }
    /// <summary>Without its background. Null when it does not come off.</summary>
    internal byte[]? Cut { get; }
    /// <summary>It came already without a background.</summary>
    internal bool Loose { get; }
    /// <summary>With its background and the edge of the stickers, so that it can rise as a print does. Null when it came without one.</summary>
    internal byte[]? Print { get; }
    /// <summary>The way that suits it best, which is the first one that is seen.</summary>
    internal Worn Best { get; }
    /// <summary>The two colours of a folder that goes with it.</summary>
    internal (string Color, string End) Tint { get; }
    /// <summary>The design that it was put on, without any picture in its place.</summary>
    internal Design? Before { get; set; }
    /// <summary>Its owner wants it without its background, where that is possible.</summary>
    internal bool Bare { get; set; }
    // Where it was left each time, so that looking at another way does not lose the framing.
    internal Dictionary<(Worn How, byte[] Png), (Placement At, Rect On)> Left { get; } = [];
    internal Placement? Stuck;

    internal Snap(byte[] png)
    {
        Whole = png;
        var made = PhotoCut.Remove(png);
        Loose = made.HadTransparency;
        if (made.Removed) Cut = made.Png;
        Bare = Cut != null;
        Best = Loose || Cut != null && made.Confidence >= .7 && OnePiece(Cut) ? Worn.Rising : Worn.Front;
        if (!Loose) Print = MainWindow.KeepPhoto(PhotoSticker.Draw(png, 512));
        Tint = PhotoFrame.Tint(Cut ?? Whole);
        whole = Photo.Cut(Whole, new());
        if (Cut != null) cut = Photo.Cut(Cut, new());
        foreach (var bytes in new[] { Whole, Cut, Print, whole.Picture, cut?.Picture })
            if (bytes != null) known.AddOrUpdate(bytes, this);
    }

    /// <summary>One that a design already had. The layers keep them in a square, with empty bands that would be gaps in the front.</summary>
    internal static Snap Found(byte[] png)
    {
        var (picture, kept) = (SafeImage.LoadPng(png), MainWindow.KeepPhoto(SafeImage.LoadPng(png)));
        var tight = SafeImage.LoadPng(kept);
        var snap = new Snap(tight.PixelWidth == picture.PixelWidth && tight.PixelHeight == picture.PixelHeight ? png : kept);
        known.AddOrUpdate(png, snap);
        return snap;
    }

    internal byte[] Risen => Bare && Cut != null ? Cut : Print ?? Whole;
    internal bool IsRisen(byte[] png) => Loose || png == Cut || png == Print;
    internal Sticker AsSticker(bool bare) => bare && cut != null ? cut : whole;
    internal bool IsBare(byte[] png) => png == Cut || cut != null && png == cut.Picture;

    /// <summary>What is left is a thing, and not the letters of a page or the crumbs of something else.</summary>
    static bool OnePiece(byte[] png)
    {
        const int side = 72;
        var picture = SafeImage.LoadPng(png);
        var small = new FormatConvertedBitmap(new TransformedBitmap(picture, new ScaleTransform((double)side / picture.PixelWidth, (double)side / picture.PixelHeight)), PixelFormats.Bgra32, null, 0);
        int wide = small.PixelWidth, tall = small.PixelHeight, all = 0, most = 0;
        var pixels = new byte[wide * tall * 4];
        small.CopyPixels(pixels, wide * 4, 0);
        var seen = new bool[wide * tall];
        var next = new Stack<int>();
        for (int i = 0; i < seen.Length; i++)
        {
            if (seen[i] || pixels[i * 4 + 3] < 128) continue;
            int piece = 0;
            seen[i] = true; next.Push(i);
            while (next.TryPop(out int at))
            {
                piece++;
                int x = at % wide;
                foreach (int to in new[] { x > 0 ? at - 1 : -1, x < wide - 1 ? at + 1 : -1, at - wide, at + wide })
                    if (to >= 0 && to < seen.Length && !seen[to] && pixels[to * 4 + 3] >= 128) { seen[to] = true; next.Push(to); }
            }
            all += piece;
            most = Math.Max(most, piece);
        }
        return most >= side * side / 20 && most >= all * .6;
    }
}

/// <summary>The tool «Photo»: a picture of its owner on the folder in one gesture, and the three ways of wearing it in sight.</summary>
internal partial class MainWindow
{
    string PhotoName => L("Foto", "Photo", "照片");
    string ChoosePhoto => L("Elegir foto", "Choose photo", "选择照片");
    string WornName(Worn how) => how switch
    {
        Worn.Front => L("Llenar", "Fill", "填满"), Worn.Rising => L("Asomar", "Pop out", "探出"), _ => L("Sticker", "Sticker", "贴纸")
    };
    static readonly string[] PhotoKinds = [".png", ".jpg", ".jpeg", ".heic", ".heif", ".avif", ".webp", ".bmp", ".svg", ".ico"];

    Action? refreshPhoto;
    Border? photoLanding;
    int photoTurn, sampleTurn;
    bool photoReading, photoGliding, samplesReady;
    string photoSaid = "";
    readonly BitmapSource?[] photoSamples = new BitmapSource?[3];
    Snap? sampled;
    byte[]? studying;
    /// <summary>The clipboard. The walkthroughs bring their own, and never touch the real one.</summary>
#if !AVALONIA
    internal Func<IDataObject?> Pasteboard { get; set; } = Clipboard.GetDataObject;
#endif
    internal bool PhotoReading => photoReading;
    internal bool PhotoResting => !photoReading && samplesReady;
    internal string PhotoTold { get; private set; } = "";
    internal Worn? PhotoWorn => Held(D)?.How;

    // ---- The picture in hand

    // -1 is the picture of the front. From there on, one of the stickers.
    int photoAt = -1;
    int PhotoIn(Design d) => (uint)photoAt < d.Stickers.Length && d.Stickers[photoAt].IsPhoto ? photoAt
        : d.Image != null ? -1 : Array.FindLastIndex(d.Stickers, s => s.IsPhoto);

    readonly record struct InHand(int At, byte[] Png, Snap? Snap, Worn? How)
    {
        internal bool Stuck => At >= 0;
        internal bool Bare => Snap?.IsBare(Png) == true;
    }

    InHand? Held(Design d)
    {
        int at = PhotoIn(d);
        if ((at >= 0 ? d.Stickers[at].Picture : d.Image) is not { } png) return null;
        var snap = Snap.Of(png);
        // A picture that was put from the layers with its background is worn in none of the three ways.
        return new(at, png, snap, at >= 0 ? Worn.Sticker : d.FullImage ? null : d.CoverArt ? Worn.Front
            : snap?.IsRisen(png) == true ? Worn.Rising : null);
    }

    // The sticker in hand goes on being the one in hand in the other tool.
    void HandPhoto(int tool)
    {
        if (tool == PhotoTool && studioTool == 1 && StickerIsPhoto) photoAt = ExtraIndex(D);
        if (tool == 1 && studioTool == PhotoTool && PhotoIn(D) is >= 0 and var at) stickerIndex = at;
        photoSaid = "";
    }

    /// <summary>The design without the picture in hand. Its colours stay.</summary>
    static Design Without(Design d, InHand held)
    {
        if (held.Stuck) return d with { Stickers = StickerStack.Remove(d.Stickers, held.At) };
        return Placed(d with { Image = null, CoverArt = false, FullImage = false }, held.Snap?.Before?.Positions[(int)Layer.Image] ?? new());
    }

    static Design Placed(Design d, Placement at)
    {
        if (d.Positions[(int)Layer.Image] == at) return d;
        var places = d.Positions.ToArray();
        places[(int)Layer.Image] = at;
        return d with { Positions = places };
    }

    /// <summary>Puts the picture on a design that does not have it. Nothing else of the design changes.</summary>
    static Design Wear(Design d, Snap snap, Worn how)
    {
        var front = Photo.Front(d);
        switch (how)
        {
            case Worn.Front:
                var over = Photo.Put(d, snap.Whole, PhotoFrameMode.Fill);
                if (snap.Left.TryGetValue((how, over.Image!), out var framed) && framed.On == front) return Placed(over, framed.At);
                // Who is in a tall picture is in its upper part, so that is the part that stays.
                var top = Photo.Slide(over, new(), 0, 999);
                return Placed(over, top with { Y = top.Y * .4 });
            case Worn.Rising:
                var above = Photo.Put(d, snap.Risen, PhotoFrameMode.PopOut);
                if (snap.Left.TryGetValue((how, above.Image!), out var raised) && raised.On == front) return Placed(above, raised.At);
                if (above.Image == snap.Print) return Placed(above, Printed(front, snap.Print!));
                // Something flat does not rise. In the middle it is a badge, and on the edge it looks fallen.
                var picture = SafeImage.LoadPng(above.Image!);
                bool flat = PhotoFrame.PopOut(front, picture.PixelWidth, picture.PixelHeight).Rect.Height < front.Height * .5;
                return flat ? Placed(above, above.Positions[(int)Layer.Image] with { Y = front.Y + front.Height / 2 - 151 }) : above;
            default:
                return d with { Stickers = [.. d.Stickers, snap.AsSticker(snap.Bare) with { Position = snap.Stuck ?? Room(d) }] };
        }
    }

    // A print does not stand on the edge as somebody would. It leans on the front, with part of it above, and leaves some of the folder to be seen.
    static Placement Printed(Rect front, byte[] png)
    {
        var picture = SafeImage.LoadPng(png);
        double scale = Math.Min(front.Height * 1.14 / picture.PixelHeight, front.Width * .82 / picture.PixelWidth);
        double wide = picture.PixelWidth * scale, tall = picture.PixelHeight * scale, top = Math.Max(8, front.Y - tall * .27);
        return new(front.X + front.Width / 2 - 128, top + tall / 2 - 151, Math.Max(wide, tall) / 126);
    }

    // The first one is what the folder is about. The next ones look for their place among the others.
    static Placement Room(Design d)
    {
        var used = d.Stickers.Select(s => s.Position).Append(d.Positions[0]).Where(p => p.Visible).ToArray();
        if (used.Length == 0 && d.Image == null) return new(0, 3, 1.2, -6);
        var (x, y) = new[] { (70, 46), (-70, 46), (70, -36), (-70, -36), (0, 46), (0, -36), (70, 5), (-70, 5) }
            .MaxBy(c => used.Length == 0 ? 0 : used.Min(p => Math.Pow(p.X - c.Item1, 2) + Math.Pow(p.Y - c.Item2, 2)));
        return new(x, y, .62, x < 0 ? 7 : -7);
    }

    void Remember(Design d, InHand held)
    {
        if (held.Snap is not { } snap) return;
        if (held.Stuck) snap.Stuck = d.Stickers[held.At].Position;
        else if (held.How is { } how) snap.Left[(how, held.Png)] = (d.Positions[(int)Layer.Image], Photo.Front(d));
    }

    /// <summary>On a front of another shape the picture goes on covering it whole, or resting where it rested.</summary>
    Design Refit(Design next)
    {
        if (next.Image == null || next.Image != D.Image || next.FullImage || next.CoverArt != D.CoverArt || Snap.Of(next.Image) == null) return next;
        Rect was = Photo.Front(D), now = Photo.Front(next);
        var p = next.Positions[(int)Layer.Image];
        if (was == now || p != D.Positions[(int)Layer.Image]) return next;
        if (!next.CoverArt) return Placed(next, p with
        {
            X = Math.Clamp(p.X + now.X + now.Width / 2 - was.X - was.Width / 2, -128, 128), Y = Math.Clamp(p.Y + now.Bottom - was.Bottom, -128, 128)
        });
        // One that was left with a gap on purpose, from the layers, stays as it is.
        var full = Photo.Slide(D, p, 0, 0);
        if (Math.Abs(full.X - p.X) + Math.Abs(full.Y - p.Y) + Math.Abs(full.Scale - p.Scale) + Math.Abs(p.Angle) > .01) return next;
        double grown = Covering(next) / Covering(D);
        return Placed(next, Photo.Slide(next, p with { X = p.X * grown, Y = p.Y * grown }, 0, 0));
    }

    // ---- The colours that go with it

    sealed record Given(Snap From, string Color, string End, string? Middle);
    // A colour that comes from a picture is a text of its own. The designs that inherit it, also those of the history, find through it what was there before.
    static readonly ConditionalWeakTable<string, Given> given = new();
    static Given? GivenTo(Design d) => given.TryGetValue(d.Color, out var g) && d.Middle == null && d.End == g.From.Tint.End ? g : null;

    static Design Match(Design d, Snap snap)
    {
        var before = GivenTo(d) is { } g ? g with { From = snap } : new Given(snap, d.Color, d.End, d.Middle);
        string own = new(snap.Tint.Color.AsSpan());
        given.Add(own, before);
        return d with { Color = own, End = snap.Tint.End, Middle = null };
    }

    static Design Unmatch(Design d)
    {
        if (GivenTo(d) is { } g) return d with { Color = g.Color, End = g.End, Middle = g.Middle };
        // A saved design does not say what colours it had. Those of its model are the nearest thing.
        var model = Catalog.All.FirstOrDefault(c => c.English == d.English) ?? Catalog.All.FirstOrDefault(c => c.Shape == d.Shape) ?? new Design();
        return d with { Color = model.Color, End = model.End, Middle = model.Middle };
    }

    static bool Matches(Design d, Snap snap) => GivenTo(d)?.From == snap || d.Middle == null && (d.Color, d.End) == snap.Tint;

    // ---- What is done with it

    string? Refused(Design d, InHand held, Worn how) => how == Worn.Sticker && !held.Stuck && d.Stickers.Length >= StickerStack.Limit ? Full
        : how != Worn.Sticker && held.Stuck && d.Image != null && d.IsPinned(Layer.Image) ? L("La otra foto está bloqueada.", "The other photo is locked.", "另一张照片已锁定。") : null;

    /// <summary>The picture in hand worn in another way. The one that was in its new place is not lost: it takes the place that this one leaves.</summary>
    static Design Turned(Design d, InHand held, Snap snap, Worn how)
    {
        var bare = Without(d, held);
        if (how == Worn.Sticker || !held.Stuck || d.Image is not { } png) return Wear(bare, snap, how);
        var other = Snap.Of(png) ?? Snap.Found(png);
        var left = d.Stickers.ToArray();
        left[held.At] = other.AsSticker(other.Bare) with { Position = left[held.At].Position };
        bare = Without(bare, new(-1, png, other, null));
        return Wear(bare with { Stickers = left }, snap, how);
    }
    string Full => L("Ya hay ocho stickers.", "There are already eight stickers.", "已经有八个贴纸了。");

    void ChooseWorn(Worn how)
    {
        if (Held(D) is not { Snap: { } snap } held || held.How == how) return;
        if (Refused(D, held, how) is { } why) { SayPhoto(why); return; }
        Remember(D, held);
        var next = Turned(D, held, snap, how);
        photoAt = how == Worn.Sticker ? next.Stickers.Length - 1 : -1;
        ShowPhoto(next, WornName(how), true);
    }

    void BarePhoto(bool bare)
    {
        if (Held(D) is not { Snap: { } snap } held || held.Bare == bare) return;
        Remember(D, held);
        snap.Bare = bare;
        // Without its background there is nothing to fill the front with, so it rises.
        if (held.How == Worn.Front) { ChooseWorn(Worn.Rising); return; }
        ShowPhoto(held.Stuck ? D with { Stickers = StickerStack.Replace(D.Stickers, held.At, D.Stickers[held.At] with { Picture = snap.AsSticker(bare).Picture }) }
            : Wear(Without(D, held), snap, Worn.Rising), bare ? L("Sin fondo", "Without background", "已去除背景") : L("Con fondo", "With background", "已恢复背景"));
    }

    void MatchPhoto(bool match)
    {
        if (Held(D) is not { Snap: { } snap } || Matches(D, snap) == match) return;
        ShowPhoto(match ? Match(D, snap) : Unmatch(D), match ? L("Color a juego", "Matching color", "匹配照片颜色") : L("Color anterior", "Previous color", "原来的颜色"));
    }

    void RemovePhoto()
    {
        if (Held(D) is not { } held) return;
        photoAt = -1;
        ShowPhoto(TakenOff(D, held), L("Foto quitada", "Photo removed", "已移除照片"));
    }

    static Design TakenOff(Design d, InHand held)
    {
        var bare = Without(d, held);
        if (GivenTo(d) is { } g && g.From == held.Snap) bare = Unmatch(bare);
        // With nothing else changed it is the very same design, and not one that looks like it.
        return held.Snap?.Before is { } before && Same(bare, before) ? before : bare;
    }

    static bool Same(Design a, Design b) => a with { Positions = b.Positions, Stickers = b.Stickers } == b &&
        a.Positions.AsSpan().SequenceEqual(b.Positions) && a.Stickers.AsSpan().SequenceEqual(b.Stickers);

    /// <summary>Another picture takes the place of the one in hand and goes as it went. The first one goes as it suits it best.</summary>
    Design Receive(Design d, Snap snap, bool another, out string said)
    {
        said = "";
        var held = Held(d);
        // What is locked stays as it is.
        if (held is { } kept && (kept.Stuck ? d.Stickers[kept.At].Locked : d.IsPinned(Layer.Image))) another = true;
        if (held != null && another)
        {
            if (d.Stickers.Length >= StickerStack.Limit) { said = Full; return d; }
            snap.Before = d;
            photoAt = d.Stickers.Length;
            return Wear(d, snap, Worn.Sticker);
        }
        // An empty folder dresses to match. One that already has something of its owner keeps its colours.
        bool match = d.Image == null && d.Stickers.Length == 0 && !d.Positions[0].Visible;
        Design next;
        if (held is { Stuck: true } at)
        {
            snap.Before = TakenOff(d, at);
            next = d with { Stickers = StickerStack.Replace(d.Stickers, at.At, d.Stickers[at.At] with { Picture = snap.AsSticker(true).Picture }) };
        }
        else
        {
            snap.Before = held is { } old ? TakenOff(d, old) : d;
            next = Wear(held is { } gone ? Without(d, gone) : d, snap, held?.How ?? snap.Best);
            photoAt = -1;
        }
        return match || GivenTo(d) is { } g && g.From == held?.Snap ? Match(next, snap) : next;
    }

    /// <summary>One step of the history for each thing that is done.</summary>
    void ShowPhoto(Design next, string told, bool rests = false, string said = "")
    {
        var before = canvasPreview?.Source as BitmapSource;
        photoSaid = said;
        if (next != D) Edit(next, false); else refreshPhoto?.Invoke();
        if (rests && before != null) RestPhoto(before);
        TellPhoto(said.Length > 0 ? said : told);
    }

    void SayPhoto(string said) { photoSaid = said; refreshPhoto?.Invoke(); TellPhoto(said); }

    // When all goes well nothing is written on the window. Who listens to it is told.
    void TellPhoto(string words)
    {
        PhotoTold = words;
#if AVALONIA
        if (words.Length > 0) Platform.Desktop.Announce(center, words);
#else
        (UIElementAutomationPeer.FromElement(this) ?? UIElementAutomationPeer.CreatePeerForElement(this))?
            .RaiseNotificationEvent(AutomationNotificationKind.ActionCompleted, AutomationNotificationProcessing.MostRecent, words, "Photo");
#endif
    }

    // ---- How it comes in

    // A folder can also be called «exports.png».
    static bool IsPhoto(string path) => PhotoKinds.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase) && !Directory.Exists(path);
    static bool HoldsPhoto(IDataObject data)
    {
        try
        {
            return data.GetDataPresent(DataFormats.FileDrop) ? data.GetData(DataFormats.FileDrop) is string[] paths && paths.Any(IsPhoto)
                : data.GetDataPresent("PNG") || data.GetDataPresent(DataFormats.Bitmap);
        }
        // What comes from another program can fail in its own ways.
        catch (Exception) { return false; }
    }

    /// <summary>What there is to read in something dropped or copied. Reading it comes later, and away from the window.</summary>
    static Func<byte[]>[] PhotosIn(IDataObject data)
    {
        if (data.GetDataPresent(DataFormats.FileDrop))
        {
            if (data.GetData(DataFormats.FileDrop) is not string[] { Length: > 0 } paths) return [];
            var photos = paths.Where(IsPhoto).ToArray();
            // A file of another kind is also tried, so that somebody says why it cannot be.
            if (photos.Length == 0 && paths.Length == 1 && File.Exists(paths[0])) photos = paths;
            return [.. photos.Take(StickerStack.Limit + 1).Select(file => (Func<byte[]>)(() => ReadPhoto(file)))];
        }
        // A copied picture comes in several forms. This one keeps what is transparent.
        if (data.GetData("PNG") is Stream stream)
        {
            var copy = new MemoryStream();
            stream.CopyTo(copy);
            return [() => ReadPhoto(copy)];
        }
        if (data.GetData(DataFormats.Bitmap) is not BitmapSource picture) return [];
        if (picture.CanFreeze) picture.Freeze(); else picture = (BitmapSource)picture.GetAsFrozen();
        return [() => KeepPhoto(picture)];
    }

    static byte[] ReadPhoto(string file)
    {
        string kind = Path.GetExtension(file).ToLowerInvariant();
        try { return kind is ".svg" or ".ico" ? KeepPhoto(SafeImage.LoadPng(SafeImage.Import(file))) : PhotoImport.Read(file); }
        // The kind is a good one: what is wrong is the file.
        catch (Exception ex) when (IsPhoto(file) && (ex is System.Xml.XmlException or NotSupportedException or FormatException || ex is InvalidDataException && ex.Message == "PNG, JPG, ICO, SVG")) { throw new InvalidDataException("Damaged photo", ex); }
    }

    static byte[] ReadPhoto(MemoryStream encoded)
    {
        try { return KeepPhoto(PhotoImport.Decode(encoded)); }
        catch (InvalidDataException ex) when (ex.Message == "PNG, JPG, ICO, SVG") { throw new InvalidDataException("Damaged photo", ex); }
    }

    /// <summary>A picture that does not come from a file, in the form that a design keeps: small and without empty margins.</summary>
    internal static byte[] KeepPhoto(BitmapSource source)
    {
        int wide = source.PixelWidth, tall = source.PixelHeight;
        if (wide > PhotoImport.MaxSide || tall > PhotoImport.MaxSide || (long)wide * tall > PhotoImport.MaxPixels) throw new InvalidDataException("Max. 20000 px / 120 MP");
        if (source.Format != PixelFormats.Bgra32 && source.Format != PixelFormats.Pbgra32) source = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
        // It is looked at in strips: a large one would take as much memory again, and the first strip is nearly always enough.
        int strip = Math.Min(tall, Math.Max(1, 262_144 / wide));
        var pixels = new byte[wide * strip * 4];
        bool any = false, painted = false;
        for (int y = 0; y < tall && !any; y += strip)
        {
            int rows = Math.Min(strip, tall - y);
            source.CopyPixels(new Int32Rect(0, y, wide, rows), pixels, wide * 4, 0);
            for (int i = 0; i < wide * rows * 4 && !any; i += 4) { any = pixels[i + 3] != 0; painted |= (pixels[i] | pixels[i + 1] | pixels[i + 2]) != 0; }
        }
        // Windows copies the screen with a transparency that nobody filled in. It is not a transparent picture.
        if (!any && painted)
        {
            pixels = new byte[wide * tall * 4];
            source.CopyPixels(pixels, wide * 4, 0);
            source = BitmapSource.Create(wide, tall, 96, 96, PixelFormats.Bgr32, null, pixels, wide * 4);
        }
        double fit = Math.Min(1, (double)PhotoImport.OutputMaxSide / Math.Max(wide, tall));
        int w = Math.Max(1, (int)Math.Round(wide * fit)), h = Math.Max(1, (int)Math.Round(tall * fit));
        var visual = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.HighQuality);
        using (var dc = visual.RenderOpen()) dc.DrawImage(source, new(0, 0, w, h));
        var small = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        small.Render(visual);
        var kept = new byte[w * h * 4];
        small.CopyPixels(kept, w * 4, 0);
        int left = w, top = h, right = -1, bottom = -1;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (kept[(y * w + x) * 4 + 3] != 0) { left = Math.Min(left, x); right = Math.Max(right, x); top = Math.Min(top, y); bottom = y; }
        if (right < 0) throw new InvalidDataException("Transparent image");
        return Painter.Png(right - left + 1 == w && bottom - top + 1 == h ? small : new CroppedBitmap(small, new(left, top, right - left + 1, bottom - top + 1)));
    }

    /// <summary>Takes what is dropped or copied when it is a picture.</summary>
    internal bool TakePhotos(IDataObject data, bool another = false)
    {
        try
        {
            // From another page, only a picture opens the studio.
            if (page != 3 && !HoldsPhoto(data)) return false;
            var pictures = PhotosIn(data);
            if (pictures.Length == 0) return false;
            _ = TakePhotos(pictures, another);
            // The folders that come with it are the ones it is for.
            if (data.GetDataPresent(DataFormats.FileDrop) && data.GetData(DataFormats.FileDrop) is string[] paths && paths.Where(Directory.Exists).ToArray() is { Length: > 0 } folders)
                AddFolders(folders, true);
        }
        catch (Exception ex)
        {
            vm.Engine.History.Log(ex);
            Alert(Lang.Friendly(ex), true);
        }
        return true;
    }

    internal async Task TakePhotos(Func<byte[]>[] pictures, bool another = false)
    {
        if (page != 3) { studioTool = PhotoTool; Navigate(3); }
        else SelectTool(PhotoTool);
        // Only the last one that was asked for arrives: an older one that takes longer never goes over it.
        int turn = ++photoTurn;
        // What was said of the one before is not about this one.
        toast.Visibility = Visibility.Collapsed;
        ReadingPhoto(true);
        var snaps = new List<Snap>();
        Exception? trouble = null;
        await Task.Run(() =>
        {
            foreach (var picture in pictures)
            {
                // Nobody waits for the rest of the ones that were left.
                if (turn != Volatile.Read(ref photoTurn)) break;
                try { snaps.Add(new(picture())); }
                catch (Exception ex) { trouble = ex; }
            }
            // Finding the subject takes a lot of memory for an instant. It goes back to the computer at once.
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive);
        });
        if (turn != photoTurn) return;
        ReadingPhoto(false);
        try
        {
            if (snaps.Count > 0) PutPhotos(snaps, another);
        }
        catch (Exception ex) { trouble = ex; }
        if (trouble == null) return;
        vm.Engine.History.Log(trouble);
        Alert(Lang.Friendly(trouble), true);
    }

    void PutPhotos(List<Snap> snaps, bool another)
    {
        var next = D;
        string said = "";
        foreach (var snap in snaps)
        {
            next = Receive(next, snap, another, out string why);
            if (why.Length > 0) said = why;
            // Of several that come together, the first one is the picture and the others go with it.
            another = true;
        }
        ShowPhoto(next, L("Foto puesta", "Photo placed", "照片已放好") + (Held(next)?.How is { } how ? " · " + WornName(how) : ""), next != D, said);
    }

    void ReadingPhoto(bool on)
    {
        photoReading = on;
        // The pointer of Windows for something that goes on while the rest can be used.
        Cursor = on ? Cursors.AppStarting : null;
        ShowLanding(on);
    }

    // What was being read is no longer wanted.
    void LeavePhoto()
    {
        photoTurn++;
        if (photoReading) ReadingPhoto(false);
        photoSaid = "";
    }

#if AVALONIA
    internal async void PastePhoto()
#else
    internal void PastePhoto()
#endif
    {
        try
        {
#if AVALONIA
            var data = await Platform.Desktop.ReadClipboard(this);
            if (!IsLoaded) return;
#else
            var data = Pasteboard();
#endif
            if (data != null && TakePhotos(data)) return;
            Alert(L("No hay ninguna foto copiada.", "There is no copied photo.", "剪贴板中没有照片。"), true);
        }
        // Another program may be using the clipboard.
        catch (Exception ex)
        {
            vm.Engine.History.Log(ex);
            Alert(Lang.Friendly(ex), true);
        }
    }

    void PickPhoto(bool another = false)
    {
        var dialog = new OpenFileDialog { Title = ChoosePhoto, Filter = PhotoName + "|" + string.Join(";", PhotoKinds.Select(k => "*" + k)), Multiselect = another };
        if (dialog.ShowDialog(this) != true) return;
        _ = TakePhotos([.. dialog.FileNames.Select(file => (Func<byte[]>)(() => ReadPhoto(file)))], another);
    }

    bool PhotoKey(KeyEventArgs e)
    {
        if (!InStudio || busy || overlay.IsVisible) return false;
        if (e.Key == KeyCode.Escape && photoReading) { LeavePhoto(); return true; }
        if (e.Key != KeyCode.V || Keyboard.Modifiers != ModifierKeys.Control || Keyboard.FocusedElement is TextBoxBase) return false;
        if (!e.IsRepeat) PastePhoto();
        return true;
    }

    // ---- On the canvas

    /// <summary>Where a picture is about to land.</summary>
    Border PhotoLanding() => photoLanding = new()
    {
        CornerRadius = new(16), BorderBrush = C("Accent"), BorderThickness = new(2), IsHitTestVisible = false, Opacity = photoReading ? 1 : 0
    };
    void ShowLanding(bool on) { if (photoLanding is { } edge && edge.Opacity != (on ? 1 : 0)) Motion.Fade(edge, on ? 1 : 0, 140); }

    // The four generic folders are drawn a little larger than they are measured.
    static Vector Drawn(Design d) => d.Shape <= Shape.Card ? new(1.035, 1.082) : new(1, 1);

    /// <summary>What a pixel of the picture measures when it covers the front exactly.</summary>
    static double Covering(Design d)
    {
        var front = Photo.Front(d);
        var drawn = Drawn(d);
        var picture = SafeImage.LoadPng(d.Image!);
        return Math.Max(front.Width / drawn.X / picture.PixelWidth, front.Height / drawn.Y / picture.PixelHeight);
    }

    /// <summary>Brings it nearer without moving what is under the pointer.</summary>
    internal static Placement Nearer(Design d, Placement p, double zoom, Point at)
    {
        var front = Photo.Front(d);
        var drawn = Drawn(d);
        double left = p.Scale / Math.Clamp(p.Scale * zoom, 1, 3) - 1;
        return Photo.Slide(d, p, (at.X - front.X - front.Width / 2) / drawn.X * left, (at.Y - front.Y - front.Height / 2) / drawn.Y * left, zoom);
    }

    // A picture is seldom square, and its frame goes round it.
    static (double Wide, double Tall) PhotoReach(Design d, Placement p)
    {
        var picture = SafeImage.LoadPng(d.Image!);
        double pixel = 63 * p.Scale / Math.Max(picture.PixelWidth, picture.PixelHeight);
        return (Math.Max(17, picture.PixelWidth * pixel), Math.Max(17, picture.PixelHeight * pixel));
    }

    internal static Placement Slid(Design d, Placement p, Vector by) { var drawn = Drawn(d); return Photo.Slide(d, p, by.X / drawn.X, by.Y / drawn.Y); }

    Design? glided;
    long glidedAt;
    // The notches of one turn of the wheel, or a key that is held down, are one gesture and one step of the history.
    void Glide(Layer target, Placement next)
    {
        if (Pinned(D, target) || PositionOf(D, target) == next) return;
        bool same = ReferenceEquals(glided, D) && Environment.TickCount64 - glidedAt < 700;
        photoGliding = true;
        try { vm.Edit(WithPlacement(D, target, next), !same); }
        finally { photoGliding = false; }
        glided = D;
        glidedAt = Environment.TickCount64;
    }

    /// <summary>The picture that covers the front is moved where it is seen. The others have the handles of any layer.</summary>
    Action AttachPhoto(Grid board, Image art)
    {
        const double k = CanvasPixels / 256d;
        var plane = new Canvas { Visibility = Visibility.Collapsed };
        // The handles of the layers go on being the last ones.
        board.Children.Insert(board.Children.Count - 1, plane);
        // While it is moved, what is left out can be seen too.
        var whole = new Image { Stretch = Stretch.Fill, Opacity = .2, IsHitTestVisible = false, Visibility = Visibility.Collapsed };
        plane.Children.Add(whole);
        var cover = Grip("PhotoMove", L("Mover la foto", "Move the photo", "移动照片"), Cursors.SizeAll, null);
        cover.ToolTip = L("Arrastra para moverla y usa la rueda para acercarla", "Drag to move it, use the wheel to zoom", "拖动以移动，滚动滚轮缩放");
        // The picture goes first. Its edge is only seen when it is about to be moved.
        bool keyed = false;
        void Edge() => cover.BorderBrush = cover.IsMouseOver || keyed || whole.IsVisible ? C("Accent") : Brushes.Transparent;
        cover.MouseEnter += (_, _) => Edge();
        cover.MouseLeave += (_, _) => Edge();
        cover.GotKeyboardFocus += (_, _) => { keyed = Platform.Desktop.UsingKeyboard; Edge(); };
        cover.LostKeyboardFocus += (_, _) => { keyed = false; Edge(); };
        cover.KeyDown += (_, _) => { keyed = true; Edge(); };
        whole.IsVisibleChanged += (_, _) => Edge();
        Edge();
        var near = Grip("PhotoZoom", L("Acercar la foto", "Zoom the photo", "缩放照片"), Cursors.SizeNWSE, "M4 11 V4 H11 M4 4 L20 20 M13 20 H20 V13");
        Drag(cover, (d, p, from, to) => Slid(d, p, to - from));
        Drag(near, (d, p, from, to) =>
        {
            var front = Photo.Front(d);
            var middle = new Point(front.X + front.Width / 2, front.Y + front.Height / 2);
            return Photo.Slide(d, p, 0, 0, (to - middle).Length / Math.Max(1, (from - middle).Length));
        });

        Thumb Grip(string id, string name, Cursor cursor, string? symbol)
        {
            var thumb = new Thumb
            {
                Template = (ControlTemplate)FindResource("LayerHandle"), Width = 32, Height = 32, Cursor = cursor, ToolTip = name, Focusable = true,
                BorderBrush = C(symbol == null ? "Accent" : "Panel"), Background = symbol == null ? Brushes.Transparent : C("CtaBg"),
                Tag = symbol == null ? null : StrokeIcon(symbol, 14, "CtaFg")
            };
            AutomationProperties.SetAutomationId(thumb, id);
            AutomationProperties.SetName(thumb, name);
            thumb.KeyDown += (_, e) =>
            {
                if (cancelGesture != null) return;
                int dx = e.Key == KeyCode.Left ? -1 : e.Key == KeyCode.Right ? 1 : 0, dy = e.Key == KeyCode.Up ? -1 : e.Key == KeyCode.Down ? 1 : 0;
                int closer = e.Key is KeyCode.OemPlus or KeyCode.Add ? 1 : e.Key is KeyCode.OemMinus or KeyCode.Subtract ? -1 : symbol != null ? dx - dy : 0;
                if (dx == 0 && dy == 0 && closer == 0) return;
                var p = D.Positions[(int)Layer.Image];
                Glide(Layer.Image, closer != 0 ? Photo.Slide(D, p, 0, 0, Math.Pow(1.04, closer)) : Slid(D, p, new Vector(dx, dy) * (e.IsRepeat ? 3 : 1)));
                e.Handled = true;
            };
            plane.Children.Add(thumb);
            return thumb;
        }

        void Drag(Thumb thumb, Func<Design, Placement, Point, Point, Placement> follow)
        {
            Design? seed = null;
            Placement draft = new();
            Point from = default, at = default;
            Point Pointer() { var p = Mouse.GetPosition(board); return new(p.X / k, p.Y / k); }
            void End(bool cancel)
            {
                if (seed == null) return;
                bool same = D == seed;
                seed = null;
                cancelGesture = null;
                whole.Visibility = Visibility.Collapsed;
                if (!cancel && same && draft != D.Positions[(int)Layer.Image]) { Place(Layer.Image, draft); return; }
                art.Source = Painter.Draw(D, StudioResolution);
                Sync(D);
            }
            thumb.DragStarted += (_, e) =>
            {
                sharpen.Stop();
                seed = D;
                draft = D.Positions[(int)Layer.Image];
                at = from = thumb.IsDragging ? Pointer() : new((Canvas.GetLeft(thumb) + e.HorizontalOffset) / k, (Canvas.GetTop(thumb) + e.VerticalOffset) / k);
                cancelGesture = () => { if (thumb.IsDragging) thumb.CancelDrag(); End(true); };
                whole.Source = SafeImage.LoadPng(D.Image!);
                whole.Visibility = Visibility.Visible;
            };
            thumb.DragDelta += (_, e) =>
            {
                if (seed == null) return;
                at = thumb.IsDragging ? Pointer() : at + new Vector(e.HorizontalChange / k, e.VerticalChange / k);
                draft = follow(seed, seed.Positions[(int)Layer.Image], from, at);
                var preview = Placed(seed, draft);
                // Lighting a piece takes longer than painting it.
                art.Source = Painter.Draw(preview, Relief.Handles(preview) ? 384 : CanvasPixels);
                Sync(preview);
            };
            thumb.DragCompleted += (_, e) => End(e.Canceled);
        }

        board.PreviewMouseLeftButtonDown += (_, e) =>
        {
            if (studioTool != PhotoTool || cancelGesture != null) return;
            // The handles of the one in hand go first, except the one that covers all the front.
            for (var from = e.OriginalSource as DependencyObject; from != null && from != board; from = VisualTreeHelper.GetParent(from))
                if (from is Thumb && from != cover) return;
            var at = e.GetPosition(board);
            if (PhotoUnder(new(at.X / k, at.Y / k)) is not { } hit || hit == PhotoIn(D)) return;
            HoldPhoto(hit);
            e.Handled = true;
        };
        board.MouseWheel += (_, e) =>
        {
            if (studioTool != PhotoTool || cancelGesture != null || D.FullImage || Held(D) is not { } held) return;
            e.Handled = true;
            var at = e.GetPosition(board);
            WheelPhoto(e.Delta / 120d, new(at.X / k, at.Y / k), held);
        };

        void Sync(Design d)
        {
            var p = d.Positions[(int)Layer.Image];
            bool shown = studioTool == PhotoTool && PhotoIn(d) < 0 && d is { Image: not null, CoverArt: true, FullImage: false } && p.Visible && !d.IsPinned(Layer.Image);
            plane.Visibility = shown ? Visibility.Visible : Visibility.Collapsed;
            if (!shown) return;
            var front = Photo.Front(d);
            cover.Width = front.Width * k; cover.Height = front.Height * k;
            Canvas.SetLeft(cover, front.X * k); Canvas.SetTop(cover, front.Y * k);
            // On the corner that is drawn, which is rounded, and not on the one that is measured.
            Canvas.SetLeft(near, (front.Right - 9) * k - 16); Canvas.SetTop(near, (front.Bottom - 9) * k - 16);
            AutomationProperties.SetItemStatus(near, $"{p.Scale * 100:0}%");
            if (whole.Visibility != Visibility.Visible) return;
            var drawn = Drawn(d);
            var picture = SafeImage.LoadPng(d.Image!);
            double pixel = Covering(d) * p.Scale * k;
            whole.Width = picture.PixelWidth * pixel * drawn.X; whole.Height = picture.PixelHeight * pixel * drawn.Y;
            double left = (front.X + front.Width / 2 + p.X * drawn.X) * k - whole.Width / 2, top = (front.Y + front.Height / 2 + p.Y * drawn.Y) * k - whole.Height / 2;
            Canvas.SetLeft(whole, left); Canvas.SetTop(whole, top);
            // Only what is left out. The front goes on being seen as it will be.
            whole.Clip = new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(new(0, 0, whole.Width, whole.Height)),
                new RectangleGeometry(new(front.X * k - left, front.Y * k - top, front.Width * k, front.Height * k), 30 * k, 30 * k));
        }
        return () => Sync(D);
    }

    internal void WheelPhoto(double notches, Point at) { if (Held(D) is { } held && !D.FullImage) WheelPhoto(notches, at, held); }
    void WheelPhoto(double notches, Point at, InHand held)
    {
        var target = held.Stuck ? Layer.Symbol : Layer.Image;
        var p = PositionOf(D, target);
        double zoom = Math.Pow(1.08, notches);
        Glide(target, held.How == Worn.Front ? Nearer(D, p, zoom, at) : p with { Scale = Math.Clamp(p.Scale * zoom, .1, 3) });
    }

    /// <summary>The picture that is seen at a point: the stickers go over the one of the front.</summary>
    int? PhotoUnder(Point at)
    {
        for (int i = D.Stickers.Length - 1; i >= 0; i--)
        {
            var p = D.Stickers[i].Position;
            if (D.Stickers[i].Picture != null && p is { Visible: true, Opacity: > 0 } && (at - Anchor(Layer.Symbol, p)).Length <= Math.Max(12, p.Scale * 60)) return i;
        }
        if (D.Image == null) return null;
        var place = D.Positions[(int)Layer.Image];
        return D.FullImage || (D.CoverArt ? Photo.Front(D).Contains(at) : (at - Anchor(Layer.Image, place)).Length <= place.Scale * 63) ? -1 : null;
    }

    void HoldPhoto(int at)
    {
        photoAt = at;
        photoSaid = "";
        refreshPhoto?.Invoke();
        refreshCanvas?.Invoke();
    }

    Canvas? restingPhoto;
    /// <summary>The picture comes down on the folder and rests. It is a drawing over the finished one, which is already there.</summary>
    void RestPhoto(BitmapSource before)
    {
        if (restingPhoto?.Parent is Grid last) last.Children.Remove(restingPhoto);
        restingPhoto = null;
        if (!Motion.Enabled || canvasPreview is not { IsLoaded: true, Parent: Grid board, Source: BitmapSource now } art || Held(D) is not { How: { } how } held) return;
        const double k = CanvasPixels / 256d;
        var old = Pic(before, CanvasPixels);
        var falling = Pic(now, CanvasPixels);
        Point middle;
        double angle = 0;
        if (how == Worn.Front)
        {
            var front = Photo.Front(D);
            middle = new((front.X + front.Width / 2) * k, (front.Y + front.Height / 2) * k);
            falling.Clip = new RectangleGeometry(new(front.X * k, front.Y * k, front.Width * k, front.Height * k), 24 * k, 24 * k);
        }
        else
        {
            var target = held.Stuck ? Layer.Symbol : Layer.Image;
            var p = PositionOf(D, target);
            falling.Source = held.Stuck ? PhotoSticker.Draw(held.Png, 288) : SafeImage.LoadPng(held.Png);
            falling.Width = falling.Height = (held.Stuck ? 128 : 126) * p.Scale * k;
            var on = Anchor(target, p);
            Canvas.SetLeft(falling, on.X * k - falling.Width / 2); Canvas.SetTop(falling, on.Y * k - falling.Height / 2);
            middle = new(falling.Width / 2, falling.Height / 2);
            angle = held.Stuck && p.Angle == 0 ? -6 : p.Angle;
        }
        var size = new ScaleTransform(1, 1, middle.X, middle.Y);
        falling.RenderTransform = new TransformGroup { Children = { size, new RotateTransform(angle, middle.X, middle.Y) } };
        var layer = restingPhoto = new Canvas { IsHitTestVisible = false, Children = { old, falling } };
        board.Children.Insert(1, layer);
        DoubleAnimation Tween(double from, double to, int ms, int after = 0) => new(from, to, TimeSpan.FromMilliseconds(ms)) { EasingFunction = new CubicEase(), BeginTime = TimeSpan.FromMilliseconds(after) };
        falling.Opacity = 0;
        // What rises above the folder would be seen behind the old one before it lands.
        var under = Tween(0, 1, 80);
        under.FillBehavior = FillBehavior.Stop;
        art.BeginAnimation(OpacityProperty, under);
        falling.BeginAnimation(OpacityProperty, Tween(0, 1, 80));
        old.BeginAnimation(OpacityProperty, Tween(1, 0, 170, 80));
        var down = Tween(1.12, 1, 280);
        down.Completed += (_, _) => { board.Children.Remove(layer); if (restingPhoto == layer) restingPhoto = null; };
        size.BeginAnimation(ScaleTransform.ScaleXProperty, down);
        size.BeginAnimation(ScaleTransform.ScaleYProperty, Tween(1.12, 1, 280));
    }

    // ---- In the inspector

    void PhotoPanel(StackPanel section)
    {
        int density = InspectorDensity;
        double art = density switch { 0 => 72, 1 => 88, _ => 118 };

        var first = B(Stack(Centred(StrokeIcon(ToolIcons[PhotoTool], 30, "Accent")), Gap(Centred(T(ChoosePhoto, 13, "Text", true)), 0, 12)), () => PickPhoto(), ChoosePhoto, "Field");
        // As tall as what will be in its place.
        first.Height = 2 * (art + 38);
        first.ToolTip = L("Elige una foto, suéltala aquí o pégala con Ctrl V", "Choose a photo, drop it here or paste it with Ctrl V", "选择照片、拖到这里或按 Ctrl V 粘贴");
        AutomationProperties.SetHelpText(first, (string)first.ToolTip);
        AutomationProperties.SetAutomationId(first, "PhotoFirst");

        var several = new WrapPanel { Margin = M(3, 0, 0, 5) };
        var ways = new UniformGrid { Columns = 2 };
        var samples = new (Button Button, Image Art, TextBlock Name)[3];
        foreach (var how in Enum.GetValues<Worn>())
        {
            var picture = Pic(photoSamples[(int)how], art);
            var name = T(WornName(how), 12, "Muted");
            name.TextAlignment = TextAlignment.Center;
            var button = PhotoTile(picture, name, () => ChooseWorn(how), "PhotoWorn-" + how);
            samples[(int)how] = (button, picture, name);
            ways.Children.Add(Gap(button, 3, 3, 3, 3));
        }
        var more = T(L("Otra foto", "Another", "再来一张"), 12, "Muted");
        more.TextAlignment = TextAlignment.Center;
        var plus = PhotoTile(new Grid { Width = art, Height = art, Children = { I("\uE710", 24, "Accent") } }, more, () => PickPhoto(true), "PhotoAnother");
        plus.AllowDrop = true;
        plus.Drop += (_, e) => { if (busy || overlay.IsVisible || !TakePhotos(e.Data, true)) return; e.Handled = true; };
        ToolTipService.SetShowOnDisabled(plus, true);
        ways.Children.Add(Gap(plus, 3, 3, 3, 3));

        var words = Gap(Body(""), 9, 8, 9, 0);
        AutomationProperties.SetAutomationId(words, "PhotoWords");
        CheckBox Switch(string text, string id, Action<bool> change)
        {
            var box = Check(text, false, change);
            box.Style = (Style)FindResource("PreferenceSwitch");
            AutomationProperties.SetAutomationId(box, id);
            AutomationProperties.SetName(box, text);
            return box;
        }
        var bare = Switch(L("Quitar el fondo", "Remove background", "去除背景"), "PhotoBare", BarePhoto);
        var match = Switch(L("Color a juego", "Matching color", "匹配照片颜色"), "PhotoMatch", MatchPhoto);
        var change = ActionButton(L("Cambiar", "Change", "更换"), "\uE8AB", () => PickPhoto());
        var remove = ActionButton(L("Quitar", "Remove"), "\uE74D", RemovePhoto);
        AutomationProperties.SetAutomationId(change, "PhotoChange");
        AutomationProperties.SetAutomationId(remove, "PhotoRemove");
        var actions = new UniformGrid { Rows = 1, Children = { Gap(change, 0, 0, 4), Gap(remove, 4) } };
        var rest = Stack(several, ways, words, Gap(Stack(bare, match), 0, density == 0 ? 4 : 10), Gap(actions, 0, density == 0 ? 6 : 10));
        section.Children.Add(first);
        section.Children.Add(rest);

        refreshPhoto = () =>
        {
            var held = Held(D);
            // The keyboard does not stay on something that is no longer there.
            bool leftFirst = first.IsKeyboardFocusWithin, leftRest = rest.IsKeyboardFocusWithin;
            first.Visibility = held == null ? Visibility.Visible : Visibility.Collapsed;
            rest.Visibility = held == null ? Visibility.Collapsed : Visibility.Visible;
            if (held is not { } now)
            {
                samplesReady = true;
                if (leftRest) first.Focus();
                return;
            }
            // Better nothing for an instant than the picture of before.
            if (sampled != now.Snap) foreach (var (at, sample) in samples.Index()) sample.Art.Source = photoSamples[at] = null;
            bool still = now.Stuck ? D.Stickers[now.At].Locked : D.IsPinned(Layer.Image);
            foreach (var how in Enum.GetValues<Worn>())
            {
                var (button, picture, name) = samples[(int)how];
                bool on = now.How == how;
                button.Background = on ? C("Tint") : Brushes.Transparent;
                button.BorderBrush = on ? C("Accent") : Brushes.Transparent;
                name.Foreground = C(on ? "Accent" : "Muted");
                name.FontWeight = on ? FontWeights.SemiBold : FontWeights.Normal;
                // It can still be pressed: that is how one finds out why.
                string? why = Refused(D, now, how);
                picture.Opacity = why == null ? 1 : .32;
                button.IsEnabled = on || !still;
                AutomationProperties.SetItemStatus(button, on ? L("Seleccionado", "Selected") : "");
                AutomationProperties.SetHelpText(button, why ?? "");
            }
            words.Text = photoSaid;
            words.Visibility = photoSaid.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            bare.Visibility = now.Snap?.Cut != null ? Visibility.Visible : Visibility.Collapsed;
            bare.IsChecked = now.Bare;
            bare.IsEnabled = !still;
            match.IsChecked = now.Snap != null && Matches(D, now.Snap);
            match.IsEnabled = now.Snap != null;
            plus.IsEnabled = D.Stickers.Length < StickerStack.Limit;
            plus.ToolTip = plus.IsEnabled ? L("Añadir otra foto", "Add another photo", "再添加一张照片") : Full;
            change.IsEnabled = remove.IsEnabled = !still;
            ShowSeveral(several, now.At);
            if (leftFirst && now.How is { } worn) samples[(int)worn].Button.Focus();
            _ = DrawSamples([.. samples.Select(s => s.Art)], now);
        };
        refreshPhoto();
    }

    static T Centred<T>(T item) where T : FrameworkElement { item.HorizontalAlignment = HorizontalAlignment.Center; return item; }

    // The tiles of the models, which are the ones that this tool sits next to.
    static Button PhotoTile(FrameworkElement art, TextBlock name, Action click, string id)
    {
        var tile = B(Stack(art, Gap(name, 0, 2)), click, name.Text);
        tile.Padding = M(2, 5, 2, 7);
        AutomationProperties.SetAutomationId(tile, id);
        // The chosen one already has the colour of the focus. With the keyboard on it, its edge is also thicker.
        tile.IsKeyboardFocusedChanged += (_, _) =>
        {
            tile.BorderThickness = new(tile.IsKeyboardFocused ? 2 : 1);
            tile.Padding = tile.IsKeyboardFocused ? M(1, 4, 1, 6) : M(2, 5, 2, 7);
        };
        return tile;
    }

    /// <summary>With more than one picture on the folder, which of them this is about.</summary>
    void ShowSeveral(WrapPanel row, int held)
    {
        int[] all = [.. D.Image != null ? new[] { -1 } : [], .. D.Stickers.Index().Where(s => s.Item.IsPhoto).Select(s => s.Index)];
        bool focused = row.IsKeyboardFocusWithin;
        row.Children.Clear();
        row.Visibility = all.Length > 1 ? Visibility.Visible : Visibility.Collapsed;
        if (all.Length < 2) return;
        foreach (var (order, at) in all.Index())
        {
            var png = at < 0 ? D.Image! : D.Stickers[at].Picture!;
            var print = new Border { Width = 30, Height = 30, CornerRadius = new(6), Background = new ImageBrush(SafeImage.LoadPng(png)) { Stretch = Stretch.UniformToFill } };
            bool on = at == held;
            var pick = B(print, () => HoldPhoto(at), $"{PhotoName} {order + 1}", on ? "Tint" : null);
            pick.Padding = new(2); pick.Width = pick.Height = 36;
            pick.BorderBrush = on ? C("Accent") : Brushes.Transparent;
            AutomationProperties.SetAutomationId(pick, "PhotoHeld-" + order);
            AutomationProperties.SetItemStatus(pick, on ? L("Seleccionado", "Selected") : "");
            row.Children.Add(Gap(pick, 0, 0, 3, 3));
            if (focused && on) pick.Focus();
        }
    }

    /// <summary>The same folder with the same picture in each of the three ways. They are drawn away from the window, and the last ones asked for win.</summary>
    async Task DrawSamples(Image[] arts, InHand held)
    {
        int turn = ++sampleTurn;
        samplesReady = false;
        try
        {
            if (held.Snap is not { } snap)
            {
                // It comes from a saved design: nothing is known of it yet.
                if (ReferenceEquals(studying, held.Png)) return;
                studying = held.Png;
                await Task.Run(() => Snap.Found(held.Png));
                if (Held(D)?.Png == held.Png) refreshPhoto?.Invoke();
                return;
            }
            var design = D;
            // With the wheel turning, only the last one matters.
            if (photoGliding) await Task.Delay(160);
            if (turn != sampleTurn) return;
            // The one of the front changes places with a sticker. Finding out about it takes too long for the window.
            if (held.Stuck && design.Image is { } other && Snap.Of(other) == null) await Task.Run(() => Snap.Found(other));
            if (turn != sampleTurn) return;
            var ways = Enum.GetValues<Worn>().Select(how => how == held.How ? design : Turned(design, held, snap, how)).ToArray();
            var made = await Task.Run(() => Array.ConvertAll(ways, way => Painter.Draw(way, 256)));
            if (turn != sampleTurn) return;
            for (int i = 0; i < made.Length; i++) arts[i].Source = photoSamples[i] = made[i];
            sampled = snap;
            samplesReady = true;
        }
        catch (Exception ex)
        {
            vm.Engine.History.Log(ex);
            samplesReady = true;
        }
    }
}
