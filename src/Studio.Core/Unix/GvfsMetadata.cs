using System.Runtime.InteropServices;

namespace Studio.Core.Unix;

/// <summary>Per-user metadata that GNOME Files, Nemo, Caja and Thunar read. Optional: without GLib, GVfs or
/// a desktop session the engine works with the files inside the folder alone.</summary>
internal static class GvfsMetadata
{
    // The first three managers resolve a relative value inside the folder, so it survives a rename.
    internal const string Icon = "metadata::custom-icon";
    static readonly nint Gio = Load("libgio-2.0.so.0"), Object = Load("libgobject-2.0.so.0"), Glib = Load("libglib-2.0.so.0");
    static nint Load(string name) => OperatingSystem.IsLinux() && NativeLibrary.TryLoad(name, out var handle) ? handle : 0;

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate nint NewForPath(nint path);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate nint Writable(nint file, nint cancel, out nint error);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate nint Lookup(nint list, nint name);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate nint Query(nint file, nint names, int flags, nint cancel, out nint error);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate nint GetString(nint info, nint name);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int SetValue(nint file, nint name, int type, nint value, int flags, nint cancel, out nint error);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate void Release(nint target);
    static T? Bind<T>(nint library, string name) where T : Delegate =>
        library != 0 && NativeLibrary.TryGetExport(library, name, out var address) ? Marshal.GetDelegateForFunctionPointer<T>(address) : null;

    static readonly NewForPath? newForPath = Bind<NewForPath>(Gio, "g_file_new_for_path");
    static readonly Writable? writable = Bind<Writable>(Gio, "g_file_query_writable_namespaces");
    static readonly Lookup? lookup = Bind<Lookup>(Gio, "g_file_attribute_info_list_lookup");
    static readonly Release? releaseList = Bind<Release>(Gio, "g_file_attribute_info_list_unref");
    static readonly Query? query = Bind<Query>(Gio, "g_file_query_info");
    static readonly GetString? getString = Bind<GetString>(Gio, "g_file_info_get_attribute_string");
    static readonly SetValue? setValue = Bind<SetValue>(Gio, "g_file_set_attribute");
    static readonly Release? unref = Bind<Release>(Object, "g_object_unref"), freeError = Bind<Release>(Glib, "g_error_free");
    static readonly bool Bound = newForPath != null && writable != null && lookup != null && releaseList != null && query != null && getString != null && setValue != null && unref != null && freeError != null;
    static readonly Lock Gate = new();
    internal static bool Installed => Bound;

    static T With<T>(string path, Func<nint, T> use)
    {
        nint text = Marshal.StringToCoTaskMemUTF8(path), file = newForPath!(text);
        try { return use(file); }
        finally { unref!(file); Marshal.FreeCoTaskMem(text); }
    }
    static T Named<T>(string name, Func<nint, T> use)
    {
        nint text = Marshal.StringToCoTaskMemUTF8(name);
        try { return use(text); } finally { Marshal.FreeCoTaskMem(text); }
    }

    internal static bool Supported(string folder)
    {
        if (!Bound || string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DBUS_SESSION_BUS_ADDRESS")) &&
            !File.Exists($"{Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR")}/bus")) return false;
        lock (Gate) return With(folder, file =>
        {
            nint list = writable!(file, 0, out nint error);
            if (error != 0) freeError!(error);
            if (list == 0) return false;
            try { return Named("metadata", name => lookup!(list, name)) != 0; } finally { releaseList!(list); }
        });
    }
    internal static string? Get(string folder, string attribute = Icon)
    {
        lock (Gate) return With(folder, file => Named(attribute, name =>
        {
            nint info = query!(file, name, 1, 0, out nint error);
            if (error != 0) { freeError!(error); throw new IOException("Desktop metadata is unavailable."); }
            try { return Marshal.PtrToStringUTF8(getString!(info, name)); } finally { unref!(info); }
        }));
    }
    internal static void Set(string folder, string? value, string attribute = Icon)
    {
        lock (Gate)
            With(folder, file => Named(attribute, name =>
            {
                nint text = value == null ? 0 : Marshal.StringToCoTaskMemUTF8(value);
                try
                {
                    // Type 1 is a string. Type 0 removes the attribute.
                    int ok = setValue!(file, name, value == null ? 0 : 1, text, 1, 0, out nint error);
                    if (error != 0) freeError!(error);
                    return ok != 0 ? true : throw new IOException("Desktop metadata is unavailable.");
                }
                finally { Marshal.FreeCoTaskMem(text); }
            }));
    }
}
