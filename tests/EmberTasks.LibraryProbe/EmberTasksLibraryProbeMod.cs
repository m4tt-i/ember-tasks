using Kiln;

namespace EmberTasks.LibraryProbe;

/// <summary>
/// Internal verification consumer for the first Ember Tasks Community Library
/// contract. This project is not packaged with or published as Ember Tasks.
/// </summary>
public sealed class EmberTasksLibraryProbeMod : Mod
{
    private LibraryBinding<uint, uint> capabilities = default!;
    private bool reported;

    public override void OnLoad()
    {
        capabilities = Context.Libraries.Bind(global::Kiln.Contracts.Ember_2Dtasks.Api.Capabilities);
        Context.Tick.Pre += Probe;
    }

    public override void OnUnload()
    {
        Context.Tick.Pre -= Probe;
    }

    private void Probe(in TickInfo _)
    {
        if (reported)
        {
            return;
        }

        var result = capabilities.TryCall(Context.Libraries.World, 1);
        if (!result.Succeeded)
        {
            return;
        }

        reported = true;
        Log.Info($"Ember Tasks capability contract accepted: flags={result.Value}.");
    }
}
