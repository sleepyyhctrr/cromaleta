using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Media;
using Studio.App.Platform;
using Studio.Art;

namespace Studio.App;

// The tint of an icon is artwork. It may illuminate its preview, never a control.
internal static class Appearance
{
    internal sealed record Surface(string Canvas, string Panel, string Rail, string Card, string Field,
        string Line, string Text, string Muted, string Grid, string Quiet);

    // Keep the stored IDs stable. System (0) resolves to AMOLED or Light before lookup.
    public static Surface SurfaceFor(int id) => id switch
    {
        1 => new("#09090B", "#101012", "#000000", "#18181B", "#1C1C1F", "#29292D",
            "#F6F6F8", "#B4B4BD", "#303034", "#9999A3"),
        2 => new("#FFFFFF", "#FAFAFC", "#EFEFF2", "#F5F5F7", "#EFEFF2", "#DEDEE3",
            "#19191D", "#56565F", "#E1E1E6", "#656570"),
        3 => new("#FCFAF6", "#F8F5EE", "#F1ECE2", "#F2EEE6", "#EEE8DD", "#DDD5C8",
            "#241F18", "#60584C", "#DDD5C8", "#6E6254"),
        4 => new("#0B0D18", "#101322", "#05070E", "#161A2E", "#1B2037", "#282E4A",
            "#F2F4FF", "#B2BAD6", "#282E4A", "#939DBD"),
        5 => new("#0B120E", "#0F1913", "#050A07", "#15231A", "#19291F", "#253A2D",
            "#EFF8F2", "#A9C3B3", "#24382B", "#90AC9D"),
        _ => throw new ArgumentOutOfRangeException(nameof(id))
    };

    internal sealed record AccentOption(string Spanish, string English, string OnDark, string OnLight)
    {
        public string Hex(bool dark) => dark ? OnDark : OnLight;
    }

    public static readonly IReadOnlyList<AccentOption> Accents = [
        new("Monocromo", "Monochrome", "#F4F4F6", "#202024"),
        new("Azul", "Blue", "#62B1FF", "#0057BA"),
        new("Esmeralda", "Emerald", "#48DBA3", "#00684A"),
        new("Ámbar", "Amber", "#FFBB44", "#8B4900"),
        new("Coral", "Coral", "#FF7889", "#B01943"),
        new("Violeta", "Violet", "#B7A0FF", "#6334BC"),
        new("Rojo", "Red", "#FF6961", "#B9211B")
    ];
    public static int NormalizeAccent(int id) => id >= 0 && id < Accents.Count ? id : 0;

    // High contrast follows the Windows theme strictly: no decorative tint from the
    // selected theme or accent, and it never touches the saved preferences.
    public static ResourceDictionary Resources(int resolved, int accentIndex) =>
        Resources(resolved, accentIndex, IsHighContrast);

    public static ResourceDictionary Resources(int resolved, int accentIndex, bool highContrast)
    {
        if (highContrast) return HighContrastResources();
        var surface = SurfaceFor(resolved);
        bool dark = resolved is 1 or 4 or 5;
        var accent = ColorsEx.Parse(Accents[NormalizeAccent(accentIndex)].Hex(dark));
        static Brush Paint(string hex) => Painter.Solid(ColorsEx.Parse(hex));
        var fill = Painter.Solid(accent);
        var ink = dark ? Paint("#101012") : Brushes.White;
        // Opaque blends keep selected rows and segments legible even when nested.
        Brush Blend(string hex, double weight) =>
            Painter.Solid(ColorsEx.Mix(ColorsEx.Parse(hex), accent, weight));
        return new ResourceDictionary
        {
            ["IconTypeface"] = UiFonts.Icons,
            ["Canvas"] = Paint(surface.Canvas), ["Panel"] = Paint(surface.Panel),
            ["Rail"] = Paint(surface.Rail), ["Card"] = Paint(surface.Card),
            ["Field"] = Paint(surface.Field), ["Line"] = Paint(surface.Line),
            ["Text"] = Paint(surface.Text), ["Muted"] = Paint(surface.Muted),
            ["Quiet"] = Paint(surface.Quiet), ["Grid"] = Paint(surface.Grid),
            ["Accent"] = fill, ["CtaBg"] = fill, ["CtaFg"] = ink,
            ["Tint"] = Blend(surface.Canvas, dark ? .13 : .09),
            ["ActivePill"] = Blend(surface.Field, dark ? .13 : .08),
            ["Track"] = Blend(surface.Field, dark ? .15 : .13),
            ["Hover"] = Painter.Solid(dark ? Colors.White : Colors.Black, dark ? .075 : .045),
            ["Danger"] = Paint(dark ? "#FF9A9E" : "#B82944"),
            ["Good"] = Paint(dark ? "#62DFB4" : "#08694B")
        };
    }

    static ResourceDictionary HighContrastResources()
    {
        Brush window = Painter.Solid(SystemColors.WindowColor);
        Brush windowText = Painter.Solid(SystemColors.WindowTextColor);
        Brush highlight = Painter.Solid(SystemColors.HighlightColor);
        Brush highlightText = Painter.Solid(SystemColors.HighlightTextColor);
        Brush gray = Painter.Solid(SystemColors.GrayTextColor);
        Brush control = Painter.Solid(SystemColors.ControlColor);
        Brush controlText = Painter.Solid(SystemColors.ControlTextColor);
        return new ResourceDictionary
        {
            ["IconTypeface"] = UiFonts.Icons,
            ["Canvas"] = window, ["Panel"] = window, ["Rail"] = control,
            ["Card"] = window, ["Field"] = control, ["Line"] = controlText,
            ["Text"] = windowText, ["Muted"] = gray, ["Quiet"] = gray, ["Grid"] = gray,
            ["Accent"] = highlight, ["CtaBg"] = highlight, ["CtaFg"] = highlightText,
            ["Tint"] = control, ["ActivePill"] = control, ["Track"] = control,
            ["Hover"] = control,
            ["Danger"] = windowText, ["Good"] = windowText
        };
    }

    /// <summary>Lets the walkthroughs see high contrast without changing the settings of the computer.</summary>
    internal static bool? ForcedContrast { get; set; }
    internal static bool IsHighContrast => ForcedContrast ?? SystemParameters.HighContrast;
    static string highContrastApplied = ContrastColors();

    // Another contrast theme may be chosen while high contrast stays on.
    static string ContrastColors() => !SystemParameters.HighContrast ? "" : string.Join(' ', SystemColors.WindowColor, SystemColors.WindowTextColor,
        SystemColors.HighlightColor, SystemColors.HighlightTextColor, SystemColors.GrayTextColor, SystemColors.ControlColor, SystemColors.ControlTextColor);

    // Re-reads the Windows contrast state at runtime. App.Theme rebuilds the merged
    // dictionary from Appearance.Resources; returns true when the palette changed.
    public static bool SyncHighContrast()
    {
        string active = ContrastColors();
        if (active == highContrastApplied) return false;
        highContrastApplied = active;
        App.Theme(App.CurrentTheme);
        return true;
    }

    // Screen-reader live announcements (toasts and status labels).
    public static void Announce(FrameworkElement element, bool assertive = false)
    {
        AutomationProperties.SetLiveSetting(element, assertive ? AutomationLiveSetting.Assertive : AutomationLiveSetting.Polite);
        void Raise()
        {
            var peer = UIElementAutomationPeer.FromElement(element) as FrameworkElementAutomationPeer
                ?? new FrameworkElementAutomationPeer(element);
            peer.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }
        if (element.IsLoaded) { Raise(); return; }
        RoutedEventHandler? onLoaded = null;
        onLoaded = (_, _) => { element.Loaded -= onLoaded; Raise(); };
        element.Loaded += onLoaded;
    }

    public static void LightPreview(Border preview, Color color, bool enabled)
    {
        if (!enabled)
        {
            preview.Background = preview.BorderBrush = null;
            return;
        }
        var light = new RadialGradientBrush { RadiusX = .56, RadiusY = .56 };
        Color Opacity(byte a) => Color.FromArgb(a, color.R, color.G, color.B);
        light.GradientStops.Add(new GradientStop(Opacity(App.Dark ? (byte)76 : (byte)54), 0));
        light.GradientStops.Add(new GradientStop(Opacity(App.Dark ? (byte)24 : (byte)17), .56));
        light.GradientStops.Add(new GradientStop(Opacity(0), 1));
        light.Freeze();
        preview.Background = light;
        preview.BorderBrush = Painter.Solid(color, .16);
    }
}
