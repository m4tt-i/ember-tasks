using EmberTasks.Core.Tasks;

namespace EmberTasks.Core.Storage;

/// <summary>Connects a task of the player with the shared one that everyone sees.</summary>
internal sealed record SharedTaskLink(Guid OwnId, Guid SharedId);

/// <summary>Remembers on this computer which of the player's tasks are shared.</summary>
/// <remarks>
/// A link counts only while the shared task exists in the current world, so links of deleted tasks and of other worlds do no
/// harm. Change it from one thread; <see cref="Items"/> and the static methods may be used from any thread.
/// </remarks>
internal sealed class SharedTaskLinks
{
    /// <summary>The most remembered links. The oldest ones are forgotten beyond it.</summary>
    public const int MaximumLinks = 500;

    private const string FileName = "own-shared-tasks.json";

    private readonly JsonListFile<SharedTaskLink> file;
    private volatile IReadOnlyDictionary<Guid, Guid> items = new Dictionary<Guid, Guid>();
    private List<SharedTaskLink> links;

    /// <summary>Loads the links below the supplied client-local data directory.</summary>
    public SharedTaskLinks(string dataDirectory)
    {
        file = new JsonListFile<SharedTaskLink>(dataDirectory, FileName);
        links = [.. file.Load().Where(link => link is not null).Reverse<SharedTaskLink>().DistinctBy(link => link.OwnId).Reverse().TakeLast(MaximumLinks)];
        Publish();
    }

    /// <summary>Gets the shared task of each own one. Every change publishes a new object.</summary>
    public IReadOnlyDictionary<Guid, Guid> Items => items;

    /// <summary>Connects an own task with a shared one, in place of an earlier connection.</summary>
    /// <exception cref="TaskRefusedException">The link could not be saved; the previous ones stay in use.</exception>
    public void Link(Guid ownId, Guid sharedId)
    {
        List<SharedTaskLink> changed =
        [
            .. links.Where(link => link.OwnId != ownId && link.SharedId != sharedId).TakeLast(MaximumLinks - 1),
            new SharedTaskLink(ownId, sharedId)
        ];
        file.Save(changed, "The connection with the shared task could not be saved.");
        links = changed;
        Publish();
    }

    /// <summary>Returns the shared task that belongs to an own one, or null when it is not shared in this world.</summary>
    public static T? Find<T>(IReadOnlyDictionary<Guid, Guid> links, Guid ownId, IEnumerable<T> sharedTasks, Func<T, Guid> getId)
        where T : class =>
        links.TryGetValue(ownId, out var sharedId) ? sharedTasks.FirstOrDefault(task => getId(task) == sharedId) : null;

    /// <summary>Returns the shared tasks that the player does not already see among the own ones.</summary>
    public static IReadOnlyList<T> GetOthers<T>(
        IReadOnlyDictionary<Guid, Guid> links,
        IEnumerable<Guid> ownIds,
        IReadOnlyList<T> sharedTasks,
        Func<T, Guid> getId)
    {
        var shownIds = ownIds.Where(links.ContainsKey).Select(id => links[id]).ToHashSet();
        return shownIds.Count == 0 ? sharedTasks : [.. sharedTasks.Where(task => !shownIds.Contains(getId(task)))];
    }

    private void Publish() => items = links.ToDictionary(link => link.OwnId, link => link.SharedId);
}
