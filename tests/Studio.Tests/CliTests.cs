using Studio.Art;
using Studio.Cli;
using Studio.Core;
using Studio.Updates;
using System.IO;
using System.Text.Json;
using Xunit;

namespace Studio.Core.Tests;

[Collection("Shell")]
public sealed class CliTests : IDisposable
{
    readonly string root = Directory.CreateTempSubdirectory("Cromaleta-cli-test-").FullName;
    readonly string journal;

    public CliTests()
    {
        journal = Path.Combine(root, "journal");
        Program.JournalRoot = () => journal;
    }

    public void Dispose()
    {
        Program.JournalRoot = null;
        if (Path.GetFullPath(root).StartsWith(Path.Combine(Path.GetTempPath(), "Cromaleta-cli-test-"), StringComparison.OrdinalIgnoreCase))
            try { Directory.Delete(root, true); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    (int Exit, string Output, string Error) Run(params string[] args)
    {
        var output = new StringWriter();
        var error = new StringWriter();
        var oldOut = Console.Out;
        var oldError = Console.Error;
        Console.SetOut(output);
        Console.SetError(error);
        try { return (Program.Run(args), output.ToString(), error.ToString()); }
        finally { Console.SetOut(oldOut); Console.SetError(oldError); }
    }

    [Theory]
    [InlineData()]
    [InlineData("-h")]
    [InlineData("help")]
    [InlineData("--help")]
    [InlineData("/?")]
    public void HelpVariantsPrintUsage(params string[] args)
    {
        var (exit, output, _) = Run(args);
        Assert.Equal(0, exit);
        Assert.Contains("cromactl", output);
        Assert.Contains("--json", output);
    }

    [Fact]
    public void VersionPrintsTheActiveVersion()
    {
        var (exit, output, _) = Run("--version");
        Assert.Equal(0, exit);
        Assert.Equal(UpdateChecker.CurrentVersion, output.Trim());
    }

    [Fact]
    public void UnknownCommandIsAUsageError()
    {
        var (exit, _, error) = Run("frobnicate");
        Assert.Equal(1, exit);
        Assert.Contains("Unknown command 'frobnicate'", error);
    }

    [Fact]
    public void UnknownOptionIsAUsageError()
    {
        var (exit, _, error) = Run("plan", "--wat");
        Assert.Equal(1, exit);
        Assert.Contains("Unknown option --wat", error);
        Assert.Contains("--help", error);
    }

    [Fact]
    public void DryRunAndYesConflict()
    {
        var (exit, _, error) = Run("apply", "camera", root, "--dry-run", "--yes");
        Assert.Equal(1, exit);
        Assert.Contains("cannot be combined", error);
    }

    [Fact]
    public void ListJsonIsStable()
    {
        var (exit, output, _) = Run("list", "--json");
        Assert.Equal(0, exit);
        var items = JsonSerializer.Deserialize<JsonElement[]>(output)!;
        Assert.Equal(Catalog.All.Count, items.Length);
        Assert.Equal(Catalog.All[0].Symbol, items[0].GetProperty("symbol").GetString());
        foreach (var item in items)
        {
            Assert.NotNull(item.GetProperty("symbol").GetString());
            Assert.NotNull(item.GetProperty("name").GetString());
            Assert.NotNull(item.GetProperty("english").GetString());
        }
    }

    [Fact]
    public void SymbolsJsonIsSortedAndComplete()
    {
        var (exit, output, _) = Run("symbols", "--json");
        Assert.Equal(0, exit);
        var items = JsonSerializer.Deserialize<JsonElement[]>(output)!;
        Assert.Equal(Catalog.Names.Count, items.Length);
        var ids = items.Select(i => i.GetProperty("id").GetString()!).ToArray();
        Assert.Equal(ids.Order(StringComparer.Ordinal), ids);
    }

    [Fact]
    public void PlanJsonReportsMissingFolders()
    {
        var folder = Directory.CreateDirectory(Path.Combine(root, "Palette")).FullName;
        var missing = Path.Combine(root, "does-not-exist");
        var (exit, output, _) = Run("plan", folder, missing, "--json");
        Assert.Equal(2, exit);
        var items = JsonSerializer.Deserialize<JsonElement[]>(output)!;
        Assert.Equal(2, items.Length);
        Assert.Equal("ok", items[0].GetProperty("status").GetString());
        Assert.Equal("error", items[1].GetProperty("status").GetString());
        Assert.NotEqual(JsonValueKind.Null, items[1].GetProperty("error").ValueKind);
    }

    [Fact]
    public void ApplyDryRunLeavesTheFolderUntouched()
    {
        var folder = Directory.CreateDirectory(Path.Combine(root, "Dry run")).FullName;
        var (exit, output, _) = Run("apply", "camera", folder, "--dry-run");
        Assert.Equal(0, exit);
        Assert.Contains("Dry run", output);
        Assert.False(File.Exists(Path.Combine(folder, "desktop.ini")));
    }

    [Fact]
    public void ApplyPrintsOneDocumentAndAsksBeforeReplacingInternetSettings() => EngineTests.Sta(() =>
    {
        var folder = Directory.CreateDirectory(Path.Combine(root, "Web")).FullName;
        var ini = Path.Combine(folder, "desktop.ini");
        File.WriteAllText(ini, "[ViewState]\r\nMode=4\r\n");
        File.WriteAllText(ini + ":Zone.Identifier", "[ZoneTransfer]\r\nZoneId=3\r\n");
        var (planned, plan, _) = Run("apply", "camera", folder, "--json");
        Assert.Equal(0, planned);
        Assert.Equal("web", JsonDocument.Parse(plan).RootElement[0].GetProperty("status").GetString());
        var (refused, output, _) = Run("apply", "camera", folder, "--yes", "--json");
        Assert.Equal(2, refused);
        Assert.Equal(JsonValueKind.Null, JsonDocument.Parse(output).RootElement[0].GetProperty("id").ValueKind);
        var (applied, result, _) = Run("apply", "camera", folder, "--yes", "--json", "--replace-untrusted");
        Assert.Equal(0, applied);
        Assert.Equal(JsonValueKind.String, JsonDocument.Parse(result).RootElement[0].GetProperty("id").ValueKind);
        Assert.False(File.Exists(ini + ":Zone.Identifier"));
        return true;
    });

    [Fact]
    public void UndoWithoutYesPreviewsAndThenRestores()
    {
        var folder = Directory.CreateDirectory(Path.Combine(root, "Undo 雪")).FullName;
        var engine = new Engine(new Journal(journal));
        var icon = EngineTests.Sta(() => Painter.Ico(Catalog.All[0]));
        var entry = engine.Apply(new Job(folder, "A", icon));

        var (exit, output, _) = Run("undo", entry.Id.ToString());
        Assert.Equal(0, exit);
        Assert.Contains(entry.Id.ToString(), output);
        Assert.Contains("--yes", output);
        Assert.True(File.Exists(Path.Combine(folder, "desktop.ini")));

        var (done, _, error) = Run("undo", entry.Id.ToString(), "--yes");
        Assert.Equal(0, done);
        Assert.Equal("", error);
        Assert.False(File.Exists(Path.Combine(folder, "desktop.ini")));
        Assert.Empty(Directory.GetFiles(folder));
    }

    [Fact]
    public void APreviewWithAWrongIdIsAnErrorToo()
    {
        var folder = Directory.CreateDirectory(Path.Combine(root, "Wrong id")).FullName;
        foreach (var mode in new[] { "--dry-run", "--json", "--yes" })
            Assert.Throws<ArgumentException>(() => Run("apply", "no-such-symbol", folder, mode));
        Assert.Empty(Directory.GetFiles(folder));
    }

    [Fact]
    public void AnUndoThatFailsIsAFailedOperation()
    {
        var folder = Directory.CreateDirectory(Path.Combine(root, "Undone twice")).FullName;
        var engine = new Engine(new Journal(journal));
        var entry = engine.Apply(new Job(folder, "A", EngineTests.Sta(() => Painter.Ico(Catalog.All[0]))));
        engine.Undo(entry.Id);

        var (exit, _, error) = Run("undo", entry.Id.ToString(), "--yes");

        Assert.Equal(2, exit);
        Assert.NotEqual("", error);
    }

    [Fact]
    public void UndoOfAnUnknownOperationFailsClearly()
    {
        var (exit, _, error) = Run("undo", Guid.NewGuid().ToString("N"));
        Assert.Equal(2, exit);
        Assert.Contains("was not found", error);
    }

    [Fact]
    public void HistoryJsonMatchesTheJournal()
    {
        var folder = Directory.CreateDirectory(Path.Combine(root, "logged")).FullName;
        var engine = new Engine(new Journal(journal));
        var icon = EngineTests.Sta(() => Painter.Ico(Catalog.All[0]));
        var entry = engine.Apply(new Job(folder, "A", icon));

        var (exit, output, _) = Run("history", "--json");
        try
        {
            Assert.Equal(0, exit);
            var items = JsonSerializer.Deserialize<JsonElement[]>(output)!;
            var found = items.Single(i => i.GetProperty("id").GetString() == entry.Id.ToString());
            Assert.Equal(folder, found.GetProperty("folder").GetString());
            Assert.Equal("Applied", found.GetProperty("state").GetString());
            Assert.True(DateTimeOffset.TryParse(found.GetProperty("time").GetString(), out _));
        }
        finally { engine.Undo(entry.Id); }   // restore the folder so the lab cleans up
    }

    [Fact]
    public void AnIdCanNameItsMatter()
    {
        Assert.Null(Studio.Cli.Program.Find("camera").Matter);
        Assert.Equal(Studio.Lumen.Matter.Leather, Studio.Cli.Program.Find("camera+Leather").Matter);
        foreach (var wrong in new[] { "camera+", "camera+3", "camera+velvet", "nothing+glass" })
            Assert.Throws<ArgumentException>(() => Studio.Cli.Program.Find(wrong));
    }
}
