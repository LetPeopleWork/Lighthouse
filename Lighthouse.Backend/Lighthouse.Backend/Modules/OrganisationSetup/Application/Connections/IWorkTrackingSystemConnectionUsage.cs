using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections
{
    public interface IWorkTrackingSystemConnectionUsage
    {
        IReadOnlyDictionary<int, ConnectionUsage> ByConnection();

        IReadOnlyDictionary<int, ConnectionFollowers> FollowersByConnection();

        IReadOnlyDictionary<int, IReadOnlyList<FollowerGroup>> FollowerGroupsByConnection();
    }

    /// <summary>The units on one connection, one count for each level that has any, the lowest level first.</summary>
    public sealed record ConnectionUsage(IReadOnlyList<ConnectionUnitCount> Levels)
    {
        public static readonly ConnectionUsage Unused = new([]);

        public int LeafUnits => Levels.Where(level => level.Level == LevelId.Team.Id).Sum(level => level.UnitCount);

        public int UpperUnits => Levels.Where(level => level.Level != LevelId.Team.Id).Sum(level => level.UnitCount);
    }

    /// <summary>How many owners on a connection follow each of its defaults, whether or not that default is set.</summary>
    public sealed record ConnectionFollowers(
        int ParentOverrideForTeams,
        int ParentOverrideForPortfolios,
        int DependencyFieldForPortfolios,
        int SizeEstimateFieldForPortfolios,
        int FeatureOwnerFieldForPortfolios,
        int EstimationForTeams,
        int EstimationForPortfolios)
    {
        public static ConnectionFollowers CountedFrom(IReadOnlyList<FollowerGroup> groups)
            => new(
                Following(groups, ConnectionDefaultSetting.ParentOverrideForTeams),
                Following(groups, ConnectionDefaultSetting.ParentOverrideForPortfolios),
                Following(groups, ConnectionDefaultSetting.DependencyFieldForPortfolios),
                Following(groups, ConnectionDefaultSetting.SizeEstimateFieldForPortfolios),
                Following(groups, ConnectionDefaultSetting.FeatureOwnerFieldForPortfolios),
                Following(groups, ConnectionDefaultSetting.EstimationForTeams),
                Following(groups, ConnectionDefaultSetting.EstimationForPortfolios));

        private static int Following(IReadOnlyList<FollowerGroup> groups, ConnectionDefaultSetting setting)
            => groups.Where(group => group.Follows.Contains(setting)).Sum(group => group.Count);
    }

    /// <summary>
    /// How many owners on a connection follow exactly these defaults. An owner sits in one group only, so the
    /// owners following any of several changed defaults can be counted once each.
    /// </summary>
    public sealed record FollowerGroup(IReadOnlyList<ConnectionDefaultSetting> Follows, int Count);
}
