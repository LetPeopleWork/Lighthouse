using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Application
{
    /// <summary>
    /// Every tracker but those that are not finished yet. Such a tracker is offered while Lighthouse is developed, and by a
    /// server whose setting switches it on.
    /// </summary>
    public class OfferedTrackers(IConfiguration configuration, IPlatformService platform) : IOfferedTrackers
    {
        private static readonly Dictionary<WorkTrackingSystems, NotFinishedYet> Hidden = new()
        {
            [WorkTrackingSystems.KanbanAsCode] = new NotFinishedYet("Kanban as Code", "Preview:KanbanAsCode"),
        };

        public IReadOnlyList<WorkTrackingSystems> All { get; } = [.. Enum.GetValues<WorkTrackingSystems>().Where(tracker => IsOffered(tracker, configuration, platform))];

        public string? RefusalOf(WorkTrackingSystems tracker)
        {
            if (All.Contains(tracker))
            {
                return null;
            }

            return Hidden.TryGetValue(tracker, out var hidden)
                ? $"{hidden.Name} is not available on this server."
                : $"There is no tracker {tracker}. Use one of these: {string.Join(", ", All)}.";
        }

        private static bool IsOffered(WorkTrackingSystems tracker, IConfiguration configuration, IPlatformService platform)
            => !Hidden.TryGetValue(tracker, out var hidden) || platform.IsDevEnvironment || configuration.GetValue<bool>(hidden.Setting);

        private sealed record NotFinishedYet(string Name, string Setting);
    }
}
