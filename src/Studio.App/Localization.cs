using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Net.Http;
using Studio.Art;

namespace Studio.App;

internal enum UiLanguage { Spanish, English, SimplifiedChinese, German, French, Italian, Portuguese, Japanese, Korean, Russian, TraditionalChinese, Polish, Turkish }

internal static class Localization
{
    // Only choose a language from the OS when there is no saved preference.
    internal static UiLanguage DefaultFor(CultureInfo culture)
    {
        if (culture.TwoLetterISOLanguageName == "es") return UiLanguage.Spanish;
        if (culture.Name is "zh-Hans" or "zh-CN" or "zh-SG" || culture.Parent.Name == "zh-Hans")
            return UiLanguage.SimplifiedChinese;
        if (culture.TwoLetterISOLanguageName == "zh") return UiLanguage.TraditionalChinese;
        foreach (var (language, code, _) in Tongues.All)
            if (language.IsFile() && code[..2] == culture.TwoLetterISOLanguageName) return language;
        return UiLanguage.English;
    }

    internal static string Tr(this UiLanguage language, string es, string en, string? zh = null) => Platform.NativeText.Adapt(language switch
    {
        UiLanguage.Spanish => es,
        UiLanguage.SimplifiedChinese => zh ?? Chinese.Text(en),
        _ => language.Say(en)
    });
    internal static string Tr(this UiLanguage language, Told es, Told en) => language switch
    {
        UiLanguage.Spanish => es.ToString(),
        UiLanguage.SimplifiedChinese => Chinese.Text(en.ToString()),
        UiLanguage.English => en.ToString(),
        _ => language.Say(en)
    };
    internal static string Tr(this UiLanguage language, Told es, Told en, Told zh) => language == UiLanguage.SimplifiedChinese ? zh.ToString() : language.Tr(es, en);

    internal static string Text(this UiLanguage language, string value)
    {
        if (TryFriendlyMessage(value, language, out var friendly)) return friendly;
        if (language == UiLanguage.SimplifiedChinese)
        {
            var translated = Chinese.Text(value);
            return translated != value || !LooksInternal(value) ? translated : Generic(language);
        }
        return language == UiLanguage.Spanish && LooksInternal(value) ? Generic(language) : language.Say(value);
    }

    internal static string? Error(this UiLanguage language, string? value) =>
        value == null ? null : language.ErrorText(value);

    static string ErrorText(this UiLanguage language, string value)
    {
        if (TryFriendlyMessage(value, language, out var friendly)) return friendly;
        if (language == UiLanguage.SimplifiedChinese)
        {
            var translated = Chinese.Text(value);
            if (translated != value) return translated;
            return Generic(language);
        }
        if (language == UiLanguage.Spanish) return Generic(language);
        return LooksInternal(value) ? Generic(language) : language.Say(value);
    }

    internal static string Friendly(this UiLanguage language, Exception ex)
    {
        ArgumentNullException.ThrowIfNull(ex);
        while (ex is AggregateException aggregate)
        {
            if (aggregate.InnerException is not { } inner) break;
            ex = inner;
        }
        if (!string.IsNullOrWhiteSpace(ex.Message) && TryFriendlyMessage(ex.Message, language, out var mapped))
            return mapped;
        int code = CodeOf(ex);
        if (code == 0 && ex.InnerException != null) code = CodeOf(ex.InnerException);
        if (code != 0 && TryFriendlyCode(code, language, out var byCode)) return byCode;
        if (ex is UnauthorizedAccessException or System.Security.SecurityException)
            return ByCode(5, language);
        if (ex is DirectoryNotFoundException or FileNotFoundException or DriveNotFoundException)
            return ByCode(3, language);
        if (ex is PathTooLongException) return ByCode(206, language);
        // HttpClient reports its timeout as a cancelled task with the reason inside.
        if (ex is OperationCanceledException and not { InnerException: TimeoutException }) return language.Tr("Operación cancelada.", "Operation cancelled.", "已取消操作。");
        if (ex is TimeoutException or OperationCanceledException)
            return language.Tr("La operación tardó demasiado. Comprueba la conexión e inténtalo de nuevo.",
                "The operation took too long. Check your connection and try again.",
                "操作超时，请检查网络连接后重试。");
        if (ex is HttpRequestException)
            return language.Tr("No se pudo conectar con el servicio de versiones. Comprueba la conexión e inténtalo de nuevo.",
                "Could not reach the update service. Check your connection and try again.",
                "无法连接到更新服务，请检查网络连接后重试。");
        if (ex is FormatException or InvalidDataException or System.Text.Json.JsonException)
            return language.Tr("Los datos no tienen un formato válido o están dañados. Vuelve a intentarlo con un archivo correcto.",
                "The data is not valid or is damaged. Try again with a valid file.",
                "数据格式无效或已损坏，请使用正确的文件重试。");
        if (ex is ArgumentException or ArgumentOutOfRangeException or ArgumentNullException)
            return language.Tr("Algún dato no es válido. Revisa los valores e inténtalo de nuevo.",
                "Some input is not valid. Check the values and try again.",
                "部分输入无效，请检查后重试。");
        if (ex is IOException)
            return language.Tr("No se pudo leer o escribir en la carpeta. Comprueba que siga disponible y vuelve a intentarlo.",
                "The folder could not be read or written. Check that it is still available and try again.",
                "无法读取或写入文件夹，请确认文件夹仍可用后重试。");
        return Generic(language);
    }

    static int CodeOf(Exception ex)
    {
        if (ex is Win32Exception win32) return win32.NativeErrorCode;
        int hr = ex.HResult;
        return (hr & unchecked((int)0xFFFF0000)) == unchecked((int)0x80070000) ? hr & 0xFFFF : 0;
    }

    static bool TryFriendlyCode(int code, UiLanguage language, out string message)
    {
        if (code is 5 or 4390 or 1314)
        {
            message = ByCode(5, language);
            return true;
        }
        if (code is 32 or 33)
        {
            message = ByCode(32, language);
            return true;
        }
        if (code is 39 or 112)
        {
            message = ByCode(112, language);
            return true;
        }
        if (code is 2 or 3)
        {
            message = ByCode(3, language);
            return true;
        }
        if (code is 206 or 260 or 1234)
        {
            message = ByCode(206, language);
            return true;
        }
        if (code is 183 or 80)
        {
            message = ByCode(183, language);
            return true;
        }
        if (code is 123 or 161)
        {
            message = ByCode(123, language);
            return true;
        }
        if (code is 19 or 21)
        {
            message = ByCode(19, language);
            return true;
        }
        message = "";
        return false;
    }

    static string ByCode(int code, UiLanguage language) => code switch
    {
        5 => language.Tr("Acceso denegado. Cromaleta no tiene permiso para esta carpeta o archivo. Usa una carpeta propia o revisa sus permisos.",
            "Access denied. Cromaleta does not have permission for this folder or file. Use a folder you own or check its permissions.",
            "访问被拒绝。Cromaleta 没有此文件夹或文件的权限，请使用自己的文件夹或检查权限。"),
        32 => language.Tr("El archivo está en uso por otro programa. Ciérralo y vuelve a intentarlo.",
            "The file is being used by another program. Close it and try again.",
            "文件正被其他程序占用，请关闭该程序后重试。"),
        112 => language.Tr("No hay espacio suficiente en el disco. Libera espacio y vuelve a intentarlo.",
            "There is not enough free space on the disk. Free some space and try again.",
            "磁盘空间不足，请释放空间后重试。"),
        3 => language.Tr("No se encontró la carpeta o el archivo. Comprueba que siga en su sitio y vuelve a intentarlo.",
            "The folder or file was not found. Check that it is still there and try again.",
            "找不到文件夹或文件，请确认位置后重试。"),
        206 => language.Tr("La ruta es demasiado larga. Acorta el nombre de la carpeta o muévela a una ruta más corta.",
            "The path is too long. Shorten the folder name or move it to a shorter path.",
            "路径过长，请缩短文件夹名称或移动到较短的路径。"),
        183 => language.Tr("Ya existe una carpeta o archivo con ese nombre. Elige otro nombre.",
            "A folder or file with that name already exists. Choose another name.",
            "同名文件或文件夹已存在，请换一个名称。"),
        123 => language.Tr("El nombre contiene caracteres no válidos. Reescríbelo sin caracteres especiales.",
            "The name contains invalid characters. Rewrite it without special characters.",
            "名称包含无效字符，请去掉特殊字符后重试。"),
        19 => language.Tr("El medio es de solo lectura o no está disponible. Usa una carpeta local editable.",
            "The drive is read-only or unavailable. Use a local writable folder.",
            "驱动器为只读或不可用，请使用可写的本地文件夹。"),
        _ => language.FriendlyFallback()
    };

    static string FriendlyFallback(this UiLanguage language) => Generic(language);

    static string Generic(UiLanguage language) => language.Tr(
        "No se pudo completar la operación. Comprueba la carpeta e inténtalo de nuevo; puedes mirar la Máquina del tiempo.",
        "The operation could not be completed. Check the folder and try again; look at the Time machine if needed.",
        "无法完成操作。请检查文件夹后重试，必要时查看历史记录。");

    static bool LooksInternal(string value) =>
        value.Contains(":\\", StringComparison.Ordinal) || value.Contains("\\\\", StringComparison.Ordinal) ||
        value.Contains("Exception", StringComparison.OrdinalIgnoreCase) || value.Contains("0x8007", StringComparison.OrdinalIgnoreCase);

    sealed record FriendlyText(string Es, string En, string Zh);

    static string Pick(this FriendlyText text, UiLanguage language) => language switch
    {
        UiLanguage.Spanish => text.Es,
        UiLanguage.SimplifiedChinese => text.Zh,
        _ => language.Say(text.En)
    };

    // Told keeps the template: a language that is a file is asked for the text without what goes inside.
    static string F(UiLanguage language, Told es, Told en, Told zh) => language.Tr(es, en, zh);

    static bool TryFriendlyMessage(string value, UiLanguage language, out string message)
    {
        const string review = "Manual review required / Revisar en Historial · ";
        if (value.StartsWith(review, StringComparison.Ordinal))
        {
            string details = value[review.Length..];
            message = F(language,
                $"Revisión manual necesaria · {details}",
                $"Manual review required · {details}",
                $"请在历史记录中手动检查 · {details}");
            return true;
        }
        const string project = "Project / Proyecto · ";
        if (value.StartsWith(project, StringComparison.Ordinal))
        {
            string list = value[project.Length..];
            message = F(language,
                $"Tipo de proyecto no reconocido. Elige uno de la lista: {list}.",
                $"Unknown project type. Choose one from the list: {list}.",
                $"无法识别的项目类型，请从列表中选择：{list}。");
            return true;
        }
        if (value.StartsWith("Max. ", StringComparison.Ordinal) &&
            int.TryParse(value.AsSpan(5), NumberStyles.None, CultureInfo.InvariantCulture, out int limit))
        {
            message = F(language,
                $"Se alcanzó el límite de {limit} elementos. Elimina alguno antes de añadir más.",
                $"The limit of {limit} items was reached. Remove one before adding more.",
                $"已达到 {limit} 项的上限，请先删除一项再添加。");
            return true;
        }
        if (Messages.TryGetValue(value, out var entry))
        {
            message = Platform.NativeText.Adapt(entry.Pick(language));
            return true;
        }
        message = "";
        return false;
    }

    static readonly Dictionary<string, FriendlyText> Messages = new(StringComparer.Ordinal)
    {
        // Studio.Core: Linux and macOS
        ["Unsupported file metadata"] = new(
            "Un archivo de esta carpeta lleva permisos o atributos que Cromaleta no sabría devolver igual. No se ha cambiado nada.",
            "A file in this folder has permissions or attributes that Cromaleta could not put back exactly. Nothing was changed.",
            "此文件夹中某个文件的权限或属性无法原样恢复，未做任何更改。"),
        ["The .directory file would exceed 64 KiB."] = new(
            "El archivo .directory de esta carpeta es demasiado grande para añadirle un icono. No se ha cambiado nada.",
            "This folder's .directory file is too large to add an icon to it. Nothing was changed.",
            "此文件夹的 .directory 文件过大，无法添加图标，未做任何更改。"),
        ["Desktop metadata is unavailable."] = new(
            "El escritorio no ha podido guardar el icono de esta carpeta. No se ha cambiado nada. Inténtalo de nuevo.",
            "The desktop could not store this folder's icon. Nothing was changed. Try again.",
            "桌面环境无法保存此文件夹的图标，未做任何更改。请重试。"),
        ["This record belongs to Windows. Undo it there. / Este cambio se hizo en Windows. Deshazlo allí."] = new(
            "Este cambio se hizo en Windows. Deshazlo allí.",
            "This change was made on Windows. Undo it there.",
            "此更改是在 Windows 上进行的，请在 Windows 上撤销。"),
        // Studio.Core: desktop.ini
        ["desktop.ini > 1 MiB"] = new(
            "desktop.ini supera 1 MiB. Reduce su tamaño o elimínalo antes de continuar.",
            "desktop.ini is larger than 1 MiB. Reduce its size or remove it before continuing.",
            "desktop.ini 超过 1 MiB，请减小文件或删除后重试。"),
        ["NUL in desktop.ini"] = new(
            "desktop.ini contiene caracteres no válidos. Corrígelo o elimínalo antes de continuar.",
            "desktop.ini contains invalid characters. Fix or remove it before continuing.",
            "desktop.ini 包含无效的空字符，请修正或删除后重试。"),
        ["Unsupported desktop.ini encoding"] = new(
            "La codificación de desktop.ini no es compatible. Guárdalo como UTF-8 o Unicode.",
            "desktop.ini uses an unsupported encoding. Save it as UTF-8 or Unicode.",
            "不支持此 desktop.ini 的编码，请另存为 UTF-8 或 Unicode。"),
        ["Invalid icon name"] = new(
            "El nombre del icono no es válido. Usa un nombre cm-…ico.",
            "The icon name is not valid. Use a cm-…ico name.",
            "图标名称无效，请使用 cm-…ico 格式的名称。"),
        ["Invalid INI section"] = new(
            "desktop.ini tiene una sección no válida. Revisa la sección [.ShellClassInfo].",
            "desktop.ini has an invalid section. Check the [.ShellClassInfo] section.",
            "desktop.ini 的分节格式无效，请检查 [.ShellClassInfo] 分节。"),
        ["Duplicate .ShellClassInfo"] = new(
            "desktop.ini tiene la sección [.ShellClassInfo] duplicada. Déjala solo una vez.",
            "desktop.ini contains [.ShellClassInfo] twice. Keep it only once.",
            "desktop.ini 中的 .ShellClassInfo 节重复，请只保留一个。"),
        ["INI too large"] = new(
            "desktop.ini es demasiado grande. Reduce su tamaño y vuelve a intentarlo.",
            "desktop.ini is too large. Reduce its size and try again.",
            "INI 文件过大，请减小文件后重试。"),
        // Studio.Core: Engine
        ["Folder name must be 1–120 characters."] = new(
            "El nombre debe tener entre 1 y 120 caracteres.",
            "Use a folder name between 1 and 120 characters.",
            "文件夹名称长度应为 1 至 120 个字符。"),
        ["Invalid folder name."] = new(
            "El nombre no es válido. No puede empezar ni terminar con punto o espacio.",
            "Invalid name. It cannot start or end with a dot or space.",
            "文件夹名称无效：不能以点或空格开头或结尾。"),
        ["Folder name contains invalid characters."] = new(
            "El nombre contiene caracteres no válidos. Evita \\ / : * ? \" < > |.",
            "The name contains invalid characters. Avoid \\ / : * ? \" < > |.",
            "文件夹名称含有不允许使用的字符。"),
        ["Reserved Windows device name."] = new(
            "Ese nombre está reservado por Windows. Elige otro nombre.",
            "That name is reserved by Windows. Choose another name.",
            "该名称是 Windows 保留的设备名，请换一个名称。"),
        ["Protected folder name."] = new(
            "Ese nombre está protegido por Windows. Elige otro nombre.",
            "That name is protected by Windows. Choose another name.",
            "该文件夹名称受 Windows 保护，请换一个名称。"),
        ["10,000 folder limit"] = new(
            "Has alcanzado el límite de 10.000 carpetas. Reduce la selección.",
            "You reached the 10,000 folder limit. Select fewer folders.",
            "一次最多处理 10,000 个文件夹，请减少选择。"),
        ["Read-only desktop.ini"] = new(
            "desktop.ini es de solo lectura. Quita ese atributo o deshaz el cambio manualmente.",
            "desktop.ini is read-only. Clear the read-only attribute or undo the change manually.",
            "desktop.ini 为只读文件，请取消只读属性或手动撤销。"),
        ["Icon collision"] = new(
            "Ya existe un icono con ese nombre. Elimínalo o mueve la carpeta y vuelve a intentarlo.",
            "An icon with that name already exists. Remove it or move the folder and try again.",
            "已有同名图标文件，请删除它或移动文件夹后重试。"),
        ["This desktop.ini came from the Internet, so Windows ignores it. Review the change and confirm it first."] = new(
            "Los ajustes de esta carpeta vienen de Internet y Windows los ignora. Revisa el cambio y confírmalo antes de aplicarlo.",
            "This folder's settings came from the Internet, so Windows ignores them. Review the change and confirm it first.",
            "此文件夹的设置来自互联网，Windows 会忽略它们。请先查看并确认更改。"),
        ["This folder already has the standard icon."] = new(
            "Esta carpeta ya tiene el icono de Windows.",
            "This folder already has the standard Windows icon.",
            "此文件夹已使用 Windows 默认图标。"),
        ["The previous icon is missing from the history. Nothing was changed."] = new(
            "Falta el icono anterior en el historial. No se ha cambiado nada. Restaura una copia desde Ajustes o usa «Volver al icono de Windows».",
            "The previous icon is missing from the history. Nothing was changed. Restore a backup from Settings or use the standard Windows icon.",
            "历史记录中缺少之前的图标，未做任何更改。请在设置中恢复备份，或改用 Windows 默认图标。"),
        ["Invalid backup"] = new(
            "Este archivo no es una copia de Cromaleta válida o está dañado.",
            "This file is not a valid Cromaleta backup, or it is damaged.",
            "此文件不是有效的 Cromaleta 备份，或已损坏。"),
        ["Already restored"] = new(
            "Esta carpeta ya se restauró. No hay nada más que deshacer.",
            "This folder was already restored. There is nothing else to undo.",
            "此文件夹已恢复，无需重复操作。"),
        ["The folder was moved or is unavailable. Restore it manually. / La carpeta se movió o no está disponible. Restáurala a mano."] = new(
            "La carpeta se movió o no está disponible. Restáurala a mano.",
            "The folder was moved or is unavailable. Restore it manually.",
            "文件夹已移动或当前不可用，请手动恢复。"),
        ["ICO"] = new("El archivo ICO no es válido. Vuelve a generarlo.", "The ICO file is not valid. Generate it again.", "ICO 文件无效，请重新生成。"),
        ["ICO table"] = new("La tabla del icono ICO no es válida. Vuelve a generarlo.", "The ICO icon table is not valid. Generate it again.", "ICO 图标目录表无效，请重新生成。"),
        ["ICO frame"] = new("Una imagen del icono ICO no es válida. Vuelve a generarlo.", "An ICO image frame is not valid. Generate it again.", "ICO 图标帧无效，请重新生成。"),
        ["ICO size"] = new("El tamaño del icono ICO no es válido. Vuelve a generarlo.", "The ICO icon size is not valid. Generate it again.", "ICO 图标尺寸无效，请重新生成。"),
        // Studio.Core: Journal
        ["Linked history path"] = new(
            "La carpeta de historial es un enlace o acceso directo. Usa una carpeta local normal.",
            "The history folder is a link or shortcut. Use a regular local folder.",
            "历史记录文件夹是链接或快捷方式，请使用普通的本地文件夹。"),
        ["Invalid history record"] = new(
            "El registro de historial está dañado. No se puede usar; conserva una copia y continúa.",
            "The history record is damaged. It cannot be used; keep a copy and continue.",
            "历史记录已损坏，无法使用；请保留备份后继续。"),
        // Studio.Core: Paths
        ["Link, junction or offline placeholder"] = new(
            "La carpeta es un enlace, una unión o un archivo solo en la nube. Usa una carpeta local normal.",
            "The folder is a link, junction or cloud-only file. Use a regular local folder.",
            "文件夹是链接、目录联接或仅云端文件，请使用普通的本地文件夹。"),
        ["Choose a local absolute directory"] = new(
            "Elige una carpeta local con ruta completa (por ejemplo, C:\\Fotos).",
            "Choose a local folder with a full path (for example, C:\\Photos).",
            "请选择带完整路径的本地文件夹（例如 C:\\照片）。"),
        ["Volume root or unsupported drive"] = new(
            "No se puede usar la raíz de un disco ni este tipo de unidad. Elige una carpeta dentro de un disco local.",
            "A drive root or this drive type cannot be used. Choose a folder on a local drive.",
            "不支持磁盘根目录或此类驱动器，请选择本地磁盘中的文件夹。"),
        ["Protected directory"] = new(
            "Esta carpeta está protegida por Windows. Elige otra carpeta.",
            "This folder is protected by Windows. Choose another folder.",
            "此目录受 Windows 保护，请选择其他文件夹。"),
        ["Aliased path"] = new(
            "La ruta usa un alias no admitido. Usa la ruta local real de la carpeta.",
            "The path uses an unsupported alias. Use the folder's real local path.",
            "不支持路径别名，请使用文件夹的真实本地路径。"),
        ["Unexpected desktop.ini"] = new(
            "desktop.ini cambió durante la operación. Vuelve a intentarlo después de cerrar otros programas.",
            "desktop.ini changed during the operation. Try again after closing other programs.",
            "操作期间 desktop.ini 发生了变化，请关闭其他程序后重试。"),
        ["File changed"] = new(
            "El archivo cambió mientras se trabajaba. Vuelve a intentarlo.",
            "The file changed while working. Try again.",
            "文件在工作期间被修改，请重试。"),
        ["Linked, encrypted or oversized file"] = new(
            "El archivo es un enlace, está cifrado o es demasiado grande. Usa un archivo local normal de menos de 4 MB.",
            "The file is a link, encrypted or too large. Use a regular local file under 4 MB.",
            "文件是链接、已加密或超出大小限制，请使用小于 4 MB 的普通本地文件。"),
        // Studio.Core: WindowsShell
        ["A folder or file with that name already exists."] = new(
            "Ya existe una carpeta o archivo con ese nombre. Elige otro nombre.",
            "A folder or file with that name already exists. Choose another name.",
            "同名文件或文件夹已存在，请换一个名称。"),
        // Studio.Core: Engine
        ["External changes detected. Original preserved. / Cambios externos detectados. Se conserva el original."] = new(
            "Otro programa la ha cambiado después. No se ha tocado.",
            "Another program has changed it since. It was not touched.",
            "之后有其他程序更改过，未做任何改动。"),
        // Studio.Art: Design, Rule, Palette, SafeImage, Sculpt
        ["SVG · static shapes, local gradients and 2D transforms only"] = new(
            "Este SVG usa algo que Cromaleta no admite. Guárdalo solo con formas, degradados y giros, sin texto ni animación.",
            "This SVG uses something Cromaleta does not support. Save it with only shapes, gradients and rotations, without text or animation.",
            "此 SVG 使用了不支持的内容。请只保留形状、渐变和旋转，不要包含文字或动画。"),
        ["Design limits"] = new(
            "El diseño contiene valores fuera de los límites. Ajusta los colores, capas o tamaños e inténtalo de nuevo.",
            "The design has values outside the limits. Adjust the colors, layers or sizes and try again.",
            "设计内容超出限制，请调整颜色、图层或尺寸后重试。"),
        ["Sticker limits"] = new(
            "Hay demasiados stickers o una posición bloqueada no es válida. Quita algunos stickers y vuelve a intentarlo.",
            "There are too many stickers or a locked position is invalid. Remove some stickers and try again.",
            "贴纸数量过多或锁定位置无效，请移除部分贴纸后重试。"),
        ["Sticker placement"] = new(
            "La posición o el color de un sticker no es válido. Ajusta el sticker y vuelve a intentarlo.",
            "A sticker's position or color is not valid. Adjust the sticker and try again.",
            "贴纸的位置或颜色无效，请调整贴纸后重试。"),
        ["Sculpt limits"] = new(
            "Los ajustes de relieve están fuera de los límites. Redúcelos y vuelve a intentarlo.",
            "The relief settings are outside the limits. Reduce them and try again.",
            "浮雕设置超出限制，请减小后重试。"),
        ["HEX #RRGGBB"] = new(
            "El color debe tener el formato #RRGGBB (por ejemplo, #7254FF).",
            "The color must use #RRGGBB format (for example, #7254FF).",
            "颜色必须使用 #RRGGBB 格式（例如 #7254FF）。"),
        ["Palette · 2–12"] = new(
            "La paleta debe tener entre 2 y 12 colores.",
            "The palette must contain between 2 and 12 colors.",
            "调色板必须包含 2 到 12 种颜色。"),
        ["Rule / Regla"] = new(
            "La regla no es válida. Escribe un valor y elige un tipo de regla.",
            "The rule is not valid. Enter a value and choose a rule type.",
            "规则无效，请输入匹配条件并选择规则类型。"),
        ["0 ... 255"] = new(
            "La profundidad debe ser un número entre 0 y 255.",
            "Depth must be a number between 0 and 255.",
            "目录层级必须是 0 到 255 之间的数字。"),
        ["Local image required"] = new(
            "Elige una imagen local; no se admiten enlaces ni archivos solo en la nube.",
            "Choose a local image; links and cloud-only files are not supported.",
            "请选择本地图片；不支持链接或仅云端文件。"),
        ["HEIC extension"] = new(
            "Windows necesita una extensión para abrir esta foto. Busca «HEIF» en Microsoft Store.",
            "Windows needs an extension to open this photo. Search for “HEIF” in Microsoft Store.",
            "Windows 需要扩展才能打开这张照片。请在 Microsoft Store 中搜索“HEIF”。"),
        ["Damaged photo"] = new(
            "Esta foto está dañada. Prueba con otra.",
            "This photo is damaged. Try another one.",
            "这张照片已损坏，请换一张。"),
        ["Max. 40 MB"] = new(
            "La foto no puede pasar de 40 MB.",
            "The photo cannot be larger than 40 MB.",
            "照片不能超过 40 MB。"),
        ["Max. 20000 px / 120 MP"] = new(
            "La foto no puede pasar de 20 000 px por lado ni de 120 megapíxeles.",
            "The photo cannot be larger than 20,000 px on a side or 120 megapixels.",
            "照片边长不能超过 20000 像素，总像素不能超过 1.2 亿。"),
        ["Max. 4 MB"] = new(
            "La imagen supera los 4 MB. Elige una imagen más pequeña.",
            "The image is larger than 4 MB. Choose a smaller image.",
            "图片不能超过 4 MB，请选择更小的图片。"),
        ["PNG, JPG, ICO, SVG"] = new(
            "Formato no admitido. Usa PNG, JPG, ICO o SVG.",
            "Unsupported format. Use PNG, JPG, ICO or SVG.",
            "不支持的格式，请使用 PNG、JPG、ICO 或 SVG。"),
        ["Max. 4096 px / 12 MP"] = new(
            "La imagen es demasiado grande. Usa una de hasta 4096 px por lado y 12 megapíxeles.",
            "The image is too large. Use one up to 4096 px per side and 12 megapixels.",
            "图片过大，请使用每边不超过 4096 像素且不超过 1200 万像素的图片。"),
        ["PNG bounds"] = new(
            "Los datos PNG no son válidos o son demasiado grandes. Vuelve a exportar la imagen.",
            "The PNG data is not valid or is too large. Export the image again.",
            "PNG 数据无效或尺寸过大，请重新导出图片。"),
        ["Vector path"] = new(
            "La ruta SVG no es válida. Revisa los comandos (solo letras, números y signos).",
            "The SVG path is not valid. Check the commands (letters, numbers and signs only).",
            "矢量路径无效，请检查 SVG 命令（仅限字母、数字和符号）。"),
        ["Bounds"] = new(
            "La forma dibujada queda fuera de los límites. Reduce el trazo o céntralo.",
            "The drawn shape is outside the limits. Reduce the stroke or center it.",
            "图形超出范围，请缩小或居中。"),
        ["Face geometry"] = new(
            "La geometría del relieve no es válida. Restablece los ajustes de relieve.",
            "The relief geometry is not valid. Reset the relief settings.",
            "浮雕几何形状无效，请重置浮雕设置。"),
        // Workspace and application
        ["Library link"] = new(
            "El archivo de biblioteca es un enlace o acceso directo. Usa un archivo local normal.",
            "The library file is a link or shortcut. Use a regular local file.",
            "图标库路径是链接或快捷方式，请使用普通的本地文件。"),
        ["Library too large"] = new(
            "La biblioteca pasaría de 128 MiB y no se ha cambiado. Elimina algunos presets o iconos con imagen.",
            "The library would be larger than 128 MiB, so it was not changed. Remove some presets or icons with pictures.",
            "图标库将超过 128 MiB，因此未做更改。请删除部分带图片的预设或图标。"),
        ["Library too large. Read only."] = new(
            "La biblioteca es demasiado grande (más de 128 MiB). Se abrió en solo lectura y el archivo no se ha tocado; el historial sigue disponible.",
            "The library is too large (over 128 MiB). It opened read-only and the file was not changed; history is still available.",
            "图标库过大（超过 128 MiB），当前以只读方式打开，文件未被修改，历史记录仍可用。"),
        ["Subject.net"] = new(
            "No se puede quitar el fondo: el modelo incluido está dañado. Vuelve a instalar Cromaleta.",
            "The background cannot be removed: the included model is damaged. Reinstall Cromaleta.",
            "无法去除背景：内置模型已损坏，请重新安装 Cromaleta。"),
        ["Preferences"] = new(
            "Las preferencias guardadas no son válidas. Se usarán los valores predeterminados.",
            "The saved preferences are not valid. Default values will be used.",
            "保存的设置无效，将使用默认值。"),
        ["Library limits"] = new(
            "La biblioteca supera los límites permitidos. Reduce los elementos guardados.",
            "The library exceeds the allowed limits. Remove some saved items.",
            "图标库内容超过数量限制，请删除部分已保存的项目。"),
        ["Personal image"] = new(
            "Una imagen guardada en Mis iconos no es válida. Elimínala y vuelve a importarla.",
            "A saved image in My icons is not valid. Remove it and import it again.",
            "“我的图标”中的图片无效，请删除后重新导入。"),
        ["Library changed. Reopen the app."] = new(
            "La biblioteca cambió desde otro programa. Vuelve a abrir la aplicación.",
            "The library changed elsewhere. Reopen the app.",
            "图标库已被其他程序修改，请重新打开应用。"),
        ["La biblioteca cambió. Vuelve a abrir la aplicación."] = new(
            "La biblioteca cambió desde otro programa. Vuelve a abrir la aplicación.",
            "The library changed elsewhere. Reopen the app.",
            "图标库已被其他程序修改，请重新打开应用。"),
        ["Biblioteca dañada o bloqueada. Solo lectura. El historial sigue disponible."] = new(
            "La biblioteca está dañada o bloqueada. Se abrió en solo lectura; el historial sigue disponible.",
            "The library is damaged or locked. It opened read-only; history is still available.",
            "图标库已损坏或被占用，当前以只读方式打开，历史记录仍可用。"),
        ["Library damaged or locked. Read only. History is still available."] = new(
            "La biblioteca está dañada o bloqueada. Se abrió en solo lectura; el historial sigue disponible.",
            "The library is damaged or locked. It opened read-only; history is still available.",
            "图标库已损坏或被占用，当前以只读方式打开，历史记录仍可用。"),
        ["Max. 256 presets"] = new(
            "Ya hay 256 presets guardados. Elimina alguno antes de añadir más.",
            "There are already 256 saved presets. Remove one before adding more.",
            "最多可保存 256 个预设，请先删除一个再添加。"),
        ["1–256 presets"] = new(
            "El archivo debe contener entre 1 y 256 presets.",
            "The file must contain between 1 and 256 presets.",
            "文件必须包含 1 至 256 个预设。"),
        ["1-256 presets"] = new(
            "El archivo debe contener entre 1 y 256 presets.",
            "The file must contain between 1 and 256 presets.",
            "文件必须包含 1 至 256 个预设。"),
        ["Root"] = new(
            "No se pudo determinar la carpeta raíz de la operación. Vuelve a añadir las carpetas.",
            "The operation's root folder could not be determined. Add the folders again.",
            "无法确定操作的根文件夹，请重新添加文件夹。"),
        ["Link"] = new(
            "No se admiten enlaces o accesos directos. Usa una carpeta o archivo local normal.",
            "Links and shortcuts are not supported. Use a regular local folder or file.",
            "不支持链接或快捷方式，请使用普通的本地文件夹或文件。"),
        ["Entry already exists."] = new(
            "Ya existe una entrada de Cromaleta en el menú contextual. Quítala antes de volver a añadirla.",
            "A Cromaleta context-menu entry already exists. Remove it before adding it again.",
            "右键菜单项已存在，请先移除后再重新添加。"),
        ["La entrada ya existe."] = new(
            "Ya existe una entrada de Cromaleta en el menú contextual. Quítala antes de volver a añadirla.",
            "A Cromaleta context-menu entry already exists. Remove it before adding it again.",
            "右键菜单项已存在，请先移除后再重新添加。"),
        ["Another install owns the entry."] = new(
            "Otra instalación controla el menú contextual. Quítala o usa esa instalación.",
            "Another installation controls the context menu. Remove it or use that installation.",
            "其他版本已占用此菜单项，请移除或使用该版本。"),
        ["Otra instalación controla la entrada."] = new(
            "Otra instalación controla el menú contextual. Quítala o usa esa instalación.",
            "Another installation controls the context menu. Remove it or use that installation.",
            "其他版本已占用此菜单项，请移除或使用该版本。"),
        ["PNG / ICO / CROMAPACK / ZIP"] = new(
            "Extensión no admitida. Guarda como PNG, ICO, CROMAPACK o ZIP.",
            "Unsupported extension. Save as PNG, ICO, CROMAPACK or ZIP.",
            "不支持的扩展名，请保存为 PNG、ICO、CROMAPACK 或 ZIP。"),
        ["Transparent image"] = new(
            "La imagen es completamente transparente. Elige otra imagen con colores visibles.",
            "The image is completely transparent. Choose another image with visible colors.",
            "图片完全透明，请选择其他有色图片。"),
        ["Imagen transparente"] = new(
            "La imagen es completamente transparente. Elige otra imagen con colores visibles.",
            "The image is completely transparent. Choose another image with visible colors.",
            "图片完全透明，请选择其他有色图片。"),
        // Studio.Updates
        ["Release version"] = new("La versión publicada no es válida. Inténtalo más tarde.", "The published version is not valid. Try again later.", "发布的版本号无效，请稍后重试。"),
        ["Release asset"] = new("El paquete de la actualización no es válido. Inténtalo más tarde.", "The update package is not valid. Try again later.", "更新安装包无效，请稍后重试。"),
        ["Unexpected release"] = new("La respuesta de versiones no es la esperada. Inténtalo más tarde.", "The release response was unexpected. Try again later.", "版本服务响应异常，请稍后重试。"),
        ["Ambiguous asset"] = new("El paquete de la actualización es ambiguo. Inténtalo más tarde.", "The update asset is ambiguous. Try again later.", "更新安装包不唯一，请稍后重试。"),
        ["SHA-256"] = new("La huella SHA-256 del paquete no coincide. No se instaló; vuelve a intentarlo.", "The package SHA-256 digest does not match. Nothing was installed; try again.", "安装包的 SHA-256 校验值不匹配，未安装任何内容，请重试。"),
        ["Missing package"] = new("La versión publicada aún no tiene paquete para Windows. Prueba más tarde.", "The release has no Windows package yet. Try again later.", "该版本尚未提供 Windows 安装包，请稍后重试。"),
        ["Release redirect"] = new("La descarga intentó ir a un sitio no oficial. Se canceló por seguridad.", "The download tried to leave the official site. It was cancelled for safety.", "下载试图跳转到非官方地址，已出于安全考虑取消。"),
        ["Release length"] = new("El tamaño del paquete no coincide con el anunciado. Se canceló la descarga.", "The package size does not match the published one. The download was cancelled.", "安装包大小与公布的不一致，已取消下载。"),
        ["Package size"] = new("El paquete recibido es más grande de lo esperado. Se canceló la descarga.", "The received package is larger than expected. The download was cancelled.", "收到的安装包超出预期大小，已取消下载。"),
        ["Linked or offline installation"] = new("La instalación es un enlace o no está disponible. Usa una instalación local normal.", "The installation is a link or offline. Use a regular local installation.", "安装目录是链接或不可用，请使用普通的本地安装。"),
        ["Size"] = new("El archivo de actualización es demasiado grande o no es válido.", "The update file is too large or not valid.", "更新文件过大或无效。"),
        ["State"] = new("El estado de la actualización está dañado. Vuelve a intentarlo.", "The update state is damaged. Try again.", "更新状态已损坏，请重试。"),
        ["Empty state"] = new("No hay ninguna versión anterior guardada para recuperar.", "There is no saved previous version to restore.", "没有可恢复的已保存旧版本。"),
        ["Distribution"] = new("El archivo de distribución no es válido. Vuelve a descargar la aplicación.", "The distribution file is not valid. Download the app again.", "分发标识文件无效，请重新下载应用。"),
        ["ZIP path"] = new("El paquete contiene una ruta no permitida. No se instaló.", "The package contains a disallowed path. Nothing was installed.", "安装包包含不允许的路径，未安装任何内容。"),
        ["ZIP device"] = new("El paquete contiene un nombre de dispositivo reservado. No se instaló.", "The package contains a reserved device name. Nothing was installed.", "安装包包含保留的设备名称，未安装任何内容。"),
        ["ZIP count"] = new("El paquete contiene demasiados archivos. No se instaló.", "The package contains too many files. Nothing was installed.", "安装包文件过多，未安装任何内容。"),
        ["ZIP limits"] = new("El paquete supera los límites de tamaño o contiene enlaces. No se instaló.", "The package exceeds size limits or contains links. Nothing was installed.", "安装包超出大小限制或包含链接，未安装任何内容。"),
        ["ZIP length"] = new("Un archivo del paquete está incompleto o dañado. No se instaló.", "A file in the package is incomplete or damaged. Nothing was installed.", "安装包中的文件不完整或已损坏，未安装任何内容。"),
        ["Incomplete package"] = new("El paquete está incompleto. Vuelve a descargarlo.", "The package is incomplete. Download it again.", "安装包不完整，请重新下载。"),
        ["Changed update"] = new("El paquete cambió después de verificarlo. No se activó; vuelve a intentarlo.", "The package changed after verification. It was not activated; try again.", "安装包在验证后发生变化，未启用，请重试。"),
        ["Wrong release"] = new("La versión instalada no es la esperada. Vuelve a intentarlo.", "The installed release is not the expected one. Try again.", "已安装的版本与预期不符，请重试。"),
        ["Start"] = new("No se pudo iniciar la nueva versión. Se mantiene la actual.", "The new version could not be started. The current one is kept.", "无法启动新版本，将继续使用当前版本。"),
        ["Startup test"] = new("La nueva versión no superó la prueba de arranque. Se mantiene la actual.", "The new version failed its startup test. The current one is kept.", "新版本未通过启动测试，将继续使用当前版本。"),
        ["Stale release"] = new("La actualización ya no está disponible. Vuelve a comprobar si hay una nueva.", "The update is no longer available. Check again for a newer one.", "该更新已不可用，请重新检查更新。"),
        ["Update collision"] = new("Ya existe una carpeta de versión con ese nombre. Vuelve a intentarlo.", "A version folder with that name already exists. Try again.", "已存在同名版本文件夹，请重试。")
    };

    internal static string Category(this UiLanguage language, string value) =>
        language == UiLanguage.SimplifiedChinese ? Chinese.Name(value) : language.Say(value);
    internal static string Title(this UiLanguage language, Design design) =>
        language == UiLanguage.SimplifiedChinese ? Chinese.Title(design) : language.IsFile() && !Chinese.UserNamed(design) ? language.Say(design.English) : design.Title(language != UiLanguage.Spanish);
    internal static string Symbol(this UiLanguage language, string id) =>
        language == UiLanguage.SimplifiedChinese ? Chinese.Symbol(id) : language.Say(Catalog.Title(id, language != UiLanguage.Spanish));
    internal static string[] Labels(this UiLanguage language, string[] es, string[] en) => language switch
    {
        UiLanguage.Spanish => es,
        UiLanguage.SimplifiedChinese => Array.ConvertAll(en, Chinese.Text),
        UiLanguage.English => en,
        _ => Array.ConvertAll(en, text => language.Say(text))
    };

    // The editor and search index must agree on display names, e.g. Shape.Cut is "Chamfer".
    internal static readonly string[] Textures =
        ["Smooth", "Grain", "Stripes", "Dots", "Mesh", "Volcanic magma", "Arctic frost", "Stellar nebula", "Wood grain", "Pebbled leather", "Brushed metal", "Carbon fiber", "Boreal aurora"];
    internal static readonly string[] ShapesEs =
        ["Clásica", "Suave", "Biselada", "Tarjeta", "Personalizada", "Windows 11", "Archivador", "Sobre", "Cuaderno", "Mínima",
        "Estuche", "Portafolio", "Cartera", "Archivo", "Maletín", "Pinza", "Hebilla", "Prisma",
        "Commits", "Cremallera", "Paquete", "Espiral", "Recorte", "Kintsugi",
        "Claqueta", "Vinilo", "Polaroid", "Muestrario", "Casete", "Boceto",
        "Billete", "Tarjeta", "Cesta", "Calendario", "Planos", "Libro",
        "Terminal", "Circuito", "Servidor", "Cartucho", "Bóveda", "Nube",
        "Maletín Pro", "Postal", "Matraz", "Botánica", "Cápsula", "Origami",
        "Calculadora", "Tablilla", "Juego de geometría", "Cristalería", "Diploma", "Cartas de idioma",
        "Objetivo de cámara", "Paleta de pintor", "Sobre con billete", "Tira de película", "Lienzo", "Estuche de pinceles",
        "Caja de recetas", "Caja de herramientas", "Botiquín", "Maceta", "Pecera", "Maleta", "Fiambrera", "Cafetera",
        "Hucha", "Libro mayor", "Caja registradora", "Tarro de monedas", "Caja fuerte", "Certificado",
        "Caja de manzanas", "Carpeta de facturas", "Bola de nieve", "Paraguas", "Calabaza", "Caja de regalo", "Carta de amor", "Tarta", "Pasaporte", "Despertador", "Cañón de confeti",
        "Mochila", "Cofre del tesoro", "Tienda de campaña", "Globo aerostático", "Cohete", "Mando de juego", "Guitarra acústica", "Teclas de piano",
        "Estantería", "Brújula de latón", "Sandía", "Palomitas", "Cactus", "Tarro de miel", "Buzón", "Trofeo",
        "Gato", "Cuenco de ramen", "Telón de teatro", "En obras", "Televisor retro", "Furgoneta camper", "Velero", "Cumbre nevada"];
    internal static readonly string[] Shapes =
        ["Classic", "Soft", "Chamfer", "Card", "Custom", "Windows 11", "File box", "Envelope", "Notebook", "Minimal",
         "Vault", "Folio", "Pouch", "Tray", "Satchel", "Clip", "Buckle", "Prism",
         "Commits", "Zipper", "Parcel", "Spiral", "Crop", "Kintsugi",
         "Clapper", "Vinyl", "Polaroid", "Swatches", "Cassette", "Sketchpad",
         "Pass", "Wallet", "Basket", "Calendar", "Blueprint", "Book",
         "Terminal", "Circuit", "Server", "Cartridge", "Vault Lock", "Cloud",
         "Briefcase", "Airmail", "Lab Flask", "Botanical", "Capsule", "Origami",
         "Calculator", "Clipboard", "Geometry Kit", "Lab Glass", "Diploma", "Language Cards",
         "Camera Lens", "Paint Palette", "Cash Envelope", "Film Strip", "Canvas Easel", "Brush Roll",
         "Recipe Tin", "Toolbox", "First Aid", "Plant Pot", "Fish Tank", "Suitcase", "Lunchbox", "Coffee Maker",
         "Piggy Bank", "Ledger", "Cash Register", "Coin Jar", "Safe Box", "Certificate",
         "Apple Crate", "Invoice Folder", "Snow Globe", "Umbrella", "Pumpkin", "Gift Box", "Love Letter", "Cake Stand", "Passport", "Alarm Clock", "Party Popper",
         "Backpack", "Treasure Chest", "Camping Tent", "Hot Air Balloon", "Rocket", "Game Controller", "Acoustic Guitar", "Piano Keys",
         "Bookshelf", "Brass Compass", "Watermelon", "Popcorn", "Cactus", "Honey Pot", "Mailbox", "Trophy",
         "Cat", "Ramen Bowl", "Theater Curtain", "Road Work", "Retro TV", "Camper Van", "Sailboat", "Snowy Peak"];
}
