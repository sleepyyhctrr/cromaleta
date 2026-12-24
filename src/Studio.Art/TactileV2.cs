using System.Windows;
using System.Windows.Media;

namespace Studio.Art;

// v1.0 studio-grade tactile physical models: 37 object-folder archetypes crafted with
// tonal depth, multi-stop metallic/glass gradients, crisp specular rims, and clean 24-256 px readability.
internal static class TactileV2
{
    static T F<T>(T item) where T : Freezable { item.Freeze(); return item; }
    static Geometry G(string data) => F(Geometry.Parse(data));
    static Geometry Gi(FormattableString data) => F(Geometry.Parse(FormattableString.Invariant(data)));
    static Geometry RR(double x, double y, double w, double h, double r) => F(new RectangleGeometry(new Rect(x, y, w, h), r, r));
    static Geometry EE(double cx, double cy, double rx, double ry) => F(new EllipseGeometry(new Point(cx, cy), rx, ry));
    static Geometry U(Geometry a, Geometry b) => F(new CombinedGeometry(GeometryCombineMode.Union, a, b));

    static LinearGradientBrush MultiGrad(double angle, params (Color C, double Offset)[] stops)
    {
        var g = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(Math.Cos(angle * Math.PI / 180), Math.Sin(angle * Math.PI / 180)) };
        foreach (var (c, o) in stops) g.GradientStops.Add(new GradientStop(c, o));
        return F(g);
    }

    static RadialGradientBrush Rad(Color inner, Color outer, double cx = .38, double cy = .32, double r = .72)
    {
        var g = new RadialGradientBrush(inner, outer)
        {
            Center = new Point(.5, .5),
            GradientOrigin = new Point(cx, cy),
            RadiusX = r,
            RadiusY = r
        };
        return F(g);
    }

    static Pen RoundPen(Brush b, double w) => F(new Pen(b, w) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round });
    static Pen RoundPen(Color c, double op, double w) => RoundPen(Painter.Solid(c, op), w);

    // Shared generous studio silhouettes (keep clear folder lineage & >= 300 opaque px at 24x24)
    static readonly Geometry StdBack = G("M 14,44 Q 14,24 34,24 H 96 Q 108,24 116,33 L 132,50 H 222 Q 242,50 242,70 V 208 Q 242,226 222,226 H 34 Q 14,226 14,208 Z");
    static readonly Geometry StdFront = G("M 10,88 Q 10,68 30,68 H 226 Q 246,68 246,88 V 206 Q 246,228 224,228 H 32 Q 10,228 10,206 Z");

    // Front / object silhouettes
    static readonly Geometry CalcFront = RR(24, 62, 208, 168, 22);
    static readonly Geometry ClipFront = RR(26, 58, 204, 172, 18);
    static readonly Geometry GeoFront = G("M 16,72 L 34,56 H 206 L 240,84 V 208 Q 240,228 222,228 H 32 Q 14,228 14,208 Z");
    static readonly Geometry LabFront = G("M 12,94 Q 12,76 30,76 H 226 Q 244,76 244,94 V 208 Q 244,228 222,228 H 34 Q 12,228 12,208 Z");
    static readonly Geometry DiplomaFront = G("M 14,104 Q 14,82 34,82 H 222 Q 242,82 242,104 V 206 Q 242,228 220,228 H 36 Q 14,228 14,206 Z");
    static readonly Geometry LensFront = G("M 10,92 Q 10,72 30,72 H 226 Q 246,72 246,92 V 208 Q 246,228 224,228 H 32 Q 10,228 10,208 Z");
    static readonly Geometry MoneyFront = G("M 12,110 Q 12,92 30,92 H 226 Q 244,92 244,110 V 208 Q 244,228 222,228 H 34 Q 12,228 12,208 Z");
    static readonly Geometry InvoiceFront = G("M 16,108 Q 16,90 34,90 H 222 Q 240,90 240,108 V 206 Q 240,228 220,228 H 36 Q 16,228 16,206 Z");
    static readonly Geometry CanvasFront = RR(22, 62, 212, 166, 16);
    static readonly Geometry RollFront = G("M 16,98 Q 16,80 34,80 H 222 Q 242,80 242,98 V 206 Q 242,228 220,228 H 36 Q 16,228 16,206 Z");
    static readonly Geometry TinFront = RR(14, 80, 228, 148, 22);
    static readonly Geometry ToolFront = G("M 18,100 Q 18,84 36,84 H 220 Q 238,84 238,100 L 244,208 Q 244,228 222,228 H 34 Q 12,228 12,208 Z");
    static readonly Geometry AidFront = RR(20, 70, 216, 158, 28);
    static readonly Geometry PotFront = G("M 26,104 Q 26,88 46,88 H 210 Q 230,88 230,104 L 216,212 Q 214,228 196,228 H 60 Q 42,228 40,212 Z");
    static readonly Geometry TankFront = RR(18, 68, 220, 158, 24);
    static readonly Geometry CaseFront = RR(16, 78, 224, 150, 22);
    static readonly Geometry LunchFront = RR(24, 70, 208, 156, 24);
    // Sculptural faceted Italian Moka / Espresso silhouette (bold upper chamber + cinched waist + flared boiler base)
    static readonly Geometry MokaFront = G("M 40,80 Q 40,68 54,68 H 202 Q 216,68 216,80 L 200,142 L 230,212 Q 234,228 216,228 H 40 Q 22,228 26,212 L 56,142 Z");
    static readonly Geometry PigFront = G("M 16,144 C 16,90 58,62 128,62 C 198,62 240,90 240,144 C 240,196 200,228 128,228 C 56,228 16,196 16,144 Z");
    static readonly Geometry LedgerFront = G("M 24,66 Q 24,50 42,50 H 216 Q 234,50 234,66 V 218 Q 234,228 222,228 H 40 Q 24,228 24,212 Z");
    static readonly Geometry RegisterFront = RR(26, 78, 204, 150, 20);
    static readonly Geometry JarFront = G("M 78,42 H 178 Q 186,42 186,50 V 68 Q 216,78 226,110 V 196 Q 226,230 190,230 H 66 Q 30,230 30,196 V 110 Q 40,78 70,68 V 50 Q 70,42 78,42 Z");
    static readonly Geometry SafeFront = RR(30, 56, 196, 174, 22);
    static readonly Geometry CrateFront = RR(24, 78, 208, 150, 16);
    static readonly Geometry PaletteBody = G("M 22,176 C 10,120 62,66 138,70 C 198,72 244,102 240,158 C 236,202 196,232 140,232 C 102,232 86,214 68,212 C 48,210 30,198 22,176 Z");
    static readonly Geometry PaletteShape = F(new CombinedGeometry(GeometryCombineMode.Exclude, PaletteBody, EE(194, 186, 20, 15)));
    static readonly Geometry PopperCone = G("M 128,224 L 46,126 Q 38,114 52,106 L 94,90 H 162 L 204,106 Q 218,114 210,126 Z");
    static readonly Geometry DollarS = G("M 6.5,-9.5 C -3,-11.5 -7.5,-5.5 -0.5,-1.5 C 8.5,2 7.5,10.5 -5,10.5");
    static readonly Geometry EuroSign = G("M 15,5 C 7,2 2,7 2,12 C 2,17 7,22 15,19 M 1,10 H 12 M 1,14 H 12");
    static readonly Geometry GlobeFront = U(EE(128, 114, 94, 94), RR(48, 182, 160, 46, 14));
    static readonly Geometry PumpkinFront = G("M 14,106 Q 14,78 56,70 H 200 Q 242,78 242,106 V 204 Q 242,228 218,228 H 38 Q 14,228 14,204 Z");
    static readonly Geometry GiftFront = RR(24, 74, 208, 154, 18);
    static readonly Geometry LetterFront = RR(18, 72, 220, 156, 14);
    static readonly Geometry CakeFront = G("M 16,112 Q 16,92 36,92 H 220 Q 240,92 240,112 V 208 Q 240,226 222,226 H 34 Q 16,226 16,208 Z");
    static readonly Geometry PassportFront = RR(34, 50, 190, 178, 16);
    static readonly Geometry ClockFront = G("M 22,108 Q 22,74 62,64 H 194 Q 234,74 234,108 V 202 Q 234,226 210,226 H 46 Q 22,226 22,202 Z");

    // Sculpted detail paths
    static readonly Geometry HeartGeo = G("M 0,10.5 C -6,5.8 -11.5,0 -11.5,-4.8 C -11.5,-10.5 -4,-12.5 0,-5.8 C 4,-12.5 11.5,-10.5 11.5,-4.8 C 11.5,0 6,5.8 0,10.5 Z");
    static readonly Geometry StarGeo = G("M 0,-12 L 3.4,-3.8 L 12,-3.2 L 5.2,2.4 L 7.4,11 L 0,6.2 L -7.4,11 L -5.2,2.4 L -12,-3.2 L -3.4,-3.8 Z");
    static readonly Geometry LeafGeo = G("M -32,14 C -36,-14 -10,-34 30,-32 C 32,-2 10,20 -20,20 C -25,20 -29,18 -32,14 Z");
    static readonly Geometry UmbrellaCanopy = G("M 26,158 Q 44,94 128,86 Q 212,94 230,158 Q 208,146 188,160 Q 168,146 148,160 Q 128,146 108,160 Q 88,146 68,160 Q 48,146 26,158 Z");
    static readonly Geometry SteamPath = G("M 0,0 C -8,-12 8,-22 0,-36 C -6,-46 5,-54 0,-64");
    static readonly Geometry CakeFrosting = G("M 16,108 Q 16,92 36,92 H 220 Q 240,92 240,108 V 124 Q 230,118 220,130 Q 208,142 196,128 Q 186,118 174,132 Q 162,146 150,128 Q 138,116 128,132 Q 116,144 104,128 Q 92,116 80,132 Q 68,144 56,128 Q 44,118 32,130 Q 22,126 16,118 Z");
    static readonly Geometry ToolHandle = G("M 78,90 V 60 Q 78,42 96,42 H 160 Q 178,42 178,60 V 90 H 160 V 62 Q 160,57 154,57 H 102 Q 96,57 96,62 V 90 Z");
    static readonly Geometry CaseHandle = G("M 92,86 V 64 Q 92,48 110,48 H 146 Q 164,48 164,64 V 86 H 148 V 66 Q 148,61 142,61 H 114 Q 108,61 108,66 V 86 Z");
    static readonly Geometry AidHandle = G("M 86,80 V 62 Q 86,50 98,50 H 158 Q 170,50 170,62 V 80 H 156 V 64 Q 156,61 153,61 H 103 Q 100,61 100,64 V 80 Z");
    static readonly Geometry LunchHandle = G("M 88,82 V 64 Q 88,52 100,52 H 156 Q 168,52 168,64 V 82 H 156 V 66 Q 156,62 152,62 H 104 Q 100,62 100,66 V 82 Z");
    static readonly Geometry UmbrellaHook = G("M 128,154 V 202 Q 128,214 116,214 Q 104,214 104,202");
    static readonly Geometry LedgerPages = G("M 226,58 H 236 Q 242,58 242,66 V 218 Q 242,224 236,224 H 226 Z");
    static readonly Geometry ProtractorArc = BuildProtractorArc();

    static Geometry BuildProtractorArc()
    {
        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            c.BeginFigure(new Point(58, 198), true, true);
            c.ArcTo(new Point(198, 198), new Size(70, 70), 0, false, SweepDirection.Clockwise, true, false);
            c.LineTo(new Point(168, 198), true, false);
            c.ArcTo(new Point(88, 198), new Size(40, 40), 0, false, SweepDirection.Counterclockwise, true, false);
        }
        return F(g);
    }

    // Studio multi-stop material palette (zero harsh black cartoons — crisp tonal contrast & specular rims)
    static readonly Brush Paper = MultiGrad(115, (Color.FromRgb(255, 254, 251), 0), (Color.FromRgb(244, 241, 234), 1));
    static readonly Brush PaperWarm = MultiGrad(115, (Color.FromRgb(250, 245, 234), 0), (Color.FromRgb(233, 224, 207), 1));
    static readonly Brush PaperShade = Painter.Solid(Color.FromRgb(204, 194, 174));
    static readonly Brush InkDark = MultiGrad(120, (Color.FromRgb(36, 38, 52), 0), (Color.FromRgb(18, 20, 30), 1));
    static readonly Brush GlassDark = Painter.Solid(Color.FromRgb(16, 20, 30), .82);
    static readonly Brush Metal = MultiGrad(115,
        (Color.FromRgb(255, 255, 255), 0),
        (Color.FromRgb(226, 232, 242), .36),
        (Color.FromRgb(166, 178, 198), .76),
        (Color.FromRgb(210, 218, 232), 1));
    static readonly Brush MetalDeep = MultiGrad(110,
        (Color.FromRgb(192, 202, 220), 0),
        (Color.FromRgb(108, 120, 142), .55),
        (Color.FromRgb(70, 80, 98), 1));
    static readonly Brush Gold = MultiGrad(115,
        (Color.FromRgb(255, 243, 194), 0),
        (Color.FromRgb(246, 202, 94), .42),
        (Color.FromRgb(196, 134, 34), .82),
        (Color.FromRgb(230, 178, 68), 1));
    static readonly Brush GoldDeep = MultiGrad(115,
        (Color.FromRgb(224, 176, 72), 0),
        (Color.FromRgb(138, 88, 22), 1));
    static readonly Brush Wood = MultiGrad(110,
        (Color.FromRgb(232, 188, 132), 0),
        (Color.FromRgb(188, 132, 74), .55),
        (Color.FromRgb(142, 92, 46), 1));
    static readonly Brush WoodDark = MultiGrad(110,
        (Color.FromRgb(142, 88, 50), 0),
        (Color.FromRgb(86, 48, 26), 1));
    static readonly Brush LeatherSaddle = MultiGrad(105,
        (Color.FromRgb(162, 102, 58), 0),
        (Color.FromRgb(118, 68, 36), .55),
        (Color.FromRgb(88, 48, 24), 1));
    static readonly Brush Cork = MultiGrad(115, (Color.FromRgb(234, 198, 142), 0), (Color.FromRgb(186, 140, 86), 1));
    static readonly Brush Red = MultiGrad(120,
        (Color.FromRgb(255, 118, 114), 0),
        (Color.FromRgb(222, 56, 74), .58),
        (Color.FromRgb(168, 28, 52), 1));
    static readonly Brush Cream = MultiGrad(115, (Color.FromRgb(255, 252, 246), 0), (Color.FromRgb(245, 237, 224), 1));
    static readonly Brush Shadow = Painter.Solid(Colors.Black, .20);
    static readonly Brush ShadowSoft = Painter.Solid(Colors.Black, .12);
    static readonly Brush GlassFrost = MultiGrad(130,
        (Color.FromArgb(148, 255, 255, 255), 0),
        (Color.FromArgb(46, 255, 255, 255), .48),
        (Color.FromArgb(12, 255, 255, 255), 1));
    static readonly Brush WhiteSoft = Painter.Solid(Colors.White, .28);
    static readonly Brush WhiteMid = Painter.Solid(Colors.White, .56);
    static readonly Brush WhiteHigh = Painter.Solid(Colors.White, .88);
    static readonly Brush DarkSoft = Painter.Solid(Colors.Black, .13);
    static readonly Brush DarkMid = Painter.Solid(Colors.Black, .24);
    static readonly Pen EDGE = Painter.Line(Colors.Black, .18, 1.3);
    static readonly Pen EDGE_SOFT = Painter.Line(Colors.Black, .12, 1.1);
    static readonly Pen RIM_LIGHT = Painter.Line(Colors.White, .52, 1.4);
    static readonly Pen STITCH = F(new Pen(Painter.Solid(Colors.White, .46), 1.6) { DashStyle = F(new DashStyle([3.4, 3.2], 0)), DashCap = PenLineCap.Round });
    static readonly Pen STITCH_WARM = F(new Pen(Painter.Solid(Color.FromRgb(255, 234, 194), .56), 1.5) { DashStyle = F(new DashStyle([3.2, 3.0], 0)), DashCap = PenLineCap.Round });
    static readonly Pen GOLD_PEN = RoundPen(Color.FromRgb(255, 226, 138), .88, 2.0);
    static readonly Pen GLASS_PEN = RoundPen(Colors.White, .66, 1.8);
    static readonly Pen STEAM_PEN = RoundPen(Colors.White, .38, 4.2);

    public static bool IsV2(Shape shape) => shape >= Shape.CalculatorDesk;

    public static (Geometry Back, Geometry Front) GetGeometries(Shape shape) => shape switch
    {
        _ when NewModels.Has(shape) => NewModels.GetGeometries(shape),
        Shape.CalculatorDesk => (StdBack, CalcFront),
        Shape.Clipboard => (StdBack, ClipFront),
        Shape.GeometryKit => (StdBack, GeoFront),
        Shape.LabGlass => (StdBack, LabFront),
        Shape.Diploma => (StdBack, DiplomaFront),
        Shape.LanguageCards => (StdBack, StdFront),
        Shape.CameraLens => (StdBack, LensFront),
        Shape.PaintPalette => (StdBack, PaletteShape),
        Shape.MoneyEnvelope => (StdBack, MoneyFront),
        Shape.FilmStrip => (StdBack, StdFront),
        Shape.CanvasEasel => (StdBack, CanvasFront),
        Shape.BrushRoll => (StdBack, RollFront),
        Shape.RecipeTin => (StdBack, TinFront),
        Shape.Toolbox => (StdBack, ToolFront),
        Shape.FirstAid => (StdBack, AidFront),
        Shape.PlantPot => (PotFront, PotFront),
        Shape.FishTank => (StdBack, TankFront),
        Shape.Suitcase => (StdBack, CaseFront),
        Shape.Lunchbox => (StdBack, LunchFront),
        Shape.CoffeeMaker => (StdBack, MokaFront),
        Shape.PiggyBank => (PigFront, PigFront),
        Shape.Ledger => (StdBack, LedgerFront),
        Shape.CashRegister => (StdBack, RegisterFront),
        Shape.CoinJar => (JarFront, JarFront),
        Shape.SafeBox => (StdBack, SafeFront),
        Shape.Certificate => (StdBack, StdFront),
        Shape.AppleCrate => (StdBack, CrateFront),
        Shape.InvoiceFolder => (StdBack, InvoiceFront),
        Shape.SnowGlobe => (GlobeFront, GlobeFront),
        Shape.Umbrella => (StdBack, StdFront),
        Shape.Pumpkin => (StdBack, PumpkinFront),
        Shape.GiftBox => (StdBack, GiftFront),
        Shape.LoveLetter => (StdBack, LetterFront),
        Shape.CakeStand => (StdBack, CakeFront),
        Shape.Passport => (PassportFront, PassportFront),
        Shape.AlarmClock => (StdBack, ClockFront),
        Shape.PartyPopper => (StdBack, StdFront),
        _ => (StdBack, StdFront)
    };

    // ---------- precision drawing helpers ----------
    static void Box(DrawingContext dc, Brush? b, Pen? p, double x, double y, double w, double h, double r) => dc.DrawRoundedRectangle(b, p, new Rect(x, y, w, h), r, r);
    static void Dot(DrawingContext dc, Brush? b, Pen? p, double cx, double cy, double r) => dc.DrawEllipse(b, p, new Point(cx, cy), r, r);
    static void Oval(DrawingContext dc, Brush? b, Pen? p, double cx, double cy, double rx, double ry) => dc.DrawEllipse(b, p, new Point(cx, cy), rx, ry);
    static void Ln(DrawingContext dc, Pen p, double x1, double y1, double x2, double y2) => dc.DrawLine(p, new Point(x1, y1), new Point(x2, y2));

    static void Heart(DrawingContext dc, Brush b, Pen? p, double cx, double cy, double s)
    {
        dc.PushTransform(F(new TranslateTransform(cx, cy)));
        dc.PushTransform(F(new ScaleTransform(s, s)));
        dc.DrawGeometry(b, p, HeartGeo);
        dc.Pop(); dc.Pop();
    }

    static void Star(DrawingContext dc, Brush b, Pen? p, double cx, double cy, double s)
    {
        dc.PushTransform(F(new TranslateTransform(cx, cy)));
        dc.PushTransform(F(new ScaleTransform(s, s)));
        dc.DrawGeometry(b, p, StarGeo);
        dc.Pop(); dc.Pop();
    }

    static void Leaf(DrawingContext dc, Brush b, double cx, double cy, double s, double angle, bool vein = true)
    {
        dc.PushTransform(F(new TranslateTransform(cx, cy)));
        dc.PushTransform(F(new RotateTransform(angle)));
        dc.PushTransform(F(new ScaleTransform(s, s)));
        dc.DrawGeometry(b, Painter.Line(Colors.White, .22, 1.2), LeafGeo);
        if (vein) Ln(dc, RoundPen(Colors.White, .36, 1.8), -22, 10, 20, -22);
        dc.Pop(); dc.Pop(); dc.Pop();
    }

    static void Steam(DrawingContext dc, double x, double y, double s, Pen p)
    {
        dc.PushTransform(F(new TranslateTransform(x, y)));
        dc.PushTransform(F(new ScaleTransform(s, s)));
        dc.DrawGeometry(null, p, SteamPath);
        dc.Pop(); dc.Pop();
    }

    static void Rivet(DrawingContext dc, double x, double y, double r = 4.0)
    {
        Dot(dc, ShadowSoft, null, x + .8, y + 1.3, r + .4);
        Dot(dc, Metal, EDGE_SOFT, x, y, r);
        Dot(dc, WhiteHigh, null, x - r * .28, y - r * .3, r * .3);
    }

    static void GlassStreak(DrawingContext dc, double x, double y, double w, double h, double r, double op = .28)
    {
        dc.PushOpacity(op);
        Box(dc, MultiGrad(90, (Colors.White, 0), (Color.FromArgb(0, 255, 255, 255), 1)), null, x, y, w, h, r);
        dc.Pop();
    }

    static void DollarMark(DrawingContext dc, double cx, double cy, double scale, Color ink, double op = .92)
    {
        dc.PushTransform(F(new TranslateTransform(cx, cy)));
        dc.PushTransform(F(new ScaleTransform(scale, scale)));
        var pen = RoundPen(ink, op, 3.0);
        dc.DrawGeometry(null, pen, DollarS);
        Ln(dc, RoundPen(ink, op, 2.3), 0.6, -13.5, 0.6, 14.5);
        dc.Pop(); dc.Pop();
    }

    // =====================================================================
    // BACK DETAILS — precision inserts sandwiched behind the front panel
    // =====================================================================
    public static void DrawBackDetails(DrawingContext dc, Design d, Color a, Color b, Color dark, Color light, int size)
    {
        if (NewModels.Has(d.Shape)) { NewModels.DrawBackDetails(dc, d, a, b, dark, light, size); return; }
        bool hi = size >= 48;
        switch (d.Shape)
        {
            case Shape.Clipboard:
                Box(dc, ShadowSoft, null, 50, 46, 160, 92, 8);
                Box(dc, Paper, EDGE_SOFT, 48, 42, 160, 96, 8);
                for (int i = 0; i < 4; i++)
                    Ln(dc, RoundPen(Color.FromRgb(94, 108, 138), hi ? .28 : .42, 2.2), 68, 60 + i * 11, 184 - (i == 3 ? 52 : 0), 60 + i * 11);
                break;

            case Shape.Diploma:
                // Cylindrical cream parchment scroll tied with silk crimson ribbon
                Box(dc, ShadowSoft, null, 38, 56, 180, 56, 26);
                Box(dc, MultiGrad(90, (Color.FromRgb(255, 254, 249), 0), (Color.FromRgb(242, 234, 218), .62), (Color.FromRgb(214, 202, 180), 1)), EDGE_SOFT, 36, 48, 184, 58, 28);
                Oval(dc, PaperWarm, EDGE_SOFT, 218, 77, 11, 27);
                Oval(dc, PaperShade, null, 218, 77, 5, 14);
                Oval(dc, PaperWarm, EDGE_SOFT, 38, 77, 11, 27);
                Oval(dc, PaperShade, null, 38, 77, 5, 14);
                Box(dc, ShadowSoft, null, 115, 48, 28, 60, 3);
                Box(dc, Red, null, 114, 47, 28, 60, 3);
                Box(dc, WhiteSoft, null, 119, 47, 5, 60, 2);
                break;

            case Shape.LanguageCards:
                // Clean fanned study flashcards with crisp color tabs
                dc.PushTransform(F(new RotateTransform(-10, 94, 88)));
                Box(dc, ShadowSoft, null, 34, 45, 120, 68, 11);
                Box(dc, Paper, EDGE_SOFT, 32, 41, 120, 68, 11);
                Box(dc, Painter.Solid(Color.FromRgb(244, 102, 124), .88), null, 46, 54, 34, 9, 4.5);
                Ln(dc, RoundPen(Color.FromRgb(84, 94, 118), .34, 2.5), 46, 74, 130, 74);
                dc.Pop();
                dc.PushTransform(F(new RotateTransform(9, 164, 90)));
                Box(dc, ShadowSoft, null, 106, 47, 118, 66, 11);
                Box(dc, Cream, EDGE_SOFT, 104, 43, 118, 66, 11);
                Box(dc, Painter.Solid(Color.FromRgb(58, 174, 206), .88), null, 118, 56, 36, 9, 4.5);
                Ln(dc, RoundPen(Color.FromRgb(84, 94, 118), .34, 2.5), 118, 76, 198, 76);
                dc.Pop();
                break;

            case Shape.FilmStrip:
                // Sleek cinema celluloid peeking neatly above the front flap
                Box(dc, ShadowSoft, null, 38, 40, 180, 62, 9);
                Box(dc, InkDark, Painter.Line(Colors.White, .16, 1.2), 36, 34, 180, 64, 9);
                for (int i = 0; i < 8; i++) Box(dc, PaperWarm, null, 47 + i * 21, 39, 10, 6.5, 2);
                Box(dc, MultiGrad(120, (Color.FromRgb(255, 192, 132), 0), (Color.FromRgb(218, 92, 104), 1)), null, 48, 50, 48, 34, 4);
                Box(dc, MultiGrad(120, (Color.FromRgb(126, 204, 255), 0), (Color.FromRgb(56, 104, 214), 1)), null, 102, 50, 48, 34, 4);
                Box(dc, MultiGrad(120, (Color.FromRgb(132, 232, 186), 0), (Color.FromRgb(32, 136, 114), 1)), null, 156, 50, 48, 34, 4);
                break;

            case Shape.BrushRoll:
                // Sculpted angled studio brushes with metallic ferrules & soft bristles
                var brushes = new (double X, double Ang, Color Handle, Color Tip)[]
                {
                    (60, -18, Color.FromRgb(234, 154, 82), Color.FromRgb(250, 212, 156)),
                    (94, -8, Color.FromRgb(232, 96, 104), Color.FromRgb(255, 178, 182)),
                    (128, 0, Color.FromRgb(82, 154, 230), Color.FromRgb(176, 220, 255)),
                    (162, 8, Color.FromRgb(240, 192, 86), Color.FromRgb(255, 236, 172)),
                    (196, 18, Color.FromRgb(94, 194, 146), Color.FromRgb(186, 238, 210)),
                };
                foreach (var br in brushes)
                {
                    dc.PushTransform(F(new RotateTransform(br.Ang, br.X, 118)));
                    Box(dc, ShadowSoft, null, br.X - 6.5, 28, 15, 86, 7);
                    // Tapered brush tip
                    Oval(dc, Painter.Grad(br.Tip, br.Handle, 90), null, br.X, 34, 7.5, 13);
                    // Handle shaft
                    Box(dc, Painter.Grad(ColorsEx.Mix(br.Handle, Colors.White, .22), ColorsEx.Mix(br.Handle, Colors.Black, .18), 0), null, br.X - 6.5, 46, 13, 66, 6);
                    // Brushed steel ferrule with crisp specular line
                    Box(dc, Metal, EDGE_SOFT, br.X - 7.5, 44, 15, 20, 3);
                    Ln(dc, Painter.Line(Colors.White, .65, 1.2), br.X - 6, 47, br.X + 6, 47);
                    Ln(dc, EDGE_SOFT, br.X - 7, 56, br.X + 7, 56);
                    dc.Pop();
                }
                Box(dc, ShadowSoft, null, 38, 78, 180, 28, 12);
                Box(dc, Painter.Grad(ColorsEx.Mix(a, Colors.White, .22), b, 105), RIM_LIGHT, 36, 74, 184, 30, 13);
                break;

            case Shape.RecipeTin:
                // Clean tabbed recipe index cards peeking above the tin rim
                dc.PushTransform(F(new RotateTransform(-4, 102, 92)));
                Box(dc, ShadowSoft, null, 46, 46, 126, 74, 9);
                Box(dc, Paper, EDGE_SOFT, 44, 42, 126, 74, 9);
                Box(dc, Red, null, 44, 42, 46, 11, 5);
                for (int i = 0; i < 3; i++)
                    Ln(dc, RoundPen(Color.FromRgb(92, 98, 118), .34, 2.2), 58, 66 + i * 11, 148 - (i == 2 ? 26 : 0), 66 + i * 11);
                dc.Pop();
                dc.PushTransform(F(new RotateTransform(6, 172, 92)));
                Box(dc, ShadowSoft, null, 128, 50, 112, 66, 9);
                Box(dc, PaperWarm, EDGE_SOFT, 126, 46, 112, 66, 9);
                Box(dc, MultiGrad(90, (Color.FromRgb(246, 184, 82), 0), (Color.FromRgb(212, 136, 44), 1)), null, 190, 46, 42, 11, 5);
                for (int i = 0; i < 2; i++)
                    Ln(dc, RoundPen(Color.FromRgb(92, 98, 118), .32, 2.1), 140, 68 + i * 11, 214 - i * 18, 68 + i * 11);
                dc.Pop();
                break;

            case Shape.PlantPot:
                // Refined botanical studio foliage (sculpted layered leaves with veins — zero polka-dot berries)
                var stemPen = RoundPen(Color.FromRgb(28, 112, 74), .92, 5.2);
                dc.DrawGeometry(null, stemPen, G("M 128,118 C 126,90 104,70 84,56 M 128,118 C 130,86 148,66 170,50 M 128,114 C 122,82 124,56 128,32"));
                Leaf(dc, MultiGrad(120, (Color.FromRgb(136, 232, 168), 0), (Color.FromRgb(32, 136, 92), 1)), 76, 54, .96, -34);
                Leaf(dc, MultiGrad(120, (Color.FromRgb(164, 240, 178), 0), (Color.FromRgb(42, 152, 98), 1)), 176, 48, .92, 30);
                Leaf(dc, MultiGrad(120, (Color.FromRgb(116, 224, 164), 0), (Color.FromRgb(24, 122, 88), 1)), 128, 30, .86, -4);
                Leaf(dc, MultiGrad(120, (Color.FromRgb(142, 234, 174), 0), (Color.FromRgb(34, 132, 92), 1)), 182, 78, .68, 56);
                Leaf(dc, MultiGrad(120, (Color.FromRgb(112, 218, 158), 0), (Color.FromRgb(24, 118, 82), 1)), 70, 80, .66, -60);
                break;

            case Shape.CoffeeMaker:
                // Whisper-soft aromatic steam wisps rising cleanly above the Moka finial
                Steam(dc, 104, 52, .62, RoundPen(Colors.White, .46, 3.8));
                Steam(dc, 148, 56, .54, RoundPen(Colors.White, .34, 3.4));
                break;

            case Shape.PiggyBank:
                // Sculpted ceramic ears smoothly tucked behind the crown
                dc.PushTransform(F(new RotateTransform(-22, 74, 86)));
                Box(dc, ShadowSoft, null, 54, 48, 40, 52, 20);
                Box(dc, Painter.Grad(ColorsEx.Mix(a, Colors.White, .32), b, 115), Painter.Line(Colors.White, .35, 1.3), 52, 44, 40, 52, 20);
                Box(dc, Painter.Solid(dark, .28), null, 62, 54, 20, 26, 10);
                dc.Pop();
                dc.PushTransform(F(new RotateTransform(22, 182, 86)));
                Box(dc, ShadowSoft, null, 164, 48, 40, 52, 20);
                Box(dc, Painter.Grad(ColorsEx.Mix(a, Colors.White, .32), b, 115), Painter.Line(Colors.White, .35, 1.3), 162, 44, 40, 52, 20);
                Box(dc, Painter.Solid(dark, .28), null, 172, 54, 20, 26, 10);
                dc.Pop();
                break;

            case Shape.CakeStand:
                // Slender pastel patisserie candles with warm luminous flame halos
                var candleColors = new[]
                {
                    Color.FromRgb(255, 132, 152),
                    Color.FromRgb(94, 196, 240),
                    Color.FromRgb(255, 212, 104),
                    Color.FromRgb(176, 142, 255),
                    Color.FromRgb(102, 216, 164)
                };
                for (int i = 0; i < 5; i++)
                {
                    double x = 62 + i * 33;
                    double h = i == 2 ? 52 : (i == 1 || i == 3 ? 46 : 40);
                    double top = 98 - h;
                    Box(dc, ShadowSoft, null, x + 1, top + 3, 12, h, 6);
                    Box(dc, Painter.Grad(ColorsEx.Mix(candleColors[i], Colors.White, .2), ColorsEx.Mix(candleColors[i], Colors.Black, .14), 0), null, x, top, 12, h, 6);
                    if (hi) Box(dc, WhiteSoft, null, x + 2.5, top + 4, 3, h - 10, 1.5);
                    // Luminous flame halo + teardrop
                    Dot(dc, Rad(Color.FromArgb(140, 255, 220, 120), Color.FromArgb(0, 255, 170, 60)), null, x + 6, top - 11, 13);
                    Oval(dc, MultiGrad(90, (Color.FromRgb(255, 244, 172), 0), (Color.FromRgb(255, 144, 62), 1)), null, x + 6, top - 10, 4.6, 8.2);
                    if (hi) Oval(dc, WhiteHigh, null, x + 6, top - 8, 2.1, 3.6);
                }
                break;

            case Shape.Passport:
                // Crisp boarding pass peeking out behind the passport cover
                dc.PushTransform(F(new RotateTransform(7, 182, 90)));
                Box(dc, ShadowSoft, null, 124, 40, 110, 74, 9);
                Box(dc, Paper, EDGE_SOFT, 122, 36, 110, 74, 9);
                Box(dc, MultiGrad(110, (Color.FromRgb(56, 206, 214), 0), (Color.FromRgb(26, 146, 168), 1)), null, 122, 36, 110, 17, 8);
                Box(dc, InkDark, null, 136, 65, 24, 18, 4);
                Ln(dc, RoundPen(Color.FromRgb(82, 92, 114), .36, 2.2), 170, 68, 216, 68);
                Ln(dc, RoundPen(Color.FromRgb(82, 92, 114), .26, 2.0), 170, 79, 202, 79);
                for (int i = 0; i < 6; i++)
                    Ln(dc, Painter.Line(Colors.Black, .72, i % 2 == 0 ? 2.8 : 1.5), 138 + i * 8, 92, 138 + i * 8, 102);
                dc.Pop();
                break;

            case Shape.MoneyEnvelope:
                // Crisp layered banknotes tucked cleanly into the pocket envelope
                dc.PushTransform(F(new RotateTransform(5.5, 96, 100)));
                Box(dc, ShadowSoft, null, 38, 46, 126, 80, 7);
                Box(dc, MultiGrad(110, (Color.FromRgb(218, 244, 212), 0), (Color.FromRgb(162, 212, 162), 1)), Painter.Line(Color.FromRgb(30, 96, 58), .24, 1.3), 36, 40, 126, 82, 7);
                Box(dc, null, Painter.Line(Color.FromRgb(30, 104, 62), .36, 1.6), 44, 48, 110, 66, 4);
                dc.Pop();
                dc.PushTransform(F(new RotateTransform(-7.5, 130, 96)));
                Box(dc, ShadowSoft, null, 58, 38, 154, 94, 8);
                Box(dc, MultiGrad(115, (Color.FromRgb(242, 252, 236), 0), (Color.FromRgb(186, 230, 182), 1)), Painter.Line(Color.FromRgb(26, 92, 54), .28, 1.4), 54, 32, 154, 96, 8);
                Box(dc, null, Painter.Line(Color.FromRgb(28, 106, 62), .58, 2.0), 63, 41, 136, 78, 4);
                if (hi) Box(dc, null, Painter.Line(Color.FromRgb(28, 106, 62), .26, 1.1), 69, 47, 124, 66, 3);
                Oval(dc, Painter.Solid(Color.FromRgb(206, 238, 196), .85), Painter.Line(Color.FromRgb(26, 96, 56), .42, 1.6), 131, 80, 26, 31);
                DollarMark(dc, 131, 80, 1.42, Color.FromRgb(20, 88, 48), .92);
                if (hi)
                {
                    DollarMark(dc, 79, 54, .42, Color.FromRgb(24, 96, 54), .68);
                    DollarMark(dc, 183, 104, .42, Color.FromRgb(24, 96, 54), .68);
                    GlassStreak(dc, 66, 44, 10, 64, 5, .28);
                }
                dc.Pop();
                break;

            case Shape.InvoiceFolder:
                // Clean layered invoice documents with coral header strip and crisp tabular layout
                dc.PushTransform(F(new RotateTransform(4, 174, 96)));
                Box(dc, ShadowSoft, null, 76, 36, 130, 104, 8);
                Box(dc, PaperWarm, EDGE_SOFT, 74, 32, 130, 104, 8);
                dc.Pop();
                dc.PushTransform(F(new RotateTransform(-2.5, 118, 96)));
                Box(dc, ShadowSoft, null, 58, 36, 146, 106, 8);
                Box(dc, Paper, EDGE_SOFT, 56, 32, 146, 108, 8);
                dc.DrawGeometry(MultiGrad(110, (Color.FromRgb(255, 132, 114), 0), (Color.FromRgb(224, 72, 86), 1)), null,
                    G("M 56,39 Q 56,32 63,32 H 195 Q 202,32 202,39 V 54 H 56 Z"));
                dc.PushTransform(F(new TranslateTransform(70, 36)));
                dc.PushTransform(F(new ScaleTransform(.62, .62)));
                dc.DrawGeometry(null, RoundPen(Colors.White, .95, 5.4), EuroSign);
                dc.Pop(); dc.Pop();
                Ln(dc, RoundPen(Colors.White, .76, 3.0), 98, 43, 186, 43);
                var itemLine = RoundPen(Color.FromRgb(92, 100, 120), .38, 2.2);
                for (int i = 0; i < 3; i++)
                {
                    double y = 66 + i * 11;
                    Ln(dc, itemLine, 70, y, 128 - (i == 2 ? 20 : 0), y);
                    Ln(dc, itemLine, 162, y, 186, y);
                }
                Box(dc, InkDark, null, 70, 99, 116, 10, 4);
                Box(dc, Gold, null, 152, 101, 28, 6, 3);
                dc.Pop();
                break;

            case Shape.Umbrella:
                // Delicate translucent rain streaks above the umbrella folder
                if (hi)
                {
                    var drops = RoundPen(Colors.White, .46, 2.6);
                    foreach (var (x, y, len) in new[] { (38.0, 56.0, 14.0), (80.0, 44.0, 12.0), (198.0, 42.0, 15.0), (222.0, 62.0, 11.0) })
                        Ln(dc, drops, x, y, x - len * .38, y + len);
                }
                break;

            case Shape.Pumpkin:
                // Sculptural tapered organic gourd stem & curled vine
                dc.DrawGeometry(null, RoundPen(Color.FromRgb(54, 102, 48), .96, 14), G("M 128,86 C 126,60 138,42 156,38 C 170,36 178,46 170,54"));
                dc.DrawGeometry(null, RoundPen(Color.FromRgb(126, 184, 98), .48, 4), G("M 126,80 C 125,58 136,44 152,40"));
                Leaf(dc, MultiGrad(120, (Color.FromRgb(132, 214, 122), 0), (Color.FromRgb(38, 116, 60), 1)), 182, 60, .54, 48);
                break;

            case Shape.AppleCrate:
                // Glossy orchard apples peeking over the cedar crate
                var apples = new (double X, double Y, double R, Color C1, Color C2)[]
                {
                    (82, 68, 25, Color.FromRgb(255, 118, 114), Color.FromRgb(192, 40, 58)),
                    (128, 58, 28, Color.FromRgb(178, 232, 116), Color.FromRgb(64, 148, 58)),
                    (174, 68, 25, Color.FromRgb(255, 192, 92), Color.FromRgb(214, 92, 42)),
                };
                foreach (var ap in apples)
                {
                    Dot(dc, ShadowSoft, null, ap.X + 1.5, ap.Y + 3, ap.R);
                    Dot(dc, Rad(ColorsEx.Mix(ap.C1, Colors.White, .28), ap.C2, .34, .30, .78), null, ap.X, ap.Y, ap.R);
                    Dot(dc, WhiteMid, null, ap.X - ap.R * .32, ap.Y - ap.R * .34, ap.R * .20);
                    dc.DrawGeometry(null, RoundPen(Color.FromRgb(98, 62, 34), .92, 3.8), Gi($"M {ap.X},{ap.Y - ap.R + 4} Q {ap.X + 3},{ap.Y - ap.R - 7} {ap.X + 8},{ap.Y - ap.R - 11}"));
                    Leaf(dc, MultiGrad(120, (Color.FromRgb(136, 218, 128), 0), (Color.FromRgb(34, 116, 68), 1)), ap.X + 18, ap.Y - ap.R - 3, .40, 24, false);
                }
                break;

            case Shape.AlarmClock:
                // Precision Dieter-Rams / metallic twin bells & hammer
                foreach (double bx in new[] { 70d, 186d })
                {
                    Dot(dc, ShadowSoft, null, bx, 52, 28);
                    Dot(dc, Rad(Color.FromRgb(255, 244, 198), Color.FromRgb(186, 124, 30), .35, .30, .78), Painter.Line(Colors.White, .42, 1.3), bx, 46, 27);
                    Oval(dc, WhiteMid, null, bx - 7, 37, 9, 5.5);
                    Box(dc, GoldDeep, null, bx - 5, 66, 10, 10, 3);
                }
                Box(dc, ShadowSoft, null, 121, 30, 14, 18, 6);
                Box(dc, Metal, EDGE_SOFT, 121, 25, 14, 18, 6);
                break;

            case Shape.CashRegister:
                // Sleek modern POS customer pole display + crisp paper receipt peeking top-left
                dc.PushTransform(F(new RotateTransform(-3, 72, 60)));
                Box(dc, ShadowSoft, null, 48, 34, 48, 56, 5);
                Box(dc, Paper, EDGE_SOFT, 46, 30, 48, 56, 5);
                for (int i = 0; i < 3; i++) Ln(dc, RoundPen(Color.FromRgb(90, 98, 118), .36, 2), 54, 44 + i * 9, 86 - (i == 2 ? 12 : 0), 44 + i * 9);
                dc.Pop();
                Box(dc, ShadowSoft, null, 94, 48, 108, 54, 12);
                Box(dc, InkDark, Painter.Line(Colors.White, .22, 1.3), 92, 42, 108, 54, 13);
                Box(dc, MultiGrad(110, (Color.FromRgb(142, 242, 192), 0), (Color.FromRgb(42, 168, 122), 1)), null, 102, 50, 88, 32, 7);
                for (int i = 0; i < 4; i++) Box(dc, InkDark, null, 112 + i * 18, 58, 10, 16, 2.5);
                Box(dc, MetalDeep, null, 134, 92, 24, 10, 3);
                break;

            case Shape.Ledger:
                // Gilded cream page-edge block
                dc.DrawGeometry(MultiGrad(90, (Color.FromRgb(255, 250, 238), 0), (Color.FromRgb(218, 206, 184), 1)), EDGE_SOFT, LedgerPages);
                if (hi) for (int i = 0; i < 7; i++) Ln(dc, Painter.Line(Colors.Black, .13, 1.0), 228, 68 + i * 23, 240, 68 + i * 23);
                break;

            case Shape.Suitcase:
                // Minimal stitched luggage tag attached to the handle
                dc.PushTransform(F(new RotateTransform(13, 188, 58)));
                Box(dc, ShadowSoft, null, 168, 38, 36, 56, 9);
                Box(dc, Cork, EDGE_SOFT, 166, 34, 36, 56, 9);
                Dot(dc, PaperWarm, EDGE_SOFT, 184, 45, 4.4);
                for (int i = 0; i < 3; i++) Ln(dc, RoundPen(Color.FromRgb(82, 60, 40), .42, 1.8), 174, 59 + i * 8, 194, 59 + i * 8);
                dc.Pop();
                break;
        }
    }

    // =====================================================================
    // FRONT INTERIOR — sculpted studio relief, clipped inside front panel
    // =====================================================================
    public static void DrawFrontInterior(DrawingContext dc, Design d, Color a, Color b, Color dark, Color light, int size)
    {
        if (NewModels.Has(d.Shape)) { NewModels.DrawFrontInterior(dc, d, a, b, dark, light, size); return; }
        bool hi = size >= 48;
        switch (d.Shape)
        {
            case Shape.CalculatorDesk:
                // Braun ET66 / Teenage Engineering studio calculator (fixed non-overlapping solar + LCD layout)
                Box(dc, Painter.Solid(Colors.White, .14), null, 34, 68, 188, 6, 3);
                // Recessed obsidian LCD housing + luminous emerald glass screen
                Box(dc, Shadow, null, 44, 78, 168, 50, 12);
                Box(dc, InkDark, Painter.Line(Colors.White, .18, 1.2), 44, 74, 168, 50, 12);
                Box(dc, MultiGrad(115, (Color.FromRgb(186, 248, 204), 0), (Color.FromRgb(74, 188, 134), 1)), null, 52, 82, 114, 34, 7);
                if (hi)
                {
                    // Clean 7-segment style numeric bars on LCD
                    for (int i = 0; i < 5; i++) Box(dc, Painter.Solid(Color.FromRgb(16, 46, 34), .76), null, 88 + i * 14, 91 + (i % 2) * 2, 8.5, 16 - (i % 2) * 2, 2.2);
                    GlassStreak(dc, 56, 84, 46, 10, 4, .34);
                }
                // Compact photovoltaic solar cell cleanly placed beside the LCD
                Box(dc, MultiGrad(120, (Color.FromRgb(56, 42, 34), 0), (Color.FromRgb(32, 24, 22), 1)), Painter.Line(Colors.White, .16, 1.0), 174, 84, 30, 30, 6);
                if (hi) for (int i = 1; i <= 2; i++) Ln(dc, Painter.Line(Color.FromRgb(255, 204, 134), .32, 1.0), 174 + i * 10, 86, 174 + i * 10, 112);
                // 4x4 tactile beveled keycaps
                for (int r = 0; r < 4; r++)
                    for (int c = 0; c < 4; c++)
                    {
                        double x = 44 + c * 44, y = 136 + r * 21;
                        Color keyC = (c == 3 && r == 3) ? Color.FromRgb(249, 112, 102)
                            : c == 3 ? Color.FromRgb(248, 194, 96)
                            : Color.FromRgb(248, 246, 240);
                        Box(dc, ShadowSoft, null, x + 1, y + 2.6, 36, 16.5, 6);
                        Box(dc, Painter.Grad(ColorsEx.Mix(keyC, Colors.White, .14), ColorsEx.Mix(keyC, Colors.Black, .10), 90), Painter.Line(Colors.White, .45, 1.0), x, y, 36, 16.5, 6);
                        if (hi) Dot(dc, Painter.Solid(c == 3 ? Colors.White : Color.FromRgb(36, 40, 56), c == 3 ? .75 : .28), null, x + 18, y + 8.2, c == 3 && r == 3 ? 3.2 : 2.4);
                    }
                break;

            case Shape.Clipboard:
                // Clean layered white sheet + crisp mint check-badges
                Box(dc, ShadowSoft, null, 46, 90, 166, 136, 9);
                Box(dc, Paper, EDGE_SOFT, 44, 86, 168, 138, 10);
                var rule = RoundPen(Color.FromRgb(102, 114, 144), .30, 2.2);
                for (int i = 0; i < 4; i++)
                {
                    double y = 112 + i * 26;
                    bool done = i < 2;
                    Box(dc, done ? MultiGrad(120, (Color.FromRgb(74, 212, 154), 0), (Color.FromRgb(36, 166, 120), 1)) : null,
                        done ? null : Painter.Line(Color.FromRgb(118, 132, 160), .52, 2.0), 62, y - 7, 15, 15, 4.5);
                    if (done) dc.DrawGeometry(null, RoundPen(Colors.White, .96, 2.4), Gi($"M 65.5,{y + .5} L 68.5,{y + 3.5} L 73.5,{y - 2.5}"));
                    Ln(dc, rule, 88, y, 194 - (i == 3 ? 38 : i == 1 ? 18 : 0), y);
                }
                break;

            case Shape.GeometryKit:
                // Brushed brass metric ruler + luminous frosted-acrylic protractor + real angled A-frame drafting compass
                Box(dc, ShadowSoft, null, 24, 69, 206, 23, 8);
                Box(dc, Gold, Painter.Line(Colors.White, .48, 1.2), 24, 65, 206, 22, 8);
                if (hi) for (int i = 0; i < 17; i++)
                    Ln(dc, Painter.Line(Color.FromRgb(92, 56, 14), .55, i % 4 == 0 ? 1.8 : 1.1), 36 + i * 11.4, 66, 36 + i * 11.4, i % 4 == 0 ? 77 : 72);
                // Frosted-glass semicircular protractor with cutout arch
                dc.DrawGeometry(GlassFrost, GLASS_PEN, ProtractorArc);
                if (hi) for (int i = 0; i <= 8; i++)
                {
                    double ang = Math.PI + i * Math.PI / 8;
                    Ln(dc, Painter.Line(Colors.White, .62, i % 2 == 0 ? 1.8 : 1.2), 128 + Math.Cos(ang) * 58, 198 + Math.Sin(ang) * 58, 128 + Math.Cos(ang) * 69, 198 + Math.Sin(ang) * 69);
                }
                // Angled A-frame metallic drafting compass on right
                var legL = RoundPen(Metal, 8.2);
                var legR = RoundPen(MetalDeep, 8.2);
                Ln(dc, RoundPen(Colors.Black, .18, 9.6), 184, 122, 154, 204);
                Ln(dc, RoundPen(Colors.Black, .18, 9.6), 184, 122, 210, 204);
                Ln(dc, legL, 182, 120, 152, 202);
                Ln(dc, legR, 182, 120, 208, 202);
                // Compass cross-brace & machined hinge wheel
                Ln(dc, RoundPen(Gold, 3.6), 166, 168, 198, 168);
                Dot(dc, ShadowSoft, null, 183, 122, 15);
                Dot(dc, Metal, EDGE_SOFT, 182, 118, 14);
                Dot(dc, Gold, null, 182, 118, 6.5);
                Box(dc, Metal, null, 178, 98, 8, 12, 3.5);
                break;

            case Shape.LabGlass:
                // Crystal borosilicate test tubes with glowing liquid menisci in a brushed steel rack
                Box(dc, ShadowSoft, null, 34, 182, 188, 24, 8);
                Box(dc, MetalDeep, Painter.Line(Colors.White, .32, 1.2), 32, 178, 192, 22, 8);
                var liquids = new[] { Color.FromRgb(64, 232, 176), Color.FromRgb(255, 184, 92), Color.FromRgb(255, 114, 138) };
                for (int i = 0; i < 3; i++)
                {
                    double x = 48 + i * 58, top = 98 + (i == 1 ? 8 : 0);
                    Box(dc, ShadowSoft, null, x + 2, top + 4, 42, 92, 21);
                    Box(dc, GlassFrost, GLASS_PEN, x, top, 42, 92, 21);
                    Box(dc, Painter.Grad(ColorsEx.Mix(liquids[i], Colors.White, .22), ColorsEx.Mix(liquids[i], Colors.Black, .18), 90), null, x + 4, top + 36 + i * 5, 34, 52 - i * 5, 17);
                    Box(dc, WhiteMid, null, x + 6, top + 36 + i * 5, 30, 4, 2);
                    GlassStreak(dc, x + 7, top + 12, 5, 36, 2.5, .64);
                    Ln(dc, RoundPen(Colors.White, .84, 2.6), x - 3, top - 1, x + 45, top - 1);
                }
                break;

            case Shape.Diploma:
                // Luxury gold-foil double frame + embossed laurel-star medallion (no heart!)
                Box(dc, null, Painter.Line(Color.FromRgb(255, 228, 146), .64, 2.2), 28, 110, 200, 98, 13);
                Box(dc, null, Painter.Line(Color.FromRgb(255, 228, 146), .32, 1.2), 35, 117, 186, 84, 9);
                // Embossed crimson ribbon tails beneath gold medallion
                dc.DrawGeometry(Red, null, G("M 116,162 L 106,196 L 122,188 L 128,198 L 134,188 L 150,196 L 140,162 Z"));
                Dot(dc, Shadow, null, 129, 152, 28);
                Dot(dc, Gold, Painter.Line(Colors.White, .52, 1.4), 128, 148, 27);
                Dot(dc, null, Painter.Line(Color.FromRgb(140, 86, 18), .45, 1.5), 128, 148, 21);
                Star(dc, Color.FromRgb(255, 250, 228) is var sc ? Painter.Solid(sc, .96) : WhiteHigh, null, 128, 148, 1.15);
                break;

            case Shape.LanguageCards:
                // Clean overlapped bilingual cards with crisp color indicators
                dc.PushTransform(F(new RotateTransform(-4.5, 96, 152)));
                Box(dc, ShadowSoft, null, 30, 108, 114, 86, 13);
                Box(dc, Paper, EDGE_SOFT, 28, 104, 114, 86, 13);
                Box(dc, MultiGrad(110, (Color.FromRgb(255, 198, 98), 0), (Color.FromRgb(242, 144, 68), 1)), null, 42, 118, 40, 11, 5.5);
                for (int i = 0; i < 3; i++)
                    Ln(dc, RoundPen(Color.FromRgb(92, 100, 122), .36, 2.2), 42, 142 + i * 12, 122 - (i == 2 ? 28 : 0), 142 + i * 12);
                dc.Pop();
                dc.PushTransform(F(new RotateTransform(4.5, 162, 154)));
                Box(dc, ShadowSoft, null, 110, 114, 118, 86, 13);
                Box(dc, Cream, EDGE_SOFT, 108, 110, 118, 86, 13);
                Box(dc, MultiGrad(110, (Color.FromRgb(82, 178, 246), 0), (Color.FromRgb(44, 122, 224), 1)), null, 122, 124, 42, 11, 5.5);
                for (int i = 0; i < 2; i++)
                    Ln(dc, RoundPen(Color.FromRgb(92, 100, 122), .36, 2.2), 122, 148 + i * 12, 206 - (i == 1 ? 30 : 0), 148 + i * 12);
                // Crisp minimal translation exchange dot-pair
                Dot(dc, MultiGrad(120, (Color.FromRgb(255, 122, 136), 0), (Color.FromRgb(220, 62, 92), 1)), null, 198, 174, 8.5);
                Dot(dc, WhiteHigh, null, 195.5, 171.5, 2.6);
                dc.Pop();
                break;

            case Shape.CameraLens:
                // Sleek Leica / Fluent studio camera: brushed-aluminum top deck + multi-coated CNC glass lens
                Box(dc, ShadowSoft, null, 10, 98, 236, 8, 0);
                Box(dc, Metal, null, 10, 72, 236, 28, 0);
                Ln(dc, Painter.Line(Colors.White, .72, 1.4), 14, 74, 242, 74);
                Ln(dc, Painter.Line(Colors.Black, .16, 1.2), 10, 100, 246, 100);
                // Optical viewfinder window with subtle blue AR coating
                Box(dc, InkDark, Painter.Line(Colors.White, .38, 1.1), 54, 78, 38, 15, 5);
                Box(dc, MultiGrad(135, (Color.FromRgb(108, 196, 255), 0), (Color.FromRgb(32, 62, 124), 1)), null, 60, 81, 26, 9, 3);
                // Brushed warm-gold flash bar + anodized coral shutter dot
                Box(dc, Gold, Painter.Line(Colors.White, .45, 1.0), 160, 79, 26, 13, 4);
                Dot(dc, Red, Painter.Line(Colors.White, .55, 1.2), 210, 85, 7.5);
                // Subtle tactile right-side grip rib texture
                Box(dc, Painter.Solid(dark, .28), null, 200, 108, 36, 106, 11);
                if (hi) for (int r = 0; r < 5; r++)
                    Ln(dc, RoundPen(Colors.White, .22, 2.2), 209, 124 + r * 18, 227, 124 + r * 18);
                // Multi-ring CNC machined lens assembly
                Dot(dc, Shadow, null, 124, 162, 64);
                Dot(dc, Metal, Painter.Line(Colors.White, .65, 1.6), 122, 154, 62);
                Dot(dc, InkDark, null, 122, 154, 52);
                Dot(dc, null, Painter.Line(Colors.White, .22, 1.6), 122, 154, 46);
                // Multi-coated sapphire-teal optical element
                Dot(dc, Rad(Color.FromRgb(94, 214, 248), Color.FromRgb(18, 44, 118), .34, .32, .78), null, 122, 154, 38);
                Dot(dc, Rad(Color.FromRgb(22, 34, 68), Color.FromRgb(8, 12, 26), .45, .45, .72), null, 122, 154, 21);
                // Optical crescent glare + dual specular dots
                dc.DrawGeometry(null, RoundPen(Colors.White, .58, 4.2), G("M 96,136 Q 108,122 128,122"));
                Dot(dc, WhiteHigh, null, 109, 141, 6.2);
                Dot(dc, Painter.Solid(Color.FromRgb(152, 236, 255), .75), null, 134, 168, 3.6);
                break;

            case Shape.PaintPalette:
                // Sculpted warm birch palette with glossy 3D paint dabs
                dc.DrawRectangle(MultiGrad(120, (Color.FromRgb(252, 238, 212), 0), (Color.FromRgb(210, 168, 114), 1)), null, new Rect(0, 0, 256, 256));
                if (hi) for (int i = 0; i < 4; i++)
                    dc.DrawGeometry(null, Painter.Line(Color.FromRgb(136, 92, 48), .14, 2.0), Gi($"M 34,{130 + i * 20} C 84,{110 + i * 19} 164,{106 + i * 21} 232,{136 + i * 19}"));
                Oval(dc, null, Painter.Line(Color.FromRgb(118, 78, 38), .42, 3.0), 194, 186, 21, 16);
                var paints = new (double X, double Y, double R, Color C)[]
                {
                    (76, 134, 14, Color.FromRgb(249, 104, 114)),
                    (106, 108, 16, Color.FromRgb(255, 198, 76)),
                    (140, 98, 17, Color.FromRgb(82, 196, 244)),
                    (174, 108, 15, Color.FromRgb(98, 212, 152)),
                    (200, 126, 13, Color.FromRgb(172, 128, 255)),
                };
                foreach (var p in paints)
                {
                    Dot(dc, ShadowSoft, null, p.X + 1.5, p.Y + 2.6, p.R + 1);
                    Dot(dc, Rad(ColorsEx.Mix(p.C, Colors.White, .38), ColorsEx.Mix(p.C, Colors.Black, .16), .35, .30, .78), null, p.X, p.Y, p.R);
                    Dot(dc, WhiteHigh, null, p.X - p.R * .3, p.Y - p.R * .34, p.R * .22);
                }
                break;

            case Shape.FilmStrip:
                // Sleek cinema celluloid band with minimalist widescreen frames (zero clipart hearts/plus signs)
                dc.PushTransform(F(new RotateTransform(-3.5, 128, 152)));
                Box(dc, Shadow, null, 6, 114, 248, 88, 10);
                Box(dc, InkDark, Painter.Line(Colors.White, .16, 1.2), 4, 108, 248, 86, 10);
                for (int i = 0; i < 11; i++)
                {
                    Box(dc, PaperWarm, null, 14 + i * 22, 114, 10.5, 7, 2.2);
                    Box(dc, PaperWarm, null, 14 + i * 22, 181, 10.5, 7, 2.2);
                }
                // Frame 1: Warm desert sunset
                Box(dc, MultiGrad(120, (Color.FromRgb(255, 198, 126), 0), (Color.FromRgb(222, 86, 104), 1)), null, 20, 128, 64, 46, 5);
                Dot(dc, Painter.Solid(Color.FromRgb(255, 246, 206), .92), null, 62, 142, 8);
                dc.DrawGeometry(Painter.Solid(Color.FromRgb(118, 42, 68), .72), null, G("M 20,174 L 40,152 L 58,166 L 70,156 L 84,174 Z"));
                // Frame 2: Deep twilight ocean horizon
                Box(dc, MultiGrad(125, (Color.FromRgb(106, 188, 255), 0), (Color.FromRgb(42, 74, 178), 1)), null, 96, 128, 64, 46, 5);
                Dot(dc, Painter.Solid(Colors.White, .86), null, 128, 148, 9);
                Box(dc, Painter.Solid(Color.FromRgb(22, 38, 96), .62), null, 96, 158, 64, 16, 2);
                Ln(dc, RoundPen(Colors.White, .48, 2.0), 116, 164, 140, 164);
                // Frame 3: Emerald aurora night
                Box(dc, MultiGrad(125, (Color.FromRgb(118, 232, 188), 0), (Color.FromRgb(24, 116, 112), 1)), null, 172, 128, 64, 46, 5);
                dc.DrawGeometry(Painter.Solid(Color.FromRgb(16, 62, 72), .68), null, G("M 172,174 Q 198,150 236,162 V 174 Z"));
                Dot(dc, WhiteHigh, null, 214, 141, 4.5);
                // Subtle glossy celluloid glare
                GlassStreak(dc, 16, 122, 224, 12, 4, .12);
                dc.Pop();
                break;

            case Shape.CanvasEasel:
                // Refined gallery frame with minimalist editorial sunset horizon + sleek oak ledge
                Box(dc, Shadow, null, 34, 74, 190, 126, 8);
                Box(dc, Paper, EDGE_SOFT, 32, 70, 192, 126, 8);
                // Minimalist gallery painting
                Box(dc, MultiGrad(125, (Color.FromRgb(255, 224, 168), 0), (Color.FromRgb(246, 134, 128), .58), (Color.FromRgb(138, 92, 174), 1)), null, 41, 79, 174, 108, 4);
                Dot(dc, Rad(Color.FromRgb(255, 250, 212), Color.FromArgb(0, 255, 210, 140)), null, 168, 108, 28);
                Dot(dc, Painter.Solid(Color.FromRgb(255, 246, 206), .96), null, 168, 108, 13);
                dc.DrawGeometry(MultiGrad(100, (Color.FromRgb(112, 92, 186), 0), (Color.FromRgb(58, 52, 124), 1)), null,
                    G("M 41,187 V 144 Q 82,114 126,142 Q 168,120 215,138 V 187 Z"));
                dc.DrawGeometry(MultiGrad(100, (Color.FromRgb(42, 124, 142), 0), (Color.FromRgb(22, 64, 88), 1)), null,
                    G("M 41,187 V 166 Q 94,148 148,170 Q 184,158 215,172 V 187 Z"));
                GlassStreak(dc, 44, 82, 54, 100, 4, .14);
                // Sleek oak easel ledge + brushed top clamp
                Box(dc, Shadow, null, 20, 196, 216, 18, 6);
                Box(dc, Wood, Painter.Line(Colors.White, .38, 1.2), 18, 192, 220, 18, 6);
                Box(dc, ShadowSoft, null, 108, 56, 40, 20, 6);
                Box(dc, Metal, EDGE_SOFT, 108, 52, 40, 20, 6);
                break;

            case Shape.BrushRoll:
                // Soft stitched leather/canvas pleats + chamfered brass clasps (no black boxes!)
                Box(dc, null, STITCH, 24, 90, 208, 126, 16);
                for (int i = 0; i < 5; i++)
                {
                    double x = 44 + i * 38;
                    Box(dc, DarkSoft, null, x + 2, 100, 24, 106, 12);
                    Box(dc, MultiGrad(0, (ColorsEx.Mix(a, Colors.White, .24), 0), (a, .45), (ColorsEx.Mix(b, Colors.Black, .14), 1)),
                        Painter.Line(Colors.White, .28, 1.0), x, 98, 24, 106, 12);
                }
                // Twin stitched leather straps with chamfered champagne-brass buckles
                foreach (double x in new[] { 34d, 190d })
                {
                    Box(dc, Shadow, null, x + 1, 132, 30, 44, 8);
                    Box(dc, LeatherSaddle, Painter.Line(Colors.White, .22, 1.1), x, 128, 30, 44, 8);
                    Box(dc, Gold, Painter.Line(Colors.White, .55, 1.1), x + 4, 141, 22, 17, 5);
                    Box(dc, LeatherSaddle, null, x + 9, 145, 12, 9, 2.5);
                }
                break;

            case Shape.RecipeTin:
                // Clean warm lacquered recipe tin with brass nameplate (zero overlapping ghost heart/spoon!)
                Box(dc, WhiteSoft, null, 14, 80, 228, 10, 5);
                Box(dc, DarkSoft, null, 14, 90, 228, 6, 3);
                // Recessed cream recipe nameplate centered cleanly
                Box(dc, ShadowSoft, null, 40, 114, 176, 86, 14);
                Box(dc, Paper, Painter.Line(Colors.White, .7, 1.4), 38, 110, 180, 86, 14);
                Box(dc, null, Painter.Line(Color.FromRgb(198, 146, 62), .55, 1.8), 46, 118, 164, 70, 9);
                // Brass corner pins on label
                foreach (var (px, py) in new[] { (54d, 126d), (202d, 126d), (54d, 180d), (202d, 180d) })
                    Dot(dc, Gold, null, px, py, 3.2);
                // Clean recipe title + ingredient bars
                Box(dc, Painter.Grad(Color.FromRgb(224, 96, 82), Color.FromRgb(186, 60, 56), 90), null, 68, 131, 88, 9, 4.5);
                for (int i = 0; i < 3; i++)
                    Ln(dc, RoundPen(Color.FromRgb(108, 96, 86), .42, 2.4), 68, 152 + i * 11, 184 - (i == 2 ? 32 : 0), 152 + i * 11);
                break;

            case Shape.Toolbox:
                // Precision industrial machined steel toolbox (horizontal ribs + dual toggle latches + sleek badge)
                Box(dc, WhiteMid, null, 16, 86, 224, 6, 3);
                Box(dc, DarkSoft, null, 16, 116, 224, 6, 2);
                // Horizontal machined stiffening ribs
                if (hi) for (int i = 0; i < 3; i++)
                {
                    double y = 148 + i * 20;
                    Ln(dc, Painter.Line(Colors.Black, .16, 2.2), 36, y, 220, y);
                    Ln(dc, Painter.Line(Colors.White, .32, 1.6), 36, y + 2.4, 220, y + 2.4);
                }
                // Twin chamfered steel toggle latches
                foreach (double x in new[] { 56d, 164d })
                {
                    Box(dc, Shadow, null, x + 1, 92, 36, 36, 8);
                    Box(dc, Metal, Painter.Line(Colors.White, .58, 1.2), x, 88, 36, 36, 8);
                    Box(dc, MetalDeep, null, x + 7, 108, 22, 10, 4);
                    Dot(dc, InkDark, null, x + 18, 98, 3.6);
                }
                // Clean center anodized plate
                Box(dc, ShadowSoft, null, 98, 152, 60, 26, 7);
                Box(dc, InkDark, Painter.Line(Colors.White, .28, 1.1), 98, 150, 60, 26, 7);
                Box(dc, Gold, null, 112, 160, 32, 6, 3);
                break;

            case Shape.FirstAid:
                // Braun-style clinical case with dimensional ruby medical cross
                Box(dc, ShadowSoft, null, 40, 92, 176, 116, 24);
                Box(dc, Paper, Painter.Line(Colors.White, .8, 1.6), 38, 88, 180, 118, 24);
                // Dimensional ruby cross with soft drop shadow & top bevel
                Box(dc, ShadowSoft, null, 110, 106, 38, 86, 10);
                Box(dc, ShadowSoft, null, 86, 130, 86, 38, 10);
                Box(dc, Red, null, 109, 103, 38, 86, 10);
                Box(dc, Red, null, 85, 127, 86, 38, 10);
                Box(dc, WhiteSoft, null, 113, 106, 30, 6, 3);
                Box(dc, WhiteSoft, null, 88, 130, 80, 6, 3);
                // Brushed side clasp accents
                Box(dc, Metal, EDGE_SOFT, 18, 128, 10, 38, 4);
                Box(dc, Metal, EDGE_SOFT, 228, 128, 10, 38, 4);
                break;

            case Shape.PlantPot:
                // Sculptural fluted ceramic planter (clean rim lip + soft cylindrical lighting, zero clipart heart!)
                Box(dc, MultiGrad(0, (Color.FromArgb(80, 255, 255, 255), 0), (Color.FromArgb(0, 255, 255, 255), .45), (Color.FromArgb(52, 0, 0, 0), 1)), null, 24, 88, 208, 142, 0);
                // Raised ceramic rim collar
                Box(dc, Painter.Grad(ColorsEx.Mix(a, Colors.White, .28), a, 90), Painter.Line(Colors.White, .48, 1.3), 24, 88, 208, 24, 10);
                Box(dc, DarkMid, null, 26, 112, 204, 7, 3);
                // Subtle architectural vertical fluting grooves
                if (hi) foreach (double x in new[] { 78d, 104d, 128d, 152d, 178d })
                {
                    Ln(dc, Painter.Line(Colors.Black, .12, 2.2), x, 128, x + (x - 128) * -.06, 212);
                    Ln(dc, Painter.Line(Colors.White, .24, 1.6), x + 2.4, 128, x + 2.4 + (x - 128) * -.06, 212);
                }
                GlassStreak(dc, 50, 126, 14, 82, 7, .24);
                break;

            case Shape.FishTank:
                // Serene crystal-glass aquarium with aqua caustic rays & sleek minimalist koi
                Box(dc, MultiGrad(120, (Color.FromArgb(220, 96, 226, 238), 0), (Color.FromArgb(230, 28, 104, 188), 1)), null, 20, 78, 216, 140, 14);
                // Soft underwater light rays from top
                if (hi)
                {
                    dc.DrawGeometry(MultiGrad(90, (Color.FromArgb(62, 255, 255, 255), 0), (Color.FromArgb(0, 255, 255, 255), 1)), null, G("M 56,78 L 106,78 L 138,196 L 78,196 Z"));
                    dc.DrawGeometry(MultiGrad(90, (Color.FromArgb(44, 255, 255, 255), 0), (Color.FromArgb(0, 255, 255, 255), 1)), null, G("M 134,78 L 178,78 L 204,186 L 154,186 Z"));
                }
                // Smooth curved sand contour
                dc.DrawGeometry(Cork, null, G("M 20,192 Q 72,174 128,188 Q 182,198 236,180 V 214 Q 236,224 216,224 H 38 Q 20,224 20,210 Z"));
                // Translucent aquatic foliage
                foreach (var (x, h) in new[] { (54.0, 62.0), (70.0, 42.0), (202.0, 54.0) })
                    dc.DrawGeometry(null, RoundPen(Color.FromRgb(42, 178, 126), .78, 5.5), Gi($"M {x},196 Q {x - 10},{196 - h * .5} {x + 3},{196 - h}"));
                // Sleek minimalist tropical fish (smooth teardrop body + clean tail fin, zero heavy black border)
                dc.DrawGeometry(MultiGrad(115, (Color.FromRgb(255, 168, 86), 0), (Color.FromRgb(234, 82, 54), 1)), null, G("M 148,146 L 178,128 Q 172,146 178,164 Z"));
                Oval(dc, MultiGrad(115, (Color.FromRgb(255, 206, 102), 0), (Color.FromRgb(242, 106, 52), 1)), null, 122, 146, 32, 17);
                Box(dc, Cream, null, 124, 130, 8, 32, 3);
                Dot(dc, InkDark, null, 105, 143, 3.6);
                Dot(dc, WhiteHigh, null, 103.8, 141.8, 1.4);
                // Rising glassy bubbles
                if (hi) foreach (var (x, y, r) in new[] { (90.0, 114.0, 4.6), (102.0, 98.0, 3.2), (186.0, 116.0, 3.8) })
                    Dot(dc, Painter.Solid(Colors.White, .22), Painter.Line(Colors.White, .72, 1.5), x, y, r);
                GlassStreak(dc, 30, 88, 10, 92, 5, .28);
                // Brushed dark-slate top light bar
                Box(dc, InkDark, Painter.Line(Colors.White, .28, 1.2), 18, 66, 220, 14, 6);
                Box(dc, Painter.Solid(Color.FromRgb(186, 248, 255), .65), null, 44, 78, 168, 3, 1.5);
                break;

            case Shape.Suitcase:
                // Rimowa-inspired ribbed shell + stitched saddle-leather straps + champagne-brass buckles
                if (hi) for (int i = 0; i < 5; i++)
                {
                    double x = 32 + i * 44;
                    Ln(dc, Painter.Line(Colors.White, .16, 2.2), x, 86, x, 218);
                }
                // Rounded molded corner bumpers with tiny brass rivets
                foreach (var (x, y) in new[] { (16.0, 78.0), (212.0, 78.0), (16.0, 200.0), (212.0, 200.0) })
                    Box(dc, LeatherSaddle, Painter.Line(Colors.White, .22, 1.1), x, y, 28, 28, 9);
                // Stitched leather straps + chamfered brass buckles
                foreach (double x in new[] { 66d, 166d })
                {
                    Box(dc, ShadowSoft, null, x + 2, 78, 24, 150, 3);
                    Box(dc, LeatherSaddle, null, x, 76, 24, 152, 3);
                    Ln(dc, STITCH_WARM, x + 4.5, 84, x + 4.5, 220);
                    Ln(dc, STITCH_WARM, x + 19.5, 84, x + 19.5, 220);
                    Box(dc, ShadowSoft, null, x - 2, 139, 28, 24, 6);
                    Box(dc, Gold, Painter.Line(Colors.White, .55, 1.1), x - 2, 136, 28, 24, 6);
                    Box(dc, LeatherSaddle, null, x + 6, 142, 12, 12, 2.5);
                }
                // Refined travel sticker badge centered cleanly
                dc.PushTransform(F(new RotateTransform(-7, 128, 124)));
                Dot(dc, ShadowSoft, null, 129, 126, 24);
                Dot(dc, Paper, null, 128, 124, 23);
                Dot(dc, MultiGrad(120, (Color.FromRgb(255, 198, 92), 0), (Color.FromRgb(242, 114, 78), 1)), null, 128, 124, 17);
                dc.DrawGeometry(Paper, null, G("M 116,133 L 128,114 L 140,133 Z"));
                dc.Pop();
                break;

            case Shape.Lunchbox:
                // Sleek modern Japanese Bento / matte lunchbox with sculpted glossy apple
                Box(dc, WhiteSoft, null, 24, 70, 208, 8, 4);
                Box(dc, DarkSoft, null, 24, 79, 208, 5, 2.5);
                Box(dc, ShadowSoft, null, 48, 96, 160, 102, 24);
                Box(dc, Paper, Painter.Line(Colors.White, .75, 1.5), 46, 92, 164, 104, 24);
                // Sculpted glossy apple emblem + subtle bento band accents (no dark outline!)
                Box(dc, Painter.Solid(Color.FromRgb(255, 146, 128), .22), null, 60, 106, 136, 7, 3.5);
                Box(dc, Painter.Solid(Color.FromRgb(255, 146, 128), .14), null, 74, 180, 108, 5, 2.5);
                Dot(dc, ShadowSoft, null, 129, 151, 25);
                Dot(dc, Rad(Color.FromRgb(255, 138, 124), Color.FromRgb(198, 42, 62), .34, .28, .78), null, 128, 147, 25);
                Dot(dc, WhiteMid, null, 118, 137, 5.8);
                dc.DrawGeometry(null, RoundPen(Color.FromRgb(112, 68, 38), .92, 3.8), G("M 128,123 Q 130,113 136,110"));
                Leaf(dc, MultiGrad(120, (Color.FromRgb(138, 224, 146), 0), (Color.FromRgb(36, 132, 80), 1)), 147, 121, .36, 28, false);
                // Brushed steel side snap latches
                foreach (double x in new[] { 44d, 188d })
                {
                    Box(dc, ShadowSoft, null, x + 1, 80, 24, 26, 7);
                    Box(dc, Metal, Painter.Line(Colors.White, .55, 1.1), x, 76, 24, 26, 7);
                    Box(dc, MetalDeep, null, x + 7, 86, 10, 6, 2.5);
                }
                break;

            case Shape.CoffeeMaker:
                // Gleaming faceted octagonal Italian Moka / Espresso maker with precision barometer dial!
                // Left/center/right architectural metallic facets (3D octagonal lighting)
                dc.DrawGeometry(Painter.Solid(Colors.White, .24), null, G("M 40,68 H 92 L 86,142 L 72,228 H 26 L 56,142 Z"));
                dc.DrawGeometry(Painter.Solid(Colors.Black, .16), null, G("M 164,68 H 216 L 200,142 L 230,228 H 184 L 170,142 Z"));
                Ln(dc, Painter.Line(Colors.White, .46, 1.8), 92, 72, 86, 142);
                Ln(dc, Painter.Line(Colors.White, .40, 1.8), 86, 142, 72, 224);
                Ln(dc, Painter.Line(Colors.Black, .18, 1.8), 164, 72, 170, 142);
                Ln(dc, Painter.Line(Colors.Black, .18, 1.8), 170, 142, 184, 224);
                // Cinched chrome waist collar band
                Box(dc, Shadow, null, 52, 140, 152, 12, 4);
                Box(dc, Metal, Painter.Line(Colors.White, .65, 1.2), 52, 136, 152, 12, 4);
                // Top lid rim sheen
                Box(dc, WhiteMid, null, 48, 72, 160, 6, 3);
                // Precision barista pressure gauge centered on lower boiler
                Dot(dc, Shadow, null, 128, 186, 30);
                Dot(dc, Metal, Painter.Line(Colors.White, .62, 1.4), 128, 182, 29);
                Dot(dc, InkDark, null, 128, 182, 23);
                Dot(dc, Cream, null, 128, 182, 19);
                for (int i = 0; i < 7; i++)
                {
                    double ang = Math.PI * (1 + i / 6.0);
                    Ln(dc, Painter.Line(Colors.Black, .62, 1.5), 128 + Math.Cos(ang) * 11, 182 + Math.Sin(ang) * 11, 128 + Math.Cos(ang) * 15, 182 + Math.Sin(ang) * 15);
                }
                Ln(dc, RoundPen(Color.FromRgb(226, 66, 62), .96, 2.8), 128, 182, 138, 172);
                Dot(dc, InkDark, null, 128, 182, 3.2);
                break;

            case Shape.PiggyBank:
                // Sculpted glazed-ceramic piggy bank with radial studio lighting & delicate features
                dc.DrawGeometry(Rad(Color.FromArgb(105, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), .32, .26, .68), null, PigFront);
                // Ceramic glaze highlight arc
                dc.DrawGeometry(null, RoundPen(Colors.White, .46, 6.5), G("M 56,120 C 68,92 100,80 132,78"));
                // Soft ceramic hooves
                foreach (double x in new[] { 58d, 96d, 148d, 184d })
                {
                    Box(dc, ShadowSoft, null, x + 1, 206, 26, 22, 11);
                    Box(dc, Painter.Grad(ColorsEx.Mix(b, Colors.Black, .06), ColorsEx.Mix(b, Colors.Black, .24), 95), null, x, 203, 26, 22, 11);
                }
                // Crisp recessed coin slot
                Box(dc, InkDark, Painter.Line(Colors.White, .38, 1.2), 96, 78, 64, 11, 5.5);
                // Sculpted ceramic snout (no thick dark cartoon outline)
                Box(dc, Shadow, null, 192, 148, 50, 42, 21);
                Box(dc, Painter.Grad(ColorsEx.Mix(a, Colors.White, .42), ColorsEx.Mix(a, Colors.Black, .04), 115), Painter.Line(Colors.White, .45, 1.3), 190, 142, 50, 42, 21);
                Oval(dc, Painter.Solid(dark, .48), null, 206, 163, 4.6, 7.6);
                Oval(dc, Painter.Solid(dark, .48), null, 224, 163, 4.6, 7.6);
                // Glossy ceramic eye + soft blush
                Dot(dc, InkDark, null, 152, 124, 7.5);
                Dot(dc, WhiteHigh, null, 149.4, 121.4, 2.8);
                Oval(dc, Painter.Solid(Colors.White, .32), null, 168, 146, 11, 6.2);
                break;

            case Shape.Ledger:
                // Luxury leather-bound financial ledger with gold-tooled spine & geometric $ crest (no heart!)
                Box(dc, DarkMid, null, 24, 50, 44, 178, 0);
                Box(dc, Painter.Solid(Color.FromRgb(255, 226, 142), .68), null, 64, 52, 3.5, 174, 0);
                foreach (double y in new[] { 70d, 114d, 158d, 200d })
                {
                    Box(dc, ShadowSoft, null, 25, y + 2, 36, 9, 4);
                    Box(dc, Painter.Solid(ColorsEx.Mix(a, Colors.White, .16)), null, 24, y, 36, 9, 4);
                    Ln(dc, GOLD_PEN, 28, y + 4.5, 56, y + 4.5);
                }
                Box(dc, null, Painter.Line(Color.FromRgb(255, 226, 142), .68, 2.2), 78, 68, 124, 138, 10);
                Box(dc, null, Painter.Line(Color.FromRgb(255, 226, 142), .34, 1.2), 85, 75, 110, 124, 7);
                // Gold-tooled diamond medallion with crisp $
                dc.DrawGeometry(Painter.Solid(Color.FromRgb(255, 226, 142), .16), GOLD_PEN, G("M 140,104 L 166,130 L 140,156 L 114,130 Z"));
                DollarMark(dc, 140, 130, 1.0, Color.FromRgb(255, 232, 156), .92);
                Ln(dc, GOLD_PEN, 110, 174, 170, 174);
                Ln(dc, Painter.Line(Color.FromRgb(255, 226, 142), .55, 1.8), 124, 185, 156, 185);
                // Burgundy elastic strap + champagne-gold clasp
                Box(dc, ShadowSoft, null, 194, 50, 20, 178, 2);
                Box(dc, MultiGrad(90, (Color.FromRgb(176, 56, 72), 0), (Color.FromRgb(102, 26, 42), 1)), null, 192, 48, 20, 180, 2);
                Box(dc, Gold, Painter.Line(Colors.White, .48, 1.1), 188, 120, 28, 22, 6);
                Box(dc, InkDark, null, 198, 126, 8, 10, 2.5);
                break;

            case Shape.CashRegister:
                // Sleek modern-retro POS terminal with glowing mint display + tactile ivory keypad
                Box(dc, ShadowSoft, null, 34, 86, 188, 34, 10);
                Box(dc, InkDark, Painter.Line(Colors.White, .22, 1.2), 34, 84, 188, 32, 10);
                Box(dc, MultiGrad(110, (Color.FromRgb(166, 246, 198), 0), (Color.FromRgb(52, 174, 122), 1)), null, 42, 90, 172, 20, 6);
                for (int i = 0; i < 5; i++) Box(dc, Painter.Solid(Color.FromRgb(16, 44, 34), .82), null, 54 + i * 30, 95, 18, 10, 2.5);
                for (int r = 0; r < 3; r++)
                    for (int c = 0; c < 4; c++)
                    {
                        double x = 42 + c * 35, y = 126 + r * 20.5;
                        Box(dc, ShadowSoft, null, x + 1, y + 2.2, 28, 15.5, 6);
                        Box(dc, Paper, Painter.Line(Colors.White, .6, 1.0), x, y, 28, 15.5, 6);
                        if (hi) Dot(dc, Painter.Solid(Color.FromRgb(42, 46, 62), .30), null, x + 14, y + 7.7, 2.2);
                    }
                // Tall coral TOTAL key
                Box(dc, ShadowSoft, null, 184, 128, 34, 56, 9);
                Box(dc, Red, Painter.Line(Colors.White, .42, 1.1), 182, 126, 34, 56, 9);
                Box(dc, WhiteMid, null, 190, 134, 18, 4, 2);
                // Clean drawer seam & chrome handle
                Ln(dc, Painter.Line(Colors.White, .38, 1.8), 28, 196, 228, 196);
                Ln(dc, EDGE, 28, 198.5, 228, 198.5);
                Box(dc, ShadowSoft, null, 94, 208, 68, 13, 6.5);
                Box(dc, Metal, Painter.Line(Colors.White, .58, 1.1), 94, 206, 68, 13, 6.5);
                break;

            case Shape.CoinJar:
                // Crystal apothecary jar packed with gleaming metallic gold/silver coins
                Box(dc, MetalDeep, Painter.Line(Colors.White, .42, 1.2), 82, 54, 92, 28, 9);
                for (int i = 0; i < 5; i++) Ln(dc, Painter.Line(Colors.White, .32, 2.0), 94 + i * 17, 60, 94 + i * 17, 76);
                foreach (var (x, y, r, gold) in new[] { (88.0, 194.0, 21.0, true), (128.0, 184.0, 23.0, false), (166.0, 194.0, 20.0, true), (108.0, 212.0, 19.0, false), (150.0, 212.0, 20.0, true), (184.0, 174.0, 17.0, true), (72.0, 172.0, 16.0, false) })
                {
                    Dot(dc, ShadowSoft, null, x + 1, y + 2.2, r);
                    Dot(dc, gold ? Gold : Metal, Painter.Line(Colors.White, .48, 1.2), x, y, r);
                    Dot(dc, null, Painter.Line(Colors.Black, .18, 1.2), x, y, r - 5);
                }
                Box(dc, ShadowSoft, null, 68, 108, 88, 32, 7);
                Box(dc, Paper, EDGE_SOFT, 66, 104, 88, 32, 8);
                Ln(dc, RoundPen(Color.FromRgb(82, 90, 110), .38, 2.4), 78, 116, 140, 116);
                Ln(dc, RoundPen(Color.FromRgb(82, 90, 110), .26, 2.0), 78, 126, 122, 126);
                GlassStreak(dc, 54, 88, 11, 108, 5.5, .36);
                break;

            case Shape.SafeBox:
                // Swiss-vault titanium safe door with radial brushed dial & 3-spoke champagne-brass wheel
                Box(dc, Shadow, null, 38, 66, 180, 156, 16);
                Box(dc, Painter.Grad(ColorsEx.Mix(a, Colors.Black, .30), ColorsEx.Mix(b, Colors.Black, .20), 115), Painter.Line(Colors.White, .24, 1.4), 40, 66, 176, 154, 15);
                Box(dc, null, Painter.Line(Colors.White, .34, 1.6), 49, 75, 158, 136, 10);
                Box(dc, null, Painter.Line(Colors.Black, .22, 1.5), 55, 81, 146, 124, 8);
                foreach (var (x, y) in new[] { (58.0, 84.0), (198.0, 84.0), (58.0, 198.0), (198.0, 198.0) }) Rivet(dc, x, y, 4.6);
                // Combination dial
                Dot(dc, Shadow, null, 107, 130, 34);
                Dot(dc, Metal, Painter.Line(Colors.White, .62, 1.4), 106, 126, 33);
                Dot(dc, InkDark, null, 106, 126, 25);
                for (int i = 0; i < 12; i++)
                {
                    double ang = i * Math.PI / 6;
                    Ln(dc, Painter.Line(Colors.White, i % 3 == 0 ? .85 : .42, i % 3 == 0 ? 1.8 : 1.2), 106 + Math.Cos(ang) * 16, 126 + Math.Sin(ang) * 16, 106 + Math.Cos(ang) * 21, 126 + Math.Sin(ang) * 21);
                }
                Ln(dc, RoundPen(Color.FromRgb(255, 198, 94), .96, 3.0), 106, 126, 117, 114);
                Dot(dc, Metal, null, 106, 126, 4.8);
                // 3-spoke brass vault handle
                Dot(dc, Shadow, null, 168, 154, 19);
                for (int i = 0; i < 3; i++)
                {
                    double ang = -Math.PI / 2 + i * 2 * Math.PI / 3;
                    Ln(dc, RoundPen(Gold, 8.5), 166, 150, 166 + Math.Cos(ang) * 28, 150 + Math.Sin(ang) * 28);
                    Dot(dc, Gold, Painter.Line(Colors.White, .52, 1.0), 166 + Math.Cos(ang) * 28, 150 + Math.Sin(ang) * 28, 5.2);
                }
                Dot(dc, Gold, Painter.Line(Colors.White, .62, 1.4), 166, 150, 15);
                Dot(dc, InkDark, null, 166, 150, 5.5);
                // Heavy steel hinges
                Box(dc, MetalDeep, Painter.Line(Colors.White, .32, 1.1), 30, 92, 14, 28, 5);
                Box(dc, MetalDeep, Painter.Line(Colors.White, .32, 1.1), 30, 166, 14, 28, 5);
                break;

            case Shape.Certificate:
                // Archival parchment document with delicate gold-foil frame & sculpted scalloped rosette seal
                Box(dc, ShadowSoft, null, 46, 90, 164, 126, 9);
                Box(dc, Paper, EDGE_SOFT, 44, 86, 168, 128, 10);
                Box(dc, null, Painter.Line(Color.FromRgb(198, 148, 52), .78, 2.4), 54, 96, 148, 108, 6);
                Box(dc, null, Painter.Line(Color.FromRgb(198, 148, 52), .36, 1.2), 60, 102, 136, 96, 4);
                if (hi) for (int i = 0; i < 3; i++)
                    dc.DrawGeometry(null, Painter.Line(Color.FromRgb(198, 148, 52), .22, 1.2), Gi($"M 68,{118 + i * 9} Q 104,{111 + i * 9} 128,{118 + i * 9} T 188,{118 + i * 9}"));
                Box(dc, InkDark, null, 92, 114, 72, 5.5, 2.8);
                Ln(dc, RoundPen(Color.FromRgb(92, 96, 118), .44, 2.2), 84, 132, 172, 132);
                Ln(dc, RoundPen(Color.FromRgb(92, 96, 118), .32, 2.0), 96, 144, 160, 144);
                Ln(dc, RoundPen(Color.FromRgb(92, 96, 118), .28, 1.8), 80, 182, 144, 182);
                // Crimson ribbon tails + scalloped champagne-gold foil seal
                dc.DrawGeometry(Red, null, G("M 176,162 L 166,208 L 182,196 L 198,212 L 194,162 Z"));
                Dot(dc, Shadow, null, 186, 162, 23);
                Dot(dc, Gold, Painter.Line(Colors.White, .58, 1.4), 185, 158, 22);
                Dot(dc, null, Painter.Line(Color.FromRgb(138, 86, 18), .42, 1.4), 185, 158, 16);
                Star(dc, WhiteHigh, null, 185, 158, .85);
                break;

            case Shape.AppleCrate:
                // Slatted warm cedar orchard crate with brushed steel nails
                foreach (double y in new[] { 96d, 132d, 168d, 202d })
                {
                    Box(dc, DarkMid, null, 24, y, 208, 6, 3);
                    Ln(dc, Painter.Line(Colors.White, .26, 1.8), 28, y - 3.5, 228, y - 3.5);
                }
                foreach (double x in new[] { 42d, 190d })
                {
                    Box(dc, ShadowSoft, null, x + 2, 78, 24, 150, 5);
                    Box(dc, WoodDark, Painter.Line(Colors.White, .2, 1.1), x, 76, 24, 152, 5);
                    foreach (double y in new[] { 92d, 138d, 184d, 212d }) Rivet(dc, x + 12, y, 3.0);
                }
                break;

            case Shape.SnowGlobe:
                // Magical frosted-glass snow dome: alpine twilight sky, layered pines, warm cabin glow & glass crescent!
                Oval(dc, MultiGrad(135, (Color.FromRgb(32, 58, 108), 0), (Color.FromRgb(94, 164, 236), .58), (Color.FromRgb(214, 240, 255), 1)), null, 128, 114, 88, 88);
                // Rolling snowy hills
                dc.DrawGeometry(MultiGrad(90, (Color.FromRgb(255, 255, 255), 0), (Color.FromRgb(218, 234, 252), 1)), null,
                    G("M 48,162 Q 92,138 136,154 Q 176,164 208,148 V 184 Q 208,194 188,194 H 68 Q 48,194 48,184 Z"));
                // Minimalist layered alpine pine silhouette (left)
                dc.DrawGeometry(MultiGrad(110, (Color.FromRgb(82, 198, 156), 0), (Color.FromRgb(22, 102, 78), 1)), null,
                    G("M 94,160 L 76,136 H 85 L 72,116 H 82 L 94,94 L 106,116 H 116 L 103,136 H 112 Z"));
                // Cozy miniature alpine cabin with warm amber lit window (right)
                Box(dc, WoodDark, null, 136, 132, 40, 28, 3);
                dc.DrawGeometry(Paper, null, G("M 130,134 L 156,112 L 182,134 Z"));
                Dot(dc, Rad(Color.FromArgb(150, 255, 214, 110), Color.FromArgb(0, 255, 180, 60)), null, 156, 146, 16);
                Box(dc, Painter.Solid(Color.FromRgb(255, 232, 148)), null, 150, 140, 12, 12, 2.5);
                // Crisp falling snowflakes
                if (hi) foreach (var (x, y, r) in new[] { (76.0, 82.0, 2.8), (112.0, 68.0, 3.2), (144.0, 74.0, 2.6), (178.0, 92.0, 3.0), (124.0, 102.0, 2.4), (66.0, 118.0, 2.2), (188.0, 126.0, 2.2) })
                    Dot(dc, WhiteHigh, null, x, y, r);
                // Glass dome specular rim & sweeping glare
                Oval(dc, null, Painter.Line(Colors.White, .58, 2.2), 128, 114, 88, 88);
                dc.DrawGeometry(null, RoundPen(Colors.White, .56, 6.5), G("M 66,92 Q 78,58 114,48"));
                // Walnut & champagne-brass pedestal base
                Box(dc, Shadow, null, 62, 182, 132, 44, 12);
                Box(dc, WoodDark, Painter.Line(Colors.White, .26, 1.3), 62, 178, 132, 46, 12);
                Box(dc, Gold, Painter.Line(Colors.White, .48, 1.1), 86, 194, 84, 14, 5);
                break;

            case Shape.Umbrella:
                // Sleek translucent frosted-glass canopy with 3D panel shading, ribs & curved J-handle
                dc.DrawGeometry(null, RoundPen(Gold, 5.2), UmbrellaHook);
                Ln(dc, RoundPen(Metal, 4.2), 128, 80, 128, 160);
                // Canopy shadow + translucent frosted glass fill
                dc.PushTransform(F(new TranslateTransform(0, 5)));
                dc.DrawGeometry(ShadowSoft, null, UmbrellaCanopy);
                dc.Pop();
                dc.DrawGeometry(MultiGrad(115, (Color.FromArgb(228, 255, 255, 255), 0), (Color.FromArgb(148, 224, 240, 255), .65), (Color.FromArgb(92, 186, 218, 255), 1)),
                    Painter.Line(Colors.White, .78, 1.8), UmbrellaCanopy);
                // Subtle center panel highlight for 3D dome volume
                dc.DrawGeometry(Painter.Solid(Colors.White, .24), null, G("M 128,86 Q 98,116 98,154 Q 128,144 158,154 Q 158,116 128,86 Z"));
                for (int i = 0; i < 4; i++)
                {
                    double x = 68 + i * 40;
                    dc.DrawGeometry(null, Painter.Line(Colors.White, .58, 1.8), Gi($"M 128,86 Q {(128 + x) * .5},116 {x},156"));
                }
                Dot(dc, Gold, null, 128, 82, 5.2);
                break;

            case Shape.Pumpkin:
                // Sculptural ribbed gourd with warm inner candlelight radiating through crisp carved features
                // Soft 3D vertical lobe shading (zero stray forehead triangle lines!)
                foreach (double x in new[] { 62d, 100d, 156d, 194d })
                {
                    double bend = x < 128 ? -10 : 10;
                    dc.DrawGeometry(null, Painter.Line(Colors.Black, .16, 3.0), Gi($"M {x},80 Q {x + bend},152 {x},222"));
                    dc.DrawGeometry(null, Painter.Line(Colors.White, .22, 1.8), Gi($"M {x + 3},84 Q {x + bend + 3},152 {x + 3},218"));
                }
                // Warm inner ambient candlelight halo
                Oval(dc, Rad(Color.FromArgb(110, 255, 226, 120), Color.FromArgb(0, 255, 130, 30)), null, 128, 166, 72, 56);
                var lanternGlow = MultiGrad(90, (Color.FromRgb(255, 252, 210), 0), (Color.FromRgb(255, 190, 68), .65), (Color.FromRgb(242, 118, 34), 1));
                var carveEdge = Painter.Line(Color.FromRgb(126, 46, 12), .55, 1.8);
                dc.DrawGeometry(lanternGlow, carveEdge, G("M 74,142 L 100,122 L 96,148 Z M 182,142 L 156,122 L 160,148 Z"));
                dc.DrawGeometry(lanternGlow, carveEdge, G("M 119,154 L 137,154 L 128,167 Z"));
                dc.DrawGeometry(lanternGlow, carveEdge, G("M 78,180 Q 92,194 106,182 Q 117,196 128,184 Q 139,196 150,182 Q 164,194 178,180 L 172,204 Q 150,218 128,210 Q 106,218 84,204 Z"));
                break;

            case Shape.GiftBox:
                // Luxury boutique gift wrap with silky satin champagne-gold ribbon cross
                if (hi) for (int r = 0; r < 3; r++) for (int c = 0; c < 5; c++)
                    if ((r + c) % 2 == 0) Dot(dc, Painter.Solid(Colors.White, .16), null, 54 + c * 36, 104 + r * 40, 3.6);
                Box(dc, ShadowSoft, null, 111, 74, 38, 154, 0);
                Box(dc, ShadowSoft, null, 24, 136, 208, 34, 0);
                Box(dc, Gold, Painter.Line(Colors.White, .42, 1.1), 112, 74, 32, 154, 0);
                Box(dc, WhiteSoft, null, 117, 74, 5, 154, 0);
                Box(dc, Gold, Painter.Line(Colors.White, .42, 1.1), 24, 134, 208, 30, 0);
                Box(dc, WhiteSoft, null, 24, 139, 208, 5, 0);
                break;

            case Shape.LoveLetter:
                // Fine stationery envelope folds with soft cast flap shadow + postage stamp + glossy ruby wax seal
                dc.DrawGeometry(ShadowSoft, null, G("M 18,78 L 128,158 L 238,78 Z"));
                dc.DrawGeometry(Painter.Solid(Colors.White, .16), null, G("M 18,74 L 128,150 L 238,74 Z"));
                Ln(dc, Painter.Line(Colors.White, .52, 2.0), 20, 78, 128, 150);
                Ln(dc, Painter.Line(Colors.White, .52, 2.0), 236, 78, 128, 150);
                Ln(dc, Painter.Line(Colors.Black, .14, 1.8), 20, 218, 128, 152);
                Ln(dc, Painter.Line(Colors.Black, .14, 1.8), 236, 218, 128, 152);
                // Crisp minimalist postage stamp
                Box(dc, ShadowSoft, null, 184, 88, 40, 48, 5);
                Box(dc, Paper, EDGE_SOFT, 182, 86, 40, 48, 5);
                Box(dc, Painter.Solid(Color.FromRgb(249, 112, 102), .16), null, 187, 91, 30, 38, 3);
                Heart(dc, Red, null, 202, 110, .86);
                // Glossy 3D ruby wax seal
                Dot(dc, Shadow, null, 130, 162, 33);
                Dot(dc, Rad(Color.FromRgb(255, 114, 128), Color.FromRgb(154, 24, 50), .34, .30, .78), Painter.Line(Colors.White, .38, 1.4), 128, 158, 31);
                Dot(dc, null, Painter.Line(Colors.White, .32, 1.5), 128, 158, 24);
                Heart(dc, Cream, null, 128, 157, 1.38);
                Dot(dc, WhiteHigh, null, 117, 146, 3.8);
                break;

            case Shape.CakeStand:
                // Refined modern patisserie layer cake with continuous scalloped drip & properly pivoted sprinkles
                Box(dc, MultiGrad(95, (Color.FromRgb(255, 224, 174), 0), (Color.FromRgb(230, 174, 114), 1)), null, 16, 130, 224, 78, 6);
                Box(dc, MultiGrad(90, (Color.FromRgb(255, 126, 156), 0), (Color.FromRgb(224, 78, 112), 1)), null, 16, 166, 224, 14, 3);
                Box(dc, Cream, null, 16, 180, 224, 7, 2);
                // Continuous scalloped cream frosting drip (no floating disconnected pills!)
                dc.PushTransform(F(new TranslateTransform(0, 3)));
                dc.DrawGeometry(ShadowSoft, null, CakeFrosting);
                dc.Pop();
                dc.DrawGeometry(Cream, Painter.Line(Colors.White, .72, 1.4), CakeFrosting);
                // Properly pivoted pastel sprinkles
                if (hi)
                {
                    var sprinkles = new[] { Color.FromRgb(255, 110, 136), Color.FromRgb(82, 192, 238), Color.FromRgb(255, 206, 86), Color.FromRgb(166, 132, 255), Color.FromRgb(96, 210, 154) };
                    var pts = new (double X, double Y, double A)[] { (46, 112, 24), (82, 108, -28), (114, 116, 18), (148, 108, -22), (182, 116, 32), (212, 110, -18), (64, 150, -24), (118, 154, 28), (168, 150, -16), (206, 154, 22) };
                    for (int i = 0; i < pts.Length; i++)
                    {
                        var (sx, sy, sa) = pts[i];
                        dc.PushTransform(F(new RotateTransform(sa, sx, sy)));
                        Box(dc, Painter.Solid(sprinkles[i % sprinkles.Length]), null, sx - 5, sy - 2, 10, 4, 2);
                        dc.Pop();
                    }
                }
                // Glossy ruby berries along top rim
                foreach (var (x, y) in new[] { (72.0, 100.0), (184.0, 100.0) })
                {
                    Dot(dc, ShadowSoft, null, x + 1, y + 2, 10);
                    Dot(dc, Rad(Color.FromRgb(255, 126, 138), Color.FromRgb(178, 28, 56), .34, .30, .78), null, x, y, 9.5);
                    Dot(dc, WhiteHigh, null, x - 3, y - 3.2, 2.6);
                }
                // Brushed champagne-gold cake pedestal plate
                Box(dc, ShadowSoft, null, 14, 210, 228, 16, 8);
                Box(dc, Gold, Painter.Line(Colors.White, .55, 1.2), 14, 206, 228, 16, 8);
                break;

            case Shape.Passport:
                // Luxury travel passport with crisp champagne-gold foil emblem & stitched edge
                Box(dc, null, Painter.Line(Color.FromRgb(255, 228, 146), .72, 2.2), 46, 62, 166, 154, 10);
                Box(dc, null, Painter.Line(Color.FromRgb(255, 228, 146), .34, 1.2), 53, 69, 152, 140, 7);
                Dot(dc, null, Painter.Line(Color.FromRgb(255, 228, 146), .88, 2.4), 129, 118, 30);
                dc.DrawGeometry(null, Painter.Line(Color.FromRgb(255, 228, 146), .78, 1.8), EE(129, 118, 14, 30));
                Ln(dc, Painter.Line(Color.FromRgb(255, 228, 146), .78, 1.8), 99, 118, 159, 118);
                Ln(dc, Painter.Line(Color.FromRgb(255, 228, 146), .54, 1.5), 102, 105, 156, 105);
                Ln(dc, Painter.Line(Color.FromRgb(255, 228, 146), .54, 1.5), 102, 131, 156, 131);
                Box(dc, Gold, null, 90, 164, 78, 8, 4);
                Ln(dc, RoundPen(Color.FromRgb(255, 228, 146), .64, 2.2), 106, 186, 152, 186);
                // Biometric e-passport chip mark
                Box(dc, null, Painter.Line(Color.FromRgb(255, 228, 146), .72, 1.8), 116, 196, 26, 14, 3);
                Dot(dc, Painter.Solid(Color.FromRgb(255, 228, 146), .78), null, 129, 203, 3.2);
                break;

            case Shape.MoneyEnvelope:
                // Tailored pocket envelope folds + gleaming brushed-gold coin seal
                dc.DrawGeometry(Painter.Solid(Colors.White, .10), null, G("M 14,96 L 128,176 L 242,96 Z"));
                Ln(dc, Painter.Line(Colors.White, .46, 2.2), 16, 100, 128, 178);
                Ln(dc, Painter.Line(Colors.White, .46, 2.2), 240, 100, 128, 178);
                Ln(dc, Painter.Line(Colors.Black, .14, 2.0), 16, 222, 128, 180);
                Ln(dc, Painter.Line(Colors.Black, .14, 2.0), 240, 222, 128, 180);
                Box(dc, WhiteSoft, null, 16, 94, 224, 5, 2.5);
                Dot(dc, Shadow, null, 130, 178, 32);
                Dot(dc, Rad(Color.FromRgb(255, 244, 192), Color.FromRgb(186, 124, 28), .34, .30, .78), Painter.Line(Colors.White, .60, 1.5), 128, 174, 30);
                Dot(dc, null, Painter.Line(Color.FromRgb(138, 84, 18), .44, 1.5), 128, 174, 23);
                DollarMark(dc, 128, 174, 1.12, Color.FromRgb(94, 54, 14), .88);
                Dot(dc, WhiteHigh, null, 116, 160, 3.8);
                break;

            case Shape.InvoiceFolder:
                // Clean pocket lip + crisp label block + embossed verified stamp with zero border collision
                Box(dc, WhiteSoft, null, 20, 96, 216, 5, 2.5);
                Box(dc, DarkSoft, null, 20, 102, 216, 4, 2);
                Box(dc, Painter.Solid(Colors.White, .14), Painter.Line(Colors.White, .42, 1.6), 34, 122, 126, 68, 12);
                Box(dc, WhiteMid, null, 46, 134, 58, 7.5, 3.8);
                Ln(dc, RoundPen(Colors.White, .46, 2.4), 46, 155, 144, 155);
                Ln(dc, RoundPen(Colors.White, .32, 2.2), 46, 169, 118, 169);
                // Embossed circular verified seal cleanly positioned right
                Dot(dc, ShadowSoft, null, 194, 162, 27);
                Dot(dc, MultiGrad(120, (Color.FromRgb(255, 255, 255), 0), (Color.FromRgb(224, 244, 234), 1)), null, 193, 158, 26);
                Dot(dc, null, Painter.Line(Color.FromRgb(42, 168, 116), .85, 2.6), 193, 158, 21);
                dc.DrawGeometry(null, RoundPen(Color.FromRgb(32, 152, 104), .96, 4.6), G("M 183,158 L 190,165 L 204,150"));
                if (hi) Ln(dc, STITCH, 26, 208, 230, 208);
                break;

            case Shape.PartyPopper:
                // Festive striped metallic confetti cone
                Box(dc, ShadowSoft, null, 48, 198, 166, 24, 12);
                dc.DrawGeometry(MultiGrad(115, (Color.FromRgb(255, 212, 118), 0), (Color.FromRgb(242, 92, 118), 1)), Painter.Line(Colors.White, .45, 1.4), PopperCone);
                dc.PushClip(PopperCone);
                for (int i = 0; i < 8; i++)
                    Ln(dc, Painter.Line(Colors.White, .32, 10), 10, 256 - i * 32, 246, 114 - i * 32);
                dc.Pop();
                Box(dc, Gold, Painter.Line(Colors.White, .52, 1.3), 42, 102, 172, 20, 10);
                Star(dc, WhiteHigh, null, 128, 168, 1.1);
                break;

            case Shape.AlarmClock:
                // Precision Dieter-Rams dial with brushed champagne bezel, 12 ticks, 10:10 hands & glass dome glare
                Dot(dc, Shadow, null, 128, 148, 68);
                Dot(dc, Gold, Painter.Line(Colors.White, .62, 1.5), 128, 142, 66);
                Dot(dc, InkDark, null, 128, 142, 57);
                Dot(dc, Rad(Color.FromRgb(255, 254, 250), Color.FromRgb(234, 228, 216), .40, .35, .82), null, 128, 142, 53);
                for (int i = 0; i < 12; i++)
                {
                    double ang = i * Math.PI / 6;
                    bool major = i % 3 == 0;
                    Ln(dc, RoundPen(Color.FromRgb(26, 28, 40), major ? .88 : .38, major ? 3.2 : 1.7),
                        128 + Math.Cos(ang) * 43, 142 + Math.Sin(ang) * 43,
                        128 + Math.Cos(ang) * (major ? 35 : 39), 142 + Math.Sin(ang) * (major ? 35 : 39));
                }
                // Hour + minute + coral second hand
                Ln(dc, RoundPen(Color.FromRgb(24, 26, 38), .96, 5.4), 128, 142, 105, 128);
                Ln(dc, RoundPen(Color.FromRgb(24, 26, 38), .96, 3.8), 128, 142, 156, 117);
                Ln(dc, RoundPen(Color.FromRgb(238, 72, 78), .92, 2.0), 128, 142, 140, 172);
                Dot(dc, Red, null, 128, 142, 5.2);
                Dot(dc, WhiteHigh, null, 128, 142, 1.8);
                // Curved glass reflection
                dc.DrawGeometry(null, RoundPen(Colors.White, .46, 5.0), G("M 92,118 Q 108,98 138,98"));
                // Angled brass feet
                dc.DrawGeometry(Gold, EDGE_SOFT, G("M 68,214 L 86,214 L 78,228 L 60,228 Z"));
                dc.DrawGeometry(Gold, EDGE_SOFT, G("M 170,214 L 188,214 L 196,228 L 178,228 Z"));
                break;
        }
    }

    // =====================================================================
    // FRONT OVERLAY — 3D hardware, handles, bows & coins wrapping over the rim
    // =====================================================================
    public static void DrawFrontOverlay(DrawingContext dc, Design d, Color a, Color b, Color dark, Color light, int size)
    {
        if (NewModels.Has(d.Shape)) { NewModels.DrawFrontOverlay(dc, d, a, b, dark, light, size); return; }
        bool hi = size >= 48;
        switch (d.Shape)
        {
            case Shape.Clipboard:
                Box(dc, Shadow, null, 88, 36, 82, 52, 16);
                Box(dc, Metal, Painter.Line(Colors.White, .65, 1.4), 86, 32, 84, 52, 16);
                Box(dc, MetalDeep, null, 100, 44, 56, 22, 9);
                Dot(dc, InkDark, null, 128, 46, 4.8);
                Box(dc, WhiteMid, null, 96, 36, 64, 4.5, 2.2);
                break;

            case Shape.Toolbox:
                Box(dc, ShadowSoft, null, 80, 46, 100, 48, 20);
                dc.DrawGeometry(Metal, Painter.Line(Colors.White, .58, 1.3), ToolHandle);
                Box(dc, InkDark, Painter.Line(Colors.White, .28, 1.1), 102, 41, 52, 17, 8);
                Box(dc, WhiteSoft, null, 108, 44, 40, 3.5, 1.8);
                break;

            case Shape.FirstAid:
                dc.DrawGeometry(Paper, Painter.Line(Colors.White, .75, 1.3), AidHandle);
                break;

            case Shape.Suitcase:
                dc.DrawGeometry(LeatherSaddle, Painter.Line(Colors.White, .28, 1.2), CaseHandle);
                foreach (double x in new[] { 88d, 156d })
                {
                    Box(dc, ShadowSoft, null, x + 1, 62, 12, 18, 4);
                    Box(dc, Gold, Painter.Line(Colors.White, .52, 1.1), x, 60, 12, 18, 4);
                }
                break;

            case Shape.Lunchbox:
                dc.DrawGeometry(Metal, Painter.Line(Colors.White, .58, 1.2), LunchHandle);
                Box(dc, InkDark, null, 104, 49, 48, 13, 6.5);
                Box(dc, WhiteSoft, null, 110, 52, 36, 3, 1.5);
                break;

            case Shape.CoffeeMaker:
                // Sculpted matte-obsidian arched handle + angled metallic pour spout + finial lid knob
                dc.DrawGeometry(null, RoundPen(Color.FromRgb(22, 24, 34), .96, 13), G("M 206,90 H 228 Q 240,90 238,112 L 228,166 Q 224,178 210,174"));
                dc.DrawGeometry(null, RoundPen(Colors.White, .26, 3.2), G("M 210,88 H 226 Q 234,88 232,104"));
                dc.DrawGeometry(Metal, Painter.Line(Colors.White, .58, 1.2), G("M 42,80 L 18,86 L 34,112 L 48,106 Z"));
                Box(dc, ShadowSoft, null, 118, 54, 20, 16, 7);
                Box(dc, InkDark, Painter.Line(Colors.White, .34, 1.1), 118, 52, 20, 16, 7);
                break;

            case Shape.PiggyBank:
                // Delicate curly ceramic tail + gleaming 3D gold coin mid-drop into the slot
                dc.DrawGeometry(null, RoundPen(ColorsEx.Mix(b, Colors.Black, .10), .92, 6.0), G("M 24,154 C 8,146 10,128 22,130 C 32,132 28,144 18,143"));
                dc.PushTransform(F(new RotateTransform(-12, 128, 44)));
                Dot(dc, ShadowSoft, null, 129, 48, 22);
                Dot(dc, Rad(Color.FromRgb(255, 246, 198), Color.FromRgb(188, 126, 28), .34, .30, .78), Painter.Line(Colors.White, .65, 1.4), 128, 44, 21.5);
                Dot(dc, null, Painter.Line(Color.FromRgb(138, 86, 18), .45, 1.4), 128, 44, 16);
                DollarMark(dc, 128, 44, .88, Color.FromRgb(104, 62, 16), .88);
                dc.Pop();
                break;

            case Shape.InvoiceFolder:
                // Machined brushed-steel paperclip holding the invoice sheets
                dc.PushTransform(F(new RotateTransform(-2.5, 90, 48)));
                var clipPath = G("M 74,64 V 40 Q 74,30 84,30 Q 94,30 94,40 V 68 Q 94,78 84,78 Q 76,78 76,68 V 46");
                dc.DrawGeometry(null, RoundPen(Colors.Black, .18, 6.2), clipPath);
                dc.DrawGeometry(null, RoundPen(Metal, 4.0), clipPath);
                dc.Pop();
                break;

            case Shape.PartyPopper:
                // Clean curling festive ribbons & confetti above the cone
                var streamers = new (Color C, string Path)[]
                {
                    (Color.FromRgb(255, 118, 144), "M 126,100 C 96,74 78,60 48,46"),
                    (Color.FromRgb(78, 190, 242), "M 132,98 C 148,66 172,50 204,38"),
                    (Color.FromRgb(255, 202, 82), "M 128,96 C 124,68 114,44 126,24"),
                    (Color.FromRgb(98, 214, 154), "M 134,100 C 166,84 196,86 224,74"),
                };
                foreach (var (c, path) in streamers)
                    dc.DrawGeometry(null, RoundPen(c, .95, 4.4), G(path));
                foreach (var (x, y, r, c) in new[] { (66.0, 56.0, 4.5, Color.FromRgb(255, 122, 146)), (178.0, 46.0, 4.5, Color.FromRgb(255, 204, 82)), (104.0, 40.0, 4.0, Color.FromRgb(82, 192, 240)), (204.0, 68.0, 4.0, Color.FromRgb(176, 134, 255)) })
                    Dot(dc, Painter.Solid(c, .94), null, x, y, r);
                break;

            case Shape.GiftBox:
                // Sculpted 3D folded satin champagne-gold bow (shadowed inner loop cavities, silky knot, no cartoon crosses)
                foreach (double dir in new[] { -1d, 1d })
                {
                    dc.PushTransform(F(new RotateTransform(dir * 22, 128, 66)));
                    Box(dc, ShadowSoft, null, 128 + dir * 32 - 26, 36, 54, 30, 15);
                    Box(dc, Gold, Painter.Line(Colors.White, .58, 1.3), 128 + dir * 32 - 26, 31, 54, 30, 15);
                    Box(dc, GoldDeep, null, 128 + dir * 32 - 14, 41, 30, 11, 5.5);
                    Box(dc, WhiteMid, null, 128 + dir * 32 - 16, 35, 28, 4.5, 2.2);
                    dc.Pop();
                }
                Box(dc, Shadow, null, 108, 48, 40, 28, 12);
                Box(dc, Gold, Painter.Line(Colors.White, .62, 1.3), 108, 43, 40, 28, 12);
                Box(dc, WhiteMid, null, 115, 48, 16, 4.5, 2.2);
                break;

            case Shape.CakeStand:
                // Glossy centerpiece cherry + sleek stem
                Dot(dc, ShadowSoft, null, 129, 90, 12.5);
                Dot(dc, Rad(Color.FromRgb(255, 132, 140), Color.FromRgb(176, 26, 54), .34, .30, .78), null, 128, 86, 12);
                Dot(dc, WhiteHigh, null, 123.5, 81, 3.2);
                dc.DrawGeometry(null, RoundPen(Color.FromRgb(64, 124, 58), .92, 3.2), G("M 130,74 Q 136,60 148,58"));
                break;

            case Shape.SnowGlobe:
                // Subtle champagne-brass crown finial + crisp specular glass arc
                Box(dc, ShadowSoft, null, 117, 23, 22, 14, 6);
                Box(dc, Gold, Painter.Line(Colors.White, .55, 1.1), 116, 20, 24, 14, 6);
                break;
        }
    }
}
