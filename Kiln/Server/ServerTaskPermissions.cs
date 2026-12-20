using Kiln;

namespace EmberTasks.Kiln.Server;

/// <summary>
/// Defines the Kiln permission nodes used by all server-owned Ember Tasks entry points.
/// </summary>
internal static class ServerTaskPermissions
{
    /// <summary>
    /// Allows a player to manage their own personal server tasks.
    /// </summary>
    public const string Personal = "ember-tasks.todo.personal";

    /// <summary>
    /// Allows a player to view shared server tasks.
    /// </summary>
    public const string SharedView = "ember-tasks.todo.shared.view";

    /// <summary>
    /// Allows a player to complete or reopen shared server tasks.
    /// </summary>
    public const string SharedComplete = "ember-tasks.todo.shared.complete";

    /// <summary>
    /// Allows a player to change shared server tasks.
    /// </summary>
    public const string SharedManage = "ember-tasks.todo.shared.manage";

    /// <summary>
    /// Registers all Ember Tasks server permission nodes with Kiln.
    /// </summary>
    public static void Register()
    {
        Permissions.Register(Personal, PermissionLevel.Everyone, "Manage your personal Ember Tasks.");
        Permissions.Register(SharedView, PermissionLevel.Everyone, "View shared Ember Tasks.");
        Permissions.Register(SharedComplete, PermissionLevel.Everyone, "Complete and reopen shared Ember Tasks.");
        Permissions.Register(SharedManage, PermissionLevel.Admin, "Manage shared Ember Tasks.");
    }
}
