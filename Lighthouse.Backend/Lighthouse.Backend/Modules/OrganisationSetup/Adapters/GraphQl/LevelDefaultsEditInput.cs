using HotChocolate;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <summary>A setting that is left out is kept, and one sent as null is cleared.</summary>
    /// <param name="StartUpdates">Whether the units that follow a changed default are updated right away.</param>
    /// <param name="Version">The version the edit started from; left out while nothing is stored for the level.</param>
    public sealed record LevelDefaultsEditInput(
        bool StartUpdates,
        string? Version = null,
        Optional<IReadOnlyList<ParentSourceInput>?> ParentSources = default,
        Optional<EstimationInput?> Estimation = default,
        Optional<int?> DependencyField = default,
        Optional<int?> SizeEstimateField = default,
        Optional<int?> FeatureOwnerField = default)
    {
        internal LevelDefaultsEdit Entered()
        {
            var sent = new Dictionary<SharedSetting, LevelDefaultValue>();
            Keep(SharedSetting.ParentSources, ParentSources, list => LevelDefaultValue.ParentSourcesSent(list?.Select(entry => entry.Entered())));
            Keep(SharedSetting.Estimation, Estimation, estimation => LevelDefaultValue.EstimationSent(estimation?.Entered()));
            Keep(SharedSetting.DependencyField, DependencyField, FieldSent);
            Keep(SharedSetting.SizeEstimateField, SizeEstimateField, FieldSent);
            Keep(SharedSetting.FeatureOwnerField, FeatureOwnerField, FieldSent);

            return new LevelDefaultsEdit(sent);

            void Keep<T>(SharedSetting setting, Optional<T> value, Func<T?, LevelDefaultValue> valueOf)
            {
                if (value.HasValue)
                {
                    sent[setting] = valueOf(value.Value);
                }
            }
        }

        private static LevelDefaultValue.OfField FieldSent(int? field) => new(field);
    }
}
