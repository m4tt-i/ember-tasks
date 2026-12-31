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
/// Recipes stay on this computer unless the player shares one (<see cref="SharedRecipes"/>). Counting chests sends a server only the identifiers of the needed items. Those noted on a server form a list of their own.
/// </remarks>
internal sealed class RecipeNotes : IDisposable
{
    private const string DefaultNoteKey = "F";
    private const long StockIntervalMilliseconds = 500;

    // How long the notice about a noted recipe waits for the name of a recipe from another mod.
    private const long NameWaitMilliseconds = 1000;

    private readonly Func<string, string> text;
    private readonly ClientSettings settings;
    private readonly RecipeReader reader;
    private readonly BaseStock baseStock;
    private readonly string dataDirectory;
    private volatile NotedRecipeStore store;

    // Null in the player's own worlds, and empty on a server that sent no identifier.
    private volatile string? serverId;
    private KeyBinding noteBinding;
    private uint worldSession;
    private long nextStockReadAt;

    // Presses that arrived while the recipe was still being read.
    private uint pendingRecipeId;
    private int pendingCrafts;
    private PendingReturn? pendingReturn;
    private (uint RecipeId, int Crafts, long ExpiresAt)? pendingNotice;

    // Written on the main thread and read on the render thread; replaced as a whole and only when something changed.
    private volatile IReadOnlyDictionary<uint, int>? stock;
    private IReadOnlyDictionary<uint, int>? carried;
    private volatile TotalsSource? totals;

    /// <summary>Loads the noted recipes and registers the key. Must be called while the client mod loads.</summary>
    public RecipeNotes(string dataDirectory, Func<string, string> text, ClientSettings settings, RecipeReader reader, BaseStock baseStock)
    {
        this.text = text ?? throw new ArgumentNullException(nameof(text));
        this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        this.reader = reader ?? throw new ArgumentNullException(nameof(reader));
        this.baseStock = baseStock ?? throw new ArgumentNullException(nameof(baseStock));
        this.dataDirectory = dataDirectory ?? throw new ArgumentNullException(nameof(dataDirectory));
        store = new NotedRecipeStore(dataDirectory);
        noteBinding = RegisterNoteKey();
    }

    /// <summary>Gets whether the player wants to note recipes.</summary>
    public bool IsEnabled => settings.EnabledSections.Contains(HudSection.Recipes);

    /// <summary>Gets the text key of the heading above the recipes.</summary>
    public string TitleKey => serverId is null ? "recipes.title" : "recipes.serverTitle";

    /// <summary>Gets the noted recipes of the current place. Every change publishes a new list.</summary>
    public IReadOnlyList<NotedRecipe> Items => store.Items;

    /// <summary>
    /// Gets how many of each item the player carries, together with the chests of the base if they are counted. Null
    /// when the player's own items are unknown.
    /// </summary>
    public IReadOnlyDictionary<uint, int>? Stock => stock;

    /// <summary>Gets what all open noted recipes need together. The same object is returned until something changes.</summary>
    public MaterialTotals Totals
    {
        get
        {
            var items = Items;
            var stockNow = stock;

            if (totals is not { } current || !ReferenceEquals(current.Items, items) || !ReferenceEquals(current.Stock, stockNow))
            {
                totals = current = new TotalsSource(items, stockNow, new MaterialTotals(items, stockNow));
            }

            return current.Totals;
        }
    }

    /// <summary>Gets whether <see cref="Stock"/> contains chests.</summary>
    public bool CountsChests => baseStock.Counts is not null;

    /// <summary>Contains the totals and what they were calculated from.</summary>
    private sealed record TotalsSource(IReadOnlyList<NotedRecipe> Items, IReadOnlyDictionary<uint, int>? Stock, MaterialTotals Totals);

    /// <summary>Gets or sets what is told that a recipe was noted: its state before, or null, and the one after.</summary>
    public Action<NotedRecipe?, NotedRecipe>? Noted { get; set; }

    /// <summary>Gets the name of the key that notes a recipe.</summary>
    public string KeyName => noteBinding.KeyboardKey.ToString();

    /// <summary>Returns the number of crafts and the name. Must not be kept, see <see cref="RecipeReader.GetRecipeName"/>.</summary>
    public string GetTitle(uint recipeId, int crafts) => $"{crafts} x {GetName(recipeId)}";

    /// <inheritdoc cref="RecipeReader.GetRecipeName" />
    public string GetName(uint recipeId) => reader.GetRecipeName(recipeId);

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
            pendingReturn = null;
            pendingNotice = null;
            stock = null;
            carried = null;
            baseStock.Reset();
            reader.Reset();
        }

        SelectStore();
        ShowPendingNotice();

        if (!IsEnabled || !Client.InGame)
        {
            pendingRecipeId = 0;
            pendingReturn?.Done(false);
            pendingReturn = null;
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

        if (pendingReturn is { } returned && reader.Get(returned.RecipeId) is { } details)
        {
            pendingReturn = null;
            returned.Done(AddAgain(details, returned));
        }

        RefreshStock();
    }

    /// <summary>Contains a shared recipe that the player takes back.</summary>
    private sealed record PendingReturn(uint RecipeId, int Crafts, bool IsOnHud, Action<bool> Done);

    /// <summary>Notes a recipe as soon as its ingredients are known. Main thread only.</summary>
    /// <param name="isOnHud">Whether it is shown on the HUD.</param>
    /// <param name="done">Called later with whether the recipe was noted.</param>
    public void AddWhenRead(uint recipeId, int crafts, bool isOnHud, Action<bool> done)
    {
        pendingReturn?.Done(false);
        reader.Forget(recipeId);
        pendingReturn = new PendingReturn(recipeId, crafts, isOnHud, done);
    }

    private bool AddAgain(RecipeReader.RecipeResult result, PendingReturn returned)
    {
        if (!Note(result, returned.Crafts))
        {
            return false;
        }

        if (!returned.IsOnHud && Items.Any(item => item.Recipe.Id == returned.RecipeId && item.IsOnHud))
        {
            Apply(recipes => recipes.ToggleOnHud(returned.RecipeId));
        }

        return true;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        noteBinding.Dispose();
    }

    /// <summary>Uses the list of the server the player joined, or the one of the player's own worlds.</summary>
    private void SelectStore()
    {
        var current = !Client.IsRemote ? null
            : Capabilities.Is("kiln.net") ? Network.ServerAdvert?.ServerId ?? string.Empty
            : string.Empty;

        if (current == serverId)
        {
            return;
        }

        pendingRecipeId = 0;
        store = new NotedRecipeStore(dataDirectory, current);
        serverId = current;
    }

    private void RefreshStock()
    {
        var tickCount = Environment.TickCount64;

        if (tickCount < nextStockReadAt || !Items.Any(item => !item.IsCompleted))
        {
            return;
        }

        nextStockReadAt = tickCount + StockIntervalMilliseconds;
        var carriedNow = reader.ReadStock();

        if (settings.CountsBaseChests)
        {
            if (!ItemStock.AreSame(carried, carriedNow))
            {
                baseStock.RefreshSoon();
            }

            baseStock.Update(Items);
        }
        else if (baseStock.Counts is not null)
        {
            baseStock.Reset();
        }

        carried = carriedNow;
        var current = ItemStock.Combine(carriedNow, baseStock.Counts);

        if (!ItemStock.AreSame(stock, current))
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
        var failedBefore = result is { Recipe: null };

        if (failedBefore)
        {
            // The game may not have been ready when the recipe was selected.
            reader.Forget(recipeId);
            result = reader.Get(recipeId);
        }

        if (result is null)
        {
            pendingCrafts = pendingRecipeId == recipeId ? pendingCrafts + 1 : 1;
            pendingRecipeId = recipeId;
            noteBinding.Consume = !screen.IsFactory && !failedBefore;
            return;
        }

        // A recipe that cannot be noted can still be pinned in the game. A production station has nothing to pin, so the
        // key keeps whatever use the game has for it there.
        noteBinding.Consume = result.Recipe is not null && !screen.IsFactory;
        Note(result, 1);
    }

    /// <summary>Notes a recipe and tells the player. Returns whether it worked.</summary>
    private bool Note(RecipeReader.RecipeResult result, int crafts)
    {
        if (result.Recipe is not { } recipe)
        {
            Hud.Toast(text("recipes.unreadable"), ToastKind.Warning);
            return false;
        }

        var before = Items.FirstOrDefault(item => item.Recipe.Id == recipe.Id);
        NotedRecipe? noted = null;
        var outcome = Apply(recipes => noted = recipes.Add(recipe, crafts));

        if (noted is null)
        {
            Hud.Toast(text(outcome.TextKey ?? "recipes.unreadable"), ToastKind.Warning);
            return false;
        }

        Noted?.Invoke(before, noted);
        nextStockReadAt = 0;
        baseStock.RefreshSoon();
        pendingNotice = (noted.Recipe.Id, noted.Crafts, Environment.TickCount64 + NameWaitMilliseconds);
        ShowPendingNotice();
        return true;
    }

    /// <summary>Tells the player what was noted. Names of recipes from other mods are read in the background first.</summary>
    private void ShowPendingNotice()
    {
        if (pendingNotice is not { } notice
            || (reader.FindRecipeName(notice.RecipeId) is null && Environment.TickCount64 < notice.ExpiresAt))
        {
            return;
        }

        pendingNotice = null;
        Hud.Toast($"{text("recipes.noted")} {GetTitle(notice.RecipeId, notice.Crafts)}", ToastKind.Success, 2.5);
    }
}
