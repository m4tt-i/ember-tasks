namespace EmberTasks.Core.Tasks;

/// <summary>
/// Identifies one Ember Tasks task independently from its title, storage location, or owner.
/// </summary>
internal readonly record struct EmberTaskId
{
    private EmberTaskId(Guid value)
    {
        Value = value;
    }

    /// <summary>
    /// Gets the stable identifier value.
    /// </summary>
    public Guid Value { get; }

    /// <summary>
    /// Creates a new stable identifier for a task.
    /// </summary>
    public static EmberTaskId CreateNew()
    {
        return new EmberTaskId(Guid.NewGuid());
    }

    /// <summary>
    /// Creates an identifier from a previously stored value.
    /// </summary>
    public static EmberTaskId From(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(nameof(value), "A task identifier cannot be empty.");
        }

        return new EmberTaskId(value);
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return Value.ToString("D");
    }
}
