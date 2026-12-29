using System.Security;
using System.Text;

namespace Studio.App.Platform;

// Context-menu entries for the current user. Each one is a small file that the file manager reads by itself.
// A file is only replaced or removed when it carries this mark, so nobody else's entry is touched.
internal sealed class FileManagerMenu(string home, string data, string program, bool mac, bool native = false)
{
    const string Mark = "Created by Cromaleta. Remove it from Settings.";
    internal sealed record Item(string Path, string Text, bool Executable);

    static string Shell(string value) => "'" + value.Replace("'", "'\\''") + "'";
    // Exec keys quote with double quotes and escape \ " ` $, and a literal % is doubled.
    static string Exec(string value) => "\"" + value.Replace("\\", "\\\\\\\\").Replace("\"", "\\\\\"").Replace("`", "\\\\`").Replace("$", "\\\\$").Replace("%", "%%") + "\"";

    internal IReadOnlyList<Item> Items(string quick, string create)
    {
        var entries = new[] { (Id: "cromaleta", Label: "Cromaleta", Option: ""), ("cromaleta-quick", quick, "--quick"), ("cromaleta-new", create, "--new") };
        var items = new List<Item>();
        // The installed packages bring an extension for GNOME Files, Nemo, Caja and Thunar. It looks for this file.
        if (native) items.Add(new(Path.Combine(data, "Cromaleta", "file-manager-menu"), $"# {Mark}\nExec={Exec(program)}\n", false));
        else if (!mac)
        {
            // Without the package, Thunar still learns to draw the icons through the user's own thumbnailers.
            string helper = Path.Combine(data, "Cromaleta", "thumbnailer");
            items.Add(new(helper, Thumbnailer, true));
            items.Add(new(Path.Combine(data, "thumbnailers", "cromaleta.thumbnailer"), $"# {Mark}\n# {program}\n[Thumbnailer Entry]\nExec={Exec(helper)} %i %o\nMimeType=inode/directory;\n", false));
        }
        foreach (var (id, label, option) in entries)
        {
            string name = label.Replace('/', ' ');
            string argument = option.Length == 0 ? "" : option + " ";
            if (mac)
            {
                string bundle = Path.Combine(home, "Library", "Services", name + ".workflow", "Contents");
                items.Add(new(Path.Combine(bundle, "Info.plist"), ServiceInfo(name), false));
                items.Add(new(Path.Combine(bundle, "document.wflow"), Workflow(argument), false));
                continue;
            }
            if (!native)
            {
            // GNOME Files, and Caja, run any script from their folder with the selection as arguments.
            string script = $"#!/bin/sh\n# {Mark}\n" + (option.Length == 0
                ? "[ $# -eq 0 ] && set -- \"$PWD\"\n" : "set -- \"${1:-$PWD}\"\n") +
                // The selection arrives as names inside the open folder.
                "n=$#\nwhile [ \"$n\" -gt 0 ]; do\n  case $1 in /*) p=$1 ;; *) p=$PWD/$1 ;; esac\n  shift; set -- \"$@\" \"$p\"; n=$((n - 1))\ndone\n" +
                $"exec {Shell(program)} {argument}\"$@\"\n";
            items.Add(new(Path.Combine(data, "nautilus", "scripts", name), script, true));
            items.Add(new(Path.Combine(home, ".config", "caja", "scripts", name), script, true));
            // Nemo quotes %F and %P itself when Quote is set.
            items.Add(new(Path.Combine(data, "nemo", "actions", id + ".nemo_action"),
                $"# {Mark}\n[Nemo Action]\nName={label}\nExec={Exec(program)} {argument}{(option == "--new" ? "%P" : "%F")}\nIcon-Name=io.github.sleepyyhctrr.cromaleta\n" +
                $"Selection={(option == "--new" ? "none" : option.Length == 0 ? "notnone" : "s")}\nExtensions={(option == "--new" ? "any" : "dir")};\nQuote=double\n", false));
            }
            items.Add(new(Path.Combine(data, "kio", "servicemenus", id + ".desktop"),
                $"# {Mark}\n[Desktop Entry]\nType=Service\nMimeType=inode/directory;\nX-KDE-ServiceTypes=KonqPopupMenu/Plugin\nActions=run;\n" +
                (option == "--quick" ? "X-KDE-RequiredNumberOfUrls=1\n" : "") +
                $"\n[Desktop Action run]\nName={label}\nIcon=io.github.sleepyyhctrr.cromaleta\nExec={Exec(program)} {argument}{(option.Length == 0 ? "%F" : "%f")}\n", true));
        }
        return items;
    }

    const string Thumbnailer = "#!/bin/sh\n# " + Mark + "\n" + """
        icon=$(sed -n '/^\[Desktop Entry\]/,/^\[/s|^Icon=\./\(\.cm-[0-9a-f]\{32\}\.png\)[[:space:]]*$|\1|p' "$1/.directory" 2>/dev/null | head -n 1)
        [ -n "$icon" ] && [ -f "$1/$icon" ] && [ ! -L "$1/$icon" ] && exec cp -- "$1/$icon" "$2"
        exit 1

        """;

    static string ServiceInfo(string name) => $"""
        <?xml version="1.0" encoding="UTF-8"?>
        <!-- {Mark} -->
        <!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
        <plist version="1.0"><dict><key>NSServices</key><array><dict>
        <key>NSMenuItem</key><dict><key>default</key><string>{SecurityElement.Escape(name)}</string></dict>
        <key>NSMessage</key><string>runWorkflowAsService</string>
        <key>NSRequiredContext</key><dict><key>NSApplicationIdentifier</key><string>com.apple.finder</string></dict>
        <key>NSSendFileTypes</key><array><string>public.folder</string></array>
        </dict></array></dict></plist>
        """;
    string Workflow(string argument) => $"""
        <?xml version="1.0" encoding="UTF-8"?>
        <!-- {Mark} -->
        <!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
        <plist version="1.0"><dict>
        <key>AMApplicationBuild</key><string>521</string><key>AMApplicationVersion</key><string>2.10</string><key>AMDocumentVersion</key><string>2</string>
        <key>actions</key><array><dict><key>action</key><dict>
        <key>ActionBundlePath</key><string>/System/Library/Automator/Run Shell Script.action</string>
        <key>ActionName</key><string>Run Shell Script</string>
        <key>ActionParameters</key><dict><key>COMMAND_STRING</key><string>{SecurityElement.Escape(argument.Length == 0 ? $"{Shell(program)} \"$@\" >/dev/null 2>&1 &" : $"{Shell(program)} {argument}\"$1\" >/dev/null 2>&1 &")}</string>
        <key>CheckedForUserDefaultShell</key><true/><key>inputMethod</key><integer>1</integer><key>shell</key><string>/bin/sh</string><key>source</key><string></string></dict>
        <key>BundleIdentifier</key><string>com.apple.RunShellScript</string><key>CFBundleVersion</key><string>2.0.3</string>
        <key>Class Name</key><string>RunShellScriptAction</string>
        <key>AMAccepts</key><dict><key>Container</key><string>List</string><key>Optional</key><true/><key>Types</key><array><string>com.apple.cocoa.string</string></array></dict>
        <key>AMProvides</key><dict><key>Container</key><string>List</string><key>Types</key><array><string>com.apple.cocoa.string</string></array></dict>
        </dict></dict></array><key>connectors</key><dict/>
        <key>workflowMetaData</key><dict><key>serviceInputTypeIdentifier</key><string>com.apple.Automator.fileSystemObject.folder</string>
        <key>serviceApplicationBundleID</key><string>com.apple.finder</string>
        <key>serviceOutputTypeIdentifier</key><string>com.apple.Automator.nothing</string><key>serviceProcessesInput</key><integer>0</integer>
        <key>workflowTypeIdentifier</key><string>com.apple.Automator.servicesMenu</string></dict>
        </dict></plist>
        """;

    static bool Ours(string path)
    {
        var info = new FileInfo(path);
        return info.Exists && info.LinkTarget == null && info.Length < 65536 && File.ReadAllText(path).Contains(Mark, StringComparison.Ordinal);
    }
    // The labels depend on the language, so look at everything that carries the mark.
    IEnumerable<string> Installed()
    {
        var folders = mac ? Directory.Exists(Path.Combine(home, "Library", "Services"))
                ? Directory.GetDirectories(Path.Combine(home, "Library", "Services"), "*.workflow").Select(d => Path.Combine(d, "Contents")) : []
            : new[] { Path.Combine(data, "nautilus", "scripts"), Path.Combine(home, ".config", "caja", "scripts"), Path.Combine(data, "nemo", "actions"), Path.Combine(data, "kio", "servicemenus"), Path.Combine(data, "Cromaleta"), Path.Combine(data, "thumbnailers") };
        return folders.Where(Directory.Exists).SelectMany(Directory.GetFiles).Where(Ours).ToArray();
    }
    internal bool Enabled
    {
        get
        {
            string[] forms = mac ? [SecurityElement.Escape(Shell(program))!] : [Shell(program), Exec(program)];
            return Installed().Select(File.ReadAllText).Any(text => forms.Any(f => text.Contains(f, StringComparison.Ordinal)));
        }
    }

    internal void Remove()
    {
        foreach (var file in Installed())
        {
            File.Delete(file);
            if (!mac) continue;
            var contents = Path.GetDirectoryName(file)!;
            if (Directory.EnumerateFileSystemEntries(contents).Any()) continue;
            Directory.Delete(contents);
            var bundle = Path.GetDirectoryName(contents)!;
            if (!Directory.EnumerateFileSystemEntries(bundle).Any()) Directory.Delete(bundle);
        }
    }
    internal void Install(string quick, string create)
    {
        var items = Items(quick, create);
        if (items.Any(i => Path.Exists(i.Path) && !Ours(i.Path))) throw new MenuConflictException(MenuConflict.Foreign);
        Remove();
        try
        {
            foreach (var item in items)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(item.Path)!);
                using (var stream = new FileStream(item.Path, FileMode.CreateNew, FileAccess.Write)) stream.Write(new UTF8Encoding(false).GetBytes(item.Text));
                // KDE and GNOME run only files marked as executable.
                if (item.Executable && !OperatingSystem.IsWindows())
                    File.SetUnixFileMode(item.Path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute | UnixFileMode.GroupRead | UnixFileMode.OtherRead);
            }
        }
        catch { Remove(); throw; }
    }
}
