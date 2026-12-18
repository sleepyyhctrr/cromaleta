namespace Studio.Core;

// Builds pre-filled feedback links. Nothing is sent: the user reviews and publishes the text on GitHub.
// Only version, channel and Windows build are included. Never paths, user names or folder data.
public static class Feedback
{
    public const string Repository = "https://github.com/sleepyyhctrr/cromaleta";
    public const string StoreProductId = "9P7XBX272WJV";

    public static string Channel(bool packaged, bool portable) =>
        packaged ? "Microsoft Store" : portable ? "Portable" : "Installer";

    public static string Environment(string version, string channel, Version os) =>
        $"- Cromaleta: {version}\n- Channel: {channel}\n- Windows: {os.Major}.{os.Minor}.{os.Build}";

    public static string IssueUrl(string version, string channel, Version os)
    {
        var body = "## What happened?\n\n\n## Steps to reproduce (ideally in a new temporary folder)\n\n1. \n\n" +
                   "## Expected result\n\n\n## Environment\n\n" + Environment(version, channel, os) +
                   "\n\n<!-- Please remove personal names or paths from screenshots. Do not attach history files or backups. -->";
        return Repository + "/issues/new?labels=bug&title=" + Uri.EscapeDataString("[Bug] ") +
               "&body=" + Uri.EscapeDataString(body);
    }

    public static string IdeasUrl => Repository + "/discussions/new?category=ideas";

    public static string StoreReviewUri => "ms-windows-store://review/?ProductId=" + StoreProductId;
}
