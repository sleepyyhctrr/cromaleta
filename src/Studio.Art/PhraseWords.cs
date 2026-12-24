using System.Globalization;
using System.Text;
using Studio.Lumen;

namespace Studio.Art;

public enum PhrasePart { Matter, Color, Mood, Shape, Symbol, Light, Lamp, Label, Finish, Fill, Intensity, Negation, Connector }

public sealed record PhraseWord(string Text, PhrasePart Part, string Value);

/// <summary>Vocabulary for Spanish, English and simplified Chinese. Keys are lowercase and accent-free;
/// colors are OKLCH anchors, so the same idea yields the same hex in every language.</summary>
public static class PhraseWords
{
    public static readonly IReadOnlyList<string> Moods = ["sad", "happy", "calm", "night", "vivid", "warm", "cold"];

    public static readonly IReadOnlyList<PhraseWord> All = Build();
    private static readonly Dictionary<string, PhraseWord> Index = All.ToDictionary(w => w.Text, w => w);
    internal static readonly int Longest = All.Max(w => w.Text.Length);

    public static bool TryGet(string text, out PhraseWord word) => Index.TryGetValue(text, out word!);

    /// <summary>Lowercase and strip diacritics, so «cristál», «cristal» and «Cristal» are one word.</summary>
    public static string Fold(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (var ch in text.Normalize(NormalizationForm.FormD))
            if (global::System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                sb.Append(char.ToLowerInvariant(ch));
        return sb.ToString();
    }

    private static List<PhraseWord> Build()
    {
        var words = new List<PhraseWord>();
        void Add(string? text, PhrasePart part, string value)
        {
            if (text != null) words.Add(new(Fold(text), part, value));
        }
        // Same idea in the three languages: three keys, one value.
        void Row(string? es, string? en, string? zh, PhrasePart part, string value)
        {
            Add(es, part, value); Add(en, part, value); Add(zh, part, value);
        }

        foreach (var (es, en, zh, matter) in new (string?, string?, string?, Matter)[]
        {
            ("cristal", "glass", "玻璃", Matter.Glass), ("vidrio", null, null, Matter.Glass),
            ("acero", "steel", "钢", Matter.Steel), ("metal", "metal", "金属", Matter.Steel),
            ("cuero", "leather", "皮革", Matter.Leather), ("magma", "magma", "岩浆", Matter.Magma),
            ("lava", "lava", "熔岩", Matter.Magma), ("cera", "wax", "蜡", Matter.Wax),
            ("madera", "wood", "木", Matter.Wood), (null, null, "木材", Matter.Wood), (null, null, "木纹", Matter.Wood), (null, null, "钢铁", Matter.Steel), (null, null, "蜡质", Matter.Wax), (null, null, "陶瓷", Matter.Porcelain), (null, null, "纸张", Matter.Paper),
            ("porcelana", "porcelain", "瓷", Matter.Porcelain), (null, null, "瓷器", Matter.Porcelain),
            ("papel", "paper", "纸", Matter.Paper), ("satin", "satin", "缎", Matter.Satin),
            ("satinado", null, "缎面", Matter.Satin),
        })
            Row(es, en, zh, PhrasePart.Matter, matter.ToString());

        foreach (var (es, en, zh, mood) in new (string?, string?, string?, string)[]
        {
            ("triste", "sad", "悲伤", "sad"), ("melancolico", "melancholy", "忧郁", "sad"), ("nostalgico", null, "忧伤", "sad"),
            ("alegre", "happy", "快乐", "happy"), ("feliz", "cheerful", "高兴", "happy"), ("contento", null, "开心", "happy"),
            ("sereno", "calm", "宁静", "calm"), ("serena", "serene", "平静", "calm"), ("tranquilo", null, "安静", "calm"),
            ("nocturno", "nocturnal", "夜晚", "night"), ("nocturna", null, "夜间", "night"), (null, null, "夜", "night"),
            ("vivo", "vivid", "活力", "vivid"), ("energico", "lively", null, "vivid"),
            ("calido", "warm", "温暖", "warm"), ("calida", null, null, "warm"),
            ("frio", "cold", "冰冷", "cold"), ("fria", null, "冷", "cold"),
        })
            Row(es, en, zh, PhrasePart.Mood, mood);

        // Body colors: one OKLCH anchor per idea, shared by the three languages.
        foreach (var (es, en, zh, l, c, h) in new (string?, string?, string[]?, double, double, double)[]
        {
            ("rojo", "red", ["红"], .60, .21, 29), ("naranja", "orange", ["橙"], .68, .15, 55),
            ("amarillo", "yellow", ["黄"], .80, .15, 100), ("verde", "green", ["绿"], .60, .15, 150),
            ("cian", "cyan", ["青"], .72, .13, 195), ("turquesa", "turquoise", ["青绿"], .70, .12, 180),
            ("azul", "blue", ["蓝"], .56, .18, 250), ("morado", "purple", ["紫"], .55, .17, 300), ("violeta", "violet", null, .55, .17, 300),
            ("rosa", "pink", ["粉"], .70, .17, 350), ("marron", "brown", ["棕"], .45, .09, 55), ("castano", null, null, .45, .09, 55),
            ("gris", "gray", ["灰"], .65, .01, 250), (null, "grey", null, .65, .01, 250),
            ("negro", "black", ["黑"], .22, .02, 250), ("blanco", "white", ["白"], .95, .01, 250),
            ("dorado", "gold", ["金色"], .80, .14, 85), (null, "golden", null, .80, .14, 85),
            ("plateado", "silver", ["银色"], .72, .02, 250),
            ("lavanda", "lavender", ["淡紫"], .72, .11, 300), ("oliva", "olive", ["橄榄"], .55, .08, 110),
        })
        {
            string baseHex = Oklch.Hex(l, c, h);
            Row(es, en, null, PhrasePart.Color, baseHex);
            foreach (var z in zh ?? []) { Add(z, PhrasePart.Color, baseHex); Add(z + "色", PhrasePart.Color, baseHex); }
            string? fem = es is { Length: > 0 } && es.EndsWith('o') ? es[..^1] + "a" : null;
            Add(fem, PhrasePart.Color, baseHex);
            string light = Oklch.Hex(Math.Min(l + .14, .97), c, h), dark = Oklch.Hex(Math.Max(l - .16, .04), c, h);
            if (es != null) { Add(es + " claro", PhrasePart.Color, light); Add(es + " oscuro", PhrasePart.Color, dark); }
            if (fem != null) { Add(fem + " clara", PhrasePart.Color, light); Add(fem + " oscura", PhrasePart.Color, dark); }
            if (en != null) { Add("light " + en, PhrasePart.Color, light); Add("dark " + en, PhrasePart.Color, dark); }
            foreach (var z in zh ?? [])
            {
                Add("浅" + z, PhrasePart.Color, light); Add("浅" + z + "色", PhrasePart.Color, light);
                Add("深" + z, PhrasePart.Color, dark); Add("深" + z + "色", PhrasePart.Color, dark);
            }
        }
        // Navy is exactly dark blue, so «azul marino», "navy" and 深蓝 agree.
        Row("azul marino", "navy", null, PhrasePart.Color, Oklch.Hex(.40, .18, 250));
        Add("navy blue", PhrasePart.Color, Oklch.Hex(.40, .18, 250));

        foreach (var (es, en, zh, shape) in new (string?, string?, string?, Shape)[]
        {
            ("clasica", "classic", "经典", Shape.Classic), ("suave", "soft", "圆角", Shape.Soft),
            ("tarjeta", "card", "卡片", Shape.Card), ("pinza", "clip", "夹子", Shape.Clip),
            ("sobre", "envelope", "信封", Shape.Envelope), ("espiral", "spiral", "螺旋", Shape.Notebook),
            ("maletin", "briefcase", "公文包", Shape.Briefcase), ("boveda", "vault", "保险箱", Shape.Vault),
            ("folio", "folio", "对开夹", Shape.Folio), ("bolsa", "pouch", "布袋", Shape.Pouch),
            ("bandeja", "tray", "托盘", Shape.Tray), ("prisma", "prism", "棱镜", Shape.Prism),
            ("capsula", "capsule", "胶囊", Shape.Capsule), ("origami", "origami", "折纸", Shape.Origami),
            ("polaroid", "polaroid", "拍立得", Shape.Polaroid), ("boceto", "sketch", "素描", Shape.Sketch),
            ("billete", "pass", "登机牌", Shape.Pass), ("cesta", "basket", "篮子", Shape.Basket),
            ("calendario", "calendar", "日历", Shape.Calendar), ("plano", "blueprint", "蓝图", Shape.Blueprint),
            ("matraz", "flask", "烧瓶", Shape.LabFlask), ("botanica", "botanical", "植物标本", Shape.Botanical),
            ("camara", "lens", "相机", Shape.CameraLens), ("vinilo", "vinyl", "黑胶", Shape.Vinyl),
            ("circuito", "circuit", "电路", Shape.Circuit), ("servidor", "server", "服务器", Shape.Server),
            ("cartucho", "cartridge", "卡带", Shape.Cartridge), ("maleta", "suitcase", "行李箱", Shape.Suitcase),
            ("reloj", "clock", "时钟", Shape.AlarmClock), ("tarta", "cake stand", "蛋糕", Shape.CakeStand),
            ("pasaporte", "passport", "护照", Shape.Passport), ("hucha", "piggy bank", "存钱罐", Shape.PiggyBank),
        })
            Row(es, en, zh, PhrasePart.Shape, shape.ToString());

        foreach (var (es, en, zh, symbol) in new (string?, string?, string?, string)[]
        {
            ("chispa", "spark", "火花", "spark"), ("proyecto", "project", "项目", "brief"),
            ("foto", "photo", "照片", "camera"), ("jardin", "garden", "花园", "leaf"), ("hoja", "leaf", "叶子", "leaf"),
            ("musica", "music", "音乐", "music"), ("codigo", "code", "代码", "code"),
            ("estrella", "star", "星星", "star"), (null, "favorite", "收藏", "star"), (null, null, "星", "star"),
            ("documento", "document", "文档", "docs"), ("corazon", "heart", "心", "heart"),
            ("juego", "game", "游戏", "games"), ("finanzas", "coin", "钱", "coins"), ("dinero", "money", null, "coins"),
            ("video", "film", "视频", "film"), ("nube", "cloud", "云", "cloud"),
            ("lectura", "book", "书", "book"), ("libro", null, null, "book"), ("correo", "mail", "邮件", "mail"),
            ("diseno", "design", "设计", "pen"), ("rama", "branch", "分支", "git"),
            ("descarga", "download", "下载", "download"), ("archivo", "archive", "归档", "archive"),
            ("casa", "home", "家", "home"), ("tarea", "task", "任务", "todo"), ("factura", "invoice", "发票", "receipt"),
            ("dato", "data", "数据", "db"), (null, "database", "数据库", "db"), ("sistema", "system", "系统", "chip"),
            ("podcast", "podcast", "播客", "mic"), ("pelicula", "movie", "电影", "play"),
            ("viaje", "travel", "旅行", "plane"), ("regalo", "gift", "礼物", "gift"),
            ("cohete", "rocket", "火箭", "rocket"),
            ("aviso", "alert", "提醒", "bell"), ("cumpleanos", "birthday", "生日", "cake"),
            ("invierno", "winter", "冬天", "snow"), ("nieve", "snow", "雪", "snow"),
            ("seguridad", "security", "安全", "shield"), ("herramienta", "tool", "工具", "tools"),
            ("recorte", "cutout", "剪切", "scissors"), ("calculadora", "calculator", "计算器", "calc"),
            ("fisica", "physics", "物理", "physics"), ("cuaderno", "notebook", "笔记本", "notebook"),
            ("graduacion", "graduation", "毕业", "gradcap"), ("idioma", "language", "语言", "language"),
            ("portafolio", "portfolio", "作品", "portfolio"), ("referencia", "reference", "参考", "references"),
            ("cocina", "kitchen", "厨房", "kitchen"), ("receta", "recipe", "食谱", "recipes"),
            ("salud", "health", "健康", "health"), ("menu", "meal plan", "菜单", "mealplan"),
            ("acuario", "aquarium", "水族馆", "aquarium"), ("presupuesto", "budget", "预算", "budget"),
            ("ahorro", "savings", "存钱", "savings"), ("impuesto", "tax", "税务", "taxes"), (null, null, "税", "taxes"),
            ("banco", "bank", "银行", "bank"), ("monedero", "wallet", "钱包", "wallet"),
            ("lluvia", "rain", "雨", "rain"), ("halloween", "halloween", "万圣节", "halloween"),
            ("vacaciones", "holiday", "假期", "holiday"), ("luna", "moon", "月亮", "moon"),
            ("sol", "sun", "太阳", "sun"), ("montana", "mountain", "山", "peak"),
            ("oceano", "ocean", "海洋", "wave"), (null, null, "海", "wave"), ("bosque", "forest", "森林", "pine"),
            ("agua", "water", "水", "drop"), ("joya", "gem", "宝石", "gem"), ("tiempo", "time", "时间", "time"),
            ("capa", "layer", "层", "layers"), ("energia", "energy", "能量", "bolt"),
            ("flor", "flower", "花", "flower"),
            ("mascota", "pet", "宠物", "paw"), ("cafe", "coffee", "咖啡", "coffee"),
            ("meta", "goal", "目标", "flag"), ("ruta", "route", "路线", "bike"),
            ("equipo", "team", "团队", "users"), ("informe", "report", "报告", "chart"),
            ("laboratorio", "lab", "实验室", "lab"), ("error", "bug", "错误", "bug"),
            ("web", "web", "网站", "globe"), ("audio", "audio", "音频", "headphones"),
            ("ilustracion", "illustration", "插画", "photo"), ("album", "album", "唱片", "disc"),
            ("arcade", "arcade", "街机", "pixel"), ("lanzamiento", "release", "发布", "rocket"),
            ("logro", "award", "奖杯", "cup"), ("privado", "private", "私密", "lock"),
            ("terminal", "terminal", "终端", "term"),
        })
            Row(es, en, zh, PhrasePart.Symbol, symbol);

        Row("simbolo", "symbol", "符号", PhrasePart.Symbol, "");

        foreach (var (es, en, zh, light) in new (string?, string?, string?, double)[]
        {
            ("brillante", "bright", "明亮", .85), ("brillo", "glow", "亮", .8), ("luminoso", "shiny", "发光", .85),
            ("apagado", "dull", "暗", .3), ("tenue", "dim", "暗淡", .35),
        })
            Row(es, en, zh, PhrasePart.Light, Inv(light));

        foreach (var (es, en, zh, x, y) in new (string?, string?, string?, double, double)[]
        {
            ("arriba", "above", "上方", 0, -1), ("abajo", "below", "下方", 0, 1),
            ("izquierda", "left", "左侧", -1, 0), ("derecha", "right", "右侧", 1, 0),
            (null, null, "左边", -1, 0), (null, null, "右边", 1, 0),
        })
            Row(es, en, zh, PhrasePart.Lamp, $"{Inv(x)},{Inv(y)}");

        foreach (var (es, en, zh, finish) in new (string?, string?, string?, Finish)[]
        {
            ("mate", "matte", "哑光", Finish.Matte), ("semimate", "semi matte", "半哑光", Finish.Satin),
            ("metalizado", "metallic", "金属光", Finish.Metal),
        })
            Row(es, en, zh, PhrasePart.Finish, finish.ToString());

        foreach (var (es, en, zh, fill) in new (string?, string?, string?, Fill)[]
        {
            ("degradado", "gradient", "渐变", Fill.Linear), ("solido", "solid", "纯色", Fill.Solid),
            ("radial", "radial", "径向", Fill.Radial), ("conico", "conic", "锥形", Fill.Conic),
        })
            Row(es, en, zh, PhrasePart.Fill, fill.ToString());

        foreach (var (es, en, zh, value) in new (string?, string?, string?, double)[]
        {
            ("muy", "very", "很", 1.6), ("bastante", "quite", "相当", 1.3),
            ("un poco", "a bit", "有点", .5), (null, "a little", "一点", .5), ("ligeramente", "slightly", "稍微", .5),
            ("demasiado", "too", "太", 2.0), (null, null, "非常", 1.9),
        })
            Row(es, en, zh, PhrasePart.Intensity, Inv(value));

        foreach (var (es, en, zh) in new (string, string, string)[]
        {
            ("sin", "no", "不要"), ("sin", "without", "无"), ("sin", "not", "不"),
        })
            Row(es, en, zh, PhrasePart.Negation, "");

        // Grammar glue and hint nouns: understood, but they change nothing and are not reported.
        foreach (var text in new[]
        {
            "con", "de", "del", "la", "el", "los", "las", "un", "una", "y", "o", "en", "para", "desde", "etiqueta",
            "carpeta", "carpetas", "folder", "文件夹", "estilo", "acabado", "tipo", "forma", "material", "luz", "hecho",
            "with", "of", "the", "a", "an", "and", "or", "in", "from", "for", "style", "finish", "type", "form", "light", "label", "made",
            "的", "带", "有", "和", "与", "做", "装", "材料", "风格", "样式", "形状", "类型", "标签", "光",
        })
            Add(text, PhrasePart.Connector, "");

        // A repeated key would mean two ideas fight for one word: the first wins and the vocabulary test flags drift.
        return [.. words.GroupBy(w => w.Text).Select(g => g.First())];
    }

    private static string Inv(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);
}
