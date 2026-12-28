using EmberTasks.Configuration;
using EmberTasks.Core.Tasks;
using Kiln;

namespace EmberTasks.Kiln.Runtime;

/// <summary>Names the parts of the HUD that can be shown separately.</summary>
internal enum HudSection
{
    /// <summary>Personal tasks, on this computer or on a server.</summary>
    Personal,

    /// <summary>World tasks, or the shared tasks of a server.</summary>
    World,

    /// <summary>Noted recipes.</summary>
    Recipes,

    /// <summary>Recipes shared by the players of a world.</summary>
    SharedRecipes
}

/// <summary>
/// Makes the player's display settings available to drawing code and saves changes made in the game.
/// </summary>
/// <remarks>Values may be read from any thread. A change applies at once and is saved as soon as Kiln allows it.</remarks>
internal sealed class ClientSettings
{
    private readonly ModConfig<EmberTasksClientConfiguration> configuration;
    private readonly Action<Action> postToTickThread;
    private volatile bool isHudEnabled;
    private volatile bool showsOpenTasksOnly;
    private volatile bool showsRecipes;
    private volatile bool showsHudEffects;
    private volatile bool logsRuntimeDiagnostics;
    private volatile bool countsBaseChests;
    private volatile float hudSheetOpacity;
    private volatile IReadOnlySet<HudSection> hudSections = new HashSet<HudSection>();
    private volatile IReadOnlySet<TaskPriority> hudPriorities = new HashSet<TaskPriority>();

    /// <summary>Reads the settings and follows changes made in Kiln's settings page.</summary>
    public ClientSettings(ModConfig<EmberTasksClientConfiguration> configuration, Action<Action> postToTickThread)
    {
        this.configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        this.postToTickThread = postToTickThread ?? throw new ArgumentNullException(nameof(postToTickThread));
        Read();
        configuration.Changed += _ => Read();
    }

    /// <summary>Gets whether pinned tasks are shown on the HUD.</summary>
    public bool IsHudEnabled => isHudEnabled;

    /// <summary>Gets whether the task window hides completed tasks.</summary>
    public bool ShowsOpenTasksOnly => showsOpenTasksOnly;

    /// <summary>Gets whether recipes can be noted and are shown.</summary>
    public bool ShowsRecipes => showsRecipes;

    /// <summary>Gets whether the chests of the player's base count for noted recipes.</summary>
    public bool CountsBaseChests => countsBaseChests;

    /// <summary>Gets whether entries on the HUD light up when they are done, fade in, and glide.</summary>
    public bool ShowsHudEffects => showsHudEffects;

    /// <summary>Gets whether changes of the runtime are written to the log.</summary>
    public bool LogsRuntimeDiagnostics => logsRuntimeDiagnostics;

    /// <summary>Gets how opaque the HUD's parchment is, from 0 to 1.</summary>
    public float HudSheetOpacity => hudSheetOpacity;

    /// <summary>Gets the sections the HUD shows. Every change publishes a new set.</summary>
    public IReadOnlySet<HudSection> HudSections => hudSections;

    /// <summary>Gets the priorities the HUD shows. Every change publishes a new set.</summary>
    public IReadOnlySet<TaskPriority> HudPriorities => hudPriorities;

    /// <summary>Shows or hides the HUD.</summary>
    public void ToggleHud()
    {
        isHudEnabled = !isHudEnabled;
        Save("showPinnedTasksHud", isHudEnabled);
    }

    /// <summary>Shows or hides one section on the HUD. The pins of its entries are kept.</summary>
    public void ToggleHudSection(HudSection section)
    {
        var changed = new HashSet<HudSection>(hudSections);
        var isShown = !changed.Remove(section);

        if (isShown)
        {
            changed.Add(section);
        }

        hudSections = changed;
        Save(
            section switch
            {
                HudSection.Personal => "showPersonalTasksOnHud",
                HudSection.World => "showWorldTasksOnHud",
                HudSection.SharedRecipes => "showSharedRecipesOnHud",
                _ => "showRecipesOnHud"
            },
            isShown);
    }

    /// <summary>Shows or hides completed tasks in the task window.</summary>
    public void ToggleOpenTasksOnly()
    {
        showsOpenTasksOnly = !showsOpenTasksOnly;
        Save("showOpenTasksOnly", showsOpenTasksOnly);
    }

    private void Read()
    {
        var values = configuration.Value;
        isHudEnabled = values.ShowPinnedTasksHud;
        showsOpenTasksOnly = values.ShowOpenTasksOnly;
        showsRecipes = values.ShowRecipes;
        countsBaseChests = values.CountBaseChests;
        showsHudEffects = values.ShowHudEffects;
        logsRuntimeDiagnostics = values.EnableRuntimeDiagnostics;
        hudSheetOpacity = values.HudParchmentOpacity / 100f;

        var sections = new HashSet<HudSection>();

        if (values.ShowPersonalTasksOnHud)
        {
            sections.Add(HudSection.Personal);
        }

        if (values.ShowWorldTasksOnHud)
        {
            sections.Add(HudSection.World);
        }

        if (values.ShowRecipesOnHud)
        {
            sections.Add(HudSection.Recipes);
        }

        if (values.ShowSharedRecipesOnHud)
        {
            sections.Add(HudSection.SharedRecipes);
        }

        hudSections = sections;

        var priorities = new HashSet<TaskPriority>();

        if (values.ShowLowPriorityOnHud)
        {
            priorities.Add(TaskPriority.Low);
        }

        if (values.ShowNormalPriorityOnHud)
        {
            priorities.Add(TaskPriority.Normal);
        }

        if (values.ShowHighPriorityOnHud)
        {
            priorities.Add(TaskPriority.High);
        }

        hudPriorities = priorities;
    }

    private void Save(string key, bool value)
    {
        // Settings may only be saved on Kiln's tick thread, which is not always the client's main thread.
        Client.Post(() =>
        {
            if (Game.IsTickThread)
            {
                configuration.Set(key, value);
            }
            else
            {
                postToTickThread(() => configuration.Set(key, value));
            }
        });
    }
}
