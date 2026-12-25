using System.IO;
using Studio.App;
using Studio.Art;
using Xunit;

namespace Studio.Core.Tests;

public sealed class WardrobeTests : IDisposable
{
    readonly DirectoryInfo root = Directory.CreateTempSubdirectory("croma-wardrobe-");
    readonly Workspace vm;
    readonly string home;
    static readonly Sticker[] Stuck = [new("heart", "#D0304A", new(50, -30, .8, -12)), new("star", "#FFC83D", new(-52, 20, .7, 15))];

    public WardrobeTests()
    {
        vm = new Workspace(new Journal(Path.Combine(root.FullName, "data")));
        home = Directory.CreateDirectory(Path.Combine(root.FullName, "Cosas")).FullName;
        foreach (string name in new[] { "Facturas", "Fotos", "Viaje 10", "Viaje 2", "Mía", "Ajena", ".oculta", "node_modules" }) Directory.CreateDirectory(Path.Combine(home, name));
        Directory.CreateDirectory(Path.Combine(home, "Fotos", "Verano"));
        File.WriteAllText(Path.Combine(home, "Facturas", "enero.txt"), "sigue aquí");
        vm.Engine.Apply(new(In("Mía"), "Mía", vm.Looks.Icon(Mine), Symbol: Mine.Symbol));
        File.WriteAllBytes(Path.Combine(home, "Ajena", "otro.ico"), Painter.Ico(new Design { Color = "#22AA66" }));
        File.WriteAllText(Path.Combine(home, "Ajena", "desktop.ini"), "[.ShellClassInfo]\r\nIconResource=otro.ico,0\r\n");
    }

    static Design Mine => Catalog.All.First(d => d.English == "Boarding Pass") with { Stickers = Stuck, Label = "MIO" };
    string In(string name) => Path.Combine(home, name);
    string State() => string.Join("\n", Directory.EnumerateFileSystemEntries(home, "*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = 0 }).Order(StringComparer.Ordinal)
        .Select(f => $"{f}|{File.GetAttributes(f)}|{(File.Exists(f) ? Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(f))) : "")}"));

    [Fact]
    public async Task AllAreDressedTogetherAndComeBackTogether()
    {
        string before = State();
        var (pieces, more) = Wardrobe.Read(vm, home, 1, TestContext.Current.CancellationToken);
        Assert.False(more);
        // As they are seen in the Explorer, without what is hidden or made by tools.
        Assert.Equal(["Ajena", "Facturas", "Fotos", "Mía", "Viaje 2", "Viaje 10"], pieces.Select(p => p.Name));
        Assert.Equal([PieceState.Strange, PieceState.Free, PieceState.Free, PieceState.Ours, PieceState.Free, PieceState.Free], pieces.Select(p => p.State));
        var plan = Wardrobe.Propose(pieces, FolderStyle.All[0]);
        Assert.Equal(["Facturas", "Fotos", "Viaje 2", "Viaje 10"], plan.Where(f => f.Design != null).Select(f => f.Piece.Name));
        Assert.Equal(before, State());
        var (batch, done) = await Wardrobe.Put(vm, plan, null, TestContext.Current.CancellationToken);
        Assert.Equal(4, done.Count(o => o.Error == null));
        // The history says the name people see, never our identifier.
        Assert.All(vm.Engine.History.List(TestContext.Current.CancellationToken).Where(e => e.Batch == batch), e => Assert.Equal(Wardrobe.StyleName(vm.Language, "objetos"), e.Style));
        Assert.Equal(("Objetos", "Objects", "物件"), (Wardrobe.StyleName(UiLanguage.Spanish, "objetos"), Wardrobe.StyleName(UiLanguage.English, "objetos"), Wardrobe.StyleName(UiLanguage.SimplifiedChinese, "objetos")));
        Assert.All(FolderStyle.All, s => Assert.NotEqual(s.Id, Wardrobe.StyleName(UiLanguage.English, s.Id)));
        Assert.NotEqual(before, State());
        // Seen again, they are ours and are not touched unless it is asked for.
        var again = Wardrobe.Read(vm, home, 1, TestContext.Current.CancellationToken).Pieces;
        Assert.Equal(5, again.Count(p => p.State == PieceState.Ours));
        Assert.DoesNotContain(Wardrobe.Propose(again, FolderStyle.All[1]), f => f.Design != null);
        Assert.Empty(Wardrobe.TakeOff(vm, batch, TestContext.Current.CancellationToken));
        Assert.Equal(before, State());
        Assert.Equal("sigue aquí", File.ReadAllText(Path.Combine(home, "Facturas", "enero.txt")));
    }

    [Fact]
    public async Task ANewStyleKeepsWhatIsOfItsOwner()
    {
        var pieces = Wardrobe.Read(vm, home, 1, TestContext.Current.CancellationToken).Pieces;
        foreach (var style in FolderStyle.All)
        {
            var mine = Wardrobe.Propose(pieces, style, restyle: true).Single(f => f.Piece.Name == "Mía").Design!;
            Assert.Equal((Mine.Shape, Mine.Label, Mine.Symbol), (mine.Shape, mine.Label, mine.Symbol));
            Assert.Equal(Stuck, mine.Stickers);
            Assert.Null(Wardrobe.Propose(pieces, style, restyle: true).Single(f => f.Piece.Name == "Ajena").Design);
        }
        string before = State();
        var (batch, _) = await Wardrobe.Put(vm, Wardrobe.Propose(pieces, FolderStyle.All[4], restyle: true, without: new HashSet<string> { "Fotos" }), null, TestContext.Current.CancellationToken);
        Assert.False(File.Exists(Path.Combine(home, "Fotos", "desktop.ini")));
        Assert.Equal(Stuck, Wardrobe.Read(vm, home, 1, TestContext.Current.CancellationToken).Pieces.Single(p => p.Name == "Mía").Own!.Stickers);
        Assert.Empty(Wardrobe.TakeOff(vm, batch, TestContext.Current.CancellationToken));
        // Its icon is archived and written again, so its file has another date but the same content.
        Assert.Equal(before, State());
    }

    [Fact]
    public async Task WhatChangesMeanwhileIsNotTouched()
    {
        var plan = Wardrobe.Propose(Wardrobe.Read(vm, home, 2, TestContext.Current.CancellationToken).Pieces, FolderStyle.All[0]);
        Assert.Contains(plan, f => f.Piece.Name == "Verano" && f.Piece.Input.Depth == 1);
        File.WriteAllText(Path.Combine(home, "Facturas", "desktop.ini"), "[.ShellClassInfo]\r\nIconResource=suyo.ico,0\r\n");
        var (batch, done) = await Wardrobe.Put(vm, plan, null, TestContext.Current.CancellationToken);
        Assert.Equal("Facturas", Path.GetFileName(Assert.Single(done, o => o.Error != null).Folder));
        Assert.Contains("suyo.ico", File.ReadAllText(Path.Combine(home, "Facturas", "desktop.ini")));
        Assert.Empty(Wardrobe.TakeOff(vm, batch, TestContext.Current.CancellationToken));
        using var stop = new CancellationTokenSource(); stop.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Wardrobe.Put(vm, plan, null, stop.Token));
    }

    [Fact]
    public async Task WhatCameFromTheInternetIsLeftForItsOwner()
    {
        string folder = Directory.CreateDirectory(In("Bajada")).FullName, ini = Path.Combine(folder, "desktop.ini");
        File.WriteAllText(ini, "[.ShellClassInfo]\r\nInfoTip=Una nota\r\n");
        File.WriteAllText(ini + ":Zone.Identifier", "[ZoneTransfer]\r\nZoneId=3\r\n");
        var pieces = Wardrobe.Read(vm, home, 1, TestContext.Current.CancellationToken).Pieces;
        Assert.Equal(PieceState.Strange, pieces.Single(p => p.Name == "Bajada").State);
        var (batch, done) = await Wardrobe.Put(vm, Wardrobe.Propose(pieces, FolderStyle.All[0], restyle: true), null, TestContext.Current.CancellationToken);
        Assert.DoesNotContain(done, o => o.Folder == folder);
        Assert.Contains("Una nota", File.ReadAllText(ini));
        Assert.Contains("ZoneId=3", File.ReadAllText(ini + ":Zone.Identifier"));
        Assert.Empty(Wardrobe.TakeOff(vm, batch, TestContext.Current.CancellationToken));
    }

    [Fact]
    public void TheOnesAtHandGoBeforeTheOnesInside()
    {
        string many = Directory.CreateDirectory(Path.Combine(root.FullName, "Muchas")).FullName;
        for (int i = 0; i < Wardrobe.Limit + 20; i++) Directory.CreateDirectory(Path.Combine(many, "A", "dentro " + i));
        foreach (string name in new[] { "B", "C" }) Directory.CreateDirectory(Path.Combine(many, name));
        var (pieces, more) = Wardrobe.Read(vm, many, 2, TestContext.Current.CancellationToken);
        Assert.True(more);
        Assert.Equal(Wardrobe.Limit, pieces.Count);
        Assert.Equal(["A", "B", "C"], pieces.Where(p => p.Input.Depth == 0).Select(p => p.Name));
    }

    [Fact]
    public void WhatAToolBuildsInAProjectIsNotDressed()
    {
        string project = Directory.CreateDirectory(Path.Combine(root.FullName, "app")).FullName, plain = Directory.CreateDirectory(Path.Combine(root.FullName, "cajas")).FullName;
        foreach (string where in new[] { project, plain }) foreach (string name in new[] { "bin", "dist", "Fotos" }) Directory.CreateDirectory(Path.Combine(where, name));
        File.WriteAllText(Path.Combine(project, "package.json"), "{}");
        Assert.Equal(["Fotos"], Wardrobe.Read(vm, project, 1, TestContext.Current.CancellationToken).Pieces.Select(p => p.Name));
        Assert.Equal(["bin", "dist", "Fotos"], Wardrobe.Read(vm, plain, 1, TestContext.Current.CancellationToken).Pieces.Select(p => p.Name));
    }

    [Fact]
    public void AFewFilesDoNotSayWhatAFolderIs()
    {
        string all = Directory.CreateDirectory(Path.Combine(root.FullName, "Dentro")).FullName;
        void Fill(string name, params string[] files) { string at = Directory.CreateDirectory(Path.Combine(all, name)).FullName; foreach (string f in files) File.WriteAllText(Path.Combine(at, f), ""); }
        Fill("Marta", "a.dwg", "b.dwg", "c.dwg", "leeme.txt");
        Fill("Manufacturing", "a.step", "b.step");
        Fill("Lola", "a.jpg", "b.png", "leeme.txt");
        Fill("Factures", "a.pdf");
        var plan = Wardrobe.Propose(Wardrobe.Read(vm, all, 1, TestContext.Current.CancellationToken).Pieces, FolderStyle.All[1]).ToDictionary(f => f.Piece.Name);
        Assert.Equal(OutfitReason.NoClue, plan["Marta"].Reason);
        Assert.Equal(OutfitReason.NoClue, plan["Manufacturing"].Reason);
        Assert.Equal(OutfitReason.ContentType, plan["Lola"].Reason);
        Assert.Equal(OutfitReason.ContentType, plan["Factures"].Reason);
    }

    [Fact]
    public async Task WhenOneFailsTheRestStillComeBackAndItCanBeTriedAgain()
    {
        string before = State();
        var (batch, _) = await Wardrobe.Put(vm, Wardrobe.Propose(Wardrobe.Read(vm, home, 1, TestContext.Current.CancellationToken).Pieces, FolderStyle.All[0]), null, TestContext.Current.CancellationToken);
        string ini = Path.Combine(In("Fotos"), "desktop.ini");
        var (ours, flags) = (File.ReadAllBytes(ini), File.GetAttributes(ini));
        File.SetAttributes(ini, FileAttributes.Normal);
        File.WriteAllText(ini, "[.ShellClassInfo]\r\nIconResource=suyo.ico,0\r\n");
        Assert.Equal("Fotos", Path.GetFileName(Assert.Single(Wardrobe.TakeOff(vm, batch, TestContext.Current.CancellationToken)).Folder));
        Assert.False(File.Exists(Path.Combine(In("Facturas"), "desktop.ini")));
        Assert.Contains("suyo.ico", File.ReadAllText(ini));
        File.WriteAllBytes(ini, ours); File.SetAttributes(ini, flags);
        Assert.Empty(Wardrobe.TakeOff(vm, batch, TestContext.Current.CancellationToken));
        Assert.Equal(before, State());
    }

    [Fact]
    public void TheSameProposalIsTheSameDesign()
    {
        var input = new FolderInput("Fotos", "Fotos");
        Design one = Outfit.Dress(input, FolderStyle.All[1]).Design, two = Outfit.Dress(input, FolderStyle.All[1]).Design;
        Assert.Equal(one, two, SameDesign.Instance);
        Assert.Equal(SameDesign.Instance.GetHashCode(one), SameDesign.Instance.GetHashCode(two));
        Assert.NotEqual(one, Outfit.Dress(input, FolderStyle.All[1], 1).Design, SameDesign.Instance);
    }

    public void Dispose()
    {
        foreach (var entry in root.EnumerateFileSystemInfos("*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = 0 })) entry.Attributes = FileAttributes.Normal;
        root.Delete(true);
    }
}
