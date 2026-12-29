namespace EmberTasks.Core.Storage;

/// <summary>Names what the player can switch in the task window. Nothing is chosen at first.</summary>
/// <remarks>The names are stored, so they must not change.</remarks>
internal enum DisplayChoice
{
    /// <summary>The HUD is hidden.</summary>
    HideHud,

    /// <summary>The task window hides completed entries.</summary>
    OpenOnly,

    /// <summary>The HUD hides personal tasks.</summary>
    HidePersonalTasksOnHud,

    /// <summary>The HUD hides world tasks and the shared tasks of a server.</summary>
    HideWorldTasksOnHud,

    /// <summary>The HUD hides noted recipes.</summary>
    HideRecipesOnHud,

    /// <summary>The HUD hides shared recipes.</summary>
    HideSharedRecipesOnHud
}

/// <summary>
/// Remembers on this computer what the player switched in the task window.
/// </summary>
/// <remarks>
/// These choices are not settings, because the window already has a control for each of them. The members may be used from
/// any thread, but <see cref="Save"/> only from one.
/// </remarks>
internal sealed class DisplayChoiceStore
{
    private const string FileName = "display-choices.json";

    private readonly JsonListFile<string> file;
    private readonly Lock changeLock = new();
    private volatile IReadOnlySet<string> names;

    /// <summary>Loads the choices below the supplied client-local data directory.</summary>
    public DisplayChoiceStore(string dataDirectory)
    {
        file = new JsonListFile<string>(dataDirectory, FileName);
        IsNew = !File.Exists(Path.Combine(dataDirectory, FileName));
        names = file.Load().Where(name => name is not null).ToHashSet();
    }

    /// <summary>Gets whether there was no file yet, so that choices from earlier versions can be taken over.</summary>
    public bool IsNew { get; }

    /// <summary>Reports whether something was chosen.</summary>
    public bool IsChosen(DisplayChoice choice) => names.Contains(choice.ToString());

    /// <summary>Chooses something or takes the choice back. It counts at once and is kept by <see cref="Save"/>.</summary>
    public void Toggle(DisplayChoice choice)
    {
        lock (changeLock)
        {
            var changed = names.ToHashSet();

            if (!changed.Remove(choice.ToString()))
            {
                changed.Add(choice.ToString());
            }

            names = changed;
        }
    }

    /// <summary>Saves the current choices.</summary>
    /// <exception cref="Tasks.TaskRefusedException">The choices could not be saved; they still count until the game is closed.</exception>
    public void Save() => file.Save([.. names.Order(StringComparer.Ordinal)], "The display choices could not be saved.");
}
