using Xunit;

namespace Studio.Core.Tests;

public sealed class FeedbackTests
{
    [Theory]
    [InlineData(true, false, "Microsoft Store")]
    [InlineData(true, true, "Microsoft Store")]
    [InlineData(false, true, "Portable")]
    [InlineData(false, false, "Installer")]
    public void ChannelReflectsInstallKind(bool packaged, bool portable, string expected) =>
        Assert.Equal(expected, Feedback.Channel(packaged, portable));

    [Fact]
    public void IssueUrlCarriesOnlyVersionChannelAndBuild()
    {
        var url = Feedback.IssueUrl("1.0.0", "Portable", new Version(10, 0, 26100, 1234));
        Assert.StartsWith("https://github.com/sleepyyhctrr/cromaleta/issues/new?", url);
        var body = Uri.UnescapeDataString(url[(url.IndexOf("&body=", StringComparison.Ordinal) + 6)..]);
        Assert.Contains("- Cromaleta: 1.0.0", body);
        Assert.Contains("- Channel: Portable", body);
        Assert.Contains("- Windows: 10.0.26100", body);
        Assert.DoesNotContain("1234", body);
        Assert.DoesNotContain(Environment.UserName, body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(Environment.MachineName, body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(@":\", body);
        Assert.True(url.Length < 8000);
    }

    [Fact]
    public void StoreAndIdeaLinksPointToOfficialTargets()
    {
        Assert.Equal("ms-windows-store://review/?ProductId=9P7XBX272WJV", Feedback.StoreReviewUri);
        Assert.Equal("https://github.com/sleepyyhctrr/cromaleta/discussions/new?category=ideas", Feedback.IdeasUrl);
    }
}
