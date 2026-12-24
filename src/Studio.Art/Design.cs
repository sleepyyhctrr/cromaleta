using System.Windows.Media;
using System.IO;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Studio.Art;

public enum Finish { Satin, Matte, Glass, Metal }
public enum Fill { Solid, Linear, Radial, Conic }
public enum Texture { Smooth, Grain, Stripes, Dots, Mesh, Magma, Arctic, Nebula, Wood, Leather, Brushed, Carbon, Aurora }
public enum Shape
{
    Classic, Soft, Cut, Card, Custom, Native, Binder, Envelope, Notebook, Minimal,
    Vault, Folio, Pouch, Tray, Satchel, Clip, Buckle, Prism,
    // 30 Tactile Storytelling Physical Models (v0.4)
    CodeGrid, Zipper, Parcel, Spiral, Crop, Kintsugi,
    Clapper, Vinyl, Polaroid, PaletteDeck, Tape, Sketch,
    Pass, Wallet, Basket, Calendar, Blueprint, LibraryBook,
    Terminal, Circuit, Server, Cartridge, ShieldVault, CloudDock,
    Briefcase, Airmail, LabFlask, Botanical, Capsule, Origami,
    // 37 tactile physical models v2 (v1.0.0 tactile overhaul): desk, studio, home, finance and seasonal objects
    CalculatorDesk, Clipboard, GeometryKit, LabGlass, Diploma, LanguageCards,
    CameraLens, PaintPalette, MoneyEnvelope, FilmStrip, CanvasEasel, BrushRoll,
    RecipeTin, Toolbox, FirstAid, PlantPot, FishTank, Suitcase, Lunchbox, CoffeeMaker,
    PiggyBank, Ledger, CashRegister, CoinJar, SafeBox, Certificate,
    AppleCrate, InvoiceFolder, SnowGlobe, Umbrella, Pumpkin, GiftBox, LoveLetter, CakeStand, Passport, AlarmClock, PartyPopper,
    // 24 tactile physical models of 2.0 (NewModels.cs)
    Backpack, TreasureChest, CampTent, HotAirBalloon, Rocket, GameController, AcousticGuitar, PianoKeys,
    Bookshelf, BrassCompass, Watermelon, Popcorn, Cactus, HoneyPot, Mailbox, Trophy,
    Cat, RamenBowl, TheaterCurtain, RoadWork, RetroTv, CamperVan, Sailboat, SnowyPeak
}
public enum GlyphStyle { Adaptive, Outline, Bold, Sticker }
public enum Layer { Symbol, Text, Image, Badge }
public enum Embellish { Ink, Cutout, Raised, Engraved }

public record Placement(double X = 0, double Y = 0, double Scale = 1, double Angle = 0, double Opacity = 1, bool Visible = true);
/// <summary>From -1 to 1 on each axis, seen from the piece. Y points down.</summary>
public sealed record Lamp(double X, double Y)
{
    public static Lamp Usual { get; } = new(-.46, -.66);
}
public record Design
{
    public GlyphStyle GlyphStyle { get; init; }
    public string Name { get; init; } = "Aurora";
    public string English { get; init; } = "Aurora";
    public string Collection { get; init; } = "Studio";
    public string Symbol { get; init; } = "spark";
    public string Color { get; init; } = "#AB93FF";
    public string End { get; init; } = "#6540DE";
    public string? Middle { get; init; }
    public double Stop { get; init; } = .5;
    public string? SymbolInk { get; init; }
    public string Ink { get; init; } = "#FFFFFF";
    public Fill Fill { get; init; } = Fill.Linear;
    public double Angle { get; init; } = 75;
    public Texture Texture { get; init; }
    public Shape Shape { get; init; }
    public string Outline { get; init; } = "M 16,83 L 240,83 240,189 Q240,228 201,228 H55 Q16,228 16,189 Z";
    public Finish Finish { get; init; }
    /// <summary>What the folder is made of. Null keeps the drawing of Cromaleta 1.x.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Studio.Lumen.Matter? Matter { get; init; }
    /// <summary>Where the lamp hangs. Null is its usual place, up and to the left.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Lamp? Lamp { get; init; }
    public Embellish Effect { get; init; } = Embellish.Raised;
    public double Shadow { get; init; } = .42;
    public double Light { get; init; } = .6;
    public double Opacity { get; init; } = 1;
    public double Flap { get; init; } = 0;
    public double Tab { get; init; } = 0;
    public Face Front { get; init; } = new();
    public Face Rear { get; init; } = new();
    public Sticker[] Stickers { get; init; } = [];
    public int PositionLocks { get; init; }
    public bool IsPinned(Layer layer) => (PositionLocks & (1 << (int)layer)) != 0;
    public Stamp[] Stamps { get; init; } = [];
    public double Edge { get; init; } = 5;
    public bool Paper { get; init; } = true;
    public bool FullImage { get; init; }
    public bool CoverArt { get; init; }
    public string Label { get; init; } = "";
    public string Badge { get; init; } = "";
    public byte[]? Image { get; init; }
    public Layer[] Order { get; init; } = [Layer.Symbol, Layer.Text, Layer.Image, Layer.Badge];
    public Placement[] Positions { get; init; } = [new(), new(), new(), new()];
    // Options from a newer version survive being saved by this one.
    [System.Text.Json.Serialization.JsonExtensionData] public Dictionary<string, System.Text.Json.JsonElement>? Unknown { get; init; }
    public string Title(bool en) => en ? English : Name;

    public Design WithCover(byte[] png, bool autoTint = true)
    {
        SafeImage.LoadPng(png);
        var pos = Positions.ToArray();
        pos[(int)Layer.Symbol] = pos[(int)Layer.Symbol] with { Visible = false };
        pos[(int)Layer.Image] = new();
        var next = this with { Image = png, CoverArt = true, FullImage = false, Positions = pos };
        if (!autoTint) return next;
        var palette = SafeImage.Palette(png);
        if (palette.Length == 0) return next;
        var primary = ColorsEx.Parse(palette[0]);
        return next with
        {
            Color = ColorsEx.Hex(ColorsEx.Mix(primary, Colors.White, .22)),
            End = ColorsEx.Hex(ColorsEx.Mix(primary, Colors.Black, .24)),
            Middle = null,
            Finish = Finish == Finish.Matte ? Finish.Satin : Finish
        };
    }

    static bool InvalidPlacement(Placement? p) => p == null || !(Math.Abs(p.X) <= 128 && Math.Abs(p.Y) <= 128
        && p.Scale is >= .1 and <= 3 && Math.Abs(p.Angle) <= 360 && p.Opacity is >= 0 and <= 1);

    public Design Validate()
    {
        if (Name is not { Length: > 0 and <= 80 } || English is not { Length: > 0 and <= 80 } || Collection is not { Length: <= 48 }
            || Symbol == null || Badge == null || Outline == null || !Catalog.Has(Symbol) || (Badge != "" && !Catalog.Glyphs.ContainsKey(Badge))
            || Label is not { Length: <= 10 } || Image?.Length > 4_000_000 ||
            !Enum.IsDefined(GlyphStyle) || !Enum.IsDefined(Shape) || !Enum.IsDefined(Fill) || !Enum.IsDefined(Texture) || !Enum.IsDefined(Finish) || !Enum.IsDefined(Effect) || Matter is { } matter && !Enum.IsDefined(matter)
            || Order is not { Length: 4 } || Order.Distinct().Count() != 4 || !Order.All(Enum.IsDefined)
            || Positions is not { Length: 4 } || Positions.Any(InvalidPlacement)
            || Stop is < 0 or > 1 || Shadow is < 0 or > 1 || Light is < 0 or > 1 || Opacity is < 0 or > 1 || Math.Abs(Angle) > 360 ||
            Math.Abs(Flap) > 30 || Math.Abs(Tab) > 50)
            throw new InvalidDataException("Design limits");
        if (PositionLocks is < 0 or > 15 || Stickers is not { Length: <= StickerStack.Limit })
            throw new InvalidDataException("Sticker limits");
        if (SymbolInk != null) ColorsEx.Parse(SymbolInk);
        foreach (var sticker in Stickers)
        {
            if (sticker?.Symbol == null || !Catalog.Has(sticker.Symbol) || InvalidPlacement(sticker.Position))
                throw new InvalidDataException("Sticker placement");
            ColorsEx.Parse(sticker.Ink);
            if (sticker.Picture is not { } picture) continue;
            if (picture.Length > StickerStack.MaxPicture) throw new InvalidDataException("Sticker limits");
            SafeImage.LoadPng(picture);
        }
        foreach (var color in new[] { Color, End, Middle ?? Color, Ink }) ColorsEx.Parse(color);
        if (Stamps is not { Length: <= 8 } || Front == null || Rear == null || Edge is < 0 or > 12 ||
            Stamps.Any(s => s == null || !Enum.IsDefined(s.Mode) || !Enum.IsDefined(s.Shape) || s.Size is < 8 or > 200 ||
                s.X is < 0 or > 256 || s.Y is < 0 or > 256 || Math.Abs(s.Rotation) > 180))
            throw new InvalidDataException("Sculpt limits");
        if (Lamp is { } lamp && !(Math.Abs(lamp.X) <= 1 && Math.Abs(lamp.Y) <= 1)) throw new InvalidDataException("Design limits");
        Front.Validate(); Rear.Validate();
        SafeImage.PathGeometry(Outline);
        if (Image != null) SafeImage.LoadPng(Image);
        return this;
    }
}

public static partial class ColorsEx
{
    public static Color Parse(string hex)
    {
        if (hex is not { Length: 7 } || hex[0] != '#' ||
            !int.TryParse(hex.AsSpan(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var value))
            throw new FormatException("HEX #RRGGBB");
        return Color.FromRgb((byte)(value >> 16), (byte)(value >> 8), (byte)value);
    }
    public static string Hex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";
    public static Color Mix(Color a, Color b, double f) => Color.FromRgb(
        (byte)Math.Round(a.R * (1 - f) + b.R * f), (byte)Math.Round(a.G * (1 - f) + b.G * f), (byte)Math.Round(a.B * (1 - f) + b.B * f));
    public static (double H, double S, double L) Hsl(Color c)
    {
        double r = c.R / 255d, g = c.G / 255d, b = c.B / 255d;
        double max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), d = max - min, l = (max + min) / 2;
        if (d == 0) return (0, 0, l);
        var h = max == r ? ((g - b) / d + 6) % 6 : max == g ? (b - r) / d + 2 : (r - g) / d + 4;
        return (h * 60, d / (1 - Math.Abs(2 * l - 1)), l);
    }
    public static Color FromHsl(double h, double s, double l)
    {
        double a = s * Math.Min(l, 1 - l);
        byte Channel(double n)
        {
            double k = (n + h / 30) % 12;
            return (byte)Math.Round(255 * (l - a * Math.Max(-1, Math.Min(Math.Min(k - 3, 9 - k), 1))));
        }
        return Color.FromRgb(Channel(0), Channel(8), Channel(4));
    }
}
