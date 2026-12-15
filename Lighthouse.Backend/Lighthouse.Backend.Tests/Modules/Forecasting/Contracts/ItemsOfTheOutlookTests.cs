using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Contracts
{
    /// <summary>Small items the item outlook tests read: a Feature with work per Team, and the forecast its Teams have.</summary>
    internal static class ItemsOfTheOutlookTests
    {
        public static Feature AFeature(int id, bool done = false, bool usesDefaultSize = false, string parent = "", params (int TeamId, int Remaining, int Total)[] work)
        {
            var feature = new Feature(new WorkItemBase
            {
                ReferenceId = $"F-{id}",
                Name = $"Feature {id}",
                Type = "Epic",
                ParentReferenceId = parent,
                State = done ? "Done" : "In Progress",
                StateCategory = done ? StateCategories.Done : StateCategories.Doing,
            }, [])
            {
                Id = id,
                IsUsingDefaultFeatureSize = usesDefaultSize,
            };

            foreach (var (teamId, remaining, total) in work)
            {
                feature.AddOrUpdateWorkForTeam(new Team { Id = teamId, Name = $"Team {teamId}" }, remaining, total);
            }

            return feature;
        }

        public static ItemForecast AForecast(int itemId, params (int TeamId, Dictionary<int, int> RunsPerDay)[] rows)
            => new(itemId, [.. rows.Select(row => new WhenForecast(row.RunsPerDay) { FeatureId = itemId, TeamId = row.TeamId, HasSufficientData = true })], []);
    }
}
