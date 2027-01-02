using HotChocolate;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    using LevelDefaults = Lighthouse.Backend.Models.LevelDefaults;

    /// <summary>What the units of a level read as long as they follow their connection.</summary>
    [GraphQLName("LevelDefaults")]
    public sealed record LevelDefaultsAnswer(
        IReadOnlyList<ConnectionParentSource>? ParentSources,
        ConnectionEstimation? Estimation,
        int? DependencyField,
        int? SizeEstimateField,
        int? FeatureOwnerField)
    {
        internal static LevelDefaultsAnswer Of(LevelDefaults values) => new(
            ConnectionParentSource.ListOf(values.ParentSources),
            ConnectionEstimation.Of(values.Estimation),
            values.DependencyFieldId,
            values.SizeEstimateFieldId,
            values.FeatureOwnerFieldId);
    }
}
