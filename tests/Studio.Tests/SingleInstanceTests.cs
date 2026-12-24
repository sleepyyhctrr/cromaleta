using Studio.App.Platform;
using System.IO;
using Xunit;

namespace Studio.Core.Tests;

public sealed class SingleInstanceTests
{
    [Fact]
    public void LaterLaunchesHandTheirFoldersToTheFirstInstance()
    {
        // This process becomes the first instance, relays folders through the real
        // per-user pipe with validated messages, and releases the mutex afterwards.
        Assert.True(SingleInstance.Acquire());
        var relayed = new List<string[]>();
        var arrived = new AutoResetEvent(false);
        try
        {
            SingleInstance.Serve(folders => { relayed.Add(folders); arrived.Set(); });
            string first = Directory.CreateTempSubdirectory("Cromaleta-relay-").FullName;
            string second = Directory.CreateTempSubdirectory("Cromaleta-relay-").FullName;
            try
            {
                // Non-folder arguments are dropped; existing folders are relayed as-is.
                Assert.True(SingleInstance.Forward([first, "not-a-folder", second]));
                Assert.True(arrived.WaitOne(TimeSpan.FromSeconds(10)));
                Assert.Equal([first, second], relayed[^1]);
                // A plain second launch signals the window without any folders.
                Assert.True(SingleInstance.Forward([]));
                Assert.True(arrived.WaitOne(TimeSpan.FromSeconds(10)));
                Assert.Equal([], relayed[^1]);
            }
            finally { Directory.Delete(first, true); Directory.Delete(second, true); }
        }
        finally
        {
            SingleInstance.Release();
            // Unblock the server thread so the test host can exit cleanly.
            SingleInstance.Forward([]);
        }
    }

    [Fact]
    public void ASilentClientDoesNotKeepLaterLaunchesOutAndALongSelectionArrivesWhole()
    {
        Assert.True(SingleInstance.Acquire());
        var relayed = new System.Collections.Concurrent.BlockingCollection<string[]>();
        var root = Directory.CreateTempSubdirectory("Cromaleta-relay-").FullName;
        try
        {
            SingleInstance.Serve(relayed.Add);
            using var silent = new System.IO.Pipes.NamedPipeClientStream(".", SingleInstance.PipeName,
                System.IO.Pipes.PipeDirection.Out, System.IO.Pipes.PipeOptions.CurrentUserOnly);
            silent.Connect(10_000);

            // More than 64 folders, one of them ending in a space that is part of its name.
            string[] folders = [.. Enumerable.Range(0, 99).Select(i => Directory.CreateDirectory(Path.Combine(root, "n" + i)).FullName),
                Directory.CreateDirectory(Path.Combine(root, "wide\u3000")).FullName];
            Assert.True(SingleInstance.Forward(folders));

            Assert.True(relayed.TryTake(out var received, TimeSpan.FromSeconds(10)));
            Assert.Equal(folders, received);
        }
        finally
        {
            SingleInstance.Release();
            SingleInstance.Forward([]);
            Directory.Delete(root, true);
        }
    }
}
