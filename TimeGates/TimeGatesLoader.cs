using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;

namespace TimeGates;

/// <summary>Runs with the lowest priority, after profiles are loaded and other mods have changed quests and crafts</summary>
[Injectable]
public class TimeGatesLoader(TimeGatesApplier applier) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        applier.Initialize();
        return Task.CompletedTask;
    }
}
