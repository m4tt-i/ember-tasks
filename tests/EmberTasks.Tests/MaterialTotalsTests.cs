using EmberTasks.Core.Crafting;
using EmberTasks.Kiln.Ui;
using Xunit;

namespace EmberTasks.Tests;

public sealed class MaterialTotalsTests
{
    private const uint Resin = 10;
    private const uint Wood = 20;
    private static readonly RecipeMaterial OneResin = new(1, [new(Resin)]);
    private static readonly RecipeMaterial TwoResin = new(2, [new(Resin)]);
    private static readonly RecipeMaterial SixWood = new(6, [new(Wood)]);
    private static readonly NotedRecipe Torch = new(new(1, [OneResin]), 1);
    private static readonly NotedRecipe Chair = new(new(2, [TwoResin, SixWood]), 1, IsOnHud: false);

    [Fact]
    public void An_ingredient_can_be_enough_for_one_recipe_but_not_for_all()
    {
        // The player's example: a torch needs one resin and a chair two, but there are only two.
        var totals = new MaterialTotals([Torch, Chair], new Dictionary<uint, int> { [Resin] = 2, [Wood] = 6 });

        var need = totals.GetNeed(OneResin, 1);

        Assert.Equal(("2 / 1 (3)", MaterialSupply.EnoughForOne, 1), (need.Text, need.Supply, need.MissingForAll));
        Assert.Equal("2 / 2 (3)", totals.GetNeed(TwoResin, 1).Text);
        Assert.Equal(("6 / 6", MaterialSupply.EnoughForAll), (totals.GetNeed(SixWood, 1).Text, totals.GetNeed(SixWood, 1).Supply));
        Assert.Equal(["2 / 3", "6 / 6"], totals.All.Select(item => item.Need.Text));
    }

    [Fact]
    public void Crafts_count_and_completed_recipes_do_not()
    {
        var stock = new Dictionary<uint, int> { [Resin] = 4 };

        Assert.Equal(10, new MaterialTotals([Torch with { Crafts = 2 }, Chair with { Crafts = 4 }], stock).GetNeed(OneResin, 2).NeededByAll);
        Assert.Equal(MaterialSupply.EnoughForAll, new MaterialTotals([Torch, Chair with { IsCompleted = true }], stock).GetNeed(OneResin, 1).Supply);
        Assert.Empty(new MaterialTotals([Torch with { IsCompleted = true }], stock).All);
    }

    [Fact]
    public void Groups_of_items_and_unreadable_ingredients_stay_apart()
    {
        var anyWood = new RecipeMaterial(3, [new(Wood), new(21)], AcceptsSimilar: true);
        var unreadable = new RecipeMaterial(5, []);
        var recipes = new[] { Chair, new NotedRecipe(new(3, [anyWood, unreadable, unreadable]), 1) };

        var totals = new MaterialTotals(recipes, new Dictionary<uint, int> { [Wood] = 6 });

        Assert.Equal(5, totals.All.Count);
        Assert.Equal("6 / 3", totals.GetNeed(anyWood, 1).Text);
        Assert.Equal("? / 5", totals.GetNeed(unreadable, 1).Text);
    }

    [Fact]
    public void An_unknown_stock_is_never_enough()
    {
        var totals = new MaterialTotals([Torch, Chair], null);

        Assert.Equal(("? / 1 (3)", MaterialSupply.Missing), (totals.GetNeed(OneResin, 1).Text, totals.GetNeed(OneResin, 1).Supply));
    }

    [Fact]
    public void A_folded_recipe_names_its_greatest_shortages_in_its_only_line()
    {
        RecipeHudLine Line(int missing) => new("Resin", "9 / 1", true, Resin, missing);
        var item = new RecipeHudItem(Guid.NewGuid(), "A name that is far too long for the line", 1, true, [Line(0), Line(1), Line(30), Line(2)], IsFolded: true, ShowsShortages: true);

        var row = RecipesLayout.Create([item], line => line.Length * 8, line => line.Length * 7, 180).Rows.Single();

        Assert.Equal(MaterialSupply.EnoughForOne, item.Supply);
        Assert.Empty(row.Lines);
        Assert.Equal(["-30", "-2"], row.Shortages!.Select(shortage => shortage.Text));
        Assert.True(row.Shortages![1].Right > row.Shortages[0].TextWidth);
        Assert.True((row.Title.Length * 8) + row.Shortages[1].Right + row.Shortages[1].TextWidth + RecipesLayout.IconGap + RecipesLayout.IconSize <= 180);
        Assert.Empty(RecipesLayout.Create([item with { ShowsShortages = false }], line => line.Length, line => line.Length, 180).Rows.Single().Shortages!);
    }
}
