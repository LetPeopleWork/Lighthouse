using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure
{
    /// <summary>The item types a unit reads once its connection maps types to its level, or that it has none to read.</summary>
    public sealed record PlannedSubset(UnitId Unit, IReadOnlyList<string> Types, bool NeedsItemTypes);
}
