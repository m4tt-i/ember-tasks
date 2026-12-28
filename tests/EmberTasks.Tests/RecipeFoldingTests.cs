using EmberTasks.Kiln.Ui;
using Xunit;

namespace EmberTasks.Tests;

public sealed class RecipeFoldingTests
{
    private static readonly Guid Recipe = Guid.NewGuid();

    [Fact]
    public void A_recipe_folds_up_when_it_is_ready_and_opens_when_something_is_missing()
    {
        var folding = new RecipeFolding();
        Assert.True(folding.IsOpen(Recipe, isReady: false));
        Assert.False(folding.IsOpen(Recipe, isReady: true));
        Assert.True(folding.IsOpen(Recipe, isReady: false));
    }

    [Fact]
    public void A_ready_recipe_that_was_opened_folds_up_again_the_next_time()
    {
        var folding = new RecipeFolding();
        folding.Toggle(Recipe, isReady: true);
        Assert.True(folding.IsOpen(Recipe, isReady: true));

        Assert.True(folding.IsOpen(Recipe, isReady: false));
        Assert.False(folding.IsOpen(Recipe, isReady: true));
    }

    [Fact]
    public void A_recipe_closed_by_the_player_stays_closed()
    {
        var folding = new RecipeFolding();
        folding.Toggle(Recipe, isReady: false);
        Assert.False(folding.IsOpen(Recipe, isReady: false));
        Assert.False(folding.IsOpen(Recipe, isReady: true));
        Assert.False(folding.IsOpen(Recipe, isReady: false));

        folding.Toggle(Recipe, isReady: false);
        Assert.True(folding.IsOpen(Recipe, isReady: false));
    }
}
