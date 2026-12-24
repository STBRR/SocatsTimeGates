using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.Utils;

namespace TimeGates;

/// <summary>
///     Owns the one config instance shared by the mod and the SIC config editor.
///     Has no database dependencies so SIC can build it at any point during startup.
/// </summary>
[Injectable(InjectionType.Singleton)]
public class TimeGatesConfigStore
{
    private readonly ISptLogger<TimeGatesConfigStore> _logger;
    private readonly JsonUtil _jsonUtil;
    private readonly SemaphoreSlim _fileLock = new(1, 1);

    public TimeGatesConfigStore(ISptLogger<TimeGatesConfigStore> logger, JsonUtil jsonUtil)
    {
        _logger = logger;
        _jsonUtil = jsonUtil;

        ConfigPath = Path.Combine(Path.GetDirectoryName(typeof(TimeGatesConfigStore).Assembly.Location)!, "config.json");
        LoadAtStartup();
    }

    public string ConfigPath { get; }

    /// <summary>Never replaced, only changed in place: SIC keeps a reference to it</summary>
    public TimeGatesConfig Config { get; } = new();

    /// <summary>Raised when the config changed at runtime and the times should be applied again</summary>
    public event Action<string>? ConfigChanged;

    /// <summary>SIC has already copied its edits into Config, so clean them up before applying</summary>
    public void AppliedInSic()
    {
        Config.CopyFrom(Config);
        ConfigChanged?.Invoke("applied in SIC");
    }

    /// <summary>Writes the given config to disk and makes it the live config</summary>
    public async Task SaveAndApplyAsync(TimeGatesConfig edited, CancellationToken cancellationToken)
    {
        var clean = edited.Clone();
        await _fileLock.WaitAsync(cancellationToken);
        try
        {
            await File.WriteAllTextAsync(ConfigPath, _jsonUtil.Serialize(clean, true), cancellationToken);
        }
        finally
        {
            _fileLock.Release();
        }

        Config.CopyFrom(clean);
        ConfigChanged?.Invoke("saved in SIC");
    }

    /// <summary>Picks up hand edits to config.json without a server restart. Throws if the file is not valid</summary>
    public void ReloadFromDisk()
    {
        Config.CopyFrom(Read());
        ConfigChanged?.Invoke("config.json reloaded");
    }

    private TimeGatesConfig Read()
    {
        return _jsonUtil.DeserializeFromFile<TimeGatesConfig>(ConfigPath) ?? throw new InvalidDataException("config.json is empty");
    }

    private void LoadAtStartup()
    {
        if (!File.Exists(ConfigPath))
        {
            try
            {
                File.WriteAllText(ConfigPath, _jsonUtil.Serialize(Config, true));
                _logger.Info($"[TimeGates] Created default config at {ConfigPath}");
            }
            catch (Exception ex)
            {
                _logger.Warning($"[TimeGates] Could not write default config: {ex.Message}");
            }

            return;
        }

        try
        {
            Config.CopyFrom(Read());
        }
        catch (Exception ex)
        {
            _logger.Error($"[TimeGates] config.json could not be read, using defaults (file left untouched): {ex.Message}");
        }
    }
}
