using System.IO;
using System.Windows.Controls;
using Studio.App;
using Studio.Art;
using Xunit;

namespace Studio.Core.Tests;

public sealed class PopupTests
{
    [Fact]
    public void EnterSaysYesUnlessTheButtonHasSomethingElseToDo()
    {
        Exception? bad = null;
        var thread = new Thread(() =>
        {
            try
            {
                Button yes = new(), chosen = new(), undo = new();
                bool Confirms(object? focused, bool repeated = false) => PopupKeys.Confirms(repeated, focused, yes, b => b == chosen);
                Assert.True(Confirms(null));
                Assert.True(Confirms(new TextBox()));
                Assert.True(Confirms(yes));
                Assert.True(Confirms(chosen));
                Assert.False(Confirms(undo));
                // A held key is taken from every button, and the windows do nothing with it.
                Assert.True(Confirms(undo, true));
            }
            catch (Exception ex) { bad = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA); thread.Start(); thread.Join();
        Assert.Null(bad);
    }

    [Theory]
    [InlineData(@"D:\", @"D:\Fotos", true)]
    [InlineData(@"d:/", @"D:\Fotos\2026", true)]
    [InlineData(@"D:\", @"E:\Fotos", false)]
    [InlineData(@"D:\Fotos\", @"D:\Fotos", true)]
    [InlineData(@"D:\Fotos", @"D:\Fotos2", false)]
    [InlineData(".", @"D:\Fotos", false)]
    public void LocationRulesReachWholeDrivesAndNeedAnAbsolutePath(string place, string folder, bool expected) =>
        Assert.Equal(expected, new Rule(MatchKind.Location, place, new Design()).Validate().Matches(folder, 0));

    [Fact]
    public void ARelativeLocationDoesNotDependOnWhereTheProgramStarted() =>
        Assert.False(new Rule(MatchKind.Location, ".", new Design()).Validate().Matches(Path.Combine(Environment.CurrentDirectory, "x"), 0));

    [Theory]
    [InlineData("(?=a)b")]
    [InlineData(@"(a)\1")]
    [InlineData("((a{1000}){1000}){1000}")]
    public void PatternsThatCannotBeLinearAreAWrongValue(string pattern) =>
        Assert.ThrowsAny<ArgumentException>(() => new Rule(MatchKind.Pattern, pattern, new Design()).Validate());

    [Theory]
    [InlineData("^(a+)+$")]
    [InlineData("(a|aa)+$")]
    [InlineData("(.*a){40}b")]
    [InlineData(@"(\w{1,60}\d?){3}!")]
    public void CostlyPatternsEndOnTheLongestName(string pattern) =>
        Assert.False(new Rule(MatchKind.Pattern, pattern, new Design()).Validate().Matches(@"D:\" + new string('a', 254) + "?", 0));
}
