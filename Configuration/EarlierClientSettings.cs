using System.Text.Json;
using EmberTasks.Core.Storage;

namespace EmberTasks.Configuration;

/// <summary>
/// Finds the client settings of versions before 0.8.18, which had no categories.
/// </summary>
/// <remarks>Kiln keeps such entries in the configuration file as unknown keys, but does not carry their values over.</remarks>
internal static class EarlierClientSettings
{
    private static readonly (string Key, string Path)[] MovedSettings =
    [
        ("showRecipes", "recipes.showRecipes"),
        ("countBaseChests", "recipes.countBaseChests"),
        ("showHudEffects", "hud.showHudEffects"),
        ("hudParchmentOpacity", "hud.hudParchmentOpacity"),
        ("enableRuntimeDiagnostics", "troubleshooting.enableRuntimeDiagnostics")
    ];

    // The value that means that the player had switched something in the window.
    private static readonly (string Key, bool ChosenValue, DisplayChoice Choice)[] FormerSwitches =
    [
        ("showPinnedTasksHud", false, DisplayChoice.HideHud),
        ("showOpenTasksOnly", true, DisplayChoice.OpenOnly),
        ("showPersonalTasksOnHud", false, DisplayChoice.HidePersonalTasksOnHud),
        ("showWorldTasksOnHud", false, DisplayChoice.HideWorldTasksOnHud),
        ("showRecipesOnHud", false, DisplayChoice.HideRecipesOnHud),
        ("showSharedRecipesOnHud", false, DisplayChoice.HideSharedRecipesOnHud)
    ];

    /// <summary>Reads the earlier settings from the text of the configuration file.</summary>
    /// <returns>The settings that moved into a category, by their new path, and the switches that belong to the window.</returns>
    /// <exception cref="JsonException">The text is not valid JSON.</exception>
    public static (IReadOnlyDictionary<string, object> Settings, IReadOnlyList<DisplayChoice> Choices) Read(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        using var document = JsonDocument.Parse(
            text,
            new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        var root = document.RootElement;

        if (root.ValueKind != JsonValueKind.Object)
        {
            return (new Dictionary<string, object>(), []);
        }

        var settings = new Dictionary<string, object>();

        foreach (var (key, path) in MovedSettings)
        {
            if (root.TryGetProperty(key, out var value))
            {
                if (value.ValueKind is JsonValueKind.True or JsonValueKind.False)
                {
                    settings[path] = value.GetBoolean();
                }
                else if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number))
                {
                    settings[path] = number;
                }
            }
        }

        var choices = FormerSwitches
            .Where(item => root.TryGetProperty(item.Key, out var value)
                && value.ValueKind == (item.ChosenValue ? JsonValueKind.True : JsonValueKind.False))
            .Select(item => item.Choice)
            .ToList();
        return (settings, choices);
    }
}
