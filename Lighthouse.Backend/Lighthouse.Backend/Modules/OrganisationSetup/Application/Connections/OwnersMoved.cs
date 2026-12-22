namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections
{
    /// <summary>The owners whose fetch a save moved, by id, and how many it gave other parent sources.</summary>
    internal sealed record OwnersMoved(IReadOnlyList<int> TeamFetches, IReadOnlyList<int> PortfolioFetches, ParentSourcesMoved ParentSources);
}
