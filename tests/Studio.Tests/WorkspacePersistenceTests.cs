using System.IO;
using Studio.App;
using Studio.Art;
using Studio.Core;
using Xunit;

namespace Studio.Core.Tests;

public sealed class WorkspacePersistenceTests : IDisposable
{
    private readonly DirectoryInfo root = Directory.CreateTempSubdirectory("Cromaleta-library-");
    private Workspace Open() => new(new Journal(root.FullName));
    public void Dispose() => root.Delete(true);

    private Workspace Seed()
    {
        var w = Open();
        w.Prefs.Rules.Add(new Rule(MatchKind.Name, "photos", Catalog.All[0]));
        w.Prefs.Rules.Add(new Rule(MatchKind.Name, "music", Catalog.All[1]));
        w.Prefs.Presets.Add(Catalog.All[0]);
        w.Prefs.Favorites.Add("photos");
        w.SelectLanguage(UiLanguage.SimplifiedChinese);
        return w;
    }

    [Fact]
    public void FreshProfileOpensAtelier()
    {
        var w = Open();
        Assert.True(w.Prefs.StartAtHome && w.Prefs.StudioFloating);
        Assert.Equal(1, w.Prefs.WorkspaceLayout);
        Assert.Equal(1, w.Prefs.Theme);
        Assert.Equal(6, w.Prefs.Accent);
        Assert.False(File.Exists(Path.Combine(root.FullName, "library.json")));
    }

    [Fact]
    public void Version13LibraryWithClassicLayoutOpensInAtelierPreservingEverything()
    {
        EngineTests.Sta(() =>
        {
            var targetDir = Directory.CreateTempSubdirectory("Cromaleta-target-");
            try
            {
            var folder = targetDir.FullName;
            var seedEngine = new Engine(new Journal(root.FullName));
            var applied = seedEngine.Apply(new Job(folder, "Aurora", Painter.Ico(Catalog.All[0])));
            var personal = Catalog.All[1] with
            {
                Name = "Mia", English = "Mia", Collection = "Personal",
                Image = Painter.Png(Painter.Draw(Catalog.All[1], 128))
            };
            var payload = new
            {
                SavedBy = "1.3.0",
                Theme = 3,
                Accent = 2,
                MotionMode = 2,
                English = true,
                SimplifiedChinese = true,
                DesignUpdateSeen = true,
                List = true,
                StartAtHome = false,
                Welcomed = true,
                StudioFloating = false,
                HoverSidebar = true,
                WorkspaceLayout = 0,
                SmartDock = false,
                SuperDock = true,
                LiveChroma = false,
                Favorites = new[] { "photos" },
                Palettes = new[] { new Palette("Costa", ["#112233", "#445566"]) },
                Personal = new[] { personal },
                Presets = new[] { Catalog.All[0] },
                Rules = new[] { new Rule(MatchKind.Name, "Fotos", Catalog.All[2]) },
                AutoUpdates = false
            };
            File.WriteAllText(Path.Combine(root.FullName, "library.json"), System.Text.Json.JsonSerializer.Serialize(payload));

            var w = Open();
            Assert.Null(w.RecoveryMessage);
            Assert.Equal(1, w.Prefs.WorkspaceLayout);
            Assert.Equal(3, w.Prefs.Theme);
            Assert.Equal(2, w.Prefs.Accent);
            Assert.Equal(2, w.Prefs.MotionMode);
            Assert.Equal(UiLanguage.SimplifiedChinese, w.Prefs.Language);
            Assert.True(w.Prefs.List && w.Prefs.Welcomed && w.Prefs.HoverSidebar && w.Prefs.SuperDock);
            Assert.False(w.Prefs.StartAtHome || w.Prefs.StudioFloating || w.Prefs.SmartDock || w.Prefs.LiveChroma || w.Prefs.AutoUpdates);
            Assert.Equal("photos", Assert.Single(w.Prefs.Favorites));
            Assert.Equal("Costa", Assert.Single(w.Prefs.Palettes).Name);
            Assert.NotNull(Assert.Single(w.Prefs.Personal).Image);
            Assert.Single(w.Prefs.Presets);
            Assert.Equal("Fotos", Assert.Single(w.Prefs.Rules).Value);
            Assert.Equal(applied.Id, Assert.Single(w.Engine.History.List()).Id);

            w.ToggleFavorite("music");
            var reopened = Open();
            Assert.Null(reopened.RecoveryMessage);
            Assert.Equal(1, reopened.Prefs.WorkspaceLayout);
            Assert.Equal(["photos", "music"], reopened.Prefs.Favorites);
            Assert.Equal(applied.Id, Assert.Single(reopened.Engine.History.List()).Id);
            reopened.Engine.Undo(applied.Id);
            return true;
            }
            finally { targetDir.Delete(true); }
        });
    }

    [Fact]
    public void EarlierLibrariesOpenInAtelierWithoutMigration()
    {
        var old = System.Text.Json.JsonSerializer.Deserialize<Preferences>("""{"Theme":1,"SuperDock":true}""")!;
        Assert.Equal(1, old.WorkspaceLayout);
        Assert.True(old.SuperDock);
        Assert.True(old.SmartDock);
    }

    [Theory]
    [InlineData(-1, 1)]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    [InlineData(3, 3)]
    [InlineData(4, 1)]
    public void WorkspaceRoundTripPreservesUserContent(int layout, int expected)
    {
        var w = Seed();
        w.Prefs.WorkspaceLayout = layout;
        w.Prefs.SmartDock = false;
        w.Save();
        var copy = Open();
        Assert.Null(copy.RecoveryMessage);
        Assert.Equal(expected, copy.Prefs.WorkspaceLayout);
        Assert.False(copy.Prefs.SmartDock);
        Assert.Equal("photos", Assert.Single(copy.Prefs.Favorites));
        Assert.Single(copy.Prefs.Presets);
        Assert.Equal(2, copy.Prefs.Rules.Count);
        Assert.Equal(UiLanguage.SimplifiedChinese, copy.Prefs.Language);
    }

    [Theory]
    [InlineData(-1, "Monochrome")]
    [InlineData(0, "Monochrome")]
    [InlineData(1, "Blue")]
    [InlineData(2, "Emerald")]
    [InlineData(3, "Amber")]
    [InlineData(4, "Coral")]
    [InlineData(5, "Violet")]
    [InlineData(6, "Red")]
    [InlineData(999, "Monochrome")]
    public void AccentIdsRemainCompatibleAndUnknownValuesKeepTheLibrary(int saved, string name)
    {
        var w = Seed();
        w.Prefs.Accent = saved;
        w.Save();
        var copy = Open();
        Assert.Null(copy.RecoveryMessage);
        Assert.Equal(name, Appearance.Accents[copy.Prefs.Accent].English);
        Assert.Equal("photos", Assert.Single(copy.Prefs.Favorites));
        Assert.Single(copy.Prefs.Presets);
    }

    [Fact]
    public void ConflictingWriterLeavesLanguageFavoritesPresetsAndRuleOrderIntact()
    {
        var w = Seed();
        var p = w.Prefs;
        var first = p.Rules[0];
        var second = p.Rules[1];
        var other = Open();
        Assert.Null(other.RecoveryMessage);
        other.ToggleFavorite("travel");

        Assert.Throws<IOException>(() => w.ToggleFavorite("photos"));
        Assert.Throws<IOException>(() => w.ToggleFavorite("music"));
        Assert.Throws<IOException>(() => w.Change(p.Presets, p.Presets[0], remove: true));
        Assert.Throws<IOException>(() => w.MoveRuleUp(1));
        Assert.Throws<IOException>(() => w.RemoveAt(p.Rules, 0));
        Assert.Throws<IOException>(() => w.Change(p.Rules, first));
        Assert.Throws<IOException>(() => w.SelectLanguage(UiLanguage.Spanish));

        Assert.Equal(UiLanguage.SimplifiedChinese, w.Language);
        Assert.Equal("photos", Assert.Single(p.Favorites));
        Assert.Same(Catalog.All[0], Assert.Single(p.Presets));
        Assert.Equal(new[] { first, second }, p.Rules);
        Assert.Equal(new[] { "photos", "travel" }, Open().Prefs.Favorites);
    }

    [Fact]
    public void SuccessfulEditsSurviveReopeningWithChineseSelected()
    {
        var w = Seed();
        w.MoveRuleUp(1);
        w.RemoveAt(w.Prefs.Rules, 1);
        w.Change(w.Prefs.Presets, w.Prefs.Presets[0], remove: true);
        Assert.False(w.ToggleFavorite("photos"));
        Assert.True(w.ToggleFavorite("music"));

        var reopened = Open();
        Assert.Null(reopened.RecoveryMessage);
        Assert.Equal(UiLanguage.SimplifiedChinese, reopened.Language);
        Assert.Equal("music", Assert.Single(reopened.Prefs.Favorites));
        Assert.Equal("music", Assert.Single(reopened.Prefs.Rules).Value);
        Assert.Empty(reopened.Prefs.Presets);
    }

    [Fact]
    public void Version13LibraryRoundTripsEveryPreferenceField()
    {
        EngineTests.Sta(() =>
        {
            var w = Open();
            var p = w.Prefs;
            var personal = Catalog.All[1] with { Name = "Mia", English = "Mia", Collection = "Personal", Image = Painter.Png(Painter.Draw(Catalog.All[1], 128)) };
            p.Theme = 2;
            p.Accent = 6;
            p.MotionMode = 2;
            p.English = true;
            p.SimplifiedChinese = false;
            p.List = true;
            p.StartAtHome = true;
            p.Welcomed = true;
            p.StudioFloating = true;
            p.HoverSidebar = true;
            p.WorkspaceLayout = 1;
            p.SmartDock = true;
            p.SuperDock = true;
            p.LiveChroma = false;
            p.Favorites = ["id:Garden"];
            p.Palettes = [new Palette("Costa", ["#112233", "#445566"]).Validate()];
            p.Personal = [personal];
            p.Presets = [Catalog.All[0]];
            p.Rules = [new Rule(MatchKind.Name, "Fotos", Catalog.All[2]).Validate()];
            p.AutoUpdates = false;
            w.Save();
            var copy = Open();
            Assert.Null(copy.RecoveryMessage);
            var c = copy.Prefs;
            Assert.Equal(2, c.Theme);
            Assert.Equal(6, c.Accent);
            Assert.Equal(2, c.MotionMode);
            Assert.True(c.English && !c.SimplifiedChinese);
            Assert.True(c.List && c.StartAtHome && c.Welcomed && c.StudioFloating && c.HoverSidebar);
            Assert.Equal(1, c.WorkspaceLayout);
            Assert.True(c.SmartDock && c.SuperDock);
            Assert.False(c.LiveChroma);
            Assert.Equal("id:Garden", Assert.Single(c.Favorites));
            Assert.Equal("Costa", Assert.Single(c.Palettes).Name);
            Assert.NotNull(Assert.Single(c.Personal).Image);
            Assert.Single(c.Presets);
            Assert.Equal("Fotos", Assert.Single(c.Rules).Value);
            Assert.False(c.AutoUpdates);
            return true;
        });
    }

    [Fact]
    public void NewerSettingsAndAnEarlierCopySurviveSaving()
    {
        var journal = new Journal(Path.Combine(root.FullName, "newer"));
        var file = Path.Combine(journal.Root, "library.json");
        var original = """{"SavedBy":"9.9.9","FutureOption":{"a":1},"Presets":[{"Name":"P","English":"P","FutureLayer":[7]}],"DesignUpdateSeen":true}""";
        File.WriteAllText(file, original);
        var vm = new Workspace(journal);
        Assert.Null(vm.RecoveryMessage);
        vm.ToggleFavorite("star");
        using var saved = System.Text.Json.JsonDocument.Parse(File.ReadAllBytes(file));
        Assert.Equal(1, saved.RootElement.GetProperty("FutureOption").GetProperty("a").GetInt32());
        Assert.Equal(7, saved.RootElement.GetProperty("Presets")[0].GetProperty("FutureLayer")[0].GetInt32());
        Assert.Equal(original, File.ReadAllText(Path.Combine(journal.Root, "library.9.9.9.bak")));
        vm.ToggleFavorite("heart");
        Assert.Equal(original, File.ReadAllText(Path.Combine(journal.Root, "library.9.9.9.bak")));
    }

    [Fact]
    public void BackupLibraryIsMergedOnceWithoutReplacingAnything()
    {
        var first = new Workspace(new Journal(Path.Combine(root.FullName, "one")));
        first.Change(first.Prefs.Presets, new Design { Name = "Uno", English = "Uno" });
        first.Prefs.Presets.Add(new Design { Name = "Malo", English = "Malo", Color = "red" });
        first.Prefs.Theme = 3;
        var backup = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(first.Prefs);
        var second = new Workspace(new Journal(Path.Combine(root.FullName, "two")));
        second.Change(second.Prefs.Presets, new Design { Name = "Dos", English = "Dos" });
        int theme = second.Prefs.Theme;
        Assert.Equal(1, second.Merge(backup));
        Assert.Equal(0, second.Merge(backup));
        Assert.Equal(["Dos", "Uno"], new Workspace(new Journal(Path.Combine(root.FullName, "two"))).Prefs.Presets.Select(p => p.Name));
        Assert.Equal(theme, second.Prefs.Theme);
    }

    [Fact]
    public void LibraryWithRetiredPointerAndWorldPreferencesOpensCleanly()
    {
        var journal = new Journal(Path.Combine(root.FullName, "retired"));
        var file = Path.Combine(journal.Root, "library.json");
        File.WriteAllText(file, """
            {
              "Theme": 2,
              "Accent": 4,
              "DesignUpdateSeen": true,
              "Favorites": ["id:Photos"],
              "Presets": [{"Name":"Mío","English":"Mine"}],
              "Pointers": {"Matter": 1, "Color": "#4488FF", "End": "#112244"},
              "PointerGuests": {"Arrow": "AQID"},
              "Worlds": [{"Name": "Sol", "Accent": "#FFAA00"}]
            }
            """);
        var vm = new Workspace(journal);
        Assert.Null(vm.RecoveryMessage);
        Assert.Equal(2, vm.Prefs.Theme);
        Assert.Equal(4, vm.Prefs.Accent);
        Assert.Equal("id:Photos", Assert.Single(vm.Prefs.Favorites));
        Assert.Equal("Mío", Assert.Single(vm.Prefs.Presets).Name);
        vm.ToggleFavorite("id:Music");
        var reopened = new Workspace(journal);
        Assert.Null(reopened.RecoveryMessage);
        Assert.Equal(["id:Photos", "id:Music"], reopened.Prefs.Favorites);
    }

    [Fact]
    public void BackupWithABrokenRuleStillBringsTheRest()
    {
        var w = Open();
        var backup = System.Text.Encoding.UTF8.GetBytes("""
            {"Presets":[{"Name":"Uno","English":"Uno"}],
             "Rules":[{"Kind":0,"Value":"rota","Style":null},{"Kind":0,"Value":"Fotos","Style":{"Name":"P","English":"P"}}],
             "Favorites":["photos"]}
            """);
        Assert.Equal(3, w.Merge(backup));
        var copy = Open();
        Assert.Null(copy.RecoveryMessage);
        Assert.Equal("Uno", Assert.Single(copy.Prefs.Presets).Name);
        Assert.Equal("Fotos", Assert.Single(copy.Prefs.Rules).Value);
        Assert.Equal("photos", Assert.Single(copy.Prefs.Favorites));
    }

    [Fact]
    public void UndoSkipsAGestureThatCameBackToWhereItBegan()
    {
        var w = Open();
        var first = w.Current;
        var second = first with { Shadow = .11 };
        w.Edit(second);
        // One drag that goes away and returns: a single step, and nothing to take back.
        w.Edit(second with { Shadow = .9 });
        w.Edit(second with { Shadow = .11 }, false);
        w.Step(false);
        Assert.Equal(first, w.Current);
        Assert.False(w.CanUndo);
        w.Step(true);
        Assert.Equal(second, w.Current);
        Assert.False(w.CanRedo);
    }

    [Fact]
    public void UndoWithNothingToTakeBackSaysSo()
    {
        var w = Open();
        var first = w.Current;
        w.Edit(first with { Shadow = .9 });
        w.Edit(first with { Shadow = first.Shadow }, false);
        int told = 0;
        w.PropertyChanged += (_, _) => told++;
        w.Step(false);
        Assert.Equal(first, w.Current);
        Assert.False(w.CanUndo || w.CanRedo);
        Assert.Equal(1, told);
    }

    [Fact]
    public void AKeyHeldDownIsOneStepAndKeepsTheEarlierOnes()
    {
        var w = Open();
        var first = w.Current;
        var gesture = new EditGesture();
        void Turn(int i) { w.Edit(w.Current with { Angle = i }, !gesture.Continues); gesture.Record(); }
        w.Edit(first with { Shadow = .11 });
        gesture.Press(false);
        for (int i = 1; i <= 200; i++) { if (i > 1) gesture.Press(true); Turn(i); }
        gesture.Release();
        gesture.Press(false); Turn(300); gesture.Release();
        w.Step(false);
        Assert.Equal(200, w.Current.Angle);
        w.Step(false);
        Assert.Equal(first with { Shadow = .11 }, w.Current);
        w.Step(false);
        Assert.Equal(first, w.Current);
    }

    [Fact]
    public void AKeyPressedDuringADragDoesNotCutIt()
    {
        var gesture = new EditGesture();
        gesture.Drag(true);
        Assert.False(gesture.Continues);
        gesture.Record();
        gesture.Press(false); gesture.Release();
        Assert.True(gesture.Continues);
        gesture.Drag(false);
        Assert.False(gesture.Continues);
    }

    // A real picture made heavier: opening decodes it, and what follows the end of a PNG is not read.
    private static byte[] Heavy(int length)
    {
        var png = Painter.Png(Painter.Draw(Catalog.All[0], 32));
        Array.Resize(ref png, length);
        return png;
    }

    private static Design Picture(string name, byte[] image) => new() { Name = name, English = name, Image = image };

    private static string Sha(string file)
    {
        using var stream = File.OpenRead(file);
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(stream));
    }

    [Fact]
    public void ALibraryOver32MiBIsSavedReopenedAndRestoredFromABackup()
    {
        var journal = new Journal(Path.Combine(root.FullName, "one"));
        var vm = new Workspace(journal);
        var image = Heavy(3_000_000);
        for (int i = 0; i < 12; i++) vm.Prefs.Presets.Add(Picture("P" + i, image));
        vm.Save();
        Assert.InRange(new FileInfo(Path.Combine(journal.Root, "library.json")).Length, 32 * 1024 * 1024 + 1, Journal.LibraryLimit);

        var reopened = new Workspace(journal);
        Assert.Null(reopened.RecoveryMessage);
        Assert.Equal(12, reopened.Prefs.Presets.Count);

        using var backup = new MemoryStream();
        journal.Export(backup);
        var other = new Journal(Path.Combine(root.FullName, "two"));
        backup.Position = 0;
        var library = other.Import(backup).Library;
        Assert.Equal(12, new Workspace(other).Merge(library!));
        var restored = new Workspace(other);
        Assert.Null(restored.RecoveryMessage);
        Assert.Equal(12, restored.Prefs.Presets.Count);
    }

    [Fact]
    public void ASaveThatDoesNotFitSaysSoAndLeavesTheFileAsItWas()
    {
        var vm = Open();
        var image = Heavy(3_000_000);
        for (int i = 0; i < 33; i++) vm.Prefs.Presets.Add(Picture("P" + i, image));
        vm.Save();
        var file = Path.Combine(root.FullName, "library.json");
        var before = Sha(file);

        var error = Assert.Throws<InvalidDataException>(() => vm.Change(vm.Prefs.Presets, Picture("One more", image), limit: 256));

        Assert.Equal(before, Sha(file));
        Assert.Equal(33, vm.Prefs.Presets.Count);
        foreach (var language in Enum.GetValues<UiLanguage>())
            Assert.Equal(language.Error(Journal.LibraryTooLarge), language.Friendly(error));
        Assert.Contains("128 MiB", UiLanguage.English.Friendly(error));
        Assert.Null(Open().RecoveryMessage);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AReadOnlyLibraryGivesItsOwnReasonAndIsNeverWritten(bool tooLarge)
    {
        var file = Path.Combine(root.FullName, "library.json");
        using (var stream = File.Create(file))
        {
            stream.Write("not a library"u8);
            if (tooLarge) stream.SetLength(Journal.LibraryLimit + 1);
        }
        var before = Sha(file);
        string key = tooLarge ? "Library too large. Read only." : "Library damaged or locked. Read only. History is still available.";

        var vm = Open();
        Assert.Equal(vm.Language.Error(key), vm.RecoveryMessage);
        var error = Assert.Throws<IOException>(() => vm.ToggleFavorite("photos"));
        foreach (var language in Enum.GetValues<UiLanguage>())
        {
            Assert.Equal(language.Error(key), language.Friendly(error));
            Assert.NotEqual(language.Friendly(new IOException("folder")), language.Friendly(error));
        }
        Assert.NotEqual(UiLanguage.English.Error("Library too large. Read only."), UiLanguage.English.Error("Library damaged or locked. Read only. History is still available."));
        Assert.Equal(before, Sha(file));
        Assert.Empty(Directory.GetFiles(root.FullName, "*.bak"));
    }

    [Fact]
    public void ABackupWhoseLibraryDoesNotFitSaysSo()
    {
        using var backup = new MemoryStream();
        using (var zip = new System.IO.Compression.ZipArchive(backup, System.IO.Compression.ZipArchiveMode.Create, true))
        using (var entry = zip.CreateEntry("library.json", System.IO.Compression.CompressionLevel.Fastest).Open())
        {
            var block = new byte[1024 * 1024];
            for (int i = 0; i <= Journal.LibraryLimit / block.Length; i++) entry.Write(block);
        }
        backup.Position = 0;
        var error = Assert.Throws<InvalidDataException>(() => new Journal(root.FullName).Import(backup));
        Assert.Equal(Journal.LibraryTooLarge, error.Message);
    }
}
