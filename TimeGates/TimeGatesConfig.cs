using System.Text.Json.Serialization;

namespace TimeGates;

/// <summary>
///     config.json. Every time is in minutes, 0 = no wait.
///     Only "enabled", "minutes" and the two "log..." options are read, the other fields are there to explain the entry.
/// </summary>
public class TimeGatesConfig
{
    /// <summary>30 days</summary>
    public const double MaxMinutes = 43200;

    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; } = true;

    [JsonPropertyName("storyWaits")]
    public List<TimeGateSetting> StoryWaits { get; set; } = Fill(TimeGateCatalog.Waits, null);

    [JsonPropertyName("storyCrafts")]
    public List<TimeGateSetting> StoryCrafts { get; set; } = Fill(TimeGateCatalog.Crafts, null);

    [JsonPropertyName("logChangesToServerConsole")]
    public bool LogChangesToServerConsole { get; set; } = true;

    /// <summary>Report the time left on running story waits (not crafts)</summary>
    [JsonPropertyName("logStoryWaitsEvery2Minutes")]
    public bool LogStoryWaitsEvery2Minutes { get; set; }

    /// <summary>
    ///     Copies values into this instance, so references held by SIC stay valid.
    ///     Missing entries and invalid times fall back to the default.
    /// </summary>
    public void CopyFrom(TimeGatesConfig other)
    {
        Enabled = other.Enabled;
        LogChangesToServerConsole = other.LogChangesToServerConsole;
        LogStoryWaitsEvery2Minutes = other.LogStoryWaitsEvery2Minutes;
        StoryWaits = Fill(TimeGateCatalog.Waits, other.StoryWaits);
        StoryCrafts = Fill(TimeGateCatalog.Crafts, other.StoryCrafts);
    }

    public TimeGatesConfig Clone()
    {
        var copy = new TimeGatesConfig();
        copy.CopyFrom(this);
        return copy;
    }

    private static List<TimeGateSetting> Fill(IReadOnlyList<TimeGate> gates, List<TimeGateSetting>? saved)
    {
        return gates
            .Select(gate => new TimeGateSetting
            {
                Id = gate.Key,
                Chapter = gate.Chapter,
                WaitingFor = gate.Name,
                DefaultMinutes = gate.DefaultMinutes,
                Minutes = Sanitize(saved?.LastOrDefault(x => x?.Id == gate.Key)?.Minutes, gate.DefaultMinutes),
            })
            .ToList();
    }

    private static double Sanitize(double? minutes, double fallback)
    {
        return minutes is null || !double.IsFinite(minutes.Value) || minutes < 0 ? fallback : Math.Min(minutes.Value, MaxMinutes);
    }
}

public class TimeGateSetting
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("chapter")]
    public string Chapter { get; set; } = "";

    [JsonPropertyName("waitingFor")]
    public string WaitingFor { get; set; } = "";

    /// <summary>Null only while the field on the page is empty or when missing from config.json</summary>
    [JsonPropertyName("minutes")]
    public double? Minutes { get; set; }

    [JsonPropertyName("defaultMinutes")]
    public double DefaultMinutes { get; set; }
}
