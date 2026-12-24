using System.Text;
using System.IO;
using Xunit;

namespace Studio.Core.Tests;

public sealed class MetadataTests
{
    static string Apply(byte[]? input)
    {
        var bytes = DesktopIni.WithIcon(input, "cm-abc.ico");
        Assert.True(bytes.AsSpan().StartsWith(Encoding.Unicode.Preamble));
        Assert.Equal(0, bytes.Length % 2);
        var text = Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
        Assert.Contains("[.ShellClassInfo]\r\nIconResource=cm-abc.ico,0", text);
        return text;
    }

    [Fact]
    public void Empty() { Apply(null); Apply([]); }

    [Theory]
    [InlineData("us-ascii", "text")]
    [InlineData("utf-8", "雪")]
    [InlineData("utf-16", "niño")]
    public void KeepsData(string name, string content)
    {
        var enc = Encoding.GetEncoding(name);
        string text = "; comment\r\n[General]\r\nKeep=" + content;
        Assert.Contains(text, Apply([.. enc.GetPreamble(), .. enc.GetBytes(text)]));
    }

    [Fact]
    public void OnlyShellKeys()
    {
        const string input = "[.shellclassinfo]\n; keep\niconresource=old.ico,0\nIconFile=old.ico\nIconIndex=3\nKeep=two\n[Other]\nIconFile=other.ico\nIconIndex=7\n";
        var text = Apply(Encoding.ASCII.GetBytes(input));
        Assert.DoesNotContain("old.ico", text);
        Assert.DoesNotContain("IconIndex=3", text);
        Assert.Contains("; keep\r\nKeep=two\r\n[Other]\r\nIconFile=other.ico\r\nIconIndex=7", text);
    }

    [Theory]
    [InlineData("\u2028")]
    [InlineData("\u2029")]
    [InlineData("\u0085")]
    [InlineData("\f")]
    public void ForeignLineBreaksAreNotSplit(string separator)
    {
        var text = $"[.ShellClassInfo]\r\nInfoTip=one{separator}two\r\n";
        Assert.Throws<InvalidDataException>(() => DesktopIni.CheckLines(Encoding.UTF8.GetBytes(text), 0));
        DesktopIni.CheckLines(Encoding.UTF8.GetBytes(text.Replace(separator, " ")), 0);
        DesktopIni.CheckLines(null, 0);
        // An ellipsis in the Western page is the byte 0x85, not a line break.
        DesktopIni.CheckLines([.. "InfoTip=a"u8, 0x85, 0xE9], 1252);
    }

    [Theory]
    [InlineData("[.ShellClassInfo]\n[Other]\n[.shellclassinfo]")]
    [InlineData("[.ShellClassInfo]\nKeep=one\0two")]
    public void RejectsAmbiguity(string text) =>
        Assert.Throws<InvalidDataException>(() => Apply(Encoding.ASCII.GetBytes(text)));
}
