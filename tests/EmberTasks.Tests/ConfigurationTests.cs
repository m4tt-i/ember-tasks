using System.Reflection;
using EmberTasks.Configuration;
using Kiln;
using Xunit;

namespace EmberTasks.Tests;

public sealed class ConfigurationTests
{
    [Fact]
    public void Client_configuration_enables_runtime_diagnostics_by_default()
    {
        var configuration = new EmberTasksClientConfiguration();

        Assert.True(configuration.Troubleshooting.EnableRuntimeDiagnostics);
    }

#if KILN_1
    [Fact]
    public void The_hud_is_used_with_a_pointer_unless_the_player_chooses_otherwise()
    {
        Assert.Equal(HudControl.Pointer, new HudSettings().HudControl);
    }
#endif

    [Theory]
    [InlineData(typeof(TaskSettings))]
    [InlineData(typeof(RecipeSettings))]
    [InlineData(typeof(HudSettings))]
    [InlineData(typeof(EmberTasksServerConfiguration))]
    public void Hidden_settings_depend_on_an_existing_setting_and_are_visible_by_default(Type section)
    {
        // Kiln only writes a warning to the log for a wrong condition and shows the setting anyway.
        var defaults = Activator.CreateInstance(section);
        var conditions = section.GetProperties().Select(property => property.GetCustomAttribute<ShowWhenAttribute>()).OfType<ShowWhenAttribute>().ToList();

        Assert.NotEmpty(conditions);
        Assert.All(conditions, condition =>
        {
            var value = section.GetProperty(condition.Setting)!.GetValue(defaults);
            Assert.Contains(value, condition.Values is { Count: > 0 } values ? values : [true]);
        });
    }

    [Theory]
    [InlineData(typeof(EmberTasksClientConfiguration))]
    [InlineData(typeof(TaskSettings))]
    [InlineData(typeof(RecipeSettings))]
    [InlineData(typeof(HudSettings))]
    [InlineData(typeof(TroubleshootingSettings))]
    [InlineData(typeof(EmberTasksServerConfiguration))]
    public void Every_setting_is_explained_to_the_player(Type configuration)
    {
        Assert.All(configuration.GetProperties(), property =>
            Assert.NotEmpty(property.GetCustomAttributes(typeof(CommentAttribute), false)));
    }

    [Fact]
    public void Server_configuration_enables_runtime_diagnostics_by_default()
    {
        var configuration = new EmberTasksServerConfiguration();

        Assert.True(configuration.EnableRuntimeDiagnostics);
    }
}
