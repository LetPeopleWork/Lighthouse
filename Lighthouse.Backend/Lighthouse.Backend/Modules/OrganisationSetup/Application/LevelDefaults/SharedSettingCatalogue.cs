using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults
{
    using LevelDefaults = Lighthouse.Backend.Models.LevelDefaults;

    /// <summary>Which shared settings a level offers, decided by where the level sits and which tracker the connection talks to.</summary>
    public static class SharedSettingCatalogue
    {
        private static readonly SharedSetting[] Every = Enum.GetValues<SharedSetting>();

        /// <summary>
        /// Parent sources and estimation on every level; the dependency, size estimate and feature owner fields only on the
        /// level right above the leaf, whose items are the ones those fields describe. Each only where the tracker can read it.
        /// </summary>
        public static IReadOnlySet<SharedSetting> OfferedOn(LevelPosition position, WorkTrackingSystems tracker)
        {
            ArgumentNullException.ThrowIfNull(position);
            return Every.Where(setting => PlaceOffers(position, setting) && TrackerHonours(position, tracker, setting)).ToHashSet();
        }

        /// <summary>Whether the tracker can read the setting for a level on this place.</summary>
        public static bool TrackerHonours(LevelPosition position, WorkTrackingSystems tracker, SharedSetting setting)
        {
            ArgumentNullException.ThrowIfNull(position);
            return SupportedConnectionDefaults.Honours(tracker, TrackerSupportOf(position, setting));
        }

        /// <summary>The values a level can hold: each setting it does not offer is emptied, so a row never keeps what nobody can see or edit.</summary>
        public static LevelDefaults KeptOn(LevelPosition position, WorkTrackingSystems tracker, LevelDefaults values)
        {
            ArgumentNullException.ThrowIfNull(values);
            var offered = OfferedOn(position, tracker);
            return new LevelDefaults(
                offered.Contains(SharedSetting.ParentSources) ? values.ParentSources : null,
                offered.Contains(SharedSetting.Estimation) ? values.Estimation : EstimationBundle.None,
                offered.Contains(SharedSetting.DependencyField) ? values.DependencyFieldId : null,
                offered.Contains(SharedSetting.SizeEstimateField) ? values.SizeEstimateFieldId : null,
                offered.Contains(SharedSetting.FeatureOwnerField) ? values.FeatureOwnerFieldId : null);
        }

        /// <summary>Whether a level on this place holds the setting at all, whatever the tracker.</summary>
        public static bool PlaceOffers(LevelPosition position, SharedSetting setting)
            => setting is SharedSetting.ParentSources or SharedSetting.Estimation || position.IsRightAboveTheLeaf;

        // A tracker's support was recorded per kind of unit: the leaf level reads what the Teams could hold, every level
        // above what the Portfolios could.
#pragma warning disable CS8524 // Every named setting has an arm; an int cast outside the enum is not a setting.
        private static ConnectionDefaultSetting TrackerSupportOf(LevelPosition position, SharedSetting setting) => setting switch
        {
            SharedSetting.ParentSources => position.IsLeaf ? ConnectionDefaultSetting.ParentOverrideForTeams : ConnectionDefaultSetting.ParentOverrideForPortfolios,
            SharedSetting.Estimation => position.IsLeaf ? ConnectionDefaultSetting.EstimationForTeams : ConnectionDefaultSetting.EstimationForPortfolios,
            SharedSetting.DependencyField => ConnectionDefaultSetting.DependencyFieldForPortfolios,
            SharedSetting.SizeEstimateField => ConnectionDefaultSetting.SizeEstimateFieldForPortfolios,
            SharedSetting.FeatureOwnerField => ConnectionDefaultSetting.FeatureOwnerFieldForPortfolios,
        };
#pragma warning restore CS8524
    }
}
