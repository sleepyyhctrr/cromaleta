/* Cromaleta inside GNOME Files, Nemo, Caja and Thunar. One source, one small library for each.
 *
 * 1. Context menu: open in Cromaleta, Quick Paint, and a new styled folder on the empty space.
 * 2. Icons that travel. These managers keep a folder's icon in per-user metadata, by path, so a "mv", a USB drive or
 *    another account loses it. The folder itself still names its icon in .directory. When the manager shows such a
 *    folder, the metadata is written again. There is no background process.
 *
 * Only an icon made by Cromaleta (.cm-<32 hex>.png, a regular file inside the folder) is ever used. */
#include <errno.h>
#include <fcntl.h>
#include <gio/gio.h>
#include <string.h>
#include <sys/stat.h>
#include <unistd.h>

#if defined FOR_NAUTILUS
#include <nautilus-extension.h>
#define FM(name) nautilus_##name
#define FMT(name) Nautilus##name
#define FM_TYPE(name) NAUTILUS_TYPE_##name
#define MODULE(name) nautilus_module_##name
#define WINDOW_ARG
#elif defined FOR_NEMO
#include <libnemo-extension/nemo-extension-types.h>
#include <libnemo-extension/nemo-file-info.h>
#include <libnemo-extension/nemo-info-provider.h>
#include <libnemo-extension/nemo-menu-provider.h>
#include <libnemo-extension/nemo-name-and-desc-provider.h>
#define FM(name) nemo_##name
#define FMT(name) Nemo##name
#define FM_TYPE(name) NEMO_TYPE_##name
#define MODULE(name) nemo_module_##name
#define WINDOW_ARG G_GNUC_UNUSED GtkWidget *window,
#elif defined FOR_CAJA
#include <libcaja-extension/caja-extension-types.h>
#include <libcaja-extension/caja-file-info.h>
#include <libcaja-extension/caja-info-provider.h>
#include <libcaja-extension/caja-menu-provider.h>
#define FM(name) caja_##name
#define FMT(name) Caja##name
#define FM_TYPE(name) CAJA_TYPE_##name
#define MODULE(name) caja_module_##name
#define WINDOW_ARG G_GNUC_UNUSED GtkWidget *window,
#elif defined FOR_THUNAR
#include <thunarx/thunarx.h>
#define FM(name) thunarx_##name
#define FMT(name) Thunarx##name
#define FM_TYPE(name) THUNARX_TYPE_##name
#define WINDOW_ARG G_GNUC_UNUSED GtkWidget *window,
#endif

#define PROGRAM "/opt/cromaleta/Cromaleta"
#define ICON "io.github.sleepyyhctrr.cromaleta"

#if defined FOR_CAJA || defined FOR_THUNAR
#define MENU_INTERFACE FMT(MenuProviderIface)
#define INFO_INTERFACE FMT(InfoProviderIface)
#else
#define MENU_INTERFACE FMT(MenuProviderInterface)
#define INFO_INTERFACE FMT(InfoProviderInterface)
#endif

typedef struct { GObject parent; } Cromaleta;
typedef struct { GObjectClass parent; } CromaletaClass;
static GType cromaleta_type;

/* ---- Icons that travel ---- */
#ifndef FOR_THUNAR
#define CUSTOM "metadata::custom-icon"
#define SEEN "metadata::cromaleta-icon"

static gboolean managed(const char *name) {
    if (!name || strlen(name) != 40 || strncmp(name, ".cm-", 4) || strcmp(name + 36, ".png")) return FALSE;
    for (int i = 4; i < 36; i++) if (!g_ascii_isdigit(name[i]) && !(name[i] >= 'a' && name[i] <= 'f')) return FALSE;
    return TRUE;
}
static gboolean regular(int dir, const char *name) {
    struct stat s;
    return fstatat(dir, name, &s, AT_SYMLINK_NOFOLLOW) == 0 && S_ISREG(s.st_mode);
}
/* The icon that .directory names, or NULL. */
static char *declared(int dir) {
    char text[16385];
    int fd = openat(dir, ".directory", O_RDONLY | O_NOFOLLOW | O_NONBLOCK | O_CLOEXEC);
    if (fd < 0) return NULL;
    struct stat s;
    ssize_t n = fstat(fd, &s) == 0 && S_ISREG(s.st_mode) ? read(fd, text, sizeof text - 1) : -1;
    close(fd);
    if (n <= 0) return NULL;
    text[n] = 0;
    char *found = NULL, *rest = NULL;
    gboolean inside = FALSE;
    for (char *line = strtok_r(text, "\r\n", &rest); line && !found; line = strtok_r(NULL, "\r\n", &rest)) {
        if (*line == '[') inside = g_str_equal(line, "[Desktop Entry]");
        else if (inside && g_str_has_prefix(line, "Icon=./") && managed(line + 7) && regular(dir, line + 7)) found = g_strdup(line + 7);
    }
    return found;
}
static void refresh(GFile *file) {
    char *path = g_file_get_path(file);
    if (!path) return;
    int dir = open(path, O_RDONLY | O_DIRECTORY | O_NOFOLLOW | O_CLOEXEC);
    g_free(path);
    if (dir < 0) return;
    char *icon = declared(dir);
    GFileInfo *info = g_file_query_info(file, CUSTOM "," SEEN, G_FILE_QUERY_INFO_NOFOLLOW_SYMLINKS, NULL, NULL);
    if (info) {
        const char *now = g_file_info_get_attribute_string(info, CUSTOM), *seen = g_file_info_get_attribute_string(info, SEEN);
        /* Lost, or pointing to an icon that is no longer there. Any other value is the user's choice, and so is an icon
         * removed from the manager after it had been shown once. */
        gboolean broken = now && managed(now) && !regular(dir, now), changed = FALSE;
        if (icon && (broken || (!now && g_strcmp0(seen, icon))))
            changed = g_file_set_attribute_string(file, CUSTOM, icon, G_FILE_QUERY_INFO_NOFOLLOW_SYMLINKS, NULL, NULL);
        else if (!icon && broken)
            changed = g_file_set_attribute(file, CUSTOM, G_FILE_ATTRIBUTE_TYPE_INVALID, NULL, G_FILE_QUERY_INFO_NOFOLLOW_SYMLINKS, NULL, NULL);
        if (icon && (changed || !g_strcmp0(now, icon)) && g_strcmp0(seen, icon))
            g_file_set_attribute_string(file, SEEN, icon, G_FILE_QUERY_INFO_NOFOLLOW_SYMLINKS, NULL, NULL);
        /* Same dates, new notice: the manager reads the folder again and draws the icon. */
        struct timespec same[2] = { { 0, UTIME_OMIT }, { 0, UTIME_OMIT } };
        struct stat s;
        if (changed && fstat(dir, &s) == 0) { same[0] = s.st_atim; same[1] = s.st_mtim; futimens(dir, same); }
        g_object_unref(info);
    }
    g_free(icon);
    close(dir);
}
static FMT(OperationResult) update(FMT(InfoProvider) *provider, FMT(FileInfo) *item, GClosure *done, FMT(OperationHandle) **handle) {
    (void)provider; (void)done; (void)handle;
    if (FM(file_info_is_directory)(item)) {
        GFile *file = FM(file_info_get_location)(item);
        if (file) { if (g_file_is_native(file)) refresh(file); g_object_unref(file); }
    }
    return
#if defined FOR_NAUTILUS
        NAUTILUS_OPERATION_COMPLETE;
#elif defined FOR_NEMO
        NEMO_OPERATION_COMPLETE;
#else
        CAJA_OPERATION_COMPLETE;
#endif
}
#endif

/* ---- Context menu ---- */
/* Off until the user adds it in Cromaleta's settings, as on Windows. The setting is this small file. */
static gboolean wanted(void) {
    char *path = g_build_filename(g_get_user_data_dir(), "Cromaleta", "file-manager-menu", NULL);
    gboolean on = g_file_test(path, G_FILE_TEST_IS_REGULAR);
    g_free(path);
    return on;
}
static const char *word(const char *en, const char *es, const char *zh) {
    for (const char *const *l = g_get_language_names(); *l; l++) {
        if (g_str_has_prefix(*l, "es")) return es;
        if (g_str_has_prefix(*l, "zh")) return zh;
        if (g_str_has_prefix(*l, "en")) return en;
    }
    return en;
}
static void run(GObject *item, gpointer unused) {
    (void)unused;
    /* An argument vector, never a shell line. */
    g_spawn_async(NULL, g_object_get_data(item, "arguments"), NULL, G_SPAWN_DEFAULT, NULL, NULL, NULL, NULL);
}
static GList *entry(GList *list, const char *id, const char *label, const char *option, GPtrArray *paths) {
    GPtrArray *arguments = g_ptr_array_new();
    g_ptr_array_add(arguments, g_strdup(PROGRAM));
    if (option) g_ptr_array_add(arguments, g_strdup(option));
    for (guint i = 0; i < paths->len; i++) g_ptr_array_add(arguments, g_strdup(paths->pdata[i]));
    g_ptr_array_add(arguments, NULL);
    FMT(MenuItem) *item = FM(menu_item_new)(id, label, "", ICON);
    g_object_set_data_full(G_OBJECT(item), "arguments", g_ptr_array_free(arguments, FALSE), (GDestroyNotify)g_strfreev);
    g_signal_connect(item, "activate", G_CALLBACK(run), NULL);
    return g_list_append(list, item);
}
static GList *file_items(FMT(MenuProvider) *provider, WINDOW_ARG GList *files) {
    (void)provider;
    GPtrArray *paths = g_ptr_array_new_with_free_func(g_free);
    gboolean folders = files != NULL && wanted();
    for (GList *f = files; f && folders; f = f->next) {
        GFile *file = FM(file_info_get_location)(f->data);
        char *path = file ? g_file_get_path(file) : NULL;
        folders = path && FM(file_info_is_directory)(f->data) && paths->len < 64;
        if (path) g_ptr_array_add(paths, path);
        if (file) g_object_unref(file);
    }
    GList *items = NULL;
    if (folders) {
        items = entry(items, "Cromaleta::open", "Cromaleta", NULL, paths);
        if (paths->len == 1) items = entry(items, "Cromaleta::quick", "Cromaleta · Quick Paint", "--quick", paths);
    }
    g_ptr_array_unref(paths);
    return items;
}
static GList *background_items(FMT(MenuProvider) *provider, WINDOW_ARG FMT(FileInfo) *folder) {
    (void)provider;
    GFile *file = FM(file_info_get_location)(folder);
    char *path = file ? g_file_get_path(file) : NULL;
    GList *items = NULL;
    if (path && !wanted()) g_clear_pointer(&path, g_free);
    if (path) {
        GPtrArray *paths = g_ptr_array_new_with_free_func(g_free);
        g_ptr_array_add(paths, path);
        items = entry(items, "Cromaleta::new", word("New folder with Cromaleta", "Nueva carpeta con Cromaleta", "使用 Cromaleta 新建文件夹"), "--new", paths);
        g_ptr_array_unref(paths);
    }
    if (file) g_object_unref(file);
    return items;
}

static void menu_interface(gpointer interface, gpointer data) {
    (void)data;
    MENU_INTERFACE *i = interface;
#ifdef FOR_THUNAR
    i->get_folder_menu_items = background_items;
    i->get_file_menu_items = file_items;
#else
    i->get_file_items = file_items;
    i->get_background_items = background_items;
#endif
}
static void register_types(GTypeModule *module) {
    static const GTypeInfo about = { sizeof(CromaletaClass), NULL, NULL, NULL, NULL, NULL, sizeof(Cromaleta), 0, NULL, NULL };
    static const GInterfaceInfo menu = { menu_interface, NULL, NULL };
    cromaleta_type = g_type_module_register_type(module, G_TYPE_OBJECT, "CromaletaExtension", &about, 0);
    g_type_module_add_interface(module, cromaleta_type, FM_TYPE(MENU_PROVIDER), &menu);
}

#ifdef FOR_THUNAR
G_MODULE_EXPORT void thunar_extension_initialize(ThunarxProviderPlugin *plugin) {
    if (!thunarx_check_version(THUNARX_MAJOR_VERSION, 0, 0)) register_types(G_TYPE_MODULE(plugin));
}
G_MODULE_EXPORT void thunar_extension_shutdown(void) { }
G_MODULE_EXPORT void thunar_extension_list_types(const GType **types, gint *count) { *types = &cromaleta_type; *count = 1; }
#else
static void info_interface(gpointer interface, gpointer data) { (void)data; ((INFO_INTERFACE *)interface)->update_file_info = update; }
G_MODULE_EXPORT void MODULE(initialize)(GTypeModule *module) {
    static const GInterfaceInfo info = { info_interface, NULL, NULL };
    register_types(module);
    g_type_module_add_interface(module, cromaleta_type, FM_TYPE(INFO_PROVIDER), &info);
}
G_MODULE_EXPORT void MODULE(shutdown)(void) { }
G_MODULE_EXPORT void MODULE(list_types)(const GType **types, int *count) { *types = &cromaleta_type; *count = 1; }
#endif
