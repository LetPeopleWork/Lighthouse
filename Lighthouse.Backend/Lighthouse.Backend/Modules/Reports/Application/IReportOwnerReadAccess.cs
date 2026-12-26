namespace Lighthouse.Backend.Modules.Reports.Application
{
    /// <summary>Which of some units the caller may read, asked separately for leaf units and for upper units.</summary>
    public interface IReportOwnerReadAccess
    {
        Task<IReadOnlyList<int>> ReadableLeafUnits(IReadOnlyList<int> numbers, CancellationToken cancellationToken);

        Task<IReadOnlyList<int>> ReadableUpperUnits(IReadOnlyList<int> numbers, CancellationToken cancellationToken);
    }
}
