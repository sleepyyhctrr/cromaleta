using System.Windows.Media;

namespace Studio.Art;

public sealed record RestyleResult(Design Design, bool Changed, bool KeptFullImage);

/// <summary>Transfers already-dressed folders into another visual style while preserving their identity, stickers, text and imagery.</summary>
public static class Restyle
{
    /// <summary>
    /// Applies <paramref name="style"/>'s material, finish, color harmony and lighting to <paramref name="own"/>.
    /// Preserves Shape (unless <paramref name="adoptShape"/> is true), Symbol, Stickers (and their exact ink colors),
    /// Stamps, Label, Badge, Image, Order, Positions and Unknown.
    /// If FullImage replaces the whole folder, returns <paramref name="own"/> unchanged with KeptFullImage = true.
    /// </summary>
    public static RestyleResult To(Design own, FolderStyle style, bool adoptShape = false)
    {
        ArgumentNullException.ThrowIfNull(own);
        ArgumentNullException.ThrowIfNull(style);

        if (own.FullImage && own.Image != null)
            return new RestyleResult(own, Changed: false, KeptFullImage: true);

        // Project the existing folder's hue into the target style's OKLCH harmony so distinct folders stay distinct.
        var currentShade = Oklch.Of(ColorsEx.Parse(own.Color));
        double targetHue = ProjectHue(currentShade, style.Hues);
        var (topHex, endHex, resolvedHue) = style.PaletteAt(targetHue);

        // Keep text (Ink) legible over the new body color without ever altering user sticker inks.
        string legibleInk = EnsureTextContrast(own.Ink, topHex, endHex, style, resolvedHue);

        Shape nextShape = adoptShape ? style.Shape : own.Shape;
        bool nextPaper = adoptShape ? (style.Paper && nextShape <= Shape.Custom) : own.Paper;

        var next = (own with
        {
            Shape = nextShape,
            Matter = style.Matter,
            Finish = style.Finish,
            Texture = style.Texture,
            Paper = nextPaper,
            Fill = Fill.Linear,
            Angle = style.GradientAngle,
            Color = topHex,
            End = endHex,
            Middle = null,
            Ink = legibleInk,
            Shadow = style.Shadow,
            Light = style.Light,
            Edge = style.Edge,
            Lamp = style.Lamp,
        }).Validate();

        return new RestyleResult(next, Changed: true, KeptFullImage: false);
    }

    public static IReadOnlyList<RestyleResult> All(IReadOnlyList<Design> designs, FolderStyle style, bool adoptShape = false)
    {
        ArgumentNullException.ThrowIfNull(designs);
        ArgumentNullException.ThrowIfNull(style);

        var results = new RestyleResult[designs.Count];
        for (int i = 0; i < designs.Count; i++)
            results[i] = To(designs[i], style, adoptShape);
        return results;
    }

    private static double ProjectHue(Oklch.Shade shade, double[] styleHues)
    {
        if (styleHues.Length == 0) return shade.H;
        if (shade.C < 0.015) return styleHues[0];

        double nearest = styleHues[0];
        double bestDist = AngularDistance(shade.H, nearest);
        for (int i = 1; i < styleHues.Length; i++)
        {
            double dist = AngularDistance(shade.H, styleHues[i]);
            if (dist < bestDist)
            {
                bestDist = dist;
                nearest = styleHues[i];
            }
        }

        // Pull 70% toward the nearest curated hue of the target style so the result belongs unmistakably to the family
        // while preserving subtle distinctions between neighboring originals.
        double signedDelta = ((nearest - shade.H) + 540) % 360 - 180;
        return ((shade.H + signedDelta * 0.70) % 360 + 360) % 360;
    }

    private static double AngularDistance(double a, double b)
    {
        double d = Math.Abs(((a - b) % 360 + 360) % 360);
        return d > 180 ? 360 - d : d;
    }

    private static string EnsureTextContrast(string currentInk, string topHex, string endHex, FolderStyle style, double hue)
    {
        var ground = ColorsEx.Mix(ColorsEx.Parse(topHex), ColorsEx.Parse(endHex), 0.5);
        var ink = ColorsEx.Parse(currentInk);
        if (Oklch.Contrast(ground, ink) >= 4.5)
            return currentInk;
        return style.TextInkFor(topHex, endHex, hue);
    }
}
