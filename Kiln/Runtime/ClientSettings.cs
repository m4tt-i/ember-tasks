using EmberTasks.Configuration;
using EmberTasks.Core.Tasks;
using Kiln;

namespace EmberTasks.Kiln.Runtime;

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

    /// <summary>Gets the priorities the HUD shows. Every change publishes a new set.</summary>
    public IReadOnlySet<TaskPriority> HudPriorities => hudPriorities;

    /// <summary>Shows or hides the HUD.</summary>
    public void ToggleHud()
    {
        isHudEnabled = !isHudEnabled;
        Save("showPinnedTasksHud", isHudEnabled);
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
