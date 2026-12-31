using EmberTasks.Configuration;
using EmberTasks.Core.Runtime;
using EmberTasks.Core.Storage;
using EmberTasks.Kiln.Commands;
using EmberTasks.Kiln.Crafting;
using EmberTasks.Kiln.Networking;
using EmberTasks.Kiln.Runtime;
using EmberTasks.Kiln.Server;
using EmberTasks.Kiln.Storage;
using EmberTasks.Kiln.Ui;
using Kiln;

namespace EmberTasks;

/// <summary>
/// Initializes the minimal Ember Tasks mod foundation on supported Kiln runtimes.
/// </summary>
public sealed class EmberTasksMod : Mod
{
    private EmberTasksRuntime? lastRuntime;
    private ModConfig<EmberTasksClientConfiguration>? clientConfiguration;
    private ModConfig<EmberTasksServerConfiguration>? serverConfiguration;
    private readonly WorldTaskService worldTasks = new();
    private readonly PersonalServerTaskService personalServerTasks = new();
    private TodoCommands? todoCommands;
    private SharedTaskRights? sharedTaskRights;
    private ServerCapabilityNetwork? serverCapabilityNetwork;
    private ServerTaskSnapshotNetwork? serverTaskSnapshotNetwork;
    private ServerTaskActionNetwork? serverTaskActionNetwork;
    private BaseStockReader? baseStockReader;
    private BaseStockNetwork? baseStockNetwork;
    private SharedRecipeService? sharedRecipeService;
    private SharedRecipeNetwork? sharedRecipeNetwork;
    private SharedRecipes? sharedRecipes;
    private BaseChoice? baseChoice;
    private ServerTasksWindow? serverTasksWindow;
    private LocalTasksWindow? localTasksWindow;
    private PinnedTasksHud? pinnedTasksHud;
    private RecipesHud? recipesHud;
    private RecipeNotes? recipeNotes;
    private KeyBinding? toggleHudBinding;
    private KeyBinding? hudPointerBinding;
    private DateTimeOffset nextCapabilityRefreshAt;
    private ClientSettings? clientSettings;
    private string? keyNameLanguage;

    /// <summary>
    /// Records the available runtime environment when Kiln loads Ember Tasks.
    /// </summary>
    public override void OnLoad()
    {
        clientConfiguration = Config.Register<EmberTasksClientConfiguration>(ConfigKind.Client, "ember-tasks-client");
        serverConfiguration = Config.Register<EmberTasksServerConfiguration>(ConfigKind.Server, "ember-tasks-server");
        LogRuntimeIfChanged();
        var playerTexts = new PlayerTexts((language, key, values) => TextIn(language, key, values));
        todoCommands = new TodoCommands(worldTasks, personalServerTasks);
        todoCommands.Register();
        sharedTaskRights = new SharedTaskRights(() => serverConfiguration.Value.AllowPlayersToShareTasks, Log.Info);
        serverCapabilityNetwork = new ServerCapabilityNetwork(sharedTaskRights, Log.Info);
        serverCapabilityNetwork.Register();
        serverTaskSnapshotNetwork = new ServerTaskSnapshotNetwork(worldTasks, personalServerTasks, sharedTaskRights, Log.Info);
        serverTaskSnapshotNetwork.SnapshotReceived += RefreshServerCapabilities;
        serverTaskSnapshotNetwork.Register();
        serverTaskActionNetwork = new ServerTaskActionNetwork(worldTasks, personalServerTasks, sharedTaskRights, serverTaskSnapshotNetwork, playerTexts, Log.Info);
        serverTaskActionNetwork.Register();
        baseStockReader = new BaseStockReader(
            () => serverConfiguration.Value.AllowBaseChestCounting,
            () => serverConfiguration.Value.AllowChoosingBases,
            Log.Info);
        baseStockNetwork = new BaseStockNetwork(baseStockReader);
        baseStockNetwork.Register();
        sharedRecipeService = new SharedRecipeService(
            baseStockReader,
            playerTexts,
            () => serverConfiguration.Value.AllowPlayersToShareRecipes,
            Log.Info);
        sharedRecipeNetwork = new SharedRecipeNetwork(sharedRecipeService, baseStockReader);
        sharedRecipeNetwork.Register();
        serverTasksWindow = new ServerTasksWindow(worldTasks, personalServerTasks, playerTexts);
        serverTasksWindow.Register();

        if (Client.Available && Client.IsClient)
        {
            Client.Tick += OnClientTick;
            InitializeClientWindow();
        }
    }

    /// <summary>
    /// Records that Kiln unloaded Ember Tasks.
    /// </summary>
    public override void OnUnload()
    {
        if (Client.Available && Client.IsClient)
        {
            Client.Tick -= OnClientTick;
        }

        hudPointerBinding?.Dispose();
        hudPointerBinding = null;
        toggleHudBinding?.Dispose();
        toggleHudBinding = null;
        pinnedTasksHud?.Dispose();
        pinnedTasksHud = null;
        recipesHud = null;
        localTasksWindow?.Dispose();
        localTasksWindow = null;
        recipeNotes?.Dispose();
        recipeNotes = null;
        todoCommands?.Dispose();
        todoCommands = null;
        baseStockNetwork?.Dispose();
        baseStockNetwork = null;
        sharedRecipeNetwork?.Dispose();
        sharedRecipeNetwork = null;
        sharedRecipes = null;
        baseChoice = null;
        sharedRecipeService?.Deactivate();
        sharedRecipeService = null;
        sharedTaskRights?.Deactivate();
        sharedTaskRights = null;
        serverTaskActionNetwork?.Dispose();
        serverTaskActionNetwork = null;
        if (serverTaskSnapshotNetwork is not null)
        {
            serverTaskSnapshotNetwork.SnapshotReceived -= RefreshServerCapabilities;
        }

        serverTaskSnapshotNetwork?.Dispose();
        serverTaskSnapshotNetwork = null;
        serverCapabilityNetwork?.Dispose();
        serverCapabilityNetwork = null;
        serverTasksWindow?.Dispose();
        serverTasksWindow = null;
        worldTasks.Dispose();
        personalServerTasks.Dispose();

        if (RuntimeDiagnosticsEnabled())
        {
            Log.Info($"Ember Tasks {Context.Info.Version} unloaded.");
        }
    }

    private void OnClientTick(in TickInfo _)
    {
        LogRuntimeIfChanged();
        RefreshKeyNames();
        CheckHudKey();
        baseChoice?.Update();
        recipeNotes?.Update();
        sharedRecipes?.Update();
        serverTaskSnapshotNetwork?.RetryOverdueRequest();
        localTasksWindow?.UpdateSharedTasks();

        if (!Client.IsRemote
            || !Client.InGame
            || serverTaskSnapshotNetwork?.State != ServerTaskSnapshotState.Available
            || serverCapabilityNetwork?.IsWaitingForReply == true
            || DateTimeOffset.UtcNow < nextCapabilityRefreshAt)
        {
            return;
        }

        RefreshServerCapabilities();
    }

    private void RefreshServerCapabilities()
    {
        if (!Client.IsRemote)
        {
            return;
        }

        if (serverCapabilityNetwork?.RequestRefresh() == true)
        {
            nextCapabilityRefreshAt = DateTimeOffset.UtcNow.AddSeconds(2);
        }
    }

    private void LogRuntimeIfChanged()
    {
        if (!RuntimeDiagnosticsEnabled())
        {
            return;
        }

        var runtime = KilnRuntimeDetector.Detect();

        if (lastRuntime == runtime)
        {
            return;
        }

        lastRuntime = runtime;
        Log.Info($"Ember Tasks {Context.Info.Version} runtime changed. {runtime.Describe()}");
    }

    private bool RuntimeDiagnosticsEnabled()
    {
        return Client.Available && Client.IsClient
            ? clientConfiguration?.Value.Troubleshooting.EnableRuntimeDiagnostics == true
            : serverConfiguration?.Value.EnableRuntimeDiagnostics == true;
    }

    private void InitializeClientWindow()
    {
        if (!Ui.Available)
        {
            Log.Info($"Ember Tasks {Context.Info.Version} client UI is unavailable in this runtime.");
            return;
        }

        keyNameLanguage = Game.Language;
        var settings = clientSettings = new ClientSettings(clientConfiguration!, new DisplayChoiceStore(Context.DataDirectory), Log.Info);
        baseChoice = new BaseChoice(baseStockReader!, sharedRecipeNetwork!, Context.DataDirectory, Context.Scheduler.Post);
        recipeNotes = new RecipeNotes(
            Context.DataDirectory,
            key => Text(key),
            settings,
            new RecipeReader(Context.Scheduler.Post, key => Text(key), Log.Info),
            new BaseStock(baseStockReader!, baseStockNetwork!, baseChoice, Context.Scheduler.Post, Log.Info));
        sharedRecipes = new SharedRecipes(
            sharedRecipeService!,
            sharedRecipeNetwork!,
            settings,
            recipeNotes,
            Context.DataDirectory,
            Context.Scheduler.Post,
            Log.Info);
        localTasksWindow = new LocalTasksWindow(
            Context.DataDirectory,
            key => Text(key),
            worldTasks,
            serverCapabilityNetwork!,
            serverTaskSnapshotNetwork!,
            serverTaskActionNetwork!,
            Context.Scheduler.Post,
            settings,
            recipeNotes,
            sharedRecipes,
            baseChoice,
            Context.Info.Version);
        Log.Info($"Ember Tasks {Context.Info.Version} task window registered. Press F8 to open it.");
        InitializeHud(localTasksWindow, recipeNotes, settings);
    }

    private void InitializeHud(LocalTasksWindow window, RecipeNotes recipes, ClientSettings settings)
    {
        if (!Hud.Available)
        {
            Log.Info("The Ember Tasks HUD for pinned tasks is unavailable in this runtime.");
            return;
        }

        recipesHud = new RecipesHud(key => Text(key), recipes, sharedRecipes!, settings, Log.Info);
        pinnedTasksHud = new PinnedTasksHud(key => Text(key), window, recipesHud, settings, Log.Info);
        window.ConnectHud(GetHudHint);

        RegisterHudKeys(settings);

        // Kiln removes this subscription when the mod unloads.
        Events.On<RenderFrameEvent>(frame => pinnedTasksHud?.Draw(frame));
    }

    /// <summary>Registers the HUD keys, replacing earlier registrations.</summary>
    private void RegisterHudKeys(ClientSettings settings)
    {
        toggleHudBinding?.Dispose();
        hudPointerBinding?.Dispose();

        // Unassigned by default, so it cannot conflict with a key the player already uses.
        toggleHudBinding = KeyBindings.Register(
            "ember-tasks.toggle-hud",
            "None",
            settings.ToggleHud,
            Text("key.toggleHud"),
            Text("key.category"));

        // "Backquote" is the key left of 1 on every keyboard layout, for example ^ on a German one.
        hudPointerBinding = KeyBindings.Register(
            "ember-tasks.hud-pointer",
            "Backquote",
            () => pinnedTasksHud?.BeginControl(),
            Text("key.hudPointer"),
            Text("key.category"));
        hudPointerBinding.OnRelease = () => pinnedTasksHud?.EndControl();
    }

    /// <summary>Ends the selection on the HUD if the release of its key was lost, for example to another program.</summary>
    private void CheckHudKey()
    {
        if (hudPointerBinding is { IsDown: false })
        {
            pinnedTasksHud?.EndSelection();
        }
    }

    /// <summary>
    /// Translates the names on Kiln's key page once the game reports its language, which happens after mods are loaded.
    /// </summary>
    private void RefreshKeyNames()
    {
        if (localTasksWindow is null || keyNameLanguage == Game.Language)
        {
            return;
        }

        keyNameLanguage = Game.Language;
        localTasksWindow.RefreshKeyName();
        recipeNotes?.RefreshKeyName();

        if (pinnedTasksHud is not null)
        {
            // A held key would lose its release when its binding is replaced.
            pinnedTasksHud.EndControl();
            RegisterHudKeys(clientSettings!);
        }
    }

    /// <summary>Explains the HUD switch and names the key for ticking off.</summary>
    private string GetHudHint()
    {
        var hint = Text("hud.switchHint");

        if (hudPointerBinding is not { } binding || binding.KeyboardKey.IsNone)
        {
            return hint;
        }

        var key = binding.KeyboardKey == binding.Default ? Text("hud.defaultPointerKey") : binding.KeyboardKey.ToString();
        var usesPointer = clientSettings?.HudControl != HudControl.MouseMovement;
        return $"{hint}\n{Text(usesPointer ? "hud.pointerHint" : "hud.movementHint")} {key}";
    }

    [Subscribe]
    private void OnWorldLoaded(WorldLoadedEvent worldLoaded)
    {
        worldTasks.Activate();
        sharedTaskRights?.Activate();
        personalServerTasks.Activate();
        sharedRecipeService?.Activate();
        serverTasksWindow?.Register();
    }

    [Subscribe]
    private void OnServerStopping(ServerStoppingEvent serverStopping)
    {
        worldTasks.Deactivate();
        sharedTaskRights?.Deactivate();
        personalServerTasks.Deactivate();
        sharedRecipeService?.Deactivate();
    }
}
