using Studio.Core.Platform;
using Xunit;

namespace Studio.Core.Tests;

public sealed class PlatformTests
{
    [Theory]
    [InlineData(17763, 19, false)] // Windows 10 1809
    [InlineData(18362, 19, false)] // Windows 10 1903
    [InlineData(19041, 20, false)] // Windows 10 2004
    [InlineData(19045, 20, false)] // Windows 10 22H2
    [InlineData(22000, 20, true)]  // Windows 11 21H2
    [InlineData(26100, 20, true)]  // Windows 11 24H2
    public void Windows10UsesSupportedDarkTitleBarAndSkipsWindows11Corners(int build, int darkAttribute, bool windows11)
    {
        Assert.Equal(darkAttribute, WindowsSupport.DarkTitleBarAttribute(build));
        Assert.Equal(windows11, WindowsSupport.UsesRoundedWindowCorners(build));
        Assert.Equal(windows11, WindowsSupport.IsWindows11OrLater(build));
    }
}
