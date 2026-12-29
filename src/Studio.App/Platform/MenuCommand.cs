using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Studio.Core;
using Studio.Updates;

namespace Studio.App.Platform;

/// <summary>One click in the Explorer menu: a design for a folder or, without design, the Windows icon back.</summary>
internal sealed record MenuRequest(string? Id, string Folder);
internal enum MenuRefusal { Foreign, Internet, External, Gone, Folder, Failed }
internal sealed record MenuProblem(string Folder, MenuRefusal Reason, string? Detail = null)
{
    // Opening the app helps when there is something to review or to choose again.
    internal bool CanOpen => Reason is MenuRefusal.Foreign or MenuRefusal.Internet or MenuRefusal.External or MenuRefusal.Gone;
}

/// <summary>What the Explorer menu runs. No window and no WPF resources: it reads the icon that was drawn when
/// the menu was made and hands it to the engine. Nothing that would need a confirmation is done from here.</summary>
internal static class MenuCommand
{
    // Explorer starts one process for each selected folder. The first one works for all, in one batch.
    static readonly TimeSpan Quiet = TimeSpan.FromMilliseconds(400);
    static readonly TimeSpan Stale = TimeSpan.FromMinutes(2);
    // A request that something else holds is tried again for half a second and then left where it is.
    const int MaxTries = 20;

    internal static bool Handles(string[] args) => args.Length > 0 && args[0] is "--apply" or "--reset";

    internal static int Start(string[] args)
    {
        var language = Localization.DefaultFor(CultureInfo.CurrentUICulture);
        try
        {
            try { if (VersionStore.Local.Forward(args, false) is int status) return status; }
            catch { /* the base version can do it too */ }
            SingleInstance.MarkRunning();
            var code = Run(args, new Journal(), Ask, Open);
            VersionStore.ConfirmStartup();
            return code;
        }
        catch (Exception ex)
        {
            Ask(language.Friendly(ex), false);
            return 1;
        }
    }

    /// <summary>Only what the menu writes: a known kind of request, an identifier of ours and an absolute folder that exists.</summary>
    internal static MenuRequest? Parse(string[] args)
    {
        var (id, folder) = args switch
        {
            ["--apply", var design, var path] when MenuStore.IsId(design) => (design, path),
            ["--reset", var path] => ((string?)null, path),
            _ => (null, "")
        };
        return IsFolder(folder) ? new(id, folder) : null;
    }

    static bool IsFolder(string path) => path.Length is >= 3 and <= 32000 && !path.Contains('\0')
        && Path.IsPathFullyQualified(path) && Directory.Exists(path);

    /// <param name="ask">Shows a short notice. True when the person wants the folders opened in the app.</param>
    internal static int Run(string[] args, Journal journal, Func<string, bool, bool> ask, Action<string[]> open)
    {
        var language = MenuStore.Load(journal) is { } known ? (UiLanguage)known.Language : Localization.DefaultFor(CultureInfo.CurrentUICulture);
        if (Parse(args) is not { } request)
        {
            ask(language.Tr("No se pudo usar esa carpeta desde el menú. No se ha cambiado nada.",
                "That folder could not be used from the menu. Nothing was changed.", "无法从菜单使用该文件夹。未做任何更改。"), false);
            return 1;
        }
        var engine = new Engine(journal);
        var problems = Collect(journal, request, (one, batch) => Execute(engine, language, one, batch));
        if (problems.Count == 0) return 0;
        var openable = problems.Where(p => p.CanOpen).Select(p => p.Folder).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (ask(Describe(language, problems, openable.Length > 0), openable.Length > 0) && openable.Length > 0) open(openable);
        return 1;
    }

    /// <summary>Does one request with the same guarantees as the app. Null when it is done.</summary>
    internal static MenuProblem? Execute(Engine engine, UiLanguage language, MenuRequest request, Guid batch)
    {
        var journal = engine.History;
        MenuProblem Refuse(MenuRefusal reason, string? detail = null) => new(request.Folder, reason, detail);
        try
        {
            if (!IsFolder(request.Folder)) return Refuse(MenuRefusal.Folder);
            MenuFavorite? favorite = null;
            byte[]? icon = null;
            if (request.Id is { } id)
            {
                favorite = MenuStore.Load(journal)?.Items.FirstOrDefault(i => i.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
                var file = MenuStore.IconFile(journal, id);
                icon = favorite == null ? null : Small(file, 2_000_000);
                if (icon == null) return Refuse(MenuRefusal.Gone);
                if (!MenuStore.IdOf(icon).Equals(id, StringComparison.OrdinalIgnoreCase)) return Refuse(MenuRefusal.Gone);
            }

            var target = engine.Plan([request.Folder], false)[0];
            if (target.Error != null) return Refuse(MenuRefusal.Failed, language.Error(target.Error));
            if (target.FromInternet) return Refuse(MenuRefusal.Internet);
            // An icon may only be replaced without asking when the history shows that it is ours.
            Entry? ours = null;
            if (target.HasIcon)
            {
                ours = engine.Changes(target.Folder).FirstOrDefault();
                if (ours == null || ours.Cleared) return Refuse(MenuRefusal.Foreign);
                if (!Untouched(target.Folder, ours)) return Refuse(MenuRefusal.External);
            }

            if (favorite != null)
                engine.Apply(new Job(target.Folder, favorite.Title, icon!, target.Revision, ours?.Id, favorite.Symbol), batch);
            else if (target.HasIcon)
                engine.Reset(target.Folder, target.Revision, batch);
            return null;
        }
        catch (Exception ex)
        {
            journal.Log(ex);
            return Refuse(MenuRefusal.Failed, language.Friendly(ex));
        }
    }

    static bool Untouched(string folder, Entry ours)
    {
        if (ours.State != Phase.Applied) return false;
        var ini = Path.Combine(folder, "desktop.ini");
        var icon = Path.Combine(folder, ours.IconName);
        return Small(ini, 1024 * 1024) is { } settings && settings.AsSpan().SequenceEqual(ours.After)
            && Small(icon, 2_000_000) is { } picture && Convert.ToHexString(SHA256.HashData(picture)) == ours.IconHash;
    }

    // Null for a link, for something too large or for nothing at all.
    static byte[]? Small(string file, int limit)
    {
        var info = new FileInfo(file);
        return info.Exists && info.Length <= limit && !info.Attributes.HasFlag(FileAttributes.ReparsePoint) ? File.ReadAllBytes(file) : null;
    }

    sealed record Queued(string? Id, string Folder);

    // Every process leaves its request in a queue. Whoever holds the mutex works through it; the others leave.
    // After letting go, the queue is looked at once more, so that nothing written in between is lost.
    internal static IReadOnlyList<MenuProblem> Collect(Journal journal, MenuRequest request, Func<MenuRequest, Guid, MenuProblem?> execute)
    {
        var queue = Path.Combine(MenuStore.Folder(journal), "queue");
        Directory.CreateDirectory(queue);
        if (File.GetAttributes(queue).HasFlag(FileAttributes.ReparsePoint)) throw new IOException("Linked history path");
        Journal.Atomic(Path.Combine(queue, $"{DateTime.UtcNow.Ticks:x16}-{Guid.NewGuid():N}.req"),
            JsonSerializer.SerializeToUtf8Bytes(new Queued(request.Id, request.Folder)), false);

        var problems = new List<MenuProblem>();
        var batch = Guid.NewGuid();
        var name = @"Local\Cromaleta.Menu." + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(journal.Root.ToUpperInvariant())))[..16];
        using var mutex = new Mutex(false, name);
        var tries = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        string[] Pending() => [.. Waiting(queue).Where(f => tries.GetValueOrDefault(f) < MaxTries)];
        while (Pending().Length > 0)
        {
            try { if (!mutex.WaitOne(0)) break; }
            catch (AbandonedMutexException) { /* a process that died left it to us */ }
            try
            {
                for (var idle = Stopwatch.StartNew(); ;)
                {
                    var files = Pending();
                    if (files.Length == 0)
                    {
                        if (idle.Elapsed >= Quiet) break;
                        Thread.Sleep(25);
                        continue;
                    }
                    bool held = false;
                    foreach (var file in files)
                    {
                        MenuRequest? next = null;
                        try { next = Take(journal, file); }
                        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                        {
                            held = true;
                            if ((tries[file] = tries.GetValueOrDefault(file) + 1) == MaxTries) journal.Log(ex);
                        }
                        if (next != null && execute(next, batch) is { } problem) problems.Add(problem);
                    }
                    if (held) Thread.Sleep(25);
                    idle.Restart();
                }
            }
            finally { mutex.ReleaseMutex(); }
        }
        return problems;
    }

    static string[] Waiting(string queue)
    {
        var files = Directory.Exists(queue) ? Directory.GetFiles(queue, "*.req") : [];
        Array.Sort(files, StringComparer.Ordinal);   // by the time each was written
        return files;
    }

    // A request is taken out before it is done, so it is never done twice. One left behind by a process
    // that died is dropped: a folder must not change long after the click. Throws when the file cannot be
    // read or taken out, and then nothing has been done.
    static MenuRequest? Take(Journal journal, string file)
    {
        var stamp = Path.GetFileName(file).Split('-')[0];
        bool fresh = long.TryParse(stamp, NumberStyles.HexNumber, null, out var ticks)
            && DateTime.UtcNow.Ticks - ticks is var age && age > -Stale.Ticks && age < Stale.Ticks;
        Queued? queued = null;
        try
        {
            if (fresh && new FileInfo(file).Length <= 256 * 1024) queued = JsonSerializer.Deserialize<Queued>(File.ReadAllBytes(file));
        }
        catch (JsonException ex) { journal.Log(ex); }
        File.Delete(file);
        return queued is { Folder: not null } && (queued.Id == null || MenuStore.IsId(queued.Id)) && IsFolder(queued.Folder)
            ? new(queued.Id, queued.Folder) : null;
    }

    internal static string Describe(UiLanguage language, IReadOnlyList<MenuProblem> problems, bool offerOpen)
    {
        string Reason(MenuProblem p) => p.Reason switch
        {
            MenuRefusal.Foreign => language.Tr("ya tiene un icono que Cromaleta no puso",
                "it already has an icon that Cromaleta did not set", "它已有一个并非由 Cromaleta 设置的图标"),
            MenuRefusal.Internet => language.Tr("sus ajustes vienen de Internet",
                "its settings came from the Internet", "其设置来自互联网"),
            MenuRefusal.External => language.Tr("otro programa la ha cambiado",
                "another program has changed it", "其他程序已更改它"),
            MenuRefusal.Gone => language.Tr("ese favorito ya no está en el menú",
                "that favorite is no longer in the menu", "该收藏已不在菜单中"),
            _ => p.Detail ?? language.Tr("no se pudo cambiar", "it could not be changed", "无法更改")
        };
        static string Name(string folder) => Path.GetFileName(Path.TrimEndingDirectorySeparator(folder)) is { Length: > 0 } name ? name : folder;

        var text = new StringBuilder(language.Tr("Sin cambios en:", "Left unchanged:", "以下内容未更改："));
        foreach (var problem in problems.Take(6)) text.Append("\n• ").Append(Name(problem.Folder)).Append(": ").Append(Reason(problem));
        if (problems.Count > 6) text.Append("\n… +").Append(problems.Count - 6);
        if (offerOpen) text.Append("\n\n").Append(language.Tr("¿Abrir en Cromaleta para revisarlo?",
            "Open in Cromaleta to review?", "是否在 Cromaleta 中打开查看？"));
        return text.ToString();
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int MessageBoxW(nint owner, string text, string caption, uint type);

    static bool Ask(string message, bool offerOpen)
    {
        const uint YesNo = 0x4, Warning = 0x30, Foreground = 0x10000, Topmost = 0x40000, Yes = 6;
        return MessageBoxW(0, message, "Cromaleta", (offerOpen ? YesNo : 0) | Warning | Foreground | Topmost) == Yes && offerOpen;
    }

    static void Open(string[] folders)
    {
        var exe = Path.Combine(Installation.Root, "Cromaleta.exe");
        var start = new ProcessStartInfo(File.Exists(exe) ? exe : Environment.ProcessPath!) { UseShellExecute = false };
        foreach (var folder in folders.Take(64)) start.ArgumentList.Add(folder);
        using var process = Process.Start(start);
    }
}
