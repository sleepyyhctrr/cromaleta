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
    public void FreshProfileOpensAtelierWithoutMigrationDialog()
    {
        var w = Open();
        Assert.False(w.OfferDesignUpdate);
        Assert.True(w.Prefs.StartAtHome && w.Prefs.StudioFloating);
        Assert.Equal(1, w.Prefs.WorkspaceLayout);
        Assert.Equal(1, w.Prefs.Theme);
        Assert.Equal(6, w.Prefs.Accent);
        Assert.False(File.Exists(Path.Combine(root.FullName, "library.json")));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void UpgradeRespectsChoiceAndExistingContent(bool atelier)
    {
        File.WriteAllText(Path.Combine(root.FullName, "library.json"), """{"Theme":3,"Accent":2,"Welcomed":true}""");
        var w = Seed();
        Assert.True(w.OfferDesignUpdate);
        w.CompleteDesignUpdate(atelier);
        var copy = Open();
        Assert.False(copy.OfferDesignUpdate);
        copy.CompleteDesignUpdate(!atelier);
        Assert.Equal(atelier ? 1 : 0, copy.Prefs.WorkspaceLayout);
        Assert.Equal(atelier, copy.Prefs.StudioFloating);
        Assert.Equal(!atelier, copy.Prefs.HoverSidebar);
        Assert.Equal(atelier, copy.Prefs.StartAtHome);
        Assert.Equal(3, copy.Prefs.Theme);
        Assert.Equal(2, copy.Prefs.Accent);
        Assert.True(copy.Prefs.Welcomed);
        Assert.Equal("photos", Assert.Single(copy.Prefs.Favorites));
        Assert.Single(copy.Prefs.Presets);
        Assert.Equal(2, copy.Prefs.Rules.Count);
        Assert.Equal(UiLanguage.SimplifiedChinese, copy.Prefs.Language);
    }

    [Fact]
    public void UpgradeConflictsLeaveTheOriginalLayoutAndOtherWriterIntact()
    {
        File.WriteAllText(Path.Combine(root.FullName, "library.json"), "{}");
        var w = Open();
        Open().ToggleFavorite("travel");
        Assert.Throws<IOException>(() => w.CompleteDesignUpdate(true));
        Assert.True(w.OfferDesignUpdate);
        Assert.False(w.Prefs.StartAtHome || w.Prefs.StudioFloating);
        Assert.True(w.Prefs.HoverSidebar);
        Assert.Equal(0, w.Prefs.WorkspaceLayout);
        Assert.Equal("travel", Assert.Single(Open().Prefs.Favorites));
    }

    [Fact]
    public void EarlierLibrariesUseClassicWithoutMigration()
    {
        var old = System.Text.Json.JsonSerializer.Deserialize<Preferences>("""{"Theme":1,"SuperDock":true}""")!;
        Assert.Equal(0, old.WorkspaceLayout);
        Assert.True(old.SuperDock);
        Assert.True(old.SmartDock);
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    [InlineData(3, 3)]
    [InlineData(4, 0)]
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
}
