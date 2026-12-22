namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections
{
    /// <summary>
    /// What each Team and each Portfolio on a connection asks the tracker for, and where each reads its parent from,
    /// by id. A fetch can move for other reasons, so only the parent sources say how many owners a list moved.
    /// </summary>
    internal sealed record FetchShapes(
        IReadOnlyDictionary<int, string> TeamFetches,
        IReadOnlyDictionary<int, string> PortfolioFetches,
        IReadOnlyDictionary<int, string> TeamParentSources,
        IReadOnlyDictionary<int, string> PortfolioParentSources);
}
