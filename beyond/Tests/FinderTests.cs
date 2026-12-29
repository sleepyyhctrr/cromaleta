using System.Buffers.Binary;
using Studio.Art;
using Studio.Core.Unix;

namespace Studio.BeyondTests;

// The Finder formats are pure data, so they are checked on every system.
public sealed class FinderTests
{
    [Fact]
    public void TheForkHoldsOneIcnsResource()
    {
        var icns = FinderIcon.Icns(UnixEngine.Pictures(Painter.Ico(Catalog.All[0])));
        Assert.Equal("icns"u8, icns.AsSpan(0, 4));
        Assert.Equal(icns.Length, BinaryPrimitives.ReadInt32BigEndian(icns.AsSpan(4)));
        int at = 8, pictures = 0;
        while (at < icns.Length)
        {
            Assert.True(icns.AsSpan(at + 8).StartsWith((ReadOnlySpan<byte>)[137, 80, 78, 71]));
            at += BinaryPrimitives.ReadInt32BigEndian(icns.AsSpan(at + 4)); pictures++;
        }
        Assert.Equal((icns.Length, 5), (at, pictures));

        // Walk the fork as the Resource Manager does.
        var fork = FinderIcon.Fork(icns);
        int I(int o) => BinaryPrimitives.ReadInt32BigEndian(fork.AsSpan(o));
        short S(int o) => BinaryPrimitives.ReadInt16BigEndian(fork.AsSpan(o));
        int data = I(0), map = I(4);
        Assert.Equal((256, map - 256, fork.Length - map), (data, I(8), I(12)));
        int types = map + S(map + 24);
        Assert.Equal(0, S(types));
        Assert.Equal("icns"u8, fork.AsSpan(types + 2, 4));
        Assert.Equal(0, S(types + 6));
        int reference = types + S(types + 8);
        Assert.Equal(-16455, S(reference));
        Assert.Equal(-1, S(reference + 2));
        int resource = data + (I(reference + 4) & 0xFFFFFF);
        Assert.Equal(icns.Length, I(resource));
        Assert.Equal(icns, fork.AsSpan(resource + 4, icns.Length).ToArray());
        Assert.Equal(fork.Length, map + S(map + 26));
    }

    [Fact]
    public void OnlyTheIconBitOfTheFolderChanges()
    {
        Assert.False(FinderIcon.HasFlag(null));
        var labelled = new byte[32]; labelled[9] = 0x0C; labelled[20] = 7;
        var on = FinderIcon.WithFlag(labelled, true)!;
        Assert.True(FinderIcon.HasFlag(on));
        Assert.Equal((0x04, 0x0C, 7), (on[8], on[9], on[20]));
        Assert.Equal(labelled, FinderIcon.WithFlag(on, false));
        Assert.Null(FinderIcon.WithFlag(FinderIcon.WithFlag(null, true), false));
    }
}
