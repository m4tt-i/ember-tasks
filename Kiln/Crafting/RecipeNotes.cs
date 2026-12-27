using EmberTasks.Core.Crafting;
using EmberTasks.Core.Tasks;
using EmberTasks.Kiln.Runtime;
using Kiln;
using KilnUi = Kiln.Ui;

namespace EmberTasks.Kiln.Crafting;

/// <summary>
/// Notes the selected recipe of the game's crafting menus with a key and compares the ingredients with the player's items.
/// </summary>
/// <remarks>
/// The note key is by default the game's own pin key. While it notes a recipe, the game does not receive it, so that the
/// game's own pinned-recipe display stays away; the game's button still pins. Everywhere else the key reaches the game.
/// Recipes stay on this computer and are never sent to a server.
/// </remarks>
internal sealed class RecipeNotes : IDisposable
{
    private const string DefaultNoteKey = "F";
    private const long StockIntervalMilliseconds = 500;

    private readonly Func<string, string> text;
    private readonly ClientSettings settings;
    private readonly RecipeReader reader;
    private readonly NotedRecipeStore store;
    private KeyBinding noteBinding;
    private uint worldSession;
    private long nextStockReadAt;

    // Presses that arrived while the recipe was still being read.
    private uint pendingRecipeId;
    private int pendingCrafts;

    // Written on the main thread and read on the render thread; replaced as a whole and only when something changed.
    private volatile IReadOnlyDictionary<uint, int>? stock;

    /// <summary>Loads the noted recipes and registers the key. Must be called while the client mod loads.</summary>
    public RecipeNotes(string dataDirectory, Func<string, string> text, ClientSettings settings, RecipeReader reader)
    {
        this.text = text ?? throw new ArgumentNullException(nameof(text));
        this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        this.reader = reader ?? throw new ArgumentNullException(nameof(reader));
        store = new NotedRecipeStore(dataDirectory);
        noteBinding = RegisterNoteKey();
    }

    /// <summary>Gets whether the player wants to use recipes.</summary>
    public bool IsEnabled => settings.ShowsRecipes;

    /// <summary>Gets the noted recipes. Every change publishes a new list.</summary>
    public IReadOnlyList<NotedRecipe> Items => store.Items;

    /// <summary>Gets how many of each item the player carries, or null when that is unknown.</summary>
    public IReadOnlyDictionary<uint, int>? Stock => stock;

    /// <summary>Gets the name of the key that notes a recipe.</summary>
    public string KeyName => noteBinding.KeyboardKey.ToString();

    /// <summary>Returns the number of crafts and the name. Must not be kept, see <see cref="RecipeReader.GetRecipeName"/>.</summary>
    public string GetTitle(NotedRecipe item) => $"{item.Crafts} x {GetName(item)}";

    /// <inheritdoc cref="RecipeReader.GetRecipeName" />
    public string GetName(NotedRecipe item) => reader.GetRecipeName(item.Recipe.Id);

    /// <inheritdoc cref="RecipeReader.GetMaterialName" />
    public string GetMaterialName(RecipeMaterial material) => reader.GetMaterialName(material);

    /// <summary>Changes the noted recipes. Main thread only.</summary>
    public TaskOperationResult Apply(Action<NotedRecipeStore> change)
    {
        try
        {
            change(store);
            return TaskOperationResult.Success;
        }
        catch (TaskRefusedException exception)
        {
            return TaskOperationResult.FromException(exception);
        }
    }

    /// <summary>Translates the key's name after the game's language is known.</summary>
    public void RefreshKeyName()
    {
        noteBinding.Dispose();
        noteBinding = RegisterNoteKey();
    }

    /// <summary>Prepares the selected recipe and refreshes the player's stock. Main thread only.</summary>
    public void Update()
    {
        if (worldSession != Client.ClientWorldSession)
        {
            worldSession = Client.ClientWorldSession;
            pendingRecipeId = 0;
            stock = null;
            reader.Reset();
        }

        if (!IsEnabled || !Client.InGame)
        {
            pendingRecipeId = 0;
            return;
        }

        if (KilnUi.Crafting.Current is { } screen && GetSelectedRecipe(screen) is var selectedId and not 0)
        {
            // Reading starts with the selection, so that the result is usually there when the key is pressed.
            reader.Get(selectedId);
        }

        if (pendingRecipeId != 0 && reader.Get(pendingRecipeId) is { } result)
        {
            pendingRecipeId = 0;
            Note(result, pendingCrafts);
        }

        RefreshStock();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        noteBinding.Dispose();
    }

    private void RefreshStock()
    {
        var tickCount = Environment.TickCount64;

        if (tickCount < nextStockReadAt || !Items.Any(item => !item.IsCompleted))
        {
            return;
        }

        nextStockReadAt = tickCount + StockIntervalMilliseconds;
        var current = reader.ReadStock();
        var previous = stock;

        if (current is null
            || previous is null
            || current.Count != previous.Count
            || current.Any(entry => previous.GetValueOrDefault(entry.Key) != entry.Value))
        {
            stock = current;
        }
    }

    private KeyBinding RegisterNoteKey()
    {
        var binding = KeyBindings.Register(
            "ember-tasks.note-recipe",
            DefaultNoteKey,
            NoteSelectedRecipe,
            text("key.noteRecipe"),
            text("key.category"));

        // The game keeps the key unless a press notes a recipe, and a letter works on the game's own screens only with
        // the second option.
        binding.Consume = false;
        binding.OnGameScreens = true;
        return binding;
    }

    /// <summary>
    /// Returns the recipe selected in a crafting menu, or the one a production station such as a seed bed is set to.
    /// </summary>
    private static uint GetSelectedRecipe(CraftingScreen screen)
    {
        if (!screen.IsFactory)
        {
            return screen.Recipe;
        }

        return Capabilities.Is("stations.client_view") && ClientStations.Available ? ClientStations.Open?.SelectedRecipe ?? 0 : 0;
    }

    private void NoteSelectedRecipe()
    {
        // Kiln reads this right after the callback. The key has other uses outside a crafting menu.
        noteBinding.Consume = false;

        if (!IsEnabled || KilnUi.Crafting.Current is not { } screen)
        {
            return;
        }

        var recipeId = GetSelectedRecipe(screen);

        if (recipeId == 0)
        {
            if (screen.IsFactory)
            {
                Hud.Toast(text("recipes.chooseAtStation"));
            }

            return;
        }

        var result = reader.Get(recipeId);

        if (result is null)
        {
            pendingCrafts = pendingRecipeId == recipeId ? pendingCrafts + 1 : 1;
            pendingRecipeId = recipeId;
            noteBinding.Consume = !screen.IsFactory;
            return;
        }

        // A recipe that cannot be noted can still be pinned in the game. A production station has nothing to pin, so the
        // key keeps whatever use the game has for it there.
        noteBinding.Consume = result.Recipe is not null && !screen.IsFactory;
        Note(result, 1);
    }

    private void Note(RecipeReader.RecipeResult result, int crafts)
    {
        if (result.Recipe is not { } recipe)
        {
            Hud.Toast(text("recipes.unreadable"), ToastKind.Warning);
            return;
        }

        NotedRecipe? noted = null;
        var outcome = Apply(recipes => noted = recipes.Add(recipe, crafts));

        if (noted is null)
        {
            Hud.Toast(text(outcome.TextKey ?? "recipes.unreadable"), ToastKind.Warning);
            return;
        }

        nextStockReadAt = 0;
        Hud.Toast($"{text("recipes.noted")} {GetTitle(noted)}", ToastKind.Success, 2.5);
    }
}
