using System.IO.Pipes;
using System.Text;

namespace Studio.App.Platform;

// The same contract as on Windows: one main window per user, and later launches hand over their folders.
// An exclusive lock file replaces the mutex, and the named pipe is a Unix socket private to the user.
internal static class SingleInstance
{
    const int MaxFolders = 64, MaxMessage = 64 * 1024, HandshakeTimeout = 5000;
    static FileStream? gate;
    static readonly string Scope = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
        Encoding.UTF8.GetBytes(Studio.Core.Journal.DefaultRoot)))[..16];
    static string LockFile => Path.Combine(Studio.Core.Journal.DefaultRoot, ".window");
    static string PipeName => "Cromaleta." + Scope;

    internal static void MarkRunning() { }

    internal static bool Acquire(int wait = 0)
    {
        for (long end = Environment.TickCount64 + wait; ; Thread.Sleep(50))
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(LockFile)!);
                gate = new FileStream(LockFile, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
                return true;
            }
            catch (IOException) { if (Environment.TickCount64 >= end) return false; }
            catch (UnauthorizedAccessException) { return true; }   // a second window is better than none
        }
    }
    internal static void Release() { gate?.Dispose(); gate = null; }

    internal static void Serve(Action<string[]> received) => new Thread(() =>
    {
        while (gate != null)
        {
            try
            {
                using var server = new NamedPipeServerStream(PipeName, PipeDirection.In, 4, PipeTransmissionMode.Byte, PipeOptions.CurrentUserOnly);
                server.WaitForConnection();
                if (Read(server) is { } folders) received(folders);
            }
            catch { Thread.Sleep(50); /* a malformed or vanished client cannot take the window down */ }
        }
    }) { IsBackground = true }.Start();

    internal static bool Forward(string[] args)
    {
        try
        {
            var folders = args.Select(a => a.Trim()).Where(p => Path.IsPathFullyQualified(p) && !p.Contains('\n') && Directory.Exists(p)).Take(MaxFolders);
            using var pipe = new NamedPipeClientStream(".", PipeName, PipeDirection.Out, PipeOptions.CurrentUserOnly);
            pipe.Connect(HandshakeTimeout);
            byte[] payload = Encoding.UTF8.GetBytes(string.Join("\n", folders));
            pipe.Write(BitConverter.GetBytes(payload.Length));
            pipe.Write(payload);
            pipe.Flush();
            return true;
        }
        catch (Exception ex) when (ex is IOException or TimeoutException or UnauthorizedAccessException or InvalidOperationException) { return false; }
    }

    static string[]? Read(Stream pipe)
    {
        var length = new byte[4];
        pipe.ReadExactly(length);
        int size = BitConverter.ToInt32(length);
        if (size is < 0 or > MaxMessage) return null;
        var payload = new byte[size];
        pipe.ReadExactly(payload);
        var folders = Encoding.UTF8.GetString(payload).Split('\n', StringSplitOptions.RemoveEmptyEntries).Distinct().ToArray();
        return folders.Length <= MaxFolders && folders.All(p => p.Length <= 4096 && Path.IsPathFullyQualified(p) && Directory.Exists(p)) ? folders : null;
    }
}
