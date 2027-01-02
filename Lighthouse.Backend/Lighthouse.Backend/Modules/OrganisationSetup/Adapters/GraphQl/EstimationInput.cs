using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <param name="EstimationCategoryValues">From the smallest to the largest; they are read only when the estimates are not numbers.</param>
    public sealed record EstimationInput(int AdditionalFieldId, bool UseNonNumericEstimation, IReadOnlyList<string> EstimationCategoryValues, string? Unit = null)
    {
        internal EstimationBundle Entered() => EstimationBundle.Sent(AdditionalFieldId, Unit, UseNonNumericEstimation, EstimationCategoryValues);
    }
}
