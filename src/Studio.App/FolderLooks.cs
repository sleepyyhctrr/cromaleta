using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using Studio.Art;
using Studio.Core;

namespace Studio.App;

/// <summary>A folder that can be dressed, and what it is by itself.</summary>
internal sealed record KnownFolder(Target Target, Design Own);

/// <summary>Finds what design a folder currently wears and refuses to touch one whose icon cannot be recreated here.</summary>
internal static class FolderLooks
{
    private static readonly ConditionalWeakTable<Design, string> icons = [];

    /// <summary>Folders that somebody has just chosen. One with a design of ours is that design. One with an icon
    /// that nobody here can draw again, made by another program or another copy of Cromaleta, is left as it is.
    /// For the others the rules say what they are and, without one, they are plain.</summary>
    internal static IReadOnlyList<KnownFolder> Choose(Workspace vm, IEnumerable<string> paths)
    {
        var ours = Worn(vm);
        return [.. vm.Engine.Plan(paths, false).Where(t => t.Error == null)
            .Select(t => ours.TryGetValue(t.Folder, out var known)
                ? known
                : (Target: t, Own: t.HasIcon ? null : Rule.FirstStyle(vm.Prefs.Rules, t.Folder, 0) ?? Plain))
            .Where(f => f.Own != null)
            .Select(f => new KnownFolder(f.Target, f.Own!))];
    }

    /// <summary>The folders that wear something of ours, with their design when it is known with certainty.</summary>
    internal static Dictionary<string, (Target Target, Design? Own)> Worn(Workspace vm, CancellationToken token = default)
    {
        var entries = vm.Engine.Current(token).Where(e => !e.Cleared).ToDictionary(e => e.Id);
        return vm.Engine.PlanManaged(token)
            .Where(t => t.Error == null && t.ManagedId is { } id && entries.ContainsKey(id))
            .ToDictionary(t => t.Folder, t => (t, OwnOf(vm, entries[t.ManagedId!.Value])), StringComparer.OrdinalIgnoreCase);
    }

    private static Design Plain => Catalog.All[0] with { Shape = Shape.Soft, Positions = [new(Visible: false), new(), new(), new()] };

    // The records of before only keep the name, and a design keeps its name when it is edited. Only the same icon proves that it is the same design.
    private static Design? OwnOf(Workspace vm, Entry entry) => vm.Looks.Of(entry.IconHash)
        ?? Catalog.All.Concat(vm.Prefs.Presets).Concat(vm.Prefs.Personal)
            .Where(d => Enum.GetValues<UiLanguage>().Any(l => l.Title(d) == entry.Style))
            .FirstOrDefault(d => IconOf(d).Equals(entry.IconHash, StringComparison.OrdinalIgnoreCase));

    private static string IconOf(Design design) => icons.GetValue(design, d => Convert.ToHexString(SHA256.HashData(Painter.Ico(d))));
}
