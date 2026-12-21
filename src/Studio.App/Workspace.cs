using System.IO;
using System.Text.Json;
using System.ComponentModel;
using Studio.Art;
using Studio.Core;

namespace Studio.App;

internal class Preferences
{
    public int Theme { get; set; }
    public int Accent { get; set; }
    public int MotionMode { get; set; }
    public bool English { get; set; } = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != "es";
    // Older libraries only have English. Keep that flag as the fallback for older app versions.
    public bool SimplifiedChinese { get; set; }
    internal UiLanguage Language
    {
        get => SimplifiedChinese ? UiLanguage.SimplifiedChinese : English ? UiLanguage.English : UiLanguage.Spanish;
        set { SimplifiedChinese = value == UiLanguage.SimplifiedChinese; English = value != UiLanguage.Spanish; }
    }
    internal static Preferences CreateDefault() => new()
    {
        Language = Localization.DefaultFor(System.Globalization.CultureInfo.CurrentUICulture),
        WorkspaceLayout = 1, StartAtHome = true, StudioFloating = true, HoverSidebar = false,
        Theme = 1, Accent = 6, DesignUpdateSeen = true
    };
    public bool DesignUpdateSeen { get; set; }
    public bool List { get; set; }
    public bool StartAtHome { get; set; }
    public bool Welcomed { get; set; }
    public bool StudioFloating { get; set; }
    public bool HoverSidebar { get; set; } = true;
    // A missing layout keeps older libraries on their original interface.
    public int WorkspaceLayout { get; set; }
    public bool SmartDock { get; set; } = true;
    public bool SuperDock { get; set; }
    public bool LiveChroma { get; set; } = true;
    public List<string> Favorites { get; set; } = [];
    public List<Palette> Palettes { get; set; } = [];
    public List<Design> Personal { get; set; } = [];
    public List<Design> Presets { get; set; } = [];
    public List<Rule> Rules { get; set; } = [];
    public bool AutoUpdates { get; set; } = true;
}

// Design objects are immutable snapshots. Undo never touches a real folder.
internal sealed class Workspace : INotifyPropertyChanged
{
    public Engine Engine { get; }
    public Preferences Prefs { get; }
    public string? RecoveryMessage { get; }
    public Design Current { get; private set; } = Catalog.All[0];
    public List<string> Folders { get; } = [];
    public Dictionary<string, Design> Assigned { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> Checked { get; } = new(StringComparer.OrdinalIgnoreCase);
    public bool Recursive;
    public UiLanguage Language => Prefs.Language;
    public string Tr(string es, string en) => Language.Tr(es, en);
    public void SelectLanguage(UiLanguage language)
    {
        var previous = Prefs.Language;
        Prefs.Language = language;
        try { Save(); }
        catch { Prefs.Language = previous; throw; }
    }

    private readonly Stack<Design> undo = new(), redo = new();
    private readonly string file;
    private byte[]? revision;
    private byte[]? LastRevision()
    {
        if (!File.Exists(file)) return null;
        if (File.GetAttributes(file).HasFlag(FileAttributes.ReparsePoint)) throw new IOException("Library link");
        using var s = File.OpenRead(file);
        if (s.Length > 32 * 1024 * 1024) throw new InvalidDataException("32 MiB");
        return System.Security.Cryptography.SHA256.HashData(s);
    }
    public event PropertyChangedEventHandler? PropertyChanged;
    public bool CanUndo => undo.Count != 0;
    public bool CanRedo => redo.Count != 0;

    public Workspace(Journal journal)
    {
        Engine = new Engine(journal);
        file = Path.Combine(journal.Root, "library.json");
        try
        {
            revision = LastRevision();
            Prefs = revision != null ? Read<Preferences>(file) : Preferences.CreateDefault();
            if (Prefs.WorkspaceLayout is < 0 or > 3) Prefs.WorkspaceLayout = 0;
            Prefs.Accent = Appearance.NormalizeAccent(Prefs.Accent);
            if (Prefs.Rules == null || Prefs.Presets == null || Prefs.Favorites == null || Prefs.Theme is < 0 or > 5 ||
                Prefs.MotionMode is < 0 or > 2 || Prefs.Rules.Count > 100 || Prefs.Presets.Count > 256) throw new InvalidDataException("Preferences");
            if (Prefs.Palettes is not { Count: <= 128 } || Prefs.Personal is not { Count: <= 128 })
                throw new InvalidDataException("Library limits");
            foreach (var p in Prefs.Palettes) p.Validate();
            foreach (var d in Prefs.Personal) if (d.Validate().Image == null) throw new InvalidDataException("Personal image");
            foreach (var d in Prefs.Presets) d.Validate();
            foreach (var r in Prefs.Rules) r.Validate();
            if (Prefs.WorkspaceLayout != 0) Current = Catalog.All.FirstOrDefault(d => d.Collection == "Tactile") ?? Current;
        }
        catch (Exception ex)
        {
            journal.Log(ex);
            Prefs = Preferences.CreateDefault();
            RecoveryMessage = Tr("Biblioteca dañada o bloqueada. Solo lectura. El historial sigue disponible.",
                "Library damaged or locked. Read only. History is still available.");
        }
    }

    internal bool OfferDesignUpdate => RecoveryMessage == null && !Prefs.DesignUpdateSeen;

    internal void CompleteDesignUpdate(bool useAtelier)
    {
        if (!OfferDesignUpdate) return;
        var old = (Prefs.WorkspaceLayout, Prefs.StartAtHome, Prefs.StudioFloating, Prefs.HoverSidebar);
        if (useAtelier)
        {
            Prefs.WorkspaceLayout = 1;
            Prefs.StartAtHome = Prefs.StudioFloating = true;
            Prefs.HoverSidebar = false;
        }
        Prefs.DesignUpdateSeen = true;
        try { Save(); }
        catch
        {
            (Prefs.WorkspaceLayout, Prefs.StartAtHome, Prefs.StudioFloating, Prefs.HoverSidebar) = old;
            Prefs.DesignUpdateSeen = false;
            throw;
        }
    }

    public static T Read<T>(string file)
    {
        using var s = File.OpenRead(file);
        if (s.Length > 32 * 1024 * 1024) throw new InvalidDataException("32 MiB");
        return JsonSerializer.Deserialize<T>(s) ?? throw new InvalidDataException();
    }
    public void Save()
    {
        if (RecoveryMessage != null) throw new IOException(RecoveryMessage);
        var data = JsonSerializer.SerializeToUtf8Bytes(Prefs);
        if (data.Length > 32 * 1024 * 1024) throw new InvalidDataException("32 MiB");
        using var gate = new FileStream(Path.Combine(Engine.History.Root, ".library-writer"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        if (!LastRevision().AsSpan().SequenceEqual(revision)) throw new IOException(Tr("La biblioteca cambió. Vuelve a abrir la aplicación.", "Library changed. Reopen the app."));
        Journal.Atomic(file, data, revision != null);
        revision = System.Security.Cryptography.SHA256.HashData(data);
    }
    public bool ToggleFavorite(string key)
    {
        bool remove = Prefs.Favorites.Contains(key);
        Change(Prefs.Favorites, key, remove, int.MaxValue);
        return !remove;
    }

    public void MoveRuleUp(int index)
    {
        var rules = Prefs.Rules;
        if (index < 1 || index >= rules.Count) throw new ArgumentOutOfRangeException(nameof(index));
        void Swap() => (rules[index - 1], rules[index]) = (rules[index], rules[index - 1]);
        Swap();
        try { Save(); }
        catch { Swap(); throw; }
    }

    public void RemoveAt<T>(List<T> list, int index)
    {
        var removed = list[index];
        list.RemoveAt(index);
        try { Save(); }
        catch { list.Insert(index, removed); throw; }
    }

    public void Change<T>(List<T> list, T item, bool remove = false, int limit = 128)
    {
        if (remove) { RemoveAt(list, list.IndexOf(item)); return; }
        if (list.Count >= limit) throw new InvalidDataException($"Max. {limit}");
        list.Add(item);
        try { Save(); }
        catch { list.RemoveAt(list.Count - 1); throw; }
    }

    public void Edit(Design design, bool remember = true)
    {
        if (design == Current) return;
        if (remember)
        {
            if (undo.Count >= 75)
            {
                var history = undo.Take(50).Reverse().ToArray(); undo.Clear();
                foreach (var d in history) undo.Push(d);
            }
            undo.Push(Current);
            redo.Clear();
        }
        Current = design;
        PropertyChanged?.Invoke(this, new(nameof(Current)));
    }
    public void Step(bool forward)
    {
        var src = forward ? redo : undo;
        if (!src.TryPop(out var d)) return;
        (forward ? undo : redo).Push(Current);
        Edit(d, false);
    }
}
