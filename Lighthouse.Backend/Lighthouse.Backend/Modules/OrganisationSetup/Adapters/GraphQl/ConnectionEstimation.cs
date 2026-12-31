using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <summary>How the units that follow a connection estimate.</summary>
    public sealed record ConnectionEstimation(int? AdditionalFieldId, string? Unit, bool UseNonNumericEstimation, IReadOnlyList<string> EstimationCategoryValues)
    {
        internal static ConnectionEstimation? Of(EstimationBundle bundle) => bundle.IsSet
            ? new(bundle.AdditionalFieldDefinitionId, bundle.Unit, bundle.UseNonNumericEstimation, bundle.CategoryValues)
            : null;
    }
}
