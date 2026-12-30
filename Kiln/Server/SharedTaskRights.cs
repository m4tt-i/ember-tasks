using EmberTasks.Core.Server;
using EmberTasks.Core.Tasks;
using Kiln;

namespace EmberTasks.Kiln.Server;

/// <summary>Decides who may share tasks with everyone, and who may change a shared one. World thread only.</summary>
/// <remarks>
/// The rules are those of shared recipes: every player may share unless the server turns that off, and changes only the own
/// entries. Players who manage shared tasks may change all of them.
/// </remarks>
internal sealed class SharedTaskRights(Func<bool> mayEveryoneShare, Action<string> log)
{
    private const string StorageKey = "ember-tasks.shared-task-owners";

    private SharedTaskOwners? owners;

    /// <summary>Loads the owners after Kiln has loaded the world's data. Unreadable data is left unchanged.</summary>
    public void Activate()
    {
        owners = null;

        if (!IsStorageReady())
        {
            return;
        }

        try
        {
            owners = new SharedTaskOwners(
                WorldData.Contains(StorageKey) ? WorldData.Get<SharedTaskOwnersDocument>(StorageKey).Restore() : new Dictionary<Guid, ulong>(),
                Save);
        }
        catch (Exception exception)
        {
            log($"Shared tasks: it could not be read who shared them, so only administrators can share and change them: {exception.Message}");
        }
    }

    /// <summary>Forgets the owners when the world stops.</summary>
    public void Deactivate() => owners = null;

    /// <summary>Returns whether a player may share tasks with everyone.</summary>
    public bool MayShare(EntityId player) => MayManage(player)
        || (owners is not null && mayEveryoneShare() && Permissions.Has(player, ServerTaskPermissions.SharedView) && GetSteamId(player) != 0);

    /// <summary>Returns whether a player may rename, reprioritize, and delete a shared task.</summary>
    public bool MayChange(EntityId player, Guid taskId) => MayManage(player)
        || (owners?.IsOwner(taskId, GetSteamId(player)) == true && Permissions.Has(player, ServerTaskPermissions.SharedView));

    /// <summary>Creates a shared task and remembers who shared it. Neither is kept when the other cannot be saved.</summary>
    public void Create(EntityId player, TaskManager manager, TaskDraft draft)
    {
        var steamId = GetSteamId(player);
        var existing = manager.Snapshot().Select(task => task.Id.Value).ToList();

        if (!MayManage(player) && owners?.HasReachedLimit(steamId, existing) != false)
        {
            throw new TaskRefusedException(TaskRefusal.LimitReached, "The player shares too many tasks.");
        }

        var task = manager.Create(draft, DateTimeOffset.UtcNow);

        if (owners is null || steamId == 0)
        {
            return;
        }

        try
        {
            owners.Add(task.Id.Value, steamId, existing);
        }
        catch (Exception exception)
        {
            manager.Delete(task.Id);
            throw new TaskRefusedException(TaskRefusal.StorageFailed, "The owner of the shared task could not be saved.", exception);
        }
    }

    private static bool MayManage(EntityId player) => Permissions.Has(player, ServerTaskPermissions.SharedManage);

    private static ulong GetSteamId(EntityId player) =>
        Capabilities.Is("kiln.players") && Players.Available && Players.Find(player)?.SteamId is ulong steamId ? steamId : 0;

    private static bool IsStorageReady() => Capabilities.Is("kiln.saves") && Saves.Available && Saves.WorldDataReady;

    private static void Save(IReadOnlyDictionary<Guid, ulong> changed)
    {
        if (!IsStorageReady())
        {
            throw new InvalidOperationException("The world's data is unavailable.");
        }

        WorldData.Set(StorageKey, SharedTaskOwnersDocument.Create(changed));
    }
}
