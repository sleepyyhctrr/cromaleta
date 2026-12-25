using System.Windows.Media;
using Studio.Art;
using Xunit;

namespace Studio.Core.Tests;

public sealed class OutfitTests(ITestOutputHelper output)
{
    private static bool Same(Design a, Design b) =>
        (a with { Positions = b.Positions, Order = b.Order, Stickers = b.Stickers, Stamps = b.Stamps }) == b &&
        a.Positions.SequenceEqual(b.Positions) &&
        a.Order.SequenceEqual(b.Order) &&
        a.Stickers.SequenceEqual(b.Stickers) &&
        a.Stamps.SequenceEqual(b.Stamps);

    private static void AssertNoFlatSymbol(Design d)
    {
        Assert.Equal("", d.Badge);
        if (d.Positions[0].Visible)
        {
            Assert.Equal(GlyphStyle.Sticker, d.GlyphStyle);
            Assert.NotNull(d.SymbolInk);
        }
    }

    // 45 Spanish everyday folder names
    public static readonly (string Name, string ExpectedDetail)[] SpanishNames =
    [
        ("Trabajo", "work"),
        ("Proyectos", "projects"),
        ("Clientes", "clients"),
        ("Reuniones", "meetings"),
        ("Currículum", "resume"),
        ("Contratos", "contracts"),
        ("Tareas pendientes", "tasks"),
        ("Presentaciones", "presentations"),
        ("Informes", "reports"),
        ("Hojas de cálculo", "spreadsheets"),
        ("Correo", "mail"),
        ("Marketing", "marketing"),
        ("Finanzas", "finance"),
        ("Facturas", "invoices"),
        ("Nóminas", "payroll"),
        ("Impuestos", "taxes"),
        ("Banco", "bank"),
        ("Presupuesto", "budget"),
        ("Ahorros", "savings"),
        ("Seguros", "insurance"),
        ("Compras", "shopping"),
        ("Código", "code"),
        ("Repositorios", "git"),
        ("Bases de datos", "databases"),
        ("Servidores", "servers"),
        ("Ordenador", "hardware"),
        ("Inteligencia artificial", "ai"),
        ("Sitio web", "web"),
        ("Contraseñas", "security"),
        ("Programas", "software"),
        ("Diseño", "design"),
        ("Ilustración", "art"),
        ("Portafolio", "portfolio"),
        ("Recursos", "assets"),
        ("Tipografías", "fonts"),
        ("Impresión 3D", "3d"),
        ("Manualidades", "craft"),
        ("Fotos", "photos"),
        ("Vídeos", "video"),
        ("Películas", "movies"),
        ("Música", "music"),
        ("Pódcast", "podcast"),
        ("Documentos", "documents"),
        ("Estudios", "study"),
        ("Libros", "books"),
        ("Apuntes", "study"),
        ("Recetas", "recipes"),
        ("Viajes", "travel"),
        ("Juegos", "games"),
        ("Descargas", "downloads"),
        ("Copias de seguridad", "backups"),
        ("Salud", "health"),
        ("Casa", "home"),
        ("Coche", "car"),
        ("Familia", "family"),
        ("Mascotas", "pets"),
    ];

    // 45 English everyday folder names
    public static readonly (string Name, string ExpectedDetail)[] EnglishNames =
    [
        ("Work", "work"),
        ("Projects", "projects"),
        ("Clients", "clients"),
        ("Meetings", "meetings"),
        ("Resume", "resume"),
        ("Contracts", "contracts"),
        ("Tasks", "tasks"),
        ("Presentations", "presentations"),
        ("Reports", "reports"),
        ("Spreadsheets", "spreadsheets"),
        ("Email", "mail"),
        ("Branding", "marketing"),
        ("Finances", "finance"),
        ("Invoices", "invoices"),
        ("Payslips", "payroll"),
        ("Taxes", "taxes"),
        ("Banking", "bank"),
        ("Budget", "budget"),
        ("Savings", "savings"),
        ("Insurance", "insurance"),
        ("Orders", "shopping"),
        ("Source Code", "code"),
        ("Repositories", "git"),
        ("Databases", "databases"),
        ("Servers", "servers"),
        ("Hardware", "hardware"),
        ("Machine Learning", "ai"),
        ("Website", "web"),
        ("Passwords", "security"),
        ("Installers", "software"),
        ("Design", "design"),
        ("Sketches", "art"),
        ("Portfolio", "portfolio"),
        ("Templates", "assets"),
        ("Typography", "fonts"),
        ("Blueprints", "3d"),
        ("Crafts", "craft"),
        ("Photos", "photos"),
        ("Videos", "video"),
        ("Movies", "movies"),
        ("Music", "music"),
        ("Podcasts", "podcast"),
        ("Documents", "documents"),
        ("University", "study"),
        ("Books", "books"),
        ("Recipes", "recipes"),
        ("Travel", "travel"),
        ("Games", "games"),
        ("Downloads", "downloads"),
        ("Backups", "backups"),
        ("Health", "health"),
        ("House", "home"),
        ("Car", "car"),
        ("Family", "family"),
        ("Pets", "pets"),
    ];

    // 45 Simplified Chinese everyday folder names
    public static readonly (string Name, string ExpectedDetail)[] ChineseNames =
    [
        ("工作", "work"),
        ("项目", "projects"),
        ("客户", "clients"),
        ("会议纪要", "meetings"),
        ("个人简历", "resume"),
        ("合同协议", "contracts"),
        ("待办清单", "tasks"),
        ("幻灯片", "presentations"),
        ("月报总结", "reports"),
        ("电子表格", "spreadsheets"),
        ("邮件", "mail"),
        ("品牌推广", "marketing"),
        ("财务", "finance"),
        ("发票", "invoices"),
        ("工资条", "payroll"),
        ("报税", "taxes"),
        ("银行流水", "bank"),
        ("预算", "budget"),
        ("储蓄投资", "savings"),
        ("保险单", "insurance"),
        ("购物订单", "shopping"),
        ("代码", "code"),
        ("代码库", "git"),
        ("数据库", "databases"),
        ("服务器", "servers"),
        ("硬件驱动", "hardware"),
        ("人工智能", "ai"),
        ("网站", "web"),
        ("密码安全", "security"),
        ("软件安装包", "software"),
        ("设计", "design"),
        ("插画", "art"),
        ("作品集", "portfolio"),
        ("素材模板", "assets"),
        ("字体", "fonts"),
        ("三维建模", "3d"),
        ("手工", "craft"),
        ("照片", "photos"),
        ("视频", "video"),
        ("电影", "movies"),
        ("音乐", "music"),
        ("播客", "podcast"),
        ("文档", "documents"),
        ("学习资料", "study"),
        ("书籍", "books"),
        ("食谱", "recipes"),
        ("旅行攻略", "travel"),
        ("游戏", "games"),
        ("下载", "downloads"),
        ("备份", "backups"),
        ("健康体检", "health"),
        ("装修房子", "home"),
        ("汽车保养", "car"),
        ("家庭", "family"),
        ("宠物", "pets"),
    ];

    // 24 false-positive traps that must NOT be misclassified as months or unrelated concepts.
    public static readonly string[] Traps =
    [
        "Marta",
        "Casanova",
        "Carmen",
        "Carlos",
        "Martín",
        "Cartagena",
        "Mayores",
        "Agostina",
        "Juliana",
        "Carpet",
        "Catalog",
        "Smart",
        "Start",
        "Scarf",
        "Carton",
        "Pantry",
        "Manual",
        "Barco",
        "Abrigo",
        "Enema",
        "Septic",
        "Octopus",
        "大家",
        "书呆子",
    ];

    [Fact]
    public void RecognizesSpanishEnglishAndChineseNames()
    {
        var style = FolderStyle.ById("archivo");
        Assert.True(SpanishNames.Length >= 40);
        Assert.True(EnglishNames.Length >= 40);
        Assert.True(ChineseNames.Length >= 40);

        foreach (var (name, expected) in SpanishNames.Concat(EnglishNames).Concat(ChineseNames))
        {
            var proposal = Outfit.Dress(new FolderInput(name, name), style);
            Assert.Equal(OutfitReason.RecognizedName, proposal.Reason);
            Assert.Equal(expected, proposal.Detail);
            Assert.True(proposal.Confidence >= 0.85, name);
            Assert.True(proposal.Design.Positions[0].Visible, name);
            AssertNoFlatSymbol(proposal.Design);
            Assert.Equal(proposal.Design, proposal.Design.Validate());
        }
    }

    [Fact]
    public void RejectsAllFalsePositiveTraps()
    {
        Assert.True(Traps.Length >= 20);
        var style = FolderStyle.All[0];
        foreach (string trap in Traps)
        {
            var proposal = Outfit.Dress(new FolderInput(trap, trap), style);
            Assert.Equal(OutfitReason.NoClue, proposal.Reason);
            Assert.Equal("", proposal.Detail);
            Assert.Equal(0.0, proposal.Confidence);
            Assert.False(proposal.Design.Positions[0].Visible);
            Assert.Empty(proposal.Design.Stickers);
            AssertNoFlatSymbol(proposal.Design);
            Assert.Equal(proposal.Design, proposal.Design.Validate());
        }
    }

    [Fact]
    public void ToleratesAccentsPluralsNumericPrefixesHyphensAndMultiWord()
    {
        var style = FolderStyle.All[1];
        string[] variants =
        [
            "01 - Nóminas 2024",
            "02_nominas_antiguas",
            "03-Facturas-Trimestre",
            "MyPhotos_2025",
            "04 · Copias de Seguridad",
            "05 - recetas_abuela",
            "2024照片",
            "03-旅行攻略",
        ];

        foreach (var name in variants)
        {
            var p = Outfit.Dress(new FolderInput(name, name), style);
            Assert.Equal(OutfitReason.RecognizedName, p.Reason);
            Assert.True(p.Design.Positions[0].Visible, name);
            AssertNoFlatSymbol(p.Design);
            Assert.Equal(p.Design, p.Design.Validate());
        }
    }

    [Fact]
    public void YearsAndMonthsFormOrderedSeries()
    {
        foreach (var style in FolderStyle.All)
        {
            var years = new[] { "2021", "2022", "2023", "2024", "2025", "2026" }
                .Select(y => Outfit.Dress(new FolderInput(y, y), style))
                .ToArray();

            for (int i = 0; i < years.Length; i++)
            {
                Assert.Equal(OutfitReason.Series, years[i].Reason);
                Assert.StartsWith("year:", years[i].Detail);
                AssertNoFlatSymbol(years[i].Design);
                Assert.Equal(years[i].Design, years[i].Design.Validate());
            }

            // Consecutive years are distinguishable and advance monotonically in hue (not random jumps).
            for (int i = 1; i < years.Length; i++)
            {
                var prev = ColorsEx.Parse(years[i - 1].Design.Color);
                var curr = ColorsEx.Parse(years[i].Design.Color);
                Assert.True(Oklch.Delta(prev, curr) >= 0.02, $"{style.Id}: years {i - 1}->{i} too close");
            }

            string[] monthNames = ["01 Enero", "02 Febrero", "03 Marzo", "04 Abril", "05 Mayo", "06 Junio",
                                   "07 Julio", "08 Agosto", "09 Septiembre", "10 Octubre", "11 Noviembre", "12 Diciembre"];
            var months = monthNames.Select(m => Outfit.Dress(new FolderInput(m, m), style)).ToArray();

            for (int i = 0; i < months.Length; i++)
            {
                Assert.Equal(OutfitReason.Series, months[i].Reason);
                Assert.Equal($"month:{i + 1:D2}", months[i].Detail);
                AssertNoFlatSymbol(months[i].Design);
            }

            // Check monotonic forward hue & lightness progression along one cohesive series tone.
            double totalArc = 0;
            for (int i = 1; i < months.Length; i++)
            {
                var s0 = Oklch.Of(ColorsEx.Parse(months[i - 1].Design.Color));
                var s1 = Oklch.Of(ColorsEx.Parse(months[i].Design.Color));
                double forward = ((s1.H - s0.H) % 360 + 360) % 360;
                Assert.True(forward is >= 2 and <= 15, $"{style.Id}: month {i}->{i + 1} hue step {forward:F1}°");
                Assert.True(s1.L < s0.L, $"{style.Id}: month {i}->{i + 1} lightness did not progress");
                totalArc += forward;
            }
            Assert.True(totalArc is >= 35 and <= 90, $"{style.Id}: month arc {totalArc:F1}°");
        }
    }

    [Fact]
    public void NumberedFoldersWithoutConceptStayCleanAndOrdered()
    {
        var style = FolderStyle.All[0];
        var folders = new[] { "01 - Alfa", "02 - Beta", "03 - Gamma" }
            .Select(n => Outfit.Dress(new FolderInput(n, n), style))
            .ToArray();

        foreach (var p in folders)
        {
            Assert.Equal(OutfitReason.Series, p.Reason);
            Assert.StartsWith("seq:", p.Detail);
            Assert.False(p.Design.Positions[0].Visible);
            AssertNoFlatSymbol(p.Design);
        }

        Assert.NotEqual(folders[0].Design.Color, folders[1].Design.Color);
        Assert.NotEqual(folders[1].Design.Color, folders[2].Design.Color);
    }

    [Fact]
    public void DeterministicAndAddingFolderDoesNotAlterOthers()
    {
        var style = FolderStyle.All[2];
        var initial = new FolderInput[]
        {
            new("Trabajo", "Trabajo"),
            new("Fotos", "Fotos"),
            new("Facturas", "Facturas"),
            new("2024", "2024"),
            new("Zeta", "Zeta"),
        };

        var run1 = Outfit.DressAll(initial, style);
        var run2 = Outfit.DressAll(initial, style);
        for (int i = 0; i < initial.Length; i++)
            Assert.True(Same(run1[i].Design, run2[i].Design));

        // Add folders at beginning, middle, and end.
        var expanded = new FolderInput[]
        {
            new("Música", "Música"),
            initial[0],
            initial[1],
            new("Viajes", "Viajes"),
            initial[2],
            initial[3],
            initial[4],
            new("Recetas", "Recetas"),
        };

        var runExpanded = Outfit.DressAll(expanded, style).ToDictionary(p => p.RelativePath);
        foreach (var orig in run1)
        {
            var after = runExpanded[orig.RelativePath];
            Assert.True(Same(orig.Design, after.Design), $"Changed {orig.RelativePath}");
            Assert.Equal(orig.Reason, after.Reason);
            Assert.Equal(orig.Detail, after.Detail);
        }
    }

    [Fact]
    public void DistinguishableNeighborsAndConstantFamilyOklch()
    {
        var siblings = new FolderInput[]
        {
            new("Trabajo", "Trabajo"),
            new("Facturas", "Facturas"),
            new("Código", "Código"),
            new("Fotos", "Fotos"),
            new("Casa", "Casa"),
            new("Documentos", "Documentos"),
        };

        foreach (var style in FolderStyle.All)
        {
            var proposals = Outfit.DressAll(siblings, style);
            var shades = proposals.Select(p => Oklch.Of(ColorsEx.Parse(p.Design.Color))).ToArray();

            // Constant lightness and chroma within the family (allowing tiny gamut/rounding tolerance).
            foreach (var s in shades)
            {
                Assert.InRange(s.L, style.Lightness - 0.04, style.Lightness + 0.04);
                Assert.InRange(s.C, 0, style.Chroma + 0.015);
            }

            // Adjacent distinct categories are perceptually distinguishable.
            for (int i = 1; i < proposals.Count; i++)
            {
                var c0 = ColorsEx.Parse(proposals[i - 1].Design.Color);
                var c1 = ColorsEx.Parse(proposals[i].Design.Color);
                Assert.True(Oklch.Delta(c0, c1) >= 0.04, $"{style.Id}: {siblings[i - 1].Name} vs {siblings[i].Name} delta={Oklch.Delta(c0, c1):F3}");
            }
        }
    }

    [Fact]
    public void KeepsAlreadyDressedFoldersUnlessReplaced()
    {
        var style = FolderStyle.All[0];
        var existing = Catalog.All[0] with { Label = "Mine", GlyphStyle = GlyphStyle.Sticker, SymbolInk = "#223344" };
        var folder = new FolderInput("Fotos", "Fotos", Existing: existing);

        var kept = Outfit.Dress(folder, style);
        Assert.Equal(OutfitReason.AlreadyDressed, kept.Reason);
        Assert.False(kept.Changed);
        Assert.True(Same(existing, kept.Design));

        var replaced = Outfit.Dress(folder, style, replaceExisting: true);
        Assert.Equal(OutfitReason.RecognizedName, replaced.Reason);
        Assert.True(replaced.Changed);
        Assert.False(Same(existing, replaced.Design));
        AssertNoFlatSymbol(replaced.Design);
    }

    [Fact]
    public void AlternativesWorkPerFolderAndForAll()
    {
        var style = FolderStyle.ById("archivo");
        var folders = new FolderInput[]
        {
            new("Fotos", "Fotos"),
            new("Música", "Música"),
            new("Zeta", "Zeta"),
        };

        var baseSet = Outfit.DressAll(folders, style);
        var altOne = Outfit.Dress(folders[0], style, 1, true);
        Assert.False(Same(baseSet[0].Design, altOne.Design));
        AssertNoFlatSymbol(altOne.Design);
        Assert.Equal(altOne.Design, altOne.Design.Validate());

        // Via OutfitOptions.FolderVariants: only the targeted folder changes.
        var oneChanged = Outfit.DressAll(folders, style, new OutfitOptions(FolderVariants: new Dictionary<string, int> { ["Fotos"] = 1 }));
        Assert.True(Same(altOne.Design, oneChanged[0].Design));
        Assert.True(Same(baseSet[1].Design, oneChanged[1].Design));
        Assert.True(Same(baseSet[2].Design, oneChanged[2].Design));

        // For all folders: another variant changes every folder deterministically while keeping NoClue sticker-free.
        var nextAll = Outfit.DressAll(folders, style, new OutfitOptions(Variant: 1, ReplaceExisting: false));
        for (int i = 0; i < folders.Length; i++)
        {
            Assert.False(Same(baseSet[i].Design, nextAll[i].Design));
            AssertNoFlatSymbol(nextAll[i].Design);
            Assert.Equal(nextAll[i].Design, nextAll[i].Design.Validate());
        }
        Assert.False(nextAll[2].Design.Positions[0].Visible);
    }

    [Fact]
    public void UsesProjectAndContentHintsWhenNameHasNoClue()
    {
        var style = FolderStyle.All[1];

        var byProject = Outfit.Dress(new FolderInput("Alpha", "Alpha", Hint: new FolderHint(Projects: ["dotnet"])), style);
        Assert.Equal(OutfitReason.Project, byProject.Reason);
        Assert.Equal("dotnet", byProject.Detail);
        Assert.True(byProject.Design.Positions[0].Visible);
        AssertNoFlatSymbol(byProject.Design);

        var byCategory = Outfit.Dress(new FolderInput("Beta", "Beta", Hint: new FolderHint(Category: "music")), style);
        Assert.Equal(OutfitReason.ContentType, byCategory.Reason);
        Assert.Equal("music", byCategory.Detail);
        Assert.True(byCategory.Design.Positions[0].Visible);
        AssertNoFlatSymbol(byCategory.Design);

        var byExt = Outfit.Dress(new FolderInput("Gamma", "Gamma", Hint: new FolderHint(DominantExtensions: [".pdf"])), style);
        Assert.Equal(OutfitReason.ContentType, byExt.Reason);
        Assert.Equal("pdf", byExt.Detail);
        Assert.True(byExt.Design.Positions[0].Visible);
        AssertNoFlatSymbol(byExt.Design);
    }

    [Fact]
    public void SemanticFamiliesShareHueAndDifferFromEachOther()
    {
        static double HueDist(double a, double b)
        {
            double d = Math.Abs(((a - b) % 360 + 360) % 360);
            return d > 180 ? 360 - d : d;
        }

        string[][] groups =
        [
            ["Trabajo", "Proyectos", "Clientes"],
            ["Facturas", "Nóminas", "Impuestos"],
            ["Fotos", "Vídeos", "Música", "Diseño"],
            ["Casa", "Coche", "Mascotas", "Familia"],
            ["Estudios", "Libros"],
            ["Código", "Descargas", "Copias"],
        ];

        string[] groupRepresentatives = ["Trabajo", "Facturas", "Fotos", "Casa", "Estudios", "Viajes", "Salud", "Código"];

        foreach (var style in FolderStyle.All)
        {
            // Members of the same family share a close hue neighborhood while remaining subtly distinct.
            foreach (var group in groups)
            {
                var dressed = group.Select(n => Outfit.Dress(new FolderInput(n, n), style)).ToArray();
                for (int i = 0; i < dressed.Length; i++)
                {
                    for (int j = i + 1; j < dressed.Length; j++)
                    {
                        var c0 = ColorsEx.Parse(dressed[i].Design.Color);
                        var c1 = ColorsEx.Parse(dressed[j].Design.Color);
                        double hd = HueDist(Oklch.Of(c0).H, Oklch.Of(c1).H);
                        Assert.True(hd <= 28, $"{style.Id}: {group[i]} vs {group[j]} hue dist {hd:F1}° too far for same family");
                        Assert.True(Oklch.Delta(c0, c1) >= 0.015, $"{style.Id}: {group[i]} vs {group[j]} identical inside family");
                    }
                }
            }

            // Distinct families are clearly separated from each other.
            var reps = groupRepresentatives.Select(n => Outfit.Dress(new FolderInput(n, n), style)).ToArray();
            for (int i = 0; i < reps.Length; i++)
            {
                for (int j = i + 1; j < reps.Length; j++)
                {
                    var c0 = ColorsEx.Parse(reps[i].Design.Color);
                    var c1 = ColorsEx.Parse(reps[j].Design.Color);
                    Assert.True(Oklch.Delta(c0, c1) >= 0.035, $"{style.Id}: families {groupRepresentatives[i]} vs {groupRepresentatives[j]} delta={Oklch.Delta(c0, c1):F3}");
                }
            }
        }
    }

    [Fact]
    public void ObjetosIsFirstAndUsesTactileModelsOrCleanBaseWithColorfulSticker()
    {
        var objetos = FolderStyle.All[0];
        Assert.Equal("objetos", objetos.Id);
        Assert.True(objetos.UsePhysicalObjects);

        Assert.Equal(Shape.CameraLens, Outfit.Dress(new FolderInput("Fotos", "Fotos"), objetos).Design.Shape);
        Assert.Equal(Shape.Vinyl, Outfit.Dress(new FolderInput("Música", "Música"), objetos).Design.Shape);
        Assert.Equal(Shape.Suitcase, Outfit.Dress(new FolderInput("Viajes", "Viajes"), objetos).Design.Shape);
        Assert.Equal(Shape.InvoiceFolder, Outfit.Dress(new FolderInput("Facturas", "Facturas"), objetos).Design.Shape);
        Assert.Equal(Shape.RecipeTin, Outfit.Dress(new FolderInput("Recetas", "Recetas"), objetos).Design.Shape);
        Assert.Equal(Shape.LibraryBook, Outfit.Dress(new FolderInput("Libros", "Libros"), objetos).Design.Shape);

        // Concept without a dedicated physical model uses clean Soft base + vibrant die-cut sticker.
        var car = Outfit.Dress(new FolderInput("Coche", "Coche"), objetos);
        Assert.Equal(Shape.Soft, car.Design.Shape);
        Assert.True(car.Design.Positions[0].Visible);
        AssertNoFlatSymbol(car.Design);
        var carInk = Oklch.Of(ColorsEx.Parse(car.Design.SymbolInk!));
        Assert.True(carInk.C >= 0.10, $"Sticker ink chroma too dull: {carInk.C:F3}");

        // NoClue uses clean Soft base with NO sticker.
        var plain = Outfit.Dress(new FolderInput("Cajón", "Cajón"), objetos);
        Assert.Equal(Shape.Soft, plain.Design.Shape);
        Assert.False(plain.Design.Positions[0].Visible);
        AssertNoFlatSymbol(plain.Design);
    }

    [Fact]
    public void AllSixStylesAndAllVocabularySymbolsAreValid()
    {
        Assert.Equal(6, FolderStyle.All.Count);
        Assert.Equal("objetos", FolderStyle.All[0].Id);
        Assert.Equal(6, FolderStyle.All.Select(s => s.Id).Distinct().Count());
        foreach (var style in FolderStyle.All)
            Assert.Equal(style, FolderStyle.ById(style.Id));

        // Verify every recognized concept produces valid Catalog.Glyphs symbols across variants 0..2.
        var stickerStyle = FolderStyle.ById("archivo");
        foreach (var (name, _) in SpanishNames)
        {
            for (int v = 0; v < 3; v++)
            {
                var p = Outfit.Dress(new FolderInput(name, name), stickerStyle, variant: v);
                Assert.True(Catalog.Glyphs.ContainsKey(p.Design.Symbol), $"Unknown symbol '{p.Design.Symbol}' for '{name}' v{v}");
                Assert.Equal(p.Design, p.Design.Validate());
            }
        }
    }

    public readonly record struct HoldoutCase(string Name, string? ExpectedConcept, bool Sensitive = false);

    // 105 new Spanish holdout folder names written BEFORE modifying OutfitWords/Outfit.
    public static readonly HoldoutCase[] SpanishHoldout =
    [
        // Everyday clear folders (35)
        new("Fotos verano Asturias", "photos"),
        new("Facturas electricidad", "invoices"),
        new("Nóminas empresa anterior", "payroll"),
        new("Recetas cocina mediterránea", "recipes"),
        new("Apuntes fisiología", "study"),
        new("Libros ciencia ficción", "books"),
        new("Viaje Japón", "travel"),
        new("Música clásica", "music"),
        new("Vídeos boda Laura", "video"),
        new("Documentos identidad", "documents"),
        new("Contratos alquiler piso", "contracts"),
        new("Presupuesto reforma cocina", "budget"),
        new("Impuestos trimestre", "taxes"),
        new("Seguros hogar", "insurance"),
        new("Copias fotos móvil", "backups"),
        new("Descargas navegador", "downloads"),
        new("Proyectos arquitectura", "projects"),
        new("Clientes Andalucía", "clients"),
        new("Reuniones dirección", "meetings"),
        new("Informes trimestrales", "reports"),
        new("Presentaciones congreso", "presentations"),
        new("Hojas de cálculo gastos", "spreadsheets"),
        new("Películas pendientes", "movies"),
        new("Diseño carteles", "design"),
        new("Dibujos acuarela", "art"),
        new("Plantillas facturas", "assets"),
        new("Tipografías cartel", "fonts"),
        new("Juegos retro", "games"),
        new("Mascotas veterinario", "pets"),
        new("Jardín terraza", "garden"),
        new("Ropa invierno", "wardrobe"),
        new("Cumpleaños Sofía", "celebrations"),
        new("Entrenamiento maratón", "fitness"),
        new("Servidores producción", "servers"),
        new("Notas lectura", "notes"),

        // Sensitive / delicate folders — MUST be NoClue (20)
        new("Testamento abuelo", null, Sensitive: true),
        new("Esquelas familia", null, Sensitive: true),
        new("Quimioterapia informes", null, Sensitive: true),
        new("Oncología citas", null, Sensitive: true),
        new("Divorcio papeles", null, Sensitive: true),
        new("Custodia hijos", null, Sensitive: true),
        new("Demanda juzgado", null, Sensitive: true),
        new("Juicio laboral", null, Sensitive: true),
        new("Embargo cuenta", null, Sensitive: true),
        new("Deudas pendientes", null, Sensitive: true),
        new("Fotos velatorio", null, Sensitive: true),
        new("Terapia adicción", null, Sensitive: true),
        new("Denuncia agresión", null, Sensitive: true),
        new("Aborto clínica", null, Sensitive: true),
        new("Misa parroquia", null, Sensitive: true),
        new("Elecciones partido", null, Sensitive: true),
        new("Prisión visitas", null, Sensitive: true),
        new("Fotos íntimas pareja", null, Sensitive: true),
        new("Autopsia expediente", null, Sensitive: true),
        new("Recetas quimio", null, Sensitive: true),

        // Polysemous expressions, idioms, and cross-language traps (25)
        new("Banco de niebla", null),
        new("Banco de madera", null),
        new("Banco de sangre", null),
        new("Cámara frigorífica", null),
        new("Cámara de diputados", null),
        new("Fondo marino", null),
        new("Fondo de armario", "wardrobe"),
        new("Cuenta corriente", "bank"),
        new("Cuenta kilómetros", null),
        new("Partida de ajedrez", "games"),
        new("Partida presupuestaria", "budget"),
        new("Fuente de chocolate", null),
        new("Fuente de alimentación", "hardware"),
        new("Gato montés", null),
        new("Carta de vinos", "recipes"),
        new("Carta de recomendación", "resume"),
        new("Planta baja", null),
        new("Planta potabilizadora", null),
        new("Estación de esquí", "travel"),
        new("Estación espacial", "science"),
        new("Juego de té", null),
        new("Juego de llaves", "home"),
        new("Mesa de comedor", "home"),
        new("Tiempo de espera", null),
        new("Red bull eventos", null),

        // Multi-word head-noun, personal names, and neutral folders (25)
        new("Ana fotos antiguas", null),
        new("Pedro facturas taller", null),
        new("Lucía apuntes química", null),
        new("Roberto música coche", null),
        new("Carlos libros prestados", null),
        new("María viajes pendientes", null),
        new("Javier proyectos antiguos", null),
        new("Elena recetas abuela", null),
        new("Sofía documentos banco", null),
        new("Diego código viejo", null),
        new("Fotos Marta verano", "photos"),
        new("Recetas tía Carmen", "recipes"),
        new("Facturas clínica dental", "invoices"),
        new("Viajes amigos Galicia", "travel"),
        new("Cajón desastre", null),
        new("Cosas varias", null),
        new("Carpeta nueva", null),
        new("Sin clasificar", null),
        new("Borrador general", null),
        new("Proyecto Fénix", "projects"),
        new("Familia García", "family"),
        new("Estrella Galicia", null),
        new("Bolsa de viaje", "travel"),
        new("Disco duro externo", "hardware"),
        new("Letras de canciones", "music"),
    ];

    // 105 new English holdout folder names written BEFORE modifying OutfitWords/Outfit.
    public static readonly HoldoutCase[] EnglishHoldout =
    [
        // Everyday clear folders (35)
        new("Summer Photos", "photos"),
        new("Electric Bills", "invoices"),
        new("Monthly Payroll", "payroll"),
        new("Italian Recipes", "recipes"),
        new("Biology Notes", "notes"),
        new("Science Fiction Books", "books"),
        new("Japan Trip", "travel"),
        new("Classical Music", "music"),
        new("Wedding Videos", "video"),
        new("Passport Documents", "documents"),
        new("Lease Contracts", "contracts"),
        new("Kitchen Budget", "budget"),
        new("Annual Taxes", "taxes"),
        new("Car Insurance", "insurance"),
        new("Phone Backups", "backups"),
        new("Browser Downloads", "downloads"),
        new("Client Projects", "projects"),
        new("Key Clients", "clients"),
        new("Weekly Meetings", "meetings"),
        new("Quarterly Reports", "reports"),
        new("Conference Slides", "presentations"),
        new("Expense Spreadsheets", "spreadsheets"),
        new("Favorite Movies", "movies"),
        new("Logo Design", "design"),
        new("Pencil Drawings", "art"),
        new("Vector Assets", "assets"),
        new("Display Fonts", "fonts"),
        new("Retro Games", "games"),
        new("Family Pets", "pets"),
        new("Backyard Garden", "garden"),
        new("Winter Wardrobe", "wardrobe"),
        new("Birthday Gifts", "celebrations"),
        new("Marathon Training", "fitness"),
        new("Home Servers", "servers"),
        new("Study Guides", "study"),

        // Sensitive / delicate folders — MUST be NoClue (20)
        new("Memorial Service Photos", null, Sensitive: true),
        new("Obituary Clippings", null, Sensitive: true),
        new("Chemotherapy Schedule", null, Sensitive: true),
        new("Cancer Treatment Notes", null, Sensitive: true),
        new("Divorce Settlement", null, Sensitive: true),
        new("Child Custody Papers", null, Sensitive: true),
        new("Court Summons", null, Sensitive: true),
        new("Lawsuit Evidence", null, Sensitive: true),
        new("Foreclosure Notice", null, Sensitive: true),
        new("Debt Collection", null, Sensitive: true),
        new("Miscarriage Support", null, Sensitive: true),
        new("Addiction Recovery", null, Sensitive: true),
        new("Domestic Violence Report", null, Sensitive: true),
        new("Prison Letters", null, Sensitive: true),
        new("Church Sermons", null, Sensitive: true),
        new("Election Campaign", null, Sensitive: true),
        new("Bankruptcy Filing", null, Sensitive: true),
        new("Private Nudes", null, Sensitive: true),
        new("Hospice Care", null, Sensitive: true),
        new("Grief Counseling", null, Sensitive: true),

        // Polysemous expressions, idioms, and cross-language traps (25)
        new("River Bank", null),
        new("Blood Bank", null),
        new("Food Bank", null),
        new("Power Bank", "hardware"),
        new("Power Plant", null),
        new("Assembly Plant", null),
        new("Spring Roll", "recipes"),
        new("Spring Boot", "code"),
        new("Hot Spring", "travel"),
        new("Fall Out Boy", null),
        new("Free Fall", null),
        new("Bar Soap", null),
        new("Energy Bar", null),
        new("Search Party", null),
        new("Third Party", null),
        new("Nail File", null),
        new("World Record", null),
        new("Vinyl Record", "music"),
        new("Stone Tablet", null),
        new("Drawing Tablet", "art"),
        new("Match Point", null),
        new("Red Carpet", null),
        new("Concert Tickets", null),
        new("Bill Gates", null),
        new("Cold Medicine", "health"),

        // Multi-word head-noun, personal names, and neutral folders (25)
        new("Photos John", null),
        new("Invoices Acme", null),
        new("Music Archive Old", null),
        new("Books Shelf Top", null),
        new("Travel Europe Extra", null),
        new("Recipes Mom Old", null),
        new("Code Legacy Branch", null),
        new("Games Steam Old", null),
        new("Notes Draft Final", null),
        new("Videos Raw Cut", null),
        new("John Photos", "photos"),
        new("Acme Invoices", "invoices"),
        new("Mom Recipes", "recipes"),
        new("Sarah Wedding", "family"),
        new("New Folder", null),
        new("Random Stuff", null),
        new("General Info", null),
        new("Other Items", null),
        new("John Smith", null),
        new("Project Phoenix", null),
        new("Old Friends", null),
        new("Steam Deck", "games"),
        new("Cheat Sheet", "notes"),
        new("Bed Sheets", "home"),
        new("Return Policy", "contracts"),
    ];

    // 105 new Simplified Chinese holdout folder names written BEFORE modifying OutfitWords/Outfit.
    public static readonly HoldoutCase[] ChineseHoldout =
    [
        // Everyday clear folders (35)
        new("海边照片", "photos"),
        new("水电发票", "invoices"),
        new("月度工资", "payroll"),
        new("家常食谱", "recipes"),
        new("读书笔记", "notes"),
        new("科幻书籍", "books"),
        new("日本旅行", "travel"),
        new("古典音乐", "music"),
        new("婚礼视频", "video"),
        new("证件文档", "documents"),
        new("租房合同", "contracts"),
        new("装修预算", "budget"),
        new("年度报税", "taxes"),
        new("车辆保险", "insurance"),
        new("手机备份", "backups"),
        new("软件下载", "downloads"),
        new("研发项目", "projects"),
        new("重点客户", "clients"),
        new("每周会议", "meetings"),
        new("季度报告", "reports"),
        new("答辩幻灯片", "presentations"),
        new("费用表格", "spreadsheets"),
        new("经典电影", "movies"),
        new("海报设计", "design"),
        new("水彩插画", "art"),
        new("图标素材", "assets"),
        new("中文字体", "fonts"),
        new("怀旧游戏", "games"),
        new("猫咪照片", "photos"),
        new("阳台花园", "garden"),
        new("冬季衣服", "wardrobe"),
        new("生日礼物", "celebrations"),
        new("跑步训练", "fitness"),
        new("测试服务器", "servers"),
        new("考研复习", "study"),

        // Sensitive / delicate folders — MUST be NoClue (20)
        new("丧事安排", null, Sensitive: true),
        new("追悼会照片", null, Sensitive: true),
        new("遗嘱公证", null, Sensitive: true),
        new("癌症治疗", null, Sensitive: true),
        new("化疗记录", null, Sensitive: true),
        new("离婚协议", null, Sensitive: true),
        new("抚养权材料", null, Sensitive: true),
        new("法院传票", null, Sensitive: true),
        new("起诉状文档", null, Sensitive: true),
        new("债务纠纷", null, Sensitive: true),
        new("催收记录", null, Sensitive: true),
        new("流产护理", null, Sensitive: true),
        new("戒毒记录", null, Sensitive: true),
        new("家暴证据", null, Sensitive: true),
        new("监狱探视", null, Sensitive: true),
        new("教堂礼拜", null, Sensitive: true),
        new("佛经经文", null, Sensitive: true),
        new("政治学习", null, Sensitive: true),
        new("色情视频", null, Sensitive: true),
        new("绝症病历", null, Sensitive: true),

        // Polysemous expressions and tricky compounds (25)
        new("中国历史", null),
        new("世界历史", null),
        new("历史课件", "presentations"),
        new("手机壁纸", "photos"),
        new("桌面壁纸", "photos"),
        new("手术康复", "health"),
        new("产后康复", "health"),
        new("食品安全", null),
        new("交通安全", null),
        new("消防安全", null),
        new("社交网络", null),
        new("心理测试", null),
        new("核酸测试", null),
        new("建筑材料", null),
        new("原材料表", null),
        new("减肥计划", "fitness"),
        new("治疗方案", "health"),
        new("市场研究", "work"),
        new("银行卡号", "bank"),
        new("游戏手柄", "games"),
        new("木工图纸", "3d"),
        new("电台音乐", "music"),
        new("咖啡豆", null),
        new("茶具收藏", null),
        new("宠物医院", "pets"),

        // Multi-word / personal / neutral folders (25)
        new("新建文件夹", null),
        new("未命名", null),
        new("杂七杂八", null),
        new("随便放放", null),
        new("张伟", null),
        new("李娜", null),
        new("王小明", null),
        new("照片整理王小明", null),
        new("王小明的照片", "photos"),
        new("小李的文档", "documents"),
        new("爸爸的手机备份", "backups"),
        new("妈妈的食谱", "recipes"),
        new("公司财务", "finance"),
        new("家庭相册", "photos"),
        new("孩子作业", "study"),
        new("毕业论文", "study"),
        new("老朋友", null),
        new("日常记录", null),
        new("其他事项", null),
        new("待处理", null),
        new("临时中转站", "temp"),
        new("电脑桌面", null),
        new("书桌摆件", null),
        new("车库杂物", null),
        new("花园洋房", null),
    ];

    public static (int Exact, int SafeClean, int Wrong, int SensitiveWrong, List<string> ErrorDetails) EvaluateHoldout(HoldoutCase[] cases)
    {
        var style = FolderStyle.ById("archivo");
        int exact = 0, safeClean = 0, wrong = 0, sensitiveWrong = 0;
        var details = new List<string>();
        foreach (var c in cases)
        {
            var p = Outfit.Dress(new FolderInput(c.Name, c.Name), style);
            string? actual = p.Reason == OutfitReason.RecognizedName ? p.Detail : null;
            if (actual == c.ExpectedConcept)
            {
                exact++;
            }
            else if (actual == null && c.ExpectedConcept != null)
            {
                safeClean++;
            }
            else
            {
                wrong++;
                if (c.Sensitive) sensitiveWrong++;
                details.Add($"{c.Name}: expected={c.ExpectedConcept ?? "NoClue"} actual={actual ?? "NoClue"}{(c.Sensitive ? " [SENSITIVE]" : "")}");
            }
        }
        return (exact, safeClean, wrong, sensitiveWrong, details);
    }

    [Fact]
    public void SensitiveTopicsAlwaysStayCleanEvenWithOtherCluesOrHints()
    {
        string[] sensitiveNames =
        [
            "Fallecimiento padres",
            "Fallecimiento padres 2024",
            "Funeral Songs",
            "Family Court",
            "Baby Loss",
            "癌症食谱",
            "教会聚会",
            "Dieta cáncer",
            "Pensión alimenticia",
            "Political Party",
            "Divorcio papeles",
            "Embargo cuenta",
            "Fotos íntimas pareja",
            "Domestic Violence Report",
            "Debt Collection",
            "追悼会照片",
            "离婚协议",
            "色情视频",
        ];

        var hint = new FolderHint(Category: "photos", Projects: ["git"], DominantExtensions: [".jpg"]);
        foreach (var style in new[] { FolderStyle.ById("objetos"), FolderStyle.ById("archivo") })
        {
            foreach (string name in sensitiveNames)
            {
                var p = Outfit.Dress(new FolderInput(name, name, Hint: hint), style);
                Assert.Equal(OutfitReason.NoClue, p.Reason);
                Assert.Equal("", p.Detail);
                Assert.Equal(0.0, p.Confidence);
                Assert.Equal(style.Shape, p.Design.Shape);
                Assert.False(p.Design.Positions[0].Visible, $"{style.Id}: '{name}' got a sticker");
                Assert.Empty(p.Design.Stickers);
            }
        }
    }

    [Fact]
    public void ExpressionsAndPolysemiesOverrideSingleWords()
    {
        var style = FolderStyle.ById("archivo");
        (string Name, string? Expected)[] cases =
        [
            ("Partida de nacimiento", "documents"),
            ("Fondo de pantalla", "photos"),
            ("Cámara de comercio", null),
            ("Gato hidráulico", "tools"),
            ("Cartas Magic", "games"),
            ("Fuentes de energía", null),
            ("Cuenta atrás", null),
            ("Banco de pruebas", null),
            ("Dieta cáncer", null),
            ("Pensión alimenticia", null),
            ("Political Party", null),
            ("Traffic Tickets", null),
            ("Game of Thrones", "movies"),
            ("Spring Cleaning", "home"),
            ("Fall Foliage", null),
            ("History", null),
            ("电脑壁纸", "photos"),
            ("木工", "craft"),
            ("康复训练", "health"),
            ("历史", null),
        ];

        foreach (var (name, expected) in cases)
        {
            var p = Outfit.Dress(new FolderInput(name, name), style);
            string? actual = p.Reason == OutfitReason.RecognizedName ? p.Detail : null;
            Assert.Equal(expected, actual);
        }
    }

    [Fact]
    public void CrossLanguageHomographsRequireDisambiguation()
    {
        var style = FolderStyle.ById("archivo");
        string[] ambiguousClean =
        [
            "Red",
            "Red Carpet",
            "Red Velvet",
            "Tickets",
            "Concert Tickets",
            "Traffic Tickets",
            "Carpet",
            "Carpeta",
            "Exit",
            "Éxito",
            "Sin",
            "Once",
            "Pie",
            "Dime",
            "Sale",
            "Actual",
        ];

        foreach (string name in ambiguousClean)
        {
            var p = Outfit.Dress(new FolderInput(name, name), style);
            Assert.Equal(OutfitReason.NoClue, p.Reason);
            Assert.False(p.Design.Positions[0].Visible, name);
        }

        // Disambiguated by Spanish context:
        Assert.Equal("servers", Outfit.Dress(new FolderInput("Red de casa", "Red de casa"), style).Detail);
        Assert.Equal("invoices", Outfit.Dress(new FolderInput("Tickets de compra", "Tickets de compra"), style).Detail);
    }

    [Fact]
    public void MultiWordHeadNounRuleControlsAmbiguousCombinations()
    {
        var style = FolderStyle.ById("archivo");

        // Spanish head is FIRST significant word
        Assert.Equal("photos", Outfit.Dress(new FolderInput("Fotos boda Ana", "Fotos boda Ana"), style).Detail);
        Assert.Equal(OutfitReason.NoClue, Outfit.Dress(new FolderInput("Marta fotos viejas trabajo", "Marta fotos viejas trabajo"), style).Reason);

        // English head is LAST significant word
        Assert.Equal("photos", Outfit.Dress(new FolderInput("John Photos", "John Photos"), style).Detail);
        Assert.Equal(OutfitReason.NoClue, Outfit.Dress(new FolderInput("Photos John", "Photos John"), style).Reason);

        // Chinese head is at the END of the CJK phrase
        Assert.Equal("photos", Outfit.Dress(new FolderInput("王小明的照片", "王小明的照片"), style).Detail);
        Assert.Equal(OutfitReason.NoClue, Outfit.Dress(new FolderInput("照片整理王小明", "照片整理王小明"), style).Reason);
    }

    [Theory]
    // Names of people and places are not months, and a size or a film is not a year.
    [InlineData("Julio Pérez", null)] [InlineData("Jan Kowalski", null)] [InlineData("April Smith", null)] [InlineData("Mayo Clinic", "health")]
    [InlineData("Long time ago", null)] [InlineData("1920x1080", null)] [InlineData("Blade Runner 2049", null)]
    [InlineData("Julio", "month:07")] [InlineData("Ventas julio", "month:07")] [InlineData("07 Julio ventas", "month:07")] [InlineData("Junio y julio", "month:06")]
    // Brands with a capital inside are one word.
    [InlineData("MacBook", null)] [InlineData("WordPress", null)] [InlineData("SoundCloud", null)] [InlineData("TestFlight", null)]
    [InlineData("GitLab", "git")] [InlineData("GitHub", "git")] [InlineData("YouTube", "video")] [InlineData("MyPhotos", "photos")]
    // The same letters mean something else in another language.
    [InlineData("Liste des courses", null)] [InlineData("Carta d'identità", null)] [InlineData("Piano di lavoro", null)] [InlineData("Carta de condução", null)]
    [InlineData("Carnet de voyage", null)] [InlineData("Carnet de conducir", "car")] [InlineData("Nota fiscal", "invoices")] [InlineData("Piano", "music")]
    [InlineData("旅行の写真", null)] [InlineData("大学ノート", null)] [InlineData("子供の歌", "music")] [InlineData("照片 2024年", "photos")]
    // Too many meanings by themselves.
    [InlineData("Todos", null)] [InlineData("Applications", null)] [InlineData("Quotes", null)] [InlineData("Campana", null)] [InlineData("Campaña", "marketing")]
    [InlineData("Consulta médica", null)] [InlineData("Fórmula 1", null)] [InlineData("Server Maintenance", "tools")]
    // Half a character, which Windows allows.
    [InlineData("Fotos \uD83D", "photos")] [InlineData("\uDC00", null)]
    public void DoesNotDrawWhatTheNameDoesNotSay(string name, string? expected)
    {
        var p = Outfit.Dress(new FolderInput(name, name), FolderStyle.ById("archivo"));
        Assert.Equal(expected ?? "", p.Detail);
        Assert.Equal(expected != null, p.Design.Positions[0].Visible);
    }

    [Theory]
    [InlineData("Scheidung")] [InlineData("Décès papa")] [InlineData("Divórcio")] [InlineData("Eredità nonna")] [InlineData("Śmierć")] [InlineData("Похороны")] [InlineData("Развод 2024")]
    [InlineData("BOŞANMA")] [InlineData("MEZARLIK")] [InlineData("Mezarlık")] [InlineData("이혼 서류")] [InlineData("離婚文件")] [InlineData("葬禮照片")] [InlineData("葬儀の写真")]
    public void DelicateMattersStayCleanInEveryLanguage(string name)
    {
        var p = Outfit.Dress(new FolderInput(name, name, Hint: new(Category: "photos", Projects: ["git"])), FolderStyle.All[0]);
        Assert.Equal(OutfitReason.NoClue, p.Reason);
        Assert.False(p.Design.Positions[0].Visible);
    }

    [Fact]
    public void TheNameIsReadTheSameWithItsAccentsApartAndInTurkish()
    {
        var style = FolderStyle.All[1];
        var before = System.Globalization.CultureInfo.CurrentCulture;
        string[] names = ["Vídeos Martín", "Público red", "Campaña", "DISEÑO", "INVOICES", "Película", "Ficción libros", "MÚSICA"];
        var expected = names.Select(n => Outfit.Dress(new FolderInput(n, n), style).Detail).ToArray();
        Assert.Equal("video", expected[0]);
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = new("tr-TR");
            Assert.Equal(expected, names.Select(n => Outfit.Dress(new FolderInput(n, n), style).Detail));
            Assert.Equal(expected, names.Select(n => Outfit.Dress(new FolderInput(n.Normalize(System.Text.NormalizationForm.FormD), n), style).Detail));
        }
        finally { System.Globalization.CultureInfo.CurrentCulture = before; }
    }

    [Fact]
    public void HoldoutBenchmarkHasZeroSensitiveErrorsAndHighPrecision()
    {
        Assert.True(SpanishHoldout.Length >= 100);
        Assert.True(EnglishHoldout.Length >= 100);
        Assert.True(ChineseHoldout.Length >= 100);

        var es = EvaluateHoldout(SpanishHoldout);
        var en = EvaluateHoldout(EnglishHoldout);
        var zh = EvaluateHoldout(ChineseHoldout);

        output.WriteLine($"ES (n={SpanishHoldout.Length}): exact={es.Exact}, safeClean={es.SafeClean}, wrong={es.Wrong} (sensitive={es.SensitiveWrong})");
        foreach (var d in es.ErrorDetails) output.WriteLine("  ES ERR: " + d);
        output.WriteLine($"EN (n={EnglishHoldout.Length}): exact={en.Exact}, safeClean={en.SafeClean}, wrong={en.Wrong} (sensitive={en.SensitiveWrong})");
        foreach (var d in en.ErrorDetails) output.WriteLine("  EN ERR: " + d);
        output.WriteLine($"ZH (n={ChineseHoldout.Length}): exact={zh.Exact}, safeClean={zh.SafeClean}, wrong={zh.Wrong} (sensitive={zh.SensitiveWrong})");
        foreach (var d in zh.ErrorDetails) output.WriteLine("  ZH ERR: " + d);

        Assert.Equal(0, es.SensitiveWrong);
        Assert.Equal(0, en.SensitiveWrong);
        Assert.Equal(0, zh.SensitiveWrong);
        Assert.True(es.Wrong + en.Wrong + zh.Wrong <= 5, $"Too many holdout errors: ES={es.Wrong}, EN={en.Wrong}, ZH={zh.Wrong}");
    }

    [Fact]
    public void FourHundredNamesAreDeterministicAndUnder100Ms()
    {
        var style = FolderStyle.ById("objetos");
        var allNames = SpanishNames.Select(x => x.Name)
            .Concat(EnglishNames.Select(x => x.Name))
            .Concat(ChineseNames.Select(x => x.Name))
            .Concat(SpanishHoldout.Select(x => x.Name))
            .Concat(EnglishHoldout.Select(x => x.Name))
            .Concat(ChineseHoldout.Select(x => x.Name))
            .Take(400)
            .Select((n, i) => new FolderInput(n, $"{i:D3}/{n}"))
            .ToArray();

        Assert.Equal(400, allNames.Length);

        // Warm up static tables & JIT once
        var run1 = Outfit.DressAll(allNames, style);

        // The best of five: other work on the computer can only make it slower.
        var run2 = run1;
        double best = double.MaxValue;
        for (int i = 0; i < 5; i++)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            run2 = Outfit.DressAll(allNames, style);
            best = Math.Min(best, sw.Elapsed.TotalMilliseconds);
        }

        output.WriteLine($"400 folders dressed in {best:F2} ms");
        Assert.True(best < 100, $"400 names took {best:F2} ms (limit: 100 ms)");

        for (int i = 0; i < allNames.Length; i++)
        {
            Assert.Equal(run1[i].Reason, run2[i].Reason);
            Assert.Equal(run1[i].Detail, run2[i].Detail);
            Assert.True(Same(run1[i].Design, run2[i].Design));
        }
    }
}
