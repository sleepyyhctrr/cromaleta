using System.Text.Json;
using System.Windows.Media;
using Studio.Art;
using Studio.Lumen;
using Xunit;

namespace Studio.Core.Tests;

public sealed class RestyleTests
{
    private static byte[] TinyPng() => Painter.Png(Painter.Draw(Catalog.All[0], 16));

    [Fact]
    public void PreservesIdentityFieldsAndChangesMaterialFinishColorAndLight()
    {
        var png = TinyPng();
        var stickers = new[]
        {
            new Sticker("tabler-star", "#D946EF", new Placement(X: 18, Y: -12, Scale: 0.7, Angle: 8, Opacity: 0.9), Locked: true),
            new Sticker("tabler-heart", "#E11D48", new Placement(X: -20, Y: 14, Scale: 0.65, Angle: -10, Opacity: 1.0), Locked: false),
        };
        var stamps = new[]
        {
            new Stamp(Rear: false, Mode: ToolMode.Cut, Shape: StampShape.Circle, X: 200, Y: 110, Size: 24, Rotation: 15),
        };
        var order = new[] { Layer.Image, Layer.Symbol, Layer.Text, Layer.Badge };
        var positions = new[]
        {
            new Placement(X: 4, Y: -6, Scale: 0.85, Angle: -3, Opacity: 1, Visible: true),
            new Placement(X: 0, Y: 28, Scale: 0.9, Angle: 0, Opacity: 0.95, Visible: true),
            new Placement(X: -8, Y: 0, Scale: 0.75, Angle: 5, Opacity: 0.85, Visible: true),
            new Placement(X: 6, Y: 6, Scale: 0.8, Angle: 0, Opacity: 1, Visible: true),
        };
        var unknown = new Dictionary<string, JsonElement>
        {
            ["futureOption"] = JsonDocument.Parse("42").RootElement.Clone(),
        };

        var own = new Design
        {
            Name = "Personal",
            English = "Personal",
            Collection = "Mine",
            Shape = Shape.Briefcase,
            Matter = Matter.Satin,
            Finish = Finish.Satin,
            Texture = Texture.Smooth,
            Color = "#3B82F6",
            End = "#1D4ED8",
            Middle = "#2563EB",
            Ink = "#FFFFFF",
            GlyphStyle = GlyphStyle.Sticker,
            Symbol = "camera",
            SymbolInk = "#0F766E",
            Stickers = stickers,
            PositionLocks = 5,
            Stamps = stamps,
            Label = "2026",
            Badge = "star",
            Image = png,
            CoverArt = false,
            FullImage = false,
            Order = order,
            Positions = positions,
            Lamp = new Lamp(0.2, -0.2),
            Unknown = unknown,
        }.Validate();

        foreach (var targetStyle in FolderStyle.All)
        {
            var result = Restyle.To(own, targetStyle);
            Assert.True(result.Changed);
            Assert.False(result.KeptFullImage);

            var d = result.Design;
            Assert.Equal(d, d.Validate());

            // Changed: material, finish, texture, color, lighting.
            Assert.Equal(targetStyle.Matter, d.Matter);
            Assert.Equal(targetStyle.Finish, d.Finish);
            Assert.Equal(targetStyle.Texture, d.Texture);
            Assert.Equal(targetStyle.Lamp, d.Lamp);
            Assert.Equal(targetStyle.Light, d.Light);
            Assert.Equal(targetStyle.Shadow, d.Shadow);
            Assert.Null(d.Middle);
            Assert.NotEqual(own.Color, d.Color);

            // Preserved field by field.
            Assert.Equal(own.Shape, d.Shape);
            Assert.Equal(own.Symbol, d.Symbol);
            Assert.Equal(own.GlyphStyle, d.GlyphStyle);
            Assert.Equal(own.SymbolInk, d.SymbolInk);
            Assert.Equal(own.Stickers, d.Stickers);
            for (int i = 0; i < own.Stickers.Length; i++)
                Assert.Equal(own.Stickers[i].Ink, d.Stickers[i].Ink);
            Assert.Equal(own.PositionLocks, d.PositionLocks);
            Assert.Equal(own.Stamps, d.Stamps);
            Assert.Equal(own.Label, d.Label);
            Assert.Equal(own.Badge, d.Badge);
            Assert.Same(own.Image, d.Image);
            Assert.Equal(own.CoverArt, d.CoverArt);
            Assert.Equal(own.FullImage, d.FullImage);
            Assert.Equal(own.Order, d.Order);
            Assert.Equal(own.Positions, d.Positions);
            Assert.Same(own.Unknown, d.Unknown);
        }
    }

    [Fact]
    public void AdoptShapeOptionChangesShapeOnlyWhenAccepted()
    {
        var own = Catalog.All[0] with { Shape = Shape.Notebook };
        var style = FolderStyle.ById("archivo");

        var kept = Restyle.To(own, style, adoptShape: false);
        Assert.Equal(Shape.Notebook, kept.Design.Shape);

        var adopted = Restyle.To(own, style, adoptShape: true);
        Assert.Equal(style.Shape, adopted.Design.Shape);
        Assert.Equal(adopted.Design, adopted.Design.Validate());
    }

    [Fact]
    public void FullImageIsReturnedUnchangedAndReported()
    {
        var own = new Design
        {
            Shape = Shape.Classic,
            Color = "#3B82F6",
            End = "#1D4ED8",
            Image = TinyPng(),
            FullImage = true,
            GlyphStyle = GlyphStyle.Sticker,
            Positions = [new(Visible: false), new(), new(), new()],
        }.Validate();

        var result = Restyle.To(own, FolderStyle.ById("cuero"), adoptShape: true);
        Assert.False(result.Changed);
        Assert.True(result.KeptFullImage);
        Assert.Same(own, result.Design);
    }

    [Fact]
    public void EnsuresTextContrastOverNewColorWithoutChangingUserStickerInks()
    {
        var userStickerInk = "#B45309";
        var own = new Design
        {
            Shape = Shape.Soft,
            Color = "#111827",
            End = "#030712",
            Ink = "#F9FAFB", // White text on dark folder; will lose contrast on pale Porcelain/Archivo!
            Label = "Notas",
            GlyphStyle = GlyphStyle.Sticker,
            Symbol = "notebook",
            SymbolInk = "#1E3A8A",
            Stickers = [new Sticker("tabler-star", userStickerInk, new Placement(X: 16, Y: 10, Scale: 0.7))],
            Positions = [new(Visible: true), new(Visible: true), new(), new()],
        }.Validate();

        foreach (var style in FolderStyle.All)
        {
            var res = Restyle.To(own, style);
            var ground = ColorsEx.Mix(ColorsEx.Parse(res.Design.Color), ColorsEx.Parse(res.Design.End), 0.5);
            double contrast = Oklch.Contrast(ground, ColorsEx.Parse(res.Design.Ink));
            Assert.True(contrast >= 4.5, $"{style.Id}: text contrast was {contrast:F2}");

            // User's sticker ink and symbol sticker ink are untouched.
            Assert.Equal(userStickerInk, res.Design.Stickers[0].Ink);
            Assert.Equal(own.SymbolInk, res.Design.SymbolInk);
        }
    }

    [Fact]
    public void RestyleAllPreservesRelativeHueDistinction()
    {
        var originals = new[]
        {
            new Design { Color = "#E05A47", End = "#A63426", GlyphStyle = GlyphStyle.Sticker, SymbolInk = "#7C2D12", Positions = [new(), new(), new(), new()] },
            new Design { Color = "#3B82F6", End = "#1D4ED8", GlyphStyle = GlyphStyle.Sticker, SymbolInk = "#1E3A8A", Positions = [new(), new(), new(), new()] },
            new Design { Color = "#22C55E", End = "#15803D", GlyphStyle = GlyphStyle.Sticker, SymbolInk = "#14532D", Positions = [new(), new(), new(), new()] },
        };

        foreach (var style in FolderStyle.All)
        {
            var restyled = Restyle.All(originals, style);
            Assert.Equal(3, restyled.Count);
            Assert.NotEqual(restyled[0].Design.Color, restyled[1].Design.Color);
            Assert.NotEqual(restyled[1].Design.Color, restyled[2].Design.Color);
            Assert.NotEqual(restyled[0].Design.Color, restyled[2].Design.Color);
        }
    }
}
