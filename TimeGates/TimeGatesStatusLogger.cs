using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Config;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Utils;

namespace TimeGates;

/// <summary>
///     Optional report in the server console: every 2 minutes, how long each running story wait still takes.
///     Only reads profiles, never changes them. Crafts are left out, the hideout already shows those.
/// </summary>
[Injectable(InjectionType.Singleton)]
public class TimeGatesStatusLogger(
    ISptLogger<TimeGatesStatusLogger> logger,
    TimeGatesConfigStore configStore,
    QuestConfig questConfig,
    SaveServer saveServer,
    TimeUtil timeUtil) : IOnUpdate
{
    private const int IntervalSeconds = 120;

    /// <summary>Finished waits already reported, so each is mentioned once</summary>
    private readonly HashSet<(MongoId Profile, string Gate, long End)> _reportedFinished = [];

    /// <summary>The server calls this every 5 seconds. False = not run, so the first report comes right after switching it on</summary>
    public Task<bool> OnUpdateAsync(long secondsSinceLastRun, CancellationToken cancellationToken)
    {
        if (!configStore.Config.LogStoryWaitsEvery2Minutes || secondsSinceLastRun < IntervalSeconds)
        {
            return Task.FromResult(false);
        }

        List<string> lines;
        try
        {
            lines = Report(timeUtil.GetTimeStamp());
        }
        catch (InvalidOperationException)
        {
            // The game changed a quest list while it was being read, try again on the next call
            return Task.FromResult(false);
        }

        foreach (var line in lines)
        {
            logger.Info($"[TimeGates] {line}");
        }

        return Task.FromResult(true);
    }

    private List<string> Report(long now)
    {
        var lines = new List<string>();
        var finished = new List<(MongoId, string, long)>();
        foreach (var (profileId, profile) in saveServer.GetProfiles().ToList())
        {
            if (profile?.CharacterData?.PmcData is not { Quests: not null } pmc)
            {
                continue;
            }

            foreach (var gate in TimeGateCatalog.Waits)
            {
                if (EndTime(pmc, new MongoId(gate.TargetIds[0])) is not { } end)
                {
                    continue;
                }

                var name = $"{pmc.Info?.Nickname}: {gate.Chapter} - {gate.Name}";
                if (end > now)
                {
                    lines.Add($"{name}: {Describe(end - now)} left (ready {DateTimeOffset.FromUnixTimeSeconds(end).LocalDateTime:ddd HH:mm})");
                }
                else if (!_reportedFinished.Contains((profileId, gate.Key, end)))
                {
                    lines.Add($"{name}: finished");
                    finished.Add((profileId, gate.Key, end));
                }
            }
        }

        _reportedFinished.UnionWith(finished);
        return lines.Count > 0 ? lines : ["No story waits running"];
    }

    /// <summary>Unix time at which the wait ends, null when the player is not in this wait</summary>
    private long? EndTime(PmcData pmc, MongoId questId)
    {
        var quest = pmc.Quests!.FirstOrDefault(x => x.QId == questId);

        // News from Elektronik has no end time in the profile: the server adds the delay to the last finished step
        if (questConfig.HiddenVariableGates.TryGetValue(questId, out var gate) && gate is { Delay: { } delay, Quests.Count: > 0 })
        {
            var steps = gate.Quests.Select(id => pmc.Quests!.FirstOrDefault(x => x.QId == id)).ToList();
            var waiting =
                quest is null or { Status: QuestStatusEnum.Locked or QuestStatusEnum.AvailableForStart }
                && steps.All(x => x?.Status == QuestStatusEnum.Success)
                && (gate.Started ?? []).All(id =>
                    pmc.Quests!.Any(x => x.QId == id && x.Status is QuestStatusEnum.Started or QuestStatusEnum.AvailableForFinish)
                );
            return waiting ? (long)steps.Max(x => x!.StatusTimers?.GetValueOrDefault(QuestStatusEnum.Success) ?? 0) + delay : null;
        }

        return quest?.Status == QuestStatusEnum.AvailableAfter ? quest.AvailableAfter : null;
    }

    /// <summary>"1 day 2 hours 5 mins", rounded up to whole minutes. Seconds only in the last minute</summary>
    private static string Describe(long seconds)
    {
        if (seconds < 60)
        {
            return Plural(seconds, "sec");
        }

        var minutes = (seconds + 59) / 60;
        return string.Join(
            " ",
            new[] { (minutes / 1440, "day"), (minutes / 60 % 24, "hour"), (minutes % 60, "min") }
                .Where(x => x.Item1 > 0)
                .Select(x => Plural(x.Item1, x.Item2))
        );
    }

    private static string Plural(long value, string unit)
    {
        return $"{value} {unit}{(value == 1 ? "" : "s")}";
    }
}
