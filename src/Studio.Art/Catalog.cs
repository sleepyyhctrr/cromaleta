using System.Windows.Media;
using System.Globalization;

namespace Studio.Art;

// Each symbol is drawn on the same 24-unit grid, with round 2-unit strokes.
public static class Catalog
{
    public static readonly Dictionary<string, string> Glyphs = [];
    public static readonly Dictionary<string, string> Filled = [];
    public static readonly Dictionary<string, (string Es, string En)> Names = [];
    private static readonly Dictionary<string, (string Es, string En)> LegacyNames = [];
    public static string Title(string key, bool en)
    {
        if (!Names.TryGetValue(key, out var names) && !LegacyNames.TryGetValue(key, out names)) return SymbolShelf.Title(key, en ? 1 : 0);
        return en ? names.En : names.Es;
    }
    /// <summary>It can be drawn. The large shelf is only read for what is not here.</summary>
    public static bool Has(string key) => Glyphs.ContainsKey(key) || SymbolShelf.Has(key);
    public static string Chinese(string key) => SymbolShelf.Title(key, 2);
    public static readonly IReadOnlyList<Design> All = Load();
    // Curated catalogue: one design per tactile model, so no two library entries share a silhouette.
    static (Shape Shape, Texture Tex, Finish Fin) Model(string key) => key switch
    {
        // Studio, code & work
        "spark" => (Shape.Kintsugi, Texture.Smooth, Finish.Glass),
        "brief" => (Shape.Briefcase, Texture.Leather, Finish.Satin),
        "camera" => (Shape.CameraLens, Texture.Smooth, Finish.Satin),
        "leaf" => (Shape.PlantPot, Texture.Smooth, Finish.Satin),
        "music" => (Shape.Vinyl, Texture.Grain, Finish.Satin),
        "code" => (Shape.Terminal, Texture.Brushed, Finish.Metal),
        "star" => (Shape.Prism, Texture.Smooth, Finish.Glass),
        "docs" => (Shape.Folio, Texture.Smooth, Finish.Satin),
        "heart" => (Shape.LoveLetter, Texture.Smooth, Finish.Satin),
        "games" => (Shape.Cartridge, Texture.Smooth, Finish.Satin),
        "coins" => (Shape.MoneyEnvelope, Texture.Smooth, Finish.Satin),
        "film" => (Shape.Clapper, Texture.Smooth, Finish.Satin),
        "cloud" => (Shape.CloudDock, Texture.Smooth, Finish.Glass),
        "book" => (Shape.LibraryBook, Texture.Leather, Finish.Satin),
        "mail" => (Shape.Airmail, Texture.Smooth, Finish.Satin),
        "pen" => (Shape.BrushRoll, Texture.Smooth, Finish.Satin),
        "git" => (Shape.CodeGrid, Texture.Smooth, Finish.Glass),
        "download" => (Shape.Parcel, Texture.Grain, Finish.Satin),
        "archive" => (Shape.Zipper, Texture.Grain, Finish.Satin),
        "home" => (Shape.Pouch, Texture.Leather, Finish.Satin),
        "todo" => (Shape.Clipboard, Texture.Smooth, Finish.Satin),
        "receipt" => (Shape.InvoiceFolder, Texture.Smooth, Finish.Satin),
        "db" => (Shape.Server, Texture.Carbon, Finish.Metal),
        "chip" => (Shape.Circuit, Texture.Smooth, Finish.Metal),
        "mic" => (Shape.Tape, Texture.Grain, Finish.Satin),
        "play" => (Shape.FilmStrip, Texture.Smooth, Finish.Satin),
        "plane" => (Shape.Suitcase, Texture.Smooth, Finish.Satin),
        "gift" => (Shape.GiftBox, Texture.Smooth, Finish.Satin),
        "bell" => (Shape.AlarmClock, Texture.Smooth, Finish.Satin),
        "cake" => (Shape.CakeStand, Texture.Smooth, Finish.Satin),
        "snow" => (Shape.SnowGlobe, Texture.Smooth, Finish.Glass),
        "shield" => (Shape.ShieldVault, Texture.Brushed, Finish.Metal),
        "tools" => (Shape.Toolbox, Texture.Brushed, Finish.Metal),
        "scissors" => (Shape.Crop, Texture.Smooth, Finish.Glass),
        // Study
        "calc" => (Shape.CalculatorDesk, Texture.Smooth, Finish.Satin),
        "physics" => (Shape.GeometryKit, Texture.Smooth, Finish.Satin),
        "notebook" => (Shape.Spiral, Texture.Smooth, Finish.Satin),
        "gradcap" => (Shape.Diploma, Texture.Smooth, Finish.Satin),
        "language" => (Shape.LanguageCards, Texture.Smooth, Finish.Satin),
        // Creative
        "portfolio" => (Shape.CanvasEasel, Texture.Wood, Finish.Satin),
        "references" => (Shape.PaletteDeck, Texture.Smooth, Finish.Satin),
        // Home
        "kitchen" => (Shape.CoffeeMaker, Texture.Smooth, Finish.Metal),
        "recipes" => (Shape.RecipeTin, Texture.Smooth, Finish.Satin),
        "health" => (Shape.FirstAid, Texture.Smooth, Finish.Satin),
        "mealplan" => (Shape.Lunchbox, Texture.Smooth, Finish.Satin),
        "aquarium" => (Shape.FishTank, Texture.Smooth, Finish.Glass),
        // Finance
        "budget" => (Shape.Ledger, Texture.Leather, Finish.Satin),
        "savings" => (Shape.PiggyBank, Texture.Smooth, Finish.Satin),
        "taxes" => (Shape.Certificate, Texture.Smooth, Finish.Satin),
        "billing" => (Shape.CashRegister, Texture.Smooth, Finish.Satin),
        "bank" => (Shape.SafeBox, Texture.Brushed, Finish.Metal),
        "wallet" => (Shape.Wallet, Texture.Leather, Finish.Satin),
        // Seasonal
        "rain" => (Shape.Umbrella, Texture.Smooth, Finish.Satin),
        "halloween" => (Shape.Pumpkin, Texture.Smooth, Finish.Satin),
        "holiday" => (Shape.Passport, Texture.Smooth, Finish.Satin),
        _ => (Shape.Folio, Texture.Smooth, Finish.Satin)
    };

    private static List<Design> Load()
    {
        var items = new List<Design>();
        // All catalog entries are physical tactile models: the generic symbol stays available in the editor
        // but is never painted on top of a tactile object by default.
        Placement[] noSymbol = [new(Visible: false), new(), new(), new()];
        foreach (var row in Data.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var a = row.Trim().Split('|');
            Glyphs.Add(a[0], a[6]);
            Names.Add(a[0], (a[1], a[2]));
            var model = Model(a[0]);
            items.Add(new Design
            {
                Symbol = a[0],
                Name = a[1],
                English = a[2],
                Collection = a[3],
                Color = "#" + a[4],
                End = "#" + a[5],
                Fill = Fill.Linear,
                Finish = model.Fin,
                Texture = model.Tex,
                Shape = model.Shape,
                Effect = Embellish.Ink,
                Shadow = .46,
                Light = .66,
                Edge = 4.2,
                Paper = false,
                Positions = noSymbol
            });
        }
        // Curated craft, elemental and tactile signature designs (one per physical model, symbol off by default)
        Design Craft(string es, string en, string col, Shape shape, Texture tex, Finish fin, string c1, string c2, double angle = 115, string ink = "#FFFFFF") => new()
        {
            Symbol = "spark", Name = es, English = en, Collection = col, Shape = shape, Texture = tex, Finish = fin,
            Color = c1, End = c2, Angle = angle, Ink = ink, Shadow = .46, Light = .65, Edge = 4.2, Paper = false,
            Positions = noSymbol
        };
        items.AddRange([
            // Artesanal / Craft tactile physical models
            Craft("Estuche Cobalto", "Cobalt Vault", "Craft", Shape.Vault, Texture.Brushed, Finish.Metal, "#1C9CF0", "#094A8E", 120),
            Craft("Maletín Ámbar", "Amber Satchel", "Craft", Shape.Satchel, Texture.Leather, Finish.Satin, "#F7C948", "#C98516", 115),
            Craft("Carpeta Pinza", "Ivory Clip", "Craft", Shape.Clip, Texture.Smooth, Finish.Satin, "#F6F7FB", "#D3D7E4", 120, "#232234"),
            Craft("Folio Hebilla", "Ochre Buckle", "Craft", Shape.Buckle, Texture.Leather, Finish.Satin, "#F2BA3E", "#BA7912", 115),
            // Elemental / Materials showstoppers
            Craft("Magma Volcánico", "Volcanic Magma", "Elemental", Shape.Origami, Texture.Magma, Finish.Satin, "#3A1B20", "#171015", 130),
            Craft("Nebulosa Estelar", "Stellar Nebula", "Elemental", Shape.Capsule, Texture.Nebula, Finish.Glass, "#2C45B8", "#0C0E2E", 135),
            Craft("Titanio Cepillado", "Brushed Titanium", "Elemental", Shape.Tray, Texture.Brushed, Finish.Metal, "#BDC6D4", "#636D7D", 120, "#1E222E"),
            // Tactile storytelling models (v0.4)
            Craft("Fotos · Polaroid", "Instant Photo", "Tactile", Shape.Polaroid, Texture.Smooth, Finish.Satin, "#F4F5FA", "#CFD4E4", 120, "#232536"),
            Craft("Dibujo · Boceto", "Sketchpad", "Tactile", Shape.Sketch, Texture.Wood, Finish.Matte, "#F3D7B6", "#C89D6C", 115, "#2C2014"),
            Craft("Viajes · Billete", "Boarding Pass", "Tactile", Shape.Pass, Texture.Smooth, Finish.Satin, "#39D2C0", "#0E8E8B", 120),
            Craft("Compras · Cesta", "Market Basket", "Tactile", Shape.Basket, Texture.Smooth, Finish.Satin, "#FF8A7A", "#E3534B", 118),
            Craft("Agenda · Calendario", "Day Calendar", "Tactile", Shape.Calendar, Texture.Smooth, Finish.Satin, "#FF7CA6", "#C2285F", 120),
            Craft("Planos · Blueprint", "Blueprint Grid", "Tactile", Shape.Blueprint, Texture.Mesh, Finish.Matte, "#2B78E4", "#12429A", 120),
            Craft("Ciencia · Matraz", "Lab Graduated", "Tactile", Shape.LabFlask, Texture.Smooth, Finish.Glass, "#48D9A8", "#168B78", 120),
            Craft("Personal · Botánica", "Botanical Press", "Tactile", Shape.Botanical, Texture.Grain, Finish.Matte, "#69BD8C", "#2B6E4F", 118),
            // New tactile models (v2.0)
            Craft("Mochila", "Backpack", "Study", Shape.Backpack, Texture.Grain, Finish.Satin, "#FF9A6C", "#D9482F", 105),
            Craft("Cofre del tesoro", "Treasure Chest", "Craft", Shape.TreasureChest, Texture.Wood, Finish.Satin, "#C98350", "#7A4122", 105),
            Craft("Tienda de campaña", "Camping Tent", "Terra", Shape.CampTent, Texture.Smooth, Finish.Satin, "#FFB648", "#E8632C", 105),
            Craft("Globo aerostático", "Hot Air Balloon", "Personal", Shape.HotAirBalloon, Texture.Smooth, Finish.Satin, "#9ADCFF", "#3E8FE0", 105),
            Craft("Cohete", "Rocket", "Studio", Shape.Rocket, Texture.Smooth, Finish.Satin, "#7A6CF0", "#3A2B9C", 105),
            Craft("Mando de juego", "Game Controller", "Media", Shape.GameController, Texture.Smooth, Finish.Satin, "#D8CCFF", "#8E70EE", 105),
            Craft("Guitarra acústica", "Acoustic Guitar", "Media", Shape.AcousticGuitar, Texture.Smooth, Finish.Satin, "#5CCFC4", "#167C86", 105),
            Craft("Teclas de piano", "Piano Keys", "Media", Shape.PianoKeys, Texture.Smooth, Finish.Satin, "#6E7690", "#2B3048", 105),
            Craft("Estantería", "Bookshelf", "Study", Shape.Bookshelf, Texture.Wood, Finish.Satin, "#D9A066", "#9A6234", 105),
            Craft("Brújula de latón", "Brass Compass", "Craft", Shape.BrassCompass, Texture.Leather, Finish.Satin, "#3FA98C", "#155F55", 105),
            Craft("Sandía", "Watermelon", "Home", Shape.Watermelon, Texture.Smooth, Finish.Satin, "#6CCB6A", "#1F8A4C", 105),
            Craft("Palomitas", "Popcorn", "Media", Shape.Popcorn, Texture.Smooth, Finish.Satin, "#FF6B62", "#CC2840", 105),
            Craft("Cactus", "Cactus", "Terra", Shape.Cactus, Texture.Smooth, Finish.Matte, "#F29A6A", "#C05A38", 105),
            Craft("Tarro de miel", "Honey Pot", "Home", Shape.HoneyPot, Texture.Smooth, Finish.Satin, "#5FA8E8", "#2A62B4", 105),
            Craft("Buzón", "Mailbox", "Work", Shape.Mailbox, Texture.Smooth, Finish.Satin, "#5AA4F2", "#2456B8", 105),
            Craft("Trofeo", "Trophy", "Personal", Shape.Trophy, Texture.Smooth, Finish.Satin, "#3D6FD8", "#1B2F80", 105),
            Craft("Gato", "Cat", "Personal", Shape.Cat, Texture.Smooth, Finish.Satin, "#FFB765", "#E67E2E", 105),
            Craft("Cuenco de ramen", "Ramen Bowl", "Home", Shape.RamenBowl, Texture.Smooth, Finish.Satin, "#F0605A", "#B22238", 105),
            Craft("Telón de teatro", "Theater Curtain", "Creative", Shape.TheaterCurtain, Texture.Smooth, Finish.Satin, "#E8475A", "#8E1532", 105),
            Craft("En obras", "Road Work", "Work", Shape.RoadWork, Texture.Smooth, Finish.Satin, "#FFD84E", "#F0A21C", 105),
            Craft("Televisor retro", "Retro TV", "Retro", Shape.RetroTv, Texture.Smooth, Finish.Satin, "#F2A65A", "#B85C2C", 105),
            Craft("Furgoneta camper", "Camper Van", "Personal", Shape.CamperVan, Texture.Smooth, Finish.Satin, "#4CCDBB", "#188A8C", 105),
            Craft("Velero", "Sailboat", "Terra", Shape.Sailboat, Texture.Smooth, Finish.Satin, "#5CC6F2", "#1C74C4", 105),
            Craft("Cumbre nevada", "Snowy Peak", "Terra", Shape.SnowyPeak, Texture.Smooth, Finish.Satin, "#8AA6D8", "#465C9C", 105)
        ]);
        using var stream = typeof(Catalog).Assembly.GetManifestResourceStream("Tabler.txt")!;
        using var reader = new System.IO.StreamReader(stream);
        while (reader.ReadLine() is { } line)
        {
            var fields = line.Split('|');
            string key = "tabler-" + fields[0];
            Glyphs.Add(key, fields[2]);
            Names.Add(key, (fields[1], CultureInfo.InvariantCulture.TextInfo.ToTitleCase(fields[0].Replace('-', ' '))));
            if (fields[3].Length > 0) Filled.Add(key, fields[3]);
        }
        // Retired symbols remain renderable in saved presets, rules and imported packs.
        foreach (var row in Legacy.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var fields = row.Trim().Split('|');
            LegacyNames.Add(fields[0], (fields[1], fields[2]));
            Glyphs.Add(fields[0], fields[3]);
        }
        return items;
    }

    private const string Legacy = """
lock|Privado|Private|M6 10 H18 Q20 10 20 12 V19 Q20 21 18 21 H6 Q4 21 4 19 V12 Q4 10 6 10 Z M7 10 V7 A5 5 0 0 1 17 7 V10 M12 14 V17
sun|Verano|Summer|M17 12 A5 5 0 1 1 7 12 A5 5 0 1 1 17 12 M12 1 V4 M12 20 V23 M1 12 H4 M20 12 H23 M4 4 L6 6 M18 18 L20 20 M4 20 L6 18 M18 6 L20 4
moon|Noche|Night|M21 15 A10 10 0 0 1 9 2 Q7 16 21 15 Z M17 3 V9 M14 6 H20
lab|Laboratorio|Lab|M8 2 H16 M10 2 V9 L3 19 Q2 22 5 22 H19 Q22 22 21 19 L14 9 V2 M7 14 H17
chart|Informes|Reports|M3 3 V21 H22 M8 16 V12 M13 16 V6 M18 16 V9
users|Equipo|Team|M13 7 A4 4 0 1 1 5 7 A4 4 0 1 1 13 7 M2 21 Q2 14 9 14 Q16 14 16 21 M17 4 Q23 8 17 11 M18 15 Q22 16 22 21
box|Paquetes|Packages|M12 2 L22 7 V17 L12 22 2 17 V7 Z M2 7 L12 12 22 7 M12 12 V22 M7 4.5 L17 9.5
term|Terminal|Terminal|M4 5 L11 12 4 19 M13 19 H21
bug|Errores|Bugs|M6 10 Q12 2 18 10 V16 A6 6 0 0 1 6 16 Z M12 11 V21 M8 3 L10 6 M16 3 L14 6 M6 11 L2 8 M18 11 L22 8 M2 15 H6 M18 15 H22 M2 21 L6 18 M22 21 L18 18
globe|Web|Web|M22 12 A10 10 0 1 1 2 12 A10 10 0 1 1 22 12 M2 12 H22 M12 2 Q3 12 12 22 Q21 12 12 2
headphones|Audio|Audio|M3 15 V11 A9 9 0 0 1 21 11 V15 M3 12 H7 V20 H5 Q3 20 3 18 Z M21 12 H17 V20 H19 Q21 20 21 18 Z
photo|Ilustración|Illustration|M3 4 H21 V20 H3 Z M3 17 L9 11 13 15 16 12 21 17 M17 8 A1.5 1.5 0 1 1 14 8 A1.5 1.5 0 1 1 17 8
disc|Álbumes|Albums|M22 12 A10 10 0 1 1 2 12 A10 10 0 1 1 22 12 M15 12 A3 3 0 1 1 9 12 A3 3 0 1 1 15 12 M6 10 Q7 7 10 6
bolt|Energía|Energy|M14 2 L3 14 H11 L10 22 21 10 H13 Z
pixel|Arcade|Arcade|M2 10 H5 V6 H8 V3 H16 V6 H19 V10 H22 V18 H19 V15 H5 V18 H2 Z M8 10 H9 M15 10 H16 M8 19 V21 M16 19 V21
rocket|Lanzamientos|Releases|M6 13 Q11 2 22 2 Q22 13 11 18 Z M9 8 L4 9 2 14 6 13 M16 15 L15 20 10 22 11 18 M6 18 L3 21 M16 8 L16.1 8
cup|Logros|Awards|M6 3 H18 V9 A6 6 0 0 1 6 9 Z M6 5 H2 Q2 12 7 12 M18 5 H22 Q22 12 17 12 M12 15 V21 M7 21 H17
flag|Metas|Goals|M5 22 V3 Q9 1 13 4 Q16 6 21 3 V14 Q17 17 13 15 Q9 12 5 14
bike|Rutas|Routes|M9 16 A4 4 0 1 1 1 16 A4 4 0 1 1 9 16 M23 16 A4 4 0 1 1 15 16 A4 4 0 1 1 23 16 M5 16 L9 8 H16 L11 16 H5 M8 5 L11 16 M6 5 H10 M19 16 L15 4 H19
coffee|Pausas|Breaks|M3 9 H17 V16 Q17 22 10 22 Q3 22 3 16 Z M17 10 H20 Q24 14 17 16 M7 3 V5 M12 2 V5
flower|Flores|Flowers|M9 8 C7 0 17 0 15 8 C23 4 25 14 17 14 C24 20 14 25 12 17 C10 25 0 20 7 14 C-1 14 1 4 9 8 Z M13 12 H11
paw|Mascotas|Pets|M5 16 Q12 5 19 16 Q22 23 12 20 Q2 23 5 16 Z M3 10 L4 11 M8 5 V7 M16 5 V7 M21 10 L20 11
peak|Montaña|Mountains|M2 20 L10 4 15 13 18 8 23 20 Z M7 11 L10 13 13 11
wave|Océano|Ocean|M2 8 Q5 4 9 8 Q12 12 15 8 Q19 4 22 8 M2 13 Q5 9 9 13 Q12 17 15 13 Q19 9 22 13 M2 18 Q5 14 9 18 Q12 22 15 18 Q19 14 22 18
pine|Bosque|Forest|M12 2 L4 12 H8 L2 19 H22 L16 12 H20 Z M12 19 V23
drop|Agua|Water|M12 2 C8 8 4 11 5 16 A7 7 0 0 0 19 16 Q20 12 12 2 Z M9 15 Q9 18 12 18
gem|Joyas|Gems|M2 9 L7 3 H17 L22 9 12 22 Z M2 9 H22 M12 22 L8 9 12 3 16 9 Z
time|Recientes|Recent|M22 12 A10 10 0 1 1 2 12 A10 10 0 1 1 22 12 M12 6 V12 L16 15
layers|Capas|Layers|M2 7 L12 2 22 7 12 12 Z M2 12 L12 17 22 12 M2 17 L12 22 22 17
palette|Paletas|Palettes|M12 2 C-2 2 -1 22 11 22 C17 22 9 15 17 15 C25 15 23 2 12 2 Z M7 10 H7.1 M11 7 H11.1 M16 8 H16.1 M7 15 H7.1
""";

    private const string Data = """
spark|Aurora|Aurora|Studio|B09AFF|7151E6|M10 3 Q11 11 19 12 Q11 13 10 21 Q9 13 2 12 Q9 11 10 3 Z M19 2 V7 M16.5 4.5 H21.5
brief|Proyectos|Projects|Work|71B4FF|3162E8|M5 6 H19 Q22 6 22 9 V18 Q22 20 19 20 H5 Q2 20 2 18 V9 Q2 6 5 6 Z M8 6 V4 Q8 2 10 2 H14 Q16 2 16 4 V6 M2 11 Q12 16 22 11 M12 12 V15
camera|Fotos|Photos|Media|FFAB8B|EA5469|M3 7 H6 L8 4 H16 L18 7 H21 Q22 7 22 9 V18 Q22 20 20 20 H4 Q2 20 2 18 V9 Q2 7 3 7 Z M16 13 A4 4 0 1 1 8 13 A4 4 0 1 1 16 13
leaf|Jardín|Garden|Terra|60DFBE|009D7C|M5 18 Q-2 6 12 5 Q18 5 21 2 Q23 23 7 19 M3 22 L15 10
music|Música|Music|Media|F9A2EA|CB40B1|M9 17 V6 L20 3 V14 M9 10 L20 7 M9 17 A3.5 3 0 1 1 2 17 A3.5 3 0 1 1 9 17 M20 14 A3.5 3 0 1 1 13 14 A3.5 3 0 1 1 20 14
code|Código|Code|Code|80DDFB|197AC9|M7 6 L1.5 12 7 18 M17 6 L22.5 12 17 18 M14 3 L10 21
star|Favoritos|Favorites|Personal|FFD775|EF9123|M12 2 L15 8.5 22 9.5 17 14.5 18 21 12 17.5 6 21 7 14.5 2 9.5 9 8.5 Z
docs|Documentos|Documents|Work|A2ADFF|525DCC|M6 2 H14 L20 8 V20 Q20 22 18 22 H6 Q4 22 4 20 V4 Q4 2 6 2 Z M14 2 V8 H20 M8 12 H16 M8 16 H14
heart|Personal|Personal|Pastel|FFA8D2|DB3F92|M12 21 L3 12 C-2 4 7 0 12 7 C17 0 26 4 21 12 Z
games|Juegos|Gaming|Retro|AE83FF|8640D4|M7 6 H17 Q20 6 21 11 L22 17 Q22 22 17 18 L15 16 H9 L7 18 Q2 22 2 17 L3 11 Q4 6 7 6 Z M6 11 H10 M8 9 V13 M15.5 12 H15.6 M18 10 H18.1
coins|Finanzas|Finance|Finance|5AD8B1|038D82|M2 7 A7 3 0 1 1 16 7 A7 3 0 1 1 2 7 M2 7 V16 Q2 19 9 19 M2 11 Q3 14 9 14 M16 7 V10 M22 16 A5 5 0 1 1 12 16 A5 5 0 1 1 22 16
film|Vídeo|Video|Media|FFB056|F15A2D|M2 6 Q2 5 4 5 H13 Q15 5 15 7 V17 Q15 19 13 19 H4 Q2 19 2 17 Z M15 10 L22 6 V18 L15 14
cloud|Nube|Cloud|Glass|87CDFC|497CD5|M7 19 C0 19 0 10 6 10 C6 1 19 2 19 11 C24 12 23 19 18 19 Z
book|Lectura|Reading|Personal|F6AA79|BD6244|M2 5 Q8 3 12 6 Q16 3 22 5 V20 Q16 18 12 21 Q8 18 2 20 Z M12 6 V21
mail|Correo|Mail|Work|72E0EA|149EA9|M5 5 H19 Q22 5 22 8 V16 Q22 19 19 19 H5 Q2 19 2 16 V8 Q2 5 5 5 Z M3 7 L12 14 21 7
pen|Diseño|Design|Studio|E9A5FF|9958D6|M3 21 L6 11 15 6 19 10 13 19 Z M3 21 L10 14 M13 13 A1.5 1.5 0 1 1 10 13 A1.5 1.5 0 1 1 13 13 M15 6 L18 3 22 7 19 10
git|Ramas|Branches|Code|FF996D|DC4641|M8 5 A2.5 2.5 0 1 1 3 5 A2.5 2.5 0 1 1 8 5 M8 19 A2.5 2.5 0 1 1 3 19 A2.5 2.5 0 1 1 8 19 M5.5 8 V16 M21 6 A3 3 0 1 1 15 6 A3 3 0 1 1 21 6 M18 9 Q18 15 6 16
download|Descargas|Downloads|Glass|65DBF3|2374D9|M12 2 V15 M6 9 L12 15 18 9 M3 16 V20 Q3 21 5 21 H19 Q21 21 21 19 V16
archive|Archivo|Archive|Mono|9DA5B3|50596C|M2 4 H22 V9 H2 Z M4 9 V20 H20 V9 M9 13 H15
home|Casa|Home|Personal|C7A58C|79523E|M2 11 L12 2 22 11 M5 9 V21 H10 V14 H14 V21 H19 V9
todo|Tareas|Tasks|Work|8BD7F8|456FE8|M9 4 H5 Q3 4 3 6 V20 H21 V6 Q21 4 19 4 H15 M9 2 H15 V6 H9 Z M7 13 L11 16 17 10
receipt|Facturas|Invoices|Finance|B2CF74|679732|M5 2 L8 4 12 2 16 4 19 2 V22 L16 20 12 22 8 20 5 22 Z M9 9 H15 M9 14 H13
db|Bases de datos|Databases|Code|77C3DB|3969B7|M3 6 A9 4 0 1 1 21 6 A9 4 0 1 1 3 6 M3 6 V18 C4 23 20 23 21 18 V6 M3 12 C4 17 20 17 21 12
chip|Sistemas|Systems|Code|84D9D7|237C8B|M5 5 H19 V19 H5 Z M9 9 H15 V15 H9 Z M9 2 V5 M15 2 V5 M9 19 V22 M15 19 V22 M2 9 H5 M2 15 H5 M19 9 H22 M19 15 H22
mic|Pódcast|Podcast|Media|FEAEC8|CD4473|M8 6 A4 4 0 0 1 16 6 V12 A4 4 0 0 1 8 12 Z M5 11 Q5 19 12 19 Q19 19 19 11 M12 19 V22
play|Películas|Movies|Media|FE9D83|D83D3D|M21 12 L5 3 V21 Z
plane|Viajes|Travel|Personal|77D1F8|2483C9|M2 10 L10 8 11 3 Q12 1 13 3 L14 8 22 10 V13 L14 12 14 18 17 20 V22 L12 21 7 22 V20 L10 18 V12 L2 13 Z
gift|Regalos|Gifts|Pastel|DB9BF3|A45EC9|M2 8 H22 V12 H2 Z M4 12 V21 H20 V12 M12 8 V21 M12 8 C1 8 5 -4 12 8 C19 -4 23 8 12 8
bell|Avisos|Alerts|Pastel|FFBD80|E9883D|M3 17 L5 14 V10 Q5 3 12 3 Q19 3 19 10 V14 L21 17 Z M9 20 Q12 23 15 20
cake|Cumpleaños|Birthdays|Pastel|FCADC1|DA6396|M3 21 V11 H21 V21 Z M3 15 Q6 18 9 15 Q12 18 15 15 Q18 18 21 15 M7 8 V4 M12 8 V2 M17 8 V4
snow|Invierno|Winter|Terra|A7DFFD|5297D3|M12 2 V22 M3 7 L21 17 M3 17 L21 7 M9 4 L12 7 15 4 M9 20 L12 17 15 20 M4 10 L7 9 6 6 M18 18 L17 15 20 14
shield|Seguridad|Security|Mono|708CB5|29466D|M12 2 L21 6 Q21 18 12 22 Q3 18 3 6 Z M8 12 L11 15 16 9
tools|Herramientas|Tools|Mono|929BA0|414452|M14 3 A6 6 0 0 0 9 11 L2 18 6 22 13 15 A6 6 0 0 0 21 8 L17 11 13 7 16 3 Z
scissors|Recortes|Cutouts|Studio|E6EE78|9DB01F|M9 6 A3 3 0 1 1 3 6 A3 3 0 1 1 9 6 M9 18 A3 3 0 1 1 3 18 A3 3 0 1 1 9 18 M8 8 L21 21 M8 16 L21 3
calc|Calculadora|Calculator|Study|8FB5FF|3D63E0|M6 3 H18 Q20 3 20 5 V19 Q20 21 18 21 H6 Q4 21 4 19 V5 Q4 3 6 3 Z M8 6 H16 V9 H8 Z M8 12 H9.2 M11.4 12 H12.6 M14.8 12 H16 M8 15 H9.2 M11.4 15 H12.6 M14.8 15 H16 M8 18 H9.2 M11.4 18 H12.6 M14.8 18 H16
physics|Física|Physics|Study|73D7FF|1E77C8|M12 12 m-1.8 0 a1.8 1.8 0 1 0 3.6 0 a1.8 1.8 0 1 0 -3.6 0 M12 3 Q20 8 12 12 Q4 16 12 21 M12 3 Q4 8 12 12 Q20 16 12 21 M3 12 Q8 4 12 12 Q16 20 21 12
notebook|Cuaderno|Notebook|Study|FFB884|D96A3F|M6 3 H18 Q20 3 20 5 V19 Q20 21 18 21 H6 Q4 21 4 19 V5 Q4 3 6 3 Z M8 3 V21 M11 8 H16 M11 12 H15
gradcap|Graduación|Graduation|Study|B4A2FF|5A43C9|M2 10 L12 5 L22 10 L12 15 Z M6 12.5 V17 Q12 21 18 17 V12.5 M22 10 V16
language|Idiomas|Languages|Study|FFADCB|C6538E|M3 4 H13 V14 H8 L5 17 V14 H3 Z M11 9 H21 V19 H18 L15 22 V19 H11 Z M7 8 H9 M7 11 H10
references|Referencias|References|Creative|C9A6FF|6C45C6|M3 4 H10 V10 H3 Z M14 4 H21 V10 H14 Z M3 14 H10 V20 H3 Z M14 14 H21 V20 H14 Z
portfolio|Portafolio|Portfolio|Creative|7FD3FF|236DB5|M3 8 H21 V20 H3 Z M8 8 V5 H16 V8 M3 13 H21 M11 13 V16 H13 V13
kitchen|Cocina|Kitchen|Home|FFAE8C|D65B3C|M4 11 H20 V14 Q20 20 12 20 Q4 20 4 14 Z M7 11 V8 H9 M17 11 V8 H19 M3 9 H6 M18 9 H21 M8 5 Q9 3 8 2 M12 5 Q13 3 12 2 M16 5 Q17 3 16 2
recipes|Recetas|Recipes|Home|FFD08A|D28C1F|M5 4 H19 V21 H5 Z M5 8 H19 M9 12 H15 M9 16 H15 M8 2 V5 M16 2 V5
health|Salud|Health|Home|FF9AA8|C93E58|M12 21 C-2 11 6 1 12 8 C18 1 26 11 12 21 Z M4 13 H8 L10 9 L13 16 L15 12 H20
mealplan|Menú|Meal Plan|Home|FFB7A0|D65F46|M7 3 V9 Q7 12 5 12 V21 M4 3 V8 M7 3 V8 M9 3 V8 M17 3 V21 M17 10 Q20 9 20 5 Q17 6 17 10
aquarium|Acuario|Aquarium|Home|7FDFF2|147C9A|M3 7 H21 V19 H3 Z M6 7 V19 M18 7 V19 M8 13 Q11 10 14 13 Q11 16 8 13 M14 13 L17 11 V15 Z M7 10 H7.2
budget|Presupuesto|Budget|Finance|FFD46E|C68712|M12 3 A9 9 0 1 0 21 12 H12 Z M14 2 A9 9 0 0 1 22 10 H14 Z
savings|Ahorro|Savings|Finance|8FE3BE|1A8B64|M4 13 Q4 8 9 8 H16 Q20 8 20 12 V17 H17 V19 H14 V17 H9 V19 H6 V16 H4 Z M8 8 L7 4 H11 L10 7 M20 12 H22 V15 H20 M9 12 H9.2 M16 12 H16.2 M9 16 H12
taxes|Impuestos|Taxes|Finance|FFA9A3|C94444|M17 8 A1.5 1.5 0 1 1 14 8 A1.5 1.5 0 1 1 17 8 M10 16 A1.5 1.5 0 1 1 7 16 A1.5 1.5 0 1 1 10 16 M16 7 L8 17 M6 4 H18 V20 H6 Z
billing|Facturación|Billing|Finance|FFD19C|C67B21|M5 3 H19 V21 L16 19 L13 21 L10 19 L7 21 L5 19 Z M9 8 H15 M9 12 H15 M9 16 H12
bank|Banco|Bank|Finance|A6D9FF|2A6AB0|M3 9 L12 3 L21 9 Z M5 9 V18 M9 9 V18 M15 9 V18 M19 9 V18 M3 21 H21
wallet|Monedero|Wallet|Finance|9CE5C4|1A8D6C|M4 7 Q4 5 6 5 H18 V9 H6 Q4 9 4 7 Z M6 9 H21 V20 H6 Q4 20 4 18 V7 M16 13 H19 V17 H16 Z
rain|Lluvia|Rain|Seasonal|86B4DE|1F5490|M7 16 C1 16 1 9 6 9 C6 3 16 3 17 9 C22 9 22 16 17 16 Z M8 18 L7 21 M12 18 L11 21 M16 18 L15 21
halloween|Halloween|Halloween|Seasonal|FFB25C|C96A1A|M12 3 Q9 5 9 8 Q5 9 4 14 Q4 21 12 21 Q20 21 20 14 Q19 9 15 8 Q15 5 12 3 Z M8 12 L10 13 M16 12 L14 13 M9 16 Q12 18 15 16 M12 3 V6
holiday|Vacaciones|Holiday|Seasonal|8ED9FF|247CC4|M8 7 V4 H16 V7 M4 8 H20 V19 H4 Z M4 13 H20 M10 13 V16 H14 V13 M8 21 H16
""";
}
