using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults
{
    using LevelDefaults = Lighthouse.Backend.Models.LevelDefaults;

    /// <summary>
    /// The level whose defaults an admin edits, on the connection that holds them: what the level may hold there, and
    /// how a refusal names the level and the setting in the admin's words.
    /// </summary>
    public sealed class LevelInEdit(WorkTrackingSystemConnection connection, LevelView level, OwnerTerms terms)
    {
        public LevelId Level => level.Level;

        public LevelDefaults Stored => connection.DefaultsFor(level.Level);

        public bool PlaceOffers(SharedSetting setting) => SharedSettingCatalogue.PlaceOffers(level.Position, setting);

        public bool TrackerHonours(SharedSetting setting) => SharedSettingCatalogue.TrackerHonours(level.Position, connection.WorkTrackingSystem, setting);

        public bool HoldsField(int additionalFieldDefinitionId) => connection.HoldsStoredField(additionalFieldDefinitionId);

        public string SaysItIsNotOffered(SharedSetting setting) => $"The {level.UnitPlural} level has no {NameOf(setting, terms)}. Nothing was saved.";

        public string SaysTheTrackerCannotHoldIt(SharedSetting setting)
            => $"A {connection.WorkTrackingSystem} connection cannot hold the {LevelsOwn(setting)} default. Nothing was saved.";

        public string SaysItNamesNoField(SharedSetting setting)
            => $"The {LevelsOwn(setting)} default names a field this connection does not have. Pick one of its Additional Fields. Nothing was saved.";

        public string SaysTheListCannotBeKept(SharedSetting setting, ParentSourcesOutcome refused)
        {
            ArgumentNullException.ThrowIfNull(refused);
            return $"The {LevelsOwn(setting)} default cannot be kept: {refused.Reason}. Nothing was saved.";
        }

        /// <summary>How the admin knows a setting, for example "Feature Owner Field" in the instance's own word for a Feature.</summary>
#pragma warning disable CS8524 // Every named setting has an arm; an int cast outside the enum is not a setting.
        public static string NameOf(SharedSetting setting, OwnerTerms terms) => setting switch
        {
            SharedSetting.ParentSources => "Parent sources",
            SharedSetting.Estimation => "Estimation",
            SharedSetting.DependencyField => "Dependency Field",
            SharedSetting.SizeEstimateField => "Size Estimate Field",
            SharedSetting.FeatureOwnerField => ConnectionFieldDefaults.FeatureOwnerFieldIn(terms),
        };
#pragma warning restore CS8524

        /// <summary>"the Value Streams level's Estimation", the way a refusal names one level's setting.</summary>
        public static string LevelsOwn(string unitPlural, SharedSetting setting, OwnerTerms terms) => $"{unitPlural} level's {NameOf(setting, terms)}";

        private string LevelsOwn(SharedSetting setting) => LevelsOwn(level.UnitPlural, setting, terms);
    }
}
