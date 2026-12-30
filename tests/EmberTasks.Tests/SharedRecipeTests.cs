using System.Text.Json;
using EmberTasks.Core.Crafting;
using EmberTasks.Kiln.Crafting;
using EmberTasks.Kiln.Networking;
using EmberTasks.Kiln.Runtime;
using EmberTasks.Kiln.Ui;
using Kiln;
using Kiln.TestKit;
using Xunit;

namespace EmberTasks.Tests;

public sealed class SharedRecipeTests
{
    private const ulong Ada = 76561198000000001;
    private const ulong Ben = 76561198000000002;
    private const string StorageKey = "ember-tasks.shared-recipes";

    private static readonly RecipeDetails Torch = new(1, [new(2, [new(10)]), new(5, [new(20), new(21, 2)], AcceptsSimilar: true)]);
    private static readonly Guid Home = Guid.NewGuid();
    private static readonly Guid Farm = Guid.NewGuid();

    [Fact]
    public void An_open_recipe_is_shared_once_per_base_and_a_completed_one_starts_again()
    {
        var list = new SharedRecipeList([], _ => { });

        Assert.Null(list.Share(Torch, 3, [Home], Ada));
        Assert.Equal("recipes.alreadyShared", list.Share(Torch, 1, [Home], Ben));
        Assert.Null(list.Share(Torch, 1, [Guid.NewGuid()], Ben));

        Assert.Equal("recipes.alreadyShared", list.Share(Torch, 1, [Farm, Home], Ben));

        var first = list.Items[0];
        Assert.Null(list.SetCompleted(first.Id, true));
        Assert.Null(list.Share(Torch, 7, [Home], Ben));

        Assert.Equal(2, list.Items.Count);
        Assert.Null(list.Find(first.Id));
        Assert.Equal((7, Ben, false), (list.Items[1].Crafts, list.Items[1].SharedBy, list.Items[1].IsCompleted));
    }

    [Fact]
    public void Crafts_and_the_number_of_shared_recipes_are_limited()
    {
        var list = new SharedRecipeList([], _ => { });
        list.Share(Torch, int.MaxValue, [Home], Ada);
        var id = list.Items[0].Id;

        Assert.Equal(NotedRecipeStore.MaximumCrafts, list.Items[0].Crafts);
        list.ChangeCrafts(id, int.MinValue);
        Assert.Equal(1, list.Items[0].Crafts);
        Assert.Equal("recipes.sharedMissing", list.ChangeCrafts(Guid.NewGuid(), 1));

        for (var number = 1; number < SharedRecipeList.MaximumRecipesPerPlayer; number++)
        {
            Assert.Null(list.Share(Torch, 1, [Guid.NewGuid()], Ada));
        }

        Assert.Equal("recipes.sharedLimit", list.Share(Torch, 1, [Guid.NewGuid()], Ada));
        Assert.Null(list.Share(Torch, 1, [Guid.NewGuid()], Ben));
    }

    [Fact]
    public void A_failed_save_keeps_the_previous_list()
    {
        var list = new SharedRecipeList([], _ => throw new IOException());

        Assert.Equal("error.storagefailed", list.Share(Torch, 1, [Home], Ada));
        Assert.Empty(list.Items);
    }

    [Fact]
    public void A_document_of_a_newer_version_or_without_ingredients_is_refused()
    {
        SharedRecipe valid = new(Guid.NewGuid(), Torch, 1, [Home], Ada);

        Assert.Equal(valid, Assert.Single(SharedRecipesDocument.Create([valid]).Restore()));
        Assert.Empty(Assert.Single(SharedRecipesDocument.Create([valid with { BaseIds = null! }]).Restore()).BaseIds);
        Assert.Throws<InvalidDataException>(() => new SharedRecipesDocument { Version = 2, Recipes = [valid] }.Restore());
        Assert.Throws<InvalidDataException>(() => SharedRecipesDocument.Create([valid with { Recipe = null! }]).Restore());
        Assert.Throws<InvalidDataException>(() => SharedRecipesDocument.Create([valid, valid]).Restore());
    }

    [Fact]
    public void The_longest_list_fits_one_message()
    {
        // The game's own recipes stay well below 12 ingredients.
        var materials = Enumerable.Repeat(new SharedRecipeMaterial(uint.MaxValue, 9999, true, int.MaxValue), 12).ToArray();
        var recipes = Enumerable.Range(0, SharedRecipeList.MaximumRecipes)
            .Select(_ => new SharedRecipeEntry(Guid.NewGuid(), uint.MaxValue, 999, false, true, materials, [.. Enumerable.Range(0, BaseStockReader.MaximumChosenBases).Select(_ => Guid.NewGuid())])).ToArray();
        var reply = new SharedRecipeReply(true, true, true, new string('x', 200), recipes);

        var json = JsonSerializer.SerializeToUtf8Bytes(reply, EmberTasksNetworkJsonContext.Default.SharedRecipeReply);

        Assert.True(json.Length < SharedRecipeNetwork.MaximumMessageBytes, $"{json.Length} bytes");
        Assert.Equal(materials[0], JsonSerializer.Deserialize(json, EmberTasksNetworkJsonContext.Default.SharedRecipeReply)!.Recipes[0].Materials[0]);
    }

    [Fact]
    public void Players_change_only_their_own_shared_recipes_but_may_complete_all()
    {
        using var kiln = new KilnHarness();
        var mod = kiln.Load<EmberTasks.EmberTasksMod>();
        kiln.Step();
        var ada = kiln.Players.Join("Ada", Ada).Entity;
        var ben = kiln.Players.Join("Ben", Ben).Entity;
        kiln.Step();
        SharedRecipe shared = new(Guid.NewGuid(), Torch, 2, [Home], Ada);

        kiln.As(mod, () =>
        {
            WorldData.Set(StorageKey, SharedRecipesDocument.Create([shared]));
            var service = CreateService(everyoneMayShare: false);
            service.Activate();

            Assert.True(service.Handle(ada, new(SharedRecipeAction.List), isHost: false).Recipes[0].CanChange);
            var forBen = service.Handle(ben, new(SharedRecipeAction.List), isHost: false);
            Assert.Equal((true, false, true, false), (forBen.IsAvailable, forBen.CanShare, forBen.CanComplete, forBen.Recipes[0].CanChange));

            Assert.NotNull(service.Handle(ben, new(SharedRecipeAction.Remove, shared.Id), isHost: false).Message);
            Assert.NotNull(service.Handle(ben, new(SharedRecipeAction.ChangeCrafts, shared.Id, Crafts: 1), isHost: false).Message);
            Assert.Equal("recipes.mayNotShare", service.Handle(ben, new(SharedRecipeAction.Share, RecipeId: 1, Crafts: 1), isHost: false).Message);
            Assert.NotNull(service.Handle(ben, new((SharedRecipeAction)99, shared.Id), isHost: false).Message);
            Assert.NotNull(service.Handle(ben, new(SharedRecipeAction.SetBases, shared.Id, BaseIds: [Farm]), isHost: false).Message);

            // The kit has no bases, so even the owner cannot choose one, and the recipe keeps its own.
            var unknownBase = service.Handle(ada, new(SharedRecipeAction.SetBases, shared.Id, BaseIds: [Farm]), isHost: false);
            Assert.Equal("recipes.shareInBase", unknownBase.Message);
            Assert.Equal([Home], unknownBase.Recipes[0].BaseIds);
            Assert.True(service.Handle(ben, new(SharedRecipeAction.Complete, shared.Id), isHost: false).Recipes[0].IsCompleted);
            Assert.Equal(5, service.Handle(ada, new(SharedRecipeAction.ChangeCrafts, shared.Id, Crafts: 3), isHost: false).Recipes[0].Crafts);

            var reloaded = CreateService(everyoneMayShare: true);
            reloaded.Activate();
            var afterRestart = reloaded.Handle(ben, new(SharedRecipeAction.List), isHost: false);
            Assert.True(afterRestart.CanShare);
            Assert.Equal((5, true), (afterRestart.Recipes[0].Crafts, afterRestart.Recipes[0].IsCompleted));
            Assert.Empty(reloaded.Handle(ada, new(SharedRecipeAction.Remove, shared.Id), isHost: false).Recipes);
        });
    }

    [Fact]
    public void Stored_recipes_of_a_newer_version_are_left_unchanged()
    {
        using var kiln = new KilnHarness();
        var mod = kiln.Load<EmberTasks.EmberTasksMod>();
        kiln.Step();
        var ada = kiln.Players.Join("Ada", Ada).Entity;
        kiln.Step();

        kiln.As(mod, () =>
        {
            WorldData.Set(StorageKey, new SharedRecipesDocument { Version = 2, Recipes = [] });
            var service = CreateService(everyoneMayShare: true);
            service.Activate();

            Assert.False(service.Handle(ada, new(SharedRecipeAction.Share, RecipeId: 1, Crafts: 1), isHost: true).IsAvailable);
            Assert.Equal(2, WorldData.Get<SharedRecipesDocument>(StorageKey).Version);
        });
    }

    [Fact]
    public void Only_a_new_entry_of_the_player_confirms_that_a_recipe_was_shared()
    {
        // The player's own entry follows the shared one from then on, so a mistake would connect it with someone else's.
        SharedRecipeEntry Entry(uint recipeId, bool canChange = true, bool isCompleted = false) => new(Guid.NewGuid(), recipeId, 1, isCompleted, canChange, [], []);
        SharedRecipeReply Reply(params SharedRecipeEntry[] entries) => new(true, true, true, null, entries);
        var earlier = Entry(1);
        var shared = Entry(1);
        HashSet<Guid> known = [earlier.Id];

        Assert.Null(SharedRecipes.FindNewEntry(Reply(), 1, known));
        Assert.Null(SharedRecipes.FindNewEntry(Reply(earlier, Entry(2), Entry(1, canChange: false), Entry(1, isCompleted: true)), 1, known));
        Assert.Same(shared, SharedRecipes.FindNewEntry(Reply(earlier, shared), 1, known));
    }

    [Fact]
    public void The_log_tells_mirrored_recipes_from_those_of_others()
    {
        var mirrored = new SharedRecipeEntry(Guid.NewGuid(), 1, 3, false, true, [], []);
        var other = new SharedRecipeEntry(Guid.NewGuid(), 2, 1, true, false, [], []);
        NotedRecipe[] noted = [new(new RecipeDetails(1, []), 3, SharedId: mirrored.Id), new(new RecipeDetails(2, []), 1)];

        Assert.Equal("none in this world", SharedRecipes.Describe(new(true, true, true, null, []), noted));
        Assert.Equal(
            "2 in this world, sent to every player who may see them: 0x00000001 open, mirrored in this player's own list; "
            + "0x00000002 completed, only among the shared recipes",
            SharedRecipes.Describe(new(true, true, true, null, [mirrored, other]), noted));
    }

    [Fact]
    public void A_request_of_an_older_client_names_no_bases()
    {
        var request = JsonSerializer.Deserialize(
            $$"""{"RequestId":"{{Guid.NewGuid()}}","ItemIds":[1]}""",
            EmberTasksNetworkJsonContext.Default.BaseStockRequest)!;

        Assert.Null(request.BaseIds);
        Assert.Equal([1u], request.ItemIds);
    }

    [Fact]
    public void A_world_with_many_flame_altars_fits_one_message()
    {
        var bases = Enumerable.Range(0, BaseStockReader.MaximumListedBases)
            .Select(_ => new BaseEntry(Guid.NewGuid(), [Guid.NewGuid(), Guid.NewGuid()], new string('ä', BaseStockReader.MaximumNameLength), false)).ToArray();

        var json = JsonSerializer.SerializeToUtf8Bytes(new BaseListReply(true, bases), EmberTasksNetworkJsonContext.Default.BaseListReply);

        Assert.True(json.Length < SharedRecipeNetwork.MaximumMessageBytes, $"{json.Length} bytes");
    }

    [Fact]
    public void Shared_recipes_follow_the_own_ones_on_the_hud_below_one_heading()
    {
        RecipeHudItem Item(bool isShared) => new(Guid.NewGuid(), "Torch", 1, true, [new("Resin", "1 / 2", false)], isShared);

        var rows = RecipesLayout.Create([Item(false), Item(true), Item(true)], line => line.Length, line => line.Length, 160).Rows;

        Assert.Equal([false, true, false], rows.Select(row => row.HasHeading));
        Assert.True(rows[1].Top >= rows[0].Top + rows[0].Height + PinnedTasksLayout.ScopeHeadingHeight);
        Assert.False(RecipesLayout.Create([Item(true)], line => line.Length, line => line.Length, 160).Rows[0].HasHeading);
    }

    [Fact]
    public void Without_headings_recipes_start_at_the_top_and_shared_names_leave_space_for_the_people()
    {
        RecipeHudItem Item(bool isShared) => new(Guid.NewGuid(), new string('a', 40), 1, true, [], isShared, HasSharedMark: isShared);

        var rows = RecipesLayout.Create([Item(false), Item(true)], line => line.Length * 8, line => line.Length, 160, showsHeadings: false).Rows;

        Assert.Equal(PinnedTasksLayout.Padding, rows[0].Top);
        Assert.Equal(rows[0].Top + rows[0].Height + PinnedTasksLayout.RowGap + PinnedTasksLayout.SeparatorHeight, rows[1].Top);
        Assert.True(rows[1].Title.Length * 8 <= 160 - PinnedTasksLayout.SharedMarkWidth);
        Assert.True(rows[0].Title.Length > rows[1].Title.Length);
    }

    [Fact]
    public void The_common_list_adds_up_open_shared_recipes_without_counting_chests_twice()
    {
        SharedRecipeEntry Entry(int crafts, bool isCompleted, params SharedRecipeMaterial[] materials) =>
            new(Guid.NewGuid(), 1, crafts, isCompleted, false, materials, []);

        var totals = SharedMaterialTotals.Create(
        [
            Entry(2, false, new(10, 3, false, 5), new(20, 1, false, 9), new(0, 1, false, null)),
            Entry(1, false, new(10, 4, false, 8), new(10, 1, true, 8), new(0, 1, false, null)),
            Entry(9, true, new SharedRecipeMaterial(10, 4, false, 8))
        ]);

        Assert.Equal(["8 / 10", "? / 2", "? / 1", "9 / 2", "8 / 1"], totals.Select(item => item.Need.Text));
        Assert.Empty(SharedMaterialTotals.Create([Entry(1, true, new SharedRecipeMaterial(10, 1, false, 1))]));
    }

    [Fact]
    public void A_row_identifier_leads_back_to_its_recipe()
    {
        // The HUD ticks a noted recipe off by the identifier of its row.
        Assert.Equal(0xFEDC1234u, BitConverter.ToUInt32(LocalTasksWindow.CreateRowId(0xFEDC1234).ToByteArray()));
    }

    private static SharedRecipeService CreateService(bool everyoneMayShare) => new(
        new BaseStockReader(() => true, () => true, _ => { }),
        new PlayerTexts((_, key, _) => key),
        () => everyoneMayShare,
        _ => { });
}
