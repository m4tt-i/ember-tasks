using System.Text.Json;
using EmberTasks.Core.Crafting;
using EmberTasks.Core.Tasks;
using EmberTasks.Kiln.Crafting;
using EmberTasks.Kiln.Networking;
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
    public void Chests_add_to_the_carried_items_but_never_replace_an_unknown_inventory()
    {
        var carried = new Dictionary<uint, int> { [10] = 3 };
        var stored = new Dictionary<uint, int> { [10] = 4, [20] = int.MaxValue };

        var sum = ItemStock.Combine(carried, stored)!;
        Assert.Equal((7, int.MaxValue), (sum[10], sum[20]));
        Assert.Equal(3, carried[10]);
        Assert.Same(carried, ItemStock.Combine(carried, null));
        Assert.Null(ItemStock.Combine(null, stored));
        Assert.Equal(int.MaxValue, ItemStock.Combine(new Dictionary<uint, int> { [20] = 1 }, stored)![20]);
    }

    [Fact]
    public void An_answer_contains_only_requested_items_that_exist()
    {
        var stock = new Dictionary<uint, long> { [1] = 5, [2] = 8, [3] = long.MaxValue };

        var counts = ItemStock.Select(stock, [1, 1, 3, 9]);

        Assert.Equal([(1u, 5), (3u, int.MaxValue)], counts.Select(entry => (entry.Key, entry.Value)).Order());
        Assert.True(ItemStock.AreSame(counts, new Dictionary<uint, int> { [3] = int.MaxValue, [1] = 5 }));
        Assert.False(ItemStock.AreSame(counts, new Dictionary<uint, int> { [3] = int.MaxValue, [2] = 5 }));
        Assert.False(ItemStock.AreSame(counts, null));
        Assert.True(ItemStock.AreSame(null, null));
    }

    [Fact]
    public void Only_open_recipes_request_items_and_those_on_the_hud_come_first()
    {
        NotedRecipe Recipe(uint firstItem, int items, bool isCompleted = false, bool isOnHud = true) => new(
            new(firstItem, [new(1, [.. Enumerable.Range(0, items).Select(index => new MaterialOption(firstItem + (uint)index))])]),
            1, isCompleted, isOnHud);

        Assert.Equal([1u, 2u, 100u], ItemStock.GetNeededItems([Recipe(100, 1, isOnHud: false), Recipe(50, 5, isCompleted: true), Recipe(1, 2)]));
        Assert.Equal(ItemStock.MaximumRequestedItems, ItemStock.GetNeededItems([Recipe(1, 2000)]).Length);
    }

    [Fact]
    public void The_largest_request_and_answer_about_chests_fit_one_message()
    {
        var itemIds = Enumerable.Range(0, ItemStock.MaximumRequestedItems).Select(index => uint.MaxValue - (uint)index).ToArray();
        var reply = new BaseStockReply(Guid.NewGuid(), BaseStockState.Counted, itemIds.ToDictionary(itemId => itemId, _ => int.MaxValue));

        Assert.True(JsonSerializer.SerializeToUtf8Bytes(new BaseStockRequest(Guid.NewGuid(), itemIds), EmberTasksNetworkJsonContext.Default.BaseStockRequest).Length < 30_000);
        var json = JsonSerializer.SerializeToUtf8Bytes(reply, EmberTasksNetworkJsonContext.Default.BaseStockReply);
        Assert.True(json.Length < 30_000);
        Assert.Equal(reply.Counts, JsonSerializer.Deserialize(json, EmberTasksNetworkJsonContext.Default.BaseStockReply)!.Counts);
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
    public void A_shared_recipe_is_mirrored_in_the_players_own_list()
    {
        var sharedId = Guid.NewGuid();
        var store = new NotedRecipeStore(directory);
        store.Add(Torch);
        store.Add(Chest);
        store.ToggleOnHud(1);
        store.Link(1, sharedId);

        store.Mirror(new Dictionary<Guid, (int, bool)> { [sharedId] = (7, true), [Guid.NewGuid()] = (9, true) });

        Assert.Equal([(1u, 7, true, false), (2u, 1, false, true)],
            new NotedRecipeStore(directory).Items.Select(item => (item.Recipe.Id, item.Crafts, item.IsCompleted, item.IsOnHud)));

        // It is still the same shared recipe when the player notes it again, and it stays when the shared one is gone.
        store.Add(Torch, 2);
        var before = store.Items;
        store.Mirror(new Dictionary<Guid, (int, bool)>());

        Assert.Same(before, store.Items);
        Assert.Equal((2, false, sharedId), (store.Items[0].Crafts, store.Items[0].IsCompleted, store.Items[0].SharedId!.Value));
    }

    [Fact]
    public void Every_server_has_a_list_apart_from_the_players_own_worlds()
    {
        new NotedRecipeStore(directory).Add(Torch);
        new NotedRecipeStore(directory, "srv-1").Add(Chest);
        new NotedRecipeStore(directory, "../../srv").Add(Chest);

        Assert.Equal(1u, Assert.Single(new NotedRecipeStore(directory).Items).Recipe.Id);
        Assert.Equal(2u, Assert.Single(new NotedRecipeStore(directory, "srv-1").Items).Recipe.Id);
        Assert.Empty(new NotedRecipeStore(directory, "srv-2").Items);
        Assert.Equal(3, Directory.GetFiles(directory, "noted-recipes*.json").Length);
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
            .Select(id => new RecipeHudItem(new Guid(id, 0, 0, new byte[8]), "A name that is far too long", 1, true,
                [.. Enumerable.Range(0, lineCount).Select(index => new RecipeHudLine("A long ingredient name", "1 / 20", index % 2 == 0))]))
            .ToList();

        var layout = RecipesLayout.Create(items, line => line.Length * 8, line => line.Length * 7, 160);

        Assert.NotEmpty(layout.Rows);
        Assert.Equal(recipeCount, layout.Rows.Count + layout.HiddenRecipeCount);
        Assert.True(layout.Height <= RecipesLayout.SmallestSpace, $"Height {layout.Height}");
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
        var ready = new RecipeHudItem(Guid.NewGuid(), "Torch", 1, true, [new("Resin", "5 / 2", true)]);
        var missing = ready with { Id = Guid.NewGuid(), Lines = [new("Resin", "1 / 2", false)] };

        var layout = RecipesLayout.Create([ready, missing], line => line.Length, line => line.Length, 160);

        Assert.All(layout.Rows, row => Assert.Single(row.Lines));

        var large = missing with { Lines = [.. Enumerable.Repeat(missing.Lines[0], 11)] };
        layout = RecipesLayout.Create([large, ready], line => line.Length, line => line.Length, 160);

        Assert.Equal(2, layout.Rows.Count);
        Assert.Empty(layout.Rows[1].Lines);
        Assert.True(layout.Height <= RecipesLayout.SmallestSpace);
    }

    [Fact]
    public void A_folded_recipe_shows_only_its_name_and_makes_room()
    {
        var ready = new RecipeHudItem(Guid.NewGuid(), "Torch", 1, true, [new("Resin", "5 / 2", true)]);
        var folded = ready with { Id = Guid.NewGuid(), IsFolded = true };

        var rows = RecipesLayout.Create([folded, ready], line => line.Length, line => line.Length, 160).Rows;

        Assert.Equal(2, rows.Count);
        Assert.Empty(rows[0].Lines);
        Assert.Equal(0, rows[0].HiddenLineCount);
        Assert.True(rows[0].Item.IsReady);
        Assert.Equal(RecipesLayout.IngredientLineHeight, rows[1].Height - rows[0].Height);
    }

    [Fact]
    public void A_shared_recipe_stays_visible_below_long_ones_of_the_player()
    {
        RecipeHudItem Create(bool isShared, int missing) => new(Guid.NewGuid(), "Torch", 1, true,
            [new("Resin", "5 / 2", true), .. Enumerable.Repeat(new RecipeHudLine("Wood", "1 / 2", false), missing)], isShared);

        var layout = RecipesLayout.Create([Create(false, 7), Create(true, 4)], line => line.Length, line => line.Length, 160);

        Assert.Equal(0, layout.HiddenRecipeCount);
        Assert.True(layout.Rows[1].HasHeading);
        Assert.All(layout.Rows, row => Assert.NotEmpty(row.Lines));
        Assert.All(layout.Rows, row => Assert.Equal(row.Item.Lines.Count(line => !line.IsEnough), row.Lines.Count + row.HiddenLineCount));
        Assert.True(layout.Height <= RecipesLayout.SmallestSpace);
    }

    [Fact]
    public void Space_that_is_left_shows_further_missing_ingredients_of_the_upper_recipes()
    {
        var items = Enumerable.Range(0, 5)
            .Select(_ => new RecipeHudItem(Guid.NewGuid(), "Torch", 1, true, [.. Enumerable.Repeat(new RecipeHudLine("Wood", "1 / 2", false), 4)]))
            .ToList();

        var layout = RecipesLayout.Create(items, line => line.Length, line => line.Length, 160);
        var counts = layout.Rows.Select(row => row.Lines.Count).ToList();

        Assert.Equal(0, layout.HiddenRecipeCount);
        Assert.True(counts[0] > counts[^1], string.Join(", ", counts));
        Assert.Equal(counts.OrderDescending(), counts);
        Assert.True(layout.Height + RecipesLayout.IngredientLineHeight > RecipesLayout.SmallestSpace, $"Height {layout.Height}");
        Assert.True(layout.Height <= RecipesLayout.SmallestSpace);
    }
}
