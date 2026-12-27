namespace EmberTasks.Core.Tasks;

/// <summary>Names why a task operation was refused, without exposing technical details to players.</summary>
internal enum TaskRefusal
{
    /// <summary>The change could not be saved, and the last saved state is still in use.</summary>
    StorageFailed,

    /// <summary>The task was deleted in the meantime.</summary>
    TaskMissing,

    /// <summary>The title is empty or too long.</summary>
    InvalidTitle,

    /// <summary>Another submitted value is not valid.</summary>
    InvalidDetails,

    /// <summary>The task was already completed or reopened.</summary>
    StateChanged,

    /// <summary>The collection already contains the permitted number of tasks.</summary>
    LimitReached
}

/// <summary>Reports a refused task operation with a reason that can be shown to a player.</summary>
internal sealed class TaskRefusedException(TaskRefusal refusal, string message, Exception? innerException = null)
    : InvalidOperationException(message, innerException)
{
    /// <summary>Gets the reason for the refusal.</summary>
    public TaskRefusal Refusal { get; } = refusal;
}

/// <summary>Contains the outcome of one task operation.</summary>
/// <param name="Refusal">The reason for a refusal, or null when the operation succeeded.</param>
internal readonly record struct TaskOperationResult(TaskRefusal? Refusal)
{
    /// <summary>Gets the result of a successful operation.</summary>
    public static TaskOperationResult Success => new(null);

    /// <summary>Gets whether the operation succeeded.</summary>
    public bool Succeeded => Refusal is null;

    /// <summary>Gets the key of the translated explanation, or null when the operation succeeded.</summary>
    public string? TextKey => Refusal is { } refusal ? $"error.{refusal.ToString().ToLowerInvariant()}" : null;

    /// <summary>Gets an English explanation for chat replies, or null when the operation succeeded.</summary>
    public string? Message => Refusal switch
    {
        null => null,
        TaskRefusal.TaskMissing => "The selected task no longer exists.",
        TaskRefusal.InvalidTitle => $"A task title needs 1 to {TaskModelValidation.MaximumTitleLength} characters.",
        TaskRefusal.InvalidDetails => "The submitted task details are invalid.",
        TaskRefusal.StateChanged => "The task was already completed or reopened.",
        TaskRefusal.LimitReached =>
            $"You already have {TaskManager.MaximumPersonalServerTasks} tasks. Delete some before adding new ones.",
        _ => "The change could not be saved."
    };

    /// <summary>Translates an exception from a task operation into a reason for the player.</summary>
    public static TaskOperationResult FromException(Exception exception) => new(exception switch
    {
        TaskRefusedException refused => refused.Refusal,
        KeyNotFoundException => TaskRefusal.TaskMissing,
        ArgumentException { ParamName: "title" } => TaskRefusal.InvalidTitle,
        ArgumentException => TaskRefusal.InvalidDetails,
        _ => TaskRefusal.StorageFailed
    });
}
