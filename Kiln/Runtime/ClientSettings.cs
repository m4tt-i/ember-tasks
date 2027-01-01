using System.Text.Json;
using EmberTasks.Configuration;
using EmberTasks.Core.Storage;
using EmberTasks.Core.Tasks;
using Kiln;

namespace EmberTasks.Kiln.Runtime;

/// <summary>Names the parts of the window and the HUD that can be shown separately.</summary>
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
/// Makes the player's settings and the switches of the task window available to drawing code.
/// </summary>
/// <remarks>
/// Values may be read from any thread. The settings are changed on Kiln's settings page; the switches apply at once and are
/// stored in a file of their own.
/// </remarks>
internal sealed class ClientSettings
{
    private readonly ModConfig<EmberTasksClientConfiguration> configuration;
    private readonly DisplayChoiceStore choices;
    private readonly Action<string> log;
    private readonly Lock readLock = new();
    private volatile bool usesPriorities;
    private volatile bool pinsNewTasks;
    private volatile bool startsTaskWithEnter;
    private volatile bool offersRemoveCompleted;
    private volatile bool scrollsHudWithWheel;
#if KILN_1
    private volatile HudControl hudControl;
    private volatile bool usesSharedHudKey;
#endif
    private volatile bool showsHudEffects;
    private volatile bool playsHudSounds;
    private volatile bool showsHudHeadings;
    private volatile bool logsRuntimeDiagnostics;
    private volatile bool countsBaseChests;
    private volatile HudIngredients hudIngredients;
    private volatile float hudSheetOpacity;
    private volatile float hudTextScale = 1;
    private volatile HudBackground hudBackground;
    private volatile IReadOnlySet<HudSection> enabledSections = new HashSet<HudSection>();
    private volatile IReadOnlySet<HudSection> hudSections = new HashSet<HudSection>();

    /// <summary>Reads the settings and follows changes made in Kiln's settings page. Must be called on Kiln's tick thread.</summary>
    /// <param name="configuration">The settings.</param>
    /// <param name="choices">The switches of the task window.</param>
    /// <param name="log">Writes to the mod's log.</param>
    public ClientSettings(
        ModConfig<EmberTasksClientConfiguration> configuration,
        DisplayChoiceStore choices,
        Action<string> log)
    {
        this.configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        this.choices = choices ?? throw new ArgumentNullException(nameof(choices));
        this.log = log ?? throw new ArgumentNullException(nameof(log));

        if (choices.IsNew)
        {
            TakeOverEarlierSettings();
        }

        Read();
        configuration.Changed += _ => Read();
    }

    /// <summary>Gets whether pinned tasks are shown on the HUD.</summary>
    public bool IsHudEnabled => !choices.IsChosen(DisplayChoice.HideHud);

    /// <summary>Gets whether the task window hides completed tasks.</summary>
    public bool ShowsOpenTasksOnly => choices.IsChosen(DisplayChoice.OpenOnly);

    /// <summary>Gets whether priorities are shown and can be changed.</summary>
    public bool UsesPriorities => usesPriorities;

    /// <summary>Gets whether tasks created in the task window are pinned at once.</summary>
    public bool PinsNewTasks => pinsNewTasks;

    /// <summary>Gets whether Enter starts a new task in the task window.</summary>
    public bool StartsTaskWithEnter => startsTaskWithEnter;

    /// <summary>Gets whether the task window offers to remove all completed personal tasks.</summary>
    public bool OffersRemoveCompleted => offersRemoveCompleted;

    /// <summary>Gets how entries on the HUD are ticked off while the HUD key is held. Kiln 0.2 offers only the pointer.</summary>
#if KILN_1
    public HudControl HudControl => hudControl;

    /// <summary>Gets whether the HUD also takes part in Kiln's shared HUD key.</summary>
    public bool UsesSharedHudKey => usesSharedHudKey;
#else
    public HudControl HudControl => HudControl.Pointer;
#endif

    /// <summary>Gets whether the mouse wheel scrolls the HUD while a pointer is shown for it.</summary>
    public bool ScrollsHudWithWheel => scrollsHudWithWheel;

    /// <summary>Gets whether the chests of the player's base count for noted recipes.</summary>
    public bool CountsBaseChests => countsBaseChests;

    /// <summary>Gets how the HUD shows the ingredients of recipes.</summary>
    public HudIngredients HudIngredients => hudIngredients;

    /// <summary>Gets whether entries on the HUD light up when they are done, fade in, and glide.</summary>
    public bool ShowsHudEffects => showsHudEffects;

    /// <summary>Gets whether a sound plays when an entry on the HUD is done.</summary>
    public bool PlaysHudSounds => playsHudSounds;

    /// <summary>Gets whether every group on the HUD has a heading instead of a line above it.</summary>
    public bool ShowsHudHeadings => showsHudHeadings;

    /// <summary>Gets whether changes of the runtime are written to the log.</summary>
    public bool LogsRuntimeDiagnostics => logsRuntimeDiagnostics;

    /// <summary>Gets how opaque the HUD's black background is, from 0 to 1.</summary>
    public float HudSheetOpacity => hudSheetOpacity;

    /// <summary>Gets what is drawn behind the texts on the HUD.</summary>
    public HudBackground HudBackground => hudBackground;

    /// <summary>Gets how large the contents of the HUD are, where 1 is the normal size.</summary>
    public float HudTextScale => hudTextScale;

    /// <summary>Gets the sections the player wants to use at all. The others are hidden everywhere.</summary>
    public IReadOnlySet<HudSection> EnabledSections => enabledSections;

    /// <summary>Gets the sections the HUD shows. Every change publishes a new set.</summary>
    public IReadOnlySet<HudSection> HudSections => hudSections;

    /// <summary>Shows or hides the HUD.</summary>
    public void ToggleHud() => Toggle(DisplayChoice.HideHud);

    /// <summary>Shows or hides one section on the HUD. The pins of its entries are kept.</summary>
    public void ToggleHudSection(HudSection section) => Toggle(GetHideChoice(section));

    /// <summary>Shows or hides completed tasks in the task window.</summary>
    public void ToggleOpenTasksOnly() => Toggle(DisplayChoice.OpenOnly);

    private static DisplayChoice GetHideChoice(HudSection section) => section switch
    {
        HudSection.Personal => DisplayChoice.HidePersonalTasksOnHud,
        HudSection.World => DisplayChoice.HideWorldTasksOnHud,
        HudSection.SharedRecipes => DisplayChoice.HideSharedRecipesOnHud,
        _ => DisplayChoice.HideRecipesOnHud
    };

    private void Toggle(DisplayChoice choice)
    {
        choices.Toggle(choice);
        Read();
        Client.Post(SaveChoices);
    }

    private bool TrySaveChoices()
    {
        try
        {
            choices.Save();
            return true;
        }
        catch (TaskRefusedException exception)
        {
            log($"{exception.Message} They are kept until the game is closed.");
            return false;
        }
    }

    private void SaveChoices() => TrySaveChoices();

    private void Read()
    {
        // The settings page and the window may change something at the same time.
        lock (readLock)
        {
            var values = configuration.Value;
            usesPriorities = values.Tasks.UsePriorities;
            pinsNewTasks = values.Tasks.PinNewTasks;
            startsTaskWithEnter = values.Tasks.NewTaskWithEnter;
            offersRemoveCompleted = values.Tasks.OfferRemoveCompleted;
#if KILN_1
            hudControl = values.Hud.HudControl;
            usesSharedHudKey = values.Hud.UseSharedHudKey;
#endif
            scrollsHudWithWheel = values.Hud.ScrollHudWithWheel;
            countsBaseChests = values.Recipes.CountBaseChests;
            hudIngredients = values.Recipes.HudIngredients;
            showsHudEffects = values.Hud.ShowHudEffects;
            playsHudSounds = values.Hud.PlayHudSounds;
            showsHudHeadings = values.Hud.ShowHudHeadings;
            logsRuntimeDiagnostics = values.Troubleshooting.EnableRuntimeDiagnostics;
            hudSheetOpacity = values.Hud.HudParchmentOpacity / 100f;
            hudBackground = values.Hud.HudBackground;
            hudTextScale = values.Hud.HudTextSize / 100f;

            var enabled = new HashSet<HudSection>();

            void AddIf(bool isEnabled, HudSection section)
            {
                if (isEnabled)
                {
                    enabled.Add(section);
                }
            }

            AddIf(values.Tasks.ShowTasks && values.Tasks.ShowPersonalTasks, HudSection.Personal);
            AddIf(values.Tasks.ShowTasks && values.Tasks.ShowSharedTasks, HudSection.World);
            AddIf(values.Recipes.ShowRecipes && values.Recipes.ShowPersonalRecipes, HudSection.Recipes);
            AddIf(values.Recipes.ShowRecipes && values.Recipes.ShowSharedRecipes, HudSection.SharedRecipes);
            enabledSections = enabled;
            hudSections = enabled.Where(section => !choices.IsChosen(GetHideChoice(section))).ToHashSet();
        }
    }

    /// <summary>Takes over what the player set in a version before 0.8.18. The file with the choices marks that it was done.</summary>
    private void TakeOverEarlierSettings()
    {
        try
        {
            ConfigFile file = configuration;

            if (!File.Exists(file.FilePath))
            {
                return;
            }

            var (earlierSettings, earlierChoices) = EarlierClientSettings.Read(File.ReadAllText(file.FilePath));

            foreach (var choice in earlierChoices)
            {
                choices.Toggle(choice);
            }

            // Without the mark, later changes of the player would be replaced again after the next start.
            if (!TrySaveChoices())
            {
                return;
            }

            foreach (var (path, value) in earlierSettings)
            {
                if (!file.TrySet(path, value, out var error))
                {
                    log($"The earlier setting {path} could not be taken over: {error}");
                }
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            log($"Earlier settings could not be read: {exception.Message}");
        }
    }
}
