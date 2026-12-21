using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults
{
    using LevelDefaults = Lighthouse.Backend.Models.LevelDefaults;

    /// <summary>
    /// The level defaults taken from the defaults the connection still keeps per kind of unit: the leaf level takes the
    /// Teams', every level above the Portfolios'. Each level keeps only what it offers.
    /// </summary>
    public static class LevelDefaultsFromTheKind
    {
        /// <summary>Gives every level the organisation holds the default its place takes, an empty one included.</summary>
        public static void HoldOnEveryLevel(WorkTrackingSystemConnection connection, OrganisationStructure structure)
        {
            ArgumentNullException.ThrowIfNull(connection);
            ArgumentNullException.ThrowIfNull(structure);
            foreach (var level in structure.Levels.Select(OrganisationStructureQuery.ViewOf))
            {
                connection.HoldDefaultsOn(level.Level, For(connection, level.Position));
            }
        }

        private static LevelDefaults For(WorkTrackingSystemConnection connection, LevelPosition position)
        {
            ArgumentNullException.ThrowIfNull(connection);
            ArgumentNullException.ThrowIfNull(position);
            var kindDefault = position.IsLeaf
                ? new LevelDefaults(connection.ParentSourcesForTeams, connection.EstimationForTeams, null, null, null)
                : new LevelDefaults(
                    connection.ParentSourcesForPortfolios,
                    connection.EstimationForPortfolios,
                    connection.DependencyFieldForPortfolios,
                    connection.SizeEstimateFieldForPortfolios,
                    connection.FeatureOwnerFieldForPortfolios);
            return SharedSettingCatalogue.KeptOn(position, connection.WorkTrackingSystem, kindDefault);
        }
    }
}
