using System.Windows;
using System.Windows.Media;

namespace Studio.Art;

// 30 clean-room tactile storytelling folder models (v0.4).
// Each model weaves its purpose directly into the folder's physical architecture (back inserts, front surface craft, and 3D overlays),
// dynamically adapting to any Design color, gradient, material, finish, and resolution (16px–256px) with frozen geometries.
internal static class TactileModels
{
    private static T Freeze<T>(T item) where T : Freezable { item.Freeze(); return item; }

    // Core shared generous studio silhouettes (fill 24x24 canvas crisply with >=340 opaque pixels)
    private static readonly Geometry StdBack = Freeze(Geometry.Parse(
        "M 14,44 Q 14,24 34,24 H 96 Q 108,24 116,33 L 132,50 H 222 Q 242,50 242,70 V 208 Q 242,226 222,226 H 34 Q 14,226 14,208 Z"));
    private static readonly Geometry StdFront = Freeze(Geometry.Parse(
        "M 10,88 Q 10,68 30,68 H 226 Q 246,68 246,88 V 206 Q 246,228 224,228 H 32 Q 10,228 10,206 Z"));

    // Bespoke architectural silhouettes
    private static readonly Geometry KintsugiFront = Freeze(Geometry.Parse(
        "M 10,104 Q 10,82 32,82 H 224 Q 246,82 246,104 V 204 Q 246,228 222,228 H 34 Q 10,228 10,204 Z"));
    private static readonly Geometry VinylBack = Freeze(Geometry.Parse(
        "M 16,44 Q 16,28 32,28 H 224 Q 240,28 240,44 V 210 Q 240,226 224,226 H 32 Q 16,226 16,210 Z"));
    private static readonly Geometry VinylFront = Freeze(Geometry.Parse(
        "M 10,82 Q 10,68 24,68 H 188 L 210,88 H 232 Q 246,88 246,102 V 210 Q 246,228 228,228 H 28 Q 10,228 10,210 Z"));
    private static readonly Geometry CartBack = Freeze(Geometry.Parse(
        "M 18,32 Q 18,20 30,20 H 226 Q 238,20 238,32 V 214 Q 238,228 224,228 H 32 Q 18,228 18,214 Z"));
    private static readonly Geometry CartFront = Freeze(Geometry.Parse(
        "M 10,82 L 22,68 H 234 L 246,82 V 210 Q 246,228 228,228 H 28 Q 10,228 10,210 Z"));
    private static readonly Geometry ShieldFront = Freeze(Geometry.Parse(
        "M 10,84 L 28,66 H 228 L 246,84 V 206 L 226,228 H 30 L 10,206 Z"));
    private static readonly Geometry BriefBack = Freeze(Geometry.Parse(
        "M 14,56 Q 14,38 32,38 H 84 V 28 Q 84,18 96,18 H 160 Q 172,18 172,28 V 38 H 224 Q 242,38 242,56 V 208 Q 242,226 224,226 H 32 Q 14,226 14,208 Z"));
    private static readonly Geometry BriefHandleHole = Freeze(new RectangleGeometry(new Rect(98, 28, 60, 12), 5, 5));
    private static readonly Geometry BriefBackCut = Freeze(new CombinedGeometry(GeometryCombineMode.Exclude, BriefBack, BriefHandleHole));
    private static readonly Geometry CapsuleFront = Freeze(new RectangleGeometry(new Rect(10, 68, 236, 160), 42, 42));
    private static readonly Geometry OrigamiBack = Freeze(Geometry.Parse(
        "M 14,46 L 34,24 H 104 L 130,50 H 224 L 242,68 V 210 L 224,226 H 32 L 14,210 Z"));
    private static readonly Geometry OrigamiFront = Freeze(Geometry.Parse(
        "M 10,84 L 186,66 L 246,112 V 208 L 226,228 H 30 L 10,208 Z"));
    private static readonly Geometry BookBack = Freeze(new RectangleGeometry(new Rect(18, 24, 222, 202), 18, 18));
    private static readonly Geometry BookFront = Freeze(new RectangleGeometry(new Rect(12, 60, 232, 168), 18, 18));

    // Shared tactile geometry fragments & transforms
    private static readonly Geometry OrigamiCrease = Freeze(Geometry.Parse("M 186,66 L 186,112 L 246,112 Z"));
    private static readonly Geometry OrigamiFacet = Freeze(Geometry.Parse("M 10,84 L 186,66 L 118,228 H 30 L 10,208 Z"));
    private static readonly Geometry ShieldHex = Freeze(Geometry.Parse("M 128,108 L 160,126 V 162 L 128,180 L 96,162 V 126 Z"));
    private static readonly Geometry CloudBody = Freeze(Geometry.Parse(
        "M 74,174 H 182 C 198,174 208,162 208,148 C 208,134 196,124 182,124 C 178,104 160,92 140,94 C 122,96 110,108 106,120 C 90,118 74,130 74,146 C 60,148 54,160 60,168 C 64,172 69,174 74,174 Z"));
    private static readonly Geometry LeafShape = Freeze(Geometry.Parse(
        "M 86,184 C 84,126 124,98 176,102 C 176,154 146,188 86,184 Z"));
    private static readonly Geometry FlaskWave = Freeze(Geometry.Parse(
        "M 10,164 Q 70,148 128,164 T 246,160 V 228 H 10 Z"));
    private static readonly Geometry CartArrow = Freeze(Geometry.Parse("M 118,200 H 138 L 128,214 Z"));
    private static readonly Geometry PackingTape = Freeze(Geometry.Parse("M 106,46 H 150 V 122 L 139,115 L 128,123 L 117,115 L 106,122 Z"));
    private static readonly Geometry BookmarkRibbon = Freeze(Geometry.Parse("M 184,54 H 212 V 126 L 198,112 L 184,126 Z"));
    private static readonly Geometry[] ClapperStripes = [.. Enumerable.Range(0, 6).Select(i => { int x = 14 + i * 38; return Freeze(Geometry.Parse($"M {x},68 H {x + 19} L {x + 6},104 H {x - 13} Z")); })];
    private static readonly Geometry PencilTip = Freeze(Geometry.Parse("M 106,135 L 86,144 L 106,153 Z"));
    private static readonly Geometry PencilLead = Freeze(Geometry.Parse("M 93,141 L 86,144 L 93,147 Z"));
    private static readonly Geometry PromptChevron = Freeze(Geometry.Parse("M 46,138 L 74,158 L 46,178"));
    private static readonly Geometry BasketHandle = Freeze(Geometry.Parse("M 44,74 Q 44,96 72,96 H 184 Q 212,96 212,74"));
    private static readonly Pen PromptPen = Freeze(new Pen(Painter.Solid(Colors.White, 0.88), 7) { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round });
    private static readonly Pen BasketHandlePen = Freeze(new Pen(Painter.Grad(Color.FromRgb(250, 252, 255), Color.FromRgb(176, 186, 202), 90), 6.5) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round });

    private static readonly DashStyle CropDash = Freeze(new DashStyle([5, 4], 0));
    private static readonly DashStyle StitchDash = Freeze(new DashStyle([4, 4], 0));
    private static readonly RotateTransform TiltNeg = Freeze(new RotateTransform(-5.5, 128, 86));
    private static readonly RotateTransform TiltPos = Freeze(new RotateTransform(6, 148, 86));
    private static readonly RotateTransform TiltCardA = Freeze(new RotateTransform(-11, 108, 92));
    private static readonly RotateTransform TiltCardB = Freeze(new RotateTransform(9, 152, 92));
    private static readonly RotateTransform PencilTilt = Freeze(new RotateTransform(-28, 174, 148));

    // Shared frozen brushes & pens
    private static readonly Brush PaperWhite = Painter.Solid(Color.FromRgb(252, 252, 254));
    private static readonly Brush PaperCream = Painter.Solid(Color.FromRgb(249, 245, 236));
    private static readonly Brush PaperShadow = Painter.Solid(Colors.Black, 0.22);
    private static readonly Brush DarkSlate = Painter.Solid(Color.FromRgb(22, 24, 30));
    private static readonly Brush DarkGlass = Painter.Solid(Color.FromRgb(14, 17, 24), 0.78);
    private static readonly Brush MetalSilver = Painter.Grad(Color.FromRgb(250, 252, 255), Color.FromRgb(176, 186, 202), 90);
    private static readonly Brush GoldChip = Painter.Grad(Color.FromRgb(254, 224, 130), Color.FromRgb(206, 148, 38), 135);
    private static readonly Brush CoralRed = Painter.Solid(Color.FromRgb(234, 82, 92));
    private static readonly Brush AirBlue = Painter.Solid(Color.FromRgb(54, 128, 224));
    private static readonly Brush WhiteSoft = Painter.Solid(Colors.White, 0.22);
    private static readonly Brush WhiteMid = Painter.Solid(Colors.White, 0.50);
    private static readonly Brush WhiteHigh = Painter.Solid(Colors.White, 0.88);
    private static readonly Brush WhiteSheen = Painter.Grad(Color.FromArgb(140, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 110);
    private static readonly Pen WhiteHairline = Painter.Line(Colors.White, 0.45, 1.5);
    private static readonly Pen CropPen = Freeze(new Pen(WhiteHigh, 2.4) { DashStyle = CropDash });
    private static readonly Pen StitchPenLight = Freeze(new Pen(Painter.Solid(Colors.White, 0.34), 1.8) { DashStyle = StitchDash });

    private static readonly byte[,] CommitMatrix =
    {
        { 1, 2, 0, 3, 2, 1, 4, 2, 1, 3 },
        { 0, 1, 3, 4, 2, 0, 2, 3, 4, 2 },
        { 2, 3, 1, 2, 4, 3, 1, 2, 3, 1 },
        { 1, 0, 2, 3, 1, 2, 3, 4, 2, 0 }
    };

    public static bool IsTactile(Shape shape) => shape >= Shape.CodeGrid;

    public static (Geometry Back, Geometry Front) GetGeometries(Shape shape) => shape switch
    {
        Shape.Kintsugi => (StdBack, KintsugiFront),
        Shape.Vinyl => (VinylBack, VinylFront),
        Shape.Cartridge => (CartBack, CartFront),
        Shape.ShieldVault => (StdBack, ShieldFront),
        Shape.Briefcase => (BriefBackCut, StdFront),
        Shape.Capsule => (StdBack, CapsuleFront),
        Shape.Origami => (OrigamiBack, OrigamiFront),
        Shape.LibraryBook => (BookBack, BookFront),
        _ => (StdBack, StdFront)
    };

    // Peeking elements sandwiched cleanly between back panel and front flap
    public static void DrawBackDetails(DrawingContext dc, Design d, Color a, Color b, Color dark, Color light)
    {
        switch (d.Shape)
        {
            case Shape.Kintsugi:
                dc.DrawRoundedRectangle(PaperShadow, null, new Rect(30, 56, 196, 86), 12, 12);
                dc.DrawRoundedRectangle(PaperWhite, Painter.Line(dark, 0.12, 1.2), new Rect(30, 52, 196, 86), 12, 12);
                dc.DrawRoundedRectangle(Painter.Solid(dark, 0.22), null, new Rect(46, 65, 84, 6), 3, 3);
                dc.DrawRoundedRectangle(Painter.Solid(dark, 0.12), null, new Rect(46, 76, 128, 5), 2.5, 2.5);
                break;

            case Shape.Spiral:
                dc.DrawRoundedRectangle(PaperShadow, null, new Rect(26, 56, 204, 52), 10, 10);
                dc.DrawRoundedRectangle(PaperCream, null, new Rect(26, 53, 204, 52), 10, 10);
                break;

            case Shape.Vinyl:
                // Glossy vinyl disc peeking cleanly above top-right
                dc.DrawEllipse(Painter.Solid(Colors.Black, 0.30), null, new Point(164, 84), 60, 60);
                dc.DrawEllipse(DarkSlate, Painter.Line(Colors.White, 0.24, 1.5), new Point(164, 80), 58, 58);
                dc.DrawEllipse(null, Painter.Line(Colors.White, 0.14, 1.2), new Point(164, 80), 46, 46);
                dc.DrawEllipse(null, Painter.Line(Colors.White, 0.12, 1.2), new Point(164, 80), 34, 34);
                dc.DrawEllipse(Painter.Grad(a, b, 120), null, new Point(164, 80), 20, 20);
                dc.DrawEllipse(DarkSlate, null, new Point(164, 80), 5, 5);
                break;

            case Shape.Polaroid:
                dc.PushTransform(TiltNeg);
                dc.DrawRoundedRectangle(PaperShadow, null, new Rect(52, 34, 128, 108), 8, 8);
                dc.DrawRoundedRectangle(PaperWhite, Painter.Line(dark, 0.16, 1.2), new Rect(52, 30, 128, 108), 8, 8);
                dc.DrawRoundedRectangle(Painter.Grad(ColorsEx.Mix(a, Colors.White, 0.18), dark, 135), null, new Rect(62, 40, 108, 72), 4, 4);
                dc.DrawEllipse(Painter.Solid(Colors.White, 0.82), null, new Point(144, 56), 9, 9);
                dc.Pop();
                break;

            case Shape.PaletteDeck:
                dc.PushTransform(TiltCardA);
                dc.DrawRoundedRectangle(Painter.Solid(Color.FromRgb(255, 198, 76)), Painter.Line(Colors.White, 0.7, 2), new Rect(52, 38, 66, 92), 9, 9);
                dc.Pop();
                dc.DrawRoundedRectangle(Painter.Solid(Color.FromRgb(248, 108, 148)), Painter.Line(Colors.White, 0.75, 2), new Rect(95, 32, 66, 94), 9, 9);
                dc.PushTransform(TiltCardB);
                dc.DrawRoundedRectangle(Painter.Solid(Color.FromRgb(96, 168, 255)), Painter.Line(Colors.White, 0.7, 2), new Rect(138, 38, 66, 92), 9, 9);
                dc.Pop();
                break;

            case Shape.Pass:
                dc.PushTransform(TiltPos);
                dc.DrawRoundedRectangle(PaperShadow, null, new Rect(38, 40, 180, 84), 9, 9);
                dc.DrawRoundedRectangle(PaperWhite, Painter.Line(dark, 0.16, 1.2), new Rect(38, 36, 180, 84), 9, 9);
                dc.DrawRoundedRectangle(Painter.Solid(a, 0.85), null, new Rect(46, 44, 62, 12), 4, 4);
                dc.DrawLine(Painter.Line(dark, 0.28, 1.5), new Point(164, 40), new Point(164, 114));
                for (int i = 0; i < 6; i++)
                    dc.DrawRectangle(DarkSlate, null, new Rect(176 + i * 5, 48, i % 2 == 0 ? 2.5 : 1.5, 24));
                dc.Pop();
                break;

            case Shape.Wallet:
                // Embossed credit card edge peeking from inside
                dc.DrawRoundedRectangle(PaperShadow, null, new Rect(32, 46, 192, 68), 11, 11);
                dc.DrawRoundedRectangle(Painter.Grad(ColorsEx.Mix(light, Colors.White, 0.45), ColorsEx.Mix(a, Colors.White, 0.15), 110),
                    Painter.Line(Colors.White, 0.65, 1.4), new Rect(32, 43, 192, 68), 11, 11);
                dc.DrawRoundedRectangle(GoldChip, null, new Rect(50, 54, 26, 18), 4, 4);
                break;

            case Shape.Basket:
                // Peeking geometric produce / parcels inside basket
                dc.DrawEllipse(Painter.Solid(Color.FromRgb(74, 196, 118)), null, new Point(116, 62), 20, 26);
                dc.DrawRoundedRectangle(PaperWhite, Painter.Line(dark, 0.15, 1), new Rect(142, 40, 26, 44), 5, 5);
                dc.DrawRoundedRectangle(Painter.Solid(Color.FromRgb(242, 190, 96)), null, new Rect(174, 34, 24, 50), 10, 10);
                break;

            case Shape.CodeGrid:
                dc.DrawRoundedRectangle(Painter.Solid(Colors.White, 0.24), null, new Rect(28, 56, 200, 30), 8, 8);
                break;
        }
    }

    // Crisp storytelling details clipped cleanly inside the front flap
    public static void DrawFrontInterior(DrawingContext dc, Design d, Color a, Color b, Color dark, Color light, int size)
    {
        bool hi = size >= 48;
        switch (d.Shape)
        {
            case Shape.CodeGrid:
                // Contribution heatmap matrix woven into translucent front
                for (int r = 0; r < 4; r++)
                {
                    for (int c = 0; c < 10; c++)
                    {
                        byte v = CommitMatrix[r, c];
                        double op = v switch { 0 => 0.14, 1 => 0.30, 2 => 0.50, 3 => 0.74, _ => 0.96 };
                        dc.DrawRoundedRectangle(Painter.Solid(Colors.White, op), null, new Rect(29 + c * 20, 98 + r * 20, 14.5, 14.5), 3.6, 3.6);
                    }
                }
                dc.DrawRoundedRectangle(DarkGlass, null, new Rect(84, 130, 88, 22), 7, 7);
                dc.DrawRoundedRectangle(Painter.Solid(light, 0.92), null, new Rect(98, 139, 60, 4.5), 2.2, 2.2);
                break;

            case Shape.Zipper:
                // Interlocking metallic zipper channel + teeth + woven ZIP tag
                dc.DrawRectangle(Painter.Solid(dark, 0.34), null, new Rect(10, 82, 236, 18));
                int step = hi ? 12 : 20;
                for (int x = 18; x < 224; x += step)
                {
                    dc.DrawRoundedRectangle(WhiteHigh, null, new Rect(x, 84, step * 0.45, 7), 1.5, 1.5);
                    dc.DrawRoundedRectangle(WhiteMid, null, new Rect(x + step * 0.48, 91, step * 0.45, 7), 1.5, 1.5);
                }
                dc.DrawRoundedRectangle(WhiteHigh, null, new Rect(28, 108, 42, 20), 5, 5);
                dc.DrawRoundedRectangle(Painter.Solid(dark, 0.85), null, new Rect(36, 115, 26, 6), 2, 2);
                if (hi) dc.DrawLine(StitchPenLight, new Point(24, 206), new Point(232, 206));
                break;

            case Shape.Parcel:
                // Corrugated cardboard ribs + white shipping barcode label
                if (hi)
                {
                    var rib = Painter.Line(dark, 0.12, 1.8);
                    for (int y = 84; y < 220; y += 9) dc.DrawLine(rib, new Point(14, y), new Point(242, y));
                }
                // Minimal handling squares top-left
                var markPen = Painter.Line(dark, 0.50, 2);
                for (int i = 0; i < 3; i++)
                    dc.DrawRoundedRectangle(null, markPen, new Rect(28 + i * 24, 92, 18, 18), 3, 3);
                // Crisp shipping barcode label right side
                dc.DrawRoundedRectangle(PaperWhite, Painter.Line(dark, 0.18, 1.2), new Rect(144, 104, 84, 86), 9, 9);
                dc.DrawRoundedRectangle(DarkSlate, null, new Rect(154, 114, 18, 18), 4, 4);
                dc.DrawRoundedRectangle(Painter.Solid(dark, 0.72), null, new Rect(178, 116, 40, 6), 3, 3);
                dc.DrawRoundedRectangle(Painter.Solid(dark, 0.34), null, new Rect(178, 126, 28, 4.5), 2, 2);
                for (int i = 0; i < 11; i++)
                    dc.DrawRectangle(DarkSlate, null, new Rect(154 + i * 6, 152, i % 3 == 0 ? 3.8 : 2, 26));
                break;

            case Shape.Spiral:
                // Ruled notebook lines + ink scribble bars
                var rulePen = Painter.Line(dark, 0.22, 1.8);
                for (int y = 114; y < 214; y += 22) dc.DrawLine(rulePen, new Point(26, y), new Point(230, y));
                dc.DrawRoundedRectangle(Painter.Solid(Color.FromRgb(42, 86, 198), 0.72), null, new Rect(132, 128, 80, 6), 3, 3);
                dc.DrawRoundedRectangle(Painter.Solid(Color.FromRgb(42, 86, 198), 0.45), null, new Rect(146, 150, 56, 5), 2.5, 2.5);
                break;

            case Shape.Crop:
                // Dashed crop marquee + 4 corner handles + dark dimension pill
                dc.DrawRoundedRectangle(WhiteSoft, CropPen, new Rect(58, 98, 140, 82), 5, 5);
                foreach (var pt in new Point[] { new(54, 94), new(194, 94), new(54, 176), new(194, 176) })
                    dc.DrawRoundedRectangle(Brushes.White, null, new Rect(pt.X, pt.Y, 9, 9), 2, 2);
                dc.DrawRoundedRectangle(DarkGlass, null, new Rect(92, 172, 72, 20), 6, 6);
                dc.DrawRoundedRectangle(WhiteHigh, null, new Rect(106, 180, 44, 4), 2, 2);
                // Minimal scissors mark top-left of marquee
                dc.DrawEllipse(null, Painter.Line(Colors.White, 0.95, 2.6), new Point(68, 92), 6, 6);
                dc.DrawEllipse(null, Painter.Line(Colors.White, 0.95, 2.6), new Point(68, 108), 6, 6);
                dc.DrawLine(Painter.Line(Colors.White, 0.95, 2.6), new Point(74, 94), new Point(92, 108));
                dc.DrawLine(Painter.Line(Colors.White, 0.95, 2.6), new Point(74, 106), new Point(92, 92));
                break;

            case Shape.Kintsugi:
                // Soft frosted milky sheen + horizontal editorial lines
                dc.DrawRectangle(WhiteSheen, null, new Rect(10, 82, 236, 146));
                dc.DrawLine(Painter.Line(Colors.White, 0.72, 2.4), new Point(26, 94), new Point(230, 94));
                dc.DrawRoundedRectangle(Painter.Solid(Colors.White, 0.78), null, new Rect(30, 180, 78, 8), 4, 4);
                dc.DrawRoundedRectangle(Painter.Solid(Colors.White, 0.44), null, new Rect(30, 194, 48, 6), 3, 3);
                break;

            case Shape.Clapper:
                // Classic angled black-and-white cinema slate bar at top of front flap
                dc.DrawRectangle(DarkSlate, null, new Rect(10, 68, 236, 36));
                foreach (var stripe in ClapperStripes) dc.DrawGeometry(PaperWhite, null, stripe);
                dc.DrawLine(Painter.Line(Colors.White, 0.35, 2), new Point(26, 138), new Point(230, 138));
                dc.DrawLine(Painter.Line(Colors.White, 0.25, 2), new Point(26, 174), new Point(230, 174));
                dc.DrawLine(Painter.Line(Colors.White, 0.25, 2), new Point(128, 138), new Point(128, 174));
                break;

            case Shape.Vinyl:
                // Subtle album sleeve spine highlight + catalog dot
                dc.DrawRectangle(Painter.Solid(Colors.White, 0.24), null, new Rect(10, 68, 16, 160));
                dc.DrawRoundedRectangle(Painter.Solid(Colors.White, 0.65), null, new Rect(40, 182, 74, 8), 4, 4);
                dc.DrawRoundedRectangle(Painter.Solid(Colors.White, 0.36), null, new Rect(40, 196, 46, 5.5), 2.7, 2.7);
                break;

            case Shape.Polaroid:
                // Iconic rainbow instant-camera accent stripe along left center
                dc.DrawRectangle(Painter.Solid(Color.FromRgb(255, 92, 92)), null, new Rect(34, 68, 8, 160));
                dc.DrawRectangle(Painter.Solid(Color.FromRgb(255, 198, 64)), null, new Rect(42, 68, 8, 160));
                dc.DrawRectangle(Painter.Solid(Color.FromRgb(74, 212, 132)), null, new Rect(50, 68, 8, 160));
                dc.DrawRectangle(Painter.Solid(Color.FromRgb(68, 164, 255)), null, new Rect(58, 68, 8, 160));
                break;

            case Shape.PaletteDeck:
                // Crisp Pantone-style bottom white footer band
                dc.DrawRectangle(PaperWhite, null, new Rect(10, 174, 236, 54));
                dc.DrawRoundedRectangle(DarkSlate, null, new Rect(28, 188, 72, 9), 4.5, 4.5);
                dc.DrawRoundedRectangle(Painter.Solid(dark, 0.35), null, new Rect(28, 203, 46, 5.5), 2.7, 2.7);
                dc.DrawEllipse(Painter.Solid(a), null, new Point(212, 198), 11, 11);
                break;

            case Shape.Tape:
                // Recessed cassette deck window with twin spoked tape reels
                dc.DrawRoundedRectangle(DarkGlass, Painter.Line(Colors.White, 0.24, 1.5), new Rect(34, 96, 188, 76), 14, 14);
                dc.DrawRoundedRectangle(Painter.Solid(Colors.White, 0.14), null, new Rect(98, 118, 60, 32), 6, 6);
                foreach (double cx in new[] { 78d, 178d })
                {
                    dc.DrawEllipse(Painter.Solid(Colors.White, 0.90), null, new Point(cx, 134), 19, 19);
                    dc.DrawEllipse(DarkSlate, null, new Point(cx, 134), 8, 8);
                }
                dc.DrawRoundedRectangle(Painter.Solid(dark, 0.45), null, new Rect(52, 188, 152, 26), 8, 8);
                break;

            case Shape.Sketch:
                // Drafting ruler ticks across top seam + diagonal drafting pencil
                for (int x = 24; x < 232; x += 12)
                    dc.DrawLine(Painter.Line(dark, 0.40, 1.8), new Point(x, 68), new Point(x, x % 36 == 0 ? 88 : 80));
                dc.PushTransform(PencilTilt);
                dc.DrawRoundedRectangle(Painter.Solid(Colors.Black, 0.22), null, new Rect(106, 138, 128, 20), 6, 6);
                dc.DrawRoundedRectangle(Painter.Grad(Color.FromRgb(255, 204, 72), Color.FromRgb(226, 154, 24), 90), null, new Rect(106, 135, 112, 18), 4, 4);
                dc.DrawRoundedRectangle(CoralRed, null, new Rect(212, 135, 18, 18), 4, 4);
                dc.DrawGeometry(PaperCream, null, PencilTip);
                dc.DrawGeometry(DarkSlate, null, PencilLead);
                dc.Pop();
                break;

            case Shape.Pass:
                // Perforated pocket lip + subtle destination flight path line
                dc.DrawLine(StitchPenLight, new Point(24, 92), new Point(232, 92));
                dc.DrawEllipse(WhiteHigh, null, new Point(56, 152), 7, 7);
                dc.DrawEllipse(WhiteHigh, null, new Point(200, 152), 7, 7);
                dc.DrawLine(CropPen, new Point(66, 152), new Point(190, 152));
                dc.DrawRoundedRectangle(WhiteMid, null, new Rect(44, 182, 54, 7), 3.5, 3.5);
                dc.DrawRoundedRectangle(WhiteMid, null, new Rect(158, 182, 54, 7), 3.5, 3.5);
                break;

            case Shape.Wallet:
                // Saddle-stitched front card pocket + metallic snap stud
                dc.DrawRoundedRectangle(null, StitchPenLight, new Rect(22, 80, 212, 136), 16, 16);
                dc.DrawRoundedRectangle(Painter.Solid(dark, 0.28), null, new Rect(26, 134, 204, 62), 14, 14);
                dc.DrawEllipse(MetalSilver, Painter.Line(dark, 0.35, 1.8), new Point(128, 110), 11, 11);
                break;

            case Shape.Basket:
                // Perforated market basket ventilation slots
                var slot = Painter.Solid(dark, 0.34);
                for (int r = 0; r < 4; r++)
                    for (int c = 0; c < 10; c++)
                        dc.DrawRoundedRectangle(slot, null, new Rect(31 + c * 20, 112 + r * 24, 10, 15), 4, 4);
                break;

            case Shape.Calendar:
                // Top tinted header band + crisp 4x3 date grid
                dc.DrawRectangle(Painter.Solid(dark, 0.32), null, new Rect(10, 68, 236, 36));
                for (int r = 0; r < 3; r++)
                    for (int c = 0; c < 5; c++)
                    {
                        bool today = r == 1 && c == 2;
                        dc.DrawRoundedRectangle(today ? PaperWhite : WhiteSoft, null, new Rect(36 + c * 38, 118 + r * 30, 26, 20), 5, 5);
                    }
                break;

            case Shape.Blueprint:
                // Technical architectural drafting grid + registration brackets + title box
                var gridPen = Painter.Line(Colors.White, 0.22, 1.3);
                for (int x = 32; x < 236; x += 28) dc.DrawLine(gridPen, new Point(x, 70), new Point(x, 224));
                for (int y = 92; y < 224; y += 28) dc.DrawLine(gridPen, new Point(14, y), new Point(242, y));
                dc.DrawRoundedRectangle(null, Painter.Line(Colors.White, 0.72, 2.2), new Rect(34, 94, 110, 82), 3, 3);
                dc.DrawEllipse(null, Painter.Line(Colors.White, 0.72, 2), new Point(89, 135), 24, 24);
                dc.DrawRoundedRectangle(Painter.Solid(Colors.White, 0.16), Painter.Line(Colors.White, 0.65, 1.6), new Rect(156, 172, 68, 36), 3, 3);
                break;

            case Shape.LibraryBook:
                // Debossed hardcover spine groove on left + gold foil title rules
                dc.DrawRectangle(Painter.Solid(dark, 0.36), null, new Rect(12, 60, 34, 168));
                dc.DrawLine(Painter.Line(Colors.White, 0.35, 2), new Point(46, 60), new Point(46, 228));
                dc.DrawRoundedRectangle(GoldChip, null, new Rect(74, 112, 128, 10), 5, 5);
                dc.DrawRoundedRectangle(Painter.Solid(Colors.White, 0.55), null, new Rect(74, 132, 86, 6), 3, 3);
                dc.DrawLine(Painter.Line(Color.FromRgb(254, 224, 130), 0.75, 2), new Point(74, 190), new Point(206, 190));
                break;

            case Shape.Terminal:
                // macOS/studio window chrome dots + glowing >_ shell prompt
                dc.DrawEllipse(CoralRed, null, new Point(36, 92), 6.5, 6.5);
                dc.DrawEllipse(Painter.Solid(Color.FromRgb(255, 196, 62)), null, new Point(56, 92), 6.5, 6.5);
                dc.DrawEllipse(Painter.Solid(Color.FromRgb(64, 214, 118)), null, new Point(76, 92), 6.5, 6.5);
                dc.DrawLine(Painter.Line(Colors.White, 0.14, 1.5), new Point(14, 110), new Point(242, 110));
                dc.DrawGeometry(null, PromptPen, PromptChevron);
                dc.DrawRoundedRectangle(Painter.Solid(light, 0.95), null, new Rect(92, 170, 48, 9), 4.5, 4.5);
                break;

            case Shape.Circuit:
                // Luminous copper/gold PCB traces + central recessed IC die
                var trace = Painter.Line(Colors.White, 0.62, 2.8);
                dc.DrawLine(trace, new Point(26, 122), new Point(92, 122));
                dc.DrawLine(trace, new Point(26, 168), new Point(92, 168));
                dc.DrawLine(trace, new Point(164, 122), new Point(230, 122));
                dc.DrawLine(trace, new Point(164, 168), new Point(230, 168));
                dc.DrawLine(trace, new Point(128, 72), new Point(128, 108));
                dc.DrawLine(trace, new Point(128, 182), new Point(128, 218));
                foreach (var pt in new Point[] { new(40, 122), new(40, 168), new(216, 122), new(216, 168) })
                    dc.DrawEllipse(GoldChip, null, pt, 5.5, 5.5);
                dc.DrawRoundedRectangle(DarkGlass, Painter.Line(Colors.White, 0.65, 2), new Rect(92, 108, 72, 74), 11, 11);
                dc.DrawRoundedRectangle(GoldChip, null, new Rect(112, 128, 32, 34), 5, 5);
                break;

            case Shape.Server:
                // Dual rackmount unit bays with ventilation slots + glowing status LEDs
                foreach (double y in new[] { 98d, 154d })
                {
                    dc.DrawRoundedRectangle(DarkGlass, Painter.Line(Colors.White, 0.22, 1.4), new Rect(26, y, 204, 42), 10, 10);
                    dc.DrawEllipse(Painter.Solid(Color.FromRgb(64, 232, 148)), null, new Point(46, y + 21), 6, 6);
                    dc.DrawEllipse(Painter.Solid(Color.FromRgb(86, 186, 255)), null, new Point(66, y + 21), 5, 5);
                    for (int i = 0; i < 6; i++)
                        dc.DrawRoundedRectangle(Painter.Solid(Colors.White, 0.24), null, new Rect(124 + i * 16, y + 12, 8, 18), 3, 3);
                }
                break;

            case Shape.Cartridge:
                // Molded grip ribs + recessed cartridge sticker bay + bottom notch arrow
                for (int y = 78; y <= 94; y += 8)
                    dc.DrawLine(Painter.Line(dark, 0.35, 3), new Point(30, y), new Point(226, y));
                dc.DrawRoundedRectangle(Painter.Solid(dark, 0.26), null, new Rect(36, 110, 184, 82), 12, 12);
                dc.DrawRoundedRectangle(Painter.Grad(Colors.White, light, 130), null, new Rect(42, 116, 172, 70), 9, 9);
                dc.DrawRoundedRectangle(Painter.Solid(a), null, new Rect(54, 128, 62, 46), 7, 7);
                dc.DrawRoundedRectangle(Painter.Solid(dark, 0.65), null, new Rect(128, 136, 70, 9), 4, 4);
                dc.DrawRoundedRectangle(Painter.Solid(dark, 0.35), null, new Rect(128, 152, 48, 6), 3, 3);
                dc.DrawGeometry(Painter.Solid(dark, 0.45), null, CartArrow);
                break;

            case Shape.ShieldVault:
                // Armored recessed hexagonal lock cylinder + keyhole
                dc.DrawGeometry(Painter.Solid(dark, 0.34), Painter.Line(Colors.White, 0.55, 2.4), ShieldHex);
                dc.DrawEllipse(WhiteHigh, null, new Point(128, 138), 10, 10);
                dc.DrawRoundedRectangle(WhiteHigh, null, new Rect(123, 144, 10, 20), 4, 4);
                foreach (var pt in new Point[] { new(32, 92), new(224, 92), new(32, 204), new(224, 204) })
                    dc.DrawEllipse(Painter.Solid(Colors.White, 0.38), null, pt, 4.5, 4.5);
                break;

            case Shape.CloudDock:
                // Layered translucent frosted cloud + dual sync indicator pills
                dc.DrawGeometry(Painter.Solid(Colors.White, 0.34), Painter.Line(Colors.White, 0.80, 2.2), CloudBody);
                dc.DrawRoundedRectangle(WhiteHigh, null, new Rect(98, 192, 60, 7), 3.5, 3.5);
                break;

            case Shape.Briefcase:
                // Structured executive center seam + twin metallic latch clasps
                dc.DrawLine(Painter.Line(dark, 0.36, 3), new Point(12, 118), new Point(244, 118));
                dc.DrawLine(Painter.Line(Colors.White, 0.32, 1.5), new Point(12, 121), new Point(244, 121));
                foreach (double x in new[] { 54d, 174d })
                {
                    dc.DrawRoundedRectangle(Painter.Solid(dark, 0.35), null, new Rect(x, 106, 28, 32), 6, 6);
                    dc.DrawRoundedRectangle(MetalSilver, Painter.Line(dark, 0.35, 1.4), new Rect(x + 2, 104, 24, 28), 5, 5);
                }
                break;

            case Shape.Airmail:
                // Crisp diagonal red/blue postal border bars + postage stamp top-right
                for (int x = 18; x < 232; x += 28)
                {
                    var br = (x / 28) % 2 == 0 ? CoralRed : AirBlue;
                    dc.DrawRoundedRectangle(br, null, new Rect(x, 76, 16, 7), 2, 2);
                    dc.DrawRoundedRectangle(br, null, new Rect(x, 212, 16, 7), 2, 2);
                }
                dc.DrawRoundedRectangle(PaperWhite, Painter.Line(dark, 0.25, 1.5), new Rect(176, 100, 46, 54), 5, 5);
                dc.DrawRoundedRectangle(Painter.Grad(a, b, 130), null, new Rect(183, 107, 32, 40), 3, 3);
                dc.DrawRoundedRectangle(Painter.Solid(Colors.White, 0.60), null, new Rect(34, 152, 92, 8), 4, 4);
                dc.DrawRoundedRectangle(Painter.Solid(Colors.White, 0.36), null, new Rect(34, 168, 66, 6), 3, 3);
                break;

            case Shape.LabFlask:
                // Translucent liquid wave + graduated laboratory measurement ticks
                dc.DrawGeometry(Painter.Solid(Colors.White, 0.26), Painter.Line(Colors.White, 0.65, 2), FlaskWave);
                dc.DrawEllipse(Painter.Solid(Colors.White, 0.55), null, new Point(88, 192), 7, 7);
                dc.DrawEllipse(Painter.Solid(Colors.White, 0.42), null, new Point(114, 178), 4.5, 4.5);
                for (int i = 0; i < 6; i++)
                {
                    double y = 94 + i * 20;
                    double w = i % 2 == 0 ? 28 : 16;
                    dc.DrawLine(Painter.Line(Colors.White, 0.72, 2.4), new Point(230 - w, y), new Point(230, y));
                }
                break;

            case Shape.Botanical:
                // Kraft paper belly band + pressed translucent botanical leaf
                dc.DrawRectangle(Painter.Solid(dark, 0.20), null, new Rect(10, 120, 236, 56));
                dc.DrawGeometry(Painter.Solid(Colors.White, 0.34), Painter.Line(Colors.White, 0.78, 2), LeafShape);
                dc.DrawLine(Painter.Line(Colors.White, 0.78, 2), new Point(86, 184), new Point(168, 108));
                break;

            case Shape.Capsule:
                // Dual-tone pill divider + recessed frosted pill window
                dc.DrawRectangle(Painter.Solid(Colors.White, 0.16), null, new Rect(128, 68, 118, 160));
                dc.DrawRoundedRectangle(Painter.Solid(dark, 0.26), WhiteHairline, new Rect(54, 124, 148, 48), 24, 24);
                dc.DrawRoundedRectangle(WhiteHigh, null, new Rect(66, 136, 52, 24), 12, 12);
                break;

            case Shape.Origami:
                // Geometric folded-paper crease facets
                dc.DrawGeometry(WhiteSheen, null, OrigamiFacet);
                dc.DrawGeometry(Painter.Solid(dark, 0.28), null, OrigamiCrease);
                dc.DrawLine(Painter.Line(Colors.White, 0.55, 1.8), new Point(186, 66), new Point(118, 228));
                break;
        }
    }

    // 3D physical hardware drawn unclipped so it wraps cleanly over the top folder lip
    public static void DrawFrontOverlay(DrawingContext dc, Design d, Color a, Color b, Color dark, Color light, int size)
    {
        switch (d.Shape)
        {
            case Shape.Zipper:
                // Metallic zipper slider + teardrop pull hanging below seam
                dc.DrawRoundedRectangle(Painter.Solid(dark, 0.34), null, new Rect(192, 81, 24, 24), 6, 6);
                dc.DrawRoundedRectangle(MetalSilver, Painter.Line(dark, 0.35, 1.5), new Rect(192, 78, 24, 22), 6, 6);
                dc.DrawRoundedRectangle(MetalSilver, Painter.Line(dark, 0.35, 1.5), new Rect(197, 94, 14, 30), 7, 7);
                dc.DrawEllipse(Painter.Solid(a), null, new Point(204, 114), 3.6, 3.6);
                break;

            case Shape.Parcel:
                // Translucent packing tape folded over top seam
                dc.DrawGeometry(Painter.Solid(Color.FromRgb(255, 246, 228), 0.44), Painter.Line(Colors.White, 0.45, 1.2), PackingTape);
                break;

            case Shape.Spiral:
                // Metallic wire-O spiral notebook rings binding the top lip
                int count = size >= 48 ? 10 : 6;
                double span = 192.0 / (count - 1);
                for (int i = 0; i < count; i++)
                {
                    double x = 32 + i * span;
                    dc.DrawEllipse(Painter.Solid(dark, 0.52), null, new Point(x, 78), 4.5, 4.5);
                    dc.DrawRoundedRectangle(MetalSilver, Painter.Line(dark, 0.25, 1), new Rect(x - 3.2, 54, 6.4, 26), 3.2, 3.2);
                }
                break;

            case Shape.Basket:
                // Curved chrome shopping basket handle bar across upper lip
                dc.DrawGeometry(null, BasketHandlePen, BasketHandle);
                dc.DrawRoundedRectangle(Painter.Solid(dark, 0.45), null, new Rect(104, 89, 48, 14), 7, 7);
                break;

            case Shape.Calendar:
                // Twin top flip-calendar binder rings
                foreach (double x in new[] { 78d, 178d })
                {
                    dc.DrawEllipse(Painter.Solid(dark, 0.48), null, new Point(x, 82), 8, 8);
                    dc.DrawRoundedRectangle(MetalSilver, Painter.Line(dark, 0.35, 1.5), new Rect(x - 6, 48, 12, 36), 6, 6);
                }
                break;

            case Shape.LibraryBook:
                // Woven satin bookmark ribbon draped over the top edge
                dc.DrawGeometry(CoralRed, Painter.Line(Colors.White, 0.35, 1.2), BookmarkRibbon);
                break;
        }
    }
}
