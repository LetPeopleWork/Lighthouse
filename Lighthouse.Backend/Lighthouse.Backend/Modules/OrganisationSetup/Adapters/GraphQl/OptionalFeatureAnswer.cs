using HotChocolate;
using Lighthouse.Backend.Models.OptionalFeatures;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    [GraphQLName("OptionalFeature")]
    public sealed record OptionalFeatureAnswer(string Key, string Name, string Description, bool Enabled, bool IsPremium, bool IsPreview)
    {
        public static OptionalFeatureAnswer Of(OptionalFeature feature)
            => new(feature.Key, feature.Name, feature.Description, feature.Enabled, feature.IsPremium, feature.IsPreview);
    }
}
