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
        Assert.False(new HudSettings().UseSharedHudKey);
    }
#endif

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
