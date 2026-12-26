using EmberTasks.Kiln.Ui;
using Xunit;

namespace EmberTasks.Tests;

public sealed class ParchmentStyleTests
{
    [Theory]
    [InlineData(1080, 1, 1)]
    [InlineData(2160, 1, 2)]
    [InlineData(2160, 2, 1)]
    [InlineData(1080, 1.25, 1)]
    public void SizeFactorFollowsTheScreenAndKeepsThePlayersScale(float screenHeight, float uiScale, float expected)
    {
        Assert.Equal(expected, ParchmentStyle.CalculateSizeFactor(screenHeight, uiScale), 3);
    }

    [Theory]
    [InlineData(600, 1)]
    [InlineData(720, 1)]
    [InlineData(1080, 2)]
    [InlineData(1440, 1)]
    public void WindowAlwaysFitsTheScreen(float screenHeight, float uiScale)
    {
        var height = ParchmentStyle.WindowHeight * uiScale * ParchmentStyle.CalculateSizeFactor(screenHeight, uiScale);

        Assert.True(height <= screenHeight);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1080, 0)]
    [InlineData(float.NaN, 1)]
    public void InvalidMeasurementsKeepTheOriginalSize(float screenHeight, float uiScale)
    {
        Assert.Equal(1, ParchmentStyle.CalculateSizeFactor(screenHeight, uiScale));
    }

    [Fact]
    public void ContentsShrinkWithASmallerSheetButStayReadable()
    {
        Assert.Equal(1.2f, ParchmentStyle.CalculateContentFactor(ParchmentStyle.WindowWidth * 1.2f, 1, 1.3f), 3);
        Assert.Equal(1.04f, ParchmentStyle.CalculateContentFactor(100, 1, 1.3f), 3);
        Assert.Equal(1.3f, ParchmentStyle.CalculateContentFactor(5000, 1, 1.3f), 3);
    }

    [Theory]
    [InlineData("Holz für Türen – 500 Stück", true)]
    [InlineData("Построить мост", false)]
    [InlineData("木材を集める", false)]
    [InlineData("Boss 🔥", false)]
    public void TextWithMissingCharactersUsesTheGameFont(string text, bool expected)
    {
        Assert.Equal(expected, ParchmentStyle.IsCoveredByBundledFonts(text));
    }
}
