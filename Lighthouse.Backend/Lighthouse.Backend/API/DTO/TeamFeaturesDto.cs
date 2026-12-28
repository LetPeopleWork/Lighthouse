using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Access.Contracts;

namespace Lighthouse.Backend.API.DTO
{
    /// <summary>
    /// The Features a Team works on, as far as the reader may open them. The number left out travels with the list, so a
    /// shortened list is never taken for the whole and the Team's own total can still be shown.
    /// </summary>
    public record TeamFeaturesDto(IReadOnlyList<FeatureDto> Items, int HiddenCount);
}
