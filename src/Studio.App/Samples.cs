using System.Windows.Media.Imaging;
using Studio.Art;
using Studio.Lumen;

namespace Studio.App;

internal static class MatterNames
{
    internal static string Of(Matter? matter, Func<string, string, string, string> tr) => matter switch
    {
        null => tr("Dibujo clásico", "Classic drawing", "经典绘制"),
        Matter.Satin => tr("Satén", "Satin", "缎面"),
        Matter.Glass => tr("Cristal", "Glass", "玻璃"),
        Matter.Steel => tr("Acero", "Steel", "钢铁"),
        Matter.Leather => tr("Cuero", "Leather", "皮革"),
        Matter.Magma => tr("Magma", "Magma", "熔岩"),
        Matter.Wax => tr("Cera", "Wax", "蜡质"),
        Matter.Wood => tr("Madera", "Wood", "木纹"),
        Matter.Porcelain => tr("Porcelana", "Porcelain", "陶瓷"),
        _ => tr("Papel", "Paper", "纸张")
    };
}

/// <summary>Loose samples of each matter, drawn by the same engine as the pieces.</summary>
internal static class Samples
{
    static readonly System.Collections.Concurrent.ConcurrentDictionary<(Matter, string, string), BitmapSource> cache = [];
    static readonly Outline Tile = Outline.Parse("M20 54 Q20 20 54 20 H202 Q236 20 236 54 V202 Q236 236 202 236 H54 Q20 236 20 202 Z");

    internal static (string Top, string Bottom) Natural(Matter matter) => matter switch
    {
        Matter.Glass => ("#7FE3D0", "#2FA7B8"),
        Matter.Steel => ("#C9CDD4", "#9BA3AF"),
        Matter.Leather => ("#A9592F", "#7E3B1E"),
        Matter.Magma => ("#FF5A1F", "#FF3B12"),
        Matter.Wax => ("#F2B65C", "#E58A3A"),
        Matter.Wood => ("#C98F56", "#A86F3C"),
        Matter.Porcelain => ("#F3F1EC", "#DCD9D2"),
        Matter.Paper => ("#E9DCC3", "#D8C6A6"),
        _ => ("#4F7DF0", "#2C50C8")
    };

    internal static readonly (string Top, string Bottom)[] Colours =
    [
        ("#A9592F", "#7E3B1E"), ("#E8574A", "#B4282F"), ("#F2A33C", "#D9731F"), ("#F4CF4E", "#D9A21F"), ("#8DBB55", "#4E8A35"), ("#3FB59B", "#1C7F78"),
        ("#4F9BE8", "#2461B8"), ("#4F62D8", "#2A3596"), ("#9A6BD0", "#653A9E"), ("#E57FA6", "#B9416F"), ("#F3F1EC", "#DCD9D2"), ("#8C949C", "#5C646D"), ("#33383D", "#1B1E22")
    ];

    /// <summary>One name for each of the colours above, in the same order.</summary>
    static readonly (string Es, string En, string Zh)[] ColourNames =
    [
        ("Cuero", "Tan", "皮革棕"), ("Coral", "Coral", "珊瑚红"), ("Ámbar", "Amber", "琥珀"), ("Limón", "Lemon", "柠檬黄"), ("Hierba", "Grass", "草绿"), ("Turquesa", "Teal", "青绿"),
        ("Cielo", "Sky", "天蓝"), ("Índigo", "Indigo", "靛蓝"), ("Violeta", "Violet", "紫罗兰"), ("Rosa", "Pink", "粉红"), ("Marfil", "Ivory", "象牙白"), ("Gris", "Gray", "灰色"), ("Grafito", "Graphite", "石墨")
    ];

    internal static string ColourName(string top, Func<string, string, string, string> l)
    {
        var (es, en, zh) = ColourNames[Array.FindIndex(Colours, c => c.Top == top)];
        return l(es, en, zh);
    }

    /// <summary>The first thing anyone sees: a small case, which is what the name of the app means.</summary>
    internal static Design Welcome => Remake(Catalog.All.First(d => d.English == "Projects"), Matter.Leather);

    internal static readonly string[] Marks = ["spark", "star", "heart", "camera", "music", "code", "book", "plane", "leaf", "games", "brief", "home", "shield", "cloud", "gift"];

    /// <summary>A piece still in the natural colour of its matter takes that of the next one. A chosen colour stays.</summary>
    internal static Design Remake(Design d, Matter matter)
    {
        bool natural = d.Matter == null || Natural(d.Matter.Value) == (d.Color, d.End);
        var (top, bottom) = natural ? Natural(matter) : (d.Color, d.End);
        return d with { Matter = matter, Color = top, End = bottom, Middle = natural ? null : d.Middle };
    }

    internal static BitmapSource Chip(Matter matter) { var (top, bottom) = Natural(matter); return Chip(matter, top, bottom); }
    internal static BitmapSource Chip(Matter matter, string top, string bottom)
    {
        if (cache.TryGetValue((matter, top, bottom), out var known)) return known;
        Piece[] pieces = matter == Matter.Glass
            // Glass is recognised by what it lets through: a card half hidden behind it, bent at the edge.
            ? [new(Tile, Matter.Satin, Stage.Linear(top) * .95f, Stage.Linear(bottom) * .95f, -12, 4, 4), new(Card, Matter.Paper, Stage.Linear("#FBFAF6"), Stage.Linear("#ECE9E2"), -6, 1.4f, 1.5f),
                new(Tile, matter, Stage.Linear(top), Stage.Linear(bottom), 3, 12, 12)]
            : [new(Tile, matter, Stage.Linear(top), Stage.Linear(bottom), 0, 11, 12)];
        var pixels = new Stage(pieces, 144).Render(Pose.Default, .35f);
        return cache[(matter, top, bottom)] = Relief.Picture(pixels, 144);
    }

    static readonly Outline Card = Outline.Parse("M62 20 Q64 8 76 9 L196 20 Q208 21 207 33 L197 138 Q196 150 184 149 L64 138 Q52 137 53 125 Z");
}
