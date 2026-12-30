using EmberTasks.Configuration;
using EmberTasks.Core.Storage;
using Kiln.TestKit;
using Xunit;

namespace EmberTasks.Tests;

public sealed class EarlierSettingsTests : IDisposable
{
    private const string EarlierFile = """
        {
          // Shows your pinned tasks. Default: true
          "showPinnedTasksHud": false,
          "showOpenTasksOnly": true,
          "showLowPriorityOnHud": false,
          "showRecipesOnHud": true,
          "showSharedRecipesOnHud": false,
          "countBaseChests": false,
          "hudParchmentOpacity": 55,
        }
        """;

    private readonly string directory = Path.Combine(Path.GetTempPath(), $"ember-tasks-tests-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Earlier_settings_are_found_with_their_new_place()
    {
        var (settings, choices) = EarlierClientSettings.Read(EarlierFile);

        Assert.Equal(2, settings.Count);
        Assert.Equal(false, settings["recipes.countBaseChests"]);
        Assert.Equal(55, settings["hud.hudParchmentOpacity"]);
        Assert.Equal([DisplayChoice.HideHud, DisplayChoice.OpenOnly, DisplayChoice.HideSharedRecipesOnHud], choices);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("[]")]
    [InlineData("""{ "recipes": { "countBaseChests": false }, "showOpenTasksOnly": "yes", "hudParchmentOpacity": 1.5 }""")]
    public void A_file_without_earlier_settings_changes_nothing(string text)
    {
        var (settings, choices) = EarlierClientSettings.Read(text);

        Assert.Empty(settings);
        Assert.Empty(choices);
    }

    [Fact]
    public void Kiln_keeps_earlier_settings_in_the_file_so_that_they_can_be_read_after_registration()
    {
        // The migration depends on this. Kiln documents it: unknown keys stay in the file.
        using var kiln = new KilnHarness();
        var path = Path.Combine(global::Kiln.Config.Directory, "ember-tasks-ember-tasks-client-client.json");
        Directory.CreateDirectory(global::Kiln.Config.Directory);
        File.WriteAllText(path, EarlierFile);
        kiln.Load<EmberTasks.EmberTasksMod>();
        kiln.Step();

        var text = File.ReadAllText(path);
        var (settings, choices) = EarlierClientSettings.Read(text);

        Assert.Contains("showPersonalTasks", text, StringComparison.Ordinal);
        Assert.Equal(55, settings["hud.hudParchmentOpacity"]);
        Assert.Equal(3, choices.Count);

        var file = global::Kiln.Config.All.Single(item => item.FilePath == path);
        Assert.All(settings, setting => Assert.True(kiln.Run(() => file.TrySet(setting.Key, setting.Value, out _)), setting.Key));
        Assert.Equal(55, file.Get("hud.hudParchmentOpacity"));
    }

    [Fact]
    public void The_former_white_background_becomes_the_default_and_keeps_the_other_settings()
    {
        using var kiln = new KilnHarness();
        var path = Path.Combine(global::Kiln.Config.Directory, "ember-tasks-ember-tasks-client-client.json");
        Directory.CreateDirectory(global::Kiln.Config.Directory);
        File.WriteAllText(path, """
            {
              "tasks": { "usePriorities": false },
              "hud": { "showHudEffects": false, "hudBackground": "White", "hudTextSize": 120, "hudParchmentOpacity": 40 }
            }
            """);
        kiln.Load<EmberTasks.EmberTasksMod>();
        kiln.Step();

        var file = global::Kiln.Config.All.Single(item => item.FilePath == path);
        Assert.Equal(HudBackground.Black.ToString(), file.Get("hud.hudBackground")?.ToString());
        Assert.Equal(false, file.Get("tasks.usePriorities"));
        Assert.Equal(false, file.Get("hud.showHudEffects"));
        Assert.Equal(120, file.Get("hud.hudTextSize"));
        Assert.Equal(40, file.Get("hud.hudParchmentOpacity"));
    }

    [Fact]
    public void A_stored_parchment_background_is_kept_although_black_is_the_default()
    {
        using var kiln = new KilnHarness();
        var path = Path.Combine(global::Kiln.Config.Directory, "ember-tasks-ember-tasks-client-client.json");
        Directory.CreateDirectory(global::Kiln.Config.Directory);
        File.WriteAllText(path, """{ "hud": { "hudBackground": "Parchment" } }""");
        kiln.Load<EmberTasks.EmberTasksMod>();
        kiln.Step();

        var file = global::Kiln.Config.All.Single(item => item.FilePath == path);
        Assert.Equal(HudBackground.Parchment.ToString(), file.Get("hud.hudBackground")?.ToString());
    }

    [Fact]
    public void Choices_are_kept_and_can_be_taken_back()
    {
        var store = new DisplayChoiceStore(directory);
        Assert.True(store.IsNew);
        store.Toggle(DisplayChoice.OpenOnly);
        store.Toggle(DisplayChoice.HideHud);
        store.Toggle(DisplayChoice.HideHud);
        store.Save();

        var loaded = new DisplayChoiceStore(directory);

        Assert.False(loaded.IsNew);
        Assert.True(loaded.IsChosen(DisplayChoice.OpenOnly));
        Assert.False(loaded.IsChosen(DisplayChoice.HideHud));
    }
}
