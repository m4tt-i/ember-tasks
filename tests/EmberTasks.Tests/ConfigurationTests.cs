using EmberTasks.Configuration;
using Xunit;

namespace EmberTasks.Tests;

public sealed class ConfigurationTests
{
    [Fact]
    public void Client_configuration_enables_runtime_diagnostics_by_default()
    {
        var configuration = new EmberTasksClientConfiguration();

        Assert.True(configuration.EnableRuntimeDiagnostics);
    }

    [Fact]
    public void Server_configuration_enables_runtime_diagnostics_by_default()
    {
        var configuration = new EmberTasksServerConfiguration();

        Assert.True(configuration.EnableRuntimeDiagnostics);
    }
}
