using System.Collections.Concurrent;

namespace Studio.App.Platform;

// The shared texts are written for Windows. Each system names its own file manager and default icon.
internal static class NativeText
{
    static readonly bool Mac = OperatingSystem.IsMacOS();
    static readonly string System = Mac ? "macOS" : "Linux";
    static readonly ConcurrentDictionary<string, string> Done = new(StringComparer.Ordinal);

    static readonly Dictionary<string, string> Whole = new(StringComparer.Ordinal)
    {
        ["Canal estable · Windows x64"] = "Canal estable · " + System + " " + Arch, ["Stable channel · Windows x64"] = "Stable channel · " + System + " " + Arch,
        ["稳定版 · Windows x64"] = "稳定版 · " + System + " " + Arch,
        ["Explorador de Windows"] = Mac ? "Finder" : "Gestor de archivos", ["File Explorer"] = Mac ? "Finder" : "File manager", ["文件资源管理器"] = Mac ? "访达" : "文件管理器",
        ["Ver en el Explorador"] = Mac ? "Ver en el Finder" : "Ver en el gestor de archivos", ["Show in Explorer"] = Mac ? "Show in Finder" : "Show in file manager",
        ["在资源管理器中查看"] = Mac ? "在访达中显示" : "在文件管理器中查看",
        ["Para instalar actualizaciones abre la edición portable o instalada."] = Mac ? "Descarga la versión nueva y sustituye la aplicación. Tu biblioteca y el historial se conservan." : "Actualiza con el gestor de paquetes de tu sistema o descarga la versión nueva.",
        ["Open the portable or installed edition to apply updates."] = Mac ? "Download the new version and replace the app. Your library and history stay in place." : "Update with your system's package manager or download the new version.",
        ["Ctrl K"] = Mac ? "⌘ K" : "Ctrl K"
    };
    static string Arch => global::System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture.ToString().ToLowerInvariant();

    static readonly (string From, string To)[] Parts =
    [
        ("Añade «Cromaleta», «Cromaleta · Quick Paint» y «Nueva carpeta con Cromaleta» (clic derecho en el espacio vacío de cualquier carpeta o del Escritorio) solo para este usuario. Quítalo aquí antes de mover el ejecutable.",
            Mac ? "Añade «Cromaleta», «Cromaleta · Quick Paint» y «Nueva carpeta con Cromaleta» al menú Acciones rápidas del Finder, solo para este usuario. Quítalo aquí antes de mover la aplicación."
                : "Añade «Cromaleta», «Cromaleta · Quick Paint» y «Nueva carpeta con Cromaleta» al menú contextual de Archivos (GNOME), Dolphin, Nemo, Caja y Thunar, solo para este usuario. Quítalo aquí antes de mover el programa."),
        ("Adds «Cromaleta», «Cromaleta · Quick Paint», and «New folder with Cromaleta» (right-click empty space inside any folder or Desktop) for the current user. Remove it here before moving the executable.",
            Mac ? "Adds «Cromaleta», «Cromaleta · Quick Paint», and «New folder with Cromaleta» to Finder's Quick Actions for the current user. Remove it here before moving the app."
                : "Adds «Cromaleta», «Cromaleta · Quick Paint», and «New folder with Cromaleta» to the context menu of GNOME Files, Dolphin, Nemo, Caja and Thunar for the current user. Remove it here before moving the program."),
        (" Si la compartes en un ZIP descargado de Internet, Windows puede ocultarlos hasta que el destinatario confíe en el archivo.", Mac ? " Un ZIP creado con el Finder los conserva." : ""),
        (" If you share one in a ZIP downloaded from the Internet, Windows may hide them until the recipient trusts the file.", Mac ? " A ZIP made with Finder keeps them." : ""),
        ("Simulador de Windows 11 Explorer", Mac ? "Simulador del Finder" : "Simulador del gestor de archivos"), ("Windows 11 Explorer simulator", Mac ? "Finder simulator" : "File manager simulator"),
        ("Windows 11 文件资源管理器", Mac ? "访达" : "文件管理器"),
        ("Simulador del Explorador", Mac ? "Simulador del Finder" : "Simulador del gestor de archivos"), ("Explorer simulator", Mac ? "Finder simulator" : "File manager simulator"),
        ("Vista previa / Explorer", Mac ? "Vista previa / Finder" : "Vista previa / Gestor de archivos"), ("Preview / Explorer", Mac ? "Preview / Finder" : "Preview / File manager"),
        ("Explorador oscuro o claro", "fondo oscuro o claro"), ("dark or light Explorer", "a dark or light background"),
        ("Explorador oscuro", "Fondo oscuro"), ("Explorador claro", "Fondo claro"), ("Explorer Dark", "Dark"), ("Explorer Light", "Light"),
        ("资源管理器", Mac ? "访达" : "文件管理器"),
        ("Volver al icono de Windows", "Volver al icono del sistema"), ("Use the standard Windows icon", "Use the standard system icon"), ("the standard Windows icon", "the standard icon"),
        ("the Windows icon", "the standard icon"), ("Windows icon", "Standard icon"), ("icono de Windows", "icono del sistema"), ("Icono de Windows", "Icono del sistema"), ("Windows 默认图标", "系统默认图标"), ("Windows 图标", "系统图标"),
        ("Cromaleta.exe", "Cromaleta"), ("desktop.ini", Mac ? "Icon" : ".directory"),
        ("la compilación de Windows", "la versión del sistema"), ("Windows build", "system version"), ("Windows 内部版本号", "系统版本"),
        ("contraste alto de Windows", "contraste alto del sistema"), ("Windows high contrast", "System high contrast"), ("Windows 高对比度", "系统高对比度"),
        ("protegida por Windows", "protegida"), ("protegido por Windows", "protegido"), ("protected by Windows", "protected"), ("受 Windows 保护", "受系统保护"),
        ("para Windows", "para " + System), ("The Windows package", "The " + System + " package"), ("no Windows package", "no " + System + " package"), ("Windows 版", System + " 版"), ("Windows 安装包", System + " 安装包")
    ];

    internal static string Adapt(string text)
    {
        if (OperatingSystem.IsWindows() || text.Length == 0) return text;
        if (Whole.TryGetValue(text, out var whole)) return whole;
        // Most labels need no change, and those that carry numbers would fill the cache.
        if (!text.Contains("Windows", StringComparison.Ordinal) && !text.Contains("Explor", StringComparison.Ordinal) && !text.Contains("资源管理器", StringComparison.Ordinal) &&
            !text.Contains("desktop.ini", StringComparison.Ordinal) && !text.Contains(".exe", StringComparison.Ordinal) && !text.Contains("Quick Paint", StringComparison.Ordinal)) return text;
        return Done.GetOrAdd(text, static value => { foreach (var (from, to) in Parts) value = value.Replace(from, to, StringComparison.Ordinal); return value; });
    }
}
