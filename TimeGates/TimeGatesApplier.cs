using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.Helpers.Profile;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Config;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Utils;

namespace TimeGates;

/// <summary>
///     Writes the configured times into the quest and hideout data, and into waits and crafts that are already running.
///     An entry left at its default keeps whatever value the game (or another mod) has.
/// </summary>
[Injectable(InjectionType.Singleton)]
public class TimeGatesApplier(
    ISptLogger<TimeGatesApplier> logger,
    TimeGatesConfigStore configStore,
    TemplateTable templates,
    HideoutTable hideout,
    QuestConfig questConfig,
    SaveServer saveServer,
    HideoutHelper hideoutHelper,
    TimeUtil timeUtil)
{
    private readonly Lock _lock = new();

    /// <summary>The value each gate had before this mod touched it</summary>
    private readonly Dictionary<string, double> _originalSeconds = new();
    private readonly Dictionary<string, double> _appliedSeconds = new();
    private bool _started;

    public void Initialize()
    {
        lock (_lock)
        {
            if (_started)
            {
                return;
            }

            _started = true;
            configStore.ConfigChanged += Apply;
        }

        Apply("server start");
    }

    private void Apply(string reason)
    {
        lock (_lock)
        {
            var config = configStore.Config;
            var customised = 0;
            var running = 0;

            foreach (var (gate, setting, isCraft) in Gates(config))
            {
                try
                {
                    var isCustom = config.Enabled && setting.Minutes is { } m && Math.Abs(m - gate.DefaultMinutes) > 0.0001;
                    foreach (var id in gate.TargetIds)
                    {
                        // 0 still goes through the server's normal timer, so the story step starts the usual way
                        double? wanted = isCustom ? Math.Max(1, Math.Round(setting.Minutes!.Value * 60)) : null;
                        if (isCraft ? SetCraft(id, wanted) : SetWait(id, wanted))
                        {
                            running += isCraft ? UpdateRunningCrafts(id) : UpdateRunningWaits(id);
                        }
                    }

                    customised += isCustom ? 1 : 0;
                }
                catch (Exception ex)
                {
                    logger.Error($"[TimeGates] Could not set \"{gate.Name}\" ({gate.Chapter}): {ex}");
                }
            }

            if (config.LogChangesToServerConsole)
            {
                logger.Success(
                    config.Enabled
                        ? $"[TimeGates] {customised} custom times applied, {running} running timers updated ({reason})"
                        : $"[TimeGates] Disabled, all times at default ({reason})"
                );
            }
        }
    }

    private static IEnumerable<(TimeGate Gate, TimeGateSetting Setting, bool IsCraft)> Gates(TimeGatesConfig config)
    {
        // CopyFrom keeps the settings in catalog order
        return TimeGateCatalog.Waits.Zip(config.StoryWaits, (g, s) => (g, s, false))
            .Concat(TimeGateCatalog.Crafts.Zip(config.StoryCrafts, (g, s) => (g, s, true)));
    }

    private bool SetWait(string questId, double? wanted)
    {
        var id = new MongoId(questId);

        // Most waits sit on the quest itself. News from Elektronik is a delay in the server's quest config
        if (questConfig.HiddenVariableGates.TryGetValue(id, out var gate) && gate.Delay is { } delay)
        {
            return Set(questId, delay, wanted, seconds => gate.Delay = (long)seconds);
        }

        var condition = WaitCondition(id);
        if (condition is null)
        {
            logger.Warning($"[TimeGates] Quest {questId} has no wait time any more, skipped");
            return false;
        }

        return Set(questId, condition.AvailableAfter ?? 0, wanted, seconds => condition.AvailableAfter = (int)seconds);
    }

    private bool SetCraft(string recipeId, double? wanted)
    {
        var id = new MongoId(recipeId);
        var recipe = hideout.Production.Recipes?.FirstOrDefault(x => x.Id == id);
        if (recipe is null)
        {
            logger.Warning($"[TimeGates] Craft {recipeId} does not exist any more, skipped");
            return false;
        }

        return Set(recipeId, recipe.ProductionTime, wanted, seconds => recipe.ProductionTime = seconds);
    }

    /// <summary>True when this changed the time, so running timers need it too</summary>
    private bool Set(string id, double current, double? wanted, Action<double> write)
    {
        // Changed by something else since the last time: that is the new value to go back to
        if (!_appliedSeconds.TryGetValue(id, out var applied) || Math.Abs(applied - current) > 0.001)
        {
            _originalSeconds[id] = current;
        }

        var target = wanted ?? _originalSeconds[id];
        _appliedSeconds[id] = target;
        if (Math.Abs(target - current) <= 0.001)
        {
            return false;
        }

        write(target);
        return true;
    }

    private QuestCondition? WaitCondition(MongoId questId)
    {
        return templates
            .Quests.GetValueOrDefault(questId)
            ?.Conditions?.AvailableForStart?.FirstOrDefault(x => x.ConditionType == "Quest" && x.AvailableAfter > 0);
    }

    /// <summary>The end time is stored in the profile when the wait starts, so move it to step finished + new wait</summary>
    private int UpdateRunningWaits(string questId)
    {
        var id = new MongoId(questId);
        var condition = WaitCondition(id);
        if (condition?.AvailableAfter is not { } wait)
        {
            // Waits from the quest config are worked out live by the server
            return 0;
        }

        var now = timeUtil.GetTimeStamp();
        var previousStep = condition.Target?.Item;
        var updated = 0;
        foreach (var pmc in Characters())
        {
            var quest = pmc.Quests?.FirstOrDefault(x => x.QId == id);
            if (quest is null || quest.Status != QuestStatusEnum.AvailableAfter || !(quest.AvailableAfter > now))
            {
                continue;
            }

            var started = pmc
                .Quests!.FirstOrDefault(x => previousStep is not null && x.QId == new MongoId(previousStep))
                ?.StatusTimers?.Where(x => condition.Status?.Contains(x.Key) == true && x.Value > 0)
                .Select(x => (long)x.Value)
                .DefaultIfEmpty(0)
                .Max();

            quest.AvailableAfter = started > 0 ? started + wait : Math.Min(quest.AvailableAfter.Value, now + wait);
            updated++;
        }

        return updated;
    }

    private int UpdateRunningCrafts(string recipeId)
    {
        var id = new MongoId(recipeId);
        var updated = 0;
        foreach (var pmc in Characters())
        {
            foreach (var craft in pmc.Hideout?.Production?.Values.ToList() ?? [])
            {
                if (craft is null || craft.RecipeId != id || craft.SptIsComplete == true || !(craft.Progress < craft.ProductionTime))
                {
                    continue;
                }

                // Same calculation the server uses when a craft is started (includes the Crafting skill)
                craft.ProductionTime = hideoutHelper.GetAdjustedCraftTimeWithSkills(pmc, id) ?? craft.ProductionTime;
                updated++;
            }
        }

        return updated;
    }

    private IEnumerable<PmcData> Characters()
    {
        return saveServer.GetProfiles().Values.Select(x => x?.CharacterData?.PmcData).OfType<PmcData>().ToList();
    }
}
