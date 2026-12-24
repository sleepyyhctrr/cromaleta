using System.Collections.Concurrent;
using System.Windows;
using System.Windows.Media;
using Studio.Lumen;

namespace Studio.Art;

// 24 tactile physical models of 2.0. Each one keeps the folder behind it and one large motif in front, so that it reads at 16 px.
// The body always takes the colours of the design; only what sits on it (paper, brass, food) has colours of its own.
internal static class NewModels
{
    public static bool Has(Shape shape) => shape >= Shape.Backpack;

    static T F<T>(T item) where T : Freezable { item.Freeze(); return item; }
    static readonly ConcurrentDictionary<string, Geometry> Paths = new();
    static Geometry G(string data) => Paths.GetOrAdd(data, static text => F(Geometry.Parse(text)));
    static Color C(uint rgb) => Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
    static Brush Two(uint from, uint to, double angle = 100) => Painter.Grad(C(from), C(to), angle);
    static Pen Round(Brush brush, double width) => F(new Pen(brush, width) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round });
    static Pen Round(uint rgb, double width, double opacity = 1) => Round(Painter.Solid(C(rgb), opacity), width);
    static void Box(DrawingContext dc, Brush? fill, Pen? pen, double x, double y, double w, double h, double r) => dc.DrawRoundedRectangle(fill, pen, new Rect(x, y, w, h), r, r);
    static void Oval(DrawingContext dc, Brush? fill, Pen? pen, double x, double y, double rx, double ry) => dc.DrawEllipse(fill, pen, new Point(x, y), rx, ry);
    static void Path(DrawingContext dc, Brush? fill, Pen? pen, string data) => dc.DrawGeometry(fill, pen, G(data));
    static void Stroke(DrawingContext dc, Pen pen, double x1, double y1, double x2, double y2) => dc.DrawLine(pen, new Point(x1, y1), new Point(x2, y2));
    static Brush Radial(Color inner, Color outer) => F(new RadialGradientBrush(inner, outer) { GradientOrigin = new Point(.36, .3), RadiusX = .7, RadiusY = .7 });

    static readonly Brush Cream = Two(0xFFFDF7, 0xEFE6D6), Paper = Two(0xFFFFFF, 0xE9EBF2), Gold = Two(0xFFE9A0, 0xD6922A), GoldDeep = Two(0xC98A28, 0x8A5514),
        Metal = Two(0xF6F8FC, 0xA2AEC2), Night = Two(0x343A52, 0x191C2B), Red = Two(0xFF7A6E, 0xD02F45), Blue = Two(0x8AD6FF, 0x2F7FD6),
        Orange = Two(0xFFB054, 0xEE6A22), Wood = Two(0xE9BC82, 0xAC7140), Shade = Painter.Solid(Colors.Black, .24), Soft = Painter.Solid(Colors.Black, .13),
        Shine = Painter.Solid(Colors.White, .42), Flame = Two(0xFFE98A, 0xFF7A2A);
    static readonly Pen Rim = Painter.Line(Colors.White, .6, 1.8), Edge = Painter.Line(Colors.Black, .2, 1.4);

    const string Back = "M 14,44 Q 14,24 34,24 H 96 Q 108,24 116,33 L 132,50 H 222 Q 242,50 242,70 V 208 Q 242,226 222,226 H 34 Q 14,226 14,208 Z";
    const string Front = "M 10,88 Q 10,68 30,68 H 226 Q 246,68 246,88 V 206 Q 246,228 224,228 H 32 Q 10,228 10,206 Z";

    public static (Geometry Back, Geometry Front) GetGeometries(Shape shape) => (G(Back), G(shape switch
    {
        Shape.Backpack => "M 28,116 Q 28,46 94,46 H 162 Q 228,46 228,116 V 204 Q 228,230 202,230 H 54 Q 28,230 28,204 Z",
        Shape.TreasureChest => "M 12,122 Q 12,62 72,62 H 184 Q 244,62 244,122 V 208 Q 244,228 224,228 H 32 Q 12,228 12,208 Z",
        Shape.CampTent => "M 128,48 Q 135,48 140,56 L 247,212 Q 254,229 236,229 H 20 Q 2,229 9,212 L 116,56 Q 121,48 128,48 Z",
        Shape.GameController => "M 66,82 H 190 C 226,82 240,116 248,176 C 254,230 216,240 194,206 L 184,192 H 72 L 62,206 C 40,240 2,230 8,176 C 16,116 30,82 66,82 Z",
        Shape.Bookshelf => "M 12,80 Q 12,62 30,62 H 226 Q 244,62 244,80 V 212 Q 244,230 226,230 H 30 Q 12,230 12,212 Z",
        Shape.Watermelon => "M 14,86 H 242 Q 250,86 250,94 C 250,174 198,234 128,234 C 58,234 6,174 6,94 Q 6,86 14,86 Z",
        Shape.Popcorn => "M 34,104 H 222 Q 230,104 229,112 L 212,214 Q 209,231 192,231 H 64 Q 47,231 44,214 L 27,112 Q 26,104 34,104 Z",
        Shape.Cactus => "M 44,146 H 212 Q 224,146 222,158 L 210,214 Q 206,231 188,231 H 68 Q 50,231 46,214 L 34,158 Q 32,146 44,146 Z",
        Shape.HoneyPot => "M 58,84 H 198 C 236,102 246,136 242,170 C 238,212 210,231 176,231 H 80 C 46,231 18,212 14,170 C 10,136 20,102 58,84 Z",
        Shape.Mailbox => "M 18,128 Q 18,66 80,66 H 178 Q 240,66 240,128 V 208 Q 240,228 220,228 H 38 Q 18,228 18,208 Z",
        Shape.Cat => "M 22,72 Q 20,38 48,50 L 92,74 H 164 L 208,50 Q 236,38 234,72 L 240,124 V 192 Q 240,231 202,231 H 54 Q 16,231 16,192 V 124 Z",
        Shape.RamenBowl => "M 14,124 H 242 Q 250,124 249,132 C 244,178 218,208 184,220 V 224 Q 184,231 176,231 H 80 Q 72,231 72,224 V 220 C 38,208 12,178 7,132 Q 6,124 14,124 Z",
        Shape.RetroTv => "M 14,98 Q 14,66 46,66 H 210 Q 242,66 242,98 V 188 Q 242,220 210,220 H 46 Q 14,220 14,188 Z",
        Shape.CamperVan => "M 8,112 Q 8,68 52,68 H 172 Q 200,68 214,96 L 230,128 Q 249,136 249,156 V 192 Q 249,208 233,208 H 24 Q 8,208 8,192 Z",
        Shape.Sailboat => "M 10,176 Q 29,160 49,174 Q 69,188 89,174 Q 108,160 128,174 Q 148,188 167,174 Q 187,160 207,174 Q 227,188 246,172 V 206 Q 246,228 224,228 H 32 Q 10,228 10,206 Z",
        Shape.SnowyPeak => "M 14,172 L 74,96 Q 84,84 94,96 L 112,118 L 156,54 Q 167,40 178,54 L 240,146 Q 246,155 246,166 V 206 Q 246,228 224,228 H 32 Q 10,228 10,206 V 184 Q 10,177 14,172 Z",
        _ => Front
    }));

    /// <summary>What stands between the back panel and the front one.</summary>
    public static void DrawBackDetails(DrawingContext dc, Design d, Color a, Color b, Color dark, Color light, int size)
    {
        bool hi = size >= 48;
        switch (d.Shape)
        {
            case Shape.Backpack:
                dc.DrawGeometry(null, Round(Painter.Solid(dark), 13), G("M 98,54 V 38 Q 98,20 116,20 H 140 Q 158,20 158,38 V 54"));
                dc.DrawGeometry(null, Round(Painter.Solid(a), 7), G("M 98,54 V 38 Q 98,20 116,20 H 140 Q 158,20 158,38 V 54"));
                break;
            case Shape.PianoKeys:
                Box(dc, Shade, null, 62, 28, 136, 80, 6);
                Box(dc, Paper, Edge, 60, 22, 136, 80, 6);
                for (int i = 0; hi && i < 3; i++) Stroke(dc, Round(0x8089A0, 2.4, .7), 74, 36 + i * 9, 182, 36 + i * 9);
                break;
            case Shape.Popcorn:
                foreach (var (x, y, r) in new[] { (58.0, 90.0, 25.0), (92, 70, 28), (132, 56, 30), (170, 72, 28), (200, 92, 24), (112, 96, 28), (150, 98, 28) })
                {
                    Oval(dc, Soft, null, x + 2, y + 4, r, r);
                    Oval(dc, Two(0xFFF9DE, 0xF6CF72), Edge, x, y, r, r);
                    if (hi) { Oval(dc, Painter.Solid(Colors.White, .85), null, x - r * .3, y - r * .32, r * .42, r * .36); dc.DrawGeometry(null, Round(0xD89A35, 2.6, .7), G(FormattableString.Invariant($"M {x - 2},{y + 9} Q {x + 7},{y + 12} {x + 11},{y + 2}"))); }
                }
                break;
            case Shape.Cactus:
                var stem = Round(Painter.Solid(C(0x1F6E48)), 41); var flesh = Round(Two(0x86DB92, 0x37A066, 0), 35);
                foreach (var pen in new[] { stem, flesh })
                {
                    dc.DrawGeometry(null, pen, G("M 78,84 V 98 Q 78,122 104,122 H 128"));
                    dc.DrawGeometry(null, pen, G("M 182,66 V 84 Q 182,106 158,106 H 128"));
                }
                Box(dc, Painter.Solid(C(0x1F6E48)), null, 97, 21, 62, 150, 31);
                Box(dc, Two(0x9BE8A0, 0x37A066, 0), null, 100, 24, 56, 150, 28);
                if (hi) foreach (double x in new[] { 114.0, 128, 142 }) dc.DrawLine(F(new Pen(Painter.Solid(Colors.White, .75), 3) { DashStyle = F(new DashStyle([.2, 4.6], 0)), DashCap = PenLineCap.Round }), new Point(x, 48), new Point(x, 140));
                foreach (var (x, y) in new[] { (114.0, 22.0), (142, 22), (128, 12), (128, 28) }) Oval(dc, Two(0xFFA6C6, 0xF0528C), null, x, y, 11, 10);
                Oval(dc, Gold, null, 128, 20, 7, 7);
                break;
            case Shape.HoneyPot:
                dc.PushTransform(new RotateTransform(28, 170, 60));
                Box(dc, Wood, Edge, 164, 2, 12, 90, 6);
                Box(dc, Wood, Edge, 154, 2, 32, 12, 6); Box(dc, Wood, Edge, 150, 15, 40, 11, 5.5); Box(dc, Wood, Edge, 154, 27, 32, 11, 5.5);
                dc.Pop();
                break;
            case Shape.RamenBowl:
                dc.DrawGeometry(null, Round(0x7E3F24, 11), G("M 150,120 L 236,28")); dc.DrawGeometry(null, Round(0xD9835A, 6), G("M 150,120 L 236,28"));
                dc.DrawGeometry(null, Round(0x7E3F24, 11), G("M 176,122 L 248,54")); dc.DrawGeometry(null, Round(0xD9835A, 6), G("M 176,122 L 248,54"));
                Box(dc, Two(0x3F6B57, 0x173A30), Edge, 26, 62, 46, 78, 5);
                Path(dc, Two(0xFFE39A, 0xEFB04A), Edge, "M 18,132 Q 22,98 58,100 Q 76,80 106,92 Q 134,76 160,94 Q 196,84 212,106 Q 236,108 238,132 Z");
                for (int i = 0; hi && i < 5; i++) dc.DrawGeometry(null, Round(0xC98222, 3, .75), G($"M {60 + i * 34},130 Q {50 + i * 34},112 {70 + i * 34},102"));
                Oval(dc, Paper, Edge, 104, 104, 30, 25); Oval(dc, Orange, null, 106, 106, 16, 14);
                Oval(dc, Paper, Edge, 172, 110, 23, 20);
                dc.DrawGeometry(null, Round(0xF0608E, 5), G("M 162,112 Q 164,99 175,102 Q 184,106 178,114 Q 172,118 170,111"));
                break;
            case Shape.RetroTv:
                foreach (var pen in new[] { Round(0x3A415A, 11), Round(0xE6EAF4, 5.5) }) { Stroke(dc, pen, 122, 74, 74, 18); Stroke(dc, pen, 134, 74, 186, 14); }
                Oval(dc, Red, Edge, 74, 18, 9, 9); Oval(dc, Red, Edge, 186, 14, 9, 9);
                break;
            case Shape.CamperVan:
                Box(dc, Painter.Solid(dark), null, 58, 52, 9, 22, 3); Box(dc, Painter.Solid(dark), null, 150, 52, 9, 22, 3);
                Path(dc, Two(0xFFF2B8, 0xF5A83A), Edge, "M 24,44 Q 60,26 120,28 Q 180,28 206,44 Q 180,60 120,60 Q 60,60 24,44 Z");
                dc.DrawGeometry(null, Round(0xE0533F, 5), G("M 34,44 H 196"));
                break;
            case Shape.Sailboat:
                Oval(dc, Two(0xFFF0A8, 0xFFB648), null, 56, 88, 21, 21);
                Box(dc, Wood, Edge, 124, 10, 9, 150, 4);
                Path(dc, Paper, Edge, "M 140,20 Q 206,72 212,138 H 140 Z");
                Path(dc, Red, Edge, "M 118,38 Q 76,86 62,138 H 118 Z");
                if (hi) { Stroke(dc, Round(0x98A2BC, 2, .6), 142, 104, 202, 104); Stroke(dc, Round(0x98A2BC, 2, .6), 142, 70, 180, 70); }
                Path(dc, Two(0xB9764A, 0x6E3B22), Edge, "M 42,148 H 222 Q 214,186 184,204 H 82 Q 52,188 42,148 Z");
                Box(dc, Cream, null, 44, 148, 176, 9, 4);
                break;
            case Shape.SnowyPeak:
                Oval(dc, Two(0xFFF4BE, 0xFFB042), null, 74, 72, 28, 28);
                break;
        }
    }

    /// <summary>What is printed on glass turns as dark as the glass. In these models it is the motif itself, so it stands on the panel instead.</summary>
    static bool OnGlass(Design d) => d.Matter == Matter.Glass && d.Shape is (Shape.PianoKeys or Shape.Bookshelf or Shape.Watermelon or Shape.Popcorn or Shape.HoneyPot
        or Shape.Cat or Shape.TheaterCurtain or Shape.RetroTv or Shape.CamperVan or Shape.SnowyPeak);

    /// <summary>Printed on the front panel and cut by its outline.</summary>
    public static void DrawFrontInterior(DrawingContext dc, Design d, Color a, Color b, Color dark, Color light, int size)
    {
        if (!OnGlass(d)) Print(dc, d, a, b, dark, light, size);
    }

    static void Print(DrawingContext dc, Design d, Color a, Color b, Color dark, Color light, int size)
    {
        bool hi = size >= 48;
        switch (d.Shape)
        {
            case Shape.Backpack:
                dc.DrawGeometry(null, Round(Painter.Solid(dark, .55), 6), G("M 50,132 V 112 Q 50,70 96,70 H 160 Q 206,70 206,112 V 132"));
                if (hi) dc.DrawGeometry(null, F(new Pen(Gold, 3) { DashStyle = F(new DashStyle([1.2, 1], 0)) }), G("M 50,132 V 112 Q 50,70 96,70 H 160 Q 206,70 206,112 V 132"));
                break;
            case Shape.TreasureChest:
                foreach (double y in new[] { 92.0, 164, 196 }) Stroke(dc, Round(Painter.Solid(dark, .5), 3.5), 12, y, 244, y);
                dc.DrawRectangle(Painter.Solid(ColorsEx.Mix(dark, Colors.Black, .45), .85), null, new Rect(12, 120, 232, 13));
                break;
            case Shape.CampTent:
                Path(dc, Painter.Solid(dark, .22), null, "M 128,48 L 260,229 H 176 Z");
                Path(dc, Two(0x3A2A3C, 0x15121F), null, "M 128,92 L 184,232 H 72 Z");
                Path(dc, F(new RadialGradientBrush(C(0xFFE08A), Color.FromArgb(0, 255, 150, 60)) { Center = new Point(.5, .84), GradientOrigin = new Point(.5, .84), RadiusX = .62, RadiusY = .7 }), null, "M 128,92 L 184,232 H 72 Z");
                Path(dc, Painter.Grad(ColorsEx.Mix(a, Colors.White, .55), a), Edge, "M 128,88 L 72,232 H 44 Q 92,190 128,88 Z");
                Path(dc, Painter.Grad(ColorsEx.Mix(a, Colors.White, .35), b), Edge, "M 128,88 L 184,232 H 212 Q 164,190 128,88 Z");
                break;
            case Shape.HotAirBalloon:
            {
                Brush cloud = Painter.Solid(Colors.White, .88);
                foreach (var (x, y, s) in new[] { (46.0, 196.0, 1.0), (212, 176, 1.0) })
                { Oval(dc, cloud, null, x - 20 * s, y + 6, 20 * s, 14 * s); Oval(dc, cloud, null, x, y - 4, 23 * s, 20 * s); Oval(dc, cloud, null, x + 22 * s, y + 6, 20 * s, 14 * s); }
                break;
            }
            case Shape.Rocket:
                foreach (var (x, y, r) in new[] { (44.0, 104.0, 5.0), (74, 148, 3.6), (210, 196, 5), (176, 212, 3.4), (222, 148, 3.4), (40, 176, 3.4) }) Oval(dc, Painter.Solid(Colors.White, .85), null, x, y, r, r);
                if (hi) { Oval(dc, Painter.Solid(light, .5), null, 214, 104, 17, 17); Oval(dc, Painter.Solid(dark, .25), null, 219, 109, 5, 5); }
                break;
            case Shape.GameController:
                Path(dc, Painter.Solid(Colors.White, .16), null, "M 66,82 H 190 Q 214,82 226,102 H 30 Q 42,82 66,82 Z");
                break;
            case Shape.PianoKeys:
                dc.DrawRectangle(Painter.Solid(ColorsEx.Mix(dark, Colors.Black, .5), .9), null, new Rect(10, 112, 236, 120));
                dc.DrawRectangle(Red, null, new Rect(10, 112, 236, 6));
                for (int i = 0; i < 7; i++) Box(dc, Paper, Edge, 19 + i * 31.2, 118, 30, 100, 5);
                foreach (int i in new[] { 1, 2, 4, 5, 6 })
                {
                    Box(dc, Shade, null, 10.5 + i * 31.2, 118, 20, 62, 4);
                    Box(dc, Night, null, 8.5 + i * 31.2, 116, 20, 60, 4);
                    if (hi) Box(dc, Painter.Solid(Colors.White, .25), null, 11.5 + i * 31.2, 118, 4, 48, 2);
                }
                break;
            case Shape.Bookshelf:
                Box(dc, Painter.Solid(ColorsEx.Mix(dark, Colors.Black, .55), .92), null, 28, 78, 200, 134, 8);
                var spines = new (double X, double W, double H, uint From, uint To)[] { (34, 28, 112, 0xFF8A7C, 0xCF3A4C), (64, 22, 96, 0xFFE08A, 0xE09A2C), (88, 32, 118, 0x86D8F2, 0x2A86BE), (122, 24, 102, 0xFFFDF4, 0xDCD2BE), (148, 28, 114, 0x92DDA4, 0x2F9160) };
                foreach (var s in spines)
                {
                    Box(dc, Two(s.From, s.To, 0), Edge, s.X, 212 - s.H, s.W, s.H, 4);
                    if (!hi) continue;
                    Box(dc, Painter.Solid(Colors.White, .55), null, s.X + 4, 212 - s.H + 14, s.W - 8, 5, 2);
                    Box(dc, Soft, null, s.X + 4, 190, s.W - 8, 5, 2);
                }
                dc.PushTransform(new RotateTransform(-13, 222, 212)); Box(dc, Two(0xD1B0FF, 0x7D54CE, 0), Edge, 197, 108, 25, 104, 4); if (hi) Box(dc, Shine, null, 201, 122, 17, 5, 2); dc.Pop();
                break;
            case Shape.Watermelon:
                foreach (string rib in new[] { "M 14,132 Q 34,196 92,224", "M 242,132 Q 222,196 164,224", "M 128,216 V 234" }) dc.DrawGeometry(null, Round(Painter.Solid(dark, .55), 8), G(rib));
                Path(dc, Two(0xFBFFE6, 0xD8F0B4), null, "M 22,84 H 234 C 232,162 186,218 128,218 C 70,218 24,162 22,84 Z");
                Path(dc, Two(0xFF7E7A, 0xE93A55), null, "M 34,84 H 222 C 220,154 178,205 128,205 C 78,205 36,154 34,84 Z");
                foreach (var (x, y, t) in new[] { (72.0, 116.0, 18.0), (110, 122, 6), (148, 122, -6), (186, 116, -18), (92, 154, 14), (128, 164, 0), (164, 154, -14) })
                { dc.PushTransform(new RotateTransform(t, x, y)); Oval(dc, Painter.Solid(C(0x33202B)), null, x, y, hi ? 5.6 : 8, hi ? 9 : 11); dc.Pop(); }
                break;
            case Shape.Popcorn:
                Path(dc, Cream, null, "M 58,100 H 86 L 92,234 H 74 Z"); Path(dc, Cream, null, "M 114,100 H 142 L 140,234 H 116 Z"); Path(dc, Cream, null, "M 170,100 H 198 L 182,234 H 164 Z");
                dc.DrawRectangle(Soft, null, new Rect(20, 104, 216, 8));
                break;
            case Shape.Cactus:
                dc.DrawRectangle(Painter.Solid(dark, .35), null, new Rect(30, 170, 196, 6));
                dc.DrawGeometry(null, Round(Cream, 8), G("M 44,206 L 65,190 L 86,206 L 107,190 L 128,206 L 149,190 L 170,206 L 191,190 L 212,206"));
                break;
            case Shape.HoneyPot:
                foreach (var (x, y) in new[] { (128.0, 158.0), (103, 172), (153, 172), (128, 187) })
                    dc.DrawGeometry(Gold, Round(Painter.Solid(ColorsEx.Mix(dark, Colors.Black, .25)), 3.5), G(FormattableString.Invariant($"M {x - 16},{y} L {x - 8},{y - 14} H {x + 8} L {x + 16},{y} L {x + 8},{y + 14} H {x - 8} Z")));
                break;
            case Shape.Mailbox:
                Path(dc, Painter.Grad(ColorsEx.Mix(a, Colors.White, .3), a), null, "M 18,128 Q 18,66 78,66 Q 138,66 138,128 V 230 H 18 Z");
                dc.DrawGeometry(null, Round(Painter.Solid(dark, .55), 5), G("M 78,66 Q 138,66 138,128 V 230"));
                Box(dc, Painter.Solid(ColorsEx.Mix(dark, Colors.Black, .5)), null, 34, 132, 88, 17, 8);
                break;
            case Shape.Cat:
                Path(dc, Two(0xFFC0C8, 0xF0869C), null, "M 38,78 Q 36,58 52,66 L 76,80 Q 52,86 42,104 Z"); Path(dc, Two(0xFFC0C8, 0xF0869C), null, "M 218,78 Q 220,58 204,66 L 180,80 Q 204,86 214,104 Z");
                foreach (var stripe in new[] { "M 128,76 V 104", "M 106,78 V 96", "M 150,78 V 96" }) dc.DrawGeometry(null, Round(Painter.Solid(dark, .6), 9), G(stripe));
                Oval(dc, Cream, null, 108, 184, 29, 24); Oval(dc, Cream, null, 148, 184, 29, 24); Oval(dc, Cream, null, 128, 200, 26, 18);
                foreach (double x in new[] { 76.0, 180 })
                { Oval(dc, Painter.Solid(C(0x262033)), null, x, 142, 15, 19); Oval(dc, Brushes.White, null, x - 5, 134, 5.5, 6.5); if (hi) Oval(dc, Shine, null, x + 5, 151, 3, 3.5); }
                Path(dc, Two(0xFF8CA2, 0xDA4A6C), null, "M 114,164 Q 128,158 142,164 Q 140,177 128,181 Q 116,177 114,164 Z");
                dc.DrawGeometry(null, Round(0x40304A, 4), G("M 108,190 Q 119,200 128,189 Q 137,200 148,190 M 128,181 V 189"));
                if (hi) dc.DrawGeometry(null, Round(Painter.Solid(Colors.White, .85), 3), G("M 72,180 L 28,172 M 72,192 L 30,198 M 184,180 L 228,172 M 184,192 L 226,198"));
                break;
            case Shape.RamenBowl:
                dc.DrawRectangle(Cream, null, new Rect(0, 124, 256, 13));
                dc.DrawGeometry(null, Round(Painter.Solid(Colors.White, .85), 6), G("M 34,170 Q 47,152 60,170 Q 73,188 86,170 Q 99,152 112,170 Q 125,188 138,170 Q 151,152 164,170 Q 177,188 190,170 Q 203,152 216,170"));
                dc.DrawRectangle(Soft, null, new Rect(60, 218, 136, 5));
                break;
            case Shape.TheaterCurtain:
                Path(dc, Two(0x3A2140, 0x170D1E), null, "M 128,72 C 126,140 104,190 72,230 H 184 C 152,190 130,140 128,72 Z");
                Path(dc, F(new LinearGradientBrush(Color.FromArgb(235, 255, 236, 160), Color.FromArgb(120, 255, 190, 80), 90)), null, "M 124,72 H 132 L 160,216 H 96 Z");
                Path(dc, Wood, null, "M 88,212 H 168 L 186,232 H 70 Z"); Oval(dc, Two(0xFFF6CC, 0xFFD878), null, 128, 219, 27, 6);
                foreach (var fold in new[] { "M 34,90 Q 38,160 26,230", "M 62,90 Q 66,160 44,230", "M 92,90 Q 92,160 60,230", "M 222,90 Q 218,160 230,230", "M 194,90 Q 190,160 212,230", "M 164,90 Q 164,160 196,230" }) dc.DrawGeometry(null, Round(Painter.Solid(dark, .55), 7), G(fold));
                Path(dc, Painter.Grad(ColorsEx.Mix(a, Colors.White, .18), b), null, "M 8,60 H 248 V 96 Q 228,122 208,98 Q 188,122 168,98 Q 148,122 128,98 Q 108,122 88,98 Q 68,122 48,98 Q 28,122 8,96 Z");
                dc.DrawGeometry(null, Round(Gold, 7), G("M 8,96 Q 28,122 48,98 Q 68,122 88,98 Q 108,122 128,98 Q 148,122 168,98 Q 188,122 208,98 Q 228,122 248,96"));
                break;
            case Shape.RoadWork:
                dc.DrawRectangle(Night, null, new Rect(8, 178, 240, 34));
                for (int i = -1; i < 7; i++) Path(dc, Two(0xFFE27A, 0xF5B32A), null, $"M {14 + i * 40},212 L {34 + i * 40},178 H {54 + i * 40} L {34 + i * 40},212 Z");
                break;
            case Shape.RetroTv:
                Box(dc, Painter.Solid(ColorsEx.Mix(dark, Colors.Black, .45), .9), null, 28, 80, 150, 126, 32);
                dc.PushClip(F(new RectangleGeometry(new Rect(37, 89, 132, 108), 25, 25)));
                uint[] bars = [0xFFF6E4, 0xFFD15A, 0x5CD0D8, 0x6CCB7C, 0xF07AA8, 0xE8564E];
                for (int i = 0; i < 6; i++) dc.DrawRectangle(Painter.Solid(C(bars[i])), null, new Rect(37 + i * 22, 89, 22.4, 82));
                dc.DrawRectangle(Night, null, new Rect(37, 171, 132, 28));
                Path(dc, Painter.Solid(Colors.White, .2), null, "M 37,89 H 120 L 66,200 H 37 Z");
                dc.Pop();
                foreach (double y in new[] { 104.0, 140 }) { Oval(dc, Shade, null, 210, y + 3, 14, 14); Oval(dc, Cream, Edge, 210, y, 13.5, 13.5); if (hi) Stroke(dc, Round(0x5A4B42, 3.5), 210, y - 8, 210, y); }
                for (int i = 0; i < 3; i++) Stroke(dc, Round(Painter.Solid(ColorsEx.Mix(dark, Colors.Black, .3)), 5), 197, 170 + i * 11, 223, 170 + i * 11);
                break;
            case Shape.CamperVan:
                dc.DrawRectangle(Cream, null, new Rect(0, 140, 256, 24));
                Box(dc, Painter.Solid(dark, .35), null, 20, 84, 176, 48, 12);
                foreach (var (x, w) in new[] { (24.0, 52.0), (82, 52), (140, 48) }) { Box(dc, Two(0xDDF6FF, 0x6DB6DC), Rim, x, 88, w, 40, 8); if (hi) Path(dc, Shine, null, $"M {x + 8},124 L {x + 24},92 H {x + 34} L {x + 18},124 Z"); }
                Path(dc, Two(0xDDF6FF, 0x6DB6DC), Rim, "M 198,88 Q 206,92 212,104 L 222,126 Q 222,128 218,128 H 200 Q 196,128 196,124 V 90 Z");
                if (hi) { dc.DrawGeometry(null, Round(Painter.Solid(dark, .5), 2.4), G("M 136,134 V 204 M 192,134 V 204")); Box(dc, Metal, null, 144, 170, 14, 5, 2.5); }
                Oval(dc, Gold, Edge, 243, 172, 9, 11);
                break;
            case Shape.Sailboat:
                foreach (var wave in new[] { "M 14,200 Q 33,186 52,198 Q 71,210 90,198 Q 109,186 128,198 Q 147,210 166,198 Q 185,186 204,198 Q 223,210 242,198", "M 10,176 Q 29,160 49,174 Q 69,188 89,174 Q 108,160 128,174 Q 148,188 167,174 Q 187,160 207,174 Q 227,188 246,172" }) dc.DrawGeometry(null, Round(Painter.Solid(Colors.White, .8), 7), G(wave));
                break;
            case Shape.SnowyPeak:
                Path(dc, Painter.Solid(dark, .38), null, "M 167,40 L 250,160 V 232 H 178 L 154,150 L 172,110 Z"); Path(dc, Painter.Solid(dark, .3), null, "M 84,84 L 128,138 L 104,186 L 82,140 Z");
                Path(dc, Paper, null, "M 167,38 L 212,108 L 194,102 L 182,122 L 166,102 L 150,118 L 142,100 L 124,102 Z"); Path(dc, Paper, null, "M 84,82 L 112,118 L 100,116 L 90,130 L 78,116 L 66,126 L 52,122 Z");
                foreach (var (x, y, s) in new[] { (40.0, 232.0, 1.0), (74, 236, .8), (212, 234, 1.05), (178, 238, .8) })
                    Path(dc, Two(0x3E9C78, 0x175444), null, FormattableString.Invariant($"M {x},{y - 62 * s} L {x + 20 * s},{y - 28 * s} H {x + 12 * s} L {x + 26 * s},{y} H {x - 26 * s} L {x - 12 * s},{y - 28 * s} H {x - 20 * s} Z"));
                break;
        }
    }

    /// <summary>Solid objects in front of the panel, free of its outline.</summary>
    public static void DrawFrontOverlay(DrawingContext dc, Design d, Color a, Color b, Color dark, Color light, int size)
    {
        if (OnGlass(d))
        {
            dc.PushClip(GetGeometries(d.Shape).Front);
            Print(dc, d, a, b, dark, light, size);
            dc.Pop();
        }
        bool hi = size >= 48;
        switch (d.Shape)
        {
            case Shape.Backpack:
                Box(dc, Shade, null, 54, 146, 148, 74, 20);
                Box(dc, Painter.Grad(ColorsEx.Mix(a, Colors.White, .42), ColorsEx.Mix(a, b, .5)), Rim, 54, 140, 148, 74, 20);
                Stroke(dc, Round(Painter.Solid(dark, .6), 5), 74, 160, 182, 160);
                foreach (double x in new[] { 80.0, 158 }) { Box(dc, Painter.Solid(dark), null, x, 52, 18, 76, 7); Box(dc, Gold, Edge, x - 4, 106, 26, 20, 6); }
                Box(dc, Gold, Edge, 121, 156, 14, 28, 7);
                break;
            case Shape.TreasureChest:
                foreach (double x in new[] { 40.0, 190 })
                {
                    Path(dc, Gold, Edge, $"M {x},66 Q {x + 13},60 {x + 26},66 V 228 H {x} Z");
                    if (hi) foreach (double y in new[] { 82.0, 108, 150, 180, 212 }) Oval(dc, GoldDeep, null, x + 13, y, 4, 4);
                }
                Box(dc, Shade, null, 100, 108, 56, 66, 13); Box(dc, Gold, Edge, 100, 102, 56, 66, 13);
                Oval(dc, Painter.Solid(C(0x3B220E)), null, 128, 128, 10, 10); Path(dc, Painter.Solid(C(0x3B220E)), null, "M 124,130 H 132 L 136,154 H 120 Z");
                break;
            case Shape.CampTent:
                foreach (var pen in new[] { Round(0x6E4522, 10), Round(0xE3B070, 5) }) { Stroke(dc, pen, 128, 54, 112, 26); Stroke(dc, pen, 128, 54, 144, 26); }
                break;
            case Shape.HotAirBalloon:
            {
                const string skin = "M 128,8 C 182,8 214,44 214,86 C 214,126 166,146 150,172 H 106 C 90,146 42,126 42,86 C 42,44 74,8 128,8 Z";
                var rope = Round(0x6B4A2C, 3.6);
                Stroke(dc, rope, 109, 172, 113, 194); Stroke(dc, rope, 147, 172, 143, 194);
                Path(dc, Red, null, skin);
                Path(dc, Cream, null, "M 128,8 C 82,20 66,52 68,88 C 70,126 104,146 113,172 H 121 C 114,146 100,126 100,88 C 100,52 108,22 128,8 Z");
                Path(dc, Cream, null, "M 128,8 C 174,20 190,52 188,88 C 186,126 152,146 143,172 H 135 C 142,146 156,126 156,88 C 156,52 148,22 128,8 Z");
                Path(dc, Painter.Solid(C(0x8E1C3A), .2), null, "M 176,24 C 216,62 208,116 150,172 H 138 C 178,124 196,80 176,24 Z");
                if (hi) Path(dc, Painter.Solid(Colors.White, .4), null, "M 62,58 Q 72,34 94,24 Q 78,44 72,66 Q 66,74 62,58 Z");
                Path(dc, null, Edge, skin); Box(dc, GoldDeep, null, 104, 168, 48, 8, 4);
                Box(dc, Wood, Edge, 107, 192, 42, 30, 8); Box(dc, GoldDeep, null, 104, 190, 48, 8, 4);
                break;
            }
            case Shape.Rocket:
                dc.PushTransform(new RotateTransform(42, 128, 128)); dc.PushTransform(new TranslateTransform(0, 2));
                Path(dc, Flame, null, "M 102,194 Q 98,226 128,258 Q 158,226 154,194 Z"); Path(dc, Painter.Solid(C(0xFFF8D0)), null, "M 114,194 Q 112,214 128,232 Q 144,214 142,194 Z");
                Path(dc, Red, Edge, "M 92,126 Q 56,150 60,206 L 96,186 Z"); Path(dc, Red, Edge, "M 164,126 Q 200,150 196,206 L 160,186 Z");
                Path(dc, Two(0xFFFFFF, 0xBFC8DC, 0), Edge, "M 128,-6 C 164,28 182,108 160,196 H 96 C 74,108 92,28 128,-6 Z");
                Path(dc, Red, null, "M 128,-6 C 146,11 157,34 163,58 H 93 C 99,34 110,11 128,-6 Z");
                Oval(dc, Night, null, 128, 98, 24, 24); Oval(dc, Blue, null, 128, 98, 17.5, 17.5); Oval(dc, Shine, null, 122, 91, 6, 5);
                Box(dc, Night, null, 96, 186, 64, 13, 5); Box(dc, Red, Edge, 121, 146, 14, 56, 7);
                dc.Pop(); dc.Pop();
                break;
            case Shape.GameController:
                Box(dc, Shade, null, 53, 107, 24, 60, 7); Box(dc, Shade, null, 35, 125, 60, 24, 7);
                Box(dc, Night, null, 53, 103, 24, 60, 7); Box(dc, Night, null, 35, 121, 60, 24, 7);
                foreach (var (x, y, fill) in new (double, double, Brush)[] { (191, 109, Gold), (167, 133, Cream), (215, 133, Red), (191, 157, Cream) }) { Oval(dc, Shade, null, x, y + 4, 13.5, 13.5); Oval(dc, fill, Edge, x, y, 13.5, 13.5); }
                foreach (double x in new[] { 101.0, 155 }) { Oval(dc, Shade, null, x, 175, 19, 19); Oval(dc, Night, Rim, x, 170, 18, 18); Oval(dc, Painter.Solid(Colors.White, .2), null, x, 168, 10, 9); }
                Box(dc, Painter.Solid(dark), null, 114, 108, 28, 9, 4.5); Box(dc, Shine, null, 114, 124, 28, 7, 3.5);
                break;
            case Shape.AcousticGuitar:
                dc.PushTransform(new RotateTransform(42, 128, 128)); dc.PushTransform(new TranslateTransform(0, 4));
                const string body = "M 128,104 C 172,100 178,136 164,156 C 158,166 162,172 172,182 C 200,214 176,254 128,254 C 80,254 56,214 84,182 C 94,172 98,166 92,156 C 78,136 84,100 128,104 Z";
                dc.PushTransform(new TranslateTransform(3, 5)); Path(dc, Shade, null, body); dc.Pop();
                Path(dc, Two(0xFFD690, 0xD57F2E), Round(0x74371A, 7), body);
                Box(dc, Two(0x7A4A30, 0x4A2818, 0), Edge, 117, 18, 22, 142, 3); Path(dc, Two(0x8A4F2C, 0x52290F), Edge, "M 110,-14 H 146 L 141,24 H 115 Z");
                Oval(dc, Cream, null, 128, 168, 24, 24); Oval(dc, Painter.Solid(C(0x2E1710)), null, 128, 168, 18.5, 18.5);
                Box(dc, Painter.Solid(C(0x4E2614)), null, 102, 216, 52, 12, 5);
                if (hi) for (int i = 0; i < 4; i++) Stroke(dc, Round(0xFFF4DA, 1.8, .9), 120.5 + i * 5, 2, 120.5 + i * 5, 220);
                if (hi) for (int i = 0; i < 6; i++) Stroke(dc, Round(0xE9D3A8, 1.6, .8), 118, 38 + i * 17, 138, 38 + i * 17);
                foreach (double y in new[] { -6.0, 8 }) { Oval(dc, Metal, null, 106, y, 6, 5); Oval(dc, Metal, null, 150, y, 6, 5); }
                dc.Pop(); dc.Pop();
                break;
            case Shape.BrassCompass:
                Oval(dc, null, Round(GoldDeep, 9), 128, 52, 15, 15); Oval(dc, null, Round(Gold, 5), 128, 52, 15, 15);
                Oval(dc, Shade, null, 130, 153, 83, 81); Oval(dc, Gold, Edge, 128, 146, 82, 82); Oval(dc, GoldDeep, null, 128, 146, 69, 69); Oval(dc, Radial(C(0xFFFFFA), C(0xEADFC6)), null, 128, 146, 65, 65);
                for (int i = 0; i < (hi ? 16 : 4); i++) { dc.PushTransform(new RotateTransform(i * (hi ? 22.5 : 90), 128, 146)); bool main = !hi || i % 4 == 0; Box(dc, Painter.Solid(C(0x5B4326), main ? 1 : .5), null, 128 - (main ? 3.5 : 1.5), 85, main ? 7 : 3, main ? 15 : 8, 1.5); dc.Pop(); }
                dc.PushTransform(new RotateTransform(38, 128, 146));
                Path(dc, Red, null, "M 128,86 L 146,146 H 110 Z"); Path(dc, Two(0x5D7FA8, 0x263C62), null, "M 128,206 L 146,146 H 110 Z"); Path(dc, Painter.Solid(Colors.Black, .16), null, "M 128,86 L 146,146 L 128,206 Z");
                dc.Pop(); Oval(dc, Gold, Edge, 128, 146, 9, 9);
                break;
            case Shape.HoneyPot:
                Path(dc, Two(0xFFDB66, 0xF09A18), Edge, "M 44,82 H 212 V 104 Q 212,116 201,116 Q 191,116 190,104 Q 188,98 180,99 V 122 Q 180,136 168,136 Q 156,136 156,122 V 106 Q 150,98 142,106 V 112 Q 141,122 131,122 Q 121,122 120,112 V 104 Q 112,98 104,106 V 138 Q 103,152 90,152 Q 77,152 76,138 V 108 Q 70,100 64,108 Q 62,118 53,117 Q 44,116 44,104 Z");
                if (hi) Box(dc, Painter.Solid(Colors.White, .6), null, 82, 108, 6, 30, 3);
                Box(dc, Shade, null, 40, 68, 176, 30, 15); Box(dc, Cream, Edge, 40, 62, 176, 31, 15.5);
                break;
            case Shape.Mailbox:
                Box(dc, Metal, Edge, 186, 34, 11, 108, 5); Path(dc, Red, Edge, "M 192,34 H 236 Q 242,34 242,40 V 62 Q 242,68 236,68 H 192 Z"); Oval(dc, Metal, Edge, 191, 142, 11, 11);
                dc.PushTransform(new RotateTransform(-5, 78, 130)); Box(dc, Paper, Edge, 44, 92, 68, 50, 5); dc.DrawGeometry(null, Round(0x8E98B2, 3.6), G("M 47,96 L 78,120 L 109,96")); dc.Pop();
                Path(dc, Painter.Solid(a), null, "M 34,141 H 122 V 143 Q 122,151 114,151 H 42 Q 34,151 34,143 Z");
                Box(dc, Gold, Edge, 62, 180, 32, 13, 6.5);
                break;
            case Shape.Trophy:
                Pen outer = Round(GoldDeep, 17), inner = Round(Gold, 10);
                foreach (var pen in new[] { outer, inner }) { dc.DrawGeometry(null, pen, G("M 80,64 H 60 Q 42,64 44,84 Q 48,118 90,124")); dc.DrawGeometry(null, pen, G("M 176,64 H 196 Q 214,64 212,84 Q 208,118 166,124")); }
                Path(dc, GoldDeep, null, "M 114,138 H 142 L 150,190 H 106 Z");
                Path(dc, Gold, Edge, "M 72,44 H 184 V 88 C 184,130 160,154 128,154 C 96,154 72,130 72,88 Z"); Path(dc, Painter.Solid(C(0x9A5B12), .26), null, "M 160,44 H 184 V 88 C 184,130 160,154 128,154 C 154,138 162,110 160,44 Z");
                Box(dc, Two(0xFFF4C4, 0xE9B450), Edge, 64, 34, 128, 17, 8.5); Box(dc, Gold, Edge, 96, 180, 64, 14, 5); Box(dc, Night, Rim, 78, 192, 100, 27, 7);
                Path(dc, Painter.Solid(C(0xFFFBE8)), null, "M 122,66 L 130.5,85 L 151,87 L 135.5,100.5 L 140,121 L 122,110 L 104,121 L 108.5,100.5 L 93,87 L 113.5,85 Z");
                break;
            case Shape.RoadWork:
                Oval(dc, Shade, null, 128, 214, 78, 11);
                Path(dc, Orange, Edge, "M 118,38 Q 128,30 138,38 L 184,196 H 72 Z");
                Path(dc, Paper, null, "M 104.4,86 H 151.9 L 160.7,116 H 95.6 Z"); Path(dc, Paper, null, "M 87,146 H 169.4 L 177,172 H 79.2 Z");
                Path(dc, Painter.Solid(C(0x7A2A08), .2), null, "M 134,34 L 138,38 L 184,196 H 150 Z");
                Box(dc, Orange, Edge, 52, 192, 152, 25, 9);
                break;
            case Shape.CamperVan:
                foreach (double x in new[] { 66.0, 194 }) { Oval(dc, Painter.Solid(ColorsEx.Mix(dark, Colors.Black, .5)), null, x, 203, 32, 31); Oval(dc, Night, null, x, 206, 27, 27); Oval(dc, Metal, Edge, x, 206, 13.5, 13.5); Oval(dc, Night, null, x, 206, 4.5, 4.5); }
                break;
        }
    }
}
