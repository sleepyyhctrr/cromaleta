using System.IO;
using System.IO.Pipes;
using System.Security.Principal;
using System.Text;

namespace Studio.App.Platform;

// One main window per user. A later launch of the main edition hands its folders to the
// running instance over a local named pipe and steps aside, so several folders picked in
// Explorer end up in a single window. Quick Paint, the folder creator, probes and the
// uninstall helper are independent windows and never take the mutex.
internal static class SingleInstance
{
    // The installer only checks that this name exists. Every window holds it, including the small ones.
    internal const string RunningName = @"Local\Cromaleta.App";
    // A whole command line fits: Windows allows 32,767 characters, of up to three bytes each.
    const int MaxFolders = 8192, MaxMessage = 128 * 1024, HandshakeTimeout = 5000, ReadTimeout = 2000;
    static Mutex? gate, running;
    // An installed and a portable copy keep separate data, so each has its own main window.
    static readonly string Scope = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
        Encoding.UTF8.GetBytes(Studio.Core.Journal.DefaultRoot.ToUpperInvariant())))[..16];
    static string MutexName => @"Local\Cromaleta.Main." + Scope;

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool AllowSetForegroundWindow(int process);

    internal static void MarkRunning()
    {
        try { running ??= new Mutex(false, RunningName); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or WaitHandleCannotBeOpenedException) { }
    }

    // Same user, same machine: the SID keeps sessions and accounts apart.
    internal static string PipeName => "Cromaleta.folders." + (WindowsIdentity.GetCurrent().User?.Value ?? "user") + "." + Scope;

    // True when this process owns the single-instance mutex and should show the main window.
    internal static bool Acquire(int wait = 0)
    {
        try
        {
            var mutex = new Mutex(false, MutexName);
            try
            {
                if (!mutex.WaitOne(wait)) { mutex.Dispose(); return false; }
            }
            catch (AbandonedMutexException) { /* a crashed holder left it to us */ }
            gate = mutex;
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            return true;   // a second window is better than none
        }
    }

    // The window owns the mutex for its whole lifetime; tests release it explicitly.
    internal static void Release()
    {
        var mutex = gate;
        gate = null;
        try { mutex?.ReleaseMutex(); } catch (ApplicationException) { }
        mutex?.Dispose();
    }

    // Serve folder messages until the process ends. The callback runs on a pipe thread.
    internal static void Serve(Action<string[]> received)
    {
        var mine = gate;
        if (mine == null) return;
        new Thread(() =>
        {
            while (ReferenceEquals(gate, mine))
            {
                try
                {
                    // First instance only: a pipe made earlier by somebody else would come with their permissions.
                    using var server = new NamedPipeServerStream(PipeName, PipeDirection.In, 1, PipeTransmissionMode.Byte,
                        PipeOptions.CurrentUserOnly | PipeOptions.FirstPipeInstance | PipeOptions.Asynchronous);
                    while (ReferenceEquals(gate, mine))
                    {
                        server.WaitForConnection();
                        try
                        {
                            // A client that connects and says nothing must not keep the others out.
                            using var limit = new CancellationTokenSource(ReadTimeout);
                            var folders = Read(server, limit.Token);
                            if (folders != null) received(folders);
                            // Let the client leave first. Otherwise it could take a delivered message for a lost one.
                            Fill(server, new byte[1], limit.Token);
                        }
                        catch { /* a malformed or vanished client cannot take the window down */ }
                        server.Disconnect();
                    }
                }
                catch { Thread.Sleep(250); /* the name is taken or the pipe broke: try again, without spinning */ }
            }
        }) { IsBackground = true }.Start();
    }

    // Hand the launch arguments to the running instance. Existing folders only; anything
    // else just focuses the first window.
    // Returns false when that instance does not answer, so the caller can open its own window.
    internal static bool Forward(string[] args)
    {
        try
        {
            var folders = new List<string>();
            foreach (var raw in args)
            {
                if (folders.Count >= MaxFolders) break;
                if (!IsAbsolute(raw) || !Directory.Exists(raw)) continue;
                folders.Add(raw);
            }
            using var pipe = new NamedPipeClientStream(".", PipeName, PipeDirection.Out, PipeOptions.CurrentUserOnly);
            pipe.Connect(HandshakeTimeout);
            AllowSetForegroundWindow(-1);   // let the first window come to the front
            byte[] payload = Encoding.UTF8.GetBytes(string.Join("\n", folders));
            pipe.Write([.. BitConverter.GetBytes(payload.Length), .. payload]);
            pipe.Flush();
            pipe.WaitForPipeDrain();
            return true;
        }
        catch (Exception ex) when (ex is IOException or TimeoutException or UnauthorizedAccessException or InvalidOperationException) { return false; }
    }

    // Bounded, validated protocol: a 4-byte length, then UTF-8 lines of absolute existing
    // folders. Any violation drops the whole message.
    static string[]? Read(NamedPipeServerStream pipe, CancellationToken token)
    {
        var length = new byte[4];
        if (!Fill(pipe, length, token)) return null;
        int size = BitConverter.ToInt32(length, 0);
        if (size is < 0 or > MaxMessage) return null;
        var payload = new byte[size];
        if (!Fill(pipe, payload, token)) return null;
        var folders = new List<string>();
        var seen = new HashSet<string>();
        foreach (var path in Encoding.UTF8.GetString(payload).Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            if (folders.Count >= MaxFolders) return null;
            if (!IsAbsolute(path)) return null;
            string full;
            try { full = Path.GetFullPath(path); }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException) { return null; }
            if (!Directory.Exists(full)) return null;
            if (seen.Add(full)) folders.Add(full);
        }
        return folders.ToArray();
    }

    // Absolute in the rooted sense: "C:folder" is drive-relative and never passes.
    static bool IsAbsolute(string path) =>
        path.Length >= 3 && path[1] == ':' && path[2] is '\\' or '/';

    static bool Fill(PipeStream pipe, byte[] buffer, CancellationToken token)
    {
        int done = 0;
        while (done < buffer.Length)
        {
            int read = pipe.ReadAsync(buffer.AsMemory(done), token).AsTask().GetAwaiter().GetResult();
            if (read <= 0) return false;
            done += read;
        }
        return true;
    }
}
