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
}
