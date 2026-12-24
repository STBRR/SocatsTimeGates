using SPTarkov.DI.Annotations;
using SPTarkov.Server.Web.Models.Configs;
using SPTarkov.Server.Web.Services;

namespace TimeGates;

/// <summary>Lists config.json in the SIC config editor (Configs -> Mod configs -> TimeGates)</summary>
[Injectable]
public class TimeGatesConfigProvider(TimeGatesConfigStore store) : IConfigEditorConfigProvider
{
    public IEnumerable<ConfigEditorConfigRegistration> GetConfigs()
    {
        yield return ConfigEditorConfigRegistration.Create("timegates", "TimeGates", store.Config, store.ConfigPath) with
        {
            OnAppliedToRuntimeAsync = (_, _) =>
            {
                store.AppliedInSic();
                return ValueTask.CompletedTask;
            },
            SaveToDiskAsync = async (edited, cancellationToken) =>
            {
                await store.SaveAndApplyAsync((TimeGatesConfig)edited, cancellationToken);
            },
        };
    }
}
