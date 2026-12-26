using EmberTasks.Kiln.Ui;
using Xunit;

namespace EmberTasks.Tests;

public sealed class TaskTitleLayoutTests
{
    [Theory]
    [InlineData("Short", "Short")]
    [InlineData("Collect resin and wood", "Collect|resin and|wood")]
    [InlineData("abcdefghijklmnopqrstuvwxyz", "abcdefghij|klmnopqrst|uvwxyz")]
    [InlineData("go abcdefghijklm on", "go|abcdefghij|klm on")]
    [InlineData("", "")]
    public void TitlesAreSplitToTheAvailableWidth(string title, string expectedLines)
    {
        Assert.Equal(expectedLines.Split('|'), TaskTitleLayout.Wrap(title, line => line.Length <= 10));
    }

    [Fact]
    public void WrappingEndsWhenNotEvenOneCharacterFits()
    {
        Assert.Equal(["a", "b", "🔥"], TaskTitleLayout.Wrap("ab🔥", line => line.Length == 0));
    }
}
