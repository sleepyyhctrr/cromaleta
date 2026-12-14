using System.Windows;
using System.Windows.Media;

namespace Studio.Art;

// Clean-room tactile 3D-shaded physical folder architectures (Vault, Folio, Pouch, Tray, Satchel, Clip, Buckle, Prism).
// All geometries are frozen once and dynamically adapt to any Design color, gradient, material, and resolution.
internal static class CraftModels
{
    private static T Freeze<T>(T item) where T : Freezable { item.Freeze(); return item; }

    // 1. Vault: Machined metallic case with recessed top-right cutaway notch & status bar
    private static readonly Geometry VaultBack = Freeze(Geometry.Parse(
        "M 14,50 Q 14,28 36,28 H 102 Q 112,28 119,36 L 134,54 H 222 Q 242,54 242,74 V 208 Q 242,226 222,226 H 34 Q 14,226 14,208 Z"));
    private static readonly Geometry VaultFront = Freeze(Geometry.Parse(
        "M 10,88 Q 10,70 28,70 H 164 Q 174,70 179,78 L 185,89 Q 190,97 200,97 H 214 Q 224,97 229,88 L 233,80 Q 237,72 244,76 Q 246,79 246,88 V 206 Q 246,228 224,228 H 32 Q 10,228 10,206 Z"));

    // 2. Folio: Tilted executive portfolio with dual peeking paper sheets & diagonal corner index tape
    private static readonly Geometry FolioBack = Freeze(Geometry.Parse(
        "M 16,46 Q 16,28 34,28 H 96 Q 106,28 114,36 L 130,52 H 224 Q 240,52 240,68 V 208 Q 240,224 224,224 H 32 Q 16,224 16,208 Z"));
    private static readonly Geometry FolioFront = Freeze(Geometry.Parse(
        "M 12,102 Q 12,86 28,84 L 228,72 Q 244,71 244,87 V 206 Q 244,228 222,228 H 34 Q 12,228 12,206 Z"));

    // 3. Pouch: Sculpted leather folder with arched wave top lip, saddle stitching & debossed oval medallion
    private static readonly Geometry PouchBack = Freeze(Geometry.Parse(
        "M 14,48 Q 14,28 34,28 H 98 Q 108,28 116,36 L 132,52 H 222 Q 242,52 242,72 V 208 Q 242,226 222,226 H 34 Q 14,226 14,208 Z"));
    private static readonly Geometry PouchFront = Freeze(Geometry.Parse(
        "M 10,100 Q 10,82 28,80 Q 74,76 128,66 Q 182,76 228,80 Q 246,82 246,100 V 206 Q 246,228 224,228 H 32 Q 10,228 10,206 Z"));
    private static readonly Geometry PouchStitch = Freeze(Geometry.Parse(
        "M 20,104 Q 20,90 34,89 Q 78,85 128,76 Q 178,85 222,89 Q 236,90 236,104 V 202 Q 236,218 220,218 H 36 Q 20,218 20,202 Z"));

    // 4. Tray: Centered-tab archive folder with peeking sheet & recessed pill pull handle
    private static readonly Geometry TrayBack = Freeze(Geometry.Parse(
        "M 16,66 Q 16,52 30,52 H 90 L 104,32 Q 109,26 117,26 H 139 Q 147,26 152,32 L 166,52 H 226 Q 240,52 240,66 V 208 Q 240,226 222,226 H 34 Q 16,226 16,208 Z"));
    private static readonly Geometry TrayFront = Freeze(Geometry.Parse(
        "M 10,94 Q 10,76 28,76 H 228 Q 246,76 246,94 V 206 Q 246,228 224,228 H 32 Q 10,228 10,206 Z"));

    // 5. Satchel: Document portfolio with central snap-clasp strap & folded right corner accent
    private static readonly Geometry SatchelBack = Freeze(Geometry.Parse(
        "M 14,50 Q 14,32 32,32 H 176 L 194,24 Q 202,21 210,24 L 228,32 Q 242,36 242,54 V 208 Q 242,226 224,226 H 32 Q 14,226 14,208 Z"));
    private static readonly Geometry SatchelFront = Freeze(Geometry.Parse(
        "M 10,88 Q 10,72 26,72 H 230 Q 246,72 246,88 V 206 Q 246,228 224,228 H 32 Q 10,228 10,206 Z"));
    private static readonly Geometry SatchelCorner = Freeze(Geometry.Parse("M 246,134 L 210,162 L 246,192 Z"));
    private static readonly Geometry SatchelPocket = Freeze(Geometry.Parse("M 246,138 L 218,162 L 246,186 Z"));

    // 6. Clip: Crisp sculpted portfolio gripped by a 3D metallic teardrop binder clip + left seal tab
    private static readonly Geometry ClipBack = Freeze(Geometry.Parse(
        "M 16,52 Q 16,32 36,32 H 102 Q 112,32 120,40 L 134,54 H 222 Q 240,54 240,72 V 208 Q 240,226 222,226 H 34 Q 16,226 16,208 Z"));
    private static readonly Geometry ClipFront = Freeze(Geometry.Parse(
        "M 12,86 Q 12,70 28,70 H 228 Q 244,70 244,86 V 208 Q 244,228 224,228 H 32 Q 12,228 12,208 Z"));
    private static readonly Geometry ClipLoop = Freeze(Geometry.Parse(
        "M 128,38 C 148,38 156,58 160,118 C 162,146 148,162 128,162 C 108,162 94,146 96,118 C 100,58 108,38 128,38 Z"));
    private static readonly Geometry ClipBody = Freeze(new CombinedGeometry(GeometryCombineMode.Exclude, ClipLoop,
        Freeze(Geometry.Parse("M 128,52 C 138,52 143,68 145,104 C 146,114 139,120 128,120 C 117,120 110,114 111,104 C 113,68 118,52 128,52 Z"))));

    // 7. Buckle: Executive strap folio with central stitched vertical belt & keeper loop
    private static readonly Geometry BuckleBack = Freeze(Geometry.Parse(
        "M 14,48 Q 14,28 34,28 H 96 Q 106,28 114,36 L 130,52 H 222 Q 242,52 242,72 V 208 Q 242,226 222,226 H 34 Q 14,226 14,208 Z"));
    private static readonly Geometry BuckleFront = Freeze(Geometry.Parse(
        "M 10,86 Q 10,70 26,70 H 230 Q 246,70 246,86 V 206 Q 246,228 224,228 H 32 Q 10,228 10,206 Z"));

    // 8. Prism: Signature architectural faceted case with floating frosted inner card
    private static readonly Geometry PrismBack = Freeze(Geometry.Parse(
        "M 14,50 L 32,30 H 104 L 128,54 H 224 L 242,72 V 210 L 224,226 H 32 L 14,210 Z"));
    private static readonly Geometry PrismFront = Freeze(Geometry.Parse(
        "M 10,92 L 28,74 H 228 L 246,92 V 208 L 226,228 H 30 L 10,208 Z"));
    private static readonly Geometry PrismFacet = Freeze(Geometry.Parse(
        "M 10,92 L 28,74 H 136 L 78,228 H 30 L 10,208 Z"));

    private static readonly DashStyle StitchStyle = Freeze(new DashStyle([4.5, 4.5], 0));
    private static readonly RotateTransform FolioSheetTilt = Freeze(new RotateTransform(-2.2, 128, 90));
    private static readonly RotateTransform FolioTapeTilt = Freeze(new RotateTransform(-26, 206, 112));
    private static readonly RotateTransform PrismCardTilt = Freeze(new RotateTransform(2.4, 128, 95));
    private static readonly TranslateTransform ClipShadowShift = Freeze(new TranslateTransform(3, 5));

    private static readonly Brush PaperShadow = Painter.Solid(Colors.Black, 0.20);
    private static readonly Brush PaperBright = Painter.Solid(Color.FromRgb(252, 251, 248));
    private static readonly Brush PaperWarm = Painter.Solid(Color.FromRgb(236, 232, 224));
    private static readonly Brush ClipMetal = Painter.Grad(Color.FromRgb(248, 250, 255), Color.FromRgb(186, 194, 212), 125);
    private static readonly Pen ClipEdge = Freeze(new Pen(Painter.Solid(Color.FromRgb(96, 104, 124), 0.55), 2.2));
    private static readonly Brush RivetFill = Painter.Grad(Colors.White, Color.FromRgb(204, 210, 224), 120);
    private static readonly Pen RivetEdge = Freeze(new Pen(Painter.Solid(Color.FromRgb(115, 124, 144), 0.6), 1.8));
    private static readonly Brush TapeFill = Painter.Grad(Color.FromRgb(252, 245, 224), Color.FromRgb(234, 216, 174), 90);
    private static readonly Pen TapeEdge = Freeze(new Pen(Painter.Solid(Colors.White, 0.45), 1));
    private static readonly Brush PrismFacetFill = Painter.Grad(Color.FromArgb(62, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 120);
    private static readonly Brush PrismBarFill = Painter.Grad(Color.FromArgb(220, 255, 255, 255), Color.FromArgb(90, 255, 255, 255), 0);

    public static (Geometry Back, Geometry Front) GetGeometries(Shape shape) => shape switch
    {
        Shape.Vault => (VaultBack, VaultFront),
        Shape.Folio => (FolioBack, FolioFront),
        Shape.Pouch => (PouchBack, PouchFront),
        Shape.Tray => (TrayBack, TrayFront),
        Shape.Satchel => (SatchelBack, SatchelFront),
        Shape.Clip => (ClipBack, ClipFront),
        Shape.Buckle => (BuckleBack, BuckleFront),
        Shape.Prism => (PrismBack, PrismFront),
        _ => (VaultBack, VaultFront)
    };

    public static void DrawBackDetails(DrawingContext dc, Design d, Color a, Color b, Color dark, Color light)
    {
        switch (d.Shape)
        {
            case Shape.Folio:
                dc.DrawRoundedRectangle(PaperShadow, null, new Rect(27, 57, 202, 110), 8, 8);
                dc.DrawRoundedRectangle(PaperWarm, null, new Rect(28, 55, 198, 108), 8, 8);
                dc.PushTransform(FolioSheetTilt);
                dc.DrawRoundedRectangle(PaperShadow, null, new Rect(26, 65, 204, 105), 8, 8);
                dc.DrawRoundedRectangle(PaperBright, Painter.Line(dark, 0.14, 1.2), new Rect(26, 63, 204, 105), 8, 8);
                dc.Pop();
                break;

            case Shape.Tray:
                dc.DrawRoundedRectangle(PaperShadow, null, new Rect(26, 60, 204, 106), 10, 10);
                dc.DrawRoundedRectangle(PaperBright, null, new Rect(26, 58, 204, 106), 10, 10);
                break;

            case Shape.Satchel:
                dc.DrawRoundedRectangle(PaperShadow, null, new Rect(24, 54, 196, 104), 9, 9);
                dc.DrawRoundedRectangle(PaperBright, null, new Rect(24, 52, 194, 104), 9, 9);
                break;

            case Shape.Buckle:
                dc.DrawRoundedRectangle(PaperShadow, null, new Rect(24, 58, 208, 104), 8, 8);
                dc.DrawRoundedRectangle(PaperBright, null, new Rect(24, 56, 208, 104), 8, 8);
                break;

            case Shape.Prism:
                dc.PushTransform(PrismCardTilt);
                dc.DrawRoundedRectangle(Painter.Solid(Colors.Black, 0.22), null, new Rect(36, 54, 184, 100), 8, 8);
                dc.DrawRoundedRectangle(Painter.Grad(Colors.White, ColorsEx.Mix(light, Colors.White, 0.65), 110),
                    Painter.Line(Colors.White, 0.85, 1.5), new Rect(36, 51, 184, 100), 8, 8);
                dc.Pop();
                break;

            case Shape.Clip:
                dc.DrawRoundedRectangle(Painter.Solid(dark, 0.16), null, new Rect(26, 60, 204, 96), 8, 8);
                dc.DrawRoundedRectangle(PaperBright, null, new Rect(26, 58, 204, 96), 8, 8);
                break;

            case Shape.Vault:
                dc.DrawRoundedRectangle(Painter.Solid(dark, 0.50), null, new Rect(22, 60, 212, 54), 10, 10);
                break;
        }
    }

    // Details clipped cleanly inside the front panel silhouette
    public static void DrawFrontInterior(DrawingContext dc, Design d, Color a, Color b, Color dark, Color light, int size)
    {
        bool hi = size >= 48;
        switch (d.Shape)
        {
            case Shape.Vault:
                dc.DrawRectangle(Painter.Grad(Color.FromArgb(40, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90),
                    null, new Rect(10, 70, 236, 36));
                dc.DrawRoundedRectangle(Painter.Solid(dark, 0.42), null, new Rect(182, 104, 42, 12), 6, 6);
                dc.DrawRoundedRectangle(Painter.Grad(ColorsEx.Mix(light, Colors.White, 0.5), a, 90),
                    Painter.Line(Colors.White, 0.55, 1.1), new Rect(183, 102, 40, 11), 5.5, 5.5);
                if (hi) dc.DrawLine(Painter.Line(Colors.White, 0.22, 1.4), new Point(26, 214), new Point(230, 214));
                break;

            case Shape.Folio:
                dc.PushTransform(FolioTapeTilt);
                dc.DrawRoundedRectangle(Painter.Solid(dark, 0.24), null, new Rect(184, 106, 44, 15), 3, 3);
                dc.DrawRoundedRectangle(TapeFill, TapeEdge, new Rect(184, 103, 44, 15), 3, 3);
                dc.Pop();
                break;

            case Shape.Pouch:
                if (hi)
                {
                    var stitchPen = Freeze(new Pen(Painter.Solid(dark, 0.42), 2.1) { DashStyle = StitchStyle, DashCap = PenLineCap.Round });
                    dc.DrawGeometry(null, stitchPen, PouchStitch);
                }
                dc.DrawEllipse(Painter.Solid(dark, 0.34), null, new Point(128, 169), 26, 15);
                dc.DrawEllipse(Painter.Grad(ColorsEx.Mix(a, dark, 0.25), ColorsEx.Mix(b, light, 0.18), 90),
                    Painter.Line(light, 0.46, 2.1), new Point(128, 167), 24, 13.5);
                break;

            case Shape.Tray:
                dc.DrawRoundedRectangle(Painter.Solid(dark, 0.38), null, new Rect(90, 158, 76, 22), 11, 11);
                dc.DrawRoundedRectangle(Painter.Grad(ColorsEx.Mix(light, Colors.White, 0.72), ColorsEx.Mix(light, a, 0.25), 90),
                    Painter.Line(dark, 0.28, 1.6), new Rect(92, 160, 72, 18), 9, 9);
                break;

            case Shape.Satchel:
                dc.DrawGeometry(Painter.Solid(dark, 0.22), null, SatchelCorner);
                dc.DrawGeometry(Painter.Grad(Colors.White, light, 135), null, SatchelPocket);
                break;

            case Shape.Prism:
                dc.DrawGeometry(PrismFacetFill, null, PrismFacet);
                dc.DrawRoundedRectangle(PrismBarFill, null, new Rect(38, 82, 180, 5.5), 2.75, 2.75);
                break;
        }
    }

    // 3D hardware (clasps, straps, binder clips) drawn unclipped so they physically wrap over the top folder edge
    public static void DrawFrontOverlay(DrawingContext dc, Design d, Color a, Color b, Color dark, Color light, int size)
    {
        bool hi = size >= 48;
        switch (d.Shape)
        {
            case Shape.Satchel:
                dc.DrawRoundedRectangle(Painter.Solid(dark, 0.34), null, new Rect(106, 62, 46, 108), 16, 16);
                dc.DrawRoundedRectangle(Painter.Grad(ColorsEx.Mix(a, Colors.White, 0.14), b, 90),
                    Painter.Line(light, 0.55, 1.8), new Rect(107, 58, 42, 104), 15, 15);
                if (hi)
                {
                    var sp = Freeze(new Pen(Painter.Solid(dark, 0.34), 1.6) { DashStyle = StitchStyle });
                    dc.DrawLine(sp, new Point(114, 70), new Point(114, 148));
                    dc.DrawLine(sp, new Point(142, 70), new Point(142, 148));
                }
                dc.DrawEllipse(Painter.Solid(dark, 0.42), null, new Point(128, 138), 16, 16);
                dc.DrawEllipse(Painter.Grad(ColorsEx.Mix(light, Colors.White, 0.45), ColorsEx.Mix(b, dark, 0.2), 125),
                    Painter.Line(dark, 0.45, 2.0), new Point(128, 135), 14, 14);
                dc.DrawEllipse(Painter.Solid(Colors.White, 0.42), null, new Point(124, 131), 4.5, 3.2);
                break;

            case Shape.Clip:
                dc.DrawRoundedRectangle(Painter.Solid(dark, 0.20), null, new Rect(10, 134, 46, 38), 19, 19);
                dc.DrawRoundedRectangle(Painter.Grad(ColorsEx.Mix(a, Colors.White, 0.28), b, 135),
                    Painter.Line(dark, 0.22, 1.8), new Rect(10, 131, 44, 36), 18, 18);
                dc.PushTransform(ClipShadowShift);
                dc.DrawGeometry(Painter.Solid(Colors.Black, 0.22), null, ClipLoop);
                dc.Pop();
                dc.DrawGeometry(ClipMetal, ClipEdge, ClipBody);
                dc.DrawEllipse(Painter.Solid(Colors.Black, 0.20), null, new Point(128, 142), 13, 13);
                dc.DrawEllipse(RivetFill, RivetEdge, new Point(128, 139), 11.5, 11.5);
                break;

            case Shape.Buckle:
                dc.DrawRoundedRectangle(Painter.Solid(dark, 0.32), null, new Rect(112, 62, 34, 114), 14, 14);
                dc.DrawRoundedRectangle(Painter.Grad(ColorsEx.Mix(a, Colors.White, 0.16), b, 90),
                    Painter.Line(light, 0.55, 1.8), new Rect(113, 58, 30, 110), 13, 13);
                if (hi)
                {
                    var sp = Freeze(new Pen(Painter.Solid(dark, 0.35), 1.5) { DashStyle = StitchStyle });
                    dc.DrawLine(sp, new Point(119, 68), new Point(119, 155));
                    dc.DrawLine(sp, new Point(137, 68), new Point(137, 155));
                }
                dc.DrawRoundedRectangle(Painter.Solid(dark, 0.34), null, new Rect(106, 110, 44, 18), 6, 6);
                dc.DrawRoundedRectangle(Painter.Grad(ColorsEx.Mix(light, Colors.White, 0.55), ColorsEx.Mix(a, dark, 0.15), 90),
                    Painter.Line(dark, 0.36, 1.6), new Rect(107, 108, 42, 15), 5.5, 5.5);
                dc.DrawEllipse(Painter.Solid(dark, 0.48), null, new Point(128, 150), 4.5, 4.5);
                break;
        }
    }
}
