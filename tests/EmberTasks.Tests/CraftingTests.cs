using EmberTasks.Core.Crafting;
using EmberTasks.Core.Tasks;
using EmberTasks.Kiln.Ui;
using Xunit;

namespace EmberTasks.Tests;

public sealed class CraftingTests : IDisposable
{
    private static readonly RecipeDetails Torch = new(1, [new(2, [new(10)]), new(5, [new(20), new(21, 2)], AcceptsSimilar: true)]);
    private static readonly RecipeDetails Chest = new(2, []);

    private readonly string directory = Path.Combine(Path.GetTempPath(), $"ember-tasks-recipes-{Guid.NewGuid():N}");

    private string RecipeFile => Path.Combine(directory, "noted-recipes.json");

    public void Dispose()
    {
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void An_ingredient_counts_the_best_single_alternative_with_the_scaling_of_the_game()
    {
        var wood = Torch.Materials[1];
        var stock = new Dictionary<uint, int> { [20] = 3, [21] = 9 };

        Assert.Equal(4, wood.CountAvailable(id => stock.GetValueOrDefault(id)));
        Assert.Equal(0, wood.CountAvailable(_ => 0));
        Assert.False(new RecipeMaterial(1, []).IsCountable);
    }

    [Fact]
    public void A_need_covers_all_crafts_and_an_unknown_stock_is_never_enough()
    {
        var material = Torch.Materials[0];

        Assert.Equal("4 / 6", MaterialNeed.Create(material, 3, new Dictionary<uint, int> { [10] = 4 }).Text);
        Assert.True(MaterialNeed.Create(material, 2, new Dictionary<uint, int> { [10] = 4 }).IsEnough);
        Assert.Equal(new MaterialNeed(null, 2), MaterialNeed.Create(material, 1, null));
        Assert.False(MaterialNeed.Create(material, 1, null).IsEnough);
        Assert.Equal("? / 1", MaterialNeed.Create(new RecipeMaterial(1, []), 1, new Dictionary<uint, int>()).Text);
    }

    [Fact]
    public void Recipes_with_their_ingredients_and_state_survive_a_restart()
    {
        var store = new NotedRecipeStore(directory);
        store.Add(Torch);
        store.Add(Chest);
        store.ChangeCrafts(1, 19);
        store.ToggleOnHud(1);
        store.SetCompleted(2, true);

        var items = new NotedRecipeStore(directory).Items;

        Assert.Equal([(1u, 20, false, false), (2u, 1, true, true)],
            items.Select(item => (item.Recipe.Id, item.Crafts, item.IsCompleted, item.IsOnHud)));
        Assert.Equal(Torch.Materials.Select(material => (material.AmountPerCraft, material.AcceptsSimilar)),
            items[0].Recipe.Materials.Select(material => (material.AmountPerCraft, material.AcceptsSimilar)));
        Assert.Equal(Torch.Materials[1].Options, items[0].Recipe.Materials[1].Options);
    }

    [Fact]
    public void Noting_a_recipe_again_raises_the_crafts_and_restarts_a_completed_one()
    {
        var store = new NotedRecipeStore(directory);

        Assert.Equal(1, store.Add(Torch).Crafts);
        Assert.Equal(2, store.Add(Torch).Crafts);
        Assert.Single(store.Items);

        store.SetCompleted(1, true);
        var restarted = store.Add(Torch);

        Assert.Equal((1, false), (restarted.Crafts, restarted.IsCompleted));
    }

    [Fact]
    public void Crafts_and_recipes_stay_within_their_limits()
    {
        var store = new NotedRecipeStore(directory);
        store.Add(Torch);
        store.ChangeCrafts(1, -5);
        Assert.Equal(1, store.Items[0].Crafts);
        store.ChangeCrafts(1, 5000);
        Assert.Equal(NotedRecipeStore.MaximumCrafts, store.Items[0].Crafts);

        for (var id = 2u; id <= NotedRecipeStore.MaximumRecipes; id++)
        {
            store.Add(new RecipeDetails(id, []));
        }

        var exception = Assert.Throws<TaskRefusedException>(() => store.Add(new RecipeDetails(5000, [])));
        Assert.Equal(TaskRefusal.LimitReached, exception.Refusal);

        store.Remove(1);
        Assert.Equal(NotedRecipeStore.MaximumRecipes - 1, new NotedRecipeStore(directory).Items.Count);
    }

    [Fact]
    public void Incomplete_entries_are_skipped_and_a_damaged_file_is_kept()
    {
        Directory.CreateDirectory(directory);
        File.WriteAllText(RecipeFile, """[null, {"Crafts": 3}, {"Recipe": {"Id": 7, "Materials": []}, "Crafts": 0}]""");
        var item = Assert.Single(new NotedRecipeStore(directory).Items);
        Assert.Equal((7u, 1), (item.Recipe.Id, item.Crafts));

        File.WriteAllText(RecipeFile, "not json");
        var store = new NotedRecipeStore(directory);
        Assert.Empty(store.Items);
        store.Add(Torch);
        Assert.Equal("not json", File.ReadAllText(RecipeFile + ".unreadable"));
    }

    [Theory]
    [InlineData(1, 30)]
    [InlineData(3, 4)]
    [InlineData(12, 1)]
    [InlineData(20, 0)]
    public void The_hud_layout_fits_the_panel_and_counts_hidden_recipes(int recipeCount, int lineCount)
    {
        var items = Enumerable.Range(1, recipeCount)
            .Select(id => new RecipeHudItem((uint)id, "A name that is far too long", 1, true,
                [.. Enumerable.Range(0, lineCount).Select(index => new RecipeHudLine("A long ingredient name", "1 / 20", index % 2 == 0))]))
            .ToList();

        var layout = RecipesLayout.Create(items, line => line.Length * 8, line => line.Length * 7, 160);

        Assert.NotEmpty(layout.Rows);
        Assert.Equal(recipeCount, layout.Rows.Count + layout.HiddenRecipeCount);
        Assert.True(layout.Height <= RecipesLayout.PanelHeight, $"Height {layout.Height}");
        Assert.All(layout.Rows, row =>
        {
            Assert.True(row.Title.Length * 8 <= 160);
            Assert.All(row.Lines, line => Assert.True(((line.Name.Length + line.Count.Length) * 7) + RecipesLayout.CountGap + RecipesLayout.IconSize + RecipesLayout.IconGap <= 160));
        });
        Assert.All(layout.Rows.Zip(layout.Rows.Skip(1)), pair => Assert.True(pair.First.Top + pair.First.Height < pair.Second.Top));
    }

    [Fact]
    public void A_ready_recipe_shows_its_ingredients_unless_space_is_short()
    {
        var ready = new RecipeHudItem(1, "Torch", 1, true, [new("Resin", "5 / 2", true)]);
        var missing = ready with { Id = 2, Lines = [new("Resin", "1 / 2", false)] };

        var layout = RecipesLayout.Create([ready, missing], line => line.Length, line => line.Length, 160);

        Assert.All(layout.Rows, row => Assert.Single(row.Lines));

        var large = missing with { Lines = [.. Enumerable.Repeat(missing.Lines[0], 9)] };
        layout = RecipesLayout.Create([large, ready], line => line.Length, line => line.Length, 160);

        Assert.Equal(2, layout.Rows.Count);
        Assert.Empty(layout.Rows[1].Lines);
        Assert.True(layout.Height <= RecipesLayout.PanelHeight);
    }
}
